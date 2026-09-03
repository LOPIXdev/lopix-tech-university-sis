using System;
using System.Collections.Generic;

namespace OBSbbs.Models.ViewModels
{
    // Sayfanın genel verilerini tutan ana model (5.4.4 Alt Toplamlar için)
    public class SecilenDerslerViewModel
    {
        public string DonemBilgisi { get; set; }
        public bool SecimAcikMi { get; set; } // Ders bırakma butonlarını kitlemek için
        public int ToplamKredi { get; set; }
        public int ToplamDersSayisi { get; set; }

        // FXB7.5 — Öğrencinin GNO kademesine göre hesaplanmış nihai kredi limiti
        // (Services/KrediLimitiServisi.GetirOgrenciLimiti(...).EtkinLimit).
        // DersSecimViewModel.EtkinLimit ile AYNI alan/kaynak (Sec.cshtml, FXB7.3).
        public int EtkinLimit { get; set; }
        public List<SecilenDersDetayViewModel> Dersler { get; set; } = new List<SecilenDersDetayViewModel>();
    }

    // Tablodaki her bir satırı (5.4.1, 5.4.2, 5.4.3) temsil eden model
    public class SecilenDersDetayViewModel
    {
        public int SecimID { get; set; }
        public string DersKodu { get; set; }
        public string DersAd { get; set; }
        public string OgretmenAd { get; set; }
        public int Kredi { get; set; }
        public string GunSaatBilgisi { get; set; }
        public DateTime SecimTarihi { get; set; }

        public byte DurumID { get; set; }
        public string DurumMetni { get; set; }
        public string RedNedeni { get; set; }

        // Sadece "Bekliyor" durumundaysa ve seçim açıksa True olur (5.4.5.1 Kuralı)
        public bool BirakilabilirMi { get; set; }

        // FXB8.3 — Sec.cshtml'deki AlttanDersMi/OncekiHarf/TekrarAciklama ile aynı
        // kaynaktan (DersGecmisiServisi.DersDurumu) doldurulur; sadece rozet göstermek
        // içindir, bırakma/onay akışını etkilemez.
        public bool AlttanDersMi { get; set; }
        public string OncekiHarf { get; set; }
        public string TekrarAciklama { get; set; }
    }
}