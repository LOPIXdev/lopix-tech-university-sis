using System;
using System.Web.Mvc;
using OBSbbs.Helpers;

namespace OBSbbs.Filters
{
    // 8.2.1 ve 8.2.3: Controller seviyesi hata yakalama ve AJAX JSON sözleşmesi
    public class HataYakalaAttribute : FilterAttribute, IExceptionFilter
    {
        public void OnException(ExceptionContext filterContext)
        {
            if (filterContext.ExceptionHandled) return;

            // 8.2.4: Yapay Zekâ ve Log takibi için eşsiz Referans Kodu üret (Örn: ERR-A1B2C3D4)
            string refCode = "ERR-" + Guid.NewGuid().ToString().Substring(0, 8).ToUpper();

            // Hatayı referans koduyla birlikte logluyoruz (Stack trace kullanıcıya gitmez, loga gider)
            LogHelper.Hata($"[Ref: {refCode}] {filterContext.Exception.Message}", filterContext.Exception);

            // 8.2.3: İstek AJAX ise HTML sayfa dönmek yerine JSON dön
            if (filterContext.HttpContext.Request.IsAjaxRequest())
            {
                filterContext.Result = new JsonResult
                {
                    Data = new { Basarili = false, refCode = refCode, Mesaj = Ui.Message($"Sistem hatası oluştu. Referans No: {refCode}") },
                    JsonRequestBehavior = JsonRequestBehavior.AllowGet
                };
                filterContext.HttpContext.Response.StatusCode = 500;
            }
            else
            {
                // Normal HTTP isteği ise dostane hata sayfasına (UX Fazında tasarladığın) yönlendir
                filterContext.Result = new ViewResult
                {
                    ViewName = "~/Views/Hata/SunucuHatasi.cshtml",
                    ViewData = new ViewDataDictionary(new HandleErrorInfo(filterContext.Exception, filterContext.RouteData.Values["controller"]?.ToString(), filterContext.RouteData.Values["action"]?.ToString()))
                    {
                        { "RefCode", refCode }
                    }
                };
            }

            filterContext.ExceptionHandled = true;
            filterContext.HttpContext.Response.TrySkipIisCustomErrors = true;
        }
    }
}