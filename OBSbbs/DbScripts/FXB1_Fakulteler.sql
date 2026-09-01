/* =====================================================================
   OBSbbs - FXB1: Fakulteler tablosu + Bolumler.FakulteID baglantisi
   ---------------------------------------------------------------------
   Bu betik FXB1 icindir. SSMS'te DersSecimDB veritabani seciliyken
   calistirilir.
   Calistirdiktan SONRA Visual Studio'da Model1.edmx acilip
   "Update Model from Database" yapilmalidir.
   ! EDMX guncellemesinde YazaAyar ve YazaIslemGecmisi tablolari
     SECILMEYECEK.
   Idempotent: tekrar tekrar calistirilabilir, hata vermez.
   ===================================================================== */
USE [DersSecimDB];
GO

SET NOCOUNT ON;
GO

/* 1) YESIL BOLGE - yeni tablo: dbo.Fakulteler (kolon sirasi Bolumler deseni) */
IF OBJECT_ID(N'dbo.Fakulteler', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Fakulteler
    (
        FakulteID        INT IDENTITY(1,1) NOT NULL,
        FakulteKodu      NVARCHAR(20)  NOT NULL,
        FakulteAd        NVARCHAR(150) NOT NULL,
        FakulteTipi      TINYINT       NOT NULL,
        AktifMi          BIT           NOT NULL CONSTRAINT DF_Fakulteler_AktifMi DEFAULT (1),
        OlusturmaTarihi  DATETIME      NOT NULL CONSTRAINT DF_Fakulteler_OlusturmaTarihi DEFAULT (GETDATE()),
        GuncellemeTarihi DATETIME      NULL,
        RowVersion       TIMESTAMP     NOT NULL,
        CONSTRAINT PK_Fakulteler PRIMARY KEY CLUSTERED (FakulteID),
        CONSTRAINT UQ_Fakulteler_FakulteKodu UNIQUE (FakulteKodu),
        CONSTRAINT CK_Fakulteler_FakulteTipi CHECK (FakulteTipi BETWEEN 1 AND 4)
        /* 1:Fakulte, 2:Enstitu, 3:Yuksekokul, 4:MYO */
    );
END
GO

/* 2) SARI BOLGE - Bolumler tablosuna FakulteID kolonu ekle (MUTLAKA NULL) */
IF COL_LENGTH(N'dbo.Bolumler', N'FakulteID') IS NULL
BEGIN
    ALTER TABLE dbo.Bolumler ADD FakulteID INT NULL;
END
GO

/* 3) Foreign key: Bolumler.FakulteID -> Fakulteler.FakulteID */
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Bolumler_Fakulteler')
BEGIN
    ALTER TABLE dbo.Bolumler WITH CHECK
        ADD CONSTRAINT FK_Bolumler_Fakulteler
        FOREIGN KEY (FakulteID) REFERENCES dbo.Fakulteler (FakulteID)
        ON DELETE NO ACTION ON UPDATE NO ACTION;
END
GO

/* 4) Baslangic verisi: varsayilan fakulte + mevcut bolumleri ona bagla */
IF NOT EXISTS (SELECT 1 FROM dbo.Fakulteler WHERE FakulteKodu = N'MUH')
BEGIN
    INSERT INTO dbo.Fakulteler (FakulteKodu, FakulteAd, FakulteTipi)
    VALUES (N'MUH', N'Muhendislik Fakultesi', 1);
END
GO

/* FakulteID'si bos olan tum bolumleri varsayilan MUH kaydina ata */
IF EXISTS (SELECT 1 FROM dbo.Bolumler WHERE FakulteID IS NULL)
BEGIN
    DECLARE @yeniFakulteID INT =
        (SELECT FakulteID FROM dbo.Fakulteler WHERE FakulteKodu = N'MUH');

    UPDATE dbo.Bolumler SET FakulteID = @yeniFakulteID WHERE FakulteID IS NULL;
END
GO

/* =====================================================================
   DOGRULAMA SORGULARI (elle calistirilir):

   SELECT * FROM dbo.Fakulteler;
   SELECT BolumID, BolumKodu, BolumAd, FakulteID FROM dbo.Bolumler;
   SELECT COUNT(*) FROM dbo.Bolumler WHERE FakulteID IS NULL;  -- 0 donmeli
   ===================================================================== */
