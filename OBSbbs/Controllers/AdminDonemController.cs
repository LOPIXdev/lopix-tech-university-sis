using OBSbbs.Filters;
using OBSbbs.Helpers;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;
using OBSbbs.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;

namespace OBSbbs.Controllers
{
    [RolYetki(RolTipi.Admin)]
    public class AdminDonemController : BaseController
    {
        private readonly DonemServisi _donemServisi = new DonemServisi();

        // 1. Dönem Listesi (4.3.4 Rozet gösterimi burada listelenir)
        [HttpGet]
        public ActionResult Index()
        {
            var sonuc = _donemServisi.Listele(null);
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new List<DonemViewModel>());
            }

            var liste = sonuc.Veri ?? new List<DonemViewModel>();
            ViewBag.ToplamSayisi = liste.Count;
            ViewBag.AktifSayisi = liste.Count(d => d.AktifMi);
            ViewBag.PasifSayisi = liste.Count(d => !d.AktifMi);

            return View(liste);
        }

        // 2. Yeni Dönem Ekle Formu
        [HttpGet]
        public ActionResult Ekle()
        {
            return View(new DonemViewModel());
        }

        // 3. Yeni Dönem Kaydet
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Ekle(DonemViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            int kullaniciId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _donemServisi.Ekle(model, kullaniciId);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            TempData["Hata"] = sonuc.Mesaj;
            return View(model);
        }

        // Canlı (AJAX) müsaitlik: akademik yıl + dönem tipi kombinasyonu — Ekle/Düzenle formu.
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult KombinasyonMusaitMi(string akademikYil, string donemTipi, int? haricId)
        {
            var s = _donemServisi.KombinasyonMusaitMi(akademikYil, donemTipi, haricId);
            return Json(new { Kontrol = s.Basarili, Musait = s.Basarili && s.Veri, Mesaj = Ui.Message(s.Mesaj) });
        }

        // 4. Dönem Düzenle Formu
        [HttpGet]
        public ActionResult Duzenle(int id)
        {
            var sonuc = _donemServisi.GetirById(id);
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            return View(sonuc.Veri);
        }

        // 5. Dönem Güncelle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Duzenle(DonemViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            int kullaniciId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _donemServisi.Guncelle(model, kullaniciId);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            TempData["Hata"] = sonuc.Mesaj;
            return View(model);
        }

        // 6. BR-10: Aktif Dönem Yap (Transaction ile diğerlerini kapatır)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AktifYap(int id)
        {
            int kullaniciId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _donemServisi.AktifYap(id, kullaniciId);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
            }
            else
            {
                TempData["Hata"] = sonuc.Mesaj;
            }

            return RedirectToAction("Index");
        }

        // 7. Dönemi Pasife Al
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Pasiflestir(int id)
        {
            int kullaniciId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _donemServisi.Pasiflestir(id, kullaniciId);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
            }
            else
            {
                TempData["Hata"] = sonuc.Mesaj;
            }

            return RedirectToAction("Index");
        }

        // 8. 4.3.5: Manuel Seçim Penceresi Aç / Kapat
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ManuelSecimDurumu(int id, bool manuelKapali)
        {
            int kullaniciId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _donemServisi.ManuelSecimDurumDegistir(id, manuelKapali, kullaniciId);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
            }
            else
            {
                TempData["Hata"] = sonuc.Mesaj;
            }

            return RedirectToAction("Index");
        }

        // --- YENİ (EKLENECEK KISIM) ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Kapat(int id)
        {
            int kullaniciId = Convert.ToInt32(Session[Ortak.Sabitler.SESSION_KULLANICI_ID]);
            var sonuc = _donemServisi.Kapat(id, kullaniciId);

            if (sonuc.Basarili) TempData["Bilgi"] = sonuc.Mesaj;
            else TempData["Hata"] = sonuc.Mesaj;

            return RedirectToAction("Index");
        }
    }
}