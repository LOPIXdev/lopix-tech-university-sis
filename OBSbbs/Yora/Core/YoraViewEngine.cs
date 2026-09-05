using System.Web.Mvc;

namespace OBSbbs.Yora.Core
{
    /// <summary>
    /// YORA view'lari ana projenin <c>~/Views/</c> agacinda degil,
    /// <c>~/Yora/Views/</c> altinda durur. Varsayilan <see cref="RazorViewEngine"/>
    /// oraya bakmadigi icin bu motor devreye girer.
    /// <para>
    /// <c>YoraBootstrap.Baslat()</c> icinde <c>ViewEngines.Engines.Insert(0, ...)</c>
    /// ile en basa eklenir. Mevcut motorlar <b>Clear()</b> EDILMEZ; yalnizca
    /// oncelik kazanir ve kendi klasorunu cozemezse zincir normal sekilde devam eder.
    /// </para>
    /// </summary>
    public class YoraViewEngine : RazorViewEngine
    {
        public YoraViewEngine()
        {
            string[] yollar =
            {
                "~/Yora/Views/{1}/{0}.cshtml",
                "~/Yora/Views/Shared/{0}.cshtml"
            };

            ViewLocationFormats = yollar;
            PartialViewLocationFormats = yollar;

            // Alan (area) bazli istekler de ayni klasore dussun.
            AreaViewLocationFormats = yollar;
            AreaPartialViewLocationFormats = yollar;
        }
    }
}
