using System;
using System.Web;
using OBSbbs.Models.Entity;
using OBSbbs.Ortak;

namespace OBSbbs.Helpers
{
    /// <summary>
    /// ADR 2.8 — Denetim (Audit) Loglama Merkezi.
    /// Faz 5 ve 6 boyunca tüm işlem kayıtları bu sınıf üzerinden geçecektir.
    /// Şimdilik LogHelper.Islem'e yönlendirir; Faz 8'de IslemLoglari tablosuna bağlanacaktır.
    /// </summary>
    public static class DenetimHelper
    {
        /// <summary>
        /// Context parametreli sürüm (Aynı transaction içinde commit edilmek üzere).
        /// </summary>
        public static void Yaz(
            DersSecimDBEntities db,
            int kullaniciId,
            IslemTipi tip,
            string tabloAdi = null,
            int? kayitId = null,
            string aciklama = null,
            string eski = null,
            string yeni = null)
        {
            try
            {
                // Faz 8'de buraya db.IslemLoglari.Add(...) eklenecek.
                LogHelper.Islem($"[DENETİM] Tip={tip} | Kullanıcı={kullaniciId} | Tablo={tabloAdi} | KayıtID={kayitId} | IP={IpAdresi()} — {aciklama}");
            }
            catch (Exception ex)
            {
                // Denetim kaydı hatası ana akışı kesmez, loglanır.
                LogHelper.Hata($"Denetim kaydı oluşturulamadı. Tip: {tip}, Kullanıcı: {kullaniciId}", ex);
            }
        }

        /// <summary>
        /// Bağımsız işlemler (Giriş/Çıkış gibi transaction dışı durumlar) için çağrı.
        /// </summary>
        public static void YazBagimsiz(int kullaniciId, IslemTipi tip, string aciklama)
        {
            try
            {
                LogHelper.Islem($"[DENETİM-BAĞIMSIZ] Tip={tip} | Kullanıcı={kullaniciId} | IP={IpAdresi()} — {aciklama}");
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"Bağımsız denetim kaydı oluşturulamadı. Tip: {tip}", ex);
            }
        }

        private static string IpAdresi() =>
            HttpContext.Current?.Request?.UserHostAddress ?? "127.0.0.1";
    }
}