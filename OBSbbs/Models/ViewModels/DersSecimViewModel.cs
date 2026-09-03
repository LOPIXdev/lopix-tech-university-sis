using System.Collections.Generic;
using OBSbbs.Ortak;

namespace OBSbbs.Models.ViewModels
{
    // 5.3.1 DersSecimViewModel Tasarımı
    public class DersSecimViewModel
    {
        public string DonemBilgisi { get; set; }
        public bool SecimAcikMi { get; set; }
        public string KapanmaMesaji { get; set; }
        public int MevcutToplamKredi { get; set; }

        // FXB7.3 — Öğrencinin GNO kademesine göre hesaplanmış nihai kredi limiti
        // (Services/KrediLimitiServisi.GetirOgrenciLimiti(...).EtkinLimit).
        // Servis tarafından doldurulur; burada bilerek sabit bir hesap YAPILMAZ.
        public int EtkinLimit { get; set; }

        // FXB7.4 — Kademe rozeti/tooltip ve bilgi bantları için tam limit nesnesi
        // (KademeAd, Aciklama, Gno, Duzeltme, TabanLimit vb.). EtkinLimit alanıyla
        // AYNI kaynaktan doldurulur; iki alan bilerek çakışmalı bırakılmıştır çünkü
        // EtkinLimit zaten View/JS'te (KalanKredi, MAKS_KREDI) kullanılıyor.
        public KrediLimitiViewModel KrediLimiti { get; set; }

        // İfade gövdesi (=>) bilinçli olarak korunmuştur: değer her okumada yeniden hesaplanır.
        // FXB7.3: Kaynak artık sabit Ayarlar.MaksimumKredi değil, öğrenciye özel EtkinLimit'tir.
        public int KalanKredi => EtkinLimit - MevcutToplamKredi;

        public List<SecilebilirDersViewModel> SecilebilirDersler { get; set; } = new List<SecilebilirDersViewModel>();
    }

    // 5.3.2 Her ders satırı için gösterilecek veriler
    public class SecilebilirDersViewModel
    {
        public int DersID { get; set; }
        public string DersKodu { get; set; }
        public string DersAd { get; set; }
        public string OgretmenAd { get; set; }
        public int Kredi { get; set; }
        public int Kontenjan { get; set; }
        public int DoluKontenjan { get; set; }

        // Saatleri ekranda yanyana yazmak için (Örn: "Pzt 09:00-11:00, Çar 13:00-15:00")
        public string GunSaatBilgisi { get; set; }

        // 5.3.3.1 & 5.3.3.2 İş Kuralları Durum Bayrakları
        public bool ZatenSecildiMi { get; set; }
        public bool KontenjanDoluMu => DoluKontenjan >= Kontenjan;

        // Arayüzde Checkbox'ın aktif/pasif olmasını belirleyen kural
        public bool SecilebilirMi => !ZatenSecildiMi && !KontenjanDoluMu;

        // FXB8.3 — Alttan ders (daha önce alınmış ama son denemede başarısız) işaretleri.
        // Doldurma kaynağı: DersGecmisiServisi.DersDurumu (Services/DersSecimServisi.
        // GetirSecilebilirDersler). BasariylaTamamlandi==true olan dersler zaten listeye
        // hiç EKLENMEZ; bu yüzden burada ayrı bir "başarıyla tamamlandı" bayrağı YOKTUR.
        public bool AlttanDersMi { get; set; }
        public int DenemeSayisi { get; set; }
        public string OncekiHarf { get; set; }

        // Rozet tooltip'i için hazır Türkçe metin (servis tarafında kurulur).
        public string TekrarAciklama { get; set; }
    }
}