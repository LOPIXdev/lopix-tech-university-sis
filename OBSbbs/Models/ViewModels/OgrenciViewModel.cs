using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace OBSbbs.Models.ViewModels
{
    public class OgrenciViewModel
    {
        public int OgrenciID { get; set; }
        public int KullaniciID { get; set; }

        [Display(Name = "Öğrenci No")]
        [Required(ErrorMessage = "Öğrenci numarası zorunludur.")]
        [RegularExpression(@"^[0-9]{4,9}$", ErrorMessage = "Öğrenci numarası sadece rakamlardan oluşmalı ve 4-9 basamak arasında olmalıdır.")]
        public string OgrenciNo { get; set; }

        [Display(Name = "Ad")]
        [Required(ErrorMessage = "Ad alanı zorunludur.")]
        [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
        public string Ad { get; set; }

        [Display(Name = "Soyad")]
        [Required(ErrorMessage = "Soyad alanı zorunludur.")]
        [StringLength(50, ErrorMessage = "Soyad en fazla 50 karakter olabilir.")]
        public string Soyad { get; set; }

        [Display(Name = "Bölüm")]
        [Required(ErrorMessage = "Bölüm seçimi zorunludur.")]
        public int BolumID { get; set; }

        [Display(Name = "Bölüm Adı")]
        public string BolumAd { get; set; }

        [Display(Name = "Danışman")]
        [Required(ErrorMessage = "Danışman seçimi zorunludur.")]
        public int DanismanID { get; set; }

        [Display(Name = "Danışman Adı Soyadı")]
        public string DanismanAdSoyad { get; set; }

        [Display(Name = "Kayıt Yılı")]
        [Required(ErrorMessage = "Kayıt yılı zorunludur.")]
        [Range(1950, 2100, ErrorMessage = "Kayıt yılı 1950 ile 2100 arasında olmalıdır.")]
        public int KayitYili { get; set; } = DateTime.Now.Year;

        [Display(Name = "Sınıf")]
        [Required(ErrorMessage = "Sınıf zorunludur.")]
        [Range(1, 4, ErrorMessage = "Sınıf 1 ile 4 arasında olmalıdır.")]
        public int Sinif { get; set; } = 1;

        [Display(Name = "E-posta")]
        [Required(ErrorMessage = "E-posta kullanıcı adı zorunludur.")]
        // DB: Kullanicilar.Eposta nvarchar(50) — sınır şema ile hizalandı. Forma yalnızca "@" öncesi
        // kullanıcı adı girilir; "@ogr.ydcu.edu.tr" serviste eklenir (16 karakter pay bırakıldı).
        [StringLength(30, ErrorMessage = "E-posta kullanıcı adı en fazla 30 karakter olabilir.")]
        public string Eposta { get; set; }

        // Ekleme anında zorunlu, düzenlemede boş bırakılırsa eski şifre korunur (4.4.3 kuralının aynısı)
        [Display(Name = "Parola")]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Parola en az 6 karakter olmalıdır.")]
        public string Parola { get; set; }

        [Display(Name = "Durum")]
        public bool AktifMi { get; set; } = true;

        public string AdSoyad => $"{Ad} {Soyad}".Trim();

        // 4.5.3 Dropdown Listeleri (AJAX ile beslenecek)
        public List<SelectListItem> BolumlerListesi { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> DanismanlarListesi { get; set; } = new List<SelectListItem>();

        // --------------------------------------------------------
        // 4.5.5: Detay Ekranı (Danışman Onay Durumu, Kredi ve Dersler)
        // --------------------------------------------------------
        public int AktifDonemToplamKredi { get; set; }
        public string AktifDonemOnayDurumu { get; set; }
        public List<OgrenciDersDetayViewModel> SecilenDersler { get; set; } = new List<OgrenciDersDetayViewModel>();
    }

    public class OgrenciDersDetayViewModel
    {
        public int DersID { get; set; }
        public string DersKodu { get; set; }
        public string DersAd { get; set; }
        public int Kredi { get; set; }
        public string OgretmenAdSoyad { get; set; }
        public string Durum { get; set; } // Örn: Onaylandı, Reddedildi, Onay Bekliyor
    }
}