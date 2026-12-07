using System;
using System.Configuration;
using OBSbbs.Helpers;
using System.Diagnostics;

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
            new Lazy<string>(() => ApiKeyOku());

        private static readonly Lazy<string> _apiModel =
            new Lazy<string>(() => StringOku("Yeda.Ai.Model", "claude-sonnet-4-6"));

        private static readonly Lazy<string> _aiSaglayici =
            new Lazy<string>(() => SaglayiciOku());

        private static readonly Lazy<string> _ragKlasoru =
            new Lazy<string>(() => StringOku("Yeda.Rag.Path", "~/Yeda/App_Data/Rag"));

        private static readonly Lazy<int> _maxBaglamKarakter =
            new Lazy<int>(() => IntOku("Yeda.Ai.MaxContextChars", 30000));

        private static readonly Lazy<string> _notionToken =
            new Lazy<string>(() => NotionTokenOku());

        private static readonly Lazy<string> _notionSayfaId =
            new Lazy<string>(() => GizliAyar.Temizle(StringOku("Yeda.Notion.PageId", string.Empty)));

        private static readonly Lazy<string> _notionBaslik =
            new Lazy<string>(() => NotionBaslikOku());

        private static readonly Lazy<string> _kapiSifresi =
            new Lazy<string>(() => GizliAyar.Temizle(StringOku("Yeda.Gate.Password", string.Empty)));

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

        /// <summary>
        /// AI API anahtari. ONCE "YEDA_AI_KEY" ORTAM DEGISKENI okunur,
        /// bos ise Web.config "Yeda.Ai.ApiKey" anahtarina duser.
        /// GEREKCE: anahtar repoya sizmasin; gelistirici makinesinde ve
        /// sunucuda ortam degiskeni kullanilir, Web.config bos kalir.
        /// </summary>
        public static string ApiKey
        {
            get { return _apiKey.Value; }
        }

        /// <summary>AI model adi ("Yeda.Ai.Model"). Varsayilan "claude-sonnet-4-6".</summary>
        public static string ApiModel
        {
            get { return _apiModel.Value; }
        }

        /// <summary>
        /// Kullanilacak AI saglayicisi ("Yeda.Ai.Provider").
        /// Gecerli degerler: "gemini", "anthropic". Taninmayan bir deger
        /// yazilirsa sessizce "gemini"ye duser (Trace'e uyari yazilir).
        /// </summary>
        public static string AiSaglayici
        {
            get { return _aiSaglayici.Value; }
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
        /// Notion entegrasyon token'i. ONCE "YEDA_NOTION_TOKEN" ORTAM DEGISKENI
        /// okunur, bos ise Web.config "Yeda.Notion.Token" anahtarina duser.
        /// GEREKCE: token repoya sizmasin; AI anahtari ile ayni desen kullanilir.
        /// DIKKAT: bu deger ASLA loglanmaz.
        /// </summary>
        public static string NotionToken
        {
            get { return _notionToken.Value; }
        }

        /// <summary>
        /// Bloklarin yazilacagi Notion sayfasinin ID'si ("Yeda.Notion.PageId").
        /// Varsayilan bos; bos ise Notion cagrilari "yapilandirma" hatasi doner.
        /// </summary>
        public static string NotionSayfaId
        {
            get { return _notionSayfaId.Value; }
        }

        /// <summary>
        /// Notion sayfasinda aranacak hedef baslik metni
        /// ("Yeda.Notion.HeadingText"). Varsayilan "YEDA NOTLARI".
        /// Bu baslik bulunamazsa sayfanin sonunda yeniden olusturulur.
        /// </summary>
        public static string NotionBaslik
        {
            get { return _notionBaslik.Value; }
        }

        /// <summary>
        /// Okuyucu panelinin demo kapi sifresi ("Yeda.Gate.Password").
        /// Gomulu varsayilan YOKTUR: anahtar yoksa, bossa veya redaksiyon isareti
        /// iceriyorsa bos doner ve kapi hicbir sifreyi kabul etmez
        /// (bkz. <see cref="KapiYapilandirildi"/>). GERCEK BIR YETKI SINIRI DEGILDIR.
        /// </summary>
        public static string KapiSifresi
        {
            get { return _kapiSifresi.Value; }
        }

        /// <summary>
        /// Kapi sifresi gecerli bicimde yapilandirilmis mi? false ise kapi
        /// fail-closed calisir: bos girdi dahil hicbir sifre kabul edilmez.
        /// </summary>
        public static bool KapiYapilandirildi
        {
            get { return _kapiSifresi.Value.Length > 0; }
        }

        /// <summary>
        /// Kapida izin verilen maksimum hatali deneme sayisi ("Yeda.Gate.MaxAttempts").
        /// Varsayilan 5.
        /// </summary>
        public static int KapiMaxDeneme
        {
            get { return _kapiMaxDeneme.Value; }
        }

        // --- Ozel okuyucular ---

        /// <summary>Taninan saglayici adlari. Baska bir deger varsayilana duser.</summary>
        private static readonly string[] GecerliSaglayicilar = { "gemini", "anthropic" };

        private const string VarsayilanSaglayici = "gemini";

        /// <summary>
        /// API anahtarini once ortam degiskeninden, sonra Web.config'ten okur.
        /// Ortam degiskeni okumasi kisitli guven ortamlarinda exception atabilir;
        /// bu durumda sessizce Web.config'e dusulur.
        /// DIKKAT: anahtarin kendisi ASLA loglanmaz.
        /// </summary>
        private static string ApiKeyOku()
        {
            try
            {
                string ortam = Environment.GetEnvironmentVariable("YEDA_AI_KEY");
                if (GizliAyar.GecerliMi(ortam))
                {
                    return ortam.Trim();
                }
            }
            catch (Exception ex)
            {
                // Anahtarin DEGERI degil, yalnizca okunamadigi bilgisi loglanir.
                Trace.TraceWarning("[YEDA] YEDA_AI_KEY ortam degiskeni okunamadi, Web.config'e dusuluyor: " + ex.Message);
            }

            return GizliAyar.Temizle(StringOku("Yeda.Ai.ApiKey", string.Empty));
        }

        /// <summary>Notion baslik ayari bos birakilirsa kullanilacak deger.</summary>
        private const string VarsayilanNotionBaslik = "YEDA NOTLARI";

        /// <summary>
        /// Notion token'ini once ortam degiskeninden, sonra Web.config'ten okur.
        /// <see cref="ApiKeyOku"/> ile ayni sozlesme: exception firlatmaz ve
        /// token'in DEGERI hicbir kosulda loglanmaz.
        /// </summary>
        private static string NotionTokenOku()
        {
            try
            {
                string ortam = Environment.GetEnvironmentVariable("YEDA_NOTION_TOKEN");
                if (GizliAyar.GecerliMi(ortam))
                {
                    return ortam.Trim();
                }
            }
            catch (Exception ex)
            {
                // Token'in DEGERI degil, yalnizca okunamadigi bilgisi loglanir.
                Trace.TraceWarning("[YEDA] YEDA_NOTION_TOKEN ortam degiskeni okunamadi, Web.config'e dusuluyor: " + ex.Message);
            }

            return GizliAyar.Temizle(StringOku("Yeda.Notion.Token", string.Empty));
        }

        /// <summary>
        /// Hedef baslik metnini okur. Anahtar yoksa VEYA bos/bosluk ise
        /// varsayilana duser; bos baslik ile arama yapmak anlamsizdir.
        /// </summary>
        private static string NotionBaslikOku()
        {
            string ham = StringOku("Yeda.Notion.HeadingText", VarsayilanNotionBaslik);
            return string.IsNullOrWhiteSpace(ham) ? VarsayilanNotionBaslik : ham.Trim();
        }

        /// <summary>
        /// Saglayici adini okur ve dogrular. Taninmayan deger -> "gemini".
        /// </summary>
        private static string SaglayiciOku()
        {
            string ham = StringOku("Yeda.Ai.Provider", VarsayilanSaglayici);

            if (string.IsNullOrWhiteSpace(ham))
            {
                return VarsayilanSaglayici;
            }

            string temiz = ham.Trim().ToLowerInvariant();

            for (int i = 0; i < GecerliSaglayicilar.Length; i++)
            {
                if (string.Equals(temiz, GecerliSaglayicilar[i], StringComparison.Ordinal))
                {
                    return temiz;
                }
            }

            Trace.TraceWarning("[YEDA] Taninmayan Yeda.Ai.Provider degeri '" + temiz +
                "', varsayilana dusuluyor: " + VarsayilanSaglayici);
            return VarsayilanSaglayici;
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
