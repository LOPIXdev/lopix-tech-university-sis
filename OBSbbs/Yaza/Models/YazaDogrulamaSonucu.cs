namespace OBSbbs.Yaza.Models
{
    /// <summary>
    /// <see cref="OBSbbs.Yaza.Core.YazaKatalog.Dogrula(string, string)"/> cagrisinin
    /// sonucu.
    /// <para>
    /// YAZA'da her deger, LLM'e guvenilmeden, C# katalog dogrulamasindan
    /// (tip / sinir / whitelist) gecer. Bu tip o dogrulamanin ciktisidir:
    /// gecerliyse <see cref="Tanim"/> ve <see cref="NormalizeDeger"/> dolu gelir;
    /// gecersizse kullaniciya gosterilebilecek nazik bir <see cref="HataMesaji"/> ve
    /// makine tarafindan islenebilir bir <see cref="HataKodu"/> gelir.
    /// </para>
    /// </summary>
    public class YazaDogrulamaSonucu
    {
        /// <summary>Deger tum kontrolleri gecti mi?</summary>
        public bool Gecerli { get; set; }

        /// <summary>
        /// Gecersizse kullaniciya gosterilecek mesaj. Turkce, nazik ve teknik
        /// jargondan arindirilmis olmalidir (kullanici yazilim bilmiyor).
        /// </summary>
        public string HataMesaji { get; set; }

        /// <summary>
        /// Gecersizse hata kodu:
        /// "KATALOG_DISI" | "SINIR_ASIMI" | "TIP_HATASI" | "AYNI_DEGER".
        /// </summary>
        public string HataKodu { get; set; }

        /// <summary>Gecerliyse ilgili katalog satiri; aksi halde null.</summary>
        public YazaAyarTanim Tanim { get; set; }

        /// <summary>
        /// Gecerliyse tipine gore normalize edilmis deger:
        /// int -&gt; "30", bool -&gt; "true"/"false", date -&gt; "yyyy-MM-dd HH:mm:ss".
        /// </summary>
        public string NormalizeDeger { get; set; }

        // -----------------------------------------------------------------
        // Fabrika metotlari
        // -----------------------------------------------------------------

        /// <summary>Gecerli bir dogrulama sonucu uretir.</summary>
        /// <param name="tanim">Dogrulanan katalog satiri.</param>
        /// <param name="normalizeDeger">Tipine gore normalize edilmis yeni deger.</param>
        public static YazaDogrulamaSonucu Basarili(YazaAyarTanim tanim, string normalizeDeger)
        {
            return new YazaDogrulamaSonucu
            {
                Gecerli = true,
                Tanim = tanim,
                NormalizeDeger = normalizeDeger,
                HataKodu = null,
                HataMesaji = null
            };
        }

        /// <summary>Gecersiz bir dogrulama sonucu uretir.</summary>
        /// <param name="kod">Makine tarafindan islenebilir hata kodu.</param>
        /// <param name="mesaj">Kullaniciya gosterilecek nazik Turkce mesaj.</param>
        public static YazaDogrulamaSonucu Hata(string kod, string mesaj)
        {
            return new YazaDogrulamaSonucu
            {
                Gecerli = false,
                HataKodu = kod,
                HataMesaji = mesaj,
                Tanim = null,
                NormalizeDeger = null
            };
        }
    }
}
