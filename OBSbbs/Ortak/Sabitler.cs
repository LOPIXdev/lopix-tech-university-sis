namespace OBSbbs.Ortak
{
    public static class Sabitler
    {
        // 1. İş Kuralları (Business Rules) Sabitleri
        // MAKSIMUM_KREDI, YAZA modülü tarafından çalışma zamanında değiştirilebilmesi için
        // Ortak/Ayarlar.cs -> Ayarlar.MaksimumKredi'ye taşınmıştır. (YAZA Faz 0.3)

        // 2. Session (Oturum) Anahtar İsimleri
        // (SessionHelper içinde de kullanabiliriz, Controller'larda doğrudan da çağırabiliriz)
        public const string SESSION_KULLANICI_ID = "KullaniciID";
        public const string SESSION_ROL_ID = "RolID";
        public const string SESSION_ROL = "Rol";
        public const string SESSION_AD_SOYAD = "AdSoyad";

        // 3. Ortak Sistem Mesajları (TempData ile kullanılacak)
        public const string MESAJ_KAYIT_BASARILI = "İşlem başarıyla gerçekleştirildi.";
        public const string MESAJ_KAYIT_GUNCELLENDI = "Kayıt başarıyla güncellendi.";
        public const string MESAJ_KAYIT_SILINDI = "Kayıt sistemden başarıyla silindi.";

        public const string HATA_BEKLENMEYEN = "İşlem sırasında beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.";
        public const string HATA_YETKISIZ = "Bu işlemi gerçekleştirmek için gerekli yetkiniz bulunmamaktadır.";

        // 4. Öğrenci / Ders Seçimi Özel Mesajları
        // Sayı çalışma zamanında Ayarlar.MaksimumKredi'den üretilir. (YAZA Faz 0.3)
        public static string UYARI_KREDI_ASIMI =>
            $"Seçilen derslerin toplam kredisi maksimum sınırı ({Ayarlar.MaksimumKredi} Kredi) aşamaz!";
        public const string UYARI_DERS_CAKISMA = "Seçtiğiniz derslerin programlarında çakışma bulunmaktadır.";

        public const string SESSION_OGRENCI_ID = "OgrenciID";
        public const string SESSION_OGRETMEN_ID = "OgretmenID";
        public const string SESSION_BOLUM_ID = "BolumID";
        public const string SESSION_DANISMAN_ID = "DanismanID";
        public const string SESSION_AKTIF_DONEM = "AktifDonemID";
    }
}