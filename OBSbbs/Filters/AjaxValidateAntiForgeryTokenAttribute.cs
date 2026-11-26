using System;
using System.Linq;
using System.Web.Helpers;
using System.Web.Mvc;

namespace OBSbbs.Filters
{
    // AJAX isteklerini doğrulayacak özel CSRF güvenlik filtresi
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public class AjaxValidateAntiForgeryTokenAttribute : FilterAttribute, IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationContext filterContext)
        {
            try
            {
                if (filterContext.HttpContext.Request.IsAjaxRequest())
                {
                    // Token'ı HTTP Header üzerinden okuyoruz
                    var headers = filterContext.HttpContext.Request.Headers;
                    var tokenHeader = headers.GetValues("__RequestVerificationToken");

                    if (tokenHeader != null && tokenHeader.Length > 0)
                    {
                        var token = tokenHeader.FirstOrDefault();
                        var cookie = filterContext.HttpContext.Request.Cookies[AntiForgeryConfig.CookieName];
                        string cookieValue = cookie != null ? cookie.Value : null;

                        AntiForgery.Validate(cookieValue, token);
                    }
                    else
                    {
                        throw new Exception("AJAX AntiForgery Token başlığı eksik.");
                    }
                }
                else
                {
                    // Ajax değilse klasik POST doğrulamasını yap
                    AntiForgery.Validate();
                }
            }
            catch (Exception)
            {
                // Hata durumunda 500 yerine kontrollü 403 (Yasak) ve JSON dönüyoruz
                filterContext.Result = new JsonResult
                {
                    Data = new { Basarili = false, Mesaj = Ui.Message("Güvenlik doğrulaması başarısız (CSRF). Lütfen sayfayı yenileyin.") },
                    JsonRequestBehavior = JsonRequestBehavior.AllowGet
                };
                filterContext.HttpContext.Response.StatusCode = 403;
            }
        }
    }
}