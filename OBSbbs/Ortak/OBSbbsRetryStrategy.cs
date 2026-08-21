using System;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using OBSbbs.Helpers;

namespace OBSbbs.Ortak
{
    /// <summary>
    /// ADR 2.11 — Transient Fault Handling.
    /// Deadlock (1205) ve zaman aşımı (-2) gibi geçici SQL hatalarında işlemi 3 kez tekrar dener.
    /// </summary>
    public class OBSbbsRetryStrategy : DbExecutionStrategy
    {
        public OBSbbsRetryStrategy()
            : base(maxRetryCount: 3, maxDelay: TimeSpan.FromSeconds(5)) { }

        protected override bool ShouldRetryOn(Exception ex)
        {
            var sqlEx = ex as SqlException ?? ex?.InnerException as SqlException;
            if (sqlEx == null) return false;

            foreach (SqlError hata in sqlEx.Errors)
            {
                switch (hata.Number)
                {
                    case 1205:   // Deadlock kurbanı
                    case -2:     // Sorgu zaman aşımı
                    case 1204:   // Kilit kaynağı tükendi
                    case 233:    // Bağlantı zorla kapatıldı
                    case 10053:  // Aktarım katmanı hatası
                    case 10054:  // Bağlantı sıfırlandı
                    case 10060:  // Ağ zaman aşımı
                    case 64:     // Bağlantı kurulamadı
                    case 4060:   // Veritabanı açılamadı
                        LogHelper.Uyari($"[RETRY] Geçici SQL hatası yakalandı (No: {hata.Number}). İşlem tekrar denenecek.");
                        return true;
                }
            }
            return false;
        }
    }
}