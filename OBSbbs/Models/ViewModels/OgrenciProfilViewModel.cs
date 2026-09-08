using System.Collections.Generic;

namespace OBSbbs.Models.ViewModels
{
    // FXB — Öğrencinin kendi profil / danışman ekranlarının salt-okunur modeli.
    // Yeni hesaplama yapmaz; Ogrenciler + Kullanicilar + Bolumler + Ogretmenler
    // navigasyonlarını okur.
    public class OgrenciProfilViewModel
    {
        // --- Öğrenci ---
        public string OgrenciNo { get; set; }
        public string AdSoyad { get; set; }
        public string Eposta { get; set; }
        public string BolumAd { get; set; }
        public int KayitYili { get; set; }
        public byte Sinif { get; set; }
        public bool AktifMi { get; set; }

        // --- Danışman ---
        public bool DanismanAtanmisMi { get; set; }
        public string DanismanUnvan { get; set; }
        public string DanismanUnvanAdSoyad { get; set; }
        public string DanismanEposta { get; set; }
        public string DanismanBolumAd { get; set; }

        // --------------------------------------------------------
        // FXF: Öğrenci Portalı — Profil ekranının akademik bölümü.
        // Controller salt-okunur servislerden (Transkript / Mezuniyet /
        // DersSecim / DersGecmisi) projeksiyonla doldurur. GetirProfil bu
        // alanları DOLDURMAZ (Danışmanım ekranı da aynı modeli kullanır).
        // --------------------------------------------------------
        public string FakulteAd { get; set; }
        public bool AkademikVeriVar { get; set; }   // en az bir mühürlü not var mı

        // Aktif dönem
        public string AktifDonemAd { get; set; }
        public bool SecimPenceresiAcikMi { get; set; }

        // KPI beslemeleri
        public decimal? GuncelGno { get; set; }
        public int AktifDonemKredi { get; set; }
        public int KrediLimiti { get; set; }
        public int KazanilanAkts { get; set; }
        public int HedefAkts { get; set; }
        public int BasariliDersSayisi { get; set; }
        public int BasarisizDersSayisi { get; set; }
        public int ToplamDersSayisi { get; set; }
        public int TakipDersSayisi { get; set; }        // başarısız + şartlı (DC/DD)
        public string SecimDurumMetni { get; set; }
        public string SecimDurumTonu { get; set; }      // "iyi" | "notr" | "uyari"

        // Grafik A — dönemsel ANO/GNO trendi
        public List<OgrenciGnoNoktaViewModel> GnoTrend { get; set; } = new List<OgrenciGnoNoktaViewModel>();

        // Grafik B — harf notu başarı dağılımı
        public int HarfBasariliAdet { get; set; }
        public int HarfSartliAdet { get; set; }
        public int HarfBasarisizAdet { get; set; }

        // Sekme 1 — bu dönem alınan dersler
        public List<SecilenDersDetayViewModel> BuDonemDersler { get; set; } = new List<SecilenDersDetayViewModel>();

        // Sekme 2 — mezuniyet şartları
        public List<MezuniyetKriteri> MezuniyetKriterleri { get; set; } = new List<MezuniyetKriteri>();
        public bool MezunOlabilirMi { get; set; }
        public bool MezuniyetDenetlenemeyenVar { get; set; }
        public string MezuniyetGenelDurum { get; set; }

        // Sekme 3 — takip edilmesi gereken dersler
        public List<DersDurumuViewModel> TakipDersleri { get; set; } = new List<DersDurumuViewModel>();
    }

    // "Danışmanım" ekranı: profil + danışmanın öğrenci seçimlerine verdiği kararlar.
    public class DanismanimViewModel
    {
        public OgrenciProfilViewModel Profil { get; set; } = new OgrenciProfilViewModel();
        public KararGecmisiViewModel KararGecmisi { get; set; } = new KararGecmisiViewModel();
    }
}
