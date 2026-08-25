using OBSbbs.Filters;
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
        public ActionResult Index()
        {
            var formModel = new OgrenciViewModel();
            _ogrenciServisi.DoldurDropdownlar(formModel);
            ViewBag.BolumlerListesi = formModel.BolumlerListesi;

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

            var sonuc = _ogrenciServisi.Listele(null, null, null, null, null);
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new List<OgrenciViewModel>());
            }

            return View(sonuc.Veri ?? new List<OgrenciViewModel>());
        }

        // Yeni Öğrenci Ekleme Formu (DÜZELTİLDİ: NullReference Hatası Giderildi)
        [HttpGet]
        public ActionResult Ekle()
        {
            var model = new OgrenciViewModel();

            // Dropdownları doldur (Bölümler listesi yüklenir)
            _ogrenciServisi.DoldurDropdownlar(model, null);

            // İlk bölüm varsa, onun danışmanlarını peşin yükle
            if (model.BolumlerListesi != null && model.BolumlerListesi.Any())
            {
                int ilkBolumId = Convert.ToInt32(model.BolumlerListesi.First().Value);
                model.BolumID = ilkBolumId;
                model.DanismanlarListesi = _ogrenciServisi.DanismanlariGetirByBolumId(ilkBolumId);
            }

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

        // 7.4.4: Form gönderilmeden önce Öğrenci Numarası benzersizlik kontrolü (AJAX)
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult OgrenciNoBenzersizMi(string ogrenciNo, int? haricTutulacakOgrenciId)
        {
            if (string.IsNullOrWhiteSpace(ogrenciNo)) return Json(new { Musait = false });

            using (var db = new Models.Entity.DersSecimDBEntities())
            {
                // Verilen numara veritabanında var mı? (Kendi ID'si hariç - Düzenleme ekranı için)
                bool kullaniliyor = db.Ogrenciler.Any(o => o.OgrenciNo == ogrenciNo && o.OgrenciID != (haricTutulacakOgrenciId ?? 0));
                return Json(new { Musait = !kullaniliyor });
            }
        }

        // 7.4.3: Sayfa yenilenmeden Öğrenci Pasifleştirme (AJAX)
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult PasiflestirAjax(int ogrenciId)
        {
            using (var db = new Models.Entity.DersSecimDBEntities())
            {
                var ogr = db.Ogrenciler.Include("Kullanicilar").FirstOrDefault(o => o.OgrenciID == ogrenciId);
                if (ogr == null) return Json(new { Basarili = false, Mesaj = "Öğrenci bulunamadı." });

                if (ogr.AktifMi == false) return Json(new { Basarili = false, Mesaj = "Öğrenci zaten pasif durumda." });

                ogr.AktifMi = false;
                if (ogr.Kullanicilar != null) ogr.Kullanicilar.AktifMi = false;

                db.SaveChanges();

                Helpers.DenetimHelper.YazBagimsiz(Helpers.SessionHelper.KullaniciID, Ortak.IslemTipi.Pasiflestir, $"Öğrenci (ID:{ogrenciId}, No:{ogr.OgrenciNo}) pasifleştirildi.");

                return Json(new { Basarili = true, Mesaj = "Öğrenci başarıyla pasifleştirildi." });
            }
        }
    }
}