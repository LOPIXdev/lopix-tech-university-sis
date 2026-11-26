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
    public class AdminFakulteController : BaseController
    {
        private readonly FakulteServisi _fakulteServisi = new FakulteServisi();

        // Fakülte tipi dropdown'ı — değerler Ortak/Enums.cs'teki FakulteTipi enum'ından üretilir.
        private static string FakulteTipiMetni(FakulteTipi tip)
        {
            switch (tip)
            {
                case FakulteTipi.Fakulte: return "Fakülte";
                case FakulteTipi.Enstitu: return "Enstitü";
                case FakulteTipi.Yuksekokul: return "Yüksekokul";
                case FakulteTipi.MeslekYuksekokulu: return "Meslek Yüksekokulu";
                default: return tip.ToString();
            }
        }

        private static IEnumerable<SelectListItem> FakulteTipiSecenekleri(byte? secili = null)
        {
            return Enum.GetValues(typeof(FakulteTipi)).Cast<FakulteTipi>()
                .Select(t => new SelectListItem
                {
                    Value = ((byte)t).ToString(),
                    Text = Ui.Label(FakulteTipiMetni(t)),
                    Selected = secili.HasValue && (byte)t == secili.Value
                })
                .ToList();
        }

        // 1. Fakülte Listesi
        [HttpGet]
        public ActionResult Index()
        {
            var sonuc = _fakulteServisi.Listele(null);
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new List<FakulteViewModel>());
            }

            var liste = sonuc.Veri ?? new List<FakulteViewModel>();
            ViewBag.ToplamSayisi = liste.Count;
            ViewBag.AktifSayisi = liste.Count(f => f.AktifMi);
            ViewBag.PasifSayisi = liste.Count(f => !f.AktifMi);

            return View(liste);
        }

        // 2. Yeni Fakülte Ekleme Formu
        [HttpGet]
        public ActionResult Ekle()
        {
            ViewBag.FakulteTipleri = FakulteTipiSecenekleri();
            return View(new FakulteViewModel());
        }

        // Canlı (AJAX) fakülte kodu müsaitlik kontrolü — Ekle/Düzenle formu.
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult KoduMusaitMi(string fakulteKodu, int? haricId)
        {
            var s = _fakulteServisi.KoduMusaitMi(fakulteKodu, haricId);
            return Json(new { Kontrol = s.Basarili, Musait = s.Basarili && s.Veri, Mesaj = Ui.Message(s.Mesaj) });
        }

        // 3. Yeni Fakülte Kaydet
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Ekle(FakulteViewModel model)
        {
            BaglamaHatasiTurkcelestir("FakulteTipi", "Lütfen bir fakülte tipi seçiniz.");

            if (!ModelState.IsValid)
            {
                ViewBag.FakulteTipleri = FakulteTipiSecenekleri(model.FakulteTipi);
                return View(model);
            }

            var sonuc = _fakulteServisi.Ekle(model, SessionHelper.KullaniciID);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            TempData["Hata"] = sonuc.Mesaj;
            ViewBag.FakulteTipleri = FakulteTipiSecenekleri(model.FakulteTipi);
            return View(model);
        }

        // 4. Fakülte Düzenleme Formu
        [HttpGet]
        public ActionResult Duzenle(int id)
        {
            var sonuc = _fakulteServisi.GetirById(id);
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            ViewBag.FakulteTipleri = FakulteTipiSecenekleri(sonuc.Veri.FakulteTipi);
            return View(sonuc.Veri);
        }

        // 5. Fakülte Bilgilerini Güncelle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Duzenle(FakulteViewModel model)
        {
            BaglamaHatasiTurkcelestir("FakulteTipi", "Lütfen bir fakülte tipi seçiniz.");

            if (!ModelState.IsValid)
            {
                ViewBag.FakulteTipleri = FakulteTipiSecenekleri(model.FakulteTipi);
                return View(model);
            }

            var sonuc = _fakulteServisi.Guncelle(model, SessionHelper.KullaniciID);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            TempData["Hata"] = sonuc.Mesaj;
            ViewBag.FakulteTipleri = FakulteTipiSecenekleri(model.FakulteTipi);
            return View(model);
        }

        // 6. Pasife Al (Soft Delete — bağlı aktif bölüm varsa servis engeller)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Pasiflestir(int id)
        {
            var sonuc = _fakulteServisi.Pasiflestir(id, SessionHelper.KullaniciID);

            if (sonuc.Basarili) TempData["Basari"] = sonuc.Mesaj;
            else TempData["Hata"] = sonuc.Mesaj;

            return RedirectToAction("Index");
        }

        // 7. Yeniden Aktifleştir
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Aktiflestir(int id)
        {
            var sonuc = _fakulteServisi.Aktiflestir(id, SessionHelper.KullaniciID);

            if (sonuc.Basarili) TempData["Basari"] = sonuc.Mesaj;
            else TempData["Hata"] = sonuc.Mesaj;

            return RedirectToAction("Index");
        }
    }
}
