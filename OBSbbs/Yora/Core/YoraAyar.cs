using System;
using System.Configuration;
using System.Linq;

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

        // Canli spikerin AI cagrisina taninan sure. Ust sinir 30'dur: bu deger
        // ZATEN pencere suresiyle kirpilir (bkz. YoraSpikerServisi.ZamanAsimiMs),
        // buradaki sinir yalnizca yapilandirma hatasina karsi kaba bir tavandir.
        private const int SpikerZamanAsimiSnAlt = 1;
        private const int SpikerZamanAsimiSnUst = 30;
        private const int SpikerZamanAsimiSnVarsayilan = 4;

        // Kapanis raporu (FFB 6.2) TOPLAM sure butcesi. Alt sinir 10 sn: altindaki
        // bir deger uzun bir rapor uretimini daha ilk denemede kestirir. Ust sinir
        // 300 sn: sunum ortasinda operatoru bes dakikadan fazla bekletmemek icin.
        // DIKKAT: bu deger TEK bir HTTP istegini uzatmaz — YedaHttpIstemci istek
        // basina 25 sn ile sinirlidir ve o dosya DEGISTIRILMEZ (Bolum 3/8). Bu
        // deger, yeniden denemeler dahil zincirin toplam tavanidir; varsayilan 90
        // en kotu durumu (25+1+25+3+25 ≈ 79 sn) kapsayacak sekilde secilmistir.
        private const int RaporZamanAsimiSnAlt = 10;
        private const int RaporZamanAsimiSnUst = 300;
        private const int RaporZamanAsimiSnVarsayilan = 90;

        // Kapanis raporunda modele gonderilecek istemin karakter tavani. Alt sinir
        // 4000: bunun altinda sema/zincir baglami bile sigmaz ve model "hangi
        // indeks eksik" sorusunu cevaplayamaz. Ust sinir 200000: yapilandirma
        // hatasina karsi kaba bir tavan. Asilirsa ONCE zaman serisi dilimleri
        // azaltilir; senaryo bulgulari ve butunluk kaniti ASLA kirpilmaz.
        private const int RaporMaksKarakterAlt = 4000;
        private const int RaporMaksKarakterUst = 200000;
        private const int RaporMaksKarakterVarsayilan = 25000;

        // Katman 1'i gecici olarak devre disi birakan ardisik basarisizlik sayisi.
        // Alt sinir 1: "ilk hatada dus" mesru bir tercihtir. Ust sinir 20: daha
        // yukarisi olu bir API'ye onlarca pencere boyunca cagri atmak demektir.
        private const int SpikerHataEsigiAlt = 1;
        private const int SpikerHataEsigiUst = 20;
        private const int SpikerHataEsigiVarsayilan = 3;

        // Esik asildiktan sonra Katman 1'in kapali kalacagi sure. Alt sinir 5 sn:
        // daha kisasi korumayi anlamsizlastirir. Ust sinir 3600 sn: bir sunum
        // boyunca AI'yi sessizce olu birakmamak icin.
        private const int SpikerKapaliSnAlt = 5;
        private const int SpikerKapaliSnUst = 3600;
        private const int SpikerKapaliSnVarsayilan = 60;

        // Kumanda tavani BIR YUK PARAMETRESIDIR ama MUTLAK tavan degildir:
        // motorun mutlak tavani daima MaksimumEszamanli'dir (bkz. KumandaTavani).
        // Ust sinir 1000, MaksimumEszamanliUst ile AYNI tutulmustur.
        private const int KumandaTavaniAlt = 1;
        private const int KumandaTavaniUst = 1000;
        private const int KumandaTavaniVarsayilan = 600;

        private const int KumandaSaniyeBasiIstekAlt = 1;
        private const int KumandaSaniyeBasiIstekUst = 100;
        private const int KumandaSaniyeBasiIstekVarsayilan = 5;

        // PIN'in (ve ona bagli belirteclerin) omru. Alt sinir 1 dk: daha kisasi
        // juri telefonunda kodu yazmaya bile yetmez. Ust sinir 240 dk: kisa omurlu
        // olmasi bu mimarinin TEMEL guvenlik ozelligidir, "sonsuz" bir deger
        // yapilandirilamamalidir.
        private const int PinGecerlilikDakikaAlt = 1;
        private const int PinGecerlilikDakikaUst = 240;
        private const int PinGecerlilikDakikaVarsayilan = 30;

        private const int TickBasinaMaksLogAlt = 10;
        private const int TickBasinaMaksLogUst = 500;
        private const int TickBasinaMaksLogVarsayilan = 60;

        private const int YarisKatilimciAlt = 2;
        private const int YarisKatilimciUst = 10;
        private const int YarisKatilimciVarsayilan = 2;

        private const int GeriSayimSnAlt = 1;
        private const int GeriSayimSnUst = 60;
        private const int GeriSayimSnVarsayilan = 10;

        private const int BaslangicHedefiAlt = 0;
        // Ust sinir yalnizca yapilandirma hatasina karsi kaba bir tavandir; asil
        // tavan calisma zamaninda YoraAyar.MaksimumEszamanli'dir — YoraYukUretici.
        // HedefiDegistir zaten her hedefi o degere kirpar (Bolum 10).
        private const int BaslangicHedefiUst = 100000;
        private const int BaslangicHedefiVarsayilan = 50;

        private const int IsinmaSuresiSnAlt = 0;
        private const int IsinmaSuresiSnUst = 300;
        private const int IsinmaSuresiSnVarsayilan = 15;

        private const int SenaryoAraSnAlt = 0;
        private const int SenaryoAraSnUst = 300;
        private const int SenaryoAraSnVarsayilan = 8;

        // BRUTEFORCE varsayilan sirada BILEREK YOKTUR: kilitlenme riski
        // nedeniyle operator isterse SenaryoCalistir ile elle calistirir
        // (bkz. Services/YoraSahneServisi.cs sinif dokumantasyonu).
        private const string SenaryoSirasiVarsayilan =
            "KONTENJAN_YARISI,CIFT_SEKME,ALTTAN_DERS_ONCELIK,KREDI_LIMITI_KADEME,SQL_ENJEKSIYON,IDOR_DENEMESI";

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

        private static readonly Lazy<int> _spikerZamanAsimiSn =
            new Lazy<int>(() => IntOkuSinirli("Yora.SpikerZamanAsimiSn", SpikerZamanAsimiSnVarsayilan, SpikerZamanAsimiSnAlt, SpikerZamanAsimiSnUst));

        private static readonly Lazy<int> _raporZamanAsimiSn =
            new Lazy<int>(() => IntOkuSinirli("Yora.RaporZamanAsimiSn", RaporZamanAsimiSnVarsayilan, RaporZamanAsimiSnAlt, RaporZamanAsimiSnUst));

        private static readonly Lazy<int> _raporMaksKarakter =
            new Lazy<int>(() => IntOkuSinirli("Yora.RaporMaksKarakter", RaporMaksKarakterVarsayilan, RaporMaksKarakterAlt, RaporMaksKarakterUst));

        private static readonly Lazy<int> _spikerHataEsigi =
            new Lazy<int>(() => IntOkuSinirli("Yora.SpikerHataEsigi", SpikerHataEsigiVarsayilan, SpikerHataEsigiAlt, SpikerHataEsigiUst));

        private static readonly Lazy<int> _spikerKapaliSn =
            new Lazy<int>(() => IntOkuSinirli("Yora.SpikerKapaliSn", SpikerKapaliSnVarsayilan, SpikerKapaliSnAlt, SpikerKapaliSnUst));

        private static readonly Lazy<int> _pinGecerlilikDakika =
            new Lazy<int>(() => IntOkuSinirli("Yora.PinGecerlilikDakika", PinGecerlilikDakikaVarsayilan, PinGecerlilikDakikaAlt, PinGecerlilikDakikaUst));

        private static readonly Lazy<int> _kumandaTavani =
            new Lazy<int>(() => IntOkuSinirli("Yora.KumandaTavani", KumandaTavaniVarsayilan, KumandaTavaniAlt, KumandaTavaniUst));

        private static readonly Lazy<int> _kumandaSaniyeBasiIstek =
            new Lazy<int>(() => IntOkuSinirli("Yora.KumandaSaniyeBasiIstek", KumandaSaniyeBasiIstekVarsayilan, KumandaSaniyeBasiIstekAlt, KumandaSaniyeBasiIstekUst));

        private static readonly Lazy<string> _notionBaslik =
            new Lazy<string>(() => NotionBaslikOku());

        private static readonly Lazy<string> _notionPageId =
            new Lazy<string>(() => NotionPageIdOku());

        private static readonly Lazy<bool> _notionAktif =
            new Lazy<bool>(() => BoolOku("Yora.Notion.Enabled", true));

        private static readonly Lazy<int> _tickBasinaMaksLog =
            new Lazy<int>(() => IntOkuSinirli("Yora.TickBasinaMaksLog", TickBasinaMaksLogVarsayilan, TickBasinaMaksLogAlt, TickBasinaMaksLogUst));

        private static readonly Lazy<int> _yarisKatilimciSayisi =
            new Lazy<int>(() => IntOkuSinirli("Yora.YarisKatilimciSayisi", YarisKatilimciVarsayilan, YarisKatilimciAlt, YarisKatilimciUst));

        private static readonly Lazy<int> _geriSayimSn =
            new Lazy<int>(() => IntOkuSinirli("Yora.GeriSayimSn", GeriSayimSnVarsayilan, GeriSayimSnAlt, GeriSayimSnUst));

        private static readonly Lazy<int> _baslangicHedefi =
            new Lazy<int>(() => IntOkuSinirli("Yora.BaslangicHedefi", BaslangicHedefiVarsayilan, BaslangicHedefiAlt, BaslangicHedefiUst));

        private static readonly Lazy<int> _isinmaSuresiSn =
            new Lazy<int>(() => IntOkuSinirli("Yora.IsinmaSuresiSn", IsinmaSuresiSnVarsayilan, IsinmaSuresiSnAlt, IsinmaSuresiSnUst));

        private static readonly Lazy<int> _senaryoAraSn =
            new Lazy<int>(() => IntOkuSinirli("Yora.SenaryoAraSn", SenaryoAraSnVarsayilan, SenaryoAraSnAlt, SenaryoAraSnUst));

        private static readonly Lazy<string[]> _senaryoSirasi =
            new Lazy<string[]>(() => SenaryoSirasiCoz());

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

        /// <summary>
        /// Canli spikerin kullanacagi hizli AI model adi ("Yora.Ai.CanliModel").
        /// Bos birakilabilir: <c>YoraSpikerServisi</c> bu durumda YEDA'nin
        /// model ayarina (<c>YedaAyar.ApiModel</c>) duser, o da bossa Katman 1
        /// hic denenmez ve dogrudan yerel spiker kullanilir. Koda gomulu
        /// varsayilan model adi YASAKTIR (CLAUDE_YORA.md Bolum 8).
        /// </summary>
        public static string CanliModel
        {
            get { return _canliModel.Value; }
        }

        /// <summary>
        /// Kapanis raporunun kullanacagi guclu AI model adi ("Yora.Ai.RaporModel").
        /// Bos birakilabilir: <see cref="Services.YoraAnalizServisi"/> bu durumda
        /// YEDA'nin model ayarina (<c>YedaAyar.ApiModel</c>) duser, o da bossa
        /// Katman 1 hic denenmez ve rapor dogrudan YEREL ANALIST tarafindan
        /// uretilir. Koda gomulu varsayilan model adi YASAKTIR (Bolum 8).
        /// </summary>
        public static string RaporModel
        {
            get { return _raporModel.Value; }
        }

        /// <summary>
        /// Kapanis raporu uretiminin TOPLAM sure butcesi, saniye
        /// ("Yora.RaporZamanAsimiSn"). 10-300 arasina sinirlanir; sinir disi veya
        /// parse edilemeyen deger varsayilan 90'a duser. Spikerinkinden UZUN
        /// olmasi kasitlidir: bu tek seferlik ve uzun bir cagridir.
        /// <para>
        /// <b>Bu deger TEK bir HTTP istegini UZATMAZ.</b> Alttaki
        /// <c>YedaHttpIstemci</c> istek basina 25 saniye ile sinirlidir ve o
        /// dosya DEGISTIRILMEZ (CLAUDE_YORA.md Bolum 3/8). Buradaki deger,
        /// yeniden denemeler dahil zincirin toplam tavanidir.
        /// </para>
        /// </summary>
        public static int RaporZamanAsimiSn
        {
            get { return _raporZamanAsimiSn.Value; }
        }

        /// <summary>
        /// Kapanis raporunda modele gonderilecek istemin karakter tavani
        /// ("Yora.RaporMaksKarakter"). 4000-200000 arasina sinirlanir; sinir disi
        /// veya parse edilemeyen deger varsayilan 25000'e duser.
        /// <para>
        /// Tavan asilirsa ONCE zaman serisi dilimleri azaltilir; SENARYO
        /// BULGULARI ve BUTUNLUK KANITI ASLA kirpilmaz (bkz.
        /// <see cref="Services.YoraAnalizServisi"/>).
        /// </para>
        /// </summary>
        public static int RaporMaksKarakter
        {
            get { return _raporMaksKarakter.Value; }
        }

        /// <summary>
        /// Canli spikerin biriken metrikleri ozetleyip tek cagri yaptigi
        /// pencere suresi, saniye ("Yora.Ai.CanliPencereSn"). Varsayilan 3.
        /// </summary>
        public static int CanliPencereSn
        {
            get { return _canliPencereSn.Value; }
        }

        /// <summary>
        /// Canli spikerin AI cagrisina taninan sure, saniye
        /// ("Yora.SpikerZamanAsimiSn"). 1-30 arasina sinirlanir; sinir disi
        /// veya parse edilemeyen deger varsayilan 4'e duser.
        /// <para>
        /// <b>Bu deger PENCEREDEN UZUN OLAMAZ:</b> <c>YoraSpikerServisi</c>
        /// sureyi <see cref="CanliPencereSn"/>'ye gore kirpar. Gerekce: pencere
        /// bitince cevap zaten "gec gelen cevap" sayilip atilir; ondan uzun bir
        /// zaman asimi yalnizca bir sonraki pencerenin cagrisini geciktirir.
        /// </para>
        /// </summary>
        public static int SpikerZamanAsimiSn
        {
            get { return _spikerZamanAsimiSn.Value; }
        }

        /// <summary>
        /// Canli spikerde Katman 1'i (LLM) gecici olarak devre disi birakan
        /// ardisik basarisizlik sayisi ("Yora.SpikerHataEsigi"). 1-20 arasina
        /// sinirlanir; sinir disi veya parse edilemeyen deger varsayilan 3'e
        /// duser. Esik asilinca <see cref="SpikerKapaliSn"/> kadar yalnizca
        /// yerel sablon uretici kullanilir.
        /// </summary>
        public static int SpikerHataEsigi
        {
            get { return _spikerHataEsigi.Value; }
        }

        /// <summary>
        /// <see cref="SpikerHataEsigi"/> asildiktan sonra Katman 1'in kapali
        /// kalacagi sure, saniye ("Yora.SpikerKapaliSn"). 5-3600 arasina
        /// sinirlanir; sinir disi veya parse edilemeyen deger varsayilan 60'a
        /// duser. Gerekce: erisilemeyen bir API'ye pencere basina cagri atmak
        /// hem kotayi hem CPU'yu bosa harcar.
        /// </summary>
        public static int SpikerKapaliSn
        {
            get { return _spikerKapaliSn.Value; }
        }

        /// <summary>
        /// Operatorun urettigi kumanda PIN'inin (ve ona bagli oturum
        /// belirteclerinin) omru, dakika ("Yora.PinGecerlilikDakika").
        /// 1-240 arasina sinirlanir; sinir disi veya parse edilemeyen deger
        /// varsayilan 30'a duser. Uygulayan: <see cref="YoraPinYoneticisi"/>.
        /// <para>
        /// <b>FFB 5.1-ek4 notu:</b> eski <c>Yora.Kumanda.Token</c> ayari
        /// KALDIRILMISTIR. Kumanda kapisinin Katman 1'i artik statik bir
        /// yapilandirma sirri degil, her koşuda operatorun urettigi kisa omurlu
        /// PIN'dir; kapi "PIN yoksa kapali" mantigiyla calisir, dolayisiyla
        /// yapilandirma ile acilip kapanan bir anahtari da yoktur.
        /// </para>
        /// </summary>
        public static int PinGecerlilikDakika
        {
            get { return _pinGecerlilikDakika.Value; }
        }

        /// <summary>
        /// Kumandanin %100 vitesinin karsilik geldigi eszamanli kullanici
        /// sayisi ("Yora.KumandaTavani"). 1-1000 arasina sinirlanir; sinir disi
        /// veya parse edilemeyen deger varsayilan 600'e duser.
        /// <para>
        /// <b>Bu MUTLAK tavan DEGILDIR.</b> Motorun mutlak tavani daima
        /// <see cref="MaksimumEszamanli"/>'dir: kumandanin efektif tavani
        /// <c>min(KumandaTavani, MaksimumEszamanli)</c>'dir (bkz.
        /// <see cref="Services.YoraKumandaServisi.EfektifTavan"/>) ve ustune
        /// <see cref="Services.YoraYukUretici.HedefiDegistir"/> her hedefi
        /// zaten <see cref="MaksimumEszamanli"/>'ye kirpar. Kumanda motorun
        /// tavanini ASAMAZ (Bolum 10).
        /// </para>
        /// <para>
        /// Deger Parca 3 kapasite testinin sonucuna gore ayarlanir; sabit
        /// degildir.
        /// </para>
        /// </summary>
        public static int KumandaTavani
        {
            get { return _kumandaTavani.Value; }
        }

        /// <summary>
        /// Anonim kumanda kapisinda IP basina saniyede izin verilen en fazla
        /// istek ("Yora.KumandaSaniyeBasiIstek"). 1-100 arasina sinirlanir;
        /// sinir disi veya parse edilemeyen deger varsayilan 5'e duser.
        /// Uygulayan: <see cref="YoraKumandaHizSiniri"/> (Katman 4).
        /// </summary>
        public static int KumandaSaniyeBasiIstek
        {
            get { return _kumandaSaniyeBasiIstek.Value; }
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
        /// FFB 6.3 — YORA kapanis raporunun yazilacagi Notion sayfasinin ID'si
        /// ("Yora.Notion.PageId"). YEDA'nin sayfasindan (<c>Yeda.Notion.PageId</c>)
        /// AYRIDIR; YORA bagimsiz bir sayfaya yazar. Anahtar yoksa/bossa gomulu
        /// varsayilana duser (bkz. <see cref="VarsayilanNotionPageId"/>). Tire'li
        /// veya tiresiz UUID kabul edilir.
        /// </summary>
        public static string NotionPageId
        {
            get { return _notionPageId.Value; }
        }

        /// <summary>
        /// FFB 6.3 — YORA -&gt; Notion gonderiminin acik olup olmadigi
        /// ("Yora.Notion.Enabled", varsayilan true). Kapali iken
        /// <see cref="Services.YoraNotionServisi"/> hicbir ag cagrisi yapmaz;
        /// rapor uretimi ve diske yazma bundan ETKILENMEZ. Gonderim zaten yalnizca
        /// operator butonuyla tetiklenir, otomatik degildir.
        /// </summary>
        public static bool NotionAktif
        {
            get { return _notionAktif.Value; }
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

        /// <summary>
        /// Sahnenin Adim 2 geri sayim suresi, saniye ("Yora.GeriSayimSn").
        /// 1-60 arasina sinirlanir; sinir disi veya parse edilemeyen deger
        /// varsayilan 10'a duser. Hazirlik (tohumlama) bu sureden UZUN
        /// surerse geri sayim 1'de bekler, sifira inip hicbir sey olmamasi
        /// YASAKTIR (bkz. Services/YoraSahneServisi.cs).
        /// </summary>
        public static int GeriSayimSn
        {
            get { return _geriSayimSn.Value; }
        }

        /// <summary>
        /// Sahnenin Adim 3'unde yuk ureticiye verilen DUSUK baslangic hedefi
        /// ("Yora.BaslangicHedefi"). Varsayilan 50. Gercek tavan calisma
        /// zamaninda <see cref="MaksimumEszamanli"/>'dir; bu deger o tavanin
        /// UZERINDEYSE <see cref="Services.YoraYukUretici.HedefiDegistir"/>
        /// zaten kirpar. Gerekce: sov dusukten baslayip jürinin vitesiyle
        /// tirmanmali, bastan tavana cikarsak kumandanin etkisi gorunmez.
        /// </summary>
        public static int BaslangicHedefi
        {
            get { return _baslangicHedefi.Value; }
        }

        /// <summary>
        /// Sahnenin Adim 4 isinma suresi, saniye ("Yora.IsinmaSuresiSn"). Bu
        /// sure boyunca yalnizca kor yuk akar, grafikler oturur. 0-300 arasina
        /// sinirlanir; sinir disi veya parse edilemeyen deger varsayilan 15'e duser.
        /// </summary>
        public static int IsinmaSuresiSn
        {
            get { return _isinmaSuresiSn.Value; }
        }

        /// <summary>
        /// Sahnenin Adim 5'inde iki senaryo arasindaki bekleme suresi, saniye
        /// ("Yora.SenaryoAraSn"). 0-300 arasina sinirlanir; sinir disi veya
        /// parse edilemeyen deger varsayilan 8'e duser.
        /// </summary>
        public static int SenaryoAraSn
        {
            get { return _senaryoAraSn.Value; }
        }

        /// <summary>
        /// Sahnenin Adim 5'inde SIRAYLA calistirilacak senaryo kodlari
        /// ("Yora.SenaryoSirasi", virgulle ayrilmis). Listede olup
        /// <see cref="Core.YoraSenaryoMotoru"/>'nda KAYITLI OLMAYAN bir kod
        /// calistirilmaz (atlanir, loglanir). Anahtar bos/gecersizse
        /// varsayilan siraya duser. ASLA null donmez.
        /// <para>
        /// <b>BRUTEFORCE varsayilan sirada BILEREK YOKTUR</b>: hesap/IP
        /// kilitlenme riski nedeniyle operator isterse
        /// <c>YoraController.SenaryoCalistir</c> ile ELLE calistirir.
        /// </para>
        /// </summary>
        public static string[] SenaryoSirasi
        {
            get { return _senaryoSirasi.Value; }
        }

        // --- Ozel okuyucular ---

        private const string VarsayilanNotionBaslik = "YORA TEST RAPORLARI";

        /// <summary>Anahtar bos/tanimsizsa kullanilacak YORA Notion sayfa ID'si (tiresiz UUID).</summary>
        private const string VarsayilanNotionPageId = "***REDACTED-K11***";

        private static string NotionBaslikOku()
        {
            string ham = StringOku("Yora.Notion.Baslik", VarsayilanNotionBaslik);
            return string.IsNullOrWhiteSpace(ham) ? VarsayilanNotionBaslik : ham.Trim();
        }

        private static string NotionPageIdOku()
        {
            string ham = StringOku("Yora.Notion.PageId", VarsayilanNotionPageId);
            return string.IsNullOrWhiteSpace(ham) ? VarsayilanNotionPageId : ham.Trim();
        }

        /// <summary>Virgulle ayrilmis senaryo kodu listesini ayristirir; hicbir kosulda exception firlatmaz.</summary>
        private static string[] SenaryoSirasiCoz()
        {
            try
            {
                string ham = StringOku("Yora.SenaryoSirasi", SenaryoSirasiVarsayilan);
                if (string.IsNullOrWhiteSpace(ham))
                {
                    ham = SenaryoSirasiVarsayilan;
                }

                string[] parcalar = ham.Split(',')
                    .Select(p => p.Trim())
                    .Where(p => p.Length > 0)
                    .ToArray();

                return parcalar.Length > 0 ? parcalar : SenaryoSirasiVarsayilan.Split(',');
            }
            catch (Exception)
            {
                return SenaryoSirasiVarsayilan.Split(',');
            }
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
