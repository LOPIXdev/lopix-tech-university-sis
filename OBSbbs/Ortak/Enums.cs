namespace OBSbbs.Ortak
{
    // 2.5.2 - Rol Tipleri (Veritabanındaki Rol tablosu ID'leri ile birebir eşleşir)
    public enum RolTipi
    {
        Ogrenci = 1,
        OgretimGorevlisi = 2,
        Danisman = 3,
        Admin = 4
    }

    // 2.5.2 - Ders Seçim Durumları
    public enum SecimDurumu
    {
        Taslak = 1,          // Öğrenci dersleri seçti ama danışmana göndermedi
        OnayBekliyor = 2,    // Danışman onayına gönderildi
        Onaylandi = 3,       // Danışman onayladı
        Reddedildi = 4       // Danışman reddetti
    }

    // 2.5.3 - Haftanın Günleri (Ders programı çakışma kontrolü için)
    public enum HaftaninGunu
    {
        Pazartesi = 1,
        Sali = 2,
        Carsamba = 3,
        Persembe = 4,
        Cuma = 5
    }
}