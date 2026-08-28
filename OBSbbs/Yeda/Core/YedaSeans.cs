using System;
using System.Web;
using System.Web.SessionState;

namespace OBSbbs.Yeda.Core
{
    /// <summary>
    /// YEDA sidecar modulunun kendi oturum (session) yonetimi.
    /// Ana OBS'nin gercek oturumundan bagimsizdir; yalnizca kendi
    /// anahtarlarini okur/yazar/siler. Ana projenin SessionHelper.cs
    /// sinifina dokunmaz ve onu kullanmaz.
    /// </summary>
    public static class YedaSeans
    {
        /// <summary>
        /// Mevcut YEDA oturum kimligini dondurur.
        /// HttpContext/Session yoksa veya deger yoksa null doner; kendiliginden uretmez.
        /// </summary>
        public static string MevcutId()
        {
            HttpSessionState oturum = OturumAl();
            if (oturum == null)
            {
                return null;
            }

            return oturum[YedaSabitler.SessionAnahtari] as string;
        }

        /// <summary>
        /// Yeni bir YEDA oturumu baslatir: 12 karakterlik id uretir,
        /// id ve simule rolu Session'a yazar, id'yi dondurur.
        /// Session yoksa null doner (patlamaz).
        /// </summary>
        public static string YeniBaslat(string simuleRol)
        {
            HttpSessionState oturum = OturumAl();
            if (oturum == null)
            {
                return null;
            }

            string id = Guid.NewGuid().ToString("N").Substring(0, 12);
            oturum[YedaSabitler.SessionAnahtari] = id;
            oturum[YedaSabitler.SessionRolAnahtari] = simuleRol;
            return id;
        }

        /// <summary>
        /// Session'daki simule rolu dondurur; yoksa null.
        /// </summary>
        public static string MevcutRol()
        {
            HttpSessionState oturum = OturumAl();
            if (oturum == null)
            {
                return null;
            }

            return oturum[YedaSabitler.SessionRolAnahtari] as string;
        }

        /// <summary>
        /// Yalnizca YEDA'ya ait Session anahtarlarini temizler.
        /// DIKKAT: Session.Abandon() cagrilmaz — ana OBS'nin gercek oturumu dusurulmez.
        /// </summary>
        public static void Bitir()
        {
            HttpSessionState oturum = OturumAl();
            if (oturum == null)
            {
                return;
            }

            oturum.Remove(YedaSabitler.SessionAnahtari);
            oturum.Remove(YedaSabitler.SessionRolAnahtari);
        }

        /// <summary>
        /// Gecerli HTTP baglamindaki Session'i guvenli sekilde alir.
        /// HttpContext.Current null (background thread) veya Session state kapali
        /// ise null doner; asla exception firlatmaz.
        /// </summary>
        private static HttpSessionState OturumAl()
        {
            HttpContext baglam = HttpContext.Current;
            if (baglam == null)
            {
                return null;
            }

            return baglam.Session;
        }
    }
}
