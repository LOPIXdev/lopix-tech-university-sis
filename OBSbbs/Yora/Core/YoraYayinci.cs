using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Microsoft.AspNet.SignalR;
using OBSbbs.Yora.Hubs;

namespace OBSbbs.Yora.Core
{
    /// <summary>
    /// Sunucudan istemciye YORA olay yayininin TEK kapisi. TelemetryBuffer.cs'in
    /// ConcurrentQueue + FIFO desenini taklit eder; ustune batching zamanlayicisi
    /// ekler.
    /// <para>
    /// <see cref="Ekle"/> olayi RAM kuyruguna atar, ANINDA yayin YAPMAZ. Arka
    /// planda <see cref="YoraAyar.TickHz"/> frekansiyla calisan bir zamanlayici
    /// kuyrugu bosaltip TEK <c>Clients.Group(...)</c> cagrisiyla toplu paket
    /// gonderir. Olay basina bir Clients.All/Group cagrisi YASAKTIR (bkz.
    /// CLAUDE_YORA.md Bolum 7) — 500 eszamanli iscide bu tarayiciyi kilitler.
    /// </para>
    /// Hicbir metot exception sizdirmaz.
    /// </summary>
    public static class YoraYayinci
    {
        /// <summary>Kuyruga atilan tek bir olay.</summary>
        private sealed class OlayKaydi
        {
            public string OlayTipi;
            public object Veri;
            public DateTime ZamanUtc;
        }

        private static readonly ConcurrentQueue<OlayKaydi> _kuyruk = new ConcurrentQueue<OlayKaydi>();

        private static readonly object _kilit = new object();

        private static Timer _zamanlayici;

        private static bool _calisiyor;

        /// <summary>
        /// Bir olayi RAM kuyruguna ekler. Kuyruk <see cref="YoraSabitler.TelemetriTamponBoyutu"/>
        /// sinirini asarsa en eski kayit FIFO olarak atilir. ANINDA yayin YAPMAZ.
        /// </summary>
        public static void Ekle(string olayTipi, object veri)
        {
            try
            {
                if (string.IsNullOrEmpty(olayTipi))
                {
                    return;
                }

                _kuyruk.Enqueue(new OlayKaydi
                {
                    OlayTipi = olayTipi,
                    Veri = veri,
                    ZamanUtc = DateTime.UtcNow
                });

                OlayKaydi atilan;
                while (_kuyruk.Count > YoraSabitler.TelemetriTamponBoyutu && _kuyruk.TryDequeue(out atilan))
                {
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " YoraYayinci.Ekle hatasi: " + ex.Message);
            }
        }

        /// <summary>
        /// Arka plan zamanlayicisini <see cref="YoraAyar.TickHz"/> frekansiyla baslatir.
        /// Zaten calisiyorsa hicbir sey yapmaz (idempotent).
        /// </summary>
        public static void Baslat()
        {
            try
            {
                lock (_kilit)
                {
                    if (_calisiyor)
                    {
                        return;
                    }

                    int periyotMs = 1000 / Math.Max(1, YoraAyar.TickHz);
                    _zamanlayici = new Timer(TickCalistir, null, periyotMs, periyotMs);
                    _calisiyor = true;
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " YoraYayinci.Baslat hatasi: " + ex.Message);
            }
        }

        /// <summary>Arka plan zamanlayicisini durdurur ve duzgunce dispose eder.</summary>
        public static void Durdur()
        {
            try
            {
                lock (_kilit)
                {
                    if (_zamanlayici != null)
                    {
                        _zamanlayici.Dispose();
                        _zamanlayici = null;
                    }

                    _calisiyor = false;
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " YoraYayinci.Durdur hatasi: " + ex.Message);
            }
        }

        /// <summary>
        /// Kuyrugu bosaltir ve doluysa TEK toplu paket olarak operator grubuna
        /// yayinlar. Kuyruk bossa hicbir sey gondermez (bos tick'te trafik uretmez).
        /// </summary>
        private static void TickCalistir(object state)
        {
            try
            {
                if (_kuyruk.IsEmpty)
                {
                    return;
                }

                List<object> paket = new List<object>();
                OlayKaydi kayit;

                while (_kuyruk.TryDequeue(out kayit))
                {
                    paket.Add(new
                    {
                        olayTipi = kayit.OlayTipi,
                        veri = kayit.Veri,
                        zamanUtc = kayit.ZamanUtc
                    });
                }

                if (paket.Count == 0)
                {
                    return;
                }

                IHubContext baglam = GlobalHost.ConnectionManager.GetHubContext<YoraHub>();
                baglam.Clients.Group(YoraSabitler.GRUP_OPERATOR).topluPaket(paket);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " YoraYayinci.TickCalistir hatasi: " + ex.Message);
            }
        }
    }
}
