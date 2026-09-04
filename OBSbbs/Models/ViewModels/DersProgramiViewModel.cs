using System;
using System.Collections.Generic;

namespace OBSbbs.Models.ViewModels
{
    // FXB — Öğrenci/öğretim görevlisi haftalık ders programı ekranının modeli.
    // Salt görüntülemedir; hiçbir iş kuralı taşımaz.

    public class ProgramHucresi
    {
        public int DersID { get; set; }
        public string DersKodu { get; set; }
        public string DersAd { get; set; }
        public string OgretmenAdSoyad { get; set; }
        public string Derslik { get; set; }
        public TimeSpan Baslangic { get; set; }
        public TimeSpan Bitis { get; set; }
        public byte Gun { get; set; }

        // DersSaatleri tablosunda SaatSirasi kolonu YOKTUR. Bu alan servis
        // içinde, günün benzersiz başlangıç saatleri sıralanıp 0..n index
        // atanarak DOLDURULUR (tablo satır gruplaması için).
        public int SaatSirasi { get; set; }

        public byte DurumID { get; set; }
        public string DurumAd { get; set; }

        // Ders koduna göre DETERMİNİSTİK üretilen sabit renk (sayfa yenilense de değişmez).
        public string RenkKodu { get; set; }

        // Özet (toplam kredi) hesaplanabilmesi için taşınır; ders başına aynıdır.
        public int Kredi { get; set; }

        // Öğretim görevlisi/admin programında hücrede gösterilen onaylı öğrenci
        // sayısı. Öğrenci programında kullanılmaz (0 kalır).
        public int OgrenciSayisi { get; set; }
    }

    public class DersProgramiViewModel
    {
        public DersProgramiViewModel()
        {
            Hucreler = new List<ProgramHucresi>();
            GunAdlari = new List<string>();
        }

        public int DonemID { get; set; }
        public string DonemAd { get; set; }

        public List<ProgramHucresi> Hucreler { get; set; }

        // GunTipi enum'ından üretilir: Pazartesi–Cuma her zaman, Cumartesi/Pazar
        // yalnızca o günde ders varsa.
        public List<string> GunAdlari { get; set; }

        public TimeSpan EnErkenSaat { get; set; }
        public TimeSpan EnGecSaat { get; set; }

        public bool BosMu { get; set; }
        public int ToplamDersSaati { get; set; }

        // Özet bloğu için (spec'teki alanlara ek): benzersiz derslerin kredi toplamı.
        public int ToplamKredi { get; set; }
    }
}
