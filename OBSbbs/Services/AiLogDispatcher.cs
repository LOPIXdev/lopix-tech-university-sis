using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace OBSbbs.Services
{
    public static class AiLogDispatcher
    {
        // Thread-safe bir kuyruk (Aynı anda birden fazla kişi işlem yapsa da çökmez)
        private static readonly ConcurrentQueue<object> _logBuffer = new ConcurrentQueue<object>();
        private const int MaxBufferSize = 10; // Sadece son 10 olayı bellekte tutar

        public static void EnqueueLog(int? kullaniciId, string islemTipi, string aciklama, string jsonContext)
        {
            var logEntry = new
            {
                Tarih = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                KullaniciID = kullaniciId,
                IslemTipi = islemTipi,
                Aciklama = aciklama,
                Context = jsonContext
            };

            _logBuffer.Enqueue(logEntry);

            // Kuyruktaki eleman sayısı 10'u geçerse en eskisini at (FIFO)
            while (_logBuffer.Count > MaxBufferSize)
            {
                _logBuffer.TryDequeue(out _);
            }
        }

        public static List<object> GetRecentLogsForAi()
        {
            // AI analiz butonuna basıldığında bu liste dönecek
            return _logBuffer.ToList();
        }
    }
}