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

        // --------------------------------------------------------
        // FXF: Öğretim Görevlisi Ana Dashboard (SaaS) yeniden tasarımı.
        // GetirDashboard (dönem tarihleri) + Controller'ın GetirDetay çağrısı
        // (kimlik / ders yükü / program / danışan detay) salt-okunur projeksiyonla
        // doldurur. Yeni hesaplama veya DB yazımı YOK. EDMX'e dokunulmadı.
        // --------------------------------------------------------
        public string UnvanAdSoyad { get; set; }
        public string BolumAd { get; set; }
        public string FakulteAd { get; set; }
        public string SicilNo { get; set; }
        public string AktifDonemAd { get; set; }
        public bool AktifDonemVarMi { get; set; }

        public int AktifDersSayisi { get; set; }
        public int HaftalikKredi { get; set; }
        public int ToplamUlasilanOgrenci { get; set; }
        public int ToplamOnayliSecim { get; set; }        // öğretmenin DERSLERİNDEKİ onaylı seçim
        public int MuhurlenmisNotSayisi { get; set; }      // bu onaylı seçimlerden notu mühürlenmiş olanlar
        public int ToplamKontenjan { get; set; }
        public int DoluKontenjanToplam { get; set; }

        public DateTime? DonemBaslangicTarihi { get; set; }
        public DateTime? DonemBitisTarihi { get; set; }
        public DateTime? SecimBaslangicTarihi { get; set; }
        public DateTime? SecimBitisTarihi { get; set; }
        public DateTime? NotGirisBaslangicTarihi { get; set; }
        public DateTime? NotGirisBitisTarihi { get; set; }

        // Öğretmenin bu dönemki ders günleri (1=Pzt .. 7=Paz) — mini takvim işareti.
        public List<int> HaftalikDersGunleri { get; set; } = new List<int>();

        // Grafik + Liste B (danışanlarım) sekmesi.
        public List<OgretmenDersViewModel> VerdigiDersler { get; set; } = new List<OgretmenDersViewModel>();
        public List<OgretmenDanisanOgrenciViewModel> DanisanOgrenciler { get; set; } = new List<OgretmenDanisanOgrenciViewModel>();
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