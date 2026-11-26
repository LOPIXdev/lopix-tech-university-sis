using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace OBSbbs.Models.ViewModels
{
    // FXB — Öğrenci not / transkript ekranlarının salt-okunur gösterim modelleri.
    //
    // Bu modellerin İÇİNE YALNIZCA MÜHÜRLENMİŞ (DersNotSonuclari.IsSealed == true)
    // sonuçlar konur. Mühürsüz sonuç hocanın taslağıdır; öğrenciye gösterilmez.
    // Doldurma sorumluluğu Services/TranskriptServisi.cs'tedir.

    public class SinavPuaniViewModel
    {
        [Display(Name = nameof(UiAnnotations.Assessment3), ResourceType = typeof(UiAnnotations))]
        public string SinavTipiAd { get; set; }

        [Display(Name = nameof(UiAnnotations.Weight), ResourceType = typeof(UiAnnotations))]
        public byte AgirlikYuzdesi { get; set; }

        // Not girilmemiş sınavda null kalır; 0 ile karıştırılmaz.
        [Display(Name = nameof(UiAnnotations.Score), ResourceType = typeof(UiAnnotations))]
        public decimal? Puan { get; set; }
    }

    public class NotSatiriViewModel
    {
        public int SecimID { get; set; }

        [Display(Name = nameof(UiAnnotations.CourseCode2), ResourceType = typeof(UiAnnotations))]
        public string DersKodu { get; set; }

        [Display(Name = nameof(UiAnnotations.CourseName), ResourceType = typeof(UiAnnotations))]
        public string DersAd { get; set; }

        [Display(Name = nameof(UiAnnotations.Credits2), ResourceType = typeof(UiAnnotations))]
        public int Kredi { get; set; }

        [Display(Name = nameof(UiAnnotations.EctsCredits3), ResourceType = typeof(UiAnnotations))]
        public int Akts { get; set; }

        public int DonemID { get; set; }

        [Display(Name = nameof(UiAnnotations.Term), ResourceType = typeof(UiAnnotations))]
        public string DonemAd { get; set; }

        [Display(Name = nameof(UiAnnotations.AcademicYear), ResourceType = typeof(UiAnnotations))]
        public string AkademikYil { get; set; }

        [Display(Name = nameof(UiAnnotations.RawGrade4), ResourceType = typeof(UiAnnotations))]
        public decimal? HamBasariNotu { get; set; }

        [Display(Name = nameof(UiAnnotations.LetterGrade2), ResourceType = typeof(UiAnnotations))]
        public string Harf { get; set; }

        [Display(Name = nameof(UiAnnotations.GradePoints), ResourceType = typeof(UiAnnotations))]
        public decimal? Katsayi { get; set; }

        // Koşullu geçme nedeniyle null kalabilir (henüz hesaplanmamış).
        [Display(Name = nameof(UiAnnotations.Passed), ResourceType = typeof(UiAnnotations))]
        public bool? BasariliMi { get; set; }

        [Display(Name = nameof(UiAnnotations.CountsTowardCumulativeGpa), ResourceType = typeof(UiAnnotations))]
        public bool GnoyaKatildi { get; set; }

        // Bu ders sonraki bir dönemde tekrar alınmıştır → ekranda soluk/üzeri çizili gösterilir.
        [Display(Name = nameof(UiAnnotations.Retaken2), ResourceType = typeof(UiAnnotations))]
        public bool TekrarEdildi { get; set; }

        [Display(Name = nameof(UiAnnotations.SealDate3), ResourceType = typeof(UiAnnotations))]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm}")]
        public DateTime? MuhurTarihi { get; set; }

        // Yalnızca ders detayı çağrısında doldurulur; liste çağrılarında boş kalır.
        public List<SinavPuaniViewModel> SinavPuanlari { get; set; }

        public NotSatiriViewModel()
        {
            SinavPuanlari = new List<SinavPuaniViewModel>();
        }
    }

    public class DonemNotlariViewModel
    {
        public int DonemID { get; set; }

        [Display(Name = nameof(UiAnnotations.Term), ResourceType = typeof(UiAnnotations))]
        public string DonemAd { get; set; }

        [Display(Name = nameof(UiAnnotations.AcademicYear), ResourceType = typeof(UiAnnotations))]
        public string AkademikYil { get; set; }

        public bool AktifDonemMi { get; set; }

        public List<NotSatiriViewModel> Dersler { get; set; }

        [Display(Name = nameof(UiAnnotations.TermGpa), ResourceType = typeof(UiAnnotations))]
        public decimal? Ano { get; set; }

        [Display(Name = nameof(UiAnnotations.CumulativeGpa3), ResourceType = typeof(UiAnnotations))]
        public decimal? Gno { get; set; }

        public int DonemKredi { get; set; }
        public int KazanilanKredi { get; set; }
        public int DonemAkts { get; set; }
        public int KazanilanAkts { get; set; }

        // OgrenciDonemOzetleri kaydı var mı. false ise ekran "ortalama henüz
        // hesaplanmadı" der; servis burada HESAPLAMA YAPMAZ.
        public bool OzetHazirMi { get; set; }

        // Öğrencinin hiç mühürlenmiş notu yok — hata değil, boş durum.
        public bool HicNotYok { get; set; }

        // İlk açılışta URL'de donemId yok — kullanıcı henüz dönem seçmedi.
        // Ekran yalnızca dönem seçiciyi ve "Lütfen dönem seçiniz" mesajını gösterir.
        public bool DonemSecilmedi { get; set; }

        // Dönem seçici dropdown'ı için gösterim metni. DonemAd zaten
        // ("2024-2025 Bahar" gibi) tam adı içerdiğinden yalnızca o gösterilir.
        public string GosterimAdi =>
            string.IsNullOrEmpty(DonemAd) ? AkademikYil : DonemAd;

        public DonemNotlariViewModel()
        {
            Dersler = new List<NotSatiriViewModel>();
        }
    }

    public class TranskriptViewModel
    {
        [Display(Name = nameof(UiAnnotations.StudentNo), ResourceType = typeof(UiAnnotations))]
        public string OgrenciNo { get; set; }

        [Display(Name = nameof(UiAnnotations.FullName2), ResourceType = typeof(UiAnnotations))]
        public string AdSoyad { get; set; }

        [Display(Name = nameof(UiAnnotations.Department), ResourceType = typeof(UiAnnotations))]
        public string BolumAd { get; set; }

        [Display(Name = nameof(UiAnnotations.Faculty3), ResourceType = typeof(UiAnnotations))]
        public string FakulteAd { get; set; }

        [Display(Name = nameof(UiAnnotations.Year9), ResourceType = typeof(UiAnnotations))]
        public byte Sinif { get; set; }

        [Display(Name = nameof(UiAnnotations.EnrollmentYear), ResourceType = typeof(UiAnnotations))]
        public int KayitYili { get; set; }

        [Display(Name = nameof(UiAnnotations.Advisor), ResourceType = typeof(UiAnnotations))]
        public string DanismanAdSoyad { get; set; }

        // FXF — danışmanın öğretim görevlisi kaydına (AdminOgretmen/Detay) link için.
        // Öğrencinin danışmanı yoksa null.
        public int? DanismanOgretmenID { get; set; }

        public List<DonemNotlariViewModel> Donemler { get; set; }

        [Display(Name = nameof(UiAnnotations.CurrentCumulativeGpa), ResourceType = typeof(UiAnnotations))]
        public decimal? GuncelGno { get; set; }

        public int ToplamKazanilanKredi { get; set; }
        public int ToplamKazanilanAkts { get; set; }

        public int ToplamDersSayisi { get; set; }
        public int BasariliDersSayisi { get; set; }
        public int BasarisizDersSayisi { get; set; }

        // Harf -> adet. Tekrar edilen (eski) denemeler HARİÇ.
        public Dictionary<string, int> HarfDagilimi { get; set; }

        [Display(Name = nameof(UiAnnotations.LastUpdated2), ResourceType = typeof(UiAnnotations))]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm}")]
        public DateTime? SonGuncelleme { get; set; }

        public bool HicNotYok { get; set; }

        public TranskriptViewModel()
        {
            Donemler = new List<DonemNotlariViewModel>();
            HarfDagilimi = new Dictionary<string, int>();
        }
    }

    public class GnoTrendNoktasi
    {
        [Display(Name = nameof(UiAnnotations.Term), ResourceType = typeof(UiAnnotations))]
        public string DonemAd { get; set; }

        [Display(Name = nameof(UiAnnotations.AcademicYear), ResourceType = typeof(UiAnnotations))]
        public string AkademikYil { get; set; }

        // Hesaplanmamış dönemlerde null KALIR; 0'a çevrilmez (grafik bu noktayı atlar).
        public decimal? Ano { get; set; }
        public decimal? Gno { get; set; }

        public int Sira { get; set; }
    }
}
