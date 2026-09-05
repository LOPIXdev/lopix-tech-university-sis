using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.AspNet.SignalR;
using Microsoft.AspNet.SignalR.Hubs;
using OBSbbs.Yora.Core;
using OBSbbs.Yora.Services;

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
        /// Cagirana mevcut kosu durumunu, son telemetri anlik goruntusunu ve
        /// son loglari TEK pakette yollar. Yeniden baglanan istemci (F5 dahil)
        /// sovun ortasina bu metotla duzgunce girer (bkz. CLAUDE_YORA.md Bolum 7).
        /// Gercek durum <see cref="YoraKosuDurumu"/>'dan PULL ile okunur;
        /// push-tabanli "durum" olayi bu adimin kapsami disidir.
        /// </summary>
        public void DurumuGetir()
        {
            try
            {
                Guid? kosuId = YoraKosuDurumu.AktifKosuId;

                var durum = new
                {
                    kosuId = kosuId,
                    kosuDurumu = kosuId.HasValue ? YoraKosuDurumu.Durum.ToString() : YoraSabitler.DURUM_HAZIR,
                    senaryoAdi = YoraKosuDurumu.SenaryoAdi,
                    baslangicUtc = YoraKosuDurumu.BaslangicUtc,
                    toplamIslem = YoraKosuDurumu.ToplamIslem,
                    basariliIslem = YoraKosuDurumu.BasariliIslem,
                    hataliIslem = YoraKosuDurumu.HataliIslem,
                    sonMetrik = YoraTelemetriServisi.EkranNesnesiOlustur(YoraTelemetriServisi.AnlikGoruntu()),
                    sonLoglar = YoraLogServisi.SonLoglari(50),
                    sunucuZamaniUtc = DateTime.UtcNow
                };

                Clients.Caller.durumGuncellendi(durum);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + "[HUB] DurumuGetir hatasi: " + ex.Message);
            }
        }

        /// <summary>
        /// Cagirana RAM tamponundaki son <paramref name="adet"/> logu yollar
        /// (1-200 arasina kirpilir). Teshis/yeniden baglanma senaryolari icindir.
        /// </summary>
        public void SonLoglar(int adet)
        {
            try
            {
                int kirpilan = adet;
                if (kirpilan < 1) kirpilan = 1;
                if (kirpilan > 200) kirpilan = 200;

                Clients.Caller.sonLoglarGeldi(YoraLogServisi.SonLoglari(kirpilan));
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + "[HUB] SonLoglar hatasi: " + ex.Message);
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
                    YoraYayinci.Ekle("Teshis.TestOlay", null, new { sira = i, zaman = DateTime.UtcNow });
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
