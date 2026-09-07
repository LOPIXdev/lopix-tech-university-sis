using System;
using System.Collections.Generic;

namespace OBSbbs.Models.ViewModels
{
    // FXB — Danışmanın KENDİ verdiği onay/red kararlarının salt-okunur listesi.
    // Yeni hesaplama yapmaz; DersSecimleri üzerindeki OnaylayanKullaniciID /
    // OnayTarihi / RedNedeni alanlarını okur.
    public class KararGecmisiViewModel
    {
        public List<KararSatiriViewModel> Kararlar { get; set; } = new List<KararSatiriViewModel>();

        public int ToplamOnay { get; set; }
        public int ToplamRed { get; set; }
    }

    public class KararSatiriViewModel
    {
        public int SecimID { get; set; }
        public string OgrenciNo { get; set; }
        public string OgrenciAdSoyad { get; set; }
        public string DersKodu { get; set; }
        public string DersAd { get; set; }
        public int Kredi { get; set; }
        public string DonemAd { get; set; }
        public DateTime? KararTarihi { get; set; }

        public byte DurumID { get; set; }
        public string DurumMetni { get; set; }
        public string DurumCss { get; set; }
        public string RedNedeni { get; set; }

        // Öğrenci-tarafı "Danışmanım" görünümünde doldurulur: kararı veren
        // danışman/yönetici adı. Danışman-tarafı "Karar Geçmişim"de null kalır.
        public string KararVeren { get; set; }
    }
}
