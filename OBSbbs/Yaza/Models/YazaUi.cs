using System.Globalization;

namespace OBSbbs.Yaza.Models
{
    public static class YazaUi
    {
        public static string Setting(string key, string title)
        {
            string fallback = string.IsNullOrWhiteSpace(title) ? key : title;
            return Ui.Language == "en" ? Ui.Code("Yaza.CatalogEnglish.", key, fallback) : fallback;
        }

        public static string Status(string code)
        {
            return string.IsNullOrWhiteSpace(code) ? "?" : Ui.Code("Yaza.Status.", code.Trim(), code);
        }

        public static string Risk(byte severity)
        {
            return Ui.Code("Yaza.Risk.", severity.ToString(CultureInfo.InvariantCulture), Ui.Text("Yaza.Risk.0"));
        }
    }
}
