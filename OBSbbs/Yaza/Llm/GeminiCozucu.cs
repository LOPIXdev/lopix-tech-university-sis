using System;
using Newtonsoft.Json;
using OBSbbs.Helpers;
using OBSbbs.Yaza.Models;

namespace OBSbbs.Yaza.Llm
{
    /// <summary>
    /// Kullanici metnini Gemini araciligiyla bir <see cref="YazaAksiyon"/>'a cozer.
    /// <para>
    /// Bu sinif YALNIZCA niyet cikarimi yapar. Urettigi <c>AYAR_DEGISTIR</c> aksiyonu
    /// ONAYLANMIS DEGILDIR; tip/sinir/whitelist denetimi bir sonraki fazda
    /// <see cref="OBSbbs.Yaza.Core.YazaKatalog.Dogrula"/> kapisinda yapilir.
    /// </para>
    /// <para>
    /// Tum govde try/catch icindedir; herhangi bir sorunda null doner ve ust katman
    /// (<see cref="OBSbbs.Yaza.Core.YazaCozumleyici"/>) yerel cozucuye duser.
    /// </para>
    /// </summary>
    public static class GeminiCozucu
    {
        private static readonly string[] _gecerliTipler =
        {
            "AYAR_DEGISTIR", "BILGI", "RED", "ANLASILMADI"
        };

        /// <summary>
        /// Gemini aktif degilse ya da yanit kullanilamazsa null; aksi halde
        /// <c>Kaynak = "gemini"</c> atanmis bir <see cref="YazaAksiyon"/>.
        /// </summary>
        public static YazaAksiyon Coz(string kullaniciMetni)
        {
            try
            {
                // 1) Aktif degilse ust katman yerele dussun
                if (!GeminiIstemci.Aktif)
                {
                    return null;
                }

                // 2) Modele sor
                string hamYanit = GeminiIstemci.Sor(YazaPersona.SistemTalimati(), kullaniciMetni);

                // 3) Bos yanit -> null
                if (string.IsNullOrWhiteSpace(hamYanit))
                {
                    return null;
                }

                // 4) Temizlik: markdown kod cercevesi + ilk '{' ... son '}' arasi
                string json = JsonGovdesiniAyikla(hamYanit);
                if (string.IsNullOrWhiteSpace(json))
                {
                    LogHelper.Bilgi("[YAZA] Gemini yanitinda JSON govdesi bulunamadi.");
                    return null;
                }

                // 5) Deserialize
                YazaAksiyon aksiyon;
                try
                {
                    aksiyon = JsonConvert.DeserializeObject<YazaAksiyon>(json);
                }
                catch (JsonException jex)
                {
                    LogHelper.Hata("[YAZA] Gemini JSON'u YazaAksiyon'a cevrilemedi.", jex);
                    return null;
                }

                if (aksiyon == null)
                {
                    return null;
                }

                // 6) Tip beklenen 4 degerden biri mi?
                if (!GecerliTipMi(aksiyon.Tip))
                {
                    LogHelper.Bilgi("[YAZA] Gemini gecersiz Tip dondurdu: " +
                                    (aksiyon.Tip ?? "(null)"));
                    return null;
                }

                // 7) Kaynak isaretle ve dondur
                aksiyon.Kaynak = "gemini";
                return aksiyon;
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] GeminiCozucu.Coz sirasinda beklenmeyen hata.", ex);
                return null;
            }
        }

        /// <summary>
        /// Model talimata ragmen markdown sarabilir. Basta/sonda ```json veya ```
        /// varsa temizler, sonra ilk '{' ile son '}' arasini dondurur.
        /// </summary>
        private static string JsonGovdesiniAyikla(string ham)
        {
            string s = ham.Trim();

            if (s.StartsWith("```", StringComparison.Ordinal))
            {
                int ilkSatirSonu = s.IndexOf('\n');
                if (ilkSatirSonu >= 0)
                {
                    s = s.Substring(ilkSatirSonu + 1);
                }

                int kapanis = s.LastIndexOf("```", StringComparison.Ordinal);
                if (kapanis >= 0)
                {
                    s = s.Substring(0, kapanis);
                }

                s = s.Trim();
            }

            int bas = s.IndexOf('{');
            int son = s.LastIndexOf('}');
            if (bas < 0 || son < 0 || son <= bas)
            {
                return null;
            }

            return s.Substring(bas, son - bas + 1);
        }

        private static bool GecerliTipMi(string tip)
        {
            if (string.IsNullOrWhiteSpace(tip))
            {
                return false;
            }

            string temiz = tip.Trim();
            foreach (string gecerli in _gecerliTipler)
            {
                if (string.Equals(temiz, gecerli, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
