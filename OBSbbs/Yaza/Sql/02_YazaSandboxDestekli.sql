/* =====================================================================
   OBSbbs - YAZA Modulu: dbo.YazaAyar.SandboxDestekli kolonu
   Veritabani: DersSecimDB
   Idempotent: tekrar tekrar calistirilabilir.

   NEDEN:
   Kapi 2 (Sandbox) override'i RAM'de tutulur ve cekirdege
   Ortak.Ayarlar.SandboxCozucu uzerinden baglanir. Ortak.Ayarlar ise
   yalnizca dbo.YazaAyar anahtarlarini okur. Dolayisiyla HedefTablo'su
   gercek bir is tablosu olan (orn. dbo.Donemler) ayarlar icin sandbox
   override'i ilgili servislere GORUNMEZ; cunku o servisler degeri
   dogrudan kendi tablosundan okur.

   Bu yuzden HedefTablo = 'Donemler' olan satirlar SandboxDestekli = 0
   olarak isaretlenir: bu ayarlar test ortaminda anlamli sekilde
   denenemez, dogrudan Kapi 3 (Canli + geri alma) ile yonetilir.
   ===================================================================== */
USE [DersSecimDB];
GO

SET NOCOUNT ON;
GO

/* ---------------------------------------------------------------------
   1) Kolon yoksa ekle. NOT NULL + DEFAULT oldugu icin mevcut satirlar
      otomatik olarak 1 degerini alir.
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.YazaAyar', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1
                   FROM sys.columns
                   WHERE object_id = OBJECT_ID(N'dbo.YazaAyar')
                     AND name = N'SandboxDestekli')
BEGIN
    ALTER TABLE dbo.YazaAyar
        ADD SandboxDestekli BIT NOT NULL
            CONSTRAINT DF_YazaAyar_SandboxDestekli DEFAULT (1);
END
GO

/* ---------------------------------------------------------------------
   2) Gercek is tablosuna yazan ayarlar sandbox'ta denenemez.
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.YazaAyar', N'U') IS NOT NULL
BEGIN
    UPDATE dbo.YazaAyar
       SET SandboxDestekli = 0
     WHERE HedefTablo = N'Donemler'
       AND SandboxDestekli <> 0;
END
GO

/* ---------------------------------------------------------------------
   3) Tarih degerlerini normalize et.
      Kurulumun ilk surumu ISO 8601 (style 126) yaziyordu: "2026-09-04T23:59:59".
      YazaKatalog.Dogrula ve YazaBridge ise "yyyy-MM-dd HH:mm:ss" (style 120)
      uretir; Ortak.Ayarlar.Tarih() de yalnizca bu bicimi ayristirabilir.
      Mevcut satirlar tek seferde bu bicime cekilir.
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.YazaAyar', N'U') IS NOT NULL
BEGIN
    UPDATE dbo.YazaAyar
       SET Deger = CONVERT(NVARCHAR(200), CONVERT(DATETIME, Deger), 120)
     WHERE VeriTipi = N'date'
       AND Deger LIKE N'____-__-__T__:__:__%'
       AND TRY_CONVERT(DATETIME, Deger) IS NOT NULL;

    UPDATE dbo.YazaAyar
       SET VarsayilanDeger = CONVERT(NVARCHAR(200), CONVERT(DATETIME, VarsayilanDeger), 120)
     WHERE VeriTipi = N'date'
       AND VarsayilanDeger LIKE N'____-__-__T__:__:__%'
       AND TRY_CONVERT(DATETIME, VarsayilanDeger) IS NOT NULL;
END
GO
