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

        [Display(Name = "Ders Kodu")]
        public string DersKodu { get; set; }

        [Display(Name = "Ders Adı")]
        public string DersAd { get; set; }

        [Display(Name = "Kredi")]
        public int Kredi { get; set; }

        [Display(Name = "Sınıf")]
        public byte? Sinif { get; set; }

        public int DonemID { get; set; }

        [Display(Name = "Dönem")]
        public string DonemAd { get; set; }

        [Display(Name = "Bölüm")]
        public string BolumAd { get; set; }

        [Display(Name = "Onaylı Öğrenci")]
        public int OnayliOgrenciSayisi { get; set; }

        [Display(Name = "Tanımlı Sınav")]
        public int TanimliSinavSayisi { get; set; }

        [Display(Name = "Ağırlık Toplamı (%)")]
        public int AgirlikToplami { get; set; }

        // AgirlikToplami == Sabitler.SINAV_AGIRLIK_TOPLAMI (100)
        public bool BilesenlerHazirMi { get; set; }

        // FXB3.5 — Sınav bileşenlerinin okunabilir dağılımı (Örn: "Vize %40, Final %60").
        // Hiç aktif bileşen yoksa null.
        [Display(Name = "Değerlendirme")]
        public string BilesenOzeti { get; set; }

        // Bu dersin TÜM onaylı öğrencilerinin DersNotSonuclari.IsSealed değeri true mu.
        public bool MuhurluMu { get; set; }

        public bool NotGirisiAcikMi { get; set; }

        // "Bileşen tanımlanmamış" / "Not girişi açık" / "Mühürlü" / "Not giriş dönemi dışında"
        public string DurumEtiketi { get; set; }

        // FXB — Admin Not Yönetimi ekranı (AdminNot/Index) için salt-gösterim alanları.
        // Hiçbir iş kuralı buna dayanmaz; NotGirisi akışını (öğretmen ekranı) etkilemez.
        [Display(Name = "Öğretim Görevlisi")]
        public string OgretmenAdSoyad { get; set; }

        [Display(Name = "Mühür Tarihi")]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm}")]
        public DateTime? MuhurTarihi { get; set; }

        [Display(Name = "Mühürleyen")]
        public string MuhurleyenAdSoyad { get; set; }
    }
}
