using OBSbbs.Filtreler;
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

            return View(sonuc.Veri);
        }
    }
}