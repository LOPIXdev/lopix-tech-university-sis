using OBSbbs.Filtreler;
using OBSbbs.Helpers;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;
using OBSbbs.Services;
using System.Collections.Generic;
using System.Web.Mvc;

namespace OBSbbs.Controllers
{
    [RolYetki(RolTipi.Ogrenci)]
    public class OgrenciDersController : BaseController
    {
        private readonly DersSecimServisi _dersSecimServisi = new DersSecimServisi();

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
                    hatalar.Add(secimSonucu.Mesaj);
                }
            }

            // 5.3.6.3 & 5.3.6.4: Kısmi başarı (partial success) raporlaması
            if (basariliSayisi > 0 && hatalar.Count == 0)
            {
                TempData["Basari"] = $"{basariliSayisi} adet ders başarıyla seçildi.";
            }
            else if (basariliSayisi > 0 && hatalar.Count > 0)
            {
                TempData["Uyari"] = $"<strong>{basariliSayisi} ders eklendi ancak bazı dersler eklenemedi:</strong><br/>" + string.Join("<br/>", hatalar);
            }
            else if (basariliSayisi == 0 && hatalar.Count > 0)
            {
                TempData["Hata"] = "<strong>Hiçbir ders eklenemedi:</strong><br/>" + string.Join("<br/>", hatalar);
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
    }
}