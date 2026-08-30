using OBSbbs.Helpers;
using OBSbbs.Ortak;

namespace OBSbbs.Yaza.Core
{
    /// <summary>
    /// YAZA'nın tek denetim (audit) girişi.
    /// <para>
    /// CLAUDE.md gereği YAZA işlemleri <c>DenetimHelper</c>'a DOĞRUDAN çağrılarak
    /// değil, yalnızca bu köprü üzerinden loglanır. Tüm kayıtlar <c>[YAZA]</c>
    /// önekiyle yazılır ve denetim yazımındaki bir hata hiçbir YAZA akışını kesmez.
    /// </para>
    /// </summary>
    public static class YazaDenetim
    {
        /// <summary>Bir YAZA olayını denetim günlüğüne yazar.</summary>
        /// <param name="kullaniciId">İşlemi yapan kullanıcı; bilinmiyorsa null.</param>
        /// <param name="aciklama">Serbest metin açıklama (önek olmadan).</param>
        public static void Yaz(int? kullaniciId, string aciklama)
        {
            try
            {
                DenetimHelper.YazBagimsiz(kullaniciId, IslemTipi.Guvenlik,
                    "[YAZA] " + (aciklama ?? string.Empty));
            }
            catch
            {
                // Bilinçli olarak yutuluyor: denetim yazımı YAZA akışını durduramaz.
            }
        }

        /// <summary>
        /// Bir YAZA olayını, ana sistemin log ekranında görünecek şekilde
        /// <b>eski/yeni değer sütunları dolu</b> olarak denetim günlüğüne yazar.
        /// <para>
        /// Kapı 3 (Canlı), geri alma ve kalıcı onay işlemleri bunu kullanır:
        /// bu kayıtlar artık salt "güvenlik olayı" değil, gerçek bir veri
        /// değişikliğidir; bu yüzden <c>IslemTipi.Guncelle</c> ve tablo adıyla
        /// birlikte yazılırlar.
        /// </para>
        /// <para>
        /// CLAUDE.md gereği <c>DenetimHelper</c> yine DOĞRUDAN çağrılmaz; tek
        /// giriş noktası bu köprüdür ve açıklama <c>[YAZA]</c> önekini burada alır.
        /// </para>
        /// </summary>
        /// <param name="kullaniciId">İşlemi yapan kullanıcı; bilinmiyorsa null.</param>
        /// <param name="islemTipi">Denetim kaydının işlem tipi.</param>
        /// <param name="tabloAdi">Etkilenen tablo adı.</param>
        /// <param name="aciklama">Serbest metin açıklama (önek olmadan).</param>
        /// <param name="eskiDeger">Değişiklikten önceki değer.</param>
        /// <param name="yeniDeger">Değişiklikten sonraki değer.</param>
        public static void YazDetayli(int? kullaniciId, IslemTipi islemTipi, string tabloAdi,
            string aciklama, string eskiDeger, string yeniDeger)
        {
            try
            {
                DenetimHelper.YazBagimsiz(kullaniciId, islemTipi, tabloAdi,
                    "[YAZA] " + (aciklama ?? string.Empty), eskiDeger, yeniDeger);
            }
            catch
            {
                // Bilinçli olarak yutuluyor: denetim yazımı YAZA akışını durduramaz.
            }
        }
    }
}
