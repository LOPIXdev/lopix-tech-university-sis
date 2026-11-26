using System;
using System.Diagnostics;
using OBSbbs.Helpers;
using OBSbbs.Yora.Core;

namespace OBSbbs.Yora.Services
{
    /// <summary>
    /// Anonim mobil kumandanin (juri vitesi) IS KURALI katmani.
    /// <c>YoraKumandaController</c> yalnizca bu servisi cagirir; controller'da
    /// LINQ ve is kurali YOKTUR (<see cref="Controllers.YoraController"/> ile
    /// ayni desen).
    ///
    /// <para>
    /// <b>Kumandanin yetkisi SADECE vitestir.</b> Baslat / durdur / geri al /
    /// senaryo calistirma bu servisin API'sinde bilerek YOKTUR: anonim bir
    /// telefon sunumu baslatamaz, durduramaz, golge dunyayi silemez. O
    /// yetkiler oturum acmis operatorun (<see cref="Controllers.YoraController"/>)
    /// elindedir.
    /// </para>
    ///
    /// <para>
    /// <b>Tavan zinciri (CLAUDE_YORA.md Bolum 10 — motor DAIMA ust sinirlidir).</b>
    /// %100 vites <see cref="YoraAyar.KumandaTavani"/>'na karsilik gelir, ama
    /// motorun MUTLAK tavani <see cref="YoraAyar.MaksimumEszamanli"/>'dir.
    /// Bu yuzden efektif tavan <see cref="EfektifTavan"/> = bu ikisinin
    /// KUCUGUDUR; ustune bir de <see cref="YoraYukUretici.HedefiDegistir"/>
    /// kendi icinde ayni kirpmayi yapar. Kumanda motorun tavanini ASAMAZ.
    /// <see cref="YoraYukUretici"/> bu is icin DEGISTIRILMEMISTIR.
    /// </para>
    ///
    /// <para>
    /// <b>Gerceklik sozlesmesi (Bolum 6).</b> Donen "uygulanan yuzde/hedef"
    /// istenen deger degil, <see cref="YoraKosuDurumu.EszamanliHedef"/>'ten
    /// GERI OKUNAN gercek degerdir. Olculmemis metrikler (henuz telemetri
    /// ornegi alinmadiysa islem/sn, alarm) uydurulmaz, <c>null</c> doner —
    /// ekran bunlari "—" gosterir.
    /// </para>
    ///
    /// <para>
    /// Hicbir public metot exception sizdirmaz (Bolum 10).
    /// </para>
    /// </summary>
    public sealed class YoraKumandaServisi
    {
        private const string LOG_ONEKI = YoraSabitler.LOG_ONEKI + "[KUMANDA]";

        /// <summary>
        /// Vites degisiminin operator ekranina gittigi SignalR olay tipi.
        /// Zarf bicimi <see cref="YoraYayinci"/>'nin digerleriyle AYNIDIR
        /// (<c>{ tip, zamanUtc, kosuId, veri }</c>) ve akilli kisitlamaya
        /// (log-ozet) TABI DEGILDIR.
        /// <para>
        /// Sabit bilerek burada durur, <see cref="YoraYayinci"/>'ye
        /// EKLENMEMISTIR: o dosya bu gorevin dokunma listesinde degildir
        /// (CLAUDE_YORA.md "dur, sor" kurali).
        /// </para>
        /// </summary>
        public const string OLAY_TIPI_KUMANDA = "kumanda";

        // =====================================================================
        // Alarm esikleri — Yora/Scripts/yora.js AYNASI
        // =====================================================================

        /// <summary>
        /// CPU ve Islem Kapisi Dolulugu (%) icin seviye 1/2/3 esikleri.
        /// <b>yora.js icindeki <c>ALARM_YUZDE_ESIK</c> ile ayni deger olmak
        /// zorundadir</b> — biri degisirse digeri de degismelidir, aksi halde
        /// operator ekrani ile juri telefonu ayni anda farkli alarm gosterir.
        /// </summary>
        private static readonly decimal[] AlarmYuzdeEsik = { 60m, 80m, 92m };

        /// <summary>P95 gecikme (ms) icin seviye 1/2/3 esikleri. yora.js <c>ALARM_P95_ESIK</c> aynasi.</summary>
        private static readonly decimal[] AlarmP95Esik = { 500m, 1500m, 3000m };

        // =====================================================================
        // API 1 — Vites
        // =====================================================================

        /// <summary>
        /// Juri vitesi: yuzdeyi mutlak eszamanlilik hedefine cevirir, motora
        /// uygular ve sonucu operator ekranina yayinlar.
        /// <para>
        /// <paramref name="yuzde"/> disaridan (anonim istemciden) gelir,
        /// dolayisiyla GUVENILMEZ: once <c>[0, 100]</c> araligina KIRPILIR.
        /// </para>
        /// </summary>
        /// <returns>
        /// Basariliysa <see cref="KumandaVitesSonucu"/>: istenen yuzde,
        /// GERCEKTEN uygulanan yuzde ve mutlak hedef, efektif tavan.
        /// </returns>
        public SonucModel<KumandaVitesSonucu> VitesUygula(int yuzde)
        {
            try
            {
                int istenenYuzde = yuzde;

                int kirpilanYuzde = yuzde < 0 ? 0 : (yuzde > 100 ? 100 : yuzde);

                int tavan = EfektifTavan();
                int hedef = (int)(kirpilanYuzde / 100.0 * tavan);

                SonucModel motorSonucu = YoraYukUretici.Ornek.HedefiDegistir(hedef);

                if (motorSonucu == null || !motorSonucu.Basarili)
                {
                    string mesaj = motorSonucu != null && !string.IsNullOrEmpty(motorSonucu.Mesaj)
                        ? motorSonucu.Mesaj
                        : Ui.Text("YoraServer.CouldNotApplyTheLoadLevel");

                    return SonucModel<KumandaVitesSonucu>.HataSonuc(mesaj);
                }

                // GERCEK deger: motorun kendi kirpmasindan SONRAKI hedef.
                int uygulananHedef = YoraKosuDurumu.EszamanliHedef;
                int? uygulananYuzde = YuzdeyeCevir(uygulananHedef, tavan);

                var veri = new KumandaVitesSonucu
                {
                    IstenenYuzde = istenenYuzde,
                    UygulananYuzde = uygulananYuzde,
                    UygulananHedef = uygulananHedef,
                    Tavan = tavan,
                    KirpildiMi = istenenYuzde != kirpilanYuzde || uygulananHedef != hedef
                };

                Yayinla(veri);

                // Yuzde olculemiyorsa (tavan 0) sayisi UYDURULMAZ, "—" yazilir.
                string yuzdeMetni = uygulananYuzde.HasValue ? "%" + uygulananYuzde.Value : "—";

                return SonucModel<KumandaVitesSonucu>.BasariliSonuc(veri,
                    "Vites " + yuzdeMetni + Ui.Text("YoraServer.Target") + uygulananHedef + Ui.Text("YoraServer.ConcurrentUsers"));
            }
            catch (Exception ex)
            {
                Trace.TraceError(LOG_ONEKI + " VitesUygula hatasi: " + ex.Message);
                return SonucModel<KumandaVitesSonucu>.HataSonuc(Ui.Text("YoraServer.AnUnexpectedErrorOccurredWhileApplyingTheLoadLevel"));
            }
        }

        // =====================================================================
        // API 2 — Durum ozeti
        // =====================================================================

        /// <summary>
        /// Kumanda ekraninin polling ile cektigi HAFIF durum ozeti. Tum
        /// degerler olculmus kaynaklardan gelir; olculmemis olan <c>null</c>
        /// birakilir (Bolum 6). ASLA null donmez, ASLA exception sizdirmaz.
        /// </summary>
        public KumandaDurumOzeti DurumOzeti()
        {
            var ozet = new KumandaDurumOzeti
            {
                Tavan = EfektifTavan(),
                SunucuZamaniUtc = DateTime.UtcNow
            };

            try
            {
                YoraKosuAsamasi asama = YoraKosuDurumu.Durum;

                ozet.KosuDurumu = asama.ToString();
                ozet.VitesAcikMi = asama == YoraKosuAsamasi.Calisiyor;

                // --- Motorun canli, OLCULMUS durumu ---
                YoraYukUretici.YukAnlikDurumu motor = YoraYukUretici.Ornek.AnlikDurum();

                if (motor != null)
                {
                    ozet.Hedef = motor.HedefEszamanli;
                    ozet.Yuzde = YuzdeyeCevir(motor.HedefEszamanli, ozet.Tavan);
                    ozet.EszamanliKullanici = motor.CalisanGorevSayisi;
                }

                // --- Son telemetri ornegi (henuz alinmadiysa null kalir) ---
                YoraTelemetriServisi.YoraTelemetriAnlikGoruntusu goruntu =
                    YoraTelemetriServisi.AnlikGoruntu();

                if (goruntu != null)
                {
                    ozet.IslemSaniyede = goruntu.IslemSaniyede;
                    ozet.AlarmSeviyesi = AlarmSeviyesiHesapla(goruntu);
                }

                // --- Merkez'deki YORA AI spiker cumlesi (SALT-OKUMA yansima) ---
                // Yeni bir LLM cagrisi URETMEZ; YoraSpikerServisi'nin mevcut RAM
                // durumunu okur. Cumle yoksa alanlar null kalir, ekran ticker'i
                // gizler.
                YoraSpikerServisi.YoraSonSpiker spiker = YoraSpikerServisi.SonYayin();
                if (spiker != null)
                {
                    ozet.SonSpiker = spiker.Cumle;
                    ozet.SonSpikerKaynak = spiker.Kaynak;
                }

                return ozet;
            }
            catch (Exception ex)
            {
                Trace.TraceError(LOG_ONEKI + " DurumOzeti hatasi: " + ex.Message);

                // Kismi/bos ozet doner: ekran "—" gosterir, sunum durmaz.
                return ozet;
            }
        }

        // =====================================================================
        // Tavan ve yuzde donusumu
        // =====================================================================

        /// <summary>
        /// Kumandanin %100'unun karsilik geldigi GERCEK ust sinir:
        /// <c>min(Yora.KumandaTavani, Yora.MaksimumEszamanli)</c>. Kumanda
        /// tavani motor tavanindan buyuk yapilandirilmis olsa bile motor
        /// tavani kazanir (bkz. sinif dokumantasyonu "Tavan zinciri").
        /// </summary>
        public static int EfektifTavan()
        {
            try
            {
                int kumanda = YoraAyar.KumandaTavani;
                int motor = YoraAyar.MaksimumEszamanli;

                return kumanda < motor ? kumanda : motor;
            }
            catch (Exception ex)
            {
                Trace.TraceError(LOG_ONEKI + " EfektifTavan hatasi: " + ex.Message);
                return 0;
            }
        }

        /// <summary>Mutlak hedefi efektif tavana gore yuzdeye cevirir. Tavan 0 ise null (bolunemez, uydurulmaz).</summary>
        private static int? YuzdeyeCevir(int hedef, int tavan)
        {
            if (tavan <= 0)
            {
                return null;
            }

            int yuzde = (int)Math.Round(hedef * 100.0 / tavan, MidpointRounding.AwayFromZero);

            if (yuzde < 0) return 0;
            if (yuzde > 100) return 100;

            return yuzde;
        }

        // =====================================================================
        // Alarm
        // =====================================================================

        /// <summary>
        /// Uc sinyalin (CPU / Islem Kapisi Dolulugu / P95 gecikme) EN KOTUSUNU
        /// seviye olarak dondurur: 0 = sakin, 1/2/3 = artan baski.
        /// <para>
        /// <b>yora.js'ten tek farki:</b> burada HISTEREZIS YOKTUR. Operator
        /// ekranindaki histerezis, ardisik tick'ler arasinda TASINAN bir
        /// durumdur; bu servis ise durumsuzdur (her istek bagimsizdir).
        /// Esikler ayni oldugu icin iki ekran arasindaki tek fark, sinirda
        /// gidip gelen degerlerde telefonun bir tick daha erken sakinlesmesidir.
        /// </para>
        /// <para>
        /// Olculemeyen sinyal (null CPU gibi) alarmi YUKSELTMEZ ve DUSURMEZ;
        /// hicbir sinyal olculemediyse sonuc <c>null</c>'dur (ekranda "—"),
        /// 0 UYDURULMAZ.
        /// </para>
        /// </summary>
        private static int? AlarmSeviyesiHesapla(YoraTelemetriServisi.YoraTelemetriAnlikGoruntusu g)
        {
            try
            {
                int enYuksek = -1;

                enYuksek = EnBuyuk(enYuksek, SinyalSeviyesi(g.CpuYuzde, AlarmYuzdeEsik));
                enYuksek = EnBuyuk(enYuksek, SinyalSeviyesi(g.HavuzKullanimYuzde, AlarmYuzdeEsik));
                enYuksek = EnBuyuk(enYuksek, SinyalSeviyesi(g.P95GecikmeMs, AlarmP95Esik));

                return enYuksek < 0 ? (int?)null : enYuksek;
            }
            catch (Exception ex)
            {
                Trace.TraceError(LOG_ONEKI + " AlarmSeviyesiHesapla hatasi: " + ex.Message);
                return null;
            }
        }

        /// <summary>Deger yoksa -1 (sinyal devre disi); varsa asilan en yuksek esigin seviyesi (0-3).</summary>
        private static int SinyalSeviyesi(decimal? deger, decimal[] esikler)
        {
            if (!deger.HasValue)
            {
                return -1;
            }

            int seviye = 0;

            for (int i = 0; i < esikler.Length; i++)
            {
                if (deger.Value >= esikler[i])
                {
                    seviye = i + 1;
                }
            }

            return seviye;
        }

        private static int SinyalSeviyesi(int? deger, decimal[] esikler)
        {
            return SinyalSeviyesi(deger.HasValue ? (decimal?)deger.Value : null, esikler);
        }

        private static int EnBuyuk(int a, int b)
        {
            return a > b ? a : b;
        }

        // =====================================================================
        // SignalR yayini
        // =====================================================================

        /// <summary>
        /// Vites degisimini operator ekranina duyurur: juri telefondan vitesi
        /// cevirdiginde ana ekranda da gorunsun. Yayin
        /// <see cref="YoraYayinci"/> kuyruguna atilir, ANINDA gonderilmez
        /// (olay basina Clients cagrisi YASAK — Bolum 7).
        /// <para>
        /// Yayin basarisiz olursa vites degisimi GECERLIDIR: motor zaten
        /// hedefi aldi, kaybedilen yalnizca bir ekran bildirimidir.
        /// </para>
        /// </summary>
        private static void Yayinla(KumandaVitesSonucu veri)
        {
            try
            {
                YoraYayinci.Ekle(OLAY_TIPI_KUMANDA, YoraKosuDurumu.AktifKosuId, new
                {
                    kaynak = "kumanda",
                    yuzde = veri.UygulananYuzde,
                    hedef = veri.UygulananHedef,
                    tavan = veri.Tavan,
                    istenenYuzde = veri.IstenenYuzde,
                    kirpildi = veri.KirpildiMi
                });
            }
            catch (Exception ex)
            {
                Trace.TraceError(LOG_ONEKI + " Vites yayini yapilamadi (vites yine de uygulandi): " + ex.Message);
            }
        }

        // =====================================================================
        // Modeller
        // =====================================================================

        /// <summary>Bir vites degisiminin sonucu. Tum degerler UYGULANMIS gercek degerlerdir.</summary>
        public sealed class KumandaVitesSonucu
        {
            /// <summary>Istemcinin gonderdigi ham yuzde (kirpilmadan once). Teshis icin tasinir.</summary>
            public int IstenenYuzde { get; set; }

            /// <summary>Motorda GERCEKTEN olusan hedefin efektif tavana orani. Tavan 0 ise null.</summary>
            public int? UygulananYuzde { get; set; }

            /// <summary>Motorda GERCEKTEN gecerli olan mutlak eszamanlilik hedefi.</summary>
            public int UygulananHedef { get; set; }

            /// <summary>%100'un karsilik geldigi efektif tavan (bkz. <see cref="EfektifTavan"/>).</summary>
            public int Tavan { get; set; }

            /// <summary>Istenen deger aralik disi oldugu icin veya motor tavani nedeniyle kirpildi mi.</summary>
            public bool KirpildiMi { get; set; }
        }

        /// <summary>
        /// Kumanda ekraninin polling ile cektigi hafif ozet. Nullable alanlar
        /// "henuz olculmedi" demektir ve ekranda "—" gosterilmelidir.
        /// </summary>
        public sealed class KumandaDurumOzeti
        {
            /// <summary>Kosu asamasi metni (Bosta/Hazirlaniyor/Calisiyor/...).</summary>
            public string KosuDurumu { get; set; }

            /// <summary>Vites cevrilebilir mi (kosu Calisiyor mu). Ekran dugmeyi buna gore kilitler.</summary>
            public bool VitesAcikMi { get; set; }

            /// <summary>Anlik hedefin efektif tavana orani (%). Tavan 0 ise null.</summary>
            public int? Yuzde { get; set; }

            /// <summary>Anlik mutlak eszamanlilik hedefi.</summary>
            public int Hedef { get; set; }

            /// <summary>%100'un karsilik geldigi efektif tavan.</summary>
            public int Tavan { get; set; }

            /// <summary>GERCEK OLCUM: su an calisan sanal kullanici gorevi sayisi.</summary>
            public int EszamanliKullanici { get; set; }

            /// <summary>GERCEK OLCUM: son 1 saniyede tamamlanan islem sayisi. Henuz ornek yoksa null.</summary>
            public decimal? IslemSaniyede { get; set; }

            /// <summary>0-3 alarm seviyesi; hicbir sinyal olculemediyse null (bkz. <see cref="AlarmSeviyesiHesapla"/>).</summary>
            public int? AlarmSeviyesi { get; set; }

            /// <summary>
            /// Merkez ekranindaki YORA AI canli spiker cumlesi (SALT-OKUMA
            /// yansima; <see cref="YoraSpikerServisi.SonYayin"/>). Henuz cumle
            /// yayinlanmadiysa null — ekran ticker'i o zaman gizlenir.
            /// </summary>
            public string SonSpiker { get; set; }

            /// <summary>Son spiker cumlesinin kaynagi: "ai" | "yerel" | null.</summary>
            public string SonSpikerKaynak { get; set; }

            /// <summary>Sunucunun UTC zamani (ekran tazelik/saat farki gosterebilsin diye).</summary>
            public DateTime SunucuZamaniUtc { get; set; }
        }
    }
}
