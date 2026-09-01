using System;
using System.ComponentModel.DataAnnotations;

namespace OBSbbs.Models.ViewModels
{
    public class BolumViewModel
    {
        public int BolumID { get; set; }

        [Display(Name = "Bölüm Kodu")]
        [Required(ErrorMessage = "Bölüm kodu zorunludur.")]
        [StringLength(10, MinimumLength = 2, ErrorMessage = "Bölüm kodu 2-10 karakter olmalıdır.")]
        public string BolumKodu { get; set; }

        [Display(Name = "Bölüm Adı")]
        [Required(ErrorMessage = "Bölüm adı zorunludur.")]
        [StringLength(150, ErrorMessage = "Bölüm adı en fazla 150 karakter olabilir.")]
        public string BolumAd { get; set; }

        [Display(Name = "Durum")]
        public bool AktifMi { get; set; } = true;

        // Liste ekranı için yardımcı gösterim alanları
        [Display(Name = "Oluşturulma Tarihi")]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy}")]
        public DateTime? OlusturmaTarihi { get; set; }

        [Display(Name = "Aktif Öğrenci")]
        public int AktifOgrenciSayisi { get; set; }

        [Display(Name = "Aktif Ders")]
        public int AktifDersSayisi { get; set; }

        // FXB — Bölümün bağlı olduğu fakülte (DB'de NULL olabilir, forma zorunlu değil)
        [Display(Name = "Fakülte")]
        public int? FakulteID { get; set; }

        // Salt gösterim — servis doldurur
        public string FakulteAd { get; set; }
    }
}