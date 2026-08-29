namespace OBSbbs.Yeda.Models
{
    /// <summary>
    /// Seans notundaki TEK bir islem maddesi. Notion'da iki seviyeli yerlesir:
    /// <see cref="Aciklama"/> ana madde, digerleri onun alt maddeleridir.
    ///
    /// AYRIM BILEREK YAPILMISTIR: <see cref="Aciklama"/> okuyucuya, teknik
    /// olmayan sade dille ne yapildigini anlatir; <see cref="TeknikDetay"/> ise
    /// backend tarafinda gercekte ne oldugunu tasir. Ikisi karistirilmaz.
    ///
    /// Salt POCO, tamamen RAM tabanlidir.
    /// </summary>
    public class IslemMaddesi
    {
        public IslemMaddesi()
        {
        }

        /// <summary>
        /// Kolaylik icin tam kurucu. <paramref name="kaynakReferans"/> opsiyoneldir.
        /// </summary>
        public IslemMaddesi(string aciklama, string teknikDetay, string kaynakReferans)
        {
            Aciklama = aciklama;
            TeknikDetay = teknikDetay;
            KaynakReferans = kaynakReferans;
        }

        /// <summary>
        /// Ana madde metni: sade, teknik olmayan dil.
        /// BOS ISE bu madde nota HIC yazilmaz (atlanir).
        /// </summary>
        public string Aciklama { get; set; }

        /// <summary>
        /// 1. alt madde: backend detayi (rota, HTTP metodu, sonuc vb.).
        /// ZORUNLUDUR; bos birakilirsa cevirici "(detay yok)" yazar.
        /// Notion'da monospace (code) gorunur.
        /// </summary>
        public string TeknikDetay { get; set; }

        /// <summary>
        /// 2. alt madde: egitim seti / faz referansi.
        /// OPSIYONELDIR; null veya bos ise ikinci alt madde HIC eklenmez.
        /// Notion'da italik gorunur.
        /// </summary>
        public string KaynakReferans { get; set; }
    }
}
