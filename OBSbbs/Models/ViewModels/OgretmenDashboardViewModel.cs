using System;
using System.Collections.Generic;

namespace OBSbbs.Models.ViewModels
{
    // 6.1.1: Dashboard Özet Kartları
    public class OgretmenDashboardViewModel
    {
        public int ToplamDanisanSayisi { get; set; }
        public int OnayBekleyenSecimSayisi { get; set; }
        public int OnaylananSecimSayisi { get; set; }
        public int ReddedilenSecimSayisi { get; set; }
    }

    // 6.1.3: Liste A (Dersimi Seçen Öğrenciler)
    public class DersimiSecenOgrenciViewModel
    {
        public string DersKoduVeAd { get; set; }
        public string OgrenciNo { get; set; }
        public string AdSoyad { get; set; }
        public string Bolum { get; set; }
        public DateTime SecimTarihi { get; set; }
        public string DurumMetni { get; set; }
        public string DurumCss { get; set; }
    }
}