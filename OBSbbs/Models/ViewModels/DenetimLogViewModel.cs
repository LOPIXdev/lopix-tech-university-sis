using System;
using System.Collections.Generic;

namespace OBSbbs.Models.ViewModels
{
    // FXB 8.3: Sistem Kayıtları (Denetim Logu) - salt okunur görüntüleme modelleri.
    // IslemLoglari tablosunun yapısına DOKUNULMAZ; bu sınıflar yalnızca sunum içindir.
    public class DenetimLogSatirViewModel
    {
        public int LogID { get; set; }
        public DateTime IslemTarihi { get; set; }
        public string KullaniciAdSoyad { get; set; }
        public int? KullaniciID { get; set; }
        public string IslemTipi { get; set; }
        public string TabloAdi { get; set; }
        public int? KayitID { get; set; }
        public string Aciklama { get; set; }
        public string EskiDeger { get; set; }
        public string YeniDeger { get; set; }

        // Eski/Yeni değer alanlarından en az biri doluysa "Detay" gösterilir.
        public bool DegerDegisimiVarMi
        {
            get { return !string.IsNullOrWhiteSpace(EskiDeger) || !string.IsNullOrWhiteSpace(YeniDeger); }
        }
    }

    public class DenetimLogListeViewModel
    {
        public DenetimLogListeViewModel()
        {
            Kayitlar = new List<DenetimLogSatirViewModel>();
            IslemTipleri = new List<string>();
        }

        public List<DenetimLogSatirViewModel> Kayitlar { get; set; }

        public int ToplamKayit { get; set; }
        public int Sayfa { get; set; }
        public int SayfaBoyutu { get; set; }
        public int ToplamSayfa { get; set; }

        // Aktif filtre değerlerini forma ve sayfalama linklerine geri taşır.
        public string FiltreIslemTipi { get; set; }
        public int? FiltreKullaniciId { get; set; }
        public string FiltreTabloAdi { get; set; }
        public DateTime? FiltreBaslangic { get; set; }
        public DateTime? FiltreBitis { get; set; }
        public string FiltreArama { get; set; }

        // Filtre dropdown'ı için kullanılabilir işlem tipleri (Enums.cs'ten üretilir).
        public List<string> IslemTipleri { get; set; }
    }
}
