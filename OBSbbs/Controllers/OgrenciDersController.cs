using global::OBSbbs.Filters;
using global::OBSbbs.Helpers;
using global::OBSbbs.Models.ViewModels;
using global::OBSbbs.Ortak;
using global::OBSbbs.Services;
using global::OBSbbs.Models.Entity;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;

namespace OBSbbs.Controllers
{
    [RolYetki(RolTipi.Ogrenci)]
    public class OgrenciDersController : BaseController
    {
        private readonly DersSecimServisi _dersSecimServisi = new DersSecimServisi();
        private readonly KrediLimitiServisi _krediLimitiServisi = new KrediLimitiServisi();

        // 5.3.1: Ders Seçim Ekranını (Arayüzü) Getirir
        [HttpGet]
        public ActionResult Sec()
        {
            int ogrenciId = SessionHelper.OgrenciID;
            var sonuc = _dersSecimServisi.GetirSecilebilirDersler(ogrenciId);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new DersSecimViewModel());
            }

            return View(sonuc.Veri);
        }

        // 5.3.6: Toplu Kaydet Akışı
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult TopluSec(int[] seciliDersler)
        {
            if (seciliDersler == null || seciliDersler.Length == 0)
            {
                TempData["Uyari"] = "Lütfen kaydetmek için en az bir ders seçiniz.";
                return RedirectToAction("Sec");
            }

            int ogrenciId = SessionHelper.OgrenciID;
            int kullaniciId = SessionHelper.KullaniciID;

            int basariliSayisi = 0;
            var hatalar = new List<string>();

            // 5.3.6.2: Sunucu her ders için tek tek kural zincirini çalıştırır.
            foreach (var dersId in seciliDersler)
            {
                var secimSonucu = _dersSecimServisi.DersSec(ogrenciId, dersId, kullaniciId);
                if (secimSonucu.Basarili)
                {
                    basariliSayisi++;
                }
                else
                {
                    hatalar.Add(Ui.Message(secimSonucu.Mesaj));
                }
            }

            // 5.3.6.3 & 5.3.6.4: Kısmi başarı (partial success) raporlaması
            if (basariliSayisi > 0 && hatalar.Count == 0)
            {
                TempData["Basari"] = $"{basariliSayisi} adet ders başarıyla seçildi.";
            }
            else if (basariliSayisi > 0 && hatalar.Count > 0)
            {
                TempData["Uyari"] = Ui.Message($"{basariliSayisi} ders eklendi ancak bazı dersler eklenemedi: ") + string.Join(" • ", hatalar);
            }
            else if (basariliSayisi == 0 && hatalar.Count > 0)
            {
                TempData["Hata"] = Ui.Message("Hiçbir ders eklenemedi. ") + string.Join(" • ", hatalar);
            }

            return RedirectToAction("Sec");
        }

        // 5.4.1 - 5.4.4: Seçilen Dersler Ekranını Getirir
        [HttpGet]
        public ActionResult Secilenler()
        {
            int ogrenciId = SessionHelper.OgrenciID;
            var sonuc = _dersSecimServisi.GetirSecilenDersler(ogrenciId);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new SecilenDerslerViewModel());
            }

            return View(sonuc.Veri);
        }

        // 5.4.5: Ders Bırakma (Silme) İşlemi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Birak(int secimId)
        {
            int ogrenciId = SessionHelper.OgrenciID;
            int kullaniciId = SessionHelper.KullaniciID;

            var sonuc = _dersSecimServisi.DersBirak(secimId, ogrenciId, kullaniciId);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
            }
            else
            {
                TempData["Hata"] = sonuc.Mesaj;
            }

            return RedirectToAction("Secilenler");
        }

        // 7.2.1: Tekil Ders Seçimi (AJAX)
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult DersSecAjax(int dersId)
        {
            int ogrenciId = SessionHelper.OgrenciID;
            int kullaniciId = SessionHelper.KullaniciID;

            var sonuc = _dersSecimServisi.DersSec(ogrenciId, dersId, kullaniciId);

            // 7.2.6: İşlem sonrası sunucudaki güncel kredi ve kontenjanı hesaplayıp arayüze yolluyoruz
            int guncelKredi = 0;
            int guncelKontenjan = 0;

            // FXB7.4: EtkinLimit ve KademeAd — sayaç payda güncellemesi ve kademe rozeti için.
            // Mevcut alanların hiçbiri değiştirilmedi, sadece bu ikisi EKLENDİ.
            int etkinLimit = 0;
            string kademeAd = null;

            using (var db = new DersSecimDBEntities())
            {
                var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                if (aktifDonem != null)
                {
                    guncelKredi = _dersSecimServisi.KrediHesapla(ogrenciId, aktifDonem.DonemID, db);
                }
                var ders = db.Dersler.FirstOrDefault(d => d.DersID == dersId);
                if (ders != null) guncelKontenjan = ders.DoluKontenjan;

                var krediLimiti = _krediLimitiServisi.GetirOgrenciLimiti(ogrenciId, db);
                etkinLimit = krediLimiti.EtkinLimit;
                kademeAd = krediLimiti.KademeAd;
            }

            return Json(new { Basarili = sonuc.Basarili, Mesaj = Ui.Message(sonuc.Mesaj), DersID = dersId, GuncelKredi = guncelKredi, DoluKontenjan = guncelKontenjan, EtkinLimit = etkinLimit, KademeAd = kademeAd });
        }

        // 7.2.4: Toplu Ders Seçimi (AJAX)
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult TopluSecAjax(List<int> secilenDersler)
        {
            int ogrenciId = SessionHelper.OgrenciID;
            int kullaniciId = SessionHelper.KullaniciID;

            if (secilenDersler == null || !secilenDersler.Any())
                return Json(new { Basarili = false, Mesaj = Ui.Message("Lütfen en az bir ders seçin.") });

            var sonuclar = new List<object>();

            foreach (var dersId in secilenDersler)
            {
                var islem = _dersSecimServisi.DersSec(ogrenciId, dersId, kullaniciId);

                int guncelKontenjan = 0;
                using (var db = new DersSecimDBEntities())
                {
                    var d = db.Dersler.FirstOrDefault(x => x.DersID == dersId);
                    if (d != null) guncelKontenjan = d.DoluKontenjan;
                }

                sonuclar.Add(new { DersID = dersId, Basarili = islem.Basarili, Mesaj = Ui.Message(islem.Mesaj), DoluKontenjan = guncelKontenjan });
            }

            int guncelKredi = 0;
            using (var db = new DersSecimDBEntities())
            {
                var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                if (aktifDonem != null) guncelKredi = _dersSecimServisi.KrediHesapla(ogrenciId, aktifDonem.DonemID, db);
            }

            // FXB7.3: ToplamKredi artık sabit Ayarlar.MaksimumKredi değil, öğrencinin GNO
            // kademesine göre hesaplanan EtkinLimit'tir (Sec.cshtml'deki sayaçla tutarlı).
            // FXB7.4: EtkinLimit ve KademeAd — sayaç payda güncellemesi ve kademe rozeti için
            // AYRICA eklendi (ToplamKredi alanı ve diğer alanlar DEĞİŞMEDİ).
            KrediLimitiViewModel krediLimiti;
            using (var db = new DersSecimDBEntities())
            {
                krediLimiti = _krediLimitiServisi.GetirOgrenciLimiti(ogrenciId, db);
            }

            return Json(new { Basarili = true, Sonuclar = sonuclar, GuncelKredi = guncelKredi, ToplamKredi = krediLimiti.EtkinLimit, EtkinLimit = krediLimiti.EtkinLimit, KademeAd = krediLimiti.KademeAd });
        }

        // 7.4.5: Canlı Kontenjan Güncelleme (Stale Data Polling)
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult CanliVerileriGetir(List<int> dersIdListesi)
        {
            if (dersIdListesi == null || !dersIdListesi.Any()) return Json(new { Basarili = false });

            var kontenjanlar = new List<object>();
            using (var db = new DersSecimDBEntities())
            {
                var dersler = db.Dersler.Where(d => dersIdListesi.Contains(d.DersID)).Select(d => new { d.DersID, d.DoluKontenjan }).ToList();
                foreach (var d in dersler)
                {
                    kontenjanlar.Add(new { DersID = d.DersID, DoluKontenjan = d.DoluKontenjan });
                }
            }
            return Json(new { Basarili = true, Data = kontenjanlar });
        }
    }
}