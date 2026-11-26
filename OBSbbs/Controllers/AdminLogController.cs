using OBSbbs.Filters;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;
using OBSbbs.Services;
using System;
using System.Web.Mvc;

namespace OBSbbs.Controllers
{
    // FXB 8.3: Sistem Kayıtları (Denetim Logu) ekranı.
    //
    // SADECE Admin. Bu ekran tüm kullanıcıların işlem geçmişini gösterdiği için
    // öğretim görevlisine bile açılmaz. Ekran tamamen SALT OKUNURDUR.
    // Controller'da LINQ / iş kuralı yoktur; her şey DenetimLogServisi'ndedir.
    [RolYetki(RolTipi.Admin)]
    public class AdminLogController : BaseController
    {
        private readonly DenetimLogServisi _denetimLogServisi = new DenetimLogServisi();

        [HttpGet]
        public ActionResult Index(string islemTipi, int? kullaniciId, string tabloAdi,
                                  DateTime? baslangic, DateTime? bitis, string arama, int sayfa = 1)
        {
            var sonuc = _denetimLogServisi.Listele(islemTipi, kullaniciId, tabloAdi,
                                                   baslangic, bitis, arama, sayfa, 50);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new DenetimLogListeViewModel());
            }

            return View(sonuc.Veri);
        }

        // Modal içeriği bu action'dan çekilir. FXB kuralı gereği istemci tarafında
        // ham $.ajax yasak olduğundan App.ajaxGonder (POST) kullanılır; bu yüzden
        // action POST + AjaxValidateAntiForgeryToken'dır.
        // EskiDeger / YeniDeger alanları HAM (işlenmemiş) JSON olarak döndürülür;
        // güvenli gösterim (escape) view/JS tarafının sorumluluğundadır.
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult Detay(int id)
        {
            var sonuc = _denetimLogServisi.Getir(id);
            if (!sonuc.Basarili)
                return Json(new { Basarili = false, Mesaj = Ui.Message(sonuc.Mesaj) });

            var s = sonuc.Veri;
            return Json(new
            {
                Basarili = true,
                LogID = s.LogID,
                IslemTarihi = s.IslemTarihi.ToString("dd.MM.yyyy HH:mm:ss"),
                KullaniciAdSoyad = s.KullaniciAdSoyad,
                KullaniciID = s.KullaniciID,
                IslemTipi = s.IslemTipi,
                TabloAdi = s.TabloAdi,
                KayitID = s.KayitID,
                Aciklama = s.Aciklama,
                EskiDeger = s.EskiDeger,
                YeniDeger = s.YeniDeger
            });
        }
    }
}
