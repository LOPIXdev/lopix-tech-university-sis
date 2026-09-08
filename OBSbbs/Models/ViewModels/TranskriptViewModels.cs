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
        [Display(Name = "Sınav")]
        public string SinavTipiAd { get; set; }

        [Display(Name = "Ağırlık (%)")]
        public byte AgirlikYuzdesi { get; set; }

        // Not girilmemiş sınavda null kalır; 0 ile karıştırılmaz.
        [Display(Name = "Puan")]
        public decimal? Puan { get; set; }
    }

    public class NotSatiriViewModel
    {
        public int SecimID { get; set; }

        [Display(Name = "Ders Kodu")]
        public string DersKodu { get; set; }

        [Display(Name = "Ders Adı")]
        public string DersAd { get; set; }

        [Display(Name = "Kredi")]
        public int Kredi { get; set; }

        [Display(Name = "AKTS")]
        public int Akts { get; set; }

        public int DonemID { get; set; }

        [Display(Name = "Dönem")]
        public string DonemAd { get; set; }

        [Display(Name = "Akademik Yıl")]
        public string AkademikYil { get; set; }

        [Display(Name = "Ham Başarı Notu")]
        public decimal? HamBasariNotu { get; set; }

        [Display(Name = "Harf")]
        public string Harf { get; set; }

        [Display(Name = "Katsayı")]
        public decimal? Katsayi { get; set; }

        // Koşullu geçme nedeniyle null kalabilir (henüz hesaplanmamış).
        [Display(Name = "Başarılı")]
        public bool? BasariliMi { get; set; }

        [Display(Name = "GNO'ya Katılır")]
        public bool GnoyaKatildi { get; set; }

        // Bu ders sonraki bir dönemde tekrar alınmıştır → ekranda soluk/üzeri çizili gösterilir.
        [Display(Name = "Tekrar Edildi")]
        public bool TekrarEdildi { get; set; }

        [Display(Name = "Mühür Tarihi")]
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

        [Display(Name = "Dönem")]
        public string DonemAd { get; set; }

        [Display(Name = "Akademik Yıl")]
        public string AkademikYil { get; set; }

        public bool AktifDonemMi { get; set; }

        public List<NotSatiriViewModel> Dersler { get; set; }

        [Display(Name = "ANO")]
        public decimal? Ano { get; set; }

        [Display(Name = "GNO")]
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
        [Display(Name = "Öğrenci No")]
        public string OgrenciNo { get; set; }

        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; }

        [Display(Name = "Bölüm")]
        public string BolumAd { get; set; }

        [Display(Name = "Fakülte")]
        public string FakulteAd { get; set; }

        [Display(Name = "Sınıf")]
        public byte Sinif { get; set; }

        [Display(Name = "Kayıt Yılı")]
        public int KayitYili { get; set; }

        [Display(Name = "Danışman")]
        public string DanismanAdSoyad { get; set; }

        // FXF — danışmanın öğretim görevlisi kaydına (AdminOgretmen/Detay) link için.
        // Öğrencinin danışmanı yoksa null.
        public int? DanismanOgretmenID { get; set; }

        public List<DonemNotlariViewModel> Donemler { get; set; }

        [Display(Name = "Güncel GNO")]
        public decimal? GuncelGno { get; set; }

        public int ToplamKazanilanKredi { get; set; }
        public int ToplamKazanilanAkts { get; set; }

        public int ToplamDersSayisi { get; set; }
        public int BasariliDersSayisi { get; set; }
        public int BasarisizDersSayisi { get; set; }

        // Harf -> adet. Tekrar edilen (eski) denemeler HARİÇ.
        public Dictionary<string, int> HarfDagilimi { get; set; }

        [Display(Name = "Son Güncelleme")]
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
        [Display(Name = "Dönem")]
        public string DonemAd { get; set; }

        [Display(Name = "Akademik Yıl")]
        public string AkademikYil { get; set; }

        // Hesaplanmamış dönemlerde null KALIR; 0'a çevrilmez (grafik bu noktayı atlar).
        public decimal? Ano { get; set; }
        public decimal? Gno { get; set; }

        public int Sira { get; set; }
    }
}
