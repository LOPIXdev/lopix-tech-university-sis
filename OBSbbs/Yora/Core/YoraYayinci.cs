using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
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
    /// <para>
    /// <b>Paket zarfi (SABIT — Parca 5 bu semaya baglanacak).</b> Istemciye
    /// giden <c>topluPaket</c> her zaman bir DIZI'dir; dizinin her elemani
    /// asagidaki zarf ile sarilidir:
    /// <code>{ tip, zamanUtc, kosuId, veri }</code>
    /// <list type="bullet">
    /// <item><see cref="OLAY_TIPI_LOG"/> ("log"): <c>veri</c> TEK bir log
    /// kaydidir (bir <see cref="Services.YoraLogServisi"/> satiri). Cok sayida
    /// log ayni tick'te birikirse dizide ARDI ARDINA birden fazla "log"
    /// elemani olarak yer alir (tek eleman icinde liste OLMAZ).</item>
    /// <item><see cref="OLAY_TIPI_METRIK"/> ("metrik"): <c>veri</c> TEK bir
    /// anlik goruntu nesnesidir (<see cref="Services.YoraTelemetriServisi.YoraTelemetriAnlikGoruntusu"/>).</item>
    /// <item><see cref="OLAY_TIPI_DURUM"/> ("durum"): <c>veri</c> kosu durumu
    /// degisimini tasir (Basladi/Durdu/Tamamlandi/Hata). Bu adimda yalnizca
    /// SOZLESME tanimlanir; push-tabanli uretimi kapsam disidir — <see cref="Hubs.YoraHub.DurumuGetir"/>
    /// pull ile gunceli verir.</item>
    /// <item><see cref="OLAY_TIPI_LOG_OZET"/> ("log-ozet"): akilli kisitlama
    /// tetiklendiginde uretilen ozet satiridir, bkz. asagisi.</item>
    /// </list>
    /// TEK tick'te birden fazla tip birikmisse TEK pakette (tek dizi icinde,
    /// farkli tip elemanlari yan yana) birlestirilir; ayri ayri Clients cagrisi
    /// YAPILMAZ.
    /// </para>
    /// <para>
    /// <b>Akilli kisitlama.</b> Tek tick'te kuyrukta <see cref="OLAY_TIPI_LOG"/>
    /// tipinden <see cref="YoraAyar.TickBasinaMaksLog"/>'dan fazla kayit varsa:
    /// ilk N tanesi oldugu gibi gonderilir, kalanlar GIZLENMEZ ama TEK bir
    /// <see cref="OLAY_TIPI_LOG_OZET"/> elemaniyla ozetlenir (kalan sayisi +
    /// seviye dagilimi, orn. "+312 kayit daha: 280 yesil, 30 sari, 2 kirmizi").
    /// Gerekce: saniyede yuzlerce log satirini DOM'a basmak tarayiciyi kilitler
    /// ve zaten insan okuyamaz. Ozet, veriyi GIZLEMEZ — tam kayit veritabaninda
    /// (<see cref="Services.YoraLogServisi"/> zaten TOPLU yazar) ve kapanis
    /// raporunda eksiksiz durur; yalnizca CANLI EKRANA giden hacim kirpilir.
    /// </para>
    /// Hicbir metot exception sizdirmaz.
    /// </summary>
    public static class YoraYayinci
    {
        /// <summary>Kalici bir simulasyon log satiri (bkz. <see cref="Services.YoraLogServisi"/>).</summary>
        public const string OLAY_TIPI_LOG = "log";

        /// <summary>Bir telemetri anlik goruntusu (bkz. <see cref="Services.YoraTelemetriServisi"/>).</summary>
        public const string OLAY_TIPI_METRIK = "metrik";

        /// <summary>Kosu durumu degisimi (Basladi/Durdu/Tamamlandi/Hata).</summary>
        public const string OLAY_TIPI_DURUM = "durum";

        /// <summary>Akilli kisitlama tarafindan uretilen ozet satiri (bkz. sinif dokumantasyonu).</summary>
        public const string OLAY_TIPI_LOG_OZET = "log-ozet";

        /// <summary>
        /// Bir senaryo calistirmasinin olayi (bkz. <see cref="YoraSenaryoMotoru"/>).
        /// <c>veri</c> senaryo baslarken kucuk bir "basliyor" anonim nesnesi,
        /// bitince <see cref="Models.YoraSenaryoSonucu"/>'dur. Zarf bicimi
        /// digerleriyle AYNIDIR, akilli kisitlamaya (log-ozet) TABI DEGILDIR.
        /// </summary>
        public const string OLAY_TIPI_SENARYO = "senaryo";

        /// <summary>
        /// Sahne akisinin (bkz. <see cref="Services.YoraSahneServisi"/>) adim
        /// degisimi. <c>veri</c> <c>{ adim, bilgi }</c> bicimindedir. Akilli
        /// kisitlamaya (log-ozet) TABI DEGILDIR.
        /// </summary>
        public const string OLAY_TIPI_SAHNE = "sahne";

        /// <summary>
        /// Canli spikerin (bkz. <see cref="Services.YoraSpikerServisi"/>) pencere
        /// yorumu. <c>veri</c>
        /// <c>{ cumle, kaynak, zamanUtc, pencereSn, senaryoKodu, fazEtiketi }</c>
        /// bicimindedir ve <c>kaynak</c> alani ZORUNLUDUR ("ai" | "yerel"):
        /// ekran bu cumleyi bir METRIK olarak degil "YORA yorumu" olarak
        /// etiketler (CLAUDE_YORA.md Bolum 8). Akilli kisitlamaya (log-ozet)
        /// TABI DEGILDIR — pencere basina en fazla bir tane uretilir.
        /// </summary>
        public const string OLAY_TIPI_SPIKER = "spiker";

        /// <summary>
        /// Sahnenin Adim 2'sindeki saniyelik geri sayim tick'i (bkz.
        /// <see cref="Services.YoraSahneServisi"/>). <c>veri</c>
        /// <c>{ kalan, toplam }</c> bicimindedir. Akilli kisitlamaya TABI DEGILDIR.
        /// </summary>
        public const string OLAY_TIPI_GERISAYIM = "gerisayim";

        /// <summary>Kuyruga atilan tek bir olay.</summary>
        private sealed class OlayKaydi
        {
            public string OlayTipi;
            public Guid? KosuId;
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
        /// <param name="olayTipi">Bkz. <see cref="OLAY_TIPI_LOG"/> / <see cref="OLAY_TIPI_METRIK"/> / <see cref="OLAY_TIPI_DURUM"/>.</param>
        /// <param name="kosuId">Olayin ait oldugu kosu; ilgisizse null (orn. teshis olaylari).</param>
        /// <param name="veri">Zarfin tasidigi yuk; bicimi <paramref name="olayTipi"/>'ye gore degisir.</param>
        public static void Ekle(string olayTipi, Guid? kosuId, object veri)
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
                    KosuId = kosuId,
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
        /// Kuyrugu bosaltir, gerekirse akilli kisitlamayi uygular ve doluysa TEK
        /// toplu paket olarak operator grubuna yayinlar. Kuyruk bossa hicbir sey
        /// gondermez (bos tick'te trafik uretmez).
        /// </summary>
        private static void TickCalistir(object state)
        {
            try
            {
                if (_kuyruk.IsEmpty)
                {
                    return;
                }

                var toplu = new List<OlayKaydi>();
                OlayKaydi kayit;

                while (_kuyruk.TryDequeue(out kayit))
                {
                    toplu.Add(kayit);
                }

                if (toplu.Count == 0)
                {
                    return;
                }

                List<object> paket = PaketiOlustur(toplu);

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

        /// <summary>
        /// Dequeue edilmis kayitlardan zarflanmis paket dizisini kurar. "log"
        /// tipi <see cref="YoraAyar.TickBasinaMaksLog"/>'u asarsa akilli
        /// kisitlama uygulanir (bkz. sinif dokumantasyonu); diger tipler
        /// oldugu gibi gecer.
        /// </summary>
        private static List<object> PaketiOlustur(List<OlayKaydi> toplu)
        {
            var paket = new List<object>(toplu.Count);

            var logKayitlari = new List<OlayKaydi>();
            var digerleri = new List<OlayKaydi>();

            for (int i = 0; i < toplu.Count; i++)
            {
                if (string.Equals(toplu[i].OlayTipi, OLAY_TIPI_LOG, StringComparison.Ordinal))
                {
                    logKayitlari.Add(toplu[i]);
                }
                else
                {
                    digerleri.Add(toplu[i]);
                }
            }

            int maksLog = YoraAyar.TickBasinaMaksLog;

            if (logKayitlari.Count <= maksLog)
            {
                for (int i = 0; i < logKayitlari.Count; i++)
                {
                    paket.Add(Zarfla(logKayitlari[i]));
                }
            }
            else
            {
                for (int i = 0; i < maksLog; i++)
                {
                    paket.Add(Zarfla(logKayitlari[i]));
                }

                paket.Add(LogOzetiUret(logKayitlari, maksLog));
            }

            for (int i = 0; i < digerleri.Count; i++)
            {
                paket.Add(Zarfla(digerleri[i]));
            }

            return paket;
        }

        private static object Zarfla(OlayKaydi kayit)
        {
            return new
            {
                tip = kayit.OlayTipi,
                zamanUtc = kayit.ZamanUtc,
                kosuId = kayit.KosuId,
                veri = kayit.Veri
            };
        }

        /// <summary>
        /// <paramref name="maksLog"/>'dan sonraki log kayitlarini seviyeye gore
        /// sayarak tek bir ozet zarfi uretir (orn. "+312 kayit daha: 280 yesil,
        /// 30 sari, 2 kirmizi"). Veri gizlenmez, yalnizca ekrana giden hacim
        /// kirpilir (bkz. sinif dokumantasyonu).
        /// </summary>
        private static object LogOzetiUret(List<OlayKaydi> logKayitlari, int maksLog)
        {
            var dagilim = new Dictionary<byte, int>();
            Guid? kosuId = null;
            DateTime sonZaman = DateTime.UtcNow;

            for (int i = maksLog; i < logKayitlari.Count; i++)
            {
                OlayKaydi kayit = logKayitlari[i];

                if (kosuId == null)
                {
                    kosuId = kayit.KosuId;
                }

                sonZaman = kayit.ZamanUtc;

                byte seviye = SeviyeOku(kayit.Veri);
                int mevcut;
                dagilim[seviye] = dagilim.TryGetValue(seviye, out mevcut) ? mevcut + 1 : 1;
            }

            int ekstraSayisi = logKayitlari.Count - maksLog;

            var seviyeAdi = new Dictionary<byte, string>
            {
                { 1, "yeşil" },
                { 2, "sarı" },
                { 3, "kırmızı" },
                { 4, "kritik" }
            };

            var parcalar = dagilim
                .OrderBy(kv => kv.Key)
                .Select(kv => kv.Value + " " + (seviyeAdi.ContainsKey(kv.Key) ? seviyeAdi[kv.Key] : "bilinmeyen"))
                .ToList();

            string mesaj = "+" + ekstraSayisi + " kayıt daha" + (parcalar.Count > 0 ? ": " + string.Join(", ", parcalar) : "");

            return new
            {
                tip = OLAY_TIPI_LOG_OZET,
                zamanUtc = sonZaman,
                kosuId = kosuId,
                veri = new
                {
                    ekstraSayisi,
                    dagilim = dagilim.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value),
                    mesaj
                }
            };
        }

        /// <summary>
        /// Log yayin nesnesindeki "seviye" alanini yansima (reflection) ile
        /// okur — <c>veri</c> anonim tip oldugu icin dogrudan cast edilemez.
        /// Bulunamazsa/okunumazsa 0 (bilinmeyen) doner.
        /// </summary>
        private static byte SeviyeOku(object veri)
        {
            try
            {
                if (veri == null)
                {
                    return 0;
                }

                PropertyInfo prop = veri.GetType().GetProperty("seviye", BindingFlags.Public | BindingFlags.Instance);
                if (prop == null)
                {
                    return 0;
                }

                object deger = prop.GetValue(veri, null);
                return Convert.ToByte(deger);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " YoraYayinci.SeviyeOku hatasi: " + ex.Message);
                return 0;
            }
        }
    }
}
