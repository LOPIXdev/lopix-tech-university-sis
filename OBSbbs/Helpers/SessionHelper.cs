using System;
using System.Web;
using OBSbbs.Ortak;

namespace OBSbbs.Helpers
{
    public static class SessionHelper
    {
        // Tüm anahtarlar tek merkezden (Sabitler.cs) okunur
        private static object Oku(string key) => HttpContext.Current?.Session?[key];

        public static int KullaniciID => Convert.ToInt32(Oku(Sabitler.SESSION_KULLANICI_ID) ?? 0);
        public static int RolID => Convert.ToInt32(Oku(Sabitler.SESSION_ROL_ID) ?? 0);

        // BUL-21: Rol artık string değil, RolID üzerinden doğrudan Enum döner
        public static RolTipi Rol => (RolTipi)RolID;

        public static string AdSoyad => Oku(Sabitler.SESSION_AD_SOYAD)?.ToString() ?? string.Empty;
        public static int OgrenciID => Convert.ToInt32(Oku(Sabitler.SESSION_OGRENCI_ID) ?? 0);
        public static int OgretmenID => Convert.ToInt32(Oku(Sabitler.SESSION_OGRETMEN_ID) ?? 0);
        public static int BolumID => Convert.ToInt32(Oku(Sabitler.SESSION_BOLUM_ID) ?? 0);
        public static int AktifDonemID => Convert.ToInt32(Oku(Sabitler.SESSION_AKTIF_DONEM) ?? 0);

        public static int? DanismanID
        {
            get
            {
                var val = Oku(Sabitler.SESSION_DANISMAN_ID);
                return val == null ? (int?)null : Convert.ToInt32(val);
            }
        }

        // Yetki ve Durum Kontrolleri
        public static bool OturumAcikMi => KullaniciID > 0;
        public static bool AdminMi => Rol == RolTipi.Admin;
        public static bool OgrenciMi => Rol == RolTipi.Ogrenci;
        public static bool OgretmenMi => Rol == RolTipi.OgretimGorevlisi;

        // Çıkış Yardımcısı
        public static void OturumuKapat()
        {
            if (HttpContext.Current?.Session != null)
            {
                HttpContext.Current.Session.Clear();
                HttpContext.Current.Session.Abandon();
            }
        }
    }
}