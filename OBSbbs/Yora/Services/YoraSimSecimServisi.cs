using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Ortak;
using OBSbbs.Yora.Core;
using OBSbbs.Yora.Models;

namespace OBSbbs.Yora.Services
{
    /// <summary>
    /// <c>Services.DersSecimServisi.DersSec</c>'in GOLGE IKIZI.
    /// <para>
    /// Gercek servis DEGISTIRILMEMISTIR (CLAUDE_YORA.md Bolum 3: "DersSecimServisi.cs
    /// OKUNUR, KOPYALANIR, DEGISTIRILMEZ"). Buradaki zincir onun kural sirasini
    /// (R2: Adim 0 → Adim 8 → ATOMIK SINIR → kayit) BIREBIR tasir; tek fark
    /// hedef tablolarin golge tablolar olmasidir.
    /// </para>
    /// <para>
    /// <b>Gerceklik sozlesmesi (Bolum 6):</b> UPDLOCK/HOLDLOCK, atomik kontenjan
    /// UPDATE'i, deadlock retry (IslemCalistirici → OBSbbsRetryStrategy), kredi
    /// limiti ve saat cakismasi GERCEKTIR — taklit edilmez, kisayola sokulmaz.
    /// SAHNE olan tek sey verinin YoraSim* tablolarinda durmasidir.
    /// </para>
    /// <para>
    /// <b>Denetim kurali (Bolum 5):</b> bu servis DenetimHelper CAGIRMAZ ve
    /// YoraKosuLoglari'na SATIR SATIR INSERT ETMEZ. Log icerigini
    /// <see cref="YoraSecimSonucu"/> olarak DONDURUR; toplu yazmayi cagiran taraf
    /// (FFB 2.2) yapar.
    /// </para>
    /// <para>
    /// <b>Erisim deseni:</b> 7 golge tablonun hicbiri EDMX'te yoktur; hepsine ham
    /// PARAMETRELI SQL ile erisilir ve tablo adi DAIMA <see cref="YoraSabitler"/>
    /// sabitlerinden gelir (YoraTohumServisi ve YazaBridge ile ayni doktrin).
    /// Disaridan gelen hicbir deger SQL metnine string olarak KARISMAZ.
    /// </para>
    /// <para>
    /// Bu servis SignalR yayini YAPMAZ (FFB 2.4), paralel calistirma YAPMAZ
    /// (FFB 2.1) ve GERCEK tablolara TEK SATIR bile yazmaz.
    /// </para>
    /// </summary>
    public class YoraSimSecimServisi
    {
        // =====================================================================
        // Zincir disi (altyapisal) sonuc kodlari.
        // BR-* uzayi cekirdegin katalogudur (bkz. CLAUDE_FXB_REFERANS.md R3:
        // yeni BR kodlari BR-21'den devam eder); YORA oraya kod UYDURMAZ.
        // Altyapisal sonuclar bu yuzden "YORA-" onekiyle isaretlenir.
        // =====================================================================

        /// <summary>Tum retry denemeleri tukendikten sonra deadlock/timeout kurbani.</summary>
        public const string KOD_DEADLOCK = "YORA-DL";

        /// <summary>Beklenmeyen altyapi hatasi (zincir kurali degil).</summary>
        public const string KOD_HATA = "YORA-HATA";

        /// <summary>YORA kapaliyken (Yora.Enabled=false) yapilan cagri.</summary>
        public const string KOD_KAPALI = "YORA-KAPALI";

        /// <summary>
        /// Adim 9 [BR-32] bu fazda UYGULANMAMISTIR (FFB 3.2'ye ERTELENDI).
        /// Gerekce, zincirde Adim 9'un bulundugu satirda aciklanmistir. Sabit
        /// public'tir ki rapor/ekran tarafi "bu kural simule edilmiyor" bilgisini
        /// UYDURMADAN gosterebilsin (Bolum 6).
        /// </summary>
        public const bool BR32_UYGULANDI = false;

        // =====================================================================
        // Ham SQL. Tablo adlari YoraSabitler sabitlerinden gelir; asagidaki
        // ifadelerin tamami DERLEME ZAMANI sabitidir (const + const), calisma
        // zamaninda metne hicbir sey eklenmez.
        // =====================================================================

        // Adim 0 — gercek servisteki ile AYNI amac, AYNI konum, AYNI kilit ipucu.
        private const string SQL_OGRENCI_KILIT =
            "SELECT OgrenciID FROM dbo.[" + YoraSabitler.TABLO_SIM_OGRENCILER + "] WITH (UPDLOCK, HOLDLOCK) WHERE OgrenciID = @p0";

        private const string SQL_OGRENCI_OKU =
            "SELECT TOP 1 OgrenciID, OgrenciNo, BolumID, KrediLimiti, AlttanDersKodlari " +
            "FROM dbo.[" + YoraSabitler.TABLO_SIM_OGRENCILER + "] WHERE OgrenciID = @p0";

        private const string SQL_KOSU_DURUM =
            "SELECT TOP 1 Durum FROM dbo.[" + YoraSabitler.TABLO_KOSULARI + "] WHERE KosuID = @p0";

        private const string SQL_DERS_OKU =
            "SELECT TOP 1 DersID, DersKodu, DersAd, Kredi, Kontenjan, DoluKontenjan, BolumID " +
            "FROM dbo.[" + YoraSabitler.TABLO_SIM_DERSLER + "] WHERE DersID = @p0";

        private const string SQL_MUKERRER =
            "SELECT TOP 1 SecimID FROM dbo.[" + YoraSabitler.TABLO_SIM_SECIMLERI + "] " +
            "WHERE KosuID = @p0 AND OgrenciID = @p1 AND DersID = @p2 AND DonemID = @p3 " +
            "AND AktifMi = 1 AND DurumID IN (@p4, @p5)";

        // Gercek servisteki KrediHesapla'nin golge karsiligi (ayni filtre kumesi).
        private const string SQL_MEVCUT_KREDI =
            "SELECT ISNULL(SUM(d.Kredi), 0) " +
            "FROM dbo.[" + YoraSabitler.TABLO_SIM_SECIMLERI + "] s " +
            "INNER JOIN dbo.[" + YoraSabitler.TABLO_SIM_DERSLER + "] d ON d.DersID = s.DersID " +
            "WHERE s.KosuID = @p0 AND s.OgrenciID = @p1 AND s.DonemID = @p2 " +
            "AND s.AktifMi = 1 AND s.DurumID IN (@p3, @p4)";

        private const string SQL_MEVCUT_SAATLER =
            "SELECT sa.DersID, d.DersKodu, sa.Gun, sa.BaslangicSaati, sa.BitisSaati " +
            "FROM dbo.[" + YoraSabitler.TABLO_SIM_SECIMLERI + "] s " +
            "INNER JOIN dbo.[" + YoraSabitler.TABLO_SIM_DERS_SAATLERI + "] sa ON sa.DersID = s.DersID " +
            "INNER JOIN dbo.[" + YoraSabitler.TABLO_SIM_DERSLER + "] d ON d.DersID = s.DersID " +
            "WHERE s.KosuID = @p0 AND s.OgrenciID = @p1 AND s.DonemID = @p2 " +
            "AND s.AktifMi = 1 AND s.DurumID IN (@p3, @p4)";

        private const string SQL_YENI_SAATLER =
            "SELECT sa.DersID, d.DersKodu, sa.Gun, sa.BaslangicSaati, sa.BitisSaati " +
            "FROM dbo.[" + YoraSabitler.TABLO_SIM_DERS_SAATLERI + "] sa " +
            "INNER JOIN dbo.[" + YoraSabitler.TABLO_SIM_DERSLER + "] d ON d.DersID = sa.DersID " +
            "WHERE sa.DersID = @p0";

        // ATOMIK SINIR — gercek servisteki ifadenin birebir golge esi.
        // LINQ'ya CEVRILMEZ: "DoluKontenjan < Kontenjan" sartinin UPDATE ile
        // AYNI ifadede olmasi TOCTOU acigini kapatan seyin ta kendisidir.
        private const string SQL_KONTENJAN_ARTIR =
            "UPDATE dbo.[" + YoraSabitler.TABLO_SIM_DERSLER + "] SET DoluKontenjan = DoluKontenjan + 1 " +
            "WHERE DersID = @p0 AND DoluKontenjan < Kontenjan";

        private const string SQL_KALAN_KONTENJAN =
            "SELECT TOP 1 (Kontenjan - DoluKontenjan) FROM dbo.[" + YoraSabitler.TABLO_SIM_DERSLER + "] WHERE DersID = @p0";

        private const string SQL_SECIM_EKLE =
            "INSERT INTO dbo.[" + YoraSabitler.TABLO_SIM_SECIMLERI + "] " +
            "(KosuID, OgrenciID, DersID, DonemID, SecimTarihi, DurumID, AktifMi, AlttanMi) " +
            "VALUES (@p0, @p1, @p2, @p3, GETDATE(), @p4, 1, @p5)";

        // =====================================================================
        // "Cakisma kontrolu kapali" uyarisi kosu basina EN FAZLA BIR KEZ yazilir.
        // Satir basina LogHelper cagrisi 500 eszamanli iscide log dosyasini
        // sisirir ve Bolum 5'in ruhuna aykiridir; bayragin durumu zaten HER
        // YoraSecimSonucu satirinda tasinir.
        // =====================================================================
        private static readonly ConcurrentDictionary<Guid, byte> _cakismaUyarisiVerilen =
            new ConcurrentDictionary<Guid, byte>();

        // =====================================================================
        // TEK PUBLIC GIRIS
        // =====================================================================

        /// <summary>
        /// Golge dunyada tek bir ders secimi dener ve sonucun kunyesini dondurur.
        /// HICBIR KOSULDA EXCEPTION SIZDIRMAZ (CLAUDE_YORA.md Bolum 10): en kotu
        /// durumda <see cref="YoraSecimSonucu.Basarili"/> false ve
        /// <see cref="YoraSecimSonucu.BrKodu"/> <see cref="KOD_HATA"/> doner.
        /// </summary>
        /// <param name="kosuId">Kosu kimligi. Mukerrer/kredi/cakisma kontrollerinin tamami bu kosuya IZOLEDIR.</param>
        /// <param name="ogrenciId">Golge ogrenci kimligi (gercek OgrenciID tasinir).</param>
        /// <param name="dersId">Golge ders kimligi (gercek DersID tasinir).</param>
        public SonucModel<YoraSecimSonucu> SimDersSec(Guid kosuId, int ogrenciId, int dersId)
        {
            // Bolum 10: Yora.Enabled=false → YORA hicbir sey yapmaz.
            if (!YoraAyar.Aktif)
            {
                return Kunye(ogrenciId, dersId, KOD_KAPALI,
                    "YORA modulu kapali (Yora.Enabled=false); simulasyon islemi yapilmadi.",
                    0, 0, false);
            }

            // Cakisma bayragi TRANSACTION'IN DISINDA, kronometreden de ONCE okunur:
            // (a) Ayarlar cache'inin omru dolmussa YazaAyar'dan tek bir okuma yapar ve
            //     bu okuma UPDLOCK tutarken yapilirsa kilit penceresini uzatir,
            // (b) olculen sureye bu bir defalik cache tazelemesi karismasin,
            // (c) retry'da deger degisip ayni islemin iki denemesi farkli kurala
            //     tabi olmasin.
            bool cakismaAktif = Ayarlar.CakismaKontroluAktif;

            // Deneme sayaci ve kronometre de TRANSACTION BLOGUNUN DISINDADIR:
            // retry blogu bastan calistirdigi icin iceride olculen sure yalnizca
            // SON denemeyi gosterirdi (bkz. YoraSecimSonucu.SureMs).
            int deneme = 0;
            var kronometre = Stopwatch.StartNew();

            SonucModel<YoraSecimSonucu> cevap;

            try
            {
                cevap = IslemCalistirici.TransactionIle<YoraSecimSonucu>(db =>
                {
                    deneme++;
                    return Zincir(db, kosuId, ogrenciId, dersId, cakismaAktif);
                });
            }
            catch (Exception ex)
            {
                kronometre.Stop();

                var sqlEx = ex.GetBaseException() as SqlException;

                // Mukerrer kayit (filtreli essiz indeks UX_YoraSimSecimleri_Aktif).
                // Gercek servisteki 2601/2627 dalinin golge esi: iki is parcacigi
                // ayni (Kosu, Ogrenci, Ders) icin Adim 6'yi ayni anda gectiyse son
                // savunma hatti veritabanidir. Transaction geri alindigi icin atomik
                // kontenjan artisi da otomatik olarak iade edilmis olur.
                if (sqlEx != null && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
                {
                    return Kunye(ogrenciId, dersId, "BR-04",
                        "[BR-04] Bu ders bu kosuda zaten secilmis (essiz indeks ihlali).",
                        SureyiKirp(kronometre.ElapsedMilliseconds), deneme, cakismaAktif);
                }

                if (sqlEx != null && (sqlEx.Number == 1205 || sqlEx.Number == -2))
                {
                    // Retry hakki tukendi. Bu GERCEK bir sonuctur, gizlenmez.
                    LogHelper.Uyari(YoraSabitler.LOG_ONEKI_SIM + " Deadlock/timeout kurbani (SQL " +
                                    sqlEx.Number + "), OgrenciID=" + ogrenciId + ", DersID=" + dersId +
                                    ", Deneme=" + deneme + ".");

                    return Kunye(ogrenciId, dersId, KOD_DEADLOCK,
                        "Islem " + deneme + " denemede tamamlanamadi (SQL " + sqlEx.Number + ").",
                        SureyiKirp(kronometre.ElapsedMilliseconds), deneme, cakismaAktif);
                }

                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " SimDersSec beklenmeyen hata (OgrenciID=" +
                               ogrenciId + ", DersID=" + dersId + ").", ex);

                return Kunye(ogrenciId, dersId, KOD_HATA,
                    "Simulasyon secimi sirasinda beklenmeyen bir hata olustu.",
                    SureyiKirp(kronometre.ElapsedMilliseconds), deneme, cakismaAktif);
            }

            kronometre.Stop();

            // TransactionIle sozlesmesi geregi cevap null olamaz; yine de savunmaci.
            if (cevap == null || cevap.Veri == null)
            {
                return Kunye(ogrenciId, dersId, KOD_HATA, "Simulasyon secimi sonucsuz dondu.",
                    SureyiKirp(kronometre.ElapsedMilliseconds), deneme, cakismaAktif);
            }

            cevap.Veri.SureMs = SureyiKirp(kronometre.ElapsedMilliseconds);
            cevap.Veri.DenemeSayisi = deneme;
            return cevap;
        }

        // =====================================================================
        // KURAL ZINCIRI — R2 ile BIREBIR AYNI SIRA. Sira DEGISTIRILEMEZ.
        // =====================================================================

        private static SonucModel<YoraSecimSonucu> Zincir(DersSecimDBEntities db, Guid kosuId,
            int ogrenciId, int dersId, bool cakismaAktif)
        {
            var sonuc = new YoraSecimSonucu
            {
                OgrenciID = ogrenciId,
                DersID = dersId,
                // Zincirin HANGI adiminda reddedilirse edilsin bayragin o andaki
                // gercek degeri tasinir; Adim 8'e ulasilmadigi icin "false"
                // gorunmesi Bolum 6 ihlali olurdu.
                CakismaKontroluAktifMi = cakismaAktif
            };

            // -----------------------------------------------------------------
            // Adim 0: UPDLOCK/HOLDLOCK — golge ogrenci satirina kilit.
            // Gercek servistekiyle AYNI AMAC: ayni ogrenci icin es zamanli iki
            // istek, kredi/cakisma kontrolunu birbirinin uzerinden atlatamasin.
            // Kilit transaction sonuna kadar tutulur (HOLDLOCK).
            // -----------------------------------------------------------------
            db.Database.ExecuteSqlCommand(SQL_OGRENCI_KILIT, ogrenciId);

            // -----------------------------------------------------------------
            // Adim 1: [BR-13] IDOR — ogrenci golgede var mi.
            // Gercekte kontrol "oturumdaki kullanici bu ogrenci mi" idi; golgede
            // HTTP oturumu YOKTUR (surec ici is parcaciklari calisir), bu yuzden
            // kimlik sinirinin golge karsiligi "istenen ogrenci golge dunyanin
            // uyesi mi" sorusudur: golge disindaki bir OgrenciID ile is yapilamaz.
            // -----------------------------------------------------------------
            var ogr = db.Database.SqlQuery<SimOgrenciSatiri>(SQL_OGRENCI_OKU, ogrenciId).FirstOrDefault();
            if (ogr == null)
            {
                return Red(sonuc, "BR-13",
                    "[BR-13] Yetkisiz islem: OgrenciID=" + ogrenciId + " golge dunyada kayitli degil.");
            }

            sonuc.OgrenciNo = ogr.OgrenciNo;

            // -----------------------------------------------------------------
            // Adim 2: [BR-01] Sanal sim donemi gecerli mi.
            // Gercekte "aktif akademik donem var mi" idi. Golgede donem TEK ve
            // SANALDIR; buradaki kural o sanal kimligin gercek Donemler tablosu
            // ile CAKISMAMASIDIR (gercek DonemID daima pozitif IDENTITY oldugu
            // icin sanal deger negatif olmak ZORUNDADIR). Bu, YoraSimSecimleri'ne
            // yanlislikla gercek bir DonemID yazilmasini engelleyen bariyerdir.
            // -----------------------------------------------------------------
            int simDonemId = YoraSabitler.SANAL_SIM_DONEM_ID;
            if (simDonemId >= 0)
            {
                return Red(sonuc, "BR-01",
                    "[BR-01] Sanal simulasyon donem kimligi gecersiz (" + simDonemId +
                    "); gercek donem kimlikleriyle cakisma riski nedeniyle islem durduruldu.");
            }

            // -----------------------------------------------------------------
            // Adim 3: [BR-02] Secim penceresi — golgedeki karsiligi KOSU DURUMUDUR.
            // Gercekte SecimManuelKapali + tarih araligina bakilirdi; simulasyonda
            // "pencere" kosunun kendisidir: kosu yoksa veya "Calisiyor" degilse
            // (Hazir/Durduruldu/Tamamlandi/Hata) secim kabul edilmez. Operatorun
            // "Durdur" dugmesi boylece gercek manuel kilidin karsiligi olur.
            // -----------------------------------------------------------------
            string kosuDurumu = db.Database.SqlQuery<string>(SQL_KOSU_DURUM, kosuId).FirstOrDefault();
            if (string.IsNullOrEmpty(kosuDurumu))
            {
                return Red(sonuc, "BR-02", "[BR-02] Kosu bulunamadi; secim penceresi kapali.");
            }

            if (!string.Equals(kosuDurumu, YoraSabitler.DURUM_CALISIYOR, StringComparison.OrdinalIgnoreCase))
            {
                return Red(sonuc, "BR-02",
                    "[BR-02] Kosu '" + kosuDurumu + "' durumunda; secim penceresi kapali.");
            }

            // -----------------------------------------------------------------
            // Adim 4: [BR-03] Ogrenci kaydi gecerli mi.
            // Golge tabloda AktifMi kolonu YOKTUR (Bolum 4: golge tabloda AktifMi
            // zorunlu degildir) cunku tohumlama YALNIZCA aktif ogrencileri tasir —
            // "pasif ogrenci" golge dunyada olusamaz. Burada tohumlamanin
            // tutarliligi dogrulanir: bolum/kredi bilgisi bozuk bir satirla is
            // yapilmaz.
            // NOT: Danisman bacagi (DanismanID) golgede YOKTUR; tohumlama bu
            // kolonu tasimadigi icin o kural SIMULE EDILMEZ (uydurulmaz).
            // -----------------------------------------------------------------
            if (ogr.BolumID <= 0)
            {
                return Red(sonuc, "BR-03", "[BR-03] Golge ogrenci kaydinin bolum bilgisi gecersiz.");
            }

            if (ogr.KrediLimiti <= 0)
            {
                return Red(sonuc, "BR-03", "[BR-03] Golge ogrenci kaydinin kredi limiti gecersiz.");
            }

            // -----------------------------------------------------------------
            // Adim 5: [BR-05] Ders golgede var mi + bolum uyumu.
            // Donem bacagi YAPISAL olarak saglidir: golge ders katalogu yalnizca
            // AKTIF donemin derslerinden tohumlanir, baska donemin dersi golgede
            // bulunmaz. OrtakMi kolonu golge semada YOKTUR; bu yuzden bolum uyumu
            // gercek servisten BIR TIK DAHA KATIDIR (bkz. rapor: fark tablosu).
            // -----------------------------------------------------------------
            var ders = db.Database.SqlQuery<SimDersSatiri>(SQL_DERS_OKU, dersId).FirstOrDefault();
            if (ders == null)
            {
                return Red(sonuc, "BR-05", "[BR-05] Secilmek istenen ders golge dunyada bulunamadi.");
            }

            sonuc.DersKodu = ders.DersKodu;

            if (ders.BolumID != ogr.BolumID)
            {
                return Red(sonuc, "BR-05",
                    "[BR-05] '" + ders.DersKodu + "' dersi ogrencinin bolumune ait degil.");
            }

            // Alttan ders bilgisi tohumlamada DersGecmisiServisi ile hesaplanmisti;
            // burada SADECE OKUNUR, yeniden hesaplanmaz (Bolum 6: olculmus deger).
            sonuc.AlttanMi = AlttanMi(ogr.AlttanDersKodlari, ders.DersKodu);

            byte bekliyor = (byte)SecimDurumu.Bekliyor;
            byte onaylandi = (byte)SecimDurumu.Onaylandi;

            // -----------------------------------------------------------------
            // Adim 6: [BR-04] Mukerrer secim (ayni kosu, AktifMi=1).
            // KosuID filtreye DAHILDIR: iki farkli kosu birbirinin mukerrer
            // kontrolunu bozmasin (UX_YoraSimSecimleri_Aktif ile ayni sozlesme).
            // -----------------------------------------------------------------
            var mukerrer = db.Database
                .SqlQuery<int>(SQL_MUKERRER, kosuId, ogrenciId, dersId, simDonemId, bekliyor, onaylandi)
                .ToList();

            if (mukerrer.Count > 0)
            {
                return Red(sonuc, "BR-04",
                    "[BR-04] '" + ders.DersKodu + "' kodlu ders bu kosuda zaten secilmis.");
            }

            // -----------------------------------------------------------------
            // Adim 7: [BR-06] Kredi limiti.
            // Limit BURADA KrediLimitiServisi ile hesaplanmaz; tohumlamada zaten o
            // servisle hesaplanip YoraSimOgrenciler.KrediLimiti'ne yazilmisti.
            // Boylece hem GNO kademesi GERCEK kalir hem de yuk yolunda ogrenci
            // basina transkript taramasi yapilmaz.
            // -----------------------------------------------------------------
            int mevcutKredi = db.Database
                .SqlQuery<int>(SQL_MEVCUT_KREDI, kosuId, ogrenciId, simDonemId, bekliyor, onaylandi)
                .FirstOrDefault();

            if (mevcutKredi + ders.Kredi > ogr.KrediLimiti)
            {
                return Red(sonuc, "BR-06",
                    "[BR-06] Kredi limiti asiliyor. Mevcut: " + mevcutKredi + ", eklenmek istenen: " +
                    ders.Kredi + ", limit: " + ogr.KrediLimiti + ".");
            }

            // -----------------------------------------------------------------
            // Adim 8: [BR-07] Saat cakismasi.
            // SaatCakismaHelper.CakisiyorMu CAGRILIR — kopyalanmaz, DEGISTIRILMEZ.
            // Helper DersSaatleri entity'si istedigi icin golge saatlerden GECICI
            // POCO nesneleri kurulur (hicbir context'e baglanmaz, kaydedilmez).
            // DIKKAT: helper'in ILK satiri Ayarlar.CakismaKontroluAktif bayragidir;
            // YAZA bunu calisma zamaninda kapatabilir ve kapaliyken helper HER ZAMAN
            // "cakismiyor" doner. Bu durum hem sonuc kunyesine yazilir hem de kosu
            // basina BIR KEZ uyari olarak loglanir — sunumda "cakisma neden
            // yakalanmadi" sorusu cevapsiz kalmasin.
            // -----------------------------------------------------------------
            if (!cakismaAktif)
            {
                CakismaKapaliUyar(kosuId);
            }

            var mevcutSaatler = db.Database
                .SqlQuery<SimSaatSatiri>(SQL_MEVCUT_SAATLER, kosuId, ogrenciId, simDonemId, bekliyor, onaylandi)
                .ToList();

            var yeniSaatler = db.Database
                .SqlQuery<SimSaatSatiri>(SQL_YENI_SAATLER, dersId)
                .ToList();

            // Gercek servisteki ile AYNI dongu yonu: dis dongu YENI dersin saatleri.
            foreach (var yeni in yeniSaatler)
            {
                DersSaatleri yeniSaat = SaateCevir(yeni);

                foreach (var mevcut in mevcutSaatler)
                {
                    if (SaatCakismaHelper.CakisiyorMu(SaateCevir(mevcut), yeniSaat))
                    {
                        string gunAdi = ((GunTipi)yeni.Gun).ToString();
                        return Red(sonuc, "BR-07",
                            "[BR-07] Saat cakismasi: '" + ders.DersKodu + "' dersi ile '" + mevcut.DersKodu +
                            "' dersi " + gunAdi + " gunu (" + mevcut.BaslangicSaati.ToString("hh\\:mm") + "-" +
                            mevcut.BitisSaati.ToString("hh\\:mm") + ") cakisiyor.");
                    }
                }
            }

            // -----------------------------------------------------------------
            // Adim 9: [BR-32] Gecmiste BASARIYLA TAMAMLANMIS ders kontrolu.
            //
            //   *** BU ADIM UYGULANMADI — FFB 3.2'YE ERTELENDI (BR32_UYGULANDI=false) ***
            //
            // Gerekce (uydurma degil, gosterilebilir bir veri eksikligi):
            // DersGecmisiServisi IKI ayri liste uretir — BasariliDersKodlari ve
            // AlttanDersKodlari (bkz. DersGecmisiServisi "ADIM 3 — Ozet listeler").
            // Golge sema (FFB1_YoraGolgeSema.sql) ve tohumlama (YoraTohumServisi)
            // bunlardan YALNIZCA AlttanDersKodlari'ni tasir; YoraSimOgrenciler'de
            // basarili ders kodlarini tutan bir kolon YOKTUR.
            // AlttanDersKodlari'nin TERSI "basarili" DEMEK DEGILDIR: listede
            // olmayan bir ders kodu "gecti" degil, "hic alinmadi" da olabilir —
            // bu ayrimi yapamayan bir kontrol HER yeni dersi [BR-32] ile
            // reddederdi. Dogru cozum golge semaya BasariliDersKodlari kolonunu
            // eklemektir; sema degisikligi bu gorevin kapsaminda DEGILDIR.
            // -----------------------------------------------------------------

            // =================================================================
            // ATOMIK SINIR
            // Kontenjan sarti UPDATE ile AYNI ifadededir: iki is parcacigi ayni
            // anda son koltuk icin yaristiginda kazanani SQL Server'in satir
            // kilidi belirler, kaybedene 0 satir doner. LINQ'ya CEVRILMEZ.
            // =================================================================
            int etkilenen = db.Database.ExecuteSqlCommand(SQL_KONTENJAN_ARTIR, dersId);

            if (etkilenen == 0)
            {
                // Bu OLCULMUS bir degerdir: UPDATE hicbir satiri etkilemediyse
                // kontenjan doludur, kalan kesinlikle 0'dir.
                sonuc.KalanKontenjan = 0;
                return Red(sonuc, "BR-08",
                    "[BR-08] '" + ders.DersKodu + "' dersinin kontenjani az once doldu.");
            }

            // Satir bizim UPDATE'imizle X-kilitli oldugu icin bu okuma tutarlidir.
            int kalan = db.Database.SqlQuery<int>(SQL_KALAN_KONTENJAN, dersId).FirstOrDefault();
            sonuc.KalanKontenjan = kalan;
            sonuc.YarisKazanildiMi = kalan == 0; // son bos koltugu bu islem kapti

            // -----------------------------------------------------------------
            // Golge secim kaydi. DonemID'ye DAIMA sanal sim donemi yazilir; gercek
            // bir DonemID buraya ASLA yazilmaz.
            // Gercek servisteki "reddedilmis kaydi Bekliyor'a sifirlama" dali
            // golgede YOKTUR: simulasyonda danisman onay/red akisi calismaz,
            // uretilen her satir Bekliyor durumunda dogar.
            // -----------------------------------------------------------------
            db.Database.ExecuteSqlCommand(SQL_SECIM_EKLE,
                kosuId, ogrenciId, dersId, simDonemId, bekliyor, sonuc.AlttanMi);

            // Bolum 5: DenetimHelper CAGRILMAZ, YoraKosuLoglari'na satir satir
            // INSERT EDILMEZ. Log satirinin icerigi DONDURULUR; toplu yazmayi
            // cagiran taraf yapar (FFB 2.2).
            return Kabul(sonuc,
                "'" + ders.DersKodu + " - " + ders.DersAd + "' dersi secildi." +
                (sonuc.AlttanMi ? " (Alttan ders)" : string.Empty));
        }

        // =====================================================================
        // Yardimcilar
        // =====================================================================

        /// <summary>
        /// Golge saat satirini helper'in bekledigi <see cref="DersSaatleri"/> POCO'suna
        /// cevirir. Nesne HICBIR context'e eklenmez, kaydedilmez; yalnizca
        /// SaatCakismaHelper'in saf fonksiyonuna girdi olur (helper DEGISTIRILMEDI).
        /// </summary>
        private static DersSaatleri SaateCevir(SimSaatSatiri satir)
        {
            return new DersSaatleri
            {
                DersID = satir.DersID,
                Gun = satir.Gun,
                BaslangicSaati = satir.BaslangicSaati,
                BitisSaati = satir.BitisSaati
            };
        }

        /// <summary>
        /// Virgulle ayrik alttan ders kodlari listesinde arama. Karsilastirma
        /// buyuk/kucuk harf duyarsiz ve trim'lidir (DersGecmisiServisi'nin
        /// OrdinalIgnoreCase gruplamasi ile ayni sozlesme).
        /// </summary>
        private static bool AlttanMi(string alttanDersKodlari, string dersKodu)
        {
            if (string.IsNullOrWhiteSpace(alttanDersKodlari) || string.IsNullOrWhiteSpace(dersKodu))
            {
                return false;
            }

            string[] parcalar = alttanDersKodlari.Split(',');
            for (int i = 0; i < parcalar.Length; i++)
            {
                if (string.Equals(parcalar[i].Trim(), dersKodu.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Kosu basina EN FAZLA BIR KEZ "cakisma kontrolu kapali" uyarisi yazar.</summary>
        private static void CakismaKapaliUyar(Guid kosuId)
        {
            try
            {
                // Sinirsiz buyume olmasin: eski kosular birikirse sozluk sifirlanir.
                if (_cakismaUyarisiVerilen.Count > 64)
                {
                    _cakismaUyarisiVerilen.Clear();
                }

                if (_cakismaUyarisiVerilen.TryAdd(kosuId, 0))
                {
                    LogHelper.Uyari(YoraSabitler.LOG_ONEKI_SIM +
                        " Ayarlar.CakismaKontroluAktif=false (YAZA ile kapatilmis). [BR-07] saat cakismasi " +
                        "bu kosuda YAKALANMAYACAK; SaatCakismaHelper her zaman 'cakismiyor' donuyor. KosuID=" +
                        kosuId + ".");
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " CakismaKapaliUyar hatasi: " + ex.Message);
            }
        }

        /// <summary>
        /// Zincire hic girilemeden (veya zincir disi bir hatayla) sonlanan
        /// cagrilarin kunyesini kurar. Reddi throw ile DEGIL sonuc nesnesiyle
        /// ifade etme deseni burada da korunur.
        /// <para>
        /// <see cref="YoraSecimSonucu.KalanKontenjan"/> bilerek null birakilir:
        /// atomik sinira ulasilmadigi icin OLCULMEMISTIR (Bolum 6 → ekranda "—").
        /// </para>
        /// </summary>
        private static SonucModel<YoraSecimSonucu> Kunye(int ogrenciId, int dersId, string kod,
            string mesaj, int sureMs, int deneme, bool cakismaAktif)
        {
            var sonuc = new YoraSecimSonucu
            {
                OgrenciID = ogrenciId,
                DersID = dersId,
                Basarili = false,
                BrKodu = kod,
                Mesaj = mesaj,
                SureMs = sureMs,
                DenemeSayisi = deneme,
                CakismaKontroluAktifMi = cakismaAktif
            };

            return new SonucModel<YoraSecimSonucu> { Basarili = false, Mesaj = mesaj, Veri = sonuc };
        }

        /// <summary>
        /// Ret sonucu. SonucModel&lt;T&gt;.HataSonuc KULLANILMAZ cunku o Veri'yi null
        /// birakir; cagiran taraf log satirini (BrKodu/OgrenciNo/DersKodu/SureMs)
        /// YALNIZCA Veri'den okuyabilir. Basarili=false oldugu icin IslemCalistirici
        /// transaction'i GERI ALIR — golgeye hicbir sey yazilmaz.
        /// </summary>
        private static SonucModel<YoraSecimSonucu> Red(YoraSecimSonucu sonuc, string brKodu, string mesaj)
        {
            sonuc.Basarili = false;
            sonuc.BrKodu = brKodu;
            sonuc.Mesaj = mesaj;

            return new SonucModel<YoraSecimSonucu> { Basarili = false, Mesaj = mesaj, Veri = sonuc };
        }

        /// <summary>Kabul sonucu. Basarili=true oldugu icin IslemCalistirici COMMIT eder.</summary>
        private static SonucModel<YoraSecimSonucu> Kabul(YoraSecimSonucu sonuc, string mesaj)
        {
            sonuc.Basarili = true;
            sonuc.BrKodu = null;
            sonuc.Mesaj = mesaj;

            return new SonucModel<YoraSecimSonucu> { Basarili = true, Mesaj = mesaj, Veri = sonuc };
        }

        /// <summary>YoraKosuLoglari.SureMs kolonu INT'tir; tasma olmadan kirpilir.</summary>
        private static int SureyiKirp(long ms)
        {
            if (ms < 0) return 0;
            if (ms > int.MaxValue) return int.MaxValue;
            return (int)ms;
        }

        // =====================================================================
        // SqlQuery<T> hedef tipleri. Kolon adlari golge sema ile birebir eslesir.
        // =====================================================================

        private class SimOgrenciSatiri
        {
            public int OgrenciID { get; set; }
            public string OgrenciNo { get; set; }
            public int BolumID { get; set; }
            public int KrediLimiti { get; set; }
            public string AlttanDersKodlari { get; set; }
        }

        private class SimDersSatiri
        {
            public int DersID { get; set; }
            public string DersKodu { get; set; }
            public string DersAd { get; set; }
            public int Kredi { get; set; }
            public int Kontenjan { get; set; }
            public int DoluKontenjan { get; set; }
            public int BolumID { get; set; }
        }

        private class SimSaatSatiri
        {
            public int DersID { get; set; }
            public string DersKodu { get; set; }
            public byte Gun { get; set; }
            public TimeSpan BaslangicSaati { get; set; }
            public TimeSpan BitisSaati { get; set; }
        }
    }
}
