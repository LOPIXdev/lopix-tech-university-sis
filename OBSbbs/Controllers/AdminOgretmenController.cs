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
    public class AdminOgretmenController : BaseController
    {
        private readonly OgretmenServisi _ogretmenServisi = new OgretmenServisi();

        // 1. Öğretmen Listesi
        [HttpGet]
                public ActionResult Index()
        {
            // Sunucudan tüm liste çekilir (filtreleme ve sayaçlar tek kaynaktan beslenir)
            var sonuc = _ogretmenServisi.Listele(null);
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new List<OgretmenViewModel>());
            }

            var liste = sonuc.Veri ?? new List<OgretmenViewModel>();
            ViewBag.ToplamSayisi = liste.Count;
            ViewBag.AktifSayisi = liste.Count(o => o.AktifMi);
            ViewBag.PasifSayisi = liste.Count(o => !o.AktifMi);

            // En üste sabitlenecek test öğretmen kodları
            var sabitlenecekKodlar = new List<string>
{
    "OG10001",
    "OG10008",
    "OG10075",
    "OG10009",
    "OG10060",
    "OG10079",
    "OG10002"
    // Yeni eklemek istediklerini buraya ekle
};

            var siraliListe = liste
                .OrderBy(x => {
                    int index = sabitlenecekKodlar.IndexOf(x.SicilNo?.ToString());
                    return index == -1 ? int.MaxValue : index; // Listede olanlar kendi sırasına (0, 1, 2..), olmayanlar en sona
                })
                .ToList();

            return View(siraliListe);
        }

        // 2. Yeni Öğretmen Ekle Formu
        [HttpGet]
        public ActionResult Ekle()
        {
            var model = new OgretmenViewModel();
            _ogretmenServisi.DoldurDropdownlar(model);
            return View(model);
        }

        // 3. 4.4.2: Yeni Öğretmen Kaydet
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Ekle(OgretmenViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Parola))
            {
                ModelState.AddModelError("Parola", Ui.Message("Yeni öğretmen kaydında parola zorunludur."));
            }

            BaglamaHatasiTurkcelestir("BolumID", "Lütfen bir bölüm seçiniz.");

            if (!ModelState.IsValid)
            {
                _ogretmenServisi.DoldurDropdownlar(model);
                return View(model);
            }

            int islemYapanId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _ogretmenServisi.Ekle(model, islemYapanId);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            TempData["Hata"] = sonuc.Mesaj;
            _ogretmenServisi.DoldurDropdownlar(model);
            return View(model);
        }

        // Canlı (AJAX) müsaitlik kontrolleri — Ekle/Düzenle formu.
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult SicilNoMusaitMi(string sicilNo, int? haricId)
        {
            var s = _ogretmenServisi.SicilNoMusaitMi(sicilNo, haricId);
            return Json(new { Kontrol = s.Basarili, Musait = s.Basarili && s.Veri, Mesaj = Ui.Message(s.Mesaj) });
        }

        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult EpostaMusaitMi(string eposta, int? haricId)
        {
            var s = _ogretmenServisi.EpostaMusaitMi(eposta, haricId);
            return Json(new { Kontrol = s.Basarili, Musait = s.Basarili && s.Veri, Mesaj = Ui.Message(s.Mesaj) });
        }

        // 4. Öğretmen Düzenle Formu (4.4.3)
        [HttpGet]
        public ActionResult Duzenle(int id)
        {
            var sonuc = _ogretmenServisi.GetirById(id);
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            // E-posta alanını formda gösterirken uzantıyı kırpıp yalnızca kullanıcı adını veriyoruz
            // (kayıt anında "@ydcu.edu.tr" serviste yeniden eklenir).
            var model = sonuc.Veri;
            if (!string.IsNullOrEmpty(model.Eposta) && model.Eposta.Contains("@"))
            {
                model.Eposta = model.Eposta.Split('@')[0];
            }

            return View(model);
        }

        // 5. 4.4.3: Öğretmen Güncelle (Parola boşsa değiştirilmez)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Duzenle(OgretmenViewModel model)
        {
            // Düzenleme anında parola boş bırakılabilir (ModelState Parola hatasını temizle)
            if (string.IsNullOrWhiteSpace(model.Parola))
            {
                ModelState.Remove("Parola");
            }

            BaglamaHatasiTurkcelestir("BolumID", "Lütfen bir bölüm seçiniz.");

            if (!ModelState.IsValid)
            {
                _ogretmenServisi.DoldurDropdownlar(model);
                return View(model);
            }

            int islemYapanId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _ogretmenServisi.Guncelle(model, islemYapanId);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            TempData["Hata"] = sonuc.Mesaj;
            _ogretmenServisi.DoldurDropdownlar(model);
            return View(model);
        }

        // 6. 4.4.5: Detay Ekranı
        [HttpGet]
        public ActionResult Detay(int id)
        {
            var sonuc = _ogretmenServisi.GetirDetay(id);
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            return View(sonuc.Veri);
        }

        // 7. 4.4.4: BR-11 Devir Kuralı ile Pasifleştirme
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Pasiflestir(int id)
        {
            int islemYapanId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _ogretmenServisi.Pasiflestir(id, islemYapanId);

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

        // 8. Öğretmeni Yeniden Aktifleştir
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Aktiflestir(int id)
        {
            int islemYapanId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _ogretmenServisi.Aktiflestir(id, islemYapanId);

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