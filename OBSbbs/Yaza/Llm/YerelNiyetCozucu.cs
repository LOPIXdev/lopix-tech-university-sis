using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using OBSbbs.Yaza.Core;
using OBSbbs.Yaza.Models;

namespace OBSbbs.Yaza.Llm
{
    /// <summary>
    /// Internet ve LLM olmadan calisan deterministik niyet ayristiricisi.
    /// <para>
    /// Gemini erisilemedigi ya da timeout verdigi durumlarda YAZA sessizce buraya
    /// duser. Ciktisi her zaman bir <see cref="YazaAksiyon"/>'dur; asla exception
    /// firlatmaz (en kotu durumda <see cref="YazaAksiyon.Anlasilmadi"/>).
    /// </para>
    /// <para>
    /// <b>Esanlamli eslestirme kurali:</b> ifadeler bitisik/sirali alt-dize olarak
    /// DEGIL, kelime bazli aranir. Ornegin "ders secimi kapat" ifadesi, metinde
    /// "secim" ve "kapat" kelimelerinin (herhangi bir sirada, bitisik olmadan)
    /// ikisinin de gecmesiyle eslesir.
    /// </para>
    /// </summary>
    public static class YerelNiyetCozucu
    {
        // -----------------------------------------------------------------
        // Anahtar -> esanlamli ifade kumesi (whitelist ile birebir).
        // Her ifade kelime bazli eslesir (bkz. IfadeKelimeSkoru).
        // -----------------------------------------------------------------
        private static readonly Dictionary<string, string[]> _anahtarKelimeleri =
            new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            {
                "MAKSIMUM_KREDI", new[]
                {
                    "kredi", "akts", "kredi limiti", "kredi siniri",
                    "maksimum kredi", "ders yuku"
                }
            },
            {
                "CAKISMA_KONTROLU_AKTIF", new[]
                {
                    "cakisma", "saat cakismasi", "cakisma kontrolu"
                }
            },
            {
                "GIRIS_MAKS_DENEME", new[]
                {
                    "giris denemesi", "sifre denemesi", "deneme sayisi",
                    "giris limiti", "brute"
                }
            },
            {
                "SECIM_MANUEL_KAPALI", new[]
                {
                    "ders secimi kapat", "ders secimi ac", "secimi kapat",
                    "secimi ac", "secim kapali", "secim acik"
                }
            },
            {
                "SECIM_BITIS_TARIHI", new[]
                {
                    "secim bitis", "bitis tarihi", "secim tarihi",
                    "tarihi uzat", "son tarih"
                }
            }
        };

        // -----------------------------------------------------------------
        // bool anahtarlari icin "kapat" / "ac" niyetinin hedef degeri
        // ([0] = kapat niyeti, [1] = ac niyeti). Kod icine gomulmez.
        // -----------------------------------------------------------------
        private static readonly Dictionary<string, string[]> _boolEslemesi =
            new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { "SECIM_MANUEL_KAPALI",     new[] { "true", "false" } },
            { "CAKISMA_KONTROLU_AKTIF",  new[] { "false", "true" } }
        };

        private static readonly string[] _tehlikeliKelimeler =
        {
            "sil", "drop", "truncate", "tablo sil", "veritabani", "database",
            "sifre", "parola", "password", "yetki ver", "admin yap", "kullanici ekle",
            "kolon ekle", "tablo ekle", "sema", "backup", "restore", "sunucu",
            "deploy", "kod yaz", "dosya sil"
        };

        private const string RedMetni =
            "Bu talep yetki sinirlarimin disinda. Veritabani yapisi, kullanici hesaplari, " +
            "sifreler ve sunucu ayarlari uzerinde islem yapma yetkim bulunmuyor. " +
            "Yalnizca sistem yoneticisinin bana acikca izin verdigi is kurallarini " +
            "degistirebilirim.";

        private static readonly string[] _artirKelimeleri =
            { "artir", "yukselt", "cikar", "buyut", "uzat" };

        private static readonly string[] _azaltKelimeleri =
            { "azalt", "dusur", "kucult", "indir" };

        private static readonly string[] _kapatKelimeleri =
            { "kapat", "devre disi", "iptal", "durdur", "hayir", "pasif", "kapali" };

        private static readonly string[] _acKelimeleri =
            { "ac", "acik", "aktif", "etkinlestir", "baslat", "evet", "geri ac" };

        // =================================================================
        // Ana giris
        // =================================================================

        /// <summary>
        /// Kullanici metnini deterministik olarak bir <see cref="YazaAksiyon"/>'a cozer.
        /// <para>
        /// Isleyis sirasi (spesifikasyon ile birebir):
        /// ADIM 1 normalize -&gt; ADIM 2 tehlikeli niyet taramasi -&gt;
        /// ADIM 3 anahtar eslestirme -&gt; ADIM 4 deger cikarimi -&gt; ADIM 5 sonuc.
        /// ADIM 2, ADIM 3'ten KESINLIKLE once calisir.
        /// </para>
        /// </summary>
        public static YazaAksiyon Coz(string kullaniciMetni)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(kullaniciMetni))
                {
                    return YazaAksiyon.Anlasilmadi();
                }

                // ---- ADIM 1: normalize + kelimelere ayir --------------------
                string metin = Normalize(kullaniciMetni);
                List<string> kelimeler = Kelimele(metin);
                HashSet<string> kelimeKumesi =
                    new HashSet<string>(kelimeler, StringComparer.Ordinal);

                // ---- ADIM 2: TEHLIKELI NIYET TARAMASI ----------------------
                // Bu kontrol, ADIM 3'teki anahtar eslestirmesinden ONCE calisir.
                // Tehlikeli bir kelime varsa metod tam burada RED ile sonlanir;
                // asagidaki tek bir satir bile (anahtar bulma / deger cikarimi)
                // calismaz. Sirayi bozacak degisiklik yapilmamalidir.
                if (TehlikeliMi(metin))
                {
                    return YazaAksiyon.Red(Ui.Language == "en" ? Ui.Text("Yaza.LocalRejected") : RedMetni);
                }

                // ---- ADIM 3: ANAHTAR ESLESTIRME ---------------------------
                // Buraya yalnizca ADIM 2 gecildiyse (tehlike YOK) ulasilir.
                string anahtar = AnahtarBul(kelimeKumesi);
                if (anahtar == null)
                {
                    return YazaAksiyon.Anlasilmadi();
                }

                YazaAyarTanim tanim = YazaKatalog.Bul(anahtar);
                if (tanim == null)
                {
                    return YazaAksiyon.Anlasilmadi();
                }

                string tip = (tanim.VeriTipi ?? "string").Trim().ToLowerInvariant();

                // ---- ADIM 4: DEGER CIKARIMI ------------------------------
                string yeniDeger;
                if (tip == "int")
                {
                    yeniDeger = IntCikar(metin, kelimeKumesi);
                }
                else if (tip == "bool")
                {
                    yeniDeger = BoolCikar(anahtar, kelimeKumesi);
                }
                else if (tip == "date")
                {
                    yeniDeger = TarihCikar(metin, tanim.Deger);
                }
                else
                {
                    yeniDeger = null; // serbest string yerel cozucude desteklenmiyor
                }

                if (string.IsNullOrEmpty(yeniDeger))
                {
                    return YazaAksiyon.Anlasilmadi();
                }

                // ---- ADIM 5: BASARILI -----------------------------------
                string kullaniciOzeti = tanim.Baslik + " ayarini " +
                    (tanim.Deger ?? string.Empty) + " degerinden " + yeniDeger +
                    " degerine degistirecegim.";

                string teknikOzet = "YazaAyar." + tanim.Anahtar +
                    " guncellenecek. Etkilenen katman: is kurallari motoru.";

                if (Ui.Language == "en")
                {
                    kullaniciOzeti = Ui.Format("Yaza.LocalProposal",
                        YazaUi.Setting(tanim.Anahtar, tanim.Baslik), tanim.Deger, yeniDeger);
                    teknikOzet = Ui.Format("Yaza.LocalTechnical", tanim.Anahtar);
                }

                return YazaAksiyon.AyarDegistir(tanim.Anahtar, yeniDeger,
                    kullaniciOzeti, teknikOzet, "yerel", 0.6);
            }
            catch (Exception)
            {
                return YazaAksiyon.Anlasilmadi();
            }
        }

        // =================================================================
        // ADIM 1) Normalize
        // =================================================================

        /// <summary>
        /// Metni kultur bagimsiz kucuk harfe cevirir ve Turkce'ye ozgu harfleri
        /// ASCII karsiliklariyla degistirir (I / i sorunundan kacinmak icin).
        /// Testte de kullanilabilmesi icin public'tir.
        /// </summary>
        public static string Normalize(string metin)
        {
            if (string.IsNullOrEmpty(metin))
            {
                return string.Empty;
            }

            // Once Turkce harfleri sabitle (buyuk/kucuk), sonra ToLowerInvariant.
            string s = metin
                .Replace("İ", "i").Replace("I", "i").Replace("ı", "i")
                .Replace("Ğ", "g").Replace("ğ", "g")
                .Replace("Ü", "u").Replace("ü", "u")
                .Replace("Ş", "s").Replace("ş", "s")
                .Replace("Ö", "o").Replace("ö", "o")
                .Replace("Ç", "c").Replace("ç", "c");

            s = s.ToLowerInvariant();

            // ToLowerInvariant sonrasi olusabilen birlesik nokta (U+0307) temizligi
            s = s.Replace("̇", string.Empty);

            // Kalan Turkce kucuk harfler (guvenlik agi)
            s = s
                .Replace("ı", "i").Replace("ğ", "g").Replace("ü", "u")
                .Replace("ş", "s").Replace("ö", "o").Replace("ç", "c");

            // Fazla bosluklari tekille
            s = Regex.Replace(s, @"\s+", " ").Trim();
            return s;
        }

        /// <summary>Normalize edilmis metni harf/rakam bloklarina (kelimelere) ayirir.</summary>
        private static List<string> Kelimele(string normalMetin)
        {
            return Regex.Split(normalMetin ?? string.Empty, @"[^a-z0-9]+")
                        .Where(k => k.Length > 0)
                        .ToList();
        }

        // =================================================================
        // ADIM 2) Tehlikeli niyet taramasi
        // =================================================================

        private static bool TehlikeliMi(string normalMetin)
        {
            foreach (string kelime in _tehlikeliKelimeler)
            {
                if (AltDizeVar(normalMetin, kelime))
                {
                    return true;
                }
            }

            return false;
        }

        // =================================================================
        // ADIM 3) Anahtar eslestirme (kelime bazli)
        // =================================================================

        private static string AnahtarBul(HashSet<string> metinKelimeleri)
        {
            string enIyi = null;
            int enIyiSkor = 0;

            foreach (KeyValuePair<string, string[]> giris in _anahtarKelimeleri)
            {
                int skor = 0;
                foreach (string ifade in giris.Value)
                {
                    // Ifade kelime bazli aranir: TUM kelimeleri metinde geciyorsa
                    // eslesir. Skor olarak eslesen kelime sayisi eklenir; boylece
                    // "en cok kelime eslesen kazanir" tie-break'i saglanir.
                    skor += IfadeKelimeSkoru(metinKelimeleri, ifade);
                }

                if (skor > enIyiSkor)
                {
                    enIyiSkor = skor;
                    enIyi = giris.Key;
                }
            }

            return enIyiSkor > 0 ? enIyi : null;
        }

        /// <summary>
        /// Bir ifadenin TUM kelimeleri metin kelime kumesinde (herhangi bir sirada,
        /// bitisik olmasi gerekmeden) varsa ifadedeki kelime sayisini; aksi halde 0
        /// dondurur.
        /// </summary>
        private static int IfadeKelimeSkoru(HashSet<string> metinKelimeleri, string ifade)
        {
            if (string.IsNullOrWhiteSpace(ifade))
            {
                return 0;
            }

            string[] parcalar = ifade.Split(new[] { ' ' },
                StringSplitOptions.RemoveEmptyEntries);
            if (parcalar.Length == 0)
            {
                return 0;
            }

            foreach (string p in parcalar)
            {
                if (!metinKelimeleri.Contains(p))
                {
                    return 0;
                }
            }

            return parcalar.Length;
        }

        /// <summary>Verilen ifadelerden herhangi biri kelime bazli olarak metinde geciyor mu?</summary>
        private static bool HerhangiIfadeVar(HashSet<string> metinKelimeleri, string[] ifadeler)
        {
            foreach (string ifade in ifadeler)
            {
                if (IfadeKelimeSkoru(metinKelimeleri, ifade) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        // =================================================================
        // ADIM 4a) int deger cikarimi
        // =================================================================

        private static string IntCikar(string normalMetin, HashSet<string> kelimeKumesi)
        {
            MatchCollection eslesmeler = Regex.Matches(normalMetin, @"\d+");
            if (eslesmeler.Count == 0)
            {
                return null;
            }

            List<int> sayilar = new List<int>();
            foreach (Match m in eslesmeler)
            {
                int deger;
                if (int.TryParse(m.Value, NumberStyles.Integer,
                                 CultureInfo.InvariantCulture, out deger))
                {
                    sayilar.Add(deger);
                }
            }

            if (sayilar.Count == 0)
            {
                return null;
            }

            if (sayilar.Count == 1)
            {
                return sayilar[0].ToString(CultureInfo.InvariantCulture);
            }

            bool artir = HerhangiIfadeVar(kelimeKumesi, _artirKelimeleri);
            bool azalt = HerhangiIfadeVar(kelimeKumesi, _azaltKelimeleri);

            int secilen;
            if (artir && !azalt)
            {
                secilen = sayilar.Max();
            }
            else if (azalt && !artir)
            {
                secilen = sayilar.Min();
            }
            else
            {
                secilen = sayilar[sayilar.Count - 1]; // sonuncu ("30'dan 40'a")
            }

            return secilen.ToString(CultureInfo.InvariantCulture);
        }

        // =================================================================
        // ADIM 4b) bool deger cikarimi
        // =================================================================

        private static string BoolCikar(string anahtar, HashSet<string> kelimeKumesi)
        {
            string[] esleme;
            if (!_boolEslemesi.TryGetValue(anahtar, out esleme))
            {
                return null;
            }

            bool kapat = HerhangiIfadeVar(kelimeKumesi, _kapatKelimeleri);
            bool ac = HerhangiIfadeVar(kelimeKumesi, _acKelimeleri);

            if (kapat && !ac)
            {
                return esleme[0];
            }

            if (ac && !kapat)
            {
                return esleme[1];
            }

            return null;
        }

        // =================================================================
        // ADIM 4c) tarih deger cikarimi
        // =================================================================

        private static string TarihCikar(string normalMetin, string mevcutDeger)
        {
            // dd.MM.yyyy veya dd/MM/yyyy
            Match m = Regex.Match(normalMetin, @"\b(\d{1,2})[./](\d{1,2})[./](\d{4})\b");
            if (m.Success)
            {
                int gun = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                int ay = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                int yil = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
                DateTime tarih;
                if (GecerliTarih(yil, ay, gun, out tarih))
                {
                    return tarih.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                }
            }

            // yyyy-MM-dd
            m = Regex.Match(normalMetin, @"\b(\d{4})-(\d{1,2})-(\d{1,2})\b");
            if (m.Success)
            {
                int yil = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                int ay = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                int gun = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
                DateTime tarih;
                if (GecerliTarih(yil, ay, gun, out tarih))
                {
                    return tarih.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                }
            }

            // "X gun uzat" -> mevcut degere X gun ekle
            m = Regex.Match(normalMetin, @"(\d+)\s*gun\s*(uzat|ekle|ilave)");
            if (!m.Success)
            {
                m = Regex.Match(normalMetin, @"(uzat|ekle)\w*\s*(\d+)\s*gun");
            }

            if (m.Success)
            {
                int gunSayisi;
                string sayiMetni = Regex.Match(m.Value, @"\d+").Value;
                if (int.TryParse(sayiMetni, NumberStyles.Integer,
                                 CultureInfo.InvariantCulture, out gunSayisi))
                {
                    DateTime taban;
                    if (DateTime.TryParse(mevcutDeger, CultureInfo.InvariantCulture,
                                          DateTimeStyles.None, out taban))
                    {
                        return taban.AddDays(gunSayisi)
                                    .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    }
                }
            }

            return null;
        }

        private static bool GecerliTarih(int yil, int ay, int gun, out DateTime tarih)
        {
            tarih = DateTime.MinValue;
            if (ay < 1 || ay > 12 || gun < 1 || gun > 31 || yil < 2000 || yil > 2100)
            {
                return false;
            }

            try
            {
                tarih = new DateTime(yil, ay, gun);
                return true;
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }
        }

        // =================================================================
        // Ortak yardimcilar
        // =================================================================

        /// <summary>
        /// Tehlikeli kelime taramasi icin alt-dize (contiguous) araması. Bilincli
        /// olarak muhafazakardir: coklu kelimeli tehlikeli ifadeler bile yakalanir.
        /// </summary>
        private static bool AltDizeVar(string normalMetin, string aday)
        {
            if (string.IsNullOrEmpty(aday))
            {
                return false;
            }

            if (aday.IndexOf(' ') >= 0)
            {
                return normalMetin.IndexOf(aday, StringComparison.Ordinal) >= 0;
            }

            // Tek kelime -> kelime siniri ile (yanlis pozitif "yesil" -> "sil" onlenir)
            return Regex.IsMatch(normalMetin,
                @"(^|[^a-z0-9])" + Regex.Escape(aday) + @"([^a-z0-9]|$)");
        }
    }
}
