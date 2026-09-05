using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Hosting;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Yora.Core;
using OBSbbs.Yora.Models;

namespace OBSbbs.Yora.Services
{
    /// <summary>
    /// YORA'nin yuk motoru: golge dunyada gercek eszamanlilik uretir.
    ///
    /// <para>
    /// <b>IKI KATMANLI ESZAMANLILIK — bu sinifin butun tasarimi budur.</b>
    /// </para>
    /// <para>
    /// <b>Katman 1 — SANAL KULLANICI.</b> Hedef sayi
    /// <see cref="YoraKosuDurumu.EszamanliHedef"/>'ten okunur, tavani
    /// <see cref="YoraAyar.MaksimumEszamanli"/>'dir. Her sanal kullanici bir
    /// dongudur: dusun → islem dene → sonucu log kuyruguna at → tekrar.
    /// Bu katman "kac kisi ayni anda sisteme yukleniyor" sorusunun cevabidir.
    /// </para>
    /// <para>
    /// <b>Katman 2 — DB KAPISI.</b> Bir <see cref="SemaphoreSlim"/>, kapasitesi
    /// <see cref="YoraAyar.MaksimumDbEszamanli"/>.
    /// <see cref="YoraSimSecimServisi.SimDersSec"/> cagrisi YALNIZCA bu kapidan
    /// gecerek yapilir. Kapida bekleyenlerin sayisi olculur ve
    /// <see cref="AnlikDurum"/> ile "kuyruk derinligi" olarak raporlanir.
    /// </para>
    /// <para>
    /// <b>GEREKCE (neden kapi var).</b> connectionString'de <c>Max Pool Size=500</c>
    /// yazar. Sanal kullanici sayisi bunun USTUNE cikabilir (jüri vitesi 900'e
    /// alinabilir). Kapi olmasaydi 900 isci dogrudan ADO.NET havuzuna giderdi,
    /// havuz tukenirdi ve isciler <i>"Timeout expired. The timeout period elapsed
    /// prior to obtaining a connection from the pool"</i> alirdi. Bu hata SISTEMIN
    /// YUK DAVRANISI DEGIL, BIZIM MIMARIMIZIN HATASIDIR — jüriye "OBS 900 kullanicida
    /// coktu" diye gosterilemez, cunku coken OBS degil yuk aracidir. Kapi ile
    /// fazlalik havuza degil KUYRUGA girer; kuyruk derinligi de uydurma degil
    /// GERCEK ve gosterilebilir bir metriktir (Bolum 6). Kapi ayrica bloke olan
    /// ThreadPool is parcacigi sayisini da ayni degerle sinirlar: EF6 senkron
    /// oldugu icin kapidan gecen her islem bir havuz is parcacigini meshgul eder.
    /// </para>
    ///
    /// <para>
    /// <b>Bu sinifin YAPMADIKLARI:</b> metrik ornekleme/kaydetme (FFB 2.3),
    /// dogrudan SignalR cagrisi (<see cref="YoraLogServisi"/> zaten yayina veriyor),
    /// senaryo mantigi (kontenjan savasi/saldiri — Parca 4), gercek tablolara
    /// yazma, HTTP istegi. <see cref="YoraSimSecimServisi"/> ve cekirdek dosyalar
    /// DEGISTIRILMEMISTIR.
    /// </para>
    /// <para>
    /// <b>Sabit sayi yasagi:</b> bu dosyada hicbir KULLANICI SAYISI sabiti yoktur;
    /// tum sinirlar <see cref="YoraAyar"/>'dan okunur.
    /// </para>
    /// <para>
    /// Hicbir public metot exception sizdirmaz (Bolum 10).
    /// </para>
    /// </summary>
    public sealed class YoraYukUretici : IRegisteredObject
    {
        // =====================================================================
        // Tek ornek. Kumanda (vites), kosu servisi ve metrik toplayici (FFB 2.3)
        // AYNI motoru gormek zorundadir; "new YoraYukUretici()" ile ikinci bir
        // motor acmak iki bagimsiz yuk kaynagi demektir.
        // =====================================================================

        private static readonly YoraYukUretici _ornek = new YoraYukUretici();

        /// <summary>Surecteki TEK yuk motoru.</summary>
        public static YoraYukUretici Ornek
        {
            get { return _ornek; }
        }

        // =====================================================================
        // Sabitler — hicbiri kullanici sayisi DEGILDIR.
        // =====================================================================

        /// <summary>
        /// Denetci dongusunun periyodu (ms). Vites degisimine tepki suresinin
        /// ust sinirini bu belirler; gorev "&lt; 2 sn" istiyor, 250 ms bunun
        /// cok altinda kalir ve bos beklemede ihmal edilebilir CPU harcar.
        /// </summary>
        private const int DenetciPeriyotMs = 250;

        /// <summary>
        /// Sanal kullanici rastgeleliginin tohum tabani. Her yuvanin uretecinin
        /// tohumu <c>TohumTabani + yuvaIndeksi</c>'dir; boylece AYNI hedefle
        /// yapilan iki kosu AYNI dusunme suresi ve AYNI ogrenci/ders dizisini
        /// uretir (kosular tekrarlanabilir olmali kurali). Sayi asal secilmistir,
        /// bir kullanici sayisi degildir.
        /// </summary>
        private const int TohumTabani = 7919;

        // =====================================================================
        // Ham SQL. Tablo adi DAIMA YoraSabitler sabitinden gelir; disaridan gelen
        // hicbir deger SQL metnine karismaz (YoraTohumServisi ile ayni doktrin).
        // ORDER BY zorunludur: seed'li rastgelelik ancak liste sirasi deterministik
        // oldugunda tekrarlanabilir olur.
        // =====================================================================

        private const string SqlOgrenciIdleri =
            "SELECT OgrenciID FROM dbo.[" + YoraSabitler.TABLO_SIM_OGRENCILER + "] ORDER BY OgrenciID";

        private const string SqlDersIdleri =
            "SELECT DersID FROM dbo.[" + YoraSabitler.TABLO_SIM_DERSLER + "] ORDER BY DersID";

        // =====================================================================
        // Durum
        // =====================================================================

        private readonly ConcurrentDictionary<int, Yuva> _yuvalar = new ConcurrentDictionary<int, Yuva>();

        private CancellationTokenSource _anaKaynak;
        private SemaphoreSlim _dbKapisi;

        private int _calisiyorBayrak;      // 0 = bosta, 1 = motor calisiyor
        private int _kapidaBekleyen;       // DB kapisinin onundeki kuyruk derinligi
        private int _aktifDbIslemi;        // kapidan gecmis, su an DB'de olan islem
        private int _kapiKapasitesi;
        private int _sonlanmayanGorevSayisi;

        private Guid _kosuId;

        private int[] _ogrenciIdleri = new int[0];
        private int[] _dersIdleri = new int[0];

        private int _oncekiMinIsci;
        private int _oncekiMinIo;
        private bool _minThreadDegistirildi;
        private bool _kayitliMi;

        private YoraYukUretici()
        {
        }

        // =====================================================================
        // API 1 — Baslat
        // =====================================================================

        /// <summary>
        /// Yuk uretimini baslatir ve <b>kosu bitene kadar suren</b> bir Task
        /// dondurur (iptal/durdurma ile tamamlanir). Cagiran taraf bu Task'i
        /// bekleyebilir ya da fire-and-forget birakabilir; her iki durumda da
        /// exception sizmaz.
        /// <para>
        /// Hedef sayi BURADA BELIRLENMEZ: <see cref="YoraKosuDurumu.EszamanliHedef"/>
        /// canli okunur. Hedef 0 iken motor calisir ama sanal kullanici acmaz —
        /// vitesi <see cref="HedefiDegistir"/> verir.
        /// </para>
        /// <para>
        /// <b>Cagirana not:</b> ilk <c>await</c>'e kadar (golge katalog okumasi)
        /// cagiran is parcaciginda calisir. Bir MVC action'dan cagriliyorsa
        /// <c>Task.Run(() =&gt; ...Baslat(kosuId, jeton))</c> ile fire-and-forget
        /// baslatilmalidir; istek is parcacigi kosu boyunca tutulmamalidir.
        /// </para>
        /// </summary>
        /// <param name="kosuId">Aktif kosu kimligi. Tum log satirlari bu kosuya baglanir.</param>
        /// <param name="jeton">Kosunun iptal jetonu (<see cref="YoraKosuDurumu.IptalTokenu"/>).</param>
        public async Task Baslat(Guid kosuId, CancellationToken jeton)
        {
            try
            {
                if (!YoraAyar.Aktif)
                {
                    Trace.TraceWarning(YoraSabitler.LOG_ONEKI_SIM +
                        " Yuk uretici cagrildi ama Yora.Enabled=false; hicbir sey yapilmadi.");
                    return;
                }

                if (Interlocked.CompareExchange(ref _calisiyorBayrak, 1, 0) != 0)
                {
                    LogHelper.Uyari(YoraSabitler.LOG_ONEKI_SIM +
                        " Yuk uretici zaten calisiyor; ikinci Baslat cagrisi yok sayildi.");
                    return;
                }

                try
                {
                    _kosuId = kosuId;
                    Interlocked.Exchange(ref _kapidaBekleyen, 0);
                    Interlocked.Exchange(ref _aktifDbIslemi, 0);
                    Interlocked.Exchange(ref _sonlanmayanGorevSayisi, 0);

                    int kapasite = YoraAyar.MaksimumDbEszamanli;
                    Interlocked.Exchange(ref _kapiKapasitesi, kapasite);
                    _dbKapisi = new SemaphoreSlim(kapasite, kapasite);
                    _anaKaynak = CancellationTokenSource.CreateLinkedTokenSource(jeton);

                    ThreadHavuzunuHazirla(kapasite);
                    GeriDonusumeKaydol();

                    if (!KataloguYukle(kosuId))
                    {
                        YoraKosuDurumu.IsaretleHata("Golge katalog bos; yuk uretilemedi.");
                        return;
                    }

                    LogHelper.Bilgi(YoraSabitler.LOG_ONEKI_SIM + " Yuk uretici basladi. KosuID=" + kosuId +
                                    ", DbKapiKapasitesi=" + kapasite +
                                    ", Tavan=" + YoraAyar.MaksimumEszamanli +
                                    ", RampaSn=" + YoraAyar.RampaSuresiSn +
                                    ", GolgeOgrenci=" + _ogrenciIdleri.Length +
                                    ", GolgeDers=" + _dersIdleri.Length + ".");

                    if (HedefiOku() == 0)
                    {
                        LogHelper.Uyari(YoraSabitler.LOG_ONEKI_SIM +
                            " Eszamanli hedef 0; motor bekleme modunda. Vites HedefiDegistir ile verilmelidir.");
                    }

                    await DenetciDongusu(kosuId, _anaKaynak.Token).ConfigureAwait(false);
                    await YuvalariBekle(kosuId).ConfigureAwait(false);
                }
                finally
                {
                    Kapat();
                    Interlocked.Exchange(ref _calisiyorBayrak, 0);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " Yuk uretici Baslat sirasinda beklenmeyen hata.", ex);
                YoraKosuDurumu.IsaretleHata("Yuk uretici beklenmeyen hata ile sonlandi.");
            }
        }

        // =====================================================================
        // API 2 — HedefiDegistir
        // =====================================================================

        /// <summary>
        /// Jüri vitesi. Hedefi <c>[0, <see cref="YoraAyar.MaksimumEszamanli"/>]</c>
        /// araligina sinirlar ve <see cref="YoraKosuDurumu.EszamanliHedef"/>'e
        /// yazar. Motor bu degeri en gec <see cref="DenetciPeriyotMs"/> ms icinde
        /// gorur: artista yeni gorev acilir (rampa hizinda), azalista fazla
        /// gorevlere NAZIKCE dur sinyali verilir.
        /// </summary>
        /// <returns>Uygulanan degeri ve kirpma yapildiysa gerekcesini tasiyan sonuc.</returns>
        public SonucModel HedefiDegistir(int yeniHedef)
        {
            try
            {
                int tavan = YoraAyar.MaksimumEszamanli;

                if (yeniHedef < 0)
                {
                    YoraKosuDurumu.EszamanliHedef = 0;
                    return SonucModel.BasariliSonuc("Hedef negatif verildi, 0'a kirpildi.");
                }

                if (yeniHedef > tavan)
                {
                    // Bolum 10: yuk uretici DAIMA ust sinirlidir.
                    YoraKosuDurumu.EszamanliHedef = tavan;
                    LogHelper.Uyari(YoraSabitler.LOG_ONEKI_SIM + " Hedef " + yeniHedef +
                                    " istendi, tavan " + tavan + " oldugu icin kirpildi.");
                    return SonucModel.BasariliSonuc("Hedef tavana (" + tavan + ") kirpildi.");
                }

                YoraKosuDurumu.EszamanliHedef = yeniHedef;
                return SonucModel.BasariliSonuc("Hedef " + yeniHedef + " olarak ayarlandi.");
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " HedefiDegistir sirasinda beklenmeyen hata.", ex);
                return SonucModel.HataSonuc("Hedef degistirilemedi (beklenmeyen hata).");
            }
        }

        // =====================================================================
        // API 3 — Durdur
        // =====================================================================

        /// <summary>
        /// Motoru durdurur: once tum yuvalara nazik dur sinyali gonderir, sonra
        /// gorevlerin sonlanmasini <see cref="YoraAyar.DurmaToleransSn"/> saniye
        /// bekler.
        /// <para>
        /// Tolerans dolarsa gorevler <b>ZORLA OLDURULMEZ</b> (Thread.Abort YASAK,
        /// Bolum 10): sonlanmayan gorev sayisi olculur,
        /// <see cref="AnlikDurum"/> ile raporlanir ve Seviye 4 sistem olayi
        /// olarak loglanir. Kosu asamasini bu metot DEGISTIRMEZ — asama gecisi
        /// <see cref="YoraKosuServisi.KosuDurdur"/>'un isidir (o zaten
        /// "Durduruldu" yazar); motor tek gercege iki sahip yaratmaz.
        /// </para>
        /// </summary>
        public async Task Durdur()
        {
            try
            {
                CancellationTokenSource kaynak = _anaKaynak;
                if (kaynak != null)
                {
                    try
                    {
                        kaynak.Cancel();
                    }
                    catch (Exception ex)
                    {
                        Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " Durdur.Cancel hatasi: " + ex.Message);
                    }
                }

                foreach (Yuva yuva in _yuvalar.Values)
                {
                    yuva.DurdurSinyali();
                }

                await YuvalariBekle(_kosuId).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " Yuk uretici Durdur sirasinda beklenmeyen hata.", ex);
            }
        }

        // =====================================================================
        // API 4 — AnlikDurum (metrik toplayicinin okuyacagi tek kaynak)
        // =====================================================================

        /// <summary>
        /// Motorun o andaki OLCULMUS durumu. Hicbir alani tahmin/uydurma degildir
        /// (Bolum 6). Exception sizdirmaz; hata halinde bos model doner.
        /// </summary>
        public YukAnlikDurumu AnlikDurum()
        {
            try
            {
                int calisan = 0;
                int durdurulan = 0;

                foreach (Yuva yuva in _yuvalar.Values)
                {
                    if (yuva.DurduruluyorMu)
                    {
                        durdurulan++;
                    }
                    else
                    {
                        calisan++;
                    }
                }

                return new YukAnlikDurumu
                {
                    Calisiyor = Volatile.Read(ref _calisiyorBayrak) == 1,
                    HedefEszamanli = HedefiOku(),
                    CalisanGorevSayisi = calisan,
                    DurdurulanGorevSayisi = durdurulan,
                    KapiKuyrukDerinligi = Volatile.Read(ref _kapidaBekleyen),
                    AktifDbIslemi = Volatile.Read(ref _aktifDbIslemi),
                    DbKapiKapasitesi = Volatile.Read(ref _kapiKapasitesi),
                    SonlanmayanGorevSayisi = Volatile.Read(ref _sonlanmayanGorevSayisi)
                };
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " AnlikDurum hatasi: " + ex.Message);
                return new YukAnlikDurumu();
            }
        }

        // =====================================================================
        // DENETCI — hedefi canli takip eden tek dongü
        // =====================================================================

        /// <summary>
        /// <see cref="DenetciPeriyotMs"/> ms'de bir hedef ile gercegi karsilastirir.
        /// Kosu asamasi "Calisiyor" olmaktan cikarsa (operator Durdur'a bastiysa)
        /// motoru kendi kendine iptal eder — boylece durdurulmus bir kosuya
        /// bosuna [BR-02] reddi uretilmez.
        /// </summary>
        private async Task DenetciDongusu(Guid kosuId, CancellationToken jeton)
        {
            while (!jeton.IsCancellationRequested)
            {
                try
                {
                    if (YoraKosuDurumu.Durum != YoraKosuAsamasi.Calisiyor)
                    {
                        IptalEt();
                        break;
                    }

                    YuvalariEsitle(kosuId, jeton);
                }
                catch (Exception ex)
                {
                    // Denetci COKMEZ: bir tick basarisiz olursa bir sonrakinde
                    // hedef yine yakalanir.
                    Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " Denetci tick hatasi: " + ex.Message);
                }

                try
                {
                    await Task.Delay(DenetciPeriyotMs, jeton).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }

            // Dongu bittiginde tum yuvalara dur sinyali ver (iptal jetonu zaten
            // tetiklenmis olabilir; bu, ikinci ve idempotent bir guvencedir).
            foreach (Yuva yuva in _yuvalar.Values)
            {
                yuva.DurdurSinyali();
            }
        }

        /// <summary>
        /// Yuva sayisini hedefe yaklastirir. ARTIS rampa hiziyla sinirlidir,
        /// AZALIS aninda uygulanir (vites geri cekildiginde jüri yavaslamayi
        /// hemen gormeli).
        /// </summary>
        private void YuvalariEsitle(Guid kosuId, CancellationToken anaJeton)
        {
            int hedef = HedefiOku();

            List<Yuva> aktifler = _yuvalar.Values
                .Where(y => !y.DurduruluyorMu)
                .OrderBy(y => y.Indeks)
                .ToList();

            int aktif = aktifler.Count;

            if (aktif < hedef)
            {
                int acilacak = Math.Min(hedef - aktif, RampaIzni(hedef));
                int imlec = 0;

                for (int i = 0; i < acilacak; i++)
                {
                    int indeks = BosIndeksBul(ref imlec);
                    if (indeks < 0)
                    {
                        break;
                    }

                    YuvaBaslat(indeks, kosuId, anaJeton);
                }
            }
            else if (aktif > hedef)
            {
                int kapatilacak = aktif - hedef;

                // En YUKSEK indeksten kapat: deterministik, ve dusuk indeksli
                // yuvalarin tohumlari (dolayisiyla davranislari) korunur.
                for (int i = 0; i < kapatilacak; i++)
                {
                    aktifler[aktif - 1 - i].DurdurSinyali();
                }
            }
        }

        /// <summary>
        /// Bir denetci tick'inde acilmasina izin verilen EN FAZLA yeni gorev
        /// sayisi. Hedefe <see cref="YoraAyar.RampaSuresiSn"/> saniyede DOGRUSAL
        /// varilir; ani 900 Task.Run ThreadPool starvation yapardi ve o anda
        /// olculen sureler gercegi degil kuyruklanma gecikmesini gosterirdi.
        /// </summary>
        private static int RampaIzni(int hedef)
        {
            double tickSaniyede = 1000.0 / DenetciPeriyotMs;
            double tickBasina = hedef / (YoraAyar.RampaSuresiSn * tickSaniyede);
            int izin = (int)Math.Ceiling(tickBasina);
            return izin < 1 ? 1 : izin;
        }

        /// <summary>
        /// Bos yuva indeksini arar. <paramref name="imlec"/> ayni tick icindeki
        /// ardisik aramalarda bastan taramayi onler.
        /// </summary>
        private int BosIndeksBul(ref int imlec)
        {
            int tavan = YoraAyar.MaksimumEszamanli;

            while (imlec < tavan)
            {
                int aday = imlec;
                imlec++;

                if (!_yuvalar.ContainsKey(aday))
                {
                    return aday;
                }
            }

            return -1;
        }

        private void YuvaBaslat(int indeks, Guid kosuId, CancellationToken anaJeton)
        {
            var yuva = new Yuva
            {
                Indeks = indeks,
                Kaynak = CancellationTokenSource.CreateLinkedTokenSource(anaJeton)
            };

            if (!_yuvalar.TryAdd(indeks, yuva))
            {
                yuva.Kaynak.Dispose();
                return;
            }

            yuva.Gorev = Task.Run(() => SanalKullaniciDongusu(yuva, kosuId));
        }

        // =====================================================================
        // SANAL KULLANICI (Katman 1)
        // =====================================================================

        /// <summary>
        /// Tek bir sanal kullanicinin omru: dusun → kapidan gec → islem dene →
        /// logla → tekrar.
        /// <para>
        /// <b>Izolasyon (Bolum 10):</b> dongu govdesi bastan sona try/catch'tir.
        /// Bir sanal kullanicinin exception'i DIGERLERINI ETKILEMEZ; hata Seviye 3
        /// olarak loglanir ve AYNI kullanici dongusune devam eder.
        /// </para>
        /// <para>
        /// <b>Neden Task.Delay, neden Thread.Sleep degil:</b> Thread.Sleep IIS
        /// worker'inin is parcacigini bloklar; yuzlerce sanal kullanicida havuz
        /// tukenir ve GERCEK isteklerin gecikmesi bizim uykumuz yuzunden artar.
        /// Task.Delay is parcacigini serbest birakir.
        /// </para>
        /// </summary>
        private async Task SanalKullaniciDongusu(Yuva yuva, Guid kosuId)
        {
            CancellationToken jeton = yuva.Kaynak.Token;

            // SEED'LI rastgelelik: tohum yuva indeksinden turer, dolayisiyla ayni
            // hedefle yapilan iki kosu ayni diziyi uretir (tekrarlanabilirlik).
            var rastgele = new Random(TohumTabani + yuva.Indeks);
            var secimServisi = new YoraSimSecimServisi();

            try
            {
                while (!jeton.IsCancellationRequested)
                {
                    bool hataOldu = false;

                    try
                    {
                        // --- 1) Iptal kontrolu (dongu sartinda + burada) ---
                        if (jeton.IsCancellationRequested)
                        {
                            break;
                        }

                        // --- 2) Dusunme suresi ---
                        int dusunmeMs = DusunmeSuresiUret(rastgele);
                        if (dusunmeMs > 0)
                        {
                            await Task.Delay(dusunmeMs, jeton).ConfigureAwait(false);
                        }

                        if (jeton.IsCancellationRequested)
                        {
                            break;
                        }

                        // Ogrenci/ders ONCEDEN bellege alinmis listeden secilir;
                        // her donguda DB'den ogrenci listesi CEKILMEZ.
                        int[] ogrenciler = _ogrenciIdleri;
                        int[] dersler = _dersIdleri;

                        if (ogrenciler.Length == 0 || dersler.Length == 0)
                        {
                            break;
                        }

                        // Motor kapandiysa (tolerans dolup Kapat calistiysa) kapi
                        // null olur; bu gorev SESSIZCE cikar, hata dongusune girmez.
                        SemaphoreSlim kapi = _dbKapisi;
                        if (kapi == null)
                        {
                            break;
                        }

                        int ogrenciId = ogrenciler[rastgele.Next(ogrenciler.Length)];
                        int dersId = dersler[rastgele.Next(dersler.Length)];

                        // --- 3) DB KAPISI (Katman 2) ---
                        bool kapiAlindi = false;
                        Interlocked.Increment(ref _kapidaBekleyen);
                        try
                        {
                            await kapi.WaitAsync(jeton).ConfigureAwait(false);
                            kapiAlindi = true;
                        }
                        finally
                        {
                            Interlocked.Decrement(ref _kapidaBekleyen);
                        }

                        // --- 4) Islem + sure olcumu ---
                        // SimDersSec SENKRONDUR (EF6). Bu cagri bir ThreadPool is
                        // parcacigini bloklar; blokaj kapi kapasitesi kadardir ve
                        // bu KASITLIDIR (bkz. sinif dokumantasyonu).
                        try
                        {
                            Interlocked.Increment(ref _aktifDbIslemi);

                            Stopwatch kronometre = Stopwatch.StartNew();
                            SonucModel<YoraSecimSonucu> cevap =
                                secimServisi.SimDersSec(kosuId, ogrenciId, dersId);
                            kronometre.Stop();

                            // --- 5 + 6) Loglama ve sayaclar ---
                            SonucuIsle(kosuId, cevap, kronometre.ElapsedMilliseconds);
                        }
                        finally
                        {
                            Interlocked.Decrement(ref _aktifDbIslemi);

                            // --- 7) Kapiyi birak ---
                            if (kapiAlindi)
                            {
                                try
                                {
                                    kapi.Release();
                                }
                                catch (Exception ex)
                                {
                                    Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM +
                                        " DB kapisi birakilamadi: " + ex.Message);
                                }
                            }
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        // Temiz cikis: iptal jetonu tetiklendi.
                        break;
                    }
                    catch (ObjectDisposedException)
                    {
                        // Motor altimizdan kapandi; sessizce cik.
                        break;
                    }
                    catch (Exception ex)
                    {
                        HataYiIsle(kosuId, yuva.Indeks, ex);
                        hataOldu = true;
                    }

                    if (hataOldu)
                    {
                        // Kalici bir hatada (orn. DB erisilemez) dongu sicak
                        // donmesin: kapi BIRAKILDIKTAN SONRA kisa bir geri cekilme.
                        try
                        {
                            await Task.Delay(DenetciPeriyotMs, jeton).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException)
                        {
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Buraya normalde hic gelinmez; yine de gorev FAULTED bitmesin.
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " Sanal kullanici #" + yuva.Indeks +
                    " dongusu beklenmeyen sekilde sonlandi: " + ex.Message);
            }
            finally
            {
                Yuva kaldirilan;
                _yuvalar.TryRemove(yuva.Indeks, out kaldirilan);

                try
                {
                    yuva.Kaynak.Dispose();
                }
                catch (Exception ex)
                {
                    Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " Yuva jetonu dispose edilemedi: " + ex.Message);
                }
            }
        }

        /// <summary>
        /// Alt/ust sinirli, SEED'li dusunme suresi. Ust sinir alttan kucuk
        /// yapilandirilmissa alta yukseltilir (yapilandirma hatasi motoru durdurmaz).
        /// </summary>
        private static int DusunmeSuresiUret(Random rastgele)
        {
            int alt = YoraAyar.DusunmeAltMs;
            int ust = YoraAyar.DusunmeUstMs;

            if (ust < alt)
            {
                ust = alt;
            }

            return alt == ust ? alt : rastgele.Next(alt, ust + 1);
        }

        // =====================================================================
        // Sonuc → log + sayac
        // =====================================================================

        /// <summary>
        /// <see cref="YoraSimSecimServisi"/> sonucunu dogru uretici ile loglar ve
        /// <see cref="YoraKosuDurumu"/> sayaclarini gunceller.
        /// <para>
        /// <b>Sayac semantigi:</b> <see cref="YoraKosuDurumu.HataliIslem"/> burada
        /// "secim GERCEKLESMEDI" demektir, "sistem hata verdi" DEMEK DEGILDIR. Bir
        /// [BR-XX] reddi sistemin DOGRU calismasidir; ayrimi log seviyesi tasir
        /// (Seviye 2 = is kurali reddi / sari, Seviye 3 = gercek hata / kirmizi).
        /// </para>
        /// </summary>
        private static void SonucuIsle(Guid kosuId, SonucModel<YoraSecimSonucu> cevap, long olculenMs)
        {
            YoraSecimSonucu veri = cevap != null ? cevap.Veri : null;

            if (veri == null)
            {
                // Servis sozlesmesi geregi buraya gelinmez; gelinirse GERCEK bir
                // altyapi olayidir, gizlenmez.
                int olculenSureMs = SureyiKirp(olculenMs);
                YoraLogServisi.SistemOlayi(kosuId, null,
                    "Simulasyon secimi sonucsuz dondu (Veri=null).", false, olculenSureMs);
                YoraKosuDurumu.IslemKaydet(false);
                YoraTelemetriServisi.IslemOrnegiEkle(olculenSureMs);
                return;
            }

            // Sure servisin kendi olctugu degerdir (tum retry denemelerini kapsar);
            // yalnizca o yoksa bizim kronometremize duseriz. Ikisi de OLCULMUS'tur.
            int sureMs = veri.SureMs > 0 ? veri.SureMs : SureyiKirp(olculenMs);

            // FFB 2.3: telemetri servisi TUM tamamlanan (basarili+reddedilen)
            // islemleri gorsun ki IslemSaniyede/OrtalamaGecikmeMs/P95GecikmeMs
            // gercek bir olcum olsun (yalnizca basarililari saymak TPS'i
            // olduğundan dusuk gosterirdi).
            YoraTelemetriServisi.IslemOrnegiEkle(sureMs);

            if (veri.Basarili)
            {
                YoraLogServisi.BasariliSecim(kosuId, null, veri.OgrenciNo, veri.DersKodu, veri.Mesaj, sureMs);
                YoraKosuDurumu.IslemKaydet(true);
                return;
            }

            YoraKosuDurumu.IslemKaydet(false);

            if (string.Equals(veri.BrKodu, YoraSimSecimServisi.KOD_DEADLOCK, StringComparison.Ordinal))
            {
                // Jüriye GOSTERILECEK gercek bir olay: retry hakki tukendi.
                YoraLogServisi.SistemOlayi(kosuId, "DEADLOCK_RETRY",
                    "Deadlock/timeout: " + veri.Mesaj, false, sureMs);
                YoraTelemetriServisi.DeadlockArttir();
                return;
            }

            if (string.Equals(veri.BrKodu, YoraSimSecimServisi.KOD_HATA, StringComparison.Ordinal) ||
                string.Equals(veri.BrKodu, YoraSimSecimServisi.KOD_KAPALI, StringComparison.Ordinal))
            {
                YoraLogServisi.SistemOlayi(kosuId, null, veri.Mesaj, false, sureMs);
                return;
            }

            // Kalan her sey bir IS KURALI reddidir (BR-XX) → Seviye 2 / sari.
            YoraLogServisi.IsKuraliReddi(kosuId, SenaryoKoduCoz(veri.BrKodu), veri.BrKodu,
                veri.OgrenciNo, veri.DersKodu, veri.Mesaj, sureMs);
        }

        /// <summary>
        /// BR kodundan <see cref="YoraFazKatalogu"/> senaryo kodunu KODDAN cozer
        /// (Bolum 9 — determinizm: faz etiketi AI'dan degil bu eslesmeden gelir).
        /// <para>
        /// Eslesme BILEREK EKSIKTIR. Yalnizca duz yuk yolunda uretilmesi DURUST
        /// olan kodlar eslenir. Ornegin [BR-13] burada <c>IDOR_DENEMESI</c>'ne
        /// eslenmez: bu motor ogrencileri golge katalogtan secer, dolayisiyla
        /// bir [BR-13] reddi saldiri degil VERI TUTARSIZLIGI demektir; onu
        /// "IDOR denemesi" diye etiketlemek jüriyi yaniltirdi (Bolum 6).
        /// Gercek saldiri senaryolari Parca 4'un isidir. Eslesmeyen kod null
        /// doner → log satiri faz etiketi TASIMAZ (hata vermez).
        /// </para>
        /// </summary>
        private static string SenaryoKoduCoz(string brKodu)
        {
            if (string.IsNullOrEmpty(brKodu))
            {
                return null;
            }

            switch (brKodu)
            {
                case "BR-02": return "SECIM_PENCERESI";
                case "BR-04": return "MUKERRER_SECIM";
                case "BR-06": return "KREDI_LIMITI";
                case "BR-07": return "SAAT_CAKISMASI";
                case "BR-08": return "KONTENJAN_YARISI";
                default: return null;
            }
        }

        /// <summary>
        /// Dongu govdesinden sizan exception'i loglar. Deadlock/timeout AYRI
        /// yakalanir ve <c>DEADLOCK_RETRY</c> senaryo koduyla yazilir.
        /// <para>
        /// <see cref="YoraSimSecimServisi"/> normalde exception SIZDIRMAZ; bu dal
        /// ikinci savunma hattidir (kapi, kronometre veya beklenmedik bir altyapi
        /// hatasi icin).
        /// </para>
        /// </summary>
        private static void HataYiIsle(Guid kosuId, int yuvaIndeksi, Exception ex)
        {
            try
            {
                var sqlEx = ex.GetBaseException() as SqlException;

                if (sqlEx != null && (sqlEx.Number == 1205 || sqlEx.Number == -2 || sqlEx.Number == 1204))
                {
                    YoraLogServisi.SistemOlayi(kosuId, "DEADLOCK_RETRY",
                        "Sanal kullanici #" + yuvaIndeksi + " deadlock/timeout aldi (SQL " +
                        sqlEx.Number + "): " + ex.Message);
                    YoraTelemetriServisi.DeadlockArttir();
                    return;
                }

                YoraLogServisi.SistemOlayi(kosuId, null,
                    "Sanal kullanici #" + yuvaIndeksi + " beklenmeyen hata: " + ex.Message);
            }
            catch (Exception logEx)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " HataYiIsle loglama hatasi: " + logEx.Message);
            }
        }

        // =====================================================================
        // Durma
        // =====================================================================

        /// <summary>
        /// Tum sanal kullanici gorevlerinin sonlanmasini
        /// <see cref="YoraAyar.DurmaToleransSn"/> saniye bekler. Tolerans dolarsa
        /// gorevleri ZORLA OLDURMEZ; sonlanmayan sayiyi olcup raporlar.
        /// </summary>
        private async Task YuvalariBekle(Guid kosuId)
        {
            int toleransSn = YoraAyar.DurmaToleransSn;

            Task[] gorevler = _yuvalar.Values
                .Select(y => y.Gorev)
                .Where(g => g != null)
                .ToArray();

            if (gorevler.Length == 0)
            {
                Interlocked.Exchange(ref _sonlanmayanGorevSayisi, 0);
                return;
            }

            Task tumu = Task.WhenAll(gorevler);

            // Gorevler zaten kendi icinde her seyi yakaliyor; yine de olasi bir
            // FAULTED durumda "unobserved task exception" olusmasin.
            // Bilerek await EDILMEZ: amaci beklemek degil, hatayi GOZLEMLEMEK.
            Task gozlemci = tumu.ContinueWith(
                t => Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM +
                    " Sanal kullanici gorevi FAULTED bitti: " + t.Exception.Message),
                TaskContinuationOptions.OnlyOnFaulted);

            Task biten = await Task
                .WhenAny(tumu, Task.Delay(TimeSpan.FromSeconds(toleransSn)))
                .ConfigureAwait(false);

            if (biten == tumu)
            {
                Interlocked.Exchange(ref _sonlanmayanGorevSayisi, 0);
                return;
            }

            int kalan = _yuvalar.Count;
            Interlocked.Exchange(ref _sonlanmayanGorevSayisi, kalan);

            YoraLogServisi.SistemOlayi(kosuId, null,
                "Durma toleransi (" + toleransSn + " sn) doldu; " + kalan +
                " sanal kullanici gorevi henuz sonlanmadi. Gorevler ZORLA OLDURULMEDI, " +
                "sonlandiklarinda kendiliginden cikacaklar.", true);

            LogHelper.Uyari(YoraSabitler.LOG_ONEKI_SIM + " Durma toleransi doldu, sonlanmayan gorev=" + kalan + ".");
        }

        private void IptalEt()
        {
            try
            {
                CancellationTokenSource kaynak = _anaKaynak;
                if (kaynak != null)
                {
                    kaynak.Cancel();
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " IptalEt hatasi: " + ex.Message);
            }
        }

        /// <summary>Motor kaynaklarini birakir ve surec ayarlarini eski haline dondurur.</summary>
        private void Kapat()
        {
            try
            {
                GeriDonusumdenCik();
                ThreadHavuzunuGeriAl();

                // ONEMLI: tolerans dolduysa hala calisan gorevler bu iki nesneyi
                // KULLANIYOR olabilir. Zorla oldurmek yasak oldugu icin (Bolum 10)
                // dispose da yalnizca ortalik BOSALDIYSA yapilir; aksi halde
                // referanslar birakilir ve GC toplar. Kalan gorevler _dbKapisi'ni
                // null gorup sessizce cikar.
                bool bostaMi = _yuvalar.IsEmpty;

                CancellationTokenSource kaynak = _anaKaynak;
                _anaKaynak = null;
                if (kaynak != null && bostaMi)
                {
                    kaynak.Dispose();
                }

                SemaphoreSlim kapi = _dbKapisi;
                _dbKapisi = null;
                if (kapi != null && bostaMi)
                {
                    kapi.Dispose();
                }

                Interlocked.Exchange(ref _kapidaBekleyen, 0);
                Interlocked.Exchange(ref _aktifDbIslemi, 0);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " Kapat hatasi: " + ex.Message);
            }
        }

        // =====================================================================
        // Golge katalog on-yuklemesi
        // =====================================================================

        /// <summary>
        /// Golge ogrenci ve ders kimliklerini TEK SEFERDE bellege alir. Sicak
        /// yolda (her donguda) DB'den liste cekilmesi hem gereksiz yuktur hem de
        /// olculen sureye YORA'nin kendi maliyetini karistirirdi.
        /// </summary>
        private bool KataloguYukle(Guid kosuId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    _ogrenciIdleri = db.Database.SqlQuery<int>(SqlOgrenciIdleri).ToArray();
                    _dersIdleri = db.Database.SqlQuery<int>(SqlDersIdleri).ToArray();
                }

                if (_ogrenciIdleri.Length == 0 || _dersIdleri.Length == 0)
                {
                    YoraLogServisi.SistemOlayi(kosuId, null,
                        "Golge katalog bos (ogrenci=" + _ogrenciIdleri.Length + ", ders=" + _dersIdleri.Length +
                        "); yuk uretilemez. Once tohumlama calistirilmalidir.", true);

                    LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM +
                        " Golge katalog bos; yuk uretici baslatilamadi.");

                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " Golge katalog okunamadi.", ex);
                YoraLogServisi.SistemOlayi(kosuId, null,
                    "Golge katalog okunamadi: " + ex.Message, true);
                return false;
            }
        }

        // =====================================================================
        // ThreadPool hazirligi
        // =====================================================================

        /// <summary>
        /// ThreadPool'un MINIMUM isci sayisini kapi kapasitesinin uzerine ceker.
        /// <para>
        /// <b>Gerekce:</b> kapidan gecen her islem senkron EF6 cagrisidir ve bir
        /// is parcacigini bloklar. .NET havuzu minimumun uzerinde saniyede yalnizca
        /// birkac is parcacigi enjekte eder; minimum yukseltilmezse kapi kapasitesi
        /// 120 olsa bile ilk saniyelerde 120 esz. islem OLUSAMAZ ve olculen sureler
        /// DB'nin degil havuz enjeksiyonunun gecikmesini gosterir (Bolum 6 ihlali).
        /// </para>
        /// <para>
        /// Deger yalnizca YUKARI cekilir, asla dusurulmez; onceki deger saklanip
        /// <see cref="Kapat"/>'ta geri yazilir.
        /// </para>
        /// </summary>
        private void ThreadHavuzunuHazirla(int kapiKapasitesi)
        {
            try
            {
                int isci;
                int io;
                ThreadPool.GetMinThreads(out isci, out io);

                _oncekiMinIsci = isci;
                _oncekiMinIo = io;
                _minThreadDegistirildi = false;

                int gereken = kapiKapasitesi + (Environment.ProcessorCount * 2);

                if (isci < gereken && ThreadPool.SetMinThreads(gereken, io))
                {
                    _minThreadDegistirildi = true;
                    LogHelper.Bilgi(YoraSabitler.LOG_ONEKI_SIM + " ThreadPool minimum isci sayisi " +
                                    isci + " -> " + gereken + " yukseltildi (kosu suresince).");
                }
            }
            catch (Exception ex)
            {
                // Basarisiz olursa motor yine calisir, sadece rampa daha yavas isinir.
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " ThreadHavuzunuHazirla hatasi: " + ex.Message);
            }
        }

        private void ThreadHavuzunuGeriAl()
        {
            try
            {
                if (!_minThreadDegistirildi)
                {
                    return;
                }

                ThreadPool.SetMinThreads(_oncekiMinIsci, _oncekiMinIo);
                _minThreadDegistirildi = false;
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " ThreadHavuzunuGeriAl hatasi: " + ex.Message);
            }
        }

        // =====================================================================
        // Uygulama geri donusumu (app pool recycle)
        // =====================================================================

        private void GeriDonusumeKaydol()
        {
            try
            {
                if (!_kayitliMi)
                {
                    HostingEnvironment.RegisterObject(this);
                    _kayitliMi = true;
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " GeriDonusumeKaydol hatasi: " + ex.Message);
            }
        }

        private void GeriDonusumdenCik()
        {
            try
            {
                if (_kayitliMi)
                {
                    HostingEnvironment.UnregisterObject(this);
                    _kayitliMi = false;
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " GeriDonusumdenCik hatasi: " + ex.Message);
            }
        }

        /// <summary>
        /// Uygulama geri donusturuluyor (app pool recycle / shutdown). Motor
        /// sessizce olur; kosu YARIM KALDIGI icin <see cref="YoraKosuDurumu"/>
        /// "Hata" durumuna gecirilir — jüri ekraninda "Calisiyor" yazarken
        /// hicbir sey uretmeyen bir kosu gormemelidir.
        /// <para>
        /// Acikca <see cref="IRegisteredObject"/> uzerinden uygulanir: public API
        /// yuzeyi Turkce ve dar kalir.
        /// </para>
        /// </summary>
        void IRegisteredObject.Stop(bool immediate)
        {
            try
            {
                if (Volatile.Read(ref _calisiyorBayrak) == 1)
                {
                    LogHelper.Uyari(YoraSabitler.LOG_ONEKI_SIM +
                        " Uygulama geri donusumu algilandi; yuk uretici sonlandiriliyor. KosuID=" + _kosuId + ".");

                    YoraKosuDurumu.IsaretleHata(
                        "Uygulama geri donusumu (app pool recycle) nedeniyle yuk uretici sonlandi.");

                    IptalEt();

                    foreach (Yuva yuva in _yuvalar.Values)
                    {
                        yuva.DurdurSinyali();
                    }
                }

                if (immediate)
                {
                    GeriDonusumdenCik();
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " IRegisteredObject.Stop hatasi: " + ex.Message);
            }
        }

        // =====================================================================
        // Yardimcilar
        // =====================================================================

        /// <summary>Hedefi tavana kirparak okur; motor DAIMA ust sinirlidir (Bolum 10).</summary>
        private static int HedefiOku()
        {
            int hedef = YoraKosuDurumu.EszamanliHedef;
            if (hedef < 0)
            {
                return 0;
            }

            int tavan = YoraAyar.MaksimumEszamanli;
            return hedef > tavan ? tavan : hedef;
        }

        /// <summary>YoraKosuLoglari.SureMs kolonu INT'tir; tasma olmadan kirpilir.</summary>
        private static int SureyiKirp(long ms)
        {
            if (ms < 0) return 0;
            if (ms > int.MaxValue) return int.MaxValue;
            return (int)ms;
        }

        // =====================================================================
        // Ic tipler
        // =====================================================================

        /// <summary>Tek bir sanal kullanicinin yuvasi.</summary>
        private sealed class Yuva
        {
            private int _durduruluyor;

            public int Indeks;

            public CancellationTokenSource Kaynak;

            /// <summary>
            /// Yuvanin gorevi. Yuva sozluge eklendikten HEMEN sonra atanir; cok
            /// kisa bir pencerede null gorulebilir, bekleyen taraf null'lari eler.
            /// </summary>
            public Task Gorev;

            /// <summary>Bu yuvaya dur sinyali verildi mi (hedef dustugu icin).</summary>
            public bool DurduruluyorMu
            {
                get { return Volatile.Read(ref _durduruluyor) == 1; }
            }

            /// <summary>
            /// NAZIK dur sinyali: gorev iptal jetonunu gorup mevcut islemini
            /// bitirdikten sonra kendiliginden cikar. Idempotenttir.
            /// </summary>
            public void DurdurSinyali()
            {
                try
                {
                    if (Interlocked.CompareExchange(ref _durduruluyor, 1, 0) == 0)
                    {
                        Kaynak.Cancel();
                    }
                }
                catch (Exception ex)
                {
                    Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " DurdurSinyali hatasi: " + ex.Message);
                }
            }
        }

        /// <summary>
        /// Motorun anlik OLCULMUS durumu. FFB 2.3'teki metrik toplayici bu
        /// nesneyi ornekleyecek. Tum alanlar sayilmis degerlerdir; tahmin yoktur.
        /// </summary>
        public sealed class YukAnlikDurumu
        {
            /// <summary>Motor su an calisiyor mu.</summary>
            public bool Calisiyor { get; set; }

            /// <summary>Tavana kirpilmis anlik eszamanlilik hedefi (Katman 1).</summary>
            public int HedefEszamanli { get; set; }

            /// <summary>Su an calisan (dur sinyali almamis) sanal kullanici gorevi sayisi.</summary>
            public int CalisanGorevSayisi { get; set; }

            /// <summary>Dur sinyali almis ama henuz sonlanmamis gorev sayisi.</summary>
            public int DurdurulanGorevSayisi { get; set; }

            /// <summary>DB kapisinin onunde bekleyen islem sayisi = KUYRUK DERINLIGI (Katman 2).</summary>
            public int KapiKuyrukDerinligi { get; set; }

            /// <summary>Kapidan gecmis, su an veritabaninda olan islem sayisi.</summary>
            public int AktifDbIslemi { get; set; }

            /// <summary>DB kapisinin kapasitesi (Yora.MaksimumDbEszamanli).</summary>
            public int DbKapiKapasitesi { get; set; }

            /// <summary>
            /// Son durdurmada tolerans suresi icinde sonlanmayan gorev sayisi.
            /// 0 = temiz durdu. Bu gorevler ZORLA OLDURULMEMISTIR.
            /// </summary>
            public int SonlanmayanGorevSayisi { get; set; }
        }
    }
}
