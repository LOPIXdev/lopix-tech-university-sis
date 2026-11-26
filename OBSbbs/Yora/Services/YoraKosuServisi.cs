using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.AspNet.SignalR;
using Newtonsoft.Json;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Ortak;
using OBSbbs.Yora.Core;
using OBSbbs.Yora.Hubs;
using OBSbbs.Yora.Models;

namespace OBSbbs.Yora.Services
{
    /// <summary>
    /// Bir simulasyon kosusunun yasam dongusu KAPISI. <see cref="YoraKosuDurumu"/>
    /// (RAM gercegi) ile <c>YoraKosulari</c> golge tablosunu (kalici kunye)
    /// birbirine baglar.
    /// <para>
    /// <b>Denetim (CLAUDE_YORA.md Bolum 5):</b> bu servis <see cref="DenetimHelper"/>'i
    /// yalnizca kosu baslangic/bitisinde (Bolum 5'teki TEK istisna) cagirir.
    /// Yuk yolunda (tek tek ders secimleri icin) DenetimHelper ASLA cagrilmaz.
    /// </para>
    /// <para>
    /// <b>Erisim deseni:</b> <c>YoraKosulari</c> EDMX'e eklenmemistir; erisim
    /// daima ham parametreli SQL ile, tablo adi <see cref="YoraSabitler"/>
    /// sabitinden gelecek sekilde yapilir (YoraTohumServisi ile ayni doktrin).
    /// </para>
    /// <para>
    /// Hicbir public metot exception sizdirmaz.
    /// </para>
    /// </summary>
    public class YoraKosuServisi
    {
        // =====================================================================
        // Ham SQL. Tablo adi daima YoraSabitler.TABLO_KOSULARI sabitinden gelir.
        // =====================================================================

        private static readonly string SQL_KOSU_EKLE =
            "INSERT INTO dbo.[" + YoraSabitler.TABLO_KOSULARI + "] " +
            "(KosuID, BaslangicUtc, Durum, SenaryoAdi, OperatorKullaniciID) " +
            "VALUES (@p0, @p1, @p2, @p3, @p4)";

        private static readonly string SQL_KOSU_DURDUR_GUNCELLE =
            "UPDATE dbo.[" + YoraSabitler.TABLO_KOSULARI + "] " +
            "SET BitisUtc = @p1, Durum = @p2, ToplamIslem = @p3, BasariliIslem = @p4, HataliIslem = @p5 " +
            "WHERE KosuID = @p0";

        private static readonly string SQL_KOSU_OZET_YAZ =
            "UPDATE dbo.[" + YoraSabitler.TABLO_KOSULARI + "] SET OzetJson = @p1 WHERE KosuID = @p0";

        private static readonly string SQL_SATIR_SAYISI_ON_EKI =
            "SELECT COUNT(*) FROM dbo.[";

        /// <summary>Golge dunyanin 7 tablosu — YoraTohumServisi.Temizle ile AYNI sabit sira.</summary>
        private static readonly string[] GOLGE_TABLOLAR =
        {
            YoraSabitler.TABLO_SIM_SECIMLERI,
            YoraSabitler.TABLO_SIM_DERSLER,
            YoraSabitler.TABLO_SIM_OGRENCILER,
            YoraSabitler.TABLO_SIM_DERS_SAATLERI,
            YoraSabitler.TABLO_METRIK_ORNEKLERI,
            YoraSabitler.TABLO_KOSU_LOG,
            YoraSabitler.TABLO_KOSULARI
        };

        // =====================================================================
        // Kosu TABANI (FFB 4.3 dogrulama paneli kiyaslamasi icin).
        // Kosu baslarken alinan salt-okuma anligoruntu RAM'de saklanir; panel
        // "kosu oncesi / su an / fark" olarak yan yana gosterir. Gercek
        // tablolardaki degerler koda gore ASLA degismemeli (fark 0); bu RAM
        // tabani DB'den degil, KosuBaslat aninda cekilmis canli sayimlardan gelir.
        // =====================================================================

        private static readonly object _tabanKilit = new object();
        private static YoraDogrulamaRaporu _kosuTabani;

        // =====================================================================
        // METOT 1 — KosuBaslat
        // =====================================================================

        /// <summary>
        /// Yeni bir simulasyon kosusu baslatir: RAM slotunu ayirir, golge
        /// dunyayi sifirlayip yeniden tohumlar, kalici kunyeyi acar ve TEK
        /// denetim satirini yazar. Yuk uretimini BASLATMAZ (FFB 2.1'de eklenecek
        /// ayri bir cagridir).
        /// </summary>
        public SonucModel<Guid> KosuBaslat(int operatorKullaniciId, string senaryoAdi, string language)
        {
            try
            {
                // 1) AYNI ANDA TEK KOSU kontrolu + RAM slotu (Durum = Hazirlaniyor).
                var slotSonuc = YoraKosuDurumu.Baslat(senaryoAdi, YoraAyar.MaksimumEszamanli);
                if (!slotSonuc.Basarili)
                {
                    return SonucModel<Guid>.HataSonuc(slotSonuc.Mesaj);
                }

                Guid kosuId = slotSonuc.Veri;

                // 2) Onceki kosunun izini sil.
                var temizlikSonucu = new YoraTohumServisi().Temizle();
                if (!temizlikSonucu.Basarili)
                {
                    YoraKosuDurumu.IsaretleHata(temizlikSonucu.Mesaj);
                    YoraKosuDurumu.Sifirla();
                    return SonucModel<Guid>.HataSonuc(Ui.Text("YoraServer.CouldNotClearShadowData") + temizlikSonucu.Mesaj);
                }

                // 3) Golge dunyayi kur.
                var tohumSonucu = new YoraTohumServisi().Tohumla(new YoraTohumAyari());
                if (!tohumSonucu.Basarili)
                {
                    YoraKosuDurumu.IsaretleHata(tohumSonucu.Mesaj);
                    YoraKosuDurumu.Sifirla();
                    return SonucModel<Guid>.HataSonuc(Ui.Text("YoraServer.CouldNotSeedShadowData") + tohumSonucu.Mesaj);
                }

                // 4) YoraKosulari'na satir ac, Durum = Calisiyor.
                using (var db = new DersSecimDBEntities())
                {
                    db.Database.ExecuteSqlCommand(SQL_KOSU_EKLE,
                        kosuId, DateTime.UtcNow, YoraSabitler.DURUM_CALISIYOR,
                        (object)senaryoAdi ?? DBNull.Value, operatorKullaniciId);
                }

                var calisiyorSonuc = YoraKosuDurumu.CalisiyorIsaretle();
                if (!calisiyorSonuc.Basarili)
                {
                    YoraKosuDurumu.IsaretleHata(calisiyorSonuc.Mesaj);
                    YoraKosuDurumu.Sifirla();
                    return SonucModel<Guid>.HataSonuc(calisiyorSonuc.Mesaj);
                }

                // 4b) Canli spikeri baslat. BURADA baslatilir (sahne akisindaki
                //     YoraTelemetriServisi.Baslat satirinda degil) cunku KosuBaslat
                //     hem tek dugmeli sahnenin hem /yora/teshis uzerinden elle
                //     baslatmanin ORTAK gecis noktasidir. Telemetri ornekleyicisi
                //     henuz ayakta olmayabilir; spiker bu durumda ornek bulamaz ve
                //     SESSIZ kalir (Katman 3) — hazirlik/geri sayim boyunca hicbir
                //     sey yayinlamaz. Yora.Ai.Enabled=false ise metot kendisi
                //     sessizce cikar; exception sizdirmaz.
                YoraSpikerServisi.Baslat(kosuId, language);

                // 5) Kosu TABANINI yakala (dogrulama paneli kiyaslamasi icin).
                //    Salt-okuma; basarisiz olursa panel "taban yok" gosterir, kosu DURMAZ.
                try
                {
                    var tabanSonuc = DogrulamaRaporu();
                    lock (_tabanKilit)
                    {
                        _kosuTabani = tabanSonuc.Basarili ? tabanSonuc.Veri : null;
                    }
                }
                catch (Exception exTaban)
                {
                    LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " Kosu tabani yakalanamadi (panel kiyaslamasi eksik olabilir).", exTaban);
                    lock (_tabanKilit) { _kosuTabani = null; }
                }

                // 6) Bolum 5'teki TEK istisna: kosu baslangicinin GERCEK denetime tek satiri.
                DenetimHelper.YazBagimsiz(operatorKullaniciId, IslemTipi.Guvenlik,
                    YoraSabitler.TABLO_KOSULARI,
                    "[YORA] Simulasyon kosusu baslatildi. KosuID=" + kosuId +
                    ", Senaryo='" + senaryoAdi + "'.");

                LogHelper.Bilgi(YoraSabitler.LOG_ONEKI_SIM + " Kosu baslatildi. KosuID=" + kosuId +
                                 ", Senaryo='" + senaryoAdi + "'.");

                return SonucModel<Guid>.BasariliSonuc(kosuId, Ui.Text("YoraServer.RunStarted"));
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " KosuBaslat sirasinda beklenmeyen hata.", ex);
                YoraKosuDurumu.IsaretleHata(ex.Message);
                YoraKosuDurumu.Sifirla();
                return SonucModel<Guid>.HataSonuc(Ui.Text("YoraServer.AnUnexpectedErrorPreventedTheRunFromStarting"));
            }
        }

        // =====================================================================
        // METOT 2 — KosuDurdur
        // =====================================================================

        /// <summary>
        /// Calisan kosuyu durdurur: iptal token'ini tetikler (yuk uretici bunu
        /// gorup durur), kalici kunyeyi (BitisUtc + sayaclar) gunceller. Golge
        /// veriyi SILMEZ — durdurmak temizlemek degildir; jüri sonuclara
        /// durdurduktan sonra bakabilmelidir.
        /// </summary>
        public SonucModel KosuDurdur()
        {
            try
            {
                // ASIL KAPANIS NOKTASI: hem SahneDurdur (Yora/Services/YoraSahneServisi.cs)
                // hem SistemiEskiHalineDondur (asagida, ayni sinif) buraya delege eder;
                // dolayisiyla bu iki cagiri BURADA, diger temizlik adimlarindan ONCE
                // durur. Gerekce: Durdur cagrilmazsa _calisiyor bayragi true kalir ve
                // bir sonraki koşuda YoraTelemetriServisi.Baslat SESSIZCE no-op olup
                // metrikleri ONCEKI KosuID ile etiketlemeye devam eder — bu, kapanis
                // raporundaki (FFB 6.1) KosuID bazli ayrimi ve "geri al sonrasi paket
                // hala dogru" garantisini bozar. Ikisi de kendi ici try/catch ile
                // exception sizdirmaz, ayrica sarilmaz.
                YoraLogServisi.TahliyeDurdur();
                YoraTelemetriServisi.Durdur();

                // Spiker de burada durur: ucusta olan bir AI cevabi varsa
                // pencere numarasi degistigi icin "gec gelen cevap" sayilip
                // ATILIR — kosu bittikten sonra ekrana yorum dusmez.
                YoraSpikerServisi.Durdur();

                // FFB 5.1-ek5: PIN yasam dongusu KOSU yasam dongusunden
                // BAGIMSIZDIR — burada ARTIK YoraPinYoneticisi.Temizle()
                // CAGRILMAZ. Gerekce: operator ayni jüri PIN'iyle koşuyu
                // durdurup TEKRAR baslatabilmelidir (orn. bir senaryoyu
                // yeniden calistirmak icin durdur→baslat yapmasi, jüriye
                // "yeni kod okut" demek zorunda birakmamali). PIN'in tek
                // olum yollari artik: (a) SeansiSifirla (asagida), (b)
                // YoraAyar.PinGecerlilikDakika suresinin dolmasi (bkz.
                // YoraPinYoneticisi.Dogrula/BelirtecGecerliMi), (c) PIN
                // basina hatali deneme siniri (mevcut, degismedi).

                Guid? kosuId = YoraKosuDurumu.AktifKosuId;
                long toplam = YoraKosuDurumu.ToplamIslem;
                long basarili = YoraKosuDurumu.BasariliIslem;
                long hatali = YoraKosuDurumu.HataliIslem;

                var durdurSonucu = YoraKosuDurumu.Durdur();
                if (!durdurSonucu.Basarili)
                {
                    return durdurSonucu;
                }

                if (kosuId.HasValue)
                {
                    try
                    {
                        using (var db = new DersSecimDBEntities())
                        {
                            db.Database.ExecuteSqlCommand(SQL_KOSU_DURDUR_GUNCELLE,
                                kosuId.Value, DateTime.UtcNow, YoraSabitler.DURUM_DURDURULDU,
                                SayiyaKirp(toplam), SayiyaKirp(basarili), SayiyaKirp(hatali));
                        }
                    }
                    catch (Exception ex)
                    {
                        // Kalici kunye guncellenemedi bile olsa RAM durumu zaten
                        // Durduruldu'dur; jüri ekranda dogru durumu gorur.
                        LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM +
                                        " KosuDurdur: YoraKosulari satiri guncellenemedi.", ex);
                    }
                }

                LogHelper.Bilgi(YoraSabitler.LOG_ONEKI_SIM + " Kosu durduruldu. KosuID=" + kosuId + ".");
                return SonucModel.BasariliSonuc(Ui.Text("YoraServer.RunStopped"));
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " KosuDurdur sirasinda beklenmeyen hata.", ex);
                return SonucModel.HataSonuc(Ui.Text("YoraServer.AnUnexpectedErrorPreventedTheRunFromStopping"));
            }
        }

        // =====================================================================
        // METOT 3 — SistemiEskiHalineDondur (SOVUN "TEK TIK" DUGMESI)
        // =====================================================================

        /// <summary>
        /// Kosu calisiyorsa once durdurur, kapanis ozetini RAM'e alir, golge
        /// dunyayi TAMAMEN siler ve RAM durumunu sifirlar.
        /// <para>
        /// <b>OzetJson tasarim karari:</b> <c>YoraKosulari</c> da az sonra
        /// TRUNCATE edilecek 7 tablodan biridir (adim 3 hepsini siler); bu
        /// tabloya yazilan <c>OzetJson</c> saniyeler sonra silinecegi icin TEK
        /// kaynak OLAMAZ. Bu yuzden: (a) kapanis ozeti icin gereken TUM veri
        /// (RAM sayaclari + <see cref="DogrulamaRaporu"/>) TRUNCATE'den ONCE
        /// bir <see cref="YoraGeriAlmaRaporu"/> nesnesine okunur ve bu nesne
        /// DOGRUDAN caller'a (controller/view) dondurulur — kalici kaynak
        /// budur; (b) aym veri, sadece "TRUNCATE'den once surec cokerse"
        /// ihtimaline karsi, best-effort olarak <c>YoraKosulari.OzetJson</c>'a
        /// da yazilir (durabilite sigortasi, birincil kaynak degil).
        /// </para>
        /// </summary>
        public SonucModel<YoraGeriAlmaRaporu> SistemiEskiHalineDondur(int operatorKullaniciId)
        {
            try
            {
                Guid? kosuId = YoraKosuDurumu.AktifKosuId;
                var asamaOnce = YoraKosuDurumu.Durum;

                // 1) Kosu calisiyorsa once durdur.
                if (asamaOnce == YoraKosuAsamasi.Hazirlaniyor ||
                    asamaOnce == YoraKosuAsamasi.Calisiyor ||
                    asamaOnce == YoraKosuAsamasi.Durduruluyor)
                {
                    KosuDurdur();
                }

                long toplam = YoraKosuDurumu.ToplamIslem;
                long basarili = YoraKosuDurumu.BasariliIslem;
                long hatali = YoraKosuDurumu.HataliIslem;

                // 2) Kapanis ozeti icin gereken metrikleri, SILMEDEN ONCE, RAM'e oku.
                var dogrulamaOnceSonuc = DogrulamaRaporu();
                var dogrulamaOnce = dogrulamaOnceSonuc.Veri;

                var rapor = new YoraGeriAlmaRaporu
                {
                    KosuID = kosuId,
                    ToplamIslem = toplam,
                    BasariliIslem = basarili,
                    HataliIslem = hatali,
                    SilinenSatirSayilari = dogrulamaOnce != null
                        ? dogrulamaOnce.GolgeTabloSatirSayilari
                        : new Dictionary<string, int>()
                };

                // 2c) FFB 6.1: rapor paketini TEMIZLIKTEN ONCE uret ve dondur.
                //     Uret() golge tablolardan okur; TRUNCATE'ten (adim 3) sonra
                //     cagirmak veri kaybi olurdu. Paket artik kapanis ozetinin
                //     BIRINCIL kaydidir; YoraGeriAlmaRaporu ekran/geri-uyumluluk
                //     icin dondurulmeye devam eder.
                YoraRaporPaketi paket = null;
                if (kosuId.HasValue)
                {
                    try
                    {
                        paket = YoraRaporPaketiServisi.Uret(kosuId.Value);
                        DoldurButunluk(paket);
                        YoraRaporPaketiServisi.Dondur(paket);
                    }
                    catch (Exception exPaket)
                    {
                        LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM +
                                        " SistemiEskiHalineDondur: rapor paketi uretilemedi.", exPaket);
                    }
                }

                // 2b) Durabilite sigortasi: kapanis ozetini DB'ye de yaz. Mevcut
                //     OzetJson mekanizmasi FFB 6.1 ile pakete DEVREDILDI (ikili
                //     kayit): paket uretilebildiyse TAM paket, uretilemezse eski
                //     kucuk ozet yazilir.
                if (kosuId.HasValue)
                {
                    try
                    {
                        string ozetJson = paket != null
                            ? JsonConvert.SerializeObject(paket)
                            : JsonConvert.SerializeObject(new
                            {
                                rapor.ToplamIslem,
                                rapor.BasariliIslem,
                                rapor.HataliIslem,
                                rapor.SilinenSatirSayilari
                            });

                        using (var db = new DersSecimDBEntities())
                        {
                            db.Database.ExecuteSqlCommand(SQL_KOSU_OZET_YAZ, kosuId.Value, ozetJson);
                        }
                    }
                    catch (Exception ex)
                    {
                        LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM +
                                        " SistemiEskiHalineDondur: OzetJson sigorta yazimi basarisiz.", ex);
                    }
                }

                // 3) Golge dunyayi TAMAMEN sil (7 tablo TRUNCATE, YoraKosulari dahil).
                var temizlikSonucu = new YoraTohumServisi().Temizle();
                rapor.TemizlikBasarili = temizlikSonucu.Basarili;

                // 4) RAM durumunu sifirla.
                YoraKosuDurumu.Sifirla();

                // FFB 5.1-ek5: burada ARTIK YoraPinYoneticisi.Temizle()
                // CAGRILMAZ. "Geri Al" (bu metot) golge dunyayi siler ama PIN'e
                // dokunmaz — PIN'in yasam dongusu koşununkinden BAGIMSIZDIR
                // (bkz. KosuDurdur XML doc, ayni gerekce). PIN'i (ve acik
                // kumanda oturumlarini) gercekten olduren TEK yer artik
                // SeansiSifirla'dir.

                // 5) TRUNCATE sonrasi dogrulama: golge tablolar 0, gercek tablolar degismedi.
                var dogrulamaSonraSonuc = DogrulamaRaporu();
                rapor.DogrulamaSonrasi = dogrulamaSonraSonuc.Veri;

                // FFB 6.1: temizlik sonrasi dogrulamayi pakete de isle ve tekrar
                // dondur (RAM kopyasi + ayni disk dosyasi guncellenir).
                if (paket != null)
                {
                    try
                    {
                        paket.DogrulamaSonrasi = dogrulamaSonraSonuc.Veri;
                        YoraRaporPaketiServisi.Dondur(paket);
                    }
                    catch (Exception exPaket2)
                    {
                        LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM +
                                        " SistemiEskiHalineDondur: paket temizlik-sonrasi guncellemesi basarisiz.", exPaket2);
                    }
                }

                // 6) Kosu tabanini temizle: golge dunya silindi, kiyaslanacak taban kalmadi.
                lock (_tabanKilit) { _kosuTabani = null; }

                // 7) Bolum 5'teki TEK istisna: kapanisin GERCEK denetime tek satiri.
                DenetimHelper.YazBagimsiz(operatorKullaniciId, IslemTipi.Guvenlik,
                    YoraSabitler.TABLO_KOSULARI,
                    "[YORA] Sistem eski haline dondu. KosuID=" + kosuId + ".");

                LogHelper.Bilgi(YoraSabitler.LOG_ONEKI_SIM + " Sistem eski haline dondu. KosuID=" +
                                 kosuId + ", TemizlikBasarili=" + rapor.TemizlikBasarili + ".");

                return SonucModel<YoraGeriAlmaRaporu>.BasariliSonuc(rapor, Ui.Text("YoraServer.TheSystemReturnedToItsPreviousState"));
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " SistemiEskiHalineDondur sirasinda beklenmeyen hata.", ex);

                // Savunma: her ihtimalde RAM'i bosalt ki sistem kilitli kalmasin.
                YoraKosuDurumu.Sifirla();

                return SonucModel<YoraGeriAlmaRaporu>.HataSonuc(Ui.Text("YoraServer.CouldNotRestoreThePreviousState") + ex.Message);
            }
        }

        // =====================================================================
        // METOT 3B — SeansiSifirla (FFB 5.1-ek5: TAM sifirlama — veri + PIN + arayuz)
        // =====================================================================

        /// <summary>
        /// <b>YIKICI ISLEM.</b> Bir sunum/prova oturumunu bastan baslatmak icin
        /// TEK dugme: golge veriyi siler, kumanda PIN'ini (ve ona bagli TUM
        /// acik kumanda oturumlarini) gecersiz kilar, RAM telemetri/log
        /// tamponlarini bosaltir ve tum baglı istemcilere (operator ekrani +
        /// varsa acik kumanda) "seansSifirlandi" paketiyle haber verir.
        /// <para>
        /// <b>SistemiEskiHalineDondur'dan (Geri Al) farki:</b> o metot yalnizca
        /// veriyi temizler, PIN'e DOKUNMAZ (bkz. FFB 5.1-ek5 — PIN yasam
        /// dongusu koşununkinden bagimsizdir). Bu metot ise PIN'i de olduren
        /// TEK yerdir; operatorun "artik bu jüri PIN'ini herkes biliyor,
        /// tamamen sifirdan baslamak istiyorum" dedigi andir.
        /// </para>
        /// <para>
        /// Sira: (1) koşu calisiyorsa <see cref="KosuDurdur"/>, (2)
        /// <see cref="SistemiEskiHalineDondur"/> (7 golge tablo TRUNCATE +
        /// kapanis ozeti), (3) <see cref="YoraPinYoneticisi.Temizle"/> — ARTIK
        /// SADECE BURADA cagrilir, (4) <see cref="YoraLogServisi"/> ve
        /// <see cref="YoraTelemetriServisi"/>'nin RAM tamponlari (onceki
        /// koşunun "son loglar"/"son anlik goruntu" kalintisi yeni koşuyu
        /// kirletmesin), (5) <see cref="YoraKosuDurumu.Sifirla"/> (adim 2
        /// zaten cagirir, idempotent oldugu icin tekrari zararsizdir — burada
        /// aciklik icin ayrica belirtilir), (6) SignalR yayini.
        /// </para>
        /// <para>
        /// Yayin <see cref="YoraYayinci"/> KUYRUGUNU KULLANMAZ: bu olay saniyede
        /// binlerce degil, sunum basina birkac kez olusan BILEREK SEYREK bir
        /// olaydir (Bolum 7'nin yasakladigi "olay basina Clients cagrisi"
        /// hot-path telemetri icindir, bu ona girmez) ve DERHAL, batching
        /// gecikmesi olmadan gitmelidir — istemci grafikleri/DOM'u geciken bir
        /// tick yerine ANINDA sifirlamalidir. Grup ayrimi YOKTUR
        /// (<c>Clients.All</c>): operator ekrani zaten <c>YoraOperatorGrubu</c>'na
        /// katilir ama acik bir kumanda sekmesi (ileride SignalR baglarsa) da
        /// aninda haberdar olsun diye kasitli olarak grupsuz gonderilir.
        /// </para>
        /// <para>Hicbir adim exception sizdirmaz; her adim kendi try/catch'inde izole edilir.</para>
        /// </summary>
        public SonucModel SeansiSifirla(int operatorKullaniciId)
        {
            try
            {
                Guid? kosuIdOnce = YoraKosuDurumu.AktifKosuId;
                var asamaOnce = YoraKosuDurumu.Durum;

                // 1) Koşu calisiyorsa once durdur.
                if (asamaOnce == YoraKosuAsamasi.Hazirlaniyor ||
                    asamaOnce == YoraKosuAsamasi.Calisiyor ||
                    asamaOnce == YoraKosuAsamasi.Durduruluyor)
                {
                    KosuDurdur();
                }

                // 2) Golge dunyayi TAMAMEN sil (7 tablo TRUNCATE dahil RAM sifirlamasi).
                var geriAlSonucu = SistemiEskiHalineDondur(operatorKullaniciId);

                // 3) PIN'i (ve ona bagli TUM acik kumanda oturumlarini) olduren TEK yer.
                YoraPinYoneticisi.Temizle();

                // 4) RAM tamponlarini bosalt: onceki koşunun log/telemetri
                //    kalintisi yeni koşuyu kirletmesin. Ikisi de kendi ici
                //    try/catch ile exception sizdirmaz.
                YoraLogServisi.SonLoglariSifirla();
                YoraTelemetriServisi.SonGoruntuyuSifirla();

                // 5) RAM durumu zaten adim 2 icinde sifirlandi (YoraKosuDurumu.Sifirla);
                //    burada tekrar cagirmak idempotent ve zararsizdir, aciklik icin durur.
                YoraKosuDurumu.Sifirla();

                // 6) TUM baglı istemcilere ANINDA (batching kuyrugu ATLANARAK) haber ver.
                SeansSifirlandiYayinla(kosuIdOnce);

                LogHelper.Bilgi(YoraSabitler.LOG_ONEKI_SIM + " Seans sifirlandi. OncekiKosuID=" + kosuIdOnce + ".");

                return SonucModel.BasariliSonuc(Ui.Text("YoraServer.SessionReset"));
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " SeansiSifirla sirasinda beklenmeyen hata.", ex);

                // Savunma: her ihtimalde RAM'i bosalt ve PIN'i olu birak ki
                // sistem yari sifirlanmis, kilitli bir durumda kalmasin.
                try { YoraPinYoneticisi.Temizle(); } catch { }
                YoraKosuDurumu.Sifirla();

                return SonucModel.HataSonuc(Ui.Text("YoraServer.CouldNotResetTheSession") + ex.Message);
            }
        }

        /// <summary>
        /// <see cref="SeansiSifirla"/>'nin son adimi: tum baglı SignalR
        /// istemcilerine (grup ayrimi olmadan) "seansSifirlandi" olayini
        /// DERHAL yollar. Exception sizdirmaz; yayin basarisiz olsa bile
        /// sifirlama islemi GECERLIDIR (kayip yalnizca bir ekran bildirimidir,
        /// operator F5 ile de guncel/bos durumu gorur).
        /// </summary>
        private static void SeansSifirlandiYayinla(Guid? oncekiKosuId)
        {
            try
            {
                IHubContext baglam = GlobalHost.ConnectionManager.GetHubContext<YoraHub>();
                baglam.Clients.All.seansSifirlandi(new
                {
                    tip = "seansSifirlandi",
                    zamanUtc = DateTime.UtcNow,
                    oncekiKosuId = oncekiKosuId
                });
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " SeansSifirlandiYayinla hatasi: " + ex.Message);
            }
        }

        // =====================================================================
        // METOT 4 — DogrulamaRaporu (salt-okuma, hicbir sey degistirmez)
        // =====================================================================

        /// <summary>
        /// Gercek tablolara DOKUNULMADIGINI kanitlayan salt-okuma raporu.
        /// FFB 4.3'te ekrana baglanacak.
        /// </summary>
        public SonucModel<YoraDogrulamaRaporu> DogrulamaRaporu()
        {
            try
            {
                var rapor = new YoraDogrulamaRaporu();

                using (var db = new DersSecimDBEntities())
                {
                    rapor.DersSecimleriSatirSayisi = db.DersSecimleri.Count();
                    rapor.DerslerDoluKontenjanToplami = db.Dersler.Sum(d => (int?)d.DoluKontenjan) ?? 0;
                    rapor.IslemLoglariSatirSayisi = db.IslemLoglari.Count();

                    foreach (string tablo in GOLGE_TABLOLAR)
                    {
                        // Tablo adi daima yukaridaki sabit dizinden gelir.
                        int sayi = db.Database
                            .SqlQuery<int>(SQL_SATIR_SAYISI_ON_EKI + tablo + "]")
                            .FirstOrDefault();

                        rapor.GolgeTabloSatirSayilari[tablo] = sayi;
                    }
                }

                return SonucModel<YoraDogrulamaRaporu>.BasariliSonuc(rapor, Ui.Text("YoraServer.VerificationReportGenerated"));
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " DogrulamaRaporu sirasinda hata olustu.", ex);
                return SonucModel<YoraDogrulamaRaporu>.HataSonuc(Ui.Text("YoraServer.CouldNotGenerateTheVerificationReport") + ex.Message);
            }
        }

        // =====================================================================
        // METOT 5 — DogrulamaKiyasla (FFB 4.3: panelin "kosu oncesi / su an / fark")
        // =====================================================================

        /// <summary>
        /// Dogrulama panelinin kiyaslama gorunumu icin: koda gore SABIT olması
        /// gereken gercek tablo sayilari ile koşu tabanindaki degerleri YAN YANA
        /// dondurur. <c>suAn</c> her cagride CANLI sorgudan gelir (rozet sahte
        /// olamaz); <c>taban</c> <see cref="KosuBaslat"/> aninda RAM'e alinmis
        /// snapshot'tir. Salt-okuma; hicbir sey degistirmez, exception sizdirmaz.
        /// <para>
        /// Veri (anonim): <c>{ tabanVarMi, kosuAktifMi, taban, suAn }</c> —
        /// <c>taban</c>/<c>suAn</c> birer <see cref="YoraDogrulamaRaporu"/>.
        /// </para>
        /// </summary>
        public SonucModel DogrulamaKiyasla()
        {
            try
            {
                var suAnSonuc = DogrulamaRaporu();
                if (!suAnSonuc.Basarili)
                {
                    return SonucModel.HataSonuc(suAnSonuc.Mesaj);
                }

                YoraDogrulamaRaporu taban;
                lock (_tabanKilit)
                {
                    taban = _kosuTabani;
                }

                var sonuc = SonucModel.BasariliSonuc(Ui.Text("YoraServer.VerificationComparisonGenerated"));
                sonuc.Veri = new
                {
                    tabanVarMi = taban != null,
                    kosuAktifMi = YoraKosuDurumu.AktifKosuId.HasValue,
                    taban = taban,
                    suAn = suAnSonuc.Veri
                };
                return sonuc;
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " DogrulamaKiyasla sirasinda hata olustu.", ex);
                return SonucModel.HataSonuc(Ui.Text("YoraServer.CouldNotGenerateTheVerificationComparison") + ex.Message);
            }
        }

        // =====================================================================
        // METOT 6 — KosuyuSonlandir (FFB 6.1: durdur + paketi dondur, TEMIZLEMEZ)
        // =====================================================================

        /// <summary>
        /// Kosuyu (calisiyorsa) durdurur, rapor paketini TEMIZLIKTEN ONCE uretip
        /// dondurur ama golge dunyayi SILMEZ. Gerekce: sunumda "once raporu gor,
        /// sonra temizle" sirasi da mumkun olmalidir; operator
        /// <see cref="SistemiEskiHalineDondur"/> (durdur + temizle) yerine bu
        /// metodu secip once pakete bakabilir, sonra ayrica temizleyebilir.
        /// Exception sizdirmaz.
        /// </summary>
        public SonucModel<YoraRaporPaketi> KosuyuSonlandir()
        {
            try
            {
                Guid? kosuId = YoraKosuDurumu.AktifKosuId;
                var asamaOnce = YoraKosuDurumu.Durum;

                if (asamaOnce == YoraKosuAsamasi.Hazirlaniyor ||
                    asamaOnce == YoraKosuAsamasi.Calisiyor ||
                    asamaOnce == YoraKosuAsamasi.Durduruluyor)
                {
                    KosuDurdur();
                }

                if (!kosuId.HasValue)
                {
                    return SonucModel<YoraRaporPaketi>.HataSonuc(Ui.Text("YoraServer.ThereIsNoActiveRunToEnd"));
                }

                YoraRaporPaketi paket = YoraRaporPaketiServisi.Uret(kosuId.Value);
                DoldurButunluk(paket);
                YoraRaporPaketiServisi.Dondur(paket);

                LogHelper.Bilgi(YoraSabitler.LOG_ONEKI_SIM +
                                 " Kosu sonlandirildi (golge dunya TEMIZLENMEDI). KosuID=" + kosuId + ".");

                return SonucModel<YoraRaporPaketi>.BasariliSonuc(paket,
                    Ui.Text("YoraServer.RunEndedAndReportPackageCapturedShadowDataWas"));
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " KosuyuSonlandir sirasinda beklenmeyen hata.", ex);
                return SonucModel<YoraRaporPaketi>.HataSonuc(Ui.Text("YoraServer.AnUnexpectedErrorPreventedTheRunFromEnding"));
            }
        }

        /// <summary>
        /// Kosu tabani (KosuBaslat aninda alinan salt-okuma anligoruntu) RAM
        /// kopyasi. Rapor paketi "gercek tablolar degismedi" kanitini bununla
        /// kurar. Taban yoksa null.
        /// </summary>
        public YoraDogrulamaRaporu KosuTabani()
        {
            lock (_tabanKilit)
            {
                return _kosuTabani;
            }
        }

        /// <summary>
        /// Rapor paketine butunluk kaniti alanlarini isler: kosu tabani + taban
        /// ile anlik (temizlik oncesi) arasindaki gercek tablo farki (hepsi 0
        /// olmali). <see cref="YoraRaporPaketi.DogrulamaSonrasi"/> burada
        /// DOLDURULMAZ; onu temizlikten sonra <see cref="SistemiEskiHalineDondur"/>
        /// ekler. Exception sizdirmaz.
        /// </summary>
        private void DoldurButunluk(YoraRaporPaketi paket)
        {
            try
            {
                if (paket == null)
                {
                    return;
                }

                paket.DogrulamaTabani = KosuTabani();
                paket.GercekTabloFarki = GercekTabloFarkiHesapla(paket.DogrulamaTabani, paket.DogrulamaAnlik);
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " DoldurButunluk hatasi.", ex);
            }
        }

        private static Dictionary<string, long> GercekTabloFarkiHesapla(YoraDogrulamaRaporu taban, YoraDogrulamaRaporu anlik)
        {
            var fark = new Dictionary<string, long>();

            if (taban == null || anlik == null)
            {
                return fark;
            }

            fark["DersSecimleriSatirSayisi"] = (long)anlik.DersSecimleriSatirSayisi - taban.DersSecimleriSatirSayisi;
            fark["DerslerDoluKontenjanToplami"] = (long)anlik.DerslerDoluKontenjanToplami - taban.DerslerDoluKontenjanToplami;
            fark["IslemLoglariSatirSayisi"] = (long)anlik.IslemLoglariSatirSayisi - taban.IslemLoglariSatirSayisi;
            return fark;
        }

        // =====================================================================
        // Yardimcilar
        // =====================================================================

        /// <summary>YoraKosulari sayac kolonlari INT'tir; tasma olmadan kirpilir.</summary>
        private static int SayiyaKirp(long deger)
        {
            if (deger < 0) return 0;
            if (deger > int.MaxValue) return int.MaxValue;
            return (int)deger;
        }
    }
}
