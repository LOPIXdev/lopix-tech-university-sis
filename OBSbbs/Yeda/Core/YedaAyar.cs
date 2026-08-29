using System;
using System.Configuration;

namespace OBSbbs.Yeda.Core
{
    /// <summary>
    /// YEDA sidecar modulunun Web.config appSettings'ten okunan ayarlari.
    /// Tum degerler <see cref="Lazy{T}"/> ile bir kez okunur ve cache'lenir.
    /// Hicbir property exception firlatmaz; anahtar yoksa veya parse edilemezse
    /// varsayilan degere duser.
    /// <para>
    /// <b>Master kill switch:</b> <see cref="Aktif"/> false ise tum alt
    /// ozellikler (Telemetri/Ai/Notion) otomatik olarak false doner.
    /// </para>
    /// </summary>
    public static class YedaAyar
    {
        // --- Lazy okuyucular: her anahtar process omru boyunca yalnizca bir kez okunur ---

        private static readonly Lazy<bool> _aktif =
            new Lazy<bool>(() => BoolOku("Yeda.Enabled", false));

        private static readonly Lazy<bool> _telemetriAktif =
            new Lazy<bool>(() => BoolOku("Yeda.Telemetry.Enabled", false));

        private static readonly Lazy<bool> _aiAktif =
            new Lazy<bool>(() => BoolOku("Yeda.Ai.Enabled", false));

        private static readonly Lazy<bool> _notionAktif =
            new Lazy<bool>(() => BoolOku("Yeda.Notion.Enabled", false));

        private static readonly Lazy<string> _apiKey =
            new Lazy<string>(() => StringOku("Yeda.Ai.ApiKey", ""));

        private static readonly Lazy<string> _apiModel =
            new Lazy<string>(() => StringOku("Yeda.Ai.Model", "claude-sonnet-4-6"));

        private static readonly Lazy<string> _ragKlasoru =
            new Lazy<string>(() => StringOku("Yeda.Rag.Path", "~/Yeda/App_Data/Rag"));

        private static readonly Lazy<int> _maxBaglamKarakter =
            new Lazy<int>(() => IntOku("Yeda.Ai.MaxContextChars", 30000));

        private static readonly Lazy<string> _kapiSifresi =
            new Lazy<string>(() => StringOku("Yeda.Gate.Password", "***REDACTED-K06***"));

        private static readonly Lazy<int> _kapiMaxDeneme =
            new Lazy<int>(() => IntOku("Yeda.Gate.MaxAttempts", 5));

        // --- Genel ana anahtar (master kill switch) ---

        /// <summary>
        /// YEDA modulunun genel acik/kapali durumu ("Yeda.Enabled").
        /// false ise tum alt ozellikler de kapali kabul edilir.
        /// </summary>
        public static bool Aktif
        {
            get { return _aktif.Value; }
        }

        // --- Alt ozellikler: her biri master switch'e bagli ---

        /// <summary>
        /// Telemetri aktif mi ("Yeda.Telemetry.Enabled").
        /// <see cref="Aktif"/> false ise her zaman false doner.
        /// </summary>
        public static bool TelemetriAktif
        {
            get { return Aktif && _telemetriAktif.Value; }
        }

        /// <summary>
        /// AI ozelligi aktif mi ("Yeda.Ai.Enabled").
        /// <see cref="Aktif"/> false ise her zaman false doner.
        /// </summary>
        public static bool AiAktif
        {
            get { return Aktif && _aiAktif.Value; }
        }

        /// <summary>
        /// Notion entegrasyonu aktif mi ("Yeda.Notion.Enabled").
        /// <see cref="Aktif"/> false ise her zaman false doner.
        /// </summary>
        public static bool NotionAktif
        {
            get { return Aktif && _notionAktif.Value; }
        }

        // --- Deger ayarlari ---

        /// <summary>AI API anahtari ("Yeda.Ai.ApiKey"). Varsayilan bos.</summary>
        public static string ApiKey
        {
            get { return _apiKey.Value; }
        }

        /// <summary>AI model adi ("Yeda.Ai.Model"). Varsayilan "claude-sonnet-4-6".</summary>
        public static string ApiModel
        {
            get { return _apiModel.Value; }
        }

        /// <summary>RAG verilerinin bulundugu klasor ("Yeda.Rag.Path").</summary>
        public static string RagKlasoru
        {
            get { return _ragKlasoru.Value; }
        }

        /// <summary>AI baglami icin maksimum karakter sayisi ("Yeda.Ai.MaxContextChars").</summary>
        public static int MaxBaglamKarakter
        {
            get { return _maxBaglamKarakter.Value; }
        }

        /// <summary>
        /// Okuyucu panelinin demo kapi sifresi ("Yeda.Gate.Password").
        /// Varsayilan "***REDACTED-K06***". GERCEK BIR YETKI SINIRI DEGILDIR.
        /// </summary>
        public static string KapiSifresi
        {
            get { return _kapiSifresi.Value; }
        }

        /// <summary>
        /// Kapida izin verilen maksimum hatali deneme sayisi ("Yeda.Gate.MaxAttempts").
        /// Varsayilan 5.
        /// </summary>
        public static int KapiMaxDeneme
        {
            get { return _kapiMaxDeneme.Value; }
        }

        // --- Guvenli okuyucular: hicbiri exception firlatmaz ---

        private static bool BoolOku(string anahtar, bool varsayilan)
        {
            string ham = ConfigurationManager.AppSettings[anahtar];
            if (string.IsNullOrWhiteSpace(ham))
            {
                return varsayilan;
            }

            bool sonuc;
            return bool.TryParse(ham.Trim(), out sonuc) ? sonuc : varsayilan;
        }

        private static int IntOku(string anahtar, int varsayilan)
        {
            string ham = ConfigurationManager.AppSettings[anahtar];
            if (string.IsNullOrWhiteSpace(ham))
            {
                return varsayilan;
            }

            int sonuc;
            return int.TryParse(ham.Trim(), out sonuc) ? sonuc : varsayilan;
        }

        private static string StringOku(string anahtar, string varsayilan)
        {
            string ham = ConfigurationManager.AppSettings[anahtar];
            return ham == null ? varsayilan : ham;
        }
    }
}
