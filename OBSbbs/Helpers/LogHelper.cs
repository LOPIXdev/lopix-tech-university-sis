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

        private static readonly ILog _logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        // standart işlemler için (ders seçti vs) detaylar eğitimde
        public static void Islem(string msg)
        {
            if (loglayici.IsInfoEnabled)
            {
                loglayici.Info(msg);
            }
        }

        // try-catch içine düşen patlamalar için. Detayları nerede biliyorsun.
        public static void Hata(string mesaj, Exception ex = null)
        {
            // O anki HTTP bağlamından verileri çek
            var context = HttpContext.Current;
            if (context != null)
            {
                log4net.ThreadContext.Properties["IPAdresi"] = context.Request.UserHostAddress;
                log4net.ThreadContext.Properties["Url"] = context.Request.Url.ToString();

                // SessionHelper'dan KullaniciID çekilebilir
                int kullaniciId = SessionHelper.KullaniciID;
                if (kullaniciId > 0)
                {
                    log4net.ThreadContext.Properties["KullaniciID"] = kullaniciId;
                }
                else
                {
                    log4net.ThreadContext.Properties.Remove("KullaniciID");
                }
            }

            if (ex == null)
                _logger.Error(mesaj);
            else
                _logger.Error(mesaj, ex);
        }

        public static void Bilgi(string mesaj)
        {
            _logger.Info(mesaj);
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