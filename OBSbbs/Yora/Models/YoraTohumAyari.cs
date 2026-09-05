using OBSbbs.Yora.Core;

namespace OBSbbs.Yora.Models
{
    /// <summary>
    /// <see cref="Services.YoraTohumServisi.Tohumla"/> icin giris ayarlari.
    /// Varsayilan OgrenciSayisi, <see cref="YoraAyar.MaksimumEszamanli"/>'dan
    /// gelir: golge dunyaya kac ogrenci konulacagi ile simulasyonda ayni anda
    /// kac sanal kullanicinin calisacagi ayni buyukluk olmalidir.
    /// </summary>
    public class YoraTohumAyari
    {
        public YoraTohumAyari()
        {
            OgrenciSayisi = YoraAyar.MaksimumEszamanli;
            DersSayisi = int.MaxValue; // int.MaxValue = sinirlama yok, aktif donemdeki tum dersler
        }

        /// <summary>Golge dunyaya tasinacak aktif ogrenci sayisi (deterministik: OgrenciID ASC).</summary>
        public int OgrenciSayisi { get; set; }

        /// <summary>Golge dunyaya tasinacak ders sayisi. int.MaxValue = tumu.</summary>
        public int DersSayisi { get; set; }
    }
}
