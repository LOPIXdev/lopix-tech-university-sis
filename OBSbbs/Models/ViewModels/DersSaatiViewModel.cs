using System;
using System.ComponentModel.DataAnnotations;

namespace OBSbbs.Models.ViewModels
{
    public class DersSaatiViewModel
    {
        public int ProgramID { get; set; }
        public int DersID { get; set; }

        [Display(Name = "Gün")]
        [Required(ErrorMessage = "Gün seçimi zorunludur.")]
        public byte Gun { get; set; }

        [Display(Name = "Başlangıç")]
        [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
        public TimeSpan BaslangicSaati { get; set; }

        [Display(Name = "Bitiş")]
        [Required(ErrorMessage = "Bitiş saati zorunludur.")]
        public TimeSpan BitisSaati { get; set; }

        [Display(Name = "Derslik")]
        [Required(ErrorMessage = "Derslik bilgisi zorunludur.")]
        [StringLength(50, ErrorMessage = "Derslik en fazla 50 karakter olabilir.")]
        public string Derslik { get; set; }

        public string GunAdi { get; set; }
    }
}