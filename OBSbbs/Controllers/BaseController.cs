using global::OBSbbs.Helpers;
using global::OBSbbs.Models.Entity;
using global::OBSbbs.Ortak;
using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using System.Web.Security;

namespace OBSbbs.Controllers
{
    /// <summary>
    /// Tüm panel controller'larının miras aldığı temel sınıf.
    /// Oturum onarımı, oturum kontrolü ve AJAX 401 yönetimini tek merkezden sağlar.
    /// </summary>
    public class BaseController : Controller
    {
        protected override void Initialize(RequestContext requestContext)
        {
            base.Initialize(requestContext);
            Ui.ApplyFrameworkLanguage();
        }

        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            // 1. ADIM: Çerez varsa Session'ı DB'den onarmayı dene (3.3.3)
            if (Request.IsAuthenticated && Session[Sabitler.SESSION_KULLANICI_ID] == null)
            {
                OturumuCerezdenKurtar();
            }

            // 2. ADIM (3.4.1.1): Nihai Oturum Kontrolü (Hala oturum yoksa kapıyı kapat)
            if (Session[Sabitler.SESSION_KULLANICI_ID] == null)
            {
                // 3.4.1.2: İstek AJAX mı, normal sayfa yüklemesi mi?
                if (filterContext.HttpContext.Request.IsAjaxRequest())
                {
                    // AJAX isteği ise: HTTP 401 Unauthorized + JSON fırlat
                    filterContext.HttpContext.Response.StatusCode = 401;
                    filterContext.HttpContext.Response.TrySkipIisCustomErrors = true;

                    filterContext.Result = new JsonResult
                    {
                        Data = new
                        {
                            oturumBitti = true,
                            mesaj = Ui.Message("Oturum süreniz dolmuştur. Lütfen tekrar giriş yapınız."),
                            yonlendirUrl = Url.Action("Giris", "Hesap")
                        },
                        JsonRequestBehavior = JsonRequestBehavior.AllowGet
                    };
                }
                else
                {
                    // Normal sayfa isteği ise: Giriş sayfasına yönlendir
                    FormsAuthentication.SignOut();
                    filterContext.Result = new RedirectToRouteResult(
                        new System.Web.Routing.RouteValueDictionary
                        {
                            { "controller", "Hesap" },
                            { "action", "Giris" }
                        });
                }

                return; // Oturum yoksa aşağıdaki kodların çalışmasını engelle
            }

            // Pasife alınan kullanıcıyı anında düşürme (60 Saniye Kontrolü)
            const int KontrolAraligiSaniye = 60;
            var sonKontrol = Session["SonAktiflikKontrolu"] as DateTime?;

            if (sonKontrol == null || (DateTime.Now - sonKontrol.Value).TotalSeconds > KontrolAraligiSaniye)
            {
                int kid = SessionHelper.KullaniciID;
                using (var db = new DersSecimDBEntities())
                {
                    bool halaAktif = db.Kullanicilar.Any(k => k.KullaniciID == kid && k.AktifMi == true);
                    if (!halaAktif)
                    {
                        SessionHelper.OturumuKapat();
                        System.Web.Security.FormsAuthentication.SignOut();
                        DenetimHelper.YazBagimsiz(kid, IslemTipi.Guvenlik, "Pasifleştirilmiş kullanıcının aktif oturumu sonlandırıldı.");

                        filterContext.Result = new RedirectToRouteResult(
                            new System.Web.Routing.RouteValueDictionary { { "controller", "Hesap" }, { "action", "Giris" } });
                        return;
                    }
                }
                Session["SonAktiflikKontrolu"] = DateTime.Now;
            }

            base.OnActionExecuting(filterContext);
        }

        /// <summary>
        /// Boş <select> / hatalı sayısal alan gönderildiğinde MVC model binding'in ürettiği
        /// İngilizce ("The value '' is invalid.", "is not valid for ...") ModelState hatalarını
        /// verilen Türkçe mesajla değiştirir. Yalnızca gerçekten bir binding hatası varsa devreye
        /// girer; alanın kendi Türkçe [Required]/[Range] mesajına dokunmaz.
        /// </summary>
        protected void BaglamaHatasiTurkcelestir(string alanAdi, string turkceMesaj)
        {
            var girdi = ModelState[alanAdi];
            if (girdi == null || girdi.Errors.Count == 0) return;

            bool bindingHatasi = girdi.Errors.Any(e =>
                e.Exception != null
                || (e.ErrorMessage != null &&
                    (e.ErrorMessage.StartsWith("The value", StringComparison.OrdinalIgnoreCase)
                     || e.ErrorMessage.IndexOf("is invalid", StringComparison.OrdinalIgnoreCase) >= 0
                     || e.ErrorMessage.IndexOf("is not valid", StringComparison.OrdinalIgnoreCase) >= 0
                     || e.ErrorMessage.IndexOf("A value is required", StringComparison.OrdinalIgnoreCase) >= 0)));

            if (!bindingHatasi) return;

            girdi.Errors.Clear();
            ModelState.AddModelError(alanAdi, Ui.Message(turkceMesaj));
        }

        /// <summary>
        /// Şifreli auth biletinden KullaniciID'yi çözerek Session'ı doldurur.
        /// </summary>
        private void OturumuCerezdenKurtar()
        {
            var formsIdentity = User.Identity as FormsIdentity;
            if (formsIdentity == null || formsIdentity.Ticket == null) return;

            string[] userDataParts = formsIdentity.Ticket.UserData?.Split('|');
            int kullaniciId;

            if (userDataParts != null && userDataParts.Length > 0 && int.TryParse(userDataParts[0], out kullaniciId))
            {
                using (var db = new DersSecimDBEntities())
                {
                    // Kilitli hesapların Beni Hatırla çereziyle canlanmasını engelliyoruz
                    var kullanici = db.Kullanicilar.FirstOrDefault(k => k.KullaniciID == kullaniciId && k.AktifMi == true && (k.KilitBitisTarihi == null || k.KilitBitisTarihi < DateTime.Now));

                    if (kullanici == null)
                    {
                        System.Web.Security.FormsAuthentication.SignOut();
                        return;
                    }

                    if (kullanici != null)
                    {
                        // Çerezden ayrıştırılan userData verisi içindeki rolID'yi Session'a aktar:
                        Session[Sabitler.SESSION_KULLANICI_ID] = kullanici.KullaniciID;
                        Session[Sabitler.SESSION_ROL_ID] = (int)kullanici.RolID;
                        Session[Sabitler.SESSION_ROL] = (byte)kullanici.RolID;
                        Session[Sabitler.SESSION_AD_SOYAD] = $"{kullanici.Ad} {kullanici.Soyad}";

                        int rolId = kullanici.RolID;
                        if (rolId == (int)RolTipi.Ogrenci)
                        {
                            var ogrenci = db.Ogrenciler.FirstOrDefault(o => o.KullaniciID == kullanici.KullaniciID);
                            if (ogrenci != null)
                            {
                                Session["OgrenciID"] = ogrenci.OgrenciID;
                                Session["BolumID"] = ogrenci.BolumID;
                                Session["DanismanID"] = ogrenci.DanismanID;
                            }
                        }
                        else if (rolId == (int)RolTipi.OgretimGorevlisi)
                        {
                            var ogretmen = db.Ogretmenler.FirstOrDefault(o => o.KullaniciID == kullanici.KullaniciID);
                            if (ogretmen != null)
                            {
                                Session["OgretmenID"] = ogretmen.OgretmenID;
                            }
                        }

                        var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                        if (aktifDonem != null)
                        {
                            Session["AktifDonemID"] = aktifDonem.DonemID;
                        }
                    }
                }
            }
        }
    }
}