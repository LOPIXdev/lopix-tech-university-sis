using System.ComponentModel.DataAnnotations;

namespace OBSbbs.Models.ViewModels
{
    public class GirisViewModel
    {
        [Required(ErrorMessage = "Kullanıcı adı alanı zorunludur.")]
        [Display(Name = "Kullanıcı Adı")]
        public string KullaniciAdi { get; set; }

        [Required(ErrorMessage = "Lütfen e-posta uzantısını seçiniz.")]
        public string EpostaUzantisi { get; set; } = "@ogr.ydcu.edu.tr";

        [Required(ErrorMessage = "Parola alanı zorunludur.")]
        [DataType(DataType.Password)]
        [Display(Name = "Parola")]
        public string Parola { get; set; }

        [Display(Name = "Beni Hatırla")]
        public bool BeniHatirla { get; set; }

        // Controller sorgusunda doğrudan kullanılacak tam e-posta
        public string TamEposta
        {
            get
            {
                if (string.IsNullOrWhiteSpace(KullaniciAdi))
                    return string.Empty;

                var trimmed = KullaniciAdi.Trim();
                // Kullanıcı kullanıcı adı yerine yanlışlıkla tam mail yazarsa iki kez uzantı eklemeyi önler
                return trimmed.Contains("@") ? trimmed : $"{trimmed}{EpostaUzantisi}";
            }
        }
    }
}