using OBSbbs.Filters;
using OBSbbs.Helpers;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;
using OBSbbs.Services;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;

namespace OBSbbs.Controllers
{
    [RolYetki(RolTipi.OgretimGorevlisi)]
    public class OgretmenController : BaseController
    {
        private readonly OgretmenServisi _ogretmenServisi = new OgretmenServisi();
        private readonly OnayServisi _onayServisi = new OnayServisi();
        private readonly TranskriptServisi _transkriptServisi = new TranskriptServisi();
        private readonly GnoServisi _gnoServisi = new GnoServisi();

        // 6.1.1 & 6.1.3: Danışman Dashboard ve Liste A (Dersimi Seçenler)
        [HttpGet]
        public ActionResult Index()
        {
            int kullaniciId = SessionHelper.KullaniciID;

            var dashboardSonuc = _ogretmenServisi.GetirDashboard(kullaniciId);
            var listeASonuc = _ogretmenServisi.GetirDersimiSecenler(kullaniciId);

            if (!dashboardSonuc.Basarili)
            {
                TempData["Hata"] = dashboardSonuc.Mesaj;
                return View(new OgretmenDashboardViewModel());
            }

            ViewBag.ListeA = listeASonuc.Veri;
            return View(dashboardSonuc.Veri);
        }

        // 6.2: Danışan Listesi Ekranı (Liste B)
        [HttpGet]
        public ActionResult Danisanlarim()
        {
            int kullaniciId = SessionHelper.KullaniciID;
            var sonuc = _ogretmenServisi.GetirDanisanlar(kullaniciId);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new List<DanisanOgrenciViewModel>());
            }

            return View(sonuc.Veri);
        }

        // 6.3: Ders Onay Paneli
        [HttpGet]
        public ActionResult OnayPaneli(int ogrenciId)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _onayServisi.GetirOnayPaneli(ogrenciId, kullaniciId, rolId);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction("Danisanlarim");
            }

            // FXB14.4 — Danışman onay kararını akademik durumu görmeden veriyordu.
            // Yalnızca GÖSTERİM amaçlı ek okuma; onay/red akışına ve [BR-13] kontrolüne
            // dokunmaz. Kayıt yoksa null kalır, ekranda "—" gösterilir.
            var akademikDurum = _gnoServisi.GetirAkademikDurum(ogrenciId);
            if (akademikDurum.Basarili && akademikDurum.Veri != null)
            {
                ViewBag.OgrenciGno = akademikDurum.Veri.GuncelGno;
                ViewBag.OgrenciKazanilanAkts = akademikDurum.Veri.ToplamKazanilanAkts;
            }

            return View(sonuc.Veri);
        }

        // FXB14.4 — Danışanın akademik durumu (salt okunur).
        // Yetki [BR-31] ile SERVİSTE denetlenir; sınıf seviyesindeki
        // [RolYetki(RolTipi.OgretimGorevlisi)] duvarı olduğu gibi korunur.
        [HttpGet]
        public ActionResult OgrenciAkademik(int ogrenciId)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _transkriptServisi.GetirTranskriptYetkili(ogrenciId, kullaniciId, rolId);

            // Yetkisiz erişimde BOŞ EKRAN GÖSTERİLMEZ: mesajla birlikte listeye dönülür.
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction("Danisanlarim");
            }

            ViewBag.AdminErisimi = false;
            ViewBag.GeriUrl = Url.Action("Danisanlarim", "Ogretmen");
            ViewBag.GeriMetin = "Danışanlarım";
            ViewBag.OgrenciID = ogrenciId;

            return View(sonuc.Veri);
        }

        // 7.3.1: Tekil Ders Onaylama (AJAX)
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult DersOnayla(int secimId, int ogrenciId)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _onayServisi.DersOnayla(secimId, kullaniciId, rolId);
            return Json(new { Basarili = sonuc.Basarili, Mesaj = sonuc.Mesaj });
        }

        // 7.3.2 & 7.3.3: Ders Reddetme (AJAX)
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult DersReddet(int secimId, int ogrenciId, string redNedeni)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _onayServisi.DersReddet(secimId, redNedeni, kullaniciId, rolId);
            return Json(new { Basarili = sonuc.Basarili, Mesaj = sonuc.Mesaj });
        }

        // 7.3.1: Toplu Onay İşlemi (AJAX)
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult TopluOnayla(int ogrenciId)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _onayServisi.TopluOnayla(ogrenciId, kullaniciId, rolId);
            return Json(new { Basarili = sonuc.Basarili, Mesaj = sonuc.Mesaj });
        }
    }
}