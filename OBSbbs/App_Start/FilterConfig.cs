using OBSbbs.Filters;
using System.Web;
using System.Web.Mvc;

namespace OBSbbs
{
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            //filters.Add(new HandleErrorAttribute()); silebilirsin 
            filters.Add(new HataYakalaAttribute());
            filters.Add(new HandleErrorAttribute());
            // Tüm sayfalara önbellek kapatma başlıklarını uygular
            filters.Add(new NoCacheAttribute());

        }
    }
}
