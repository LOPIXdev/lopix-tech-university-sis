using System;
using System.ComponentModel.DataAnnotations;

namespace OBSbbs.Models.ViewModels
{
    public class FakulteViewModel
    {
        public int FakulteID { get; set; }

        [Display(Name = nameof(UiAnnotations.FacultyCode), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.FacultyCodeIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [StringLength(20, MinimumLength = 2, ErrorMessageResourceName = nameof(UiAnnotations.FacultyCodeMustBe2To20Characters), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string FakulteKodu { get; set; }

        [Display(Name = nameof(UiAnnotations.FacultyName), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.FacultyNameIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [StringLength(150, ErrorMessageResourceName = nameof(UiAnnotations.FacultyNameCannotExceed150Characters), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string FakulteAd { get; set; }

        [Display(Name = nameof(UiAnnotations.FacultyType), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.FacultyTypeIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [Range(1, 4, ErrorMessageResourceName = nameof(UiAnnotations.SelectAValidFacultyType), ErrorMessageResourceType = typeof(UiAnnotations))]
        public byte FakulteTipi { get; set; }

        // Salt gösterim — enum'dan üretilir, formdan gelmez
        [Display(Name = nameof(UiAnnotations.FacultyType), ResourceType = typeof(UiAnnotations))]
        public string FakulteTipiAd { get; set; }

        [Display(Name = nameof(UiAnnotations.Status2), ResourceType = typeof(UiAnnotations))]
        public bool AktifMi { get; set; } = true;

        [Display(Name = nameof(UiAnnotations.DateCreated), ResourceType = typeof(UiAnnotations))]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy}")]
        public DateTime? OlusturmaTarihi { get; set; }

        [Display(Name = nameof(UiAnnotations.ActiveDepartment), ResourceType = typeof(UiAnnotations))]
        public int BagliBolumSayisi { get; set; }
    }
}
