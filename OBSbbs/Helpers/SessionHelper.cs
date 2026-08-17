using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace OBSbbs.Helpers
{
    public static class SessionHelper
    {
        // Anahtarları sabit tanımlıyoruz ki harf hatası yapmayalım. Yapıcı metot const hatırla: 
        private const string KEY_KULLANICI_ID = "KullaniciID";
        private const string KEY_ROL_ID = "RolID";
        private const string KEY_AD_SOYAD = "AdSoyad";
        private const string KEY_OGRENCI_ID = "OgrenciID";
        private const string KEY_OGRETMEN_ID = "OgretmenID";
        private const string KEY_AKTIF_DONEM_ID = "AktifDonemID";
        private const string KEY_ROL = "Rol";

        public static int KullaniciID
        {
            get
            {   //if parametrleri eğitimde detaylı eklendi.
                if (HttpContext.Current.Session[KEY_KULLANICI_ID] != null)
                {
                    return Convert.ToInt32(HttpContext.Current.Session[KEY_KULLANICI_ID]);
                }
                return 0; // Oturum açılmamışsa veya boşsa 0 döner
            }
            set
            {
                HttpContext.Current.Session[KEY_KULLANICI_ID] = value;
            }
        }

        public static int RolID
        {
            get
            {
                if (HttpContext.Current.Session[KEY_ROL_ID] != null)
                {
                    return Convert.ToInt32(HttpContext.Current.Session[KEY_ROL_ID]);
                }
                return 0;
            }
            set
            {
                HttpContext.Current.Session[KEY_ROL_ID] = value;
            }
        }

        public static string Rol
        {
            get
            {
                if (HttpContext.Current.Session[KEY_ROL] != null)
                {
                    return HttpContext.Current.Session[KEY_ROL].ToString();
                }
                return string.Empty;
            }
            set
            {
                HttpContext.Current.Session[KEY_ROL] = value;
            }
        }

        public static string AdSoyad
        {
            get
            {
                if (HttpContext.Current.Session[KEY_AD_SOYAD] != null)
                {
                    return HttpContext.Current.Session[KEY_AD_SOYAD].ToString();
                }
                return string.Empty;
            }
            set
            {
                HttpContext.Current.Session[KEY_AD_SOYAD] = value;
            }
        }

        public static int OgrenciID
        {
            get
            {
                if (HttpContext.Current.Session[KEY_OGRENCI_ID] != null)
                {
                    return Convert.ToInt32(HttpContext.Current.Session[KEY_OGRENCI_ID]);
                }
                return 0;
            }
            set
            {
                HttpContext.Current.Session[KEY_OGRENCI_ID] = value;
            }
        }

        public static int OgretmenID
        {
            get
            {
                if (HttpContext.Current.Session[KEY_OGRETMEN_ID] != null)
                {
                    return Convert.ToInt32(HttpContext.Current.Session[KEY_OGRETMEN_ID]);
                }
                return 0;
            }
            set
            {
                HttpContext.Current.Session[KEY_OGRETMEN_ID] = value;
            }
        }

        public static int AktifDonemID
        {
            get
            {
                if (HttpContext.Current.Session[KEY_AKTIF_DONEM_ID] != null)
                {
                    return Convert.ToInt32(HttpContext.Current.Session[KEY_AKTIF_DONEM_ID]);
                }
                return 0;
            }
            set
            {
                HttpContext.Current.Session[KEY_AKTIF_DONEM_ID] = value;
            }
        }

        // Çıkış yapıldığında oturumu sıfırlayan yardımcı metot
        public static void OturumuKapat()
        {
            if (HttpContext.Current.Session != null)
            {
                HttpContext.Current.Session.Clear();
                HttpContext.Current.Session.Abandon();
            }
        }
    }
}