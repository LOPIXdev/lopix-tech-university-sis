using System.Web.Mvc;

namespace OBSbbs.Controllers
{
    public class HataController : Controller
    {
        
        
        // 404 - Sayfa Bulunamadı
        public ActionResult SayfaBulunamadi()
        {
            Response.StatusCode = 404;
            Response.TrySkipIisCustomErrors = true;
            return View();
        }

        // 500 - Sunucu Hatası
        public ActionResult SunucuHatasi()
        {
            Response.StatusCode = 500;
            Response.TrySkipIisCustomErrors = true;
            return View();
        }

        // 403 - Yetkisiz Erişim (Faz 3 yetki filtrelerinde buraya yönlendireceğiz)
        public ActionResult YetkisizErisim()
        {
            Response.StatusCode = 403;
            Response.TrySkipIisCustomErrors = true;
            return View();
        }
    }
}