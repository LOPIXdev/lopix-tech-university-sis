using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace OBSbbs.Controllers
{
    public sealed class LanguageController : Controller
    {
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult Set(string language, string returnUrl)
        {
            if (!Ui.IsSupported(language))
                return new HttpStatusCodeResult(400);

            Response.Cookies.Set(new HttpCookie(Ui.CookieName, language)
            {
                Path = Request.ApplicationPath,
                HttpOnly = true,
                Secure = Request.IsSecureConnection,
                SameSite = SameSiteMode.Lax,
                Expires = DateTime.UtcNow.AddYears(1)
            });

            if (Url.IsLocalUrl(returnUrl) && !returnUrl.Contains("\\") && !returnUrl.Any(char.IsControl))
                return Redirect(returnUrl);

            return RedirectToAction("Giris", "Hesap");
        }
    }
}
