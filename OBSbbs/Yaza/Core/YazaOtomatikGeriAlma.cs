using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Yaza.Models;

namespace OBSbbs.Yaza.Core
{
    /// <summary>
    /// YAZA'nin otomatik geri alma guvenlik agi: Kapi 3 ile canliya alinmis ama
    /// <see cref="YazaSabitler.OTOMATIK_GERI_ALMA_DK"/> dakika icinde KALICI
    /// onaylanmamis degisiklikleri sure asiminda kendiliginden eski degerine
    /// dondurur.
    /// <para>
    /// <b>Uc tetikleyici:</b>
    /// <list type="number">
    /// <item>Uygulama acilisinda bir kez (<c>YazaBootstrap</c>) - onceki oturumdan
    /// kalmis yetim islemleri toparlar.</item>
    /// <item>30 saniyede bir <see cref="_zamanlayici"/> - konsol kapaliyken bile calisir.</item>
    /// <item>Konsol acikken her <c>Durum()</c> cagrisinda - zamanlayicidan bagimsiz garanti.</item>
    /// </list>
    /// Bu yuzden <see cref="Tara"/> IDEMPOTENT ve THREAD-SAFE olmak zorundadir;
    /// ayni anda yalnizca tek calisma <see cref="Interlocked"/> ile garanti edilir.
    /// </para>
    /// <para>
    /// <b>Sozlesme:</b> Hicbir public metot exception sizdirmaz. Ozellikle
    /// <see cref="Tara"/>: Timer thread'inde yakalanmayan bir exception tum
    /// uygulamayi cokertir; bu yuzden tum govde try/catch icindedir.
    /// </para>
    /// <para>
    /// Asil geri alma <see cref="YazaRollback.GeriAl"/> icinde yapilir; buradaki
    /// is yalnizca "kimin suresi dolmus" sorusunu yanitlamaktir.
    /// </para>
    /// </summary>
    public static class YazaOtomatikGeriAlma
    {
        /// <summary>Zamanlayicinin kurulmasini tek sefere indiren kilit.</summary>
        private static readonly object _kilit = new object();

        /// <summary>30 saniyede bir <see cref="Tara"/> cagiran zamanlayici; bir kez kurulur.</summary>
        private static Timer _zamanlayici;

        /// <summary>
        /// Yeniden giris koruması. 0 = bosta, 1 = bir tarama suruyor.
        /// <see cref="Interlocked.CompareExchange(ref int, int, int)"/> ile yonetilir.
        /// </summary>
        private static int _calisiyor;

        /// <summary>Zamanlayicinin tarama araligi (saniye).</summary>
        private const int TARAMA_ARALIGI_SN = 30;

        /// <summary>En son (basarili ya da bos) tarama zamani; hic taranmadiysa null.</summary>
        public static DateTime? SonTaramaZamani { get; private set; }

        /// <summary>Uygulama acildigindan bu yana otomatik geri alinan islem sayisi.</summary>
        public static int ToplamOtomatikGeriAlma { get; private set; }

        // =================================================================
        // Zamanlayici
        // =================================================================

        /// <summary>
        /// 30 saniyede bir <see cref="Tara"/> cagiran zamanlayiciyi kurar.
        /// Zaten kuruluysa hicbir sey yapmaz. Govde try/catch icindedir.
        /// </summary>
        public static void Baslat()
        {
            try
            {
                lock (_kilit)
                {
                    if (_zamanlayici != null)
                    {
                        return;
                    }

                    _zamanlayici = new Timer(
                        durum => Tara(),
                        null,
                        TimeSpan.FromSeconds(TARAMA_ARALIGI_SN),
                        TimeSpan.FromSeconds(TARAMA_ARALIGI_SN));
                }

                LogHelper.Bilgi("[YAZA] Otomatik geri alma zamanlayicisi kuruldu (" +
                                TARAMA_ARALIGI_SN + " sn araliginda).");
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Otomatik geri alma zamanlayicisi kurulamadi; " +
                               "konsol acikken yine de calismaya devam eder.", ex);
            }
        }

        // =================================================================
        // Tarama
        // =================================================================

        /// <summary>
        /// Suresi dolmus canli islemleri bulur ve her birini otomatik geri alir.
        /// <para>
        /// IDEMPOTENT ve THREAD-SAFE: ayni anda ikinci bir cagri gelirse hemen 0
        /// dondurur ve cikar. Tum govde try/catch icindedir; ASLA exception
        /// firlatmaz (Timer thread'inde yakalanmayan exception uygulamayi cokertir).
        /// </para>
        /// </summary>
        /// <returns>Bu taramada geri alinan islem sayisi (0 dahil).</returns>
        public static int Tara()
        {
            // Ayni anda tek calisma: zaten calisiyorsa sessizce cik.
            if (Interlocked.CompareExchange(ref _calisiyor, 1, 0) != 0)
            {
                return 0;
            }

            int geriAlinan = 0;

            try
            {
                SonTaramaZamani = DateTime.Now;

                List<Guid> kodlar = SuresiDolmusKodlar();

                foreach (Guid kod in kodlar)
                {
                    try
                    {
                        YazaYazmaSonucu sonuc =
                            YazaRollback.GeriAl(kod, YazaRollback.SEBEP_OTOMATIK);

                        if (sonuc != null && sonuc.Basarili)
                        {
                            geriAlinan++;
                        }
                        else
                        {
                            LogHelper.Uyari("[YAZA] Otomatik geri alma: islem geri alinamadi " +
                                            "(islemKodu=" + kod + "): " +
                                            (sonuc != null ? sonuc.HataMesaji : "sonuc null") + ".");
                        }
                    }
                    catch (Exception ex)
                    {
                        LogHelper.Hata("[YAZA] Otomatik geri alma: islem geri alinirken hata " +
                                       "(islemKodu=" + kod + ").", ex);
                    }
                }

                if (geriAlinan > 0)
                {
                    ToplamOtomatikGeriAlma += geriAlinan;

                    LogHelper.Bilgi("[YAZA] Otomatik geri alma taramasi: " + geriAlinan +
                                    " islem sure asimindan geri alindi. " +
                                    "Uygulama acilisindan bu yana toplam: " +
                                    ToplamOtomatikGeriAlma + ".");
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Otomatik geri alma taramasi sirasinda beklenmeyen hata.", ex);
            }
            finally
            {
                Interlocked.Exchange(ref _calisiyor, 0);
            }

            return geriAlinan;
        }

        // =================================================================
        // Ozet (arayuz icin)
        // =================================================================

        /// <summary>
        /// Su an geri alma penceresi acik olan (canli, kalici onaylanmamis)
        /// islemlerin ozeti. Her biri icin islem kodu, kalan saniye, anahtar,
        /// eski ve yeni deger doner. Govde try/catch icindedir.
        /// </summary>
        public static object DurumOzeti()
        {
            try
            {
                const string sql =
                    "SELECT IslemKodu, Anahtar, EskiDeger, YeniDeger, OtomatikGeriAlmaSonu " +
                    "FROM dbo.YazaIslemGecmisi " +
                    "WHERE Durum = @p0 AND OtomatikGeriAlmaSonu IS NOT NULL " +
                    "ORDER BY OtomatikGeriAlmaSonu ASC";

                List<OtoSatir> satirlar;
                using (DersSecimDBEntities db = new DersSecimDBEntities())
                {
                    satirlar = db.Database.SqlQuery<OtoSatir>(sql, YazaSabitler.DURUM_CANLI).ToList();
                }

                DateTime simdi = DateTime.Now;

                List<object> islemler = satirlar.Select(s => (object)new
                {
                    islemKodu = s.IslemKodu.ToString(),
                    anahtar = s.Anahtar,
                    eskiDeger = s.EskiDeger,
                    yeniDeger = s.YeniDeger,
                    kalanSaniye = KalanSaniye(s.OtomatikGeriAlmaSonu, simdi)
                }).ToList();

                return new
                {
                    aktifSayisi = islemler.Count,
                    sonTarama = SonTaramaZamani.HasValue
                        ? SonTaramaZamani.Value.ToString("yyyy-MM-dd HH:mm:ss")
                        : null,
                    toplamOtomatikGeriAlma = ToplamOtomatikGeriAlma,
                    islemler = islemler
                };
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Otomatik geri alma durum ozeti uretilemedi.", ex);

                return new
                {
                    aktifSayisi = 0,
                    sonTarama = (string)null,
                    toplamOtomatikGeriAlma = ToplamOtomatikGeriAlma,
                    islemler = new List<object>()
                };
            }
        }

        // =================================================================
        // Ozel yardimcilar
        // =================================================================

        /// <summary>
        /// Suresi dolmus canli islemlerin kodlarini ham SQL ile okur.
        /// Hata halinde BOS liste doner (asla null, asla exception).
        /// </summary>
        private static List<Guid> SuresiDolmusKodlar()
        {
            try
            {
                const string sql =
                    "SELECT IslemKodu FROM dbo.YazaIslemGecmisi " +
                    "WHERE Durum = @p0 " +
                    "  AND OtomatikGeriAlmaSonu IS NOT NULL " +
                    "  AND OtomatikGeriAlmaSonu < GETDATE()";

                using (DersSecimDBEntities db = new DersSecimDBEntities())
                {
                    return db.Database.SqlQuery<Guid>(sql, YazaSabitler.DURUM_CANLI).ToList();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Otomatik geri alma: suresi dolmus islemler okunamadi.", ex);
                return new List<Guid>();
            }
        }

        /// <summary>Bitis anina kalan saniye; gecmisse ya da null ise 0.</summary>
        private static int KalanSaniye(DateTime? bitis, DateTime simdi)
        {
            if (!bitis.HasValue)
            {
                return 0;
            }

            double kalan = (bitis.Value - simdi).TotalSeconds;
            return kalan <= 0 ? 0 : (int)Math.Floor(kalan);
        }

        /// <summary><c>YazaIslemGecmisi</c> okuma satiri (ham SQL doldurur).</summary>
        private class OtoSatir
        {
            public Guid IslemKodu { get; set; }
            public string Anahtar { get; set; }
            public string EskiDeger { get; set; }
            public string YeniDeger { get; set; }
            public DateTime? OtomatikGeriAlmaSonu { get; set; }
        }
    }
}
