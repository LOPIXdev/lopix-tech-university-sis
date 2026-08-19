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

        // 4.1.2 Aktif Dönem ve Seçim Durumu
        public bool AktifDonemVarMi { get; set; }
        public string AktifDonemAdi { get; set; }
        public bool DersSecimiAcikMi { get; set; }
        public DateTime? SecimBaslangicTarihi { get; set; }
        public DateTime? SecimBitisTarihi { get; set; }

        // 4.1.3 Onay Bekleyen Son Seçimler (Özet Liste)
        public List<BekleyenSecimOzetViewModel> BekleyenSecimler { get; set; } = new List<BekleyenSecimOzetViewModel>();
    }

    public class BekleyenSecimOzetViewModel
    {
        public int SecimID { get; set; }
        public string OgrenciNo { get; set; }
        public string OgrenciAdSoyad { get; set; }
        public string BolumAd { get; set; }
        public string DersKodu { get; set; }
        public string DersAd { get; set; }
        public DateTime SecimTarihi { get; set; }
    }
}