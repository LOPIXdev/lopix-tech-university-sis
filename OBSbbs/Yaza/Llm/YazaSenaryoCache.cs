using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using OBSbbs.Yaza.Models;

namespace OBSbbs.Yaza.Llm
{
    /// <summary>
    /// Sunum guvenlik katmani. Onceden tanimlanmis demo cumleleri icin LLM'e HIC
    /// gitmeden aninda ve mukemmel bir <see cref="YazaAksiyon"/> dondurur.
    /// <para>
    /// Sozluk anahtari: <see cref="YerelNiyetCozucu.Normalize"/> ile normalize edilmis
    /// ve noktalamasi temizlenmis kullanici metni.
    /// </para>
    /// </summary>
    public static class YazaSenaryoCache
    {
        // FAZ 7'de demo provasi sirasinda, kullanilacak kesin cumleler buraya eklenecek.
        private static readonly Dictionary<string, YazaAksiyon> _senaryolar =
            new Dictionary<string, YazaAksiyon>(StringComparer.Ordinal);

        /// <summary>
        /// Verilen metne karsilik onceden tanimli bir senaryo aksiyonu varsa dondurur;
        /// yoksa null. Asla exception firlatmaz.
        /// </summary>
        public static YazaAksiyon Ara(string metin)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(metin))
                {
                    return null;
                }

                string anahtar = SenaryoAnahtari(metin);

                YazaAksiyon aksiyon;
                if (_senaryolar.TryGetValue(anahtar, out aksiyon) && aksiyon != null)
                {
                    aksiyon.Kaynak = "senaryo";
                    return aksiyon;
                }

                return null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Normalize eder ve noktalama isaretlerini temizler; sozlukte kullanilan
        /// anahtar biciminde metin uretir.
        /// </summary>
        private static string SenaryoAnahtari(string metin)
        {
            string normal = YerelNiyetCozucu.Normalize(metin);
            normal = Regex.Replace(normal, @"[^a-z0-9\s]", string.Empty);
            normal = Regex.Replace(normal, @"\s+", " ").Trim();
            return normal;
        }
    }
}
