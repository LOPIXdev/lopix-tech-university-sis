using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OBSbbs.Helpers;
using OBSbbs.Yeda.Core;
using OBSbbs.Yora.Core;
using OBSbbs.Yora.Models;

namespace OBSbbs.Yora.Services
{
    /// <summary>
    /// FFB 6.3 — YORA'nin BAGIMSIZ Notion istemcisi. Kapanis raporunu, YEDA'nin
    /// sayfasindan ayri bir Notion sayfasindaki "YORA TEST RAPORLARI" toggle
    /// basligi altina yazar.
    /// <para>
    /// <b>Neden <c>NotionClient</c> kullanilmiyor:</b> <c>NotionClient</c> YEDA'nin
    /// sayfa ID'sine (<c>YedaAyar.NotionSayfaId</c>) ve seans ozetinin heading_2
    /// yapisina sabitlenmistir; disaridan sayfa/hiyerarsi almaz. CLAUDE_YORA.md
    /// Bolum 3/8 uyarinca YEDA dosyalarina tek satir eklenmez. Bu yuzden —
    /// <c>YoraAiKapisi</c> deseninde oldugu gibi — paylasilan Notion token'ini
    /// (<see cref="YedaAyar.NotionToken"/>) OKUYAN, YORA'nin kendi sayfasina
    /// (<see cref="YoraAyar.NotionPageId"/>) yazan hafif bir REST istemcisi
    /// burada bagimsiz kurulur. NotionClient.cs'e ve YEDA'ya TEK SATIR
    /// eklenmemistir.
    /// </para>
    /// <para>
    /// <b>Blok hiyerarsisi:</b> sayfa altinda "YORA TEST RAPORLARI" toggle
    /// <c>heading_1</c> (yoksa sayfa sonuna olusturulur) → altina her rapor icin
    /// bir toggle <c>heading_3</c> → onun icine kunye + butunluk kaniti + rapor
    /// govdesi + dipnot.
    /// </para>
    /// <para>
    /// <b>SOZLESME:</b> <see cref="GonderAsync"/> disariya exception SIZDIRMAZ;
    /// her hata <c>SonucModel&lt;string&gt;</c>'e donusur. Basarisizlikta
    /// yerel diskteki rapor korunur (bu servis diski silmez). Token hicbir
    /// kosulda loglanmaz / hata mesajina konmaz. Gonderim ASLA otomatik
    /// degildir; yalnizca operatorun butonuyla cagrilir.
    /// </para>
    /// </summary>
    public static class YoraNotionServisi
    {
        private const string TabanUrl = "https://api.notion.com/v1";
        private const string NotionSurumu = "2022-06-28";
        private const int ZamanAsimiSaniye = 20;
        private const int MaxSayfalama = 8;

        /// <summary>Yeniden deneme bekleme sureleri (1sn, 2sn). Uzunlugu = en fazla deneme sayisi.</summary>
        private static readonly int[] BeklemeMs = { 1000, 2000 };

        private static readonly int[] TekrarDenenebilirKodlar = { 429, 500, 502, 503, 504 };

        /// <summary>Tek ornek HttpClient — soket tukenmesini onler, process boyunca yasar.</summary>
        private static readonly HttpClient _istemci;

        private static readonly CultureInfo Kultur = CultureInfo.InvariantCulture;

        static YoraNotionServisi()
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            }
            catch (Exception ex)
            {
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " [NOTION] TLS 1.2 ayarlanamadi: " + ex.Message);
            }

            _istemci = new HttpClient();
            _istemci.Timeout = TimeSpan.FromSeconds(ZamanAsimiSaniye);
        }

        // =====================================================================
        // Genel API
        // =====================================================================

        /// <summary>
        /// Verilen kosunun uretilmis kapanis raporunu Notion'a gonderir.
        /// <see cref="SonucModel{T}.Veri"/> basarida rapor blogunun (deep-link)
        /// URL'sini tasir. Exception sizdirmaz.
        /// </summary>
        public static async Task<SonucModel<string>> GonderAsync(Guid kosuId)
        {
            var kronometre = Stopwatch.StartNew();

            try
            {
                if (!YoraAyar.Aktif)
                {
                    return SonucModel<string>.HataSonuc("YORA modulu kapali.");
                }

                if (!YoraAyar.NotionAktif)
                {
                    return SonucModel<string>.HataSonuc(
                        "Notion gonderimi kapali (Web.config: Yora.Notion.Enabled=false). Rapor yerel diskte korunuyor.");
                }

                string token = (YedaAyar.NotionToken ?? string.Empty).Trim();
                if (token.Length == 0)
                {
                    return SonucModel<string>.HataSonuc(
                        "Notion token'i tanimli degil (YEDA_NOTION_TOKEN ortam degiskeni veya Web.config: Yeda.Notion.Token). Rapor yerel diskte korunuyor.");
                }

                string sayfaId = (YoraAyar.NotionPageId ?? string.Empty).Trim();
                if (sayfaId.Length == 0)
                {
                    return SonucModel<string>.HataSonuc("Notion sayfa ID'si tanimli degil (Web.config: Yora.Notion.PageId).");
                }

                YoraAnalizSonucu rapor = YoraAnalizServisi.Getir(kosuId);
                if (rapor == null || string.IsNullOrWhiteSpace(rapor.Markdown))
                {
                    return SonucModel<string>.HataSonuc(
                        "Bu kosu icin uretilmis bir kapanis raporu bulunamadi; once [KAPANIS RAPORU AL] ile rapor uretilmeli.");
                }

                YoraRaporPaketi paket = YoraRaporPaketiServisi.Getir(kosuId);

                List<object> govdeBloklari = GovdeyiKur(rapor, paket);
                string h3Baslik = BaslikKur(rapor, paket);

                string h1Id = await ToggleBasligiCozAsync(token, sayfaId).ConfigureAwait(false);
                string h3Id = await Heading3OlusturAsync(token, h1Id, h3Baslik).ConfigureAwait(false);

                int eklenen = 0;
                foreach (List<object> parca in YoraMarkdownCevirici.YuzlukParcala(govdeBloklari))
                {
                    await BloklariEkleAsync(token, h3Id, parca).ConfigureAwait(false);
                    eklenen += parca.Count;
                }

                kronometre.Stop();

                string url = "https://www.notion.so/" + Dashsiz(sayfaId) + "#" + Dashsiz(h3Id);
                Trace.TraceInformation(YoraSabitler.LOG_ONEKI_AI + " [NOTION] Rapor eklendi (" + eklenen +
                    " blok, " + kronometre.ElapsedMilliseconds + " ms).");

                return SonucModel<string>.BasariliSonuc(url,
                    "\"" + YoraAyar.NotionBaslik + "\" altina eklendi (" + eklenen + " blok).");
            }
            catch (NotionIsHatasi ex)
            {
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " [NOTION] Gonderim basarisiz: " + ex.Message);
                return SonucModel<string>.HataSonuc(ex.Message + " Rapor yerel diskte korunuyor.");
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " [NOTION] GonderAsync beklenmeyen hata: " + ex.GetType().Name);
                return SonucModel<string>.HataSonuc(
                    "Notion islemi beklenmeyen bir nedenle tamamlanamadi. Rapor yerel diskte korunuyor.");
            }
        }

        // =====================================================================
        // Govde kurulumu (kunye + butunluk + govde + dipnot)
        // =====================================================================

        private static List<object> GovdeyiKur(YoraAnalizSonucu rapor, YoraRaporPaketi paket)
        {
            var bloklar = new List<object>();

            try
            {
                // --- 1) KISA KUNYE ---
                bloklar.Add(YoraMarkdownCevirici.Heading2Blok("Kısa Künye"));
                bloklar.Add(YoraMarkdownCevirici.ParagrafBlok("**Koşu ID:** " + rapor.KosuID));

                if (paket != null)
                {
                    if (paket.BaslangicUtc.HasValue || paket.BitisUtc.HasValue)
                    {
                        bloklar.Add(YoraMarkdownCevirici.ParagrafBlok(
                            "**Zaman (UTC):** " + Zaman(paket.BaslangicUtc) + " → " + Zaman(paket.BitisUtc)));
                    }

                    if (paket.ToplamSureSn.HasValue)
                    {
                        bloklar.Add(YoraMarkdownCevirici.ParagrafBlok(
                            "**Toplam süre:** " + paket.ToplamSureSn.Value.ToString("0.#", Kultur) + " sn"));
                    }

                    if (paket.Ortam != null)
                    {
                        bloklar.Add(YoraMarkdownCevirici.ParagrafBlok(
                            "**Ortam sınırları:** MaksimumEszamanli=" + paket.Ortam.MaksimumEszamanli +
                            " · MaksimumDbEszamanli=" + paket.Ortam.MaksimumDbEszamanli +
                            " · KumandaTavani=" + paket.Ortam.KumandaTavani +
                            " · MaxPoolSize=" + (paket.Ortam.MaxPoolSize.HasValue ? paket.Ortam.MaxPoolSize.Value.ToString(Kultur) : "okunamadı") +
                            " · SignalR TickHz=" + paket.Ortam.TickHz));
                    }

                    var senaryolar = paket.SenaryoSonuclari ?? new List<YoraSenaryoSonucu>();
                    if (senaryolar.Count > 0)
                    {
                        bloklar.Add(YoraMarkdownCevirici.ParagrafBlok("**Test kodu ve tanımı:**"));
                        foreach (YoraSenaryoSonucu s in senaryolar)
                        {
                            if (s == null)
                            {
                                continue;
                            }

                            string kod = string.IsNullOrWhiteSpace(s.FazKodu) ? "—" : s.FazKodu.Trim();
                            string tanim = SenaryoTanimi(s.Kod);
                            string durum = s.Basarili ? "doğrulandı" : "doğrulanamadı";
                            bloklar.Add(YoraMarkdownCevirici.MaddeBlok(
                                "[" + kod + "] " + (s.Ad ?? s.Kod ?? "(adsız senaryo)") +
                                (tanim.Length > 0 ? " — " + tanim : string.Empty) +
                                " · " + durum + " · " + s.SureMs.ToString("0", Kultur) + " ms"));
                        }
                    }
                    else
                    {
                        bloklar.Add(YoraMarkdownCevirici.ParagrafBlok(
                            "**Test kodu ve tanımı:** Bu koşuda kayda geçen senaryo çalıştırması yok."));
                    }
                }
                else
                {
                    bloklar.Add(YoraMarkdownCevirici.ParagrafBlok(
                        "Rapor paketi bulunamadı; künye alanları eksik. (Rapor metni yine de eklendi.)"));
                }

                // --- 2) BUTUNLUK KANITI ---
                bloklar.Add(YoraMarkdownCevirici.Heading2Blok("Bütünlük Kanıtı"));
                bloklar.Add(ButunlukParagrafi(paket));

                // --- 3) RAPOR GOVDESI ---
                bloklar.Add(YoraMarkdownCevirici.Heading2Blok("Rapor Gövdesi"));
                bloklar.AddRange(YoraMarkdownCevirici.Cevir(rapor.Markdown));

                // --- 4) DIPNOT ---
                bloklar.Add(YoraMarkdownCevirici.AyracBlok());
                string kaynak = string.Equals(rapor.Kaynak, "ai", StringComparison.Ordinal) ? "AI" : "YEREL";
                bloklar.Add(YoraMarkdownCevirici.ParagrafBlok(
                    "**Üretim modeli:** " + (string.IsNullOrWhiteSpace(rapor.ModelAdi) ? "—" : rapor.ModelAdi) +
                    " · **Kaynak:** " + kaynak +
                    " · **Üretim süresi:** " + rapor.UretimSureMs + " ms" +
                    " · **Üretim (UTC):** " + rapor.UretimUtc.ToString("u", Kultur) +
                    (string.IsNullOrWhiteSpace(rapor.DususSebebi) ? string.Empty : " · Yerele düşme sebebi: " + rapor.DususSebebi)));
                bloklar.Add(YoraMarkdownCevirici.ParagrafBlok(
                    "Bu rapor bir YORA yorumudur, metrik değildir. Gölge tablolarda ölçülmüştür; bulgular gerçek şemada yeniden doğrulanmalıdır."));
            }
            catch (Exception ex)
            {
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " [NOTION] GovdeyiKur hatasi, yalnizca rapor metni gonderiliyor: " + ex.Message);
                bloklar.Clear();
                bloklar.Add(YoraMarkdownCevirici.Heading2Blok("Rapor Gövdesi"));
                bloklar.AddRange(YoraMarkdownCevirici.Cevir(rapor != null ? rapor.Markdown : string.Empty));
            }

            return bloklar;
        }

        private static object ButunlukParagrafi(YoraRaporPaketi paket)
        {
            try
            {
                if (paket != null && paket.GercekTabloFarki != null && paket.GercekTabloFarki.Count > 0)
                {
                    long ds = Oku(paket.GercekTabloFarki, "DersSecimleriSatirSayisi");
                    long dk = Oku(paket.GercekTabloFarki, "DerslerDoluKontenjanToplami");
                    long il = Oku(paket.GercekTabloFarki, "IslemLoglariSatirSayisi");

                    string ana = "Gerçek tabloların koşu öncesi/sonrası farkı (0 = hiç değişmedi): " +
                                 "**DersSecimleri = " + ds + "**, **Dersler.DoluKontenjan toplamı = " + dk + "**, " +
                                 "IslemLoglari = " + il + ".";

                    string yorum = (ds == 0 && dk == 0)
                        ? " DersSecimleri ve kontenjan değerleri değişmedi — YORA gerçek tablolara yazmadı."
                        : " UYARI: DersSecimleri/kontenjan farkı sıfır değil; bu YORA için beklenmez, incelenmeli.";

                    string ilnot = " IslemLoglari farkı, koşu başı/sonu 2 denetim kaydı ve güvenlik senaryolarının " +
                                   "ürettiği GERÇEK çekirdek denetim kayıtlarından oluşur (YORA üretmez, çağrılan kod üretir).";

                    return YoraMarkdownCevirici.ParagrafBlok(ana + yorum + ilnot);
                }

                if (paket != null && paket.DogrulamaAnlik != null)
                {
                    YoraDogrulamaRaporu a = paket.DogrulamaAnlik;
                    YoraDogrulamaRaporu t = paket.DogrulamaTabani;

                    string satir = "Temizlikten önceki gerçek tablo sayımları — DersSecimleri = " + a.DersSecimleriSatirSayisi +
                                   ", Dersler.DoluKontenjan toplamı = " + a.DerslerDoluKontenjanToplami +
                                   ", IslemLoglari = " + a.IslemLoglariSatirSayisi + ".";

                    if (t != null)
                    {
                        satir += " Koşu başındaki sayımlar — DersSecimleri = " + t.DersSecimleriSatirSayisi +
                                 ", Dersler.DoluKontenjan toplamı = " + t.DerslerDoluKontenjanToplami +
                                 ", IslemLoglari = " + t.IslemLoglariSatirSayisi + ".";
                    }

                    return YoraMarkdownCevirici.ParagrafBlok(satir);
                }

                return YoraMarkdownCevirici.ParagrafBlok(
                    "Bütünlük kanıtı ölçülemedi (koşu tabanı yakalanamamış olabilir). Gerçek tablolara yazma yapılmadığı, " +
                    "kod düzeyinde YORA'nın kırmızı bölge tablolarına salt-okur olmasıyla garanti altındadır.");
            }
            catch (Exception ex)
            {
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " [NOTION] ButunlukParagrafi hatasi: " + ex.Message);
                return YoraMarkdownCevirici.ParagrafBlok("Bütünlük kanıtı bölümü üretilemedi.");
            }
        }

        private static string BaslikKur(YoraAnalizSonucu rapor, YoraRaporPaketi paket)
        {
            try
            {
                DateTime an = (paket != null && paket.BitisUtc.HasValue)
                    ? paket.BitisUtc.Value.ToLocalTime()
                    : DateTime.Now;

                string testKodu = "YORA";
                string senaryoAd = paket != null ? paket.SenaryoAdi : null;

                if (paket != null && paket.SenaryoSonuclari != null && paket.SenaryoSonuclari.Count > 0)
                {
                    YoraSenaryoSonucu s0 = paket.SenaryoSonuclari[paket.SenaryoSonuclari.Count - 1];
                    if (s0 != null)
                    {
                        if (!string.IsNullOrWhiteSpace(s0.FazKodu)) { testKodu = s0.FazKodu.Trim(); }
                        if (string.IsNullOrWhiteSpace(senaryoAd)) { senaryoAd = s0.Ad ?? s0.Kod; }
                    }
                }

                if (string.IsNullOrWhiteSpace(senaryoAd))
                {
                    senaryoAd = "Kapanış Koşusu";
                }

                string maksK = "—";
                if (paket != null && paket.MaksEszamanli.HasValue)
                {
                    maksK = paket.MaksEszamanli.Value.ToString(Kultur);
                }
                else if (paket != null && paket.Ortam != null)
                {
                    maksK = paket.Ortam.MaksimumEszamanli.ToString(Kultur);
                }

                string tps = (paket != null && paket.MaksTps.HasValue)
                    ? Math.Round(paket.MaksTps.Value).ToString("0", Kultur)
                    : "—";

                string kaynak = string.Equals(rapor.Kaynak, "ai", StringComparison.Ordinal) ? "AI" : "YEREL";

                return an.ToString("dd.MM.yyyy HH:mm", Kultur) + " · [" + testKodu + "] " + senaryoAd +
                       " · " + maksK + " Kull. · " + tps + " İşlem/sn · " + kaynak;
            }
            catch (Exception ex)
            {
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " [NOTION] BaslikKur hatasi: " + ex.Message);
                return DateTime.Now.ToString("dd.MM.yyyy HH:mm", Kultur) + " · [YORA] Kapanış Raporu";
            }
        }

        private static string SenaryoTanimi(string senaryoKodu)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(senaryoKodu))
                {
                    return string.Empty;
                }

                YoraFazKaydi kayit = YoraFazKatalogu.Bul(senaryoKodu.Trim());
                if (kayit == null)
                {
                    return string.Empty;
                }

                if (!string.IsNullOrWhiteSpace(kayit.Aciklama))
                {
                    return kayit.Aciklama.Trim();
                }

                return string.IsNullOrWhiteSpace(kayit.FazAdi) ? string.Empty : kayit.FazAdi.Trim();
            }
            catch
            {
                return string.Empty;
            }
        }

        // =====================================================================
        // Notion hiyerarsisi
        // =====================================================================

        /// <summary>
        /// Sayfadaki "YORA TEST RAPORLARI" toggle heading_1 blogunu bulur; yoksa
        /// sayfanin sonunda toggle heading_1 olarak olusturur. Blok kimligini doner.
        /// </summary>
        private static async Task<string> ToggleBasligiCozAsync(string token, string sayfaId)
        {
            string hedefBaslik = (YoraAyar.NotionBaslik ?? "YORA TEST RAPORLARI").Trim();
            string imlec = null;

            for (int sayfa = 0; sayfa < MaxSayfalama; sayfa++)
            {
                string url = TabanUrl + "/blocks/" + Uri.EscapeDataString(sayfaId) + "/children?page_size=100";
                if (!string.IsNullOrEmpty(imlec))
                {
                    url += "&start_cursor=" + Uri.EscapeDataString(imlec);
                }

                JObject yanit = await IstekAsync(token, HttpMethod.Get, url, null).ConfigureAwait(false);

                JArray sonuclar = yanit["results"] as JArray;
                if (sonuclar != null)
                {
                    foreach (JToken bt in sonuclar)
                    {
                        JObject blok = bt as JObject;
                        if (blok == null)
                        {
                            continue;
                        }

                        string tip = (string)blok["type"];
                        if (!string.Equals(tip, "heading_1", StringComparison.Ordinal) &&
                            !string.Equals(tip, "heading_2", StringComparison.Ordinal) &&
                            !string.Equals(tip, "heading_3", StringComparison.Ordinal))
                        {
                            continue;
                        }

                        string metin = DuzMetin(blok[tip] as JObject);
                        if (string.Equals(metin.Trim(), hedefBaslik, StringComparison.OrdinalIgnoreCase))
                        {
                            string id = (string)blok["id"];
                            if (!string.IsNullOrEmpty(id))
                            {
                                return id;
                            }
                        }
                    }
                }

                bool devam = yanit.Value<bool?>("has_more") == true;
                imlec = (string)yanit["next_cursor"];
                if (!devam || string.IsNullOrEmpty(imlec))
                {
                    break;
                }
            }

            // Bulunamadi: sayfa sonuna toggle heading_1 olustur.
            var govde = new Dictionary<string, object>
            {
                { "children", new object[] { ToggleBaslikBlok("heading_1", hedefBaslik) } }
            };

            JObject olustur = await IstekAsync(token, new HttpMethod("PATCH"),
                TabanUrl + "/blocks/" + Uri.EscapeDataString(sayfaId) + "/children",
                JsonConvert.SerializeObject(govde)).ConfigureAwait(false);

            string yeniId = IlkSonucId(olustur);
            if (string.IsNullOrEmpty(yeniId))
            {
                throw new NotionIsHatasi("Hedef başlık oluşturuldu ancak Notion blok kimliği dönmedi.");
            }

            return yeniId;
        }

        /// <summary>
        /// Verilen heading_1 blogunun altina, rapor icin bos bir toggle
        /// heading_3 olusturur ve kimligini doner (icerik daha sonra 100'luk
        /// parcalar halinde eklenir).
        /// </summary>
        private static async Task<string> Heading3OlusturAsync(string token, string h1Id, string baslik)
        {
            var govde = new Dictionary<string, object>
            {
                { "children", new object[] { ToggleBaslikBlok("heading_3", baslik) } }
            };

            JObject yanit = await IstekAsync(token, new HttpMethod("PATCH"),
                TabanUrl + "/blocks/" + Uri.EscapeDataString(h1Id) + "/children",
                JsonConvert.SerializeObject(govde)).ConfigureAwait(false);

            string id = IlkSonucId(yanit);
            if (string.IsNullOrEmpty(id))
            {
                throw new NotionIsHatasi("Rapor başlığı oluşturuldu ancak Notion blok kimliği dönmedi.");
            }

            return id;
        }

        private static async Task BloklariEkleAsync(string token, string ustBlokId, List<object> bloklar)
        {
            if (bloklar == null || bloklar.Count == 0)
            {
                return;
            }

            string govde = JsonConvert.SerializeObject(new Dictionary<string, object> { { "children", bloklar } });

            await IstekAsync(token, new HttpMethod("PATCH"),
                TabanUrl + "/blocks/" + Uri.EscapeDataString(ustBlokId) + "/children",
                govde).ConfigureAwait(false);
        }

        private static object ToggleBaslikBlok(string tip, string baslik)
        {
            var govde = new Dictionary<string, object>
            {
                {
                    "rich_text", new object[]
                    {
                        new Dictionary<string, object>
                        {
                            { "type", "text" },
                            { "text", new Dictionary<string, object> { { "content", Kirp(baslik, 1900) } } }
                        }
                    }
                },
                { "is_toggleable", true }
            };

            return new Dictionary<string, object>
            {
                { "object", "block" },
                { "type", tip },
                { tip, govde }
            };
        }

        // =====================================================================
        // HTTP katmani (retry: 1sn + 2sn, en fazla 2 tekrar)
        // =====================================================================

        private static async Task<JObject> IstekAsync(string token, HttpMethod yontem, string url, string jsonGovde)
        {
            HttpDeneme son = null;

            for (int deneme = 0; deneme <= BeklemeMs.Length; deneme++)
            {
                if (deneme > 0)
                {
                    await Task.Delay(BeklemeMs[deneme - 1]).ConfigureAwait(false);
                }

                son = await TekDenemeAsync(token, yontem, url, jsonGovde).ConfigureAwait(false);

                if (!TekrarDenenirMi(son))
                {
                    break;
                }
            }

            if (son == null)
            {
                throw new NotionIsHatasi("Notion'a istek gönderilemedi.");
            }

            if (!son.YanitAlindi)
            {
                throw new NotionIsHatasi(son.TasimaHataMesaji);
            }

            if (!son.Basarili)
            {
                throw new NotionIsHatasi(DurumKoduMesaji(son.DurumKodu));
            }

            try
            {
                return string.IsNullOrWhiteSpace(son.Govde) ? new JObject() : JObject.Parse(son.Govde);
            }
            catch (JsonException)
            {
                throw new NotionIsHatasi("Notion yanıtı okunamadı (geçersiz JSON).");
            }
        }

        private static async Task<HttpDeneme> TekDenemeAsync(string token, HttpMethod yontem, string url, string jsonGovde)
        {
            try
            {
                using (var istek = new HttpRequestMessage(yontem, url))
                {
                    istek.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                    istek.Headers.Add("Notion-Version", NotionSurumu);

                    if (jsonGovde != null)
                    {
                        istek.Content = new StringContent(jsonGovde, Encoding.UTF8, "application/json");
                    }

                    using (HttpResponseMessage yanit = await _istemci.SendAsync(istek).ConfigureAwait(false))
                    {
                        string govde = string.Empty;
                        if (yanit.Content != null)
                        {
                            govde = await yanit.Content.ReadAsStringAsync().ConfigureAwait(false);
                        }

                        return new HttpDeneme
                        {
                            YanitAlindi = true,
                            Basarili = yanit.IsSuccessStatusCode,
                            DurumKodu = (int)yanit.StatusCode,
                            Govde = govde
                        };
                    }
                }
            }
            catch (TaskCanceledException)
            {
                return new HttpDeneme
                {
                    TasimaHataMesaji = "Notion isteği " + ZamanAsimiSaniye + " saniyede tamamlanmadı."
                };
            }
            catch (HttpRequestException)
            {
                return new HttpDeneme { TasimaHataMesaji = "Notion'a bağlanılamadı (ağ hatası)." };
            }
            catch (Exception ex)
            {
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " [NOTION] Istek hatasi: " + ex.GetType().Name);
                return new HttpDeneme { TasimaHataMesaji = "Notion isteği tamamlanamadı." };
            }
        }

        private static bool TekrarDenenirMi(HttpDeneme deneme)
        {
            if (deneme == null)
            {
                return false;
            }

            // Tasima hatasi (timeout/ag) da yeniden denenir — 1sn/2sn artan bekleme.
            if (!deneme.YanitAlindi)
            {
                return true;
            }

            if (deneme.Basarili)
            {
                return false;
            }

            for (int i = 0; i < TekrarDenenebilirKodlar.Length; i++)
            {
                if (deneme.DurumKodu == TekrarDenenebilirKodlar[i])
                {
                    return true;
                }
            }

            return false;
        }

        private static string DurumKoduMesaji(int kod)
        {
            switch (kod)
            {
                case 400: return "Notion blok formatını reddetti (HTTP 400).";
                case 401: return "Notion token'ı geçersiz (HTTP 401).";
                case 403: return "Integration bu sayfaya bağlı değil; Notion'da sayfa > ⋯ > Connections'tan YORA integration'ını ekleyin (HTTP 403).";
                case 404: return "Notion sayfa ID'si bulunamadı veya erişim yok (HTTP 404).";
                case 409: return "Notion eşzamanlı düzenleme çakışması bildirdi (HTTP 409).";
                case 429: return "Notion istek limiti aşıldı, birkaç dakika sonra tekrar deneyin (HTTP 429).";
                default: return "Notion beklenmeyen bir yanıt döndürdü (HTTP " + kod + ").";
            }
        }

        // =====================================================================
        // Yardimcilar
        // =====================================================================

        private static string DuzMetin(JObject blokGovdesi)
        {
            if (blokGovdesi == null)
            {
                return string.Empty;
            }

            JArray zengin = blokGovdesi["rich_text"] as JArray;
            if (zengin == null)
            {
                return string.Empty;
            }

            var sb = new StringBuilder();
            foreach (JToken parca in zengin)
            {
                string t = (string)parca["plain_text"];
                if (!string.IsNullOrEmpty(t))
                {
                    sb.Append(t);
                }
            }

            return sb.ToString();
        }

        private static string IlkSonucId(JObject yanit)
        {
            JArray sonuclar = yanit == null ? null : yanit["results"] as JArray;
            if (sonuclar == null || sonuclar.Count == 0)
            {
                return null;
            }

            return (string)sonuclar[0]["id"];
        }

        private static long Oku(Dictionary<string, long> sozluk, string anahtar)
        {
            long v;
            return sozluk != null && sozluk.TryGetValue(anahtar, out v) ? v : 0L;
        }

        private static string Zaman(DateTime? d)
        {
            return d.HasValue ? d.Value.ToString("u", Kultur) : "—";
        }

        private static string Dashsiz(string s)
        {
            return string.IsNullOrEmpty(s) ? s : s.Replace("-", string.Empty);
        }

        private static string Kirp(string s, int uzunluk)
        {
            if (string.IsNullOrEmpty(s))
            {
                return string.Empty;
            }

            return s.Length <= uzunluk ? s : s.Substring(0, uzunluk);
        }

        // =====================================================================
        // Ic tipler
        // =====================================================================

        private sealed class HttpDeneme
        {
            public bool YanitAlindi { get; set; }
            public bool Basarili { get; set; }
            public int DurumKodu { get; set; }
            public string Govde { get; set; }
            public string TasimaHataMesaji { get; set; }
        }

        /// <summary>Sinif ICINDE hata tasimak icin ozel istisna; disariya ASLA cikmaz.</summary>
        private sealed class NotionIsHatasi : Exception
        {
            public NotionIsHatasi(string mesaj) : base(mesaj) { }
        }
    }
}
