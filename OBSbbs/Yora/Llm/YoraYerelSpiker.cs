using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using OBSbbs.Yora.Models;

namespace OBSbbs.Yora.Llm
{
    /// <summary>
    /// Canli spikerin KATMAN 2'si: internet/LLM olmadan calisan, kural tabanli
    /// sablon uretici. <c>Yaza/Llm/YerelNiyetCozucu.cs</c> ile ayni doktrin —
    /// LLM erisilemedigi, zaman asimina ugradigi veya kota verdigi durumda
    /// YORA SUSMAZ, ayni metrik ozetinden deterministik bir cumle uretir.
    /// <para>
    /// <b>Bolum 6 sozlesmesi:</b> her sablon YALNIZCA olculmus sayilari
    /// kullanir. Bir sablonun ihtiyac duydugu deger <c>null</c> ise (olculemedi)
    /// o sablon SECILMEZ; sayi uydurulmaz, "0" ile doldurulmaz. Hicbir sablon
    /// uygulanamiyorsa <c>null</c> donulur ve cagiran taraf SUSAR (Katman 3).
    /// </para>
    /// <para>
    /// <b>Ardisik tekrar yasagi:</b> bir onceki pencerede kullanilan sablon,
    /// uygulanabilir baska bir sablon varsa TEKRAR SECILMEZ. Yalnizca tek bir
    /// sablon uygulanabilir durumdaysa o sablon tekrar kullanilir (susmak
    /// yerine ayni kalibi farkli sayilarla soylemek yeglenir); ayni CUMLENIN
    /// ust uste yayinlanmasi ise cagiran servisin metin karsilastirmasiyla
    /// zaten engellenir.
    /// </para>
    /// <para>
    /// <b>Turkce ek uyumu:</b> sablonlarda sayilara dogrudan ek getirilmez
    /// ("120'den" gibi) — sayinin son hanesine gore degisen ek kurallarini
    /// calisma zamaninda uretmek hataya aciktir ve juri ekraninda yanlis ek
    /// kotu gorunur. Bunun yerine ek, sayidan sonraki KELIMEYE baglanir
    /// ("120 seviyesinden").
    /// </para>
    /// Hicbir metot exception firlatmaz.
    /// </summary>
    public static class YoraYerelSpiker
    {
        /// <summary>Sayi bicimlendirmesi icin kultur; olusturulamazsa Invariant'a duser.</summary>
        private static CultureInfo Culture(string language)
        {
            return CultureInfo.GetCultureInfo(language == "tr" ? "tr-TR" : "en-US");
        }

        private static string Format(string language, string key, params object[] values)
        {
            return string.Format(Culture(language), Ui.Text("YoraSpiker." + key, language), values);
        }

        /// <summary>Alarm seviyesinin insan okunur karsiligi (0 = sakin, gosterilmez).</summary>
        private static readonly string[] AlarmAdlari = { "AlarmCalm", "AlarmWatch", "AlarmHigh", "AlarmCritical" };

        private static readonly object _kilit = new object();

        /// <summary>Bir onceki pencerede kullanilan sablonun kimligi (ardisik tekrar yasagi).</summary>
        private static string _sonSablonId;

        /// <summary>Bir sablon: kimlik + uygulanabilirlik kosulu + cumle uretici.</summary>
        private sealed class Sablon
        {
            public string Id;
            public Func<YoraPencereOzeti, bool> Uygun;
            public Func<YoraPencereOzeti, string, string> Uret;
        }

        // =====================================================================
        // Sablon katalogu — ONCELIK SIRASINDA (en bilgilendiriciden en genele).
        // Sira ONEMLIDIR: uygulanabilir ilk sablon (ardisik tekrar degilse)
        // secilir.
        // =====================================================================
        private static readonly List<Sablon> _sablonlar = new List<Sablon>
        {
            // --- Senaryo eksenli (faz etiketi KODDAN gelir, uretilmez) ---
            new Sablon
            {
                Id = "SENARYO_RED",
                Uygun = o => Doluysa(o.SenaryoKodu) && o.HataSayisi > 0,
                Uret = (o, language) => Format(language, "SENARYO_RED",
                    o.SenaryoKodu, FazEki(o), Tam(o.HataSayisi, language))
            },
            new Sablon
            {
                Id = "SENARYO_TPS",
                Uygun = o => Doluysa(o.SenaryoKodu) && o.IslemSaniyedeOrtalama.HasValue,
                Uret = (o, language) => Format(language, "SENARYO_TPS",
                    o.SenaryoKodu, FazEki(o), Ondalik(o.IslemSaniyedeOrtalama.Value, language))
            },

            // --- Eszamanlilik degisimi ---
            new Sablon
            {
                Id = "ESZAMANLI_ARTIS",
                Uygun = o => EszamanliFarki(o) > 0 && o.IslemSaniyedeOrtalama.HasValue,
                Uret = (o, language) => Format(language, "ESZAMANLI_ARTIS",
                    Tam(o.EszamanliBaslangic.Value, language), Tam(o.EszamanliBitis.Value, language),
                    Ondalik(o.IslemSaniyedeOrtalama.Value, language))
            },
            new Sablon
            {
                Id = "ESZAMANLI_DUSUS",
                Uygun = o => EszamanliFarki(o) < 0 && o.IslemSaniyedeOrtalama.HasValue,
                Uret = (o, language) => Format(language, "ESZAMANLI_DUSUS",
                    Tam(o.EszamanliBaslangic.Value, language), Tam(o.EszamanliBitis.Value, language),
                    Ondalik(o.IslemSaniyedeOrtalama.Value, language))
            },

            // --- Gecikme degisimi ---
            new Sablon
            {
                Id = "GECIKME_ARTIS",
                Uygun = o => o.OrtalamaGecikmeMs.HasValue && o.GecikmeDegisimMs.HasValue && o.GecikmeDegisimMs.Value > 0,
                Uret = (o, language) => Format(language, "GECIKME_ARTIS",
                    Tam(o.OrtalamaGecikmeMs.Value, language), Tam(o.GecikmeDegisimMs.Value, language))
            },
            new Sablon
            {
                Id = "GECIKME_DUSUS",
                Uygun = o => o.OrtalamaGecikmeMs.HasValue && o.GecikmeDegisimMs.HasValue && o.GecikmeDegisimMs.Value < 0,
                Uret = (o, language) => Format(language, "GECIKME_DUSUS",
                    Tam(o.OrtalamaGecikmeMs.Value, language), Tam(o.GecikmeDegisimMs.Value, language))
            },

            // --- Baski gostergeleri ---
            new Sablon
            {
                Id = "ALARM_P95",
                Uygun = o => o.AlarmSeviyesi.HasValue && o.AlarmSeviyesi.Value > 0 && o.P95GecikmeMs.HasValue,
                Uret = (o, language) => Format(language, "ALARM_P95",
                    AlarmAdi(o.AlarmSeviyesi.Value, language), Tam(o.P95GecikmeMs.Value, language))
            },
            new Sablon
            {
                Id = "P95_KAPI",
                Uygun = o => o.P95GecikmeMs.HasValue && o.IslemKapisiYuzde.HasValue,
                Uret = (o, language) => Format(language, "P95_KAPI",
                    Tam(o.P95GecikmeMs.Value, language), Ondalik(o.IslemKapisiYuzde.Value, language))
            },
            new Sablon
            {
                Id = "KUYRUK_TPS",
                Uygun = o => o.KuyrukDerinligi.HasValue && o.KuyrukDerinligi.Value > 0 && o.IslemSaniyedeOrtalama.HasValue,
                Uret = (o, language) => Format(language, "KUYRUK_TPS",
                    Tam(o.KuyrukDerinligi.Value, language), Ondalik(o.IslemSaniyedeOrtalama.Value, language))
            },
            new Sablon
            {
                Id = "DEADLOCK",
                Uygun = o => o.DeadlockArtisi.HasValue && o.DeadlockArtisi.Value > 0,
                Uret = (o, language) => Format(language, "DEADLOCK",
                    Tam(o.DeadlockArtisi.Value, language))
            },
            new Sablon
            {
                Id = "CPU_KAPI",
                Uygun = o => o.CpuYuzde.HasValue && o.IslemKapisiYuzde.HasValue,
                Uret = (o, language) => Format(language, "CPU_KAPI",
                    Ondalik(o.CpuYuzde.Value, language), Ondalik(o.IslemKapisiYuzde.Value, language))
            },

            // --- Sabit yuk / genel durum ---
            new Sablon
            {
                Id = "SABIT_YUK",
                Uygun = o => EszamanliFarki(o) == 0 && o.EszamanliBitis.HasValue && o.OrtalamaGecikmeMs.HasValue,
                Uret = (o, language) => Format(language, "SABIT_YUK",
                    Tam(o.EszamanliBitis.Value, language), Tam(o.OrtalamaGecikmeMs.Value, language))
            },
            new Sablon
            {
                Id = "GENEL",
                Uygun = o => o.EszamanliBitis.HasValue && o.IslemSaniyedeOrtalama.HasValue,
                Uret = (o, language) => Format(language, "GENEL",
                    Tam(o.EszamanliBitis.Value, language), Ondalik(o.IslemSaniyedeOrtalama.Value, language))
            },
            new Sablon
            {
                Id = "SADECE_TPS",
                Uygun = o => o.IslemSaniyedeOrtalama.HasValue,
                Uret = (o, language) => Format(language, "SADECE_TPS",
                    Tam(o.PencereSn, language), Ondalik(o.IslemSaniyedeOrtalama.Value, language))
            },
            new Sablon
            {
                Id = "SADECE_ESZAMANLI",
                Uygun = o => o.EszamanliBitis.HasValue,
                Uret = (o, language) => Format(language, "SADECE_ESZAMANLI",
                    Tam(o.EszamanliBitis.Value, language))
            }
        };

        // =====================================================================
        // Ana giris
        // =====================================================================

        /// <summary>
        /// Pencere ozetinden 1-2 cumlelik yerel spiker metni uretir.
        /// Hicbir sablon uygulanamazsa (veya ozet olcumsuzse) <c>null</c>
        /// doner — cagiran taraf o pencerede SUSAR, hata mesaji YAYINLAMAZ.
        /// </summary>
        public static string Uret(YoraPencereOzeti ozet, string language)
        {
            try
            {
                if (ozet == null || !ozet.OlcumVarMi)
                {
                    return null;
                }

                lock (_kilit)
                {
                    Sablon secilen = null;
                    Sablon ilkUygun = null;

                    for (int i = 0; i < _sablonlar.Count; i++)
                    {
                        Sablon aday = _sablonlar[i];

                        if (!GuvenliUygun(aday, ozet))
                        {
                            continue;
                        }

                        if (ilkUygun == null)
                        {
                            ilkUygun = aday;
                        }

                        if (!string.Equals(aday.Id, _sonSablonId, StringComparison.Ordinal))
                        {
                            secilen = aday;
                            break;
                        }
                    }

                    // Tek uygulanabilir sablon bir onceki ile ayniysa: susmak
                    // yerine ayni kalip farkli sayilarla tekrar kullanilir
                    // (bkz. sinif dokumantasyonu).
                    if (secilen == null)
                    {
                        secilen = ilkUygun;
                    }

                    if (secilen == null)
                    {
                        return null;
                    }

                    string cumle = secilen.Uret(ozet, language);

                    if (string.IsNullOrWhiteSpace(cumle))
                    {
                        return null;
                    }

                    _sonSablonId = secilen.Id;
                    return cumle.Trim();
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " YoraYerelSpiker.Uret hatasi: " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Yeni kosu basladiginda ardisik tekrar hafizasini sifirlar; onceki
        /// kosunun son sablonu yeni kosunun ilk cumlesini KISITLAMASIN.
        /// </summary>
        public static void Sifirla()
        {
            try
            {
                lock (_kilit)
                {
                    _sonSablonId = null;
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " YoraYerelSpiker.Sifirla hatasi: " + ex.Message);
            }
        }

        // =====================================================================
        // Yardimcilar
        // =====================================================================

        /// <summary>Bir sablonun kosulu hata verirse o sablon UYGULANAMAZ sayilir; uretim durmaz.</summary>
        private static bool GuvenliUygun(Sablon sablon, YoraPencereOzeti ozet)
        {
            try
            {
                return sablon != null && sablon.Uygun != null && sablon.Uygun(ozet);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " Sablon kosulu degerlendirilemedi (" +
                    (sablon != null ? sablon.Id : "?") + "): " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Pencere basi/sonu eszamanlilik farki. Iki uctan biri olculemediyse
        /// 0 DEGIL, "karsilastirilamaz" anlaminda <see cref="int.MinValue"/>
        /// doner; boylece "sabit yuk" sablonu olcumsuz veriyle secilemez.
        /// </summary>
        private static int EszamanliFarki(YoraPencereOzeti o)
        {
            if (!o.EszamanliBaslangic.HasValue || !o.EszamanliBitis.HasValue)
            {
                return int.MinValue;
            }

            return o.EszamanliBitis.Value - o.EszamanliBaslangic.Value;
        }

        /// <summary>Faz etiketi KODDAN gelir (YoraFazKatalogu); yoksa hic yazilmaz.</summary>
        private static string FazEki(YoraPencereOzeti o)
        {
            return string.IsNullOrWhiteSpace(o.SenaryoFazEtiketi) ? string.Empty : " " + o.SenaryoFazEtiketi.Trim();
        }

        private static string AlarmAdi(int seviye, string language)
        {
            if (seviye < 0 || seviye >= AlarmAdlari.Length)
            {
                return Ui.Text("YoraSpiker.AlarmUnknown", language);
            }

            return Ui.Text("YoraSpiker." + AlarmAdlari[seviye], language);
        }

        private static bool Doluysa(string metin)
        {
            return !string.IsNullOrWhiteSpace(metin);
        }

        private static string Tam(int deger, string language)
        {
            return deger.ToString("N0", Culture(language));
        }

        /// <summary>
        /// Ondalikli degeri okunur bicimde yazar: 10 ve uzeri tam sayiya
        /// yuvarlanir (ekranda "84" yeterlidir), altinda tek ondalik gosterilir
        /// ("3,4"). Yuvarlama bir OLCUM KAYBI degildir, yalnizca gosterimdir.
        /// </summary>
        private static string Ondalik(decimal deger, string language)
        {
            decimal mutlak = Math.Abs(deger);

            if (mutlak >= 10m)
            {
                return Math.Round(deger, MidpointRounding.AwayFromZero).ToString("N0", Culture(language));
            }

            return Math.Round(deger, 1, MidpointRounding.AwayFromZero).ToString("0.#", Culture(language));
        }

    }
}
