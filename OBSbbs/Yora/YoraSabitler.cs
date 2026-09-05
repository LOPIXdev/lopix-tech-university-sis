namespace OBSbbs.Yora
{
    /// <summary>
    /// YORA (Yuk Orkestrasyon ve Raporlama Ajani) sidecar modulunun degismez
    /// sabitleri. Bu sinif yalnizca YORA katmani tarafindan kullanilir; ana
    /// cekirdege ve YEDA/YAZA modullerine dokunmaz.
    /// </summary>
    public static class YoraSabitler
    {
        // -----------------------------------------------------------------
        // Log onekleri
        // -----------------------------------------------------------------

        /// <summary>Genel YORA log oneki.</summary>
        public const string LOG_ONEKI = "[YORA]";

        /// <summary>Simulasyon/yuk uretim yolu log oneki.</summary>
        public const string LOG_ONEKI_SIM = "[YORA][SIM]";

        /// <summary>AI spikerlik/raporlama log oneki.</summary>
        public const string LOG_ONEKI_AI = "[YORA][AI]";

        // -----------------------------------------------------------------
        // RAM telemetri tamponu
        // -----------------------------------------------------------------

        /// <summary>RAM icindeki telemetri halka tamponunun (ring buffer) boyutu.</summary>
        public const int TelemetriTamponBoyutu = 2000;

        /// <summary>
        /// YoraLogServisi'nin RAM kuyrugunun ust siniri. Asilirsa en eski kayit
        /// FIFO olarak dusurulur ve dusurulen kayit sayaci artar (bkz.
        /// Services/YoraLogServisi.cs, YoraLogServisi.DusurulenKayitSayisi).
        /// </summary>
        public const int LogKuyrukBoyutu = 5000;

        // -----------------------------------------------------------------
        // SignalR
        // -----------------------------------------------------------------

        /// <summary>Tek YORA hub'inin adi.</summary>
        public const string HUB_ADI = "yoraHub";

        /// <summary>Operator ekraninin abone oldugu SignalR grubu.</summary>
        public const string GRUP_OPERATOR = "YoraOperatorGrubu";

        /// <summary>Kumanda panelinin abone oldugu SignalR grubu.</summary>
        public const string GRUP_KUMANDA = "YoraKumandaGrubu";

        // -----------------------------------------------------------------
        // Golge tablo adlari (ham SQL'de string birlestirme YERINE kullanilir)
        // -----------------------------------------------------------------

        /// <summary>Kosu ozeti/basligi golge tablosu.</summary>
        public const string TABLO_KOSU = "YoraSimKosu";

        /// <summary>Kosu sirasinda uretilen olaylarin golge tablosu.</summary>
        public const string TABLO_OLAY = "YoraSimOlay";

        /// <summary>Kosunun olcumlenen metriklerinin golge tablosu.</summary>
        public const string TABLO_METRIK = "YoraSimMetrik";

        /// <summary>Simule edilen sanal kullanicilarin golge tablosu.</summary>
        public const string TABLO_SANAL_KULLANICI = "YoraSimSanalKullanici";

        /// <summary>Kosu baslangic/bitis denetim kaydinin gittigi golge tablosu.</summary>
        public const string TABLO_KOSU_LOG = "YoraKosuLoglari";

        // -----------------------------------------------------------------
        // FFB1 golge sema tablo adlari (Yora/Sql/FFB1_YoraGolgeSema.sql).
        // Bu 7 tablo EDMX'e eklenmez; erisim daima bu sabitler uzerinden
        // ham parametreli SQL / SqlBulkCopy ile yapilir (YazaAyar deseni).
        // -----------------------------------------------------------------

        /// <summary>Golge ders katalogu.</summary>
        public const string TABLO_SIM_DERSLER = "YoraSimDersler";

        /// <summary>Golge ogrenci katalogu.</summary>
        public const string TABLO_SIM_OGRENCILER = "YoraSimOgrenciler";

        /// <summary>Golge ders saatleri (cakisma kontrolu icin).</summary>
        public const string TABLO_SIM_DERS_SAATLERI = "YoraSimDersSaatleri";

        /// <summary>Kosu sirasinda uretilen golge ders secimleri.</summary>
        public const string TABLO_SIM_SECIMLERI = "YoraSimSecimleri";

        /// <summary>Simulasyon kosularinin kunye tablosu.</summary>
        public const string TABLO_KOSULARI = "YoraKosulari";

        /// <summary>Zaman serisi telemetri ornekleri.</summary>
        public const string TABLO_METRIK_ORNEKLERI = "YoraMetrikOrnekleri";

        /// <summary>
        /// Golge dunyada kullanilan sanal simulasyon donemi kimligi. Gercek
        /// Donemler tablosundaki hicbir DonemID (daima pozitif IDENTITY) ile
        /// cakismasin diye negatif secilmistir. YoraSimSecimleri.DonemID
        /// kolonuna DAIMA bu deger yazilir, gercek donem ID'si ASLA yazilmaz.
        /// </summary>
        public const int SANAL_SIM_DONEM_ID = -1;

        // -----------------------------------------------------------------
        // Kosu durumu sabit metinleri
        // -----------------------------------------------------------------

        /// <summary>Kosu tanimlandi, henuz baslamadi.</summary>
        public const string DURUM_HAZIR = "Hazir";

        /// <summary>Kosu su anda calisiyor.</summary>
        public const string DURUM_CALISIYOR = "Calisiyor";

        /// <summary>Kosu operator tarafindan durduruldu.</summary>
        public const string DURUM_DURDURULDU = "Durduruldu";

        /// <summary>Kosu basariyla tamamlandi.</summary>
        public const string DURUM_TAMAMLANDI = "Tamamlandi";

        /// <summary>Kosu beklenmeyen bir hata nedeniyle sonlandi.</summary>
        public const string DURUM_HATA = "Hata";
    }
}
