using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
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
        /// Model cevabinda faz/baslik referansi geçip geçmediğini tespit eder
        /// (orn "Faz 4: Başlık 4.3"). RegexOptions.IgnoreCase KULLANILMAZ.
        /// </summary>
        private static readonly Regex _fazReferansDeseni = new Regex(@"Faz\s+\d+");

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
                        Ui.Text("Yeda.AiDisabled"),
                        kronometre);
                }

                // (b) Anahtar var mi?
                if (string.IsNullOrWhiteSpace(YedaAyar.ApiKey))
                {
                    return Hata(AiCevap.HataYapilandirma,
                        Ui.Text("Yeda.AiMissingKey"),
                        kronometre);
                }

                // (c) Cift kanalli gozlem paketi. Topla() kendi icinde tum
                //     hatalari yutar ve her zaman gecerli bir paket dondurur.
                GozlemPaketi paket = DataFusionService.Topla(kullaniciSorusu);

                // (d) Sistem talimati (persona) + baglam metni.
                string language = Ui.Language;
                string sistemTalimati = SistemTalimati(language);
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
                        Ui.Text("Yeda.AiEmptyResult", language), kronometre);
                }

                YerellestirSaglayiciHatasi(cevap, language);

                // (f) RAG referanslarini kaynak olarak ekle — YALNIZCA model
                //     cevabinda gercekten bir "Faz N" referansi geciyorsa.
                //     Hata yanitlarinda cevap.Metin null oldugu icin kaynaklar
                //     dogal olarak bos doner (gosterilecek bir metin yok).
                cevap.Kaynaklar = KaynaklariCikar(paket, cevap.Metin);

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

                return Hata(AiCevap.HataBilinmeyen, Ui.Text("Yeda.AiUnexpectedError"), kronometre);
            }
        }

        /// <summary>
        /// Baglam metnini KENDISI kuran cagiranlar icin giris noktasi.
        /// <see cref="SorAsync"/>'ten tek farki: gozlem paketini toplamaz ve
        /// "## KULLANICI SORUSU" basligi eklemez; verilen metni oldugu gibi
        /// personayla birlikte saglayiciya gonderir.
        /// <para>
        /// GEREKCE: Seans ozeti akisi paketi kendi topluyor (RAG eslesmesi
        /// "seans özeti" sorgusuyla yapiliyor) ve uzerine sohbet gecmisini
        /// ekliyor. <see cref="SorAsync"/> kullanilsaydi paket metni istege
        /// IKI KEZ girer, hem token israfi olur hem de RAG eslesmesi devasa
        /// bir metinle yapilirdi.
        /// </para>
        /// Kaynak listesi doldurulmaz: bu akista referanslar modelin kendi
        /// KAYNAK satirlarindan gelir.
        /// SOZLESME: <see cref="SorAsync"/> ile ayni — ASLA exception firlatmaz.
        /// </summary>
        public static async Task<AiCevap> HazirMetinleSorAsync(string kullaniciMetni)
        {
            var kronometre = Stopwatch.StartNew();

            try
            {
                if (!YedaAyar.AiAktif)
                {
                    return Hata(AiCevap.HataYapilandirma,
                        Ui.Text("Yeda.AiDisabled"),
                        kronometre);
                }

                if (string.IsNullOrWhiteSpace(YedaAyar.ApiKey))
                {
                    return Hata(AiCevap.HataYapilandirma,
                        Ui.Text("Yeda.AiMissingKey"),
                        kronometre);
                }

                if (string.IsNullOrWhiteSpace(kullaniciMetni))
                {
                    return Hata(AiCevap.HataYapilandirma, Ui.Text("Yeda.AiEmptyInput"), kronometre);
                }

                string language = Ui.Language;
                IYedaAiSaglayici saglayici = Saglayici();
                AiCevap cevap = await saglayici
                    .SorAsync(SistemTalimati(language), kullaniciMetni)
                    .ConfigureAwait(false);

                if (cevap == null)
                {
                    return Hata(AiCevap.HataBilinmeyen,
                        Ui.Text("Yeda.AiEmptyResult", language), kronometre);
                }

                YerellestirSaglayiciHatasi(cevap, language);

                kronometre.Stop();
                cevap.SureMs = kronometre.ElapsedMilliseconds;

                return cevap;
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("[YEDA][AI] YedaAiService.HazirMetinleSorAsync beklenmeyen hata: " +
                    YedaHttpIstemci.Maskele(ex.Message));

                return Hata(AiCevap.HataBilinmeyen, Ui.Text("Yeda.AiUnexpectedError"), kronometre);
            }
        }

        /// <summary>
        /// Model cevabinda gercekten "Faz N" bicimli bir referans geciyorsa,
        /// paketteki RAG parcalarinin referanslarini tekrarsiz olarak dondurur.
        /// GEREKCE: persona modele referansi YALNIZCA belirli durumlarda
        /// (dogrudan kaynak sorusu veya kavramsal aciklama) verme talimati
        /// veriyor; UI'daki kaynak satiri da bu karari yansitmali — model
        /// referans vermediyse kullaniciya kaynak satiri gosterilmemeli.
        /// </summary>
        private static List<string> KaynaklariCikar(GozlemPaketi paket, string cevapMetni)
        {
            var kaynaklar = new List<string>();

            try
            {
                // "Faz " tam olarak buyuk F ile aranir (RegexOptions.IgnoreCase
                // KULLANILMAZ): kelime sabit "Faz"tir, Turkce buyuk/kucuk harf
                // donusumundeki I/i tuhafligina (IgnoreCase kulturel karsilastirma
                // kullanabilir) hic bulasilmasin.
                if (string.IsNullOrEmpty(cevapMetni) || !_fazReferansDeseni.IsMatch(cevapMetni))
                {
                    return kaynaklar;
                }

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

        private static string SistemTalimati(string language)
        {
            return YedaPersona.Metin + Environment.NewLine +
                (language == "tr"
                    ? "Kullanıcıya görünen yanıtı Türkçe yaz."
                    : "Write user-facing prose in English, including note titles and bodies. Use English technical terminology.") +
                " Preserve BASLIK:, ISLEM:, TEKNIK:, and KAYNAK: when the note format is requested. Keep the exact citation form Faz N, source titles, rule codes, and identifiers.";
        }

        private static void YerellestirSaglayiciHatasi(AiCevap cevap, string language)
        {
            if (cevap.Basarili)
            {
                return;
            }

            string key;
            switch (cevap.HataTipi)
            {
                case AiCevap.HataAg: key = "Yeda.ProviderNetwork"; break;
                case AiCevap.HataZamanAsimi: key = "Yeda.ProviderTimeout"; break;
                case AiCevap.HataKota: key = "Yeda.ProviderQuota"; break;
                default: key = "Yeda.ProviderError"; break;
            }
            cevap.HataMesaji = Ui.Text(key, language);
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
