/* =====================================================================
   OBSbbs - FXB3: Not Sistemi Veri Altyapisi
   ---------------------------------------------------------------------
   SSMS'te DersSecimDB veritabani seciliyken calistirilir.
   ! ONCE VERITABANI YEDEGI AL.

   Calistirdiktan SONRA Visual Studio'da Model1.edmx acilip
   "Update Model from Database" yapilmalidir.
   ! EDMX guncellemesinde YazaAyar ve YazaIslemGecmisi tablolari
     SECILMEYECEK.

   Eklenecek 6 tablo : HarfNotlari, SinavTipleri, Sinavlar, Notlar,
                       DersNotSonuclari, OgrenciDonemOzetleri
   Refresh edilecek  : Donemler

   Idempotent: tekrar tekrar calistirilabilir, hata vermez, veri mukerrer olmaz.
   ===================================================================== */
USE [DersSecimDB];
GO

SET NOCOUNT ON;
GO

/* =====================================================================
   BLOK 1 - YESIL BOLGE - yeni tablo: dbo.HarfNotlari
   Harf notu matrisi. "Matris tabloda tutulur, kodda tutulmaz" kuralinin
   tasiyicisi. Barem kolonlari DECIMAL(5,2)'dir; HamBasariNotu da
   DECIMAL(5,2) oldugu icin 89.99 gibi ondalikli bir ham not
   AltBarem <= puan <= UstBarem karsilastirmasiyla, kodda hicbir ek
   aritmetik olmadan dogru harfe eslesir.
   ===================================================================== */
IF OBJECT_ID(N'dbo.HarfNotlari', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HarfNotlari
    (
        HarfNotuID       TINYINT IDENTITY(1,1) NOT NULL,
        Harf             NVARCHAR(3)   NOT NULL,
        Katsayi          DECIMAL(3,2)  NULL,
        AltBarem         DECIMAL(5,2)  NULL,
        UstBarem         DECIMAL(5,2)  NULL,
        BasariliMi       BIT           NOT NULL,
        KosulluMu        BIT           NOT NULL,
        GnoyaKatilirMi   BIT           NOT NULL,
        Sira             TINYINT       NOT NULL,
        AktifMi          BIT           NOT NULL CONSTRAINT DF_HarfNotlari_AktifMi DEFAULT (1),
        OlusturmaTarihi  DATETIME      NOT NULL CONSTRAINT DF_HarfNotlari_OlusturmaTarihi DEFAULT (GETDATE()),
        CONSTRAINT PK_HarfNotlari PRIMARY KEY CLUSTERED (HarfNotuID),
        CONSTRAINT UQ_HarfNotlari_Harf UNIQUE (Harf)
    );
END
GO

/* BLOK 1 verisi - 14 satir. Harf kolonu uzerinden mukerrer kontrolu yapilir.
   Notlar:
   - DC ve DD icin BasariliMi = 0, KosulluMu = 1. Bu "kesin basarisiz" DEMEK
     DEGILDIR; nihai basari durumu GNO hesaplandiktan sonra sonraki fazda
     DersNotSonuclari.BasariliMi alanina yazilacaktir.
   - GNO disinda kalan sadece MU, W, I'dir (GnoyaKatilirMi = 0).
   - MU (Muaf): BasariliMi = 1 ama GnoyaKatilirMi = 0; ders sayilir,
     ortalamaya girmez.
   - DZ ve GR'nin barem araligi yoktur (NULL); dogrudan atanan durumlardir.
   - Baremler kesintisizdir: 0-39.99 / 40-49.99 / 50-57.99 / 58-64.99 /
     65-74.99 / 75-79.99 / 80-84.99 / 85-89.99 / 90-100. Bosluk ve cakisma yok. */
INSERT INTO dbo.HarfNotlari
    (Harf, Katsayi, AltBarem, UstBarem, BasariliMi, KosulluMu, GnoyaKatilirMi, Sira)
SELECT k.Harf, k.Katsayi, k.AltBarem, k.UstBarem, k.BasariliMi, k.KosulluMu, k.GnoyaKatilirMi, k.Sira
FROM (VALUES
        (N'AA', CAST(4.00 AS DECIMAL(3,2)), CAST( 90.00 AS DECIMAL(5,2)), CAST(100.00 AS DECIMAL(5,2)), 1, 0, 1,  1),
        (N'BA', 3.50, 85.00,  89.99, 1, 0, 1,  2),
        (N'BB', 3.00, 80.00,  84.99, 1, 0, 1,  3),
        (N'CB', 2.50, 75.00,  79.99, 1, 0, 1,  4),
        (N'CC', 2.00, 65.00,  74.99, 1, 0, 1,  5),
        (N'DC', 1.50, 58.00,  64.99, 0, 1, 1,  6),
        (N'DD', 1.00, 50.00,  57.99, 0, 1, 1,  7),
        (N'FD', 0.50, 40.00,  49.99, 0, 0, 1,  8),
        (N'FF', 0.00,  0.00,  39.99, 0, 0, 1,  9),
        (N'DZ', 0.00,  NULL,   NULL, 0, 0, 1, 10),
        (N'GR', 0.00,  NULL,   NULL, 0, 0, 1, 11),
        (N'MU', NULL,  NULL,   NULL, 1, 0, 0, 12),
        (N'W',  NULL,  NULL,   NULL, 0, 0, 0, 13),
        (N'I',  NULL,  NULL,   NULL, 0, 0, 0, 14)
     ) AS k (Harf, Katsayi, AltBarem, UstBarem, BasariliMi, KosulluMu, GnoyaKatilirMi, Sira)
WHERE NOT EXISTS (SELECT 1 FROM dbo.HarfNotlari h WHERE h.Harf = k.Harf)
ORDER BY k.Sira;
GO

/* =====================================================================
   BLOK 2 - YESIL BOLGE - yeni tablo: dbo.SinavTipleri
   Sinav tipi referans katalogu (Vize, Final, Butunleme, ...).
   ===================================================================== */
IF OBJECT_ID(N'dbo.SinavTipleri', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SinavTipleri
    (
        SinavTipiID      TINYINT IDENTITY(1,1) NOT NULL,
        SinavTipiAd      NVARCHAR(50) NOT NULL,
        Sira             TINYINT      NOT NULL,
        AktifMi          BIT          NOT NULL CONSTRAINT DF_SinavTipleri_AktifMi DEFAULT (1),
        OlusturmaTarihi  DATETIME     NOT NULL CONSTRAINT DF_SinavTipleri_OlusturmaTarihi DEFAULT (GETDATE()),
        CONSTRAINT PK_SinavTipleri PRIMARY KEY CLUSTERED (SinavTipiID),
        CONSTRAINT UQ_SinavTipleri_SinavTipiAd UNIQUE (SinavTipiAd)
    );
END
GO

/* BLOK 2 verisi - 8 satir. Ad uzerinden mukerrer kontrolu yapilir. */
INSERT INTO dbo.SinavTipleri (SinavTipiAd, Sira)
SELECT k.SinavTipiAd, k.Sira
FROM (VALUES
        (N'Vize',      CAST(1 AS TINYINT)),
        (N'Final',      2),
        (N'Bütünleme',  3),
        (N'Ödev',       4),
        (N'Proje',      5),
        (N'Uygulama',   6),
        (N'Mazeret',    7),
        (N'Tek Ders',   8)
     ) AS k (SinavTipiAd, Sira)
WHERE NOT EXISTS (SELECT 1 FROM dbo.SinavTipleri s WHERE s.SinavTipiAd = k.SinavTipiAd)
ORDER BY k.Sira;
GO

/* =====================================================================
   BLOK 3 - YESIL BOLGE - yeni tablo: dbo.Sinavlar
   Bir dersin sinav tanimi ve agirligi.
   DersID FK'si burada DOGRUDUR: sinav doneme ozgudur; 2026 Guz BLM101
   vizesi ile 2025 Guz BLM101 vizesi farkli sinavlardir. (Mufredat
   tarafindaki "DersKodu ile bagla" karariyla karistirilmamalidir;
   ikisi farkli sebeplerle farklidir.)
   ===================================================================== */
IF OBJECT_ID(N'dbo.Sinavlar', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Sinavlar
    (
        SinavID          INT IDENTITY(1,1) NOT NULL,
        DersID           INT          NOT NULL,
        SinavTipiID      TINYINT      NOT NULL,
        AgirlikYuzdesi   TINYINT      NOT NULL,
        Tarih            DATETIME     NULL,
        Derslik          NVARCHAR(30) NULL,
        AktifMi          BIT          NOT NULL CONSTRAINT DF_Sinavlar_AktifMi DEFAULT (1),
        OlusturmaTarihi  DATETIME     NOT NULL CONSTRAINT DF_Sinavlar_OlusturmaTarihi DEFAULT (GETDATE()),
        RowVersion       TIMESTAMP    NOT NULL,
        CONSTRAINT PK_Sinavlar PRIMARY KEY CLUSTERED (SinavID),
        CONSTRAINT FK_Sinavlar_Dersler
            FOREIGN KEY (DersID) REFERENCES dbo.Dersler (DersID)
            ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT FK_Sinavlar_SinavTipleri
            FOREIGN KEY (SinavTipiID) REFERENCES dbo.SinavTipleri (SinavTipiID)
            ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT CK_Sinavlar_AgirlikYuzdesi CHECK (AgirlikYuzdesi BETWEEN 1 AND 100),
        /* Bir dersin iki "Vize"si olamaz */
        CONSTRAINT UQ_Sinavlar_Ders_Tip UNIQUE (DersID, SinavTipiID)
    );
END
GO

/* =====================================================================
   BLOK 4 - YESIL BOLGE - yeni tablo: dbo.Notlar
   Ogrencinin tek bir sinavdan aldigi ham puan.
   ! Puan NULL KABUL ETMEK ZORUNDADIR: "henuz girilmedi" ile "0 aldi"
     farkli durumlardir ve bu ayrim GR (Girmedi) notunun temelidir.
     NOT NULL DEFAULT 0 yapmak veri kaybidir.
   Bu tabloda ayri bir OlusturmaTarihi kolonu YOKTUR; GirilmeTarihi ayni
   islevi goruyor ve DEFAULT GETDATE() aliyor. Bu bilincli bir tercihtir.
   ===================================================================== */
IF OBJECT_ID(N'dbo.Notlar', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Notlar
    (
        NotID             INT IDENTITY(1,1) NOT NULL,
        SecimID           INT          NOT NULL,
        SinavID           INT          NOT NULL,
        Puan              DECIMAL(5,2) NULL,
        GirenKullaniciID  INT          NOT NULL,
        GirilmeTarihi     DATETIME     NOT NULL CONSTRAINT DF_Notlar_GirilmeTarihi DEFAULT (GETDATE()),
        GuncellemeTarihi  DATETIME     NULL,
        AktifMi           BIT          NOT NULL CONSTRAINT DF_Notlar_AktifMi DEFAULT (1),
        RowVersion        TIMESTAMP    NOT NULL,
        CONSTRAINT PK_Notlar PRIMARY KEY CLUSTERED (NotID),
        CONSTRAINT FK_Notlar_DersSecimleri
            FOREIGN KEY (SecimID) REFERENCES dbo.DersSecimleri (SecimID)
            ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT FK_Notlar_Sinavlar
            FOREIGN KEY (SinavID) REFERENCES dbo.Sinavlar (SinavID)
            ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT FK_Notlar_Kullanicilar
            FOREIGN KEY (GirenKullaniciID) REFERENCES dbo.Kullanicilar (KullaniciID)
            ON DELETE NO ACTION ON UPDATE NO ACTION,
        /* Bir ogrencinin bir sinavdan iki notu olamaz; upsert bunun uzerine kurulacak */
        CONSTRAINT UQ_Notlar_Secim_Sinav UNIQUE (SecimID, SinavID),
        CONSTRAINT CK_Notlar_Puan CHECK (Puan IS NULL OR (Puan >= 0 AND Puan <= 100))
    );
END
GO

/* =====================================================================
   BLOK 5 - YESIL BOLGE - yeni tablo: dbo.DersNotSonuclari
   Bir ders secimi icin hesaplanmis nihai sonuc (ham not, harf, katsayi).
   ! SecimID uzerinden DersSecimleri'ne baglanmasi BILINCLI bir karardir:
     "ogrenci + ders + donem" uclusu zaten orada cozulmus durumdadir ve
     Ogrenciler tablosuna (Kirmizi Bolge) dokunmaya gerek kalmiyor.
   ! IsSealed NOT NULL DEFAULT 0: muhur varsayilan olarak ACIKTIR,
     kapanmasi bilincli bir eylemdir.
   BasariliMi NULL kabul eder = "henuz belirlenmedi". DC/DD notlarinin
   nihai basari durumu GNO hesaplandiktan SONRA buraya yazilacaktir
   (sonraki faz).
   Not: DersSecimleri'nde AktifMi ve BirakmaTarihi kolonlari vardir;
   birakilmis bir secimin not sonucu olmamalidir. Bu filtreyi sonraki
   fazdaki hesaplama motoru uygulayacaktir - bu fazda mantik yazilmaz,
   sadece sema kurulur.
   ===================================================================== */
IF OBJECT_ID(N'dbo.DersNotSonuclari', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DersNotSonuclari
    (
        SonucID                INT IDENTITY(1,1) NOT NULL,
        SecimID                INT          NOT NULL,
        HamBasariNotu          DECIMAL(5,2) NULL,
        HarfNotuID             TINYINT      NULL,
        Katsayi                DECIMAL(3,2) NULL,
        BasariliMi             BIT          NULL,
        IsSealed               BIT          NOT NULL CONSTRAINT DF_DersNotSonuclari_IsSealed DEFAULT (0),
        MuhurTarihi            DATETIME     NULL,
        MuhurleyenKullaniciID  INT          NULL,
        HesaplamaTarihi        DATETIME     NULL,
        AktifMi                BIT          NOT NULL CONSTRAINT DF_DersNotSonuclari_AktifMi DEFAULT (1),
        OlusturmaTarihi        DATETIME     NOT NULL CONSTRAINT DF_DersNotSonuclari_OlusturmaTarihi DEFAULT (GETDATE()),
        RowVersion             TIMESTAMP    NOT NULL,
        CONSTRAINT PK_DersNotSonuclari PRIMARY KEY CLUSTERED (SonucID),
        CONSTRAINT UQ_DersNotSonuclari_SecimID UNIQUE (SecimID),
        CONSTRAINT FK_DersNotSonuclari_DersSecimleri
            FOREIGN KEY (SecimID) REFERENCES dbo.DersSecimleri (SecimID)
            ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT FK_DersNotSonuclari_HarfNotlari
            FOREIGN KEY (HarfNotuID) REFERENCES dbo.HarfNotlari (HarfNotuID)
            ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT FK_DersNotSonuclari_Kullanicilar
            FOREIGN KEY (MuhurleyenKullaniciID) REFERENCES dbo.Kullanicilar (KullaniciID)
            ON DELETE NO ACTION ON UPDATE NO ACTION
    );
END
GO

/* =====================================================================
   BLOK 6 - YESIL BOLGE - yeni tablo: dbo.OgrenciDonemOzetleri
   Ogrencinin donem bazli ozeti (ANO, GNO, AKTS).
   Bu tablo SONRAKI FAZDA kullanilacaktir; semayi simdi kuruyoruz ki
   ikinci bir EDMX guncelleme turu gerekmesin. Bu fazda BOS KALACAK,
   hicbir kod ona yazmayacak.
   Icerigi TURETILMIS VERIDIR: her zaman DersNotSonuclari'ndan yeniden
   uretilebilir olmalidir; semaya "sadece burada duran" bir bilgi konmaz.
   ===================================================================== */
IF OBJECT_ID(N'dbo.OgrenciDonemOzetleri', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OgrenciDonemOzetleri
    (
        OzetID           INT IDENTITY(1,1) NOT NULL,
        OgrenciID        INT          NOT NULL,
        DonemID          INT          NOT NULL,
        DonemAkts        INT          NULL,
        KazanilanAkts    INT          NULL,
        Ano              DECIMAL(4,2) NULL,
        Gno              DECIMAL(4,2) NULL,
        KumulatifAkts    INT          NULL,
        HesaplamaTarihi  DATETIME     NULL,
        AktifMi          BIT          NOT NULL CONSTRAINT DF_OgrenciDonemOzetleri_AktifMi DEFAULT (1),
        OlusturmaTarihi  DATETIME     NOT NULL CONSTRAINT DF_OgrenciDonemOzetleri_OlusturmaTarihi DEFAULT (GETDATE()),
        RowVersion       TIMESTAMP    NOT NULL,
        CONSTRAINT PK_OgrenciDonemOzetleri PRIMARY KEY CLUSTERED (OzetID),
        CONSTRAINT FK_OgrenciDonemOzetleri_Ogrenciler
            FOREIGN KEY (OgrenciID) REFERENCES dbo.Ogrenciler (OgrenciID)
            ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT FK_OgrenciDonemOzetleri_Donemler
            FOREIGN KEY (DonemID) REFERENCES dbo.Donemler (DonemID)
            ON DELETE NO ACTION ON UPDATE NO ACTION,
        CONSTRAINT UQ_OgrenciDonemOzetleri_Ogrenci_Donem UNIQUE (OgrenciID, DonemID)
    );
END
GO

/* =====================================================================
   BLOK 7 - SARI BOLGE - dbo.Donemler tablosuna 2 kolon EKLE
   Not girisi zaman penceresi. Ikisi de NULL'dir; tabloda dolu donem
   kayitlari vardir.
   ! Mevcut SecimBaslangicTarihi / SecimBitisTarihi kolonlari YENIDEN
     KULLANILMAZ: CK_Donemler_SecimTarihAraligi constraint'i onlara
     baglidir ve amaclari farklidir.
   ! Donemler tablosunun mevcut hicbir kolonuna, constraint'ine,
     RowVersion'ina veya SecimManuelKapali kolonuna DOKUNULMAZ.
     SADECE KOLON EKLENIR. (SecimManuelKapali ve SecimBitisTarihi
     kolonlarini YAZA modulu calisma zamaninda gunceller.)
   ! Bu iki yeni kolon icin CHECK constraint EKLENMEZ; validasyon servis
     katmaninda yapilacaktir, daha esnektir.
   ===================================================================== */
IF COL_LENGTH(N'dbo.Donemler', N'NotGirisBaslangicTarihi') IS NULL
BEGIN
    ALTER TABLE dbo.Donemler ADD NotGirisBaslangicTarihi DATETIME NULL;
END
GO

IF COL_LENGTH(N'dbo.Donemler', N'NotGirisBitisTarihi') IS NULL
BEGIN
    ALTER TABLE dbo.Donemler ADD NotGirisBitisTarihi DATETIME NULL;
END
GO

/* =====================================================================
   BLOK 8 - DOGRULAMA SORGULARI (calisan kod degil, elle calistirilir):

   SELECT * FROM dbo.HarfNotlari ORDER BY Sira;              -- 14 satir
   SELECT * FROM dbo.SinavTipleri ORDER BY Sira;             -- 8 satir

   -- Barem surekliligi kontrolu: bosluk veya cakisma olmamali
   SELECT Harf, AltBarem, UstBarem FROM dbo.HarfNotlari
    WHERE AltBarem IS NOT NULL ORDER BY AltBarem;

   SELECT COUNT(*) FROM dbo.HarfNotlari WHERE GnoyaKatilirMi = 0;  -- 3 (MU, W, I)
   SELECT COUNT(*) FROM dbo.HarfNotlari WHERE KosulluMu = 1;       -- 2 (DC, DD)

   SELECT NotGirisBaslangicTarihi, NotGirisBitisTarihi FROM dbo.Donemler;
   ===================================================================== */
