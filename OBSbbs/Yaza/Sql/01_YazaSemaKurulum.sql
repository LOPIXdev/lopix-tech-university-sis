/* =====================================================================
   OBSbbs - YAZA Modulu Sema Kurulumu
   Veritabani: DersSecimDB
   Idempotent: tekrar tekrar calistirilabilir.
   ===================================================================== */
USE [DersSecimDB];
GO

SET NOCOUNT ON;
GO

/* ---------------------------------------------------------------------
   TABLO 1: dbo.YazaAyar
   YAZA'nin degistirmesine izin verilen is kurallarinin katalogu.
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.YazaAyar', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.YazaAyar
    (
        AyarID           INT IDENTITY(1,1) NOT NULL,
        Anahtar          NVARCHAR(80)   NOT NULL,
        Deger            NVARCHAR(200)  NOT NULL,
        VarsayilanDeger  NVARCHAR(200)  NOT NULL,
        VeriTipi         NVARCHAR(20)   NOT NULL,
        MinDeger         NVARCHAR(50)   NULL,
        MaxDeger         NVARCHAR(50)   NULL,
        Baslik           NVARCHAR(150)  NOT NULL,
        Aciklama         NVARCHAR(500)  NULL,
        EtkiAlaniJson    NVARCHAR(MAX)  NULL,
        RiskSeviyesi     TINYINT        NOT NULL CONSTRAINT DF_YazaAyar_RiskSeviyesi DEFAULT (1),
        HedefTablo       NVARCHAR(50)   NOT NULL CONSTRAINT DF_YazaAyar_HedefTablo DEFAULT (N'YazaAyar'),
        HedefKolon       NVARCHAR(50)   NULL,
        Aktif            BIT            NOT NULL CONSTRAINT DF_YazaAyar_Aktif DEFAULT (1),
        GuncellemeTarihi DATETIME       NULL,
        CONSTRAINT PK_YazaAyar PRIMARY KEY CLUSTERED (AyarID),
        CONSTRAINT UQ_YazaAyar_Anahtar UNIQUE (Anahtar)
    );
END
GO

/* ---------------------------------------------------------------------
   TABLO 2: dbo.YazaIslemGecmisi
   Her YAZA isleminin yasam dongusu ve geri alma yigini.
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.YazaIslemGecmisi', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.YazaIslemGecmisi
    (
        IslemID              INT IDENTITY(1,1) NOT NULL,
        IslemKodu            UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_YazaIslemGecmisi_IslemKodu DEFAULT (NEWID()),
        Anahtar              NVARCHAR(80)   NOT NULL,
        EskiDeger            NVARCHAR(200)  NULL,
        YeniDeger            NVARCHAR(200)  NULL,
        Durum                NVARCHAR(25)   NOT NULL,
        KullaniciID          INT            NULL,
        KullaniciAdi         NVARCHAR(100)  NULL,
        DogalDilIstek        NVARCHAR(1000) NULL,
        AksiyonJson          NVARCHAR(MAX)  NULL,
        OlusturmaTarihi      DATETIME       NOT NULL CONSTRAINT DF_YazaIslemGecmisi_OlusturmaTarihi DEFAULT (GETDATE()),
        CanliyaAlmaTarihi    DATETIME       NULL,
        SonlandirmaTarihi    DATETIME       NULL,
        OtomatikGeriAlmaSonu DATETIME       NULL,
        CONSTRAINT PK_YazaIslemGecmisi PRIMARY KEY CLUSTERED (IslemID)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_YazaIslemGecmisi_Durum' AND object_id = OBJECT_ID(N'dbo.YazaIslemGecmisi'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_YazaIslemGecmisi_Durum
        ON dbo.YazaIslemGecmisi (Durum, OlusturmaTarihi DESC);
END
GO

/* ---------------------------------------------------------------------
   SEED VERISI - dbo.YazaAyar
   Anahtar zaten varsa TEKRAR EKLEME (canli degeri ezme).
   --------------------------------------------------------------------- */

/* 1) MAKSIMUM_KREDI */
IF NOT EXISTS (SELECT 1 FROM dbo.YazaAyar WHERE Anahtar = N'MAKSIMUM_KREDI')
BEGIN
    INSERT INTO dbo.YazaAyar
        (Anahtar, Deger, VarsayilanDeger, VeriTipi, MinDeger, MaxDeger, Baslik, Aciklama, EtkiAlaniJson, RiskSeviyesi, HedefTablo, HedefKolon)
    VALUES
        (N'MAKSIMUM_KREDI', N'30', N'30', N'int', N'15', N'45',
         N'Ogrenci Donemlik Maksimum Kredi Limiti',
         N'Bir ogrencinin bir donemde secebilecegi toplam kredinin ust siniri. Bekleyen ve onaylanan dersler bu toplama dahildir.',
         N'["Services/DersSecimServisi.cs (BR-06 kredi kontrolu)","Services/DersServisi.cs (ders kredisi artirma validasyonu)","Models/ViewModels/DersSecimViewModel.cs (KalanKredi hesabi)","Controllers/OgrenciDersController.cs (JSON yaniti)","Ekran: E-03 Ders Secimi, E-04 Secilen Dersler"]',
         2, N'YazaAyar', NULL);
END
GO

/* 2) CAKISMA_KONTROLU_AKTIF */
IF NOT EXISTS (SELECT 1 FROM dbo.YazaAyar WHERE Anahtar = N'CAKISMA_KONTROLU_AKTIF')
BEGIN
    INSERT INTO dbo.YazaAyar
        (Anahtar, Deger, VarsayilanDeger, VeriTipi, MinDeger, MaxDeger, Baslik, Aciklama, EtkiAlaniJson, RiskSeviyesi, HedefTablo, HedefKolon)
    VALUES
        (N'CAKISMA_KONTROLU_AKTIF', N'true', N'true', N'bool', NULL, NULL,
         N'Ders Saati Cakisma Denetimi',
         N'Kapatilirsa ogrenciler saatleri cakisan dersleri ayni anda secebilir.',
         N'["Helpers/SaatCakismaHelper.cs","Services/DersSecimServisi.cs","Ekran E-03"]',
         3, N'YazaAyar', NULL);
END
GO

/* 3) GIRIS_MAKS_DENEME */
IF NOT EXISTS (SELECT 1 FROM dbo.YazaAyar WHERE Anahtar = N'GIRIS_MAKS_DENEME')
BEGIN
    INSERT INTO dbo.YazaAyar
        (Anahtar, Deger, VarsayilanDeger, VeriTipi, MinDeger, MaxDeger, Baslik, Aciklama, EtkiAlaniJson, RiskSeviyesi, HedefTablo, HedefKolon)
    VALUES
        (N'GIRIS_MAKS_DENEME', N'15', N'15', N'int', N'3', N'50',
         N'Basarisiz Giris Deneme Limiti',
         N'Bir IP adresinin 5 dakikalik pencerede yapabilecegi basarisiz giris sayisi.',
         N'["Helpers/GirisHizSiniri.cs","Controllers/HesapController.cs","Ekran E-01"]',
         2, N'YazaAyar', NULL);
END
GO

/* 4) SECIM_MANUEL_KAPALI */
IF NOT EXISTS (SELECT 1 FROM dbo.YazaAyar WHERE Anahtar = N'SECIM_MANUEL_KAPALI')
BEGIN
    INSERT INTO dbo.YazaAyar
        (Anahtar, Deger, VarsayilanDeger, VeriTipi, MinDeger, MaxDeger, Baslik, Aciklama, EtkiAlaniJson, RiskSeviyesi, HedefTablo, HedefKolon)
    VALUES
        (N'SECIM_MANUEL_KAPALI', N'false', N'false', N'bool', NULL, NULL,
         N'Ders Secimini Manuel Kapat',
         N'Aktif doneme ait ders secimini tarihten bagimsiz olarak aninda kapatir.',
         N'["Services/DonemServisi.cs","Services/DersSecimServisi.cs","Ekran E-03, E-12"]',
         3, N'Donemler', N'SecimManuelKapali');
END
GO

/* 5) SECIM_BITIS_TARIHI - kurulumda aktif donemin mevcut degeri ile doldurulur */
IF NOT EXISTS (SELECT 1 FROM dbo.YazaAyar WHERE Anahtar = N'SECIM_BITIS_TARIHI')
BEGIN
    DECLARE @AktifSecimBitis NVARCHAR(200) = N'';

    IF OBJECT_ID(N'dbo.Donemler', N'U') IS NOT NULL
    BEGIN
        /* Kolon adi dbo.Donemler'de "AktifMi"dir (bkz. Models/Entity/Donemler.cs). */
        SELECT TOP (1) @AktifSecimBitis = CONVERT(NVARCHAR(200), d.SecimBitisTarihi, 120)
        FROM dbo.Donemler AS d
        WHERE d.AktifMi = 1
        ORDER BY d.DonemID DESC;

        SET @AktifSecimBitis = ISNULL(@AktifSecimBitis, N'');
    END

    INSERT INTO dbo.YazaAyar
        (Anahtar, Deger, VarsayilanDeger, VeriTipi, MinDeger, MaxDeger, Baslik, Aciklama, EtkiAlaniJson, RiskSeviyesi, HedefTablo, HedefKolon)
    VALUES
        (N'SECIM_BITIS_TARIHI', @AktifSecimBitis, N'', N'date', NULL, NULL,
         N'Ders Secim Bitis Tarihi',
         N'Aktif donemde ders seciminin kapanacagi tarih.',
         N'["Services/DonemServisi.cs","Ekran E-03, E-12"]',
         2, N'Donemler', N'SecimBitisTarihi');
END
GO
