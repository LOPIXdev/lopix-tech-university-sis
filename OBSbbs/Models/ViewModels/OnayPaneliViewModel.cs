using System;
using System.Collections.Generic;

namespace OBSbbs.Models.ViewModels
{
    // 6.3.2: Üst Bilgi Paneli Modeli
    public class OnayPaneliViewModel
    {
        public int OgrenciID { get; set; }
        public string OgrenciNo { get; set; }
        public string AdSoyad { get; set; }
        public string BolumAd { get; set; }
        public short? Sinif { get; set; }
        public string DanismanAdSoyad { get; set; }

        public string AktifDonem { get; set; }
        public int ToplamKredi { get; set; }
        public int ToplamDersSayisi { get; set; }

        // FXB7.4 — Danışman/admin, öğrencinin neden az/çok ders alabildiğini görebilsin diye.
        public KrediLimitiViewModel KrediLimiti { get; set; }

        public List<OnayBekleyenDersViewModel> Dersler { get; set; } = new List<OnayBekleyenDersViewModel>();
    }

    // 6.3.3: Seçim Tablosu Satır Modeli
    public class OnayBekleyenDersViewModel
    {
        public int SecimID { get; set; }
        public string DersKodu { get; set; }
        public string DersAd { get; set; }
        public int Kredi { get; set; }
        public string GunSaatBilgisi { get; set; }
        public DateTime SecimTarihi { get; set; }

        public byte DurumID { get; set; }
        public string DurumMetni { get; set; }
        public string DurumCss { get; set; }
        public string RedNedeni { get; set; }
    }
}