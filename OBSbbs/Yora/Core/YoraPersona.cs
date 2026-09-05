using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Web.Hosting;

namespace OBSbbs.Yora.Core
{
    /// <summary>
    /// Canli spikere gonderilecek sistem talimatini (persona) saglar.
    /// Kaynak dosya /Yora/App_Data/yora-persona.md; UTF-8 olarak okunur.
    /// <para>
    /// <b>Neden YedaPersona cagrilmiyor:</b> <see cref="Yeda.Core.YedaPersona"/>
    /// dosya yolunu <c>~/Yeda/App_Data/yeda-persona.md</c> olarak SABIT tutar ve
    /// disaridan yol almaz; YORA'nin personasi ise tamamen farkli bir rol
    /// (telemetri spikeri) tanimlar. YEDA dosyalarina tek satir eklemek YASAK
    /// oldugu icin (CLAUDE_YORA.md Bolum 3) ayni desen burada YORA'ya ozel
    /// olarak tekrarlanir; tekrarlanan sey yalnizca ~40 satirlik dosya okuma
    /// kabugu, paylasilan sey ise AI cagri yolunun tamamidir (bkz.
    /// <see cref="Llm.YoraAiKapisi"/>).
    /// </para>
    /// <para>
    /// 60 SANIYELIK CACHE — GEREKCE: sunum sirasinda persona dosyasini
    /// duzenleyip 1 dakika icinde etkisini gormek icin; rebuild/deploy
    /// gerekmez.
    /// </para>
    /// <para>
    /// Dosya bulunamazsa veya okunamazsa GOMULU MINIMAL fallback metin
    /// donulur ve Trace'e uyari yazilir. Bu property ASLA bos string veya
    /// null dondurmez, exception firlatmaz.
    /// </para>
    /// </summary>
    public static class YoraPersona
    {
        private static readonly TimeSpan CacheSuresi = TimeSpan.FromSeconds(60);

        private const string GoreliDosyaYolu = "~/Yora/App_Data/yora-persona.md";

        /// <summary>
        /// Dosya bulunamadiginda/okunamadiginda kullanilan gomulu kimlik.
        /// Kisa ama YORA spikerinin TUM mutlak yasaklarini (sayi uydurma,
        /// faz/BR kodu uretme, tavsiye verme, hukum verme) tasir — fallback
        /// metin de Bolum 6'ya tabidir.
        /// </summary>
        private const string FallbackMetin =
            "Sen YORA'sın (Yıldız Operasyon ve Risk Ajanı), canlı bir sistem yük testini " +
            "izleyen telemetri spikerisin. Türkçe, kısa, teknik ve sakin konuş; cevabın " +
            "EN FAZLA 2 CÜMLE olsun. Abartı, ünlem, emoji ve giriş cümlesi kullanma. " +
            "Sana verilen pencere özetindeki ölçümlerin DIŞINDA hiçbir sayı söyleme, sayı " +
            "uydurma. Faz numarası veya [BR-XX] kural kodu ÜRETME; yalnızca sana " +
            "verildiyse aynen kullan. Tavsiye/öneri verme, sistemin çöktüğünü veya güvende " +
            "olduğunu iddia etme. Değişime odaklan: ne arttı, ne düştü.";

        private static readonly object _kilit = new object();
        private static string _onbellekMetin;
        private static DateTime _onbellekZamani = DateTime.MinValue;

        /// <summary>
        /// Persona metnini dondurur. Ilk 60 saniyede tekrar cagrilirsa
        /// diskten yeniden okumaz, onbellekten doner.
        /// </summary>
        public static string Metin
        {
            get
            {
                try
                {
                    // Hizli yol: kilitsiz oku, tazeyse dogrudan don.
                    string mevcut = _onbellekMetin;
                    if (mevcut != null && (DateTime.UtcNow - _onbellekZamani) < CacheSuresi)
                    {
                        return mevcut;
                    }

                    lock (_kilit)
                    {
                        // Kilit icinde tekrar kontrol et (baska thread zaten yenilemis olabilir).
                        if (_onbellekMetin != null && (DateTime.UtcNow - _onbellekZamani) < CacheSuresi)
                        {
                            return _onbellekMetin;
                        }

                        string yeni = DosyadanOku();
                        _onbellekMetin = yeni;
                        _onbellekZamani = DateTime.UtcNow;
                        return yeni;
                    }
                }
                catch (Exception ex)
                {
                    // Kural: bu sinif asla exception firlatmaz, asla bos string donmez.
                    Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI +
                        " YoraPersona.Metin beklenmeyen hata (fallback donuluyor): " + ex.Message);
                    return FallbackMetin;
                }
            }
        }

        /// <summary>
        /// Persona dosyasini diskten UTF-8 olarak okur. Basarisiz olursa
        /// Trace'e uyari yazar ve <see cref="FallbackMetin"/> doner;
        /// exception firlatmaz.
        /// </summary>
        private static string DosyadanOku()
        {
            try
            {
                string tamYol = DosyaYoluCoz();
                if (string.IsNullOrEmpty(tamYol) || !File.Exists(tamYol))
                {
                    Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI +
                        " Persona dosyasi bulunamadi, fallback kullaniliyor: " + (tamYol ?? GoreliDosyaYolu));
                    return FallbackMetin;
                }

                string icerik = File.ReadAllText(tamYol, Encoding.UTF8);

                if (string.IsNullOrWhiteSpace(icerik))
                {
                    Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI +
                        " Persona dosyasi bos, fallback kullaniliyor: " + tamYol);
                    return FallbackMetin;
                }

                return icerik;
            }
            catch (Exception ex)
            {
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI +
                    " Persona dosyasi okunamadi, fallback kullaniliyor: " + ex.Message);
                return FallbackMetin;
            }
        }

        /// <summary>
        /// "~/Yora/App_Data/yora-persona.md" gorelisini fiziksel yola cozer.
        /// HostingEnvironment yoksa (web disi baglam) null doner.
        /// </summary>
        private static string DosyaYoluCoz()
        {
            try
            {
                return HostingEnvironment.MapPath(GoreliDosyaYolu);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " Persona dosya yolu cozulemedi: " + ex.Message);
                return null;
            }
        }
    }
}
