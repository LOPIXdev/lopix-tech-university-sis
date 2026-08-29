namespace OBSbbs.Yeda.Core
{
    /// <summary>
    /// YEDA sidecar modulu icin degismez sabitler.
    /// Ana cekirdege dokunmaz; yalnizca YEDA katmani tarafindan kullanilir.
    /// </summary>
    public static class YedaSabitler
    {
        /// <summary>Telemetri halka tamponunun (ring buffer) boyutu.</summary>
        public const int TelemetryBufferBoyutu = 20;

        /// <summary>YEDA oturum kimliginin session anahtari.</summary>
        public const string SessionAnahtari = "YEDA_SESSION_ID";

        /// <summary>Simule edilen rolun tutuldugu session anahtari.</summary>
        public const string SessionRolAnahtari = "YEDA_SIMULE_ROL";

        /// <summary>Okuyucu paneli kapisinin acik olup olmadigini tutan session anahtari.</summary>
        public const string SessionKapiAnahtari = "YEDA_KAPI_ACIK";

        /// <summary>Kapida yapilan hatali deneme sayisini tutan session anahtari.</summary>
        public const string SessionKapiDenemeAnahtari = "YEDA_KAPI_DENEME";

        /// <summary>
        /// RolSec sirasinda kullanici henuz giris yapmamissa secilen rolun
        /// gecici olarak tutuldugu anahtar. DIKKAT: bu bir SESSION degil,
        /// bir COOKIE anahtaridir. GEREKCE: HesapController.Giris basarili
        /// girişte Session.Clear() cagirir (OturumKimliginiYenile); Session'a
        /// yazilan her sey login sirasinda silinir, cookie bundan etkilenmez.
        /// </summary>
        public const string CerezBekleyenRolAnahtari = "YEDA_BEKLEYEN_ROL";

        /// <summary>Istek suresi olcumu icin HttpContext.Items anahtari.</summary>
        public const string HttpContextStopwatchAnahtari = "YEDA_SW";

        /// <summary>Loglama/telemetride maskelenmesi gereken hassas alan adlari.</summary>
        public static readonly string[] MaskelenecekAlanlar =
            { "sifre", "parola", "password", "pwd", "token", "apikey", "secret" };

        /// <summary>Telemetri disinda tutulacak controller adlari.</summary>
        public static readonly string[] TelemetriDisiControllerlar =
            { "Yeda", "YedaGateway" };
    }
}
