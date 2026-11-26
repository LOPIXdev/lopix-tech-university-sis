using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using OBSbbs.Yeda.Core;
using OBSbbs.Yeda.Models;
using OBSbbs.Yora.Core;
using OBSbbs.Yora.Llm;
using OBSbbs.Yora.Models;

namespace OBSbbs.Yora.Services
{
    /// <summary>
    /// CANLI SPIKER. <see cref="YoraAyar.CanliPencereSn"/> uzunlugundaki her
    /// pencerede biriken telemetriyi tek bir ozete indirger ve o ozeti tek-iki
    /// cumlelik bir yoruma cevirip <see cref="YoraYayinci"/> uzerinden
    /// yayinlar.
    ///
    /// <para><b>UC KATMANLI DUSUS (CLAUDE_YORA.md Bolum 8).</b>
    /// <list type="number">
    /// <item><b>Katman 1 — LLM:</b> <see cref="YoraAiKapisi"/> uzerinden, YEDA
    /// yapilandirmasindaki saglayici ve anahtarla, modeli
    /// <see cref="YoraAyar.CanliModel"/> (bossa <see cref="YedaAyar.ApiModel"/>)
    /// olan TEK cagri. Log basina cagri YASAK — pencere basina EN FAZLA bir
    /// cagri yapilir ve cagri pencereyi BLOKLAMAZ (ayri gorevde calisir).</item>
    /// <item><b>Katman 2 — Yerel sablon:</b> <see cref="YoraYerelSpiker"/>.
    /// Ayni ozetten, olculmus sayilarla, kural tabanli cumle. LLM hata/zaman
    /// asimi verdiginde devreye girer.</item>
    /// <item><b>Katman 3 — Sessizlik:</b> ikisi de uretemezse HICBIR SEY
    /// yayinlanmaz; ekranda son cumle kalir. Hata mesaji ASLA yayinlanmaz,
    /// yalnizca Trace'e <see cref="YoraSabitler.LOG_ONEKI_AI"/> onekiyle
    /// yazilir.</item>
    /// </list></para>
    ///
    /// <para><b>KOTA VE TEKRAR KORUMASI.</b> Ozet bir onceki YAYINLANMIS
    /// ozetten "anlamli olcude" farkli degilse cagri HIC YAPILMAZ (bkz.
    /// <see cref="AnlamliFarkVarMi"/>). Karsilastirma tabani, bir onceki
    /// pencere degil son YAYINLANAN penceredir; boylece yavas ama surekli bir
    /// tirmanis (her pencerede %5) sonsuza kadar "fark yok" sayilmaz, birikip
    /// esigi asar ve konusulur.</para>
    ///
    /// <para><b>GEC GELEN CEVAP ATILIR.</b> Her pencerenin artan bir numarasi
    /// vardir; AI cevabi dondugunde numara hala guncel degilse cevap
    /// YAYINLANMAZ. Eski veriyle yorum yapmaktansa susmak yeglenir. Ayni kural
    /// yerel yedek cumle icin de gecerlidir; bu yuzden AI'ya verilen sure
    /// pencereden <see cref="YayinPayiMs"/> kadar KISA tutulur — zaman asimi
    /// halinde yerel cumlenin kendi penceresi icinde yayinlanabilmesi icin.</para>
    ///
    /// <para><b>OLU API KORUMASI.</b> Ardisik
    /// <see cref="YoraAyar.SpikerHataEsigi"/> basarisizlikta Katman 1
    /// <see cref="YoraAyar.SpikerKapaliSn"/> saniye boyunca DEVRE DISI kalir
    /// ve dogrudan Katman 2 kullanilir; sure sonunda tekrar denenir. Gerekce:
    /// erisilemeyen bir API'ye pencere basina cagri atmak hem kotayi hem CPU'yu
    /// bosa harcar.</para>
    ///
    /// <para><b>Bolum 6 (Gerceklik Sozlesmesi).</b> Ozetteki her <c>null</c>
    /// "olculemedi" demektir: AI istemine HIC YAZILMAZ (model gormedigi sayiyi
    /// soyleyemez) ve yerel sablonlar o alani kullanan cumleyi secmez. Faz
    /// etiketi ve senaryo adi KODDAN gelir (<see cref="YoraFazKatalogu"/>);
    /// AI'ya faz numarasi SORDURULMAZ (Bolum 9).</para>
    ///
    /// <para><b>Bolum 5 (Denetim).</b> Bu servis <c>DenetimHelper</c>
    /// cagirmaz, <c>IslemLoglari</c>'na yazmaz, DB'ye hic dokunmaz — tamamen
    /// RAM ve SignalR uzerinde calisir.</para>
    ///
    /// Hicbir public metot exception sizdirmaz (Bolum 10).
    /// </summary>
    public static class YoraSpikerServisi
    {
        // =====================================================================
        // Sabitler
        // =====================================================================

        /// <summary>
        /// Ornekleme periyodu (ms). <see cref="YoraTelemetriServisi"/> saniyede
        /// 1 ornek urettigi icin bu deger onunla AYNI tutulmustur; daha sik
        /// okumak yeni bilgi getirmez, daha seyrek okumak pencerenin
        /// basi/sonu bilgisini kaybettirir.
        /// </summary>
        private const int OrnekPeriyotMs = 1000;

        /// <summary>
        /// AI'ya verilen surenin pencere sonuna birakilan emniyet payi (ms).
        /// Zaman asimi tam pencere sonunda gerceklesirse yerel yedek cumle
        /// "gec gelen cevap" sayilip atilirdi; bu pay, yedegin kendi penceresi
        /// icinde yayinlanmasini garanti eder.
        /// </summary>
        private const int YayinPayiMs = 250;

        /// <summary>Pencere uzunlugunun kabul edilen alt/ust siniri (sn).</summary>
        private const int PencereSnAlt = 1;
        private const int PencereSnUst = 30;

        // --- "Anlamli fark" esikleri (kota ve tekrar korumasi) -------------
        // GEREKCE: bu esikler "juri ekranindan bakan bir insan degisimi fark
        // eder mi?" sorusunun cevabidir. Altindaki dalgalanma normal gurultudur
        // ve her pencerede tekrar yorumlanirsa hem kota harcanir hem spiker
        // ayni seyi soyleyip guvenilirligini kaybeder.

        /// <summary>Eszamanli kullanici sayisinda anlamli sayilan degisim orani (%).</summary>
        private const decimal EszamanliFarkYuzde = 15m;

        /// <summary>Islem hizinda (tps) anlamli sayilan degisim orani (%).</summary>
        private const decimal TpsFarkYuzde = 20m;

        /// <summary>P95 gecikmede anlamli sayilan degisim orani (%).</summary>
        private const decimal P95FarkYuzde = 25m;

        /// <summary>
        /// Gecikmelerde yuzde karsilastirmasinin anlam kazandigi alt esik (ms).
        /// 4 ms'den 6 ms'ye cikis %50'dir ama soylemeye degmez; bu esigin
        /// altindaki mutlak degisimler yok sayilir.
        /// </summary>
        private const int GecikmeGurultuEsigiMs = 50;

        /// <summary>Yayinlanan cumlenin ust sinir uzunlugu (karakter).</summary>
        private const int CumleUstSiniri = 400;

        // =====================================================================
        // Durum
        // =====================================================================

        private static readonly object _kilit = new object();

        /// <summary>Icinde bulunulan pencerede toplanan ham telemetri ornekleri.</summary>
        private static readonly List<YoraTelemetriServisi.YoraTelemetriAnlikGoruntusu> _ornekler =
            new List<YoraTelemetriServisi.YoraTelemetriAnlikGoruntusu>();

        private static Timer _zamanlayici;

        /// <summary>
        /// Kilit ALTINDA yazilir, kilitsiz okunur (tick ve ucustaki AI gorevi
        /// tarafindan); bu yuzden volatile'dir.
        /// </summary>
        private static volatile bool _calisiyor;

        private static Guid _kosuId;

        private static DateTime _pencereBaslangicUtc;
        private static string _language;
        private static DateTime _sonOrnekZamani;

        /// <summary>Reentrancy korumasi: onceki tick bitmeden yenisi girmesin.</summary>
        private static int _tickBayrak;

        /// <summary>
        /// Artan pencere numarasi. "Gec gelen cevap atilir" kuralinin tek
        /// olcutudur (bkz. <see cref="PencereGecerliMi"/>).
        /// </summary>
        private static long _pencereNo;

        /// <summary>Bir onceki pencerenin ozeti — yalnizca gecikme DEGISIMI icin.</summary>
        private static YoraPencereOzeti _oncekiPencere;

        /// <summary>Son YAYINLANAN ozet — "anlamli fark" karsilastirmasinin tabani.</summary>
        private static YoraPencereOzeti _sonYayinlananOzet;

        /// <summary>Son yayinlanan cumle (birebir ayni cumleyi tekrar yayinlamamak icin).</summary>
        private static string _sonCumle;

        /// <summary>
        /// Son yayinlanan cumlenin kaynagi ("ai" | "yerel"). <see cref="_sonCumle"/>
        /// ile birlikte kilit altinda yazilir; mobil kumandanin <see cref="SonYayin"/>
        /// ile SALT-OKUMA yansimasi icin tutulur (yeni AI cagrisi URETMEZ).
        /// </summary>
        private static string _sonKaynak;

        /// <summary>Ardisik Katman 1 basarisizlik sayaci.</summary>
        private static int _ardisikHata;

        /// <summary>Katman 1'in tekrar denenebilecegi an (UTC tick). 0 = acik.</summary>
        private static long _katman1AcilisTicks;

        // =====================================================================
        // API 1 — Baslat
        // =====================================================================

        /// <summary>
        /// Spiker dongusunu baslatir. <see cref="YoraAyar.AiAktif"/> false ise
        /// (veya YORA kapaliysa) HICBIR SEY yapmaz — "Yora.Ai.Enabled=false"
        /// spikeri tamamen susturan tek anahtardir; Katman 2 bir ozellik
        /// anahtari degil, Katman 1'in yedegidir.
        /// Zaten calisiyorsa yok sayilir (idempotent).
        /// </summary>
        public static void Baslat(Guid kosuId, string language)
        {
            try
            {
                if (!YoraAyar.Aktif || !YoraAyar.AiAktif)
                {
                    return;
                }

                lock (_kilit)
                {
                    if (_calisiyor)
                    {
                        return;
                    }

                    _kosuId = kosuId;
                    _language = language;
                    _ornekler.Clear();
                    _oncekiPencere = null;
                    _sonYayinlananOzet = null;
                    _sonCumle = null;
                    _sonKaynak = null;
                    _ardisikHata = 0;
                    _sonOrnekZamani = DateTime.MinValue;
                    _pencereBaslangicUtc = DateTime.UtcNow;

                    Interlocked.Exchange(ref _katman1AcilisTicks, 0);

                    // Ucusta olan (onceki kosuya ait) bir AI cevabi varsa
                    // pencere numarasi degistigi icin artik gecersizdir.
                    Interlocked.Increment(ref _pencereNo);

                    YoraYerelSpiker.Sifirla();

                    _zamanlayici = new Timer(Tick, null, OrnekPeriyotMs, OrnekPeriyotMs);
                    _calisiyor = true;
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " YoraSpikerServisi.Baslat hatasi: " + ex.Message);
            }
        }

        // =====================================================================
        // API 2 — Durdur
        // =====================================================================

        /// <summary>
        /// Spiker dongusunu durdurur ve ucusta olan AI cevaplarini gecersiz
        /// kilar. Zaten kapaliysa hicbir sey yapmaz.
        /// </summary>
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
                    _ornekler.Clear();

                    // Kosu bitti: donmeyi bekleyen her cevap artik "gec gelen"dir.
                    Interlocked.Increment(ref _pencereNo);
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " YoraSpikerServisi.Durdur hatasi: " + ex.Message);
            }
        }

        // =====================================================================
        // Zamanlayici — saniyede 1 kez
        // =====================================================================

        private static void Tick(object state)
        {
            if (Interlocked.CompareExchange(ref _tickBayrak, 1, 0) != 0)
            {
                return;
            }

            try
            {
                if (!_calisiyor)
                {
                    return;
                }

                OrnekTopla();

                int pencereSn = PencereSn();

                bool pencereDoldu;
                lock (_kilit)
                {
                    pencereDoldu = (DateTime.UtcNow - _pencereBaslangicUtc).TotalSeconds >= pencereSn;
                }

                if (pencereDoldu)
                {
                    PencereyiKapat(pencereSn);
                }
            }
            catch (Exception ex)
            {
                // Spiker COKMEZ: bu tick atlanir, bir sonrakinde devam edilir.
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " Spiker tick hatasi (atlandi): " + ex.Message);
            }
            finally
            {
                Interlocked.Exchange(ref _tickBayrak, 0);
            }
        }

        /// <summary>
        /// Telemetrinin RAM'deki son anlik goruntusunu alir. Ayni orneği iki
        /// kez saymamak icin <c>ZamanUtc</c> ile tekillestirilir (ornekleyici
        /// bir tick atlarsa ayni goruntu iki kez okunabilir).
        /// </summary>
        private static void OrnekTopla()
        {
            YoraTelemetriServisi.YoraTelemetriAnlikGoruntusu goruntu = YoraTelemetriServisi.AnlikGoruntu();

            if (goruntu == null)
            {
                return;
            }

            lock (_kilit)
            {
                if (goruntu.ZamanUtc <= _sonOrnekZamani)
                {
                    return;
                }

                _sonOrnekZamani = goruntu.ZamanUtc;
                _ornekler.Add(goruntu);
            }
        }

        // =====================================================================
        // Pencere kapanisi
        // =====================================================================

        private static void PencereyiKapat(int pencereSn)
        {
            List<YoraTelemetriServisi.YoraTelemetriAnlikGoruntusu> ornekler;
            DateTime baslangicUtc;
            DateTime bitisUtc = DateTime.UtcNow;
            YoraPencereOzeti onceki;

            string language;
            lock (_kilit)
            {
                ornekler = new List<YoraTelemetriServisi.YoraTelemetriAnlikGoruntusu>(_ornekler);
                language = _language;
                baslangicUtc = _pencereBaslangicUtc;
                onceki = _oncekiPencere;

                _ornekler.Clear();
                _pencereBaslangicUtc = bitisUtc;
            }

            long buPencere = Interlocked.Increment(ref _pencereNo);

            YoraPencereOzeti ozet = OzetOlustur(ornekler, baslangicUtc, bitisUtc, pencereSn, onceki);

            lock (_kilit)
            {
                _oncekiPencere = ozet;
            }

            // KATMAN 3'e giden ilk yol: pencerede hic olcum yoksa susulur.
            if (!ozet.OlcumVarMi)
            {
                return;
            }

            YoraPencereOzeti taban;
            lock (_kilit)
            {
                taban = _sonYayinlananOzet;
            }

            if (!AnlamliFarkVarMi(ozet, taban))
            {
                return;
            }

            if (Katman1KullanilabilirMi())
            {
                // Pencere BLOKLANMAZ: cagri ayri gorevde calisir, bu tick doner.
                Task.Run(() => Katman1Calistir(ozet, buPencere, pencereSn, language));
            }
            else
            {
                YerelYayinla(ozet, buPencere, language);
            }
        }

        // =====================================================================
        // Katman 1 — LLM
        // =====================================================================

        private static async Task Katman1Calistir(YoraPencereOzeti ozet, long pencereNo, int pencereSn, string language)
        {
            try
            {
                int zamanAsimiMs = ZamanAsimiMs(pencereSn);

                string persona = YoraPersona.Metin;
                if (language == "en")
                {
                    persona += Environment.NewLine +
                        "Write the live commentary in English. Preserve official phase and rule codes, identifiers, and measured values.";
                }

                AiCevap cevap = await YoraAiKapisi
                    .SorAsync(persona, IstemMetni(ozet), ModelCoz(), zamanAsimiMs)
                    .ConfigureAwait(false);

                string cumle = cevap != null && cevap.Basarili ? Temizle(cevap.Metin) : null;

                if (!string.IsNullOrEmpty(cumle))
                {
                    Interlocked.Exchange(ref _ardisikHata, 0);

                    if (PencereGecerliMi(pencereNo))
                    {
                        Yayinla(cumle, "ai", ozet);
                    }
                    else
                    {
                        // Cevap dogru ama ait oldugu pencere gecti: eski veriyle
                        // yorum yapmaktansa susulur.
                        Trace.TraceInformation(YoraSabitler.LOG_ONEKI_AI +
                            " Gec gelen cevap atildi (pencere " + pencereNo + " gecti).");
                    }

                    return;
                }

                HataKaydet(cevap);

                // Katman 2'ye dusus — ama yalnizca cumle HALA kendi penceresine
                // aitse (bkz. YayinPayiMs).
                if (PencereGecerliMi(pencereNo))
                {
                    YerelYayinla(ozet, pencereNo, language);
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " Katman1Calistir hatasi: " + ex.Message);
            }
        }

        /// <summary>
        /// Katman 1 su an denenebilir mi? AI kapaliysa, anahtar/model yoksa
        /// veya olu API korumasi devredeyse false doner.
        /// </summary>
        private static bool Katman1KullanilabilirMi()
        {
            try
            {
                if (!YoraAyar.AiAktif)
                {
                    return false;
                }

                if (string.IsNullOrWhiteSpace(YedaAyar.ApiKey) || string.IsNullOrWhiteSpace(ModelCoz()))
                {
                    return false;
                }

                long acilis = Interlocked.Read(ref _katman1AcilisTicks);
                return acilis == 0 || DateTime.UtcNow.Ticks >= acilis;
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " Katman1KullanilabilirMi hatasi: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Model adi: <see cref="YoraAyar.CanliModel"/> &rarr; bossa
        /// <see cref="YedaAyar.ApiModel"/>. Ikisi de bossa bos string doner ve
        /// Katman 1 hic denenmez (koda gomulu model adi YASAK).
        /// </summary>
        private static string ModelCoz()
        {
            string model = (YoraAyar.CanliModel ?? string.Empty).Trim();

            if (model.Length == 0)
            {
                model = (YedaAyar.ApiModel ?? string.Empty).Trim();
            }

            return model;
        }

        /// <summary>
        /// AI'ya verilecek sure: <see cref="YoraAyar.SpikerZamanAsimiSn"/>,
        /// ancak PENCEREDEN UZUN OLAMAZ — pencere suresinden
        /// <see cref="YayinPayiMs"/> cikarilarak kirpilir.
        /// </summary>
        private static int ZamanAsimiMs(int pencereSn)
        {
            int istenen = YoraAyar.SpikerZamanAsimiSn * 1000;
            int tavan = pencereSn * 1000 - YayinPayiMs;

            if (tavan < YayinPayiMs)
            {
                tavan = YayinPayiMs;
            }

            return istenen > tavan ? tavan : istenen;
        }

        /// <summary>
        /// Basarisizligi kaydeder; ardisik esik asilirsa Katman 1'i
        /// <see cref="YoraAyar.SpikerKapaliSn"/> saniye devre disi birakir.
        /// </summary>
        private static void HataKaydet(AiCevap cevap)
        {
            try
            {
                string tip = cevap != null ? cevap.HataTipi : "bilinmeyen";
                string mesaj = cevap != null ? cevap.HataMesaji : "Cevap alinamadi.";

                // API hatasi EKRANA YANSIMAZ, yalnizca Trace'e yazilir.
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " Katman 1 basarisiz (" + tip + "): " + mesaj);

                int ardisik = Interlocked.Increment(ref _ardisikHata);

                if (ardisik >= YoraAyar.SpikerHataEsigi)
                {
                    Interlocked.Exchange(ref _ardisikHata, 0);
                    Interlocked.Exchange(ref _katman1AcilisTicks,
                        DateTime.UtcNow.AddSeconds(YoraAyar.SpikerKapaliSn).Ticks);

                    Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " Ardisik " + ardisik +
                        " basarisizlik: Katman 1 " + YoraAyar.SpikerKapaliSn +
                        " sn devre disi birakildi, yerel spikere gecildi.");
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " HataKaydet hatasi: " + ex.Message);
            }
        }

        // =====================================================================
        // Katman 2 — yerel sablon
        // =====================================================================

        private static void YerelYayinla(YoraPencereOzeti ozet, long pencereNo, string language)
        {
            try
            {
                if (!PencereGecerliMi(pencereNo))
                {
                    return;
                }

                string cumle = YoraYerelSpiker.Uret(ozet, language);

                // KATMAN 3: yerel uretici de bir sey uretemediyse SUSULUR.
                if (string.IsNullOrWhiteSpace(cumle))
                {
                    return;
                }

                Yayinla(cumle, "yerel", ozet);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " YerelYayinla hatasi: " + ex.Message);
            }
        }

        // =====================================================================
        // Yayin
        // =====================================================================

        /// <summary>
        /// Cumleyi <see cref="YoraYayinci"/> kuyruguna "spiker" tipiyle koyar.
        /// <para>
        /// Pakette <c>kaynak</c> alani ZORUNLUDUR ("ai" | "yerel"): ekran bu
        /// cumleyi bir METRIK olarak degil "YORA yorumu" olarak etiketler
        /// (Bolum 8). Faz etiketi ve senaryo kodu da pakete konur — ikisi de
        /// KODDAN gelir, modelin urettigi metinden ayiklanmaz.
        /// </para>
        /// </summary>
        private static void Yayinla(string cumle, string kaynak, YoraPencereOzeti ozet)
        {
            try
            {
                lock (_kilit)
                {
                    // Ayni cumleyi ust uste yayinlama (AI de yerel de tekrar edebilir).
                    if (string.Equals(cumle, _sonCumle, StringComparison.Ordinal))
                    {
                        return;
                    }

                    _sonCumle = cumle;
                    _sonKaynak = kaynak;
                    _sonYayinlananOzet = ozet;
                }

                YoraYayinci.Ekle(YoraYayinci.OLAY_TIPI_SPIKER, ozet.KosuId, new
                {
                    cumle = cumle,
                    kaynak = kaynak,
                    zamanUtc = ozet.BitisUtc,
                    pencereSn = ozet.PencereSn,
                    senaryoKodu = ozet.SenaryoKodu,
                    fazEtiketi = ozet.SenaryoFazEtiketi
                });
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " Yayinla hatasi: " + ex.Message);
            }
        }

        /// <summary>
        /// Verilen pencere hala guncel mi? Kosu durduysa veya yeni bir pencere
        /// acildiysa false doner — "gec gelen cevap atilir" kuralinin tek
        /// olcutu budur.
        /// </summary>
        private static bool PencereGecerliMi(long pencereNo)
        {
            return _calisiyor && Interlocked.Read(ref _pencereNo) == pencereNo;
        }

        // =====================================================================
        // API 3 — Son yayinlanan cumlenin SALT-OKUMA yansimasi
        // =====================================================================

        /// <summary>
        /// Merkez ekranindaki YORA AI spiker panelinde SU AN DURAN cumleyi ve
        /// kaynagini ("ai"/"yerel") dondurur; henuz cumle yoksa <c>null</c>.
        /// <para>
        /// Mobil kumanda (<see cref="YoraKumandaServisi.DurumOzeti"/>) bu metodu
        /// polling ile okuyup ayni cumleyi telefonda bir ticker olarak gosterir.
        /// SALT OKUMADIR: yeni bir LLM cagrisi URETMEZ, pencere sayacina
        /// dokunmaz, yalnizca kilit altinda tutulan mevcut RAM durumunu (
        /// <see cref="_sonCumle"/> / <see cref="_sonKaynak"/>) yuzeye cikarir.
        /// Kosu baslarken <see cref="Baslat"/> bu alanlari temizler.
        /// </para>
        /// Exception sizdirmaz (Bolum 10).
        /// </summary>
        public static YoraSonSpiker SonYayin()
        {
            try
            {
                lock (_kilit)
                {
                    if (string.IsNullOrEmpty(_sonCumle))
                    {
                        return null;
                    }

                    return new YoraSonSpiker
                    {
                        Cumle = _sonCumle,
                        Kaynak = _sonKaynak
                    };
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " SonYayin hatasi: " + ex.Message);
                return null;
            }
        }

        /// <summary>Son yayinlanan spiker cumlesi + kaynagi (salt-okuma yansima taşıyıcısı).</summary>
        public sealed class YoraSonSpiker
        {
            /// <summary>Ekranda duran cumle.</summary>
            public string Cumle { get; set; }

            /// <summary>Cumlenin kaynagi: "ai" | "yerel".</summary>
            public string Kaynak { get; set; }
        }

        // =====================================================================
        // Ozet uretimi
        // =====================================================================

        /// <summary>
        /// Penceredeki ham orneklerden <see cref="YoraPencereOzeti"/> uretir.
        /// Olculemeyen her alan <c>null</c> birakilir (Bolum 6); hicbir alan
        /// varsayilan/uydurma degerle doldurulmaz.
        /// </summary>
        private static YoraPencereOzeti OzetOlustur(
            List<YoraTelemetriServisi.YoraTelemetriAnlikGoruntusu> ornekler,
            DateTime baslangicUtc, DateTime bitisUtc, int pencereSn, YoraPencereOzeti onceki)
        {
            var ozet = new YoraPencereOzeti
            {
                BaslangicUtc = baslangicUtc,
                BitisUtc = bitisUtc,
                PencereSn = pencereSn,
                OrnekSayisi = ornekler != null ? ornekler.Count : 0
            };

            try
            {
                if (ozet.OrnekSayisi == 0)
                {
                    return ozet;
                }

                YoraTelemetriServisi.YoraTelemetriAnlikGoruntusu ilk = ornekler[0];
                YoraTelemetriServisi.YoraTelemetriAnlikGoruntusu son = ornekler[ornekler.Count - 1];

                // Ornek kendi KosuID'sini tasir; tasimiyorsa (Guid.Empty) kosu
                // baslarken verilen kimlige dusulur, uydurulmaz.
                if (son.KosuID != Guid.Empty)
                {
                    ozet.KosuId = son.KosuID;
                }
                else
                {
                    Guid aktif = _kosuId;
                    ozet.KosuId = aktif != Guid.Empty ? aktif : (Guid?)null;
                }

                ozet.EszamanliBaslangic = ilk.EszamanliKullanici;
                ozet.EszamanliBitis = son.EszamanliKullanici;

                ozet.IslemSaniyedeOrtalama = Math.Round(ornekler.Average(o => o.IslemSaniyede), 1);

                // Ortalama gecikme YALNIZCA islem gormus orneklerden hesaplanir:
                // 0 islemli bir saniyenin "0 ms" degeri bir olcum DEGILDIR
                // (bkz. YoraTelemetriServisi "Sifir islemli pencere").
                var gecikmeli = ornekler.Where(o => o.IslemSaniyede > 0).ToList();
                if (gecikmeli.Count > 0)
                {
                    ozet.OrtalamaGecikmeMs = (int)Math.Round(gecikmeli.Average(o => (double)o.OrtalamaGecikmeMs));
                }

                // Pencerenin "en kotu saniyesi": olculmus 1 sn'lik P95'lerin en
                // yuksegi. Ham sureler artik elde olmadigi icin yeniden yuzdelik
                // HESAPLANMAZ (bkz. YoraPencereOzeti.P95GecikmeMs).
                var p95ler = ornekler.Where(o => o.P95GecikmeMs.HasValue).Select(o => o.P95GecikmeMs.Value).ToList();
                if (p95ler.Count > 0)
                {
                    ozet.P95GecikmeMs = p95ler.Max();
                }

                ozet.IslemKapisiYuzde = son.HavuzKullanimYuzde;
                ozet.KuyrukDerinligi = son.KuyrukDerinligi;
                ozet.CpuYuzde = son.CpuYuzde;

                // Deadlock sayaci KUMULATIFTIR: penceredeki artis = son - ilk.
                int artis = son.DeadlockSayisi - ilk.DeadlockSayisi;
                ozet.DeadlockArtisi = artis >= 0 ? artis : (int?)null;

                if (onceki != null && onceki.OrtalamaGecikmeMs.HasValue && ozet.OrtalamaGecikmeMs.HasValue)
                {
                    ozet.GecikmeDegisimMs = ozet.OrtalamaGecikmeMs.Value - onceki.OrtalamaGecikmeMs.Value;
                }

                ozet.AlarmSeviyesi = AlarmSeviyesiOku();

                LoglariIsle(ozet);
            }
            catch (Exception ex)
            {
                // Kismi ozet donulur: eksik alanlar null kalir, spiker yine de
                // elindekiyle konusabilir.
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " OzetOlustur hatasi (kismi ozet): " + ex.Message);
            }

            return ozet;
        }

        /// <summary>
        /// Alarm seviyesini <see cref="YoraKumandaServisi"/>'nin PUBLIC durum
        /// ozetinden okur. GEREKCE: alarm esikleri (CPU / islem kapisi / P95)
        /// zaten orada tanimli; ucuncu bir yerde tekrarlanirsa iki ekran farkli
        /// renk gosterir. Salt-okuma bir cagridir. Deger, pencerenin SON
        /// ornegine gore hesaplanir.
        /// </summary>
        private static int? AlarmSeviyesiOku()
        {
            try
            {
                YoraKumandaServisi.KumandaDurumOzeti durum = new YoraKumandaServisi().DurumOzeti();
                return durum != null ? durum.AlarmSeviyesi : null;
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " AlarmSeviyesiOku hatasi: " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Penceredeki log kayitlarindan hata sayisini, calisan senaryoyu ve
        /// BR kodunu cikarir. Kaynak <see cref="YoraLogServisi.SonLoglari"/>
        /// RAM tamponudur; kayitlar anonim tip oldugu icin alanlar yansima ile
        /// okunur (ayni desen: <see cref="YoraYayinci"/> log seviyesi okumasi).
        /// <para>
        /// Tampon tahliye zamanlayicisiyla doldugu icin cok yeni birkac kayit
        /// bir sonraki pencerede gorunebilir; bu bir SAYIM HATASI degil, en
        /// fazla bir pencerelik gecikmedir ve toplam sayiyi degistirmez.
        /// </para>
        /// </summary>
        private static void LoglariIsle(YoraPencereOzeti ozet)
        {
            try
            {
                List<object> loglar = YoraLogServisi.SonLoglari(200);

                if (loglar == null || loglar.Count == 0)
                {
                    return;
                }

                int hata = 0;
                string senaryoKodu = null;
                string brKodu = null;

                for (int i = 0; i < loglar.Count; i++)
                {
                    object kayit = loglar[i];

                    DateTime? zaman = ZamanOku(kayit);
                    if (!zaman.HasValue || zaman.Value < ozet.BaslangicUtc || zaman.Value > ozet.BitisUtc)
                    {
                        continue;
                    }

                    if (SeviyeOku(kayit) >= YoraLogServisi.SEVIYE_HATA)
                    {
                        hata++;
                    }

                    string adaySenaryo = MetinOku(kayit, "senaryoKodu");
                    if (!string.IsNullOrWhiteSpace(adaySenaryo))
                    {
                        senaryoKodu = adaySenaryo;
                    }

                    string adayBr = MetinOku(kayit, "brKodu");
                    if (!string.IsNullOrWhiteSpace(adayBr))
                    {
                        brKodu = adayBr;
                    }
                }

                ozet.HataSayisi = hata;
                ozet.SenaryoKodu = senaryoKodu;
                ozet.BrKodu = brKodu;

                // Faz etiketi DAIMA katalogdan gelir; katalogda yoksa bos kalir
                // ve hicbir yere yazilmaz (Bolum 9).
                ozet.SenaryoFazEtiketi = senaryoKodu != null ? YoraFazKatalogu.Etiket(senaryoKodu) : null;
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " LoglariIsle hatasi: " + ex.Message);
            }
        }

        // =====================================================================
        // "Anlamli fark" kontrolu
        // =====================================================================

        /// <summary>
        /// Ozet, son YAYINLANAN ozetten anlamli olcude farkli mi?
        /// <list type="bullet">
        /// <item>Taban yoksa (kosunun ilk konusmasi): DAIMA farkli.</item>
        /// <item>Senaryo degistiyse veya alarm seviyesi degistiyse: DAIMA farkli
        /// (bunlar sayisal degil, DURUM degisimidir; esikle yumusatilmaz).</item>
        /// <item>Hata sayisi 0 iken pozitife ciktiysa (veya tersi): farkli.</item>
        /// <item>Eszamanlilik / islem hizi / P95 icin: ilgili yuzde esigi.</item>
        /// </list>
        /// Hicbiri saglanmiyorsa AI cagrisi YAPILMAZ ve pencere sessiz gecer.
        /// </summary>
        private static bool AnlamliFarkVarMi(YoraPencereOzeti yeni, YoraPencereOzeti taban)
        {
            try
            {
                if (yeni == null)
                {
                    return false;
                }

                if (taban == null)
                {
                    return true;
                }

                if (!string.Equals(yeni.SenaryoKodu ?? string.Empty, taban.SenaryoKodu ?? string.Empty,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                if (yeni.AlarmSeviyesi != taban.AlarmSeviyesi)
                {
                    return true;
                }

                if ((yeni.HataSayisi > 0) != (taban.HataSayisi > 0))
                {
                    return true;
                }

                if (yeni.DeadlockArtisi.HasValue && yeni.DeadlockArtisi.Value > 0)
                {
                    return true;
                }

                if (YuzdeFarkiAstiMi(yeni.EszamanliBitis, taban.EszamanliBitis, EszamanliFarkYuzde, 0))
                {
                    return true;
                }

                if (YuzdeFarkiAstiMi(yeni.IslemSaniyedeOrtalama, taban.IslemSaniyedeOrtalama, TpsFarkYuzde, 0m))
                {
                    return true;
                }

                if (YuzdeFarkiAstiMi(yeni.P95GecikmeMs, taban.P95GecikmeMs, P95FarkYuzde, GecikmeGurultuEsigiMs))
                {
                    return true;
                }

                if (YuzdeFarkiAstiMi(yeni.OrtalamaGecikmeMs, taban.OrtalamaGecikmeMs, P95FarkYuzde,
                        GecikmeGurultuEsigiMs))
                {
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " AnlamliFarkVarMi hatasi: " + ex.Message);

                // Karar verilemiyorsa KONUSULMAZ: kota ve tekrar korumasi bir
                // karsilastirma hatasi yuzunden devre disi kalmamalidir.
                return false;
            }
        }

        private static bool YuzdeFarkiAstiMi(int? yeni, int? taban, decimal esikYuzde, int gurultuEsigi)
        {
            if (!yeni.HasValue || !taban.HasValue)
            {
                // Bir deger olculur hale geldiyse (veya olculemez oldiysa) bu
                // basli basina bir degisimdir.
                return yeni.HasValue != taban.HasValue;
            }

            return FarkEsigiAstiMi(yeni.Value, taban.Value, esikYuzde, gurultuEsigi);
        }

        private static bool YuzdeFarkiAstiMi(decimal? yeni, decimal? taban, decimal esikYuzde, decimal gurultuEsigi)
        {
            if (!yeni.HasValue || !taban.HasValue)
            {
                return yeni.HasValue != taban.HasValue;
            }

            return FarkEsigiAstiMi(yeni.Value, taban.Value, esikYuzde, gurultuEsigi);
        }

        /// <summary>
        /// Cekirdek karsilastirma. AYRI BIR AD tasir (asiri yukleme DEGIL):
        /// <c>int</c> argumanlar <c>int?</c> asiri yuklemesine daha iyi eslesir
        /// ve ayni adla cagrilsaydi nullable sarmalayici KENDINI cagirip sonsuz
        /// dongu olustururdu.
        /// </summary>
        private static bool FarkEsigiAstiMi(decimal yeni, decimal taban, decimal esikYuzde, decimal gurultuEsigi)
        {
            decimal fark = Math.Abs(yeni - taban);

            if (fark <= gurultuEsigi)
            {
                return false;
            }

            if (taban == 0m)
            {
                // 0'dan pozitife gecmek (veya tersi) her zaman anlamlidir.
                return fark > 0m;
            }

            return fark * 100m / Math.Abs(taban) >= esikYuzde;
        }

        // =====================================================================
        // AI istem metni
        // =====================================================================

        /// <summary>
        /// Modele gonderilecek pencere ozeti metni. YALNIZCA olculmus alanlar
        /// yazilir; olculemeyen alan satiri HIC EKLENMEZ ("—" bile yazilmaz)
        /// ki model gormedigi bir metrigi anmasin (Bolum 6). Faz etiketi ve BR
        /// kodu KODDAN gelir; model bunlari uretmez, yalnizca verilirse
        /// kullanir (Bolum 9).
        /// </summary>
        private static string IstemMetni(YoraPencereOzeti o)
        {
            var sb = new StringBuilder();
            CultureInfo k = CultureInfo.InvariantCulture;

            sb.AppendLine("## PENCERE ÖZETİ (son " + o.PencereSn.ToString(k) + " saniye)");

            if (o.EszamanliBaslangic.HasValue && o.EszamanliBitis.HasValue)
            {
                sb.AppendLine("Eşzamanlı kullanıcı: " + o.EszamanliBaslangic.Value.ToString(k) +
                    " -> " + o.EszamanliBitis.Value.ToString(k));
            }
            else if (o.EszamanliBitis.HasValue)
            {
                sb.AppendLine("Eşzamanlı kullanıcı: " + o.EszamanliBitis.Value.ToString(k));
            }

            if (o.IslemSaniyedeOrtalama.HasValue)
            {
                sb.AppendLine("İşlem hızı: " + o.IslemSaniyedeOrtalama.Value.ToString("0.#", k) + "/sn");
            }

            if (o.OrtalamaGecikmeMs.HasValue)
            {
                string satir = "Ortalama gecikme: " + o.OrtalamaGecikmeMs.Value.ToString(k) + " ms";

                if (o.GecikmeDegisimMs.HasValue)
                {
                    string isaret = o.GecikmeDegisimMs.Value > 0 ? "+" : string.Empty;
                    satir += " (önceki pencereye göre " + isaret + o.GecikmeDegisimMs.Value.ToString(k) + " ms)";
                }

                sb.AppendLine(satir);
            }

            if (o.P95GecikmeMs.HasValue)
            {
                sb.AppendLine("P95 gecikme: " + o.P95GecikmeMs.Value.ToString(k) + " ms");
            }

            if (o.IslemKapisiYuzde.HasValue)
            {
                sb.AppendLine("İşlem kapısı doluluğu: %" + o.IslemKapisiYuzde.Value.ToString("0.#", k));
            }

            if (o.KuyrukDerinligi.HasValue)
            {
                sb.AppendLine("Kuyruk derinliği: " + o.KuyrukDerinligi.Value.ToString(k));
            }

            if (o.CpuYuzde.HasValue)
            {
                sb.AppendLine("CPU: %" + o.CpuYuzde.Value.ToString("0.#", k));
            }

            sb.AppendLine("Kural reddi / hata sayısı: " + o.HataSayisi.ToString(k));

            if (o.DeadlockArtisi.HasValue && o.DeadlockArtisi.Value > 0)
            {
                sb.AppendLine("Deadlock/zaman aşımı yeniden denemesi: " + o.DeadlockArtisi.Value.ToString(k));
            }

            if (o.AlarmSeviyesi.HasValue)
            {
                sb.AppendLine("Alarm seviyesi: " + o.AlarmSeviyesi.Value.ToString(k) + " (0=sakin, 3=kritik)");
            }

            if (!string.IsNullOrWhiteSpace(o.SenaryoKodu))
            {
                string satir = "Çalışan senaryo: " + o.SenaryoKodu;

                if (!string.IsNullOrWhiteSpace(o.SenaryoFazEtiketi))
                {
                    satir += " " + o.SenaryoFazEtiketi.Trim();
                }

                sb.AppendLine(satir);
            }

            if (!string.IsNullOrWhiteSpace(o.BrKodu))
            {
                sb.AppendLine("İlgili iş kuralı: " + o.BrKodu.Trim());
            }

            sb.AppendLine();
            sb.AppendLine("Bu pencereyi en fazla 2 cümlede yorumla. Yukarıda YAZMAYAN hiçbir sayıyı, " +
                          "faz numarasını veya kural kodunu kullanma.");

            return sb.ToString();
        }

        // =====================================================================
        // Metin temizligi
        // =====================================================================

        /// <summary>
        /// Model ciktisini ekrana uygun tek satira indirger: markdown/tirnak
        /// kabuklarini atar, satir sonlarini bosluga cevirir ve
        /// <see cref="CumleUstSiniri"/>'ni asan metni SON TAM CUMLEDE keser
        /// (kelime ortasinda birakmaz). Bos/anlamsiz cikti null doner ve
        /// Katman 2 devreye girer.
        /// </summary>
        private static string Temizle(string ham)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(ham))
                {
                    return null;
                }

                string metin = ham.Replace("\r", " ").Replace("\n", " ").Replace("`", string.Empty);
                metin = metin.Replace("**", string.Empty).Replace("*", string.Empty).Replace("#", string.Empty);

                while (metin.IndexOf("  ", StringComparison.Ordinal) >= 0)
                {
                    metin = metin.Replace("  ", " ");
                }

                metin = metin.Trim().Trim('"', '\'', '“', '”').Trim();

                if (metin.Length == 0)
                {
                    return null;
                }

                if (metin.Length > CumleUstSiniri)
                {
                    string kirpilan = metin.Substring(0, CumleUstSiniri);
                    int sonNokta = kirpilan.LastIndexOf('.');

                    metin = sonNokta > 40
                        ? kirpilan.Substring(0, sonNokta + 1)
                        : kirpilan.TrimEnd() + "…";
                }

                return metin;
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " Temizle hatasi: " + ex.Message);
                return null;
            }
        }

        // =====================================================================
        // Yardimcilar
        // =====================================================================

        /// <summary>Pencere uzunlugu; yapilandirma sinir disi ise guvenli araliga kirpilir.</summary>
        private static int PencereSn()
        {
            int deger = YoraAyar.CanliPencereSn;

            if (deger < PencereSnAlt) return PencereSnAlt;
            if (deger > PencereSnUst) return PencereSnUst;

            return deger;
        }

        private static DateTime? ZamanOku(object kayit)
        {
            object deger = OzellikOku(kayit, "zamanUtc");

            if (deger is DateTime)
            {
                return (DateTime)deger;
            }

            return null;
        }

        private static byte SeviyeOku(object kayit)
        {
            try
            {
                object deger = OzellikOku(kayit, "seviye");
                return deger == null ? (byte)0 : Convert.ToByte(deger);
            }
            catch (Exception)
            {
                return 0;
            }
        }

        private static string MetinOku(object kayit, string ozellikAdi)
        {
            object deger = OzellikOku(kayit, ozellikAdi);
            return deger as string;
        }

        /// <summary>
        /// Anonim tipli yayin nesnesinden bir ozelligi yansima ile okur.
        /// Bulunamazsa/okunamazsa null doner; ASLA exception firlatmaz.
        /// </summary>
        private static object OzellikOku(object kayit, string ozellikAdi)
        {
            try
            {
                if (kayit == null)
                {
                    return null;
                }

                PropertyInfo prop = kayit.GetType().GetProperty(ozellikAdi,
                    BindingFlags.Public | BindingFlags.Instance);

                return prop == null ? null : prop.GetValue(kayit, null);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
