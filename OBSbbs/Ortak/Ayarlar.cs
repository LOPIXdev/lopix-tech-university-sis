using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;

namespace OBSbbs.Ortak
{
    /// <summary>
    /// YAZA modülü tarafından okunan/yazılan dinamik iş kuralı katmanı.
    /// SandboxCozucu kancası Yaza/Core/YazaSandboxCozucu.cs tarafından doldurulur.
    ///
    /// Projedeki tüm dinamik iş kuralı değerlerinin okunduğu TEK kapıdır.
    /// YazaAyar tablosu EDMX'te tanımlı olmadığından erişim ham SQL ile yapılır.
    /// Bu sınıf hiçbir koşulda çağıranına exception fırlatmaz.
    /// </summary>
    public static class Ayarlar
    {
        private static readonly ConcurrentDictionary<string, string> _cache =
            new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static DateTime _sonYukleme = DateTime.MinValue;
        private const int CacheOmruSaniye = 15;
        private static readonly object _kilit = new object();

        /// <summary>
        /// Faz 4 (Sandbox) kancası. Doldurulduğunda canlı değerden önce bu çözücü çağrılır;
        /// null'dan farklı bir değer dönerse o kullanılır. Şu an boştur.
        /// </summary>
        public static Func<string, string> SandboxCozucu = null;

        #region İsimlendirilmiş Özellikler

        /// <summary>
        /// Bir öğrencinin bir dönemde seçebileceği toplam kredi üst sınırı. Varsayılan 30.
        /// </summary>
        public static int MaksimumKredi => Int("MAKSIMUM_KREDI", 30);

        /// <summary>
        /// Ders saati çakışma denetiminin aktif olup olmadığı. Varsayılan true.
        /// </summary>
        public static bool CakismaKontroluAktif => Bool("CAKISMA_KONTROLU_AKTIF", true);

        /// <summary>
        /// Bir IP adresinin 5 dakikalık pencerede yapabileceği başarısız giriş sayısı. Varsayılan 15.
        /// </summary>
        public static int GirisMaksDeneme => Int("GIRIS_MAKS_DENEME", 15);

        /// <summary>
        /// Üstün başarılı öğrencilere (GNO &gt;= USTUN_BASARI_GNO_BARAJI) tanınan ek kredi hakkı.
        /// Taban limite (<see cref="MaksimumKredi"/>) EKLENİR. Varsayılan Sabitler.KREDI_BONUS_USTUN.
        /// </summary>
        public static int KrediBonusUstun => Int("KREDI_BONUS_USTUN", Sabitler.KREDI_BONUS_USTUN);

        /// <summary>
        /// Sınamalı öğrencilerden (GNO &lt; SINAMALI_GNO_BARAJI) kısılan kredi miktarı.
        /// Taban limitten (<see cref="MaksimumKredi"/>) DÜŞÜLÜR. Varsayılan Sabitler.KREDI_KISIT_SINAMALI.
        /// </summary>
        public static int KrediKisitSinamali => Int("KREDI_KISIT_SINAMALI", Sabitler.KREDI_KISIT_SINAMALI);

        #endregion

        #region Tipli Okuyucular

        /// <summary>
        /// Anahtarın çözülmüş ham (string) değerini döndürür; çözülemezse null.
        /// Çözme sırası: SandboxCozucu → cache → null.
        /// </summary>
        private static string Ham(string anahtar)
        {
            if (string.IsNullOrWhiteSpace(anahtar))
            {
                return null;
            }

            // a) Sandbox çözücü
            var cozucu = SandboxCozucu;
            if (cozucu != null)
            {
                try
                {
                    var sandboxDeger = cozucu(anahtar);
                    if (sandboxDeger != null)
                    {
                        return sandboxDeger;
                    }
                }
                catch (Exception ex)
                {
                    LogHelper.Uyari("[Ayarlar] SandboxCozucu hata verdi, canlı değere düşülüyor: " + anahtar + " - " + ex.Message);
                }
            }

            // b) Cache
            CacheTazele();
            string deger;
            if (_cache.TryGetValue(anahtar, out deger))
            {
                return deger;
            }

            // c) Bulunamadı
            return null;
        }

        /// <summary>
        /// Anahtarı int olarak okur; çözülemez veya parse edilemezse <paramref name="varsayilan"/> döner.
        /// </summary>
        public static int Int(string anahtar, int varsayilan)
        {
            var ham = Ham(anahtar);
            if (ham != null && int.TryParse(ham.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int sonuc))
            {
                return sonuc;
            }
            return varsayilan;
        }

        /// <summary>
        /// Anahtarı bool olarak okur. "true", "1" ve "evet" (büyük/küçük harf duyarsız) doğru kabul edilir.
        /// Çözülemezse <paramref name="varsayilan"/> döner.
        /// </summary>
        public static bool Bool(string anahtar, bool varsayilan)
        {
            var ham = Ham(anahtar);
            if (ham == null)
            {
                return varsayilan;
            }

            var normal = ham.Trim().ToLowerInvariant();
            if (normal == "true" || normal == "1" || normal == "evet")
            {
                return true;
            }
            if (normal == "false" || normal == "0" || normal == "hayir" || normal == "hayır")
            {
                return false;
            }
            return varsayilan;
        }

        /// <summary>
        /// Anahtarı tarih olarak okur. "yyyy-MM-dd HH:mm:ss" ve "yyyy-MM-dd" formatları denenir.
        /// Çözülemezse null döner.
        /// </summary>
        public static DateTime? Tarih(string anahtar)
        {
            var ham = Ham(anahtar);
            if (string.IsNullOrWhiteSpace(ham))
            {
                return null;
            }

            string[] formatlar = { "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd" };
            if (DateTime.TryParseExact(ham.Trim(), formatlar, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime sonuc))
            {
                return sonuc;
            }
            return null;
        }

        /// <summary>
        /// Anahtarı metin olarak okur; çözülemezse <paramref name="varsayilan"/> döner.
        /// </summary>
        public static string Metin(string anahtar, string varsayilan)
        {
            var ham = Ham(anahtar);
            return ham ?? varsayilan;
        }

        #endregion

        #region Yardımcı Metotlar

        /// <summary>
        /// Cache'i anında geçersiz kılar. YAZA bir değişikliği canlıya aldıktan sonra çağırır,
        /// böylece yeni değer bir sonraki okumada görünür.
        /// </summary>
        public static void CacheTemizle()
        {
            lock (_kilit)
            {
                _sonYukleme = DateTime.MinValue;
            }
        }

        /// <summary>
        /// Cache'teki tüm anahtar/değer çiftlerinin bir kopyasını döndürür (teşhis / diff ekranı için).
        /// </summary>
        public static Dictionary<string, string> TumunuGetir()
        {
            try
            {
                CacheTazele();
            }
            catch
            {
                // yutulur — bu sınıf exception fırlatmaz
            }

            return _cache.ToArray()
                .ToDictionary(p => p.Key, p => p.Value, StringComparer.OrdinalIgnoreCase);
        }

        #endregion

        #region İç Yükleme

        /// <summary>
        /// Cache ömrü dolduysa katalogu tek sorguda yeniden yükler.
        /// Hata olursa mevcut cache korunur ve exception yutulur.
        /// </summary>
        private static void CacheTazele()
        {
            if ((DateTime.UtcNow - _sonYukleme).TotalSeconds < CacheOmruSaniye)
            {
                return;
            }

            lock (_kilit)
            {
                if ((DateTime.UtcNow - _sonYukleme).TotalSeconds < CacheOmruSaniye)
                {
                    return;
                }

                try
                {
                    List<AyarSatiri> satirlar;
                    using (var db = new DersSecimDBEntities())
                    {
                        satirlar = db.Database
                            .SqlQuery<AyarSatiri>("SELECT Anahtar, Deger FROM YazaAyar WHERE Aktif = 1")
                            .ToList();
                    }

                    var yeniAnahtarlar = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var satir in satirlar)
                    {
                        if (string.IsNullOrWhiteSpace(satir.Anahtar))
                        {
                            continue;
                        }

                        var anahtar = satir.Anahtar.Trim();
                        yeniAnahtarlar.Add(anahtar);
                        _cache[anahtar] = satir.Deger;
                    }

                    // Katalogdan kalkan anahtarları cache'ten düş
                    foreach (var eski in _cache.Keys.ToArray())
                    {
                        if (!yeniAnahtarlar.Contains(eski))
                        {
                            string atilan;
                            _cache.TryRemove(eski, out atilan);
                        }
                    }

                    _sonYukleme = DateTime.UtcNow;
                }
                catch (Exception ex)
                {
                    LogHelper.Uyari("[Ayarlar] Katalog yüklenemedi, mevcut cache korunuyor: " + ex.Message);
                    // exception yutulur; _sonYukleme güncellenmez ki bir sonraki okumada tekrar denensin
                }
            }
        }

        /// <summary>
        /// SqlQuery&lt;T&gt; hedefi. YazaAyar'ın Anahtar/Deger kolonları.
        /// </summary>
        private class AyarSatiri
        {
            public string Anahtar { get; set; }
            public string Deger { get; set; }
        }

        #endregion
    }
}
