using System;
using System.ComponentModel.DataAnnotations;

namespace OBSbbs.Models.ViewModels
{
    public class FakulteViewModel
    {
        public int FakulteID { get; set; }

        [Display(Name = "Fakülte Kodu")]
        [Required(ErrorMessage = "Fakülte kodu zorunludur.")]
        [StringLength(20, MinimumLength = 2, ErrorMessage = "Fakülte kodu 2-20 karakter olmalıdır.")]
        public string FakulteKodu { get; set; }

        [Display(Name = "Fakülte Adı")]
        [Required(ErrorMessage = "Fakülte adı zorunludur.")]
        [StringLength(150, ErrorMessage = "Fakülte adı en fazla 150 karakter olabilir.")]
        public string FakulteAd { get; set; }

        [Display(Name = "Fakülte Tipi")]
        [Required(ErrorMessage = "Fakülte tipi zorunludur.")]
        [Range(1, 4, ErrorMessage = "Lütfen geçerli bir fakülte tipi seçiniz.")]
        public byte FakulteTipi { get; set; }

        // Salt gösterim — enum'dan üretilir, formdan gelmez
        [Display(Name = "Fakülte Tipi")]
        public string FakulteTipiAd { get; set; }

        [Display(Name = "Durum")]
        public bool AktifMi { get; set; } = true;

        [Display(Name = "Oluşturulma Tarihi")]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy}")]
        public DateTime? OlusturmaTarihi { get; set; }

        [Display(Name = "Aktif Bölüm")]
        public int BagliBolumSayisi { get; set; }
    }
}
