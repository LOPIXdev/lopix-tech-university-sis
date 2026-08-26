using System.ComponentModel.DataAnnotations;

namespace OBSbbs.Models.ViewModels
{
    public class GirisViewModel
    {
        [Required(ErrorMessage = "Lütfen e-posta adresinizi giriniz.")]
        [EmailAddress(ErrorMessage = "Lütfen geçerli bir e-posta formatı giriniz.")]
        [Display(Name = "E-Posta")]
        public string Eposta { get; set; }

        [Required(ErrorMessage = "Lütfen parolanızı giriniz.")]
        [DataType(DataType.Password)]
        [Display(Name = "Parola")]
        public string Parola { get; set; }

        [Display(Name = "Beni Hatırla")]
        public bool BeniHatirla { get; set; }

        // Controller ile geriye dönük uyumluluk
        public string TamEposta => Eposta?.Trim();
    }
}