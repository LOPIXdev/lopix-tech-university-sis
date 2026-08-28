using OBSbbs.Filters;
using System.Web;
using System.Web.Mvc;

namespace OBSbbs
{
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HataYakalaAttribute());   // Referans kodlu, AJAX-farkında hata yakalayıcı
            filters.Add(new NoCacheAttribute());      // Tarayıcı önbellek zırhı
        }
    }
}
