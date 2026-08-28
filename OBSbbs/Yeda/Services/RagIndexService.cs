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
        /// Basit kelime tabanli arama. Baslikta gecen kelime 5, icerikte gecen 1 puan.
        /// Skoru 0'dan buyuk olanlari puana gore sirali dondurur.
        /// </summary>
        public static List<RagChunk> Ara(string sorgu, int adet = 3)
        {
            var bos = new List<RagChunk>();
            if (string.IsNullOrWhiteSpace(sorgu))
            {
                return bos;
            }

            List<string> kelimeler = Normalize(sorgu)
                .Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(k => k.Length >= 3)
                .Distinct()
                .ToList();

            if (kelimeler.Count == 0)
            {
                return bos;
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

                int puan = 0;
                foreach (string kelime in kelimeler)
                {
                    if (baslikMetni.IndexOf(kelime, StringComparison.Ordinal) >= 0)
                    {
                        puan += 5;
                    }

                    if (icerikMetni.IndexOf(kelime, StringComparison.Ordinal) >= 0)
                    {
                        puan += 1;
                    }
                }

                if (puan > 0)
                {
                    puanlilar.Add(new KeyValuePair<int, RagChunk>(puan, chunk));
                }
            }

            return puanlilar
                .OrderByDescending(p => p.Key)
                .Take(adet < 0 ? 0 : adet)
                .Select(p => p.Value)
                .ToList();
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
                        // Diger # / ## basliklari: FazNo/BolumNo null kalir.
                        if (seviye == "#")
                        {
                            // Yeni ust-seviye bolum: faz baglamini sifirla.
                            fazNo = null;
                            fazBaslik = null;
                        }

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
                    SatirNo = satirNo
                });
            }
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
