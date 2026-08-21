using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Ortak;
using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;

namespace OBSbbs.Controllers
{
    /// <summary>
    /// Tüm panel controller'larının miras aldığı temel sınıf.
    /// Oturum onarımı, oturum kontrolü ve AJAX 401 yönetimini tek merkezden sağlar.
    /// </summary>
    public class BaseController : Controller
    {
        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            base.OnActionExecuting(filterContext);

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
                            mesaj = "Oturum süreniz dolmuştur. Lütfen tekrar giriş yapınız.",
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
            }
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
                    var kullanici = db.Kullanicilar.FirstOrDefault(k => k.KullaniciID == kullaniciId && k.AktifMi == true);
                    if (kullanici != null)
                    {
                        // Çerezden ayrıştırılan userData verisi içindeki rolID'yi Session'a aktar:
                        Session[Sabitler.SESSION_KULLANICI_ID] = kullanici.KullaniciID;
                        Session[Sabitler.SESSION_ROL_ID] = (int)kullanici.RolID;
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