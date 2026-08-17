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
            LogHelper.Islem("log4net test logu: Sistem basariyla baslatildi.");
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


    }
}