namespace OBSbbs.Yora.Models
{
    /// <summary>
    /// <see cref="Services.YoraTohumServisi.Tohumla"/> kapanis ozeti.
    /// Ekrana basilan her sayi burada olcumlenmis bir sayidir (CLAUDE_YORA.md
    /// Bolum 6 Gerceklik Sozlesmesi); tahmini deger tutulmaz.
    /// </summary>
    public class YoraTohumSonucu
    {
        public int OgrenciSayisi { get; set; }
        public int DersSayisi { get; set; }
        public int SaatSayisi { get; set; }

        /// <summary>Toplam Tohumla() suresi (okuma + hesaplama + toplu yazma), ms.</summary>
        public long ToplamSureMs { get; set; }

        /// <summary>
        /// KrediLimitiServisi + DersGecmisiServisi'nin ogrenci basina cagrildigi
        /// dongunun suresi, ms. Bu iki servis coklu-ogrenci toplu okuma
        /// sunmadigi icin (SAF servis sozlesmesi, DersSecimServisi transaction'i
        /// icinden tek ogrenci icin cagrilacak sekilde tasarlanmislardir) burada
        /// ogrenci basina cagrilir; performans etkisi bu alanda olculur.
        /// </summary>
        public long OgrenciBasinaHesaplamaSureMs { get; set; }
    }
}
