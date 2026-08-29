using System;
using System.Diagnostics;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace OBSbbs.Yeda.Core
{
    /// <summary>
    /// YEDA yuzeyinin (overlay) mevcut istekte gosterilip gosterilmeyecegine
    /// karar veren tek merkez.
    /// <para>
    /// DIKKAT: Bu sinifin metotlari ana projenin _Layout.cshtml dosyasindan
    /// cagrilir. Buradan firlayacak bir exception TUM SITEYI cokertir; bu
    /// yuzden tum govde try/catch ile sarilidir ve hata halinde her zaman
    /// <c>false</c> donulur (yuzey gorunmez, ana cekirdek calismaya devam eder).
    /// </para>
    /// </summary>
    public static class YedaGorunum
    {
        /// <summary>Yuzeyin bastirilmamasi gereken controller adi.</summary>
        private const string GatewayControllerAdi = "YedaGateway";

        /// <summary>
        /// Yuzey bu istekte basilsin mi?
        /// true donmesi icin: modul acik, kapi acik ve YEDA seansi baslamis
        /// olmali; ayrica istek AJAX olmamali ve Gateway sayfalarinda olunmamali.
        /// </summary>
        public static bool YuzeyGosterilsinMi()
        {
            try
            {
                HttpContext baglam = HttpContext.Current;
                if (baglam == null || baglam.Session == null)
                {
                    return false;
                }

                // (a) Modul kapaliysa YEDA yuzeyi hic var olmamis gibi davranir.
                if (!YedaAyar.Aktif)
                {
                    return false;
                }

                // (b) Kapi acilmamissa yuzey basilmaz.
                object kapiIsareti = baglam.Session[YedaSabitler.SessionKapiAnahtari];
                if (!(kapiIsareti is bool) || !(bool)kapiIsareti)
                {
                    return false;
                }

                // (c) Henuz bir YEDA seansi baslatilmadiysa izlenecek bir sey yoktur.
                if (string.IsNullOrEmpty(YedaSeans.MevcutId()))
                {
                    return false;
                }

                // (d) AJAX/partial render'a yuzey enjekte edilmez.
                if (AjaxMi(baglam))
                {
                    return false;
                }

                // (e) Gateway'in kendi sayfalarinda yuzey gosterilmez.
                if (GatewaydeMiyiz(baglam))
                {
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[YEDA] YedaGorunum.YuzeyGosterilsinMi hatasi: " + ex.Message);
                return false;
            }
        }

        // ---------------------------------------------------------------------
        // Yardimcilar
        // ---------------------------------------------------------------------

        /// <summary>
        /// Istek XMLHttpRequest mi? MVC'nin IsAjaxRequest uzantisi
        /// HttpRequestBase bekledigi icin istek sarmalanir.
        /// </summary>
        private static bool AjaxMi(HttpContext baglam)
        {
            if (baglam.Request == null)
            {
                return false;
            }

            return new HttpRequestWrapper(baglam.Request).IsAjaxRequest();
        }

        /// <summary>
        /// Gecerli istegin controller'i YedaGateway mi?
        /// Once istegin kendi RouteData'si okunur; yoksa (statik dosya, hata
        /// sayfasi vb.) route tablosundan cozulmeye calisilir, o da olmazsa false.
        /// </summary>
        private static bool GatewaydeMiyiz(HttpContext baglam)
        {
            RouteData rota = null;

            if (baglam.Request != null && baglam.Request.RequestContext != null)
            {
                rota = baglam.Request.RequestContext.RouteData;
            }

            if (rota == null)
            {
                rota = RouteTable.Routes.GetRouteData(new HttpContextWrapper(baglam));
            }

            if (rota == null || rota.Values == null)
            {
                return false;
            }

            object ham;
            if (!rota.Values.TryGetValue("controller", out ham) || ham == null)
            {
                return false;
            }

            return string.Equals(ham.ToString(), GatewayControllerAdi,
                                 StringComparison.OrdinalIgnoreCase);
        }
    }
}
