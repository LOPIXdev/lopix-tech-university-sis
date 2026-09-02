using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace OBSbbs.Models.ViewModels
{
    public class DonemViewModel : IValidatableObject
    {
        public int DonemID { get; set; }

        [Display(Name = "Dönem Adı")]
        [Required(ErrorMessage = "Dönem adı zorunludur.")]
        [StringLength(100, ErrorMessage = "Dönem adı en fazla 100 karakter olabilir.")]
        public string DonemAd { get; set; } // Örn: 2026-2027 Güz

        [Display(Name = "Akademik Yıl")]
        [Required(ErrorMessage = "Akademik yıl zorunludur.")]
        [StringLength(20, ErrorMessage = "Akademik yıl en fazla 20 karakter olabilir.")]
        public string AkademikYil { get; set; } // Örn: 2026-2027

        [Display(Name = "Dönem Tipi")]
        [Required(ErrorMessage = "Dönem tipi seçilmelidir.")]
        [StringLength(20, ErrorMessage = "Dönem tipi en fazla 20 karakter olabilir.")]
        public string DonemTipi { get; set; } // Güz, Bahar, Yaz

        [Display(Name = "Dönem Başlangıç Tarihi")]
        [Required(ErrorMessage = "Dönem başlangıç tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime BaslangicTarihi { get; set; } = DateTime.Today;

        [Display(Name = "Dönem Bitiş Tarihi")]
        [Required(ErrorMessage = "Dönem bitiş tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime BitisTarihi { get; set; } = DateTime.Today.AddMonths(4);

        [Display(Name = "Ders Seçimi Başlangıç Tarihi")]
        [Required(ErrorMessage = "Ders seçimi başlangıç tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime SecimBaslangicTarihi { get; set; } = DateTime.Today;

        [Display(Name = "Ders Seçimi Bitiş Tarihi")]
        [Required(ErrorMessage = "Ders seçimi bitiş tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime SecimBitisTarihi { get; set; } = DateTime.Today.AddDays(14);

        // FXB3 — Not girişi takvimi (DB'de NULL olabilir, forma zorunlu değil)
        [Display(Name = "Not Girişi Başlangıç")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime? NotGirisBaslangicTarihi { get; set; }

        [Display(Name = "Not Girişi Bitiş")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime? NotGirisBitisTarihi { get; set; }

        [Display(Name = "Aktif Dönem")]
        public bool AktifMi { get; set; }

        // 4.3.5 Sunum Manuel Kapatma Anahtarı
        [Display(Name = "Ders Seçimini Manuel Kapat")]
        public bool SecimManuelKapali { get; set; }

        // İstatistik Bilgileri (Index tablosunda gösterim için)
        [Display(Name = "Seçim Yapan Öğrenci Sayısı")]
        public int SecimYapanOgrenciSayisi { get; set; }

        // 4.3.4 Anlık Tarihe Göre Rozet ve Durum Hesaplaması
        public string DersSecimDurumu
        {
            get
            {
                if (!AktifMi) return "PASİF DÖNEM";
                if (SecimManuelKapali) return "MANUEL KAPALI";

                var simdi = DateTime.Now.Date;
                if (simdi < SecimBaslangicTarihi.Date) return "HENÜZ BAŞLAMADI";
                if (simdi > SecimBitisTarihi.Date) return "KAPALI";
                return "AÇIK";
            }
        }

        public string DersSecimRozetCss
        {
            get
            {
                switch (DersSecimDurumu)
                {
                    case "AÇIK": return "badge-success";
                    case "KAPALI":
                    case "MANUEL KAPALI": return "badge-danger";
                    case "HENÜZ BAŞLAMADI": return "badge-secondary";
                    default: return "badge-light text-dark";
                }
            }
        }

        // 4.3.3 Sunucu Tarafı Tarih Doğrulamaları (Cross-Field Validation)
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // 1. Dönem Bitiş Tarihi > Dönem Başlangıç Tarihi
            if (BitisTarihi <= BaslangicTarihi)
            {
                yield return new ValidationResult(
                    "Dönem bitiş tarihi, dönem başlangıç tarihinden sonraki bir tarih olmalıdır.",
                    new[] { nameof(BitisTarihi) });
            }

            // 2. Seçim Bitiş Tarihi >= Seçim Başlangıç Tarihi
            if (SecimBitisTarihi < SecimBaslangicTarihi)
            {
                yield return new ValidationResult(
                    "Ders seçimi bitiş tarihi, seçim başlangıç tarihinden önce olamaz.",
                    new[] { nameof(SecimBitisTarihi) });
            }

            // 3. Seçim Aralığı, Dönem Sınırları İçinde Olmalı
            if (SecimBitisTarihi > BitisTarihi)
{
    yield return new ValidationResult(
        "Ders seçim süreci (ekle/bırak dahil), akademik dönem tamamen sona ermeden bitirilmelidir.",
        new[] { nameof(SecimBitisTarihi) });
}

            // 4. FXB3 — Not girişi tarihleri: her ikisi de doluysa bitiş > başlangıç olmalı.
            //    Biri boş biri dolu kabul edilir (yönetici henüz tamamlamamış olabilir).
            if (NotGirisBaslangicTarihi.HasValue && NotGirisBitisTarihi.HasValue
                && NotGirisBitisTarihi.Value <= NotGirisBaslangicTarihi.Value)
            {
                yield return new ValidationResult(
                    "Not girişi bitiş tarihi, başlangıç tarihinden sonraki bir tarih olmalıdır.",
                    new[] { nameof(NotGirisBitisTarihi) });
            }
        }
    }
}