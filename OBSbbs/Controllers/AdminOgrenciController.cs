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
    public class AdminOgrenciController : BaseController
    {
        private readonly OgrenciServisi _ogrenciServisi = new OgrenciServisi();
        private readonly OBSbbs.Services.OnayServisi _onayServisi = new OBSbbs.Services.OnayServisi();

        // 4.5.3: AJAX ile Bölüme Göre Danışman Getiren JSON Uç Noktası
        [HttpGet]
        public JsonResult DanismanlariGetir(int bolumId)
        {
            try
            {
                var liste = _ogrenciServisi.DanismanlariGetirByBolumId(bolumId);
                return Json(liste, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"AdminOgrenci.DanismanlariGetir(BolumID={bolumId}) sırasında hata oluştu.", ex);
                return Json(new List<SelectListItem>(), JsonRequestBehavior.AllowGet);
            }
        }

        // 1. Öğrenci Listesi, Filtreleme ve Sayfalama (4.5.6 & 4.5.7)
        [HttpGet]
        public ActionResult Index(string ogrenciNo = null, string adSoyad = null, int? bolumId = null, int? danismanId = null, bool? sadeceAktifler = null, int sayfa = 1)
        {
            const int sayfaBoyutu = 20;
            if (sayfa < 1) sayfa = 1;

            // Arama formundaki Dropdown'ları doldurmak için geçici model
            var formModel = new OgrenciViewModel();
            _ogrenciServisi.DoldurDropdownlar(formModel);
            ViewBag.BolumlerListesi = formModel.BolumlerListesi;

            // Tüm danışmanları getiren liste
            using (var db = new OBSbbs.Models.Entity.DersSecimDBEntities())
            {
                ViewBag.DanismanlarListesi = db.Ogretmenler
                    .Where(o => o.AktifMi == true)
                    .Select(o => new SelectListItem
                    {
                        Value = o.OgretmenID.ToString(),
                        Text = o.Unvan + " " + o.Kullanicilar.Ad + " " + o.Kullanicilar.Soyad
                    }).ToList();
            }

            // Arama kriterlerini view'da ve sayfalama linklerinde tutmak için ViewBag aktarımı
            ViewBag.SeciliOgrenciNo = ogrenciNo;
            ViewBag.SeciliAdSoyad = adSoyad;
            ViewBag.SeciliBolum = bolumId;
            ViewBag.SeciliDanisman = danismanId;
            ViewBag.SadeceAktifler = sadeceAktifler;

            var sonuc = _ogrenciServisi.Listele(ogrenciNo, adSoyad, bolumId, danismanId, sadeceAktifler);
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new List<OgrenciViewModel>());
            }

            var tumListe = sonuc.Veri ?? new List<OgrenciViewModel>();
            int toplamKayit = tumListe.Count;
            int toplamSayfa = (int)Math.Ceiling((double)toplamKayit / sayfaBoyutu);
            if (toplamSayfa == 0) toplamSayfa = 1;
            if (sayfa > toplamSayfa) sayfa = toplamSayfa;

            var sayfalanmisListe = tumListe
                .Skip((sayfa - 1) * sayfaBoyutu)
                .Take(sayfaBoyutu)
                .ToList();

            ViewBag.MevcutSayfa = sayfa;
            ViewBag.ToplamSayfa = toplamSayfa;
            ViewBag.ToplamKayit = toplamKayit;
            ViewBag.SayfaBoyutu = sayfaBoyutu;

            return View(sayfalanmisListe);
        }

        // Yeni Öğrenci Ekleme Formu
        [HttpGet]
        public ActionResult Ekle()
        {
            var model = new OgrenciViewModel();
            _ogrenciServisi.DoldurDropdownlar(model);
            return View(model);
        }
        // 4.5.8: Düzenleme Ekranı (GET)
        [HttpGet]
        public ActionResult Duzenle(int id)
        {
            var sonuc = _ogrenciServisi.GetirById(id);
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            var model = sonuc.Veri;

            // E-posta alanını formda gösterirken uzantıyı kırparak sadece kullanıcı adını veriyoruz
            if (!string.IsNullOrEmpty(model.Eposta) && model.Eposta.Contains("@"))
            {
                model.Eposta = model.Eposta.Split('@')[0];
            }

            _ogrenciServisi.DoldurDropdownlar(model, model.BolumID);
            return View(model);
        }

        // 4.5.8: Düzenleme İşlemi (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Duzenle(OgrenciViewModel model)
        {
            // Düzenleme işleminde parola zorunlu değildir, boşsa eskisini korur
            ModelState.Remove("Parola");

            if (model.DanismanID <= 0)
            {
                ModelState.AddModelError("DanismanID", "Lütfen bir danışman seçiniz.");
            }

            if (!ModelState.IsValid)
            {
                _ogrenciServisi.DoldurDropdownlar(model, model.BolumID > 0 ? (int?)model.BolumID : null);
                return View(model);
            }

            int islemYapanId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _ogrenciServisi.Guncelle(model, islemYapanId);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            TempData["Hata"] = sonuc.Mesaj;
            _ogrenciServisi.DoldurDropdownlar(model, model.BolumID > 0 ? (int?)model.BolumID : null);
            return View(model);
        }

        // 4.5.5: Detay Ekranı
        [HttpGet]
        public ActionResult Detay(int id)
        {
            var sonuc = _ogrenciServisi.GetirDetay(id);
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            return View(sonuc.Veri);
        }

        // 4.5.4: Soft-Delete (Geçmiş Korunarak Pasifleştirme)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Pasiflestir(int id)
        {
            int islemYapanId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _ogrenciServisi.Pasiflestir(id, islemYapanId);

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

        // 4.5.4.5: Geri Al (Aktifleştir)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Aktiflestir(int id)
        {
            int islemYapanId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _ogrenciServisi.Aktiflestir(id, islemYapanId);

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

        // Yeni Öğrenci Kaydet
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Ekle(OgrenciViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Parola))
            {
                ModelState.AddModelError("Parola", "Yeni öğrenci kaydında parola zorunludur.");
            }

            if (model.DanismanID <= 0)
            {
                ModelState.AddModelError("DanismanID", "Lütfen bir danışman seçiniz.");
            }

            if (!ModelState.IsValid)
            {
                _ogrenciServisi.DoldurDropdownlar(model, model.BolumID > 0 ? (int?)model.BolumID : null);
                return View(model);
            }

            int islemYapanId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _ogrenciServisi.Ekle(model, islemYapanId);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            TempData["Hata"] = sonuc.Mesaj;
            _ogrenciServisi.DoldurDropdownlar(model, model.BolumID > 0 ? (int?)model.BolumID : null);
            return View(model);
        }

        [HttpGet]
        public ActionResult OnayPaneli(int ogrenciId)
        {
            var sonuc = _onayServisi.GetirOnayPaneli(ogrenciId, SessionHelper.KullaniciID, SessionHelper.RolID);
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }
            // DİKKAT: Öğretmen ile birebir aynı arayüzü render ediyoruz (Kod tekrarını önledik)
            return View("~/Views/Ogretmen/OnayPaneli.cshtml", sonuc.Veri);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DersOnayla(int secimId, int ogrenciId)
        {
            var sonuc = _onayServisi.DersOnayla(secimId, SessionHelper.KullaniciID, SessionHelper.RolID);
            if (sonuc.Basarili) TempData["Basari"] = sonuc.Mesaj; else TempData["Hata"] = sonuc.Mesaj;
            return RedirectToAction("OnayPaneli", new { ogrenciId = ogrenciId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DersReddet(int secimId, int ogrenciId, string redNedeni)
        {
            var sonuc = _onayServisi.DersReddet(secimId, redNedeni, SessionHelper.KullaniciID, SessionHelper.RolID);
            if (sonuc.Basarili) TempData["Basari"] = sonuc.Mesaj; else TempData["Hata"] = sonuc.Mesaj;
            return RedirectToAction("OnayPaneli", new { ogrenciId = ogrenciId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult TopluOnayla(int ogrenciId)
        {
            var sonuc = _onayServisi.TopluOnayla(ogrenciId, SessionHelper.KullaniciID, SessionHelper.RolID);
            if (sonuc.Basarili) TempData["Basari"] = sonuc.Mesaj; else TempData["Hata"] = sonuc.Mesaj;
            return RedirectToAction("OnayPaneli", new { ogrenciId = ogrenciId });
        }
    }
}