using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Hosting;
using OBSbbs.Helpers;
using OBSbbs.Yeda.Core;
using OBSbbs.Yeda.Models;
using OBSbbs.Yora.Core;
using OBSbbs.Yora.Llm;
using OBSbbs.Yora.Models;

namespace OBSbbs.Yora.Services
{
    /// <summary>
    /// KAPANIS RAPORU URETICISI (FFB 6.2). Bir kosunun
    /// <see cref="YoraRaporPaketi"/>'ni alir, modele verilecek YAPILANDIRILMIS
    /// baglami kurar ve 9 baslikli markdown raporu uretir.
    ///
    /// <para><b>IKI KATMANLI DUSUS.</b>
    /// <list type="number">
    /// <item><b>Katman 1 — LLM:</b> <see cref="YoraAiKapisi"/> uzerinden TEK
    /// cagri; model <see cref="YoraAyar.RaporModel"/> (bossa
    /// <see cref="YedaAyar.ApiModel"/>). YEDA saglayicilari CAGRILIR,
    /// DEGISTIRILMEZ (CLAUDE_YORA.md Bolum 8).</item>
    /// <item><b>Katman 2 — Yerel analist:</b> <see cref="YoraYerelAnalist"/>.
    /// AI olmadan, PAKETTEN dogrudan yapilandirilmis rapor; 9 baslik da
    /// doldurulur, yorum yerine olcum tablolari ve kural tabanli
    /// degerlendirmeler konur.</item>
    /// </list>
    /// <b>Katman 3 YOKTUR</b> — rapor MUTLAKA uretilir; sunumun kapanisi bos
    /// kalamaz (Bolum 10).</para>
    ///
    /// <para><b>GIRDI HAZIRLIGI kalitenin belirleyicisidir.</b> Modele paketin
    /// yaninda dort sabit baglam blogu verilir: (a) golge sema/indeks bilgisi,
    /// (b) gercek kural zinciri ozeti, (c) faz katalogu, (d) ortam sinirlari.
    /// Gerekce: "hangi indeks eksik" sorusu SEMA BILGISI OLMADAN
    /// cevaplanamaz — model bilmediginde uydurur.</para>
    ///
    /// <para><b>Baglam siniri.</b> Toplam istem
    /// <see cref="YoraAyar.RaporMaksKarakter"/>'i asarsa ONCE zaman serisi
    /// dilimleri azaltilir; SENARYO BULGULARI ve BUTUNLUK KANITI ASLA
    /// KIRPILMAZ — bunlar raporun omurgasidir.</para>
    ///
    /// <para><b>Zaman asimi notu (onemli).</b>
    /// <see cref="YoraAyar.RaporZamanAsimiSn"/> bir TOPLAM BUTCEDIR. Alttaki
    /// <c>YedaHttpIstemci</c> istek basina 25 saniye ile sinirlidir ve ag
    /// hatasinda en fazla 3 deneme (1 sn + 3 sn bekleme) yapar — en kotu
    /// durumda ~79 saniye. Varsayilan 90 sn bu zinciri kapsayacak sekilde
    /// secilmistir. TEK bir istek 25 sn'yi asarsa YEDA tasima katmani zaman
    /// asimi doner ve Katman 2 devreye girer; bu YORA'nin degil tasima
    /// katmaninin sinirdir ve o dosya DEGISTIRILMEZ (Bolum 3/8).</para>
    ///
    /// <para><b>Dayaniklilik.</b> Hicbir public metot exception sizdirmaz. AI
    /// hatasi EKRANA DEGIL yalnizca Trace'e yazilir; ekrana giden tek sey
    /// raporun kendisi ve kaynak etiketidir.</para>
    /// </summary>
    public static class YoraAnalizServisi
    {
        // =====================================================================
        // Sabitler
        // =====================================================================

        /// <summary>
        /// Rapor cagrisinin cikti tavani. Spikerin 256 token'lik tavani
        /// 600-1000 kelimelik bir raporu KESERDI; bu deger o tavanin yerine
        /// yalnizca RAPOR cagrisinda kullanilir (bkz. <see cref="YoraAiKapisi.SorAsync"/>).
        /// </summary>
        private const int RaporMaksCiktiToken = 4096;

        /// <summary>RAM'de tutulan son rapor sayisi (FIFO), paket deposuyla ayni kapasite.</summary>
        private const int SonRaporKapasitesi = 5;

        /// <summary>Zaman serisi kirpma merdiveni (dilim sayilari). 0 = seri blogu hic yazilmaz.</summary>
        private static readonly int[] DilimMerdiveni = { 12, 6, 4, 3, 2, 0 };

        /// <summary>AI ciktisinin kabul edilmesi icin gereken en az uzunluk (karakter).</summary>
        private const int AsgariRaporUzunlugu = 400;

        /// <summary>AI ciktisinda aranan yapisal isaretler; en az <see cref="AsgariBaslikSayisi"/> tanesi bulunmalidir.</summary>
        private static readonly string[] BaslikIsaretleri =
        {
            "Yönetici Özeti", "Yük Profili", "Gecikme", "Eşzamanlılık",
            "İş Kuralı", "Güvenlik", "Darboğaz", "Ölçüm Sınırlılıkları", "Sonraki Adımlar"
        };

        private static readonly string[] EnglishHeadings =
        {
            "Executive Summary", "Load Profile and Saturation Analysis", "Latency and Queue Behavior",
            "Concurrency and Locking Findings", "Business Rule Verification Results", "Security Layer Observations",
            "Bottleneck Findings and Optimization Suggestions", "Measurement Limits and Validity", "Next Steps"
        };

        private const int AsgariBaslikSayisi = 3;

        private const string RaporKlasoruSanal = "~/Yora/App_Data/Raporlar";

        private static readonly CultureInfo Kultur = CultureInfo.InvariantCulture;

        private static readonly object _kilit = new object();
        private static readonly List<YoraAnalizSonucu> _sonRaporlar = new List<YoraAnalizSonucu>();

        // =====================================================================
        // BAGLAM BLOGU (a) — GOLGE SEMA. Elle yazilmis ozet; FFB1_YoraGolgeSema.sql
        // ve YoraSimSecimServisi'nden TURETILMISTIR, calisma zamaninda uretilmez.
        // GEREKCE: "hangi indeks eksik / hangi indeks kapsayici degil" sorusu
        // sema bilgisi olmadan cevaplanamaz; model bilmediginde UYDURUR.
        // =====================================================================

        private const string SemaBaglami =
@"### GÖLGE ŞEMA (dbo.YoraSim* / dbo.Yora*) — 7 tablo, EDMX'te YOKTUR, erişim ham parametreli SQL'dir

- **YoraSimDersler**(DersID **PK CLUSTERED**, DersKodu, DersAd, Kredi, Kontenjan, DoluKontenjan, BolumID, OgretmenID, OlusturmaTarihi)
  - CHECK `CK_YoraSimDersler_Kontenjan`: DoluKontenjan >= 0 AND DoluKontenjan <= Kontenjan. **Gerçek `Dersler` tablosunda bu CHECK YOKTUR** (gölgeye bilerek eklenmiştir).
  - DersID IDENTITY DEĞİLDİR; gerçek DersID taşınır. Gerçek tablolara **FK YOKTUR** (izolasyon kasıtlı).
  - BolumID veya DoluKontenjan üzerinde **NONCLUSTERED indeks YOKTUR**.
- **YoraSimOgrenciler**(OgrenciID **PK CLUSTERED**, OgrenciNo, AdSoyad, BolumID, Sinif, Gno DECIMAL(3,2), KrediLimiti, AlttanDersKodlari NVARCHAR(MAX), OlusturmaTarihi)
  - BolumID ve Gno üzerinde **indeks YOKTUR**.
  - **BasariliDersKodlari kolonu YOKTUR** — bu yüzden zincirin Adım 9 [BR-32] kuralı simüle EDİLEMEZ.
- **YoraSimDersSaatleri**(SaatID PK IDENTITY, DersID, Gun TINYINT, BaslangicSaati TIME(0), BitisSaati TIME(0))
  - `IX_YoraSimDersSaatleri_DersID`: NONCLUSTERED (DersID). **Kapsayıcı DEĞİLDİR** — Gun/BaslangicSaati/BitisSaati INCLUDE edilmemiştir, bu yüzden her çakışma kontrolü anahtar araması (key lookup) yapar.
- **YoraSimSecimleri**(SecimID PK IDENTITY, KosuID, OgrenciID, DersID, DonemID, SecimTarihi, DurumID TINYINT, AktifMi BIT, AlttanMi BIT)
  - `UX_YoraSimSecimleri_Aktif`: **UNIQUE NONCLUSTERED (KosuID, OgrenciID, DersID, DonemID) WHERE AktifMi = 1** — FİLTRELİ EŞSİZ İNDEKS. Mükerrer seçimin son savunma hattıdır; ihlali SQL 2601/2627 olarak döner ve [BR-04] sayılır.
  - `IX_YoraSimSecimleri_Kosu_Ders`: NONCLUSTERED (KosuID, DersID). **Kapsayıcı DEĞİLDİR** — DurumID/AktifMi/OgrenciID INCLUDE edilmemiştir.
  - DonemID'ye DAİMA sanal simülasyon dönem kimliği (negatif) yazılır; gerçek DonemID asla yazılmaz.
- **YoraKosulari**(KosuID PK CLUSTERED) — koşu künyesi + OzetJson.
- **YoraKosuLoglari**(LogID PK IDENTITY BIGINT; ZamanUtc **DATETIME2(3)**; IX (KosuID, ZamanUtc), IX (KosuID, Seviye)) — simülasyon log akışı. Seviye: 1=bilgi, 2=iş kuralı reddi, 3=hata, 4=kritik/güvenlik.
- **YoraMetrikOrnekleri**(OrnekID PK IDENTITY BIGINT; IX (KosuID, ZamanUtc)) — saniyede 1 örnek. **KuyrukDerinligi kolonu YOKTUR.**

### KİLİTLEME VE ATOMİK SINIR (YoraSimSecimServisi — gerçek servisin gölge ikizi)

- **Adım 0 kilidi:** `SELECT OgrenciID FROM YoraSimOgrenciler WITH (UPDLOCK, HOLDLOCK) WHERE OgrenciID = @p0`. Aynı öğrencinin eşzamanlı iki isteği kredi/çakışma kontrolünü birbirinin üzerinden atlayamasın diye alınır; HOLDLOCK nedeniyle kilit transaction sonuna kadar tutulur.
- **ATOMİK SINIR:** `UPDATE YoraSimDersler SET DoluKontenjan = DoluKontenjan + 1 WHERE DersID = @p0 AND DoluKontenjan < Kontenjan`. Koşul UPDATE ile **AYNI ifadededir** (TOCTOU açığı bu şekilde kapatılır). Etkilenen satır 0 ise [BR-08] reddi döner. LINQ'ya çevrilmez.
- **Deadlock/timeout:** IslemCalistirici + OBSbbsRetryStrategy ile yeniden denenir; hak tükenince altyapısal `YORA-DL` kodu döner (bu bir BR kodu DEĞİLDİR).
- **Yük yolu iki katmanlıdır:** Katman 1 sanal kullanıcı (tavan `Yora.MaksimumEszamanli`), Katman 2 DB kapısı (SemaphoreSlim, kapasite `Yora.MaksimumDbEszamanli`). Kuyruk derinliği = DB kapısında bekleyen istek sayısı.";

        // =====================================================================
        // BAGLAM BLOGU (b) — GERCEK ZINCIR OZETI (CLAUDE_FXB_REFERANS.md R2'den
        // turetilmis sabit metin). Model, hangi reddin hangi adimdan dogdugunu
        // ancak bu sirayi bilerek soyleyebilir.
        // =====================================================================

        private const string ZincirBaglami =
@"### GERÇEK KURAL ZİNCİRİ (Services.DersSecimServisi.DersSec) — SIRA DEĞİŞTİRİLEMEZ

| Adım | Kural | Ne kontrol edilir | Gölgedeki karşılığı |
|---|---|---|---|
| 0 | (kilit) | UPDLOCK/HOLDLOCK ile öğrenci satırı kilitlenir | Aynı |
| 1 | [BR-13] | Kimlik/yetki sınırı (IDOR): istenen öğrenci oturumun sahibi mi | Öğrenci gölge dünyanın üyesi mi |
| 2 | [BR-01] | Aktif akademik dönem var mı | Sanal dönem kimliği negatif mi (gerçek DonemID ile çakışmasın) |
| 3 | [BR-02] | Seçim penceresi açık mı (manuel kilit + tarih aralığı) | Koşu ""Calisiyor"" durumunda mı |
| 4 | [BR-03] | Öğrenci kaydı geçerli mi | Bölüm/kredi limiti bilgisi tutarlı mı |
| 5 | [BR-05] | Ders geçerli mi + bölüm/dönem uyumu | Aynı; gölgede OrtakMi kolonu olmadığı için **bir tık daha katı** |
| 6 | [BR-04] | Mükerrer seçim (AktifMi = 1) | Aynı, KosuID filtreye dahil |
| 7 | [BR-06] | Kredi limiti (GNO kademesine göre dinamik) | Limit tohumlamada gerçek servisle hesaplanıp taşınır |
| 8 | [BR-07] | Saat çakışması (SaatCakismaHelper.CakisiyorMu) | Aynı helper çağrılır, değiştirilmez |
| 9 | [BR-32] | Geçilmiş ders reddi | **UYGULANMADI** — gölge şemada BasariliDersKodlari kolonu yok |
| — | ATOMİK SINIR | Koşullu UPDATE; 0 satır ⇒ [BR-08] | Aynı |
| — | KAYIT | YoraSimSecimleri'ne INSERT (DurumID = Bekliyor) | Aynı |
| — | son savunma | Filtreli eşsiz indeks ihlali (SQL 2601/2627) ⇒ [BR-04] | Aynı |";

        // =====================================================================
        // API 1 — RaporUret
        // =====================================================================

        /// <summary>
        /// Verilen kosu icin kapanis raporunu uretir, RAM'de ve diske dondurur.
        /// Once LLM (Katman 1) denenir; basarisiz olursa yerel analist (Katman 2)
        /// devreye girer ve rapor YINE uretilir. Exception sizdirmaz.
        /// <para>
        /// Rapor paketi bulunamazsa (kosu hic dondurulmamis veya temizlik paket
        /// uretilmeden calismis) hata sonucu doner — bu tek basarisizlik
        /// dalidir ve sebebi ACIKCA soylenir.
        /// </para>
        /// </summary>
        public static async Task<SonucModel<YoraAnalizSonucu>> RaporUret(Guid kosuId, string language)
        {
            var kronometre = Stopwatch.StartNew();

            try
            {
                if (!YoraAyar.Aktif)
                {
                    return SonucModel<YoraAnalizSonucu>.HataSonuc(Ui.Text("YoraServer.YORAIsDisabled", language));
                }

                YoraRaporPaketi paket = YoraRaporPaketiServisi.Getir(kosuId);
                if (paket == null)
                {
                    return SonucModel<YoraAnalizSonucu>.HataSonuc(
                        Ui.Text("Yora.ReportPackageRequired", language));
                }

                string istem = IstemKur(paket);

                var sonuc = new YoraAnalizSonucu
                {
                    KosuID = kosuId,
                    UretimUtc = DateTime.UtcNow,
                    KullanilanKarakterSayisi = istem != null ? istem.Length : 0
                };

                string model = ModelCoz();
                string dususSebebi = Katman1Engeli(model, language);
                string markdown = null;

                if (dususSebebi == null)
                {
                    string persona = YoraPersona.AnalistMetin;
                    if (language == "en")
                    {
                        persona += Environment.NewLine +
                            "Write the report in English. Use these nine numbered section headings in order: " +
                            string.Join(" | ", EnglishHeadings) +
                            ". Retain rule and phase codes, table and column names, source names, and measured values.";
                    }

                    AiCevap cevap = await YoraAiKapisi
                        .SorAsync(persona, istem, model, ZamanAsimiMs(), RaporMaksCiktiToken)
                        .ConfigureAwait(false);

                    if (cevap != null && cevap.Basarili)
                    {
                        string aday = Temizle(cevap.Metin);

                        if (BicimGecerliMi(aday, language))
                        {
                            markdown = aday;
                            sonuc.Kaynak = "ai";
                            sonuc.ModelAdi = model;
                        }
                        else
                        {
                            dususSebebi = Ui.Text("Yora.ReportInvalidAiOutput", language);
                        }
                    }
                    else
                    {
                        dususSebebi = Ui.Text("Yora.ReportAiCallFailed", language);
                    }
                }

                if (markdown == null)
                {
                    // KATMAN 2 — rapor MUTLAKA uretilir (Katman 3 YOK).
                    Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " Kapanis raporu yerel analiste dustu: " + dususSebebi);

                    markdown = YoraYerelAnalist.Uret(paket, language);
                    sonuc.Kaynak = "yerel";
                    sonuc.ModelAdi = null;
                    sonuc.DususSebebi = dususSebebi;
                }

                kronometre.Stop();
                sonuc.UretimSureMs = kronometre.ElapsedMilliseconds;
                sonuc.Markdown = BasligiVeAltbilgiyiEkle(markdown, sonuc, paket, language);

                Dondur(sonuc);

                return SonucModel<YoraAnalizSonucu>.BasariliSonuc(sonuc,
                    Ui.Text("Yora.ReportCreated", language));
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " YoraAnalizServisi.RaporUret hatasi: " + ex.Message);
                return SonucModel<YoraAnalizSonucu>.HataSonuc(Ui.Text("Yora.ReportFailed", language));
            }
        }

        // =====================================================================
        // API 2 — Getir / SonRapor
        // =====================================================================

        /// <summary>Bir kosunun raporunu dondurur: once RAM, yoksa diskten. Bulunamazsa null.</summary>
        public static YoraAnalizSonucu Getir(Guid kosuId)
        {
            try
            {
                lock (_kilit)
                {
                    YoraAnalizSonucu ram = _sonRaporlar.FirstOrDefault(r => r.KosuID == kosuId);
                    if (ram != null)
                    {
                        return ram;
                    }
                }

                return DisktenOku(kosuId);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " YoraAnalizServisi.Getir hatasi: " + ex.Message);
                return null;
            }
        }

        /// <summary>En son uretilen rapor (RAM). Yoksa null.</summary>
        public static YoraAnalizSonucu SonRapor()
        {
            try
            {
                lock (_kilit)
                {
                    return _sonRaporlar.Count > 0 ? _sonRaporlar[_sonRaporlar.Count - 1] : null;
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " SonRapor hatasi: " + ex.Message);
                return null;
            }
        }

        // =====================================================================
        // GIRDI HAZIRLIGI — modele giden yapilandirilmis metin
        // =====================================================================

        /// <summary>
        /// Paket + dort sabit baglam blogundan tek bir yapilandirilmis istem
        /// metni kurar ve <see cref="YoraAyar.RaporMaksKarakter"/> tavanina
        /// sigdirir.
        /// <para>
        /// <b>Kirpma sirasi:</b> (1) zaman serisi dilim sayisi azaltilir
        /// (12 → 6 → 4 → 3 → 2 → 0), (2) "en sik hatalar" listesi dusurulur,
        /// (3) faz katalogu yalnizca CALISAN senaryolara indirilir.
        /// <b>Senaryo bulgulari ve butunluk kaniti ASLA kirpilmaz</b> —
        /// raporun omurgasi onlardir.
        /// </para>
        /// </summary>
        private static string IstemKur(YoraRaporPaketi paket)
        {
            int tavan = YoraAyar.RaporMaksKarakter;
            string son = null;

            for (int seviye = 0; seviye < DilimMerdiveni.Length + 2; seviye++)
            {
                int dilimSayisi = seviye < DilimMerdiveni.Length
                    ? DilimMerdiveni[seviye]
                    : 0;

                bool enSikHatalar = seviye < DilimMerdiveni.Length;
                bool tamFazKatalogu = seviye < DilimMerdiveni.Length + 1;

                son = IstemKurIc(paket, dilimSayisi, enSikHatalar, tamFazKatalogu);

                if (son.Length <= tavan)
                {
                    return son;
                }
            }

            // Tum kirpma seviyeleri tuketildi ve hala tavani asiyor: OMURGA
            // (senaryo bulgulari + butunluk kaniti) kirpilmayacagi icin metin
            // OLDUGU GIBI gonderilir ve durum Trace'e yazilir. Sessizce yarim
            // bir baglam gondermek, tavani asmaktan daha kotudur.
            Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " Rapor baglami tavani asiyor (" +
                (son != null ? son.Length : 0) + " > " + tavan +
                "); omurga kirpilmadigi icin oldugu gibi gonderiliyor.");

            return son ?? string.Empty;
        }

        private static string IstemKurIc(YoraRaporPaketi p, int dilimSayisi, bool enSikHatalar, bool tamFazKatalogu)
        {
            var sb = new StringBuilder();

            // --- A) KOSU KUNYESI ---
            sb.AppendLine("## A) KOŞU KÜNYESİ");
            sb.AppendLine("KoşuID: " + p.KosuID);
            YazVarsa(sb, "Başlangıç (UTC)", p.BaslangicUtc);
            YazVarsa(sb, "Bitiş (UTC)", p.BitisUtc);
            YazVarsa(sb, "Toplam süre (sn)", p.ToplamSureSn);
            YazVarsa(sb, "Senaryo adı", p.SenaryoAdi);
            YazVarsa(sb, "Makine", p.MakineAdi);
            YazVarsa(sb, "YORA sürümü", p.YoraSurumu);
            sb.AppendLine();

            // --- B) YUK VE PERFORMANS ---
            sb.AppendLine("## B) YÜK VE PERFORMANS ÖZETİ");
            sb.AppendLine("(Aşağıda YAZMAYAN her metrik ÖLÇÜLEMEMİŞTİR; o metrik için \"ölçülemedi\" de.)");
            YazVarsa(sb, "Maksimum eşzamanlı kullanıcı", p.MaksEszamanli);
            YazVarsa(sb, "Ortalama eşzamanlı kullanıcı", p.OrtalamaEszamanli);
            sb.AppendLine("Toplam işlem: " + p.ToplamIslem.ToString("0", Kultur));
            sb.AppendLine("Başarılı işlem: " + p.BasariliIslem.ToString("0", Kultur));
            sb.AppendLine("Reddedilen/hatalı işlem: " + p.HataliIslem.ToString("0", Kultur));
            YazVarsa(sb, "Başarı oranı (0-1)", p.BasariOrani);
            YazVarsa(sb, "Maksimum işlem hızı (tps)", p.MaksTps);
            YazVarsa(sb, "Ortalama işlem hızı (tps)", p.OrtalamaTps);
            YazVarsa(sb, "En düşük saniyelik ortalama gecikme (ms)", p.MinGecikmeMs);
            YazVarsa(sb, "Ortalama gecikme (ms)", p.OrtalamaGecikmeMs);
            YazVarsa(sb, "P95 gecikme (ms)", p.P95GecikmeMs);
            YazVarsa(sb, "P99 gecikme (ms)", p.P99GecikmeMs);
            YazVarsa(sb, "Ölçülen en yüksek gecikme (ms)", p.MaksGecikmeMs);
            YazVarsa(sb, "Maksimum kuyruk derinliği", p.MaksKuyrukDerinligi);
            YazVarsa(sb, "Toplam deadlock/zaman aşımı", p.ToplamDeadlock);
            YazVarsa(sb, "Maksimum CPU (%)", p.MaksCpuYuzde);
            sb.AppendLine("Düşürülen (kaybolan) log kaydı: " + p.DusurulenLogKaydiSayisi.ToString("0", Kultur));

            if (!p.MaksKuyrukDerinligi.HasValue)
            {
                sb.AppendLine("NOT: Kuyruk derinliği YoraMetrikOrnekleri şemasında tutulmadığı için ÖLÇÜLEMEDİ. " +
                              "Bu, kuyruk birikmediği anlamına GELMEZ.");
            }

            sb.AppendLine("NOT: Gecikme değerleri tekil işlem süreleri değil, saniyelik ortalamaların dağılımıdır.");
            sb.AppendLine();

            // --- C) ZAMAN SERISI OZETI (KIRPILABILIR) ---
            if (dilimSayisi > 0 && p.ZamanSerisiOzeti != null && p.ZamanSerisiOzeti.Count > 0)
            {
                List<YoraZamanDilimi> dilimler = DilimleriBirlestir(p.ZamanSerisiOzeti, dilimSayisi);

                sb.AppendLine("## C) ZAMAN SERİSİ EĞİLİMİ (" + dilimler.Count + " dilim)");
                sb.AppendLine("Ham örnek serisi DEĞİL, eşit dilim ortalamalarıdır.");
                sb.AppendLine("dilim | ort_eszamanli | ort_tps | ort_gecikme_ms | ornek_sayisi");

                foreach (YoraZamanDilimi d in dilimler)
                {
                    sb.AppendLine(d.Sira + " | " + N(d.OrtalamaEszamanli) + " | " + N(d.OrtalamaTps) + " | " +
                                  N(d.OrtalamaGecikmeMs) + " | " + d.OrnekSayisi);
                }

                sb.AppendLine();
            }
            else if (dilimSayisi == 0)
            {
                sb.AppendLine("## C) ZAMAN SERİSİ EĞİLİMİ");
                sb.AppendLine("Bağlam sınırı nedeniyle zaman serisi özeti bu isteme DAHİL EDİLMEDİ. " +
                              "Zaman içindeki eğilim hakkında yorum yapma.");
                sb.AppendLine();
            }

            // --- D) HATA DAGILIMI ---
            sb.AppendLine("## D) HATA VE KURAL REDDİ DAĞILIMI");
            sb.AppendLine("Seviye anlamı: 1=bilgi, 2=iş kuralı reddi (sistemin DOĞRU çalışması), 3=hata, 4=kritik/güvenlik.");

            if (p.HataSeviyeDagilimi != null && p.HataSeviyeDagilimi.Count > 0)
            {
                foreach (KeyValuePair<string, int> kv in p.HataSeviyeDagilimi)
                {
                    sb.AppendLine("Seviye " + kv.Key + ": " + kv.Value);
                }
            }
            else
            {
                sb.AppendLine("Seviye dağılımı ölçülemedi.");
            }

            if (p.HataBrDagilimi != null && p.HataBrDagilimi.Count > 0)
            {
                sb.AppendLine("BR kodu bazında (bu kodları AYNEN kullan, yenisini üretme):");
                foreach (KeyValuePair<string, int> kv in p.HataBrDagilimi)
                {
                    sb.AppendLine("  " + kv.Key + ": " + kv.Value);
                }
            }
            else
            {
                sb.AppendLine("BR kodu taşıyan kayıt yok.");
            }

            if (enSikHatalar && p.EnSikHatalar != null && p.EnSikHatalar.Count > 0)
            {
                sb.AppendLine("En sık kaydedilen olaylar:");
                foreach (YoraHataMesajOzeti h in p.EnSikHatalar)
                {
                    sb.AppendLine("  [" + h.Sayi + "x, seviye " + h.Seviye + "] " + TekSatir(h.Mesaj));
                }
            }

            sb.AppendLine();

            // --- E) SENARYO SONUCLARI (ASLA KIRPILMAZ) ---
            sb.AppendLine("## E) SENARYO SONUÇLARI (raporun 5. bölümünün kaynağı)");

            if (p.SenaryoSonuclari != null && p.SenaryoSonuclari.Count > 0)
            {
                foreach (YoraSenaryoSonucu s in p.SenaryoSonuclari)
                {
                    if (s == null)
                    {
                        continue;
                    }

                    sb.AppendLine("### " + (s.Kod ?? "(kodsuz)") + " — " + (s.Ad ?? "(adsız)"));
                    sb.AppendLine("Faz etiketi: " + (string.IsNullOrWhiteSpace(s.FazKodu) ? "(verilmedi)" : s.FazKodu));
                    sb.AppendLine("Sonuç: " + (s.Basarili ? "doğrulandı" : "doğrulanamadı"));
                    sb.AppendLine("Ölçülen süre (ms): " + s.SureMs.ToString("0", Kultur));

                    if (!s.Basarili && !string.IsNullOrWhiteSpace(s.HataMesaji))
                    {
                        sb.AppendLine("Gerekçe: " + TekSatir(s.HataMesaji));
                    }

                    if (s.Bulgular != null && s.Bulgular.Count > 0)
                    {
                        sb.AppendLine("Bulgular:");
                        foreach (string bulgu in s.Bulgular)
                        {
                            if (!string.IsNullOrWhiteSpace(bulgu))
                            {
                                sb.AppendLine("  - " + TekSatir(bulgu));
                            }
                        }
                    }

                    sb.AppendLine();
                }
            }
            else
            {
                sb.AppendLine("Bu koşuda kayda geçen senaryo çalıştırması YOK. 5. bölümde senaryo bazlı " +
                              "doğrulama yapılmadığını yaz; senaryo UYDURMA.");
                sb.AppendLine();
            }

            sb.AppendLine("[BR-32] (geçilmiş ders reddi) bu koşuda UYGULANMADI: gölge şemada " +
                          "BasariliDersKodlari kolonu yok. Yokluğunu başarı olarak yorumlama.");
            sb.AppendLine();

            // --- F) GUVENLIK ---
            sb.AppendLine("## F) GÜVENLİK KATMANI ÖLÇÜMLERİ");
            YazVarsa(sb, "Reddedilen saldırı/yetkisiz erişim denemesi", p.ReddedilenDenemeSayisi);
            YazVarsa(sb, "Çekirdeğin ürettiği gerçek IslemLoglari kaydı", p.UretilenIslemLoglariKaydi);

            if (p.ReddedilenTipDagilimi != null && p.ReddedilenTipDagilimi.Count > 0)
            {
                sb.AppendLine("Tip bazında:");
                foreach (KeyValuePair<string, int> kv in p.ReddedilenTipDagilimi)
                {
                    sb.AppendLine("  " + kv.Key + ": " + kv.Value);
                }
            }

            if (!p.ReddedilenDenemeSayisi.HasValue && !p.UretilenIslemLoglariKaydi.HasValue)
            {
                sb.AppendLine("Güvenlik ölçümü YOK. 6. bölümde bu koşuda güvenlik senaryosu ölçülmediğini yaz.");
            }

            sb.AppendLine("NOT: IslemLoglari kayıtlarını YORA üretmez; çağrılan gerçek çekirdek kodun kendi " +
                          "denetim çağrıları üretir, YORA yalnızca okur.");
            sb.AppendLine();

            // --- G) BUTUNLUK KANITI (ASLA KIRPILMAZ) ---
            sb.AppendLine("## G) BÜTÜNLÜK KANITI (raporun 8. bölümünün kaynağı)");

            if (p.GercekTabloFarki != null && p.GercekTabloFarki.Count > 0)
            {
                sb.AppendLine("Gerçek tabloların koşu öncesi/sonrası FARKI (0 = değişmedi):");
                foreach (KeyValuePair<string, long> kv in p.GercekTabloFarki)
                {
                    sb.AppendLine("  " + kv.Key + ": " + kv.Value.ToString("0", Kultur));
                }
            }
            else
            {
                sb.AppendLine("Gerçek tablo farkı ölçülemedi (koşu tabanı yakalanamamış olabilir).");
            }

            YazDogrulama(sb, "Koşu başlangıcındaki gerçek tablo sayımları", p.DogrulamaTabani);
            YazDogrulama(sb, "Temizlikten ÖNCEKİ sayımlar", p.DogrulamaAnlik);
            YazDogrulama(sb, "Temizlikten SONRAKİ sayımlar", p.DogrulamaSonrasi);
            sb.AppendLine();

            // --- H) ORTAM SINIRLARI ---
            sb.AppendLine("## H) ORTAM SINIRLARI (ölçüm hangi sınırlar altında yapıldı)");

            if (p.Ortam != null)
            {
                sb.AppendLine("Yora.MaksimumEszamanli (sanal kullanıcı tavanı): " + p.Ortam.MaksimumEszamanli);
                sb.AppendLine("Yora.MaksimumDbEszamanli (DB kapısı kapasitesi): " + p.Ortam.MaksimumDbEszamanli);
                sb.AppendLine("Yora.KumandaTavani: " + p.Ortam.KumandaTavani);
                sb.AppendLine("connectionString Max Pool Size: " +
                              (p.Ortam.MaxPoolSize.HasValue ? p.Ortam.MaxPoolSize.Value.ToString("0", Kultur) : "okunamadı"));
                sb.AppendLine("SignalR TickHz: " + p.Ortam.TickHz);
            }
            else
            {
                sb.AppendLine("Ortam künyesi okunamadı.");
            }

            sb.AppendLine();

            // --- I) SEMA BAGLAMI (sabit) ---
            sb.AppendLine("## I) ŞEMA BAĞLAMI");
            sb.AppendLine(SemaBaglami);
            sb.AppendLine();

            // --- J) ZINCIR BAGLAMI (sabit) ---
            sb.AppendLine("## J) GERÇEK ZİNCİR ÖZETİ");
            sb.AppendLine(ZincirBaglami);
            sb.AppendLine();

            // --- K) FAZ KATALOGU ---
            sb.AppendLine("## K) FAZ KATALOĞU (senaryo → faz eşleşmesi; BU EŞLEŞMELERİN DIŞINA ÇIKMA)");
            YazFazKatalogu(sb, p, tamFazKatalogu);
            sb.AppendLine();

            // --- L) GOREV ---
            sb.AppendLine("## L) GÖREV");
            sb.AppendLine("Yukarıdaki ölçümlerden, sistem talimatındaki 9 başlıklı yapıyı AYNEN kullanarak " +
                          "600-1000 kelimelik bir kapanış raporu yaz.");
            sb.AppendLine("- Yukarıda YAZMAYAN hiçbir sayıyı kullanma. Sayı türetme, tahmin etme.");
            sb.AppendLine("- Verilmemiş/ölçülemeyen bir metrik için \"ölçülemedi\" de; o metriğe dayanan " +
                          "yargı kurma.");
            sb.AppendLine("- Faz numaralarını ve [BR-XX] kodlarını yalnızca yukarıda verildiği gibi kullan; " +
                          "yenisini ÜRETME.");
            sb.AppendLine("- 8. bölümde gölge/gerçek şema ayrımını, indeks ve istatistik davranışının birebir " +
                          "aynı OLMADIĞINI ve bulguların gerçek şemada yeniden doğrulanması gerektiğini " +
                          "AÇIKÇA yaz; bu bölümü atlama veya yumuşatma.");
            sb.AppendLine("- Optimizasyon önerilerinde I) bölümündeki gerçek tablo/indeks adlarını kullan; " +
                          "emin olmadığın öneriye \"doğrulanmalı\" ekle.");
            sb.AppendLine("- Çıktı sadece raporun kendisi olsun; ön söz, kapanış nezaketi veya kod bloğu " +
                          "sarmalayıcısı ekleme.");

            return sb.ToString();
        }

        // =====================================================================
        // Baglam yardimcilari
        // =====================================================================

        /// <summary>
        /// Dilimleri hedef sayiya indirger. Bitisik dilimler, ORNEK SAYISINA
        /// GORE AGIRLIKLI ortalamayla birlestirilir — basit ortalama, farkli
        /// yogunluktaki dilimleri esit sayarak degeri BOZARDI.
        /// </summary>
        private static List<YoraZamanDilimi> DilimleriBirlestir(List<YoraZamanDilimi> kaynak, int hedef)
        {
            var sonuc = new List<YoraZamanDilimi>();

            try
            {
                if (kaynak == null || kaynak.Count == 0 || hedef <= 0)
                {
                    return sonuc;
                }

                if (kaynak.Count <= hedef)
                {
                    return new List<YoraZamanDilimi>(kaynak);
                }

                int grupBoyu = (int)Math.Ceiling((double)kaynak.Count / hedef);

                for (int i = 0; i < kaynak.Count; i += grupBoyu)
                {
                    List<YoraZamanDilimi> grup = kaynak.Skip(i).Take(grupBoyu).ToList();
                    if (grup.Count == 0)
                    {
                        continue;
                    }

                    int toplamOrnek = grup.Sum(g => g.OrnekSayisi);

                    var birlesik = new YoraZamanDilimi
                    {
                        Sira = sonuc.Count + 1,
                        BaslangicUtc = grup[0].BaslangicUtc,
                        BitisUtc = grup[grup.Count - 1].BitisUtc,
                        OrnekSayisi = toplamOrnek,
                        OrtalamaKuyruk = null
                    };

                    if (toplamOrnek > 0)
                    {
                        birlesik.OrtalamaEszamanli = AgirlikliDouble(grup, g => g.OrtalamaEszamanli);
                        birlesik.OrtalamaGecikmeMs = AgirlikliDouble(grup, g => g.OrtalamaGecikmeMs);
                        birlesik.OrtalamaTps = AgirlikliDecimal(grup, g => g.OrtalamaTps);
                    }

                    sonuc.Add(birlesik);
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " DilimleriBirlestir hatasi: " + ex.Message);
            }

            return sonuc;
        }

        private static double? AgirlikliDouble(List<YoraZamanDilimi> grup,
            Func<YoraZamanDilimi, double?> secici)
        {
            double toplam = 0d;
            int agirlik = 0;

            foreach (YoraZamanDilimi d in grup)
            {
                double? deger = secici(d);
                if (deger.HasValue && d.OrnekSayisi > 0)
                {
                    toplam += deger.Value * d.OrnekSayisi;
                    agirlik += d.OrnekSayisi;
                }
            }

            return agirlik > 0 ? (double?)Math.Round(toplam / agirlik, 2) : null;
        }

        private static decimal? AgirlikliDecimal(List<YoraZamanDilimi> grup,
            Func<YoraZamanDilimi, decimal?> secici)
        {
            decimal toplam = 0m;
            int agirlik = 0;

            foreach (YoraZamanDilimi d in grup)
            {
                decimal? deger = secici(d);
                if (deger.HasValue && d.OrnekSayisi > 0)
                {
                    toplam += deger.Value * d.OrnekSayisi;
                    agirlik += d.OrnekSayisi;
                }
            }

            return agirlik > 0 ? (decimal?)Math.Round(toplam / agirlik, 2) : null;
        }

        /// <summary>
        /// Faz katalogunu yazar. Baglam siniri zorlarsa yalnizca BU KOSUDA
        /// calisan senaryolarin satirlari yazilir; eslesme yine KODDAN gelir
        /// (Bolum 9 — AI'ya faz numarasi sordurulmaz).
        /// </summary>
        private static void YazFazKatalogu(StringBuilder sb, YoraRaporPaketi p, bool tamKatalog)
        {
            try
            {
                IReadOnlyList<YoraFazKaydi> kayitlar = YoraFazKatalogu.TumKayitlar();

                var calisanKodlar = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (p.SenaryoSonuclari != null)
                {
                    foreach (YoraSenaryoSonucu s in p.SenaryoSonuclari)
                    {
                        if (s != null && !string.IsNullOrWhiteSpace(s.Kod))
                        {
                            calisanKodlar.Add(s.Kod.Trim());
                        }
                    }
                }

                int yazilan = 0;

                foreach (YoraFazKaydi k in kayitlar)
                {
                    if (k == null)
                    {
                        continue;
                    }

                    if (!tamKatalog && !calisanKodlar.Contains(k.SenaryoKodu ?? string.Empty))
                    {
                        continue;
                    }

                    string brler = (k.BrKodlari != null && k.BrKodlari.Length > 0)
                        ? " [" + string.Join(", ", k.BrKodlari) + "]"
                        : string.Empty;

                    sb.AppendLine(k.SenaryoKodu + " -> " + k.FazKodu + " \"" + k.FazAdi + "\"" + brler);
                    yazilan++;
                }

                if (yazilan == 0)
                {
                    sb.AppendLine("(Bu koşuda çalışan senaryolar için katalog eşleşmesi yok.)");
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " YazFazKatalogu hatasi: " + ex.Message);
                sb.AppendLine("(Faz kataloğu okunamadı.)");
            }
        }

        private static void YazDogrulama(StringBuilder sb, string baslik, YoraDogrulamaRaporu rapor)
        {
            if (rapor == null)
            {
                sb.AppendLine(baslik + ": ölçülemedi.");
                return;
            }

            sb.AppendLine(baslik + ": DersSecimleri=" + rapor.DersSecimleriSatirSayisi +
                          ", Dersler.DoluKontenjan toplamı=" + rapor.DerslerDoluKontenjanToplami +
                          ", IslemLoglari=" + rapor.IslemLoglariSatirSayisi);
        }

        // =====================================================================
        // Katman 1 yardimcilari
        // =====================================================================

        /// <summary>
        /// Katman 1 su an denenebilir mi? Denenemiyorsa SEBEBI doner (bu metin
        /// <see cref="YoraAnalizSonucu.DususSebebi"/>'ne yazilir); denenebiliyorsa
        /// <c>null</c>.
        /// </summary>
        private static string Katman1Engeli(string model, string language)
        {
            try
            {
                if (!YoraAyar.AiAktif)
                {
                    return Ui.Text("Yora.ReportAiDisabled", language);
                }

                if (string.IsNullOrWhiteSpace(YedaAyar.ApiKey))
                {
                    return Ui.Text("Yora.ReportMissingKey", language);
                }

                if (string.IsNullOrWhiteSpace(model))
                {
                    return Ui.Text("Yora.ReportMissingModel", language);
                }

                return null;
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " Katman1Engeli hatasi: " + ex.Message);
                return Ui.Text("Yora.ReportAiAvailabilityUnknown", language);
            }
        }

        /// <summary>
        /// Model adi: <see cref="YoraAyar.RaporModel"/> &rarr; bossa
        /// <see cref="YedaAyar.ApiModel"/>. Ikisi de bossa bos string doner ve
        /// Katman 1 hic denenmez (koda gomulu model adi YASAK — Bolum 8).
        /// </summary>
        private static string ModelCoz()
        {
            try
            {
                string model = (YoraAyar.RaporModel ?? string.Empty).Trim();

                if (model.Length == 0)
                {
                    model = (YedaAyar.ApiModel ?? string.Empty).Trim();
                }

                return model;
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " ModelCoz hatasi: " + ex.Message);
                return string.Empty;
            }
        }

        /// <summary>
        /// Toplam sure butcesi (ms). Bkz. sinif dokumantasyonu: alttaki
        /// YEDA tasima katmani istek basina 25 sn ile sinirlidir; bu deger o
        /// zincirin (yeniden denemeler dahil) toplam ust sinirdir.
        /// </summary>
        private static int ZamanAsimiMs()
        {
            int sn = YoraAyar.RaporZamanAsimiSn;
            return sn < 1 ? 1000 : sn * 1000;
        }

        /// <summary>
        /// AI ciktisinin YAPISAL gecerliligi. Uzunluk ve baslik kontrolu; ikisi
        /// de bir icerik dogrulamasi DEGILDIR (sayilarin dogrulugunu kod
        /// denetleyemez), yalnizca "model istenen bicimde bir rapor uretti mi"
        /// sorusunu cevaplar. Gecmezse Katman 2 devreye girer.
        /// </summary>
        private static bool BicimGecerliMi(string markdown, string language)
        {
            if (string.IsNullOrWhiteSpace(markdown) || markdown.Length < AsgariRaporUzunlugu)
            {
                return false;
            }

            int bulunan = 0;

            string[] headings = language == "en" ? EnglishHeadings : BaslikIsaretleri;
            for (int i = 0; i < headings.Length; i++)
            {
                if (markdown.IndexOf(headings[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    bulunan++;
                }
            }

            return bulunan >= AsgariBaslikSayisi;
        }

        /// <summary>
        /// Model ciktisini markdown olarak kullanilabilir hale getirir: cevreleyen
        /// kod blogu carcevesi (```markdown ... ```) varsa soyulur. Icerige
        /// DOKUNULMAZ — cumle kirpma/duzeltme YAPILMAZ.
        /// </summary>
        private static string Temizle(string ham)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(ham))
                {
                    return null;
                }

                string metin = ham.Trim();

                if (metin.StartsWith("```", StringComparison.Ordinal))
                {
                    int ilkSatirSonu = metin.IndexOf('\n');
                    if (ilkSatirSonu > 0)
                    {
                        metin = metin.Substring(ilkSatirSonu + 1);
                    }

                    int sonCit = metin.LastIndexOf("```", StringComparison.Ordinal);
                    if (sonCit >= 0)
                    {
                        metin = metin.Substring(0, sonCit);
                    }
                }

                return metin.Trim();
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " Temizle hatasi: " + ex.Message);
                return null;
            }
        }

        // =====================================================================
        // Kunye basligi + kaynak altbilgisi
        // =====================================================================

        /// <summary>
        /// Raporun basina MAKINE OKUNUR bir isaretci (HTML yorumu, render'da
        /// gorunmez), sonuna da INSAN OKUNUR kaynak altbilgisi ekler.
        /// <para>
        /// Isaretci, diskten okunan bir raporun kaynagini/modelini yeniden
        /// kurabilmek icindir — <b>kaynak etiketi ZORUNLUDUR</b> (Bolum 8) ve
        /// yanindaki .md dosyasi tek basina tasindiginda da kaybolmamalidir.
        /// </para>
        /// </summary>
        private static string BasligiVeAltbilgiyiEkle(string govde, YoraAnalizSonucu s, YoraRaporPaketi p, string language)
        {
            var sb = new StringBuilder();

            sb.AppendLine("<!-- yora-rapor kosu=" + s.KosuID +
                          " kaynak=" + (s.Kaynak ?? "bilinmeyen") +
                          " model=" + (s.ModelAdi ?? "-") +
                          " uretimUtc=" + s.UretimUtc.ToString("o", Kultur) +
                          " baglamKarakter=" + s.KullanilanKarakterSayisi + " -->");
            sb.AppendLine();
            sb.AppendLine(Ui.Text("Yora.ReportHeading", language));
            sb.AppendLine();
            string scenario = p != null && !string.IsNullOrWhiteSpace(p.SenaryoAdi)
                ? " — " + p.SenaryoAdi : string.Empty;
            sb.AppendLine(string.Format(Kultur, Ui.Text("Yora.ReportRun", language), s.KosuID, scenario));
            sb.AppendLine();
            sb.AppendLine(govde ?? string.Empty);
            sb.AppendLine();
            sb.AppendLine("---");
            sb.AppendLine();

            if (string.Equals(s.Kaynak, "ai", StringComparison.Ordinal))
            {
                sb.AppendLine(string.Format(Kultur, Ui.Text("Yora.ReportAiSource", language),
                    s.ModelAdi ?? "-", s.UretimUtc.ToString("u", Kultur), s.KullanilanKarakterSayisi, s.UretimSureMs));
            }
            else
            {
                sb.AppendLine(string.Format(Kultur, Ui.Text("Yora.ReportLocalSource", language),
                    s.UretimUtc.ToString("u", Kultur), s.UretimSureMs));

                if (!string.IsNullOrWhiteSpace(s.DususSebebi))
                {
                    sb.AppendLine();
                    sb.AppendLine(string.Format(Kultur, Ui.Text("Yora.ReportFallbackReason", language), s.DususSebebi));
                }
            }

            return sb.ToString().Trim();
        }

        // =====================================================================
        // Dondurma (RAM + disk)
        // =====================================================================

        private static void Dondur(YoraAnalizSonucu sonuc)
        {
            if (sonuc == null)
            {
                return;
            }

            try
            {
                lock (_kilit)
                {
                    _sonRaporlar.RemoveAll(r => r.KosuID == sonuc.KosuID);
                    _sonRaporlar.Add(sonuc);

                    while (_sonRaporlar.Count > SonRaporKapasitesi)
                    {
                        _sonRaporlar.RemoveAt(0);
                    }
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " Rapor RAM'e alinamadi: " + ex.Message);
            }

            try
            {
                DiskeYaz(sonuc);
            }
            catch (Exception ex)
            {
                // Disk yazimi basarisiz olursa SESSIZCE gecilir: RAM kopyasi
                // sunum icin yeterlidir. Sunumu disk izni yuzunden kaybetmeyelim.
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI +
                    " Rapor diske yazilamadi (RAM kopyasi yeterli): " + ex.Message);
            }
        }

        private static void DiskeYaz(YoraAnalizSonucu sonuc)
        {
            string klasor = KlasorYolu();
            if (string.IsNullOrEmpty(klasor))
            {
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " Rapor klasoru cozulemedi; yalnizca RAM kopyasi tutuldu.");
                return;
            }

            if (!Directory.Exists(klasor))
            {
                Directory.CreateDirectory(klasor);
            }

            string ad = sonuc.UretimUtc.ToString("yyyyMMdd_HHmmss", Kultur) + "_" +
                        sonuc.KosuID.ToString("D") + ".md";

            File.WriteAllText(Path.Combine(klasor, ad), sonuc.Markdown ?? string.Empty, Encoding.UTF8);
            sonuc.DiskDosyaAdi = ad;
        }

        private static YoraAnalizSonucu DisktenOku(Guid kosuId)
        {
            string klasor = KlasorYolu();
            if (string.IsNullOrEmpty(klasor) || !Directory.Exists(klasor))
            {
                return null;
            }

            string[] adaylar = Directory.GetFiles(klasor, "*_" + kosuId.ToString("D") + ".md");
            if (adaylar.Length == 0)
            {
                return null;
            }

            string enYeni = adaylar.OrderByDescending(f => f).First();
            string metin = File.ReadAllText(enYeni, Encoding.UTF8);

            var sonuc = new YoraAnalizSonucu
            {
                KosuID = kosuId,
                Markdown = metin,
                DiskDosyaAdi = Path.GetFileName(enYeni),
                Kaynak = IsaretcidenOku(metin, "kaynak"),
                ModelAdi = IsaretcidenOku(metin, "model")
            };

            if (string.Equals(sonuc.ModelAdi, "-", StringComparison.Ordinal))
            {
                sonuc.ModelAdi = null;
            }

            return sonuc;
        }

        /// <summary>
        /// Diskten okunan raporun ilk satirindaki makine okunur isaretciden bir
        /// alani cozer (bkz. <see cref="BasligiVeAltbilgiyiEkle"/>). Bulunamazsa
        /// null doner; kaynak UYDURULMAZ.
        /// </summary>
        private static string IsaretcidenOku(string metin, string alan)
        {
            try
            {
                if (string.IsNullOrEmpty(metin))
                {
                    return null;
                }

                int basla = metin.IndexOf(alan + "=", StringComparison.Ordinal);
                if (basla < 0)
                {
                    return null;
                }

                basla += alan.Length + 1;

                int son = basla;
                while (son < metin.Length && metin[son] != ' ' && metin[son] != '\r' && metin[son] != '\n')
                {
                    son++;
                }

                string deger = metin.Substring(basla, son - basla).Trim();
                return deger.Length > 0 ? deger : null;
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " IsaretcidenOku hatasi: " + ex.Message);
                return null;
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

        // =====================================================================
        // Bicimleme yardimcilari — OLCULMEYEN ALAN SATIRI HIC YAZILMAZ (Bolum 6):
        // model gormedigi bir metrigi anamaz.
        // =====================================================================

        private static void YazVarsa(StringBuilder sb, string etiket, int? deger)
        {
            if (deger.HasValue) sb.AppendLine(etiket + ": " + deger.Value.ToString("0", Kultur));
        }

        private static void YazVarsa(StringBuilder sb, string etiket, double? deger)
        {
            if (deger.HasValue) sb.AppendLine(etiket + ": " + Math.Round(deger.Value, 2).ToString("0.##", Kultur));
        }

        private static void YazVarsa(StringBuilder sb, string etiket, decimal? deger)
        {
            if (deger.HasValue) sb.AppendLine(etiket + ": " + Math.Round(deger.Value, 2).ToString("0.##", Kultur));
        }

        private static void YazVarsa(StringBuilder sb, string etiket, DateTime? deger)
        {
            if (deger.HasValue) sb.AppendLine(etiket + ": " + deger.Value.ToString("u", Kultur));
        }

        private static void YazVarsa(StringBuilder sb, string etiket, string deger)
        {
            if (!string.IsNullOrWhiteSpace(deger)) sb.AppendLine(etiket + ": " + deger.Trim());
        }

        private static string N(double? deger)
        {
            return deger.HasValue ? Math.Round(deger.Value, 2).ToString("0.##", Kultur) : "ölçülemedi";
        }

        private static string N(decimal? deger)
        {
            return deger.HasValue ? Math.Round(deger.Value, 2).ToString("0.##", Kultur) : "ölçülemedi";
        }

        private static string TekSatir(string metin)
        {
            if (string.IsNullOrWhiteSpace(metin))
            {
                return "(bos)";
            }

            return metin.Replace("\r", " ").Replace("\n", " ").Trim();
        }
    }
}
