using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Web.Hosting;

namespace OBSbbs.Yora.Core
{
    /// <summary>
    /// YORA'nin AI sistem talimatlarini (persona) saglar. IKI persona vardir ve
    /// ikisi de AYRI dosyalardan, AYRI onbelleklerle okunur:
    /// <list type="bullet">
    /// <item><see cref="Metin"/> — CANLI SPIKER (~/Yora/App_Data/yora-persona.md).
    /// Kisa, en fazla 2 cumle, pencere yorumu.</item>
    /// <item><see cref="AnalistMetin"/> — KAPANIS RAPORU ANALISTI
    /// (~/Yora/App_Data/yora-analist-persona.md). Uzun, 9 baslikli, teknik
    /// rapor. FFB 6.2 ile eklenmistir.</item>
    /// </list>
    /// Ikisi ayri dosyadir cunku roller birbirinin zitidir: spiker kisa ve
    /// anlik konusur, analist uzun ve yapisal yazar. Tek dosyada birlestirmek
    /// her iki cagriya da digerinin kurallarini tasirdi.
    /// <para>
    /// <b>Neden YedaPersona cagrilmiyor:</b> <see cref="Yeda.Core.YedaPersona"/>
    /// dosya yolunu <c>~/Yeda/App_Data/yeda-persona.md</c> olarak SABIT tutar ve
    /// disaridan yol almaz; YORA'nin personalari ise tamamen farkli roller
    /// tanimlar. YEDA dosyalarina tek satir eklemek YASAK oldugu icin
    /// (CLAUDE_YORA.md Bolum 3) ayni desen burada YORA'ya ozel olarak
    /// tekrarlanir; tekrarlanan sey yalnizca dosya okuma kabugu, paylasilan sey
    /// ise AI cagri yolunun tamamidir (bkz. <see cref="Llm.YoraAiKapisi"/>).
    /// </para>
    /// <para>
    /// 60 SANIYELIK CACHE — GEREKCE: sunum sirasinda persona dosyasini
    /// duzenleyip 1 dakika icinde etkisini gormek icin; rebuild/deploy
    /// gerekmez.
    /// </para>
    /// <para>
    /// Dosya bulunamazsa veya okunamazsa GOMULU MINIMAL fallback metin
    /// donulur ve Trace'e uyari yazilir. Bu property'ler ASLA bos string veya
    /// null dondurmez, exception firlatmaz.
    /// </para>
    /// </summary>
    public static class YoraPersona
    {
        private static readonly TimeSpan CacheSuresi = TimeSpan.FromSeconds(60);

        private const string SpikerDosyaYolu = "~/Yora/App_Data/yora-persona.md";

        private const string AnalistDosyaYolu = "~/Yora/App_Data/yora-analist-persona.md";

        /// <summary>
        /// Spiker personasi bulunamadiginda/okunamadiginda kullanilan gomulu
        /// kimlik. Kisa ama YORA spikerinin TUM mutlak yasaklarini (sayi
        /// uydurma, faz/BR kodu uretme, tavsiye verme, hukum verme) tasir —
        /// fallback metin de Bolum 6'ya tabidir.
        /// </summary>
        private const string SpikerFallback =
            "Sen YORA'sın (Yıldız Operasyon ve Risk Ajanı), canlı bir sistem yük testini " +
            "izleyen telemetri spikerisin. Türkçe, kısa, teknik ve sakin konuş; cevabın " +
            "EN FAZLA 2 CÜMLE olsun. Abartı, ünlem, emoji ve giriş cümlesi kullanma. " +
            "Sana verilen pencere özetindeki ölçümlerin DIŞINDA hiçbir sayı söyleme, sayı " +
            "uydurma. Faz numarası veya [BR-XX] kural kodu ÜRETME; yalnızca sana " +
            "verildiyse aynen kullan. Tavsiye/öneri verme, sistemin çöktüğünü veya güvende " +
            "olduğunu iddia etme. Değişime odaklan: ne arttı, ne düştü.";

        /// <summary>
        /// Analist personasi bulunamadiginda/okunamadiginda kullanilan gomulu
        /// kimlik. Dosya kadar ayrintili degildir ama RAPORU GECERSIZ KILACAK
        /// kurallarin hepsini tasir: 9 baslik, sayi uydurma yasagi, faz/BR
        /// uretme yasagi ve golge/gercek ayrimini yazma zorunlulugu.
        /// </summary>
        private const string AnalistFallback =
            "Sen kıdemli bir yazılım mimarı ve performans analistisin; bir yük testi sonrasında " +
            "teknik ekibe Türkçe, teknik ve ölçülü bir rapor yazıyorsun. Övgü ve pazarlama dili " +
            "kullanma; sıra daima bulgu → kanıt → sonuç olsun; belirsizliği belirsiz olarak söyle. " +
            "Şu dokuz başlığı AYNEN ve bu sırayla kullan: 1. Yönetici Özeti, 2. Yük Profili ve " +
            "Doygunluk Analizi, 3. Gecikme ve Kuyruk Davranışı, 4. Eşzamanlılık ve Kilitleme " +
            "Bulguları, 5. İş Kuralı Doğrulama Sonuçları, 6. Güvenlik Katmanı Gözlemleri, " +
            "7. Darboğaz Tespitleri ve Optimizasyon Önerileri, 8. Ölçüm Sınırlılıkları ve " +
            "Geçerlilik Notu, 9. Sonraki Adımlar (en fazla 5 madde). " +
            "MUTLAK KURALLAR: Sana verilmeyen hiçbir sayıyı kullanma; uydurulan tek bir sayı tüm " +
            "raporu geçersiz kılar. Bir metrik verilmemişse 'ölçülemedi' de, tahmin etme. Faz " +
            "numaralarını ve [BR-XX] kodlarını yalnızca sana verildiği gibi kullan, yenisini " +
            "üretme. 8. bölümde bu testin GÖLGE tablolarda koştuğunu, gölge şemanın indeks ve " +
            "istatistik davranışının gerçek üretim şemasıyla BİREBİR AYNI OLMADIĞINI ve " +
            "bulguların gerçek şemaya taşınırken yeniden doğrulanması gerektiğini AÇIKÇA yaz; " +
            "bu bölümü atlama veya yumuşatma. Optimizasyon önerileri spesifik olsun (tablo ve " +
            "indeks adı vererek); emin değilsen sonuna 'doğrulanmalı' ekle. Uzunluk 600-1000 " +
            "kelime; kısa tutmak için bölüm atlama.";

        private static readonly Onbellek _spiker = new Onbellek(SpikerDosyaYolu, SpikerFallback);

        private static readonly Onbellek _analist = new Onbellek(AnalistDosyaYolu, AnalistFallback);

        /// <summary>
        /// CANLI SPIKER persona metni. Ilk 60 saniyede tekrar cagrilirsa
        /// diskten yeniden okumaz, onbellekten doner.
        /// </summary>
        public static string Metin
        {
            get { return _spiker.Oku(); }
        }

        /// <summary>
        /// KAPANIS RAPORU ANALISTI persona metni (FFB 6.2). Ayni onbellek ve
        /// fallback sozlesmesi gecerlidir.
        /// </summary>
        public static string AnalistMetin
        {
            get { return _analist.Oku(); }
        }

        /// <summary>
        /// Tek bir persona dosyasinin 60 saniyelik onbellegi. Her persona kendi
        /// ornegini tutar; biri diskte degisince digerinin onbellegi
        /// ETKILENMEZ.
        /// </summary>
        private sealed class Onbellek
        {
            private readonly string _goreliYol;
            private readonly string _fallback;
            private readonly object _kilit = new object();

            private string _metin;
            private DateTime _zaman = DateTime.MinValue;

            internal Onbellek(string goreliYol, string fallback)
            {
                _goreliYol = goreliYol;
                _fallback = fallback;
            }

            internal string Oku()
            {
                try
                {
                    // Hizli yol: kilitsiz oku, tazeyse dogrudan don.
                    string mevcut = _metin;
                    if (mevcut != null && (DateTime.UtcNow - _zaman) < CacheSuresi)
                    {
                        return mevcut;
                    }

                    lock (_kilit)
                    {
                        // Kilit icinde tekrar kontrol et (baska thread zaten yenilemis olabilir).
                        if (_metin != null && (DateTime.UtcNow - _zaman) < CacheSuresi)
                        {
                            return _metin;
                        }

                        string yeni = DosyadanOku();
                        _metin = yeni;
                        _zaman = DateTime.UtcNow;
                        return yeni;
                    }
                }
                catch (Exception ex)
                {
                    // Kural: bu sinif asla exception firlatmaz, asla bos string donmez.
                    Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI +
                        " YoraPersona okumasi beklenmeyen hata (fallback donuluyor): " + ex.Message);
                    return _fallback;
                }
            }

            /// <summary>
            /// Persona dosyasini diskten UTF-8 olarak okur. Basarisiz olursa
            /// Trace'e uyari yazar ve fallback doner; exception firlatmaz.
            /// </summary>
            private string DosyadanOku()
            {
                try
                {
                    string tamYol = DosyaYoluCoz();
                    if (string.IsNullOrEmpty(tamYol) || !File.Exists(tamYol))
                    {
                        Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI +
                            " Persona dosyasi bulunamadi, fallback kullaniliyor: " + (tamYol ?? _goreliYol));
                        return _fallback;
                    }

                    string icerik = File.ReadAllText(tamYol, Encoding.UTF8);

                    if (string.IsNullOrWhiteSpace(icerik))
                    {
                        Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI +
                            " Persona dosyasi bos, fallback kullaniliyor: " + tamYol);
                        return _fallback;
                    }

                    return icerik;
                }
                catch (Exception ex)
                {
                    Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI +
                        " Persona dosyasi okunamadi, fallback kullaniliyor: " + ex.Message);
                    return _fallback;
                }
            }

            /// <summary>
            /// Goreli yolu fiziksel yola cozer. HostingEnvironment yoksa
            /// (web disi baglam) null doner.
            /// </summary>
            private string DosyaYoluCoz()
            {
                try
                {
                    return HostingEnvironment.MapPath(_goreliYol);
                }
                catch (Exception ex)
                {
                    Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " Persona dosya yolu cozulemedi: " + ex.Message);
                    return null;
                }
            }
        }
    }
}
