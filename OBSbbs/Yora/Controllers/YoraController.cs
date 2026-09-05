using System.Web.Mvc;
using OBSbbs.Filters;
using OBSbbs.Ortak;
using OBSbbs.Yeda.Filters;
using OBSbbs.Yora.Core;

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
    /// </summary>
    [RolYetki(RolTipi.Admin)]
    [TelemetriDisi]
    public class YoraController : Controller
    {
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

        [HttpGet]
        public ActionResult Tohumla()
        {
            var servis = new OBSbbs.Yora.Services.YoraTohumServisi();
            var sonuc = servis.Tohumla(new OBSbbs.Yora.Models.YoraTohumAyari());
            return Json(sonuc, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public ActionResult Temizle()
        {
            var servis = new OBSbbs.Yora.Services.YoraTohumServisi();
            var sonuc = servis.Temizle();
            return Json(sonuc, JsonRequestBehavior.AllowGet);
        }
    }

}
