using OBSbbs.Yeda.Core;
using System;
using System.Diagnostics;
using System.Web.Mvc;
using System.Web.Routing;

namespace OBSbbs.Yeda.Filters
{
    /// <summary>
    /// YEDA okuyucu panelinin demo sifre kapisi.
    /// Uzerine konuldugu controller/action, Session'da kapi acik isareti
    /// bulunmadan calistirilmaz.
    /// <para>
    /// Modul kapaliyken (<see cref="YedaAyar.Aktif"/> false) 403 degil 404 doner.
    /// GEREKCE: 403 "burada bir sey var ama giremiyorsun" bilgisini sizdirir;
    /// kapali sidecar'in yuzeyi hic var olmamis gibi davranmalidir.
    /// </para>
    /// <para>
    /// Bu bir DEMO kapisidir, gercek bir yetkilendirme siniri DEGILDIR.
    /// </para>
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method,
                    AllowMultiple = false, Inherited = true)]
    public class YedaKapiAttribute : ActionFilterAttribute
    {
        /// <summary>
        /// Istek action'a girmeden once kapi durumunu denetler.
        /// Tum govde try/catch ile sarilidir; beklenmedik bir hata olursa
        /// GUVENLI TARAFA duser (istegi gecirmez, kapiya yonlendirir).
        /// </summary>
        public override void OnActionExecuting(ActionExecutingContext ctx)
        {
            try
            {
                if (ctx == null)
                {
                    return;
                }

                // 1) Modul kapali: yuzey hic yokmus gibi davran.
                if (!YedaAyar.Aktif)
                {
                    ctx.Result = new HttpNotFoundResult();
                    return;
                }

                // 2) Session hic yok (session state kapali / arka plan istegi):
                //    kapi durumu bilinemez, guvenli tarafa dusup kapiya yolla.
                if (ctx.HttpContext == null || ctx.HttpContext.Session == null)
                {
                    ctx.Result = KapiyaYonlendir(ctx);
                    return;
                }

                // 3) Kapi acik mi?
                object isaret = ctx.HttpContext.Session[YedaSabitler.SessionKapiAnahtari];
                bool acik = (isaret is bool) && (bool)isaret;

                if (acik)
                {
                    return; // Gecerli: istege devam.
                }

                // 4) Kapi kapali. AJAX ise HTML login sayfasi DONDURULMEZ.
                //    GEREKCE: polling yapan istemci HTML'i JSON diye ayristirinca
                //    sessiz bir parse hatasi alir; 401 + JSON acik sinyaldir.
                if (AjaxMi(ctx))
                {
                    ctx.Result = KapiKapaliJson(ctx);
                    return;
                }

                ctx.Result = KapiyaYonlendir(ctx);
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[YEDA] YedaKapiAttribute hatasi: " + ex.Message);

                // Guvenli taraf: sifre dogrulanamadiysa asla gecirme.
                try
                {
                    if (ctx != null)
                    {
                        ctx.Result = KapiyaYonlendir(ctx);
                    }
                }
                catch (Exception icErr)
                {
                    Trace.WriteLine("[YEDA] YedaKapiAttribute yonlendirme hatasi: " + icErr.Message);
                }
            }
        }

        // ---------------------------------------------------------------------
        // Yardimcilar
        // ---------------------------------------------------------------------

        /// <summary>
        /// Istek XMLHttpRequest mi? HttpContext/Request yoksa false doner.
        /// </summary>
        private static bool AjaxMi(ActionExecutingContext ctx)
        {
            if (ctx.HttpContext == null || ctx.HttpContext.Request == null)
            {
                return false;
            }

            return ctx.HttpContext.Request.IsAjaxRequest();
        }

        /// <summary>
        /// AJAX istekleri icin 401 + { kapiKapali = true } yaniti.
        /// </summary>
        private static ActionResult KapiKapaliJson(ActionExecutingContext ctx)
        {
            if (ctx.HttpContext != null && ctx.HttpContext.Response != null)
            {
                ctx.HttpContext.Response.StatusCode = 401;
                // Forms Authentication'in 401'i login sayfasina cevirmesini engelle.
                ctx.HttpContext.Response.SuppressFormsAuthenticationRedirect = true;
                ctx.HttpContext.Response.TrySkipIisCustomErrors = true;
            }

            return new JsonResult
            {
                Data = new { kapiKapali = true },
                JsonRequestBehavior = JsonRequestBehavior.AllowGet
            };
        }

        /// <summary>
        /// Kapi sayfasina yonlendirir; mevcut adresi ?donus= ile tasir.
        /// Donus adresi yalnizca yerel (local) oldugunda eklenir.
        /// </summary>
        private static ActionResult KapiyaYonlendir(ActionExecutingContext ctx)
        {
            string donus = MevcutAdres(ctx);

            RouteValueDictionary degerler = new RouteValueDictionary();
            degerler["controller"] = "YedaGateway";
            degerler["action"] = "Kapi";

            if (!string.IsNullOrEmpty(donus))
            {
                degerler["donus"] = donus;
            }

            return new RedirectToRouteResult(degerler);
        }

        /// <summary>
        /// Yonlendirme sonrasi geri donulecek yerel adres; bulunamazsa null.
        /// </summary>
        private static string MevcutAdres(ActionExecutingContext ctx)
        {
            try
            {
                if (ctx.HttpContext == null || ctx.HttpContext.Request == null)
                {
                    return null;
                }

                return ctx.HttpContext.Request.Url == null
                    ? null
                    : ctx.HttpContext.Request.Url.PathAndQuery;
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[YEDA] YedaKapiAttribute adres okuma hatasi: " + ex.Message);
                return null;
            }
        }
    }
}
