using System.Web.Mvc;

namespace OBSbbs.Yaza.Core
{
    /// <summary>
    /// YAZA view'ları ana projenin <c>~/Views/</c> ağacında değil, <c>~/Yaza/Views/</c>
    /// altında durur. Varsayılan <see cref="RazorViewEngine"/> oraya bakmadığı için
    /// bu motor devreye girer.
    /// <para>
    /// <c>YazaBootstrap.Baslat()</c> içinde <c>ViewEngines.Engines.Insert(0, ...)</c>
    /// ile en başa eklenir. Mevcut motorlar <b>Clear()</b> EDİLMEZ; yalnızca öncelik
    /// kazanır ve kendi klasörünü çözemezse zincir normal şekilde devam eder.
    /// </para>
    /// </summary>
    public class YazaViewEngine : RazorViewEngine
    {
        public YazaViewEngine()
        {
            string[] yollar =
            {
                "~/Yaza/Views/{1}/{0}.cshtml",
                "~/Yaza/Views/Shared/{0}.cshtml"
            };

            ViewLocationFormats = yollar;
            PartialViewLocationFormats = yollar;

            // Alan (area) bazlı istekler de aynı klasöre düşsün.
            AreaViewLocationFormats = yollar;
            AreaPartialViewLocationFormats = yollar;
        }
    }
}
