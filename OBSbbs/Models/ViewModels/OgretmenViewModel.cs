using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace OBSbbs.Models.ViewModels
{
    public class OgretmenViewModel
    {
        public int OgretmenID { get; set; }
        public int KullaniciID { get; set; }

        [Display(Name = nameof(UiAnnotations.FirstName), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.FirstNameIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [StringLength(50, ErrorMessageResourceName = nameof(UiAnnotations.FirstNameCannotExceed50Characters), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string Ad { get; set; }

        [Display(Name = nameof(UiAnnotations.LastName), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.LastNameIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [StringLength(50, ErrorMessageResourceName = nameof(UiAnnotations.LastNameCannotExceed50Characters), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string Soyad { get; set; }

        [Display(Name = nameof(UiAnnotations.Title), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.ATitleIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [StringLength(50, ErrorMessageResourceName = nameof(UiAnnotations.TheTitleCannotExceed50Characters), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string Unvan { get; set; } // Prof. Dr., Doç. Dr., Dr. Öğr. Üyesi, Öğr. Gör., Arş. Gör.

        [Display(Name = nameof(UiAnnotations.StaffNo2), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.StaffNumberIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        [StringLength(20, ErrorMessageResourceName = nameof(UiAnnotations.StaffNumberCannotExceed20Characters), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string SicilNo { get; set; }

        [Display(Name = nameof(UiAnnotations.Department), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.ADepartmentIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        public int BolumID { get; set; }

        [Display(Name = nameof(UiAnnotations.DepartmentName), ResourceType = typeof(UiAnnotations))]
        public string BolumAd { get; set; }

        // FXF — Detay/Profil ekranında gösterim için (serviste projeksiyona alınır).
        public string FakulteAd { get; set; }

        [Display(Name = nameof(UiAnnotations.Email3), ResourceType = typeof(UiAnnotations))]
        [Required(ErrorMessageResourceName = nameof(UiAnnotations.EmailUsernameIsRequired), ErrorMessageResourceType = typeof(UiAnnotations))]
        // DB: Kullanicilar.Eposta nvarchar(50) — sınır şema ile hizalandı (truncation riski sıfır).
        // Forma yalnızca "@" öncesi kullanıcı adı girilir; alan adı serviste eklenir.
        [StringLength(35, ErrorMessageResourceName = nameof(UiAnnotations.TheEmailUsernameCannotExceed35Characters), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string Eposta { get; set; }

        // 4.4.3: Ekleme anında zorunlu, düzenleme anında boş geçilebilir
        [Display(Name = nameof(UiAnnotations.Password2), ResourceType = typeof(UiAnnotations))]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6, ErrorMessageResourceName = nameof(UiAnnotations.ThePasswordMustContainAtLeast6Characters), ErrorMessageResourceType = typeof(UiAnnotations))]
        public string Parola { get; set; }

        [Display(Name = nameof(UiAnnotations.Status2), ResourceType = typeof(UiAnnotations))]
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

        // FXF — Akademik Profil Dashboard (Detay ekranı) için ek alanlar.
        // Şemaya dokunulmadan, mevcut ilişkiler üzerinden serviste projeksiyona alınır.
        public string Telefon { get; set; }
        public DateTime? SistemeKayitTarihi { get; set; }
        public DateTime? SonGirisTarihi { get; set; }
        public string AktifDonemAd { get; set; }

        // KPI beslemeleri
        public int DanisanBekleyenOnayToplam { get; set; }   // aktif dönemde danışanların bekleyen seçimleri toplamı
        public int ToplamUlasilanOgrenci { get; set; }        // verdiği derslere kayıtlı (reddedilmemiş) tekil öğrenci sayısı
        public int ToplamOnayliSecim { get; set; }            // verdiği derslerdeki onaylı seçim sayısı
        public int MuhurlenmisNotSayisi { get; set; }         // bu onaylı seçimlerden notu mühürlenmiş olanların sayısı

        public List<OgretmenProgramSlotViewModel> HaftalikProgram { get; set; } = new List<OgretmenProgramSlotViewModel>();
    }

    public class OgretmenDanisanOgrenciViewModel
    {
        public int OgrenciID { get; set; }
        public string OgrenciNo { get; set; }
        public string AdSoyad { get; set; }
        public string Sinif { get; set; }
        public string Eposta { get; set; }
        public bool AktifMi { get; set; }

        // FXF — akademik profil detayı
        public string BolumAd { get; set; }
        public decimal? Gno { get; set; }
        public int SecilenDersSayisi { get; set; }
        public int BekleyenOnaySayisi { get; set; }
        public int OnaylananDersSayisi { get; set; }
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

        // FXF — akademik profil detayı
        public byte? Sinif { get; set; }
        public int DonemID { get; set; }
        public string DonemAd { get; set; }
        public bool DonemAktifMi { get; set; }
        public string ProgramOzeti { get; set; }        // "Pzt 09:00–11:00 (D-201)  •  Çar 13:00–15:00 (D-114)"
        public string NotDurumu { get; set; }           // "Mühürlü" | "Kısmi Mühür" | "Not Bekliyor" | "Öğrenci Yok"
        public string NotDurumuTonu { get; set; }       // "emerald" | "amber" | "blue" | "slate"
        public int OnayliOgrenciSayisi { get; set; }
    }

    public class OgretmenProgramSlotViewModel
    {
        public byte Gun { get; set; }
        public string GunAdi { get; set; }
        public string GunKisa { get; set; }
        public TimeSpan Baslangic { get; set; }
        public TimeSpan Bitis { get; set; }
        public string DersKodu { get; set; }
        public string DersAd { get; set; }
        public string Derslik { get; set; }
    }
}