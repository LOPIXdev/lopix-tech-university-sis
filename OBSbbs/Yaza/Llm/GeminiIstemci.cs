using System;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OBSbbs.Helpers;

namespace OBSbbs.Yaza.Llm
{
    /// <summary>
    /// Google Gemini <c>generateContent</c> uc noktasina konusan ince istemci.
    /// <para>
    /// <b>Yapilandirma kaynagi:</b>
    /// <list type="bullet">
    /// <item>API anahtari: <c>YAZA_GEMINI_API_KEY</c> ortam degiskeni
    ///       (Machine -&gt; User -&gt; Process sirasiyla; ilk dolu olan kullanilir).
    ///       Web.config'te KASITLI olarak yoktur.</item>
    /// <item>Model: <c>appSettings["YazaGeminiModel"]</c> (hassas degil).</item>
    /// <item>Aktiflik: <c>appSettings["YazaLlmAktif"]</c>.</item>
    /// <item>Zaman asimi: <c>appSettings["YazaLlmZamanAsimiSn"]</c> (saniye).</item>
    /// </list>
    /// </para>
    /// <para>
    /// Hicbir metot exception sizdirmaz. Her hata (timeout, 4xx, 5xx, ag, ayristirma)
    /// <see cref="LogHelper"/> ile <c>[YAZA]</c> onekiyle loglanir ve
    /// <see cref="Sor"/> null doner; ust katman yerel cozucuye duser.
    /// </para>
    /// <para>
    /// <b>Guvenlik:</b> API anahtari hicbir log satirina veya
    /// <see cref="SonHata"/>'ya yazilmaz; istek URL'si loglanirken key parametresi
    /// <c>***</c> ile maskelenir.
    /// </para>
    /// </summary>
    public static class GeminiIstemci
    {
        private const string OrtamDegiskeni = "YAZA_GEMINI_API_KEY";
        private const string UcNoktaKalibi =
            "https://generativelanguage.googleapis.com/v1beta/models/{0}:generateContent?key={1}";

        private static string _sonHata;
        private static long _sonSureMs;

        static GeminiIstemci()
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            }
            catch (Exception)
            {
                // Bazi platformlarda salt-okunur olabilir; TLS zaten aktifse sorun degil.
            }
        }

        /// <summary>Son islemde olusan hata mesaji (teshis ekrani icin); yoksa null.</summary>
        public static string SonHata
        {
            get { return _sonHata; }
        }

        /// <summary>Son basarili/basarisiz istegin suresi (ms) - "Gemini 1.2 sn'de yanitladi" gostergesi.</summary>
        public static long SonSureMs
        {
            get { return _sonSureMs; }
        }

        /// <summary>
        /// API anahtari dolu VE <c>YazaLlmAktif == "true"</c> ise true.
        /// Anahtar okunamadiysa MUTLAKA false doner ve <see cref="SonHata"/>'ya
        /// "YAZA_GEMINI_API_KEY ortam degiskeni bulunamadi." yazilir.
        /// </summary>
        public static bool Aktif
        {
            get
            {
                try
                {
                    string anahtar = ApiAnahtariniOku();
                    if (string.IsNullOrWhiteSpace(anahtar))
                    {
                        _sonHata = "YAZA_GEMINI_API_KEY ortam degiskeni bulunamadi.";
                        return false;
                    }

                    string bayrak = (ConfigurationManager.AppSettings["YazaLlmAktif"] ?? string.Empty).Trim();
                    return string.Equals(bayrak, "true", StringComparison.OrdinalIgnoreCase);
                }
                catch (Exception ex)
                {
                    LogHelper.Hata("[YAZA] Gemini aktiflik kontrolu sirasinda hata.", ex);
                    _sonHata = "Yapilandirma okunamadi.";
                    return false;
                }
            }
        }

        /// <summary>
        /// Verilen sistem talimati ve kullanici metniyle Gemini'ye tek bir istek atar;
        /// modelin urettigi ham metni (beklenen: JSON) dondurur. Basarisizsa null.
        /// Hicbir kosulda exception firlatmaz.
        /// </summary>
        public static string Sor(string sistemTalimati, string kullaniciMetni)
        {
            _sonHata = null;
            _sonSureMs = 0;

            Stopwatch kronometre = Stopwatch.StartNew();
            try
            {
                string anahtar = ApiAnahtariniOku();
                if (string.IsNullOrWhiteSpace(anahtar))
                {
                    _sonHata = "YAZA_GEMINI_API_KEY ortam degiskeni bulunamadi.";
                    return null;
                }

                string model = (ConfigurationManager.AppSettings["YazaGeminiModel"] ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(model))
                {
                    _sonHata = "YazaGeminiModel appSetting tanimli degil.";
                    return null;
                }

                int zamanAsimiSn;
                if (!int.TryParse(
                        (ConfigurationManager.AppSettings["YazaLlmZamanAsimiSn"] ?? string.Empty).Trim(),
                        out zamanAsimiSn) || zamanAsimiSn <= 0)
                {
                    zamanAsimiSn = 8;
                }

                string url = string.Format(UcNoktaKalibi, model, anahtar);
                string maskeliUrl = string.Format(UcNoktaKalibi, model, "***");

                // 1. deneme: responseMimeType dahil
                string govde = IstekGovdesi(sistemTalimati, kullaniciMetni, true);
                HttpDurumu durum;
                string yanit = HamIstek(url, govde, zamanAsimiSn, out durum);

                // responseMimeType bazi modellerde 400 verir -> alani cikarip BIR KEZ tekrar dene
                if (yanit == null && durum == HttpDurumu.IstekHatasi400)
                {
                    LogHelper.Bilgi("[YAZA] Gemini 400 dondu; responseMimeType alani cikarilip " +
                                    "istek bir kez tekrar deneniyor. URL: " + maskeliUrl);
                    govde = IstekGovdesi(sistemTalimati, kullaniciMetni, false);
                    yanit = HamIstek(url, govde, zamanAsimiSn, out durum);
                }

                if (yanit == null)
                {
                    if (string.IsNullOrEmpty(_sonHata))
                    {
                        _sonHata = "Gemini istegi basarisiz (durum: " + durum + ").";
                    }
                    LogHelper.Bilgi("[YAZA] Gemini istegi basarisiz. URL: " + maskeliUrl +
                                    " | Durum: " + durum + " | " + _sonHata);
                    return null;
                }

                return MetniCikar(yanit);
            }
            catch (Exception ex)
            {
                _sonHata = "Gemini istegi sirasinda beklenmeyen hata: " + ex.Message;
                LogHelper.Hata("[YAZA] Gemini istegi sirasinda beklenmeyen hata.", ex);
                return null;
            }
            finally
            {
                kronometre.Stop();
                _sonSureMs = kronometre.ElapsedMilliseconds;
            }
        }

        // -----------------------------------------------------------------
        // Yardimcilar
        // -----------------------------------------------------------------

        private enum HttpDurumu
        {
            Bilinmiyor,
            Tamam,
            IstekHatasi400,
            DigerHttpHatasi,
            ZamanAsimi,
            AgHatasi
        }

        /// <summary>
        /// API anahtarini ortam degiskeninden Machine -&gt; User -&gt; Process sirasiyla
        /// okur; ilk dolu olani dondurur. Hicbiri yoksa null.
        /// </summary>
        private static string ApiAnahtariniOku()
        {
            EnvironmentVariableTarget[] kapsamlar =
            {
                EnvironmentVariableTarget.Machine,
                EnvironmentVariableTarget.User,
                EnvironmentVariableTarget.Process
            };

            foreach (EnvironmentVariableTarget kapsam in kapsamlar)
            {
                try
                {
                    string deger = Environment.GetEnvironmentVariable(OrtamDegiskeni, kapsam);
                    if (!string.IsNullOrWhiteSpace(deger))
                    {
                        return deger.Trim();
                    }
                }
                catch (Exception)
                {
                    // Bir kapsam okunamazsa digerine gec.
                }
            }

            return null;
        }

        private static string IstekGovdesi(string sistemTalimati, string kullaniciMetni,
            bool responseMimeTypeDahil)
        {
            JObject generationConfig = new JObject
            {
                ["temperature"] = 0.1,
                ["maxOutputTokens"] = 600
            };

            if (responseMimeTypeDahil)
            {
                generationConfig["responseMimeType"] = "application/json";
            }

            JObject govde = new JObject
            {
                ["system_instruction"] = new JObject
                {
                    ["parts"] = new JArray { new JObject { ["text"] = sistemTalimati ?? string.Empty } }
                },
                ["contents"] = new JArray
                {
                    new JObject
                    {
                        ["role"] = "user",
                        ["parts"] = new JArray { new JObject { ["text"] = kullaniciMetni ?? string.Empty } }
                    }
                },
                ["generationConfig"] = generationConfig
            };

            return govde.ToString(Formatting.None);
        }

        /// <summary>
        /// HttpWebRequest ile POST atar. Basarili (2xx) ise govde metnini dondurur;
        /// aksi halde null ve <paramref name="durum"/> uygun degere ayarlanir.
        /// </summary>
        private static string HamIstek(string url, string jsonGovde, int zamanAsimiSn,
            out HttpDurumu durum)
        {
            durum = HttpDurumu.Bilinmiyor;
            HttpWebRequest istek = (HttpWebRequest)WebRequest.Create(url);
            istek.Method = "POST";
            istek.ContentType = "application/json";
            istek.Accept = "application/json";
            istek.Timeout = zamanAsimiSn * 1000;
            istek.ReadWriteTimeout = zamanAsimiSn * 1000;

            try
            {
                byte[] veri = Encoding.UTF8.GetBytes(jsonGovde);
                using (Stream akis = istek.GetRequestStream())
                {
                    akis.Write(veri, 0, veri.Length);
                }

                using (HttpWebResponse yanit = (HttpWebResponse)istek.GetResponse())
                using (Stream akis = yanit.GetResponseStream())
                using (StreamReader okuyucu = new StreamReader(akis ?? Stream.Null, Encoding.UTF8))
                {
                    string govde = okuyucu.ReadToEnd();
                    durum = HttpDurumu.Tamam;
                    return govde;
                }
            }
            catch (WebException wex)
            {
                if (wex.Status == WebExceptionStatus.Timeout)
                {
                    durum = HttpDurumu.ZamanAsimi;
                    _sonHata = "Gemini zaman asimina ugradi (" + zamanAsimiSn + " sn).";
                    return null;
                }

                HttpWebResponse hataYaniti = wex.Response as HttpWebResponse;
                if (hataYaniti != null)
                {
                    int kod = (int)hataYaniti.StatusCode;
                    string hataGovdesi = string.Empty;
                    try
                    {
                        using (Stream akis = hataYaniti.GetResponseStream())
                        using (StreamReader okuyucu = new StreamReader(akis ?? Stream.Null, Encoding.UTF8))
                        {
                            hataGovdesi = okuyucu.ReadToEnd();
                        }
                    }
                    catch (Exception)
                    {
                        // hata govdesi okunamadi - onemli degil
                    }
                    finally
                    {
                        hataYaniti.Close();
                    }

                    durum = kod == 400 ? HttpDurumu.IstekHatasi400 : HttpDurumu.DigerHttpHatasi;
                    _sonHata = "Gemini HTTP " + kod + " dondu.";
                    LogHelper.Bilgi("[YAZA] Gemini HTTP " + kod + " govdesi: " + Kisalt(hataGovdesi, 500));
                    return null;
                }

                durum = HttpDurumu.AgHatasi;
                _sonHata = "Gemini'ye ulasilamadi: " + wex.Status;
                return null;
            }
        }

        /// <summary>candidates[0].content.parts[0].text alanini cikarir; bulunamazsa null.</summary>
        private static string MetniCikar(string yanitGovdesi)
        {
            try
            {
                JObject kok = JObject.Parse(yanitGovdesi);
                JToken metin = kok.SelectToken("candidates[0].content.parts[0].text");
                if (metin == null || metin.Type == JTokenType.Null)
                {
                    _sonHata = "Gemini yaniti beklenen alani (candidates[0].content.parts[0].text) icermiyor.";
                    LogHelper.Bilgi("[YAZA] Gemini yaniti ayristirilamadi: " + Kisalt(yanitGovdesi, 500));
                    return null;
                }

                return metin.Value<string>();
            }
            catch (Exception ex)
            {
                _sonHata = "Gemini yaniti ayristirilamadi.";
                LogHelper.Hata("[YAZA] Gemini yaniti JSON olarak ayristirilamadi.", ex);
                return null;
            }
        }

        private static string Kisalt(string metin, int enFazla)
        {
            if (string.IsNullOrEmpty(metin))
            {
                return string.Empty;
            }

            return metin.Length <= enFazla ? metin : metin.Substring(0, enFazla) + "...";
        }
    }
}
