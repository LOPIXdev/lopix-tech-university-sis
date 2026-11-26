using System;
using System.ComponentModel.DataAnnotations;

namespace OBSbbs.Models.ViewModels
{
    public class BolumViewModel
    {
        public int BolumID { get; set; }

        [Display(Name = nameof(UiAnnotations.DepartmentCode), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.DepartmentCodeIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [StringLength(10, MinimumLength = 2, ErrorMessageResourceName = nameof(UiAnnotations.DepartmentCodeMustBe2To10Characters), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string BolumKodu { get; set; }

        [Display(Name = nameof(UiAnnotations.DepartmentName), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.DepartmentNameIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [StringLength(150, ErrorMessageResourceName = nameof(UiAnnotations.DepartmentNameCannotExceed150Characters), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string BolumAd { get; set; }

        [Display(Name = nameof(UiAnnotations.Status2), ResourceType = typeof(UiAnnotations))]
        public bool AktifMi { get; set; } = true;

        // Liste ekranı için yardımcı gösterim alanları
        [Display(Name = nameof(UiAnnotations.DateCreated), ResourceType = typeof(UiAnnotations))]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy}")]
        public DateTime? OlusturmaTarihi { get; set; }

        [Display(Name = nameof(UiAnnotations.ActiveStudent), ResourceType = typeof(UiAnnotations))]
        public int AktifOgrenciSayisi { get; set; }

        [Display(Name = nameof(UiAnnotations.ActiveCourse), ResourceType = typeof(UiAnnotations))]
        public int AktifDersSayisi { get; set; }

        // FXB — Bölümün bağlı olduğu fakülte (DB'de NULL olabilir, forma zorunlu değil)
        [Display(Name = nameof(UiAnnotations.Faculty3), ResourceType = typeof(UiAnnotations))]
        public int? FakulteID { get; set; }

        // Salt gösterim — servis doldurur
        public string FakulteAd { get; set; }
    }
}