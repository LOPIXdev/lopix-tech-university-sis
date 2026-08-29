using System;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using OBSbbs.Yeda.Core;

namespace OBSbbs.Yeda.Services
{
    /// <summary>
    /// Bir HTTP denemesinin sonucu. Ya bir HTTP yaniti alinmistir
    /// (<see cref="YanitAlindi"/> = true) ya da tasima katmaninda hata olmustur.
    /// </summary>
    internal sealed class HttpSonuc
    {
        /// <summary>Sunucudan bir HTTP yaniti alindi mi? false ise ag/zaman asimi hatasi vardir.</summary>
        public bool YanitAlindi { get; set; }

        /// <summary>2xx mi?</summary>
        public bool Basarili { get; set; }

        /// <summary>HTTP durum kodu. Yanit alinamadiysa 0.</summary>
        public int DurumKodu { get; set; }

        /// <summary>Ham yanit govdesi. DIKKAT: kullaniciya OLDUGU GIBI gosterilmez.</summary>
        public string Govde { get; set; }

        /// <summary>Yanit alinamadiysa hata sinifi: "ag" | "zaman_asimi" | "bilinmeyen".</summary>
        public string TasimaHataTipi { get; set; }

        /// <summary>Tasima hatasinin maskelenmis mesaji (anahtar icermez).</summary>
        public string TasimaHataMesaji { get; set; }
    }

    /// <summary>
    /// Tum YEDA AI saglayicilarinin ortak HTTP katmani. Zaman asimi, yeniden
    /// deneme, TLS ve anahtar maskeleme burada TEK YERDE toplanmistir;
    /// saglayicilar yalnizca istegi kurar ve yaniti ayristirir.
    ///
    /// Hicbir metodu exception firlatmaz.
    /// </summary>
    internal static class YedaHttpIstemci
    {
        /// <summary>Istek basina sure siniri.</summary>
        private const int ZamanAsimiSaniye = 25;

        /// <summary>
        /// Yeniden deneme bekleme sureleri. Uzunlugu = en fazla deneme sayisi (2).
        /// </summary>
        private static readonly int[] BeklemeMs = { 1000, 3000 };

        /// <summary>Yeniden denenebilir HTTP durum kodlari.</summary>
        private static readonly int[] TekrarDenenebilirKodlar = { 429, 500, 502, 503, 529 };

        /// <summary>
        /// TEK ORNEK HttpClient. Her cagrida yenisini uretmek soket tukenmesine
        /// (socket exhaustion) yol acar; static tutulur ve process boyunca yasar.
        /// </summary>
        private static readonly HttpClient _istemci;

        static YedaHttpIstemci()
        {
            try
            {
                // GEREKCE: .NET Framework 4.8'de bazi ortamlarda TLS 1.2 varsayilan
                // degildir. Bu satir olmadan istek "baglanti kapatildi" ile duser ve
                // teshisi cok zordur. |= ile mevcut protokoller korunur.
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("[YEDA][AI] TLS 1.2 ayarlanamadi: " + ex.Message);
            }

            _istemci = new HttpClient();
            _istemci.Timeout = TimeSpan.FromSeconds(ZamanAsimiSaniye);
        }

        /// <summary>
        /// Istegi gonderir; gerekiyorsa yeniden dener.
        /// </summary>
        /// <param name="istekUret">
        /// Her deneme icin YENI bir HttpRequestMessage ureten fabrika.
        /// DIKKAT: bir HttpRequestMessage yalnizca BIR KEZ gonderilebilir,
        /// bu yuzden hazir nesne degil fabrika alinir.
        /// </param>
        public static async Task<HttpSonuc> GonderAsync(Func<HttpRequestMessage> istekUret)
        {
            HttpSonuc sonuc = null;

            for (int deneme = 0; deneme <= BeklemeMs.Length; deneme++)
            {
                if (deneme > 0)
                {
                    await Task.Delay(BeklemeMs[deneme - 1]).ConfigureAwait(false);
                }

                sonuc = await TekDenemeAsync(istekUret).ConfigureAwait(false);

                if (!TekrarDenenirMi(sonuc))
                {
                    return sonuc;
                }
            }

            return sonuc;
        }

        private static async Task<HttpSonuc> TekDenemeAsync(Func<HttpRequestMessage> istekUret)
        {
            try
            {
                using (HttpRequestMessage istek = istekUret())
                using (HttpResponseMessage yanit = await _istemci.SendAsync(istek).ConfigureAwait(false))
                {
                    string govde = string.Empty;

                    if (yanit.Content != null)
                    {
                        govde = await yanit.Content.ReadAsStringAsync().ConfigureAwait(false);
                    }

                    return new HttpSonuc
                    {
                        YanitAlindi = true,
                        Basarili = yanit.IsSuccessStatusCode,
                        DurumKodu = (int)yanit.StatusCode,
                        Govde = govde
                    };
                }
            }
            catch (TaskCanceledException)
            {
                // Disaridan iptal token'i vermiyoruz; bu her zaman HttpClient.Timeout demektir.
                return new HttpSonuc
                {
                    TasimaHataTipi = "zaman_asimi",
                    TasimaHataMesaji = "Istek " + ZamanAsimiSaniye + " saniyede tamamlanmadi."
                };
            }
            catch (HttpRequestException ex)
            {
                return new HttpSonuc
                {
                    TasimaHataTipi = "ag",
                    TasimaHataMesaji = Maskele(EnIcMesaj(ex))
                };
            }
            catch (Exception ex)
            {
                return new HttpSonuc
                {
                    TasimaHataTipi = "bilinmeyen",
                    TasimaHataMesaji = Maskele(ex.Message)
                };
            }
        }

        /// <summary>
        /// Yeniden deneme kurali: SADECE ag hatasi ve gecici sunucu/kota kodlari.
        /// 400/401/403/404 kalici hatalardir, TEKRAR DENENMEZ.
        /// ZAMAN ASIMI DA TEKRAR DENENMEZ: 25 sn x 3 deneme = 75+ sn, kullaniciyi
        /// ekranda kilitler; zaman asimi zaten kullaniciya bildirilir.
        /// </summary>
        private static bool TekrarDenenirMi(HttpSonuc sonuc)
        {
            if (sonuc == null)
            {
                return false;
            }

            if (!sonuc.YanitAlindi)
            {
                return string.Equals(sonuc.TasimaHataTipi, "ag", StringComparison.Ordinal);
            }

            if (sonuc.Basarili)
            {
                return false;
            }

            for (int i = 0; i < TekrarDenenebilirKodlar.Length; i++)
            {
                if (sonuc.DurumKodu == TekrarDenenebilirKodlar[i])
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// JSON govdesi olan bir POST istegi kurar.
        /// </summary>
        public static HttpRequestMessage JsonIstegiKur(string url, string jsonGovde)
        {
            var istek = new HttpRequestMessage(HttpMethod.Post, url);
            istek.Content = new StringContent(jsonGovde, Encoding.UTF8, "application/json");
            return istek;
        }

        /// <summary>
        /// Metinde API anahtari geciyorsa maskeler.
        /// GEREKCE: anahtar hicbir kosulda log'a, Trace'e veya kullanici mesajina
        /// sizmamalidir. Anahtar zaten URL'de degil header'da gonderilir; bu
        /// ikinci bir savunma katmanidir.
        /// </summary>
        public static string Maskele(string metin)
        {
            if (string.IsNullOrEmpty(metin))
            {
                return metin;
            }

            try
            {
                string anahtar = YedaAyar.ApiKey;
                if (!string.IsNullOrEmpty(anahtar) && anahtar.Length >= 8)
                {
                    metin = metin.Replace(anahtar, "***ANAHTAR***");
                }
            }
            catch (Exception)
            {
                // Maskeleme yapilamadiysa bile metin donulur; anahtar zaten
                // istisna mesajlarina girmiyor.
            }

            return metin;
        }

        /// <summary>
        /// HttpRequestException'in gercek sebebi genelde InnerException'dadir
        /// ("An error occurred while sending the request" tek basina teshis vermez).
        /// </summary>
        private static string EnIcMesaj(Exception ex)
        {
            Exception mevcut = ex;
            int koruma = 0;

            while (mevcut.InnerException != null && koruma < 5)
            {
                mevcut = mevcut.InnerException;
                koruma++;
            }

            return mevcut.Message;
        }
    }
}
