/* =====================================================================
   FXB7 - YAZA AYAR KATALOGU GENISLETMESI
   Veritabani: DersSecimDB
   =====================================================================
   AMAC: Kredi limiti kademelerinin (sinamali kisiti / ustun basari bonusu)
   YAZA tarafindan calisma zamaninda yonetilebilmesi icin katalogu 5'ten
   7 anahtara cikarir ve MAKSIMUM_KREDI'nin aciklama/etki alani metnini
   guncel gerceklige gore tazeler.

   KAPSAM: SADECE dbo.YazaAyar. Baska hicbir tabloya (dbo.YazaIslemGecmisi
   dahil) dokunulmaz. Sema degisikligi (ALTER/DROP) YOKTUR.

   IDEMPOTENT: Tekrar tekrar calistirilabilir; INSERT'ler IF NOT EXISTS ile
   korunmustur, UPDATE ayni sonucu uretir.

   NOT (metin karakter seti): Katalogdaki mevcut 5 satirin metinleri
   Yaza/Sql/01_YazaSemaKurulum.sql'de ASCII olarak (Turkce karaktersiz)
   yazilmistir. Tutarlilik ve dosya kodlamasi kaynakli bozulma riskini
   onlemek icin bu betikteki N'...' metinleri de ayni bicimde yazilmistir.

   CALISTIRMA: SSMS uzerinden elle. Bu klasordeki betikleri Claude Code
   CALISTIRMAZ.
   ===================================================================== */
USE [DersSecimDB];
GO

SET NOCOUNT ON;
GO

/* ---------------------------------------------------------------------
   ON KOSUL: dbo.YazaAyar mevcut olmalidir.
   Yoksa once Yaza/Sql/01_YazaSemaKurulum.sql calistirilmalidir.
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.YazaAyar', N'U') IS NULL
BEGIN
    RAISERROR(N'dbo.YazaAyar bulunamadi. Once Yaza/Sql/01_YazaSemaKurulum.sql calistirilmalidir.', 16, 1);
END
GO

/* ---------------------------------------------------------------------
   1) YENI ANAHTAR: KREDI_BONUS_USTUN
   Uygulama ayaridir; bir cekirdek tabloya yazmaz (MAKSIMUM_KREDI ile ayni
   davranis): HedefTablo = N'YazaAyar', HedefKolon = NULL.
   HedefTablo NOT NULL oldugu icin (DF_YazaAyar_HedefTablo) NULL verilemez.
   --------------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.YazaAyar WHERE Anahtar = N'KREDI_BONUS_USTUN')
BEGIN
    INSERT INTO dbo.YazaAyar
        (Anahtar, Deger, VarsayilanDeger, VeriTipi, MinDeger, MaxDeger, Baslik, Aciklama, EtkiAlaniJson, RiskSeviyesi, HedefTablo, HedefKolon)
    VALUES
        (N'KREDI_BONUS_USTUN', N'6', N'6', N'int', N'0', N'12',
         N'Ustun Basari Ek Kredi Hakki',
         N'Ustun basarili ogrencilere (GNO >= 3.00) taninan ek kredi hakki. Taban kredi limitine EKLENIR.',
         N'["Services/KrediLimitiServisi.cs (ustun basari kademesi)","Services/DersSecimServisi.cs (BR-06 kredi kontrolu)","Ortak/Ayarlar.cs (KrediBonusUstun)","Ekran: Ders secim ekrani kredi limiti (E-03), E-04 Secilen Dersler"]',
         2, N'YazaAyar', NULL);
END
GO

/* ---------------------------------------------------------------------
   2) YENI ANAHTAR: KREDI_KISIT_SINAMALI
   --------------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.YazaAyar WHERE Anahtar = N'KREDI_KISIT_SINAMALI')
BEGIN
    INSERT INTO dbo.YazaAyar
        (Anahtar, Deger, VarsayilanDeger, VeriTipi, MinDeger, MaxDeger, Baslik, Aciklama, EtkiAlaniJson, RiskSeviyesi, HedefTablo, HedefKolon)
    VALUES
        (N'KREDI_KISIT_SINAMALI', N'6', N'6', N'int', N'0', N'12',
         N'Sinamali Ogrenci Kredi Kisiti',
         N'Sinamali ogrencilerden (GNO < 2.00) kisilan kredi miktari. Taban kredi limitinden DUSULUR.',
         N'["Services/KrediLimitiServisi.cs (sinamali kademesi)","Services/DersSecimServisi.cs (BR-06 kredi kontrolu)","Ortak/Ayarlar.cs (KrediKisitSinamali)","Ekran: Ders secim ekrani kredi limiti (E-03), E-04 Secilen Dersler"]',
         2, N'YazaAyar', NULL);
END
GO

/* ---------------------------------------------------------------------
   3) MEVCUT ANAHTAR GUNCELLEMESI: MAKSIMUM_KREDI
   Satir SILINMEZ, yalnizca Aciklama ve EtkiAlaniJson guncellenir.
   Deger / VarsayilanDeger / Min / Max / RiskSeviyesi / Hedef* DEGISMEZ -
   canli deger EZILMEZ.

   GEREKCE: YAZA, ayarin etkisini kullaniciya bu metinden anlatiyor. Artik
   MAKSIMUM_KREDI tum kredi kademelerinin TABANI oldugundan, eski metin
   birakilirsa ajan kullaniciya yanlis bilgi verir.
   --------------------------------------------------------------------- */
UPDATE dbo.YazaAyar
SET Aciklama      = N'Kredi limiti tabani. Bu deger degistiginde tum kademeler (sinamali, normal, ustun basari) birlikte kayar. Bekleyen ve onaylanan dersler bu toplama dahildir.',
    EtkiAlaniJson = N'["Services/KrediLimitiServisi.cs (tum kademelerin tabani)","Services/DersSecimServisi.cs (BR-06 kredi kontrolu)","Services/DersServisi.cs (ders kredisi artirma validasyonu)","Models/ViewModels/DersSecimViewModel.cs (KalanKredi hesabi)","Controllers/OgrenciDersController.cs (JSON yaniti)","Ortak/Ayarlar.cs (MaksimumKredi)","Ekran: E-03 Ders Secimi, E-04 Secilen Dersler"]',
    GuncellemeTarihi = GETDATE()
WHERE Anahtar = N'MAKSIMUM_KREDI';
GO

/* ---------------------------------------------------------------------
   DOGRULAMA (yorum olarak birakilmistir - elle calistirin)
   Kolon adi dbo.YazaAyar'da "AyarID"dir (bkz. 01_YazaSemaKurulum.sql).

   SELECT Anahtar, Deger, Aciklama FROM dbo.YazaAyar ORDER BY AyarID;
   -- 7 satir donmeli:
   --   MAKSIMUM_KREDI (aciklamasi guncellenmis), CAKISMA_KONTROLU_AKTIF,
   --   GIRIS_MAKS_DENEME, SECIM_MANUEL_KAPALI, SECIM_BITIS_TARIHI,
   --   KREDI_BONUS_USTUN (6), KREDI_KISIT_SINAMALI (6)
   --------------------------------------------------------------------- */
