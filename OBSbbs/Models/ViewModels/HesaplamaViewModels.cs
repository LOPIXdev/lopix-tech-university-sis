using System.ComponentModel.DataAnnotations;

namespace OBSbbs.Models.ViewModels
{
    // FXB4 — Ham başarı notu / harf notu hesaplama modelleri.
    // Bu modeller SADECE hesaplama sonucunu taşır; hiçbir tabloya karşılık gelmez,
    // hiçbir yere yazılmaz. Mühürleme (DersNotSonuclari) sonraki fazın konusudur.

    // Tek bir değerlendirme bileşeninin hesaplama girdisi.
    // Puan NULL ise "puan girilmemiş" demektir; "0 aldı" ile karıştırılmamalıdır.
    public class HamNotGirdisi
    {
        public int SinavID { get; set; }

        [Display(Name = "Ağırlık (%)")]
        public int AgirlikYuzdesi { get; set; }

        [Display(Name = "Puan")]
        public decimal? Puan { get; set; }
    }

    // Bir öğrencinin bir dersteki hesaplama çıktısı.
    public class HesaplamaSonucu
    {
        [Display(Name = "Ham Başarı Notu")]
        public decimal? HamBasariNotu { get; set; }

        public byte? HarfNotuID { get; set; }

        [Display(Name = "Harf")]
        public string Harf { get; set; }

        [Display(Name = "Katsayı")]
        public decimal? Katsayi { get; set; }

        [Display(Name = "GNO'ya Katılır")]
        public bool GnoyaKatilir { get; set; }

        [Display(Name = "Koşullu")]
        public bool KosulluMu { get; set; }

        // Bileşenlerden en az biri NULL'du; NULL olanlar 0 kabul edilerek hesaplandı.
        public bool EksikPuanVar { get; set; }

        // Bileşenlerin TAMAMI NULL'du; öğrenci hiçbir sınava girmemiştir (GR adayı).
        public bool HicPuanYok { get; set; }

        // Çağıran tarafa (ve mühürleme ekranında hocaya) gösterilecek insan okunur açıklama.
        [Display(Name = "Açıklama")]
        public string Aciklama { get; set; }
    }
}
