using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Yaza.Models;

namespace OBSbbs.Yaza.Core
{
    /// <summary>
    /// YAZA'nin doğrulama kapısı: bir değişiklik isteğinin katalog (whitelist),
    /// tip ve sınır kurallarına uyup uymadığına KARAR VEREN tek merkez.
    /// <para>
    /// LLM'e hiçbir doğrulama bırakılmaz. Her değer buradan geçer; canlıya
    /// yazmadan hemen önce ikinci kez bu sınıftan geçirilmelidir.
    /// </para>
    /// <para>
    /// Katalog <c>dbo.YazaAyar</c> tablosundan okunur ve 60 saniye RAM'de
    /// cache'lenir. EDMX'e dokunulmaz; okuma parametresiz ham SELECT ile
    /// <c>Database.SqlQuery&lt;YazaAyarTanim&gt;</c> üzerinden yapılır.
    /// </para>
    /// <para>
    /// Hiçbir public metot exception sızdırmaz: tablo erişilemezse boş katalogla
    /// (ya da son bilinen cache ile) çalışılır, hata <c>[YAZA]</c> önekiyle loglanır.
    /// </para>
    /// </summary>
    public static class YazaKatalog
    {
        /// <summary>Cache ve yükleme işlemlerini koruyan kilit.</summary>
        private static readonly object _kilit = new object();

        /// <summary>Son yüklenen katalog; henüz yüklenmediyse null.</summary>
        private static List<YazaAyarTanim> _katalog;

        /// <summary>Son başarılı yükleme zamanı (UTC).</summary>
        private static DateTime _sonYukleme = DateTime.MinValue;

        /// <summary>Cache ömrü.</summary>
        private static readonly TimeSpan _cacheSuresi = TimeSpan.FromSeconds(60);

        // -----------------------------------------------------------------
        // (b) Tüm katalog
        // -----------------------------------------------------------------

        /// <summary>
        /// Aktif katalog satırlarının tamamını döndürür. Cache tazeyse RAM'den,
        /// değilse veritabanından okur. Hata halinde son bilinen cache veya boş
        /// liste döner; asla exception fırlatmaz.
        /// </summary>
        public static List<YazaAyarTanim> Tumu()
        {
            lock (_kilit)
            {
                bool tazeMi = _katalog != null &&
                              (DateTime.UtcNow - _sonYukleme) < _cacheSuresi;

                if (tazeMi)
                {
                    return _katalog;
                }

                try
                {
                    _katalog = Yukle();
                    _sonYukleme = DateTime.UtcNow;
                }
                catch (Exception ex)
                {
                    LogHelper.Hata("[YAZA] Katalog veritabanından okunamadı; " +
                                   "mevcut cache/boş liste ile devam ediliyor.", ex);

                    if (_katalog == null)
                    {
                        _katalog = new List<YazaAyarTanim>();
                    }
                }

                return _katalog;
            }
        }

        // -----------------------------------------------------------------
        // (c) Tekil arama
        // -----------------------------------------------------------------

        /// <summary>
        /// Verilen anahtara sahip katalog satırını döndürür (büyük/küçük harf
        /// duyarsız). Bulunamazsa null.
        /// </summary>
        public static YazaAyarTanim Bul(string anahtar)
        {
            if (string.IsNullOrWhiteSpace(anahtar))
            {
                return null;
            }

            string temiz = anahtar.Trim();

            foreach (YazaAyarTanim tanim in Tumu())
            {
                if (tanim != null &&
                    string.Equals(tanim.Anahtar, temiz, StringComparison.OrdinalIgnoreCase))
                {
                    return tanim;
                }
            }

            return null;
        }

        // -----------------------------------------------------------------
        // (d) Cache temizleme
        // -----------------------------------------------------------------

        /// <summary>
        /// Cache'i geçersiz kılar; bir sonraki <see cref="Tumu"/> çağrısı katalogu
        /// yeniden veritabanından okur. Canlı bir değişiklik yazıldıktan sonra
        /// çağrılmalıdır.
        /// </summary>
        public static void CacheTemizle()
        {
            lock (_kilit)
            {
                _katalog = null;
                _sonYukleme = DateTime.MinValue;
            }
        }

        // -----------------------------------------------------------------
        // (e) Doğrulama
        // -----------------------------------------------------------------

        /// <summary>
        /// Bir değişiklik isteğini sırasıyla katalog, tip, sınır ve "aynı değer"
        /// kontrollerinden geçirir.
        /// <list type="number">
        /// <item>anahtar boş -&gt; KATALOG_DISI</item>
        /// <item>katalogda yok -&gt; KATALOG_DISI (yetki dışı yanıtı)</item>
        /// <item>tipe göre parse başarısız -&gt; TIP_HATASI</item>
        /// <item>Min/Max sınırı aşıldı -&gt; SINIR_ASIMI</item>
        /// <item>yeni değer mevcut değere eşit -&gt; AYNI_DEGER</item>
        /// <item>hepsi geçerse -&gt; Basarili(tanım, normalizeDeğer)</item>
        /// </list>
        /// Hiçbir durumda exception fırlatmaz.
        /// </summary>
        /// <param name="anahtar">Değiştirilmek istenen ayarın anahtarı.</param>
        /// <param name="yeniDeger">İstenen yeni değer (ham metin).</param>
        public static YazaDogrulamaSonucu Dogrula(string anahtar, string yeniDeger)
        {
            try
            {
                // 1) Anahtar boş mu?
                if (string.IsNullOrWhiteSpace(anahtar))
                {
                    return YazaDogrulamaSonucu.Hata("KATALOG_DISI",
                        "Hangi iş kuralını değiştirmek istediğinizi anlayamadım. " +
                        "Lütfen biraz daha açık belirtir misiniz?");
                }

                // 2) Katalogda var mı?
                YazaAyarTanim tanim = Bul(anahtar);
                if (tanim == null)
                {
                    return YazaDogrulamaSonucu.Hata("KATALOG_DISI",
                        "Bu işlem yetki sınırlarımın dışında. Yalnızca sistem yöneticisi " +
                        "tarafından bana açıkça izin verilen iş kurallarını değiştirebilirim.");
                }

                string ham = (yeniDeger ?? string.Empty).Trim();
                string tip = (tanim.VeriTipi ?? "string").Trim().ToLowerInvariant();
                string normalize = ham;

                // 3 + 4) Tipe göre parse ve sınır kontrolü
                if (tip == "int")
                {
                    int sayi;
                    if (!int.TryParse(ham, NumberStyles.Integer, CultureInfo.InvariantCulture, out sayi))
                    {
                        return YazaDogrulamaSonucu.Hata("TIP_HATASI",
                            tanim.Baslik + " için sayı biçiminde bir değer gerekiyor. " +
                            "\"" + ham + "\" bir sayıya benzemiyor.");
                    }

                    int alt;
                    if (IntCoz(tanim.MinDeger, out alt) && sayi < alt)
                    {
                        return SinirHatasi(tanim, ham);
                    }

                    int ust;
                    if (IntCoz(tanim.MaxDeger, out ust) && sayi > ust)
                    {
                        return SinirHatasi(tanim, ham);
                    }

                    normalize = sayi.ToString(CultureInfo.InvariantCulture);
                }
                else if (tip == "bool")
                {
                    bool? mantik = BoolCoz(ham);
                    if (mantik == null)
                    {
                        return YazaDogrulamaSonucu.Hata("TIP_HATASI",
                            tanim.Baslik + " yalnızca açık ya da kapalı olabilir. " +
                            "\"" + ham + "\" değerini anlayamadım.");
                    }

                    normalize = mantik.Value ? "true" : "false";
                }
                else if (tip == "date")
                {
                    DateTime tarih;
                    if (!TarihCoz(ham, out tarih))
                    {
                        return YazaDogrulamaSonucu.Hata("TIP_HATASI",
                            tanim.Baslik + " için geçerli bir tarih gerekiyor. " +
                            "\"" + ham + "\" bir tarihe benzemiyor.");
                    }

                    DateTime altTarih;
                    if (TarihCoz(tanim.MinDeger, out altTarih) && tarih < altTarih)
                    {
                        return SinirHatasi(tanim, ham);
                    }

                    DateTime ustTarih;
                    if (TarihCoz(tanim.MaxDeger, out ustTarih) && tarih > ustTarih)
                    {
                        return SinirHatasi(tanim, ham);
                    }

                    normalize = tarih.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                }
                else
                {
                    // string: olduğu gibi
                    normalize = ham;
                }

                // 5) Yeni değer mevcut değere eşit mi?
                if (AyniDegerMi(tip, tanim.Deger, normalize))
                {
                    return YazaDogrulamaSonucu.Hata("AYNI_DEGER",
                        tanim.Baslik + " zaten \"" + (tanim.Deger ?? string.Empty) + "\" " +
                        "durumunda. Değiştirilecek bir şey yok.");
                }

                // 6) Her şey geçti
                return YazaDogrulamaSonucu.Basarili(tanim, normalize);
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Doğrulama sırasında beklenmeyen hata " +
                               "(anahtar=" + anahtar + ").", ex);

                return YazaDogrulamaSonucu.Hata("TIP_HATASI",
                    "İsteğinizi işlerken beklenmedik bir sorun oluştu. " +
                    "Lütfen değeri kontrol edip yeniden deneyin.");
            }
        }

        // -----------------------------------------------------------------
        // (f) LLM için katalog özeti
        // -----------------------------------------------------------------

        /// <summary>
        /// Katalogun LLM system prompt'una gömülecek metin özetini üretir.
        /// Her satır: "- ANAHTAR (tip, aralık min-max): Başlık. Şu an: Deger. Açıklama."
        /// <para>Faz 2'de kullanılacaktır. Hata halinde boş metin döner.</para>
        /// </summary>
        public static string OzetMetni()
        {
            try
            {
                StringBuilder sb = new StringBuilder();

                foreach (YazaAyarTanim tanim in Tumu())
                {
                    if (tanim == null)
                    {
                        continue;
                    }

                    string aralik = string.Empty;
                    bool minVar = !string.IsNullOrWhiteSpace(tanim.MinDeger);
                    bool maxVar = !string.IsNullOrWhiteSpace(tanim.MaxDeger);
                    if (minVar || maxVar)
                    {
                        string min = minVar ? tanim.MinDeger.Trim() : "?";
                        string max = maxVar ? tanim.MaxDeger.Trim() : "?";
                        aralik = ", aralık " + min + "-" + max;
                    }

                    sb.Append("- ")
                      .Append(tanim.Anahtar)
                      .Append(" (")
                      .Append(tanim.VeriTipi)
                      .Append(aralik)
                      .Append("): ")
                      .Append(tanim.Baslik)
                      .Append(". Şu an: ")
                      .Append(tanim.Deger)
                      .Append(".");

                    if (!string.IsNullOrWhiteSpace(tanim.Aciklama))
                    {
                        sb.Append(" ").Append(tanim.Aciklama.Trim());
                    }

                    sb.AppendLine();
                }

                return sb.ToString().TrimEnd();
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Katalog özeti üretilemedi.", ex);
                return string.Empty;
            }
        }

        // -----------------------------------------------------------------
        // Özel yardımcılar
        // -----------------------------------------------------------------

        /// <summary>
        /// Katalogu ham SELECT ile veritabanından okur. Kolon adları
        /// <see cref="YazaAyarTanim"/> alan adlarıyla birebir eşleşir.
        /// EDMX'e dokunulmaz; yalnızca mevcut <see cref="DersSecimDBEntities"/>
        /// bağlantısı köprü olarak kullanılır.
        /// </summary>
        private static List<YazaAyarTanim> Yukle()
        {
            const string sql =
                "SELECT AyarID, Anahtar, Deger, VarsayilanDeger, VeriTipi, " +
                "MinDeger, MaxDeger, Baslik, Aciklama, EtkiAlaniJson, RiskSeviyesi, " +
                "HedefTablo, HedefKolon, Aktif, SandboxDestekli, GuncellemeTarihi " +
                "FROM dbo.YazaAyar WHERE Aktif = 1 " +
                "ORDER BY RiskSeviyesi DESC, Anahtar";

            using (DersSecimDBEntities db = new DersSecimDBEntities())
            {
                return db.Database.SqlQuery<YazaAyarTanim>(sql).ToList();
            }
        }

        /// <summary>
        /// SINIR_ASIMI hatası üretir (spesifikasyonda tanımlı mesaj biçimiyle).
        /// </summary>
        private static YazaDogrulamaSonucu SinirHatasi(YazaAyarTanim tanim, string istenenDeger)
        {
            string min = string.IsNullOrWhiteSpace(tanim.MinDeger) ? "?" : tanim.MinDeger.Trim();
            string max = string.IsNullOrWhiteSpace(tanim.MaxDeger) ? "?" : tanim.MaxDeger.Trim();

            return YazaDogrulamaSonucu.Hata("SINIR_ASIMI",
                tanim.Baslik + " için izin verilen aralık " + min + " - " + max +
                ". İstenen değer " + istenenDeger + " bu aralığın dışında olduğu için " +
                "uygulayamıyorum.");
        }

        /// <summary>Metni int'e çözer; boş/geçersizse false döner.</summary>
        private static bool IntCoz(string ham, out int deger)
        {
            deger = 0;
            if (string.IsNullOrWhiteSpace(ham))
            {
                return false;
            }

            return int.TryParse(ham.Trim(), NumberStyles.Integer,
                                CultureInfo.InvariantCulture, out deger);
        }

        /// <summary>
        /// "true/false/1/0/evet/hayır" ve birkaç nazik eşdeğerini bool'a çözer.
        /// Tanınmayan değer için null döner.
        /// </summary>
        private static bool? BoolCoz(string ham)
        {
            if (string.IsNullOrWhiteSpace(ham))
            {
                return null;
            }

            switch (ham.Trim().ToLowerInvariant())
            {
                case "true":
                case "1":
                case "evet":
                case "acik":
                case "açık":
                case "aktif":
                    return true;

                case "false":
                case "0":
                case "hayir":
                case "hayır":
                case "kapali":
                case "kapalı":
                case "pasif":
                    return false;

                default:
                    return null;
            }
        }

        /// <summary>
        /// Tarihi çözer: önce InvariantCulture, sonra tr-TR denenir.
        /// Boş/geçersizse false döner.
        /// </summary>
        private static bool TarihCoz(string ham, out DateTime sonuc)
        {
            sonuc = DateTime.MinValue;

            if (string.IsNullOrWhiteSpace(ham))
            {
                return false;
            }

            string metin = ham.Trim();

            if (DateTime.TryParse(metin, CultureInfo.InvariantCulture,
                                  DateTimeStyles.None, out sonuc))
            {
                return true;
            }

            try
            {
                CultureInfo tr = CultureInfo.GetCultureInfo("tr-TR");
                if (DateTime.TryParse(metin, tr, DateTimeStyles.None, out sonuc))
                {
                    return true;
                }
            }
            catch (CultureNotFoundException)
            {
                // tr-TR kültürü yoksa Invariant sonucuyla yetinilir.
            }

            sonuc = DateTime.MinValue;
            return false;
        }

        /// <summary>
        /// Mevcut değerle yeni (normalize) değerin anlamca aynı olup olmadığını
        /// tipe duyarlı biçimde karşılaştırır (ör. "2026-01-15T00:00:00" ile
        /// "2026-01-15 00:00:00" aynı sayılır).
        /// </summary>
        private static bool AyniDegerMi(string tip, string mevcut, string yeni)
        {
            string a = (mevcut ?? string.Empty).Trim();
            string b = (yeni ?? string.Empty).Trim();

            if (tip == "int")
            {
                int ia, ib;
                if (IntCoz(a, out ia) && IntCoz(b, out ib))
                {
                    return ia == ib;
                }
            }
            else if (tip == "bool")
            {
                bool? ba = BoolCoz(a);
                bool? bb = BoolCoz(b);
                if (ba != null && bb != null)
                {
                    return ba.Value == bb.Value;
                }
            }
            else if (tip == "date")
            {
                DateTime da, dbb;
                if (TarihCoz(a, out da) && TarihCoz(b, out dbb))
                {
                    return da == dbb;
                }
            }

            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }
    }
}
