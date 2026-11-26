using System;
using System.ComponentModel.DataAnnotations;

namespace OBSbbs.Models.ViewModels
{
    // FXB3.5 — Not girişi "Derslerim" ekranındaki tek satır.
    // DİKKAT: "OgretmenDersViewModel" adı OgretmenViewModel.cs'de zaten kullanılıyor
    // (OgretmenServisi.GetirDetay -> VerdigiDersler, farklı alanlarla) — isim çakışmasını
    // önlemek için bu sınıf NotGirisDersViewModel adıyla açıldı.
    public class NotGirisDersViewModel
    {
        public int DersID { get; set; }

        [Display(Name = nameof(UiAnnotations.CourseCode2), ResourceType = typeof(UiAnnotations))]
        public string DersKodu { get; set; }

        [Display(Name = nameof(UiAnnotations.CourseName), ResourceType = typeof(UiAnnotations))]
        public string DersAd { get; set; }

        [Display(Name = nameof(UiAnnotations.Credits2), ResourceType = typeof(UiAnnotations))]
        public int Kredi { get; set; }

        [Display(Name = nameof(UiAnnotations.Year9), ResourceType = typeof(UiAnnotations))]
        public byte? Sinif { get; set; }

        public int DonemID { get; set; }

        [Display(Name = nameof(UiAnnotations.Term), ResourceType = typeof(UiAnnotations))]
        public string DonemAd { get; set; }

        [Display(Name = nameof(UiAnnotations.Department), ResourceType = typeof(UiAnnotations))]
        public string BolumAd { get; set; }

        [Display(Name = nameof(UiAnnotations.ApprovedStudents2), ResourceType = typeof(UiAnnotations))]
        public int OnayliOgrenciSayisi { get; set; }

        [Display(Name = nameof(UiAnnotations.DefinedAssessments), ResourceType = typeof(UiAnnotations))]
        public int TanimliSinavSayisi { get; set; }

        [Display(Name = nameof(UiAnnotations.TotalWeight2), ResourceType = typeof(UiAnnotations))]
        public int AgirlikToplami { get; set; }

        // AgirlikToplami == Sabitler.SINAV_AGIRLIK_TOPLAMI (100)
        public bool BilesenlerHazirMi { get; set; }

        // FXB3.5 — Sınav bileşenlerinin okunabilir dağılımı (Örn: "Vize %40, Final %60").
        // Hiç aktif bileşen yoksa null.
        [Display(Name = nameof(UiAnnotations.Assessment2), ResourceType = typeof(UiAnnotations))]
        public string BilesenOzeti { get; set; }

        // Bu dersin TÜM onaylı öğrencilerinin DersNotSonuclari.IsSealed değeri true mu.
        public bool MuhurluMu { get; set; }

        public bool NotGirisiAcikMi { get; set; }

        // "Bileşen tanımlanmamış" / "Not girişi açık" / "Mühürlü" / "Not giriş dönemi dışında"
        public string DurumEtiketi { get; set; }

        // FXB — Admin Not Yönetimi ekranı (AdminNot/Index) için salt-gösterim alanları.
        // Hiçbir iş kuralı buna dayanmaz; NotGirisi akışını (öğretmen ekranı) etkilemez.
        [Display(Name = nameof(UiAnnotations.Instructor), ResourceType = typeof(UiAnnotations))]
        public string OgretmenAdSoyad { get; set; }

        [Display(Name = nameof(UiAnnotations.SealDate3), ResourceType = typeof(UiAnnotations))]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm}")]
        public DateTime? MuhurTarihi { get; set; }

        [Display(Name = nameof(UiAnnotations.SealedBy2), ResourceType = typeof(UiAnnotations))]
        public string MuhurleyenAdSoyad { get; set; }
    }
}
