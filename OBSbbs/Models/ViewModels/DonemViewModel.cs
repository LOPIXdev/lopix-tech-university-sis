using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace OBSbbs.Models.ViewModels
{
    public class DonemViewModel : IValidatableObject
    {
        public int DonemID { get; set; }

        [Display(Name = nameof(UiAnnotations.TermName), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.TermNameIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [StringLength(100, ErrorMessageResourceName = nameof(UiAnnotations.TermNameCannotExceed100Characters), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string DonemAd { get; set; } // Örn: 2026-2027 Güz

        [Display(Name = nameof(UiAnnotations.AcademicYear), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.AcademicYearIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [StringLength(20, ErrorMessageResourceName = nameof(UiAnnotations.AcademicYearCannotExceed20Characters), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string AkademikYil { get; set; } // Örn: 2026-2027

        [Display(Name = nameof(UiAnnotations.TermType), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.SelectATermType2), ErrorMessageResourceType = typeof(UiAnnotations))]
        [StringLength(20, ErrorMessageResourceName = nameof(UiAnnotations.TermTypeCannotExceed20Characters), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string DonemTipi { get; set; } // Güz, Bahar, Yaz

        [Display(Name = nameof(UiAnnotations.TermStartDate), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.TheTermStartDateIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime BaslangicTarihi { get; set; } = DateTime.Today;

        [Display(Name = nameof(UiAnnotations.TermEndDate), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.TheTermEndDateIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime BitisTarihi { get; set; } = DateTime.Today.AddMonths(4);

        [Display(Name = nameof(UiAnnotations.CourseSelectionStartDate), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.TheCourseSelectionStartDateIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime SecimBaslangicTarihi { get; set; } = DateTime.Today;

        [Display(Name = nameof(UiAnnotations.CourseSelectionEndDate), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.TheCourseSelectionEndDateIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime SecimBitisTarihi { get; set; } = DateTime.Today.AddDays(14);

        // FXB3 — Not girişi takvimi (DB'de NULL olabilir, forma zorunlu değil)
        [Display(Name = nameof(UiAnnotations.GradeEntryStart), ResourceType = typeof(UiAnnotations))]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime? NotGirisBaslangicTarihi { get; set; }

        [Display(Name = nameof(UiAnnotations.GradeEntryEnd), ResourceType = typeof(UiAnnotations))]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime? NotGirisBitisTarihi { get; set; }

        [Display(Name = nameof(UiAnnotations.ActiveTerm), ResourceType = typeof(UiAnnotations))]
        public bool AktifMi { get; set; }

        // 4.3.5 Sunum Manuel Kapatma Anahtarı
        [Display(Name = nameof(UiAnnotations.CloseCourseSelectionManually), ResourceType = typeof(UiAnnotations))]
        public bool SecimManuelKapali { get; set; }

        // İstatistik Bilgileri (Index tablosunda gösterim için)
        [Display(Name = nameof(UiAnnotations.StudentsWithCourseSelections), ResourceType = typeof(UiAnnotations))]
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