using System;
using System.Collections.Generic;

namespace OBSbbs.Models.ViewModels
{
    public class AdminDashboardViewModel
    {
        // 4.1.1 İstatistik Sayaçları
        public int ToplamAktifOgrenci { get; set; }
        public int ToplamAktifOgretmen { get; set; }
        public int ToplamAktifDers { get; set; }
        public int OnayBekleyenSecimSayisi { get; set; }

        // 5. KPI: Sistemdeki toplam sınav sayısı
        public int ToplamSinavSayisi { get; set; }

        // 4.1.2 Aktif Dönem ve Seçim Durumu
        public bool AktifDonemVarMi { get; set; }
        public string AktifDonemAdi { get; set; }
        public bool DersSecimiAcikMi { get; set; }
        public DateTime? SecimBaslangicTarihi { get; set; }
        public DateTime? SecimBitisTarihi { get; set; }

        // 4.1.3 Onay Bekleyen Son Seçimler (Özet Liste)
        public List<BekleyenSecimOzetViewModel> BekleyenSecimler { get; set; } = new List<BekleyenSecimOzetViewModel>();

        // Grafik 1: Fakülte bazında aktif öğrenci yoğunluğu (Bar Chart)
        public List<FakulteOgrenciDagilimViewModel> FakulteOgrenciDagilimi { get; set; } = new List<FakulteOgrenciDagilimViewModel>();

        // Grafik 2: Aktif dönemdeki ders seçimi onay durumu dağılımı (Doughnut Chart)
        // OnayBekleyenSecimSayisi yukarıda mevcut alanı korunarak bu grup için de kullanılır.
        public int OnaylananSecimSayisi { get; set; }
        public int ReddedilenSecimSayisi { get; set; }

        // Alt Panel: Son 10 sistem işlemi (IslemLoglari)
        public List<SistemLogOzetViewModel> SonSistemLoglari { get; set; } = new List<SistemLogOzetViewModel>();
    }

    public class BekleyenSecimOzetViewModel
    {
        public int SecimID { get; set; }
        public int OgrenciID { get; set; }
        public string OgrenciNo { get; set; }
        public string OgrenciAdSoyad { get; set; }
        public string BolumAd { get; set; }
        public string DersKodu { get; set; }
        public string DersAd { get; set; }
        public DateTime SecimTarihi { get; set; }
    }

    public class FakulteOgrenciDagilimViewModel
    {
        public string FakulteAd { get; set; }
        public int OgrenciSayisi { get; set; }
    }

    public class SistemLogOzetViewModel
    {
        public int LogID { get; set; }
        public DateTime IslemTarihi { get; set; }
        public string KullaniciAdSoyad { get; set; }
        public string IslemTipi { get; set; }
        public string ModulTabloAdi { get; set; }
        public string Aciklama { get; set; }
    }
}
