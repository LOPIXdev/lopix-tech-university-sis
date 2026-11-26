using System;
using System.ComponentModel.DataAnnotations;

namespace OBSbbs.Models.ViewModels
{
    // FXB3 — Not sistemi salt-okunur gösterim modelleri. Bu fazda yalnızca listeleme için kullanılır.

    public class HarfNotuViewModel
    {
        public byte HarfNotuID { get; set; }

        [Display(Name = nameof(UiAnnotations.LetterGrade2), ResourceType = typeof(UiAnnotations))]
        public string Harf { get; set; }

        [Display(Name = nameof(UiAnnotations.GradePoints), ResourceType = typeof(UiAnnotations))]
        public decimal? Katsayi { get; set; }

        [Display(Name = nameof(UiAnnotations.LowerThreshold), ResourceType = typeof(UiAnnotations))]
        public decimal? AltBarem { get; set; }

        [Display(Name = nameof(UiAnnotations.UpperThreshold), ResourceType = typeof(UiAnnotations))]
        public decimal? UstBarem { get; set; }

        [Display(Name = nameof(UiAnnotations.Passed), ResourceType = typeof(UiAnnotations))]
        public bool BasariliMi { get; set; }

        [Display(Name = nameof(UiAnnotations.ConditionalPass3), ResourceType = typeof(UiAnnotations))]
        public bool KosulluMu { get; set; }

        [Display(Name = nameof(UiAnnotations.CountsTowardCumulativeGpa), ResourceType = typeof(UiAnnotations))]
        public bool GnoyaKatilirMi { get; set; }

        public byte Sira { get; set; }
    }

    public class SinavTipiViewModel
    {
        public byte SinavTipiID { get; set; }

        [Display(Name = nameof(UiAnnotations.AssessmentType), ResourceType = typeof(UiAnnotations))]
        public string SinavTipiAd { get; set; }

        public byte Sira { get; set; }
    }

    public class DersSinavViewModel
    {
        public int SinavID { get; set; }
        public int DersID { get; set; }
        public byte SinavTipiID { get; set; }

        [Display(Name = nameof(UiAnnotations.AssessmentType), ResourceType = typeof(UiAnnotations))]
        public string SinavTipiAd { get; set; }

        [Display(Name = nameof(UiAnnotations.Weight), ResourceType = typeof(UiAnnotations))]
        [Range(1, 100, ErrorMessageResourceName = nameof(UiAnnotations.TheWeightMustBeBetween1And100), ErrorMessageResourceType = typeof(UiAnnotations))]
        public byte AgirlikYuzdesi { get; set; }

        [Display(Name = nameof(UiAnnotations.Date), ResourceType = typeof(UiAnnotations))]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy}")]
        public DateTime? Tarih { get; set; }

        [Display(Name = nameof(UiAnnotations.Classroom), ResourceType = typeof(UiAnnotations))]
        public string Derslik { get; set; }
    }
}
