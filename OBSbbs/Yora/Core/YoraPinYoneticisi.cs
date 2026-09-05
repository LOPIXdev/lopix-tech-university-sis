using System;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace OBSbbs.Yora.Core
{
    /// <summary>
    /// <b>AKTIF KUMANDA PIN'ININ TEK GERCEGI (RAM).</b> FFB 5.1'de KATMAN 1
    /// statik bir Web.config token'iydi (<c>Yora.Kumanda.Token</c>); FFB 5.1-ek4
    /// ile o token KALDIRILDI ve yerine operatorun HER KOSUDA kendi ekranindan
    /// urettigi <b>4 haneli, kisa omurlu, tek koşuya bagli</b> bir PIN gecti.
    ///
    /// <para>
    /// <b>Neden degisti.</b> Statik token QR'in icinde tasiniyordu: QR'i bir kez
    /// goren (fotograflayan, ekran goruntusu alan, adres cubugunu okuyan) herkes
    /// SUREKLI gecerli bir sirra sahip oluyordu; sir hicbir zaman donmuyordu.
    /// PIN mimarisinde QR <b>sir TASIMAZ</b> (yalnizca /Yora/Kumanda adresine
    /// goturur), sir ekrandan okunup elle girilir, tek koşu boyunca ve en fazla
    /// <see cref="YoraAyar.PinGecerlilikDakika"/> dakika yasar.
    /// </para>
    ///
    /// <para>
    /// <b>Iki ayri sir vardir, karistirilmamalidir:</b>
    /// <list type="number">
    /// <item><b>PIN</b> — insanin gordugu/girdigi 4 hane. Yalnizca <b>bir kez</b>,
    /// giris aninda (<see cref="Dogrula"/>) kullanilir.</item>
    /// <item><b>BELIRTEC</b> — PIN dogrulaninca uretilen, HMAC-SHA256 ile
    /// imzalanmis kisa omurlu oturum isareti (<see cref="BelirtecUret"/>).
    /// Sonraki her istekte (Vites/Durum) bunun imzasi dogrulanir
    /// (<see cref="BelirtecGecerliMi"/>). Boylece her vites hareketinde
    /// yeniden PIN sorulmaz, ama PIN de her istekte ag uzerinde dolasmaz.</item>
    /// </list>
    /// </para>
    ///
    /// <para>
    /// <b>Belirtec neden Session/cookie DEGIL.</b> Kumanda controller'i
    /// <c>[AllowAnonymous]</c>'tur ve juri uyesinin oturumu YOKTUR; ASP.NET
    /// Session bu yol icin hem gereksiz bir bagimliliktir hem de anonim, yuksek
    /// frekansli trafikte sunucuda durum sisirir. Cerez de kullanilmaz: belirtec
    /// istemcide yalnizca bir <b>JS degiskeninde</b> durur (CLAUDE_YORA.md tarayici
    /// depolama yasagi), sayfa yenilenince kaybolur ve PIN yeniden istenir —
    /// kisa bir demo oturumu icin kabul edilebilir, hatta arzu edilen davranistir.
    /// </para>
    ///
    /// <para>
    /// <b>Imza anahtari uygulama omrune baglidir.</b> Surec basladiginda
    /// kriptografik olarak rastgele uretilir ve YALNIZCA RAM'de durur; diske,
    /// Web.config'e veya loga ASLA yazilmaz. Uygulama geri doner (app pool
    /// recycle) → anahtar degisir → tum belirtecler gecersizlesir; zaten koşu da
    /// dusmustur, dolayisiyla dogru davranis budur.
    /// </para>
    ///
    /// <para>
    /// <b>Gecersiz kilma yollari (hepsi ANINDA etkilidir):</b> yeni PIN uretmek
    /// (<see cref="YeniPinUret"/> nesli artirir, eski PIN <i>ve</i> eski belirtecler
    /// oler), <see cref="Temizle"/> (koşu durunca/geri alininca cagirilir),
    /// sure asimi, koşu kimliginin degismesi ve
    /// <see cref="MaksBasarisizDeneme"/> hatali giris.
    /// </para>
    ///
    /// <para>
    /// Static ve thread-safe. Hicbir public metot exception sizdirmaz
    /// (CLAUDE_YORA.md Bolum 10); en kotu durumda "gecersiz" doner (fail-closed).
    /// PIN degeri ve imza anahtari HICBIR log satirina yazilmaz.
    /// </para>
    /// </summary>
    public static class YoraPinYoneticisi
    {
        private const string LOG_ONEKI = YoraSabitler.LOG_ONEKI + "[KUMANDA]";

        /// <summary>PIN uzunlugu. 4 hane = 10.000 olasilik; kaba kuvvete karsi savunma sure siniri + deneme sayacidir.</summary>
        private const int PinHaneSayisi = 4;

        /// <summary>Ust sinir (dahil degil): 4 hane icin 10000. Reddetme orneklemede uint aritmetigi kullanildigi icin tipi uint'tir.</summary>
        private const uint PinUstSinir = 10000;

        /// <summary>
        /// Ayni PIN icin kabul edilen EN FAZLA hatali giris. Asilinca PIN
        /// gecersizlesir; operator ekrandan yeni kod alarak (tek tik) kurtarir.
        /// <para>
        /// Gerekce: kapinin hiz siniri (Katman 4) IP basinadir ve saniyede birkac
        /// istege izin verir; tek basina 10.000 olasiligi taramayi engellemez.
        /// Bu sayac, PIN'in kendisine bagli ikinci ve asil kaba kuvvet frenidir.
        /// 10 deneme, elle yanlis yazan bir juri uyesi icin fazlasiyla genis,
        /// tarama icin ise kullanissizdir.
        /// </para>
        /// </summary>
        private const int MaksBasarisizDeneme = 10;

        /// <summary>Belirtecin damgasi icin kabul edilen ileri saat sapmasi (saniye).</summary>
        private const int SaatSapmaToleransSn = 60;

        /// <summary>Belirtec bicim surumu; ileride bicim degisirse eski belirtecler sessizce reddedilir.</summary>
        private const string BelirtecSurumu = "1";

        private static readonly object _kilit = new object();

        /// <summary>Uygulama omru boyunca sabit, surec basinda uretilen rastgele HMAC anahtari (yalnizca RAM).</summary>
        private static readonly byte[] _imzaAnahtari = ImzaAnahtariUret();

        private static string _aktifPin;
        private static Guid? _aktifKosuId;
        private static DateTime? _uretilmeUtc;

        /// <summary>Her yeni PIN ile artan sayac. Eski belirtecleri gecersiz kilan sey budur.</summary>
        private static long _nesil;

        private static int _basarisizDeneme;

        // =====================================================================
        // Salt-okunur durum
        // =====================================================================

        /// <summary>
        /// Su an gecerli olan 4 haneli PIN; kod yoksa <c>null</c> ("kapi tamamen
        /// kapali" demektir). <b>Bu deger ekrana yalnizca operator kendi
        /// oturumunda gorur; loglanmaz.</b>
        /// </summary>
        public static string AktifPin
        {
            get { lock (_kilit) { return _aktifPin; } }
        }

        /// <summary>PIN'in bagli oldugu koşu kimligi. Koşu degisirse eski PIN/belirtec calismaz.</summary>
        public static Guid? AktifKosuId
        {
            get { lock (_kilit) { return _aktifKosuId; } }
        }

        /// <summary>PIN'in uretildigi an (UTC). Sure asimi bu andan itibaren islenir.</summary>
        public static DateTime? UretilmeUtc
        {
            get { lock (_kilit) { return _uretilmeUtc; } }
        }

        /// <summary>Su an kullanilabilir (uretilmis ve suresi dolmamis) bir PIN var mi.</summary>
        public static bool PinVarMi
        {
            get
            {
                try
                {
                    lock (_kilit)
                    {
                        return _aktifPin != null && !SuresiDoldu(DateTime.UtcNow);
                    }
                }
                catch (Exception ex)
                {
                    TraceHata("PinVarMi", ex);
                    return false;
                }
            }
        }

        // =====================================================================
        // PIN yasam dongusu
        // =====================================================================

        /// <summary>
        /// Verilen koşu icin YENI bir 4 haneli PIN uretir ve dondurur.
        /// <para>
        /// Rastgelelik <see cref="RandomNumberGenerator"/> ile saglanir;
        /// <see cref="Random"/> KULLANILMAZ — tohumu zamana bagli oldugu icin
        /// uretim ani tahmin edilebilen bir saldirgan PIN'i de daraltabilir.
        /// Modulo yanliligi olmasin diye <b>reddetme ornekleme</b> (rejection
        /// sampling) uygulanir: 4.294.960.000'den buyuk cekimler atilir.
        /// </para>
        /// <para>
        /// Cagri, onceki PIN'i ve o PIN'e bagli TUM belirtecleri ANINDA
        /// gecersiz kilar (nesil artar). Hata halinde <c>null</c> doner,
        /// exception sizdirmaz; bu durumda ESKI PIN DE SILINIR (fail-closed).
        /// </para>
        /// </summary>
        public static string YeniPinUret(Guid kosuId)
        {
            try
            {
                string pin = RastgelePinUret();

                lock (_kilit)
                {
                    _aktifPin = pin;
                    _aktifKosuId = kosuId;
                    _uretilmeUtc = DateTime.UtcNow;
                    _basarisizDeneme = 0;
                    _nesil++;
                }

                // PIN DEGERI LOGLANMAZ; yalnizca uretildigi bilgisi yazilir.
                Trace.TraceInformation(LOG_ONEKI + " Yeni kumanda PIN'i uretildi. KosuID=" + kosuId +
                                       ", gecerlilik=" + YoraAyar.PinGecerlilikDakika + " dk.");

                return pin;
            }
            catch (Exception ex)
            {
                TraceHata("YeniPinUret", ex);

                // Yarim kalmis bir durum birakma: kapiyi kapat.
                Temizle();
                return null;
            }
        }

        /// <summary>
        /// Kullanicinin girdigi PIN dogru mu.
        /// <para>
        /// Karsilastirma <see cref="SabitZamanliEsit">SABIT ZAMANLIDIR</see> —
        /// <c>string ==</c> ilk farkli karakterde erken cikar ve olculen sure
        /// PIN'in ne kadarinin dogru tahmin edildigini sizdirir
        /// (<c>YoraKumandaKapisiAttribute</c>'taki desenin AYNISI).
        /// </para>
        /// <para>
        /// Aktif PIN yoksa, suresi dolduysa veya deneme hakki bittiyse
        /// <b>HER ZAMAN false</b> doner. Basarili giris deneme sayacini sifirlar.
        /// </para>
        /// </summary>
        public static bool Dogrula(string girilenPin)
        {
            try
            {
                lock (_kilit)
                {
                    if (_aktifPin == null)
                    {
                        return false;
                    }

                    if (SuresiDoldu(DateTime.UtcNow))
                    {
                        // Suresi dolmus PIN'i burada da temizle: bir daha bakmayalim.
                        SifirlaKilitli();
                        return false;
                    }

                    if (_basarisizDeneme >= MaksBasarisizDeneme)
                    {
                        return false;
                    }

                    if (string.IsNullOrEmpty(girilenPin) || !SabitZamanliEsit(girilenPin, _aktifPin))
                    {
                        _basarisizDeneme++;

                        if (_basarisizDeneme >= MaksBasarisizDeneme)
                        {
                            Trace.TraceWarning(LOG_ONEKI + " PIN deneme hakki doldu (" + MaksBasarisizDeneme +
                                               "), kod gecersiz kilindi. Operator yeni kod uretmeli.");
                            SifirlaKilitli();
                        }

                        return false;
                    }

                    _basarisizDeneme = 0;
                    return true;
                }
            }
            catch (Exception ex)
            {
                TraceHata("Dogrula", ex);
                return false;
            }
        }

        /// <summary>
        /// Aktif PIN'i (ve dolayisiyla ona bagli tum belirtecleri) gecersiz kilar.
        /// Koşu durunca ve sistem eski haline dondurulunce cagirilir
        /// (<c>YoraKosuServisi</c>). Idempotenttir, exception sizdirmaz.
        /// </summary>
        public static void Temizle()
        {
            try
            {
                lock (_kilit)
                {
                    bool vardi = _aktifPin != null;
                    SifirlaKilitli();

                    if (vardi)
                    {
                        Trace.TraceInformation(LOG_ONEKI + " Kumanda PIN'i gecersiz kilindi (kosu kapandi).");
                    }
                }
            }
            catch (Exception ex)
            {
                TraceHata("Temizle", ex);
            }
        }

        // =====================================================================
        // Belirtec (kisa omurlu, HMAC imzali oturum isareti)
        // =====================================================================

        /// <summary>
        /// AKTIF PIN'e bagli yeni bir belirtec uretir. <b>Yalnizca
        /// <see cref="Dogrula"/> basarili dondugu hemen sonrasinda cagirilmalidir.</b>
        /// Aktif PIN yoksa/suresi dolduysa <c>null</c> doner.
        /// <para>
        /// Bicim: <c>surum.nesil.kosuId.uretimUnixMs.imza</c> — imza,
        /// bu dort alanin VE PIN'in HMAC-SHA256'sidir. PIN imzaya girdigi icin
        /// yeni PIN uretildiginde eski belirtec dogrulanamaz; nesil de ayrica
        /// karsilastirildigi icin ayni PIN tesadufen tekrar uretilse bile eski
        /// belirtec dirilmez.
        /// </para>
        /// </summary>
        public static string BelirtecUret()
        {
            try
            {
                string govde;
                string pin;

                lock (_kilit)
                {
                    if (_aktifPin == null || SuresiDoldu(DateTime.UtcNow) || !_aktifKosuId.HasValue)
                    {
                        return null;
                    }

                    pin = _aktifPin;

                    govde = BelirtecSurumu + "." +
                            _nesil.ToString(CultureInfo.InvariantCulture) + "." +
                            _aktifKosuId.Value.ToString("N") + "." +
                            UnixMs(DateTime.UtcNow).ToString(CultureInfo.InvariantCulture);
                }

                return govde + "." + Base64Url(Imzala(govde, pin));
            }
            catch (Exception ex)
            {
                TraceHata("BelirtecUret", ex);
                return null;
            }
        }

        /// <summary>
        /// Kapinin (KATMAN 1) her istekte sordugu soru: bu belirtec gecerli mi?
        /// <para>
        /// Sirasiyla dogrulanir: bicim → nesil (yeni PIN uretildiyse eski
        /// belirtec olur) → koşu kimligi → belirtecin yasi → PIN'in yasi →
        /// HMAC imzasi (sabit zamanli). Herhangi biri tutmazsa <c>false</c>.
        /// Beklenmeyen bir hatada da <c>false</c> doner (fail-closed).
        /// </para>
        /// </summary>
        public static bool BelirtecGecerliMi(string belirtec)
        {
            try
            {
                if (string.IsNullOrEmpty(belirtec))
                {
                    return false;
                }

                string[] parcalar = belirtec.Split('.');

                if (parcalar.Length != 5 || parcalar[0] != BelirtecSurumu)
                {
                    return false;
                }

                long nesil;
                if (!long.TryParse(parcalar[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out nesil))
                {
                    return false;
                }

                Guid kosuId;
                if (!Guid.TryParseExact(parcalar[2], "N", out kosuId))
                {
                    return false;
                }

                long uretimMs;
                if (!long.TryParse(parcalar[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out uretimMs))
                {
                    return false;
                }

                DateTime simdi = DateTime.UtcNow;
                DateTime uretim = UnixMsTarihe(uretimMs);

                // Gelecege damgalanmis belirtec (saat oynamasi/uydurma) kabul edilmez.
                if (uretim > simdi.AddSeconds(SaatSapmaToleransSn))
                {
                    return false;
                }

                if ((simdi - uretim).TotalMinutes > YoraAyar.PinGecerlilikDakika)
                {
                    return false;
                }

                string pin;

                lock (_kilit)
                {
                    if (_aktifPin == null || !_aktifKosuId.HasValue)
                    {
                        return false;
                    }

                    if (nesil != _nesil || kosuId != _aktifKosuId.Value)
                    {
                        return false;
                    }

                    if (SuresiDoldu(simdi))
                    {
                        return false;
                    }

                    pin = _aktifPin;
                }

                string govde = parcalar[0] + "." + parcalar[1] + "." + parcalar[2] + "." + parcalar[3];
                string beklenenImza = Base64Url(Imzala(govde, pin));

                return SabitZamanliEsit(parcalar[4], beklenenImza);
            }
            catch (Exception ex)
            {
                TraceHata("BelirtecGecerliMi", ex);
                return false;
            }
        }

        // =====================================================================
        // Ic yardimcilar
        // =====================================================================

        /// <summary>Kilit ALTINDA cagirilir: aktif PIN'in suresi doldu mu.</summary>
        private static bool SuresiDoldu(DateTime simdiUtc)
        {
            if (!_uretilmeUtc.HasValue)
            {
                return true;
            }

            return (simdiUtc - _uretilmeUtc.Value).TotalMinutes > YoraAyar.PinGecerlilikDakika;
        }

        /// <summary>Kilit ALTINDA cagirilir: durumu "kod yok" haline getirir.</summary>
        private static void SifirlaKilitli()
        {
            _aktifPin = null;
            _aktifKosuId = null;
            _uretilmeUtc = null;
            _basarisizDeneme = 0;

            // Nesil GERI ALINMAZ, ARTIRILIR: dolasimdaki belirtecler bir daha
            // hicbir zaman eslesmesin.
            _nesil++;
        }

        /// <summary>Kriptografik rastgelelikle, modulo yanliligi olmadan 4 haneli kod uretir.</summary>
        private static string RastgelePinUret()
        {
            using (var rng = new RNGCryptoServiceProvider())
            {
                var tampon = new byte[4];

                // uint araligini PinUstSinir'in tam katina kirp: kalan bolgeye
                // dusen cekimler ATILIR (reddetme ornekleme), boylece her kod
                // esit olasilikli olur.
                const uint tamKat = (uint.MaxValue / PinUstSinir) * PinUstSinir;

                while (true)
                {
                    rng.GetBytes(tampon);
                    uint deger = BitConverter.ToUInt32(tampon, 0);

                    if (deger >= tamKat)
                    {
                        continue;
                    }

                    return (deger % PinUstSinir).ToString(CultureInfo.InvariantCulture)
                                                .PadLeft(PinHaneSayisi, '0');
                }
            }
        }

        /// <summary>Surec basinda bir kez: 32 baytlik rastgele HMAC anahtari. Diske/loga ASLA yazilmaz.</summary>
        private static byte[] ImzaAnahtariUret()
        {
            try
            {
                var anahtar = new byte[32];

                using (var rng = new RNGCryptoServiceProvider())
                {
                    rng.GetBytes(anahtar);
                }

                return anahtar;
            }
            catch (Exception ex)
            {
                TraceHata("ImzaAnahtariUret", ex);

                // Buraya dusmek pratikte imkansizdir; yine de imzasiz kalmamak
                // icin Guid tabanli bir yedek uretilir (kalicilik yok, RAM'de).
                return Encoding.UTF8.GetBytes(Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"));
            }
        }

        private static byte[] Imzala(string govde, string pin)
        {
            using (var hmac = new HMACSHA256(_imzaAnahtari))
            {
                return hmac.ComputeHash(Encoding.UTF8.GetBytes(govde + "." + pin));
            }
        }

        private static string Base64Url(byte[] veri)
        {
            return Convert.ToBase64String(veri)
                          .Replace('+', '-')
                          .Replace('/', '_')
                          .TrimEnd('=');
        }

        private static long UnixMs(DateTime utc)
        {
            return (long)(utc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
        }

        private static DateTime UnixMsTarihe(long ms)
        {
            return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(ms);
        }

        /// <summary>
        /// SABIT ZAMANLI dize karsilastirmasi: ilk farkli karakterde ERKEN
        /// CIKMAZ, farklari tek bir maskede biriktirir ve daima iki dizeden
        /// UZUN olani boyunca doner (uzunluk farki da maskeye katilir).
        /// <c>YoraKumandaKapisiAttribute.SabitZamanliEsit</c> ile AYNI desen.
        /// </summary>
        private static bool SabitZamanliEsit(string gelen, string beklenen)
        {
            if (gelen == null || beklenen == null)
            {
                return false;
            }

            int fark = gelen.Length ^ beklenen.Length;

            int uzunluk = gelen.Length > beklenen.Length ? gelen.Length : beklenen.Length;

            for (int i = 0; i < uzunluk; i++)
            {
                char a = i < gelen.Length ? gelen[i] : '\0';
                char b = i < beklenen.Length ? beklenen[i] : '\0';

                fark |= a ^ b;
            }

            return fark == 0;
        }

        private static void TraceHata(string metot, Exception ex)
        {
            try
            {
                // PIN ve anahtar ASLA yazilmaz; yalnizca metot adi ve mesaj.
                Trace.TraceError(LOG_ONEKI + " YoraPinYoneticisi." + metot + " hatasi: " + ex.Message);
            }
            catch
            {
                // Loglama bile patlarsa sessizce yut; sunum devam etmeli.
            }
        }
    }
}
