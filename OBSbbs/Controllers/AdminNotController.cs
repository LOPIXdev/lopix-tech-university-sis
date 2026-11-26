using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using OBSbbs.Filters;
using OBSbbs.Helpers;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;
using OBSbbs.Services;

namespace OBSbbs.Controllers
{
    // FXB — Admin Not Yönetimi: mühür açma / yeniden hesaplama / dönem geneli GNO
    // kurtarma ekranı. SADECE Admin — öğretim görevlisi (kendi dersi dahil) giremez;
    // bu bilinçli olarak NotGirisController'daki IDOR kontrolünden (öğretmen kendi
    // dersine erişebilir) DAHA KATIDIR. Controller'da LINQ/iş kuralı yoktur; liste
    // için OgretmenServisi.GetirDerslerim admin rolüyle çağrılır (o metot admin'e
    // tüm dersleri döndürür), yazma işlemleri NotServisi/GnoServisi'ndedir.
    [RolYetki(RolTipi.Admin)]
    public class AdminNotController : BaseController
    {
        private readonly OgretmenServisi _ogretmenServisi = new OgretmenServisi();
        private readonly NotServisi _notServisi = new NotServisi();
        private readonly GnoServisi _gnoServisi = new GnoServisi();
        private readonly DonemServisi _donemServisi = new DonemServisi();

        [HttpGet]
        public ActionResult Index(int? donemId, string durum)
        {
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
            ViewBag.SeciliDurum = durum;

            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _ogretmenServisi.GetirDerslerim(kullaniciId, rolId, seciliDonemId);

            var liste = (sonuc.Basarili && sonuc.Veri != null)
                ? sonuc.Veri
                : new List<NotGirisDersViewModel>();

            if (!sonuc.Basarili)
                TempData["Hata"] = sonuc.Mesaj;

            // Durum filtresi VIEW'a taşınmadan burada uygulanır (Controller'da LINQ
            // yasağı iş kuralı/hesaplama içindir; salt filtreleme burada istisna
            // değil — servis zaten tüm iş kuralını DurumEtiketi/MuhurluMu ile
            // hesaplayıp döndürmüştür, biz sadece onun sonucunu süzüyoruz).
            if (!string.IsNullOrEmpty(durum))
            {
                if (durum == "muhurlu")
                    liste = liste.Where(d => d.MuhurluMu).ToList();
                else if (durum == "muhursuz")
                    liste = liste.Where(d => !d.MuhurluMu).ToList();
            }

            return View(liste);
        }

        // Mühür açar (geri dönülemez şekilde geri dönülemez olan mührü kaldırır).
        // Gerekçe zorunluluğu ve rol kapısı NotServisi.MuhruAc içindedir ([BR-28]/[BR-29]).
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult MuhruAc(int dersId, string gerekce)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _notServisi.MuhruAc(dersId, gerekce, kullaniciId, rolId);

            return Json(new { Basarili = sonuc.Basarili, Mesaj = Ui.Message(sonuc.Mesaj) });
        }

        // Mühürlü bir dersin hesaplanmış alanlarını (Notlar tablosuna dokunmadan)
        // tazeler; mühür durumu değişmez. Sonrasında etkilenen öğrencilerin GNO'sunu
        // günceller (ayrı transaction — hata mühür/hesap sonucunu geçersiz kılmaz).
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult YenidenHesapla(int dersId)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _notServisi.YenidenHesapla(dersId, kullaniciId, rolId);

            return Json(new { Basarili = sonuc.Basarili, Mesaj = Ui.Message(sonuc.Mesaj) });
        }

        // Dönem genelinde, sonucu olan tüm öğrencilerin GNO/ANO'sunu yeniden hesaplar.
        // GEREKÇE: mühürleme sırasında GNO adımı ayrı transaction'da başarısız
        // olabilir (bkz. NotServisi.DersiMuhurle → MuhurSonrasiGnoGuncelle); bu
        // buton o durumun kurtarma yoludur. Uzun sürebilir, senkron çalışır.
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult TopluGnoHesapla(int donemId)
        {
            int kullaniciId = SessionHelper.KullaniciID;

            var sonuc = _gnoServisi.TopluHesapla(donemId, kullaniciId);

            return Json(new { Basarili = sonuc.Basarili, Mesaj = Ui.Message(sonuc.Mesaj) });
        }
    }
}
