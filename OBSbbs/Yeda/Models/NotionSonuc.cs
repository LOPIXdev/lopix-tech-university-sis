namespace OBSbbs.Yeda.Models
{
    /// <summary>
    /// Bir Notion yazma islemenin sonucu.
    ///
    /// SOZLESME: Notion katmanindan ASLA exception disari cikmaz; her hata
    /// <see cref="Basarili"/> = false olan bir NotionSonuc'a donusur.
    /// Salt POCO, tamamen RAM tabanlidir.
    /// </summary>
    public class NotionSonuc
    {
        public NotionSonuc()
        {
            HataTipi = HataYok;
        }

        // --- HataTipi icin gecerli degerler ---

        /// <summary>Hata yok.</summary>
        public const string HataYok = "yok";

        /// <summary>Ayar eksik/kapali (token, sayfa ID, NotionAktif). RETRY EDILMEZ.</summary>
        public const string HataYapilandirma = "yapilandirma";

        /// <summary>Aga erisilemedi veya istek zaman asimina ugradi.</summary>
        public const string HataAg = "ag";

        /// <summary>Token gecersiz (401) veya integration sayfaya bagli degil (403).</summary>
        public const string HataYetki = "yetki";

        /// <summary>Sayfa/blok bulunamadi (404).</summary>
        public const string HataBulunamadi = "bulunamadi";

        /// <summary>Notion tarafinda hata, kota (429) veya reddedilen blok formati (400).</summary>
        public const string HataApi = "api";

        /// <summary>Islem basarili mi?</summary>
        public bool Basarili { get; set; }

        /// <summary>
        /// Hata sinifi: "yok", "yapilandirma", "ag", "yetki", "bulunamadi", "api".
        /// </summary>
        public string HataTipi { get; set; }

        /// <summary>
        /// Kullaniciya gosterilebilir hata aciklamasi.
        /// DIKKAT: buraya token veya ham yanit govdesi YAZILMAZ.
        /// </summary>
        public string HataMesaji { get; set; }

        /// <summary>
        /// Bloklarin altina eklendigi hedef blogun (baslik/toggle) ID'si.
        /// Hedef bulunamadan hata olustuysa null olabilir.
        /// </summary>
        public string HedefBlokId { get; set; }

        /// <summary>Notion'a gercekten eklenen blok sayisi.</summary>
        public int EklenenBlokSayisi { get; set; }

        /// <summary>Islemin toplam suresi (ms).</summary>
        public long SureMs { get; set; }
    }
}
