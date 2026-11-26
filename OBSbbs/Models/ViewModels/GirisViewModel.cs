using System.ComponentModel.DataAnnotations;

namespace OBSbbs.Models.ViewModels
{
    public class GirisViewModel
    {
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.EnterYourEmailAddress), ErrorMessageResourceType = typeof(UiAnnotations))]
        [EmailAddress(ErrorMessageResourceName = nameof(UiAnnotations.EnterAValidEmailAddress), ErrorMessageResourceType = typeof(UiAnnotations))]
        [Display(Name = nameof(UiAnnotations.Email2), ResourceType = typeof(UiAnnotations))]
        public string Eposta { get; set; }

        [Required(ErrorMessageResourceName = nameof(UiAnnotations.EnterYourPassword), ErrorMessageResourceType = typeof(UiAnnotations))]
        [DataType(DataType.Password)]
        [Display(Name = nameof(UiAnnotations.Password2), ResourceType = typeof(UiAnnotations))]
        public string Parola { get; set; }

        [Display(Name = nameof(UiAnnotations.RememberMe), ResourceType = typeof(UiAnnotations))]
        public bool BeniHatirla { get; set; }

        // Controller ile geriye dönük uyumluluk
        public string TamEposta => Eposta?.Trim();
    }
}