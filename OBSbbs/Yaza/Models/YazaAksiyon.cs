namespace OBSbbs.Yaza.Models
{
    /// <summary>
    /// Bir kullanici cumlesinin cozumlenmis niyeti. YAZA'nin tum cozuculeri
    /// (senaryo cache, Gemini, yerel cozucu) sonucu bu tipte dondurur.
    /// <para>
    /// LLM'e hicbir dogrulama birakilmaz: burada tasinan <see cref="Anahtar"/> ve
    /// <see cref="YeniDeger"/> ham veridir; gecerlilik karari
    /// <see cref="OBSbbs.Yaza.Core.YazaKatalog"/> tarafindan verilir.
    /// </para>
    /// </summary>
    public class YazaAksiyon
    {
        /// <summary>
        /// Aksiyon tipi: "AYAR_DEGISTIR" | "BILGI" | "RED" | "ANLASILMADI".
        /// </summary>
        public string Tip { get; set; }

        /// <summary>Katalog anahtari (yalnizca "AYAR_DEGISTIR" icin anlamli).</summary>
        public string Anahtar { get; set; }

        /// <summary>Istenen yeni deger; ham metin. Dogrulama YazaKatalog'da yapilir.</summary>
        public string YeniDeger { get; set; }

        /// <summary>Yazilim bilmeyen kullaniciya gore 1-2 cumlelik ozet.</summary>
        public string KullaniciOzeti { get; set; }

        /// <summary>Gelistirici icin teknik aciklama.</summary>
        public string TeknikOzet { get; set; }

        /// <summary><see cref="Tip"/> == "RED" ise doldurulan red gerekcesi.</summary>
        public string RedGerekcesi { get; set; }

        /// <summary>Teshis icin kaynak: "gemini" | "yerel" | "senaryo".</summary>
        public string Kaynak { get; set; }

        /// <summary>Cozumun guven skoru (0.0 - 1.0).</summary>
        public double Guven { get; set; }

        // -----------------------------------------------------------------
        // Static fabrikalar
        // -----------------------------------------------------------------

        /// <summary>Bir ayar degisikligi niyeti uretir.</summary>
        public static YazaAksiyon AyarDegistir(string anahtar, string yeniDeger,
            string kullaniciOzeti, string teknikOzet, string kaynak, double guven)
        {
            return new YazaAksiyon
            {
                Tip = "AYAR_DEGISTIR",
                Anahtar = anahtar,
                YeniDeger = yeniDeger,
                KullaniciOzeti = kullaniciOzeti,
                TeknikOzet = teknikOzet,
                RedGerekcesi = null,
                Kaynak = kaynak,
                Guven = guven
            };
        }

        /// <summary>Yalnizca bilgi veren (durum degistirmeyen) bir yanit uretir.</summary>
        public static YazaAksiyon Bilgi(string ozet)
        {
            return new YazaAksiyon
            {
                Tip = "BILGI",
                KullaniciOzeti = ozet,
                TeknikOzet = ozet,
                Kaynak = "yerel",
                Guven = 0.5
            };
        }

        /// <summary>Yetki disi bir talebi reddeden yanit uretir.</summary>
        public static YazaAksiyon Red(string gerekce)
        {
            return new YazaAksiyon
            {
                Tip = "RED",
                RedGerekcesi = gerekce,
                KullaniciOzeti = gerekce,
                TeknikOzet = "Talep whitelist/yetki sinirlari disinda; reddedildi.",
                Kaynak = "yerel",
                Guven = 1.0
            };
        }

        /// <summary>Niyetin anlasilamadigi durumlar icin yanit uretir.</summary>
        public static YazaAksiyon Anlasilmadi()
        {
            return new YazaAksiyon
            {
                Tip = "ANLASILMADI",
                KullaniciOzeti = "Ne yapmak istediginizi tam olarak anlayamadim. " +
                                 "Lutfen hangi ayari nasil degistirmek istediginizi biraz " +
                                 "daha acik yazar misiniz?",
                TeknikOzet = "Niyet cozumlenemedi.",
                Kaynak = "yerel",
                Guven = 0.0
            };
        }
    }
}
