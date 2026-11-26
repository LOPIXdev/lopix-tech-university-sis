using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using OBSbbs.Helpers;
using OBSbbs.Ortak;

namespace OBSbbs.Filters
{
    /// <summary>
    /// Controller veya Action seviyesinde Rol Tabanlı Erişim Denetimi (RBAC) sağlar.
    /// Kullanım Örneği: [RolYetki(RolTipi.Admin, RolTipi.OgretimGorevlisi)]
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public class RolYetkiAttribute : AuthorizeAttribute
    {
        private readonly RolTipi[] _izinVerilenRoller;

        public RolYetkiAttribute(params RolTipi[] roller)
        {
            _izinVerilenRoller = roller;
        }

        public override void OnAuthorization(AuthorizationContext filterContext)
        {
            if (filterContext == null)
                throw new ArgumentNullException(nameof(filterContext));

            // [AllowAnonymous] tanımlanmış action'ları es geç
            if (filterContext.ActionDescriptor.IsDefined(typeof(AllowAnonymousAttribute), inherit: true) ||
                filterContext.ActionDescriptor.ControllerDescriptor.IsDefined(typeof(AllowAnonymousAttribute), inherit: true))
            {
                return;
            }

            var httpContext = filterContext.HttpContext;

            // 1. Oturum kontrolü (SessionHelper üzerinden)
            if (!SessionHelper.OturumAcikMi || SessionHelper.RolID == 0)
            {
                filterContext.Result = new RedirectToRouteResult(
                    new RouteValueDictionary
                    {
                        { "controller", "Hesap" },
                        { "action", "Giris" }
                    });
                return;
            }

            int kullaniciRolId = SessionHelper.RolID;
            int kullaniciId = SessionHelper.KullaniciID;

            // 2. Kullanıcının rolü izin verilen roller dizisinde var mı kontrol et
            bool yetkiliMi = _izinVerilenRoller.Any(rol => (int)rol == kullaniciRolId);

            if (!yetkiliMi)
            {
                // Yetkisiz Erişim Olayını GÜVENLİK İHLALİ Olarak Logla
                string istenenUrl = httpContext.Request.RawUrl;
                string ipAdresi = httpContext.Request.UserHostAddress;
                string aciklama = $"YETKİSİZ ERİŞİM DENEMESİ! Kullanıcı Rolü: {(RolTipi)kullaniciRolId}, Talep Edilen Adres: {istenenUrl}";

                LogHelper.IslemYaz(null, kullaniciId, "GÜVENLİK_UYARISI", aciklama, ipAdresi);

                // 3. İstek AJAX mı, normal sayfa yüklemesi mi?
                if (httpContext.Request.IsAjaxRequest())
                {
                    // AJAX ise: 403 Forbidden + JSON mesajı
                    httpContext.Response.StatusCode = 403;
                    httpContext.Response.TrySkipIisCustomErrors = true;

                    filterContext.Result = new JsonResult
                    {
                        Data = new
                        {
                            yetkisiz = true,
                            hata = Ui.Message("Bu işlem için yetkiniz bulunmamaktadır.")
                        },
                        JsonRequestBehavior = JsonRequestBehavior.AllowGet
                    };
                }
                else
                {
                    // Normal sayfa ise: Hata/YetkisizErisim sayfasına yönlendir
                    filterContext.Result = new RedirectToRouteResult(
                        new RouteValueDictionary
                        {
                            { "controller", "Hata" },
                            { "action", "YetkisizErisim" }
                        });
                }
            }
        }
    }
}