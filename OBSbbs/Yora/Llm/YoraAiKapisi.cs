using System;
using System.Diagnostics;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OBSbbs.Yeda.Core;
using OBSbbs.Yeda.Models;
using OBSbbs.Yeda.Services;

namespace OBSbbs.Yora.Llm
{
    /// <summary>
    /// YORA'nin AI cagri kapisi (Katman 1). Dis dunyaya tek metodu vardir:
    /// <see cref="SorAsync"/>.
    /// <para>
    /// <b>YEDA ile paylasilan (kopyalanmayan) her sey:</b> HTTP tasima katmani
    /// (tek <c>HttpClient</c>, TLS 1.2, yeniden deneme, anahtar maskeleme)
    /// <see cref="YedaHttpIstemci"/>'dendir; API anahtari
    /// <see cref="YedaAyar.ApiKey"/>'den (YORA kendi anahtar yonetimini
    /// KURMAZ); saglayici secimi <see cref="YedaAyar.AiSaglayici"/>'dendir;
    /// donen tip <see cref="AiCevap"/>'tir. YEDA dosyalarina TEK SATIR
    /// eklenmemistir.
    /// </para>
    /// <para>
    /// <b>Neden GeminiSaglayici/AnthropicSaglayici dogrudan cagrilmiyor:</b>
    /// o siniflar model adini KENDI ICLERINDE <see cref="YedaAyar.ApiModel"/>
    /// ("Yeda.Ai.Model") anahtarindan okur ve disaridan model almazlar.
    /// CLAUDE_YORA.md Bolum 8 ise canli spikerin modelinin
    /// <c>Yora.Ai.CanliModel</c>'den gelmesini ZORUNLU kilar (koda gomulu
    /// model adi YASAK). Iki kurali ayni anda saglamanin tek yolu, model
    /// adini parametre alan bu ince kapidir: yalnizca istek govdesi ve yanit
    /// ayristirmasi burada tekrarlanir, tasima/anahtar/dayaniklilik
    /// tekrarlanmaz.
    /// </para>
    /// <para>
    /// <b>Zaman asimi:</b> <see cref="YedaHttpIstemci"/>'nin 25 saniyelik
    /// sabit zaman asimi disaridan degistirilemez (ve degistirilmemelidir —
    /// YEDA'nin sohbet akisi ona bagli). Bu yuzden sure siniri ISTEMCI
    /// TARAFINDA uygulanir: <see cref="Task.WhenAny"/> ile verilen sure
    /// dolunca cagri TERK EDILIR ve zaman asimi cevabi donulur. Terk edilen
    /// istek arka planda tamamlanabilir; sonucu KULLANILMAZ (cagiran taraf
    /// zaten pencere kimligiyle "gec gelen cevabi atar" kuralini uygular).
    /// </para>
    /// SOZLESME: bu sinif ASLA exception firlatmaz; her hata
    /// <c>Basarili=false</c> olan bir <see cref="AiCevap"/>'tir.
    /// </summary>
    public static class YoraAiKapisi
    {
        private const string GeminiUrlSablonu =
            "https://generativelanguage.googleapis.com/v1beta/models/{0}:generateContent";

        private const string AnthropicUrl = "https://api.anthropic.com/v1/messages";

        /// <summary>Anthropic API surum basligi. Sabittir, tarih formatindadir.</summary>
        private const string AnthropicApiSurumu = "2023-06-01";

        /// <summary>
        /// VARSAYILAN cikti tavani. Spiker cevabi EN FAZLA 2 CUMLE oldugu icin
        /// (persona kurali) bilincli olarak dusuktur: hem kotayi hem gecikmeyi
        /// kucultur. Bu bir uzunluk KURALI degil, yalnizca guvenlik tavanidir;
        /// asil sinir persona dosyasindaki "2 cumle" kuralidir.
        /// <para>
        /// FFB 6.2 notu: kapanis raporu (600-1000 kelime) bu tavana SIGMAZ ve
        /// "token sinirinda kesildi" hatasi verirdi. Bu yuzden
        /// <see cref="SorAsync"/> tavani OPSIYONEL bir parametre olarak alir;
        /// spiker cagrisi parametreyi vermeyerek bu varsayilanda kalir,
        /// <c>YoraAnalizServisi</c> ise kendi (cok daha yuksek) tavanini gecer.
        /// </para>
        /// </summary>
        private const int MaksimumCiktiToken = 256;

        /// <summary>
        /// Ayni pencere ozetinin ayni yorumu uretmesi icin dusuk sicaklik
        /// (YEDA saglayicilariyla ayni gerekce: tutarlilik &gt; yaraticilik).
        /// </summary>
        private const double Sicaklik = 0.3;

        /// <summary>
        /// Acikca verilen (bos) serilestirme ayari. GEREKCE: JsonConvert,
        /// settings null ise global <c>JsonConvert.DefaultSettings</c>'i
        /// uygular; ana uygulama ileride camelCase bir resolver tanimlarsa
        /// "system_instruction"/"max_tokens" gibi alan adlari sessizce
        /// bozulurdu.
        /// </summary>
        private static readonly JsonSerializerSettings _serilestirmeAyari = new JsonSerializerSettings();

        /// <summary>
        /// Verilen model adiyla tek turluk bir soru gonderir.
        /// </summary>
        /// <param name="sistemTalimati">Persona metni (bkz. <see cref="Core.YoraPersona"/>).</param>
        /// <param name="kullaniciMetni">Pencere ozeti metni.</param>
        /// <param name="model">
        /// Kullanilacak model adi. Cagiran taraf bunu
        /// <c>YoraAyar.CanliModel</c> &rarr; <see cref="YedaAyar.ApiModel"/>
        /// sirasiyla cozer; bos gelirse yapilandirma hatasi donulur (koda
        /// gomulu varsayilan model adi YASAK).
        /// </param>
        /// <param name="zamanAsimiMs">
        /// Istemci tarafi sure siniri. Bu sure dolunca cagri terk edilir.
        /// <b>DIKKAT:</b> alttaki <see cref="YedaHttpIstemci"/> istek basina 25
        /// saniye ile sinirlidir ve o dosya DEGISTIRILMEZ; buradaki deger o
        /// zincirin (yeniden denemeler dahil) TOPLAM ust sinirdir, tek bir
        /// istegin suresini UZATMAZ.
        /// </param>
        /// <param name="maksCiktiToken">
        /// Modelin uretebilecegi en fazla token. Verilmezse
        /// <see cref="MaksimumCiktiToken"/> (spiker tavani) kullanilir; uzun
        /// cikti isteyen cagrilar (kapanis raporu) kendi tavanini gecer.
        /// 1'in altindaki degerler varsayilana yukseltilir.
        /// </param>
        public static async Task<AiCevap> SorAsync(string sistemTalimati, string kullaniciMetni,
            string model, int zamanAsimiMs, int maksCiktiToken = MaksimumCiktiToken)
        {
            var kronometre = Stopwatch.StartNew();

            try
            {
                string temizModel = (model ?? string.Empty).Trim();
                if (temizModel.Length == 0)
                {
                    return Hata(AiCevap.HataYapilandirma,
                        "Model adı tanımlı değil (Web.config: Yora.Ai.CanliModel / Yeda.Ai.Model).", kronometre);
                }

                string anahtar = YedaAyar.ApiKey;
                if (string.IsNullOrWhiteSpace(anahtar))
                {
                    return Hata(AiCevap.HataYapilandirma,
                        "API anahtarı tanımlı değil (YEDA_AI_KEY ortam değişkeni veya Web.config: Yeda.Ai.ApiKey).",
                        kronometre);
                }

                if (zamanAsimiMs < 1)
                {
                    zamanAsimiMs = 1;
                }

                if (maksCiktiToken < 1)
                {
                    maksCiktiToken = MaksimumCiktiToken;
                }

                bool anthropic = string.Equals(YedaAyar.AiSaglayici, "anthropic", StringComparison.OrdinalIgnoreCase);

                Task<AiCevap> cagri = anthropic
                    ? AnthropicSorAsync(temizModel, anahtar, sistemTalimati, kullaniciMetni, maksCiktiToken)
                    : GeminiSorAsync(temizModel, anahtar, sistemTalimati, kullaniciMetni, maksCiktiToken);

                Task tamamlanan = await Task.WhenAny(cagri, Task.Delay(zamanAsimiMs)).ConfigureAwait(false);

                if (tamamlanan != cagri)
                {
                    // Cagri TERK EDILDI. Arka planda tamamlanabilir; sonucu
                    // kullanilmaz. Olasi bir hatanin "unobserved exception"
                    // olarak yukselmemesi icin sessizce gozlemlenir.
                    GozlemsizHatayiYut(cagri);

                    return Hata(AiCevap.HataZamanAsimi,
                        "Model " + zamanAsimiMs + " ms içinde yanıt vermedi.", kronometre);
                }

                AiCevap cevap = await cagri.ConfigureAwait(false);

                if (cevap == null)
                {
                    return Hata(AiCevap.HataBilinmeyen, "AI sağlayıcısı boş sonuç döndürdü.", kronometre);
                }

                kronometre.Stop();
                cevap.SureMs = kronometre.ElapsedMilliseconds;
                return cevap;
            }
            catch (Exception ex)
            {
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " YoraAiKapisi.SorAsync beklenmeyen hata: " +
                    YedaHttpIstemci.Maskele(ex.Message));
                return Hata(AiCevap.HataBilinmeyen, "Beklenmeyen bir hata oluştu.", kronometre);
            }
        }

        // =====================================================================
        // Gemini
        // =====================================================================

        private static async Task<AiCevap> GeminiSorAsync(string model, string anahtar,
            string sistemTalimati, string kullaniciMetni, int maksCiktiToken)
        {
            var kronometre = Stopwatch.StartNew();

            try
            {
                string url = string.Format(GeminiUrlSablonu, Uri.EscapeDataString(model));
                string govde = GeminiGovdesi(sistemTalimati, kullaniciMetni, maksCiktiToken);

                HttpSonuc sonuc = await YedaHttpIstemci.GonderAsync(() =>
                {
                    HttpRequestMessage istek = YedaHttpIstemci.JsonIstegiKur(url, govde);

                    // Anahtar HEADER'da gonderilir, URL'e ?key= olarak KONULMAZ:
                    // URL'ler proxy/IIS loglarina yazilir, anahtar sizar.
                    istek.Headers.TryAddWithoutValidation("x-goog-api-key", anahtar);

                    return istek;
                }).ConfigureAwait(false);

                if (sonuc == null)
                {
                    return Hata(AiCevap.HataBilinmeyen, "Gemini isteğinden sonuç alınamadı.", kronometre);
                }

                if (!sonuc.YanitAlindi)
                {
                    return TasimaHatasi("gemini", sonuc, kronometre);
                }

                if (!sonuc.Basarili)
                {
                    return DurumKoduHatasi("gemini", sonuc.DurumKodu, kronometre);
                }

                return GeminiAyristir(sonuc.Govde, kronometre);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " [gemini] Beklenmeyen hata: " +
                    YedaHttpIstemci.Maskele(ex.Message));
                return Hata(AiCevap.HataBilinmeyen, "Beklenmeyen bir hata oluştu.", kronometre);
            }
        }

        private static string GeminiGovdesi(string sistemTalimati, string kullaniciMetni, int maksCiktiToken)
        {
            var govde = new
            {
                system_instruction = new
                {
                    parts = new[] { new { text = sistemTalimati ?? string.Empty } }
                },
                contents = new[]
                {
                    new
                    {
                        role = "user",
                        parts = new[] { new { text = kullaniciMetni ?? string.Empty } }
                    }
                },
                generationConfig = new
                {
                    maxOutputTokens = maksCiktiToken,
                    temperature = Sicaklik
                }
            };

            return JsonConvert.SerializeObject(govde, _serilestirmeAyari);
        }

        private static AiCevap GeminiAyristir(string ham, Stopwatch kronometre)
        {
            JObject kok;

            try
            {
                kok = JObject.Parse(ham ?? string.Empty);
            }
            catch (Exception)
            {
                return Hata(AiCevap.HataApi, "Gemini yanıtı çözümlenemedi.", kronometre);
            }

            string engelSebebi = (string)kok.SelectToken("promptFeedback.blockReason");
            JArray adaylar = kok["candidates"] as JArray;

            if (!string.IsNullOrEmpty(engelSebebi) || adaylar == null || adaylar.Count == 0)
            {
                return Hata(AiCevap.HataApi, "Yanıt filtrelendi veya boş döndü.", kronometre);
            }

            // parts dizisinin SIRASINA guvenilmez: "text" alani DOLU olan ILK parca alinir.
            string metin = null;
            JArray parcalar = adaylar[0].SelectToken("content.parts") as JArray;

            if (parcalar != null)
            {
                foreach (JToken parca in parcalar)
                {
                    string adayMetin = (string)parca["text"];
                    if (!string.IsNullOrEmpty(adayMetin))
                    {
                        metin = adayMetin;
                        break;
                    }
                }
            }

            if (string.IsNullOrEmpty(metin))
            {
                return Hata(AiCevap.HataApi, "Yanıt filtrelendi veya boş döndü.", kronometre);
            }

            // KESILMIS CEVAP YAYINLANMAZ: YEDA sohbetinde kesilen metnin sonuna
            // "…(yanıt kesildi)" eklenir cunku kullanici okumaya devam edebilir.
            // Spikerde ekranda yarim cumle kalir; kesilen cevap HATA sayilir ve
            // Katman 2 devreye girer.
            string bitisSebebi = (string)adaylar[0]["finishReason"];
            if (string.Equals(bitisSebebi, "MAX_TOKENS", StringComparison.OrdinalIgnoreCase))
            {
                return Hata(AiCevap.HataApi, "Model yanıtı token sınırında kesildi.", kronometre);
            }

            return Basarili(metin, kronometre);
        }

        // =====================================================================
        // Anthropic
        // =====================================================================

        private static async Task<AiCevap> AnthropicSorAsync(string model, string anahtar,
            string sistemTalimati, string kullaniciMetni, int maksCiktiToken)
        {
            var kronometre = Stopwatch.StartNew();

            try
            {
                string govde = AnthropicGovdesi(model, sistemTalimati, kullaniciMetni, maksCiktiToken);

                HttpSonuc sonuc = await YedaHttpIstemci.GonderAsync(() =>
                {
                    HttpRequestMessage istek = YedaHttpIstemci.JsonIstegiKur(AnthropicUrl, govde);

                    istek.Headers.TryAddWithoutValidation("x-api-key", anahtar);
                    istek.Headers.TryAddWithoutValidation("anthropic-version", AnthropicApiSurumu);

                    return istek;
                }).ConfigureAwait(false);

                if (sonuc == null)
                {
                    return Hata(AiCevap.HataBilinmeyen, "Anthropic isteğinden sonuç alınamadı.", kronometre);
                }

                if (!sonuc.YanitAlindi)
                {
                    return TasimaHatasi("anthropic", sonuc, kronometre);
                }

                if (!sonuc.Basarili)
                {
                    return DurumKoduHatasi("anthropic", sonuc.DurumKodu, kronometre);
                }

                return AnthropicAyristir(sonuc.Govde, kronometre);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " [anthropic] Beklenmeyen hata: " +
                    YedaHttpIstemci.Maskele(ex.Message));
                return Hata(AiCevap.HataBilinmeyen, "Beklenmeyen bir hata oluştu.", kronometre);
            }
        }

        private static string AnthropicGovdesi(string model, string sistemTalimati, string kullaniciMetni,
            int maksCiktiToken)
        {
            var govde = new
            {
                model = model,
                max_tokens = maksCiktiToken,
                temperature = Sicaklik,
                system = sistemTalimati ?? string.Empty,
                messages = new[]
                {
                    new { role = "user", content = kullaniciMetni ?? string.Empty }
                }
            };

            return JsonConvert.SerializeObject(govde, _serilestirmeAyari);
        }

        private static AiCevap AnthropicAyristir(string ham, Stopwatch kronometre)
        {
            JObject kok;

            try
            {
                kok = JObject.Parse(ham ?? string.Empty);
            }
            catch (Exception)
            {
                return Hata(AiCevap.HataApi, "Anthropic yanıtı çözümlenemedi.", kronometre);
            }

            JArray icerik = kok["content"] as JArray;

            if (icerik == null || icerik.Count == 0)
            {
                return Hata(AiCevap.HataApi, "Yanıt filtrelendi veya boş döndü.", kronometre);
            }

            // Dizinin sirasina guvenilmez ("thinking" gibi metin disi bloklar
            // once gelebilir): type == "text" olan ILK dolu eleman alinir.
            string metin = null;

            foreach (JToken blok in icerik)
            {
                if (!string.Equals((string)blok["type"], "text", StringComparison.Ordinal))
                {
                    continue;
                }

                string adayMetin = (string)blok["text"];
                if (!string.IsNullOrEmpty(adayMetin))
                {
                    metin = adayMetin;
                    break;
                }
            }

            if (string.IsNullOrEmpty(metin))
            {
                return Hata(AiCevap.HataApi, "Yanıt filtrelendi veya boş döndü.", kronometre);
            }

            // Bkz. GeminiAyristir: kesilmis cevap spikerde HATA sayilir.
            if (string.Equals((string)kok["stop_reason"], "max_tokens", StringComparison.OrdinalIgnoreCase))
            {
                return Hata(AiCevap.HataApi, "Model yanıtı token sınırında kesildi.", kronometre);
            }

            return Basarili(metin, kronometre);
        }

        // =====================================================================
        // Ortak hata eslemesi
        // =====================================================================

        /// <summary>
        /// Durum koduna gore KENDI mesajimizi uretir. Ham yanit govdesi
        /// hicbir kosulda disari verilmez (anahtar/veri sizintisi riski);
        /// spikerde bu mesajlar zaten yalnizca Trace'e gider, ekrana CIKMAZ.
        /// </summary>
        private static AiCevap DurumKoduHatasi(string saglayici, int kod, Stopwatch kronometre)
        {
            switch (kod)
            {
                case 400:
                case 401:
                case 403:
                    return Hata(AiCevap.HataYapilandirma,
                        saglayici + " isteği reddetti (HTTP " + kod + "): anahtar veya istek geçersiz.", kronometre);

                case 404:
                    return Hata(AiCevap.HataYapilandirma,
                        "Model adı geçersiz veya kapatılmış (Web.config: Yora.Ai.CanliModel).", kronometre);

                case 429:
                    return Hata(AiCevap.HataKota, saglayici + " istek limiti doldu.", kronometre);

                case 500:
                case 502:
                case 503:
                case 529:
                    return Hata(AiCevap.HataApi,
                        saglayici + " geçici olarak yanıt veremedi (HTTP " + kod + ").", kronometre);

                default:
                    return Hata(AiCevap.HataApi,
                        saglayici + " beklenmeyen bir durum kodu döndü (HTTP " + kod + ").", kronometre);
            }
        }

        private static AiCevap TasimaHatasi(string saglayici, HttpSonuc sonuc, Stopwatch kronometre)
        {
            if (string.Equals(sonuc.TasimaHataTipi, "zaman_asimi", StringComparison.Ordinal))
            {
                return Hata(AiCevap.HataZamanAsimi, saglayici + " zaman aşımına uğradı.", kronometre);
            }

            if (string.Equals(sonuc.TasimaHataTipi, "ag", StringComparison.Ordinal))
            {
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " [" + saglayici + "] Ag hatasi: " +
                    sonuc.TasimaHataMesaji);
                return Hata(AiCevap.HataAg, saglayici + " sunucusuna bağlanılamadı.", kronometre);
            }

            Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " [" + saglayici + "] Bilinmeyen tasima hatasi: " +
                sonuc.TasimaHataMesaji);
            return Hata(AiCevap.HataBilinmeyen, "Beklenmeyen bir hata oluştu.", kronometre);
        }

        private static AiCevap Basarili(string metin, Stopwatch kronometre)
        {
            kronometre.Stop();

            return new AiCevap
            {
                Basarili = true,
                Metin = metin,
                HataTipi = AiCevap.HataYok,
                SureMs = kronometre.ElapsedMilliseconds
            };
        }

        private static AiCevap Hata(string tip, string mesaj, Stopwatch kronometre)
        {
            kronometre.Stop();

            return new AiCevap
            {
                Basarili = false,
                Metin = null,
                HataTipi = tip,
                HataMesaji = mesaj,
                SureMs = kronometre.ElapsedMilliseconds
            };
        }

        /// <summary>
        /// Terk edilmis cagrinin olasi hatasini gozlemler. Cagri zinciri zaten
        /// exception sizdirmiyor; bu, TaskScheduler.UnobservedTaskException
        /// yoluna karsi ikinci savunma katmanidir.
        /// </summary>
        private static void GozlemsizHatayiYut(Task<AiCevap> cagri)
        {
            try
            {
                cagri.ContinueWith(t =>
                {
                    AggregateException yutulan = t.Exception;

                    if (yutulan != null)
                    {
                        Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI +
                            " Terk edilen cagri hata ile bitti (yok sayildi): " +
                            YedaHttpIstemci.Maskele(yutulan.Message));
                    }
                }, TaskContinuationOptions.OnlyOnFaulted);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " GozlemsizHatayiYut hatasi: " + ex.Message);
            }
        }
    }
}
