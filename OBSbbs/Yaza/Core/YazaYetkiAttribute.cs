using System.Web.Mvc;
using OBSbbs.Ortak;

namespace OBSbbs.Yaza.Core
{
    /// <summary>
    /// YAZA konsolunun "kapı geçildi mi" denetimi. <see cref="YazaGuvenlik"/> parola
    /// kapısından başarıyla geçen oturumlara <c>Session[SESSION_YETKI] = true</c>
    /// yazılır; bu attribute onu ve ana sistemdeki admin oturumunu birlikte kontrol
    /// eder.
    /// <para>
    /// <c>YazaGatewayController.Giris</c> ve <c>.GirisYap</c> DIŞINDAKİ tüm YAZA
    /// action'larında kullanılır.
    /// </para>
    /// </summary>
    public class YazaYetkiAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            var httpContext = filterContext.HttpContext;

            bool kapiGecildi =
                httpContext != null &&
                httpContext.Session != null &&
                httpContext.Session[YazaSabitler.SESSION_YETKI] is bool b && b;

            int rolId = 0;
            object rolHam = httpContext?.Session?[Sabitler.SESSION_ROL_ID];
            if (rolHam != null)
            {
                int.TryParse(rolHam.ToString(), out rolId);
            }

            bool adminMi = rolId == (int)RolTipi.Admin;

            if (kapiGecildi && adminMi)
            {
                return;
            }

            if (httpContext != null && httpContext.Request.IsAjaxRequest())
            {
                httpContext.Response.StatusCode = 403;
                httpContext.Response.TrySkipIisCustomErrors = true;

                filterContext.Result = new JsonResult
                {
                    Data = new
                    {
                        yetkisiz = true,
                        yonlendirUrl = YazaSabitler.PANEL_YOLU
                    },
                    JsonRequestBehavior = JsonRequestBehavior.AllowGet
                };
            }
            else
            {
                filterContext.Result = new RedirectResult(YazaSabitler.PANEL_YOLU);
            }
        }
    }
}
