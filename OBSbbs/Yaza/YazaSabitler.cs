namespace OBSbbs.Yaza
{
    /// <summary>
    /// YAZA (Yildiz Akilli Yazilim Asistani) modulunun degismez sabitleri.
    /// <para>
    /// YAZA, whitelist + 3 kademeli onay ile GERCEK veritabanina yazan yapilandirma
    /// ajanidir. Bu sinif yalnizca YAZA katmani tarafindan kullanilir; ana cekirdege
    /// ve YEDA modulune dokunmaz.
    /// </para>
    /// <para>
    /// <b>3 kapi:</b> Oneri (durum degismez) -&gt; Sandbox (calisma-zamani override,
    /// DB yazma YOK) -&gt; Canli (gercek UPDATE, geri alinabilir).
    /// </para>
    /// </summary>
    public static class YazaSabitler
    {
        // -----------------------------------------------------------------
        // Session anahtarlari
        // -----------------------------------------------------------------

        /// <summary>Gateway (kapi) gecildi mi bilgisini tutan Session anahtari.</summary>
        public const string SESSION_YETKI = "YAZA_YETKI";

        /// <summary>Sandbox modunun aktif olup olmadigini tutan Session anahtari.</summary>
        public const string SESSION_SANDBOX = "YAZA_SANDBOX";

        /// <summary>
        /// Sandbox modundayken uygulanan gecici override degerlerini tutan Session
        /// anahtari. Icerik: <c>Dictionary&lt;string, string&gt;</c> (Anahtar -&gt; Deger).
        /// </summary>
        public const string SESSION_SANDBOX_DEGERLER = "YAZA_SANDBOX_DEGERLER";

        /// <summary>
        /// Uzerinde calisilan aktif islemin kodunu (YazaIslemGecmisi.IslemKodu, Guid)
        /// tutan Session anahtari.
        /// </summary>
        public const string SESSION_AKTIF_ISLEM = "YAZA_AKTIF_ISLEM";

        // -----------------------------------------------------------------
        // Panel / rota
        // -----------------------------------------------------------------

        /// <summary>YAZA konsolunun taban yolu.</summary>
        public const string PANEL_YOLU = "/yaza-konsol";

        // -----------------------------------------------------------------
        // Zamanlama
        // -----------------------------------------------------------------

        /// <summary>
        /// Canliya alinan bir degisiklik onaylanmazsa kac dakika sonra otomatik
        /// olarak geri alinacagi.
        /// </summary>
        public const int OTOMATIK_GERI_ALMA_DK = 10;

        /// <summary>
        /// Bir test (sandbox) oturumunun kac dakika sonra kendiliginden kapanacagi.
        /// Sure dolunca calisma-zamani override kalkar ve sistem canli degere doner.
        /// </summary>
        public const int SANDBOX_DAKIKA = 15;

        // -----------------------------------------------------------------
        // Durum sabitleri (YazaIslemGecmisi.Durum kolonu ile birebir eslesir)
        // -----------------------------------------------------------------

        /// <summary>Islem onerildi; sistem durumu henuz degismedi.</summary>
        public const string DURUM_ONERILDI = "Onerildi";

        /// <summary>Sandbox override aktif; veritabanina yazilmadi.</summary>
        public const string DURUM_SANDBOX = "SandboxAktif";

        /// <summary>Gercek UPDATE yapildi; henuz kalici onay bekliyor (geri alinabilir).</summary>
        public const string DURUM_CANLI = "Canli";

        /// <summary>Canli degisiklik kullanici tarafindan kalici olarak onaylandi.</summary>
        public const string DURUM_ONAYLANDI = "Onaylandi";

        /// <summary>Canli degisiklik kullanici tarafindan geri alindi.</summary>
        public const string DURUM_GERI_ALINDI = "GeriAlindi";

        /// <summary>Canli degisiklik onaylanmadigi icin sure asimindan otomatik geri alindi.</summary>
        public const string DURUM_OTO_GERI_ALINDI = "OtomatikGeriAlindi";

        /// <summary>Istek katalog/whitelist disinda kaldigi icin reddedildi.</summary>
        public const string DURUM_REDDEDILDI = "Reddedildi";
    }
}
