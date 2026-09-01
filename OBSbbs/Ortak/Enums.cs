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
        GirisBasarili,     // 8.3 AI için Eklendi
        GirisBasarisiz,    // 8.3 AI için Eklendi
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

    // FXB — Fakülte türü (Fakulteler.FakulteTipi kolonu ile eşleşir)
    public enum FakulteTipi : byte
    {
        Fakulte = 1,
        Enstitu = 2,
        Yuksekokul = 3,
        MeslekYuksekokulu = 4
    }
}