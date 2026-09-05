using System;
using System.Collections.Generic;

namespace OBSbbs.Yora.Core
{
    /// <summary>
    /// Bir senaryo/olay kodunun egitim seti icindeki faz karsiligini tasiyan
    /// salt-okunur kayit. Alanlarin anlami:
    /// <list type="bullet">
    /// <item><see cref="SenaryoKodu"/>: orn "KONTENJAN_YARISI".</item>
    /// <item><see cref="FazKodu"/>: orn "9.3" (bazi kayitlarda "C2"/"C4.2" gibi
    /// harf onekli capraz-kesit faz kodlari da olabilir).</item>
    /// <item><see cref="FazAdi"/>: orn "Yarış Durumu Doğrulaması".</item>
    /// <item><see cref="BrKodlari"/>: ilgili is kurali kodlari; yoksa bos dizi
    /// (asla null).</item>
    /// <item><see cref="Aciklama"/>: log satirinin yanina basilacak tek cumle.</item>
    /// </list>
    /// </summary>
    public sealed class YoraFazKaydi
    {
        public string SenaryoKodu { get; }
        public string FazKodu { get; }
        public string FazAdi { get; }
        public string[] BrKodlari { get; }
        public string Aciklama { get; }

        internal YoraFazKaydi(string senaryoKodu, string fazKodu, string fazAdi, string[] brKodlari, string aciklama)
        {
            SenaryoKodu = senaryoKodu;
            FazKodu = fazKodu;
            FazAdi = fazAdi;
            BrKodlari = brKodlari ?? Bos;
            Aciklama = aciklama;
        }

        private static readonly string[] Bos = new string[0];
    }

    /// <summary>
    /// Senaryo/olay kodu -&gt; egitim seti faz numarasi eslesmesinin TEK kaynagi.
    /// <para>
    /// ELLE BAKIMLIDIR. Yeni senaryo eklendiginde buraya satir eklenmezse log
    /// satiri faz etiketi TASIMAZ (hata vermez, sessizce etiketsiz kalir).
    /// Yeda/Core/FazHaritasi.cs ile ayni bakim disiplini.
    /// </para>
    /// <para>
    /// CLAUDE_YORA.md Bolum 9 (Determinizm Kurali) geregi bu eslesme SABITTIR:
    /// AI'ya faz numarasi sordurulmaz, AI yalnizca serbest yorum uretir.
    /// </para>
    /// <para>
    /// Hicbir metodu exception firlatmaz.
    /// </para>
    /// </summary>
    public static class YoraFazKatalogu
    {
        private static readonly Dictionary<string, YoraFazKaydi> _kayitlar =
            new Dictionary<string, YoraFazKaydi>(StringComparer.OrdinalIgnoreCase)
            {
                {
                    "KONTENJAN_YARISI",
                    new YoraFazKaydi("KONTENJAN_YARISI", "FC-9.3", "Yarış Durumu Doğrulaması",
                        new[] { "BR-08" },
                        "Atomik kontenjan güncellemesinde son koltuk için eşzamanlı yarış doğrulanıyor.")
                },
                {
                    "CIFT_SEKME",
                    new YoraFazKaydi("CIFT_SEKME", "FC-5.5", "Öğrenci Modülü Doğrulaması",
                        new[] { "BR-04" },
                        "Aynı öğrencinin iki sekmeden aynı anda seçim denemesi doğrulanıyor.")
                },
                {
                    "KREDI_LIMITI",
                    new YoraFazKaydi("KREDI_LIMITI", "FXB-7.2", "Dinamik Kredi Limiti",
                        new[] { "BR-06" },
                        "Öğrencinin dinamik kredi limitini aşan seçim denemesi doğrulanıyor.")
                },
                {
                    "KREDI_LIMITI_KADEME",
                    new YoraFazKaydi("KREDI_LIMITI_KADEME", "FXB-7G", "GNO Kademeli Limit",
                        new[] { "BR-06" },
                        "GNO kademesine göre belirlenen kredi limitinin uygulandığı doğrulanıyor.")
                },
                {
                    "SAAT_CAKISMASI",
                    new YoraFazKaydi("SAAT_CAKISMASI", "FC-5.3", "Ders Seçim Ekranı",
                        new[] { "BR-07" },
                        "Seçilmek istenen dersin mevcut program ile saat çakışması doğrulanıyor.")
                },
                {
                    "MUKERRER_SECIM",
                    new YoraFazKaydi("MUKERRER_SECIM", "FC-5.2", "İş Kuralları Motoru",
                        new[] { "BR-04" },
                        "Aynı kosuda aynı dersin tekrarlanan seçim denemesi reddediliyor.")
                },
                {
                    "ALTTAN_DERS_ONCELIK",
                    new YoraFazKaydi("ALTTAN_DERS_ONCELIK", "FXB-8.2", "Alttan Ders ve Tekrar Mantığı",
                        new[] { "BR-32" },
                        "Alttan ders önceliğinin doğru uygulandığı doğrulanıyor.")
                },
                {
                    "GECILMIS_DERS_REDDI",
                    new YoraFazKaydi("GECILMIS_DERS_REDDI", "FXB-8.2", "Alttan Ders ve Tekrar Mantığı",
                        new[] { "BR-32" },
                        "Daha önce başarıyla geçilmiş bir dersin tekrar seçim denemesi reddediliyor.")
                },
                {
                    "IDOR_DENEMESI",
                    new YoraFazKaydi("IDOR_DENEMESI", "FXB-4.3", "Not Giriş Yetki Zinciri",
                        new[] { "BR-13" },
                        "Başka bir öğrenci/kayıt kimliği üzerinden yetkisiz erişim denemesi doğrulanıyor.")
                },
                {
                    "YETKISIZ_ERISIM",
                    new YoraFazKaydi("YETKISIZ_ERISIM", "FC-9.4", "Güvenlik Sertleştirme",
                        null,
                        "Yetkisiz erişim denemesinin çekirdek tarafından reddedildiği doğrulanıyor.")
                },
                {
                    "SQL_ENJEKSIYON",
                    new YoraFazKaydi("SQL_ENJEKSIYON", "FC-9.4", "Güvenlik Sertleştirme",
                        null,
                        "SQL enjeksiyon denemesinin parametreli sorgular tarafından etkisiz kılındığı doğrulanıyor.")
                },
                {
                    "BRUTEFORCE",
                    new YoraFazKaydi("BRUTEFORCE", "FXB-4.2", "Oturum Sertleştirmesi",
                        null,
                        "Ardışık hatalı giriş denemelerine karşı oturum sertleştirmesi doğrulanıyor.")
                },
                {
                    "SECIM_PENCERESI",
                    new YoraFazKaydi("SECIM_PENCERESI", "FC-5.1", "Öğrenci Dashboard",
                        new[] { "BR-02" },
                        "Ders seçim penceresi kapalıyken yapılan seçim denemesi reddediliyor.")
                },
                {
                    "DEADLOCK_RETRY",
                    new YoraFazKaydi("DEADLOCK_RETRY", "C2", "EF Retry Stratejisi",
                        null,
                        "Deadlock/timeout sonrası otomatik yeniden deneme stratejisi doğrulanıyor.")
                }
            };

        /// <summary>
        /// Senaryo koduna karsilik gelen katalog kaydini dondurur. Bulunamazsa
        /// veya senaryoKodu bos/null ise null doner; ASLA exception firlatmaz.
        /// </summary>
        public static YoraFazKaydi Bul(string senaryoKodu)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(senaryoKodu))
                {
                    return null;
                }

                YoraFazKaydi kayit;
                return _kayitlar.TryGetValue(senaryoKodu.Trim(), out kayit) ? kayit : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// "(Faz 9.3 Live Test)" bicimindeki ekran/log etiketini uretir.
        /// Senaryo kodu katalogda bulunamazsa BOS STRING doner — yanlis etiket
        /// basmaktansa hic basmamak yeğdir (CLAUDE_YORA.md Bolum 9'un dogrudan
        /// sonucu).
        /// </summary>
        public static string Etiket(string senaryoKodu)
        {
            try
            {
                YoraFazKaydi kayit = Bul(senaryoKodu);
                if (kayit == null || string.IsNullOrWhiteSpace(kayit.FazKodu))
                {
                    return string.Empty;
                }

                string fazKodu = kayit.FazKodu.Trim();

                // Eğer zaten FXB- veya Faz ile başlıyorsa tekrar "Faz " ekleme
                if (fazKodu.StartsWith("FXB", StringComparison.OrdinalIgnoreCase) ||
                    fazKodu.StartsWith("FC", StringComparison.OrdinalIgnoreCase) ||
                    fazKodu.StartsWith("Faz", StringComparison.OrdinalIgnoreCase))
                {
                    return "(" + fazKodu + " Live Test)";
                }

                // Sadece "9.3" gibi saf sayı gelirse başına "Faz " koy
                return "(Faz " + fazKodu + " Live Test)";
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// Rapor ekrani icin katalogdaki tum kayitlarin salt-okunur listesi.
        /// ASLA null donmez; hata halinde bos liste doner.
        /// </summary>
        public static IReadOnlyList<YoraFazKaydi> TumKayitlar()
        {
            try
            {
                return new List<YoraFazKaydi>(_kayitlar.Values);
            }
            catch (Exception)
            {
                return new List<YoraFazKaydi>();
            }
        }
    }
}
