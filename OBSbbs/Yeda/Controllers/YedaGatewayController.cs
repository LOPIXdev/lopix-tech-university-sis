using OBSbbs.Helpers;
using OBSbbs.Ortak;
using OBSbbs.Yeda.Core;
using OBSbbs.Yeda.Filters;
using System;
using System.Diagnostics;
using System.Text;
using System.Web.Mvc;

namespace OBSbbs.Yeda.Controllers
{
    /// <summary>
    /// YEDA okuyucu panelinin giris kapisi (demo sifre gecidi).
    /// <para>
    /// Ana projedeki BaseController'dan DEGIL, dogrudan <see cref="Controller"/>'dan
    /// turer. GEREKCE: BaseController'a baglanmak sidecar izolasyonunu kirar.
    /// </para>
    /// <para>
    /// Sinif [TelemetriDisi] ile isaretlidir: kapi trafigi telemetri tamponunu
    /// kirletmez.
    /// </para>
    /// <para>
    /// DIKKAT: Buradaki sifre kontrolu bir DEMO kapisidir; gercek bir yetki
    /// siniri DEGILDIR.
    /// </para>
    /// </summary>
    [TelemetriDisi]
    public class YedaGatewayController : Controller
    {
        /// <summary>
        /// Kapi formunu gosterir. Kapi zaten aciksa panele yonlendirir.
        /// </summary>
        [HttpGet]
        public ActionResult Kapi(string donus)
        {
            if (!YedaAyar.Aktif)
            {
                return HttpNotFound();
            }

            if (KapiAcikMi())
            {
                return RedirectToAction("Index");
            }

            ViewBag.Donus = donus;
            return View("~/Yeda/Views/Gateway/Kapi.cshtml");
        }

        /// <summary>
        /// Kapi formunun gonderimi. Basarili girişte Session'a kapi isareti yazilir.
        /// Girilen sifre hicbir kosulda View'a geri yazilmaz.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Kapi(string sifre, string donus)
        {
            if (!YedaAyar.Aktif)
            {
                return HttpNotFound();
            }

            ViewBag.Donus = donus;

            int deneme = DenemeSayisiniAl();

            // Deneme siniri asildi. Sayac Session'da tutuldugu icin tarayici
            // kapaninca sifirlanir; demo icin yeterli.
            if (deneme >= YedaAyar.KapiMaxDeneme)
            {
                ViewBag.Hata = Ui.Text("Yeda.TooManyAttempts");
                return View("~/Yeda/Views/Gateway/Kapi.cshtml");
            }

            // CLEAN-03: sifre yapilandirilmamissa SabitZamanliEsit("", "") true donerdi;
            // KapiYapilandirildi kontrolu kapinin bu durumda fail-closed kalmasini saglar.
            if (YedaAyar.KapiYapilandirildi && SabitZamanliEsit(sifre, YedaAyar.KapiSifresi))
            {
                DenemeSayisiniYaz(0);
                KapiyiAc();

                // GEREKCE: IsLocalUrl kontrolu acik yonlendirme (open redirect)
                // acigini kapatir; disaridan gelen donus adresine guvenilmez.
                if (!string.IsNullOrEmpty(donus) && Url.IsLocalUrl(donus))
                {
                    return Redirect(donus);
                }

                return RedirectToAction("Index");
            }

            deneme = deneme + 1;
            DenemeSayisiniYaz(deneme);

            int kalan = YedaAyar.KapiMaxDeneme - deneme;
            if (kalan < 0)
            {
                kalan = 0;
            }

            ViewBag.Hata = Ui.Format("Yeda.InvalidPassword", kalan);
            return View("~/Yeda/Views/Gateway/Kapi.cshtml");
        }

        /// <summary>
        /// Kapi gecildikten sonraki ekran.
        /// <para>
        /// Rol SECIMI sunulmaz: YEDA kimlik dogrulamayi simule etmez. Ekran,
        /// kullanicinin ana OBS'deki GERCEK rolunu (varsa) tek bir "Devam et"
        /// karti olarak gosterir. Giris yapilmamissa kart hic gosterilmez,
        /// yerine giris uyarisi cikar.
        /// </para>
        /// </summary>
        [YedaKapi]
        [HttpGet]
        public ActionResult Index()
        {
            ViewBag.AktifSeans = YedaSeans.MevcutId();
            ViewBag.AktifRol = YedaSeans.MevcutRol();
            DoldurGercekRol();
            return View("~/Yeda/Views/Gateway/Index.cshtml");
        }

        /// <summary>
        /// ViewBag'e kullanicinin ana OBS'deki gercek rolunu tasir. Cekirdek
        /// yalnizca SessionHelper uzerinden SALT-OKUNUR sorgulanir; hicbir
        /// cekirdek Session anahtari yazilmaz.
        /// <list type="bullet">
        /// <item>GercekRolVar : bool — kart gosterilsin mi?</item>
        /// <item>GercekRol    : RolSec'e gonderilecek beyaz-liste degeri
        ///       ("Ogrenci" | "OgretimGorevlisi" | "Admin")</item>
        /// <item>GercekRolAdi : ekranda gosterilecek okunur ad</item>
        /// </list>
        /// Giris yoksa ya da rol taninmiyorsa GercekRolVar=false kalir.
        /// </summary>
        private void DoldurGercekRol()
        {
            ViewBag.GercekRolVar = false;

            if (!SessionHelper.OturumAcikMi)
            {
                return;
            }

            string rolAnahtari;
            string rolAdi;

            switch (SessionHelper.Rol)
            {
                case RolTipi.Ogrenci:
                    rolAnahtari = "Ogrenci";
                    rolAdi = Ui.Text("YedaScript.RoleStudent");
                    break;
                case RolTipi.OgretimGorevlisi:
                    rolAnahtari = "OgretimGorevlisi";
                    rolAdi = Ui.Text("YedaScript.RoleInstructor");
                    break;
                case RolTipi.Admin:
                    rolAnahtari = "Admin";
                    rolAdi = Ui.Text("YedaScript.RoleAdmin");
                    break;
                default:
                    // Oturum var ama rol taninmiyor: kart gosterme.
                    return;
            }

            ViewBag.GercekRolVar = true;
            ViewBag.GercekRol = rolAnahtari;
            ViewBag.GercekRolAdi = rolAdi;
        }

        /// <summary>
        /// Secilen rolu YEDA seansina etiketler: eski seansin telemetrisini siler,
        /// yeni YEDA seansi baslatir ve rolun panel adresine yonlendirir.
        /// <para>
        /// ON KOSUL: kullanici ana OBS'nin gercek giris akisiyla ZATEN o rolde
        /// oturum acmis olmalidir. YEDA kimlik dogrulamayi simule ETMEZ; auth
        /// cerezine dokunmaz, yalnizca hangi panelin gosterilecegini yonlendirir
        /// ve telemetri/sohbet kayitlarinda kullanilacak "simule rol" etiketini
        /// not eder.
        /// </para>
        /// <para>
        /// Kullanici HENUZ giris yapmamissa, YEDA bunu duzeltmeye calismaz:
        /// kullanici Gateway/Index'e geri yonlendirilir. Beklenen sunum akisi
        /// her zaman "once ana OBS'ye giris yap, sonra YEDA kapisindan gec"
        /// seklindedir - bu YEDA'nin sidecar/salt-okuyucu prensibinin dogal
        /// bir sonucudur.
        /// </para>
        /// </summary>
        [YedaKapi]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RolSec(string rol)
        {
            int rolId;
            string hedefController;

            // Beyaz liste disindaki hicbir deger islenmez.
            if (!RolBilgisiAl(rol, out rolId, out hedefController))
            {
                return RedirectToAction("Index");
            }

            if (!SessionHelper.OturumAcikMi)
            {
                // YEDA kimlik dogrulamayi simule etmez. Giris yapilmamissa
                // kullaniciyi bu ekranda tutuyoruz; view giris uyarisini
                // ViewBag.GirisGerekli / GercekRolVar=false ile gosterir.
                ViewBag.GirisGerekli = true;
                ViewBag.AktifSeans = YedaSeans.MevcutId();
                ViewBag.AktifRol = YedaSeans.MevcutRol();
                DoldurGercekRol();
                return View("~/Yeda/Views/Gateway/Index.cshtml");
            }

            return RolUygula(rol, rolId, hedefController);
        }

        /// <summary>
        /// RolSec'in govdesi: eski seansi temizler, yeni YEDA seansi baslatir,
        /// uygunsa ana OBS'nin rol anahtarlarini yazar ve hedef panele
        /// yonlendirir.
        /// </summary>
        private ActionResult RolUygula(string rol, int rolId, string hedefController)
        {
            try
            {
                // GEREKCE: rol degisince onceki rolun trafigi ekranda kalmamali.
                string eskiSeansId = YedaSeans.MevcutId();
                if (!string.IsNullOrEmpty(eskiSeansId))
                {
                    TelemetryBuffer.Temizle(eskiSeansId);
                }

                // Simule rol YEDA'nin kendi seansina yazilir; telemetri ve sohbet
                // kayitlari bu etiketle isaretlenir.
                YedaSeans.YeniBaslat(rol);

                // Ana OBS'nin rol anahtarlari, ancak kullanicinin ZATEN sahip
                // oldugu rolle ayni oldugunda yazilir.
                // GEREKCE: YEDA kimlik dogrulamayi simule etmez. Kullanicinin
                // gercek rolunden farkli bir rol kimligini Session'a yazmak,
                // SessionHelper.AdminMi gibi yetki kontrollerini dogrudan
                // kandirirdi (yetki yukseltme). Ayni rolde ise yazma zaten
                // etkisizdir; farkliysa cekirdek anahtarlarina dokunulmaz ve
                // hedef panelin kendi yetki filtresi devreye girer.
                if (Session != null && SessionHelper.RolID == rolId)
                {
                    Session[Sabitler.SESSION_ROL_ID] = rolId;
                    Session[Sabitler.SESSION_ROL] = (byte)rolId;
                }
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[YEDA] YedaGatewayController.RolUygula hatasi: " + ex.Message);
                return RedirectToAction("Index");
            }

            // Yonlendirmeden once hedefin gercekten uretilebildigini ve yerel
            // oldugunu dogrula; uretilemezse rol ekraninda kal.
            string hedefUrl = Url.Action("Index", hedefController);
            if (string.IsNullOrEmpty(hedefUrl) || !Url.IsLocalUrl(hedefUrl))
            {
                return RedirectToAction("Index");
            }

            return Redirect(hedefUrl);
        }

        /// <summary>
        /// Kapiyi ve YEDA seansini kapatir, seansin telemetri tamponunu bosaltir.
        /// DIKKAT: Session.Abandon() cagrilmaz — ana OBS oturumu dusurulmez.
        /// </summary>
        [HttpGet]
        public ActionResult Cikis()
        {
            if (!YedaAyar.Aktif)
            {
                return HttpNotFound();
            }

            try
            {
                string eskiSeansId = YedaSeans.MevcutId();

                if (Session != null)
                {
                    Session.Remove(YedaSabitler.SessionKapiAnahtari);
                    Session.Remove(YedaSabitler.SessionKapiDenemeAnahtari);
                }

                YedaSeans.Bitir();

                if (!string.IsNullOrEmpty(eskiSeansId))
                {
                    TelemetryBuffer.Temizle(eskiSeansId);
                }
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[YEDA] YedaGatewayController.Cikis hatasi: " + ex.Message);
            }

            return RedirectToAction("Kapi");
        }

        // ---------------------------------------------------------------------
        // Yardimcilar
        // ---------------------------------------------------------------------

        /// <summary>Session'daki kapi isaretini okur; Session yoksa false.</summary>
        private bool KapiAcikMi()
        {
            if (Session == null)
            {
                return false;
            }

            object isaret = Session[YedaSabitler.SessionKapiAnahtari];
            return (isaret is bool) && (bool)isaret;
        }

        /// <summary>Kapi isaretini Session'a yazar.</summary>
        private void KapiyiAc()
        {
            if (Session != null)
            {
                Session[YedaSabitler.SessionKapiAnahtari] = true;
            }
        }

        /// <summary>Hatali deneme sayacini okur; yoksa 0.</summary>
        private int DenemeSayisiniAl()
        {
            if (Session == null)
            {
                return 0;
            }

            object ham = Session[YedaSabitler.SessionKapiDenemeAnahtari];
            return (ham is int) ? (int)ham : 0;
        }

        /// <summary>Hatali deneme sayacini yazar.</summary>
        private void DenemeSayisiniYaz(int deger)
        {
            if (Session != null)
            {
                Session[YedaSabitler.SessionKapiDenemeAnahtari] = deger;
            }
        }

        /// <summary>
        /// Rol beyaz listesi. Liste disindaki her deger reddedilir.
        /// "Danisman" ayri bir RolTipi degildir; ana sistemde danismanlik
        /// ogretim gorevlisi rolunun bir gorevidir, bu yuzden ayni rol kimligini
        /// ve ayni paneli kullanir.
        /// </summary>
        private static bool RolBilgisiAl(string rol, out int rolId, out string hedefController)
        {
            rolId = 0;
            hedefController = null;

            if (string.IsNullOrEmpty(rol))
            {
                return false;
            }

            if (rol == "Ogrenci")
            {
                rolId = (int)RolTipi.Ogrenci;
                hedefController = "Ogrenci";
                return true;
            }

            if (rol == "Danisman" || rol == "OgretimGorevlisi")
            {
                rolId = (int)RolTipi.OgretimGorevlisi;
                hedefController = "Ogretmen";
                return true;
            }

            if (rol == "Admin")
            {
                rolId = (int)RolTipi.Admin;
                hedefController = "Admin";
                return true;
            }

            return false;
        }

        /// <summary>
        /// Iki string'i sabit zamanli karsilastirir: uzunluk farki da dahil olmak
        /// uzere tum baytlar her durumda islenir, ilk farkta erken cikilmaz.
        /// Demo icin sart degil; zamanlama sizintisina karsi dogru aliskanlik.
        /// </summary>
        private static bool SabitZamanliEsit(string girilen, string beklenen)
        {
            byte[] a = Encoding.UTF8.GetBytes(girilen ?? string.Empty);
            byte[] b = Encoding.UTF8.GetBytes(beklenen ?? string.Empty);

            int fark = a.Length ^ b.Length;

            int uzunluk = a.Length > b.Length ? a.Length : b.Length;
            for (int i = 0; i < uzunluk; i++)
            {
                byte x = i < a.Length ? a[i] : (byte)0;
                byte y = i < b.Length ? b[i] : (byte)0;
                fark |= x ^ y;
            }

            return fark == 0;
        }
    }
}