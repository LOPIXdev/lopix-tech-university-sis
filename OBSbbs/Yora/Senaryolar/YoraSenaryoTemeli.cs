using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Ortak;
using OBSbbs.Yora.Core;
using OBSbbs.Yora.Models;
using OBSbbs.Yora.Services;

namespace OBSbbs.Yora.Senaryolar
{
    /// <summary>
    /// Dort YORA senaryosunun ortak tabani: bariyer deseni, golge tablo
    /// salt-okuma sorgulari, ders rezervasyonu ve sonuc/olcum bicimleyicileri.
    ///
    /// <para>
    /// <b>Gerceklik sozlesmesi (CLAUDE_YORA.md Bolum 6) — bu sinifin varlik
    /// sebebi.</b> Senaryolar olayin KOSULLARINI kurar, SONUCUNU kurmaz.
    /// Buradaki yardimcilarin tamami ya (a) golge tablodan OKUR, ya (b) katilimci
    /// adaylarini ELER, ya da (c) olculen degerleri bicimlendirir. Hicbiri
    /// "kazanan su olsun" diyemez: kazanani daima <see cref="YoraSimSecimServisi"/>
    /// zinciri ve SQL Server'in satir kilidi belirler.
    /// </para>
    /// <para>
    /// <b>Aday eleme neden sonuc kurmak degildir:</b> yarisa sokulacak ogrenci
    /// kredi limiti dolu ya da saati cakisan biri olursa istek atomik sinira HIC
    /// ULASAMADAN [BR-06]/[BR-07] ile reddedilir ve yaris olculemez. Eleme,
    /// olcmek istedigimiz kuralin ONUNDEKI kurallari yoldan cekmek icindir;
    /// olcumun kendisine karismaz. Elenmeyen her sonuc — beklenmeyen BR kodlari
    /// dahil — raporda oldugu gibi yazilir.
    /// </para>
    /// <para>
    /// <b>Erisim deseni:</b> golge tablolarin hicbiri EDMX'te yoktur; hepsine ham
    /// PARAMETRELI SQL ile erisilir ve tablo adi DAIMA <see cref="YoraSabitler"/>
    /// sabitlerinden gelir (YoraSimSecimServisi / YoraTohumServisi ile ayni
    /// doktrin). Gercek tablolara TEK SATIR bile yazilmaz, hicbir senaryo
    /// <c>DenetimHelper</c> cagirmaz (Bolum 5).
    /// </para>
    /// <para>
    /// <b>DbContext:</b> IYoraSenaryo sozlesmesi "senaryo govdesi DbContext
    /// ACMAZ" der; acma isi bu ortak tabanda TEK NOKTADA toplanmistir, senaryo
    /// govdeleri yalnizca buradaki metotlari cagirir.
    /// </para>
    /// <para>
    /// Hicbir metot exception sizdirmaz (Bolum 10); okuma hatasinda bos liste /
    /// null doner ve Trace'e yazar.
    /// </para>
    /// </summary>
    public abstract class YoraSenaryoTemeli : IYoraSenaryo
    {
        // =====================================================================
        // IYoraSenaryo — kunye alanlari senaryo govdesinden gelir
        // =====================================================================

        public abstract string Kod { get; }

        public abstract string Ad { get; }

        public abstract string Aciklama { get; }

        public abstract int TahminiSureSn { get; }

        /// <summary>
        /// Senaryo govdesi. SENKRONDUR: altindaki her sey (EF6, SqlQuery,
        /// SimDersSec) senkrondur, sahte bir async cephe kurmak olculen sureye
        /// yalnizca zamanlayici gurultusu eklerdi.
        /// </summary>
        protected abstract YoraSenaryoSonucu Calistir(YoraSenaryoBaglami baglam);

        /// <summary>
        /// Motorun cagirdigi giris. Govdeyi bir havuz is parcaciginda calistirir
        /// ki senaryoyu tetikleyen HTTP istek is parcacigi kosu boyunca bloklanmasin.
        /// </summary>
        public Task<YoraSenaryoSonucu> CalistirAsync(YoraSenaryoBaglami baglam)
        {
            if (baglam == null)
            {
                return Task.FromResult(Basarisiz("Senaryo baglami null geldi; senaryo calistirilmadi.", null));
            }

            return Task.Run(() =>
            {
                if (baglam.IptalJetonu.IsCancellationRequested)
                {
                    return Basarisiz("Kosu iptal edildigi icin senaryo calistirilmadi.", null);
                }

                return Calistir(baglam);
            });
        }

        // =====================================================================
        // Sabitler
        // =====================================================================

        /// <summary>Tum katilimcilarin bariyer onunde hazir olmasi icin taninan sure (sn).</summary>
        protected const int BariyerHazirlikToleransSn = 20;

        /// <summary>Bariyer acildiktan sonra gorevlerin bitmesi icin taninan sure (sn).</summary>
        protected const int BariyerBitisToleransSn = 90;

        private static readonly byte DurumBekliyor = (byte)SecimDurumu.Bekliyor;
        private static readonly byte DurumOnaylandi = (byte)SecimDurumu.Onaylandi;

        // =====================================================================
        // Ham SQL — tablo adlari YoraSabitler'den; ifadelerin tamami DERLEME
        // ZAMANI sabitidir, calisma zamaninda metne hicbir sey eklenmez.
        // =====================================================================

        private const string SqlDersOku =
            "SELECT TOP 1 DersID, DersKodu, DersAd, Kredi, Kontenjan, DoluKontenjan, BolumID " +
            "FROM dbo.[" + YoraSabitler.TABLO_SIM_DERSLER + "] WHERE DersID = @p0";

        private const string SqlOgrenciOku =
            "SELECT TOP 1 OgrenciID, OgrenciNo, AdSoyad, BolumID, Gno, KrediLimiti, AlttanDersKodlari " +
            "FROM dbo.[" + YoraSabitler.TABLO_SIM_OGRENCILER + "] WHERE OgrenciID = @p0";

        private const string SqlKullanilanKredi =
            "SELECT ISNULL(SUM(d.Kredi), 0) " +
            "FROM dbo.[" + YoraSabitler.TABLO_SIM_SECIMLERI + "] s " +
            "INNER JOIN dbo.[" + YoraSabitler.TABLO_SIM_DERSLER + "] d ON d.DersID = s.DersID " +
            "WHERE s.KosuID = @p0 AND s.OgrenciID = @p1 AND s.DonemID = @p2 " +
            "AND s.AktifMi = 1 AND s.DurumID IN (@p3, @p4)";

        private const string SqlAktifSecimSayisi =
            "SELECT COUNT(*) FROM dbo.[" + YoraSabitler.TABLO_SIM_SECIMLERI + "] " +
            "WHERE KosuID = @p0 AND OgrenciID = @p1 AND DersID = @p2 AND DonemID = @p3 AND AktifMi = 1";

        // Aday ogrenci elemesi. Uc eleme de OLCMEK ISTEDIGIMIZ kuralin ONUNDEKI
        // kurallari yoldan ceker (bkz. sinif dokumantasyonu):
        //   (1) ayni dersi zaten secmis olan   -> Adim 6 [BR-04] ile reddedilirdi,
        //   (2) kredisi yetmeyen               -> Adim 7 [BR-06] ile reddedilirdi,
        //   (3) saati cakisan                  -> Adim 8 [BR-07] ile reddedilirdi.
        // (3)'teki kesisim ifadesi SaatCakismaHelper.CakisiyorMu ile BIREBIR ayni
        // yondedir: (yeniBas < mevcutBit) AND (mevcutBas < yeniBit). Helper
        // DEGISTIRILMEDI ve gercek karar HALA ondadir; buradaki kopya yalnizca
        // aday elemesidir.
        private const string SqlUygunOgrenciler =
            "SELECT TOP (@p0) o.OgrenciID, o.OgrenciNo, o.AdSoyad, o.BolumID, o.Gno, o.KrediLimiti, o.AlttanDersKodlari " +
            "FROM dbo.[" + YoraSabitler.TABLO_SIM_OGRENCILER + "] o " +
            "WHERE o.BolumID = @p1 " +
            "AND NOT EXISTS (SELECT 1 FROM dbo.[" + YoraSabitler.TABLO_SIM_SECIMLERI + "] s " +
            "                WHERE s.KosuID = @p2 AND s.OgrenciID = o.OgrenciID AND s.DersID = @p3 " +
            "                  AND s.AktifMi = 1 AND s.DurumID IN (@p4, @p5)) " +
            "AND ISNULL((SELECT SUM(d2.Kredi) FROM dbo.[" + YoraSabitler.TABLO_SIM_SECIMLERI + "] s2 " +
            "            INNER JOIN dbo.[" + YoraSabitler.TABLO_SIM_DERSLER + "] d2 ON d2.DersID = s2.DersID " +
            "            WHERE s2.KosuID = @p2 AND s2.OgrenciID = o.OgrenciID AND s2.DonemID = @p6 " +
            "              AND s2.AktifMi = 1 AND s2.DurumID IN (@p4, @p5)), 0) + @p7 <= o.KrediLimiti " +
            "AND NOT EXISTS (SELECT 1 FROM dbo.[" + YoraSabitler.TABLO_SIM_SECIMLERI + "] s3 " +
            "                INNER JOIN dbo.[" + YoraSabitler.TABLO_SIM_DERS_SAATLERI + "] m ON m.DersID = s3.DersID " +
            "                INNER JOIN dbo.[" + YoraSabitler.TABLO_SIM_DERS_SAATLERI + "] y ON y.DersID = @p3 " +
            "                WHERE s3.KosuID = @p2 AND s3.OgrenciID = o.OgrenciID AND s3.DonemID = @p6 " +
            "                  AND s3.AktifMi = 1 AND s3.DurumID IN (@p4, @p5) " +
            "                  AND m.Gun = y.Gun AND y.BaslangicSaati < m.BitisSaati AND m.BaslangicSaati < y.BitisSaati) " +
            "ORDER BY o.OgrenciID";

        // Aday ders elemesi (kredi limiti senaryosu). Ayni gerekce, ters yon:
        // bu kez ogrenci sabittir, dersler elenir. Kontenjani dolu dersler
        // ELENIR cunku [BR-08] olcmek istedigimiz kural DEGILDIR.
        private const string SqlUygunDersler =
            "SELECT TOP (@p0) d.DersID, d.DersKodu, d.DersAd, d.Kredi, d.Kontenjan, d.DoluKontenjan, d.BolumID " +
            "FROM dbo.[" + YoraSabitler.TABLO_SIM_DERSLER + "] d " +
            "WHERE d.BolumID = @p1 AND d.DoluKontenjan < d.Kontenjan " +
            "AND NOT EXISTS (SELECT 1 FROM dbo.[" + YoraSabitler.TABLO_SIM_SECIMLERI + "] s " +
            "                WHERE s.KosuID = @p2 AND s.OgrenciID = @p3 AND s.DersID = d.DersID " +
            "                  AND s.AktifMi = 1 AND s.DurumID IN (@p4, @p5)) " +
            "AND NOT EXISTS (SELECT 1 FROM dbo.[" + YoraSabitler.TABLO_SIM_SECIMLERI + "] s3 " +
            "                INNER JOIN dbo.[" + YoraSabitler.TABLO_SIM_DERS_SAATLERI + "] m ON m.DersID = s3.DersID " +
            "                INNER JOIN dbo.[" + YoraSabitler.TABLO_SIM_DERS_SAATLERI + "] y ON y.DersID = d.DersID " +
            "                WHERE s3.KosuID = @p2 AND s3.OgrenciID = @p3 AND s3.DonemID = @p6 " +
            "                  AND s3.AktifMi = 1 AND s3.DurumID IN (@p4, @p5) " +
            "                  AND m.Gun = y.Gun AND y.BaslangicSaati < m.BitisSaati AND m.BaslangicSaati < y.BitisSaati) " +
            "ORDER BY (d.Kontenjan - d.DoluKontenjan) DESC, d.DersID";

        private const string SqlKademeSecimBasi =
            "SELECT TOP (1) OgrenciID, OgrenciNo, AdSoyad, BolumID, Gno, KrediLimiti, AlttanDersKodlari " +
            "FROM dbo.[" + YoraSabitler.TABLO_SIM_OGRENCILER + "] WHERE Gno IS NOT NULL ";

        private const string SqlKademeAlt = SqlKademeSecimBasi + "AND Gno < @p0 ORDER BY OgrenciID";

        private const string SqlKademeOrta = SqlKademeSecimBasi + "AND Gno >= @p0 AND Gno < @p1 ORDER BY OgrenciID";

        private const string SqlKademeUst = SqlKademeSecimBasi + "AND Gno >= @p0 ORDER BY OgrenciID";

        // =====================================================================
        // Ders rezervasyonu — senaryolarin birbirinin verisini bozmamasi icin
        // =====================================================================

        private static readonly object _rezervasyonKilit = new object();
        private static readonly HashSet<int> _rezerveDersler = new HashSet<int>();
        private static Guid _rezervasyonKosuId;

        /// <summary>
        /// Bir golge dersi bu kosu icin senaryoya kilitler. Motor senaryolari
        /// sirali calistirsa da izolasyon acik olsun diye tutulur: iki senaryo
        /// AYNI dersi kullanmaz. Kosu degistiginde liste sifirlanir.
        /// <para>
        /// Bu rezervasyon KOR YUK URETICISINI baglamaz (o rastgele ders secer);
        /// yalnizca senaryolarin birbirine girmesini engeller.
        /// </para>
        /// </summary>
        /// <returns>true = ders bu senaryoya ayrildi, false = zaten baska senaryoda.</returns>
        protected static bool DersRezerveEt(Guid kosuId, int dersId)
        {
            try
            {
                lock (_rezervasyonKilit)
                {
                    if (_rezervasyonKosuId != kosuId)
                    {
                        _rezervasyonKosuId = kosuId;
                        _rezerveDersler.Clear();
                    }

                    return _rezerveDersler.Add(dersId);
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " DersRezerveEt hatasi: " + ex.Message);
                return true;
            }
        }

        /// <summary>Ders baska bir senaryoya ayrilmis mi.</summary>
        protected static bool DersRezerveMi(Guid kosuId, int dersId)
        {
            try
            {
                lock (_rezervasyonKilit)
                {
                    return _rezervasyonKosuId == kosuId && _rezerveDersler.Contains(dersId);
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " DersRezerveMi hatasi: " + ex.Message);
                return false;
            }
        }

        // =====================================================================
        // Golge okumalari
        // =====================================================================

        /// <summary>Tek golge dersin o andaki kunyesi. Bulunamazsa null.</summary>
        protected static GolgeDers DersOku(int dersId)
        {
            return TekSatir<GolgeDers>(SqlDersOku, new object[] { dersId }, "DersOku");
        }

        /// <summary>Tek golge ogrencinin kunyesi. Bulunamazsa null.</summary>
        protected static GolgeOgrenci OgrenciOku(int ogrenciId)
        {
            return TekSatir<GolgeOgrenci>(SqlOgrenciOku, new object[] { ogrenciId }, "OgrenciOku");
        }

        /// <summary>
        /// Ogrencinin bu kosuda kullandigi TOPLAM kredi (olculmus deger; zincirin
        /// Adim 7'deki hesabiyla ayni filtre kumesi).
        /// </summary>
        protected static int KullanilanKrediOku(Guid kosuId, int ogrenciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    return db.Database.SqlQuery<int>(SqlKullanilanKredi,
                        kosuId, ogrenciId, YoraSabitler.SANAL_SIM_DONEM_ID,
                        DurumBekliyor, DurumOnaylandi).FirstOrDefault();
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " KullanilanKrediOku hatasi: " + ex.Message);
                return -1;
            }
        }

        /// <summary>
        /// (Kosu, Ogrenci, Ders) uclusu icin AKTIF golge secim satiri sayisi.
        /// Filtreli essiz indeksin (UX_YoraSimSecimleri_Aktif) sozlesmesi geregi
        /// bu deger 0 veya 1 olmalidir. Okunamazsa -1 doner (olculemedi).
        /// </summary>
        protected static int AktifSecimSayisi(Guid kosuId, int ogrenciId, int dersId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    return db.Database.SqlQuery<int>(SqlAktifSecimSayisi,
                        kosuId, ogrenciId, dersId, YoraSabitler.SANAL_SIM_DONEM_ID).FirstOrDefault();
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " AktifSecimSayisi hatasi: " + ex.Message);
                return -1;
            }
        }

        /// <summary>
        /// Verilen dersi yarisa sokabilecek aday ogrencileri dondurur (bkz. sinif
        /// dokumantasyonu: eleme sonuc kurmak degildir). Hata halinde bos liste.
        /// </summary>
        protected static List<GolgeOgrenci> UygunOgrencileriBul(Guid kosuId, GolgeDers ders, int adet)
        {
            if (ders == null || adet < 1)
            {
                return new List<GolgeOgrenci>();
            }

            return Liste<GolgeOgrenci>(SqlUygunOgrenciler,
                new object[]
                {
                    adet,                               // @p0
                    ders.BolumID,                       // @p1
                    kosuId,                             // @p2
                    ders.DersID,                        // @p3
                    DurumBekliyor,                      // @p4
                    DurumOnaylandi,                     // @p5
                    YoraSabitler.SANAL_SIM_DONEM_ID,    // @p6
                    ders.Kredi                          // @p7
                },
                "UygunOgrencileriBul");
        }

        /// <summary>
        /// Verilen ogrencinin secebilecegi aday dersleri (kontenjani bos, mukerrer
        /// olmayan, saati cakismayan) bos kontenjani en cok olandan baslayarak
        /// dondurur. Hata halinde bos liste.
        /// </summary>
        protected static List<GolgeDers> UygunDersleriBul(Guid kosuId, GolgeOgrenci ogrenci, int adet)
        {
            if (ogrenci == null || adet < 1)
            {
                return new List<GolgeDers>();
            }

            return Liste<GolgeDers>(SqlUygunDersler,
                new object[]
                {
                    adet,                               // @p0
                    ogrenci.BolumID,                    // @p1
                    kosuId,                             // @p2
                    ogrenci.OgrenciID,                  // @p3
                    DurumBekliyor,                      // @p4
                    DurumOnaylandi,                     // @p5
                    YoraSabitler.SANAL_SIM_DONEM_ID     // @p6
                },
                "UygunDersleriBul");
        }

        /// <summary>
        /// GNO kademesine gore bir golge ogrenci bulur. Sinirlar
        /// <see cref="Sabitler.SINAMALI_GNO_BARAJI"/> /
        /// <see cref="Sabitler.USTUN_BASARI_GNO_BARAJI"/> sabitlerinden gelir;
        /// koda gomulu 2.00/3.00 YOKTUR. Bulunamazsa null.
        /// </summary>
        /// <param name="altSinir">Dahil edilen alt sinir (null = alt sinir yok).</param>
        /// <param name="ustSinir">Haric tutulan ust sinir (null = ust sinir yok).</param>
        protected static GolgeOgrenci KademeOgrencisiBul(decimal? altSinir, decimal? ustSinir)
        {
            if (altSinir.HasValue && ustSinir.HasValue)
            {
                return TekSatir<GolgeOgrenci>(SqlKademeOrta,
                    new object[] { altSinir.Value, ustSinir.Value }, "KademeOgrencisiBul");
            }

            if (ustSinir.HasValue)
            {
                return TekSatir<GolgeOgrenci>(SqlKademeAlt, new object[] { ustSinir.Value }, "KademeOgrencisiBul");
            }

            if (altSinir.HasValue)
            {
                return TekSatir<GolgeOgrenci>(SqlKademeUst, new object[] { altSinir.Value }, "KademeOgrencisiBul");
            }

            return null;
        }

        private static T TekSatir<T>(string sql, object[] parametreler, string cagiran)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    return db.Database.SqlQuery<T>(sql, parametreler).FirstOrDefault();
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " " + cagiran + " hatasi: " + ex.Message);
                return default(T);
            }
        }

        private static List<T> Liste<T>(string sql, object[] parametreler, string cagiran)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    return db.Database.SqlQuery<T>(sql, parametreler).ToList();
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " " + cagiran + " hatasi: " + ex.Message);
                return new List<T>();
            }
        }

        // =====================================================================
        // BARIYER DESENI — senaryolarin kalbi
        // =====================================================================

        /// <summary>
        /// Katilimcilarin her birini AYRI bir is parcaciginda hazirlar, hepsi
        /// bariyer onunde bekleyene kadar bekletir ve TEK sinyalle salar.
        ///
        /// <para>
        /// <b>Neden bariyer:</b> istekleri arka arkaya gondermek yaris DEGILDIR;
        /// birinci islem bitmeden ikincisi baslamazsa atomik sinir hic sinanmaz.
        /// Bariyer, N istegin ayni ana sikistirilmasini saglar ve sikismanin ne
        /// kadar basarili oldugu UYDURULMAZ: her istegin salinma ani ayri ayri
        /// olculur, ilk ve son salinma arasindaki GERCEK fark raporlanir.
        /// </para>
        /// <para>
        /// <b>Neden LongRunning:</b> ThreadPool minimumun uzerinde is parcacigini
        /// saniyede birkac tane enjekte eder; N gorevi havuza birakmak "ayni anda"
        /// iddiasini havuzun insafina birakirdi. LongRunning her katilimciya
        /// ayrilmis bir is parcacigi verir. Katilimci sayisi
        /// <see cref="YoraAyar.YarisKatilimciSayisi"/> ile 10'la sinirlidir —
        /// sinirsiz Task.Run YASAKTIR (Bolum 10).
        /// </para>
        /// <para>
        /// Exception sizdirmaz; her katilimcinin kendi hatasi kendi kaydina yazilir.
        /// </para>
        /// </summary>
        protected static YarisRaporu BariyerliCalistir(Guid kosuId, IList<YarisKatilimcisi> katilimcilar,
            CancellationToken jeton)
        {
            var rapor = new YarisRaporu();

            if (katilimcilar == null || katilimcilar.Count == 0)
            {
                return rapor;
            }

            int adet = katilimcilar.Count;
            var kayitlar = new YarisKaydi[adet];
            var hazirSayaci = new CountdownEvent(adet);
            var kapi = new ManualResetEventSlim(false);
            var kronometre = new Stopwatch();
            var gorevler = new Task[adet];

            try
            {
                for (int i = 0; i < adet; i++)
                {
                    int indeks = i;
                    YarisKatilimcisi katilimci = katilimcilar[i];

                    var kayit = new YarisKaydi
                    {
                        Sira = indeks + 1,
                        OgrenciID = katilimci.OgrenciID,
                        OgrenciNo = katilimci.OgrenciNo,
                        DersID = katilimci.DersID,
                        DersKodu = katilimci.DersKodu
                    };

                    kayitlar[indeks] = kayit;

                    gorevler[indeks] = Task.Factory.StartNew(
                        () => KatilimciyiCalistir(kosuId, katilimci, kayit, hazirSayaci, kapi, kronometre, jeton),
                        CancellationToken.None,
                        TaskCreationOptions.LongRunning,
                        TaskScheduler.Default);
                }

                // Hepsi hazir mi? Tolerans dolarsa yine de salariz: eksik hazirlikla
                // yapilan bir yaris, hic yapilmamis bir yaristan daha durusttur —
                // yeter ki bu durum raporda gorunsun.
                rapor.BariyerTamamlandiMi = hazirSayaci.Wait(TimeSpan.FromSeconds(BariyerHazirlikToleransSn));

                kronometre.Start();
                kapi.Set();

                rapor.TumGorevlerBittiMi = Task.WaitAll(gorevler, TimeSpan.FromSeconds(BariyerBitisToleransSn));
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " BariyerliCalistir hatasi: " + ex.Message);

                try
                {
                    kapi.Set(); // bekleyen gorev kalmasin
                }
                catch (Exception icEx)
                {
                    Trace.TraceError(YoraSabitler.LOG_ONEKI + " Bariyer kapisi acilamadi: " + icEx.Message);
                }
            }
            finally
            {
                // Tolerans dolduysa gorevler hala kapi/sayaci KULLANIYOR olabilir;
                // zorla oldurmek yasak oldugu icin (Bolum 10) dispose yalnizca
                // ortalik bosaldiysa yapilir, aksi halde GC toplar.
                if (rapor.TumGorevlerBittiMi)
                {
                    try
                    {
                        hazirSayaci.Dispose();
                        kapi.Dispose();
                    }
                    catch (Exception ex)
                    {
                        Trace.TraceError(YoraSabitler.LOG_ONEKI + " Bariyer kaynaklari birakilamadi: " + ex.Message);
                    }
                }
            }

            rapor.Kayitlar = kayitlar.Where(k => k != null).OrderBy(k => k.Sira).ToList();

            List<YarisKaydi> salinanlar = rapor.Kayitlar.Where(k => k.Salindi).ToList();
            if (salinanlar.Count >= 2)
            {
                rapor.SalinmaFarkiOlculduMu = true;
                rapor.SalinmaFarkiMs = salinanlar.Max(k => k.SalinmaOfsetMs) - salinanlar.Min(k => k.SalinmaOfsetMs);
            }

            return rapor;
        }

        private static void KatilimciyiCalistir(Guid kosuId, YarisKatilimcisi katilimci, YarisKaydi kayit,
            CountdownEvent hazirSayaci, ManualResetEventSlim kapi, Stopwatch kronometre, CancellationToken jeton)
        {
            YoraSimSecimServisi servis = null;

            try
            {
                // HAZIRLIK bariyerin ONUNDE yapilir: nesne insasi, JIT isinmasi ve
                // ilk erisim maliyeti olculen yaris penceresine karismasin.
                servis = new YoraSimSecimServisi();
            }
            catch (Exception ex)
            {
                kayit.BrKodu = YoraSimSecimServisi.KOD_HATA;
                kayit.Mesaj = "Katılımcı hazırlanamadı: " + ex.Message;
            }
            finally
            {
                try
                {
                    hazirSayaci.Signal();
                }
                catch (Exception ex)
                {
                    Trace.TraceError(YoraSabitler.LOG_ONEKI + " Bariyer hazir sinyali verilemedi: " + ex.Message);
                }
            }

            try
            {
                kapi.Wait(jeton);

                if (servis == null)
                {
                    return;
                }

                // Salinma ani OLCULUR: ortak kronometre kapi acilmadan hemen once
                // baslatilmistir, bu deger her katilimci icin gercek bir gecikmedir.
                kayit.SalinmaOfsetMs = kronometre.Elapsed.TotalMilliseconds;
                kayit.SalinmaUtc = DateTime.UtcNow;
                kayit.Salindi = true;

                SonucModel<YoraSecimSonucu> cevap =
                    servis.SimDersSec(kosuId, katilimci.OgrenciID, katilimci.DersID);

                YoraSecimSonucu veri = cevap != null ? cevap.Veri : null;

                if (veri == null)
                {
                    kayit.BrKodu = YoraSimSecimServisi.KOD_HATA;
                    kayit.Mesaj = "Simülasyon seçimi sonuçsuz döndü (Veri=null).";
                    return;
                }

                kayit.Basarili = veri.Basarili;
                kayit.BrKodu = veri.BrKodu;
                kayit.Mesaj = veri.Mesaj;
                kayit.SureMs = veri.SureMs;
                kayit.DenemeSayisi = veri.DenemeSayisi;
                kayit.KalanKontenjan = veri.KalanKontenjan;
                kayit.AlttanMi = veri.AlttanMi;
                kayit.YarisKazanildiMi = veri.YarisKazanildiMi;

                if (!string.IsNullOrEmpty(veri.OgrenciNo))
                {
                    kayit.OgrenciNo = veri.OgrenciNo;
                }

                if (!string.IsNullOrEmpty(veri.DersKodu))
                {
                    kayit.DersKodu = veri.DersKodu;
                }
            }
            catch (OperationCanceledException)
            {
                kayit.Mesaj = "Koşu iptal edildi; istek bariyerden salınmadan sonlandı.";
            }
            catch (Exception ex)
            {
                kayit.BrKodu = YoraSimSecimServisi.KOD_HATA;
                kayit.Mesaj = "Katılımcı beklenmeyen hata aldı: " + ex.Message;
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " Bariyer katilimcisi hatasi: " + ex.Message);
            }
        }

        // =====================================================================
        // Sonuc / bicimleme yardimcilari
        // =====================================================================

        /// <summary>Basarili senaryo sonucu (iddialarin tamami dogrulandi).</summary>
        protected static YoraSenaryoSonucu BasariliSonuc(List<string> bulgular, object olcumler)
        {
            return new YoraSenaryoSonucu
            {
                Basarili = true,
                Bulgular = bulgular ?? new List<string>(),
                OlcumlerJson = JsonYaz(olcumler)
            };
        }

        /// <summary>
        /// Basarisiz senaryo sonucu. "Basarisiz" burada SISTEM COKTU demek
        /// degildir; "senaryonun kanitlamayi ustlendigi sey bu kosuda
        /// olculemedi ya da beklenen sonucu vermedi" demektir. Gerekce daima
        /// yazilir, gizlenmez (Bolum 6).
        /// </summary>
        protected static YoraSenaryoSonucu Basarisiz(string hataMesaji, List<string> bulgular, object olcumler = null)
        {
            return new YoraSenaryoSonucu
            {
                Basarili = false,
                HataMesaji = hataMesaji,
                Bulgular = bulgular ?? new List<string>(),
                OlcumlerJson = JsonYaz(olcumler)
            };
        }

        /// <summary>Newtonsoft ile JSON uretir (System.Text.Json YASAK). Hata halinde null.</summary>
        protected static string JsonYaz(object olcumler)
        {
            if (olcumler == null)
            {
                return null;
            }

            try
            {
                return JsonConvert.SerializeObject(olcumler);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " JsonYaz hatasi: " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Olculen ondalikli degeri kultur bagimsiz bicimler. Kultur sabittir ki
        /// ekranda/raporda/JSON'da AYNI sayi ayni gorunsun.
        /// </summary>
        protected static string Sayi(double deger, int basamak)
        {
            try
            {
                return deger.ToString("F" + basamak.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                return "—";
            }
        }

        /// <summary>Olculmemis degerin ekran karsiligi: "—" (Bolum 6).</summary>
        protected static string OlculmemisIsaret
        {
            get { return "—"; }
        }

        // =====================================================================
        // Tasima tipleri — kolon adlari golge sema ile birebir eslesir
        // =====================================================================

        /// <summary>Golge ders satiri (YoraSimDersler).</summary>
        protected sealed class GolgeDers
        {
            public int DersID { get; set; }
            public string DersKodu { get; set; }
            public string DersAd { get; set; }
            public int Kredi { get; set; }
            public int Kontenjan { get; set; }
            public int DoluKontenjan { get; set; }
            public int BolumID { get; set; }
        }

        /// <summary>Golge ogrenci satiri (YoraSimOgrenciler).</summary>
        protected sealed class GolgeOgrenci
        {
            public int OgrenciID { get; set; }
            public string OgrenciNo { get; set; }
            public string AdSoyad { get; set; }
            public int BolumID { get; set; }
            public decimal? Gno { get; set; }
            public int KrediLimiti { get; set; }
            public string AlttanDersKodlari { get; set; }
        }

        /// <summary>Bariyere sokulacak tek istek.</summary>
        protected sealed class YarisKatilimcisi
        {
            public int OgrenciID { get; set; }
            public string OgrenciNo { get; set; }
            public int DersID { get; set; }
            public string DersKodu { get; set; }
        }

        /// <summary>
        /// Tek katilimcinin OLCULMUS sonucu. Hicbir alani tahmin degildir;
        /// olculemeyen alanlar varsayilan/null kalir.
        /// </summary>
        protected sealed class YarisKaydi
        {
            public int Sira { get; set; }
            public int OgrenciID { get; set; }
            public string OgrenciNo { get; set; }
            public int DersID { get; set; }
            public string DersKodu { get; set; }

            /// <summary>Istek bariyerden salindi mi (false = iptal/hazirlik hatasi).</summary>
            public bool Salindi { get; set; }

            /// <summary>Bariyer acildiktan sonra bu istegin baslama ani (ms, olculmus).</summary>
            public double SalinmaOfsetMs { get; set; }

            /// <summary>Salinma aninin duvar saati (UTC). YoraKosuLoglari.ZamanUtc ile ayni hassasiyet uzayi.</summary>
            public DateTime SalinmaUtc { get; set; }

            public bool Basarili { get; set; }
            public string BrKodu { get; set; }
            public string Mesaj { get; set; }
            public int SureMs { get; set; }
            public int DenemeSayisi { get; set; }
            public int? KalanKontenjan { get; set; }
            public bool AlttanMi { get; set; }
            public bool YarisKazanildiMi { get; set; }
        }

        /// <summary>Bir bariyer kosumunun tum olculmus ciktisi.</summary>
        protected sealed class YarisRaporu
        {
            public List<YarisKaydi> Kayitlar { get; set; } = new List<YarisKaydi>();

            /// <summary>Tum katilimcilar tolerans icinde bariyer onunde bulusabildi mi.</summary>
            public bool BariyerTamamlandiMi { get; set; }

            /// <summary>Tum gorevler tolerans icinde bitti mi.</summary>
            public bool TumGorevlerBittiMi { get; set; }

            /// <summary>Ilk ve son salinma arasindaki GERCEK fark (ms). Yalnizca en az 2 istek salindiysa olculur.</summary>
            public double SalinmaFarkiMs { get; set; }

            /// <summary>Salinma farki olculebildi mi (false ise ekranda "—" gosterilir).</summary>
            public bool SalinmaFarkiOlculduMu { get; set; }

            /// <summary>Basarili (kaydi yazilan) istek sayisi.</summary>
            public int BasariliSayisi
            {
                get { return Kayitlar == null ? 0 : Kayitlar.Count(k => k.Basarili); }
            }

            /// <summary>Belirli bir BR kodu ile reddedilen istek sayisi.</summary>
            public int KodSayisi(string brKodu)
            {
                if (Kayitlar == null)
                {
                    return 0;
                }

                return Kayitlar.Count(k => !k.Basarili && string.Equals(k.BrKodu, brKodu, StringComparison.Ordinal));
            }
        }
    }
}
