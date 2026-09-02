using System;
using System.ComponentModel.DataAnnotations;

namespace OBSbbs.Models.ViewModels
{
    // FXB3 — Not sistemi salt-okunur gösterim modelleri. Bu fazda yalnızca listeleme için kullanılır.

    public class HarfNotuViewModel
    {
        public byte HarfNotuID { get; set; }

        [Display(Name = "Harf")]
        public string Harf { get; set; }

        [Display(Name = "Katsayı")]
        public decimal? Katsayi { get; set; }

        [Display(Name = "Alt Barem")]
        public decimal? AltBarem { get; set; }

        [Display(Name = "Üst Barem")]
        public decimal? UstBarem { get; set; }

        [Display(Name = "Başarılı")]
        public bool BasariliMi { get; set; }

        [Display(Name = "Koşullu")]
        public bool KosulluMu { get; set; }

        [Display(Name = "GNO'ya Katılır")]
        public bool GnoyaKatilirMi { get; set; }

        public byte Sira { get; set; }
    }

    public class SinavTipiViewModel
    {
        public byte SinavTipiID { get; set; }

        [Display(Name = "Sınav Tipi")]
        public string SinavTipiAd { get; set; }

        public byte Sira { get; set; }
    }

    public class DersSinavViewModel
    {
        public int SinavID { get; set; }
        public int DersID { get; set; }
        public byte SinavTipiID { get; set; }

        [Display(Name = "Sınav Tipi")]
        public string SinavTipiAd { get; set; }

        [Display(Name = "Ağırlık (%)")]
        [Range(1, 100, ErrorMessage = "Ağırlık yüzdesi 1-100 aralığında olmalıdır.")]
        public byte AgirlikYuzdesi { get; set; }

        [Display(Name = "Tarih")]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy}")]
        public DateTime? Tarih { get; set; }

        [Display(Name = "Derslik")]
        public string Derslik { get; set; }
    }
}
