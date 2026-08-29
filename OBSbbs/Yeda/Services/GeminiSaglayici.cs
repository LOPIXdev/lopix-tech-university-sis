using System;
using System.Diagnostics;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OBSbbs.Yeda.Core;
using OBSbbs.Yeda.Models;

namespace OBSbbs.Yeda.Services
{
    /// <summary>
    /// Google Gemini (generativelanguage.googleapis.com) saglayicisi.
    /// Ortak HTTP dayanikliligi (tek HttpClient, 25 sn zaman asimi, yeniden
    /// deneme, TLS 1.2, anahtar maskeleme) <see cref="YedaHttpIstemci"/> icindedir.
    ///
    /// SOZLESME: bu sinif ASLA exception firlatmaz.
    /// </summary>
    public class GeminiSaglayici : IYedaAiSaglayici
    {
        private const string UrlSablonu =
            "https://generativelanguage.googleapis.com/v1beta/models/{0}:generateContent";

        // GEREKCE: 500 karakter kurali persona seviyesinde uygulaniyor,
        // ancak modelin uzun cevap uretmesi (ozellikle Turkce kelimelerin
        // token/karakter oraninin degisken olmasi) yine de kesilmeye
        // yol acabiliyordu. 1024 -> 1536 -> 2048: kesilmeye karsi ek
        // guvenlik payi. Asil cozum persona'daki 500 karakter kurali;
        // bu deger yalniz bir tavan, cevaplarin normalde buraya
        // yaklasmasi BEKLENMEZ.
        private const int MaksimumCiktiToken = 2048;

        /// <summary>
        /// Teshis araci oldugu icin TUTARLILIK yaraticiliktan onemli:
        /// ayni gozlem verisi ayni yorumu uretmeli.
        /// </summary>
        private const double Sicaklik = 0.3;

        /// <summary>
        /// Acikca verilen (bos) serilestirme ayari.
        /// GEREKCE: JsonConvert, settings null ise JsonConvert.DefaultSettings'i
        /// uygular. Ana uygulama ileride global bir camelCase resolver tanimlarsa
        /// "system_instruction" gibi alan adlari sessizce bozulurdu.
        /// </summary>
        private static readonly JsonSerializerSettings _serilestirmeAyari = new JsonSerializerSettings();

        public string Ad
        {
            get { return "gemini"; }
        }

        public async Task<AiCevap> SorAsync(string sistemTalimati, string kullaniciMetni)
        {
            var kronometre = Stopwatch.StartNew();

            try
            {
                string model = (YedaAyar.ApiModel ?? string.Empty).Trim();
                if (model.Length == 0)
                {
                    return Hata(AiCevap.HataYapilandirma,
                        "Model adı tanımlı değil (Web.config: Yeda.Ai.Model).", kronometre);
                }

                string anahtar = YedaAyar.ApiKey;
                string url = string.Format(UrlSablonu, Uri.EscapeDataString(model));
                string govde = GovdeKur(sistemTalimati, kullaniciMetni);

                HttpSonuc sonuc = await YedaHttpIstemci.GonderAsync(() =>
                {
                    HttpRequestMessage istek = YedaHttpIstemci.JsonIstegiKur(url, govde);

                    // ANAHTAR HEADER'DA GONDERILIR, URL'e ?key= olarak KONULMAZ.
                    // GEREKCE: URL'ler proxy ve IIS loglarina yazilir, anahtar sizar.
                    istek.Headers.TryAddWithoutValidation("x-goog-api-key", anahtar);

                    return istek;
                }).ConfigureAwait(false);

                if (sonuc == null)
                {
                    return Hata(AiCevap.HataBilinmeyen, "Gemini isteğinden sonuç alınamadı.", kronometre);
                }

                if (!sonuc.YanitAlindi)
                {
                    return TasimaHatasi(sonuc, kronometre);
                }

                if (!sonuc.Basarili)
                {
                    return DurumKoduHatasi(sonuc.DurumKodu, sonuc.Govde, kronometre);
                }

                return Ayristir(sonuc.Govde, kronometre);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("[YEDA][AI][gemini] Beklenmeyen hata: " + YedaHttpIstemci.Maskele(ex.Message));
                return Hata(AiCevap.HataBilinmeyen, "Beklenmeyen bir hata oluştu.", kronometre);
            }
        }

        // ------------------------------------------------------------------
        // Istek govdesi
        // ------------------------------------------------------------------

        private static string GovdeKur(string sistemTalimati, string kullaniciMetni)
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
                    maxOutputTokens = MaksimumCiktiToken,
                    temperature = Sicaklik
                }
            };

            return JsonConvert.SerializeObject(govde, _serilestirmeAyari);
        }

        // ------------------------------------------------------------------
        // Yanit ayristirma
        // ------------------------------------------------------------------

        private static AiCevap Ayristir(string ham, Stopwatch kronometre)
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

            // Guvenlik filtresi promptFeedback.blockReason ile bildirilir.
            string engelSebebi = (string)kok.SelectToken("promptFeedback.blockReason");

            JArray adaylar = kok["candidates"] as JArray;

            if (!string.IsNullOrEmpty(engelSebebi) || adaylar == null || adaylar.Count == 0)
            {
                return Hata(AiCevap.HataApi, "Yanıt filtrelendi veya boş döndü.", kronometre);
            }

            JToken aday = adaylar[0];

            // parts DIZISININ SIRASINA GUVENILMEZ: ilk eleman bos olabilir veya
            // metin disi bir parca (ornegin fonksiyon cagrisi) olabilir.
            // "text" alani DOLU olan ILK parca alinir.
            string metin = null;
            JArray parcalar = aday.SelectToken("content.parts") as JArray;

            if (parcalar != null)
            {
                foreach (JToken parca in parcalar)
                {
                    string aday_metin = (string)parca["text"];
                    if (!string.IsNullOrEmpty(aday_metin))
                    {
                        metin = aday_metin;
                        break;
                    }
                }
            }

            if (string.IsNullOrEmpty(metin))
            {
                return Hata(AiCevap.HataApi, "Yanıt filtrelendi veya boş döndü.", kronometre);
            }

            string bitisSebebi = (string)aday["finishReason"];
            if (string.Equals(bitisSebebi, "MAX_TOKENS", StringComparison.OrdinalIgnoreCase))
            {
                metin = metin + " …(yanıt kesildi)";
            }

            kronometre.Stop();

            return new AiCevap
            {
                Basarili = true,
                Metin = metin,
                HataTipi = AiCevap.HataYok,
                SureMs = kronometre.ElapsedMilliseconds,
                KullanilanToken = TokenOku(kok)
            };
        }

        private static int TokenOku(JObject kok)
        {
            try
            {
                JToken token = kok.SelectToken("usageMetadata.totalTokenCount");
                if (token == null)
                {
                    return 0;
                }

                int sonuc;
                return int.TryParse(token.ToString(), out sonuc) ? sonuc : 0;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        // ------------------------------------------------------------------
        // Hata eslemesi
        // ------------------------------------------------------------------

        /// <summary>
        /// Durum koduna gore KENDI mesajimizi uretir.
        /// DIKKAT: ham yanit govdesi kullaniciya BASILMAZ; yalnizca 400'de
        /// bilinen bir imza icin icerigine bakilir.
        /// </summary>
        private static AiCevap DurumKoduHatasi(int kod, string govde, Stopwatch kronometre)
        {
            switch (kod)
            {
                case 400:
                    if (GovdedeGeciyor(govde, "API key not valid"))
                    {
                        return Hata(AiCevap.HataYapilandirma,
                            "API anahtarı geçersiz (YEDA_AI_KEY ortam değişkeni veya Web.config: Yeda.Ai.ApiKey).",
                            kronometre);
                    }

                    return Hata(AiCevap.HataApi, "Gemini isteği geçersiz buldu (HTTP 400).", kronometre);

                case 401:
                case 403:
                    return Hata(AiCevap.HataYapilandirma,
                        "API anahtarı yetkisiz veya Gemini API bu anahtar için etkin değil (HTTP " + kod + ").",
                        kronometre);

                case 404:
                    // GEREKCE: Google eski modelleri kapatiyor. 404'un sebebi
                    // neredeyse her zaman budur ve teshisi zor oldugu icin
                    // ayar anahtari mesajda ACIKCA soylenir.
                    return Hata(AiCevap.HataYapilandirma,
                        "Model adı geçersiz veya kapatılmış (Web.config: Yeda.Ai.Model).", kronometre);

                case 429:
                    return Hata(AiCevap.HataKota, "Gemini istek limiti doldu.", kronometre);

                case 500:
                case 502:
                case 503:
                    return Hata(AiCevap.HataApi,
                        "Gemini geçici olarak yanıt veremedi (HTTP " + kod + "). Tekrar deneyebilirsiniz.",
                        kronometre);

                default:
                    return Hata(AiCevap.HataApi,
                        "Gemini beklenmeyen bir durum kodu döndü (HTTP " + kod + ").", kronometre);
            }
        }

        private static bool GovdedeGeciyor(string govde, string imza)
        {
            return !string.IsNullOrEmpty(govde) &&
                   govde.IndexOf(imza, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static AiCevap TasimaHatasi(HttpSonuc sonuc, Stopwatch kronometre)
        {
            if (string.Equals(sonuc.TasimaHataTipi, "zaman_asimi", StringComparison.Ordinal))
            {
                return Hata(AiCevap.HataZamanAsimi,
                    "Gemini 25 saniye içinde yanıt vermedi.", kronometre);
            }

            if (string.Equals(sonuc.TasimaHataTipi, "ag", StringComparison.Ordinal))
            {
                Trace.TraceWarning("[YEDA][AI][gemini] Ag hatasi: " + sonuc.TasimaHataMesaji);
                return Hata(AiCevap.HataAg,
                    "Gemini sunucusuna bağlanılamadı (ağ veya TLS hatası).", kronometre);
            }

            Trace.TraceWarning("[YEDA][AI][gemini] Bilinmeyen tasima hatasi: " + sonuc.TasimaHataMesaji);
            return Hata(AiCevap.HataBilinmeyen, "Beklenmeyen bir hata oluştu.", kronometre);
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
    }
}
