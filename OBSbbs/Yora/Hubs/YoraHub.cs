using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.AspNet.SignalR;
using Microsoft.AspNet.SignalR.Hubs;
using OBSbbs.Yora.Core;

namespace OBSbbs.Yora.Hubs
{
    /// <summary>
    /// YORA'nin TEK SignalR hub'i. Bu adimda hub DURUMSUZDUR: sayac, sozluk
    /// veya baglanti listesi TUTMAZ; grup uyeligi SignalR'in kendi altyapisina
    /// birakilir.
    /// <para>
    /// Hicbir public metot exception sizdirmaz; istemci kopsa da sunucu
    /// tarafi kosu (ileride) bagimsiz calismaya devam eder.
    /// </para>
    /// </summary>
    [HubName("yoraHub")]
    public class YoraHub : Hub
    {
        /// <summary>
        /// Cagiran istemciyi verilen SignalR grubuna katar. Grup adi
        /// <see cref="YoraSabitler.GRUP_OPERATOR"/> veya
        /// <see cref="YoraSabitler.GRUP_KUMANDA"/> disinda bir sey ise
        /// sessizce yok sayilir.
        /// </summary>
        public Task Katil(string grupAdi)
        {
            try
            {
                if (!string.Equals(grupAdi, YoraSabitler.GRUP_OPERATOR, StringComparison.Ordinal) &&
                    !string.Equals(grupAdi, YoraSabitler.GRUP_KUMANDA, StringComparison.Ordinal))
                {
                    return Task.CompletedTask;
                }

                return Groups.Add(Context.ConnectionId, grupAdi);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + "[HUB] Katil hatasi: " + ex.Message);
                return Task.CompletedTask;
            }
        }

        /// <summary>
        /// Cagirana mevcut kosu durumunu tek paket olarak yollar. Yeniden
        /// baglanan istemci son durumu bu metotla ceker. Bu adimda henuz
        /// gercek bir kosu olmadigi icin sabit bir "bosta" durumu doner.
        /// </summary>
        public void DurumuGetir()
        {
            try
            {
                var durum = new
                {
                    kosuDurumu = YoraSabitler.DURUM_HAZIR,
                    mesaj = "Aktif kosu yok.",
                    sunucuZamaniUtc = DateTime.UtcNow
                };

                Clients.Caller.durumGuncellendi(durum);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + "[HUB] DurumuGetir hatasi: " + ex.Message);
            }
        }

        /// <summary>Teshis amacli: cagirana "pong" + sunucu UTC zamanini yollar.</summary>
        public void Ping()
        {
            try
            {
                Clients.Caller.pong(new { yanit = "pong", sunucuZamaniUtc = DateTime.UtcNow });
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + "[HUB] Ping hatasi: " + ex.Message);
            }
        }

        /// <summary>
        /// YALNIZCA TESHIS AMACLIDIR. Verilen adet kadar (1-500 arasina
        /// kirpilir) sahte olayi <see cref="YoraYayinci"/> kuyruguna atar;
        /// gercek simulasyon mantigiyla ilgisi yoktur, yalnizca batching'in
        /// calistigini gostermek icindir.
        /// </summary>
        public void TestYayini(int adet)
        {
            try
            {
                int kirpilan = adet;
                if (kirpilan < 1)
                {
                    kirpilan = 1;
                }
                else if (kirpilan > 500)
                {
                    kirpilan = 500;
                }

                for (int i = 0; i < kirpilan; i++)
                {
                    YoraYayinci.Ekle("Teshis.TestOlay", new { sira = i, zaman = DateTime.UtcNow });
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + "[HUB] TestYayini hatasi: " + ex.Message);
            }
        }

        public override Task OnConnected()
        {
            try
            {
                Trace.TraceInformation(YoraSabitler.LOG_ONEKI + "[HUB] Baglandi: " + Context.ConnectionId);
            }
            catch
            {
                // Loglama hatasi baglantiyi etkilemez.
            }

            return base.OnConnected();
        }

        public override Task OnDisconnected(bool stopCalled)
        {
            try
            {
                Trace.TraceInformation(YoraSabitler.LOG_ONEKI + "[HUB] Koptu: " + Context.ConnectionId +
                                        " (stopCalled=" + stopCalled + ")");
            }
            catch
            {
                // Loglama hatasi baglantiyi etkilemez.
            }

            return base.OnDisconnected(stopCalled);
        }

        public override Task OnReconnected()
        {
            try
            {
                Trace.TraceInformation(YoraSabitler.LOG_ONEKI + "[HUB] Yeniden baglandi: " + Context.ConnectionId);
            }
            catch
            {
                // Loglama hatasi baglantiyi etkilemez.
            }

            return base.OnReconnected();
        }
    }
}
