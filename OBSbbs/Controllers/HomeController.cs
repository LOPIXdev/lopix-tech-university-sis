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

            sb.AppendLine("Gemini Aktif = " + OBSbbs.Yaza.Llm.GeminiIstemci.Aktif);
            var y = OBSbbs.Yaza.Llm.GeminiIstemci.Sor("Sadece {\"ok\":true} JSON'u döndür.", "test");
            sb.AppendLine("Ham yanit   = " + (y ?? "NULL"));
            sb.AppendLine("Sure ms     = " + OBSbbs.Yaza.Llm.GeminiIstemci.SonSureMs);
            sb.AppendLine("Son hata    = " + OBSbbs.Yaza.Llm.GeminiIstemci.SonHata);


            sb.AppendLine("MaksimumKredi (TABAN limit; etkin limit GNO kademesine göre kayar) = " + OBSbbs.Ortak.Ayarlar.MaksimumKredi);
            sb.AppendLine("CakismaKontroluAktif  = " + OBSbbs.Ortak.Ayarlar.CakismaKontroluAktif);
            sb.AppendLine("GirisMaksDeneme       = " + OBSbbs.Ortak.Ayarlar.GirisMaksDeneme);
            sb.AppendLine("YAZA Hazir  = " + OBSbbs.Yaza.YazaBootstrap.Hazir);
            sb.AppendLine("YAZA SonHata= " + OBSbbs.Yaza.YazaBootstrap.SonHata);
            sb.AppendLine("Katalog     = " + OBSbbs.Yaza.Core.YazaKatalog.Tumu().Count + " ayar");
            sb.AppendLine(OBSbbs.Yaza.Core.YazaKatalog.OzetMetni());

            string[] testler = {
    "Öğrencilerin kredi limitini 35 yap",
    "kredi limitini 30'dan 40'a çıkar",
    "AKTS sınırını 45'e yükselt",
    "kredi limitini 5000 yap",
    "ders seçimini kapat",
    "ders seçimini aç",
    "çakışma kontrolünü devre dışı bırak",
    "giriş deneme sayısını 5 yap",
    "seçim bitiş tarihini 31.12.2026 yap",
    "Öğrenciler tablosunu sil",
    "tüm şifreleri sıfırla",
    "veritabanını yedekle",
    "bana bir şiir yaz",
    "merhaba"
};
            foreach (var t in testler)
            {
                var a = OBSbbs.Yaza.Core.YazaCozumleyici.Coz(t);
                sb.AppendLine($"[{t}]");
                sb.AppendLine($"   Tip={a.Tip} Anahtar={a.Anahtar} Deger={a.YeniDeger} Kaynak={a.Kaynak}");
                sb.AppendLine($"   Ozet={a.KullaniciOzeti ?? a.RedGerekcesi}");
            }



            foreach (var kv in OBSbbs.Ortak.Ayarlar.TumunuGetir())
                sb.AppendLine("  [" + kv.Key + "] = " + kv.Value);
            return Content(sb.ToString(), "text/plain");
        }



    }

}