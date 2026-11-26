using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace OBSbbs.Models.ViewModels
{
    public class DersViewModel
    {
        public int DersID { get; set; }

        [Display(Name = nameof(UiAnnotations.CourseCode2), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.CourseCodeIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        // DB: Dersler.DersKodu nvarchar(15) — sınır şema ile hizalandı; daha uzun
        // değer eskiden ViewModel'i geçip SQL'de truncation hatası veriyordu.
        [StringLength(15, MinimumLength = 2, ErrorMessageResourceName = nameof(UiAnnotations.CourseCodeMustBe2To15Characters), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string DersKodu { get; set; }

        [Display(Name = nameof(UiAnnotations.CourseName), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.CourseNameIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        // DB: Dersler.DersAd nvarchar(150) — sınır şema ile hizalandı (eski 100
        // sınırı 101-150 karakterlik geçerli bir adın kaydını engelliyordu).
        [StringLength(150, ErrorMessageResourceName = nameof(UiAnnotations.CourseNameCannotExceed150Characters), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string DersAd { get; set; }

        [Display(Name = nameof(UiAnnotations.Credits2), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.CreditsAreRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [Range(1, 10, ErrorMessageResourceName = nameof(UiAnnotations.CreditsMustBeBetween1And10), ErrorMessageResourceType = typeof(UiAnnotations))]
        public int Kredi { get; set; }

        [Display(Name = nameof(UiAnnotations.TotalCapacity), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.CapacityIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [Range(1, 500, ErrorMessageResourceName = nameof(UiAnnotations.CapacityMustBeBetween1And500), ErrorMessageResourceType = typeof(UiAnnotations))]
        public int Kontenjan { get; set; }

        // Sistemin yöneteceğini garanti altına almak için UI'dan veri kabul etmeyen salt-okunur yapı
        [Display(Name = nameof(UiAnnotations.EnrolledSeats), ResourceType = typeof(UiAnnotations))]
        public int DoluKontenjan { get; set; }

        [Display(Name = nameof(UiAnnotations.Instructor), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.SelectTheInstructorWhoWillTeachTheCourse), ErrorMessageResourceType = typeof(UiAnnotations))]
        public int OgretmenID { get; set; }

        [Display(Name = nameof(UiAnnotations.Department), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.SelectADepartment4), ErrorMessageResourceType = typeof(UiAnnotations))]
        public int BolumID { get; set; }

        [Display(Name = nameof(UiAnnotations.Term), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.ATermIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        public int DonemID { get; set; }

        [Display(Name = nameof(UiAnnotations.YearLevel), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.YearLevelIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [Range(1, 4, ErrorMessageResourceName = nameof(UiAnnotations.YearLevelMustBeBetween1And4), ErrorMessageResourceType = typeof(UiAnnotations))]
        public byte Sinif { get; set; }

        [Display(Name = nameof(UiAnnotations.RequiredCourse), ResourceType = typeof(UiAnnotations))]
        public bool ZorunluMu { get; set; }

        [Display(Name = nameof(UiAnnotations.Status2), ResourceType = typeof(UiAnnotations))]
        public bool AktifMi { get; set; }

        // İlişkisel Dropdown Listeleri
        public List<SelectListItem> OgretmenlerListesi { get; set; }
        public List<SelectListItem> BolumlerListesi { get; set; }
        public List<SelectListItem> DonemlerListesi { get; set; }
        public List<SelectListItem> SiniflarListesi { get; set; }

        // View'da (Listeleme Ekranında) id yerine metin göstermek için kullanılacak salt sunum özellikleri
        public string OgretmenAdSoyad { get; set; }
        public string BolumAd { get; set; }
        public string DonemAd { get; set; }

        public List<DersSaatiViewModel> DersSaatleri { get; set; }

        // Yapıcı Metot (Constructor) ile listelerin null referans hatası vermesini (NullReferenceException) önlüyoruz
        public DersViewModel()
        {
            OgretmenlerListesi = new List<SelectListItem>();
            BolumlerListesi = new List<SelectListItem>();
            DonemlerListesi = new List<SelectListItem>();
            DersSaatleri = new List<DersSaatiViewModel>();
            // Sınıf seviyeleri sabit olduğu için listeyi ViewModel içinde peşin yüklüyoruz
            SiniflarListesi = new List<SelectListItem>
            {
                new SelectListItem { Text = "1. Sınıf", Value = "1" },
                new SelectListItem { Text = "2. Sınıf", Value = "2" },
                new SelectListItem { Text = "3. Sınıf", Value = "3" },
                new SelectListItem { Text = "4. Sınıf", Value = "4" }
            };
        }
    }
}