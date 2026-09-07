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
    }

    // "Danışmanım" ekranı: profil + danışmanın öğrenci seçimlerine verdiği kararlar.
    public class DanismanimViewModel
    {
        public OgrenciProfilViewModel Profil { get; set; } = new OgrenciProfilViewModel();
        public KararGecmisiViewModel KararGecmisi { get; set; } = new KararGecmisiViewModel();
    }
}
