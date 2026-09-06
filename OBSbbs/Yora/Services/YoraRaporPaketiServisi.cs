using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Hosting;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OBSbbs.Models.Entity;
using OBSbbs.Yora.Core;
using OBSbbs.Yora.Models;
using MetrikOrnegi = OBSbbs.Yora.Services.YoraTelemetriServisi.YoraMetrikOrnegi;

namespace OBSbbs.Yora.Services
{
    /// <summary>
    /// FFB 6.1 — Rapor paketi altyapisi. Bir kosunun TUM telemetrisini/olgusunu
    /// <see cref="YoraRaporPaketi"/> nesnesine toplar, RAM'de (son N kosu) ve
    /// diske (JSON) kalici tutar. <b>AI cagrisi YOKTUR</b> (FFB 6.2); serbest
    /// metin/rapor uretimi, Notion ve ekran sonraki fazlarin isidir.
    /// <para>
    /// <b>Uret() golge tablolardan OKUR</b> — bu yuzden golge dunya TEMIZLENMEDEN
    /// (TRUNCATE edilmeden) ONCE cagrilmalidir. Cagiranlar:
    /// <see cref="YoraKosuServisi.KosuyuSonlandir"/> (durdur + dondur, TEMIZLEMEZ)
    /// ve <see cref="YoraKosuServisi.SistemiEskiHalineDondur"/> (durdur + dondur +
    /// TEMIZLE — dondurma temizlikten once yapilir).
    /// </para>
    /// <para>
    /// Hicbir public metot exception sizdirmaz (CLAUDE_YORA.md Bolum 10).
    /// </para>
    /// </summary>
    public static class YoraRaporPaketiServisi
    {
        /// <summary>Paket kunyesinde raporlanan YORA surumu. Koda gomulu tek yer burasidir.</summary>
        public const string YoraSurumu = "FFB-6.1";

        /// <summary>Zaman serisi ozetinin dilim sayisi (bkz. <see cref="YoraRaporPaketi.ZamanSerisiOzeti"/> gerekcesi).</summary>
        private const int DilimSayisi = 12;

        /// <summary>RAM'de tutulan en son paket sayisi (FIFO).</summary>
        private const int SonPaketKapasitesi = 5;

        /// <summary>"En sik hatalar" listesinin uzunlugu.</summary>
        private const int EnSikHataAdedi = 5;

        /// <summary>P99'un anlamli sayilmasi icin gereken en az trafikli ornek sayisi.</summary>
        private const int P99AsgariOrnek = 20;

        private const string RaporKlasoruSanal = "~/Yora/App_Data/Raporlar";

        /// <summary>Guvenlik senaryosu log satirlarini tanimak icin senaryo kodu jetonlari.</summary>
        private static readonly string[] GuvenlikJetonlari =
            { "SQLI", "IDOR", "BRUTE", "GUVENLIK", "SQL_ENJEKSIYON", "IDOR_DENEMESI", "BRUTEFORCE", "YETKISIZ" };

        private static readonly object _kilit = new object();
        private static readonly List<YoraRaporPaketi> _sonPaketler = new List<YoraRaporPaketi>();

        private static readonly ConcurrentDictionary<Guid, List<YoraSenaryoSonucu>> _senaryoSonuclari =
            new ConcurrentDictionary<Guid, List<YoraSenaryoSonucu>>();

        // =====================================================================
        // Senaryo sonucu toplayicisi
        // =====================================================================

        /// <summary>
        /// Bir senaryo calistirmasinin sonucunu ilgili kosunun RAM tamponuna
        /// ekler. <c>YoraController.SenaryoCalistir</c> her calistirmadan
        /// sonra cagirir; paket uretilirken (<see cref="Uret"/>) bu tampon
        /// <see cref="YoraRaporPaketi.SenaryoSonuclari"/>'na kopyalanir.
        /// Exception sizdirmaz.
        /// </summary>
        public static void SenaryoSonucuKaydet(Guid? kosuId, YoraSenaryoSonucu sonuc)
        {
            try
            {
                if (!kosuId.HasValue || kosuId.Value == Guid.Empty || sonuc == null)
                {
                    return;
                }

                List<YoraSenaryoSonucu> liste = _senaryoSonuclari.GetOrAdd(kosuId.Value, _ => new List<YoraSenaryoSonucu>());
                lock (liste)
                {
                    liste.Add(sonuc);
                }

                // RAM sizintisini onle: cok sayida eski kosu birikirse aktif kosu
                // disindaki en eskilerden birkacini dusur (siki bir siralama
                // gerekmez, kaba bir tavan yeterli).
                if (_senaryoSonuclari.Count > 16)
                {
                    foreach (Guid anahtar in _senaryoSonuclari.Keys.Where(k => k != kosuId.Value).Take(8).ToList())
                    {
                        List<YoraSenaryoSonucu> atilan;
                        _senaryoSonuclari.TryRemove(anahtar, out atilan);
                    }
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " SenaryoSonucuKaydet hatasi: " + ex.Message);
            }
        }

        private static List<YoraSenaryoSonucu> SenaryoSonuclariniAl(Guid kosuId)
        {
            try
            {
                List<YoraSenaryoSonucu> liste;
                if (_senaryoSonuclari.TryGetValue(kosuId, out liste))
                {
                    lock (liste)
                    {
                        return new List<YoraSenaryoSonucu>(liste);
                    }
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " SenaryoSonuclariniAl hatasi: " + ex.Message);
            }

            return new List<YoraSenaryoSonucu>();
        }

        // =====================================================================
        // API 1 — Uret (TEMIZLIKTEN ONCE cagrilmali)
        // =====================================================================

        /// <summary>
        /// Verilen kosu icin rapor paketini Yora golge tablolarindan okuyup
        /// istatistikleri HESAPLAR.
        /// <para>
        /// <b>ONEMLI: golge dunya temizlenmeden ONCE cagrilmalidir</b> — Uret
        /// <c>YoraMetrikOrnekleri</c>, <c>YoraKosuLoglari</c> ve <c>YoraKosulari</c>
        /// tablolarindan okur; TRUNCATE'ten sonra cagrilirsa paket bostur.
        /// </para>
        /// <para>
        /// Bir metrik hesaplanamiyorsa <c>null</c> birakilir, 0 YAZILMAZ
        /// (Bolum 6). Butunluk kaniti alanlari (<see cref="YoraRaporPaketi.DogrulamaTabani"/>
        /// / <see cref="YoraRaporPaketi.DogrulamaSonrasi"/>) burada DOLDURULMAZ;
        /// onlari cagiran <see cref="YoraKosuServisi"/> ekler. ASLA null donmez.
        /// </para>
        /// </summary>
        public static YoraRaporPaketi Uret(Guid kosuId)
        {
            var paket = new YoraRaporPaketi
            {
                KosuID = kosuId,
                UretimUtc = DateTime.UtcNow,
                YoraSurumu = YoraSurumu,
                MakineAdi = GuvenliMakineAdi()
            };

            try
            {
                KosuSatiri kosu = KosuSatiriniOku(kosuId);

                List<MetrikOrnegi> seri = (YoraTelemetriServisi.SeriGetir(kosuId) ?? new List<MetrikOrnegi>())
                    .Where(s => s != null)
                    .OrderBy(s => s.ZamanUtc)
                    .ToList();

                List<LogSatiri> loglar = LoglariOku(kosuId);

                GuvenliCalistir(paket, "kunye", () => DoldurKunye(paket, kosu, seri));
                GuvenliCalistir(paket, "yuk-ozeti", () => DoldurYukOzeti(paket, kosu, seri));
                GuvenliCalistir(paket, "performans", () => DoldurPerformans(paket, seri));
                GuvenliCalistir(paket, "zaman-serisi", () => DoldurZamanSerisi(paket, seri));
                GuvenliCalistir(paket, "hata-dagilimi", () => DoldurHataDagilimi(paket, loglar));
                GuvenliCalistir(paket, "guvenlik", () => DoldurGuvenlik(paket, kosuId, loglar));
                GuvenliCalistir(paket, "ortam", () => DoldurOrtam(paket));

                paket.DusurulenLogKaydiSayisi = GuvenliDusurulen();
                paket.SenaryoSonuclari = SenaryoSonuclariniAl(kosuId);
                paket.DogrulamaAnlik = AnlikDogrulama();
            }
            catch (Exception ex)
            {
                paket.UretimNotlari.Add("Paket uretimi sirasinda beklenmeyen hata: " + ex.Message + " (kismi paket donduruldu).");
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " YoraRaporPaketiServisi.Uret hatasi: " + ex.Message);
            }

            return paket;
        }

        // =====================================================================
        // API 2 — Dondur (RAM FIFO + best-effort disk)
        // =====================================================================

        /// <summary>
        /// Paketi (a) RAM'de statik listede (son <see cref="SonPaketKapasitesi"/>
        /// kosu, FIFO) ve (b) JSON olarak diske tutar. Ayni KosuID ile ikinci
        /// cagri onceki RAM/disk kopyasini GUNCELLER (temizlik sonrasi
        /// dogrulama eklendiginde tekrar cagrilir).
        /// <para>
        /// Disk yazimi BASARISIZ OLURSA sessizce gecilir (RAM kopyasi yeter),
        /// olay Trace'e yazilir — sunumu disk izni yuzunden kaybetmeyelim.
        /// </para>
        /// </summary>
        public static void Dondur(YoraRaporPaketi paket)
        {
            if (paket == null)
            {
                return;
            }

            try
            {
                lock (_kilit)
                {
                    _sonPaketler.RemoveAll(p => p.KosuID == paket.KosuID);
                    _sonPaketler.Add(paket);
                    while (_sonPaketler.Count > SonPaketKapasitesi)
                    {
                        _sonPaketler.RemoveAt(0);
                    }
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " Dondur (RAM) hatasi: " + ex.Message);
            }

            try
            {
                DiskeYaz(paket);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " Dondur (disk) hatasi; RAM kopyasi yeterli: " + ex.Message);
            }
        }

        // =====================================================================
        // API 3 — Getir / SonPaket / TumPaketler
        // =====================================================================

        /// <summary>Bir kosunun paketini dondurur: once RAM, yoksa diskten. Bulunamazsa null.</summary>
        public static YoraRaporPaketi Getir(Guid kosuId)
        {
            try
            {
                lock (_kilit)
                {
                    YoraRaporPaketi ram = _sonPaketler.FirstOrDefault(p => p.KosuID == kosuId);
                    if (ram != null)
                    {
                        return ram;
                    }
                }

                return DisktenOku(kosuId);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " Getir hatasi: " + ex.Message);
                return null;
            }
        }

        /// <summary>En son donuderilen kosunun paketi (once RAM, yoksa diskteki en yeni). Yoksa null.</summary>
        public static YoraRaporPaketi SonPaket()
        {
            try
            {
                lock (_kilit)
                {
                    if (_sonPaketler.Count > 0)
                    {
                        return _sonPaketler[_sonPaketler.Count - 1];
                    }
                }

                string klasor = KlasorYolu();
                if (string.IsNullOrEmpty(klasor) || !Directory.Exists(klasor))
                {
                    return null;
                }

                string dosya = Directory.GetFiles(klasor, "*.json").OrderByDescending(f => f).FirstOrDefault();
                if (dosya == null)
                {
                    return null;
                }

                return JsonConvert.DeserializeObject<YoraRaporPaketi>(File.ReadAllText(dosya));
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " SonPaket hatasi: " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Disk + RAM birlesimi kunye listesi (en yeni kosu once). Ayni KosuID
        /// hem RAM hem diskte ise RAM kopyasi kazanir. ASLA null donmez.
        /// </summary>
        public static List<YoraRaporPaketiKunyesi> TumPaketler()
        {
            var birlesim = new Dictionary<Guid, YoraRaporPaketiKunyesi>();

            try
            {
                lock (_kilit)
                {
                    foreach (YoraRaporPaketi p in _sonPaketler)
                    {
                        birlesim[p.KosuID] = KunyeCikar(p, "RAM", p.DiskDosyaAdi);
                    }
                }

                string klasor = KlasorYolu();
                if (!string.IsNullOrEmpty(klasor) && Directory.Exists(klasor))
                {
                    foreach (string dosya in Directory.GetFiles(klasor, "*.json"))
                    {
                        try
                        {
                            YoraRaporPaketi p = JsonConvert.DeserializeObject<YoraRaporPaketi>(File.ReadAllText(dosya));
                            if (p == null || birlesim.ContainsKey(p.KosuID))
                            {
                                continue;
                            }

                            birlesim[p.KosuID] = KunyeCikar(p, "Disk", Path.GetFileName(dosya));
                        }
                        catch (Exception ex)
                        {
                            Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " TumPaketler: '" + dosya + "' okunamadi: " + ex.Message);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " TumPaketler hatasi: " + ex.Message);
            }

            return birlesim.Values
                .OrderByDescending(k => k.BaslangicUtc ?? DateTime.MinValue)
                .ToList();
        }

        // =====================================================================
        // Doldurucular
        // =====================================================================

        private static void DoldurKunye(YoraRaporPaketi paket, KosuSatiri kosu, List<MetrikOrnegi> seri)
        {
            DateTime? bas = kosu != null ? (DateTime?)kosu.BaslangicUtc : null;
            DateTime? bit = kosu != null ? kosu.BitisUtc : null;

            if (!bas.HasValue && seri.Count > 0) bas = seri[0].ZamanUtc;
            if (!bit.HasValue && seri.Count > 0) bit = seri[seri.Count - 1].ZamanUtc;

            paket.BaslangicUtc = bas;
            paket.BitisUtc = bit;

            if (bas.HasValue && bit.HasValue && bit.Value > bas.Value)
            {
                paket.ToplamSureSn = Math.Round((bit.Value - bas.Value).TotalSeconds, 1);
            }

            if (kosu != null)
            {
                paket.SenaryoAdi = kosu.SenaryoAdi;
                paket.OperatorKullaniciID = kosu.OperatorKullaniciID;
            }
        }

        private static void DoldurYukOzeti(YoraRaporPaketi paket, KosuSatiri kosu, List<MetrikOrnegi> seri)
        {
            if (kosu != null)
            {
                paket.ToplamIslem = kosu.ToplamIslem;
                paket.BasariliIslem = kosu.BasariliIslem;
                paket.HataliIslem = kosu.HataliIslem;

                if (kosu.ToplamIslem > 0)
                {
                    paket.BasariOrani = Math.Round((double)kosu.BasariliIslem / kosu.ToplamIslem, 4);
                }
            }

            if (seri.Count > 0)
            {
                paket.MaksEszamanli = seri.Max(s => s.EszamanliKullanici);
                paket.OrtalamaEszamanli = Math.Round(seri.Average(s => (double)s.EszamanliKullanici), 2);
            }
        }

        private static void DoldurPerformans(YoraRaporPaketi paket, List<MetrikOrnegi> seri)
        {
            if (seri.Count == 0)
            {
                paket.UretimNotlari.Add("Performans bolumu bos: bu kosuya ait kalici telemetri ornegi yok.");
                return;
            }

            paket.MaksTps = seri.Max(s => s.IslemSaniyede);
            paket.OrtalamaTps = Math.Round(seri.Average(s => s.IslemSaniyede), 2);

            List<MetrikOrnegi> trafikli = seri.Where(s => s.IslemSaniyede > 0m).ToList();

            if (trafikli.Count > 0)
            {
                paket.OrtalamaGecikmeMs = (int)Math.Round(trafikli.Average(s => (double)s.OrtalamaGecikmeMs));
                paket.MinGecikmeMs = trafikli.Min(s => s.OrtalamaGecikmeMs);

                List<int> ortSirali = trafikli.Select(s => s.OrtalamaGecikmeMs).OrderBy(x => x).ToList();
                paket.P95GecikmeMs = Yuzdelik(ortSirali, 0.95);
                paket.P99GecikmeMs = trafikli.Count >= P99AsgariOrnek ? Yuzdelik(ortSirali, 0.99) : (int?)null;
            }

            List<int> p95liler = seri.Where(s => s.P95GecikmeMs.HasValue).Select(s => s.P95GecikmeMs.Value).ToList();
            if (p95liler.Count > 0)
            {
                paket.MaksGecikmeMs = p95liler.Max();
            }
            else if (trafikli.Count > 0)
            {
                paket.MaksGecikmeMs = trafikli.Max(s => s.OrtalamaGecikmeMs);
            }

            paket.ToplamDeadlock = seri.Max(s => s.DeadlockSayisi);

            List<decimal> cpular = seri.Where(s => s.CpuYuzde.HasValue).Select(s => s.CpuYuzde.Value).ToList();
            if (cpular.Count > 0)
            {
                paket.MaksCpuYuzde = cpular.Max();
            }

            paket.MaksKuyrukDerinligi = null;
            paket.UretimNotlari.Add("MaksKuyrukDerinligi ve zaman-dilimi kuyruk ortalamasi NULL: kuyruk derinligi " +
                "YoraMetrikOrnekleri semasinda tutulmuyor (yalnizca RAM/SignalR anlik goruntusu), kapanis serisine girmiyor.");
            paket.UretimNotlari.Add("MinGecikmeMs/OrtalamaGecikmeMs/P95/P99 yalnizca trafikli (IslemSaniyede>0) " +
                "saniyelik ortalamalar uzerinden hesaplandi; ham islem sureleri kalici tutulmadigi icin bunlar " +
                "saniyelik ortalama dagilimidir, tekil islem degeri degildir.");
        }

        private static void DoldurZamanSerisi(YoraRaporPaketi paket, List<MetrikOrnegi> seri)
        {
            paket.ZamanSerisiOzeti = new List<YoraZamanDilimi>();

            if (!paket.BaslangicUtc.HasValue || !paket.BitisUtc.HasValue)
            {
                return;
            }

            DateTime bas = paket.BaslangicUtc.Value;
            DateTime bit = paket.BitisUtc.Value;
            if (bit <= bas)
            {
                return;
            }

            double toplamMs = (bit - bas).TotalMilliseconds;
            double dilimMs = toplamMs / DilimSayisi;

            for (int i = 0; i < DilimSayisi; i++)
            {
                DateTime dBas = bas.AddMilliseconds(i * dilimMs);
                DateTime dBit = (i == DilimSayisi - 1) ? bit : bas.AddMilliseconds((i + 1) * dilimMs);

                bool sonDilim = i == DilimSayisi - 1;
                List<MetrikOrnegi> ornekler = seri
                    .Where(s => s.ZamanUtc >= dBas && (s.ZamanUtc < dBit || (sonDilim && s.ZamanUtc <= dBit)))
                    .ToList();

                var dilim = new YoraZamanDilimi
                {
                    Sira = i + 1,
                    BaslangicUtc = dBas,
                    BitisUtc = dBit,
                    OrnekSayisi = ornekler.Count,
                    OrtalamaKuyruk = null
                };

                if (ornekler.Count > 0)
                {
                    dilim.OrtalamaEszamanli = Math.Round(ornekler.Average(s => (double)s.EszamanliKullanici), 2);
                    dilim.OrtalamaTps = Math.Round(ornekler.Average(s => s.IslemSaniyede), 2);

                    List<MetrikOrnegi> trafik = ornekler.Where(s => s.IslemSaniyede > 0m).ToList();
                    if (trafik.Count > 0)
                    {
                        dilim.OrtalamaGecikmeMs = Math.Round(trafik.Average(s => (double)s.OrtalamaGecikmeMs), 1);
                    }
                }

                paket.ZamanSerisiOzeti.Add(dilim);
            }
        }

        private static void DoldurHataDagilimi(YoraRaporPaketi paket, List<LogSatiri> loglar)
        {
            paket.HataBrDagilimi = loglar
                .Where(l => !string.IsNullOrEmpty(l.BrKodu))
                .GroupBy(l => l.BrKodu)
                .OrderByDescending(g => g.Count())
                .ToDictionary(g => g.Key, g => g.Count());

            paket.HataSeviyeDagilimi = loglar
                .GroupBy(l => l.Seviye.ToString())
                .OrderBy(g => g.Key)
                .ToDictionary(g => g.Key, g => g.Count());

            paket.EnSikHatalar = loglar
                .Where(l => l.Seviye >= 2 && !string.IsNullOrEmpty(l.Mesaj))
                .GroupBy(l => l.Mesaj)
                .OrderByDescending(g => g.Count())
                .Take(EnSikHataAdedi)
                .Select(g => new YoraHataMesajOzeti
                {
                    Mesaj = g.Key,
                    Sayi = g.Count(),
                    Seviye = g.Min(l => l.Seviye)
                })
                .ToList();
        }

        private static void DoldurGuvenlik(YoraRaporPaketi paket, Guid kosuId, List<LogSatiri> loglar)
        {
            List<LogSatiri> guvenlikLoglari = loglar
                .Where(l => (l.Seviye == 2 || l.Seviye == 4)
                            && !string.IsNullOrEmpty(l.SenaryoKodu)
                            && GuvenlikJetonlari.Any(t => l.SenaryoKodu.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0))
                .ToList();

            if (guvenlikLoglari.Count > 0)
            {
                paket.ReddedilenDenemeSayisi = guvenlikLoglari.Count;
                paket.ReddedilenTipDagilimi = guvenlikLoglari
                    .GroupBy(l => l.SenaryoKodu)
                    .OrderByDescending(g => g.Count())
                    .ToDictionary(g => g.Key, g => g.Count());
            }

            int? uretilen = null;
            foreach (YoraSenaryoSonucu s in SenaryoSonuclariniAl(kosuId))
            {
                if (string.IsNullOrEmpty(s.OlcumlerJson))
                {
                    continue;
                }

                try
                {
                    JObject jo = JObject.Parse(s.OlcumlerJson);
                    JToken tok = jo.SelectToken("denetim.yeniKayitSayisi");
                    if (tok != null && tok.Type == JTokenType.Integer)
                    {
                        uretilen = (uretilen ?? 0) + tok.Value<int>();
                    }
                }
                catch
                {
                    // Senaryoya ozel sema; "denetim.yeniKayitSayisi" yoksa sessizce gec.
                }
            }

            paket.UretilenIslemLoglariKaydi = uretilen;

            if (!paket.ReddedilenDenemeSayisi.HasValue && uretilen == null)
            {
                paket.UretimNotlari.Add("Guvenlik bolumu bos: bu kosuda guvenlik senaryosu logu / olcumu bulunamadi.");
            }
            else
            {
                paket.UretimNotlari.Add("Guvenlik bolumu YoraKosuLoglari'ndan ve senaryo OlcumlerJson'undan turetildi; " +
                    "tam guvenlik ayristirmasi FFB 6.2 AI raporunda yapilacak.");
            }
        }

        private static void DoldurOrtam(YoraRaporPaketi paket)
        {
            paket.Ortam = new YoraOrtamKunyesi
            {
                MaksimumEszamanli = YoraAyar.MaksimumEszamanli,
                MaksimumDbEszamanli = YoraAyar.MaksimumDbEszamanli,
                KumandaTavani = YoraAyar.KumandaTavani,
                TickHz = YoraAyar.TickHz,
                MaxPoolSize = MaxPoolSizeOku()
            };
        }

        // =====================================================================
        // Okuma / yardimcilar
        // =====================================================================

        private const string SqlKosuOku =
            "SELECT TOP 1 BaslangicUtc, BitisUtc, Durum, SenaryoAdi, OperatorKullaniciID, " +
            "ToplamIslem, BasariliIslem, HataliIslem, OzetJson " +
            "FROM dbo.[" + YoraSabitler.TABLO_KOSULARI + "] WHERE KosuID = @p0";

        private const string SqlLoglariOku =
            "SELECT Seviye, BrKodu, SenaryoKodu, Mesaj " +
            "FROM dbo.[" + YoraSabitler.TABLO_KOSU_LOG + "] WHERE KosuID = @p0";

        private static KosuSatiri KosuSatiriniOku(Guid kosuId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    return db.Database.SqlQuery<KosuSatiri>(SqlKosuOku, kosuId).FirstOrDefault();
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " KosuSatiriniOku hatasi: " + ex.Message);
                return null;
            }
        }

        private static List<LogSatiri> LoglariOku(Guid kosuId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    return db.Database.SqlQuery<LogSatiri>(SqlLoglariOku, kosuId).ToList();
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " LoglariOku hatasi: " + ex.Message);
                return new List<LogSatiri>();
            }
        }

        private static YoraDogrulamaRaporu AnlikDogrulama()
        {
            try
            {
                var sonuc = new YoraKosuServisi().DogrulamaRaporu();
                return sonuc != null && sonuc.Basarili ? sonuc.Veri : null;
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " AnlikDogrulama hatasi: " + ex.Message);
                return null;
            }
        }

        private static int Yuzdelik(List<int> sirali, double oran)
        {
            if (sirali == null || sirali.Count == 0)
            {
                return 0;
            }

            int idx = (int)Math.Ceiling(oran * sirali.Count) - 1;
            if (idx < 0) idx = 0;
            if (idx >= sirali.Count) idx = sirali.Count - 1;
            return sirali[idx];
        }

        private static int? MaxPoolSizeOku()
        {
            try
            {
                ConnectionStringSettings cs = ConfigurationManager.ConnectionStrings["DersSecimDBEntities"];
                if (cs == null || string.IsNullOrEmpty(cs.ConnectionString))
                {
                    return null;
                }

                Match m = Regex.Match(cs.ConnectionString, @"Max\s*Pool\s*Size\s*=\s*(\d+)", RegexOptions.IgnoreCase);
                int v;
                if (m.Success && int.TryParse(m.Groups[1].Value, out v))
                {
                    return v;
                }

                return null;
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " MaxPoolSizeOku hatasi: " + ex.Message);
                return null;
            }
        }

        private static long GuvenliDusurulen()
        {
            try
            {
                return YoraLogServisi.DusurulenKayitSayisi;
            }
            catch
            {
                return 0;
            }
        }

        private static string GuvenliMakineAdi()
        {
            try
            {
                return Environment.MachineName;
            }
            catch
            {
                return null;
            }
        }

        private static void GuvenliCalistir(YoraRaporPaketi paket, string bolum, Action is_)
        {
            try
            {
                is_();
            }
            catch (Exception ex)
            {
                paket.UretimNotlari.Add("'" + bolum + "' bolumu uretilemedi: " + ex.Message + ".");
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " Uret['" + bolum + "'] hatasi: " + ex.Message);
            }
        }

        private static string KlasorYolu()
        {
            try
            {
                return HostingEnvironment.MapPath(RaporKlasoruSanal);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " KlasorYolu cozulemedi: " + ex.Message);
                return null;
            }
        }

        private static void DiskeYaz(YoraRaporPaketi paket)
        {
            string klasor = KlasorYolu();
            if (string.IsNullOrEmpty(klasor))
            {
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " Disk yolu cozulemedi; paket yalnizca RAM'de tutuldu.");
                return;
            }

            if (!Directory.Exists(klasor))
            {
                Directory.CreateDirectory(klasor);
            }

            string dosyaYolu;
            if (!string.IsNullOrEmpty(paket.DiskDosyaAdi))
            {
                dosyaYolu = Path.Combine(klasor, paket.DiskDosyaAdi);
            }
            else
            {
                string ad = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss") + "_" + paket.KosuID.ToString("D") + ".json";
                dosyaYolu = Path.Combine(klasor, ad);
                paket.DiskDosyaAdi = ad;
            }

            File.WriteAllText(dosyaYolu, JsonConvert.SerializeObject(paket, Formatting.Indented));
        }

        private static YoraRaporPaketi DisktenOku(Guid kosuId)
        {
            string klasor = KlasorYolu();
            if (string.IsNullOrEmpty(klasor) || !Directory.Exists(klasor))
            {
                return null;
            }

            string[] adaylar = Directory.GetFiles(klasor, "*_" + kosuId.ToString("D") + ".json");
            if (adaylar.Length == 0)
            {
                return null;
            }

            string enYeni = adaylar.OrderByDescending(f => f).First();
            return JsonConvert.DeserializeObject<YoraRaporPaketi>(File.ReadAllText(enYeni));
        }

        private static YoraRaporPaketiKunyesi KunyeCikar(YoraRaporPaketi p, string kaynak, string dosyaAdi)
        {
            return new YoraRaporPaketiKunyesi
            {
                KosuID = p.KosuID,
                BaslangicUtc = p.BaslangicUtc,
                BitisUtc = p.BitisUtc,
                SenaryoAdi = p.SenaryoAdi,
                ToplamIslem = p.ToplamIslem,
                BasariOrani = p.BasariOrani,
                Kaynak = kaynak,
                DosyaAdi = dosyaAdi
            };
        }

        // =====================================================================
        // Ic tipler
        // =====================================================================

        private sealed class KosuSatiri
        {
            public DateTime BaslangicUtc { get; set; }
            public DateTime? BitisUtc { get; set; }
            public string Durum { get; set; }
            public string SenaryoAdi { get; set; }
            public int? OperatorKullaniciID { get; set; }
            public int ToplamIslem { get; set; }
            public int BasariliIslem { get; set; }
            public int HataliIslem { get; set; }
            public string OzetJson { get; set; }
        }

        private sealed class LogSatiri
        {
            public byte Seviye { get; set; }
            public string BrKodu { get; set; }
            public string SenaryoKodu { get; set; }
            public string Mesaj { get; set; }
        }
    }

    /// <summary>
    /// <see cref="YoraRaporPaketiServisi.TumPaketler"/> kunye satiri: paketin
    /// tamamini tasimadan listelemek icin.
    /// </summary>
    public sealed class YoraRaporPaketiKunyesi
    {
        public Guid KosuID { get; set; }
        public DateTime? BaslangicUtc { get; set; }
        public DateTime? BitisUtc { get; set; }
        public string SenaryoAdi { get; set; }
        public long ToplamIslem { get; set; }
        public double? BasariOrani { get; set; }

        /// <summary>"RAM" veya "Disk".</summary>
        public string Kaynak { get; set; }

        public string DosyaAdi { get; set; }
    }
}
