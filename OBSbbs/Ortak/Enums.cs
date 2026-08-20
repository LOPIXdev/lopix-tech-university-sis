namespace OBSbbs.Ortak
{
    // 2.5.2 - Rol Tipleri (Veritabanındaki Rol tablosu ID'leri ile birebir eşleşir)
    public enum RolTipi
    {
        Admin = 1,
        OgretimGorevlisi = 2,
        Ogrenci = 3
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

    public enum GunTipi : byte
    {
        Pazartesi = 1,
        Sali = 2,
        Carsamba = 3,
        Persembe = 4,
        Cuma = 5,
        Cumartesi = 6,
        Pazar = 7
    }
}