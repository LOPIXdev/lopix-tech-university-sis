using OBSbbs.Filters;
using OBSbbs.Helpers;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;
using OBSbbs.Services;
using System.Web.Mvc;

namespace OBSbbs.Controllers
{
    [RolYetki(RolTipi.Ogrenci)]
    public class OgrenciController : BaseController
    {
        private readonly OgrenciServisi _ogrenciServisi = new OgrenciServisi();
        private readonly GnoServisi _gnoServisi = new GnoServisi();
        private readonly TranskriptServisi _transkriptServisi = new TranskriptServisi();
        private readonly KrediLimitiServisi _krediLimitiServisi = new KrediLimitiServisi();

        [HttpGet]
        public ActionResult Index()
        {
            int ogrenciId = SessionHelper.OgrenciID;

            var sonuc = _ogrenciServisi.GetirDashboardOzet(ogrenciId);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new OgrenciDashboardViewModel());
            }

            // FXB — Akademik Durum kartı için GNO/AKTS eklemesi (salt okuma, hesaplama yapmaz).
            // Kayıt yoksa GuncelGno null kalır; "0.00" ile karıştırılmaz.
            var akademikDurum = _gnoServisi.GetirAkademikDurum(ogrenciId);
            if (akademikDurum.Basarili && akademikDurum.Veri != null)
            {
                sonuc.Veri.GuncelGno = akademikDurum.Veri.GuncelGno;
                sonuc.Veri.ToplamKazanilanAkts = akademikDurum.Veri.ToplamKazanilanAkts;
            }

            // FXB7.4 — Akademik Durum kartında kredi limiti/kademe göstermek için ek okuma.
            // GuncelGno ile AYNI desen: salt-okunur, dashboard'un ana akışına dokunmaz.
            var krediLimitiSonuc = _krediLimitiServisi.GetirOgrenciLimitiKendi(SessionHelper.KullaniciID);
            if (krediLimitiSonuc.Basarili && krediLimitiSonuc.Veri != null)
            {
                sonuc.Veri.KrediLimiti = krediLimitiSonuc.Veri;
            }

            return View(sonuc.Veri);
        }

        // FXB — Öğrencinin kendi notlarını gördüğü ekran. Dönem seçici için notu
        // olan dönemlerin listesi GetirTranskript'ten türetilir (yalnızca mühürlü
        // notu olan dönemler döner).
        [HttpGet]
        public ActionResult Notlarim(int? donemId)
        {
            int kullaniciId = SessionHelper.KullaniciID;

            var sonuc = _transkriptServisi.GetirDonemNotlari(kullaniciId, donemId);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new DonemNotlariViewModel { HicNotYok = true });
            }

            var transkriptSonuc = _transkriptServisi.GetirTranskript(kullaniciId);
            var donemSecenekleri = transkriptSonuc.Basarili
                ? transkriptSonuc.Veri.Donemler
                : new System.Collections.Generic.List<DonemNotlariViewModel>();

            ViewBag.DonemSecenekleri = new SelectList(donemSecenekleri, "DonemID", "GosterimAdi", sonuc.Veri.DonemID);

            return View(sonuc.Veri);
        }

        // Ders detay modalının içeriği. FXB kuralı gereği ham $.ajax yasak olduğundan
        // App.ajaxGonder (POST) kullanılır; bu yüzden action POST + AjaxValidateAntiForgeryToken'dır
        // (bkz. AdminLogController.Detay ile aynı desen).
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult DersDetay(int secimId)
        {
            int kullaniciId = SessionHelper.KullaniciID;

            var sonuc = _transkriptServisi.GetirDersDetayi(kullaniciId, secimId);

            if (!sonuc.Basarili)
                return Json(new { Basarili = false, Mesaj = sonuc.Mesaj });

            var satir = sonuc.Veri.Dersler.Count > 0 ? sonuc.Veri.Dersler[0] : null;
            if (satir == null)
                return Json(new { Basarili = false, Mesaj = "Ders detayı bulunamadı." });

            return Json(new
            {
                Basarili = true,
                DersKodu = satir.DersKodu,
                DersAd = satir.DersAd,
                Harf = satir.Harf,
                HamBasariNotu = satir.HamBasariNotu,
                MuhurTarihi = satir.MuhurTarihi.HasValue ? satir.MuhurTarihi.Value.ToString("dd.MM.yyyy HH:mm") : null,
                SinavPuanlari = satir.SinavPuanlari
            });
        }

        // Tam transkript ekranı. View sonraki adımda yazılacaktır; bu adımda yalnızca
        // action + servis çağrısı eklenir.
        [HttpGet]
        public ActionResult Transkript()
        {
            int kullaniciId = SessionHelper.KullaniciID;

            var sonuc = _transkriptServisi.GetirTranskript(kullaniciId);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new TranskriptViewModel { HicNotYok = true });
            }

            return View(sonuc.Veri);
        }
    }
}
