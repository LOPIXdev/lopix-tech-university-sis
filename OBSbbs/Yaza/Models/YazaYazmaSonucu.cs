namespace OBSbbs.Yaza.Models
{
    /// <summary>
    /// <see cref="OBSbbs.Yaza.Core.YazaBridge.Yaz(string, string)"/> cagrisinin sonucu.
    /// <para>
    /// <b>Neden EskiDeger burada?</b> Geri alma yigininin (Kapi 3) tek gercek
    /// kaynagi budur. Deger, yazma isleminin ACILDIGI TRANSACTION ICINDE,
    /// UPDATE'ten hemen once okunur; boylece "geri alinacak deger" ile "uzerine
    /// yazilan deger" arasinda yaris kosulu olusamaz. Cagiran bu alani
    /// <c>YazaIslemGecmisi.EskiDeger</c>'e yazmakla yukumludur.
    /// </para>
    /// <para>
    /// <see cref="YazaBridge"/> sozlesmesi geregi bu tip hicbir zaman null
    /// donmez ve exception yerine <see cref="Basarili"/> = false +
    /// <see cref="HataMesaji"/> ile hata bildirir.
    /// </para>
    /// </summary>
    public class YazaYazmaSonucu
    {
        /// <summary>Yazma islemi eksiksiz tamamlandi (commit edildi) mi?</summary>
        public bool Basarili { get; set; }

        /// <summary>
        /// Yazmadan ONCE okunan deger; geri almanin (rollback) kaynagidir.
        /// Islem basarisizsa null olabilir.
        /// </summary>
        public string EskiDeger { get; set; }

        /// <summary>Yazilan (katalog dogrulamasindan gecmis, normalize) yeni deger.</summary>
        public string YeniDeger { get; set; }

        /// <summary>
        /// Basarisizsa kullaniciya gosterilecek nazik Turkce mesaj; aksi halde null.
        /// </summary>
        public string HataMesaji { get; set; }

        /// <summary>UPDATE'ten etkilenen satir sayisi; basarisizsa 0.</summary>
        public int EtkilenenSatir { get; set; }

        // -----------------------------------------------------------------
        // Fabrika metotlari
        // -----------------------------------------------------------------

        /// <summary>Basarisiz bir yazma sonucu uretir.</summary>
        /// <param name="mesaj">Kullaniciya gosterilecek nazik Turkce mesaj.</param>
        public static YazaYazmaSonucu Hata(string mesaj)
        {
            return new YazaYazmaSonucu
            {
                Basarili = false,
                HataMesaji = mesaj,
                EtkilenenSatir = 0
            };
        }

        /// <summary>Basarili bir yazma sonucu uretir.</summary>
        /// <param name="eskiDeger">Transaction icinde, UPDATE'ten once okunan deger.</param>
        /// <param name="yeniDeger">Yazilan normalize deger.</param>
        /// <param name="etkilenenSatir">UPDATE'ten etkilenen satir sayisi.</param>
        public static YazaYazmaSonucu Tamam(string eskiDeger, string yeniDeger, int etkilenenSatir)
        {
            return new YazaYazmaSonucu
            {
                Basarili = true,
                EskiDeger = eskiDeger,
                YeniDeger = yeniDeger,
                EtkilenenSatir = etkilenenSatir,
                HataMesaji = null
            };
        }
    }
}
