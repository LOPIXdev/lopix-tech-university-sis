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
    public enum SecimDurumu : byte
    {
        Bekliyor = 1,
        Onaylandi = 2,
        Reddedildi = 3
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

    public enum IslemTipi
    {
        Giris,
        Cikis,
        DersSecimi,
        SecimBirakma,
        Onay,
        Red,
        Ekle,
        Guncelle,
        Pasiflestir,
        Aktiflestir,
        YetkisizErisim,
        Guvenlik
    }
}