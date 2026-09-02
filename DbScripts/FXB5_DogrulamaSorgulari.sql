/* =====================================================================
   FXB5 — NOT MOTORU DOĞRULAMA SORGULARI
   =====================================================================
   Bu dosya SADECE SELECT içerir. INSERT / UPDATE / DELETE / ALTER / DROP
   YOKTUR ve eklenmemelidir. Veriyi hiçbir şekilde değiştirmez.

   Kullanım: SSMS'te DersSecimDB üzerinde sorguları TEK TEK çalıştırın.
   🔴 ile işaretli sorguların HEPSİ SIFIR SATIR DÖNMELİDİR (S1, S7, S8, S9
   hariç — onlar bilgi/inceleme amaçlıdır).

   Sabitler (koddan):
     SecimDurumu.Onaylandi        = 2
     KOSULLU_GECME_GNO_BARAJI     = 2.00
     SINAV_AGIRLIK_TOPLAMI        = 100
     GNO geçerli aralık           = 0.00 - 4.00
   ===================================================================== */


/* ---------------------------------------------------------------------
   S1. HARF NOTU DAĞILIMI
   BEKLENEN: Bilgi amaçlıdır, sıfır satır beklenmez. Harf başına öğrenci
   sayısı görünür. Dağılımda beklenmedik bir yığılma (ör. herkes FF veya
   herkes GR) varsa hesaplama veya puan girişi hatalıdır.
   --------------------------------------------------------------------- */
SELECT
    h.Harf,
    h.Katsayi,
    h.AltBarem,
    h.UstBarem,
    h.GnoyaKatilirMi,
    COUNT(*)                AS KayitSayisi,
    SUM(CASE WHEN s.IsSealed = 1 THEN 1 ELSE 0 END) AS MuhurluKayit
FROM DersNotSonuclari s
INNER JOIN HarfNotlari h ON h.HarfNotuID = s.HarfNotuID
WHERE s.AktifMi = 1
GROUP BY h.Harf, h.Katsayi, h.AltBarem, h.UstBarem, h.GnoyaKatilirMi, h.Sira
ORDER BY h.Sira;
GO


/* ---------------------------------------------------------------------
   S2. 🔴 BAREM SINIRI DENETİMİ
   HamBasariNotu, atanmış olduğu harfin AltBarem-UstBarem aralığının
   DIŞINDA kalan kayıtlar.
   BEKLENEN: SIFIR SATIR.
   Satır dönerse: ya barem tablosu mühürlemeden SONRA değiştirilmiştir
   (mühürlü kayıt eski bareme göre hesaplanmıştır), ya da HarfNotuServisi
   .HarfNotuAta eşlemesi bozulmuştur. Barems NULL olan kayıtlar (GR) bu
   denetimin dışındadır — onların ham notu da NULL olmalıdır (bkz. S10).
   --------------------------------------------------------------------- */
SELECT
    s.SonucID,
    s.SecimID,
    o.OgrenciNo,
    d.DersKodu,
    s.HamBasariNotu,
    h.Harf,
    h.AltBarem,
    h.UstBarem,
    s.IsSealed,
    s.HesaplamaTarihi
FROM DersNotSonuclari s
INNER JOIN HarfNotlari   h  ON h.HarfNotuID = s.HarfNotuID
INNER JOIN DersSecimleri ds ON ds.SecimID   = s.SecimID
INNER JOIN Dersler       d  ON d.DersID     = ds.DersID
INNER JOIN Ogrenciler    o  ON o.OgrenciID  = ds.OgrenciID
WHERE s.AktifMi = 1
  AND s.HamBasariNotu IS NOT NULL
  AND h.AltBarem IS NOT NULL
  AND h.UstBarem IS NOT NULL
  AND (s.HamBasariNotu < h.AltBarem OR s.HamBasariNotu > h.UstBarem)
ORDER BY d.DersKodu, o.OgrenciNo;
GO


/* ---------------------------------------------------------------------
   S3. 🔴 YETİM KAYIT DENETİMİ
   HamBasariNotu dolu ama HarfNotuID NULL olan kayıtlar.
   BEKLENEN: SIFIR SATIR.
   Satır dönerse: hesaplama yarıda kesilmiş veya harf ataması yapılmadan
   ham not yazılmıştır. Bu kayıtlar GNO'ya GİRMEZ (GnoServisi HarfNotuID
   NULL olanları filtreler), yani öğrencinin ortalaması sessizce eksik
   hesaplanır — bu yüzden kritiktir.
   --------------------------------------------------------------------- */
SELECT
    s.SonucID,
    s.SecimID,
    o.OgrenciNo,
    d.DersKodu,
    s.HamBasariNotu,
    s.HarfNotuID,
    s.Katsayi,
    s.IsSealed,
    s.HesaplamaTarihi
FROM DersNotSonuclari s
INNER JOIN DersSecimleri ds ON ds.SecimID  = s.SecimID
INNER JOIN Dersler       d  ON d.DersID    = ds.DersID
INNER JOIN Ogrenciler    o  ON o.OgrenciID = ds.OgrenciID
WHERE s.AktifMi = 1
  AND s.HamBasariNotu IS NOT NULL
  AND s.HarfNotuID IS NULL
ORDER BY d.DersKodu, o.OgrenciNo;
GO


/* ---------------------------------------------------------------------
   S4. 🔴 GNO SINIR DENETİMİ
   Gno veya Ano değeri 0.00 - 4.00 aralığının dışında olan özet kayıtları.
   BEKLENEN: SIFIR SATIR.
   Satır dönerse: harf notu katsayıları (HarfNotlari.Katsayi) veya ders
   kredileri (Dersler.Kredi) hatalıdır. GnoServisi.GnoSinirKontrol bu
   durumda kaydı yazmayı reddeder; yine de satır varsa kayıt bu denetim
   eklenmeden ÖNCE yazılmış demektir.
   --------------------------------------------------------------------- */
SELECT
    z.OzetID,
    o.OgrenciNo,
    dn.DonemAd,
    z.Ano,
    z.Gno,
    z.DonemAkts,
    z.KazanilanAkts,
    z.KumulatifAkts,
    z.HesaplamaTarihi
FROM OgrenciDonemOzetleri z
INNER JOIN Ogrenciler o  ON o.OgrenciID = z.OgrenciID
INNER JOIN Donemler   dn ON dn.DonemID  = z.DonemID
WHERE z.AktifMi = 1
  AND (
        (z.Gno IS NOT NULL AND (z.Gno < 0.00 OR z.Gno > 4.00))
     OR (z.Ano IS NOT NULL AND (z.Ano < 0.00 OR z.Ano > 4.00))
      )
ORDER BY o.OgrenciNo, dn.AkademikYil, dn.DonemTipi;
GO


/* ---------------------------------------------------------------------
   S5. 🔴 KISMİ MÜHÜR DENETİMİ
   Aynı DersID içinde hem IsSealed=1 hem IsSealed=0 sonucu olan dersler.
   BEKLENEN: SIFIR SATIR.
   Mühür ya dersin TAMAMINA atılır ya da hiç atılmaz (NotServisi
   .DersiMuhurle tek transaction + tek eksik sonuçta iptal). Satır dönerse
   yarım mühürlenmiş bir ders vardır: bir kısmı öğrenciye ilan edilmiş,
   bir kısmı hâlâ düzenlenebilir durumdadır.
   --------------------------------------------------------------------- */
SELECT
    d.DersID,
    d.DersKodu,
    d.DersAd,
    dn.DonemAd,
    SUM(CASE WHEN s.IsSealed = 1 THEN 1 ELSE 0 END) AS MuhurluSayi,
    SUM(CASE WHEN s.IsSealed = 0 THEN 1 ELSE 0 END) AS MuhursuzSayi,
    COUNT(*)                                        AS ToplamSonuc
FROM DersNotSonuclari s
INNER JOIN DersSecimleri ds ON ds.SecimID = s.SecimID
INNER JOIN Dersler       d  ON d.DersID   = ds.DersID
INNER JOIN Donemler      dn ON dn.DonemID = d.DonemID
WHERE s.AktifMi = 1
  AND ds.AktifMi = 1
  AND ds.DurumID = 2          -- SecimDurumu.Onaylandi
GROUP BY d.DersID, d.DersKodu, d.DersAd, dn.DonemAd
HAVING SUM(CASE WHEN s.IsSealed = 1 THEN 1 ELSE 0 END) > 0
   AND SUM(CASE WHEN s.IsSealed = 0 THEN 1 ELSE 0 END) > 0
ORDER BY d.DersKodu;
GO


/* ---------------------------------------------------------------------
   S6. 🔴 KOŞULLU GEÇME TUTARLILIĞI
   KosulluMu (DC/DD) harfli dersler, öğrencinin EN SON dönem özetindeki
   GNO'suna göre işaretlenmelidir:
       GNO >= 2.00  -> BasariliMi = 1
       GNO <  2.00  -> BasariliMi = 0
   Bu sorgu her iki yöndeki tutarsızlığı da (ve BasariliMi NULL kalmış
   koşullu dersleri) listeler.
   BEKLENEN: SIFIR SATIR.
   Satır dönerse: mühürlemeden sonra GNO adımı (MuhurSonrasiGnoGuncelle)
   çalışmamıştır → AdminNot ekranından "Dönem Geneli Yeniden Hesapla"
   çalıştırılmalıdır.
   --------------------------------------------------------------------- */
WITH SonDonemOzeti AS (
    SELECT
        z.OgrenciID,
        z.Gno,
        ROW_NUMBER() OVER (
            PARTITION BY z.OgrenciID
            ORDER BY dn.AkademikYil DESC, dn.DonemTipi DESC, dn.DonemID DESC
        ) AS Sira
    FROM OgrenciDonemOzetleri z
    INNER JOIN Donemler dn ON dn.DonemID = z.DonemID
    WHERE z.AktifMi = 1
)
SELECT
    o.OgrenciNo,
    d.DersKodu,
    h.Harf,
    s.BasariliMi,
    sd.Gno                    AS GuncelGno,
    CASE
        WHEN sd.Gno IS NULL             THEN 'GNO hesaplanmamış'
        WHEN sd.Gno >= 2.00             THEN 'BasariliMi = 1 OLMALI'
        ELSE                                 'BasariliMi = 0 OLMALI'
    END                       AS Beklenen
FROM DersNotSonuclari s
INNER JOIN HarfNotlari    h  ON h.HarfNotuID = s.HarfNotuID
INNER JOIN DersSecimleri  ds ON ds.SecimID   = s.SecimID
INNER JOIN Dersler        d  ON d.DersID     = ds.DersID
INNER JOIN Ogrenciler     o  ON o.OgrenciID  = ds.OgrenciID
LEFT  JOIN SonDonemOzeti  sd ON sd.OgrenciID = ds.OgrenciID AND sd.Sira = 1
WHERE s.AktifMi = 1
  AND ds.AktifMi = 1
  AND h.KosulluMu = 1
  AND (
        s.BasariliMi IS NULL
     OR (sd.Gno IS NOT NULL AND sd.Gno >= 2.00 AND s.BasariliMi = 0)
     OR (sd.Gno IS NOT NULL AND sd.Gno <  2.00 AND s.BasariliMi = 1)
      )
ORDER BY o.OgrenciNo, d.DersKodu;
GO


/* ---------------------------------------------------------------------
   S7. 🔴 GNO ELLE DOĞRULAMA (TEK ÖĞRENCİ)
   Aşağıdaki @OgrenciID değerini kontrol etmek istediğiniz öğrenciyle
   değiştirin. Sorgu, GNO'ya giren dersleri ders ders listeler; en alttaki
   toplam satırı Σ(Katsayi × Kredi) / Σ(Kredi) hesabını gösterir.
   BEKLENEN: Son satırdaki "HesaplananGno" değeri, OgrenciDonemOzetleri
   tablosundaki EN SON dönemin Gno değeriyle AYNI olmalıdır (2 hane).
   NOT: Tekrar edilen dersler için SADECE EN SON deneme sayılır (koddaki
   kural ile aynı); elenen denemeler ikinci sonuç kümesinde listelenir.
   --------------------------------------------------------------------- */
DECLARE @OgrenciID INT = 1;   -- <<< kontrol edilecek öğrenci

;WITH GnoAdaylari AS (
    SELECT
        s.SonucID,
        d.DersKodu,
        d.DersAd,
        d.Kredi,
        h.Harf,
        ISNULL(s.Katsayi, h.Katsayi) AS EtkinKatsayi,
        dn.DonemAd,
        ROW_NUMBER() OVER (
            PARTITION BY d.DersKodu
            ORDER BY dn.AkademikYil DESC, dn.DonemTipi DESC, dn.DonemID DESC
        ) AS DenemeSirasi
    FROM DersNotSonuclari s
    INNER JOIN HarfNotlari   h  ON h.HarfNotuID = s.HarfNotuID
    INNER JOIN DersSecimleri ds ON ds.SecimID   = s.SecimID
    INNER JOIN Dersler       d  ON d.DersID     = ds.DersID
    INNER JOIN Donemler      dn ON dn.DonemID   = ds.DonemID
    WHERE s.AktifMi = 1
      AND ds.AktifMi = 1
      AND ds.OgrenciID = @OgrenciID
      AND s.HarfNotuID IS NOT NULL
      AND h.GnoyaKatilirMi = 1          -- MU / W / I gibi harfler hariç
      AND d.Kredi > 0
      -- Katsayısı hiç bulunamayan satır koddaki OrtalamaHesapla'da da atlanır
      -- (hem paydan hem paydadan düşer); burada da atlanmalı ki sonuç birebir eşleşsin.
      AND ISNULL(s.Katsayi, h.Katsayi) IS NOT NULL
)
SELECT
    DersKodu,
    DersAd,
    DonemAd,
    Harf,
    EtkinKatsayi,
    Kredi,
    CAST(EtkinKatsayi * Kredi AS DECIMAL(10,2)) AS KatsayiCarpiKredi
FROM GnoAdaylari
WHERE DenemeSirasi = 1
UNION ALL
SELECT
    'TOPLAM', NULL, NULL, NULL, NULL,
    SUM(Kredi),
    CAST(SUM(EtkinKatsayi * Kredi) AS DECIMAL(10,2))
FROM GnoAdaylari
WHERE DenemeSirasi = 1;

-- Nihai bölüm (bu değer OgrenciDonemOzetleri.Gno ile eşleşmelidir):
;WITH GnoAdaylari2 AS (
    SELECT
        d.Kredi,
        ISNULL(s.Katsayi, h.Katsayi) AS EtkinKatsayi,
        ROW_NUMBER() OVER (
            PARTITION BY d.DersKodu
            ORDER BY dn.AkademikYil DESC, dn.DonemTipi DESC, dn.DonemID DESC
        ) AS DenemeSirasi
    FROM DersNotSonuclari s
    INNER JOIN HarfNotlari   h  ON h.HarfNotuID = s.HarfNotuID
    INNER JOIN DersSecimleri ds ON ds.SecimID   = s.SecimID
    INNER JOIN Dersler       d  ON d.DersID     = ds.DersID
    INNER JOIN Donemler      dn ON dn.DonemID   = ds.DonemID
    WHERE s.AktifMi = 1
      AND ds.AktifMi = 1
      AND ds.OgrenciID = @OgrenciID
      AND s.HarfNotuID IS NOT NULL
      AND h.GnoyaKatilirMi = 1
      AND d.Kredi > 0
      AND ISNULL(s.Katsayi, h.Katsayi) IS NOT NULL
)
SELECT
    SUM(EtkinKatsayi * Kredi)                                       AS ToplamAgirlikliPuan,
    SUM(Kredi)                                                      AS ToplamKredi,
    CAST(SUM(EtkinKatsayi * Kredi) / NULLIF(SUM(Kredi), 0) AS DECIMAL(10,4)) AS HesaplananGno_4Hane,
    ROUND(SUM(EtkinKatsayi * Kredi) / NULLIF(SUM(Kredi), 0), 2)      AS HesaplananGno
FROM GnoAdaylari2
WHERE DenemeSirasi = 1;

-- Kayıtlı GNO (karşılaştırma için):
SELECT TOP 1
    z.Gno AS KayitliGno,
    dn.DonemAd,
    z.HesaplamaTarihi
FROM OgrenciDonemOzetleri z
INNER JOIN Donemler dn ON dn.DonemID = z.DonemID
WHERE z.OgrenciID = @OgrenciID
  AND z.AktifMi = 1
ORDER BY dn.AkademikYil DESC, dn.DonemTipi DESC, dn.DonemID DESC;
GO


/* ---------------------------------------------------------------------
   S8. 🔴 TEKRAR EDİLEN DERS DENETİMİ
   Aynı öğrencinin aynı DersKodu'nu birden fazla dönemde aldığı kayıtlar.
   "EnSonMu = 1" olan satır GNO'ya giren denemedir; diğerleri transkriptte
   görünür ama GNO'ya GİRMEZ.
   BEKLENEN: Sıfır satır ZORUNLU DEĞİLDİR (tekrar normaldir). Kontrol
   edilecek şey: her DersKodu için EnSonMu=1 olan TEK bir satır olması ve
   bunun gerçekten kronolojik olarak en son dönem olması.
   --------------------------------------------------------------------- */
WITH Denemeler AS (
    SELECT
        o.OgrenciNo,
        ds.OgrenciID,
        d.DersKodu,
        d.DersAd,
        dn.DonemAd,
        dn.AkademikYil,
        dn.DonemTipi,
        dn.DonemID,
        h.Harf,
        ISNULL(s.Katsayi, h.Katsayi) AS EtkinKatsayi,
        COUNT(*) OVER (PARTITION BY ds.OgrenciID, d.DersKodu) AS DenemeSayisi,
        ROW_NUMBER() OVER (
            PARTITION BY ds.OgrenciID, d.DersKodu
            ORDER BY dn.AkademikYil DESC, dn.DonemTipi DESC, dn.DonemID DESC
        ) AS Sira
    FROM DersNotSonuclari s
    INNER JOIN HarfNotlari   h  ON h.HarfNotuID = s.HarfNotuID
    INNER JOIN DersSecimleri ds ON ds.SecimID   = s.SecimID
    INNER JOIN Dersler       d  ON d.DersID     = ds.DersID
    INNER JOIN Donemler      dn ON dn.DonemID   = ds.DonemID
    INNER JOIN Ogrenciler    o  ON o.OgrenciID  = ds.OgrenciID
    WHERE s.AktifMi = 1
      AND ds.AktifMi = 1
      AND s.HarfNotuID IS NOT NULL
)
SELECT
    OgrenciNo,
    DersKodu,
    DersAd,
    DonemAd,
    AkademikYil,
    DonemTipi,
    Harf,
    EtkinKatsayi,
    DenemeSayisi,
    CASE WHEN Sira = 1 THEN 1 ELSE 0 END AS EnSonMu
FROM Denemeler
WHERE DenemeSayisi > 1
ORDER BY OgrenciNo, DersKodu, AkademikYil DESC, DonemTipi DESC;
GO


/* ---------------------------------------------------------------------
   S9. MÜHÜRLÜ DERS / ÖĞRENCİ SAYILARI ÖZETİ
   BEKLENEN: Bilgi amaçlıdır. Dönem bazında kaç dersin mühürlendiği ve kaç
   öğrenci kaydının ilan edildiği görünür. "MuhurluDers + MuhursuzDers"
   toplamı, o dönemde onaylı öğrencisi olan aktif ders sayısına eşit olmalıdır.
   --------------------------------------------------------------------- */
WITH DersMuhurDurumu AS (
    SELECT
        d.DersID,
        d.DonemID,
        COUNT(*)                                        AS SonucSayisi,
        SUM(CASE WHEN s.IsSealed = 1 THEN 1 ELSE 0 END) AS MuhurluSonuc
    FROM DersNotSonuclari s
    INNER JOIN DersSecimleri ds ON ds.SecimID = s.SecimID
    INNER JOIN Dersler       d  ON d.DersID   = ds.DersID
    WHERE s.AktifMi = 1
      AND ds.AktifMi = 1
      AND ds.DurumID = 2
    GROUP BY d.DersID, d.DonemID
)
SELECT
    dn.DonemAd,
    dn.AkademikYil,
    dn.KapatildiMi                                                       AS DonemMuhurlu,
    COUNT(*)                                                             AS SonucuOlanDers,
    SUM(CASE WHEN m.MuhurluSonuc = m.SonucSayisi THEN 1 ELSE 0 END)      AS TamMuhurluDers,
    SUM(CASE WHEN m.MuhurluSonuc = 0 THEN 1 ELSE 0 END)                  AS HicMuhursuzDers,
    SUM(CASE WHEN m.MuhurluSonuc > 0
              AND m.MuhurluSonuc < m.SonucSayisi THEN 1 ELSE 0 END)      AS KISMI_MUHURLU_DERS,
    SUM(m.MuhurluSonuc)                                                  AS MuhurluOgrenciKaydi,
    SUM(m.SonucSayisi)                                                   AS ToplamOgrenciKaydi
FROM DersMuhurDurumu m
INNER JOIN Donemler dn ON dn.DonemID = m.DonemID
GROUP BY dn.DonemAd, dn.AkademikYil, dn.DonemTipi, dn.KapatildiMi
ORDER BY dn.AkademikYil DESC, dn.DonemTipi DESC;
GO


/* ---------------------------------------------------------------------
   S10. 🔴 GR DENETİMİ
   Dersin HİÇBİR değerlendirme bileşenine puanı olmayan öğrencilerin harf
   notu 'GR' olmalı ve HamBasariNotu NULL kalmalıdır. Bu sorgu kuralı
   İKİ YÖNDE de bozan kayıtları listeler:
     (a) Hiç puanı yok ama harfi GR değil,
     (b) Harfi GR ama en az bir puanı var.
   BEKLENEN: SIFIR SATIR.
   --------------------------------------------------------------------- */
WITH PuanDurumu AS (
    SELECT
        s.SonucID,
        s.SecimID,
        s.HamBasariNotu,
        h.Harf,
        o.OgrenciNo,
        d.DersKodu,
        (
            SELECT COUNT(*)
            FROM Notlar n
            INNER JOIN Sinavlar sv ON sv.SinavID = n.SinavID
            WHERE n.SecimID = s.SecimID
              AND n.AktifMi = 1
              AND sv.AktifMi = 1
              AND sv.DersID = ds.DersID
              AND n.Puan IS NOT NULL
        ) AS GirilmisPuanSayisi
    FROM DersNotSonuclari s
    INNER JOIN HarfNotlari   h  ON h.HarfNotuID = s.HarfNotuID
    INNER JOIN DersSecimleri ds ON ds.SecimID   = s.SecimID
    INNER JOIN Dersler       d  ON d.DersID     = ds.DersID
    INNER JOIN Ogrenciler    o  ON o.OgrenciID  = ds.OgrenciID
    WHERE s.AktifMi = 1
      AND ds.AktifMi = 1
)
SELECT
    OgrenciNo,
    DersKodu,
    Harf,
    HamBasariNotu,
    GirilmisPuanSayisi,
    CASE
        WHEN GirilmisPuanSayisi = 0 AND Harf <> 'GR' THEN 'Hic puani yok ama harf GR degil'
        ELSE                                              'Harf GR ama puani var'
    END AS Ihlal
FROM PuanDurumu
WHERE (GirilmisPuanSayisi = 0 AND Harf <> 'GR')
   OR (GirilmisPuanSayisi > 0 AND Harf =  'GR')
ORDER BY DersKodu, OgrenciNo;
GO
