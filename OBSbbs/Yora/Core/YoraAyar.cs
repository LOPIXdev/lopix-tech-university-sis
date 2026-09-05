using System;
using System.Configuration;

namespace OBSbbs.Yora.Core
{
    /// <summary>
    /// YORA sidecar modulunun Web.config appSettings'ten okunan ayarlari.
    /// Tum degerler <see cref="Lazy{T}"/> ile bir kez okunur ve cache'lenir.
    /// Hicbir property exception firlatmaz; anahtar yoksa, bossa veya parse
    /// edilemezse guvenli varsayilana duser.
    /// <para>
    /// <b>Master kill switch:</b> <see cref="Aktif"/> false ise YORA'ya
    /// baglanan tum caginlar (SignalR hub map etme, yuk uretimi, AI cagrisi
    /// vb.) hic calismamalidir. Diger property'ler <see cref="Aktif"/> false
    /// iken de okunabilir degerler dondurur; bu deger tek basina "yap/yapma"
    /// kararini vermez, cagiran kod her zaman once <see cref="Aktif"/>'i
    /// kontrol etmelidir.
    /// </para>
    /// <para>
    /// YORA kendi API anahtari yonetimini KURMAZ; AI saglayici anahtari icin
    /// YEDA'nin mevcut <c>YedaAyar.ApiKey</c> okumasi kullanilir.
    /// </para>
    /// </summary>
    public static class YoraAyar
    {
        // --- Sinir degerleri ---

        private const int TickHzAlt = 1;
        private const int TickHzUst = 10;
        private const int TickHzVarsayilan = 4;

        private const int MaksimumEszamanliAlt = 1;
        private const int MaksimumEszamanliUst = 1000;
        private const int MaksimumEszamanliVarsayilan = 550;

        private const int CanliPencereSnVarsayilan = 3;

        // --- Lazy okuyucular: her anahtar process omru boyunca yalnizca bir kez okunur ---

        private static readonly Lazy<bool> _aktif =
            new Lazy<bool>(() => BoolOku("Yora.Enabled", false));

        private static readonly Lazy<int> _tickHz =
            new Lazy<int>(() => IntOkuSinirli("Yora.SignalR.TickHz", TickHzVarsayilan, TickHzAlt, TickHzUst));

        private static readonly Lazy<int> _maksimumEszamanli =
            new Lazy<int>(() => IntOkuSinirli("Yora.MaksimumEszamanli", MaksimumEszamanliVarsayilan, MaksimumEszamanliAlt, MaksimumEszamanliUst));

        private static readonly Lazy<bool> _aiAktif =
            new Lazy<bool>(() => BoolOku("Yora.Ai.Enabled", false));

        private static readonly Lazy<string> _canliModel =
            new Lazy<string>(() => StringOku("Yora.Ai.CanliModel", string.Empty).Trim());

        private static readonly Lazy<string> _raporModel =
            new Lazy<string>(() => StringOku("Yora.Ai.RaporModel", string.Empty).Trim());

        private static readonly Lazy<int> _canliPencereSn =
            new Lazy<int>(() => IntOku("Yora.Ai.CanliPencereSn", CanliPencereSnVarsayilan));

        private static readonly Lazy<string> _kumandaToken =
            new Lazy<string>(() => StringOku("Yora.Kumanda.Token", string.Empty).Trim());

        private static readonly Lazy<string> _notionBaslik =
            new Lazy<string>(() => NotionBaslikOku());

        // --- Genel ana anahtar (master kill switch) ---

        /// <summary>
        /// YORA modulunun genel acik/kapali durumu ("Yora.Enabled").
        /// false ise cagiran taraf HICBIR YORA islemi yapmamalidir (hub map
        /// etme, yuk uretimi, AI cagrisi dahil).
        /// </summary>
        public static bool Aktif
        {
            get { return _aktif.Value; }
        }

        // --- Deger ayarlari ---

        /// <summary>
        /// SignalR yayin frekansi, Hz ("Yora.SignalR.TickHz"). 1-10 arasina
        /// sinirlanir; sinir disi veya parse edilemeyen deger varsayilan 4'e duser.
        /// </summary>
        public static int TickHz
        {
            get { return _tickHz.Value; }
        }

        /// <summary>
        /// Yuk simulasyonunda izin verilen ust eszamanlilik siniri
        /// ("Yora.MaksimumEszamanli"). 1-1000 arasina sinirlanir; sinir disi
        /// veya parse edilemeyen deger varsayilan 550'ye duser.
        /// </summary>
        public static int MaksimumEszamanli
        {
            get { return _maksimumEszamanli.Value; }
        }

        /// <summary>
        /// AI spikerlik/raporlama ozelligi aktif mi ("Yora.Ai.Enabled").
        /// <see cref="Aktif"/> false ise her zaman false doner.
        /// </summary>
        public static bool AiAktif
        {
            get { return Aktif && _aiAktif.Value; }
        }

        /// <summary>Canli spikerin kullanacagi hizli AI model adi ("Yora.Ai.CanliModel").</summary>
        public static string CanliModel
        {
            get { return _canliModel.Value; }
        }

        /// <summary>Kapanis raporunun kullanacagi guclu AI model adi ("Yora.Ai.RaporModel").</summary>
        public static string RaporModel
        {
            get { return _raporModel.Value; }
        }

        /// <summary>
        /// Canli spikerin biriken metrikleri ozetleyip tek cagri yaptigi
        /// pencere suresi, saniye ("Yora.Ai.CanliPencereSn"). Varsayilan 3.
        /// </summary>
        public static int CanliPencereSn
        {
            get { return _canliPencereSn.Value; }
        }

        /// <summary>Jüri kumanda paneli yetkilendirme token'i ("Yora.Kumanda.Token").</summary>
        public static string KumandaToken
        {
            get { return _kumandaToken.Value; }
        }

        /// <summary>
        /// Kapanis raporunun yazilacagi Notion sayfasindaki hedef baslik
        /// ("Yora.Notion.Baslik"). Varsayilan "YORA TEST RAPORLARI".
        /// </summary>
        public static string NotionBaslik
        {
            get { return _notionBaslik.Value; }
        }

        // --- Ozel okuyucular ---

        private const string VarsayilanNotionBaslik = "YORA TEST RAPORLARI";

        private static string NotionBaslikOku()
        {
            string ham = StringOku("Yora.Notion.Baslik", VarsayilanNotionBaslik);
            return string.IsNullOrWhiteSpace(ham) ? VarsayilanNotionBaslik : ham.Trim();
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

        private static int IntOkuSinirli(string anahtar, int varsayilan, int altSinir, int ustSinir)
        {
            int deger = IntOku(anahtar, varsayilan);
            if (deger < altSinir || deger > ustSinir)
            {
                return varsayilan;
            }

            return deger;
        }

        private static string StringOku(string anahtar, string varsayilan)
        {
            string ham = ConfigurationManager.AppSettings[anahtar];
            return ham == null ? varsayilan : ham;
        }
    }
}
