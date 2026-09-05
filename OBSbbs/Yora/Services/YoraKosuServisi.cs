using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Ortak;
using OBSbbs.Yora.Core;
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
        public SonucModel<Guid> KosuBaslat(int operatorKullaniciId, string senaryoAdi)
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
                    return SonucModel<Guid>.HataSonuc("Golge dunya temizlenemedi: " + temizlikSonucu.Mesaj);
                }

                // 3) Golge dunyayi kur.
                var tohumSonucu = new YoraTohumServisi().Tohumla(new YoraTohumAyari());
                if (!tohumSonucu.Basarili)
                {
                    YoraKosuDurumu.IsaretleHata(tohumSonucu.Mesaj);
                    YoraKosuDurumu.Sifirla();
                    return SonucModel<Guid>.HataSonuc("Golge dunya tohumlanamadi: " + tohumSonucu.Mesaj);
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

                return SonucModel<Guid>.BasariliSonuc(kosuId, "Kosu baslatildi.");
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " KosuBaslat sirasinda beklenmeyen hata.", ex);
                YoraKosuDurumu.IsaretleHata(ex.Message);
                YoraKosuDurumu.Sifirla();
                return SonucModel<Guid>.HataSonuc("Kosu baslatilamadi (beklenmeyen hata).");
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

                // FFB 5.1-ek4: koşu kapaniyorsa kumanda kodu da olmelidir.
                // Kod koşuya baglidir; koşu bittikten sonra gecerli kalan bir
                // PIN, "sunum bitti ama kapi acik" demektir. Belirtecler de
                // PIN'e bagli oldugu icin acik kumanda oturumlari ayni anda
                // duser (Temizle nesli artirir).
                YoraPinYoneticisi.Temizle();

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
                return SonucModel.BasariliSonuc("Kosu durduruldu.");
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " KosuDurdur sirasinda beklenmeyen hata.", ex);
                return SonucModel.HataSonuc("Kosu durdurulamadi (beklenmeyen hata).");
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

                // 2b) Durabilite sigortasi: mumkunse ayni ozeti DB'ye de yaz.
                if (kosuId.HasValue)
                {
                    try
                    {
                        string ozetJson = JsonConvert.SerializeObject(new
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

                // 4b) FFB 5.1-ek4 — kumanda kodunu burada da temizle.
                //     TEK NOKTA YETMIYOR: adim 1 yalnizca koşu Hazirlaniyor/
                //     Calisiyor/Durduruluyor iken KosuDurdur'a delege eder.
                //     Koşu zaten Durduruldu/Tamamlandi/Hata iken "Geri Al"
                //     basildiginda KosuDurdur HIC cagrilmaz; o yoldan gelen
                //     kod, temizlik yapilmazsa suresi dolana kadar yasardi.
                //     Temizle idempotenttir, iki kez cagrilmasi zararsizdir.
                YoraPinYoneticisi.Temizle();

                // 5) TRUNCATE sonrasi dogrulama: golge tablolar 0, gercek tablolar degismedi.
                var dogrulamaSonraSonuc = DogrulamaRaporu();
                rapor.DogrulamaSonrasi = dogrulamaSonraSonuc.Veri;

                // 6) Kosu tabanini temizle: golge dunya silindi, kiyaslanacak taban kalmadi.
                lock (_tabanKilit) { _kosuTabani = null; }

                // 7) Bolum 5'teki TEK istisna: kapanisin GERCEK denetime tek satiri.
                DenetimHelper.YazBagimsiz(operatorKullaniciId, IslemTipi.Guvenlik,
                    YoraSabitler.TABLO_KOSULARI,
                    "[YORA] Sistem eski haline dondu. KosuID=" + kosuId + ".");

                LogHelper.Bilgi(YoraSabitler.LOG_ONEKI_SIM + " Sistem eski haline dondu. KosuID=" +
                                 kosuId + ", TemizlikBasarili=" + rapor.TemizlikBasarili + ".");

                return SonucModel<YoraGeriAlmaRaporu>.BasariliSonuc(rapor, "Sistem eski haline dondu.");
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " SistemiEskiHalineDondur sirasinda beklenmeyen hata.", ex);

                // Savunma: her ihtimalde RAM'i bosalt ki sistem kilitli kalmasin.
                YoraKosuDurumu.Sifirla();

                return SonucModel<YoraGeriAlmaRaporu>.HataSonuc("Sistem eski haline donemedi: " + ex.Message);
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

                return SonucModel<YoraDogrulamaRaporu>.BasariliSonuc(rapor, "Dogrulama raporu olusturuldu.");
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " DogrulamaRaporu sirasinda hata olustu.", ex);
                return SonucModel<YoraDogrulamaRaporu>.HataSonuc("Dogrulama raporu olusturulamadi: " + ex.Message);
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

                var sonuc = SonucModel.BasariliSonuc("Dogrulama kiyaslamasi olusturuldu.");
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
                return SonucModel.HataSonuc("Dogrulama kiyaslamasi olusturulamadi: " + ex.Message);
            }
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
