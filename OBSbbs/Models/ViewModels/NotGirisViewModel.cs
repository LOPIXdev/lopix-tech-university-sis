using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace OBSbbs.Models.ViewModels
{
    // FXB3.4 — Not giriş ekranının gösterim ve POST modelleri.
    // Bu fazda YALNIZCA ham puan (Notlar tablosu) taşınır; harf notu / ham başarı / GNO alanı YOKTUR.

    // Ekrandaki bir satır: bir öğrencinin bu dersteki tüm bileşen puanları.
    public class NotGirisSatirViewModel
    {
        public NotGirisSatirViewModel()
        {
            Puanlar = new Dictionary<int, decimal?>();
        }

        public int SecimID { get; set; }
        public int OgrenciID { get; set; }

        [Display(Name = nameof(UiAnnotations.StudentNo), ResourceType = typeof(UiAnnotations))]
        public string OgrenciNo { get; set; }

        [Display(Name = nameof(UiAnnotations.FullName2), ResourceType = typeof(UiAnnotations))]
        public string AdSoyad { get; set; }

        [Display(Name = nameof(UiAnnotations.Year9), ResourceType = typeof(UiAnnotations))]
        public byte Sinif { get; set; }

        // SinavID -> Puan. Değer null ise "girilmedi" demektir; 0 ile karıştırılmamalıdır.
        public Dictionary<int, decimal?> Puanlar { get; set; }

        // Bu öğrencinin bu dersteki DersNotSonuclari.IsSealed değeri. Salt okunur bilgi (bu fazda yazılmaz).
        public bool MuhurluMu { get; set; }
    }

    // Ekranın tamamı.
    public class NotGirisViewModel
    {
        public NotGirisViewModel()
        {
            Sinavlar = new List<DersSinavViewModel>();
            Satirlar = new List<NotGirisSatirViewModel>();
        }

        public int DersID { get; set; }

        [Display(Name = nameof(UiAnnotations.CourseCode2), ResourceType = typeof(UiAnnotations))]
        public string DersKodu { get; set; }

        [Display(Name = nameof(UiAnnotations.CourseName), ResourceType = typeof(UiAnnotations))]
        public string DersAd { get; set; }

        public int DonemID { get; set; }

        [Display(Name = nameof(UiAnnotations.Term), ResourceType = typeof(UiAnnotations))]
        public string DonemAd { get; set; }

        // Dersin tanımlı değerlendirme bileşenleri (sütun başlıkları).
        public List<DersSinavViewModel> Sinavlar { get; set; }

        // Öğrenci satırları.
        public List<NotGirisSatirViewModel> Satirlar { get; set; }

        [Display(Name = nameof(UiAnnotations.TotalWeight2), ResourceType = typeof(UiAnnotations))]
        public int AgirlikToplami { get; set; }

        // Ağırlık toplamı Sabitler.SINAV_AGIRLIK_TOPLAMI (100) ile eşit mi.
        public bool AgirliklarGecerliMi { get; set; }

        // false ise ekran salt-okunur gösterilir; sebebi KapanmaMesaji'ndadır.
        public bool NotGirisiAcikMi { get; set; }

        public string KapanmaMesaji { get; set; }

        // Donemler.KapatildiMi — dönem mührü. Admin dahil kimse baypas edemez.
        public bool DonemMuhurlu { get; set; }

        // FXB4.8 — Dersin TÜM onaylı satırları mühürlüyse true (mühür kısmi olamaz, bkz. DersiMuhurle).
        // Salt gösterim amaçlıdır; hiçbir iş kuralı buna dayanmaz.
        [Display(Name = nameof(UiAnnotations.Sealed), ResourceType = typeof(UiAnnotations))]
        public bool DersMuhurluMu { get; set; }

        [Display(Name = nameof(UiAnnotations.SealDate3), ResourceType = typeof(UiAnnotations))]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm}")]
        public DateTime? MuhurTarihi { get; set; }

        [Display(Name = nameof(UiAnnotations.SealedBy2), ResourceType = typeof(UiAnnotations))]
        public string MuhurleyenAdSoyad { get; set; }

        [Display(Name = nameof(UiAnnotations.GradeEntryStart), ResourceType = typeof(UiAnnotations))]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm}")]
        public DateTime? NotGirisBaslangicTarihi { get; set; }

        [Display(Name = nameof(UiAnnotations.GradeEntryEnd), ResourceType = typeof(UiAnnotations))]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm}")]
        public DateTime? NotGirisBitisTarihi { get; set; }
    }

    // İstemciden POST ile gelen tek hücre. SecimID/SinavID sunucuda yeniden doğrulanır, güvenilmez.
    [System.Web.Mvc.ModelBinder(typeof(OBSbbs.Helpers.GradeScoreBinder))]
    public class NotKayitSatiri
    {
        public int SecimID { get; set; }
        public int SinavID { get; set; }

        [Range(0, 100, ErrorMessageResourceName = nameof(UiAnnotations.ScoreMustBeBetween0And100), ErrorMessageResourceType = typeof(UiAnnotations))]
        public decimal? Puan { get; set; }
    }
}
