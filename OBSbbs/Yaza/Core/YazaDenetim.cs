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
    }
}
