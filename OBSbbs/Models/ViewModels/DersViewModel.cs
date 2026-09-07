using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace OBSbbs.Models.ViewModels
{
    public class DersViewModel
    {
        public int DersID { get; set; }

        [Display(Name = "Ders Kodu")]
        [Required(ErrorMessage = "Ders Kodu zorunludur.")]
        // DB: Dersler.DersKodu nvarchar(15) — sınır şema ile hizalandı; daha uzun
        // değer eskiden ViewModel'i geçip SQL'de truncation hatası veriyordu.
        [StringLength(15, MinimumLength = 2, ErrorMessage = "Ders Kodu 2 ile 15 karakter arasında olmalıdır.")]
        public string DersKodu { get; set; }

        [Display(Name = "Ders Adı")]
        [Required(ErrorMessage = "Ders Adı zorunludur.")]
        // DB: Dersler.DersAd nvarchar(150) — sınır şema ile hizalandı (eski 100
        // sınırı 101-150 karakterlik geçerli bir adın kaydını engelliyordu).
        [StringLength(150, ErrorMessage = "Ders Adı en fazla 150 karakter olabilir.")]
        public string DersAd { get; set; }

        [Display(Name = "Kredi")]
        [Required(ErrorMessage = "Kredi zorunludur.")]
        [Range(1, 10, ErrorMessage = "Kredi 1 ile 10 arasında olmalıdır.")]
        public int Kredi { get; set; }

        [Display(Name = "Toplam Kontenjan")]
        [Required(ErrorMessage = "Kontenjan zorunludur.")]
        [Range(1, 500, ErrorMessage = "Kontenjan 1 ile 500 arasında olmalıdır.")]
        public int Kontenjan { get; set; }

        // Sistemin yöneteceğini garanti altına almak için UI'dan veri kabul etmeyen salt-okunur yapı
        [Display(Name = "Dolu Kontenjan")]
        public int DoluKontenjan { get; set; }

        [Display(Name = "Öğretim Görevlisi")]
        [Required(ErrorMessage = "Lütfen dersi verecek öğretim görevlisini seçiniz.")]
        public int OgretmenID { get; set; }

        [Display(Name = "Bölüm")]
        [Required(ErrorMessage = "Lütfen bir bölüm seçiniz.")]
        public int BolumID { get; set; }

        [Display(Name = "Dönem")]
        [Required(ErrorMessage = "Dönem bilgisi zorunludur.")]
        public int DonemID { get; set; }

        [Display(Name = "Sınıf Seviyesi")]
        [Required(ErrorMessage = "Sınıf seviyesi zorunludur.")]
        [Range(1, 4, ErrorMessage = "Sınıf seviyesi 1 ile 4 arasında olmalıdır.")]
        public byte Sinif { get; set; }

        [Display(Name = "Zorunlu Mu?")]
        public bool ZorunluMu { get; set; }

        [Display(Name = "Durum")]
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