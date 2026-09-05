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

        private const int MaksimumDbEszamanliAlt = 1;
        private const int MaksimumDbEszamanliUst = 400;
        private const int MaksimumDbEszamanliVarsayilan = 120;

        private const int RampaSuresiSnAlt = 1;
        private const int RampaSuresiSnUst = 120;
        private const int RampaSuresiSnVarsayilan = 5;

        private const int DurmaToleransSnAlt = 1;
        private const int DurmaToleransSnUst = 120;
        private const int DurmaToleransSnVarsayilan = 5;

        private const int DusunmeMsAlt = 0;
        private const int DusunmeMsUst = 60000;
        private const int DusunmeAltMsVarsayilan = 200;
        private const int DusunmeUstMsVarsayilan = 1200;

        private const int CanliPencereSnVarsayilan = 3;

        private const int TickBasinaMaksLogAlt = 10;
        private const int TickBasinaMaksLogUst = 500;
        private const int TickBasinaMaksLogVarsayilan = 60;

        private const int YarisKatilimciAlt = 2;
        private const int YarisKatilimciUst = 10;
        private const int YarisKatilimciVarsayilan = 2;

        // --- Lazy okuyucular: her anahtar process omru boyunca yalnizca bir kez okunur ---

        private static readonly Lazy<bool> _aktif =
            new Lazy<bool>(() => BoolOku("Yora.Enabled", false));

        private static readonly Lazy<int> _tickHz =
            new Lazy<int>(() => IntOkuSinirli("Yora.SignalR.TickHz", TickHzVarsayilan, TickHzAlt, TickHzUst));

        private static readonly Lazy<int> _maksimumEszamanli =
            new Lazy<int>(() => IntOkuSinirli("Yora.MaksimumEszamanli", MaksimumEszamanliVarsayilan, MaksimumEszamanliAlt, MaksimumEszamanliUst));

        private static readonly Lazy<int> _maksimumDbEszamanli =
            new Lazy<int>(() => IntOkuSinirli("Yora.MaksimumDbEszamanli", MaksimumDbEszamanliVarsayilan, MaksimumDbEszamanliAlt, MaksimumDbEszamanliUst));

        private static readonly Lazy<int> _rampaSuresiSn =
            new Lazy<int>(() => IntOkuSinirli("Yora.RampaSuresiSn", RampaSuresiSnVarsayilan, RampaSuresiSnAlt, RampaSuresiSnUst));

        private static readonly Lazy<int> _durmaToleransSn =
            new Lazy<int>(() => IntOkuSinirli("Yora.DurmaToleransSn", DurmaToleransSnVarsayilan, DurmaToleransSnAlt, DurmaToleransSnUst));

        private static readonly Lazy<int> _dusunmeAltMs =
            new Lazy<int>(() => IntOkuSinirli("Yora.DusunmeSuresiAltMs", DusunmeAltMsVarsayilan, DusunmeMsAlt, DusunmeMsUst));

        private static readonly Lazy<int> _dusunmeUstMs =
            new Lazy<int>(() => IntOkuSinirli("Yora.DusunmeSuresiUstMs", DusunmeUstMsVarsayilan, DusunmeMsAlt, DusunmeMsUst));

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

        private static readonly Lazy<int> _tickBasinaMaksLog =
            new Lazy<int>(() => IntOkuSinirli("Yora.TickBasinaMaksLog", TickBasinaMaksLogVarsayilan, TickBasinaMaksLogAlt, TickBasinaMaksLogUst));

        private static readonly Lazy<int> _yarisKatilimciSayisi =
            new Lazy<int>(() => IntOkuSinirli("Yora.YarisKatilimciSayisi", YarisKatilimciVarsayilan, YarisKatilimciAlt, YarisKatilimciUst));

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
        /// DB KAPISININ kapasitesi: ayni anda <c>YoraSimSecimServisi</c> uzerinden
        /// veritabanina giren EN FAZLA islem sayisi ("Yora.MaksimumDbEszamanli").
        /// 1-400 arasina sinirlanir; sinir disi veya parse edilemeyen deger
        /// varsayilan 120'ye duser.
        /// <para>
        /// <b>Bu <see cref="MaksimumEszamanli"/> DEGILDIR.</b> Sanal kullanici
        /// sayisi (Katman 1) bu degerin cok ustunde olabilir; fazlalik kapinin
        /// onunde kuyruga girer ve kuyruk derinligi OLCULEBILIR bir metrik olur.
        /// </para>
        /// <para>
        /// <b>UYARI — pool size baglantisi:</b> bu deger connectionString'deki
        /// <c>Max Pool Size</c> degerinin (su an 500) ALTINDA kalmalidir; aksi
        /// halde kapidan gecen islemler ADO.NET havuzunda "Timeout expired"
        /// alir ve bu, sistemin yuk davranisi degil BIZIM mimarimizin hatasi
        /// olur. <see cref="YoraAyar"/> connectionString'i OKUMAZ, dolayisiyla
        /// bu kontrolu YAPAMAZ; ust sinirin 400'de tutulmasinin sebebi budur.
        /// Max Pool Size dusurulurse bu deger de ELLE dusurulmelidir.
        /// </para>
        /// </summary>
        public static int MaksimumDbEszamanli
        {
            get { return _maksimumDbEszamanli.Value; }
        }

        /// <summary>
        /// Yuk ureticinin hedef eszamanliliga DOGRUSAL olarak cikma suresi,
        /// saniye ("Yora.RampaSuresiSn"). 1-120 arasina sinirlanir; sinir disi
        /// veya parse edilemeyen deger varsayilan 5'e duser.
        /// <para>
        /// Rampa olmadan yuzlerce Task ayni anda acilir ve ThreadPool starvation
        /// olusur; olculen sureler o anda GERCEGI degil kuyruklanma gecikmesini
        /// gosterir (Bolum 6 ihlali).
        /// </para>
        /// </summary>
        public static int RampaSuresiSn
        {
            get { return _rampaSuresiSn.Value; }
        }

        /// <summary>
        /// Motor durdurulduktan sonra sanal kullanici gorevlerinin sonlanmasi
        /// icin taninan sure, saniye ("Yora.DurmaToleransSn"). 1-120 arasina
        /// sinirlanir; sinir disi veya parse edilemeyen deger varsayilan 5'e duser.
        /// <para>
        /// Sure dolunca gorevler ZORLA OLDURULMEZ (Thread.Abort YASAK); yalnizca
        /// sonlanmayan gorev sayisi olculur ve rapora yazilir.
        /// </para>
        /// </summary>
        public static int DurmaToleransSn
        {
            get { return _durmaToleransSn.Value; }
        }

        /// <summary>
        /// Sanal kullanicinin iki islem arasinda bekledigi "dusunme suresi"
        /// ALT siniri, milisaniye ("Yora.DusunmeSuresiAltMs"). 0-60000 arasina
        /// sinirlanir; varsayilan 200.
        /// </summary>
        public static int DusunmeAltMs
        {
            get { return _dusunmeAltMs.Value; }
        }

        /// <summary>
        /// Sanal kullanicinin iki islem arasinda bekledigi "dusunme suresi"
        /// UST siniri, milisaniye ("Yora.DusunmeSuresiUstMs"). 0-60000 arasina
        /// sinirlanir; varsayilan 1200. Alt sinirdan kucuk verilirse cagiran
        /// taraf alt sinira yukseltir.
        /// </summary>
        public static int DusunmeUstMs
        {
            get { return _dusunmeUstMs.Value; }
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

        /// <summary>
        /// Tek bir SignalR tick'inde (bkz. <see cref="TickHz"/>) istemciye
        /// TAM olarak gonderilecek EN FAZLA log kaydi sayisi ("Yora.TickBasinaMaksLog").
        /// 10-500 arasina sinirlanir; sinir disi veya parse edilemeyen deger
        /// varsayilan 60'a duser.
        /// <para>
        /// Bu sinirin ustundeki loglar ATILMAZ (DB'ye ve kapanis raporuna
        /// hepsi yazilir); yalnizca CANLI EKRANA gonderilmezler, yerlerine
        /// <see cref="Core.YoraYayinci"/>'nin urettigi bir ozet satiri gider
        /// (bkz. YoraYayinci XML doc).
        /// </para>
        /// </summary>
        public static int TickBasinaMaksLog
        {
            get { return _tickBasinaMaksLog.Value; }
        }

        /// <summary>
        /// Kontenjan yarisi senaryosunda (Faz 9.3 / BR-08) tek koltuk icin AYNI
        /// ANDA yarisacak sanal ogrenci sayisi ("Yora.YarisKatilimciSayisi").
        /// 2-10 arasina sinirlanir; sinir disi veya parse edilemeyen deger
        /// varsayilan 2'ye duser.
        /// <para>
        /// Alt sinir 2'dir cunku tek istekle yaris olmaz. Ust sinir 10'dur cunku
        /// her katilimci bariyer boyunca AYRILMIS bir is parcacigi tutar
        /// (bkz. Senaryolar/YoraSenaryoTemeli.BariyerliCalistir); bu sayi bir yuk
        /// parametresi DEGILDIR, yuk tavani <see cref="MaksimumEszamanli"/>'dir.
        /// </para>
        /// </summary>
        public static int YarisKatilimciSayisi
        {
            get { return _yarisKatilimciSayisi.Value; }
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
