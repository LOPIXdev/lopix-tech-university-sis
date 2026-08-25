using OBSbbs.Filtreler;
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
    public class AdminBolumController : BaseController
    {
        private readonly BolumServisi _bolumServisi = new BolumServisi();

        // 1. Bölüm Listesi
        [HttpGet]
        public ActionResult Index()
        {
            // Filtre null gönderilerek tüm liste çekilir
            var sonuc = _bolumServisi.Listele(null);
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new List<BolumViewModel>());
            }

            var liste = sonuc.Veri ?? new List<BolumViewModel>();
            ViewBag.ToplamSayisi = liste.Count;
            ViewBag.AktifSayisi = liste.Count(b => b.AktifMi);
            ViewBag.PasifSayisi = liste.Count(b => !b.AktifMi);

            return View(liste);
        }

        // 2. Yeni Bölüm Ekleme Formu
        [HttpGet]
        public ActionResult Ekle()
        {
            return View(new BolumViewModel());
        }

        // 3. Yeni Bölüm Kaydet
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Ekle(BolumViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            int kullaniciId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _bolumServisi.Ekle(model, kullaniciId);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            TempData["Hata"] = sonuc.Mesaj;
            return View(model);
        }

        // 4. Bölüm Düzenleme Formu
        [HttpGet]
        public ActionResult Duzenle(int id)
        {
            var sonuc = _bolumServisi.GetirById(id);
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            return View(sonuc.Veri);
        }

        // 5. Bölüm Bilgilerini Güncelle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Duzenle(BolumViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            int kullaniciId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _bolumServisi.Guncelle(model, kullaniciId);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            TempData["Hata"] = sonuc.Mesaj;
            return View(model);
        }

        // 6. Bölüm Durumu Değiştir (Soft Delete / Geri Al)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Durum(int id, bool aktifYap)
        {
            int kullaniciId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = aktifYap
                ? _bolumServisi.Aktiflestir(id, kullaniciId)
                : _bolumServisi.Pasiflestir(id, kullaniciId);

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
    }
}