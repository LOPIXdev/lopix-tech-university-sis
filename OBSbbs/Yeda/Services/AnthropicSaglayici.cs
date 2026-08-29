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
    /// Anthropic Messages API (api.anthropic.com/v1/messages) saglayicisi.
    /// Ortak HTTP dayanikliligi <see cref="YedaHttpIstemci"/> icindedir.
    ///
    /// SOZLESME: bu sinif ASLA exception firlatmaz.
    /// </summary>
    public class AnthropicSaglayici : IYedaAiSaglayici
    {
        private const string Url = "https://api.anthropic.com/v1/messages";

        /// <summary>Anthropic API surum basligi. Sabittir, tarih formatindadir.</summary>
        private const string ApiSurumu = "2023-06-01";

        // GEREKCE: 500 karakter kurali persona seviyesinde uygulaniyor,
        // ancak modelin uzun cevap uretmesi (ozellikle Turkce kelimelerin
        // token/karakter oraninin degisken olmasi) yine de kesilmeye
        // yol acabiliyordu. 1024 -> 1536: kesilmeye karsi ek guvenlik payi.
        private const int MaksimumCiktiToken = 1536;

        /// <summary>Bkz. GeminiSaglayici: global DefaultSettings'ten korunma.</summary>
        private static readonly JsonSerializerSettings _serilestirmeAyari = new JsonSerializerSettings();

        public string Ad
        {
            get { return "anthropic"; }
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
                string govde = GovdeKur(model, sistemTalimati, kullaniciMetni);

                HttpSonuc sonuc = await YedaHttpIstemci.GonderAsync(() =>
                {
                    HttpRequestMessage istek = YedaHttpIstemci.JsonIstegiKur(Url, govde);

                    // Anahtar header'da gonderilir, URL'e KONULMAZ (log sizintisi).
                    istek.Headers.TryAddWithoutValidation("x-api-key", anahtar);
                    istek.Headers.TryAddWithoutValidation("anthropic-version", ApiSurumu);

                    return istek;
                }).ConfigureAwait(false);

                if (sonuc == null)
                {
                    return Hata(AiCevap.HataBilinmeyen, "Anthropic isteğinden sonuç alınamadı.", kronometre);
                }

                if (!sonuc.YanitAlindi)
                {
                    return TasimaHatasi(sonuc, kronometre);
                }

                if (!sonuc.Basarili)
                {
                    return DurumKoduHatasi(sonuc.DurumKodu, kronometre);
                }

                return Ayristir(sonuc.Govde, kronometre);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("[YEDA][AI][anthropic] Beklenmeyen hata: " + YedaHttpIstemci.Maskele(ex.Message));
                return Hata(AiCevap.HataBilinmeyen, "Beklenmeyen bir hata oluştu.", kronometre);
            }
        }

        // ------------------------------------------------------------------
        // Istek govdesi
        // ------------------------------------------------------------------

        private static string GovdeKur(string model, string sistemTalimati, string kullaniciMetni)
        {
            var govde = new
            {
                model = model,
                max_tokens = MaksimumCiktiToken,
                system = sistemTalimati ?? string.Empty,
                messages = new[]
                {
                    new { role = "user", content = kullaniciMetni ?? string.Empty }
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
                return Hata(AiCevap.HataApi, "Anthropic yanıtı çözümlenemedi.", kronometre);
            }

            JArray icerik = kok["content"] as JArray;

            if (icerik == null || icerik.Count == 0)
            {
                return Hata(AiCevap.HataApi, "Yanıt filtrelendi veya boş döndü.", kronometre);
            }

            // Dizinin sirasina guvenilmez: "thinking" gibi metin disi bloklar
            // once gelebilir. type == "text" olan ILK eleman alinir.
            string metin = null;

            foreach (JToken blok in icerik)
            {
                string tip = (string)blok["type"];
                if (!string.Equals(tip, "text", StringComparison.Ordinal))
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

            string bitisSebebi = (string)kok["stop_reason"];
            if (string.Equals(bitisSebebi, "max_tokens", StringComparison.OrdinalIgnoreCase))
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

        /// <summary>
        /// Anthropic toplam token vermez; girdi ve cikti token'lari toplanir.
        /// </summary>
        private static int TokenOku(JObject kok)
        {
            try
            {
                return SayiOku(kok.SelectToken("usage.input_tokens")) +
                       SayiOku(kok.SelectToken("usage.output_tokens"));
            }
            catch (Exception)
            {
                return 0;
            }
        }

        private static int SayiOku(JToken token)
        {
            if (token == null)
            {
                return 0;
            }

            int sonuc;
            return int.TryParse(token.ToString(), out sonuc) ? sonuc : 0;
        }

        // ------------------------------------------------------------------
        // Hata eslemesi
        // ------------------------------------------------------------------

        private static AiCevap DurumKoduHatasi(int kod, Stopwatch kronometre)
        {
            switch (kod)
            {
                case 401:
                case 403:
                    return Hata(AiCevap.HataYapilandirma,
                        "API anahtarı geçersiz veya yetkisiz (YEDA_AI_KEY ortam değişkeni veya Web.config: Yeda.Ai.ApiKey).",
                        kronometre);

                case 404:
                    return Hata(AiCevap.HataYapilandirma,
                        "Model adı geçersiz veya kapatılmış (Web.config: Yeda.Ai.Model).", kronometre);

                case 429:
                    return Hata(AiCevap.HataKota, "Anthropic istek limiti doldu.", kronometre);

                case 500:
                case 502:
                case 503:
                case 529:
                    return Hata(AiCevap.HataApi,
                        "Anthropic geçici olarak yanıt veremedi (HTTP " + kod + "). Tekrar deneyebilirsiniz.",
                        kronometre);

                default:
                    return Hata(AiCevap.HataApi,
                        "Anthropic beklenmeyen bir durum kodu döndü (HTTP " + kod + ").", kronometre);
            }
        }

        private static AiCevap TasimaHatasi(HttpSonuc sonuc, Stopwatch kronometre)
        {
            if (string.Equals(sonuc.TasimaHataTipi, "zaman_asimi", StringComparison.Ordinal))
            {
                return Hata(AiCevap.HataZamanAsimi,
                    "Anthropic 25 saniye içinde yanıt vermedi.", kronometre);
            }

            if (string.Equals(sonuc.TasimaHataTipi, "ag", StringComparison.Ordinal))
            {
                Trace.TraceWarning("[YEDA][AI][anthropic] Ag hatasi: " + sonuc.TasimaHataMesaji);
                return Hata(AiCevap.HataAg,
                    "Anthropic sunucusuna bağlanılamadı (ağ veya TLS hatası).", kronometre);
            }

            Trace.TraceWarning("[YEDA][AI][anthropic] Bilinmeyen tasima hatasi: " + sonuc.TasimaHataMesaji);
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
