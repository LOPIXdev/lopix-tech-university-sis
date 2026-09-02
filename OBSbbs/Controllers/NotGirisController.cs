using System.Collections.Generic;
using System.Web.Mvc;
using OBSbbs.Filters;
using OBSbbs.Helpers;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;
using OBSbbs.Services;

namespace OBSbbs.Controllers
{
    // FXB3.5 — Not girişi için AYRI controller. Bilinçli mimari karar:
    // OgretmenController sınıf seviyesinde [RolYetki(RolTipi.OgretimGorevlisi)] taşıyor
    // (admin dahil değil) ve o duvar FAZ 6'da test edilmiş 5 action'ı kapsıyor.
    // Not girişine admin de erişebilmeli; bu yüzden o duvarı genişletmek yerine
    // ayrı bir yetki yüzeyi açılır. OgretmenController.cs dosyasına DOKUNULMADI.
    [RolYetki(RolTipi.OgretimGorevlisi, RolTipi.Admin)]
    public class NotGirisController : BaseController
    {
        private readonly OgretmenServisi _ogretmenServisi = new OgretmenServisi();
        private readonly NotServisi _notServisi = new NotServisi();
        private readonly DonemServisi _donemServisi = new DonemServisi();

        // Not girişi yapılabilecek derslerin listesi.
        [HttpGet]
        public ActionResult Derslerim(int? donemId)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var donemlerSonuc = _donemServisi.Listele();
            var donemler = (donemlerSonuc.Basarili && donemlerSonuc.Veri != null)
                ? donemlerSonuc.Veri
                : new List<DonemViewModel>();

            int? seciliDonemId = donemId;
            if (!seciliDonemId.HasValue)
            {
                var aktifDonem = donemler.Find(d => d.AktifMi);
                if (aktifDonem != null) seciliDonemId = aktifDonem.DonemID;
            }

            ViewBag.Donemler = donemler;
            ViewBag.SeciliDonemId = seciliDonemId;

            var sonuc = _ogretmenServisi.GetirDerslerim(kullaniciId, rolId, seciliDonemId);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new List<NotGirisDersViewModel>());
            }

            return View(sonuc.Veri);
        }

        // Bir dersin not giriş matrisi ekranı.
        [HttpGet]
        public ActionResult Index(int dersId)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _notServisi.GetirNotGirisEkrani(dersId, kullaniciId, rolId);

            if (!sonuc.Basarili)
            {
                // [BR-21] IDOR ihlali: sessizce boş ekran gösterme, yetkisiz erişim akışına yönlendir
                // (RolYetkiAttribute'ün AJAX-dışı isteklerde kullandığı akışla aynı).
                if (sonuc.Mesaj != null && sonuc.Mesaj.Contains("[BR-21]"))
                {
                    return RedirectToAction("YetkisizErisim", "Hata");
                }

                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction("Derslerim");
            }

            return View(sonuc.Veri);
        }

        // Not matrisini kaydeder (AJAX).
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult Kaydet(int dersId, List<NotKayitSatiri> satirlar)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _notServisi.NotlariKaydet(dersId, satirlar, kullaniciId, rolId);

            if (!sonuc.Basarili && sonuc.Mesaj != null && sonuc.Mesaj.Contains("[BR-21]"))
            {
                Response.StatusCode = 403;
                Response.TrySkipIisCustomErrors = true;
            }

            return Json(new { Basarili = sonuc.Basarili, Mesaj = sonuc.Mesaj });
        }
    }
}
