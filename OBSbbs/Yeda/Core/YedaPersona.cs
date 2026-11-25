using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Web.Hosting;

namespace OBSbbs.Yeda.Core
{
    /// <summary>
    /// Modele gonderilecek sistem talimatini (persona) saglar.
    /// Kaynak dosya /Yeda/App_Data/yeda-persona.md; UTF-8 olarak okunur.
    ///
    /// 60 SANIYELIK CACHE: GEREKCE: sunum sirasinda dosyayi duzenleyip
    /// 1 dakika icinde etkisini gormek icin; rebuild/deploy gerekmez.
    ///
    /// Dosya bulunamazsa veya okunamazsa GOMULU MINIMAL fallback metin
    /// donulur ve Trace'e uyari yazilir. Bu metot ASLA bos string veya
    /// null dondurmez, exception firlatmaz.
    /// </summary>
    public static class YedaPersona
    {
        private static readonly TimeSpan CacheSuresi = TimeSpan.FromSeconds(60);

        private const string GoreliDosyaYolu = "~/Yeda/App_Data/yeda-persona.md";

        /// <summary>
        /// Dosya bulunamadiginda/okunamadiginda kullanilan gomulu kimlik.
        /// Kisa (3-4 cumle) ama YEDA'nin temel kimligini tasir.
        /// </summary>
        private const string FallbackMetin =
            "Sen YEDA'sın, LTU SIS için çalışan salt okuyucu sistem gözlem ve analiz asistanısın. " +
            "LOPIX Tech University, bu portföy uygulamasının kurgusal üniversite kimliğidir. " +
            "Yalnızca sana verilen ağ trafiği, istatistik, denetim logu ve eğitim seti " +
            "referanslarına dayanarak kısa ve net cevap ver; görmediğin veriyi uydurma. " +
            "Tarihsel referanslardaki kurum adlarını, iletişim bilgilerini veya iç bağlantıları tekrarlama. " +
            "Sistemde değişiklik yapamazsın, yapabilirmiş gibi konuşma.";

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
                    Trace.TraceWarning("[YEDA] YedaPersona.Metin beklenmeyen hata (fallback donuluyor): " + ex.Message);
                    return FallbackMetin;
                }
            }
        }

        /// <summary>
        /// Persona dosyasini diskten UTF-8 olarak okur. Basarisiz olursa
        /// Trace'e uyari yazar ve FallbackMetin doner; exception firlatmaz.
        /// </summary>
        private static string DosyadanOku()
        {
            try
            {
                string tamYol = DosyaYoluCoz();
                if (string.IsNullOrEmpty(tamYol) || !File.Exists(tamYol))
                {
                    Trace.TraceWarning("[YEDA] Persona dosyasi bulunamadi, fallback kullaniliyor: " +
                        (tamYol ?? GoreliDosyaYolu));
                    return FallbackMetin;
                }

                string icerik = File.ReadAllText(tamYol, Encoding.UTF8);

                if (string.IsNullOrWhiteSpace(icerik))
                {
                    Trace.TraceWarning("[YEDA] Persona dosyasi bos, fallback kullaniliyor: " + tamYol);
                    return FallbackMetin;
                }

                return icerik;
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("[YEDA] Persona dosyasi okunamadi, fallback kullaniliyor: " + ex.Message);
                return FallbackMetin;
            }
        }

        /// <summary>
        /// "~/Yeda/App_Data/yeda-persona.md" gorelisini fiziksel yola cozer.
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
                Trace.TraceWarning("[YEDA] Persona dosya yolu cozulemedi: " + ex.Message);
                return null;
            }
        }
    }
}
