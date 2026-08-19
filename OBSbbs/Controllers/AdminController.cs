using System.Web.Mvc;
using OBSbbs.Filtreler;
using OBSbbs.Helpers;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;
using OBSbbs.Services;

namespace OBSbbs.Controllers
{
    [RolYetki(RolTipi.Admin)]
    public class AdminController : BaseController
    {
        private readonly AdminServisi _adminServisi = new AdminServisi();

        [HttpGet]
        public ActionResult Index()
        {
            var sonuc = _adminServisi.GetirDashboardOzet();
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new AdminDashboardViewModel());
            }

            return View(sonuc.Veri);
        }
    }
}