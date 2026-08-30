/* =====================================================================
   OBSbbs - YAZA Modulu Temizlik Scripti
   Veritabani: DersSecimDB
   Gelistirme sirasinda sifirdan baslamak icin her iki tabloyu dusurur.
   DIKKAT: Tum YAZA katalog ve islem gecmisi verisi silinir.
   ===================================================================== */
USE [DersSecimDB];
GO

IF OBJECT_ID(N'dbo.YazaIslemGecmisi', N'U') IS NOT NULL
    DROP TABLE dbo.YazaIslemGecmisi;
GO

IF OBJECT_ID(N'dbo.YazaAyar', N'U') IS NOT NULL
    DROP TABLE dbo.YazaAyar;
GO
