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
        private static readonly CultureInfo Kultur = KulturCoz();

        /// <summary>Alarm seviyesinin insan okunur karsiligi (0 = sakin, gosterilmez).</summary>
        private static readonly string[] AlarmAdlari = { "sakin", "izleme", "yüksek", "kritik" };

        private static readonly object _kilit = new object();

        /// <summary>Bir onceki pencerede kullanilan sablonun kimligi (ardisik tekrar yasagi).</summary>
        private static string _sonSablonId;

        /// <summary>Bir sablon: kimlik + uygulanabilirlik kosulu + cumle uretici.</summary>
        private sealed class Sablon
        {
            public string Id;
            public Func<YoraPencereOzeti, bool> Uygun;
            public Func<YoraPencereOzeti, string> Uret;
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
                Uret = o => o.SenaryoKodu + " senaryosu çalışıyor" + FazEki(o) + "; pencerede " +
                            Tam(o.HataSayisi) + " kural reddi kaydedildi."
            },
            new Sablon
            {
                Id = "SENARYO_TPS",
                Uygun = o => Doluysa(o.SenaryoKodu) && o.IslemSaniyedeOrtalama.HasValue,
                Uret = o => o.SenaryoKodu + " senaryosu çalışıyor" + FazEki(o) + ", işlem hızı " +
                            Ondalik(o.IslemSaniyedeOrtalama.Value) + "/sn."
            },

            // --- Eszamanlilik degisimi ---
            new Sablon
            {
                Id = "ESZAMANLI_ARTIS",
                Uygun = o => EszamanliFarki(o) > 0 && o.IslemSaniyedeOrtalama.HasValue,
                Uret = o => "Eşzamanlı kullanıcı sayısı " + Tam(o.EszamanliBaslangic.Value) +
                            " seviyesinden " + Tam(o.EszamanliBitis.Value) + " seviyesine çıktı, işlem hızı " +
                            Ondalik(o.IslemSaniyedeOrtalama.Value) + "/sn."
            },
            new Sablon
            {
                Id = "ESZAMANLI_DUSUS",
                Uygun = o => EszamanliFarki(o) < 0 && o.IslemSaniyedeOrtalama.HasValue,
                Uret = o => "Eşzamanlı kullanıcı sayısı " + Tam(o.EszamanliBaslangic.Value) +
                            " seviyesinden " + Tam(o.EszamanliBitis.Value) + " seviyesine indi, işlem hızı " +
                            Ondalik(o.IslemSaniyedeOrtalama.Value) + "/sn."
            },

            // --- Gecikme degisimi ---
            new Sablon
            {
                Id = "GECIKME_ARTIS",
                Uygun = o => o.OrtalamaGecikmeMs.HasValue && o.GecikmeDegisimMs.HasValue && o.GecikmeDegisimMs.Value > 0,
                Uret = o => "Ortalama gecikme " + Tam(o.OrtalamaGecikmeMs.Value) + " ms seviyesine yükseldi (+" +
                            Tam(o.GecikmeDegisimMs.Value) + " ms)."
            },
            new Sablon
            {
                Id = "GECIKME_DUSUS",
                Uygun = o => o.OrtalamaGecikmeMs.HasValue && o.GecikmeDegisimMs.HasValue && o.GecikmeDegisimMs.Value < 0,
                Uret = o => "Ortalama gecikme " + Tam(o.OrtalamaGecikmeMs.Value) + " ms seviyesine geriledi (" +
                            Tam(o.GecikmeDegisimMs.Value) + " ms)."
            },

            // --- Baski gostergeleri ---
            new Sablon
            {
                Id = "ALARM_P95",
                Uygun = o => o.AlarmSeviyesi.HasValue && o.AlarmSeviyesi.Value > 0 && o.P95GecikmeMs.HasValue,
                Uret = o => "Alarm seviyesi " + AlarmAdi(o.AlarmSeviyesi.Value) + ", P95 gecikme " +
                            Tam(o.P95GecikmeMs.Value) + " ms."
            },
            new Sablon
            {
                Id = "P95_KAPI",
                Uygun = o => o.P95GecikmeMs.HasValue && o.IslemKapisiYuzde.HasValue,
                Uret = o => "P95 gecikme " + Tam(o.P95GecikmeMs.Value) + " ms, işlem kapısı %" +
                            Ondalik(o.IslemKapisiYuzde.Value) + " dolulukta."
            },
            new Sablon
            {
                Id = "KUYRUK_TPS",
                Uygun = o => o.KuyrukDerinligi.HasValue && o.KuyrukDerinligi.Value > 0 && o.IslemSaniyedeOrtalama.HasValue,
                Uret = o => "Kuyrukta " + Tam(o.KuyrukDerinligi.Value) + " istek bekliyor, işlem hızı " +
                            Ondalik(o.IslemSaniyedeOrtalama.Value) + "/sn."
            },
            new Sablon
            {
                Id = "DEADLOCK",
                Uygun = o => o.DeadlockArtisi.HasValue && o.DeadlockArtisi.Value > 0,
                Uret = o => "Pencerede " + Tam(o.DeadlockArtisi.Value) +
                            " deadlock/zaman aşımı yeniden denemesi ölçüldü."
            },
            new Sablon
            {
                Id = "CPU_KAPI",
                Uygun = o => o.CpuYuzde.HasValue && o.IslemKapisiYuzde.HasValue,
                Uret = o => "CPU %" + Ondalik(o.CpuYuzde.Value) + ", işlem kapısı %" +
                            Ondalik(o.IslemKapisiYuzde.Value) + " dolulukta."
            },

            // --- Sabit yuk / genel durum ---
            new Sablon
            {
                Id = "SABIT_YUK",
                Uygun = o => EszamanliFarki(o) == 0 && o.EszamanliBitis.HasValue && o.OrtalamaGecikmeMs.HasValue,
                Uret = o => "Yük " + Tam(o.EszamanliBitis.Value) + " eşzamanlı kullanıcıda sabit, ortalama gecikme " +
                            Tam(o.OrtalamaGecikmeMs.Value) + " ms."
            },
            new Sablon
            {
                Id = "GENEL",
                Uygun = o => o.EszamanliBitis.HasValue && o.IslemSaniyedeOrtalama.HasValue,
                Uret = o => "Eşzamanlı kullanıcı " + Tam(o.EszamanliBitis.Value) + ", işlem hızı " +
                            Ondalik(o.IslemSaniyedeOrtalama.Value) + "/sn."
            },
            new Sablon
            {
                Id = "SADECE_TPS",
                Uygun = o => o.IslemSaniyedeOrtalama.HasValue,
                Uret = o => "Son " + Tam(o.PencereSn) + " saniyede işlem hızı " +
                            Ondalik(o.IslemSaniyedeOrtalama.Value) + "/sn."
            },
            new Sablon
            {
                Id = "SADECE_ESZAMANLI",
                Uygun = o => o.EszamanliBitis.HasValue,
                Uret = o => "Eşzamanlı kullanıcı " + Tam(o.EszamanliBitis.Value) + "."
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
        public static string Uret(YoraPencereOzeti ozet)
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

                    string cumle = secilen.Uret(ozet);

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

        private static string AlarmAdi(int seviye)
        {
            if (seviye < 0 || seviye >= AlarmAdlari.Length)
            {
                return "bilinmeyen";
            }

            return AlarmAdlari[seviye];
        }

        private static bool Doluysa(string metin)
        {
            return !string.IsNullOrWhiteSpace(metin);
        }

        private static string Tam(int deger)
        {
            return deger.ToString("N0", Kultur);
        }

        /// <summary>
        /// Ondalikli degeri okunur bicimde yazar: 10 ve uzeri tam sayiya
        /// yuvarlanir (ekranda "84" yeterlidir), altinda tek ondalik gosterilir
        /// ("3,4"). Yuvarlama bir OLCUM KAYBI degildir, yalnizca gosterimdir.
        /// </summary>
        private static string Ondalik(decimal deger)
        {
            decimal mutlak = Math.Abs(deger);

            if (mutlak >= 10m)
            {
                return Math.Round(deger, MidpointRounding.AwayFromZero).ToString("N0", Kultur);
            }

            return Math.Round(deger, 1, MidpointRounding.AwayFromZero).ToString("0.#", Kultur);
        }

        private static CultureInfo KulturCoz()
        {
            try
            {
                return CultureInfo.GetCultureInfo("tr-TR");
            }
            catch (Exception ex)
            {
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI +
                    " tr-TR kulturu bulunamadi, Invariant kullaniliyor: " + ex.Message);
                return CultureInfo.InvariantCulture;
            }
        }
    }
}
