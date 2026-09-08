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

        // FXF — Detay/Profil ekranında gösterim için (serviste projeksiyona alınır).
        public string FakulteAd { get; set; }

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