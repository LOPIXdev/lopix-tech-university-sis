using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace OBSbbs.Models.ViewModels
{
    public class OgretmenViewModel
    {
        public int OgretmenID { get; set; }
        public int KullaniciID { get; set; }

        [Display(Name = "Ad")]
        [Required(ErrorMessage = "Ad alanı zorunludur.")]
        [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
        public string Ad { get; set; }

        [Display(Name = "Soyad")]
        [Required(ErrorMessage = "Soyad alanı zorunludur.")]
        [StringLength(50, ErrorMessage = "Soyad en fazla 50 karakter olabilir.")]
        public string Soyad { get; set; }

        [Display(Name = "Unvan")]
        [Required(ErrorMessage = "Unvan seçimi zorunludur.")]
        [StringLength(50, ErrorMessage = "Unvan en fazla 50 karakter olabilir.")]
        public string Unvan { get; set; } // Prof. Dr., Doç. Dr., Dr. Öğr. Üyesi, Öğr. Gör., Arş. Gör.

        [Display(Name = "Sicil No")]
        [Required(ErrorMessage = "Sicil No zorunludur.")]
        [StringLength(20, ErrorMessage = "Sicil No en fazla 20 karakter olabilir.")]
        public string SicilNo { get; set; }

        [Display(Name = "Bölüm")]
        [Required(ErrorMessage = "Bölüm seçimi zorunludur.")]
        public int BolumID { get; set; }

        [Display(Name = "Bölüm Adı")]
        public string BolumAd { get; set; }

        [Display(Name = "E-posta")]
        [Required(ErrorMessage = "E-posta kullanıcı adı zorunludur.")]
        // DB: Kullanicilar.Eposta nvarchar(50) — sınır şema ile hizalandı (truncation riski sıfır).
        // Forma yalnızca "@" öncesi kullanıcı adı girilir; alan adı serviste eklenir.
        [StringLength(35, ErrorMessage = "E-posta kullanıcı adı en fazla 35 karakter olabilir.")]
        public string Eposta { get; set; }

        // 4.4.3: Ekleme anında zorunlu, düzenleme anında boş geçilebilir
        [Display(Name = "Parola")]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Parola en az 6 karakter olmalıdır.")]
        public string Parola { get; set; }

        [Display(Name = "Durum")]
        public bool AktifMi { get; set; } = true;

        // Tam Ad Gösterimi
        public string UnvanAdSoyad => $"{Unvan} {Ad} {Soyad}".Trim();

        // Dropdown Listeleri
        public List<SelectListItem> BolumlerListesi { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> UnvanlarListesi { get; set; } = new List<SelectListItem>();

        // 4.4.5: Detay Ekranı ve BR-11 Doğrulamaları İçin İstatistikler ve Listeler
        public int AktifDanisanSayisi { get; set; }
        public int AktifDersSayisi { get; set; }
        public List<OgretmenDanisanOgrenciViewModel> DanisanOgrenciler { get; set; } = new List<OgretmenDanisanOgrenciViewModel>();
        public List<OgretmenDersViewModel> VerdigiDersler { get; set; } = new List<OgretmenDersViewModel>();
    }

    public class OgretmenDanisanOgrenciViewModel
    {
        public int OgrenciID { get; set; }
        public string OgrenciNo { get; set; }
        public string AdSoyad { get; set; }
        public string Sinif { get; set; }
        public string Eposta { get; set; }
        public bool AktifMi { get; set; }
    }

    public class OgretmenDersViewModel
    {
        public int DersID { get; set; }
        public string DersKodu { get; set; }
        public string DersAd { get; set; }
        public int Kredi { get; set; }
        public int Kontenjan { get; set; }
        public int DoluKontenjan { get; set; }
        public bool AktifMi { get; set; }
    }
}