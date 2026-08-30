using System;
using System.Collections.Concurrent;
using OBSbbs.Helpers;

namespace OBSbbs.Yaza.Core
{
    /// <summary>
    /// YAZA'nin Kapi 2 (Sandbox) motoru: bir ayarin yeni degerini VERITABANINA
    /// YAZMADAN, yalnizca calisma-zamani override olarak tutar.
    /// <para>
    /// <b>Mimari not:</b> Bu durum SESSION'DA DEGIL, UYGULAMA SEVIYESINDE tutulur.
    /// Sebep: konsol admin olarak acik dururken, ikinci bir tarayici penceresinde
    /// ogrenci olarak test edilebilmesi gerekir. Session tarayici basina oldugu
    /// icin bunu karsilamaz. Bu sinif tum uygulama (AppDomain) icin tek bir aktif
    /// test oturumu tutar.
    /// </para>
    /// <para>
    /// Cekirdege baglanti tek noktadan yapilir: <c>YazaBootstrap.Baslat</c> icinde
    /// <c>OBSbbs.Ortak.Ayarlar.SandboxCozucu = YazaSandboxDurum.Coz;</c>.
    /// <c>Ortak/Ayarlar.cs</c> dosyasina DOKUNULMAZ.
    /// </para>
    /// <para>
    /// <b>Sozlesme:</b> Hicbir public metot exception sizdirmaz. Hata halinde
    /// sandbox yokmus gibi davranilir (null doner) ve cagiran canli degere duser.
    /// </para>
    /// </summary>
    public static class YazaSandboxDurum
    {
        /// <summary>Aktif test oturumundaki override degerleri (Anahtar -&gt; Deger).</summary>
        private static readonly ConcurrentDictionary<string, string> _degerler =
            new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Skaler alanlarin tutarli okunup yazilmasini saglayan kilit.</summary>
        private static readonly object _kilit = new object();

        // Kilit altinda yazilan alanlar. _aktif ayrica volatile: Coz() sicak yolda
        // kilit almadan hizli cikis yapabilsin.
        private static volatile bool _aktif;
        private static Guid _aktifIslemKodu;
        private static DateTime? _baslangicZamani;
        private static DateTime? _bitisZamani;
        private static string _aktifAnahtar;
        private static string _eskiDeger;
        private static string _yeniDeger;

        // Durdur() sonrasi da hayatta kalir: "test verisi temizle" gibi islemlerin,
        // oturum kapandiktan sonra bile kisa bir sure icin hangi anahtan itibaren
        // calisildigini bilmesi gerekir (bkz. YazaSandboxTemizlik).
        private static DateTime? _sonBaslangicZamani;
        private static DateTime? _sonAktiviteZamani;

        // -----------------------------------------------------------------
        // Durum alanlari
        // -----------------------------------------------------------------

        /// <summary>
        /// Su an bir test oturumu acik mi? Okuma sirasinda sure asimi da denetlenir;
        /// suresi dolmus bir oturum icin false doner (ve sessizce kapatilir).
        /// </summary>
        public static bool Aktif
        {
            get
            {
                if (!_aktif)
                {
                    return false;
                }

                SureDenetle();
                return _aktif;
            }
        }

        /// <summary>Aktif test oturumunun bagli oldugu islem kodu; oturum yoksa <see cref="Guid.Empty"/>.</summary>
        public static Guid AktifIslemKodu
        {
            get { lock (_kilit) { return _aktifIslemKodu; } }
        }

        /// <summary>Test oturumunun baslama zamani; oturum yoksa null.</summary>
        public static DateTime? BaslangicZamani
        {
            get { lock (_kilit) { return _baslangicZamani; } }
        }

        /// <summary>Test oturumunun otomatik kapanma zamani; oturum yoksa null.</summary>
        public static DateTime? BitisZamani
        {
            get { lock (_kilit) { return _bitisZamani; } }
        }

        /// <summary>Test edilen ayarin anahtari (ust bant / banner icin); oturum yoksa null.</summary>
        public static string AktifAnahtar
        {
            get { lock (_kilit) { return _aktifAnahtar; } }
        }

        /// <summary>Ayarin canli (veritabanindaki) degeri; oturum yoksa null.</summary>
        public static string EskiDeger
        {
            get { lock (_kilit) { return _eskiDeger; } }
        }

        /// <summary>Test ortaminda gecerli olan yeni deger; oturum yoksa null.</summary>
        public static string YeniDeger
        {
            get { lock (_kilit) { return _yeniDeger; } }
        }

        /// <summary>
        /// En son baslatilan test oturumunun baslangic zamani. <see cref="Durdur"/>
        /// sonrasinda da SIFIRLANMAZ; hic oturum baslamadiysa null.
        /// <see cref="YazaSandboxTemizlik"/> temizlik sinirini buradan alir.
        /// </summary>
        public static DateTime? SonBaslangicZamani
        {
            get { lock (_kilit) { return _sonBaslangicZamani; } }
        }

        /// <summary>
        /// Son sandbox aktivitesinin (baslama ya da durdurma) zamani; hic
        /// calismadiysa null. "Son 1 saat icinde sandbox calisti mi?" sorusu
        /// bu alandan yanitlanir.
        /// </summary>
        public static DateTime? SonAktiviteZamani
        {
            get { lock (_kilit) { return _sonAktiviteZamani; } }
        }

        /// <summary>
        /// Otomatik kapanmaya kalan saniye. Oturum yoksa ya da suresi dolduysa 0.
        /// </summary>
        public static int KalanSaniye
        {
            get
            {
                if (!_aktif)
                {
                    return 0;
                }

                SureDenetle();

                lock (_kilit)
                {
                    return KalanSaniyeKilitli();
                }
            }
        }

        // -----------------------------------------------------------------
        // Yasam dongusu
        // -----------------------------------------------------------------

        /// <summary>
        /// Yeni bir test oturumu baslatir. Onceki override degerleri temizlenir,
        /// yerine tek bir anahtar/deger yazilir ve oturum <paramref name="dakika"/>
        /// dakika sonra kendiliginden sona erecek sekilde isaretlenir.
        /// <para>Veritabanina HICBIR sey yazilmaz.</para>
        /// </summary>
        /// <param name="islemKodu">Ilgili <c>YazaIslemGecmisi.IslemKodu</c>.</param>
        /// <param name="anahtar">Test edilecek katalog anahtari.</param>
        /// <param name="eskiDeger">Ayarin canli degeri (banner icin).</param>
        /// <param name="yeniDeger">Test ortaminda gecerli olacak deger.</param>
        /// <param name="dakika">Otomatik kapanmaya kadar gececek dakika; 0 veya altiysa 1 kabul edilir.</param>
        public static void Baslat(Guid islemKodu, string anahtar, string eskiDeger,
            string yeniDeger, int dakika)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(anahtar))
                {
                    LogHelper.Uyari("[YAZA] Sandbox baslatilamadi: anahtar bos. " +
                                    "IslemKodu=" + islemKodu + ".");
                    return;
                }

                if (dakika <= 0)
                {
                    dakika = 1;
                }

                string temizAnahtar = anahtar.Trim();
                DateTime simdi = DateTime.Now;

                lock (_kilit)
                {
                    _degerler.Clear();
                    _degerler[temizAnahtar] = yeniDeger;

                    _aktifIslemKodu = islemKodu;
                    _aktifAnahtar = temizAnahtar;
                    _eskiDeger = eskiDeger;
                    _yeniDeger = yeniDeger;
                    _baslangicZamani = simdi;
                    _bitisZamani = simdi.AddMinutes(dakika);
                    _sonBaslangicZamani = simdi;
                    _sonAktiviteZamani = simdi;

                    // En son yazilir: bu andan itibaren Coz() override dondurur.
                    _aktif = true;
                }

                LogHelper.Bilgi("[YAZA] Sandbox baslatildi [" + islemKodu + "] " +
                                temizAnahtar + ": '" + (eskiDeger ?? string.Empty) + "' -> '" +
                                (yeniDeger ?? string.Empty) + "'. Sure: " + dakika +
                                " dk. Veritabanina yazilmadi.");
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Sandbox baslatilirken beklenmeyen hata " +
                               "(IslemKodu=" + islemKodu + ").", ex);
            }
        }

        /// <summary>
        /// Aktif test oturumunu sonlandirir: override degerleri temizlenir ve tum
        /// durum alanlari sifirlanir. Bu andan itibaren <see cref="Coz"/> null
        /// dondugu icin sistem canli degerlere geri doner.
        /// </summary>
        public static void Durdur()
        {
            try
            {
                Guid oncekiKod;
                string oncekiAnahtar;

                lock (_kilit)
                {
                    oncekiKod = _aktifIslemKodu;
                    oncekiAnahtar = _aktifAnahtar;

                    // Ilk once kapatilir: yarim durumla okuma yapilmasin.
                    _aktif = false;

                    _degerler.Clear();
                    _aktifIslemKodu = Guid.Empty;
                    _baslangicZamani = null;
                    _bitisZamani = null;
                    _aktifAnahtar = null;
                    _eskiDeger = null;
                    _yeniDeger = null;

                    // _sonBaslangicZamani BILEREK korunur (bkz. alan aciklamasi).
                    _sonAktiviteZamani = DateTime.Now;
                }

                if (oncekiAnahtar != null)
                {
                    LogHelper.Bilgi("[YAZA] Sandbox durduruldu [" + oncekiKod + "] " +
                                    oncekiAnahtar + ". Sistem canli degerlere dondu.");
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Sandbox durdurulurken beklenmeyen hata.", ex);
            }
        }

        // -----------------------------------------------------------------
        // Cekirdek kancasi
        // -----------------------------------------------------------------

        /// <summary>
        /// <c>Ortak.Ayarlar.SandboxCozucu</c>'ya baglanan cozucu.
        /// <list type="bullet">
        /// <item>Oturum aktif degilse null -&gt; cagiran canli degere duser.</item>
        /// <item>Sure dolduysa oturum KENDILIGINDEN kapatilir ve null doner.</item>
        /// <item>Anahtar override listesinde varsa degeri, yoksa null doner.</item>
        /// </list>
        /// Bu metot her ayar okumasinda cagrilir; sicak yol kilitsizdir.
        /// </summary>
        public static string Coz(string anahtar)
        {
            try
            {
                // Sicak yol: oturum yoksa hicbir maliyet cikarma.
                if (!_aktif || string.IsNullOrWhiteSpace(anahtar))
                {
                    return null;
                }

                // KENDILIGINDEN SURESI DOLAN SANDBOX
                if (SureDenetle())
                {
                    return null;
                }

                string deger;
                if (_degerler.TryGetValue(anahtar.Trim(), out deger))
                {
                    return deger;
                }

                return null;
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Sandbox cozucu hata verdi (anahtar=" +
                               (anahtar ?? "(null)") + "); canli degere dusuluyor.", ex);
                return null;
            }
        }

        // -----------------------------------------------------------------
        // Ozet
        // -----------------------------------------------------------------

        /// <summary>
        /// Arayuze (JSON) gonderilecek durum ozeti:
        /// <c>aktif, anahtar, eskiDeger, yeniDeger, kalanSaniye, islemKodu</c>.
        /// Cagrildiginda sure asimi da denetlenir.
        /// </summary>
        public static object DurumOzeti()
        {
            try
            {
                SureDenetle();

                lock (_kilit)
                {
                    if (!_aktif)
                    {
                        return BosOzet();
                    }

                    return new
                    {
                        aktif = true,
                        anahtar = _aktifAnahtar,
                        eskiDeger = _eskiDeger,
                        yeniDeger = _yeniDeger,
                        kalanSaniye = KalanSaniyeKilitli(),
                        islemKodu = _aktifIslemKodu.ToString()
                    };
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Sandbox durum ozeti uretilemedi.", ex);
                return BosOzet();
            }
        }

        // -----------------------------------------------------------------
        // Ozel yardimcilar
        // -----------------------------------------------------------------

        /// <summary>Oturum yokken donen sabit sekilli ozet.</summary>
        private static object BosOzet()
        {
            return new
            {
                aktif = false,
                anahtar = (string)null,
                eskiDeger = (string)null,
                yeniDeger = (string)null,
                kalanSaniye = 0,
                islemKodu = (string)null
            };
        }

        /// <summary>
        /// Suresi dolmus bir oturum varsa kapatir.
        /// </summary>
        /// <returns>Bu cagri sirasinda oturum sure asimindan kapatildiysa true.</returns>
        private static bool SureDenetle()
        {
            bool doldu;

            lock (_kilit)
            {
                doldu = _aktif && _bitisZamani.HasValue &&
                        DateTime.Now >= _bitisZamani.Value;
            }

            if (!doldu)
            {
                return false;
            }

            // Durdur() kendi kilidini alir; burada kilit tutulmuyor.
            LogHelper.Bilgi("[YAZA] Sandbox suresi doldu; test oturumu otomatik kapatiliyor.");
            Durdur();
            return true;
        }

        /// <summary>Kalan saniyeyi hesaplar. Cagiran <see cref="_kilit"/>'i TUTUYOR olmalidir.</summary>
        private static int KalanSaniyeKilitli()
        {
            if (!_bitisZamani.HasValue)
            {
                return 0;
            }

            double kalan = (_bitisZamani.Value - DateTime.Now).TotalSeconds;
            if (kalan <= 0)
            {
                return 0;
            }

            return (int)Math.Floor(kalan);
        }
    }
}
