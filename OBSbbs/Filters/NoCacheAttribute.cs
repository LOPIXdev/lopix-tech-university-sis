using System;
using System.Web;
using System.Web.Mvc;

namespace OBSbbs.Filtreler
{
    /// <summary>
    /// Panel sayfalarının tarayıcı önbelleğinde saklanmasını engeller.
    /// Çıkış yapıldıktan sonra geri tuşuyla eski verilerin görünmesini kesin olarak önler.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class NoCacheAttribute : ActionFilterAttribute
    {
        public override void OnResultExecuting(ResultExecutingContext filterContext)
        {
            var response = filterContext.HttpContext.Response;

            // HTTP 1.1 standart başlıkları
            response.Cache.SetCacheability(HttpCacheability.NoCache);
            response.Cache.SetNoStore();
            response.Cache.SetExpires(DateTime.UtcNow.AddMinutes(-1));

            // HTTP 1.0 geriye dönük uyumluluk
            response.Headers.Set("Pragma", "no-cache");
            response.Headers.Set("Expires", "-1");

            base.OnResultExecuting(filterContext);
        }
    }
}