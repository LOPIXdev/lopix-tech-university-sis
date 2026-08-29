using OBSbbs.Yeda.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace OBSbbs.Yeda.Core
{
    /// <summary>
    /// Seans bazli, RAM tabanli telemetri halka tamponu (ring buffer).
    /// Services/AiLogDispatcher.cs ile ayni ConcurrentQueue + FIFO desenini izler;
    /// uzerine seans izolasyonu ve bellek sizintisi korumasi ekler.
    /// Veritabani, disk veya EF ile hicbir iliskisi yoktur.
    /// Hicbir metodu exception firlatmaz — telemetri asla ana uygulamayi dusuremez.
    /// </summary>
    public static class TelemetryBuffer
    {
        /// <summary>Ayni anda bellekte tutulacak en fazla seans sayisi.</summary>
        private const int MaksimumSeansSayisi = 50;

        /// <summary>
        /// Kuyruk + son erisim zamanini birlikte tasiyan sarmalayici.
        /// GEREKCE: Ikinci bir ConcurrentDictionary&lt;string, DateTime&gt; yerine wrapper
        /// tercih edildi; cunku iki ayri sozlukte kuyruk ve zaman damgasi birbirinden
        /// bagimsiz eklenip silinebilir ve aralarinda yetim (orphan) kayit olusabilir.
        /// Tek sozluk + wrapper ile eklemesi de silmesi de tek atomik islemdir.
        /// </summary>
        private sealed class SeansKuyrugu
        {
            public readonly ConcurrentQueue<TelemetryEntry> Kuyruk =
                new ConcurrentQueue<TelemetryEntry>();

            /// <summary>Son erisim zamani (tick olarak; Interlocked ile guncellenir).</summary>
            private long _sonErisimTick = DateTime.UtcNow.Ticks;

            public long SonErisimTick
            {
                get { return System.Threading.Interlocked.Read(ref _sonErisimTick); }
            }

            public void Dokun()
            {
                System.Threading.Interlocked.Exchange(ref _sonErisimTick, DateTime.UtcNow.Ticks);
            }
        }

        private static readonly ConcurrentDictionary<string, SeansKuyrugu> _seanslar =
            new ConcurrentDictionary<string, SeansKuyrugu>(StringComparer.Ordinal);

        /// <summary>
        /// Bir telemetri kaydini ilgili seansin kuyruguna ekler.
        /// kayit veya kayit.SeansId null/bos ise sessizce cikar.
        /// </summary>
        public static void Ekle(TelemetryEntry kayit)
        {
            try
            {
                if (kayit == null || string.IsNullOrEmpty(kayit.SeansId))
                {
                    return;
                }

                SeansKuyrugu seans = _seanslar.GetOrAdd(kayit.SeansId, _ => new SeansKuyrugu());
                seans.Dokun();
                seans.Kuyruk.Enqueue(kayit);

                // FIFO: tampon boyutunu asan en eski kayitlari at.
                TelemetryEntry atilan;
                while (seans.Kuyruk.Count > YedaSabitler.TelemetryBufferBoyutu &&
                       seans.Kuyruk.TryDequeue(out atilan))
                {
                }

                BellekBudama();
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[YEDA] TelemetryBuffer.Ekle hatasi: " + ex.Message);
            }
        }

        /// <summary>
        /// Verilen seansin kayitlarini EN YENI USTTE olacak sekilde dondurur.
        /// Seans yoksa bos liste doner; asla null donmez.
        /// </summary>
        public static List<TelemetryEntry> Getir(string seansId)
        {
            try
            {
                if (string.IsNullOrEmpty(seansId))
                {
                    return new List<TelemetryEntry>();
                }

                SeansKuyrugu seans;
                if (!_seanslar.TryGetValue(seansId, out seans) || seans == null)
                {
                    return new List<TelemetryEntry>();
                }

                seans.Dokun();
                return seans.Kuyruk.Reverse().ToList();
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[YEDA] TelemetryBuffer.Getir hatasi: " + ex.Message);
                return new List<TelemetryEntry>();
            }
        }

        /// <summary>
        /// Mevcut YEDA oturumunun kayitlarini dondurur.
        /// Oturum kimligi yoksa bos liste doner.
        /// </summary>
        public static List<TelemetryEntry> MevcutSeansiGetir()
        {
            try
            {
                string id = YedaSeans.MevcutId();
                if (string.IsNullOrEmpty(id))
                {
                    return new List<TelemetryEntry>();
                }

                return Getir(id);
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[YEDA] TelemetryBuffer.MevcutSeansiGetir hatasi: " + ex.Message);
                return new List<TelemetryEntry>();
            }
        }

        /// <summary>Verilen seansin kuyrugunu sozlukten tamamen kaldirir.</summary>
        public static void Temizle(string seansId)
        {
            try
            {
                if (string.IsNullOrEmpty(seansId))
                {
                    return;
                }

                SeansKuyrugu atilan;
                _seanslar.TryRemove(seansId, out atilan);
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[YEDA] TelemetryBuffer.Temizle hatasi: " + ex.Message);
            }
        }

        /// <summary>Bellekte tutulan seans sayisi (teshis amacli).</summary>
        public static int SeansSayisi()
        {
            try
            {
                return _seanslar.Count;
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[YEDA] TelemetryBuffer.SeansSayisi hatasi: " + ex.Message);
                return 0;
            }
        }

        /// <summary>
        /// BELLEK SIZINTISI KORUMASI: seans sayisi sinirin uzerindeyse
        /// en uzun suredir dokunulmamis seanslari sozlukten atar.
        /// </summary>
        private static void BellekBudama()
        {
            if (_seanslar.Count <= MaksimumSeansSayisi)
            {
                return;
            }

            int atilacakSayi = _seanslar.Count - MaksimumSeansSayisi;

            List<string> enEskiler = _seanslar
                .ToArray()
                .OrderBy(p => p.Value == null ? 0L : p.Value.SonErisimTick)
                .Take(atilacakSayi)
                .Select(p => p.Key)
                .ToList();

            for (int i = 0; i < enEskiler.Count; i++)
            {
                SeansKuyrugu atilan;
                _seanslar.TryRemove(enEskiler[i], out atilan);
            }
        }
    }
}
