using System;
using OBSbbs.Yaza.Llm;
using OBSbbs.Yaza.Models;

namespace OBSbbs.Yaza.Core
{
    /// <summary>
    /// Tum niyet cozuculeri sabit bir sirayla deneyen ana giris noktasi.
    /// <para>
    /// SIRA: (1) senaryo cache -&gt; (2) Gemini [FAZ 2.2] -&gt; (3) yerel cozucu.
    /// Her adim try/catch icindedir; bir cozucu patlarsa bir sonrakine dusulur ve
    /// hicbir kosulda exception disari sizmaz. En kotu durumda
    /// <see cref="YazaAksiyon.Anlasilmadi"/> doner.
    /// </para>
    /// </summary>
    public static class YazaCozumleyici
    {
        /// <summary>Kullanici metnini bir <see cref="YazaAksiyon"/>'a cozer.</summary>
        public static YazaAksiyon Coz(string kullaniciMetni)
        {
            // 1) Senaryo cache (sunum guvenligi) - doluysa aninda dondur
            try
            {
                YazaAksiyon senaryo = YazaSenaryoCache.Ara(kullaniciMetni);
                if (senaryo != null)
                {
                    return senaryo;
                }
            }
            catch (Exception)
            {
                // sonraki cozucuye dus
            }

            // 2) FAZ 2.2'de buraya Gemini cozucusu eklenecek:
            //    try { var g = GeminiNiyetCozucu.Coz(kullaniciMetni);
            //          if (g != null && g.Guven >= esik) return g; }
            //    catch { /* yerel cozucuye dus */ }

            // 3) Yerel (LLM'siz) deterministik cozucu
            try
            {
                YazaAksiyon yerel = YerelNiyetCozucu.Coz(kullaniciMetni);
                if (yerel != null)
                {
                    return yerel;
                }
            }
            catch (Exception)
            {
                // en son caremiz asagida
            }

            return YazaAksiyon.Anlasilmadi();
        }
    }
}
