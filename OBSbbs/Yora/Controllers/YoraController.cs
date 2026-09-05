using OBSbbs.Filters;
using OBSbbs.Helpers;
using OBSbbs.Ortak;
using OBSbbs.Yeda.Filters;
using OBSbbs.Yora.Core;
using OBSbbs.Yora.Services;
using System;
using System.Linq;
using System.Web.Mvc;

namespace OBSbbs.Yora.Controllers
{
    /// <summary>
    /// YORA operator/teshis ekranlarinin controller'i.
    /// <para>
    /// [TelemetriDisi] GEREKCESI: YORA ekranlari saniyede onlarca istek
    /// uretecek (ping, test yayini, ileride canli telemetri polling'i); bu
    /// istekler YEDA'nin telemetri tamponunu doldurup okuyucu panelinin
    /// baglamini bozar. Bu yuzden bu controller YEDA telemetrisinden tamamen
    /// muaftir.
    /// </para>
    /// <para>
    /// Bu controller'da LINQ ve is kurali YOKTUR — hepsi <see cref="YoraKosuServisi"/>'ne
    /// delege edilir (CLAUDE.md FFB gorevi gerekcesi).
    /// </para>
    /// </summary>
    [RolYetki(RolTipi.Admin)]
    [TelemetriDisi]
    public class YoraController : Controller
    {
        private readonly YoraKosuServisi _kosuServisi = new YoraKosuServisi();

        /// <summary>YORA SignalR teshis ekrani. Kendi minimal layout'unu kullanir.</summary>
        [HttpGet]
        public ActionResult Teshis()
        {
            if (!YoraAyar.Aktif)
            {
                return HttpNotFound();
            }

            ViewBag.GrupOperator = YoraSabitler.GRUP_OPERATOR;
            return View("~/Yora/Views/Yora/Teshis.cshtml");
        }

        /// <summary>Yeni bir simulasyon kosusu baslatir.</summary>
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult Baslat(string senaryoAdi)
        {
            if (!YoraAyar.Aktif)
            {
                return Json(SonucModel.HataSonuc("YORA modulu kapali."));
            }

            var sonuc = _kosuServisi.KosuBaslat(SessionHelper.KullaniciID, senaryoAdi);
            return Json(sonuc);
        }

        /// <summary>Calisan kosuyu durdurur (golge veriyi silmez).</summary>
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult Durdur()
        {
            if (!YoraAyar.Aktif)
            {
                return Json(SonucModel.HataSonuc("YORA modulu kapali."));
            }

            var sonuc = _kosuServisi.KosuDurdur();
            return Json(sonuc);
        }

        /// <summary>Sovun "tek tik" duzenlemesi: kosuyu durdurur, kapanis ozetini alir ve golge dunyayi tamamen siler.</summary>
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult GeriAl()
        {
            if (!YoraAyar.Aktif)
            {
                return Json(SonucModel.HataSonuc("YORA modulu kapali."));
            }

            var sonuc = _kosuServisi.SistemiEskiHalineDondur(SessionHelper.KullaniciID);
            return Json(sonuc);
        }

        /// <summary>Gercek tablolara dokunulmadigini kanitlayan salt-okuma raporu.</summary>
        [HttpGet]
        public JsonResult Dogrulama()
        {
            if (!YoraAyar.Aktif)
            {
                return Json(SonucModel.HataSonuc("YORA modulu kapali."), JsonRequestBehavior.AllowGet);
            }

            var sonuc = _kosuServisi.DogrulamaRaporu();
            return Json(sonuc, JsonRequestBehavior.AllowGet);
        }


    }
}
