using OBSbbs.Filters;
using OBSbbs.Filtreler;
using OBSbbs.Helpers;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;
using OBSbbs.Services;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;

namespace OBSbbs.Controllers
{
    // RolTipi enum'ı kullanıldı ve namespace sadeleştirildi
    [RolYetki(RolTipi.OgretimGorevlisi)]
    public class OgretmenController : BaseController
    {
        private readonly OgretmenServisi _ogretmenServisi = new OgretmenServisi();
        private readonly OnayServisi _onayServisi = new OnayServisi();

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

        // 7.3.2 & 7.3.3: Ders Reddetme ve Anlık Kredi Hesaplaması (AJAX)
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult DersReddet(int secimId, int ogrenciId, string redNedeni)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _onayServisi.DersReddet(secimId, redNedeni, kullaniciId, rolId);

            // Red işlemi onaylı krediyi düşüreceği için güncel krediyi hesaplayıp arayüze iletiyoruz
            int guncelKredi = 0;
            if (sonuc.Basarili)
            {
                using (var db = new Models.Entity.DersSecimDBEntities())
                {
                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                    if (aktifDonem != null)
                        guncelKredi = new Services.DersSecimServisi().KrediHesapla(ogrenciId, aktifDonem.DonemID, db);
                }
            }

            return Json(new { Basarili = sonuc.Basarili, Mesaj = sonuc.Mesaj, GuncelKredi = guncelKredi });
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