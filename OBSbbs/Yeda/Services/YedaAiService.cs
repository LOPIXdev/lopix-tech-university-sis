using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using OBSbbs.Yeda.Core;
using OBSbbs.Yeda.Models;

namespace OBSbbs.Yeda.Services
{
    /// <summary>
    /// YEDA AI katmaninin DIS DUNYAYA TEK KAPISI.
    /// Controller'lar yalnizca bu sinifi cagirir; hangi saglayicinin
    /// kullanildigini (Gemini / Anthropic) bilmez ve bilmemelidir.
    ///
    /// Akis: ayar kontrolu -> gozlem paketi topla -> persona + baglam metni kur
    ///       -> saglayiciya sor -> RAG referanslarini cevaba ekle.
    ///
    /// SOZLESME: ASLA exception firlatmaz. Her hata Basarili=false olan bir
    /// <see cref="AiCevap"/> olarak doner.
    /// </summary>
    public static class YedaAiService
    {
        /// <summary>
        /// Ayardaki saglayiciya gore ornek uretir.
        /// <see cref="YedaAyar.AiSaglayici"/> zaten dogrulanmis bir deger dondurur
        /// (taninmayan degerler "gemini"ye duser); yine de burada da varsayilan
        /// dala dusulur.
        /// </summary>
        private static IYedaAiSaglayici Saglayici()
        {
            string ad = YedaAyar.AiSaglayici;

            if (string.Equals(ad, "anthropic", StringComparison.OrdinalIgnoreCase))
            {
                return new AnthropicSaglayici();
            }

            return new GeminiSaglayici();
        }

        /// <summary>
        /// Kullanicinin sorusunu, mevcut seansin gozlem verisiyle birlikte modele sorar.
        /// </summary>
        public static async Task<AiCevap> SorAsync(string kullaniciSorusu)
        {
            var kronometre = Stopwatch.StartNew();

            try
            {
                // (a) AI ozelligi kapali mi?
                if (!YedaAyar.AiAktif)
                {
                    return Hata(AiCevap.HataYapilandirma,
                        "YEDA AI özelliği kapalı (Web.config: Yeda.Ai.Enabled / Yeda.Enabled).",
                        kronometre);
                }

                // (b) Anahtar var mi?
                if (string.IsNullOrWhiteSpace(YedaAyar.ApiKey))
                {
                    return Hata(AiCevap.HataYapilandirma,
                        "API anahtarı tanımlı değil (YEDA_AI_KEY ortam değişkeni veya Web.config: Yeda.Ai.ApiKey).",
                        kronometre);
                }

                // (c) Cift kanalli gozlem paketi. Topla() kendi icinde tum
                //     hatalari yutar ve her zaman gecerli bir paket dondurur.
                GozlemPaketi paket = DataFusionService.Topla(kullaniciSorusu);

                // (d) Sistem talimati (persona) + baglam metni.
                string sistemTalimati = YedaPersona.Metin;
                string kullaniciMetni =
                    DataFusionService.PaketiMetneCevir(paket) +
                    Environment.NewLine + Environment.NewLine +
                    "## KULLANICI SORUSU" + Environment.NewLine +
                    (kullaniciSorusu ?? string.Empty);

                // (e) Saglayiciya sor.
                IYedaAiSaglayici saglayici = Saglayici();
                AiCevap cevap = await saglayici.SorAsync(sistemTalimati, kullaniciMetni).ConfigureAwait(false);

                if (cevap == null)
                {
                    return Hata(AiCevap.HataBilinmeyen,
                        "AI sağlayıcısı boş sonuç döndürdü.", kronometre);
                }

                // (f) RAG referanslarini kaynak olarak ekle.
                //     Hata durumunda da eklenir: kullanici hangi bilgi parcalarinin
                //     baglama girdigini yine gorebilmelidir.
                cevap.Kaynaklar = KaynaklariCikar(paket);

                // Saglayici yalnizca HTTP suresini olcer; kullaniciyi ilgilendiren
                // sure toplam suredir (paket toplama + persona + istek).
                kronometre.Stop();
                cevap.SureMs = kronometre.ElapsedMilliseconds;

                return cevap;
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("[YEDA][AI] YedaAiService.SorAsync beklenmeyen hata: " +
                    YedaHttpIstemci.Maskele(ex.Message));

                return Hata(AiCevap.HataBilinmeyen, "Beklenmeyen bir hata oluştu.", kronometre);
            }
        }

        /// <summary>
        /// Pakete giren RAG parcalarinin referanslarini tekrarsiz olarak dondurur.
        /// </summary>
        private static List<string> KaynaklariCikar(GozlemPaketi paket)
        {
            var kaynaklar = new List<string>();

            try
            {
                if (paket == null || paket.BilgiParcalari == null)
                {
                    return kaynaklar;
                }

                foreach (RagChunk parca in paket.BilgiParcalari)
                {
                    if (parca == null)
                    {
                        continue;
                    }

                    string referans = parca.Referans;

                    if (!string.IsNullOrWhiteSpace(referans) && !kaynaklar.Contains(referans))
                    {
                        kaynaklar.Add(referans);
                    }
                }
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("[YEDA][AI] Kaynak listesi cikarilamadi: " + ex.Message);
            }

            return kaynaklar;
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
