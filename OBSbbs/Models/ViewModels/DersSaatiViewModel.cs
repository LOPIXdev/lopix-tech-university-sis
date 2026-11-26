using System;
using System.ComponentModel.DataAnnotations;

namespace OBSbbs.Models.ViewModels
{
    public class DersSaatiViewModel
    {
        public int ProgramID { get; set; }
        public int DersID { get; set; }

        [Display(Name = nameof(UiAnnotations.Day), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.SelectADay), ErrorMessageResourceType = typeof(UiAnnotations))]
        [Range(1, 7, ErrorMessageResourceName = nameof(UiAnnotations.SelectAValidDay), ErrorMessageResourceType = typeof(UiAnnotations))]
        public byte Gun { get; set; }

        [Display(Name = nameof(UiAnnotations.Start), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.StartTimeIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        public TimeSpan BaslangicSaati { get; set; }

        [Display(Name = nameof(UiAnnotations.End), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.EndTimeIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        public TimeSpan BitisSaati { get; set; }

        [Display(Name = nameof(UiAnnotations.Classroom), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.ClassroomIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        // DB: DersSaatleri.Derslik nvarchar(30) — sınır şema ile hizalandı.
        [StringLength(30, ErrorMessageResourceName = nameof(UiAnnotations.ClassroomCannotExceed30Characters), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string Derslik { get; set; }

        public string GunAdi { get; set; }
    }
}