using OBSbbs.Filtreler;
using OBSbbs.Helpers;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;
using OBSbbs.Services;
using System.Collections.Generic;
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

        // 6.3.4: Tekil Ders Onaylama
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DersOnayla(int secimId, int ogrenciId)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _onayServisi.DersOnayla(secimId, kullaniciId, rolId);

            if (sonuc.Basarili) TempData["Basari"] = sonuc.Mesaj;
            else TempData["Hata"] = sonuc.Mesaj;

            return RedirectToAction("OnayPaneli", new { ogrenciId = ogrenciId });
        }

        // 6.3.5: Ders Reddetme (K-2 Atomik Kontenjan İadesi ile)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DersReddet(int secimId, int ogrenciId, string redNedeni)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _onayServisi.DersReddet(secimId, redNedeni, kullaniciId, rolId);

            if (sonuc.Basarili) TempData["Basari"] = sonuc.Mesaj;
            else TempData["Hata"] = sonuc.Mesaj;

            return RedirectToAction("OnayPaneli", new { ogrenciId = ogrenciId });
        }

        // 6.3.6: Toplu Onay İşlemi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult TopluOnayla(int ogrenciId)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _onayServisi.TopluOnayla(ogrenciId, kullaniciId, rolId);

            if (sonuc.Basarili) TempData["Basari"] = sonuc.Mesaj;
            else TempData["Hata"] = sonuc.Mesaj;

            return RedirectToAction("OnayPaneli", new { ogrenciId = ogrenciId });
        }
    }
}