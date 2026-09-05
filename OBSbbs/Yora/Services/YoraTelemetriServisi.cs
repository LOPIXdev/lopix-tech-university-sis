using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Yora.Core;

namespace OBSbbs.Yora.Services
{
    /// <summary>
    /// YORA'nin metrik toplama/ornekleme servisi. Saniyede 1 kez
    /// (<see cref="System.Threading.Timer"/>) anlik goruntu alir,
    /// <see cref="YoraSabitler.TABLO_METRIK_ORNEKLERI"/> (YoraMetrikOrnekleri)
    /// tablosuna KALICI olarak yazar ve ayni anda <see cref="YoraYayinci"/> ile
    /// SignalR'a yayinlar.
    /// <para>
    /// <b>Iki hiz katmani:</b> ekran/grafik <see cref="YoraAyar.TickHz"/> (4 Hz)
    /// ile canlanir, ama KALICI kayit saniyede 1'dir. Gerekce: 10 dakikalik bir
    /// kosuda saniyede 1 orenkleme 600 satir eder (makul); 4 Hz'de bu 2400 satir
    /// olurdu — grafigin akiciligina hicbir katkisi olmayan, yalnizca DB'yi
    /// sisiren bir maliyet. Ekrana giden ANLIK deger <see cref="AnlikGoruntu"/>
    /// ile RAM'den gelir; kapanis raporu <see cref="SeriGetir"/> ile KALICI
    /// tablodan gelir.
    /// </para>
    /// <para>
    /// <b>Neden ayri bir Timer (YoraLogServisi'ninkiyle PAYLASILMADI):</b>
    /// <see cref="YoraLogServisi"/>'nin tahliye zamanlayicisi private'tir ve
    /// disaridan bir callback listesi kabul etmez; onu degistirmek bu gorevin
    /// dokunma listesinin disindadir (CLAUDE_YORA.md geregi "dur, sor"). Iki
    /// ayri 1 Hz System.Threading.Timer'in maliyeti (yilda birkac context
    /// switch) ihmal edilebilir; bu, YoraLogServisi.cs'e dokunmaktan cok daha
    /// ucuz bir tercihtir.
    /// </para>
    /// <para>
    /// <b>Olculen (gercek) vs turetilmis degerler — Bolum 6 geregi hicbiri
    /// uydurma DEGILDIR, ama kaynaklari farklidir:</b>
    /// <list type="bullet">
    /// <item><see cref="YoraMetrikOrnegi.EszamanliKullanici"/>: GERCEK OLCUM —
    /// <see cref="YoraYukUretici.AnlikDurum"/>'daki canli sayimdan.</item>
    /// <item><see cref="YoraMetrikOrnegi.IslemSaniyede"/>: GERCEK OLCUM — son
    /// 1 saniyelik kayan pencerede TAMAMLANAN (basarili+reddedilen) islem
    /// SAYISI; tahmin degil, ham sayimdir.</item>
    /// <item><see cref="YoraMetrikOrnegi.OrtalamaGecikmeMs"/> /
    /// <see cref="YoraMetrikOrnegi.P95GecikmeMs"/>: TURETILMIS — ayni
    /// penceredeki ham olculmus surelerin ortalamasi/95. yuzdeligi.</item>
    /// <item><see cref="YoraTelemetriAnlikGoruntusu.KuyrukDerinligi"/>: GERCEK
    /// OLCUM — DB kapisinda (SemaphoreSlim) bekleyen sayisi.</item>
    /// <item><see cref="YoraMetrikOrnegi.DeadlockSayisi"/>: GERCEK OLCUM —
    /// kosu basindan beri KUMULATIF sayac, her deadlock/timeout olayinda
    /// Interlocked ile artar.</item>
    /// <item><see cref="YoraMetrikOrnegi.HavuzKullanimYuzde"/>: TURETILMIS —
    /// aktif DB islemi / DB kapisi kapasitesi * 100. <b>BU SQL SERVER'IN
    /// GERCEK CONNECTION POOL'U DEGILDIR</b>, YORA'nin KENDI DB KAPISININ
    /// (bkz. YoraYukUretici Katman 2) doluluk oranidir. Ekranda "Islem Kapisi
    /// Doluluğu" (bkz. <see cref="EkranEtiketiHavuzKullanim"/>) diye
    /// etiketlenmelidir — yanlis isimle sunulan dogru sayi, yanlis sayidir.</item>
    /// <item><see cref="YoraMetrikOrnegi.CpuYuzde"/>: GERCEK OLCUM (varsa) —
    /// <c>PerformanceCounter("Processor","% Processor Time","_Total")</c>.
    /// Sayac kategorisine erisilemezse veya okuma hata verirse NULL yazilir,
    /// 0 YAZILMAZ (ekranda "—").</item>
    /// </list>
    /// </para>
    /// <para>
    /// <b>Sifir islemli pencere:</b> son 1 saniyede hic islem tamamlanmadiysa
    /// <see cref="YoraMetrikOrnegi.IslemSaniyede"/> GERCEKTEN 0'dir (bu bir
    /// olcumdur). <see cref="YoraMetrikOrnegi.OrtalamaGecikmeMs"/> kolonu
    /// semada NOT NULL oldugu icin bu durumda 0 yazilir — bu "olculmedi"
    /// DEGIL, "ortalamasi alinacak islem yoktu (0/0)" anlamina gelir ve
    /// DAIMA IslemSaniyede=0 ile birlikte okunmalidir.
    /// <see cref="YoraMetrikOrnegi.P95GecikmeMs"/> nullable oldugu icin bu
    /// durumda GERCEKTEN NULL yazilir (bos kumenin yuzdeligi tanimsizdir).
    /// </para>
    /// <para>
    /// <b>Lock-free sicak yol:</b> olcum toplama <see cref="Interlocked"/>
    /// sayaclar ve sabit boyutlu bir halka tampon ile yapilir; sicak yolda
    /// (<see cref="IslemOrnegiEkle"/>) lock ALINMAZ. Tampon boyutu
    /// (<see cref="TamponKapasitesi"/>) bir KULLANICI SAYISI sabiti DEGILDIR,
    /// saf bir muhendislik kapasitesidir (bkz. YoraSabitler.TelemetriTamponBoyutu
    /// ile ayni desen).
    /// </para>
    /// <para>
    /// Ornekleyici hata verirse simulasyon DURMAZ: hata Trace'e yazilir, o
    /// orneğin tamami atlanir, bir sonraki tick'te devam edilir. Hicbir public
    /// metot exception sizdirmaz (Bolum 10).
    /// </para>
    /// </summary>
    public static class YoraTelemetriServisi
    {
        /// <summary>Ekranin HavuzKullanimYuzde'yi gostermesi gereken DOGRU etiket. Bkz. sinif dokumantasyonu.</summary>
        public const string EkranEtiketiHavuzKullanim = "İşlem Kapısı Doluluğu";

        // =====================================================================
        // Sabitler
        // =====================================================================

        /// <summary>Ornekleme periyodu (ms). KALICI kayit hizi budur (bkz. sinif dokumantasyonu).</summary>
        private const int OrnekPeriyotMs = 1000;

        /// <summary>Latans penceresi (ms) = ornekleme periyoduyla AYNI: "son 1 sn" tanimi.</summary>
        private const int PencereMs = 1000;

        /// <summary>
        /// Halka tamponun kapasitesi. Bir KULLANICI SAYISI sabiti DEGILDIR —
        /// saf teknik kapasitedir: 400 esz. DB islemi × makul bir guvenlik
        /// payi altinda, 1 saniyede olusabilecek en yuksek gerçekci islem
        /// sayisinin cok ustundedir. Asilirsa en eski ornekler sessizce
        /// UZERINE YAZILIR (ring); bu sadece pencerenin disina zaten cikmis
        /// veriyi kaybeder, GERCEK bir veri kaybi degildir.
        /// </summary>
        private const int TamponKapasitesi = 16384;

        // =====================================================================
        // Lock-free latans tamponu (sicak yol)
        // =====================================================================

        private static readonly long[] _zamanTicks = new long[TamponKapasitesi];
        private static readonly int[] _sureMs = new int[TamponKapasitesi];
        private static long _yazSayaci;

        // =====================================================================
        // Kumulatif sayaclar (kosu basina sifirlanir)
        // =====================================================================

        private static long _deadlockSayaci;

        // =====================================================================
        // CPU performans sayaci — SURECIN OMRU boyunca TEK SEFER kurulur
        // =====================================================================

        private static readonly object _cpuKurulumKilidi = new object();
        private static PerformanceCounter _cpuSayaci;
        private static bool _cpuKurulumDenendi;

        // =====================================================================
        // Zamanlayici / durum
        // =====================================================================

        private static readonly object _kilit = new object();
        private static Timer _zamanlayici;
        private static bool _calisiyor;
        private static int _ornekAliniyorBayrak; // reentrancy koruma

        private static Guid _kosuId;

        /// <summary>Ekrana ilk acilista verilecek son anlik goruntu (RAM). Volatile ile yayinlanir.</summary>
        private static volatile YoraTelemetriAnlikGoruntusu _sonGoruntu;

        // =====================================================================
        // API 1 — Baslat
        // =====================================================================

        /// <summary>
        /// Ornekleme zamanlayicisini baslatir. Kosu basina sayaclari (deadlock,
        /// latans tamponu) sifirlar ki onceki kosunun verisi yeni kosuyu
        /// kirletmesin. Zaten calisiyorsa hicbir sey yapmaz (idempotent).
        /// </summary>
        public static void Baslat(Guid kosuId)
        {
            try
            {
                if (!YoraAyar.Aktif)
                {
                    return;
                }

                lock (_kilit)
                {
                    if (_calisiyor)
                    {
                        LogHelperUyari("Zaten calisiyor; ikinci Baslat cagrisi yok sayildi.");
                        return;
                    }

                    _kosuId = kosuId;

                    // Onceki kosunun izini sil: RAM latans tamponu ve deadlock sayaci.
                    Array.Clear(_zamanTicks, 0, _zamanTicks.Length);
                    Array.Clear(_sureMs, 0, _sureMs.Length);
                    Interlocked.Exchange(ref _yazSayaci, 0);
                    Interlocked.Exchange(ref _deadlockSayaci, 0);
                    _sonGoruntu = null;

                    CpuSayaciniHazirla();

                    _zamanlayici = new Timer(OrnekAl, null, OrnekPeriyotMs, OrnekPeriyotMs);
                    _calisiyor = true;
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " YoraTelemetriServisi.Baslat hatasi: " + ex.Message);
            }
        }

        // =====================================================================
        // API 2 — Durdur
        // =====================================================================

        /// <summary>Ornekleme zamanlayicisini durdurur. Zaten kapaliysa hicbir sey yapmaz.</summary>
        public static void Durdur()
        {
            try
            {
                lock (_kilit)
                {
                    if (_zamanlayici != null)
                    {
                        _zamanlayici.Dispose();
                        _zamanlayici = null;
                    }

                    _calisiyor = false;
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " YoraTelemetriServisi.Durdur hatasi: " + ex.Message);
            }
        }

        // =====================================================================
        // API 3 — AnlikGoruntu (ekranin ilk acilista cektigi RAM goruntusu)
        // =====================================================================

        /// <summary>
        /// Son alinan orneğin RAM kopyasi. Ekran SignalR baglanmadan once (veya
        /// F5 sonrasi yeniden baglanirken) bunu ceker. Hic ornek alinmadiysa
        /// null doner (uydurma bir "ilk deger" YOKTUR).
        /// </summary>
        public static YoraTelemetriAnlikGoruntusu AnlikGoruntu()
        {
            try
            {
                return _sonGoruntu;
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " AnlikGoruntu hatasi: " + ex.Message);
                return null;
            }
        }

        // =====================================================================
        // API 3B — SonGoruntuyuSifirla
        // =====================================================================

        /// <summary>
        /// FFB 5.1-ek5 — <c>YoraKosuServisi.SeansiSifirla</c> tarafindan cagirilir:
        /// <see cref="_sonGoruntu"/>'yu (RAM'deki son anlik goruntu) <c>null</c>'a
        /// dondurur. <b>KALICI tabloya (YoraMetrikOrnekleri) DOKUNMAZ</b> — o
        /// zaten <see cref="SistemiEskiHalineDondur"/>'un (ayni TRUNCATE
        /// zinciri icinde) sildigi 7 golge tablodan biridir; bu metot yalnizca
        /// onceki koşunun RAM goruntusunun <see cref="AnlikGoruntu"/> uzerinden
        /// yeni (henuz ilk ornegini almamis) bir koşuya sizmasini onler —
        /// aksi halde ekran, koşu henuz baslamadan onceki koşunun son
        /// degerlerini gosterirdi (Bolum 6 ihlali: olculmemis bir deger
        /// gostermek). Ornekleme zamanlayicisini (<see cref="Baslat"/>/
        /// <see cref="Durdur"/>) ETKILEMEZ. Exception sizdirmaz.
        /// </summary>
        public static void SonGoruntuyuSifirla()
        {
            try
            {
                _sonGoruntu = null;
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " SonGoruntuyuSifirla hatasi: " + ex.Message);
            }
        }

        // =====================================================================
        // API 4 — SeriGetir (kapanis raporu icin KALICI tablodan tum seri)
        // =====================================================================

        private const string SqlSeriGetir =
            "SELECT KosuID, ZamanUtc, EszamanliKullanici, IslemSaniyede, OrtalamaGecikmeMs, " +
            "P95GecikmeMs, HavuzKullanimYuzde, CpuYuzde, DeadlockSayisi " +
            "FROM dbo.[" + YoraSabitler.TABLO_METRIK_ORNEKLERI + "] WHERE KosuID = @p0 ORDER BY ZamanUtc ASC";

        /// <summary>
        /// Bir kosunun KALICI tablodaki (YoraMetrikOrnekleri) tum zaman serisini
        /// zaman sirasiyla dondurur. Hata halinde bos liste doner (ASLA null).
        /// </summary>
        public static List<YoraMetrikOrnegi> SeriGetir(Guid kosuId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    return db.Database.SqlQuery<YoraMetrikOrnegi>(SqlSeriGetir, kosuId).ToList();
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " SeriGetir hatasi: " + ex.Message);
                return new List<YoraMetrikOrnegi>();
            }
        }

        // =====================================================================
        // API 5 — ZirveDegerler (rapor/"rekor" gosterimi)
        // =====================================================================

        private const string SqlZirveDegerler =
            "SELECT ISNULL(MAX(EszamanliKullanici), 0) AS MaksEszamanliKullanici, " +
            "ISNULL(MAX(IslemSaniyede), 0) AS MaksIslemSaniyede, " +
            "MAX(P95GecikmeMs) AS MaksGecikmeMs, " +
            "ISNULL(MAX(DeadlockSayisi), 0) AS ToplamDeadlock " +
            "FROM dbo.[" + YoraSabitler.TABLO_METRIK_ORNEKLERI + "] WHERE KosuID = @p0";

        /// <summary>
        /// Bir kosunun zirve degerlerini KALICI tablodan tek sorguda hesaplar.
        /// <see cref="YoraZirveDegerleri.ToplamDeadlock"/> aslinda bir TOPLAM
        /// DEGIL, MAX'tir: DeadlockSayisi zaten kumulatif bir sayac oldugu icin
        /// serideki en yuksek deger = kosu boyunca gerceklesen toplam deadlock
        /// sayisidir (SUM alinirsa mukerrer sayilirdi).
        /// Hic ornek yoksa sifir/null degerlerle dolu bir nesne doner (uydurma
        /// yapilmaz).
        /// </summary>
        public static YoraZirveDegerleri ZirveDegerler(Guid kosuId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var sonuc = db.Database.SqlQuery<YoraZirveDegerleri>(SqlZirveDegerler, kosuId).FirstOrDefault();
                    return sonuc ?? new YoraZirveDegerleri();
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " ZirveDegerler hatasi: " + ex.Message);
                return new YoraZirveDegerleri();
            }
        }

        // =====================================================================
        // Sicak yol kancalari — YoraYukUretici tarafindan HER TAMAMLANAN islem icin cagrilir
        // =====================================================================

        /// <summary>
        /// Tamamlanan (basarili VEYA is kurali reddi) bir islemin olculmus
        /// suresini lock-free halka tampona yazar. Sicak yoldan cagrilir, LOCK
        /// ALMAZ. Exception sizdirmaz.
        /// </summary>
        public static void IslemOrnegiEkle(int sureMs)
        {
            try
            {
                long sira = Interlocked.Increment(ref _yazSayaci) - 1;
                int idx = (int)(sira % TamponKapasitesi);

                // Iki ayri dizide (torn-read riski teorik olarak vardir ama
                // ihmal edilebilir — bkz. sinif dokumantasyonu "lock-free sicak
                // yol"): bu, saf performans/telemetri amacli kabul edilmis bir
                // odundur, is kurali/finansal bir deger DEGILDIR.
                _zamanTicks[idx] = DateTime.UtcNow.Ticks;
                _sureMs[idx] = sureMs < 0 ? 0 : sureMs;
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " IslemOrnegiEkle hatasi: " + ex.Message);
            }
        }

        /// <summary>Kumulatif deadlock/timeout sayacini bir artirir. Sicak yoldan cagrilir.</summary>
        public static void DeadlockArttir()
        {
            try
            {
                Interlocked.Increment(ref _deadlockSayaci);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " DeadlockArttir hatasi: " + ex.Message);
            }
        }

        // =====================================================================
        // Zamanlayici geri cagrisi — saniyede 1 kez calisir
        // =====================================================================

        /// <summary>
        /// Bir onceki tick henuz bitmediyse (orn. DB yavassa) bu tick'i atlar;
        /// ust uste binen INSERT'ler ve DB baski birikmesi bu sekilde onlenir.
        /// </summary>
        private static void OrnekAl(object state)
        {
            if (Interlocked.CompareExchange(ref _ornekAliniyorBayrak, 1, 0) != 0)
            {
                return;
            }

            try
            {
                Guid kosuId = _kosuId;
                DateTime simdiUtc = DateTime.UtcNow;

                // --- 1) Pencereyi tara (lock-free okuma) ---
                List<int> pencere = PenceredekiSureleriTopla(simdiUtc);

                // --- 2) YoraYukUretici'den GERCEK, canli sayimlar ---
                YoraYukUretici.YukAnlikDurumu motorDurumu = YoraYukUretici.Ornek.AnlikDurum();

                int eszamanli = motorDurumu.CalisanGorevSayisi;
                int kuyrukDerinligi = motorDurumu.KapiKuyrukDerinligi;

                decimal? havuzYuzde = null;
                if (motorDurumu.DbKapiKapasitesi > 0)
                {
                    havuzYuzde = Math.Round(
                        (decimal)motorDurumu.AktifDbIslemi / motorDurumu.DbKapiKapasitesi * 100m, 2);
                }

                // --- 3) Latans istatistikleri (turetilmis) ---
                int islemSayisi = pencere.Count;
                int ortalamaMs;
                int? p95Ms;

                if (islemSayisi == 0)
                {
                    // Bkz. sinif dokumantasyonu "Sifir islemli pencere".
                    ortalamaMs = 0;
                    p95Ms = null;
                }
                else
                {
                    ortalamaMs = (int)Math.Round(pencere.Average());

                    pencere.Sort();
                    int p95Indeks = (int)Math.Ceiling(0.95 * islemSayisi) - 1;
                    if (p95Indeks < 0) p95Indeks = 0;
                    if (p95Indeks >= islemSayisi) p95Indeks = islemSayisi - 1;
                    p95Ms = pencere[p95Indeks];
                }

                // --- 4) CPU (gercek olcum VEYA null — asla 0 uydurulmaz) ---
                decimal? cpuYuzde = CpuOku();

                long deadlockToplam = Interlocked.Read(ref _deadlockSayaci);
                int deadlockSayisi = deadlockToplam > int.MaxValue ? int.MaxValue : (int)deadlockToplam;

                var kalici = new YoraMetrikOrnegi
                {
                    KosuID = kosuId,
                    ZamanUtc = simdiUtc,
                    EszamanliKullanici = eszamanli,
                    IslemSaniyede = islemSayisi,
                    OrtalamaGecikmeMs = ortalamaMs,
                    P95GecikmeMs = p95Ms,
                    HavuzKullanimYuzde = havuzYuzde,
                    CpuYuzde = cpuYuzde,
                    DeadlockSayisi = deadlockSayisi
                };

                // --- 5) Ekran icin RAM goruntusu: kalici alanlar + RAM-only KuyrukDerinligi ---
                var ramGoruntusu = new YoraTelemetriAnlikGoruntusu
                {
                    KosuID = kalici.KosuID,
                    ZamanUtc = kalici.ZamanUtc,
                    EszamanliKullanici = kalici.EszamanliKullanici,
                    IslemSaniyede = kalici.IslemSaniyede,
                    OrtalamaGecikmeMs = kalici.OrtalamaGecikmeMs,
                    P95GecikmeMs = kalici.P95GecikmeMs,
                    HavuzKullanimYuzde = kalici.HavuzKullanimYuzde,
                    CpuYuzde = kalici.CpuYuzde,
                    DeadlockSayisi = kalici.DeadlockSayisi,
                    KuyrukDerinligi = kuyrukDerinligi
                };

                _sonGoruntu = ramGoruntusu;

                // --- 6) KALICI yazma (saniyede 1 satir, tekil INSERT yeterli) ---
                Yaz(kalici);

                // --- 7) Ayni orneği SignalR'a da ver (RAM goruntusu — KuyrukDerinligi dahil) ---
                YoraYayinci.Ekle(YoraYayinci.OLAY_TIPI_METRIK, ramGoruntusu.KosuID, EkranNesnesiOlustur(ramGoruntusu));
            }
            catch (Exception ex)
            {
                // Ornekleyici COKMEZ: bu tick atlanir, bir sonrakinde devam edilir.
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " YoraTelemetriServisi.OrnekAl hatasi (bu ornek atlandi): " + ex.Message);
            }
            finally
            {
                Interlocked.Exchange(ref _ornekAliniyorBayrak, 0);
            }
        }

        /// <summary>
        /// Halka tamponu TAMAMEN tarar (lock-free) ve son <see cref="PencereMs"/>
        /// ms icinde yazilmis surelerini dondurur. O(kapasite) taramadir; saniyede
        /// bir kez calistigi icin maliyeti onemsizdir.
        /// </summary>
        private static List<int> PenceredekiSureleriTopla(DateTime simdiUtc)
        {
            var sonuc = new List<int>();

            long esikTicks = simdiUtc.Ticks - TimeSpan.FromMilliseconds(PencereMs).Ticks;

            long yazilanToplam = Interlocked.Read(ref _yazSayaci);
            int taranacak = yazilanToplam < TamponKapasitesi ? (int)yazilanToplam : TamponKapasitesi;

            for (int i = 0; i < taranacak; i++)
            {
                long zaman = Volatile.Read(ref _zamanTicks[i]);
                if (zaman >= esikTicks)
                {
                    sonuc.Add(_sureMs[i]);
                }
            }

            return sonuc;
        }

        // =====================================================================
        // KALICI yazma
        // =====================================================================

        private const string SqlOrnekEkle =
            "INSERT INTO dbo.[" + YoraSabitler.TABLO_METRIK_ORNEKLERI + "] " +
            "(KosuID, ZamanUtc, EszamanliKullanici, IslemSaniyede, OrtalamaGecikmeMs, P95GecikmeMs, " +
            "HavuzKullanimYuzde, CpuYuzde, DeadlockSayisi) " +
            "VALUES (@p0, @p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8)";

        /// <summary>
        /// Tek bir orneği KALICI tabloya yazar. Saniyede 1 satir oldugu icin
        /// tekil INSERT yeterlidir (SqlBulkCopy gereksiz karmasiklik olurdu).
        /// Yazma basarisiz olursa ornek KAYBOLUR ama simulasyon DURMAZ (bu
        /// metrik gecmisi icindir, is kurali sonucunu ETKILEMEZ).
        /// </summary>
        private static void Yaz(YoraMetrikOrnegi ornek)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    db.Database.ExecuteSqlCommand(SqlOrnekEkle,
                        ornek.KosuID,
                        ornek.ZamanUtc,
                        ornek.EszamanliKullanici,
                        ornek.IslemSaniyede,
                        ornek.OrtalamaGecikmeMs,
                        (object)ornek.P95GecikmeMs ?? DBNull.Value,
                        (object)ornek.HavuzKullanimYuzde ?? DBNull.Value,
                        (object)ornek.CpuYuzde ?? DBNull.Value,
                        ornek.DeadlockSayisi);
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " Metrik orneği yazilamadi (atlandi): " + ex.Message);
            }
        }

        /// <summary>
        /// <see cref="YoraTelemetriAnlikGoruntusu"/>'nu SignalR/JS tarafinin
        /// beklediği camelCase ekran nesnesine cevirir. "metrik" olayi ve
        /// <see cref="Hubs.YoraHub.DurumuGetir"/>'in dondurdugu <c>sonMetrik</c>
        /// AYNI bu bicimi kullanir — istemci tek bir sema ile ugrasir.
        /// </summary>
        public static object EkranNesnesiOlustur(YoraTelemetriAnlikGoruntusu g)
        {
            if (g == null)
            {
                return null;
            }

            return new
            {
                kosuId = g.KosuID,
                zamanUtc = g.ZamanUtc,
                eszamanliKullanici = g.EszamanliKullanici,
                islemSaniyede = g.IslemSaniyede,
                ortalamaGecikmeMs = g.OrtalamaGecikmeMs,
                p95GecikmeMs = g.P95GecikmeMs,
                kuyrukDerinligi = g.KuyrukDerinligi,
                havuzKullanimYuzde = g.HavuzKullanimYuzde,
                havuzKullanimEtiketi = EkranEtiketiHavuzKullanim,
                cpuYuzde = g.CpuYuzde,
                deadlockSayisi = g.DeadlockSayisi
            };
        }

        // =====================================================================
        // CPU performans sayaci
        // =====================================================================

        /// <summary>
        /// CPU sayacini SURECIN OMRU boyunca TEK SEFER kurar ve ilk okumayi
        /// atar (PerformanceCounter'in ilk NextValue() cagrisi daima 0 doner).
        /// Kurulum basarisiz olursa (kategori erisilemez/yetki yok) sayac null
        /// kalir; <see cref="CpuOku"/> bu kosu boyunca NULL doner, tekrar
        /// KURULUM DENENMEZ (gereksiz exception firtinasi onlenir).
        /// </summary>
        private static void CpuSayaciniHazirla()
        {
            if (_cpuKurulumDenendi)
            {
                return;
            }

            lock (_cpuKurulumKilidi)
            {
                if (_cpuKurulumDenendi)
                {
                    return;
                }

                _cpuKurulumDenendi = true;

                try
                {
                    var sayac = new PerformanceCounter("Processor", "% Processor Time", "_Total");
                    sayac.NextValue(); // ilk okuma daima 0 doner; atilir.
                    _cpuSayaci = sayac;
                }
                catch (Exception ex)
                {
                    Trace.TraceWarning(YoraSabitler.LOG_ONEKI +
                        " CPU performans sayaci kurulamadi (ortam/yetki sorunu olabilir); " +
                        "CpuYuzde bu surec boyunca NULL kalacak: " + ex.Message);
                    _cpuSayaci = null;
                }
            }
        }

        /// <summary>
        /// Kurulu CPU sayacindan bir okuma alir. Sayac kurulmadiysa veya okuma
        /// hata verirse NULL doner — 0 ASLA uydurulmaz (Bolum 6).
        /// </summary>
        private static decimal? CpuOku()
        {
            PerformanceCounter sayac = _cpuSayaci;
            if (sayac == null)
            {
                return null;
            }

            try
            {
                float deger = sayac.NextValue();
                return Math.Round((decimal)deger, 2);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " CPU sayaci okunamadi: " + ex.Message);
                return null;
            }
        }

        private static void LogHelperUyari(string mesaj)
        {
            try
            {
                LogHelper.Uyari(YoraSabitler.LOG_ONEKI + " YoraTelemetriServisi: " + mesaj);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " LogHelperUyari hatasi: " + ex.Message);
            }
        }

        // =====================================================================
        // Modeller — KALICI (DB kolonlariyla birebir) ve RAM-only (ekran) ayrimi
        // =====================================================================

        /// <summary>
        /// <see cref="YoraSabitler.TABLO_METRIK_ORNEKLERI"/> (YoraMetrikOrnekleri)
        /// tablosunun BIREBIR karsiligi. <see cref="Services.YoraTelemetriServisi.SeriGetir"/>
        /// ve KALICI yazma bu tipi kullanir. Ozellik adlari kolon adlariyla
        /// AYNIDIR (Database.SqlQuery&lt;T&gt; ad esleşmesi ile calisir).
        /// </summary>
        public sealed class YoraMetrikOrnegi
        {
            public Guid KosuID { get; set; }
            public DateTime ZamanUtc { get; set; }

            /// <summary>GERCEK OLCUM: YoraYukUretici.AnlikDurum().CalisanGorevSayisi.</summary>
            public int EszamanliKullanici { get; set; }

            /// <summary>GERCEK OLCUM: son 1 saniyede tamamlanan islem SAYISI.</summary>
            public decimal IslemSaniyede { get; set; }

            /// <summary>
            /// TURETILMIS: son 1 saniyedeki surelerin ortalamasi. 0 islemli
            /// pencerede 0 yazilir (bkz. sinif dokumantasyonu) — DAIMA
            /// IslemSaniyede ile birlikte okunmalidir.
            /// </summary>
            public int OrtalamaGecikmeMs { get; set; }

            /// <summary>
            /// TURETILMIS: son 1 saniyedeki surelerin 95. yuzdeligi (basit
            /// siralama). 0 islemli pencerede NULL'dir (bos kumenin yuzdeligi
            /// tanimsizdir) — ekranda "—".
            /// </summary>
            public int? P95GecikmeMs { get; set; }

            /// <summary>
            /// TURETILMIS: aktif DB islemi / DB kapisi kapasitesi * 100.
            /// <b>SQL Server'in gercek connection pool'u DEGILDIR</b> — YORA'nin
            /// KENDI DB kapisinin doluluk oranidir. Ekranda
            /// <see cref="Services.YoraTelemetriServisi.EkranEtiketiHavuzKullanim"/>
            /// ("İşlem Kapısı Doluluğu") etiketiyle gosterilmelidir.
            /// </summary>
            public decimal? HavuzKullanimYuzde { get; set; }

            /// <summary>
            /// GERCEK OLCUM (PerformanceCounter) VEYA NULL (olculemedi — 0
            /// ASLA uydurulmaz).
            /// </summary>
            public decimal? CpuYuzde { get; set; }

            /// <summary>GERCEK OLCUM: kosu basindan beri KUMULATIF deadlock/timeout sayaci.</summary>
            public int DeadlockSayisi { get; set; }
        }

        /// <summary>
        /// Ekranin cektigi RAM-only anlik goruntu. <see cref="YoraMetrikOrnegi"/>'nin
        /// tum alanlarini tasir ve ustune <see cref="KuyrukDerinligi"/> ekler.
        /// <para>
        /// <b>KuyrukDerinligi neden KALICI TABLODA YOK:</b>
        /// <c>YoraMetrikOrnekleri</c> semasi (Yora/Sql/FFB1_YoraGolgeSema.sql,
        /// zaten dagitilmis) bu kolonu icermez. Semaya ALTER eklemek bu gorevin
        /// dokunma listesinin disinda oldugu icin (CLAUDE_YORA.md "dur, sor"
        /// kurali), bu deger yalnizca RAM'de ve SignalR yayininda taşınır,
        /// kapanis raporunun (SeriGetir) serisine GIRMEZ. Bu, "ekrana giden
        /// anlik degerler RAM'den, rapora giden seri tablodan" ayrimiyla
        /// tutarlidir.
        /// </para>
        /// </summary>
        public sealed class YoraTelemetriAnlikGoruntusu
        {
            public Guid KosuID { get; set; }
            public DateTime ZamanUtc { get; set; }
            public int EszamanliKullanici { get; set; }
            public decimal IslemSaniyede { get; set; }
            public int OrtalamaGecikmeMs { get; set; }
            public int? P95GecikmeMs { get; set; }
            public decimal? HavuzKullanimYuzde { get; set; }
            public decimal? CpuYuzde { get; set; }
            public int DeadlockSayisi { get; set; }

            /// <summary>
            /// GERCEK OLCUM: DB kapisinda (SemaphoreSlim) bekleyen sanal
            /// kullanici sayisi. RAM-ONLY — bkz. sinif dokumantasyonu.
            /// </summary>
            public int KuyrukDerinligi { get; set; }
        }

        /// <summary>
        /// Bir kosunun zirve degerleri (rapor/"rekor" gosterimi). Tum alanlar
        /// KALICI tablodan MAX ile hesaplanir; <see cref="ToplamDeadlock"/> asli
        /// MAX'tir (bkz. <see cref="Services.YoraTelemetriServisi.ZirveDegerler"/> XML doc).
        /// </summary>
        public sealed class YoraZirveDegerleri
        {
            public int MaksEszamanliKullanici { get; set; }
            public decimal MaksIslemSaniyede { get; set; }
            public int? MaksGecikmeMs { get; set; }
            public int ToplamDeadlock { get; set; }
        }
    }
}
