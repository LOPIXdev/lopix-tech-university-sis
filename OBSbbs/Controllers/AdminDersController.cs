using OBSbbs.Filters;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;
using OBSbbs.Services;
using System;
using System.Collections.Generic;
using System.Web.Mvc;

namespace OBSbbs.Controllers
{
    [RolYetki(RolTipi.Admin)]
    public class AdminDersController : BaseController
    {
        private readonly DersServisi _dersServisi;

        public AdminDersController()
        {
            _dersServisi = new DersServisi();
        }

        // 4.6.5: Liste ve Filtreleme
        [HttpGet]
        public ActionResult Index()
        {
            var sonuc = _dersServisi.Listele(null, null, null, null, null, null);

            var filtreModel = new DersViewModel();
            _dersServisi.DoldurDropdownlar(filtreModel);

            ViewBag.Bolumler = filtreModel.BolumlerListesi;
            ViewBag.Donemler = filtreModel.DonemlerListesi;
            ViewBag.Ogretmenler = filtreModel.OgretmenlerListesi;

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
            }

            return View(sonuc.Veri ?? new List<DersViewModel>());
        }

        // 4.6.1 & 4.6.2: Ders Ekle (GET)
        [HttpGet]
        public ActionResult Ekle()
        {
            var model = new DersViewModel();
            _dersServisi.DoldurDropdownlar(model);
            return View(model);
        }

        // 4.6.1 & 4.6.2: Ders Ekle (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Ekle(DersViewModel model)
        {
            if (!ModelState.IsValid)
            {
                _dersServisi.DoldurDropdownlar(model);
                return View(model);
            }

            int islemYapanId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _dersServisi.Ekle(model, islemYapanId);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            TempData["Hata"] = sonuc.Mesaj;
            _dersServisi.DoldurDropdownlar(model);
            return View(model);
        }

        // 4.6.3: Ders Düzenle (GET)
        [HttpGet]
        public ActionResult Duzenle(int id)
        {
            var sonuc = _dersServisi.GetirById(id);
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            return View(sonuc.Veri);
        }

        // 4.6.3: Ders Düzenle (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Duzenle(DersViewModel model)
        {
            if (!ModelState.IsValid)
            {
                _dersServisi.DoldurDropdownlar(model);
                return View(model);
            }

            int islemYapanId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _dersServisi.Guncelle(model, islemYapanId);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            TempData["Hata"] = sonuc.Mesaj;
            _dersServisi.DoldurDropdownlar(model);
            return View(model);
        }

        // FXB3: Sınav Bileşenleri Tanımlama Ekranı (GET)
        [HttpGet]
        public ActionResult Sinavlar(int id)
        {
            var dersSonuc = _dersServisi.GetirById(id);
            if (!dersSonuc.Basarili)
            {
                TempData["Hata"] = dersSonuc.Mesaj;
                return RedirectToAction("Index");
            }

            var notServisi = new NotServisi();
            ViewBag.SinavTipleri = notServisi.SinavTipleriniGetir().Veri ?? new List<SinavTipiViewModel>();
            ViewBag.MevcutSinavlar = notServisi.DersSinavlariniGetir(id).Veri ?? new List<DersSinavViewModel>();

            return View(dersSonuc.Veri);
        }

        // FXB3: Sınav Bileşenlerini Kaydet (POST / AJAX)
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult SinavlariKaydet(int dersId, List<DersSinavViewModel> sinavlar)
        {
            int islemYapanId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _dersServisi.SinavlariKaydet(dersId, sinavlar, islemYapanId);
            return Json(new { Basarili = sonuc.Basarili, Mesaj = sonuc.Mesaj });
        }

        // 4.6.4: Pasife Al (Soft Delete / BR-11)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Pasiflestir(int id)
        {
            int islemYapanId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _dersServisi.Pasiflestir(id, islemYapanId);

            if (sonuc.Basarili) TempData["Basari"] = sonuc.Mesaj;
            else TempData["Hata"] = sonuc.Mesaj;

            return RedirectToAction("Index");
        }

        // Aktifleştir
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Aktiflestir(int id)
        {
            int islemYapanId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _dersServisi.Aktiflestir(id, islemYapanId);

            if (sonuc.Basarili) TempData["Basari"] = sonuc.Mesaj;
            else TempData["Hata"] = sonuc.Mesaj;

            return RedirectToAction("Index");
        }
    }
}