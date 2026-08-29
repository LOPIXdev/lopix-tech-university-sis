using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Hosting;
using OBSbbs.Yeda.Core;
using OBSbbs.Yeda.Models;

namespace OBSbbs.Yeda.Services
{
    /// <summary>
    /// YEDA RAG indeksleme katmani. YedaAyar.RagKlasoru altindaki *.md dosyalarini
    /// okuyup markdown basliklarina gore chunk'lara boler ve RAM'de tutar.
    /// Tamamen RAM tabanlidir; veritabanina veya ana cekirdege dokunmaz.
    /// </summary>
    public static class RagIndexService
    {
        private const int MaxChunkKarakter = 8000;

        private static readonly object _kilit = new object();
        private static volatile IReadOnlyList<RagChunk> _index;

        // Faz basligi:  "# ... FAZ 4 ..."   -> FazNo yakalar
        private static readonly Regex _fazDeseni =
            new Regex(@"^#\s+.*FAZ\s*(\d+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // Bolum basligi: "## 4.3 Baslik"    -> BolumNo ve BolumBaslik yakalar
        private static readonly Regex _bolumDeseni =
            new Regex(@"^##\s+(\d+\.\d+)\s+(.*)$", RegexOptions.Compiled);

        // Genel baslik tespiti (seviye 1-2). Seviye >=3 icerik sayilir.
        private static readonly Regex _baslikDeseni =
            new Regex(@"^(#{1,2})\s+(.*)$", RegexOptions.Compiled);

        // Gorsel referansi:  ![...](...)   -> tamamen atilir
        private static readonly Regex _gorselDeseni =
            new Regex(@"^\s*!\[[^\]]*\]\([^)]*\)\s*$", RegexOptions.Compiled);

        // Anlamli karakter (harf/rakam). Yoksa satir susleme/ayrac kabul edilir.
        private static readonly Regex _anlamliKarakter =
            new Regex(@"[0-9A-Za-zÇĞİÖŞÜçğıöşü]", RegexOptions.Compiled);

        // Backtick icinde dosya yolu (arama ipucu tespiti).
        // Orn: `Services/OgrenciServisi.cs`, `Views/AdminBolum/Index.cshtml`
        private static readonly Regex _dosyaYoluIpucuDeseni =
            new Regex(@"`([^`\r\n]+/[^`\r\n]+\.[A-Za-z0-9]+)`", RegexOptions.Compiled);

        // "olusturuldu / guncellendi / eklendi" ile biten satirlar (arama ipucu tespiti).
        private static readonly string[] _ipucuEylemKelimeleri =
            { "oluşturuldu", "güncellendi", "eklendi" };

        // "Kisa satir" siniri: bu uzunlugu asan eslesmeler ipucu olarak alinmaz
        // (uzun aciklama cumleleri gurultu, kisa checklist satirlari sinyaldir).
        private const int MaksimumIpucuUzunlugu = 100;

        /// <summary>
        /// RAM'deki RAG indeksi. Ilk erisimde thread-safe (double-checked) olarak kurulur.
        /// </summary>
        public static IReadOnlyList<RagChunk> Index
        {
            get
            {
                IReadOnlyList<RagChunk> mevcut = _index;
                if (mevcut != null)
                {
                    return mevcut;
                }

                lock (_kilit)
                {
                    if (_index == null)
                    {
                        _index = Insaet();
                    }

                    return _index;
                }
            }
        }

        /// <summary>
        /// Indeksi disaridan tetikleyerek yeniden kurar (dosyalar degistiginde).
        /// </summary>
        public static void Yenile()
        {
            lock (_kilit)
            {
                _index = Insaet();
            }
        }

        /// <summary>
        /// Aramada elenecek Turkce dolgu kelimeleri (NORMALIZE edilmis hallerde).
        /// GEREKCE: "nasil", "nedir" gibi kelimeler her chunk'ta gectigi icin
        /// sinyal degil gurultu uretir.
        /// </summary>
        private static readonly HashSet<string> _durakKelimeler =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "nedir", "nasil", "neden", "hangi", "icin", "olan", "bir",
                "daha", "gibi", "kadar", "sonra", "once", "yapt", "ettim", "oldu"
            };

        // Sorgudaki "faz 4" / "faz4" kaliplarindan faz numarasini yakalar.
        private static readonly Regex _sorguFazDeseni =
            new Regex(@"faz\s*(\d+)", RegexOptions.Compiled);

        /// <summary>Baslik metnini kelimelere bolerken kirpilan noktalama.</summary>
        private static readonly char[] _noktalama =
            { ':', ';', ',', '.', '(', ')', '[', ']', '"', '\'', '—', '–', '-', '*', '`', '/', '?', '!' };

        /// <summary>
        /// Kelime tabanli arama + faz haritasi onceligi.
        /// Puanlama:
        ///   +15 chunk.BolumNo oncelikliBolumler listesindeyse
        ///        (GEREKCE: faz haritasi guvenilir ama TEK BASINA belirleyici degildir.
        ///         Onceki +50 agirligi kelime eslesmesini tamamen bastiriyor, soru ne
        ///         olursa olsun hep controller'in haritalandigi bolum donuyordu.
        ///         +15 artik yalnizca "esit sartlarda oncelik" saglar: sorguda spesifik
        ///         bir terim gecen chunk (2 tam baslik eslesmesi = +20) haritayi gecebilir.)
        ///   +10 baslikta TAM KELIME olarak gecen her sorgu kelimesi
        ///        (GEREKCE: "kredi limiti" gibi spesifik terimler, sadece harita
        ///         uzerinden degil kelime uzerinden de one cikabilsin)
        ///   +5  baslikta yalnizca PARCA olarak gecen kelime ("ders" -&gt; "dersler")
        ///   +1  icerikte gecen her kelime, ayni kelime icin EN FAZLA +3
        ///        (tek bir kelimenin tekrari chunk'i one cikarmasin)
        ///   +20 KAPSAMA: 2+ kelimelik KULLANICI SORUSUNUN tum kelimeleri chunk'ta geciyorsa
        ///        (GEREKCE: "kredi limiti" gibi terimler hicbir BASLIKTA gecmiyor,
        ///         yalnizca govdede geciyor. Kelime basina +3 tavani yuzunden
        ///         2 kelimelik sorgu gövdeden en fazla +6 toplayabiliyor ve +15
        ///         harita bonusunu gecemiyordu. Bonus +20 secildi: olculdu ki +10
        ///         ile skorlar harita ile BERABERE kaliyor, siralama kararsizlasiyor.
        ///         DIKKAT: kapsama, ZENGINLESTIRILMIS sorgu uzerinden degil
        ///         <paramref name="kullaniciSorusu"/> uzerinden hesaplanir; aksi halde
        ///         cagiran taraf sorguya controller/harita terimleri ekledigi anda
        ///         hicbir chunk "tum kelimeleri" saglayamaz ve bonus hic tetiklenmez.)
        ///   +20 chunk'in FazNo'su varsa ve sorguda "faz &lt;numara&gt;" geciyorsa
        ///   -10 icerigi 200 karakterden kisa chunk'lara (baslik kalintisi gurultusu)
        /// Skoru 0'dan buyuk olanlar puana gore siralanir; esitlikte BolumNo'su
        /// olan chunk one alinir.
        /// </summary>
        /// <param name="sorgu">Arama metni (zenginlestirilmis olabilir).</param>
        /// <param name="adet">Dondurulecek en fazla chunk sayisi.</param>
        /// <param name="oncelikliBolumler">FazHaritasi'ndan gelen bolum numaralari (orn "4.3").</param>
        /// <param name="kullaniciSorusu">
        /// Kullanicinin HAM sorusu. Yalnizca kapsama bonusu icin kullanilir.
        /// Verilmezse kapsama, <paramref name="sorgu"/> kelimeleri uzerinden hesaplanir.
        /// </param>
        public static List<RagChunk> Ara(
            string sorgu,
            int adet = 3,
            string[] oncelikliBolumler = null,
            string kullaniciSorusu = null)
        {
            var bos = new List<RagChunk>();

            var oncelikli = new HashSet<string>(StringComparer.Ordinal);
            if (oncelikliBolumler != null)
            {
                foreach (string b in oncelikliBolumler)
                {
                    if (!string.IsNullOrWhiteSpace(b))
                    {
                        oncelikli.Add(b.Trim());
                    }
                }
            }

            // Sorgu bos olsa bile oncelikli bolum verilmisse arama anlamlidir.
            if (string.IsNullOrWhiteSpace(sorgu) && oncelikli.Count == 0)
            {
                return bos;
            }

            string normalSorgu = Normalize(sorgu ?? string.Empty);
            List<string> kelimeler = AnlamliKelimeler(normalSorgu);

            if (kelimeler.Count == 0 && oncelikli.Count == 0)
            {
                return bos;
            }

            // Kapsama bonusu YALNIZCA kullanicinin kendi sorusu uzerinden hesaplanir.
            // Verilmemisse tum sorguya duser (dogrudan cagrilarda eski davranis).
            List<string> kapsamaKelimeleri = string.IsNullOrWhiteSpace(kullaniciSorusu)
                ? kelimeler
                : AnlamliKelimeler(Normalize(kullaniciSorusu));

            // Sorguda gecen faz numaralari ("faz 4" -> "4").
            var sorguFazlari = new HashSet<string>(StringComparer.Ordinal);
            foreach (Match m in _sorguFazDeseni.Matches(normalSorgu))
            {
                sorguFazlari.Add(m.Groups[1].Value);
            }

            var puanlilar = new List<KeyValuePair<int, RagChunk>>();

            foreach (RagChunk chunk in Index)
            {
                string baslikMetni = Normalize(
                    (chunk.FazBaslik ?? string.Empty) + " " +
                    (chunk.BolumBaslik ?? string.Empty) + " " +
                    (chunk.BolumNo ?? string.Empty) + " " +
                    chunk.Referans);

                string icerikMetni = Normalize(chunk.Icerik ?? string.Empty);
                HashSet<string> baslikKelimeleri = KelimelereBol(baslikMetni);

                int puan = 0;

                if (oncelikli.Count > 0 &&
                    !string.IsNullOrEmpty(chunk.BolumNo) &&
                    oncelikli.Contains(chunk.BolumNo))
                {
                    puan += 15;
                }

                foreach (string kelime in kelimeler)
                {
                    if (baslikKelimeleri.Contains(kelime))
                    {
                        // Tam kelime eslesmesi: spesifik terim sinyali.
                        puan += 10;
                    }
                    else if (baslikMetni.IndexOf(kelime, StringComparison.Ordinal) >= 0)
                    {
                        // Yalnizca parca eslesmesi ("ders" -> "dersler"): zayif sinyal.
                        puan += 5;
                    }

                    puan += GecisSayisi(icerikMetni, kelime, 3);
                }

                // KAPSAMA BONUSU: cok kelimeli sorgunun TUM kelimeleri bu chunk'ta
                // geciyorsa +20. "kredi limiti" gibi coklu terimler tek tek kelime
                // puaniyla haritayi gecemiyordu (icerik puani kelime basina +3 ile
                // sinirli; 2 kelime = en fazla +6 < +15 harita bonusu).
                if (kapsamaKelimeleri.Count >= 2 &&
                    TumKelimelerVar(baslikMetni, icerikMetni, kapsamaKelimeleri))
                {
                    puan += 20;
                }

                if (!string.IsNullOrEmpty(chunk.FazNo) && sorguFazlari.Contains(chunk.FazNo))
                {
                    puan += 20;
                }

                if ((chunk.Icerik ?? string.Empty).Length < 200)
                {
                    puan -= 10;
                }

                if (puan > 0)
                {
                    puanlilar.Add(new KeyValuePair<int, RagChunk>(puan, chunk));
                }
            }

            return puanlilar
                .OrderByDescending(p => p.Key)
                .ThenByDescending(p => string.IsNullOrEmpty(p.Value.BolumNo) ? 0 : 1)
                .Take(adet < 0 ? 0 : adet)
                .Select(p => p.Value)
                .ToList();
        }

        /// <summary>
        /// Soru kendi basina "spesifik" mi? En az 2 anlamli (durak olmayan, 3+ harfli)
        /// kelime iceriyorsa evet.
        /// Cagiran taraf (DataFusionService) sorguyu harita terimleriyle
        /// zenginlestirip zenginlestirmeyecegine buna gore karar verir; boylece
        /// durak kelime listesi ve tokenizasyon TEK YERDE kalir.
        /// </summary>
        public static bool SoruSpesifikMi(string soru)
        {
            if (string.IsNullOrWhiteSpace(soru))
            {
                return false;
            }

            return AnlamliKelimeler(Normalize(soru)).Count >= 2;
        }

        /// <summary>
        /// NORMALIZE edilmis metinden anlamli arama kelimelerini ayiklar:
        /// 3 harften kisa olanlar ve durak kelimeler elenir, tekrarlar tekillestirilir.
        /// </summary>
        private static List<string> AnlamliKelimeler(string normalMetin)
        {
            return normalMetin
                .Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(k => k.Length >= 3 && !_durakKelimeler.Contains(k))
                .Distinct()
                .ToList();
        }

        /// <summary>
        /// Verilen kelimelerin TAMAMI bu chunk'ta (baslik veya icerik) geciyor mu?
        /// </summary>
        private static bool TumKelimelerVar(string baslikMetni, string icerikMetni, List<string> kelimeler)
        {
            foreach (string kelime in kelimeler)
            {
                if (icerikMetni.IndexOf(kelime, StringComparison.Ordinal) < 0 &&
                    baslikMetni.IndexOf(kelime, StringComparison.Ordinal) < 0)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// NORMALIZE edilmis basligi tam kelimelere boler. Bosluga gore ayirir,
        /// bas/son noktalamayi kirpar. Bolum numaralari ("4.3") tek parca kalir:
        /// nokta yalnizca kenarlardan kirpilir, ortadan bolunmez.
        /// </summary>
        private static HashSet<string> KelimelereBol(string metin)
        {
            var kume = new HashSet<string>(StringComparer.Ordinal);

            if (string.IsNullOrEmpty(metin))
            {
                return kume;
            }

            string[] parcalar = metin.Split(
                new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string parca in parcalar)
            {
                string temiz = parca.Trim(_noktalama);
                if (temiz.Length > 0)
                {
                    kume.Add(temiz);
                }
            }

            return kume;
        }

        /// <summary>
        /// Kelimenin metinde kac kez gectigini sayar, <paramref name="ustSinir"/>
        /// degerinde durur. Boylece tek bir kelimenin tekrari skoru sismez.
        /// </summary>
        private static int GecisSayisi(string metin, string kelime, int ustSinir)
        {
            if (string.IsNullOrEmpty(metin) || string.IsNullOrEmpty(kelime))
            {
                return 0;
            }

            int sayac = 0;
            int idx = metin.IndexOf(kelime, StringComparison.Ordinal);

            while (idx >= 0 && sayac < ustSinir)
            {
                sayac++;
                idx = metin.IndexOf(kelime, idx + kelime.Length, StringComparison.Ordinal);
            }

            return sayac;
        }

        // ------------------------------------------------------------------
        // Indeks kurulumu
        // ------------------------------------------------------------------

        private static IReadOnlyList<RagChunk> Insaet()
        {
            var sonuc = new List<RagChunk>();

            try
            {
                string klasor = KlasoruCoz();
                if (string.IsNullOrEmpty(klasor) || !Directory.Exists(klasor))
                {
                    Trace.TraceWarning("[YEDA][RAG] RAG klasoru bulunamadi: " + (klasor ?? "<null>"));
                    return sonuc;
                }

                string[] dosyalar = Directory.GetFiles(klasor, "*.md", SearchOption.TopDirectoryOnly);
                if (dosyalar.Length == 0)
                {
                    Trace.TraceWarning("[YEDA][RAG] RAG klasorunde *.md dosyasi yok: " + klasor);
                    return sonuc;
                }

                foreach (string dosya in dosyalar)
                {
                    DosyayiIsle(dosya, sonuc);
                }
            }
            catch (Exception ex)
            {
                // Kural: indeksleme asla exception firlatmaz.
                Trace.TraceWarning("[YEDA][RAG] Indeksleme hatasi (yok sayildi): " + ex.Message);
            }

            return sonuc;
        }

        private static void DosyayiIsle(string dosyaYolu, List<RagChunk> sonuc)
        {
            string kaynak = Path.GetFileName(dosyaYolu);
            string[] satirlar = File.ReadAllLines(dosyaYolu, Encoding.UTF8);

            // Suren faz baglami (numarali bolumler bunu miras alir).
            string fazNo = null;
            string fazBaslik = null;

            // Acik chunk durumu.
            bool acik = false;
            string cFazNo = null, cFazBaslik = null, cBolumNo = null, cBolumBaslik = null;
            int cSatir = 0;
            var cIcerik = new List<string>();

            // Yerel fonksiyon: acik chunk'i sonuclandirip listeye ekler.
            void Sonlandir()
            {
                if (!acik)
                {
                    return;
                }

                ChunkEkle(sonuc, kaynak, cFazNo, cFazBaslik, cBolumNo, cBolumBaslik, cSatir, cIcerik);
                acik = false;
                cIcerik = new List<string>();
            }

            for (int i = 0; i < satirlar.Length; i++)
            {
                string satir = satirlar[i];
                Match baslik = _baslikDeseni.Match(satir);

                if (baslik.Success)
                {
                    // Onceki chunk'i kapat.
                    Sonlandir();

                    string seviye = baslik.Groups[1].Value; // "#" veya "##"
                    string baslikMetni = baslik.Groups[2].Value.Trim();

                    Match faz = _fazDeseni.Match(satir);
                    Match bolum = _bolumDeseni.Match(satir);

                    if (seviye == "#" && faz.Success)
                    {
                        // Faz koku.
                        fazNo = faz.Groups[1].Value;
                        fazBaslik = baslikMetni;

                        cFazNo = fazNo;
                        cFazBaslik = fazBaslik;
                        cBolumNo = null;
                        cBolumBaslik = null;
                    }
                    else if (seviye == "##" && bolum.Success)
                    {
                        // Numarali bolum: suren faz baglamini miras alir.
                        cFazNo = fazNo;
                        cFazBaslik = fazBaslik;
                        cBolumNo = bolum.Groups[1].Value;
                        cBolumBaslik = bolum.Groups[2].Value.Trim();
                    }
                    else
                    {
                        // Diger # / ## basliklari (orn "# OPUS Checkpoint 1 (F4.2+)"):
                        // bu basligin KENDI chunk'i icin FazNo/BolumNo null kalir —
                        // numarali gercek bir "FAZ N" koku veya "## X.Y" bolumu degildir.
                        //
                        // AMA suren fazNo/fazBaslik (DEGISKENLER) BURADA SIFIRLANMAZ.
                        // GEREKCE: yalnizca gercek "# FAZ N" kokleri fazNo'yu gunceller;
                        // "Checkpoint" gibi ara H1 basliklari faz baglamina SEFFAFTIR.
                        // Eski davranista bu tur bir H1, bir sonraki gercek FAZ kokune
                        // kadar TUM alt "## X.Y" bolumlerinin FazNo'sunu null'a dusurup
                        // Referans ciktisindan "Faz N:" onekini tamamen dusuruyordu
                        // (orn "## 4.5 Ogrenci Tanimlamalari" boyle FazNo'yu kaybediyordu).
                        cFazNo = null;
                        cFazBaslik = null;
                        cBolumNo = null;
                        cBolumBaslik = baslikMetni;
                    }

                    cSatir = i + 1;
                    acik = true;
                    continue;
                }

                // Baslik degil: acik chunk varsa temizlikten gecirip icerige ekle.
                if (acik && SatirTutulsun(satir))
                {
                    cIcerik.Add(satir);
                }
            }

            Sonlandir();
        }

        /// <summary>
        /// Temizlenmis icerigi olusturur, 8000 karakteri asiyorsa parcalara boler
        /// ve olusan chunk(lari) sonuc listesine ekler.
        /// </summary>
        private static void ChunkEkle(
            List<RagChunk> sonuc,
            string kaynak,
            string fazNo,
            string fazBaslik,
            string bolumNo,
            string bolumBaslik,
            int satirNo,
            List<string> hamSatirlar)
        {
            List<string> temiz = BosSatirlariDuzelt(hamSatirlar);
            string icerik = string.Join(Environment.NewLine, temiz).Trim();

            if (icerik.Length == 0)
            {
                return;
            }

            List<string> parcalar = KarakterSiniriBol(icerik, MaxChunkKarakter);
            int toplam = parcalar.Count;

            // Arama ipucu BOLUM duzeyinde bir kez tespit edilir; FazNo/BolumNo gibi
            // TUM parcalara (1/19, 2/19, ...) AYNEN kopyalanir. GEREKCE: ipucu
            // bolumun tamamina ait bir ozelliktir, tek bir 8000 karakterlik dilime
            // degil — FazNo/BolumNo ile ayni tutarlilik kuralini izler.
            string aramaIpucu = IpucuBul(hamSatirlar);

            for (int p = 0; p < toplam; p++)
            {
                string parcaBolumBaslik = bolumBaslik;
                if (toplam > 1)
                {
                    string taban = string.IsNullOrEmpty(bolumBaslik) ? string.Empty : bolumBaslik + " ";
                    parcaBolumBaslik = (taban + "(bölüm " + (p + 1) + "/" + toplam + ")").Trim();
                }

                sonuc.Add(new RagChunk
                {
                    Kaynak = kaynak,
                    FazNo = fazNo,
                    FazBaslik = fazBaslik,
                    BolumNo = bolumNo,
                    BolumBaslik = parcaBolumBaslik,
                    Icerik = parcalar[p],
                    SatirNo = satirNo,
                    AramaIpucu = aramaIpucu
                });
            }
        }

        /// <summary>
        /// Bolumun ham satirlari icinde arama ipucu olabilecek ILK satiri bulur.
        /// Satir sirasina gore once dosya yolu paterni, sonra eylem-kelimesi paterni
        /// denenir; hangi satirda ONCE eslesme bulunursa o kazanir. Bulunamazsa null
        /// doner — GEREKCE: chunk bu durumda ELENMEZ, sadece AramaIpucu bos kalir.
        /// </summary>
        private static string IpucuBul(List<string> satirlar)
        {
            if (satirlar == null)
            {
                return null;
            }

            foreach (string ham in satirlar)
            {
                if (string.IsNullOrWhiteSpace(ham))
                {
                    continue;
                }

                Match yolEslesme = _dosyaYoluIpucuDeseni.Match(ham);
                if (yolEslesme.Success)
                {
                    string yol = yolEslesme.Groups[1].Value.Trim();
                    if (yol.Length > 0 && yol.Length <= MaksimumIpucuUzunlugu)
                    {
                        return yol;
                    }
                }

                // Kod yorum satirlari ("//") eylem-kelimesi paterninde GURULTU
                // uretir (orn "using X; // ... eklendi" veya "{ //... eklendi").
                // Bu tarz satirlar aranabilir bir "degisiklik" ifadesi degildir;
                // pattern-2 icin elenir (pattern-1/dosya yolu icin elenmez).
                if (ham.IndexOf("//", StringComparison.Ordinal) >= 0)
                {
                    continue;
                }

                string temiz = TemizSatir(ham);
                if (EylemSatiriMi(temiz))
                {
                    return temiz;
                }
            }

            return null;
        }

        /// <summary>
        /// Temizlenmis satir "olusturuldu/guncellendi/eklendi" kelimelerinden
        /// biriyle bitiyor mu ve "kisa" siniri iciinde mi?
        /// </summary>
        private static bool EylemSatiriMi(string temizSatir)
        {
            if (string.IsNullOrEmpty(temizSatir) || temizSatir.Length > MaksimumIpucuUzunlugu)
            {
                return false;
            }

            for (int i = 0; i < _ipucuEylemKelimeleri.Length; i++)
            {
                if (temizSatir.EndsWith(_ipucuEylemKelimeleri[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Bir satiri arama ipucu olarak kullanilabilir hale getirir: vurgu
        /// isaretlerini (backtick, **), bastaki liste isaretcisini/numarasini ve
        /// sondaki noktalamayi kaldirir, ic bosluklari teklestirir.
        /// </summary>
        private static string TemizSatir(string ham)
        {
            string s = ham.Replace("`", string.Empty).Replace("**", string.Empty);
            s = s.Trim();
            s = Regex.Replace(s, @"^[\-\*•]+\s*", string.Empty);
            s = Regex.Replace(s, @"^\d+[\.\)]\s*", string.Empty);
            s = s.TrimEnd('.', ':', ';', ',', '!', '?', ' ', '\t', '-');
            s = Regex.Replace(s, @"\s+", " ");
            return s.Trim();
        }

        // ------------------------------------------------------------------
        // Temizlik ve yardimcilar
        // ------------------------------------------------------------------

        /// <summary>Gorsel referansi ve susleme-only satirlarini eler.</summary>
        private static bool SatirTutulsun(string satir)
        {
            if (_gorselDeseni.IsMatch(satir))
            {
                return false;
            }

            // Bos satirlar bu asamada korunur (blok duzeltmesi sonra yapilir).
            if (string.IsNullOrWhiteSpace(satir))
            {
                return true;
            }

            // Anlamli karakter yoksa (susleme/ayrac satiri) atilir.
            return _anlamliKarakter.IsMatch(satir);
        }

        /// <summary>3'ten fazla ardisik bos satiri tek bos satira indirir.</summary>
        private static List<string> BosSatirlariDuzelt(List<string> satirlar)
        {
            var cikti = new List<string>();
            int bosSayac = 0;

            foreach (string s in satirlar)
            {
                if (string.IsNullOrWhiteSpace(s))
                {
                    bosSayac++;
                    continue;
                }

                if (bosSayac > 0)
                {
                    int eklenecek = bosSayac > 3 ? 1 : bosSayac;
                    for (int k = 0; k < eklenecek; k++)
                    {
                        cikti.Add(string.Empty);
                    }

                    bosSayac = 0;
                }

                cikti.Add(s);
            }

            // Sondaki bos satirlar bilincli olarak atilir.
            return cikti;
        }

        /// <summary>
        /// Metni satir siniri gozeterek en fazla 'sinir' karakterlik parcalara boler.
        /// Tek bir satir sinirdan uzunsa sert boler.
        /// </summary>
        private static List<string> KarakterSiniriBol(string metin, int sinir)
        {
            var parcalar = new List<string>();
            if (metin.Length <= sinir)
            {
                parcalar.Add(metin);
                return parcalar;
            }

            string[] satirlar = metin.Split('\n');
            var sb = new StringBuilder();

            foreach (string ham in satirlar)
            {
                string s = ham.TrimEnd('\r');

                if (s.Length > sinir)
                {
                    if (sb.Length > 0)
                    {
                        parcalar.Add(sb.ToString().TrimEnd());
                        sb.Clear();
                    }

                    int idx = 0;
                    while (idx < s.Length)
                    {
                        int len = Math.Min(sinir, s.Length - idx);
                        parcalar.Add(s.Substring(idx, len));
                        idx += len;
                    }

                    continue;
                }

                if (sb.Length > 0 && sb.Length + s.Length + 1 > sinir)
                {
                    parcalar.Add(sb.ToString().TrimEnd());
                    sb.Clear();
                }

                if (sb.Length > 0)
                {
                    sb.Append('\n');
                }

                sb.Append(s);
            }

            if (sb.Length > 0)
            {
                parcalar.Add(sb.ToString().TrimEnd());
            }

            return parcalar;
        }

        private static string KlasoruCoz()
        {
            string yol = YedaAyar.RagKlasoru;
            if (string.IsNullOrWhiteSpace(yol))
            {
                return null;
            }

            if (yol.StartsWith("~"))
            {
                return HostingEnvironment.MapPath(yol);
            }

            return yol;
        }

        /// <summary>
        /// Kucuk harfe cevirir ve Turkce karakterleri sadelestirir
        /// (i/s/g/u/o/c). Aramada tutarli eslesme icin kullanilir.
        /// </summary>
        private static string Normalize(string metin)
        {
            if (string.IsNullOrEmpty(metin))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(metin.Length);
            foreach (char ch in metin)
            {
                switch (ch)
                {
                    case 'ı':
                    case 'İ':
                    case 'I':
                        sb.Append('i');
                        break;
                    case 'ş':
                    case 'Ş':
                        sb.Append('s');
                        break;
                    case 'ğ':
                    case 'Ğ':
                        sb.Append('g');
                        break;
                    case 'ü':
                    case 'Ü':
                        sb.Append('u');
                        break;
                    case 'ö':
                    case 'Ö':
                        sb.Append('o');
                        break;
                    case 'ç':
                    case 'Ç':
                        sb.Append('c');
                        break;
                    default:
                        sb.Append(char.ToLowerInvariant(ch));
                        break;
                }
            }

            return sb.ToString();
        }
    }
}
