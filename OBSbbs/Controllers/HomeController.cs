using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using OBSbbs.Models.Entity;
using OBSbbs.Helpers;

namespace OBSbbs.Controllers
{
    public class HomeController : Controller
    {
        public ActionResult Index()
        {
            
            return View();
        }

        public ActionResult About()
        {
            ViewBag.Message = "Your application description page.";

            return View();
        }

        public ActionResult Contact()
        {
            ViewBag.Message = "Your contact page.";

            return View();
        }

        [AllowAnonymous]
        public ActionResult AyarTest()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("MaksimumKredi         = " + OBSbbs.Ortak.Ayarlar.MaksimumKredi);
            sb.AppendLine("CakismaKontroluAktif  = " + OBSbbs.Ortak.Ayarlar.CakismaKontroluAktif);
            sb.AppendLine("GirisMaksDeneme       = " + OBSbbs.Ortak.Ayarlar.GirisMaksDeneme);
            sb.AppendLine("YAZA Hazir  = " + OBSbbs.Yaza.YazaBootstrap.Hazir);
            sb.AppendLine("YAZA SonHata= " + OBSbbs.Yaza.YazaBootstrap.SonHata);
            sb.AppendLine("Katalog     = " + OBSbbs.Yaza.Core.YazaKatalog.Tumu().Count + " ayar");
            sb.AppendLine(OBSbbs.Yaza.Core.YazaKatalog.OzetMetni());

            foreach (var kv in OBSbbs.Ortak.Ayarlar.TumunuGetir())
                sb.AppendLine("  [" + kv.Key + "] = " + kv.Value);
            return Content(sb.ToString(), "text/plain");
        }



    }

}