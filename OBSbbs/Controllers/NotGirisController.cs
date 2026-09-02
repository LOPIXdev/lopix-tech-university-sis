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

        // FXB4.8 — Mühürlemeden ÖNCE ne olacağını gösterir. Salt okuma, GET yeterlidir.
        [HttpGet]
        public JsonResult MuhurOnizleme(int dersId)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _notServisi.MuhurOnizleme(dersId, kullaniciId, rolId);

            if (!sonuc.Basarili && sonuc.Mesaj != null && sonuc.Mesaj.Contains("[BR-21]"))
            {
                Response.StatusCode = 403;
                Response.TrySkipIisCustomErrors = true;
            }

            return Json(new { Basarili = sonuc.Basarili, Mesaj = sonuc.Mesaj, Veri = sonuc.Veri }, JsonRequestBehavior.AllowGet);
        }

        // Dersi mühürler (geri dönülemez). Başarılı mühür sonrası GNO güncellemesi AYRI adımda,
        // aynı istekte çalışır ama BAŞARISIZLIĞI mühür sonucunu etkilemez (bkz. NotServisi.DersiMuhurle).
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult Muhurle(int dersId, bool eksikPuanOnaylandi)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _notServisi.DersiMuhurle(dersId, kullaniciId, rolId, eksikPuanOnaylandi);

            if (!sonuc.Basarili)
            {
                if (sonuc.Mesaj != null && sonuc.Mesaj.Contains("[BR-21]"))
                {
                    Response.StatusCode = 403;
                    Response.TrySkipIisCustomErrors = true;
                }

                return Json(new { Basarili = false, Mesaj = sonuc.Mesaj });
            }

            // Mühür başarıyla atıldı. GNO adımı burada başarısız olsa bile mühürleme
            // BAŞARILI olarak bildirilir; kullanıcıya "başarısız" denmez, sadece uyarı eklenir.
            string uyari = null;
            var gnoSonucu = _notServisi.MuhurSonrasiGnoGuncelle(dersId, kullaniciId);

            if (!gnoSonucu.Basarili)
                uyari = "Notlar mühürlendi ancak bazı öğrencilerin ortalaması güncellenemedi. Admin panelinden yeniden hesaplama yapılabilir.";

            return Json(new { Basarili = true, Mesaj = sonuc.Mesaj, Uyari = uyari });
        }
    }
}
