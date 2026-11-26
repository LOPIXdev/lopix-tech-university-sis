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

        [Display(Name = nameof(UiAnnotations.StudentNo), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.StudentNumberIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [RegularExpression(@"^[0-9]{4,9}$", ErrorMessageResourceName = nameof(UiAnnotations.TheStudentNumberMustContain4To9), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string OgrenciNo { get; set; }

        [Display(Name = nameof(UiAnnotations.FirstName), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.FirstNameIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [StringLength(50, ErrorMessageResourceName = nameof(UiAnnotations.FirstNameCannotExceed50Characters), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string Ad { get; set; }

        [Display(Name = nameof(UiAnnotations.LastName), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.LastNameIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [StringLength(50, ErrorMessageResourceName = nameof(UiAnnotations.LastNameCannotExceed50Characters), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string Soyad { get; set; }

        [Display(Name = nameof(UiAnnotations.Department), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.ADepartmentIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        public int BolumID { get; set; }

        [Display(Name = nameof(UiAnnotations.DepartmentName), ResourceType = typeof(UiAnnotations))]
        public string BolumAd { get; set; }

        [Display(Name = nameof(UiAnnotations.Advisor), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.AnAdvisorIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        public int DanismanID { get; set; }

        [Display(Name = nameof(UiAnnotations.AdvisorFullName), ResourceType = typeof(UiAnnotations))]
        public string DanismanAdSoyad { get; set; }

        [Display(Name = nameof(UiAnnotations.EnrollmentYear), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.EnrollmentYearIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [Range(1950, 2100, ErrorMessageResourceName = nameof(UiAnnotations.EnrollmentYearMustBeBetween1950And2100), ErrorMessageResourceType = typeof(UiAnnotations))]
        public int KayitYili { get; set; } = DateTime.Now.Year;

        [Display(Name = nameof(UiAnnotations.Year9), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.YearLevelIsRequired2), ErrorMessageResourceType = typeof(UiAnnotations))]
        [Range(1, 4, ErrorMessageResourceName = nameof(UiAnnotations.YearLevelMustBeBetween1And42), ErrorMessageResourceType = typeof(UiAnnotations))]
        public int Sinif { get; set; } = 1;

        [Display(Name = nameof(UiAnnotations.Email3), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.EmailUsernameIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        // DB: Kullanicilar.Eposta nvarchar(50) — sınır şema ile hizalandı. Forma yalnızca "@" öncesi
        // kullanıcı adı girilir; "@ogr.ydcu.edu.tr" serviste eklenir (16 karakter pay bırakıldı).
        [StringLength(30, ErrorMessageResourceName = nameof(UiAnnotations.TheEmailUsernameCannotExceed30Characters), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string Eposta { get; set; }

        // Ekleme anında zorunlu, düzenlemede boş bırakılırsa eski şifre korunur (4.4.3 kuralının aynısı)
        [Display(Name = nameof(UiAnnotations.Password2), ResourceType = typeof(UiAnnotations))]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6, ErrorMessageResourceName = nameof(UiAnnotations.ThePasswordMustContainAtLeast6Characters), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string Parola { get; set; }

        [Display(Name = nameof(UiAnnotations.Status2), ResourceType = typeof(UiAnnotations))]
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

        // --------------------------------------------------------
        // FXF: Öğrenci Akademik Analitik Paneli (Detay ekranı).
        // Şemaya dokunulmadan, TranskriptServisi (salt okunur, mühürlü sonuçlar)
        // çıktısından serviste projeksiyona alınır. (DanismanID yukarıda mevcut alandır;
        // detay servisi artık onu da doldurur.)
        // --------------------------------------------------------
        public string FakulteAd { get; set; }

        // KPI beslemeleri
        public decimal? GuncelGno { get; set; }
        public int ToplamKazanilanKredi { get; set; }
        public int ToplamKazanilanAkts { get; set; }
        public int HedefAkts { get; set; }
        public int BasariliDersSayisi { get; set; }
        public int BasarisizDersSayisi { get; set; }
        public int AlttanSartliDersSayisi { get; set; }
        public bool AkademikVeriVar { get; set; }     // en az bir mühürlü not var mı

        // Grafik A — dönemsel ANO/GNO trendi
        public List<OgrenciGnoNoktaViewModel> GnoTrend { get; set; } = new List<OgrenciGnoNoktaViewModel>();

        // Grafik B — harf notu başarı dağılımı (3 grup)
        public int HarfBasariliAdet { get; set; }
        public int HarfSartliAdet { get; set; }
        public int HarfBasarisizAdet { get; set; }

        // Sekme 2 — geçmiş dönem not özeti (transkript dönemleri, olduğu gibi)
        public List<DonemNotlariViewModel> GecmisDonemler { get; set; } = new List<DonemNotlariViewModel>();

        // Sekme 3 — tekrar / alttan alınması gereken dersler
        public List<OgrenciTekrarDersViewModel> TekrarDersleri { get; set; } = new List<OgrenciTekrarDersViewModel>();
    }

    public class OgrenciDersDetayViewModel
    {
        public int DersID { get; set; }
        public int OgretmenID { get; set; }
        public string DersKodu { get; set; }
        public string DersAd { get; set; }
        public int Kredi { get; set; }
        public string OgretmenAdSoyad { get; set; }
        public string Durum { get; set; } // Örn: Onaylandı, Reddedildi, Onay Bekliyor
    }

    public class OgrenciGnoNoktaViewModel
    {
        public string DonemAd { get; set; }
        public decimal? Ano { get; set; }
        public decimal? Gno { get; set; }
    }

    public class OgrenciTekrarDersViewModel
    {
        public string DersKodu { get; set; }
        public string DersAd { get; set; }
        public string DonemAd { get; set; }
        public string Harf { get; set; }
        public int Kredi { get; set; }
        public bool SartliMi { get; set; }   // DC/DD => şartlı, aksi halde başarısız (FF/FD/GR/DZ)
    }
}