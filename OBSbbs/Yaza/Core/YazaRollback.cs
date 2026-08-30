using System;
using System.Collections.Generic;
using System.Linq;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Ortak;
using OBSbbs.Yaza.Models;

namespace OBSbbs.Yaza.Core
{
    /// <summary>
    /// YAZA'nın geri alma yığını: canlıya alınmış bir değişikliği, işlem
    /// geçmişinde saklanan <c>EskiDeger</c>'e döndürür.
    /// <para>
    /// <b>Geri almanın tek kaynağı</b> <c>YazaIslemGecmisi.EskiDeger</c>'dir; o da
    /// <see cref="YazaBridge.Yaz"/> tarafından, UPDATE ile aynı transaction içinde
    /// okunup doldurulmuştur. Bu alan boşsa geri alma yapılmaz — yanlış bir değere
    /// dönmektense hiçbir şey yapmamak doğrudur.
    /// </para>
    /// <para>
    /// Geri alma da bir yazma işlemidir ve <see cref="YazaBridge"/> üzerinden
    /// gider: yani katalog doğrulamasından yeniden geçer ve kendi transaction'ında
    /// çalışır. Kısayol yoktur.
    /// </para>
    /// <para>
    /// <b>Sözleşme:</b> Hiçbir public metot exception sızdırmaz.
    /// </para>
    /// </summary>
    public static class YazaRollback
    {
        /// <summary>Otomatik (süre aşımı) geri almayı belirten sebep etiketi.</summary>
        public const string SEBEP_OTOMATIK = "otomatik";

        /// <summary>Kullanıcının elle tetiklediği geri almayı belirten sebep etiketi.</summary>
        public const string SEBEP_KULLANICI = "kullanici";

        // =================================================================
        // Geri alma
        // =================================================================

        /// <summary>
        /// Canlıya alınmış bir değişikliği geri alır.
        /// <list type="number">
        /// <item>İşlem geçmişi satırı okunur; yoksa veya <c>Durum != 'Canli'</c> ise hata.</item>
        /// <item><c>EskiDeger</c> null ise hata (geri alınacak değer bilinmiyor).</item>
        /// <item><see cref="YazaBridge.Yaz"/> ile eski değer geri yazılır.</item>
        /// <item>Başarılıysa durum <c>GeriAlindi</c> / <c>OtomatikGeriAlindi</c> yapılır.</item>
        /// <item>Denetim kaydı yazılır (eski/yeni değerler yer değiştirmiş olarak).</item>
        /// </list>
        /// </summary>
        /// <param name="islemKodu">Geri alınacak <c>YazaIslemGecmisi.IslemKodu</c>.</param>
        /// <param name="sebep">
        /// <see cref="SEBEP_OTOMATIK"/> ise süre aşımından otomatik geri alma,
        /// aksi halde kullanıcı isteğiyle geri alma kabul edilir.
        /// </param>
        public static YazaYazmaSonucu GeriAl(Guid islemKodu, string sebep)
        {
            try
            {
                if (islemKodu == Guid.Empty)
                {
                    return YazaYazmaSonucu.Hata(
                        "Hangi işlemi geri alacağımı anlayamadım.");
                }

                bool otomatikMi = string.Equals(sebep, SEBEP_OTOMATIK,
                    StringComparison.OrdinalIgnoreCase);

                // 1) İşlem geçmişi satırını oku (ham SQL; EDMX'e dokunulmaz).
                GecmisSatir satir;
                using (DersSecimDBEntities db = new DersSecimDBEntities())
                {
                    const string sql =
                        "SELECT TOP (1) Anahtar, EskiDeger, YeniDeger, Durum " +
                        "FROM dbo.YazaIslemGecmisi WHERE IslemKodu = @p0 " +
                        "ORDER BY IslemID DESC";

                    satir = db.Database.SqlQuery<GecmisSatir>(sql, islemKodu).FirstOrDefault();
                }

                if (satir == null)
                {
                    return YazaYazmaSonucu.Hata(
                        "Bu işlem kayıtlarda bulunamadı. Sayfayı yenileyip tekrar deneyin.");
                }

                if (!string.Equals(satir.Durum, YazaSabitler.DURUM_CANLI,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return YazaYazmaSonucu.Hata(
                        "Bu işlem geri alınabilir durumda değil (" + satir.Durum + "). " +
                        "Yalnızca canlıya alınmış ve henüz kalıcı onaylanmamış " +
                        "değişiklikler geri alınabilir.");
                }

                // 2) Geri alınacak değer bilinmiyorsa DOKUNMA.
                if (satir.EskiDeger == null)
                {
                    LogHelper.Uyari("[YAZA] Geri alma yapılamadı: EskiDeger boş. IslemKodu=" +
                                    islemKodu + ", anahtar=" + satir.Anahtar + ".");

                    return YazaYazmaSonucu.Hata(
                        "Bu değişikliğin önceki değeri kayıtlarda bulunmadığı için geri " +
                        "alamıyorum. Değeri elle düzeltmeniz gerekiyor.");
                }

                string baslik = BaslikBul(satir.Anahtar);

                // 3) Asıl geri yazma: doğrulama ve transaction dahil köprüden geçer.
                YazaYazmaSonucu sonuc = YazaBridge.Yaz(satir.Anahtar, satir.EskiDeger);

                if (!sonuc.Basarili)
                {
                    YazaDenetim.Yaz(KullaniciId(),
                        "Geri alma BAŞARISIZ [" + islemKodu + "] " + satir.Anahtar +
                        " (" + sebep + "): " + (sonuc.HataMesaji ?? string.Empty));

                    return sonuc;
                }

                // 4) İşlem geçmişini kapat. Koşullu UPDATE aynı zamanda eş
                //    zamanlılık korumasıdır: satır bu arada değiştiyse yazmaz.
                string yeniDurum = otomatikMi
                    ? YazaSabitler.DURUM_OTO_GERI_ALINDI
                    : YazaSabitler.DURUM_GERI_ALINDI;

                using (DersSecimDBEntities db = new DersSecimDBEntities())
                {
                    const string updSql =
                        "UPDATE dbo.YazaIslemGecmisi " +
                        "SET Durum = @p1, SonlandirmaTarihi = GETDATE(), " +
                        "    OtomatikGeriAlmaSonu = NULL " +
                        "WHERE IslemKodu = @p0 AND Durum = @p2";

                    db.Database.ExecuteSqlCommand(updSql,
                        islemKodu, yeniDurum, YazaSabitler.DURUM_CANLI);
                }

                // 5) Denetim: ana sistemin log ekranında görünecek kayıt.
                //    Değerler bilerek TERSTİR: geri almada "eski" olan, canlıdaki
                //    yeni değer; "yeni" olan ise geri dönülen eski değerdir.
                YazaDenetim.YazDetayli(KullaniciId(), IslemTipi.Guncelle, "YazaAyar",
                    baslik + " değişikliği geri alındı (" + (sebep ?? string.Empty) + ").",
                    satir.YeniDeger,
                    satir.EskiDeger);

                LogHelper.Bilgi("[YAZA] Geri alma tamamlandı [" + islemKodu + "] " +
                                satir.Anahtar + ": '" + (satir.YeniDeger ?? string.Empty) +
                                "' -> '" + (satir.EskiDeger ?? string.Empty) +
                                "'. Sebep: " + sebep + ". Yeni durum: " + yeniDurum + ".");

                return sonuc;
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Geri alma sırasında beklenmeyen hata (islemKodu=" +
                               islemKodu + ").", ex);

                return YazaYazmaSonucu.Hata(
                    "İşlem geri alınamadı: " + ex.Message);
            }
        }

        // =================================================================
        // Geçmiş listesi
        // =================================================================

        /// <summary>
        /// Son <paramref name="adet"/> YAZA işlemini, işlem geçmişi ekranı için
        /// özetleyerek döndürür (en yeni önce).
        /// <para>
        /// <c>Baslik</c> geçmiş tablosunda tutulmadığı için katalogla LEFT JOIN
        /// yapılır; ayar katalogdan kalkmışsa anahtarın kendisi gösterilir.
        /// </para>
        /// </summary>
        /// <param name="adet">Getirilecek kayıt sayısı (1-200 arasına sıkıştırılır).</param>
        /// <returns>İşlem özetleri; hata halinde BOŞ liste (asla null).</returns>
        public static List<YazaIslemOzeti> Gecmis(int adet = 20)
        {
            try
            {
                if (adet <= 0)
                {
                    adet = 20;
                }

                if (adet > 200)
                {
                    adet = 200;
                }

                // TOP (@p0): parametreli; sayı SQL metnine gömülmez.
                const string sql =
                    "SELECT TOP (@p0) " +
                    "  g.IslemKodu, g.Anahtar, " +
                    "  ISNULL(a.Baslik, g.Anahtar) AS Baslik, " +
                    "  g.EskiDeger, g.YeniDeger, g.Durum, g.KullaniciAdi, " +
                    "  g.DogalDilIstek, g.OlusturmaTarihi, g.SonlandirmaTarihi " +
                    "FROM dbo.YazaIslemGecmisi AS g " +
                    "LEFT JOIN dbo.YazaAyar AS a ON a.Anahtar = g.Anahtar " +
                    "ORDER BY g.IslemID DESC";

                using (DersSecimDBEntities db = new DersSecimDBEntities())
                {
                    return db.Database.SqlQuery<YazaIslemOzeti>(sql, adet).ToList();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] İşlem geçmişi okunamadı (adet=" + adet + ").", ex);
                return new List<YazaIslemOzeti>();
            }
        }

        // =================================================================
        // Özel yardımcılar
        // =================================================================

        /// <summary><c>YazaIslemGecmisi</c> okuma satırı (ham SQL doldurur).</summary>
        private class GecmisSatir
        {
            public string Anahtar { get; set; }
            public string EskiDeger { get; set; }
            public string YeniDeger { get; set; }
            public string Durum { get; set; }
        }

        /// <summary>
        /// Anahtarın okunur başlığını katalogdan bulur; bulunamazsa anahtarın
        /// kendisini döndürür.
        /// </summary>
        private static string BaslikBul(string anahtar)
        {
            try
            {
                YazaAyarTanim tanim = YazaKatalog.Bul(anahtar);
                if (tanim != null && !string.IsNullOrWhiteSpace(tanim.Baslik))
                {
                    return tanim.Baslik.Trim();
                }
            }
            catch
            {
                // yutulur: başlık kozmetiktir, geri almayı engelleyemez
            }

            return anahtar ?? string.Empty;
        }

        /// <summary>
        /// Oturumdaki kullanıcı kimliği. Otomatik (arka plan) geri almada HTTP
        /// bağlamı olmayabilir; o durumda null döner.
        /// </summary>
        private static int? KullaniciId()
        {
            try
            {
                int id = SessionHelper.KullaniciID;
                return id > 0 ? (int?)id : null;
            }
            catch
            {
                return null;
            }
        }
    }
}
