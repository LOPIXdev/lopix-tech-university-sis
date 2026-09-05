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
