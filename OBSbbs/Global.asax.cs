using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using log4net.Config;
using System.Web.Helpers; // En tepeye using ekle

namespace OBSbbs
{
    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            string configPath = Server.MapPath("~/log4net.config");
            log4net.Config.XmlConfigurator.ConfigureAndWatch(new System.IO.FileInfo(configPath));

            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
            AntiForgeryConfig.UniqueClaimTypeIdentifier = System.Security.Claims.ClaimTypes.NameIdentifier;

            //XmlConfigurator.Configure(); silebilirsin

            OBSbbs.Yaza.YazaBootstrap.Baslat();   // YAZA modülü (izole)
            OBSbbs.Yora.YoraBootstrap.Baslat();   // YORA modülü (izole)
        }

        protected void Application_Error(object sender, EventArgs e)
        {
            Exception ex = Server.GetLastError();
            if (ex != null)
            {
                // 404 (Sayfa Bulunamadı) hatalarını Hata (Error) yerine Uyarı (Warning) olarak logluyoruz.
                if (ex is System.Web.HttpException httpEx && httpEx.GetHttpCode() == 404)
                {
                    OBSbbs.Helpers.LogHelper.Uyari($"404 Hata - Bulunamayan URL: {Request.Url}");
                    return;
                }

                // 8.2.2: Sistem altyapı hataları (Routing vb.) için referans oluştur
                string refCode = "SYS-" + Guid.NewGuid().ToString().Substring(0, 8).ToUpper();
                OBSbbs.Helpers.LogHelper.Hata($"[Ref: {refCode}] Global Hata: " + ex.Message, ex);

                // customErrors açık (On) olduğu için IIS YSOD göstermeyecek ve Web.config'e göre yönlendirecektir.
            }
        }
    }
}
