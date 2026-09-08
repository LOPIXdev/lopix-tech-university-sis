using System;
using System.Collections.Generic;

namespace OBSbbs.Models.ViewModels
{
    public class OgrenciDashboardViewModel
    {
        // --- 5.1.1 Karşılama Bilgileri ---
        public string AdSoyad { get; set; }
        public string OgrenciNo { get; set; }
        public string BolumAd { get; set; }
        public byte Sinif { get; set; }

        // --- 5.1.2 Danışman Bilgi Kartı ---
        public string DanismanUnvanAdSoyad { get; set; }
        public string DanismanEposta { get; set; }

        // --- 5.1.3 & 5.1.5 Aktif Dönem ve Pencere Durumu ---
        public bool AktifDonemVarMi { get; set; }
        public string AktifDonemAd { get; set; }
        public bool SecimPenceresiAcikMi { get; set; }
        public string KalanSureMesaji { get; set; }

        // --- 5.1.4 Özet Kartları (İstatistikler) ---
        public int SecilenDersSayisi { get; set; }
        public int ToplamKredi { get; set; } // Max 30 sınırını View'da progress bar için kullanacağız
        public int OnayBekleyenSayisi { get; set; }
        public int OnaylananSayisi { get; set; }
        public int ReddedilenSayisi { get; set; }

        // --- Akademik Durum Kartı (FXB — Notlarım ekranı) ---
        // GnoServisi.GetirAkademikDurum'dan doldurulur. Null ise "henüz not yok" demektir,
        // 0 İLE KARIŞTIRILMAZ — ekran "—" gösterir.
        public decimal? GuncelGno { get; set; }
        public int ToplamKazanilanAkts { get; set; }

        // FXB7.4 — Öğrencinin GNO kademesine göre hesaplanmış kredi limiti.
        // GuncelGno ile AYNI desende (Controller ek okumayla doldurur), kayıt yoksa null kalır.
        public KrediLimitiViewModel KrediLimiti { get; set; }

        // FXB8.4 — DersGecmisiServisi.GetirGecmisKendi ile AYNI desende (Controller
        // ek okumayla doldurur). Alttan dersi yoksa 0 kalır; ekran satırı gizler.
        public int AlttanDersSayisi { get; set; }
        public int AlttanDersKredi { get; set; }

        // --------------------------------------------------------
        // FXF: Öğrenci Ana Dashboard (SaaS) yeniden tasarımı.
        // Servis + Controller salt-okunur projeksiyonla doldurur; yeni hesaplama
        // veya DB yazımı YOK. EDMX'e dokunulmadı.
        // --------------------------------------------------------
        public int KayitYili { get; set; }
        public string FakulteAd { get; set; }
        public bool AkademikVeriVar { get; set; }
        public int KazanilanKredi { get; set; }

        // Aktif dönemin tarih alanları (mini takvim + "Önemli Tarihler" widget'ı).
        public DateTime? DonemBaslangicTarihi { get; set; }
        public DateTime? DonemBitisTarihi { get; set; }
        public DateTime? SecimBaslangicTarihi { get; set; }
        public DateTime? SecimBitisTarihi { get; set; }
        public DateTime? NotGirisBaslangicTarihi { get; set; }
        public DateTime? NotGirisBitisTarihi { get; set; }

        // Öğrencinin bu dönemki ders günleri (1=Pzt .. 7=Paz) — mini takvimde işaret.
        public List<int> HaftalikDersGunleri { get; set; } = new List<int>();

        // Grafik — dönemsel ANO/GNO trendi.
        public List<OgrenciGnoNoktaViewModel> GnoTrend { get; set; } = new List<OgrenciGnoNoktaViewModel>();

        // Aktif dönem seçilen dersler (kod/ad/öğretmen/kredi/gün-saat/durum).
        public List<SecilenDersDetayViewModel> BuDonemDersler { get; set; } = new List<SecilenDersDetayViewModel>();
    }
}