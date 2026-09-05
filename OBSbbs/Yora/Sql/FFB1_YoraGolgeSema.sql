/* =====================================================================
   OBSbbs - FFB1: YORA Golge Sema (7 tablo)
   ---------------------------------------------------------------------
   Bu betik FFB1 / YORA icindir. SSMS'te DersSecimDB veritabani
   seciliyken calistirilir.

   BU 7 TABLO .EDMX'E EKLENMEZ. YORA bunlara ham parametreli SQL ile
   erisir. (YazaAyar/YazaIslemGecmisi ile ayni doktrin.)

   Gercek tablolara ALTER/DROP/INSERT/UPDATE/DELETE YOKTUR - bu betik
   yalnizca yeni Yora* nesneleri olusturur. FK ile gercek tablolara
   baglanti YOKTUR (izolasyon kasitlidir).

   Idempotent: tekrar tekrar calistirilabilir, hata vermez.
   ===================================================================== */
USE [DersSecimDB];
GO

SET NOCOUNT ON;
GO

/* =====================================================================
   TABLO 1: dbo.YoraSimDersler
   Gercek Dersler tablosunun sim izdusumu. Gercek DersID tasinir,
   IDENTITY degildir. FK yok - gercek tablolara izolasyon kasitlidir.
   ===================================================================== */
IF OBJECT_ID(N'dbo.YoraSimDersler', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.YoraSimDersler
    (
        DersID          INT           NOT NULL,
        DersKodu        NVARCHAR(15)  NOT NULL,
        DersAd          NVARCHAR(150) NOT NULL,
        Kredi           INT           NOT NULL,
        Kontenjan       INT           NOT NULL,
        DoluKontenjan   INT           NOT NULL CONSTRAINT DF_YoraSimDersler_DoluKontenjan DEFAULT (0),
        BolumID         INT           NOT NULL,
        OgretmenID      INT           NOT NULL,
        OlusturmaTarihi DATETIME      NOT NULL CONSTRAINT DF_YoraSimDersler_OlusturmaTarihi DEFAULT (GETDATE()),
        CONSTRAINT PK_YoraSimDersler PRIMARY KEY CLUSTERED (DersID),
        /* Gercek tabloda bu CHECK YOK ama golgede OLACAK: gerekce -
           simulasyon kodundaki bir hata kontenjani asarsa juri
           ekraninda degil, burada patlasin. */
        CONSTRAINT CK_YoraSimDersler_Kontenjan CHECK (DoluKontenjan >= 0 AND DoluKontenjan <= Kontenjan)
    );
END
GO

/* =====================================================================
   TABLO 2: dbo.YoraSimOgrenciler
   Gercek Ogrenciler tablosunun sim izdusumu. Gercek OgrenciID tasinir.
   ===================================================================== */
IF OBJECT_ID(N'dbo.YoraSimOgrenciler', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.YoraSimOgrenciler
    (
        OgrenciID         INT           NOT NULL,
        OgrenciNo         NVARCHAR(20)  NOT NULL,
        AdSoyad           NVARCHAR(150) NOT NULL,
        BolumID           INT           NOT NULL,
        Sinif             TINYINT       NULL,
        Gno               DECIMAL(3,2)  NULL,
        KrediLimiti       INT           NOT NULL,
        /* Virgulle ayrik ders kodlari - alttan ders senaryosunun kaynagi */
        AlttanDersKodlari NVARCHAR(MAX) NULL,
        OlusturmaTarihi   DATETIME      NOT NULL CONSTRAINT DF_YoraSimOgrenciler_OlusturmaTarihi DEFAULT (GETDATE()),
        CONSTRAINT PK_YoraSimOgrenciler PRIMARY KEY CLUSTERED (OgrenciID)
    );
END
GO

/* =====================================================================
   TABLO 3: dbo.YoraSimDersSaatleri
   Gercek DersSaatleri tablosunun sim izdusumu.
   ===================================================================== */
IF OBJECT_ID(N'dbo.YoraSimDersSaatleri', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.YoraSimDersSaatleri
    (
        SaatID         INT IDENTITY(1,1) NOT NULL,
        DersID         INT           NOT NULL,
        Gun            TINYINT       NOT NULL,
        BaslangicSaati TIME(0)       NOT NULL,
        BitisSaati     TIME(0)       NOT NULL,
        CONSTRAINT PK_YoraSimDersSaatleri PRIMARY KEY CLUSTERED (SaatID)
    );
END
GO

/* Cakisma kontrolu bu sorguyu dover: DersID uzerinden arama */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_YoraSimDersSaatleri_DersID' AND object_id = OBJECT_ID(N'dbo.YoraSimDersSaatleri'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_YoraSimDersSaatleri_DersID
        ON dbo.YoraSimDersSaatleri (DersID);
END
GO

/* =====================================================================
   TABLO 4: dbo.YoraSimSecimleri
   Gercek DersSecimleri tablosunun sim izdusumu.
   ===================================================================== */
IF OBJECT_ID(N'dbo.YoraSimSecimleri', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.YoraSimSecimleri
    (
        SecimID     INT IDENTITY(1,1)   NOT NULL,
        KosuID      UNIQUEIDENTIFIER    NOT NULL,
        OgrenciID   INT                 NOT NULL,
        DersID      INT                 NOT NULL,
        DonemID     INT                 NOT NULL, /* daima sanal sim donem ID'si */
        SecimTarihi DATETIME            NOT NULL CONSTRAINT DF_YoraSimSecimleri_SecimTarihi DEFAULT (GETDATE()),
        DurumID     TINYINT             NOT NULL,
        AktifMi     BIT                 NOT NULL CONSTRAINT DF_YoraSimSecimleri_AktifMi DEFAULT (1),
        AlttanMi    BIT                 NOT NULL CONSTRAINT DF_YoraSimSecimleri_AlttanMi DEFAULT (0),
        CONSTRAINT PK_YoraSimSecimleri PRIMARY KEY CLUSTERED (SecimID)
    );
END
GO

/* KRITIK - gercek sistemin ikizi (DersSecimleri: (OgrenciID, DersID,
   DonemID) WHERE AktifMi=1). KosuID'nin index'e dahil edilmesi
   kasitlidir: iki farkli kosu birbirinin mukerrer kontrolunu bozmasin. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_YoraSimSecimleri_Aktif' AND object_id = OBJECT_ID(N'dbo.YoraSimSecimleri'))
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_YoraSimSecimleri_Aktif
        ON dbo.YoraSimSecimleri (KosuID, OgrenciID, DersID, DonemID)
        WHERE AktifMi = 1;
END
GO

/* Kontenjan raporlamasi icin */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_YoraSimSecimleri_Kosu_Ders' AND object_id = OBJECT_ID(N'dbo.YoraSimSecimleri'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_YoraSimSecimleri_Kosu_Ders
        ON dbo.YoraSimSecimleri (KosuID, DersID);
END
GO

/* =====================================================================
   TABLO 5: dbo.YoraKosulari
   Bir simulasyon kosusunun kunyesi.
   ===================================================================== */
IF OBJECT_ID(N'dbo.YoraKosulari', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.YoraKosulari
    (
        KosuID              UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_YoraKosulari_KosuID DEFAULT (NEWID()),
        BaslangicUtc        DATETIME         NOT NULL CONSTRAINT DF_YoraKosulari_BaslangicUtc DEFAULT (GETUTCDATE()),
        BitisUtc            DATETIME         NULL,
        Durum               NVARCHAR(20)     NOT NULL, /* Hazirlaniyor/Calisiyor/Durduruldu/Tamamlandi/Hata */
        SenaryoAdi          NVARCHAR(100)    NULL,
        OperatorKullaniciID INT              NULL,
        ToplamIslem         INT              NOT NULL CONSTRAINT DF_YoraKosulari_ToplamIslem DEFAULT (0),
        BasariliIslem       INT              NOT NULL CONSTRAINT DF_YoraKosulari_BasariliIslem DEFAULT (0),
        HataliIslem         INT              NOT NULL CONSTRAINT DF_YoraKosulari_HataliIslem DEFAULT (0),
        OzetJson            NVARCHAR(MAX)    NULL, /* kapanis raporunun ham girdisi */
        CONSTRAINT PK_YoraKosulari PRIMARY KEY CLUSTERED (KosuID)
    );
END
GO

/* =====================================================================
   TABLO 6: dbo.YoraKosuLoglari
   Simulasyonun log akisi. IslemLoglari'na ASLA yazilmaz, buraya yazilir.
   DIKKAT: datetime2(3) kasitli - milisaniye hassasiyeti olmadan "ayni
   milisaniyede iki ogrenci" iddiasini kanitlayamayiz.
   ===================================================================== */
IF OBJECT_ID(N'dbo.YoraKosuLoglari', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.YoraKosuLoglari
    (
        LogID       BIGINT IDENTITY(1,1) NOT NULL,
        KosuID      UNIQUEIDENTIFIER     NOT NULL,
        ZamanUtc    DATETIME2(3)         NOT NULL CONSTRAINT DF_YoraKosuLoglari_ZamanUtc DEFAULT (SYSUTCDATETIME()),
        Seviye      TINYINT              NOT NULL, /* 1=Bilgi/yesil, 2=Uyari/sari, 3=Hata/kirmizi, 4=Kritik */
        FazKodu     NVARCHAR(20)         NULL,     /* orn "9.3" - YoraFazKatalogu'ndan */
        SenaryoKodu NVARCHAR(40)         NULL,
        BrKodu      NVARCHAR(10)         NULL,     /* orn "BR-08" */
        OgrenciNo   NVARCHAR(20)         NULL,
        DersKodu    NVARCHAR(15)         NULL,
        Mesaj       NVARCHAR(500)        NOT NULL,
        SureMs      INT                  NULL,
        CONSTRAINT PK_YoraKosuLoglari PRIMARY KEY CLUSTERED (LogID)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_YoraKosuLoglari_Kosu_Zaman' AND object_id = OBJECT_ID(N'dbo.YoraKosuLoglari'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_YoraKosuLoglari_Kosu_Zaman
        ON dbo.YoraKosuLoglari (KosuID, ZamanUtc);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_YoraKosuLoglari_Kosu_Seviye' AND object_id = OBJECT_ID(N'dbo.YoraKosuLoglari'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_YoraKosuLoglari_Kosu_Seviye
        ON dbo.YoraKosuLoglari (KosuID, Seviye);
END
GO

/* =====================================================================
   TABLO 7: dbo.YoraMetrikOrnekleri
   Zaman serisi telemetri (grafikler bunu besler).
   ===================================================================== */
IF OBJECT_ID(N'dbo.YoraMetrikOrnekleri', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.YoraMetrikOrnekleri
    (
        OrnekID            BIGINT IDENTITY(1,1) NOT NULL,
        KosuID             UNIQUEIDENTIFIER     NOT NULL,
        ZamanUtc           DATETIME2(3)         NOT NULL,
        EszamanliKullanici INT                  NOT NULL,
        IslemSaniyede      DECIMAL(9,2)         NOT NULL,
        OrtalamaGecikmeMs  INT                  NOT NULL,
        P95GecikmeMs       INT                  NULL,
        HavuzKullanimYuzde DECIMAL(5,2)         NULL,
        CpuYuzde           DECIMAL(5,2)         NULL,
        DeadlockSayisi     INT                  NOT NULL CONSTRAINT DF_YoraMetrikOrnekleri_DeadlockSayisi DEFAULT (0),
        CONSTRAINT PK_YoraMetrikOrnekleri PRIMARY KEY CLUSTERED (OrnekID)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_YoraMetrikOrnekleri_Kosu_Zaman' AND object_id = OBJECT_ID(N'dbo.YoraMetrikOrnekleri'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_YoraMetrikOrnekleri_Kosu_Zaman
        ON dbo.YoraMetrikOrnekleri (KosuID, ZamanUtc);
END
GO

/* =====================================================================
   DOGRULAMA BLOGU (SSMS'te elle calistirilir / sonuc bekler)
   ===================================================================== */

/* 1) 7 tablonun varligi */
SELECT
    v.TabloAdi,
    CASE WHEN OBJECT_ID(N'dbo.' + v.TabloAdi, N'U') IS NULL THEN N'EKSIK' ELSE N'VAR' END AS Durum
FROM (VALUES
    (N'YoraSimDersler'),
    (N'YoraSimOgrenciler'),
    (N'YoraSimDersSaatleri'),
    (N'YoraSimSecimleri'),
    (N'YoraKosulari'),
    (N'YoraKosuLoglari'),
    (N'YoraMetrikOrnekleri')
) AS v(TabloAdi);
GO

/* 2) UX_YoraSimSecimleri_Aktif filtreli mi? */
SELECT
    i.name AS IndexAdi,
    i.is_unique AS Unique_mi,
    i.has_filter AS Filtreli_mi,
    i.filter_definition AS FiltreTanimi
FROM sys.indexes i
WHERE i.object_id = OBJECT_ID(N'dbo.YoraSimSecimleri')
  AND i.name = N'UX_YoraSimSecimleri_Aktif';
GO

/* 3) CK_YoraSimDersler_Kontenjan kurulmus mu? */
SELECT
    cc.name AS CheckAdi,
    cc.definition AS Tanim,
    cc.is_disabled AS DevreDisi_mi
FROM sys.check_constraints cc
WHERE cc.object_id = OBJECT_ID(N'dbo.YoraSimDersler')
  AND cc.name = N'CK_YoraSimDersler_Kontenjan';
GO
