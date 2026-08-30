/*
 * ═══════════════════════════════════════════════════════════════
 *  YAZA PORTING BRIDGE
 *  Bu modül farklı bir OBS'ye taşındığında GÜNCELLENMESİ GEREKEN
 *  TEK DOSYA BUDUR. Diğer tüm YAZA dosyaları olduğu gibi kopyalanır.
 *
 *  Güncellenecek noktalar:
 *   1) Context sınıf adı (şu an: DersSecimDBEntities)
 *   2) YazaAyar tablo/kolon adları
 *   3) HedefTablo='Donemler' dalındaki tablo/kolon/filtre mantığı
 *   4) Ayarlar.CacheTemizle() çağrısı
 * ═══════════════════════════════════════════════════════════════
 */

using System;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Yaza.Models;

namespace OBSbbs.Yaza.Core
{
    /// <summary>
    /// YAZA'nın Kapı 3 (Canlı) yazma köprüsü: gerçek veritabanına UPDATE atan
    /// <b>tek</b> yerdir. Kapı 1 ve Kapı 2 hiçbir koşulda buraya uğramaz.
    /// <para>
    /// <b>Savunmada derinlik:</b> Değer Kapı 1'de doğrulanmış olsa bile burada
    /// <see cref="YazaKatalog.Dogrula"/>'dan İKİNCİ KEZ geçirilir. Araya zaman
    /// (öneri → sandbox → canlı) girdiği için katalog sınırları değişmiş olabilir.
    /// </para>
    /// <para>
    /// <b>SQL enjeksiyonu:</b> Tüm değerler parametrelidir. Dinamik olan tek şey
    /// <c>Donemler</c> dalındaki kolon adıdır; o da string birleştirmeyle DEĞİL,
    /// <see cref="IZINLI_DONEM_KOLONLARI"/> beyaz listesinden geçirilerek
    /// yerleştirilir. Katalog tablosu ele geçirilse bile listede olmayan bir kolon
    /// adı SQL'e ulaşamaz.
    /// </para>
    /// <para>
    /// <b>Sözleşme:</b> Hiçbir public metot exception sızdırmaz.
    /// <see cref="Oku"/> hata halinde null, <see cref="Yaz"/> ise
    /// <c>Basarili=false</c> olan bir <see cref="YazaYazmaSonucu"/> döndürür.
    /// </para>
    /// </summary>
    public static class YazaBridge
    {
        // -----------------------------------------------------------------
        // (2) Taşınabilirlik noktası: tablo adları
        // -----------------------------------------------------------------

        /// <summary>Değerin katalog tablosunun kendisinde tutulduğunu belirten hedef.</summary>
        private const string HEDEF_KATALOG = "YazaAyar";

        /// <summary>Değerin gerçek iş tablosunda tutulduğunu belirten hedef.</summary>
        private const string HEDEF_DONEMLER = "Donemler";

        // -----------------------------------------------------------------
        // (3) Taşınabilirlik noktası: Donemler dalı
        // -----------------------------------------------------------------

        /// <summary>
        /// <c>dbo.Donemler</c> üzerinde YAZA'nın dokunmasına izin verilen kolonlar.
        /// <para>
        /// Kolon adı katalogdan (veritabanından) geldiği için dinamik SQL
        /// gerekiyor; ancak katalogun KENDİSİ bile SQL enjeksiyonuna kapı
        /// açamamalı. Bu yüzden kolon adı doğrudan kullanılmaz: bu listeyle
        /// eşleştirilir ve SQL'e <b>buradaki sabit metin</b> yazılır.
        /// </para>
        /// </summary>
        private static readonly string[] IZINLI_DONEM_KOLONLARI =
        {
            "SecimManuelKapali",
            "SecimBitisTarihi"
        };

        // =================================================================
        // OKUMA
        // =================================================================

        /// <summary>
        /// Bir katalog anahtarının gerçek (canlı) değerini kaynağından okur ve
        /// metne normalize eder: <c>bool -&gt; "true"/"false"</c>,
        /// <c>date -&gt; "yyyy-MM-dd HH:mm:ss"</c>.
        /// </summary>
        /// <param name="anahtar">Katalogdaki ayar anahtarı.</param>
        /// <returns>Normalize edilmiş değer; okunamazsa null (hata loglanır).</returns>
        public static string Oku(string anahtar)
        {
            try
            {
                YazaAyarTanim tanim = YazaKatalog.Bul(anahtar);
                if (tanim == null)
                {
                    LogHelper.Uyari("[YAZA] Okuma isteği katalog dışı bir anahtara yapıldı: " +
                                    (anahtar ?? "(null)") + ".");
                    return null;
                }

                // (1) Taşınabilirlik noktası: context sınıf adı
                using (DersSecimDBEntities db = new DersSecimDBEntities())
                {
                    return OkuIc(db, tanim);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Değer okunamadı (anahtar=" +
                               (anahtar ?? "(null)") + ").", ex);
                return null;
            }
        }

        /// <summary>
        /// <see cref="Oku"/>'nun asıl gövdesi; VERİLEN context üzerinden çalışır.
        /// <para>
        /// Ayrı bir metot olmasının sebebi <see cref="Yaz"/>'dır: "eski değer",
        /// UPDATE ile aynı transaction ve aynı bağlantı üzerinden okunmalıdır.
        /// Yeni bir context açılsaydı okuma transaction'ın DIŞINDA kalır, kilitlere
        /// takılır ya da eskimiş değer dönerdi.
        /// </para>
        /// </summary>
        private static string OkuIc(DersSecimDBEntities db, YazaAyarTanim tanim)
        {
            string hedef = (tanim.HedefTablo ?? HEDEF_KATALOG).Trim();
            string tip = (tanim.VeriTipi ?? "string").Trim().ToLowerInvariant();

            // --- Gerçek iş tablosu dalı -----------------------------------
            if (string.Equals(hedef, HEDEF_DONEMLER, StringComparison.OrdinalIgnoreCase))
            {
                // Kolon adı beyaz listeden geçer; SQL'e sabit metin yazılır.
                string kolon = KolonDogrula(tanim.HedefKolon);

                string sql = "SELECT TOP (1) [" + kolon + "] " +
                             "FROM dbo.Donemler WHERE AktifMi = 1 ORDER BY DonemID DESC";

                if (tip == "bool")
                {
                    bool? mantik = db.Database.SqlQuery<bool?>(sql).FirstOrDefault();
                    return mantik == null ? null : (mantik.Value ? "true" : "false");
                }

                if (tip == "date")
                {
                    DateTime? tarih = db.Database.SqlQuery<DateTime?>(sql).FirstOrDefault();
                    return tarih == null
                        ? null
                        : tarih.Value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                }

                return db.Database.SqlQuery<string>(sql).FirstOrDefault();
            }

            // --- Katalog dalı ---------------------------------------------
            const string katalogSql =
                "SELECT TOP (1) Deger FROM dbo.YazaAyar WHERE Anahtar = @p0";

            return db.Database.SqlQuery<string>(katalogSql, tanim.Anahtar).FirstOrDefault();
        }

        // =================================================================
        // YAZMA
        // =================================================================

        /// <summary>
        /// Bir katalog ayarını GERÇEKTEN veritabanına yazar (Kapı 3).
        /// <list type="number">
        /// <item>Anahtar katalogda yoksa reddedilir (whitelist).</item>
        /// <item>Değer <see cref="YazaKatalog.Dogrula"/>'dan ikinci kez geçirilir.</item>
        /// <item>Transaction açılır; eski değer transaction İÇİNDE okunur, UPDATE
        /// atılır, etkilenen satır 0 ise ROLLBACK edilir.</item>
        /// <item>Commit sonrası ayar ve katalog cache'leri düşürülür.</item>
        /// </list>
        /// </summary>
        /// <param name="anahtar">Katalogdaki ayar anahtarı.</param>
        /// <param name="yeniDeger">Yazılmak istenen ham değer.</param>
        /// <returns>
        /// Başarılıysa <c>EskiDeger</c> dolu bir sonuç; aksi halde
        /// <c>Basarili=false</c> ve nazik bir <c>HataMesaji</c>. Asla null dönmez,
        /// asla exception sızdırmaz.
        /// </returns>
        public static YazaYazmaSonucu Yaz(string anahtar, string yeniDeger)
        {
            try
            {
                // 1) Whitelist: katalogda tanımlı mı?
                YazaAyarTanim tanim = YazaKatalog.Bul(anahtar);
                if (tanim == null)
                {
                    LogHelper.Uyari("[YAZA] Yazma isteği katalog dışı bir anahtara yapıldı: " +
                                    (anahtar ?? "(null)") + ". Reddedildi.");

                    return YazaYazmaSonucu.Hata(
                        "Bu işlem yetki sınırlarımın dışında. Yalnızca bana açıkça izin " +
                        "verilen iş kurallarını değiştirebilirim.");
                }

                // 2) İKİNCİ DOĞRULAMA. Kapı 1'de doğrulanmıştı ama araya zaman
                //    girdi; katalog sınırları bu arada değişmiş olabilir.
                YazaDogrulamaSonucu dogrulama = YazaKatalog.Dogrula(anahtar, yeniDeger);
                if (!dogrulama.Gecerli)
                {
                    LogHelper.Uyari("[YAZA] Yazma öncesi ikinci doğrulama başarısız (" +
                                    dogrulama.HataKodu + ") anahtar=" + tanim.Anahtar + ".");

                    return YazaYazmaSonucu.Hata(dogrulama.HataMesaji);
                }

                string yazilacak = dogrulama.NormalizeDeger;

                string eskiDeger;
                int etkilenen;

                // 3) Transaction
                // (1) Taşınabilirlik noktası: context sınıf adı
                using (DersSecimDBEntities db = new DersSecimDBEntities())
                using (DbContextTransaction islem = db.Database.BeginTransaction())
                {
                    try
                    {
                        // a) Eski değer TRANSACTION İÇİNDE okunur: geri alma
                        //    yığınının kaynağı budur, yarış koşulu olmamalı.
                        eskiDeger = OkuIc(db, tanim);

                        // b) UPDATE
                        etkilenen = YazIc(db, tanim, yazilacak);

                        // c) Hiçbir satır etkilenmediyse yazacak bir şey yoktu.
                        if (etkilenen <= 0)
                        {
                            islem.Rollback();

                            LogHelper.Uyari("[YAZA] Yazma hiçbir satırı etkilemedi; geri alındı. " +
                                            "anahtar=" + tanim.Anahtar + ", hedef=" +
                                            (tanim.HedefTablo ?? HEDEF_KATALOG) + ".");

                            return YazaYazmaSonucu.Hata(
                                "Değişikliğin uygulanacağı kayıt bulunamadı. " +
                                "Hiçbir şey değiştirilmedi.");
                        }

                        // d) Onayla
                        islem.Commit();
                    }
                    catch
                    {
                        try
                        {
                            islem.Rollback();
                        }
                        catch
                        {
                            // Rollback de patlarsa yutulur: asıl hata dışarı taşınır.
                        }

                        throw;
                    }
                }

                // 4) Değişiklik ANINDA görünsün: her iki cache de düşürülür.
                //    (4) Taşınabilirlik noktası: çekirdeğin ayar cache'i
                OBSbbs.Ortak.Ayarlar.CacheTemizle();
                YazaKatalog.CacheTemizle();

                LogHelper.Bilgi("[YAZA] CANLI yazma tamamlandı. anahtar=" + tanim.Anahtar +
                                ", hedef=" + (tanim.HedefTablo ?? HEDEF_KATALOG) +
                                ", '" + (eskiDeger ?? string.Empty) + "' -> '" +
                                (yazilacak ?? string.Empty) + "', etkilenen satır=" +
                                etkilenen + ".");

                // 5) EskiDeger dolu halde döndür.
                return YazaYazmaSonucu.Tamam(eskiDeger, yazilacak, etkilenen);
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Canlı yazma sırasında beklenmeyen hata (anahtar=" +
                               (anahtar ?? "(null)") + "); işlem geri alındı.", ex);

                return YazaYazmaSonucu.Hata("İşlem uygulanamadı: " + ex.Message);
            }
        }

        /// <summary>
        /// Asıl UPDATE. Çağıran bir transaction açmış olmalıdır.
        /// </summary>
        /// <returns>Etkilenen satır sayısı.</returns>
        private static int YazIc(DersSecimDBEntities db, YazaAyarTanim tanim, string yeniDeger)
        {
            string hedef = (tanim.HedefTablo ?? HEDEF_KATALOG).Trim();

            // --- Gerçek iş tablosu dalı -----------------------------------
            if (string.Equals(hedef, HEDEF_DONEMLER, StringComparison.OrdinalIgnoreCase))
            {
                // Kolon adı beyaz listeden geçer; SQL'e sabit metin yazılır.
                string kolon = KolonDogrula(tanim.HedefKolon);

                // Tip dönüşümü VeriTipi'ne göre: bool -> BIT, date -> DATETIME.
                // CAST/CONVERT yerine parametrenin CLR tipi kullanılır; sürücü
                // doğru SQL tipini kendisi seçer.
                object parametre = DonemParametresi(tanim.VeriTipi, yeniDeger);

                string sql = "UPDATE dbo.Donemler SET [" + kolon + "] = @p0 WHERE AktifMi = 1";
                int etkilenen = db.Database.ExecuteSqlCommand(sql, parametre);

                // KATALOG AYNASI (bilinçli ek adım):
                // Çekirdek, değeri Ortak.Ayarlar üzerinden okur ve Ortak.Ayarlar
                // YALNIZCA dbo.YazaAyar'ı tarar. Konsolun sağ paneli ve
                // YazaKatalog.Dogrula'nın "AYNI_DEGER" karşılaştırması da aynı
                // satırı okur. Aynayı güncellemezsek katalog, gerçek değerden
                // sessizce sapar. Aynı transaction içinde olduğu için ya ikisi
                // birden yazılır ya hiçbiri.
                if (etkilenen > 0)
                {
                    KatalogaYaz(db, tanim.Anahtar, yeniDeger);
                }

                return etkilenen;
            }

            // --- Katalog dalı ---------------------------------------------
            return KatalogaYaz(db, tanim.Anahtar, yeniDeger);
        }

        /// <summary>
        /// (2) Taşınabilirlik noktası: katalog tablosuna yazma.
        /// </summary>
        private static int KatalogaYaz(DersSecimDBEntities db, string anahtar, string deger)
        {
            const string sql =
                "UPDATE dbo.YazaAyar SET Deger = @p0, GuncellemeTarihi = GETDATE() " +
                "WHERE Anahtar = @p1";

            return db.Database.ExecuteSqlCommand(sql,
                (object)deger ?? DBNull.Value,
                anahtar);
        }

        // =================================================================
        // Güvenlik yardımcıları
        // =================================================================

        /// <summary>
        /// Katalogdan gelen kolon adını beyaz listeyle eşleştirir ve
        /// <b>listedeki sabit metni</b> döndürür (gelen metni değil).
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Kolon adı beyaz listede yoksa fırlatılır. Çağıran zincirin en üstündeki
        /// try/catch bunu nazik bir hata mesajına çevirir; SQL'e asla ulaşmaz.
        /// </exception>
        private static string KolonDogrula(string hedefKolon)
        {
            string aday = (hedefKolon ?? string.Empty).Trim();

            foreach (string izinli in IZINLI_DONEM_KOLONLARI)
            {
                if (string.Equals(izinli, aday, StringComparison.OrdinalIgnoreCase))
                {
                    // Gelen metin değil, beyaz listedeki sabit döndürülür.
                    return izinli;
                }
            }

            LogHelper.Hata("[YAZA] GÜVENLİK: katalogda izin verilmeyen bir hedef kolon " +
                           "adı bulundu ve reddedildi: '" + aday + "'. " +
                           "İzin verilenler: " + string.Join(", ", IZINLI_DONEM_KOLONLARI) + ".");

            throw new InvalidOperationException(
                "İzin verilmeyen hedef kolon adı: '" + aday + "'.");
        }

        /// <summary>
        /// <c>Donemler</c> UPDATE'ine gidecek parametreyi <see cref="YazaAyarTanim.VeriTipi"/>'ne
        /// göre doğru CLR tipine çevirir: bool -&gt; BIT, date -&gt; DATETIME.
        /// <para>
        /// Değer buraya gelmeden önce <see cref="YazaKatalog.Dogrula"/>'dan geçmiş
        /// ve normalize edilmiştir; yine de dönüşüm savunmacı yazılmıştır.
        /// </para>
        /// </summary>
        private static object DonemParametresi(string veriTipi, string deger)
        {
            string tip = (veriTipi ?? "string").Trim().ToLowerInvariant();
            string ham = (deger ?? string.Empty).Trim();

            if (tip == "bool")
            {
                string kucuk = ham.ToLowerInvariant();
                if (kucuk == "true" || kucuk == "1")
                {
                    return true;
                }
                if (kucuk == "false" || kucuk == "0")
                {
                    return false;
                }

                throw new InvalidOperationException(
                    "Mantıksal değere çevrilemedi: '" + ham + "'.");
            }

            if (tip == "date")
            {
                DateTime tarih;
                if (DateTime.TryParse(ham, CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out tarih))
                {
                    return tarih;
                }

                throw new InvalidOperationException(
                    "Tarihe çevrilemedi: '" + ham + "'.");
            }

            return string.IsNullOrEmpty(ham) ? (object)DBNull.Value : ham;
        }
    }
}
