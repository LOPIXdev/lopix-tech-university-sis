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
        Guvenlik,
        NotGirisi,        // FXB3 — Sınav puanı girişi
        NotGuncelleme,    // FXB3 — Mevcut sınav puanı güncelleme
        NotMuhurleme,     // FXB3 — Ders not sonucunu mühürleme
        MuhurAcma         // FXB3 — Mühürlenmiş sonucun mührünü açma
    }

    // FXB — Fakülte türü (Fakulteler.FakulteTipi kolonu ile eşleşir)
    public enum FakulteTipi : byte
    {
        Fakulte = 1,
        Enstitu = 2,
        Yuksekokul = 3,
        MeslekYuksekokulu = 4
    }

    // FXB3 — Sınav tipi. Değerler SinavTipleri tablosunun IDENTITY sırasıyla eşleşmelidir.
    // (Betikteki INSERT sırası referans alındı — canlıda Berk doğrulamalı.)
    public enum SinavTipi : byte
    {
        Vize = 1,
        Final = 2,
        Butunleme = 3,
        Odev = 4,
        Proje = 5,
        Uygulama = 6,
        Mazeret = 7,
        TekDers = 8
    }

    // FXB7 — GNO'ya göre kredi limiti kademesi.
    public enum KrediKademesi : byte
    {
        YeniKayit = 1,
        Sinamali = 2,
        Normal = 3,
        UstunBasari = 4
    }
}
