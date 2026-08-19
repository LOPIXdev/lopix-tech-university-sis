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
        public static void IslemYaz(object db, int? kullaniciId, string islemTuru, string aciklama, string ipAdresi)
        {
            // log4net üzerinden bilgi logu olarak yazar
            if (loglayici.IsInfoEnabled)
            {
                loglayici.Info($"[IP: {ipAdresi}] KullanıcıID: {kullaniciId} | Tür: {islemTuru} | Detay: {aciklama}");
            }
        }
        public static void IslemYaz(int kullaniciId, string islemTuru, string tabloAdi, int kayitId, string aciklama)
        {
            if (loglayici.IsInfoEnabled)
            {
                loglayici.Info($"KullanıcıID: {kullaniciId} | Tür: {islemTuru} | Tablo: {tabloAdi} | KayıtID: {kayitId} | Detay: {aciklama}");
            }
        }
    }
}