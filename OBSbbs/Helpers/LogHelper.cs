using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using log4net;

namespace OBSbbs.Helpers
{
    public static class LogHelper
    {
        // log4net motorunu buraya bağladık, tek yerden çalışacak. Genel olarak log4net hazır metotlardır detaylar eğitimde.
        private static readonly ILog loglayici = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        // log klasör yolunu buraya alırız belki sonra lazım olur. Şimdilik geçici ekledik asıl yazılacak yer burdan karar verilmeyecek.
        static string kntLogYolu = "C:/loglar";

        // standart işlemler için (ders seçti vs) detaylar eğitimde
        public static void Islem(string msg)
        {
            if (loglayici.IsInfoEnabled)
            {
                loglayici.Info(msg);
            }
        }

        // try-catch içine düşen patlamalar için. Detayları nerede biliyorsun.
        public static void Hata(string msg, Exception ex = null)
        {
            if (loglayici.IsErrorEnabled)
            {
                if (ex != null)
                {
                    // hatanın detayını da (satır numarası vs) basıyoruz
                    loglayici.Error(msg, ex);
                }
                else
                {
                    loglayici.Error(msg);
                }
            }
        }

        // şüpheli yetkisiz giriş denemeleri falan. Eğitime bak.
        public static void Uyari(string msg)
        {
            if (loglayici.IsWarnEnabled)
            {
                loglayici.Warn(msg);
            }
        }
    }
}