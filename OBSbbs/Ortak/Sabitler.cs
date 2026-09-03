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
        // FXB7.2: Kredi limiti artık öğrencinin GNO kademesine göre değiştiği için bu mesaj
        // ARTIK SAYI İÇERMEZ — sabit bir sayı yazmak sınamalı/üstün başarılı öğrenci için
        // yanıltıcı olurdu. Öğrenciye özel sayılar [BR-06] hata mesajında üretilir
        // (DersSecimServisi Adım 7, KrediLimitiServisi.EtkinLimit).
        // Property olarak KALIYOR: mevcut referanslar (ve olası View kullanımları) kırılmasın.
        public static string UYARI_KREDI_ASIMI =>
            "Seçilen derslerin toplam kredisi kredi limitinizi aşamaz!";
        public const string UYARI_DERS_CAKISMA = "Seçtiğiniz derslerin programlarında çakışma bulunmaktadır.";

        public const string SESSION_OGRENCI_ID = "OgrenciID";
        public const string SESSION_OGRETMEN_ID = "OgretmenID";
        public const string SESSION_BOLUM_ID = "BolumID";
        public const string SESSION_DANISMAN_ID = "DanismanID";
        public const string SESSION_AKTIF_DONEM = "AktifDonemID";

        // 5. Not Sistemi Eşikleri (FXB3)
        // Akademik yönetmelik barajları — YAZA ile çalışma zamanında değiştirilemez, bilerek Sabitler'de.
        // Bir dersten geçmek için gereken en düşük harf notu katsayısı (DD = 2.00).
        public const decimal GECME_TABAN_KATSAYI      = 2.00m;
        // Koşullu (DD/DC) notların sayılabilmesi için gereken GNO alt sınırı.
        public const decimal KOSULLU_GECME_GNO_BARAJI = 2.00m;
        // Mezuniyet için gereken en düşük genel not ortalaması.
        public const decimal MEZUNIYET_GNO_BARAJI     = 2.00m;
        // Mezuniyet için tamamlanması gereken toplam AKTS kredisi.
        public const int     MEZUNIYET_TOPLAM_AKTS    = 240;
        // Bir dersin sınav bileşenlerinin ağırlık yüzdelerinin toplamı bu değere eşit olmalıdır.
        public const int     SINAV_AGIRLIK_TOPLAMI    = 100;

        // 6. Not Sistemi Ekran Eşiği (FXB — Notlarım ekranı)
        // Öğrenciye gösterilen GNO rozetinin sarı/kırmızı ayrımı için. Yalnızca EKRAN
        // renklendirmesidir, akademik bir yönetmelik barajı DEĞİLDİR (o MEZUNIYET_GNO_BARAJI'dır).
        // >= MEZUNIYET_GNO_BARAJI (2.00) yeşil, [GNO_UYARI_ESIGI, MEZUNIYET_GNO_BARAJI) sarı,
        // < GNO_UYARI_ESIGI kırmızı.
        public const decimal GNO_UYARI_ESIGI          = 1.80m;

        // 7. Kredi Limiti Kademeleri (FXB7)
        // Bölge numarası promptta "6" olarak verilmişti; 6 numaralı bölge (Not Sistemi Ekran
        // Eşiği) zaten mevcut olduğu için çakışmayı önlemek adına 7 kullanıldı.
        //
        // GNO barajları akademik yönetmelik değerleridir; YAZA ile çalışma zamanında
        // DEĞİŞTİRİLEMEZ, bu yüzden bilerek Sabitler'de tutulur (Ayarlar.cs'e taşınmaz).
        // Sınamalı öğrenci sınırı: GNO < 2.00 sınamalı, GNO == 2.00 normaldir.
        public const decimal SINAMALI_GNO_BARAJI      = 2.00m;
        // Üstün başarı sınırı: GNO >= 3.00 üstün başarıdır.
        public const decimal USTUN_BASARI_GNO_BARAJI  = 3.00m;
        // Sınamalı öğrencinin taban limitinden düşülecek kredi miktarı.
        public const int     KREDI_KISIT_SINAMALI     = 6;
        // Üstün başarılı öğrencinin taban limitine eklenecek kredi miktarı.
        public const int     KREDI_BONUS_USTUN        = 6;
        // GÜVENLİK AĞI: hesaplanan etkin limit hiçbir koşulda bu değerin altına düşemez.
        // YAZA MaksimumKredi'yi 15'e çekerse sınamalı öğrencinin limiti 9'a inip tek ders
        // bile alamaz hale gelirdi; alt sınır bunu engeller.
        public const int     KREDI_LIMITI_TABAN       = 12;
    }
}