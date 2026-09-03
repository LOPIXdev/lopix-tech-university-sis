use DersSecimDB

/* ADIM 2 */

SET NOCOUNT ON;

SET IDENTITY_INSERT dbo.Fakulteler ON;

INSERT INTO dbo.Fakulteler (FakulteID, FakulteKodu, FakulteAd, FakulteTipi, AktifMi, OlusturmaTarihi, GuncellemeTarihi)
VALUES
(1, N'MUH',  N'Mühendislik Fakültesi',                  1, 1, '2016-03-14 10:22:41', '2024-09-12 11:45:10'),
(2, N'FEF',  N'Fen-Edebiyat Fakültesi',                 1, 1, '2016-05-20 14:05:18', NULL),
(3, N'IIBF', N'İktisadi ve İdari Bilimler Fakültesi',   1, 1, '2016-09-01 09:30:00', '2025-01-15 16:20:05'),
(4, N'SBF',  N'Sağlık Bilimleri Fakültesi',             1, 1, '2017-02-11 15:40:22', NULL),
(5, N'EGF',  N'Eğitim Fakültesi',                       1, 1, '2017-06-19 11:15:33', NULL),
(6, N'MTF',  N'Mimarlık ve Tasarım Fakültesi',          1, 1, '2017-11-03 13:50:49', '2024-11-20 10:05:30'),
(7, N'UMYO', N'Uygulamalı Bilimler Meslek Yüksekokulu', 4, 1, '2025-04-18 14:15:32', NULL);

SET IDENTITY_INSERT dbo.Fakulteler OFF;

SELECT COUNT(*) AS FakulteSayisi FROM dbo.Fakulteler;

/* ADIM 3 */

SET NOCOUNT ON;

SET IDENTITY_INSERT dbo.Bolumler ON;

INSERT INTO dbo.Bolumler (BolumID, BolumKodu, BolumAd, FakulteID, AktifMi, OlusturmaTarihi, GuncellemeTarihi)
VALUES
(1,  N'BLM', N'Bilgisayar Mühendisliği',                  1,    1, '2015-04-12 09:15:20', '2024-10-05 14:22:10'),
(2,  N'EEM', N'Elektrik-Elektronik Mühendisliği',         1,    1, '2015-06-20 11:30:45', NULL),
(3,  N'MAK', N'Makine Mühendisliği',                      1,    1, '2015-09-08 14:10:12', NULL),
(4,  N'YZM', N'Yazılım Mühendisliği',                     1,    1, '2024-02-14 10:00:00', '2024-09-18 16:45:00'),
(5,  N'MAT', N'Matematik',                                2,    1, '2015-03-25 15:40:10', NULL),
(6,  N'PSI', N'Psikoloji',                                2,    1, '2016-01-18 10:25:33', '2025-02-10 11:12:00'),
(7,  N'MTB', N'Mütercim-Tercümanlık (İngilizce)',         2,    1, '2024-03-05 13:45:20', NULL),
(8,  N'ISL', N'İşletme',                                  3,    1, '2015-05-14 09:00:00', NULL),
(9,  N'IKT', N'İktisat',                                  3,    1, '2015-07-22 16:30:15', '2024-11-04 15:20:30'),
(10, N'ULI', N'Uluslararası İlişkiler',                   3,    1, '2016-02-29 11:15:00', NULL),
(11, N'SBK', N'Siyaset Bilimi ve Kamu Yönetimi',          3,    1, '2024-04-12 09:40:18', NULL),
(12, N'HEM', N'Hemşirelik',                               4,    1, '2015-10-15 14:50:22', NULL),
(13, N'BES', N'Beslenme ve Diyetetik',                    4,    1, '2016-04-08 10:10:05', '2025-01-20 13:35:40'),
(14, N'FTR', N'Fizyoterapi ve Rehabilitasyon',            4,    1, '2024-05-02 15:25:40', NULL),
(15, N'RPD', N'Rehberlik ve Psikolojik Danışmanlık',      5,    1, '2015-11-20 12:00:00', NULL),
(16, N'OKO', N'Okul Öncesi Öğretmenliği',                 5,    1, '2024-03-28 11:50:15', NULL),
(17, N'MIM', N'Mimarlık',                                 6,    1, '2016-05-18 14:15:30', '2024-12-15 10:40:00'),
(18, N'ICM', N'İç Mimarlık ve Çevre Tasarımı',            6,    1, '2024-04-20 16:10:00', NULL),
(19, N'BPR', N'Bilgisayar Programcılığı',                 7,    1, '2025-03-10 10:30:00', NULL),
(20, N'ISY', N'İşletme Yönetimi',                         7,    1, '2025-03-22 14:45:10', NULL),
(21, N'ELK', N'Elektronik Teknolojisi',                   7,    1, '2025-04-05 09:20:40', NULL),
(22, N'TIB', N'Tıbbi Dokümantasyon ve Sekreterlik',       7,    1, '2025-05-12 11:15:55', NULL),
(23, N'ORT', N'Ortak Dersler Bölümü',                     NULL, 1, '2015-01-10 08:30:00', NULL);

SET IDENTITY_INSERT dbo.Bolumler OFF;

SELECT COUNT(*) AS BolumSayisi, 
       SUM(CASE WHEN FakulteID IS NULL THEN 1 ELSE 0 END) AS FakultesizBolum 
FROM dbo.Bolumler;

/* ADIM 4 */

SET NOCOUNT ON;

SET IDENTITY_INSERT dbo.Donemler ON;

INSERT INTO dbo.Donemler (
    DonemID, DonemAd, AkademikYil, DonemTipi, BaslangicTarihi, BitisTarihi,
    SecimBaslangicTarihi, SecimBitisTarihi, NotGirisBaslangicTarihi, NotGirisBitisTarihi,
    KapatildiMi, AktifMi, KapatilmaTarihi, KapatanKullaniciID, SecimManuelKapali
)
VALUES
(1,  N'2017-2018 Güz',   N'2017-2018', 1, '2017-09-18', '2018-01-19', '2017-09-04 09:00', '2017-09-15 17:00', '2018-01-12 09:00', '2018-02-02 23:59', 1, 0, '2018-02-09 16:30', 1, 0),
(2,  N'2017-2018 Bahar', N'2017-2018', 2, '2018-02-12', '2018-06-08', '2018-01-29 09:00', '2018-02-09 17:00', '2018-06-01 09:00', '2018-06-22 23:59', 1, 0, '2018-06-29 16:30', 1, 0),
(3,  N'2018-2019 Güz',   N'2018-2019', 1, '2018-09-17', '2019-01-18', '2018-09-03 09:00', '2018-09-14 17:00', '2019-01-11 09:00', '2019-02-01 23:59', 1, 0, '2019-02-08 16:30', 1, 0),
(4,  N'2018-2019 Bahar', N'2018-2019', 2, '2019-02-11', '2019-06-07', '2019-01-28 09:00', '2019-02-08 17:00', '2019-05-31 09:00', '2019-06-21 23:59', 1, 0, '2019-06-28 16:30', 1, 0),
(5,  N'2019-2020 Güz',   N'2019-2020', 1, '2019-09-16', '2020-01-17', '2019-09-02 09:00', '2019-09-13 17:00', '2020-01-10 09:00', '2020-01-31 23:59', 1, 0, '2020-02-07 16:30', 1, 0),
(6,  N'2019-2020 Bahar', N'2019-2020', 2, '2020-02-10', '2020-06-05', '2020-01-27 09:00', '2020-02-07 17:00', '2020-05-29 09:00', '2020-06-19 23:59', 1, 0, '2020-06-26 16:30', 1, 0),
(7,  N'2020-2021 Güz',   N'2020-2021', 1, '2020-09-21', '2021-01-22', '2020-09-07 09:00', '2020-09-18 17:00', '2021-01-15 09:00', '2021-02-05 23:59', 1, 0, '2021-02-12 16:30', 1, 0),
(8,  N'2020-2021 Bahar', N'2020-2021', 2, '2021-02-15', '2021-06-11', '2021-02-01 09:00', '2021-02-12 17:00', '2021-06-04 09:00', '2021-06-25 23:59', 1, 0, '2021-07-02 16:30', 1, 0),
(9,  N'2021-2022 Güz',   N'2021-2022', 1, '2021-09-20', '2022-01-21', '2021-09-06 09:00', '2021-09-17 17:00', '2022-01-14 09:00', '2022-02-04 23:59', 1, 0, '2022-02-11 16:30', 1, 0),
(10, N'2021-2022 Bahar', N'2021-2022', 2, '2022-02-14', '2022-06-10', '2022-01-31 09:00', '2022-02-11 17:00', '2022-06-03 09:00', '2022-06-24 23:59', 1, 0, '2022-07-01 16:30', 1, 0),
(11, N'2022-2023 Güz',   N'2022-2023', 1, '2022-09-19', '2023-01-20', '2022-09-05 09:00', '2022-09-16 17:00', '2023-01-13 09:00', '2023-02-03 23:59', 1, 0, '2023-02-10 16:30', 1, 0),
(12, N'2022-2023 Bahar', N'2022-2023', 2, '2023-02-13', '2023-06-09', '2023-01-30 09:00', '2023-02-10 17:00', '2023-06-02 09:00', '2023-06-23 23:59', 1, 0, '2023-06-30 16:30', 1, 0),
(13, N'2023-2024 Güz',   N'2023-2024', 1, '2023-09-18', '2024-01-19', '2023-09-04 09:00', '2023-09-15 17:00', '2024-01-12 09:00', '2024-02-02 23:59', 1, 0, '2024-02-09 16:30', 1, 0),
(14, N'2023-2024 Bahar', N'2023-2024', 2, '2024-02-12', '2024-06-07', '2024-01-29 09:00', '2024-02-09 17:00', '2024-05-31 09:00', '2024-06-21 23:59', 1, 0, '2024-06-28 16:30', 1, 0),
(15, N'2024-2025 Güz',   N'2024-2025', 1, '2024-09-16', '2025-01-17', '2024-09-02 09:00', '2024-09-13 17:00', '2025-01-10 09:00', '2025-01-31 23:59', 1, 0, '2025-02-07 16:30', 1, 0),
(16, N'2024-2025 Bahar', N'2024-2025', 2, '2025-02-10', '2025-06-06', '2025-01-27 09:00', '2025-02-07 17:00', '2025-05-30 09:00', '2025-06-20 23:59', 1, 0, '2025-06-27 16:30', 1, 0),
(17, N'2025-2026 Güz',   N'2025-2026', 1, '2025-09-15', '2026-01-16', '2025-09-01 09:00', '2025-09-12 17:00', '2026-01-09 09:00', '2026-01-30 23:59', 1, 0, '2026-02-06 16:30', 1, 0),
(18, N'2025-2026 Bahar', N'2025-2026', 2, '2026-02-09', '2026-06-05', '2026-01-26 09:00', '2026-02-06 17:00', NULL,              NULL,              0, 0, NULL,              NULL, 0),
(19, N'2026-2027 Güz',   N'2026-2027', 1, '2026-09-21', '2027-01-22', '2026-08-24 09:00', '2026-09-18 17:00', NULL,              NULL,              0, 1, NULL,              NULL, 0);

SET IDENTITY_INSERT dbo.Donemler OFF;

SELECT COUNT(*) AS DonemSayisi,
       SUM(CAST(AktifMi AS INT)) AS AktifDonem,
       SUM(CAST(KapatildiMi AS INT)) AS KapaliDonem
FROM dbo.Donemler; 

/* ADIM 5 */

SET NOCOUNT ON;

SET IDENTITY_INSERT dbo.Kullanicilar ON;

INSERT INTO dbo.Kullanicilar (
    KullaniciID, Eposta, ParolaHash, ParolaSalt, RolID, Ad, Soyad, Telefon,
    AktifMi, SonGirisTarihi, BasarisizGirisSayisi, KilitBitisTarihi, OlusturmaTarihi,
    AnonimMi, AnonimlestirmeTarihi, AnonimlestirmeTalepNo
)
VALUES
(1001, 'kemalettin.arslan@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Kemalettin', N'Arslan', '0532 101 20 01', 1, '2026-09-01 10:20:00', 0, NULL, '2015-02-10 09:14:00', 0, NULL, NULL),
(1002, 'serap.tan@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Serap', N'Tan', '0533 101 20 02', 1, '2026-08-28 14:15:00', 0, NULL, '2016-04-15 11:20:00', 0, NULL, NULL),
(1003, 'baris.cetin@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Barış', N'Çetin', '0535 101 20 03', 1, '2026-08-30 09:45:00', 0, NULL, '2018-09-01 10:00:00', 0, NULL, NULL),
(1004, 'gulsah.erdem@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Gülşah', N'Erdem', '0542 101 20 04', 1, '2026-09-02 08:30:00', 0, NULL, '2020-02-15 15:30:00', 0, NULL, NULL),
(1005, 'metin.kocyigit@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Metin', N'Koçyiğit', '0532 102 20 05', 1, '2026-08-27 16:40:00', 0, NULL, '2015-03-12 10:15:00', 0, NULL, NULL),
(1006, 'nesrin.akca@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Nesrin', N'Akça', '0533 102 20 06', 1, '2026-08-29 11:10:00', 0, NULL, '2017-01-20 14:00:00', 0, NULL, NULL),
(1007, 'cenk.karahan@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Cenk', N'Karahan', '0535 102 20 07', 1, '2026-09-01 13:25:00', 0, NULL, '2019-06-11 09:30:00', 0, NULL, NULL),
(1008, 'pinar.yaman@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Pınar', N'Yaman', '0542 102 20 08', 1, '2026-08-25 15:50:00', 0, NULL, '2021-09-15 16:45:00', 0, NULL, NULL),
(1009, 'harun.sonmez@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Harun', N'Sönmez', '0532 103 20 09', 1, '2026-08-26 10:15:00', 0, NULL, '2015-05-18 08:45:00', 0, NULL, NULL),
(1010, 'levent.guner@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Levent', N'Güner', '0533 103 20 10', 1, '2026-08-31 14:00:00', 0, NULL, '2016-10-25 13:10:00', 0, NULL, NULL),
(1011, 'filiz.bozkurt@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Filiz', N'Bozkurt', '0535 103 20 11', 1, '2026-08-28 09:20:00', 0, NULL, '2018-03-14 11:00:00', 0, NULL, NULL),
(1012, 'erhan.simsek@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Erhan', N'Şimşek', '0542 103 20 12', 1, '2026-09-02 11:05:00', 0, NULL, '2020-11-05 14:20:00', 0, NULL, NULL),
(1013, 'volkan.acar@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Volkan', N'Acar', '0532 104 20 13', 1, '2026-09-01 15:45:00', 0, NULL, '2024-02-10 10:30:00', 0, NULL, NULL),
(1014, 'derya.kurtulus@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Derya', N'Kurtuluş', '0533 104 20 14', 1, '2026-08-29 16:30:00', 0, NULL, '2024-03-01 14:15:00', 0, NULL, NULL),
(1015, 'kaan.polat@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Kaan', N'Polat', '0535 104 20 15', 1, '2026-08-30 11:20:00', 0, NULL, '2024-04-15 09:00:00', 0, NULL, NULL),
(1016, 'seref.gunduz@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Şeref', N'Gündüz', '0532 105 20 16', 1, '2026-08-24 10:00:00', 0, NULL, '2015-01-15 11:45:00', 0, NULL, NULL),
(1017, 'emine.karaca@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Emine', N'Karaca', '0533 105 20 17', 1, '2026-08-26 14:50:00', 0, NULL, '2017-05-20 10:20:00', 0, NULL, NULL),
(1018, 'alperen.bulut@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Alperen', N'Bulut', '0535 105 20 18', 1, '2026-08-31 09:15:00', 0, NULL, '2019-09-10 15:10:00', 0, NULL, NULL),
(1019, 'sevinc.uysal@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Sevinç', N'Uysal', '0542 105 20 19', 1, '2026-09-02 12:30:00', 0, NULL, '2022-02-01 13:40:00', 0, NULL, NULL),
(1020, 'nilufer.celebi@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Nilüfer', N'Çelebi', '0532 106 20 20', 1, '2026-08-27 11:35:00', 0, NULL, '2016-02-12 09:00:00', 0, NULL, NULL),
(1021, 'tarik.kilic@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Tarık', N'Kılıç', '0533 106 20 21', 1, '2026-08-29 15:00:00', 0, NULL, '2018-04-18 14:30:00', 0, NULL, NULL),
(1022, 'banu.sezgin@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Banu', N'Sezgin', '0535 106 20 22', 1, '2026-09-01 09:50:00', 0, NULL, '2020-10-05 10:15:00', 0, NULL, NULL),
(1023, 'fatih.mercan@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Fatih', N'Mercan', '0542 106 20 23', 1, '2026-08-25 13:10:00', 0, NULL, '2022-06-15 16:00:00', 0, NULL, NULL),
(1024, 'meltem.sarikaya@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Meltem', N'Sarıkaya', '0532 107 20 24', 1, '2026-08-28 10:40:00', 0, NULL, '2024-02-20 11:00:00', 0, NULL, NULL),
(1025, 'onur.taspinar@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Onur', N'Taşpınar', '0533 107 20 25', 1, '2026-08-30 16:15:00', 0, NULL, '2024-03-12 15:20:00', 0, NULL, NULL),
(1026, 'zeynep.bilgin@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Zeynep', N'Bilgin', '0535 107 20 26', 1, '2026-09-01 14:10:00', 0, NULL, '2024-04-02 09:30:00', 0, NULL, NULL),
(1027, 'ilhan.varol@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'İlhan', N'Varol', '0532 108 20 27', 1, '2026-08-26 09:15:00', 0, NULL, '2015-06-01 08:30:00', 0, NULL, NULL),
(1028, 'hatice.cakmak@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Hatice', N'Çakmak', '0533 108 20 28', 1, '2026-08-28 13:45:00', 0, NULL, '2017-09-15 14:00:00', 0, NULL, NULL),
(1029, 'guven.candan@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Güven', N'Candan', '0535 108 20 29', 1, '2026-08-31 15:20:00', 0, NULL, '2019-11-20 10:45:00', 0, NULL, NULL),
(1030, 'yasemin.tufekci@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Yasemin', N'Tüfekçi', '0542 108 20 30', 1, '2026-09-02 10:00:00', 0, NULL, '2022-03-10 16:10:00', 0, NULL, NULL),
(1031, 'riza.altun@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Rıza', N'Altun', '0532 109 20 31', 1, '2026-08-25 11:20:00', 0, NULL, '2015-08-10 10:00:00', 0, NULL, NULL),
(1032, 'seda.gocer@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Seda', N'Göçer', '0533 109 20 32', 1, '2026-08-27 15:40:00', 0, NULL, '2018-01-14 13:25:00', 0, NULL, NULL),
(1033, 'orhan.keskin@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Orhan', N'Keskin', '0535 109 20 33', 1, '2026-09-01 16:00:00', 0, NULL, '2020-04-18 09:15:00', 0, NULL, NULL),
(1034, 'nurhan.dagli@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Nurhan', N'Dağlı', '0542 109 20 34', 1, '2026-08-30 14:35:00', 0, NULL, '2022-08-01 15:30:00', 0, NULL, NULL),
(1035, 'mazhar.ornek@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Mazhar', N'Örnek', '0532 110 20 35', 1, '2026-08-24 14:20:00', 0, NULL, '2016-03-05 11:10:00', 0, NULL, NULL),
(1036, 'belma.coskun@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Belma', N'Coşkun', '0533 110 20 36', 1, '2026-08-28 11:50:00', 0, NULL, '2018-06-22 15:40:00', 0, NULL, NULL),
(1037, 'serhat.toprak@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Serhat', N'Toprak', '0535 110 20 37', 1, '2026-08-31 16:10:00', 0, NULL, '2021-02-14 10:20:00', 0, NULL, NULL),
(1038, 'didem.yalcinkaya@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Didem', N'Yalçınkaya', '0542 110 20 38', 1, '2026-09-02 09:15:00', 0, NULL, '2023-05-18 14:00:00', 0, NULL, NULL),
(1039, 'cahit.soylu@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Cahit', N'Soylu', '0532 111 20 39', 1, '2026-08-26 10:30:00', 0, NULL, '2024-03-01 09:45:00', 0, NULL, NULL),
(1040, 'hulya.basaran@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Hülya', N'Başaran', '0533 111 20 40', 1, '2026-08-29 14:45:00', 0, NULL, '2024-03-25 13:15:00', 0, NULL, NULL),
(1041, 'tayfun.bayrak@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Tayfun', N'Bayrak', '0535 111 20 41', 1, '2026-09-01 12:00:00', 0, NULL, '2024-04-20 11:30:00', 0, NULL, NULL),
(1042, 'seval.korkut@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Seval', N'Korkut', '0532 112 20 42', 1, '2026-08-25 15:30:00', 0, NULL, '2015-11-04 10:15:00', 0, NULL, NULL),
(1043, 'veli.duman@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Veli', N'Duman', '0533 112 20 43', 1, '2026-08-28 09:40:00', 0, NULL, '2017-10-12 14:50:00', 0, NULL, NULL),
(1044, 'aysun.ozgen@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Aysun', N'Özgen', '0535 112 20 44', 1, '2026-08-30 13:20:00', 0, NULL, '2020-01-18 09:00:00', 0, NULL, NULL),
(1045, 'semra.kocaturk@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Semra', N'Kocatürk', '0542 112 20 45', 1, '2026-09-02 14:15:00', 0, NULL, '2022-09-05 16:20:00', 0, NULL, NULL),
(1046, 'guzin.dincer@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Güzin', N'Dinçer', '0532 113 20 46', 1, '2026-08-27 10:10:00', 0, NULL, '2016-04-10 11:00:00', 0, NULL, NULL),
(1047, 'turgut.sevim@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Turgut', N'Sevim', '0533 113 20 47', 1, '2026-08-29 16:50:00', 0, NULL, '2018-08-15 15:30:00', 0, NULL, NULL),
(1048, 'sule.tezcan@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Şule', N'Tezcan', '0535 113 20 48', 1, '2026-08-31 11:00:00', 0, NULL, '2021-03-22 09:40:00', 0, NULL, NULL),
(1049, 'burak.cavusoglu@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Burak', N'Çavuşoğlu', '0542 113 20 49', 1, '2026-09-01 10:45:00', 0, NULL, '2023-01-10 14:15:00', 0, NULL, NULL),
(1050, 'kenan.sarp@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Kenan', N'Sarp', '0532 114 20 50', 1, '2026-08-26 13:30:00', 0, NULL, '2024-04-01 10:20:00', 0, NULL, NULL),
(1051, 'berna.guvenc@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Berna', N'Güvenç', '0533 114 20 51', 1, '2026-08-30 09:15:00', 0, NULL, '2024-04-18 14:40:00', 0, NULL, NULL),
(1052, 'murat.cakiroglu@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Murat', N'Çakıroğlu', '0535 114 20 52', 1, '2026-09-02 15:00:00', 0, NULL, '2024-05-02 11:15:00', 0, NULL, NULL),
(1053, 'kadir.ulusoy@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Kadir', N'Ulusoy', '0532 115 20 53', 1, '2026-08-24 16:00:00', 0, NULL, '2015-12-01 09:30:00', 0, NULL, NULL),
(1054, 'aslihan.gurbuz@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Aslıhan', N'Gürbüz', '0533 115 20 54', 1, '2026-08-28 14:20:00', 0, NULL, '2018-03-10 13:00:00', 0, NULL, NULL),
(1055, 'tolga.pekcan@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Tolga', N'Pekcan', '0535 115 20 55', 1, '2026-08-31 10:30:00', 0, NULL, '2020-09-15 10:50:00', 0, NULL, NULL),
(1056, 'handan.kaynar@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Handan', N'Kaynar', '0542 115 20 56', 1, '2026-09-01 16:40:00', 0, NULL, '2022-11-20 15:10:00', 0, NULL, NULL),
(1057, 'melek.sandikci@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Melek', N'Sandıkçı', '0532 116 20 57', 1, '2026-08-27 12:15:00', 0, NULL, '2024-03-10 11:30:00', 0, NULL, NULL),
(1058, 'fikret.duru@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Fikret', N'Duru', '0533 116 20 58', 1, '2026-08-29 10:00:00', 0, NULL, '2024-03-29 14:15:00', 0, NULL, NULL),
(1059, 'selin.karadag@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Selin', N'Karadağ', '0535 116 20 59', 1, '2026-09-02 11:40:00', 0, NULL, '2024-04-16 16:00:00', 0, NULL, NULL),
(1060, 'haldun.alpat@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Haldun', N'Alpat', '0532 117 20 60', 1, '2026-08-25 09:30:00', 0, NULL, '2016-06-01 10:00:00', 0, NULL, NULL),
(1061, 'cigdem.eren@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Çiğdem', N'Eren', '0533 117 20 61', 1, '2026-08-28 15:10:00', 0, NULL, '2018-10-14 15:20:00', 0, NULL, NULL),
(1062, 'koray.mutlu@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Koray', N'Mutlu', '0535 117 20 62', 1, '2026-08-30 11:55:00', 0, NULL, '2021-04-05 11:40:00', 0, NULL, NULL),
(1063, 'nazan.gokce@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Nazan', N'Gökçe', '0542 117 20 63', 1, '2026-09-01 14:50:00', 0, NULL, '2023-02-18 14:25:00', 0, NULL, NULL),
(1064, 'altan.kervan@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Altan', N'Kervan', '0532 118 20 64', 1, '2026-08-26 11:00:00', 0, NULL, '2024-04-10 09:15:00', 0, NULL, NULL),
(1065, 'ece.boyner@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Ece', N'Boyner', '0533 118 20 65', 1, '2026-08-29 13:30:00', 0, NULL, '2024-04-25 13:45:00', 0, NULL, NULL),
(1066, 'sarp.tumer@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Sarp', N'Tümer', '0535 118 20 66', 1, '2026-09-01 09:00:00', 0, NULL, '2024-05-10 15:30:00', 0, NULL, NULL),
(1067, 'guray.sungur@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Güray', N'Sungur', '0532 119 20 67', 1, '2026-08-27 14:00:00', 0, NULL, '2025-03-12 10:10:00', 0, NULL, NULL),
(1068, 'seyma.aksoy@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Şeyma', N'Aksoy', '0533 119 20 68', 1, '2026-09-02 16:15:00', 0, NULL, '2025-04-01 14:30:00', 0, NULL, NULL),
(1069, 'vedat.bingol@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Vedat', N'Bingöl', '0532 120 20 69', 1, '2026-08-25 10:20:00', 0, NULL, '2025-03-20 11:00:00', 0, NULL, NULL),
(1070, 'nergis.senkal@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Nergis', N'Şenkal', '0533 120 20 70', 1, '2026-08-31 13:10:00', 0, NULL, '2025-04-15 15:40:00', 0, NULL, NULL),
(1071, 'celalettin.bagci@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Celalettin', N'Bağcı', '0532 121 20 71', 1, '2026-08-28 16:00:00', 0, NULL, '2025-04-02 09:20:00', 0, NULL, NULL),
(1072, 'nihal.terzi@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Nihal', N'Terzi', '0533 121 20 72', 1, '2026-09-01 11:25:00', 0, NULL, '2025-04-20 13:10:00', 0, NULL, NULL),
(1073, 'taner.koprulu@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Taner', N'Köprülü', '0532 122 20 73', 1, '2026-08-26 15:45:00', 0, NULL, '2025-05-05 10:45:00', 0, NULL, NULL),
(1074, 'merve.sancak@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Merve', N'Sancak', '0533 122 20 74', 1, '2026-09-02 13:50:00', 0, NULL, '2025-05-18 14:00:00', 0, NULL, NULL),
(1075, 'yasar.hakan@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Yaşar', N'Hakan', '0532 123 20 75', 1, '2026-08-25 14:10:00', 0, NULL, '2015-02-01 09:00:00', 0, NULL, NULL),
(1076, 'arzu.turgut@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Arzu', N'Turgut', '0533 123 20 76', 1, '2026-08-29 09:30:00', 0, NULL, '2016-09-10 11:20:00', 0, NULL, NULL),
(1077, 'bahadir.uluer@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Bahadır', N'Uluer', '0535 123 20 77', 1, '2026-08-31 16:35:00', 0, NULL, '2018-02-15 14:10:00', 0, NULL, NULL),
(1078, 'sevgi.oztunc@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Sevgi', N'Öztunç', '0542 123 20 78', 1, '2026-09-01 15:15:00', 0, NULL, '2020-10-01 10:30:00', 0, NULL, NULL),
(1079, 'kazim.celiker@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Kazım', N'Çeliker', '0532 123 20 79', 0, '2025-11-20 14:20:00', 0, NULL, '2017-04-12 09:40:00', 0, NULL, NULL),
(1080, 'birgul.soyer@yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 2, N'Birgül', N'Soyer', '0533 123 20 80', 0, '2025-12-15 10:10:00', 0, NULL, '2019-01-22 13:15:00', 0, NULL, NULL);

SET IDENTITY_INSERT dbo.Kullanicilar OFF;

SET IDENTITY_INSERT dbo.Ogretmenler ON;

INSERT INTO dbo.Ogretmenler (OgretmenID, KullaniciID, SicilNo, Unvan, BolumID, AktifMi)
VALUES
(1,  1001, 'OG10001', N'Prof. Dr.',       1,  1),
(2,  1002, 'OG10002', N'Doç. Dr.',        1,  1),
(3,  1003, 'OG10003', N'Dr. Öğr. Üyesi',  1,  1),
(4,  1004, 'OG10004', N'Dr. Öğr. Üyesi',  1,  1),
(5,  1005, 'OG10005', N'Prof. Dr.',       2,  1),
(6,  1006, 'OG10006', N'Doç. Dr.',        2,  1),
(7,  1007, 'OG10007', N'Dr. Öğr. Üyesi',  2,  1),
(8,  1008, 'OG10008', N'Dr. Öğr. Üyesi',  2,  1),
(9,  1009, 'OG10009', N'Prof. Dr.',       3,  1),
(10, 1010, 'OG10010', N'Doç. Dr.',        3,  1),
(11, 1011, 'OG10011', N'Dr. Öğr. Üyesi',  3,  1),
(12, 1012, 'OG10012', N'Öğr. Gör.',       3,  1),
(13, 1013, 'OG10013', N'Doç. Dr.',        4,  1),
(14, 1014, 'OG10014', N'Dr. Öğr. Üyesi',  4,  1),
(15, 1015, 'OG10015', N'Dr. Öğr. Üyesi',  4,  1),
(16, 1016, 'OG10016', N'Prof. Dr.',       5,  1),
(17, 1017, 'OG10017', N'Doç. Dr.',        5,  1),
(18, 1018, 'OG10018', N'Dr. Öğr. Üyesi',  5,  1),
(19, 1019, 'OG10019', N'Dr. Öğr. Üyesi',  5,  1),
(20, 1020, 'OG10020', N'Prof. Dr.',       6,  1),
(21, 1021, 'OG10021', N'Doç. Dr.',        6,  1),
(22, 1022, 'OG10022', N'Dr. Öğr. Üyesi',  6,  1),
(23, 1023, 'OG10023', N'Öğr. Gör.',       6,  1),
(24, 1024, 'OG10024', N'Doç. Dr.',        7,  1),
(25, 1025, 'OG10025', N'Dr. Öğr. Üyesi',  7,  1),
(26, 1026, 'OG10026', N'Öğr. Gör.',       7,  1),
(27, 1027, 'OG10027', N'Prof. Dr.',       8,  1),
(28, 1028, 'OG10028', N'Doç. Dr.',        8,  1),
(29, 1029, 'OG10029', N'Dr. Öğr. Üyesi',  8,  1),
(30, 1030, 'OG10030', N'Öğr. Gör.',       8,  1),
(31, 1031, 'OG10031', N'Prof. Dr.',       9,  1),
(32, 1032, 'OG10032', N'Doç. Dr.',        9,  1),
(33, 1033, 'OG10033', N'Dr. Öğr. Üyesi',  9,  1),
(34, 1034, 'OG10034', N'Dr. Öğr. Üyesi',  9,  1),
(35, 1035, 'OG10035', N'Prof. Dr.',       10, 1),
(36, 1036, 'OG10036', N'Doç. Dr.',        10, 1),
(37, 1037, 'OG10037', N'Dr. Öğr. Üyesi',  10, 1),
(38, 1038, 'OG10038', N'Öğr. Gör.',       10, 1),
(39, 1039, 'OG10039', N'Doç. Dr.',        11, 1),
(40, 1040, 'OG10040', N'Dr. Öğr. Üyesi',  11, 1),
(41, 1041, 'OG10041', N'Dr. Öğr. Üyesi',  11, 1),
(42, 1042, 'OG10042', N'Prof. Dr.',       12, 1),
(43, 1043, 'OG10043', N'Doç. Dr.',        12, 1),
(44, 1044, 'OG10044', N'Dr. Öğr. Üyesi',  12, 1),
(45, 1045, 'OG10045', N'Dr. Öğr. Üyesi',  12, 1),
(46, 1046, 'OG10046', N'Prof. Dr.',       13, 1),
(47, 1047, 'OG10047', N'Doç. Dr.',        13, 1),
(48, 1048, 'OG10048', N'Dr. Öğr. Üyesi',  13, 1),
(49, 1049, 'OG10049', N'Öğr. Gör.',       13, 1),
(50, 1050, 'OG10050', N'Doç. Dr.',        14, 1),
(51, 1051, 'OG10051', N'Dr. Öğr. Üyesi',  14, 1),
(52, 1052, 'OG10052', N'Öğr. Gör.',       14, 1),
(53, 1053, 'OG10053', N'Prof. Dr.',       15, 1),
(54, 1054, 'OG10054', N'Doç. Dr.',        15, 1),
(55, 1055, 'OG10055', N'Dr. Öğr. Üyesi',  15, 1),
(56, 1056, 'OG10056', N'Dr. Öğr. Üyesi',  15, 1),
(57, 1057, 'OG10057', N'Doç. Dr.',        16, 1),
(58, 1058, 'OG10058', N'Dr. Öğr. Üyesi',  16, 1),
(59, 1059, 'OG10059', N'Öğr. Gör.',       16, 1),
(60, 1060, 'OG10060', N'Prof. Dr.',       17, 1),
(61, 1061, 'OG10061', N'Doç. Dr.',        17, 1),
(62, 1062, 'OG10062', N'Dr. Öğr. Üyesi',  17, 1),
(63, 1063, 'OG10063', N'Dr. Öğr. Üyesi',  17, 1),
(64, 1064, 'OG10064', N'Doç. Dr.',        18, 1),
(65, 1065, 'OG10065', N'Dr. Öğr. Üyesi',  18, 1),
(66, 1066, 'OG10066', N'Öğr. Gör.',       18, 1),
(67, 1067, 'OG10067', N'Doç. Dr.',        19, 1),
(68, 1068, 'OG10068', N'Öğr. Gör.',       19, 1),
(69, 1069, 'OG10069', N'Dr. Öğr. Üyesi',  20, 1),
(70, 1070, 'OG10070', N'Öğr. Gör.',       20, 1),
(71, 1071, 'OG10071', N'Dr. Öğr. Üyesi',  21, 1),
(72, 1072, 'OG10072', N'Öğr. Gör.',       21, 1),
(73, 1073, 'OG10073', N'Dr. Öğr. Üyesi',  22, 1),
(74, 1074, 'OG10074', N'Öğr. Gör.',       22, 1),
(75, 1075, 'OG10075', N'Öğr. Gör.',       23, 1),
(76, 1076, 'OG10076', N'Öğr. Gör.',       23, 1),
(77, 1077, 'OG10077', N'Öğr. Gör.',       23, 1),
(78, 1078, 'OG10078', N'Öğr. Gör.',       23, 1),
(79, 1079, 'OG10079', N'Öğr. Gör.',       23, 0),
(80, 1080, 'OG10080', N'Öğr. Gör.',       23, 0);

SET IDENTITY_INSERT dbo.Ogretmenler OFF;

SELECT (SELECT COUNT(*) FROM dbo.Kullanicilar WHERE RolID=2) AS OgretmenKullanici,
       (SELECT COUNT(*) FROM dbo.Ogretmenler) AS Ogretmen,
       (SELECT COUNT(DISTINCT BolumID) FROM dbo.Ogretmenler) AS KapsananBolum; 

/* ADIM 6.1 */

SET NOCOUNT ON;

SET IDENTITY_INSERT dbo.Kullanicilar ON;

INSERT INTO dbo.Kullanicilar (
    KullaniciID, Eposta, ParolaHash, ParolaSalt, RolID, Ad, Soyad, Telefon,
    AktifMi, SonGirisTarihi, BasarisizGirisSayisi, KilitBitisTarihi, OlusturmaTarihi,
    AnonimMi, AnonimlestirmeTarihi, AnonimlestirmeTalepNo
)
VALUES
(2001, '202601001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ahsen', N'Bozkurt', '0530 201 10 01', 1, '2026-08-28 14:12:35', 0, NULL, '2026-09-01 09:15:20', 0, NULL, NULL),
(2002, '202601002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Batuhan', N'Kandemir', '0531 201 10 02', 1, '2026-08-29 11:45:10', 0, NULL, '2026-09-01 10:22:45', 0, NULL, NULL),
(2003, '202601003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ceren Nur', N'Aksoy', '0532 201 10 03', 1, '2026-08-25 16:30:22', 0, NULL, '2026-09-01 11:05:14', 0, NULL, NULL),
(2004, '202601004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Emirhan', N'Özkan', '0533 201 10 04', 1, '2026-09-01 08:50:40', 0, NULL, '2026-09-02 09:40:11', 0, NULL, NULL),
(2005, '202601005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Fatma Zehra', N'Güler', '0534 201 10 05', 1, '2026-08-27 13:20:15', 0, NULL, '2026-09-02 10:18:50', 0, NULL, NULL),
(2006, '202601006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Görkem', N'Çal', '0535 201 10 06', 1, '2026-08-30 17:15:30', 0, NULL, '2026-09-02 11:32:15', 0, NULL, NULL),
(2007, '202601007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İrem Su', N'Baştürk', '0536 201 10 07', 1, '2026-08-26 10:40:05', 0, NULL, '2026-09-02 13:05:42', 0, NULL, NULL),
(2008, '202601008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kerem Cem', N'Yıldırım', '0537 201 10 08', 1, '2026-09-01 15:10:55', 0, NULL, '2026-09-02 14:12:00', 0, NULL, NULL),
(2009, '202601009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Leyla', N'Dönmez', '0538 201 10 09', 1, '2026-08-31 09:25:40', 0, NULL, '2026-09-02 15:40:30', 0, NULL, NULL),
(2010, '202601010@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Mert Ali', N'Koçyiğit', '0539 201 10 10', 1, '2026-08-24 14:55:12', 0, NULL, '2026-09-02 16:15:18', 0, NULL, NULL),
(2011, '202601011@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nur Banu', N'Şengül', '0540 201 10 11', 1, '2026-08-28 12:10:45', 0, NULL, '2026-09-02 16:50:22', 0, NULL, NULL),
(2012, '202601012@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Oğuzhan', N'Pala', '0541 201 10 12', 1, '2026-08-29 18:05:30', 0, NULL, '2026-09-02 17:10:05', 0, NULL, NULL),
(2013, '202601013@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Pelin', N'Albayrak', '0542 201 10 13', 1, '2026-09-02 08:15:20', 0, NULL, '2026-09-02 17:35:40', 0, NULL, NULL),
(2014, '202601014@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Rıdvan', N'Dağdeviren', '0543 201 10 14', 1, '2026-09-01 12:40:15', 0, NULL, '2026-09-02 18:00:10', 0, NULL, NULL),
(2015, '202501001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Sema', N'Karabulut', '0544 201 10 15', 1, '2026-08-25 11:30:00', 0, NULL, '2025-09-08 09:10:15', 0, NULL, NULL),
(2016, '202501002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Taha Yasin', N'Uçar', '0545 201 10 16', 1, '2026-08-27 15:45:10', 0, NULL, '2025-09-08 10:25:30', 0, NULL, NULL),
(2017, '202501003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tuğçe', N'Kılıçaslan', '0546 201 10 17', 1, '2026-08-30 09:10:45', 0, NULL, '2025-09-08 11:40:00', 0, NULL, NULL),
(2018, '202501004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ufuk', N'Sancaktar', '0547 201 10 18', 1, '2026-08-26 14:05:20', 0, NULL, '2025-09-09 13:15:22', 0, NULL, NULL),
(2019, '202501005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Vildan', N'Çetinkaya', '0548 201 10 19', 1, '2026-08-29 16:50:35', 0, NULL, '2025-09-09 14:45:10', 0, NULL, NULL),
(2020, '202501006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yakup', N'Özdemir', '0549 201 10 20', 1, '2026-09-01 10:15:00', 0, NULL, '2025-09-10 10:05:40', 0, NULL, NULL),
(2021, '202501007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zelal', N'Ekinci', '0550 201 10 21', 1, '2026-08-24 13:40:15', 0, NULL, '2025-09-10 11:20:15', 0, NULL, NULL),
(2022, '202501008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Alp Burak', N'Güngör', '0551 201 10 22', 1, '2026-08-28 17:25:40', 0, NULL, '2025-09-11 09:30:50', 0, NULL, NULL),
(2023, '202501009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Buket', N'Ceylan', '0552 201 10 23', 1, '2026-08-31 11:00:25', 0, NULL, '2025-09-11 14:15:00', 0, NULL, NULL),
(2024, '202501010@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Caner', N'Topaloğlu', '0553 201 10 24', 1, '2026-09-02 09:35:10', 0, NULL, '2025-09-12 10:40:20', 0, NULL, NULL),
(2025, '202501011@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Damla', N'Şahiner', '0554 201 10 25', 1, '2026-08-26 15:20:45', 0, NULL, '2025-09-12 13:50:35', 0, NULL, NULL),
(2026, '202501012@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Eren', N'Hacıoğlu', '0555 201 10 26', 1, '2026-08-29 13:05:00', 0, NULL, '2025-09-15 09:15:10', 0, NULL, NULL),
(2027, '202501013@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Funda', N'Gökmen', '0556 201 10 27', 1, '2026-09-01 16:30:20', 0, NULL, '2025-09-15 11:00:00', 0, NULL, NULL),
(2028, '202401001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gökhan', N'Yazıcı', '0530 201 10 28', 1, '2026-08-25 10:15:30', 0, NULL, '2024-09-09 09:20:10', 0, NULL, NULL),
(2029, '202401002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hilal', N'Taşçı', '0531 201 10 29', 1, '2026-08-27 14:40:15', 0, NULL, '2024-09-09 10:35:45', 0, NULL, NULL),
(2030, '202401003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İsmail Can', N'Kocaman', '0532 201 10 30', 1, '2026-08-30 11:25:00', 0, NULL, '2024-09-10 11:15:00', 0, NULL, NULL),
(2031, '202401004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kardelen', N'Aydın', '0533 201 10 31', 1, '2026-08-26 16:10:50', 0, NULL, '2024-09-10 14:00:20', 0, NULL, NULL),
(2032, '202401005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Metehan', N'Çevik', '0534 201 10 32', 1, '2026-08-28 09:50:10', 0, NULL, '2024-09-11 10:10:30', 0, NULL, NULL),
(2033, '202401006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nihan', N'Bayraktar', '0535 201 10 33', 1, '2026-08-31 15:35:25', 0, NULL, '2024-09-11 13:45:00', 0, NULL, NULL),
(2034, '202401007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ozan', N'Altınok', '0536 201 10 34', 1, '2026-09-01 11:15:40', 0, NULL, '2024-09-12 09:30:15', 0, NULL, NULL),
(2035, '202401008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Özge Nur', N'Doğanay', '0537 201 10 35', 1, '2026-08-24 17:05:00', 0, NULL, '2024-09-12 11:20:40', 0, NULL, NULL),
(2036, '202401009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Salih Zeki', N'Korkmaz', '0538 201 10 36', 1, '2026-08-29 10:20:15', 0, NULL, '2024-09-13 14:50:10', 0, NULL, NULL),
(2037, '202401010@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Şeyda', N'Acar', '0539 201 10 37', 1, '2026-09-02 12:45:30', 0, NULL, '2024-09-13 16:10:00', 0, NULL, NULL),
(2038, '202401011@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tolunay', N'Keseroğlu', '0540 201 10 38', 1, '2026-08-27 16:00:20', 0, NULL, '2024-09-16 10:00:25', 0, NULL, NULL),
(2039, '202401012@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ülkü Ece', N'Yontar', '0541 201 10 39', 1, '2026-08-31 13:50:10', 0, NULL, '2024-09-16 11:35:50', 0, NULL, NULL),
(2040, '202201001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Baran', N'Dursun', '0542 201 10 40', 1, '2026-08-25 14:15:00', 0, NULL, '2022-09-12 10:30:15', 0, NULL, NULL),
(2041, '202201002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gizem', N'Başer', '0543 201 10 41', 1, '2026-08-28 11:20:45', 0, NULL, '2022-09-12 11:45:00', 0, NULL, NULL),
(2042, '202301001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ahmet Eren', N'Öztürk', '0544 201 10 42', 1, '2026-08-26 09:30:10', 0, NULL, '2023-09-11 09:15:20', 0, NULL, NULL),
(2043, '202301002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Asude', N'Kandur', '0545 201 10 43', 1, '2026-08-29 15:15:25', 0, NULL, '2023-09-11 10:40:00', 0, NULL, NULL),
(2044, '202301003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Berkay', N'Uğurlu', '0546 201 10 44', 1, '2026-09-01 14:00:35', 0, NULL, '2023-09-12 11:20:15', 0, NULL, NULL),
(2045, '202301004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Büşra Nur', N'Demirtaş', '0547 201 10 45', 1, '2026-08-24 16:45:00', 0, NULL, '2023-09-12 14:05:40', 0, NULL, NULL),
(2046, '202301005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cihan', N'Karaköse', '0548 201 10 46', 1, '2026-08-27 10:10:15', 0, NULL, '2023-09-13 10:15:00', 0, NULL, NULL),
(2047, '202301006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ebru', N'Tuncer', '0549 201 10 47', 1, '2026-08-30 13:30:40', 0, NULL, '2023-09-13 13:30:20', 0, NULL, NULL),
(2048, '202301007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Furkan', N'Yeşilyurt', '0550 201 10 48', 1, '2026-09-02 11:20:00', 0, NULL, '2023-09-14 09:45:10', 0, NULL, NULL),
(2049, '202301008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hazal', N'Sertkaya', '0551 201 10 49', 1, '2026-08-28 15:55:10', 0, NULL, '2023-09-14 11:10:45', 0, NULL, NULL),
(2050, '202301009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İlker', N'Arıcan', '0552 201 10 50', 1, '2026-08-31 09:40:20', 0, NULL, '2023-09-15 14:20:30', 0, NULL, NULL),
(2051, '202301010@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kezban', N'Gündoğdu', '0553 201 10 51', 1, '2026-09-01 17:15:45', 0, NULL, '2023-09-15 15:50:00', 0, NULL, NULL);

SET IDENTITY_INSERT dbo.Kullanicilar OFF;

SET IDENTITY_INSERT dbo.Ogrenciler ON;

INSERT INTO dbo.Ogrenciler (
    OgrenciID, KullaniciID, OgrenciNo, BolumID, DanismanID, KayitYili, Sinif,
    AktifMi, SilinmeTarihi, SilenKullaniciID
)
VALUES
(1,  2001, '202601001', 1, 1, 2026, 1, 1, NULL, NULL),
(2,  2002, '202601002', 1, 1, 2026, 1, 1, NULL, NULL),
(3,  2003, '202601003', 1, 1, 2026, 1, 1, NULL, NULL),
(4,  2004, '202601004', 1, 1, 2026, 1, 1, NULL, NULL),
(5,  2005, '202601005', 1, 1, 2026, 1, 1, NULL, NULL),
(6,  2006, '202601006', 1, 1, 2026, 1, 1, NULL, NULL),
(7,  2007, '202601007', 1, 1, 2026, 1, 1, NULL, NULL),
(8,  2008, '202601008', 1, 1, 2026, 1, 1, NULL, NULL),
(9,  2009, '202601009', 1, 1, 2026, 1, 1, NULL, NULL),
(10, 2010, '202601010', 1, 1, 2026, 1, 1, NULL, NULL),
(11, 2011, '202601011', 1, 1, 2026, 1, 1, NULL, NULL),
(12, 2012, '202601012', 1, 1, 2026, 1, 1, NULL, NULL),
(13, 2013, '202601013', 1, 1, 2026, 1, 1, NULL, NULL),
(14, 2014, '202601014', 1, 1, 2026, 1, 1, NULL, NULL),
(15, 2015, '202501001', 1, 2, 2025, 2, 1, NULL, NULL),
(16, 2016, '202501002', 1, 2, 2025, 2, 1, NULL, NULL),
(17, 2017, '202501003', 1, 2, 2025, 2, 1, NULL, NULL),
(18, 2018, '202501004', 1, 2, 2025, 2, 1, NULL, NULL),
(19, 2019, '202501005', 1, 2, 2025, 2, 1, NULL, NULL),
(20, 2020, '202501006', 1, 2, 2025, 2, 1, NULL, NULL),
(21, 2021, '202501007', 1, 2, 2025, 2, 1, NULL, NULL),
(22, 2022, '202501008', 1, 2, 2025, 2, 1, NULL, NULL),
(23, 2023, '202501009', 1, 2, 2025, 2, 1, NULL, NULL),
(24, 2024, '202501010', 1, 2, 2025, 2, 1, NULL, NULL),
(25, 2025, '202501011', 1, 2, 2025, 2, 1, NULL, NULL),
(26, 2026, '202501012', 1, 2, 2025, 2, 1, NULL, NULL),
(27, 2027, '202501013', 1, 2, 2025, 2, 1, NULL, NULL),
(28, 2028, '202401001', 1, 3, 2024, 3, 1, NULL, NULL),
(29, 2029, '202401002', 1, 3, 2024, 3, 1, NULL, NULL),
(30, 2030, '202401003', 1, 3, 2024, 3, 1, NULL, NULL),
(31, 2031, '202401004', 1, 3, 2024, 3, 1, NULL, NULL),
(32, 2032, '202401005', 1, 3, 2024, 3, 1, NULL, NULL),
(33, 2033, '202401006', 1, 3, 2024, 3, 1, NULL, NULL),
(34, 2034, '202401007', 1, 3, 2024, 3, 1, NULL, NULL),
(35, 2035, '202401008', 1, 3, 2024, 3, 1, NULL, NULL),
(36, 2036, '202401009', 1, 3, 2024, 3, 1, NULL, NULL),
(37, 2037, '202401010', 1, 3, 2024, 3, 1, NULL, NULL),
(38, 2038, '202401011', 1, 3, 2024, 3, 1, NULL, NULL),
(39, 2039, '202401012', 1, 3, 2024, 3, 1, NULL, NULL),
(40, 2040, '202201001', 1, 4, 2022, 4, 1, NULL, NULL),
(41, 2041, '202201002', 1, 4, 2022, 4, 1, NULL, NULL),
(42, 2042, '202301001', 1, 4, 2023, 4, 1, NULL, NULL),
(43, 2043, '202301002', 1, 4, 2023, 4, 1, NULL, NULL),
(44, 2044, '202301003', 1, 4, 2023, 4, 1, NULL, NULL),
(45, 2045, '202301004', 1, 4, 2023, 4, 1, NULL, NULL),
(46, 2046, '202301005', 1, 4, 2023, 4, 1, NULL, NULL),
(47, 2047, '202301006', 1, 4, 2023, 4, 1, NULL, NULL),
(48, 2048, '202301007', 1, 4, 2023, 4, 1, NULL, NULL),
(49, 2049, '202301008', 1, 4, 2023, 4, 1, NULL, NULL),
(50, 2050, '202301009', 1, 4, 2023, 4, 1, NULL, NULL),
(51, 2051, '202301010', 1, 4, 2023, 4, 1, NULL, NULL);

SET IDENTITY_INSERT dbo.Ogrenciler OFF;

SELECT COUNT(*) AS Ogrenci, COUNT(DISTINCT OgrenciNo) AS TekilNo
FROM dbo.Ogrenciler WHERE OgrenciID BETWEEN 1 AND 51;

/* ADIM 6.2 */

SET NOCOUNT ON;

SET IDENTITY_INSERT dbo.Kullanicilar ON;

INSERT INTO dbo.Kullanicilar (
    KullaniciID, Eposta, ParolaHash, ParolaSalt, RolID, Ad, Soyad, Telefon,
    AktifMi, SonGirisTarihi, BasarisizGirisSayisi, KilitBitisTarihi, OlusturmaTarihi,
    AnonimMi, AnonimlestirmeTarihi, AnonimlestirmeTalepNo
)
VALUES
(2052, '202602001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Alperen', N'Çelebi', '0530 202 10 52', 1, '2026-08-28 10:14:22', 0, NULL, '2026-09-01 09:10:00', 0, NULL, NULL),
(2053, '202602002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Aslıhan', N'Demiröz', '0531 202 10 53', 1, '2026-08-29 14:25:10', 0, NULL, '2026-09-01 10:45:15', 0, NULL, NULL),
(2054, '202602003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Burak Efe', N'Güneş', '0532 202 10 54', 1, '2026-08-25 16:10:45', 0, NULL, '2026-09-01 11:20:30', 0, NULL, NULL),
(2055, '202602004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Büşra', N'Koçak', '0533 202 10 55', 1, '2026-09-01 08:35:12', 0, NULL, '2026-09-02 09:15:00', 0, NULL, NULL),
(2056, '202602005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Can Ahmet', N'Sezer', '0534 202 10 56', 1, '2026-08-27 13:40:50', 0, NULL, '2026-09-02 10:05:40', 0, NULL, NULL),
(2057, '202602006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Damla Nur', N'Vural', '0535 202 10 57', 1, '2026-08-30 17:05:18', 0, NULL, '2026-09-02 11:12:20', 0, NULL, NULL),
(2058, '202602007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Emre Can', N'Kılıç', '0536 202 10 58', 1, '2026-08-26 11:20:30', 0, NULL, '2026-09-02 12:45:00', 0, NULL, NULL),
(2059, '202602008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Esra', N'Bilgili', '0537 202 10 59', 1, '2026-08-31 09:50:00', 0, NULL, '2026-09-02 14:10:15', 0, NULL, NULL),
(2060, '202602009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Furkan Yiğit', N'Aksoy', '0538 202 10 60', 1, '2026-09-01 15:30:25', 0, NULL, '2026-09-02 15:20:35', 0, NULL, NULL),
(2061, '202602010@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gizemnur', N'Çetin', '0539 202 10 61', 1, '2026-08-24 15:10:40', 0, NULL, '2026-09-02 16:05:50', 0, NULL, NULL),
(2062, '202502001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hakan Mert', N'Topçu', '0540 202 10 62', 1, '2026-08-28 12:45:15', 0, NULL, '2025-09-08 09:30:20', 0, NULL, NULL),
(2063, '202502002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hande', N'Karagöz', '0541 202 10 63', 1, '2026-08-29 18:20:00', 0, NULL, '2025-09-08 10:15:40', 0, NULL, NULL),
(2064, '202502003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İbrahim Halil', N'Şen', '0542 202 10 64', 1, '2026-09-02 08:40:10', 0, NULL, '2025-09-09 11:00:15', 0, NULL, NULL),
(2065, '202502004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İlayda Sena', N'Polat', '0543 202 10 65', 1, '2026-09-01 13:15:35', 0, NULL, '2025-09-09 13:40:50', 0, NULL, NULL),
(2066, '202502005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kaan Berkant', N'Özkan', '0544 202 10 66', 1, '2026-08-25 10:55:00', 0, NULL, '2025-09-10 09:25:30', 0, NULL, NULL),
(2067, '202502006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kübra', N'Dağdelen', '0545 202 10 67', 1, '2026-08-27 16:30:12', 0, NULL, '2025-09-10 10:50:00', 0, NULL, NULL),
(2068, '202502007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Levent Çağlar', N'Erdem', '0546 202 10 68', 1, '2026-08-30 09:40:25', 0, NULL, '2025-09-11 11:30:10', 0, NULL, NULL),
(2069, '202502008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Melike Sultan', N'Candan', '0547 202 10 69', 1, '2026-08-26 14:15:40', 0, NULL, '2025-09-11 14:05:25', 0, NULL, NULL),
(2070, '202502009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Mustafa Kemal', N'Toker', '0548 202 10 70', 1, '2026-08-29 17:00:15', 0, NULL, '2025-09-12 10:10:00', 0, NULL, NULL),
(2071, '202502010@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nazlı Hilal', N'Özer', '0549 202 10 71', 1, '2026-09-01 10:40:50', 0, NULL, '2025-09-12 15:20:45', 0, NULL, NULL),
(2072, '202402001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Onur Tuna', N'Aktaş', '0550 202 10 72', 1, '2026-08-24 14:10:20', 0, NULL, '2024-09-09 09:15:30', 0, NULL, NULL),
(2073, '202402002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Öykü Başak', N'Duman', '0551 202 10 73', 1, '2026-08-28 17:50:35', 0, NULL, '2024-09-09 11:40:10', 0, NULL, NULL),
(2074, '202402003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ramazan Selim', N'Uysal', '0552 202 10 74', 1, '2026-08-31 11:25:00', 0, NULL, '2024-09-10 10:05:40', 0, NULL, NULL),
(2075, '202402004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Rumeysa', N'Tanrıkulu', '0553 202 10 75', 1, '2026-09-02 09:10:40', 0, NULL, '2024-09-10 13:20:15', 0, NULL, NULL),
(2076, '202402005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Samet Buğra', N'Karaca', '0554 202 10 76', 1, '2026-08-26 15:40:15', 0, NULL, '2024-09-11 09:50:00', 0, NULL, NULL),
(2077, '202402006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Selin Ece', N'Yazıcı', '0555 202 10 77', 1, '2026-08-29 13:25:50', 0, NULL, '2024-09-11 14:15:30', 0, NULL, NULL),
(2078, '202402007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Serdar Batu', N'Dinçer', '0556 202 10 78', 1, '2026-09-01 16:55:10', 0, NULL, '2024-09-12 10:30:45', 0, NULL, NULL),
(2079, '202402008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Şevval Beyza', N'Yaman', '0557 202 10 79', 1, '2026-08-25 10:30:20', 0, NULL, '2024-09-12 15:00:20', 0, NULL, NULL),
(2080, '202402009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tolga Cihan', N'Göker', '0558 202 10 80', 1, '2026-08-27 14:15:45', 0, NULL, '2024-09-13 11:10:00', 0, NULL, NULL),
(2081, '202202001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Umut Can', N'Boztepe', '0559 202 10 81', 1, '2026-08-30 11:50:30', 0, NULL, '2022-09-12 09:40:15', 0, NULL, NULL),
(2082, '202302001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yağmur Sıla', N'Sancar', '0530 202 10 82', 1, '2026-08-26 16:35:10', 0, NULL, '2023-09-11 10:15:00', 0, NULL, NULL),
(2083, '202302002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yiğit Alp', N'Alkan', '0531 202 10 83', 1, '2026-08-28 09:15:40', 0, NULL, '2023-09-11 14:00:30', 0, NULL, NULL),
(2084, '202302003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zehra Nur', N'Barut', '0532 202 10 84', 1, '2026-08-31 15:10:20', 0, NULL, '2023-09-12 09:30:10', 0, NULL, NULL),
(2085, '202302004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ahmet Faruk', N'Gündoğan', '0533 202 10 85', 1, '2026-09-01 11:45:00', 0, NULL, '2023-09-12 11:45:50', 0, NULL, NULL),
(2086, '202302005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Aylin Tuğba', N'Sarper', '0534 202 10 86', 1, '2026-08-24 17:20:15', 0, NULL, '2023-09-13 10:20:00', 0, NULL, NULL),
(2087, '202302006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Berkehan', N'Coşar', '0535 202 10 87', 1, '2026-08-29 10:45:30', 0, NULL, '2023-09-13 13:50:20', 0, NULL, NULL),
(2088, '202302007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cansel İrem', N'Doğu', '0536 202 10 88', 1, '2026-09-02 12:10:00', 0, NULL, '2023-09-14 09:10:40', 0, NULL, NULL),
(2089, '202302008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Denizhan', N'Ulucan', '0537 202 10 89', 1, '2026-08-27 16:25:40', 0, NULL, '2023-09-14 15:30:15', 0, NULL, NULL),
(2090, '202603001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Eray Kaan', N'Sözer', '0538 202 10 90', 1, '2026-08-25 14:40:10', 0, NULL, '2026-09-01 09:25:30', 0, NULL, NULL),
(2091, '202603002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ezgi Merve', N'Turgut', '0539 202 10 91', 1, '2026-08-28 11:35:55', 0, NULL, '2026-09-01 11:00:10', 0, NULL, NULL),
(2092, '202603003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Görkem Efe', N'Kaplan', '0540 202 10 92', 1, '2026-08-31 16:20:15', 0, NULL, '2026-09-01 13:45:00', 0, NULL, NULL),
(2093, '202603004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hilal Melis', N'Pektaş', '0541 202 10 93', 1, '2026-08-26 09:45:30', 0, NULL, '2026-09-02 09:30:20', 0, NULL, NULL),
(2094, '202603005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İlker Can', N'Aydemir', '0542 202 10 94', 1, '2026-08-29 15:05:40', 0, NULL, '2026-09-02 10:40:15', 0, NULL, NULL),
(2095, '202603006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Janset Su', N'Kayhan', '0543 202 10 95', 1, '2026-09-01 14:15:00', 0, NULL, '2026-09-02 11:55:45', 0, NULL, NULL),
(2096, '202603007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Koray Tuğrul', N'Sayar', '0544 202 10 96', 1, '2026-08-24 16:50:20', 0, NULL, '2026-09-02 14:15:30', 0, NULL, NULL),
(2097, '202603008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Lale Gülşah', N'Keskin', '0545 202 10 97', 1, '2026-08-27 10:25:35', 0, NULL, '2026-09-02 15:45:00', 0, NULL, NULL),
(2098, '202603009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Mahmut Nedim', N'Özbay', '0546 202 10 98', 1, '2026-08-30 13:10:15', 0, NULL, '2026-09-02 17:00:20', 0, NULL, NULL),
(2099, '202503001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nehir Beliz', N'Tuncer', '0547 202 10 99', 1, '2026-08-25 11:15:40', 0, NULL, '2025-09-08 09:45:10', 0, NULL, NULL),
(2100, '202503002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Oğuz Tarık', N'Gedik', '0548 202 11 00', 1, '2026-08-28 15:40:20', 0, NULL, '2025-09-08 11:20:30', 0, NULL, NULL),
(2101, '202503003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Pelin Berrak', N'Alagöz', '0549 202 11 01', 1, '2026-08-31 09:30:10', 0, NULL, '2025-09-09 10:15:00', 0, NULL, NULL),
(2102, '202503004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Rıza Barış', N'Çeliköz', '0550 202 11 02', 1, '2026-09-01 17:05:45', 0, NULL, '2025-09-09 14:30:40', 0, NULL, NULL),
(2103, '202503005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Sabiha Tuana', N'Varol', '0551 202 11 03', 1, '2026-08-26 13:50:00', 0, NULL, '2025-09-10 09:10:20', 0, NULL, NULL),
(2104, '202503006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Şükrü Anıl', N'Baydur', '0552 202 11 04', 1, '2026-08-29 16:15:25', 0, NULL, '2025-09-10 11:45:00', 0, NULL, NULL),
(2105, '202503007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tuğba Şule', N'Göktaş', '0553 202 11 05', 1, '2026-09-01 10:20:10', 0, NULL, '2025-09-11 13:15:35', 0, NULL, NULL),
(2106, '202503008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Uğur Arda', N'Seğmen', '0554 202 11 06', 1, '2026-08-24 12:45:30', 0, NULL, '2025-09-11 15:40:00', 0, NULL, NULL),
(2107, '202503009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Vahide Gül', N'Aslan', '0555 202 11 07', 1, '2026-08-27 15:10:15', 0, NULL, '2025-09-12 10:00:20', 0, NULL, NULL),
(2108, '202403001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yavuz Selim', N'Köse', '0556 202 11 08', 1, '2026-08-30 11:35:40', 0, NULL, '2024-09-09 09:30:00', 0, NULL, NULL),
(2109, '202403002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zerrin Nilüfer', N'Ünal', '0557 202 11 09', 1, '2026-08-26 14:20:10', 0, NULL, '2024-09-09 11:15:45', 0, NULL, NULL),
(2110, '202403003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Akın Mert', N'Çakır', '0558 202 11 10', 1, '2026-08-29 17:15:00', 0, NULL, '2024-09-10 10:20:10', 0, NULL, NULL),
(2111, '202403004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Bilge Begüm', N'Özbilen', '0559 202 11 11', 1, '2026-09-01 10:50:35', 0, NULL, '2024-09-10 14:05:30', 0, NULL, NULL),
(2112, '202403005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cengiz Kaan', N'Mercan', '0530 202 11 12', 1, '2026-08-25 13:40:20', 0, NULL, '2024-09-11 09:15:00', 0, NULL, NULL),
(2113, '202403006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Dilan Roza', N'Taylan', '0531 202 11 13', 1, '2026-08-28 16:30:15', 0, NULL, '2024-09-11 11:50:20', 0, NULL, NULL),
(2114, '202403007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Erdem Tolga', N'Sungur', '0532 202 11 14', 1, '2026-08-31 10:15:40', 0, NULL, '2024-09-12 13:30:00', 0, NULL, NULL),
(2115, '202403008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Feride Naz', N'Bozkurt', '0533 202 11 15', 1, '2026-09-02 12:50:00', 0, NULL, '2024-09-12 15:10:40', 0, NULL, NULL),
(2116, '202203001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Halil İbrahim', N'Koçer', '0534 202 11 16', 1, '2026-08-27 11:20:30', 0, NULL, '2022-09-12 10:05:15', 0, NULL, NULL),
(2117, '202303001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ilgım Selen', N'Baştürk', '0535 202 11 17', 1, '2026-08-30 14:10:45', 0, NULL, '2023-09-11 09:30:00', 0, NULL, NULL),
(2118, '202303002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kemal Eren', N'Sarp', '0536 202 11 18', 1, '2026-08-26 16:45:10', 0, NULL, '2023-09-11 11:20:35', 0, NULL, NULL),
(2119, '202303003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Müge Bengisu', N'Ersoy', '0537 202 11 19', 1, '2026-08-29 09:35:20', 0, NULL, '2023-09-12 10:10:00', 0, NULL, NULL),
(2120, '202303004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nihat Barış', N'Göksu', '0538 202 11 20', 1, '2026-09-01 15:20:40', 0, NULL, '2023-09-12 14:40:15', 0, NULL, NULL),
(2121, '202303005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Özlem Bahar', N'Tekin', '0539 202 11 21', 1, '2026-08-24 17:30:00', 0, NULL, '2023-09-13 09:40:20', 0, NULL, NULL),
(2122, '202303006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Polat Burak', N'Kervancı', '0540 202 11 22', 1, '2026-08-28 11:15:35', 0, NULL, '2023-09-13 13:15:00', 0, NULL, NULL),
(2123, '202303007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Rabia Sevde', N'Yalçın', '0541 202 11 23', 1, '2026-09-02 13:55:10', 0, NULL, '2023-09-14 10:30:45', 0, NULL, NULL);

SET IDENTITY_INSERT dbo.Kullanicilar OFF;

SET IDENTITY_INSERT dbo.Ogrenciler ON;

INSERT INTO dbo.Ogrenciler (
    OgrenciID, KullaniciID, OgrenciNo, BolumID, DanismanID, KayitYili, Sinif,
    AktifMi, SilinmeTarihi, SilenKullaniciID
)
VALUES
(52,  2052, '202602001', 2, 5,  2026, 1, 1, NULL, NULL),
(53,  2053, '202602002', 2, 5,  2026, 1, 1, NULL, NULL),
(54,  2054, '202602003', 2, 5,  2026, 1, 1, NULL, NULL),
(55,  2055, '202602004', 2, 5,  2026, 1, 1, NULL, NULL),
(56,  2056, '202602005', 2, 5,  2026, 1, 1, NULL, NULL),
(57,  2057, '202602006', 2, 5,  2026, 1, 1, NULL, NULL),
(58,  2058, '202602007', 2, 5,  2026, 1, 1, NULL, NULL),
(59,  2059, '202602008', 2, 5,  2026, 1, 1, NULL, NULL),
(60,  2060, '202602009', 2, 5,  2026, 1, 1, NULL, NULL),
(61,  2061, '202602010', 2, 5,  2026, 1, 1, NULL, NULL),
(62,  2062, '202502001', 2, 6,  2025, 2, 1, NULL, NULL),
(63,  2063, '202502002', 2, 6,  2025, 2, 1, NULL, NULL),
(64,  2064, '202502003', 2, 6,  2025, 2, 1, NULL, NULL),
(65,  2065, '202502004', 2, 6,  2025, 2, 1, NULL, NULL),
(66,  2066, '202502005', 2, 6,  2025, 2, 1, NULL, NULL),
(67,  2067, '202502006', 2, 6,  2025, 2, 1, NULL, NULL),
(68,  2068, '202502007', 2, 6,  2025, 2, 1, NULL, NULL),
(69,  2069, '202502008', 2, 6,  2025, 2, 1, NULL, NULL),
(70,  2070, '202502009', 2, 6,  2025, 2, 1, NULL, NULL),
(71,  2071, '202502010', 2, 6,  2025, 2, 1, NULL, NULL),
(72,  2072, '202402001', 2, 7,  2024, 3, 1, NULL, NULL),
(73,  2073, '202402002', 2, 7,  2024, 3, 1, NULL, NULL),
(74,  2074, '202402003', 2, 7,  2024, 3, 1, NULL, NULL),
(75,  2075, '202402004', 2, 7,  2024, 3, 1, NULL, NULL),
(76,  2076, '202402005', 2, 7,  2024, 3, 1, NULL, NULL),
(77,  2077, '202402006', 2, 7,  2024, 3, 1, NULL, NULL),
(78,  2078, '202402007', 2, 7,  2024, 3, 1, NULL, NULL),
(79,  2079, '202402008', 2, 7,  2024, 3, 1, NULL, NULL),
(80,  2080, '202402009', 2, 7,  2024, 3, 1, NULL, NULL),
(81,  2081, '202202001', 2, 8,  2022, 4, 1, NULL, NULL),
(82,  2082, '202302001', 2, 8,  2023, 4, 1, NULL, NULL),
(83,  2083, '202302002', 2, 8,  2023, 4, 1, NULL, NULL),
(84,  2084, '202302003', 2, 8,  2023, 4, 1, NULL, NULL),
(85,  2085, '202302004', 2, 8,  2023, 4, 1, NULL, NULL),
(86,  2086, '202302005', 2, 8,  2023, 4, 1, NULL, NULL),
(87,  2087, '202302006', 2, 8,  2023, 4, 1, NULL, NULL),
(88,  2088, '202302007', 2, 8,  2023, 4, 1, NULL, NULL),
(89,  2089, '202302008', 2, 8,  2023, 4, 1, NULL, NULL),
(90,  2090, '202603001', 3, 9,  2026, 1, 1, NULL, NULL),
(91,  2091, '202603002', 3, 9,  2026, 1, 1, NULL, NULL),
(92,  2092, '202603003', 3, 9,  2026, 1, 1, NULL, NULL),
(93,  2093, '202603004', 3, 9,  2026, 1, 1, NULL, NULL),
(94,  2094, '202603005', 3, 9,  2026, 1, 1, NULL, NULL),
(95,  2095, '202603006', 3, 9,  2026, 1, 1, NULL, NULL),
(96,  2096, '202603007', 3, 9,  2026, 1, 1, NULL, NULL),
(97,  2097, '202603008', 3, 9,  2026, 1, 1, NULL, NULL),
(98,  2098, '202603009', 3, 9,  2026, 1, 1, NULL, NULL),
(99,  2099, '202503001', 3, 10, 2025, 2, 1, NULL, NULL),
(100, 2100, '202503002', 3, 10, 2025, 2, 1, NULL, NULL),
(101, 2101, '202503003', 3, 10, 2025, 2, 1, NULL, NULL),
(102, 2102, '202503004', 3, 10, 2025, 2, 1, NULL, NULL),
(103, 2103, '202503005', 3, 10, 2025, 2, 1, NULL, NULL),
(104, 2104, '202503006', 3, 10, 2025, 2, 1, NULL, NULL),
(105, 2105, '202503007', 3, 10, 2025, 2, 1, NULL, NULL),
(106, 2106, '202503008', 3, 10, 2025, 2, 1, NULL, NULL),
(107, 2107, '202503009', 3, 10, 2025, 2, 1, NULL, NULL),
(108, 2108, '202403001', 3, 11, 2024, 3, 1, NULL, NULL),
(109, 2109, '202403002', 3, 11, 2024, 3, 1, NULL, NULL),
(110, 2110, '202403003', 3, 11, 2024, 3, 1, NULL, NULL),
(111, 2111, '202403004', 3, 11, 2024, 3, 1, NULL, NULL),
(112, 2112, '202403005', 3, 11, 2024, 3, 1, NULL, NULL),
(113, 2113, '202403006', 3, 11, 2024, 3, 1, NULL, NULL),
(114, 2114, '202403007', 3, 11, 2024, 3, 1, NULL, NULL),
(115, 2115, '202403008', 3, 11, 2024, 3, 1, NULL, NULL),
(116, 2116, '202203001', 3, 12, 2022, 4, 1, NULL, NULL),
(117, 2117, '202303001', 3, 12, 2023, 4, 1, NULL, NULL),
(118, 2118, '202303002', 3, 12, 2023, 4, 1, NULL, NULL),
(119, 2119, '202303003', 3, 12, 2023, 4, 1, NULL, NULL),
(120, 2120, '202303004', 3, 12, 2023, 4, 1, NULL, NULL),
(121, 2121, '202303005', 3, 12, 2023, 4, 1, NULL, NULL),
(122, 2122, '202303006', 3, 12, 2023, 4, 1, NULL, NULL),
(123, 2123, '202303007', 3, 12, 2023, 4, 1, NULL, NULL);

SET IDENTITY_INSERT dbo.Ogrenciler OFF;

SELECT COUNT(*) AS Ogrenci, COUNT(DISTINCT OgrenciNo) AS TekilNo
FROM dbo.Ogrenciler WHERE OgrenciID BETWEEN 52 AND 123;

/* ADIM 6.3 */

SET NOCOUNT ON;

SET IDENTITY_INSERT dbo.Kullanicilar ON;

INSERT INTO dbo.Kullanicilar (
    KullaniciID, Eposta, ParolaHash, ParolaSalt, RolID, Ad, Soyad, Telefon,
    AktifMi, SonGirisTarihi, BasarisizGirisSayisi, KilitBitisTarihi, OlusturmaTarihi,
    AnonimMi, AnonimlestirmeTarihi, AnonimlestirmeTalepNo
)
VALUES
(2124, '202604001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Eren Can', N'Taştekin', '0530 203 11 24', 1, '2026-08-28 10:15:30', 0, NULL, '2026-09-01 09:20:00', 0, NULL, NULL),
(2125, '202604002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Büşra', N'Karagülle', '0531 203 11 25', 1, '2026-08-29 14:35:12', 0, NULL, '2026-09-01 10:40:15', 0, NULL, NULL),
(2126, '202604003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Berkant', N'Yeşildağ', '0532 203 11 26', 1, '2026-08-25 16:20:45', 0, NULL, '2026-09-01 11:15:30', 0, NULL, NULL),
(2127, '202604004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Selinay', N'Öztürkler', '0533 203 11 27', 1, '2026-09-01 08:45:20', 0, NULL, '2026-09-02 09:10:00', 0, NULL, NULL),
(2128, '202604005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Furkan Ali', N'Güleç', '0534 203 11 28', 1, '2026-08-27 13:50:10', 0, NULL, '2026-09-02 10:00:45', 0, NULL, NULL),
(2129, '202604006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ceren Su', N'Bayraktaroğlu', '0535 203 11 29', 1, '2026-08-30 17:10:05', 0, NULL, '2026-09-02 11:20:10', 0, NULL, NULL),
(2130, '202604007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Mert Can', N'Saraçoğlu', '0536 203 11 30', 1, '2026-08-26 11:15:40', 0, NULL, '2026-09-02 12:35:00', 0, NULL, NULL),
(2131, '202604008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Duygu Nur', N'Çelikten', '0537 203 11 31', 1, '2026-08-31 09:40:15', 0, NULL, '2026-09-02 14:05:20', 0, NULL, NULL),
(2132, '202604009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Doğukan', N'Babacan', '0538 203 11 32', 1, '2026-09-01 15:25:30', 0, NULL, '2026-09-02 15:15:40', 0, NULL, NULL),
(2133, '202604010@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gizem İrem', N'Candemir', '0539 203 11 33', 1, '2026-08-24 15:05:20', 0, NULL, '2026-09-02 16:00:15', 0, NULL, NULL),
(2134, '202604011@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Umut Barış', N'Sancaklı', '0540 203 11 34', 1, '2026-08-28 12:40:00', 0, NULL, '2026-09-02 16:45:30', 0, NULL, NULL),
(2135, '202604012@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Şevval', N'Akbulut', '0541 203 11 35', 1, '2026-08-29 18:15:40', 0, NULL, '2026-09-02 17:15:00', 0, NULL, NULL),
(2136, '202504001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yiğithan', N'Karataş', '0542 203 11 36', 1, '2026-08-25 11:20:10', 0, NULL, '2025-09-08 09:20:30', 0, NULL, NULL),
(2137, '202504002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Beyza Gül', N'Dülger', '0543 203 11 37', 1, '2026-08-27 15:55:40', 0, NULL, '2025-09-08 10:30:15', 0, NULL, NULL),
(2138, '202504003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Batuhan Efe', N'Gökçe', '0544 203 11 38', 1, '2026-08-30 09:25:15', 0, NULL, '2025-09-08 11:45:00', 0, NULL, NULL),
(2139, '202504004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hilal Merve', N'Toksöz', '0545 203 11 39', 1, '2026-08-26 14:10:30', 0, NULL, '2025-09-09 13:20:40', 0, NULL, NULL),
(2140, '202504005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Emre Kaan', N'Çavdar', '0546 203 11 40', 1, '2026-08-29 16:45:00', 0, NULL, '2025-09-09 14:50:10', 0, NULL, NULL),
(2141, '202504006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Aslı', N'Bozyiğit', '0547 203 11 41', 1, '2026-09-01 10:30:15', 0, NULL, '2025-09-10 10:10:25', 0, NULL, NULL),
(2142, '202504007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kaan Mert', N'Dizdar', '0548 203 11 42', 1, '2026-08-24 13:50:40', 0, NULL, '2025-09-10 11:25:40', 0, NULL, NULL),
(2143, '202504008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Pelin', N'Dağhan', '0549 203 11 43', 1, '2026-08-28 17:35:20', 0, NULL, '2025-09-11 09:35:10', 0, NULL, NULL),
(2144, '202504009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Burak Can', N'Hekimoğlu', '0550 203 11 44', 1, '2026-08-31 11:10:05', 0, NULL, '2025-09-11 14:20:30', 0, NULL, NULL),
(2145, '202504010@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gamze Nur', N'Ulupınar', '0551 203 11 45', 1, '2026-09-02 09:40:20', 0, NULL, '2025-09-12 10:45:00', 0, NULL, NULL),
(2146, '202504011@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Arda Kerem', N'Samancı', '0552 203 11 46', 1, '2026-08-26 15:30:10', 0, NULL, '2025-09-12 13:55:20', 0, NULL, NULL),
(2147, '202404001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Melis Naz', N'Çeltik', '0553 203 11 47', 1, '2026-08-25 10:20:40', 0, NULL, '2024-09-09 09:25:10', 0, NULL, NULL),
(2148, '202404002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cihan Berk', N'Tandoğan', '0554 203 11 48', 1, '2026-08-27 14:45:15', 0, NULL, '2024-09-09 10:40:30', 0, NULL, NULL),
(2149, '202404003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Derya', N'Kurtoğlu', '0555 203 11 49', 1, '2026-08-30 11:30:20', 0, NULL, '2024-09-10 11:20:00', 0, NULL, NULL),
(2150, '202404004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Semih Talha', N'Altındağ', '0556 203 11 50', 1, '2026-08-26 16:15:00', 0, NULL, '2024-09-10 14:05:40', 0, NULL, NULL),
(2151, '202404005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Esra Şule', N'Erbil', '0557 203 11 51', 1, '2026-08-28 09:55:35', 0, NULL, '2024-09-11 10:15:20', 0, NULL, NULL),
(2152, '202404006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tolga', N'Berberoğlu', '0558 203 11 52', 1, '2026-08-31 15:40:10', 0, NULL, '2024-09-11 13:50:00', 0, NULL, NULL),
(2153, '202404007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İpek Beliz', N'Günay', '0559 203 11 53', 1, '2026-09-01 11:20:45', 0, NULL, '2024-09-12 09:35:10', 0, NULL, NULL),
(2154, '202404008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Alper', N'Kaleli', '0530 203 11 54', 1, '2026-08-24 17:10:20', 0, NULL, '2024-09-12 11:25:35', 0, NULL, NULL),
(2155, '202404009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Sinem Nur', N'Çuhadar', '0531 203 11 55', 1, '2026-08-29 10:25:00', 0, NULL, '2024-09-13 14:55:00', 0, NULL, NULL),
(2156, '202404010@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gökberk', N'Yazıcıoğlu', '0532 203 11 56', 1, '2026-09-02 12:50:15', 0, NULL, '2024-09-13 16:15:20', 0, NULL, NULL),
(2157, '202605001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Berfin Su', N'Odabaşı', '0533 203 11 57', 1, '2026-08-28 11:05:40', 0, NULL, '2026-09-01 09:30:10', 0, NULL, NULL),
(2158, '202605002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Mehmet Akif', N'Sevindik', '0534 203 11 58', 1, '2026-08-29 15:10:20', 0, NULL, '2026-09-01 11:05:00', 0, NULL, NULL),
(2159, '202605003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Elif Ece', N'Tellioğlu', '0535 203 11 59', 1, '2026-08-25 14:00:35', 0, NULL, '2026-09-01 13:50:20', 0, NULL, NULL),
(2160, '202605004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Enes Malik', N'Tanrıkulu', '0536 203 11 60', 1, '2026-09-01 09:15:10', 0, NULL, '2026-09-02 09:35:40', 0, NULL, NULL),
(2161, '202605005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Aybüke', N'Çobanoğlu', '0537 203 11 61', 1, '2026-08-27 16:10:00', 0, NULL, '2026-09-02 10:45:15', 0, NULL, NULL),
(2162, '202605006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ozan Can', N'Kırgız', '0538 203 11 62', 1, '2026-08-30 13:45:25', 0, NULL, '2026-09-02 12:00:00', 0, NULL, NULL),
(2163, '202505001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cansel', N'Pehlivan', '0539 203 11 63', 1, '2026-08-26 10:05:40', 0, NULL, '2025-09-08 09:50:20', 0, NULL, NULL),
(2164, '202505002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kerem Cemil', N'Dalgıç', '0540 203 11 64', 1, '2026-08-29 14:30:15', 0, NULL, '2025-09-08 11:25:40', 0, NULL, NULL),
(2165, '202505003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tuğçe Naz', N'Barutçu', '0541 203 11 65', 1, '2026-09-01 16:40:50', 0, NULL, '2025-09-09 10:20:10', 0, NULL, NULL),
(2166, '202505004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Serhat', N'Kabadayı', '0542 203 11 66', 1, '2026-08-24 16:55:00', 0, NULL, '2025-09-09 14:35:50', 0, NULL, NULL),
(2167, '202505005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zehra Betül', N'Topaloğlu', '0543 203 11 67', 1, '2026-08-28 10:50:30', 0, NULL, '2025-09-10 09:15:30', 0, NULL, NULL),
(2168, '202505006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yunus Emre', N'Çetiner', '0544 203 11 68', 1, '2026-08-31 14:15:45', 0, NULL, '2025-09-10 11:50:10', 0, NULL, NULL),
(2169, '202405001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nazlı Gül', N'Söğüt', '0545 203 11 69', 1, '2026-08-27 11:25:20', 0, NULL, '2024-09-09 09:35:15', 0, NULL, NULL),
(2170, '202405002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Harun Reşit', N'Varol', '0546 203 11 70', 1, '2026-08-30 15:40:10', 0, NULL, '2024-09-09 11:20:50', 0, NULL, NULL),
(2171, '202405003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Rümeysa', N'Karapınar', '0547 203 11 71', 1, '2026-09-02 08:55:30', 0, NULL, '2024-09-10 10:25:15', 0, NULL, NULL),
(2172, '202405004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Taylan', N'Gençer', '0548 203 11 72', 1, '2026-08-25 13:30:15', 0, NULL, '2024-09-10 14:10:40', 0, NULL, NULL),
(2173, '202405005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Melike', N'Balcıoğlu', '0549 203 11 73', 1, '2026-08-28 16:45:00', 0, NULL, '2024-09-11 09:20:30', 0, NULL, NULL),
(2174, '202205001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tarık Buğra', N'Alacahan', '0550 203 11 74', 1, '2026-08-31 10:05:40', 0, NULL, '2022-09-12 10:10:20', 0, NULL, NULL),
(2175, '202305001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Fatma Nur', N'Dikmen', '0551 203 11 75', 1, '2026-08-26 14:35:10', 0, NULL, '2023-09-11 09:35:00', 0, NULL, NULL),
(2176, '202305002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Vedat', N'Boyacıoğlu', '0552 203 11 76', 1, '2026-08-29 17:20:30', 0, NULL, '2023-09-11 11:25:40', 0, NULL, NULL),
(2177, '202305003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zeynep Serra', N'Örnek', '0553 203 11 77', 1, '2026-09-01 11:00:20', 0, NULL, '2023-09-12 10:15:10', 0, NULL, NULL),
(2178, '202305004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zafer Ali', N'Kocabaş', '0554 203 11 78', 1, '2026-09-02 13:40:00', 0, NULL, '2023-09-12 14:45:20', 0, NULL, NULL);

SET IDENTITY_INSERT dbo.Kullanicilar OFF;

SET IDENTITY_INSERT dbo.Ogrenciler ON;

INSERT INTO dbo.Ogrenciler (
    OgrenciID, KullaniciID, OgrenciNo, BolumID, DanismanID, KayitYili, Sinif,
    AktifMi, SilinmeTarihi, SilenKullaniciID
)
VALUES
(124, 2124, '202604001', 4, 13, 2026, 1, 1, NULL, NULL),
(125, 2125, '202604002', 4, 13, 2026, 1, 1, NULL, NULL),
(126, 2126, '202604003', 4, 13, 2026, 1, 1, NULL, NULL),
(127, 2127, '202604004', 4, 13, 2026, 1, 1, NULL, NULL),
(128, 2128, '202604005', 4, 13, 2026, 1, 1, NULL, NULL),
(129, 2129, '202604006', 4, 13, 2026, 1, 1, NULL, NULL),
(130, 2130, '202604007', 4, 13, 2026, 1, 1, NULL, NULL),
(131, 2131, '202604008', 4, 13, 2026, 1, 1, NULL, NULL),
(132, 2132, '202604009', 4, 13, 2026, 1, 1, NULL, NULL),
(133, 2133, '202604010', 4, 13, 2026, 1, 1, NULL, NULL),
(134, 2134, '202604011', 4, 13, 2026, 1, 1, NULL, NULL),
(135, 2135, '202604012', 4, 13, 2026, 1, 1, NULL, NULL),
(136, 2136, '202504001', 4, 14, 2025, 2, 1, NULL, NULL),
(137, 2137, '202504002', 4, 14, 2025, 2, 1, NULL, NULL),
(138, 2138, '202504003', 4, 14, 2025, 2, 1, NULL, NULL),
(139, 2139, '202504004', 4, 14, 2025, 2, 1, NULL, NULL),
(140, 2140, '202504005', 4, 14, 2025, 2, 1, NULL, NULL),
(141, 2141, '202504006', 4, 14, 2025, 2, 1, NULL, NULL),
(142, 2142, '202504007', 4, 14, 2025, 2, 1, NULL, NULL),
(143, 2143, '202504008', 4, 14, 2025, 2, 1, NULL, NULL),
(144, 2144, '202504009', 4, 14, 2025, 2, 1, NULL, NULL),
(145, 2145, '202504010', 4, 14, 2025, 2, 1, NULL, NULL),
(146, 2146, '202504011', 4, 14, 2025, 2, 1, NULL, NULL),
(147, 2147, '202404001', 4, 15, 2024, 3, 1, NULL, NULL),
(148, 2148, '202404002', 4, 15, 2024, 3, 1, NULL, NULL),
(149, 2149, '202404003', 4, 15, 2024, 3, 1, NULL, NULL),
(150, 2150, '202404004', 4, 15, 2024, 3, 1, NULL, NULL),
(151, 2151, '202404005', 4, 15, 2024, 3, 1, NULL, NULL),
(152, 2152, '202404006', 4, 15, 2024, 3, 1, NULL, NULL),
(153, 2153, '202404007', 4, 15, 2024, 3, 1, NULL, NULL),
(154, 2154, '202404008', 4, 15, 2024, 3, 1, NULL, NULL),
(155, 2155, '202404009', 4, 15, 2024, 3, 1, NULL, NULL),
(156, 2156, '202404010', 4, 15, 2024, 3, 1, NULL, NULL),
(157, 2157, '202605001', 5, 16, 2026, 1, 1, NULL, NULL),
(158, 2158, '202605002', 5, 16, 2026, 1, 1, NULL, NULL),
(159, 2159, '202605003', 5, 16, 2026, 1, 1, NULL, NULL),
(160, 2160, '202605004', 5, 16, 2026, 1, 1, NULL, NULL),
(161, 2161, '202605005', 5, 16, 2026, 1, 1, NULL, NULL),
(162, 2162, '202605006', 5, 16, 2026, 1, 1, NULL, NULL),
(163, 2163, '202505001', 5, 17, 2025, 2, 1, NULL, NULL),
(164, 2164, '202505002', 5, 17, 2025, 2, 1, NULL, NULL),
(165, 2165, '202505003', 5, 17, 2025, 2, 1, NULL, NULL),
(166, 2166, '202505004', 5, 17, 2025, 2, 1, NULL, NULL),
(167, 2167, '202505005', 5, 17, 2025, 2, 1, NULL, NULL),
(168, 2168, '202505006', 5, 17, 2025, 2, 1, NULL, NULL),
(169, 2169, '202405001', 5, 18, 2024, 3, 1, NULL, NULL),
(170, 2170, '202405002', 5, 18, 2024, 3, 1, NULL, NULL),
(171, 2171, '202405003', 5, 18, 2024, 3, 1, NULL, NULL),
(172, 2172, '202405004', 5, 18, 2024, 3, 1, NULL, NULL),
(173, 2173, '202405005', 5, 18, 2024, 3, 1, NULL, NULL),
(174, 2174, '202205001', 5, 19, 2022, 4, 1, NULL, NULL),
(175, 2175, '202305001', 5, 19, 2023, 4, 1, NULL, NULL),
(176, 2176, '202305002', 5, 19, 2023, 4, 1, NULL, NULL),
(177, 2177, '202305003', 5, 19, 2023, 4, 1, NULL, NULL),
(178, 2178, '202305004', 5, 19, 2023, 4, 1, NULL, NULL);

SET IDENTITY_INSERT dbo.Ogrenciler OFF;

SELECT COUNT(*) AS Ogrenci, COUNT(DISTINCT OgrenciNo) AS TekilNo
FROM dbo.Ogrenciler WHERE OgrenciID BETWEEN 124 AND 178;

/* ADIM 6.4 */

SET NOCOUNT ON;

SET IDENTITY_INSERT dbo.Kullanicilar ON;

INSERT INTO dbo.Kullanicilar (
    KullaniciID, Eposta, ParolaHash, ParolaSalt, RolID, Ad, Soyad, Telefon,
    AktifMi, SonGirisTarihi, BasarisizGirisSayisi, KilitBitisTarihi, OlusturmaTarihi,
    AnonimMi, AnonimlestirmeTarihi, AnonimlestirmeTalepNo
)
VALUES
(2179, '202606001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kaan Emre', N'Yıldız', '0530 204 11 79', 1, '2026-08-28 10:20:15', 0, NULL, '2026-09-01 09:15:30', 0, NULL, NULL),
(2180, '202606002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zeynep Dila', N'Gökçe', '0531 204 11 80', 1, '2026-08-29 14:40:22', 0, NULL, '2026-09-01 10:45:00', 0, NULL, NULL),
(2181, '202606003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Onur Can', N'Çakır', '0532 204 11 81', 1, '2026-08-25 16:15:40', 0, NULL, '2026-09-01 11:20:10', 0, NULL, NULL),
(2182, '202606004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Simge Nur', N'Aktaş', '0533 204 11 82', 1, '2026-09-01 08:40:55', 0, NULL, '2026-09-02 09:15:20', 0, NULL, NULL),
(2183, '202606005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Berkant Efe', N'Saygın', '0534 204 11 83', 1, '2026-08-27 13:45:10', 0, NULL, '2026-09-02 10:05:40', 0, NULL, NULL),
(2184, '202606006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hilal Berra', N'Ergin', '0535 204 11 84', 1, '2026-08-30 17:05:35', 0, NULL, '2026-09-02 11:15:15', 0, NULL, NULL),
(2185, '202606007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tarık Buğra', N'Dinç', '0536 204 11 85', 1, '2026-08-26 11:10:20', 0, NULL, '2026-09-02 12:40:50', 0, NULL, NULL),
(2186, '202606008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Damla Su', N'Karataş', '0537 204 11 86', 1, '2026-08-31 09:35:45', 0, NULL, '2026-09-02 14:10:30', 0, NULL, NULL),
(2187, '202606009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yiğit Alp', N'Demirhan', '0538 204 11 87', 1, '2026-09-01 15:20:10', 0, NULL, '2026-09-02 15:20:00', 0, NULL, NULL),
(2188, '202606010@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Betül Sena', N'Keskin', '0539 204 11 88', 1, '2026-08-24 15:00:15', 0, NULL, '2026-09-02 16:10:45', 0, NULL, NULL),
(2189, '202506001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tolga Han', N'Çetin', '0540 204 11 89', 1, '2026-08-28 12:35:50', 0, NULL, '2025-09-08 09:25:40', 0, NULL, NULL),
(2190, '202506002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Buse Naz', N'Alkan', '0541 204 11 90', 1, '2026-08-29 18:10:30', 0, NULL, '2025-09-08 10:35:10', 0, NULL, NULL),
(2191, '202506003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cihan Berk', N'Tunca', '0542 204 11 91', 1, '2026-08-25 11:15:20', 0, NULL, '2025-09-09 11:05:00', 0, NULL, NULL),
(2192, '202506004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ece Nurdan', N'Koç', '0543 204 11 92', 1, '2026-08-27 15:50:40', 0, NULL, '2025-09-09 13:45:25', 0, NULL, NULL),
(2193, '202506005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Furkan Arda', N'Toprak', '0544 204 11 93', 1, '2026-08-30 09:20:15', 0, NULL, '2025-09-10 09:30:15', 0, NULL, NULL),
(2194, '202506006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Melike Sultan', N'Acar', '0545 204 11 94', 1, '2026-08-26 14:05:30', 0, NULL, '2025-09-10 11:30:40', 0, NULL, NULL),
(2195, '202506007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Umut Kerem', N'Bilgin', '0546 204 11 95', 1, '2026-08-29 16:40:00', 0, NULL, '2025-09-11 10:15:20', 0, NULL, NULL),
(2196, '202506008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Şeyma Nur', N'Özkan', '0547 204 11 96', 1, '2026-09-01 10:25:10', 0, NULL, '2025-09-11 14:25:50', 0, NULL, NULL),
(2197, '202506009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Doğukan Can', N'Yılmazer', '0548 204 11 97', 1, '2026-08-24 13:45:25', 0, NULL, '2025-09-12 10:50:10', 0, NULL, NULL),
(2198, '202406001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Selin Pelin', N'Güven', '0549 204 11 98', 1, '2026-08-28 17:30:15', 0, NULL, '2024-09-09 09:30:10', 0, NULL, NULL),
(2199, '202406002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Batuhan Eren', N'Sözer', '0550 204 11 99', 1, '2026-08-31 11:05:40', 0, NULL, '2024-09-09 10:45:30', 0, NULL, NULL),
(2200, '202406003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İrem Tuğçe', N'Dağlı', '0551 204 12 00', 1, '2026-09-02 09:35:10', 0, NULL, '2024-09-10 11:25:00', 0, NULL, NULL),
(2201, '202406004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Alperen Yağız', N'Çolak', '0552 204 12 01', 1, '2026-08-26 15:25:35', 0, NULL, '2024-09-10 14:10:20', 0, NULL, NULL),
(2202, '202406005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ezgi Bahar', N'Mercan', '0553 204 12 02', 1, '2026-08-29 13:15:00', 0, NULL, '2024-09-11 10:20:45', 0, NULL, NULL),
(2203, '202406006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Mert Ali', N'Candan', '0554 204 12 03', 1, '2026-09-01 16:35:45', 0, NULL, '2024-09-11 13:55:10', 0, NULL, NULL),
(2204, '202406007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Dilara Su', N'Uğurlu', '0555 204 12 04', 1, '2026-08-25 10:25:10', 0, NULL, '2024-09-12 09:40:30', 0, NULL, NULL),
(2205, '202406008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Serdar Kaan', N'Bozkaya', '0556 204 12 05', 1, '2026-08-27 14:50:20', 0, NULL, '2024-09-12 11:30:15', 0, NULL, NULL),
(2206, '202406009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ceren Naz', N'Baykal', '0557 204 12 06', 1, '2026-08-30 11:35:40', 0, NULL, '2024-09-13 15:00:25', 0, NULL, NULL),
(2207, '202206001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Burak Caner', N'Tekin', '0558 204 12 07', 1, '2026-08-26 16:20:15', 0, NULL, '2022-09-12 10:15:30', 0, NULL, NULL),
(2208, '202306001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Asude Büşra', N'Doğan', '0559 204 12 08', 1, '2026-08-28 10:00:00', 0, NULL, '2023-09-11 09:40:15', 0, NULL, NULL),
(2209, '202306002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Erdem Kutay', N'Şimşek', '0530 204 12 09', 1, '2026-08-31 15:45:30', 0, NULL, '2023-09-11 11:30:50', 0, NULL, NULL),
(2210, '202306003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hazal Berfin', N'Yontar', '0531 204 12 10', 1, '2026-09-01 11:25:10', 0, NULL, '2023-09-12 10:20:30', 0, NULL, NULL),
(2211, '202306004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ozan Deniz', N'Pekcan', '0532 204 12 11', 1, '2026-08-24 17:15:45', 0, NULL, '2023-09-12 14:50:00', 0, NULL, NULL),
(2212, '202306005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Neslihan Merve', N'Arıkan', '0533 204 12 12', 1, '2026-08-29 10:30:20', 0, NULL, '2023-09-13 09:45:15', 0, NULL, NULL),
(2213, '202306006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Volkan Selim', N'Gündoğar', '0534 204 12 13', 1, '2026-09-02 12:55:00', 0, NULL, '2023-09-13 13:20:40', 0, NULL, NULL),
(2214, '202306007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yasemin Gül', N'Karaca', '0535 204 12 14', 1, '2026-08-27 16:05:15', 0, NULL, '2023-09-14 10:35:20', 0, NULL, NULL),
(2215, '202607001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Atakan Zafer', N'Köse', '0536 204 12 15', 1, '2026-08-28 11:10:35', 0, NULL, '2026-09-01 09:35:40', 0, NULL, NULL),
(2216, '202607002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Begüm Nisa', N'Yalçınkaya', '0537 204 12 16', 1, '2026-08-29 15:15:50', 0, NULL, '2026-09-01 11:10:15', 0, NULL, NULL),
(2217, '202607003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cemil Eren', N'Özbilen', '0538 204 12 17', 1, '2026-08-25 14:05:10', 0, NULL, '2026-09-01 13:55:00', 0, NULL, NULL),
(2218, '202607004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Defne Lal', N'Sancak', '0539 204 12 18', 1, '2026-09-01 09:20:45', 0, NULL, '2026-09-02 09:40:10', 0, NULL, NULL),
(2219, '202607005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Emircan Tarık', N'Güler', '0540 204 12 19', 1, '2026-08-27 16:15:30', 0, NULL, '2026-09-02 10:50:35', 0, NULL, NULL),
(2220, '202607006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Feyza Nur', N'Karagülle', '0541 204 12 20', 1, '2026-08-30 13:50:00', 0, NULL, '2026-09-02 12:05:15', 0, NULL, NULL),
(2221, '202607007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Görkem Mert', N'Çavdar', '0542 204 12 21', 1, '2026-08-26 10:10:25', 0, NULL, '2026-09-02 14:20:00', 0, NULL, NULL),
(2222, '202507001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hande Ece', N'Dülger', '0543 204 12 22', 1, '2026-08-29 14:35:40', 0, NULL, '2025-09-08 09:55:10', 0, NULL, NULL),
(2223, '202507002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İsmail Hakkı', N'Başer', '0544 204 12 23', 1, '2026-09-01 16:45:15', 0, NULL, '2025-09-08 11:30:25', 0, NULL, NULL),
(2224, '202507003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kardelen Melis', N'Saraç', '0545 204 12 24', 1, '2026-08-24 17:00:50', 0, NULL, '2025-09-09 10:25:40', 0, NULL, NULL),
(2225, '202507004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Levent Caner', N'Alacahan', '0546 204 12 25', 1, '2026-08-28 10:55:10', 0, NULL, '2025-09-09 14:40:15', 0, NULL, NULL),
(2226, '202507005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Merve Cansu', N'Berberoğlu', '0547 204 12 26', 1, '2026-08-31 14:20:35', 0, NULL, '2025-09-10 09:20:00', 0, NULL, NULL),
(2227, '202507006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nedim İlker', N'Hacıoğlu', '0548 204 12 27', 1, '2026-08-27 11:30:00', 0, NULL, '2025-09-10 11:55:30', 0, NULL, NULL),
(2228, '202407001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Özlem Dicle', N'Tanrıkulu', '0549 204 12 28', 1, '2026-08-30 15:45:20', 0, NULL, '2024-09-09 09:40:10', 0, NULL, NULL),
(2229, '202407002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Polat Kerem', N'Çeltik', '0550 204 12 29', 1, '2026-09-02 09:00:15', 0, NULL, '2024-09-09 11:25:35', 0, NULL, NULL),
(2230, '202407003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Rabia Tuana', N'Dikmen', '0551 204 12 30', 1, '2026-08-25 13:35:40', 0, NULL, '2024-09-10 10:30:20', 0, NULL, NULL),
(2231, '202407004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Samet Ufuk', N'Tellioğlu', '0552 204 12 31', 1, '2026-08-28 16:50:10', 0, NULL, '2024-09-10 14:15:45', 0, NULL, NULL),
(2232, '202407005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Şule İrem', N'Balcıoğlu', '0553 204 12 32', 1, '2026-08-31 10:10:55', 0, NULL, '2024-09-11 09:25:15', 0, NULL, NULL),
(2233, '202407006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tolgahan Efe', N'Sevindik', '0554 204 12 33', 1, '2026-09-02 13:45:20', 0, NULL, '2024-09-11 11:35:00', 0, NULL, NULL);

SET IDENTITY_INSERT dbo.Kullanicilar OFF;

SET IDENTITY_INSERT dbo.Ogrenciler ON;

INSERT INTO dbo.Ogrenciler (
    OgrenciID, KullaniciID, OgrenciNo, BolumID, DanismanID, KayitYili, Sinif,
    AktifMi, SilinmeTarihi, SilenKullaniciID
)
VALUES
(179, 2179, '202606001', 6, 20, 2026, 1, 1, NULL, NULL),
(180, 2180, '202606002', 6, 20, 2026, 1, 1, NULL, NULL),
(181, 2181, '202606003', 6, 20, 2026, 1, 1, NULL, NULL),
(182, 2182, '202606004', 6, 20, 2026, 1, 1, NULL, NULL),
(183, 2183, '202606005', 6, 20, 2026, 1, 1, NULL, NULL),
(184, 2184, '202606006', 6, 20, 2026, 1, 1, NULL, NULL),
(185, 2185, '202606007', 6, 20, 2026, 1, 1, NULL, NULL),
(186, 2186, '202606008', 6, 20, 2026, 1, 1, NULL, NULL),
(187, 2187, '202606009', 6, 20, 2026, 1, 1, NULL, NULL),
(188, 2188, '202606010', 6, 20, 2026, 1, 1, NULL, NULL),
(189, 2189, '202506001', 6, 21, 2025, 2, 1, NULL, NULL),
(190, 2190, '202506002', 6, 21, 2025, 2, 1, NULL, NULL),
(191, 2191, '202506003', 6, 21, 2025, 2, 1, NULL, NULL),
(192, 2192, '202506004', 6, 21, 2025, 2, 1, NULL, NULL),
(193, 2193, '202506005', 6, 21, 2025, 2, 1, NULL, NULL),
(194, 2194, '202506006', 6, 21, 2025, 2, 1, NULL, NULL),
(195, 2195, '202506007', 6, 21, 2025, 2, 1, NULL, NULL),
(196, 2196, '202506008', 6, 21, 2025, 2, 1, NULL, NULL),
(197, 2197, '202506009', 6, 21, 2025, 2, 1, NULL, NULL),
(198, 2198, '202406001', 6, 22, 2024, 3, 1, NULL, NULL),
(199, 2199, '202406002', 6, 22, 2024, 3, 1, NULL, NULL),
(200, 2200, '202406003', 6, 22, 2024, 3, 1, NULL, NULL),
(201, 2201, '202406004', 6, 22, 2024, 3, 1, NULL, NULL),
(202, 2202, '202406005', 6, 22, 2024, 3, 1, NULL, NULL),
(203, 2203, '202406006', 6, 22, 2024, 3, 1, NULL, NULL),
(204, 2204, '202406007', 6, 22, 2024, 3, 1, NULL, NULL),
(205, 2205, '202406008', 6, 22, 2024, 3, 1, NULL, NULL),
(206, 2206, '202406009', 6, 22, 2024, 3, 1, NULL, NULL),
(207, 2207, '202206001', 6, 23, 2022, 4, 1, NULL, NULL),
(208, 2208, '202306001', 6, 23, 2023, 4, 1, NULL, NULL),
(209, 2209, '202306002', 6, 23, 2023, 4, 1, NULL, NULL),
(210, 2210, '202306003', 6, 23, 2023, 4, 1, NULL, NULL),
(211, 2211, '202306004', 6, 23, 2023, 4, 1, NULL, NULL),
(212, 2212, '202306005', 6, 23, 2023, 4, 1, NULL, NULL),
(213, 2213, '202306006', 6, 23, 2023, 4, 1, NULL, NULL),
(214, 2214, '202306007', 6, 23, 2023, 4, 1, NULL, NULL),
(215, 2215, '202607001', 7, 24, 2026, 1, 1, NULL, NULL),
(216, 2216, '202607002', 7, 24, 2026, 1, 1, NULL, NULL),
(217, 2217, '202607003', 7, 24, 2026, 1, 1, NULL, NULL),
(218, 2218, '202607004', 7, 24, 2026, 1, 1, NULL, NULL),
(219, 2219, '202607005', 7, 24, 2026, 1, 1, NULL, NULL),
(220, 2220, '202607006', 7, 24, 2026, 1, 1, NULL, NULL),
(221, 2221, '202607007', 7, 24, 2026, 1, 1, NULL, NULL),
(222, 2222, '202507001', 7, 25, 2025, 2, 1, NULL, NULL),
(223, 2223, '202507002', 7, 25, 2025, 2, 1, NULL, NULL),
(224, 2224, '202507003', 7, 25, 2025, 2, 1, NULL, NULL),
(225, 2225, '202507004', 7, 25, 2025, 2, 1, NULL, NULL),
(226, 2226, '202507005', 7, 25, 2025, 2, 1, NULL, NULL),
(227, 2227, '202507006', 7, 25, 2025, 2, 1, NULL, NULL),
(228, 2228, '202407001', 7, 26, 2024, 3, 1, NULL, NULL),
(229, 2229, '202407002', 7, 26, 2024, 3, 1, NULL, NULL),
(230, 2230, '202407003', 7, 26, 2024, 3, 1, NULL, NULL),
(231, 2231, '202407004', 7, 26, 2024, 3, 1, NULL, NULL),
(232, 2232, '202407005', 7, 26, 2024, 3, 1, NULL, NULL),
(233, 2233, '202407006', 7, 26, 2024, 3, 1, NULL, NULL);

SET IDENTITY_INSERT dbo.Ogrenciler OFF;

SELECT COUNT(*) AS Ogrenci, COUNT(DISTINCT OgrenciNo) AS TekilNo
FROM dbo.Ogrenciler WHERE OgrenciID BETWEEN 179 AND 233;

/* ADIM 6.5 */

SET NOCOUNT ON;

SET IDENTITY_INSERT dbo.Kullanicilar ON;

INSERT INTO dbo.Kullanicilar (
    KullaniciID, Eposta, ParolaHash, ParolaSalt, RolID, Ad, Soyad, Telefon,
    AktifMi, SonGirisTarihi, BasarisizGirisSayisi, KilitBitisTarihi, OlusturmaTarihi,
    AnonimMi, AnonimlestirmeTarihi, AnonimlestirmeTalepNo
)
VALUES
(2234, '202608001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ahmet Can', N'Yalçın', '0530 205 12 34', 1, '2026-08-28 10:25:15', 0, NULL, '2026-09-01 09:15:20', 0, NULL, NULL),
(2235, '202608002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ayşe Sena', N'Gündüz', '0531 205 12 35', 1, '2026-08-29 14:15:40', 0, NULL, '2026-09-01 10:30:10', 0, NULL, NULL),
(2236, '202608003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Batuhan', N'Korkmaz', '0532 205 12 36', 1, '2026-08-25 16:10:00', 0, NULL, '2026-09-01 11:15:45', 0, NULL, NULL),
(2237, '202608004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Beyza Nur', N'Demir', '0533 205 12 37', 1, '2026-09-01 08:45:30', 0, NULL, '2026-09-02 09:10:00', 0, NULL, NULL),
(2238, '202608005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cemre', N'Öztürk', '0534 205 12 38', 1, '2026-08-27 13:50:20', 0, NULL, '2026-09-02 10:00:15', 0, NULL, NULL),
(2239, '202608006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Emirhan', N'Koç', '0535 205 12 39', 1, '2026-08-30 17:15:10', 0, NULL, '2026-09-02 11:10:40', 0, NULL, NULL),
(2240, '202608007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ezgi', N'Aslan', '0536 205 12 40', 1, '2026-08-26 11:20:45', 0, NULL, '2026-09-02 12:45:00', 0, NULL, NULL),
(2241, '202608008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Furkan', N'Aydın', '0537 205 12 41', 1, '2026-08-31 09:30:00', 0, NULL, '2026-09-02 14:15:20', 0, NULL, NULL),
(2242, '202608009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gamze', N'Yılmaz', '0538 205 12 42', 1, '2026-09-01 15:25:35', 0, NULL, '2026-09-02 15:20:10', 0, NULL, NULL),
(2243, '202608010@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hakan', N'Şahin', '0539 205 12 43', 1, '2026-08-24 15:10:15', 0, NULL, '2026-09-02 16:05:40', 0, NULL, NULL),
(2244, '202608011@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İlayda', N'Çelik', '0540 205 12 44', 1, '2026-08-28 12:40:00', 0, NULL, '2026-09-02 16:40:15', 0, NULL, NULL),
(2245, '202608012@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kadir Efe', N'Bozkurt', '0541 205 12 45', 1, '2026-08-29 18:20:30', 0, NULL, '2026-09-02 17:15:30', 0, NULL, NULL),
(2246, '202508001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kübra', N'Duran', '0542 205 12 46', 1, '2026-08-25 11:20:10', 0, NULL, '2025-09-08 09:30:15', 0, NULL, NULL),
(2247, '202508002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Mert', N'Güler', '0543 205 12 47', 1, '2026-08-27 15:45:00', 0, NULL, '2025-09-08 10:20:40', 0, NULL, NULL),
(2248, '202508003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Merve Nur', N'Erdoğan', '0544 205 12 48', 1, '2026-08-30 09:15:45', 0, NULL, '2025-09-08 11:45:10', 0, NULL, NULL),
(2249, '202508004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Murat', N'Polat', '0545 205 12 49', 1, '2026-08-26 14:10:20', 0, NULL, '2025-09-09 13:10:00', 0, NULL, NULL),
(2250, '202508005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nisa', N'Kurt', '0546 205 12 50', 1, '2026-08-29 16:40:35', 0, NULL, '2025-09-09 14:55:20', 0, NULL, NULL),
(2251, '202508006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Oğuzhan', N'Kaya', '0547 205 12 51', 1, '2026-09-01 10:30:15', 0, NULL, '2025-09-10 10:15:30', 0, NULL, NULL),
(2252, '202508007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Özlem', N'Yıldız', '0548 205 12 52', 1, '2026-08-24 13:55:40', 0, NULL, '2025-09-10 11:35:10', 0, NULL, NULL),
(2253, '202508008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Samet', N'Aksoy', '0549 205 12 53', 1, '2026-08-28 17:30:10', 0, NULL, '2025-09-11 09:25:40', 0, NULL, NULL),
(2254, '202508009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Seda', N'Tekin', '0550 205 12 54', 1, '2026-08-31 11:15:00', 0, NULL, '2025-09-11 14:10:15', 0, NULL, NULL),
(2255, '202508010@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tolga', N'Bulut', '0551 205 12 55', 1, '2026-09-02 09:40:25', 0, NULL, '2025-09-12 10:35:50', 0, NULL, NULL),
(2256, '202508011@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tuğçe', N'Yavuz', '0552 205 12 56', 1, '2026-08-26 15:35:10', 0, NULL, '2025-09-12 13:45:00', 0, NULL, NULL),
(2257, '202408001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Umut Can', N'Şen', '0553 205 12 57', 1, '2026-08-25 10:20:30', 0, NULL, '2024-09-09 09:15:20', 0, NULL, NULL),
(2258, '202408002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yağmur', N'Çetin', '0554 205 12 58', 1, '2026-08-27 14:35:15', 0, NULL, '2024-09-09 10:50:35', 0, NULL, NULL),
(2259, '202408003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yasin', N'Güneş', '0555 205 12 59', 1, '2026-08-30 11:25:40', 0, NULL, '2024-09-10 11:30:10', 0, NULL, NULL),
(2260, '202408004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zehra', N'Toprak', '0556 205 12 60', 1, '2026-08-26 16:15:00', 0, NULL, '2024-09-10 14:15:00', 0, NULL, NULL),
(2261, '202408005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Alperen', N'Karaca', '0557 205 12 61', 1, '2026-08-28 09:50:20', 0, NULL, '2024-09-11 10:20:45', 0, NULL, NULL),
(2262, '202408006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Berna', N'Avcı', '0558 205 12 62', 1, '2026-08-31 15:45:10', 0, NULL, '2024-09-11 13:40:00', 0, NULL, NULL),
(2263, '202408007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Caner', N'Taş', '0559 205 12 63', 1, '2026-09-01 11:20:30', 0, NULL, '2024-09-12 09:45:15', 0, NULL, NULL),
(2264, '202408008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Derya', N'Doğan', '0530 205 12 64', 1, '2026-08-24 17:05:40', 0, NULL, '2024-09-12 11:15:30', 0, NULL, NULL),
(2265, '202408009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Enes', N'Kılıç', '0531 205 12 65', 1, '2026-08-29 10:20:15', 0, NULL, '2024-09-13 14:40:20', 0, NULL, NULL),
(2266, '202408010@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gizem', N'Uçar', '0532 205 12 66', 1, '2026-09-02 12:45:00', 0, NULL, '2024-09-13 16:05:10', 0, NULL, NULL),
(2267, '202208001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hasan Basri', N'Akça', '0533 205 12 67', 1, '2026-08-27 16:10:25', 0, NULL, '2022-09-12 10:15:20', 0, NULL, NULL),
(2268, '202208002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hilal', N'Sarı', '0534 205 12 68', 1, '2026-08-30 11:35:40', 0, NULL, '2022-09-12 11:30:45', 0, NULL, NULL),
(2269, '202308001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İbrahim', N'Özdemir', '0535 205 12 69', 1, '2026-08-26 16:25:30', 0, NULL, '2023-09-11 09:30:15', 0, NULL, NULL),
(2270, '202308002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Melek', N'Sever', '0536 205 12 70', 1, '2026-08-28 10:05:15', 0, NULL, '2023-09-11 11:15:00', 0, NULL, NULL),
(2271, '202308003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Muhammet', N'Turan', '0537 205 12 71', 1, '2026-08-31 15:50:20', 0, NULL, '2023-09-12 10:20:40', 0, NULL, NULL),
(2272, '202308004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nurdan', N'Erdem', '0538 205 12 72', 1, '2026-09-01 11:30:00', 0, NULL, '2023-09-12 14:35:10', 0, NULL, NULL),
(2273, '202308005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Okan', N'Gök', '0539 205 12 73', 1, '2026-08-24 17:20:40', 0, NULL, '2023-09-13 09:40:00', 0, NULL, NULL),
(2274, '202308006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Rabia', N'Keskin', '0540 205 12 74', 1, '2026-08-29 10:35:15', 0, NULL, '2023-09-13 13:25:30', 0, NULL, NULL),
(2275, '202308007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Serdar', N'Alkan', '0541 205 12 75', 1, '2026-09-02 12:50:35', 0, NULL, '2023-09-14 10:45:15', 0, NULL, NULL),
(2276, '202308008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Sümeyye', N'Çelikten', '0542 205 12 76', 1, '2026-08-27 16:15:00', 0, NULL, '2023-09-14 15:20:40', 0, NULL, NULL),
(2277, '202609001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ali İhsan', N'Bayrak', '0543 205 12 77', 1, '2026-08-28 11:15:20', 0, NULL, '2026-09-01 09:25:40', 0, NULL, NULL),
(2278, '202609002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Aslı', N'Dursun', '0544 205 12 78', 1, '2026-08-29 15:20:00', 0, NULL, '2026-09-01 11:05:15', 0, NULL, NULL),
(2279, '202609003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Baran', N'Acar', '0545 205 12 79', 1, '2026-08-25 14:10:30', 0, NULL, '2026-09-01 13:50:00', 0, NULL, NULL),
(2280, '202609004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Büşra Nur', N'Demirtaş', '0546 205 12 80', 1, '2026-09-01 09:25:45', 0, NULL, '2026-09-02 09:35:10', 0, NULL, NULL),
(2281, '202609005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cihan', N'Karakaya', '0547 205 12 81', 1, '2026-08-27 16:20:10', 0, NULL, '2026-09-02 10:40:25', 0, NULL, NULL),
(2282, '202609006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Dilek', N'Çakmak', '0548 205 12 82', 1, '2026-08-30 13:55:00', 0, NULL, '2026-09-02 12:10:00', 0, NULL, NULL),
(2283, '202609007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Emre', N'Yaman', '0549 205 12 83', 1, '2026-08-26 10:15:35', 0, NULL, '2026-09-02 14:15:40', 0, NULL, NULL),
(2284, '202609008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Fatma Betül', N'Arslan', '0550 205 12 84', 1, '2026-08-29 14:40:20', 0, NULL, '2026-09-02 16:30:15', 0, NULL, NULL),
(2285, '202509001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gökhan', N'Kandemir', '0551 205 12 85', 1, '2026-09-01 16:50:00', 0, NULL, '2025-09-08 09:40:20', 0, NULL, NULL),
(2286, '202509002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hatice Kübra', N'Bilgin', '0552 205 12 86', 1, '2026-08-24 17:10:40', 0, NULL, '2025-09-08 11:20:10', 0, NULL, NULL),
(2287, '202509003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İsmail', N'Pala', '0553 205 12 87', 1, '2026-08-28 11:00:15', 0, NULL, '2025-09-09 10:15:35', 0, NULL, NULL),
(2288, '202509004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Melike', N'Sönmez', '0554 205 12 88', 1, '2026-08-31 14:25:30', 0, NULL, '2025-09-09 14:30:10', 0, NULL, NULL),
(2289, '202509005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Onur', N'Çevik', '0555 205 12 89', 1, '2026-08-27 11:35:10', 0, NULL, '2025-09-10 09:15:40', 0, NULL, NULL),
(2290, '202509006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Rümeysa', N'Ekinci', '0556 205 12 90', 1, '2026-08-30 15:50:25', 0, NULL, '2025-09-10 11:50:00', 0, NULL, NULL),
(2291, '202509007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Semih', N'Altun', '0557 205 12 91', 1, '2026-09-02 09:05:00', 0, NULL, '2025-09-11 13:20:15', 0, NULL, NULL),
(2292, '202409001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Sinem', N'Gül', '0558 205 12 92', 1, '2026-08-25 13:40:15', 0, NULL, '2024-09-09 09:30:20', 0, NULL, NULL),
(2293, '202409002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Taha', N'Özkan', '0559 205 12 93', 1, '2026-08-28 16:55:40', 0, NULL, '2024-09-09 11:15:00', 0, NULL, NULL),
(2294, '202409003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tuğba', N'Kocaman', '0530 205 12 94', 1, '2026-08-31 10:15:10', 0, NULL, '2024-09-10 10:10:30', 0, NULL, NULL),
(2295, '202409004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Uğur Can', N'Başaran', '0531 205 12 95', 1, '2026-09-02 13:50:20', 0, NULL, '2024-09-10 14:00:15', 0, NULL, NULL),
(2296, '202409005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yasemin', N'Dinçer', '0532 205 12 96', 1, '2026-08-26 14:30:45', 0, NULL, '2024-09-11 09:20:40', 0, NULL, NULL),
(2297, '202409006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yunus Emre', N'Coşkun', '0533 205 12 97', 1, '2026-08-29 17:15:30', 0, NULL, '2024-09-11 11:45:00', 0, NULL, NULL),
(2298, '202409007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zeynep Ece', N'Albayrak', '0534 205 12 98', 1, '2026-09-01 11:10:00', 0, NULL, '2024-09-12 14:30:20', 0, NULL, NULL),
(2299, '202209001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ahmet Burak', N'Gündoğdu', '0535 205 12 99', 1, '2026-08-27 16:30:15', 0, NULL, '2022-09-12 10:20:00', 0, NULL, NULL),
(2300, '202309001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ayşenur', N'Ceylan', '0536 205 13 00', 1, '2026-08-30 11:40:00', 0, NULL, '2023-09-11 09:35:10', 0, NULL, NULL),
(2301, '202309002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Batuhan', N'Dağdeviren', '0537 205 13 01', 1, '2026-08-26 16:35:20', 0, NULL, '2023-09-11 11:20:45', 0, NULL, NULL),
(2302, '202309003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Büşra', N'Kandur', '0538 205 13 02', 1, '2026-08-29 09:45:10', 0, NULL, '2023-09-12 10:15:30', 0, NULL, NULL),
(2303, '202309004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Emir', N'Özdemir', '0539 205 13 03', 1, '2026-09-01 15:30:40', 0, NULL, '2023-09-12 14:45:00', 0, NULL, NULL),
(2304, '202309005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gözde', N'Yeşilyurt', '0540 205 13 04', 1, '2026-08-24 17:25:15', 0, NULL, '2023-09-13 09:50:20', 0, NULL, NULL);

SET IDENTITY_INSERT dbo.Kullanicilar OFF;

SET IDENTITY_INSERT dbo.Ogrenciler ON;

INSERT INTO dbo.Ogrenciler (
    OgrenciID, KullaniciID, OgrenciNo, BolumID, DanismanID, KayitYili, Sinif,
    AktifMi, SilinmeTarihi, SilenKullaniciID
)
VALUES
(234, 2234, '202608001', 8, 27, 2026, 1, 1, NULL, NULL),
(235, 2235, '202608002', 8, 27, 2026, 1, 1, NULL, NULL),
(236, 2236, '202608003', 8, 27, 2026, 1, 1, NULL, NULL),
(237, 2237, '202608004', 8, 27, 2026, 1, 1, NULL, NULL),
(238, 2238, '202608005', 8, 27, 2026, 1, 1, NULL, NULL),
(239, 2239, '202608006', 8, 27, 2026, 1, 1, NULL, NULL),
(240, 2240, '202608007', 8, 27, 2026, 1, 1, NULL, NULL),
(241, 2241, '202608008', 8, 27, 2026, 1, 1, NULL, NULL),
(242, 2242, '202608009', 8, 27, 2026, 1, 1, NULL, NULL),
(243, 2243, '202608010', 8, 27, 2026, 1, 1, NULL, NULL),
(244, 2244, '202608011', 8, 27, 2026, 1, 1, NULL, NULL),
(245, 2245, '202608012', 8, 27, 2026, 1, 1, NULL, NULL),
(246, 2246, '202508001', 8, 28, 2025, 2, 1, NULL, NULL),
(247, 2247, '202508002', 8, 28, 2025, 2, 1, NULL, NULL),
(248, 2248, '202508003', 8, 28, 2025, 2, 1, NULL, NULL),
(249, 2249, '202508004', 8, 28, 2025, 2, 1, NULL, NULL),
(250, 2250, '202508005', 8, 28, 2025, 2, 1, NULL, NULL),
(251, 2251, '202508006', 8, 28, 2025, 2, 1, NULL, NULL),
(252, 2252, '202508007', 8, 28, 2025, 2, 1, NULL, NULL),
(253, 2253, '202508008', 8, 28, 2025, 2, 1, NULL, NULL),
(254, 2254, '202508009', 8, 28, 2025, 2, 1, NULL, NULL),
(255, 2255, '202508010', 8, 28, 2025, 2, 1, NULL, NULL),
(256, 2256, '202508011', 8, 28, 2025, 2, 1, NULL, NULL),
(257, 2257, '202408001', 8, 29, 2024, 3, 1, NULL, NULL),
(258, 2258, '202408002', 8, 29, 2024, 3, 1, NULL, NULL),
(259, 2259, '202408003', 8, 29, 2024, 3, 1, NULL, NULL),
(260, 2260, '202408004', 8, 29, 2024, 3, 1, NULL, NULL),
(261, 2261, '202408005', 8, 29, 2024, 3, 1, NULL, NULL),
(262, 2262, '202408006', 8, 29, 2024, 3, 1, NULL, NULL),
(263, 2263, '202408007', 8, 29, 2024, 3, 1, NULL, NULL),
(264, 2264, '202408008', 8, 29, 2024, 3, 1, NULL, NULL),
(265, 2265, '202408009', 8, 29, 2024, 3, 1, NULL, NULL),
(266, 2266, '202408010', 8, 29, 2024, 3, 1, NULL, NULL),
(267, 2267, '202208001', 8, 30, 2022, 4, 1, NULL, NULL),
(268, 2268, '202208002', 8, 30, 2022, 4, 1, NULL, NULL),
(269, 2269, '202308001', 8, 30, 2023, 4, 1, NULL, NULL),
(270, 2270, '202308002', 8, 30, 2023, 4, 1, NULL, NULL),
(271, 2271, '202308003', 8, 30, 2023, 4, 1, NULL, NULL),
(272, 2272, '202308004', 8, 30, 2023, 4, 1, NULL, NULL),
(273, 2273, '202308005', 8, 30, 2023, 4, 1, NULL, NULL),
(274, 2274, '202308006', 8, 30, 2023, 4, 1, NULL, NULL),
(275, 2275, '202308007', 8, 30, 2023, 4, 1, NULL, NULL),
(276, 2276, '202308008', 8, 30, 2023, 4, 1, NULL, NULL),
(277, 2277, '202609001', 9, 31, 2026, 1, 1, NULL, NULL),
(278, 2278, '202609002', 9, 31, 2026, 1, 1, NULL, NULL),
(279, 2279, '202609003', 9, 31, 2026, 1, 1, NULL, NULL),
(280, 2280, '202609004', 9, 31, 2026, 1, 1, NULL, NULL),
(281, 2281, '202609005', 9, 31, 2026, 1, 1, NULL, NULL),
(282, 2282, '202609006', 9, 31, 2026, 1, 1, NULL, NULL),
(283, 2283, '202609007', 9, 31, 2026, 1, 1, NULL, NULL),
(284, 2284, '202609008', 9, 31, 2026, 1, 1, NULL, NULL),
(285, 2285, '202509001', 9, 32, 2025, 2, 1, NULL, NULL),
(286, 2286, '202509002', 9, 32, 2025, 2, 1, NULL, NULL),
(287, 2287, '202509003', 9, 32, 2025, 2, 1, NULL, NULL),
(288, 2288, '202509004', 9, 32, 2025, 2, 1, NULL, NULL),
(289, 2289, '202509005', 9, 32, 2025, 2, 1, NULL, NULL),
(290, 2290, '202509006', 9, 32, 2025, 2, 1, NULL, NULL),
(291, 2291, '202509007', 9, 32, 2025, 2, 1, NULL, NULL),
(292, 2292, '202409001', 9, 33, 2024, 3, 1, NULL, NULL),
(293, 2293, '202409002', 9, 33, 2024, 3, 1, NULL, NULL),
(294, 2294, '202409003', 9, 33, 2024, 3, 1, NULL, NULL),
(295, 2295, '202409004', 9, 33, 2024, 3, 1, NULL, NULL),
(296, 2296, '202409005', 9, 33, 2024, 3, 1, NULL, NULL),
(297, 2297, '202409006', 9, 33, 2024, 3, 1, NULL, NULL),
(298, 2298, '202409007', 9, 33, 2024, 3, 1, NULL, NULL),
(299, 2299, '202209001', 9, 34, 2022, 4, 1, NULL, NULL),
(300, 2300, '202309001', 9, 34, 2023, 4, 1, NULL, NULL),
(301, 2301, '202309002', 9, 34, 2023, 4, 1, NULL, NULL),
(302, 2302, '202309003', 9, 34, 2023, 4, 1, NULL, NULL),
(303, 2303, '202309004', 9, 34, 2023, 4, 1, NULL, NULL),
(304, 2304, '202309005', 9, 34, 2023, 4, 1, NULL, NULL);

SET IDENTITY_INSERT dbo.Ogrenciler OFF;

SELECT COUNT(*) AS Ogrenci, COUNT(DISTINCT OgrenciNo) AS TekilNo
FROM dbo.Ogrenciler WHERE OgrenciID BETWEEN 234 AND 304;

/* ADIM 6.6 */

SET NOCOUNT ON;

SET IDENTITY_INSERT dbo.Kullanicilar ON;

INSERT INTO dbo.Kullanicilar (
    KullaniciID, Eposta, ParolaHash, ParolaSalt, RolID, Ad, Soyad, Telefon,
    AktifMi, SonGirisTarihi, BasarisizGirisSayisi, KilitBitisTarihi, OlusturmaTarihi,
    AnonimMi, AnonimlestirmeTarihi, AnonimlestirmeTalepNo
)
VALUES
(2305, '202610001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Alperen', N'Kılıç', '0530 206 13 05', 1, '2026-08-28 10:20:15', 0, NULL, '2026-09-01 09:15:30', 0, NULL, NULL),
(2306, '202610002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ayşe Gül', N'Bozkurt', '0531 206 13 06', 1, '2026-08-29 14:15:40', 0, NULL, '2026-09-01 10:30:10', 0, NULL, NULL),
(2307, '202610003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Batuhan', N'Serin', '0532 206 13 07', 1, '2026-08-25 16:10:00', 0, NULL, '2026-09-01 11:15:45', 0, NULL, NULL),
(2308, '202610004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ceren Nur', N'Akdağ', '0533 206 13 08', 1, '2026-09-01 08:45:30', 0, NULL, '2026-09-02 09:10:00', 0, NULL, NULL),
(2309, '202610005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Deniz Can', N'Soylu', '0534 206 13 09', 1, '2026-08-27 13:50:20', 0, NULL, '2026-09-02 10:00:15', 0, NULL, NULL),
(2310, '202610006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Elif Sena', N'Yıldız', '0535 206 13 10', 1, '2026-08-30 17:15:10', 0, NULL, '2026-09-02 11:10:40', 0, NULL, NULL),
(2311, '202610007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Fatih Mehmet', N'Uysal', '0536 206 13 11', 1, '2026-08-26 11:20:45', 0, NULL, '2026-09-02 12:45:00', 0, NULL, NULL),
(2312, '202510001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gizem Naz', N'Çolak', '0537 206 13 12', 1, '2026-08-31 09:30:00', 0, NULL, '2025-09-08 09:30:15', 0, NULL, NULL),
(2313, '202510002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hakan Burak', N'Topçu', '0538 206 13 13', 1, '2026-09-01 15:25:35', 0, NULL, '2025-09-08 10:20:40', 0, NULL, NULL),
(2314, '202510003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İpek', N'Dilaver', '0539 206 13 14', 1, '2026-08-24 15:10:15', 0, NULL, '2025-09-08 11:45:10', 0, NULL, NULL),
(2315, '202510004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kerem Cem', N'Vural', '0540 206 13 15', 1, '2026-08-28 12:40:00', 0, NULL, '2025-09-09 13:10:00', 0, NULL, NULL),
(2316, '202510005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Leyla Su', N'Tanrıkulu', '0541 206 13 16', 1, '2026-08-29 18:20:30', 0, NULL, '2025-09-09 14:55:20', 0, NULL, NULL),
(2317, '202510006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Murat Kaan', N'Ekinci', '0542 206 13 17', 1, '2026-08-25 11:20:10', 0, NULL, '2025-09-10 10:15:30', 0, NULL, NULL),
(2318, '202510007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nur Banu', N'Dağcı', '0543 206 13 18', 1, '2026-08-27 15:45:00', 0, NULL, '2025-09-10 11:35:10', 0, NULL, NULL),
(2319, '202410001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Oğuzhan', N'Çevik', '0544 206 13 19', 1, '2026-08-30 09:15:45', 0, NULL, '2024-09-09 09:15:20', 0, NULL, NULL),
(2320, '202410002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Pınar Dilara', N'Sezgin', '0545 206 13 20', 1, '2026-08-26 14:10:20', 0, NULL, '2024-09-09 10:50:35', 0, NULL, NULL),
(2321, '202410003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Rıdvan Erdem', N'Güler', '0546 206 13 21', 1, '2026-08-29 16:40:35', 0, NULL, '2024-09-10 11:30:10', 0, NULL, NULL),
(2322, '202410004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Selin Melisa', N'Kaya', '0547 206 13 22', 1, '2026-09-01 10:30:15', 0, NULL, '2024-09-10 14:15:00', 0, NULL, NULL),
(2323, '202410005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tolga Alp', N'Toker', '0548 206 13 23', 1, '2026-08-24 13:55:40', 0, NULL, '2024-09-11 10:20:45', 0, NULL, NULL),
(2324, '202410006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yasemin', N'Çetin', '0549 206 13 24', 1, '2026-08-28 17:30:10', 0, NULL, '2024-09-11 13:40:00', 0, NULL, NULL),
(2325, '202210001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zafer Mert', N'Bozkurt', '0550 206 13 25', 1, '2026-08-31 11:15:00', 0, NULL, '2022-09-12 10:15:20', 0, NULL, NULL),
(2326, '202310001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Aslıhan', N'Güven', '0551 206 13 26', 1, '2026-09-02 09:40:25', 0, NULL, '2023-09-11 09:30:15', 0, NULL, NULL),
(2327, '202310002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Berkay', N'Doğan', '0552 206 13 27', 1, '2026-08-26 15:35:10', 0, NULL, '2023-09-11 11:15:00', 0, NULL, NULL),
(2328, '202310003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Derya Tuğçe', N'Arıkan', '0553 206 13 28', 1, '2026-08-25 10:20:30', 0, NULL, '2023-09-12 10:20:40', 0, NULL, NULL),
(2329, '202310004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Emre Yiğit', N'Candan', '0554 206 13 29', 1, '2026-08-27 14:35:15', 0, NULL, '2023-09-12 14:35:10', 0, NULL, NULL),
(2330, '202310005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Fatma Zehra', N'Şimşek', '0555 206 13 30', 1, '2026-08-30 11:25:40', 0, NULL, '2023-09-13 09:40:00', 0, NULL, NULL),
(2331, '202611001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Görkem Kaan', N'Yavuz', '0556 206 13 31', 1, '2026-08-28 11:15:20', 0, NULL, '2026-09-01 09:25:40', 0, NULL, NULL),
(2332, '202611002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hatice Kübra', N'Karaca', '0557 206 13 32', 1, '2026-08-29 15:20:00', 0, NULL, '2026-09-01 11:05:15', 0, NULL, NULL),
(2333, '202611003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İlker Tuna', N'Acar', '0558 206 13 33', 1, '2026-08-25 14:10:30', 0, NULL, '2026-09-01 13:50:00', 0, NULL, NULL),
(2334, '202611004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Janset Berra', N'Bilgin', '0559 206 13 34', 1, '2026-09-01 09:25:45', 0, NULL, '2026-09-02 09:35:10', 0, NULL, NULL),
(2335, '202611005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Koray Selim', N'Sözer', '0530 206 13 35', 1, '2026-08-27 16:20:10', 0, NULL, '2026-09-02 10:40:25', 0, NULL, NULL),
(2336, '202611006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Melike Sultan', N'Pekcan', '0531 206 13 36', 1, '2026-08-30 13:55:00', 0, NULL, '2026-09-02 12:10:00', 0, NULL, NULL),
(2337, '202611007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nihat Efe', N'Demircan', '0532 206 13 37', 1, '2026-08-26 10:15:35', 0, NULL, '2026-09-02 14:15:40', 0, NULL, NULL),
(2338, '202511001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Özge Cansu', N'Göktaş', '0533 206 13 38', 1, '2026-08-29 14:40:20', 0, NULL, '2025-09-08 09:40:20', 0, NULL, NULL),
(2339, '202511002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Polat Caner', N'Aslan', '0534 206 13 39', 1, '2026-09-01 16:50:00', 0, NULL, '2025-09-08 11:20:10', 0, NULL, NULL),
(2340, '202511003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Rabia Beyza', N'Çakır', '0535 206 13 40', 1, '2026-08-24 17:10:40', 0, NULL, '2025-09-09 10:15:35', 0, NULL, NULL),
(2341, '202511004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Serhat Kutay', N'Barut', '0536 206 13 41', 1, '2026-08-28 11:00:15', 0, NULL, '2025-09-09 14:30:10', 0, NULL, NULL),
(2342, '202511005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Şevval Nur', N'Sancar', '0537 206 13 42', 1, '2026-08-31 14:25:30', 0, NULL, '2025-09-10 09:15:40', 0, NULL, NULL),
(2343, '202511006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tarık Ziya', N'Aydın', '0538 206 13 43', 1, '2026-08-27 11:35:10', 0, NULL, '2025-09-10 11:50:00', 0, NULL, NULL),
(2344, '202511007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tuğba Melis', N'Kaplan', '0539 206 13 44', 1, '2026-08-30 15:50:25', 0, NULL, '2025-09-11 13:20:15', 0, NULL, NULL),
(2345, '202411001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Umut Barış', N'Koçer', '0540 206 13 45', 1, '2026-09-02 09:05:00', 0, NULL, '2024-09-09 09:30:20', 0, NULL, NULL),
(2346, '202411002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Vildan Ece', N'Söğüt', '0541 206 13 46', 1, '2026-08-25 13:40:15', 0, NULL, '2024-09-09 11:15:00', 0, NULL, NULL),
(2347, '202411003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yağız Kaan', N'Turgut', '0542 206 13 47', 1, '2026-08-28 16:55:40', 0, NULL, '2024-09-10 10:10:30', 0, NULL, NULL),
(2348, '202411004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zeynep Serra', N'Yalçınkaya', '0543 206 13 48', 1, '2026-08-31 10:15:10', 0, NULL, '2024-09-10 14:00:15', 0, NULL, NULL),
(2349, '202411005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Arda Nedim', N'Örnek', '0544 206 13 49', 1, '2026-09-02 13:50:20', 0, NULL, '2024-09-11 09:20:40', 0, NULL, NULL),
(2350, '202411006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Betül Nilüfer', N'Çavuşoğlu', '0545 206 13 50', 1, '2026-08-26 14:30:45', 0, NULL, '2024-09-11 11:45:00', 0, NULL, NULL),
(2351, '202612001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cihan Burak', N'Karagöz', '0546 206 13 51', 1, '2026-08-29 17:15:30', 0, NULL, '2026-09-01 09:15:20', 0, NULL, NULL),
(2352, '202612002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Damla Nur', N'Tellioğlu', '0547 206 13 52', 1, '2026-09-01 11:10:00', 0, NULL, '2026-09-01 10:30:10', 0, NULL, NULL),
(2353, '202612003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Enes Malik', N'Kabadayı', '0548 206 13 53', 1, '2026-08-27 16:30:15', 0, NULL, '2026-09-01 11:15:45', 0, NULL, NULL),
(2354, '202612004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Funda Gül', N'Sandıkçı', '0549 206 13 54', 1, '2026-08-30 11:40:00', 0, NULL, '2026-09-02 09:10:00', 0, NULL, NULL),
(2355, '202612005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gökberk Eren', N'Duru', '0550 206 13 55', 1, '2026-08-26 16:35:20', 0, NULL, '2026-09-02 10:00:15', 0, NULL, NULL),
(2356, '202612006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Handan Şule', N'Alpat', '0551 206 13 56', 1, '2026-08-29 09:45:10', 0, NULL, '2026-09-02 11:10:40', 0, NULL, NULL),
(2357, '202612007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İbrahim Ethem', N'Çobanoğlu', '0552 206 13 57', 1, '2026-09-01 15:30:40', 0, NULL, '2026-09-02 12:45:00', 0, NULL, NULL),
(2358, '202612008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kevser Tuana', N'Kervan', '0553 206 13 58', 1, '2026-08-24 17:25:15', 0, NULL, '2026-09-02 14:15:20', 0, NULL, NULL),
(2359, '202612009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Levent Mert', N'Boyner', '0554 206 13 59', 1, '2026-08-28 10:25:15', 0, NULL, '2026-09-02 15:20:10', 0, NULL, NULL),
(2360, '202612010@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Merve Hilal', N'Tümer', '0555 206 13 60', 1, '2026-08-29 14:15:40', 0, NULL, '2026-09-02 16:05:40', 0, NULL, NULL),
(2361, '202612011@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nadir Can', N'Sungur', '0556 206 13 61', 1, '2026-08-25 16:10:00', 0, NULL, '2026-09-02 16:40:15', 0, NULL, NULL),
(2362, '202512001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Özlem Begüm', N'Aksoy', '0557 206 13 62', 1, '2026-08-27 15:45:00', 0, NULL, '2025-09-08 09:30:15', 0, NULL, NULL),
(2363, '202512002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ramazan Buğra', N'Bingöl', '0558 206 13 63', 1, '2026-08-30 09:15:45', 0, NULL, '2025-09-08 10:20:40', 0, NULL, NULL),
(2364, '202512003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Sevgi Nazlı', N'Şenkal', '0559 206 13 64', 1, '2026-08-26 14:10:20', 0, NULL, '2025-09-08 11:45:10', 0, NULL, NULL),
(2365, '202512004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Taha Yasin', N'Bağcı', '0530 206 13 65', 1, '2026-08-29 16:40:35', 0, NULL, '2025-09-09 13:10:00', 0, NULL, NULL),
(2366, '202512005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ülkü Ezel', N'Terzi', '0531 206 13 66', 1, '2026-09-01 10:30:15', 0, NULL, '2025-09-09 14:55:20', 0, NULL, NULL),
(2367, '202512006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Volkan Erdem', N'Köprülü', '0532 206 13 67', 1, '2026-08-24 13:55:40', 0, NULL, '2025-09-10 10:15:30', 0, NULL, NULL),
(2368, '202512007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yağmur Sıla', N'Sancak', '0533 206 13 68', 1, '2026-08-28 17:30:10', 0, NULL, '2025-09-10 11:35:10', 0, NULL, NULL),
(2369, '202512008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zafer Celal', N'Uluer', '0534 206 13 69', 1, '2026-08-31 11:15:00', 0, NULL, '2025-09-11 09:25:40', 0, NULL, NULL),
(2370, '202512009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Aybüke Eda', N'Çeliker', '0535 206 13 70', 1, '2026-09-02 09:40:25', 0, NULL, '2025-09-11 14:10:15', 0, NULL, NULL),
(2371, '202512010@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Burak Han', N'Soyer', '0536 206 13 71', 1, '2026-08-26 15:35:10', 0, NULL, '2025-09-12 10:35:50', 0, NULL, NULL),
(2372, '202412001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cansel Derya', N'Odabaşı', '0537 206 13 72', 1, '2026-08-25 10:20:30', 0, NULL, '2024-09-09 09:15:20', 0, NULL, NULL),
(2373, '202412002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Doğukan Arda', N'Sevindik', '0538 206 13 73', 1, '2026-08-27 14:35:15', 0, NULL, '2024-09-09 10:50:35', 0, NULL, NULL),
(2374, '202412003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ebru Nazan', N'Gökce', '0539 206 13 74', 1, '2026-08-30 11:25:40', 0, NULL, '2024-09-10 11:30:10', 0, NULL, NULL),
(2375, '202412004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Furkan Mert', N'Pektaş', '0540 206 13 75', 1, '2026-08-26 16:15:00', 0, NULL, '2024-09-10 14:15:00', 0, NULL, NULL),
(2376, '202412005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gizem Nil', N'Aydemir', '0541 206 13 76', 1, '2026-08-28 09:50:20', 0, NULL, '2024-09-11 10:20:45', 0, NULL, NULL),
(2377, '202412006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Halil İbrahim', N'Kayhan', '0542 206 13 77', 1, '2026-08-31 15:45:10', 0, NULL, '2024-09-11 13:40:00', 0, NULL, NULL),
(2378, '202412007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İrem Bahar', N'Sayar', '0543 206 13 78', 1, '2026-09-01 11:20:30', 0, NULL, '2024-09-12 09:45:15', 0, NULL, NULL),
(2379, '202412008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kadir Kaan', N'Özbay', '0544 206 13 79', 1, '2026-08-24 17:05:40', 0, NULL, '2024-09-12 11:15:30', 0, NULL, NULL),
(2380, '202412009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Lale Gülşah', N'Gedik', '0545 206 13 80', 1, '2026-08-29 10:20:15', 0, NULL, '2024-09-13 14:40:20', 0, NULL, NULL),
(2381, '202412010@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Muhammet Ali', N'Alagöz', '0546 206 13 81', 1, '2026-09-02 12:45:00', 0, NULL, '2024-09-13 16:05:10', 0, NULL, NULL),
(2382, '202212001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nisa Nur', N'Çeliköz', '0547 206 13 82', 1, '2026-08-27 16:10:25', 0, NULL, '2022-09-12 10:15:20', 0, NULL, NULL),
(2383, '202312001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Onur Batuhan', N'Baydur', '0548 206 13 83', 1, '2026-08-30 11:35:40', 0, NULL, '2023-09-11 09:30:15', 0, NULL, NULL),
(2384, '202312002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Pelin Berrak', N'Seğmen', '0549 206 13 84', 1, '2026-08-26 16:25:30', 0, NULL, '2023-09-11 11:15:00', 0, NULL, NULL),
(2385, '202312003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Rıza Mert', N'Aslan', '0550 206 13 85', 1, '2026-08-28 10:05:15', 0, NULL, '2023-09-12 10:20:40', 0, NULL, NULL),
(2386, '202312004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Selen Tuğçe', N'Köse', '0551 206 13 86', 1, '2026-08-31 15:50:20', 0, NULL, '2023-09-12 14:35:10', 0, NULL, NULL),
(2387, '202312005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tolgahan Zeki', N'Ünal', '0552 206 13 87', 1, '2026-09-01 11:30:00', 0, NULL, '2023-09-13 09:40:00', 0, NULL, NULL),
(2388, '202312006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yasemin Dicle', N'Özbilen', '0553 206 13 88', 1, '2026-08-24 17:20:40', 0, NULL, '2023-09-13 13:25:30', 0, NULL, NULL),
(2389, '202312007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yiğit Can', N'Taylan', '0554 206 13 89', 1, '2026-08-29 10:35:15', 0, NULL, '2023-09-14 10:45:15', 0, NULL, NULL),
(2390, '202312008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zehra Melisa', N'Sarp', '0555 206 13 90', 1, '2026-09-02 12:50:35', 0, NULL, '2023-09-14 15:20:40', 0, NULL, NULL);

SET IDENTITY_INSERT dbo.Kullanicilar OFF;

SET IDENTITY_INSERT dbo.Ogrenciler ON;

INSERT INTO dbo.Ogrenciler (
    OgrenciID, KullaniciID, OgrenciNo, BolumID, DanismanID, KayitYili, Sinif,
    AktifMi, SilinmeTarihi, SilenKullaniciID
)
VALUES
(305, 2305, '202610001', 10, 35, 2026, 1, 1, NULL, NULL),
(306, 2306, '202610002', 10, 35, 2026, 1, 1, NULL, NULL),
(307, 2307, '202610003', 10, 35, 2026, 1, 1, NULL, NULL),
(308, 2308, '202610004', 10, 35, 2026, 1, 1, NULL, NULL),
(309, 2309, '202610005', 10, 35, 2026, 1, 1, NULL, NULL),
(310, 2310, '202610006', 10, 35, 2026, 1, 1, NULL, NULL),
(311, 2311, '202610007', 10, 35, 2026, 1, 1, NULL, NULL),
(312, 2312, '202510001', 10, 36, 2025, 2, 1, NULL, NULL),
(313, 2313, '202510002', 10, 36, 2025, 2, 1, NULL, NULL),
(314, 2314, '202510003', 10, 36, 2025, 2, 1, NULL, NULL),
(315, 2315, '202510004', 10, 36, 2025, 2, 1, NULL, NULL),
(316, 2316, '202510005', 10, 36, 2025, 2, 1, NULL, NULL),
(317, 2317, '202510006', 10, 36, 2025, 2, 1, NULL, NULL),
(318, 2318, '202510007', 10, 36, 2025, 2, 1, NULL, NULL),
(319, 2319, '202410001', 10, 37, 2024, 3, 1, NULL, NULL),
(320, 2320, '202410002', 10, 37, 2024, 3, 1, NULL, NULL),
(321, 2321, '202410003', 10, 37, 2024, 3, 1, NULL, NULL),
(322, 2322, '202410004', 10, 37, 2024, 3, 1, NULL, NULL),
(323, 2323, '202410005', 10, 37, 2024, 3, 1, NULL, NULL),
(324, 2324, '202410006', 10, 37, 2024, 3, 1, NULL, NULL),
(325, 2325, '202210001', 10, 38, 2022, 4, 1, NULL, NULL),
(326, 2326, '202310001', 10, 38, 2023, 4, 1, NULL, NULL),
(327, 2327, '202310002', 10, 38, 2023, 4, 1, NULL, NULL),
(328, 2328, '202310003', 10, 38, 2023, 4, 1, NULL, NULL),
(329, 2329, '202310004', 10, 38, 2023, 4, 1, NULL, NULL),
(330, 2330, '202310005', 10, 38, 2023, 4, 1, NULL, NULL),
(331, 2331, '202611001', 11, 39, 2026, 1, 1, NULL, NULL),
(332, 2332, '202611002', 11, 39, 2026, 1, 1, NULL, NULL),
(333, 2333, '202611003', 11, 39, 2026, 1, 1, NULL, NULL),
(334, 2334, '202611004', 11, 39, 2026, 1, 1, NULL, NULL),
(335, 2335, '202611005', 11, 39, 2026, 1, 1, NULL, NULL),
(336, 2336, '202611006', 11, 39, 2026, 1, 1, NULL, NULL),
(337, 2337, '202611007', 11, 39, 2026, 1, 1, NULL, NULL),
(338, 2338, '202511001', 11, 40, 2025, 2, 1, NULL, NULL),
(339, 2339, '202511002', 11, 40, 2025, 2, 1, NULL, NULL),
(340, 2340, '202511003', 11, 40, 2025, 2, 1, NULL, NULL),
(341, 2341, '202511004', 11, 40, 2025, 2, 1, NULL, NULL),
(342, 2342, '202511005', 11, 40, 2025, 2, 1, NULL, NULL),
(343, 2343, '202511006', 11, 40, 2025, 2, 1, NULL, NULL),
(344, 2344, '202511007', 11, 40, 2025, 2, 1, NULL, NULL),
(345, 2345, '202411001', 11, 41, 2024, 3, 1, NULL, NULL),
(346, 2346, '202411002', 11, 41, 2024, 3, 1, NULL, NULL),
(347, 2347, '202411003', 11, 41, 2024, 3, 1, NULL, NULL),
(348, 2348, '202411004', 11, 41, 2024, 3, 1, NULL, NULL),
(349, 2349, '202411005', 11, 41, 2024, 3, 1, NULL, NULL),
(350, 2350, '202411006', 11, 41, 2024, 3, 1, NULL, NULL),
(351, 2351, '202612001', 12, 42, 2026, 1, 1, NULL, NULL),
(352, 2352, '202612002', 12, 42, 2026, 1, 1, NULL, NULL),
(353, 2353, '202612003', 12, 42, 2026, 1, 1, NULL, NULL),
(354, 2354, '202612004', 12, 42, 2026, 1, 1, NULL, NULL),
(355, 2355, '202612005', 12, 42, 2026, 1, 1, NULL, NULL),
(356, 2356, '202612006', 12, 42, 2026, 1, 1, NULL, NULL),
(357, 2357, '202612007', 12, 42, 2026, 1, 1, NULL, NULL),
(358, 2358, '202612008', 12, 42, 2026, 1, 1, NULL, NULL),
(359, 2359, '202612009', 12, 42, 2026, 1, 1, NULL, NULL),
(360, 2360, '202612010', 12, 42, 2026, 1, 1, NULL, NULL),
(361, 2361, '202612011', 12, 42, 2026, 1, 1, NULL, NULL),
(362, 2362, '202512001', 12, 43, 2025, 2, 1, NULL, NULL),
(363, 2363, '202512002', 12, 43, 2025, 2, 1, NULL, NULL),
(364, 2364, '202512003', 12, 43, 2025, 2, 1, NULL, NULL),
(365, 2365, '202512004', 12, 43, 2025, 2, 1, NULL, NULL),
(366, 2366, '202512005', 12, 43, 2025, 2, 1, NULL, NULL),
(367, 2367, '202512006', 12, 43, 2025, 2, 1, NULL, NULL),
(368, 2368, '202512007', 12, 43, 2025, 2, 1, NULL, NULL),
(369, 2369, '202512008', 12, 43, 2025, 2, 1, NULL, NULL),
(370, 2370, '202512009', 12, 43, 2025, 2, 1, NULL, NULL),
(371, 2371, '202512010', 12, 43, 2025, 2, 1, NULL, NULL),
(372, 2372, '202412001', 12, 44, 2024, 3, 1, NULL, NULL),
(373, 2373, '202412002', 12, 44, 2024, 3, 1, NULL, NULL),
(374, 2374, '202412003', 12, 44, 2024, 3, 1, NULL, NULL),
(375, 2375, '202412004', 12, 44, 2024, 3, 1, NULL, NULL),
(376, 2376, '202412005', 12, 44, 2024, 3, 1, NULL, NULL),
(377, 2377, '202412006', 12, 44, 2024, 3, 1, NULL, NULL),
(378, 2378, '202412007', 12, 44, 2024, 3, 1, NULL, NULL),
(379, 2379, '202412008', 12, 44, 2024, 3, 1, NULL, NULL),
(380, 2380, '202412009', 12, 44, 2024, 3, 1, NULL, NULL),
(381, 2381, '202412010', 12, 44, 2024, 3, 1, NULL, NULL),
(382, 2382, '202212001', 12, 45, 2022, 4, 1, NULL, NULL),
(383, 2383, '202312001', 12, 45, 2023, 4, 1, NULL, NULL),
(384, 2384, '202312002', 12, 45, 2023, 4, 1, NULL, NULL),
(385, 2385, '202312003', 12, 45, 2023, 4, 1, NULL, NULL),
(386, 2386, '202312004', 12, 45, 2023, 4, 1, NULL, NULL),
(387, 2387, '202312005', 12, 45, 2023, 4, 1, NULL, NULL),
(388, 2388, '202312006', 12, 45, 2023, 4, 1, NULL, NULL),
(389, 2389, '202312007', 12, 45, 2023, 4, 1, NULL, NULL),
(390, 2390, '202312008', 12, 45, 2023, 4, 1, NULL, NULL);

SET IDENTITY_INSERT dbo.Ogrenciler OFF;

SELECT COUNT(*) AS Ogrenci, COUNT(DISTINCT OgrenciNo) AS TekilNo
FROM dbo.Ogrenciler WHERE OgrenciID BETWEEN 305 AND 390;

/* ADIM 6.7 */

SET NOCOUNT ON;

SET IDENTITY_INSERT dbo.Kullanicilar ON;

INSERT INTO dbo.Kullanicilar (
    KullaniciID, Eposta, ParolaHash, ParolaSalt, RolID, Ad, Soyad, Telefon,
    AktifMi, SonGirisTarihi, BasarisizGirisSayisi, KilitBitisTarihi, OlusturmaTarihi,
    AnonimMi, AnonimlestirmeTarihi, AnonimlestirmeTalepNo
)
VALUES
(2391, '202613001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Açelya', N'Korkut', '0530 207 13 91', 1, '2026-08-28 10:20:15', 0, NULL, '2026-09-01 09:15:30', 0, NULL, NULL),
(2392, '202613002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Baturalp', N'Demirtaş', '0531 207 13 92', 1, '2026-08-29 14:15:40', 0, NULL, '2026-09-01 10:30:10', 0, NULL, NULL),
(2393, '202613003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cansın Gül', N'Özden', '0532 207 13 93', 1, '2026-08-25 16:10:00', 0, NULL, '2026-09-01 11:15:45', 0, NULL, NULL),
(2394, '202613004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Doğanay', N'Akça', '0533 207 13 94', 1, '2026-09-01 08:45:30', 0, NULL, '2026-09-02 09:10:00', 0, NULL, NULL),
(2395, '202613005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ece Selin', N'Bozkurt', '0534 207 13 95', 1, '2026-08-27 13:50:20', 0, NULL, '2026-09-02 10:00:15', 0, NULL, NULL),
(2396, '202613006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Furkan Berk', N'Sarıca', '0535 207 13 96', 1, '2026-08-30 17:15:10', 0, NULL, '2026-09-02 11:10:40', 0, NULL, NULL),
(2397, '202613007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gizem Melike', N'Torun', '0536 207 13 97', 1, '2026-08-26 11:20:45', 0, NULL, '2026-09-02 12:45:00', 0, NULL, NULL),
(2398, '202513001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Halil İbrahim', N'Gürler', '0537 207 13 98', 1, '2026-08-31 09:30:00', 0, NULL, '2025-09-08 09:30:15', 0, NULL, NULL),
(2399, '202513002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Işıl Zeynep', N'Albayrak', '0538 207 13 99', 1, '2026-09-01 15:25:35', 0, NULL, '2025-09-08 10:20:40', 0, NULL, NULL),
(2400, '202513003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kadir Kaan', N'Çelikten', '0539 207 14 00', 1, '2026-08-24 15:10:15', 0, NULL, '2025-09-08 11:45:10', 0, NULL, NULL),
(2401, '202513004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Meltem', N'Yavuzer', '0540 207 14 01', 1, '2026-08-28 12:40:00', 0, NULL, '2025-09-09 13:10:00', 0, NULL, NULL),
(2402, '202513005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Oğuz Selim', N'Ersan', '0541 207 14 02', 1, '2026-08-29 18:20:30', 0, NULL, '2025-09-09 14:55:20', 0, NULL, NULL),
(2403, '202513006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Özge Begüm', N'Kılıç', '0542 207 14 03', 1, '2026-08-25 11:20:10', 0, NULL, '2025-09-10 10:15:30', 0, NULL, NULL),
(2404, '202413001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Polat Tuna', N'Dönmez', '0543 207 14 04', 1, '2026-08-27 15:45:00', 0, NULL, '2024-09-09 09:15:20', 0, NULL, NULL),
(2405, '202413002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Rümeysa Nur', N'Çetin', '0544 207 14 05', 1, '2026-08-30 09:15:45', 0, NULL, '2024-09-09 10:50:35', 0, NULL, NULL),
(2406, '202413003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Semih Can', N'Barut', '0545 207 14 06', 1, '2026-08-26 14:10:20', 0, NULL, '2024-09-10 11:30:10', 0, NULL, NULL),
(2407, '202413004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tuğba Damla', N'Sönmez', '0546 207 14 07', 1, '2026-08-29 16:40:35', 0, NULL, '2024-09-10 14:15:00', 0, NULL, NULL),
(2408, '202413005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Uğurcan', N'Aslan', '0547 207 14 08', 1, '2026-09-01 10:30:15', 0, NULL, '2024-09-11 10:20:45', 0, NULL, NULL),
(2409, '202413006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yağmur Sena', N'Göktaş', '0548 207 14 09', 1, '2026-08-24 13:55:40', 0, NULL, '2024-09-11 13:40:00', 0, NULL, NULL),
(2410, '202313001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Alperen Mert', N'Kandemir', '0549 207 14 10', 1, '2026-08-28 17:30:10', 0, NULL, '2023-09-11 09:30:15', 0, NULL, NULL),
(2411, '202313002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Berna Gül', N'Yıldırım', '0550 207 14 11', 1, '2026-08-31 11:15:00', 0, NULL, '2023-09-11 11:15:00', 0, NULL, NULL),
(2412, '202313003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Caner Yiğit', N'Bilgili', '0551 207 14 12', 1, '2026-09-02 09:40:25', 0, NULL, '2023-09-12 10:20:40', 0, NULL, NULL),
(2413, '202313004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Dicle Hazal', N'Kocaman', '0552 207 14 13', 1, '2026-08-26 15:35:10', 0, NULL, '2023-09-12 14:35:10', 0, NULL, NULL),
(2414, '202313005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Erdem Burak', N'Uysal', '0553 207 14 14', 1, '2026-08-25 10:20:30', 0, NULL, '2023-09-13 09:40:00', 0, NULL, NULL),
(2415, '202313006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Fatma İrem', N'Topaloğlu', '0554 207 14 15', 1, '2026-08-27 14:35:15', 0, NULL, '2023-09-13 13:25:30', 0, NULL, NULL),
(2416, '202614001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gökberk', N'Sancaklı', '0555 207 14 16', 1, '2026-08-28 11:15:20', 0, NULL, '2026-09-01 09:25:40', 0, NULL, NULL),
(2417, '202614002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hilal Büşra', N'Kaya', '0556 207 14 17', 1, '2026-08-29 15:20:00', 0, NULL, '2026-09-01 11:05:15', 0, NULL, NULL),
(2418, '202614003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İsmail Efe', N'Duran', '0557 207 14 18', 1, '2026-08-25 14:10:30', 0, NULL, '2026-09-01 13:50:00', 0, NULL, NULL),
(2419, '202614004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kardelen', N'Sever', '0558 207 14 19', 1, '2026-09-01 09:25:45', 0, NULL, '2026-09-02 09:35:10', 0, NULL, NULL),
(2420, '202614005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Levent Can', N'Öztürk', '0559 207 14 20', 1, '2026-08-27 16:20:10', 0, NULL, '2026-09-02 10:40:25', 0, NULL, NULL),
(2421, '202614006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Merve Tuğçe', N'Taş', '0530 207 14 21', 1, '2026-08-30 13:55:00', 0, NULL, '2026-09-02 12:10:00', 0, NULL, NULL),
(2422, '202614007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nihat Mert', N'Aydın', '0531 207 14 22', 1, '2026-08-26 10:15:35', 0, NULL, '2026-09-02 14:15:40', 0, NULL, NULL),
(2423, '202514001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Özlem Cansu', N'Erdoğan', '0532 207 14 23', 1, '2026-08-29 14:40:20', 0, NULL, '2025-09-08 09:40:20', 0, NULL, NULL),
(2424, '202514002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Peker Buğra', N'Güler', '0533 207 14 24', 1, '2026-09-01 16:50:00', 0, NULL, '2025-09-08 11:20:10', 0, NULL, NULL),
(2425, '202514003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Rabia Nazlı', N'Karagöz', '0534 207 14 25', 1, '2026-08-24 17:10:40', 0, NULL, '2025-09-09 10:15:35', 0, NULL, NULL),
(2426, '202514004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Serdar Kaan', N'Çavdar', '0535 207 14 26', 1, '2026-08-28 11:00:15', 0, NULL, '2025-09-09 14:30:10', 0, NULL, NULL),
(2427, '202514005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Şevval Melike', N'Polat', '0536 207 14 27', 1, '2026-08-31 14:25:30', 0, NULL, '2025-09-10 09:15:40', 0, NULL, NULL),
(2428, '202514006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tolga Eren', N'Aksoy', '0537 207 14 28', 1, '2026-08-27 11:35:10', 0, NULL, '2025-09-10 11:50:00', 0, NULL, NULL),
(2429, '202414001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Umut Barış', N'Demirtaş', '0538 207 14 29', 1, '2026-08-30 15:50:25', 0, NULL, '2024-09-09 09:30:20', 0, NULL, NULL),
(2430, '202414002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Vildan Sena', N'Turgut', '0539 207 14 30', 1, '2026-09-02 09:05:00', 0, NULL, '2024-09-09 11:15:00', 0, NULL, NULL),
(2431, '202414003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yağız Can', N'Sözer', '0540 207 14 31', 1, '2026-08-25 13:40:15', 0, NULL, '2024-09-10 10:10:30', 0, NULL, NULL),
(2432, '202414004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zeynep Derya', N'Yalçın', '0541 207 14 32', 1, '2026-08-28 16:55:40', 0, NULL, '2024-09-10 14:00:15', 0, NULL, NULL),
(2433, '202414005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Arda Tolga', N'Boztepe', '0542 207 14 33', 1, '2026-08-31 10:15:10', 0, NULL, '2024-09-11 09:20:40', 0, NULL, NULL),
(2434, '202414006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Buse Nurdan', N'Çelik', '0543 207 14 34', 1, '2026-09-02 13:50:20', 0, NULL, '2024-09-11 11:45:00', 0, NULL, NULL),
(2435, '202615001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cihan Berk', N'Sancak', '0544 207 14 35', 1, '2026-08-29 17:15:30', 0, NULL, '2026-09-01 09:15:20', 0, NULL, NULL),
(2436, '202615002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Dilara İrem', N'Kervancı', '0545 207 14 36', 1, '2026-09-01 11:10:00', 0, NULL, '2026-09-01 10:30:10', 0, NULL, NULL),
(2437, '202615003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Emirhan Efe', N'Yontar', '0546 207 14 37', 1, '2026-08-27 16:30:15', 0, NULL, '2026-09-01 11:15:45', 0, NULL, NULL),
(2438, '202615004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Funda Melis', N'Tekin', '0547 207 14 38', 1, '2026-08-30 11:40:00', 0, NULL, '2026-09-02 09:10:00', 0, NULL, NULL),
(2439, '202615005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Görkem Can', N'Çakıroğlu', '0548 207 14 39', 1, '2026-08-26 16:35:20', 0, NULL, '2026-09-02 10:00:15', 0, NULL, NULL),
(2440, '202615006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Handan Gül', N'Alpat', '0549 207 14 40', 1, '2026-08-29 09:45:10', 0, NULL, '2026-09-02 11:10:40', 0, NULL, NULL),
(2441, '202615007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İbrahim Ethem', N'Güvenç', '0550 207 14 41', 1, '2026-09-01 15:30:40', 0, NULL, '2026-09-02 12:45:00', 0, NULL, NULL),
(2442, '202515001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kevser Şule', N'Gündüz', '0551 207 14 42', 1, '2026-08-24 17:25:15', 0, NULL, '2025-09-08 09:30:15', 0, NULL, NULL),
(2443, '202515002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Levent Burak', N'Ulusoy', '0552 207 14 43', 1, '2026-08-28 10:25:15', 0, NULL, '2025-09-08 10:20:40', 0, NULL, NULL),
(2444, '202515003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Merve Hilal', N'Karaduman', '0553 207 14 44', 1, '2026-08-29 14:15:40', 0, NULL, '2025-09-08 11:45:10', 0, NULL, NULL),
(2445, '202515004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nadir Caner', N'Sezgin', '0554 207 14 45', 1, '2026-08-25 16:10:00', 0, NULL, '2025-09-09 13:10:00', 0, NULL, NULL),
(2446, '202515005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Özlem Begüm', N'Tellioğlu', '0555 207 14 46', 1, '2026-08-27 15:45:00', 0, NULL, '2025-09-09 14:55:20', 0, NULL, NULL),
(2447, '202515006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ramazan Tarık', N'Boyner', '0556 207 14 47', 1, '2026-08-30 09:15:45', 0, NULL, '2025-09-10 10:15:30', 0, NULL, NULL),
(2448, '202515007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Sevgi Nazlı', N'Tümer', '0557 207 14 48', 1, '2026-08-26 14:10:20', 0, NULL, '2025-09-10 11:35:10', 0, NULL, NULL),
(2449, '202415001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Taha Yiğit', N'Köprülü', '0558 207 14 49', 1, '2026-08-29 16:40:35', 0, NULL, '2024-09-09 09:15:20', 0, NULL, NULL),
(2450, '202415002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ülkü Ezel', N'Terzi', '0559 207 14 50', 1, '2026-09-01 10:30:15', 0, NULL, '2024-09-09 10:50:35', 0, NULL, NULL),
(2451, '202415003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Volkan Sarp', N'Bağcı', '0530 207 14 51', 1, '2026-08-24 13:55:40', 0, NULL, '2024-09-10 11:30:10', 0, NULL, NULL),
(2452, '202415004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yağmur Sıla', N'Şenkal', '0531 207 14 52', 1, '2026-08-28 17:30:10', 0, NULL, '2024-09-10 14:15:00', 0, NULL, NULL),
(2453, '202415005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zafer Celal', N'Bingöl', '0532 207 14 53', 1, '2026-08-31 11:15:00', 0, NULL, '2024-09-11 10:20:45', 0, NULL, NULL),
(2454, '202415006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Aybüke Eda', N'Aksoy', '0533 207 14 54', 1, '2026-09-02 09:40:25', 0, NULL, '2024-09-11 13:40:00', 0, NULL, NULL),
(2455, '202215001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Burak Han', N'Uluer', '0534 207 14 55', 1, '2026-08-26 15:35:10', 0, NULL, '2022-09-12 10:15:20', 0, NULL, NULL),
(2456, '202315001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cansel Derya', N'Çeliker', '0535 207 14 56', 1, '2026-08-25 10:20:30', 0, NULL, '2023-09-11 09:30:15', 0, NULL, NULL),
(2457, '202315002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Doğukan Arda', N'Soyer', '0536 207 14 57', 1, '2026-08-27 14:35:15', 0, NULL, '2023-09-11 11:15:00', 0, NULL, NULL),
(2458, '202315003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ebru Nazan', N'Hakan', '0537 207 14 58', 1, '2026-08-30 11:25:40', 0, NULL, '2023-09-12 10:20:40', 0, NULL, NULL),
(2459, '202315004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Furkan Mert', N'Turgut', '0538 207 14 59', 1, '2026-08-26 16:15:00', 0, NULL, '2023-09-12 14:35:10', 0, NULL, NULL),
(2460, '202315005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gizem Nil', N'Öztunç', '0539 207 14 60', 1, '2026-08-28 09:50:20', 0, NULL, '2023-09-13 09:40:00', 0, NULL, NULL);

SET IDENTITY_INSERT dbo.Kullanicilar OFF;

SET IDENTITY_INSERT dbo.Ogrenciler ON;

INSERT INTO dbo.Ogrenciler (
    OgrenciID, KullaniciID, OgrenciNo, BolumID, DanismanID, KayitYili, Sinif,
    AktifMi, SilinmeTarihi, SilenKullaniciID
)
VALUES
(391, 2391, '202613001', 13, 46, 2026, 1, 1, NULL, NULL),
(392, 2392, '202613002', 13, 46, 2026, 1, 1, NULL, NULL),
(393, 2393, '202613003', 13, 46, 2026, 1, 1, NULL, NULL),
(394, 2394, '202613004', 13, 46, 2026, 1, 1, NULL, NULL),
(395, 2395, '202613005', 13, 46, 2026, 1, 1, NULL, NULL),
(396, 2396, '202613006', 13, 46, 2026, 1, 1, NULL, NULL),
(397, 2397, '202613007', 13, 46, 2026, 1, 1, NULL, NULL),
(398, 2398, '202513001', 13, 47, 2025, 2, 1, NULL, NULL),
(399, 2399, '202513002', 13, 47, 2025, 2, 1, NULL, NULL),
(400, 2400, '202513003', 13, 47, 2025, 2, 1, NULL, NULL),
(401, 2401, '202513004', 13, 47, 2025, 2, 1, NULL, NULL),
(402, 2402, '202513005', 13, 47, 2025, 2, 1, NULL, NULL),
(403, 2403, '202513006', 13, 47, 2025, 2, 1, NULL, NULL),
(404, 2404, '202413001', 13, 48, 2024, 3, 1, NULL, NULL),
(405, 2405, '202413002', 13, 48, 2024, 3, 1, NULL, NULL),
(406, 2406, '202413003', 13, 48, 2024, 3, 1, NULL, NULL),
(407, 2407, '202413004', 13, 48, 2024, 3, 1, NULL, NULL),
(408, 2408, '202413005', 13, 48, 2024, 3, 1, NULL, NULL),
(409, 2409, '202413006', 13, 48, 2024, 3, 1, NULL, NULL),
(410, 2410, '202313001', 13, 49, 2023, 4, 1, NULL, NULL),
(411, 2411, '202313002', 13, 49, 2023, 4, 1, NULL, NULL),
(412, 2412, '202313003', 13, 49, 2023, 4, 1, NULL, NULL),
(413, 2413, '202313004', 13, 49, 2023, 4, 1, NULL, NULL),
(414, 2414, '202313005', 13, 49, 2023, 4, 1, NULL, NULL),
(415, 2415, '202313006', 13, 49, 2023, 4, 1, NULL, NULL),
(416, 2416, '202614001', 14, 50, 2026, 1, 1, NULL, NULL),
(417, 2417, '202614002', 14, 50, 2026, 1, 1, NULL, NULL),
(418, 2418, '202614003', 14, 50, 2026, 1, 1, NULL, NULL),
(419, 2419, '202614004', 14, 50, 2026, 1, 1, NULL, NULL),
(420, 2420, '202614005', 14, 50, 2026, 1, 1, NULL, NULL),
(421, 2421, '202614006', 14, 50, 2026, 1, 1, NULL, NULL),
(422, 2422, '202614007', 14, 50, 2026, 1, 1, NULL, NULL),
(423, 2423, '202514001', 14, 51, 2025, 2, 1, NULL, NULL),
(424, 2424, '202514002', 14, 51, 2025, 2, 1, NULL, NULL),
(425, 2425, '202514003', 14, 51, 2025, 2, 1, NULL, NULL),
(426, 2426, '202514004', 14, 51, 2025, 2, 1, NULL, NULL),
(427, 2427, '202514005', 14, 51, 2025, 2, 1, NULL, NULL),
(428, 2428, '202514006', 14, 51, 2025, 2, 1, NULL, NULL),
(429, 2429, '202414001', 14, 52, 2024, 3, 1, NULL, NULL),
(430, 2430, '202414002', 14, 52, 2024, 3, 1, NULL, NULL),
(431, 2431, '202414003', 14, 52, 2024, 3, 1, NULL, NULL),
(432, 2432, '202414004', 14, 52, 2024, 3, 1, NULL, NULL),
(433, 2433, '202414005', 14, 52, 2024, 3, 1, NULL, NULL),
(434, 2434, '202414006', 14, 52, 2024, 3, 1, NULL, NULL),
(435, 2435, '202615001', 15, 53, 2026, 1, 1, NULL, NULL),
(436, 2436, '202615002', 15, 53, 2026, 1, 1, NULL, NULL),
(437, 2437, '202615003', 15, 53, 2026, 1, 1, NULL, NULL),
(438, 2438, '202615004', 15, 53, 2026, 1, 1, NULL, NULL),
(439, 2439, '202615005', 15, 53, 2026, 1, 1, NULL, NULL),
(440, 2440, '202615006', 15, 53, 2026, 1, 1, NULL, NULL),
(441, 2441, '202615007', 15, 53, 2026, 1, 1, NULL, NULL),
(442, 2442, '202515001', 15, 54, 2025, 2, 1, NULL, NULL),
(443, 2443, '202515002', 15, 54, 2025, 2, 1, NULL, NULL),
(444, 2444, '202515003', 15, 54, 2025, 2, 1, NULL, NULL),
(445, 2445, '202515004', 15, 54, 2025, 2, 1, NULL, NULL),
(446, 2446, '202515005', 15, 54, 2025, 2, 1, NULL, NULL),
(447, 2447, '202515006', 15, 54, 2025, 2, 1, NULL, NULL),
(448, 2448, '202515007', 15, 54, 2025, 2, 1, NULL, NULL),
(449, 2449, '202415001', 15, 55, 2024, 3, 1, NULL, NULL),
(450, 2450, '202415002', 15, 55, 2024, 3, 1, NULL, NULL),
(451, 2451, '202415003', 15, 55, 2024, 3, 1, NULL, NULL),
(452, 2452, '202415004', 15, 55, 2024, 3, 1, NULL, NULL),
(453, 2453, '202415005', 15, 55, 2024, 3, 1, NULL, NULL),
(454, 2454, '202415006', 15, 55, 2024, 3, 1, NULL, NULL),
(455, 2455, '202215001', 15, 56, 2022, 4, 1, NULL, NULL),
(456, 2456, '202315001', 15, 56, 2023, 4, 1, NULL, NULL),
(457, 2457, '202315002', 15, 56, 2023, 4, 1, NULL, NULL),
(458, 2458, '202315003', 15, 56, 2023, 4, 1, NULL, NULL),
(459, 2459, '202315004', 15, 56, 2023, 4, 1, NULL, NULL),
(460, 2460, '202315005', 15, 56, 2023, 4, 1, NULL, NULL);

SET IDENTITY_INSERT dbo.Ogrenciler OFF;

SELECT COUNT(*) AS Ogrenci, COUNT(DISTINCT OgrenciNo) AS TekilNo
FROM dbo.Ogrenciler WHERE OgrenciID BETWEEN 391 AND 460;

/* ADIM 6.8 */

SET NOCOUNT ON;

SET IDENTITY_INSERT dbo.Kullanicilar ON;

INSERT INTO dbo.Kullanicilar (
    KullaniciID, Eposta, ParolaHash, ParolaSalt, RolID, Ad, Soyad, Telefon,
    AktifMi, SonGirisTarihi, BasarisizGirisSayisi, KilitBitisTarihi, OlusturmaTarihi,
    AnonimMi, AnonimlestirmeTarihi, AnonimlestirmeTalepNo
)
VALUES
(2461, '202616001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Aslıhan', N'Kılıç', '0530 208 14 61', 1, '2026-08-28 10:20:15', 0, NULL, '2026-09-01 09:15:30', 0, NULL, NULL),
(2462, '202616002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Barış Can', N'Yaman', '0531 208 14 62', 1, '2026-08-29 14:15:40', 0, NULL, '2026-09-01 10:30:10', 0, NULL, NULL),
(2463, '202616003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ceyda', N'Bozkurt', '0532 208 14 63', 1, '2026-08-25 16:10:00', 0, NULL, '2026-09-01 11:15:45', 0, NULL, NULL),
(2464, '202616004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Deniz Efe', N'Güler', '0533 208 14 64', 1, '2026-09-01 08:45:30', 0, NULL, '2026-09-02 09:10:00', 0, NULL, NULL),
(2465, '202616005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ece Nur', N'Demirtaş', '0534 208 14 65', 1, '2026-08-27 13:50:20', 0, NULL, '2026-09-02 10:00:15', 0, NULL, NULL),
(2466, '202616006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Furkan', N'Şimşek', '0535 208 14 66', 1, '2026-08-30 17:15:10', 0, NULL, '2026-09-02 11:10:40', 0, NULL, NULL),
(2467, '202516001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gizem Melis', N'Toprak', '0536 208 14 67', 1, '2026-08-26 11:20:45', 0, NULL, '2025-09-08 09:30:15', 0, NULL, NULL),
(2468, '202516002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Halil İbrahim', N'Aksoy', '0537 208 14 68', 1, '2026-08-31 09:30:00', 0, NULL, '2025-09-08 10:20:40', 0, NULL, NULL),
(2469, '202516003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İrem Su', N'Öztürk', '0538 208 14 69', 1, '2026-09-01 15:25:35', 0, NULL, '2025-09-08 11:45:10', 0, NULL, NULL),
(2470, '202516004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kerem Can', N'Vural', '0539 208 14 70', 1, '2026-08-24 15:10:15', 0, NULL, '2025-09-09 13:10:00', 0, NULL, NULL),
(2471, '202516005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Leman', N'Karaca', '0540 208 14 71', 1, '2026-08-28 12:40:00', 0, NULL, '2025-09-09 14:55:20', 0, NULL, NULL),
(2472, '202516006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Mert Ali', N'Çelik', '0541 208 14 72', 1, '2026-08-29 18:20:30', 0, NULL, '2025-09-10 10:15:30', 0, NULL, NULL),
(2473, '202416001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nihan Begüm', N'Sancar', '0542 208 14 73', 1, '2026-08-25 11:20:10', 0, NULL, '2024-09-09 09:15:20', 0, NULL, NULL),
(2474, '202416002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Oğuzhan', N'Aydın', '0543 208 14 74', 1, '2026-08-27 15:45:00', 0, NULL, '2024-09-09 10:50:35', 0, NULL, NULL),
(2475, '202416003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Pınar', N'Duran', '0544 208 14 75', 1, '2026-08-30 09:15:45', 0, NULL, '2024-09-10 11:30:10', 0, NULL, NULL),
(2476, '202416004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ramazan Efe', N'Kocaman', '0545 208 14 76', 1, '2026-08-26 14:10:20', 0, NULL, '2024-09-10 14:15:00', 0, NULL, NULL),
(2477, '202416005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Seda Nur', N'Yıldız', '0546 208 14 77', 1, '2026-08-29 16:40:35', 0, NULL, '2024-09-11 10:20:45', 0, NULL, NULL),
(2478, '202617001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tolga', N'Erdoğan', '0547 208 14 78', 1, '2026-09-01 10:30:15', 0, NULL, '2026-09-01 09:20:00', 0, NULL, NULL),
(2479, '202617002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tuğçe Naz', N'Çakır', '0548 208 14 79', 1, '2026-08-24 13:55:40', 0, NULL, '2026-09-01 10:40:15', 0, NULL, NULL),
(2480, '202617003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Umut Barış', N'Göktaş', '0549 208 14 80', 1, '2026-08-28 17:30:10', 0, NULL, '2026-09-01 11:15:30', 0, NULL, NULL),
(2481, '202617004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Vildan', N'Aslan', '0550 208 14 81', 1, '2026-08-31 11:15:00', 0, NULL, '2026-09-02 09:10:00', 0, NULL, NULL),
(2482, '202617005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yiğit Kaan', N'Dönmez', '0551 208 14 82', 1, '2026-09-02 09:40:25', 0, NULL, '2026-09-02 10:05:40', 0, NULL, NULL),
(2483, '202617006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zehra Betül', N'Barut', '0552 208 14 83', 1, '2026-08-26 15:35:10', 0, NULL, '2026-09-02 11:15:15', 0, NULL, NULL),
(2484, '202517001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Alperen', N'Sönmez', '0553 208 14 84', 1, '2026-08-25 10:20:30', 0, NULL, '2025-09-08 09:30:15', 0, NULL, NULL),
(2485, '202517002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Berna', N'Polat', '0554 208 14 85', 1, '2026-08-27 14:35:15', 0, NULL, '2025-09-08 10:20:40', 0, NULL, NULL),
(2486, '202517003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Caner Efe', N'Çavdar', '0555 208 14 86', 1, '2026-08-30 11:25:40', 0, NULL, '2025-09-08 11:45:10', 0, NULL, NULL),
(2487, '202517004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Dicle', N'Kandemir', '0556 208 14 87', 1, '2026-08-26 16:15:00', 0, NULL, '2025-09-09 13:10:00', 0, NULL, NULL),
(2488, '202517005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Emre Can', N'Bilgili', '0557 208 14 88', 1, '2026-08-28 09:50:20', 0, NULL, '2025-09-09 14:55:20', 0, NULL, NULL),
(2489, '202517006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Fatma Hilal', N'Torun', '0558 208 14 89', 1, '2026-08-31 15:45:10', 0, NULL, '2025-09-10 10:15:30', 0, NULL, NULL),
(2490, '202417001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Görkem', N'Yavuzer', '0559 208 14 90', 1, '2026-09-01 11:20:30', 0, NULL, '2024-09-09 09:15:20', 0, NULL, NULL),
(2491, '202417002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hazal Sena', N'Ersan', '0530 208 14 91', 1, '2026-08-24 17:05:40', 0, NULL, '2024-09-09 10:50:35', 0, NULL, NULL),
(2492, '202417003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İlker', N'Gürler', '0531 208 14 92', 1, '2026-08-29 10:20:15', 0, NULL, '2024-09-10 11:30:10', 0, NULL, NULL),
(2493, '202417004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kardelen', N'Albayrak', '0532 208 14 93', 1, '2026-09-02 12:45:00', 0, NULL, '2024-09-10 14:15:00', 0, NULL, NULL),
(2494, '202417005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Metehan', N'Sarıca', '0533 208 14 94', 1, '2026-08-27 16:10:25', 0, NULL, '2024-09-11 10:20:45', 0, NULL, NULL),
(2495, '202317001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nazlı Derya', N'Akça', '0534 208 14 95', 1, '2026-08-30 11:35:40', 0, NULL, '2023-09-11 09:30:15', 0, NULL, NULL),
(2496, '202317002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ozan Can', N'Korkut', '0535 208 14 96', 1, '2026-08-26 16:25:30', 0, NULL, '2023-09-11 11:15:00', 0, NULL, NULL),
(2497, '202317003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Rabia Gül', N'Özden', '0536 208 14 97', 1, '2026-08-28 10:05:15', 0, NULL, '2023-09-12 10:20:40', 0, NULL, NULL),
(2498, '202317004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Samet', N'Kaya', '0537 208 14 98', 1, '2026-08-31 15:50:20', 0, NULL, '2023-09-12 14:35:10', 0, NULL, NULL),
(2499, '202317005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Şevval Melis', N'Çelikten', '0538 208 14 99', 1, '2026-09-01 11:30:00', 0, NULL, '2023-09-13 09:40:00', 0, NULL, NULL),
(2500, '202618001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Taha Burak', N'Boztepe', '0539 208 15 00', 1, '2026-08-28 11:15:20', 0, NULL, '2026-09-01 09:20:00', 0, NULL, NULL),
(2501, '202618002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ülkü Ece', N'Turgut', '0540 208 15 01', 1, '2026-08-29 15:20:00', 0, NULL, '2026-09-01 10:45:15', 0, NULL, NULL),
(2502, '202618003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Volkan', N'Sözer', '0541 208 15 02', 1, '2026-08-25 14:10:30', 0, NULL, '2026-09-01 11:30:00', 0, NULL, NULL),
(2503, '202618004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yağmur', N'Demirtaş', '0542 208 15 03', 1, '2026-09-01 09:25:45', 0, NULL, '2026-09-02 09:15:20', 0, NULL, NULL),
(2504, '202618005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zafer Mert', N'Çeltik', '0543 208 15 04', 1, '2026-08-27 16:20:10', 0, NULL, '2026-09-02 10:10:45', 0, NULL, NULL),
(2505, '202618006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Aylin Sena', N'Yalçın', '0544 208 15 05', 1, '2026-08-30 13:55:00', 0, NULL, '2026-09-02 11:20:30', 0, NULL, NULL),
(2506, '202518001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Batuhan Eren', N'Duran', '0545 208 15 06', 1, '2026-08-26 10:15:35', 0, NULL, '2025-09-08 09:30:15', 0, NULL, NULL),
(2507, '202518002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cansel', N'Sever', '0546 208 15 07', 1, '2026-08-29 14:40:20', 0, NULL, '2025-09-08 10:20:40', 0, NULL, NULL),
(2508, '202518003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Doğukan Can', N'Öztürk', '0547 208 15 08', 1, '2026-09-01 16:50:00', 0, NULL, '2025-09-08 11:45:10', 0, NULL, NULL),
(2509, '202518004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Elif Melike', N'Taş', '0548 208 15 09', 1, '2026-08-24 17:10:40', 0, NULL, '2025-09-09 13:10:00', 0, NULL, NULL),
(2510, '202518005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Fatih Selim', N'Aydın', '0549 208 15 10', 1, '2026-08-28 11:00:15', 0, NULL, '2025-09-09 14:55:20', 0, NULL, NULL),
(2511, '202418001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gamze Nur', N'Erdoğan', '0550 208 15 11', 1, '2026-08-31 14:25:30', 0, NULL, '2024-09-09 09:15:20', 0, NULL, NULL),
(2512, '202418002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Harun Kaan', N'Güler', '0551 208 15 12', 1, '2026-08-27 11:35:10', 0, NULL, '2024-09-09 10:50:35', 0, NULL, NULL),
(2513, '202418003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İlayda', N'Karagöz', '0552 208 15 13', 1, '2026-08-30 15:50:25', 0, NULL, '2024-09-10 11:30:10', 0, NULL, NULL),
(2514, '202418004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Levent Mert', N'Çavdar', '0553 208 15 14', 1, '2026-09-02 09:05:00', 0, NULL, '2024-09-10 14:15:00', 0, NULL, NULL);

SET IDENTITY_INSERT dbo.Kullanicilar OFF;

SET IDENTITY_INSERT dbo.Ogrenciler ON;

INSERT INTO dbo.Ogrenciler (
    OgrenciID, KullaniciID, OgrenciNo, BolumID, DanismanID, KayitYili, Sinif,
    AktifMi, SilinmeTarihi, SilenKullaniciID
)
VALUES
(461, 2461, '202616001', 16, 57, 2026, 1, 1, NULL, NULL),
(462, 2462, '202616002', 16, 57, 2026, 1, 1, NULL, NULL),
(463, 2463, '202616003', 16, 57, 2026, 1, 1, NULL, NULL),
(464, 2464, '202616004', 16, 57, 2026, 1, 1, NULL, NULL),
(465, 2465, '202616005', 16, 57, 2026, 1, 1, NULL, NULL),
(466, 2466, '202616006', 16, 57, 2026, 1, 1, NULL, NULL),
(467, 2467, '202516001', 16, 58, 2025, 2, 1, NULL, NULL),
(468, 2468, '202516002', 16, 58, 2025, 2, 1, NULL, NULL),
(469, 2469, '202516003', 16, 58, 2025, 2, 1, NULL, NULL),
(470, 2470, '202516004', 16, 58, 2025, 2, 1, NULL, NULL),
(471, 2471, '202516005', 16, 58, 2025, 2, 1, NULL, NULL),
(472, 2472, '202516006', 16, 58, 2025, 2, 1, NULL, NULL),
(473, 2473, '202416001', 16, 59, 2024, 3, 1, NULL, NULL),
(474, 2474, '202416002', 16, 59, 2024, 3, 1, NULL, NULL),
(475, 2475, '202416003', 16, 59, 2024, 3, 1, NULL, NULL),
(476, 2476, '202416004', 16, 59, 2024, 3, 1, NULL, NULL),
(477, 2477, '202416005', 16, 59, 2024, 3, 1, NULL, NULL),
(478, 2478, '202617001', 17, 60, 2026, 1, 1, NULL, NULL),
(479, 2479, '202617002', 17, 60, 2026, 1, 1, NULL, NULL),
(480, 2480, '202617003', 17, 60, 2026, 1, 1, NULL, NULL),
(481, 2481, '202617004', 17, 60, 2026, 1, 1, NULL, NULL),
(482, 2482, '202617005', 17, 60, 2026, 1, 1, NULL, NULL),
(483, 2483, '202617006', 17, 60, 2026, 1, 1, NULL, NULL),
(484, 2484, '202517001', 17, 61, 2025, 2, 1, NULL, NULL),
(485, 2485, '202517002', 17, 61, 2025, 2, 1, NULL, NULL),
(486, 2486, '202517003', 17, 61, 2025, 2, 1, NULL, NULL),
(487, 2487, '202517004', 17, 61, 2025, 2, 1, NULL, NULL),
(488, 2488, '202517005', 17, 61, 2025, 2, 1, NULL, NULL),
(489, 2489, '202517006', 17, 61, 2025, 2, 1, NULL, NULL),
(490, 2490, '202417001', 17, 62, 2024, 3, 1, NULL, NULL),
(491, 2491, '202417002', 17, 62, 2024, 3, 1, NULL, NULL),
(492, 2492, '202417003', 17, 62, 2024, 3, 1, NULL, NULL),
(493, 2493, '202417004', 17, 62, 2024, 3, 1, NULL, NULL),
(494, 2494, '202417005', 17, 62, 2024, 3, 1, NULL, NULL),
(495, 2495, '202317001', 17, 63, 2023, 4, 1, NULL, NULL),
(496, 2496, '202317002', 17, 63, 2023, 4, 1, NULL, NULL),
(497, 2497, '202317003', 17, 63, 2023, 4, 1, NULL, NULL),
(498, 2498, '202317004', 17, 63, 2023, 4, 1, NULL, NULL),
(499, 2499, '202317005', 17, 63, 2023, 4, 1, NULL, NULL),
(500, 2500, '202618001', 18, 64, 2026, 1, 1, NULL, NULL),
(501, 2501, '202618002', 18, 64, 2026, 1, 1, NULL, NULL),
(502, 2502, '202618003', 18, 64, 2026, 1, 1, NULL, NULL),
(503, 2503, '202618004', 18, 64, 2026, 1, 1, NULL, NULL),
(504, 2504, '202618005', 18, 64, 2026, 1, 1, NULL, NULL),
(505, 2505, '202618006', 18, 64, 2026, 1, 1, NULL, NULL),
(506, 2506, '202518001', 18, 65, 2025, 2, 1, NULL, NULL),
(507, 2507, '202518002', 18, 65, 2025, 2, 1, NULL, NULL),
(508, 2508, '202518003', 18, 65, 2025, 2, 1, NULL, NULL),
(509, 2509, '202518004', 18, 65, 2025, 2, 1, NULL, NULL),
(510, 2510, '202518005', 18, 65, 2025, 2, 1, NULL, NULL),
(511, 2511, '202418001', 18, 66, 2024, 3, 1, NULL, NULL),
(512, 2512, '202418002', 18, 66, 2024, 3, 1, NULL, NULL),
(513, 2513, '202418003', 18, 66, 2024, 3, 1, NULL, NULL),
(514, 2514, '202418004', 18, 66, 2024, 3, 1, NULL, NULL);

SET IDENTITY_INSERT dbo.Ogrenciler OFF;

SELECT COUNT(*) AS Ogrenci, COUNT(DISTINCT OgrenciNo) AS TekilNo
FROM dbo.Ogrenciler WHERE OgrenciID BETWEEN 461 AND 514; 

/* ADIM 6.9 */

SET NOCOUNT ON;

SET IDENTITY_INSERT dbo.Kullanicilar ON;

INSERT INTO dbo.Kullanicilar (
    KullaniciID, Eposta, ParolaHash, ParolaSalt, RolID, Ad, Soyad, Telefon,
    AktifMi, SonGirisTarihi, BasarisizGirisSayisi, KilitBitisTarihi, OlusturmaTarihi,
    AnonimMi, AnonimlestirmeTarihi, AnonimlestirmeTalepNo
)
VALUES
(2515, '202619001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Adem', N'Bozok', '0530 209 15 15', 1, '2026-08-28 10:20:15', 0, NULL, '2026-09-01 09:15:30', 0, NULL, NULL),
(2516, '202619002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Aylin Cansu', N'Çetin', '0531 209 15 16', 1, '2026-08-29 14:15:40', 0, NULL, '2026-09-01 10:30:10', 0, NULL, NULL),
(2517, '202619003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Barış Efe', N'Yıldız', '0532 209 15 17', 1, '2026-08-25 16:10:00', 0, NULL, '2026-09-01 11:15:45', 0, NULL, NULL),
(2518, '202619004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Büşra Nur', N'Aksoy', '0533 209 15 18', 1, '2026-09-01 08:45:30', 0, NULL, '2026-09-02 09:10:00', 0, NULL, NULL),
(2519, '202619005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cemil Can', N'Korkmaz', '0534 209 15 19', 1, '2026-08-27 13:50:20', 0, NULL, '2026-09-02 10:00:15', 0, NULL, NULL),
(2520, '202619006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Derya', N'Güler', '0535 209 15 20', 1, '2026-08-30 17:15:10', 0, NULL, '2026-09-02 11:10:40', 0, NULL, NULL),
(2521, '202619007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Emre', N'Demirtaş', '0536 209 15 21', 1, '2026-08-26 11:20:45', 0, NULL, '2026-09-02 12:45:00', 0, NULL, NULL),
(2522, '202619008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Fatma Hilal', N'Karaca', '0537 209 15 22', 1, '2026-08-31 09:30:00', 0, NULL, '2026-09-02 14:15:20', 0, NULL, NULL),
(2523, '202619009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gökhan', N'Öztürk', '0538 209 15 23', 1, '2026-09-01 15:25:35', 0, NULL, '2026-09-02 15:20:10', 0, NULL, NULL),
(2524, '202619010@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hande', N'Yavuz', '0539 209 15 24', 1, '2026-08-24 15:10:15', 0, NULL, '2026-09-02 16:05:40', 0, NULL, NULL),
(2525, '202619011@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İsmail Mert', N'Şahin', '0540 209 15 25', 1, '2026-08-28 12:40:00', 0, NULL, '2026-09-02 16:40:15', 0, NULL, NULL),
(2526, '202619012@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kübra', N'Toprak', '0541 209 15 26', 1, '2026-08-29 18:20:30', 0, NULL, '2026-09-02 17:15:30', 0, NULL, NULL),
(2527, '202519001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Levent', N'Aydın', '0542 209 15 27', 1, '2026-08-25 11:20:10', 0, NULL, '2025-09-08 09:30:15', 0, NULL, NULL),
(2528, '202519002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Merve Sena', N'Polat', '0543 209 15 28', 1, '2026-08-27 15:45:00', 0, NULL, '2025-09-08 10:20:40', 0, NULL, NULL),
(2529, '202519003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Murat Can', N'Koçak', '0544 209 15 29', 1, '2026-08-30 09:15:45', 0, NULL, '2025-09-08 11:45:10', 0, NULL, NULL),
(2530, '202519004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nihan', N'Çelik', '0545 209 15 30', 1, '2026-08-26 14:10:20', 0, NULL, '2025-09-09 13:10:00', 0, NULL, NULL),
(2531, '202519005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Oğuzhan', N'Kaya', '0546 209 15 31', 1, '2026-08-29 16:40:35', 0, NULL, '2025-09-09 14:55:20', 0, NULL, NULL),
(2532, '202519006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Pelin', N'Aslan', '0547 209 15 32', 1, '2026-09-01 10:30:15', 0, NULL, '2025-09-10 10:15:30', 0, NULL, NULL),
(2533, '202519007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ramazan', N'Doğan', '0548 209 15 33', 1, '2026-08-24 13:55:40', 0, NULL, '2025-09-10 11:35:10', 0, NULL, NULL),
(2534, '202519008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Seda Nur', N'Kılıç', '0549 209 15 34', 1, '2026-08-28 17:30:10', 0, NULL, '2025-09-11 09:25:40', 0, NULL, NULL),
(2535, '202519009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tolga', N'Duran', '0550 209 15 35', 1, '2026-08-31 11:15:00', 0, NULL, '2025-09-11 14:10:15', 0, NULL, NULL),
(2536, '202519010@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tuğçe Gül', N'Taş', '0551 209 15 36', 1, '2026-09-02 09:40:25', 0, NULL, '2025-09-12 10:35:50', 0, NULL, NULL),
(2537, '202519011@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Umut Efe', N'Göktaş', '0552 209 15 37', 1, '2026-08-26 15:35:10', 0, NULL, '2025-09-12 13:45:00', 0, NULL, NULL),
(2538, '202620001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Vildan', N'Çevik', '0553 209 15 38', 1, '2026-08-25 10:20:30', 0, NULL, '2026-09-01 09:15:20', 0, NULL, NULL),
(2539, '202620002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yasin', N'Sönmez', '0554 209 15 39', 1, '2026-08-27 14:35:15', 0, NULL, '2026-09-01 10:50:35', 0, NULL, NULL),
(2540, '202620003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zehra', N'Bulut', '0555 209 15 40', 1, '2026-08-30 11:25:40', 0, NULL, '2026-09-01 11:30:10', 0, NULL, NULL),
(2541, '202620004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Alişan', N'Kocaman', '0556 209 15 41', 1, '2026-08-26 16:15:00', 0, NULL, '2026-09-02 09:40:00', 0, NULL, NULL),
(2542, '202620005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Berna Nil', N'Erdoğan', '0557 209 15 42', 1, '2026-08-28 09:50:20', 0, NULL, '2026-09-02 10:20:45', 0, NULL, NULL),
(2543, '202620006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cihan Berk', N'Şen', '0558 209 15 43', 1, '2026-08-31 15:45:10', 0, NULL, '2026-09-02 11:15:30', 0, NULL, NULL),
(2544, '202620007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Dilek Ece', N'Avcı', '0559 209 15 44', 1, '2026-09-01 11:20:30', 0, NULL, '2026-09-02 12:45:15', 0, NULL, NULL),
(2545, '202620008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Enes', N'Gündüz', '0530 209 15 45', 1, '2026-08-24 17:05:40', 0, NULL, '2026-09-02 14:15:20', 0, NULL, NULL),
(2546, '202620009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Feyza', N'Demir', '0531 209 15 46', 1, '2026-08-29 10:20:15', 0, NULL, '2026-09-02 15:20:10', 0, NULL, NULL),
(2547, '202620010@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Harun Reşit', N'Koç', '0532 209 15 47', 1, '2026-09-02 12:45:00', 0, NULL, '2026-09-02 16:30:15', 0, NULL, NULL),
(2548, '202520001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İlayda', N'Yalçın', '0533 209 15 48', 1, '2026-08-27 16:10:25', 0, NULL, '2025-09-08 09:30:15', 0, NULL, NULL),
(2549, '202520002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kaan', N'Uysal', '0534 209 15 49', 1, '2026-08-30 11:35:40', 0, NULL, '2025-09-08 10:20:40', 0, NULL, NULL),
(2550, '202520003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Melek Begüm', N'Sever', '0535 209 15 50', 1, '2026-08-26 16:25:30', 0, NULL, '2025-09-08 11:45:10', 0, NULL, NULL),
(2551, '202520004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nihat Mert', N'Özdemir', '0536 209 15 51', 1, '2026-08-28 10:05:15', 0, NULL, '2025-09-09 13:10:00', 0, NULL, NULL),
(2552, '202520005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Özlem', N'Turan', '0537 209 15 52', 1, '2026-08-31 15:50:20', 0, NULL, '2025-09-09 14:55:20', 0, NULL, NULL),
(2553, '202520006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Polat Can', N'Aktaş', '0538 209 15 53', 1, '2026-09-01 11:30:00', 0, NULL, '2025-09-10 10:15:30', 0, NULL, NULL),
(2554, '202520007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Rabia', N'Erdem', '0539 209 15 54', 1, '2026-08-24 17:20:40', 0, NULL, '2025-09-10 11:35:10', 0, NULL, NULL),
(2555, '202520008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Serhat', N'Alkan', '0540 209 15 55', 1, '2026-08-29 10:35:15', 0, NULL, '2025-09-11 09:25:40', 0, NULL, NULL),
(2556, '202520009@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Şule', N'Gök', '0541 209 15 56', 1, '2026-09-02 12:50:35', 0, NULL, '2025-09-11 14:10:15', 0, NULL, NULL),
(2557, '202621001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ali İhsan', N'Barut', '0542 209 15 57', 1, '2026-08-28 11:15:20', 0, NULL, '2026-09-01 09:15:20', 0, NULL, NULL),
(2558, '202621002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Bahar', N'Dursun', '0543 209 15 58', 1, '2026-08-29 15:20:00', 0, NULL, '2026-09-01 10:45:15', 0, NULL, NULL),
(2559, '202621003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Can Efe', N'Acar', '0544 209 15 59', 1, '2026-08-25 14:10:30', 0, NULL, '2026-09-01 11:30:00', 0, NULL, NULL),
(2560, '202621004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Derya Gül', N'Yaman', '0545 209 15 60', 1, '2026-09-01 09:25:45', 0, NULL, '2026-09-02 09:15:20', 0, NULL, NULL),
(2561, '202621005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Emir Can', N'Karakaya', '0546 209 15 61', 1, '2026-08-27 16:20:10', 0, NULL, '2026-09-02 10:10:45', 0, NULL, NULL),
(2562, '202621006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Fatma', N'Çakmak', '0547 209 15 62', 1, '2026-08-30 13:55:00', 0, NULL, '2026-09-02 11:20:30', 0, NULL, NULL),
(2563, '202621007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Görkem', N'Arslan', '0548 209 15 63', 1, '2026-08-26 10:15:35', 0, NULL, '2026-09-02 14:00:15', 0, NULL, NULL),
(2564, '202621008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hilal', N'Kandemir', '0549 209 15 64', 1, '2026-08-29 14:40:20', 0, NULL, '2026-09-02 15:30:20', 0, NULL, NULL),
(2565, '202521001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İsmail Can', N'Bilgin', '0550 209 15 65', 1, '2026-09-01 16:50:00', 0, NULL, '2025-09-08 09:30:15', 0, NULL, NULL),
(2566, '202521002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Melike', N'Pala', '0551 209 15 66', 1, '2026-08-24 17:10:40', 0, NULL, '2025-09-08 10:20:40', 0, NULL, NULL),
(2567, '202521003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Oğuz', N'Sönmez', '0552 209 15 67', 1, '2026-08-28 11:00:15', 0, NULL, '2025-09-08 11:45:10', 0, NULL, NULL),
(2568, '202521004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Pınar Ece', N'Çevik', '0553 209 15 68', 1, '2026-08-31 14:25:30', 0, NULL, '2025-09-09 13:10:00', 0, NULL, NULL),
(2569, '202521005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ramazan', N'Ekinci', '0554 209 15 69', 1, '2026-08-27 11:35:10', 0, NULL, '2025-09-09 14:55:20', 0, NULL, NULL),
(2570, '202521006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Selin Nur', N'Altun', '0555 209 15 70', 1, '2026-08-30 15:50:25', 0, NULL, '2025-09-10 10:15:30', 0, NULL, NULL),
(2571, '202521007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tolga Mert', N'Gül', '0556 209 15 71', 1, '2026-09-02 09:05:00', 0, NULL, '2025-09-10 11:35:10', 0, NULL, NULL),
(2572, '202521008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zeynep', N'Özkan', '0557 209 15 72', 1, '2026-08-25 13:40:15', 0, NULL, '2025-09-11 13:20:15', 0, NULL, NULL),
(2573, '202622001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ahmet Eren', N'Kocaman', '0558 209 15 73', 1, '2026-08-28 16:55:40', 0, NULL, '2026-09-01 09:15:20', 0, NULL, NULL),
(2574, '202622002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Büşra Sena', N'Başaran', '0559 209 15 74', 1, '2026-08-31 10:15:10', 0, NULL, '2026-09-01 10:45:15', 0, NULL, NULL),
(2575, '202622003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cihan', N'Dinçer', '0530 209 15 75', 1, '2026-09-02 13:50:20', 0, NULL, '2026-09-01 11:30:00', 0, NULL, NULL),
(2576, '202622004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Damla', N'Coşkun', '0531 209 15 76', 1, '2026-08-26 14:30:45', 0, NULL, '2026-09-02 09:15:20', 0, NULL, NULL),
(2577, '202622005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Emre Kaan', N'Albayrak', '0532 209 15 77', 1, '2026-08-29 17:15:30', 0, NULL, '2026-09-02 10:10:45', 0, NULL, NULL),
(2578, '202622006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Fatma Gül', N'Gündoğdu', '0533 209 15 78', 1, '2026-09-01 11:10:00', 0, NULL, '2026-09-02 11:20:30', 0, NULL, NULL),
(2579, '202622007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Görkem', N'Ceylan', '0534 209 15 79', 1, '2026-08-27 16:30:15', 0, NULL, '2026-09-02 14:00:15', 0, NULL, NULL),
(2580, '202622008@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hazal', N'Dağdeviren', '0535 209 15 80', 1, '2026-08-30 11:40:00', 0, NULL, '2026-09-02 15:30:20', 0, NULL, NULL),
(2581, '202522001@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İlker', N'Kandur', '0536 209 15 81', 1, '2026-08-26 16:25:30', 0, NULL, '2025-09-08 09:30:15', 0, NULL, NULL),
(2582, '202522002@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Merve İrem', N'Yeşilyurt', '0537 209 15 82', 1, '2026-08-28 10:05:15', 0, NULL, '2025-09-08 10:20:40', 0, NULL, NULL),
(2583, '202522003@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Okan', N'Torun', '0538 209 15 83', 1, '2026-08-31 15:50:20', 0, NULL, '2025-09-08 11:45:10', 0, NULL, NULL),
(2584, '202522004@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Pelin Su', N'Yavuzer', '0539 209 15 84', 1, '2026-09-01 11:30:00', 0, NULL, '2025-09-09 13:10:00', 0, NULL, NULL),
(2585, '202522005@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Serdar', N'Ersan', '0540 209 15 85', 1, '2026-08-24 17:20:40', 0, NULL, '2025-09-09 14:55:20', 0, NULL, NULL),
(2586, '202522006@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tuğçe', N'Gürler', '0541 209 15 86', 1, '2026-08-29 10:35:15', 0, NULL, '2025-09-10 10:15:30', 0, NULL, NULL),
(2587, '202522007@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Volkan Efe', N'Sarıca', '0542 209 15 87', 1, '2026-09-02 12:50:35', 0, NULL, '2025-09-10 11:35:10', 0, NULL, NULL);

SET IDENTITY_INSERT dbo.Kullanicilar OFF;

SET IDENTITY_INSERT dbo.Ogrenciler ON;

INSERT INTO dbo.Ogrenciler (
    OgrenciID, KullaniciID, OgrenciNo, BolumID, DanismanID, KayitYili, Sinif,
    AktifMi, SilinmeTarihi, SilenKullaniciID
)
VALUES
(515, 2515, '202619001', 19, 67, 2026, 1, 1, NULL, NULL),
(516, 2516, '202619002', 19, 67, 2026, 1, 1, NULL, NULL),
(517, 2517, '202619003', 19, 67, 2026, 1, 1, NULL, NULL),
(518, 2518, '202619004', 19, 67, 2026, 1, 1, NULL, NULL),
(519, 2519, '202619005', 19, 67, 2026, 1, 1, NULL, NULL),
(520, 2520, '202619006', 19, 67, 2026, 1, 1, NULL, NULL),
(521, 2521, '202619007', 19, 67, 2026, 1, 1, NULL, NULL),
(522, 2522, '202619008', 19, 67, 2026, 1, 1, NULL, NULL),
(523, 2523, '202619009', 19, 67, 2026, 1, 1, NULL, NULL),
(524, 2524, '202619010', 19, 67, 2026, 1, 1, NULL, NULL),
(525, 2525, '202619011', 19, 67, 2026, 1, 1, NULL, NULL),
(526, 2526, '202619012', 19, 67, 2026, 1, 1, NULL, NULL),
(527, 2527, '202519001', 19, 68, 2025, 2, 1, NULL, NULL),
(528, 2528, '202519002', 19, 68, 2025, 2, 1, NULL, NULL),
(529, 2529, '202519003', 19, 68, 2025, 2, 1, NULL, NULL),
(530, 2530, '202519004', 19, 68, 2025, 2, 1, NULL, NULL),
(531, 2531, '202519005', 19, 68, 2025, 2, 1, NULL, NULL),
(532, 2532, '202519006', 19, 68, 2025, 2, 1, NULL, NULL),
(533, 2533, '202519007', 19, 68, 2025, 2, 1, NULL, NULL),
(534, 2534, '202519008', 19, 68, 2025, 2, 1, NULL, NULL),
(535, 2535, '202519009', 19, 68, 2025, 2, 1, NULL, NULL),
(536, 2536, '202519010', 19, 68, 2025, 2, 1, NULL, NULL),
(537, 2537, '202519011', 19, 68, 2025, 2, 1, NULL, NULL),
(538, 2538, '202620001', 20, 69, 2026, 1, 1, NULL, NULL),
(539, 2539, '202620002', 20, 69, 2026, 1, 1, NULL, NULL),
(540, 2540, '202620003', 20, 69, 2026, 1, 1, NULL, NULL),
(541, 2541, '202620004', 20, 69, 2026, 1, 1, NULL, NULL),
(542, 2542, '202620005', 20, 69, 2026, 1, 1, NULL, NULL),
(543, 2543, '202620006', 20, 69, 2026, 1, 1, NULL, NULL),
(544, 2544, '202620007', 20, 69, 2026, 1, 1, NULL, NULL),
(545, 2545, '202620008', 20, 69, 2026, 1, 1, NULL, NULL),
(546, 2546, '202620009', 20, 69, 2026, 1, 1, NULL, NULL),
(547, 2547, '202620010', 20, 69, 2026, 1, 1, NULL, NULL),
(548, 2548, '202520001', 20, 70, 2025, 2, 1, NULL, NULL),
(549, 2549, '202520002', 20, 70, 2025, 2, 1, NULL, NULL),
(550, 2550, '202520003', 20, 70, 2025, 2, 1, NULL, NULL),
(551, 2551, '202520004', 20, 70, 2025, 2, 1, NULL, NULL),
(552, 2552, '202520005', 20, 70, 2025, 2, 1, NULL, NULL),
(553, 2553, '202520006', 20, 70, 2025, 2, 1, NULL, NULL),
(554, 2554, '202520007', 20, 70, 2025, 2, 1, NULL, NULL),
(555, 2555, '202520008', 20, 70, 2025, 2, 1, NULL, NULL),
(556, 2556, '202520009', 20, 70, 2025, 2, 1, NULL, NULL),
(557, 2557, '202621001', 21, 71, 2026, 1, 1, NULL, NULL),
(558, 2558, '202621002', 21, 71, 2026, 1, 1, NULL, NULL),
(559, 2559, '202621003', 21, 71, 2026, 1, 1, NULL, NULL),
(560, 2560, '202621004', 21, 71, 2026, 1, 1, NULL, NULL),
(561, 2561, '202621005', 21, 71, 2026, 1, 1, NULL, NULL),
(562, 2562, '202621006', 21, 71, 2026, 1, 1, NULL, NULL),
(563, 2563, '202621007', 21, 71, 2026, 1, 1, NULL, NULL),
(564, 2564, '202621008', 21, 71, 2026, 1, 1, NULL, NULL),
(565, 2565, '202521001', 21, 72, 2025, 2, 1, NULL, NULL),
(566, 2566, '202521002', 21, 72, 2025, 2, 1, NULL, NULL),
(567, 2567, '202521003', 21, 72, 2025, 2, 1, NULL, NULL),
(568, 2568, '202521004', 21, 72, 2025, 2, 1, NULL, NULL),
(569, 2569, '202521005', 21, 72, 2025, 2, 1, NULL, NULL),
(570, 2570, '202521006', 21, 72, 2025, 2, 1, NULL, NULL),
(571, 2571, '202521007', 21, 72, 2025, 2, 1, NULL, NULL),
(572, 2572, '202521008', 21, 72, 2025, 2, 1, NULL, NULL),
(573, 2573, '202622001', 22, 73, 2026, 1, 1, NULL, NULL),
(574, 2574, '202622002', 22, 73, 2026, 1, 1, NULL, NULL),
(575, 2575, '202622003', 22, 73, 2026, 1, 1, NULL, NULL),
(576, 2576, '202622004', 22, 73, 2026, 1, 1, NULL, NULL),
(577, 2577, '202622005', 22, 73, 2026, 1, 1, NULL, NULL),
(578, 2578, '202622006', 22, 73, 2026, 1, 1, NULL, NULL),
(579, 2579, '202622007', 22, 73, 2026, 1, 1, NULL, NULL),
(580, 2580, '202622008', 22, 73, 2026, 1, 1, NULL, NULL),
(581, 2581, '202522001', 22, 74, 2025, 2, 1, NULL, NULL),
(582, 2582, '202522002', 22, 74, 2025, 2, 1, NULL, NULL),
(583, 2583, '202522003', 22, 74, 2025, 2, 1, NULL, NULL),
(584, 2584, '202522004', 22, 74, 2025, 2, 1, NULL, NULL),
(585, 2585, '202522005', 22, 74, 2025, 2, 1, NULL, NULL),
(586, 2586, '202522006', 22, 74, 2025, 2, 1, NULL, NULL),
(587, 2587, '202522007', 22, 74, 2025, 2, 1, NULL, NULL);

SET IDENTITY_INSERT dbo.Ogrenciler OFF;

-- Parça 9 tekil kontrolü (73 öğrenci bekleniyor):
SELECT COUNT(*) AS Ogrenci, COUNT(DISTINCT OgrenciNo) AS TekilNo
FROM dbo.Ogrenciler WHERE OgrenciID BETWEEN 515 AND 587;

-- 9 PARÇA BİTİŞİ KAPSAMLI VERİ DOĞRULAMASI:
SELECT COUNT(*) AS ToplamAktifOgrenci FROM dbo.Ogrenciler;                          -- Beklenen: 587
SELECT Sinif, COUNT(*) AS SinifSayisi FROM dbo.Ogrenciler GROUP BY Sinif ORDER BY Sinif; -- Beklenen: 1:190, 2:177, 3:130, 4:90
SELECT COUNT(*) AS UzatmaliOgrenciSayisi FROM dbo.Ogrenciler WHERE KayitYili = 2022;      -- Beklenen: 12
SELECT COUNT(*) - COUNT(DISTINCT OgrenciNo) AS CakisamayanOgrenciNo FROM dbo.Ogrenciler;   -- Beklenen: 0
SELECT COUNT(*) - COUNT(DISTINCT Eposta) AS CakisamayanEposta FROM dbo.Kullanicilar WHERE RolID = 3; -- Beklenen: 0

-- Danışman - Bölüm uyum denetimi:
SELECT COUNT(*) AS DanismanBolumUyumsuzlukSayisi 
FROM dbo.Ogrenciler o
JOIN dbo.Ogretmenler t ON t.OgretmenID = o.DanismanID
WHERE t.BolumID <> o.BolumID; -- Beklenen: 0 


/* ADIM 7.1 - MEZUN ÖĞRENCİLER (GÜVENLİ TEMİZLEME) */
DELETE FROM dbo.Ogrenciler WHERE OgrenciID BETWEEN 601 AND 696;
DELETE FROM dbo.Kullanicilar WHERE KullaniciID BETWEEN 3001 AND 3096;

/* ADIM 8 - SEED DERS KATALOĞU TABLO OLUŞTURMA */
IF OBJECT_ID('dbo.SeedDersKatalog', 'U') IS NOT NULL 
    DROP TABLE dbo.SeedDersKatalog;

CREATE TABLE dbo.SeedDersKatalog (
    KatalogID int PRIMARY KEY,
    BolumID tinyint NOT NULL,
    DersKodu varchar(20) NOT NULL,
    DersAd nvarchar(150) NOT NULL,
    Kredi tinyint NOT NULL,
    ProgramYariyili tinyint NOT NULL,
    ZorunluMu bit NOT NULL,
    OrtakMi bit NOT NULL
);


/* ADIM 8..1 */ 

SET NOCOUNT ON;

SET IDENTITY_INSERT dbo.Kullanicilar ON;

INSERT INTO dbo.Kullanicilar (
    KullaniciID, Eposta, ParolaHash, ParolaSalt, RolID, Ad, Soyad, Telefon,
    AktifMi, SonGirisTarihi, BasarisizGirisSayisi, KilitBitisTarihi, OlusturmaTarihi,
    AnonimMi, AnonimlestirmeTarihi, AnonimlestirmeTalepNo
)
VALUES
(3001, '201701501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gülfem', N'Kandemir', '0530 301 16 01', 0, '2021-07-14 11:20:00', 0, NULL, '2017-09-11 09:15:00', 0, NULL, NULL),
(3002, '201701502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Mert Can', N'Yurtsever', '0531 301 16 02', 0, '2022-07-20 15:45:00', 0, NULL, '2017-09-11 11:30:00', 0, NULL, NULL),
(3003, '201801501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Seda Nur', N'Bağcı', '0532 301 16 03', 0, '2022-07-18 10:15:00', 0, NULL, '2018-09-10 10:00:00', 0, NULL, NULL),
(3004, '201801502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Onur', N'Çelikbaş', '0533 301 16 04', 0, '2022-07-22 14:30:00', 0, NULL, '2018-09-10 14:20:00', 0, NULL, NULL),
(3005, '201901501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ece', N'Sarıoğlu', '0534 301 16 05', 0, '2023-07-12 16:40:00', 0, NULL, '2019-09-09 09:45:00', 0, NULL, NULL),
(3006, '201901502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kutay', N'Ersan', '0535 301 16 06', 0, '2023-07-15 11:10:00', 0, NULL, '2019-09-09 13:15:00', 0, NULL, NULL),
(3007, '201901503@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tuğba', N'Akçadağ', '0536 301 16 07', 0, '2023-07-21 15:25:00', 0, NULL, '2019-09-10 10:40:00', 0, NULL, NULL),
(3008, '202001501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Barış', N'Tekinalp', '0537 301 16 08', 0, '2024-07-16 09:30:00', 0, NULL, '2020-09-14 09:00:00', 0, NULL, NULL),
(3009, '202001502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zehra', N'Ulukaya', '0538 301 16 09', 0, '2025-07-19 14:00:00', 0, NULL, '2020-09-14 11:20:00', 0, NULL, NULL),
(3010, '202001503@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Serdar', N'Alacahan', '0539 301 16 10', 0, '2024-07-25 17:15:00', 0, NULL, '2020-09-15 14:50:00', 0, NULL, NULL),
(3011, '202101501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İrem', N'Boyacı', '0540 301 16 11', 0, '2025-07-11 10:45:00', 0, NULL, '2021-09-13 10:10:00', 0, NULL, NULL),
(3012, '202101502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tolga Efe', N'Kalyoncu', '0541 301 16 12', 0, '2025-07-17 15:30:00', 0, NULL, '2021-09-13 13:40:00', 0, NULL, NULL),
(3013, '202101503@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Derya', N'Yalçıntaş', '0542 301 16 13', 0, '2025-07-23 11:20:00', 0, NULL, '2021-09-14 09:25:00', 0, NULL, NULL),
(3014, '202201501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Emre', N'Aydoğan', '0543 301 16 14', 0, '2026-07-10 14:15:00', 0, NULL, '2022-09-12 10:30:00', 0, NULL, NULL),
(3015, '202201502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Melisa', N'Özgür', '0544 301 16 15', 0, '2026-07-16 16:50:00', 0, NULL, '2022-09-12 14:00:00', 0, NULL, NULL),
(3016, '202201503@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ufuk Cem', N'Karabey', '0545 301 16 16', 0, '2026-07-24 10:05:00', 0, NULL, '2022-09-13 11:15:00', 0, NULL, NULL),
(3017, '201702501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hande', N'Seçkin', '0546 301 16 17', 0, '2021-07-15 13:40:00', 0, NULL, '2017-09-11 10:00:00', 0, NULL, NULL),
(3018, '201802501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Koray', N'Gündüz', '0547 301 16 18', 0, '2022-07-19 11:10:00', 0, NULL, '2018-09-10 11:45:00', 0, NULL, NULL),
(3019, '201802502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nihan', N'Bozkurt', '0548 301 16 19', 0, '2022-07-26 15:30:00', 0, NULL, '2018-09-10 15:10:00', 0, NULL, NULL),
(3020, '201902501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Volkan', N'Gökçe', '0549 301 16 20', 0, '2023-07-14 10:20:00', 0, NULL, '2019-09-09 10:30:00', 0, NULL, NULL),
(3021, '201902502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Bahar', N'Dursun', '0550 301 16 21', 0, '2023-07-18 16:15:00', 0, NULL, '2019-09-09 14:00:00', 0, NULL, NULL),
(3022, '202002501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Can Berk', N'Çakır', '0551 301 16 22', 0, '2024-07-12 11:35:00', 0, NULL, '2020-09-14 09:50:00', 0, NULL, NULL),
(3023, '202002502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Pelin', N'Taşkın', '0552 301 16 23', 0, '2024-07-22 14:40:00', 0, NULL, '2020-09-14 13:20:00', 0, NULL, NULL),
(3024, '202102501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Umut', N'Sönmez', '0553 301 16 24', 0, '2025-07-16 10:00:00', 0, NULL, '2021-09-13 11:15:00', 0, NULL, NULL),
(3025, '202102502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ceren', N'Örnek', '0554 301 16 25', 0, '2025-07-21 16:20:00', 0, NULL, '2021-09-13 14:40:00', 0, NULL, NULL),
(3026, '202202501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Batuhan', N'Yazıcı', '0555 301 16 26', 0, '2026-07-14 09:45:00', 0, NULL, '2022-09-12 11:20:00', 0, NULL, NULL),
(3027, '202202502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ezgi', N'Korkmaz', '0556 301 16 27', 0, '2026-07-20 15:10:00', 0, NULL, '2022-09-12 15:00:00', 0, NULL, NULL),
(3028, '201703501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ozan', N'Tanrıkulu', '0557 301 16 28', 0, '2021-07-20 14:15:00', 0, NULL, '2017-09-11 11:10:00', 0, NULL, NULL),
(3029, '201803501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Selin', N'Çevik', '0558 301 16 29', 0, '2022-07-15 10:50:00', 0, NULL, '2018-09-10 09:30:00', 0, NULL, NULL),
(3030, '201903501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Erhan', N'Altay', '0559 301 16 30', 0, '2023-07-17 15:40:00', 0, NULL, '2019-09-09 11:20:00', 0, NULL, NULL),
(3031, '201903502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gizem', N'Polat', '0530 301 16 31', 0, '2023-07-24 11:10:00', 0, NULL, '2019-09-09 15:15:00', 0, NULL, NULL),
(3032, '202003501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tamer', N'Aslan', '0531 301 16 32', 0, '2024-07-18 16:25:00', 0, NULL, '2020-09-14 10:45:00', 0, NULL, NULL),
(3033, '202103501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Buse', N'Erdem', '0532 301 16 33', 0, '2025-07-15 09:30:00', 0, NULL, '2021-09-13 09:50:00', 0, NULL, NULL),
(3034, '202103502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Fatih', N'Yalçın', '0533 301 16 34', 0, '2025-07-22 14:15:00', 0, NULL, '2021-09-13 14:10:00', 0, NULL, NULL),
(3035, '202203501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cansu', N'Doğan', '0534 301 16 35', 0, '2026-07-13 11:40:00', 0, NULL, '2022-09-12 10:15:00', 0, NULL, NULL),
(3036, '202203502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Görkem', N'Şahin', '0535 301 16 36', 0, '2026-07-17 15:20:00', 0, NULL, '2022-09-12 13:45:00', 0, NULL, NULL),
(3037, '201705501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Burak', N'Demirtaş', '0536 301 16 37', 0, '2021-07-16 10:15:00', 0, NULL, '2017-09-11 09:30:00', 0, NULL, NULL),
(3038, '201805501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hilal', N'Kaya', '0537 301 16 38', 0, '2022-07-21 14:35:00', 0, NULL, '2018-09-10 10:15:00', 0, NULL, NULL),
(3039, '201905501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Alper', N'Kocaman', '0538 301 16 39', 0, '2023-07-19 16:00:00', 0, NULL, '2019-09-09 11:00:00', 0, NULL, NULL),
(3040, '202005501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Merve', N'Başaran', '0539 301 16 40', 0, '2024-07-15 11:20:00', 0, NULL, '2020-09-14 13:10:00', 0, NULL, NULL),
(3041, '202105501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tayfun', N'Dinçer', '0540 301 16 41', 0, '2025-07-18 15:45:00', 0, NULL, '2021-09-13 10:20:00', 0, NULL, NULL),
(3042, '202205501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Sinem', N'Coşkun', '0541 301 16 42', 0, '2026-07-15 09:50:00', 0, NULL, '2022-09-12 14:30:00', 0, NULL, NULL),
(3043, '201706501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cem', N'Albayrak', '0542 301 16 43', 0, '2021-07-13 11:00:00', 0, NULL, '2017-09-11 10:45:00', 0, NULL, NULL),
(3044, '201806501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Aylin', N'Gündoğdu', '0543 301 16 44', 0, '2022-07-20 16:10:00', 0, NULL, '2018-09-10 11:20:00', 0, NULL, NULL),
(3045, '201906501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kadir', N'Ceylan', '0544 301 16 45', 0, '2023-07-13 09:30:00', 0, NULL, '2019-09-09 09:15:00', 0, NULL, NULL),
(3046, '201906502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Didem', N'Dağdeviren', '0545 301 16 46', 0, '2023-07-25 14:50:00', 0, NULL, '2019-09-09 13:45:00', 0, NULL, NULL),
(3047, '202006501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Murat', N'Kandur', '0546 301 16 47', 0, '2024-07-17 10:15:00', 0, NULL, '2020-09-14 10:00:00', 0, NULL, NULL),
(3048, '202106501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Sevgi', N'Özdemir', '0547 301 16 48', 0, '2025-07-14 15:20:00', 0, NULL, '2021-09-13 11:30:00', 0, NULL, NULL),
(3049, '202106502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İlker', N'Yeşilyurt', '0548 301 16 49', 0, '2025-07-22 11:05:00', 0, NULL, '2021-09-13 15:10:00', 0, NULL, NULL),
(3050, '202206501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gamze', N'Torun', '0549 301 16 50', 0, '2026-07-16 13:40:00', 0, NULL, '2022-09-12 10:45:00', 0, NULL, NULL),
(3051, '202206502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yasin', N'Sarıca', '0550 301 16 51', 0, '2026-07-21 16:30:00', 0, NULL, '2022-09-12 14:15:00', 0, NULL, NULL);

SET IDENTITY_INSERT dbo.Kullanicilar OFF;

SET IDENTITY_INSERT dbo.Ogrenciler ON;

INSERT INTO dbo.Ogrenciler (
    OgrenciID, KullaniciID, OgrenciNo, BolumID, DanismanID, KayitYili, Sinif,
    AktifMi, SilinmeTarihi, SilenKullaniciID
)
VALUES
(601, 3001, '201701501', 1, 4, 2017, 5, 0, NULL, NULL),
(602, 3002, '201701502', 1, 4, 2017, 5, 0, NULL, NULL),
(603, 3003, '201801501', 1, 4, 2018, 5, 0, NULL, NULL),
(604, 3004, '201801502', 1, 4, 2018, 5, 0, NULL, NULL),
(605, 3005, '201901501', 1, 4, 2019, 5, 0, NULL, NULL),
(606, 3006, '201901502', 1, 4, 2019, 5, 0, NULL, NULL),
(607, 3007, '201901503', 1, 4, 2019, 5, 0, NULL, NULL),
(608, 3008, '202001501', 1, 4, 2020, 5, 0, NULL, NULL),
(609, 3009, '202001502', 1, 4, 2020, 5, 0, NULL, NULL),
(610, 3010, '202001503', 1, 4, 2020, 5, 0, NULL, NULL),
(611, 3011, '202101501', 1, 4, 2021, 5, 0, NULL, NULL),
(612, 3012, '202101502', 1, 4, 2021, 5, 0, NULL, NULL),
(613, 3013, '202101503', 1, 4, 2021, 5, 0, NULL, NULL),
(614, 3014, '202201501', 1, 4, 2022, 5, 0, NULL, NULL),
(615, 3015, '202201502', 1, 4, 2022, 5, 0, NULL, NULL),
(616, 3016, '202201503', 1, 4, 2022, 5, 0, NULL, NULL),
(617, 3017, '201702501', 2, 8, 2017, 5, 0, NULL, NULL),
(618, 3018, '201802501', 2, 8, 2018, 5, 0, NULL, NULL),
(619, 3019, '201802502', 2, 8, 2018, 5, 0, NULL, NULL),
(620, 3020, '201902501', 2, 8, 2019, 5, 0, NULL, NULL),
(621, 3021, '201902502', 2, 8, 2019, 5, 0, NULL, NULL),
(622, 3022, '202002501', 2, 8, 2020, 5, 0, NULL, NULL),
(623, 3023, '202002502', 2, 8, 2020, 5, 0, NULL, NULL),
(624, 3024, '202102501', 2, 8, 2021, 5, 0, NULL, NULL),
(625, 3025, '202102502', 2, 8, 2021, 5, 0, NULL, NULL),
(626, 3026, '202202501', 2, 8, 2022, 5, 0, NULL, NULL),
(627, 3027, '202202502', 2, 8, 2022, 5, 0, NULL, NULL),
(628, 3028, '201703501', 3, 12, 2017, 5, 0, NULL, NULL),
(629, 3029, '201803501', 3, 12, 2018, 5, 0, NULL, NULL),
(630, 3030, '201903501', 3, 12, 2019, 5, 0, NULL, NULL),
(631, 3031, '201903502', 3, 12, 2019, 5, 0, NULL, NULL),
(632, 3032, '202003501', 3, 12, 2020, 5, 0, NULL, NULL),
(633, 3033, '202103501', 3, 12, 2021, 5, 0, NULL, NULL),
(634, 3034, '202103502', 3, 12, 2021, 5, 0, NULL, NULL),
(635, 3035, '202203501', 3, 12, 2022, 5, 0, NULL, NULL),
(636, 3036, '202203502', 3, 12, 2022, 5, 0, NULL, NULL),
(637, 3037, '201705501', 5, 19, 2017, 5, 0, NULL, NULL),
(638, 3038, '201805501', 5, 19, 2018, 5, 0, NULL, NULL),
(639, 3039, '201905501', 5, 19, 2019, 5, 0, NULL, NULL),
(640, 3040, '202005501', 5, 19, 2020, 5, 0, NULL, NULL),
(641, 3041, '202105501', 5, 19, 2021, 5, 0, NULL, NULL),
(642, 3042, '202205501', 5, 19, 2022, 5, 0, NULL, NULL),
(643, 3043, '201706501', 6, 23, 2017, 5, 0, NULL, NULL),
(644, 3044, '201806501', 6, 23, 2018, 5, 0, NULL, NULL),
(645, 3045, '201906501', 6, 23, 2019, 5, 0, NULL, NULL),
(646, 3046, '201906502', 6, 23, 2019, 5, 0, NULL, NULL),
(647, 3047, '202006501', 6, 23, 2020, 5, 0, NULL, NULL),
(648, 3048, '202106501', 6, 23, 2021, 5, 0, NULL, NULL),
(649, 3049, '202106502', 6, 23, 2021, 5, 0, NULL, NULL),
(650, 3050, '202206501', 6, 23, 2022, 5, 0, NULL, NULL),
(651, 3051, '202206502', 6, 23, 2022, 5, 0, NULL, NULL);

SET IDENTITY_INSERT dbo.Ogrenciler OFF;

SELECT COUNT(*) AS Mezun FROM dbo.Ogrenciler WHERE Sinif = 5; 

/* ADIM 8..2 */

SET NOCOUNT ON;

SET IDENTITY_INSERT dbo.Kullanicilar ON;

INSERT INTO dbo.Kullanicilar (
    KullaniciID, Eposta, ParolaHash, ParolaSalt, RolID, Ad, Soyad, Telefon,
    AktifMi, SonGirisTarihi, BasarisizGirisSayisi, KilitBitisTarihi, OlusturmaTarihi,
    AnonimMi, AnonimlestirmeTarihi, AnonimlestirmeTalepNo
)
VALUES
(3052, '201708501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Aylin', N'Sezgin', '0530 302 16 52', 0, '2021-07-14 11:20:00', 0, NULL, '2017-09-11 09:15:00', 0, NULL, NULL),
(3053, '201708502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Burak', N'Gündoğdu', '0531 302 16 53', 0, '2021-07-20 14:15:00', 0, NULL, '2017-09-11 11:30:00', 0, NULL, NULL),
(3054, '201808501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ceren', N'Korkmaz', '0532 302 16 54', 0, '2022-07-15 10:30:00', 0, NULL, '2018-09-10 10:00:00', 0, NULL, NULL),
(3055, '201808502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Doğan', N'Yalçın', '0533 302 16 55', 0, '2022-07-22 16:40:00', 0, NULL, '2018-09-10 14:20:00', 0, NULL, NULL),
(3056, '201908501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Elif', N'Boztepe', '0534 302 16 56', 0, '2023-07-18 09:50:00', 0, NULL, '2019-09-09 09:45:00', 0, NULL, NULL),
(3057, '201908502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Fatih', N'Erdoğan', '0535 302 16 57', 0, '2023-07-25 15:10:00', 0, NULL, '2019-09-09 13:15:00', 0, NULL, NULL),
(3058, '202008501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Gizem', N'Taş', '0536 302 16 58', 0, '2025-07-16 11:25:00', 0, NULL, '2020-09-14 09:00:00', 0, NULL, NULL),
(3059, '202008502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hakan', N'Demirtaş', '0537 302 16 59', 0, '2024-07-19 14:00:00', 0, NULL, '2020-09-14 11:20:00', 0, NULL, NULL),
(3060, '202108501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İpek', N'Çelik', '0538 302 16 60', 0, '2025-07-15 10:45:00', 0, NULL, '2021-09-13 10:10:00', 0, NULL, NULL),
(3061, '202108502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kaan', N'Arslan', '0539 302 16 61', 0, '2025-07-21 16:20:00', 0, NULL, '2021-09-13 13:40:00', 0, NULL, NULL),
(3062, '202108503@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Lale', N'Öztürk', '0540 302 16 62', 0, '2025-07-28 13:15:00', 0, NULL, '2021-09-14 09:25:00', 0, NULL, NULL),
(3063, '202208501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Mert Can', N'Koç', '0541 302 16 63', 0, '2026-07-10 11:30:00', 0, NULL, '2022-09-12 10:30:00', 0, NULL, NULL),
(3064, '202208502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nihan', N'Yavuz', '0542 302 16 64', 0, '2026-07-17 15:40:00', 0, NULL, '2022-09-12 14:00:00', 0, NULL, NULL),
(3065, '202208503@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Oğuzhan', N'Kandemir', '0543 302 16 65', 0, '2026-07-24 10:20:00', 0, NULL, '2022-09-13 11:15:00', 0, NULL, NULL),
(3066, '201709501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Pınar', N'Duran', '0544 302 16 66', 0, '2021-07-16 09:40:00', 0, NULL, '2017-09-11 10:00:00', 0, NULL, NULL),
(3067, '201809501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Rıza', N'Şahin', '0545 302 16 67', 0, '2022-07-13 14:15:00', 0, NULL, '2018-09-10 11:45:00', 0, NULL, NULL),
(3068, '201909501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Seda', N'Aydın', '0546 302 16 68', 0, '2023-07-20 11:50:00', 0, NULL, '2019-09-09 10:30:00', 0, NULL, NULL),
(3069, '202009501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tolga', N'Aslan', '0547 302 16 69', 0, '2024-07-17 15:30:00', 0, NULL, '2020-09-14 09:50:00', 0, NULL, NULL),
(3070, '202109501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Umut', N'Yılmaz', '0548 302 16 70', 0, '2025-07-23 10:10:00', 0, NULL, '2021-09-13 11:15:00', 0, NULL, NULL),
(3071, '202209501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Volkan', N'Güler', '0549 302 16 71', 0, '2026-07-14 16:00:00', 0, NULL, '2022-09-12 11:20:00', 0, NULL, NULL),
(3072, '202209502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zeynep', N'Çetin', '0550 302 16 72', 0, '2026-07-22 13:45:00', 0, NULL, '2022-09-12 15:00:00', 0, NULL, NULL),
(3073, '201710501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ali Emre', N'Sever', '0551 302 16 73', 0, '2021-07-19 10:20:00', 0, NULL, '2017-09-11 11:10:00', 0, NULL, NULL),
(3074, '201810501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Büşra', N'Kocaman', '0552 302 16 74', 0, '2022-07-26 15:10:00', 0, NULL, '2018-09-10 09:30:00', 0, NULL, NULL),
(3075, '201910501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Cihan', N'Gök', '0553 302 16 75', 0, '2023-07-14 09:30:00', 0, NULL, '2019-09-09 11:20:00', 0, NULL, NULL),
(3076, '202010501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Derya', N'Turan', '0554 302 16 76', 0, '2024-07-24 14:20:00', 0, NULL, '2020-09-14 10:45:00', 0, NULL, NULL),
(3077, '202110501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Emre', N'Özdemir', '0555 302 16 77', 0, '2025-07-18 11:40:00', 0, NULL, '2021-09-13 09:50:00', 0, NULL, NULL),
(3078, '202210501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Fatma', N'Tekin', '0556 302 16 78', 0, '2026-07-16 15:05:00', 0, NULL, '2022-09-12 10:15:00', 0, NULL, NULL),
(3079, '201712501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Görkem', N'Alkan', '0557 302 16 79', 0, '2022-07-21 10:50:00', 0, NULL, '2017-09-11 09:30:00', 0, NULL, NULL),
(3080, '201812501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Hande', N'Uysal', '0558 302 16 80', 0, '2022-07-12 16:30:00', 0, NULL, '2018-09-10 10:15:00', 0, NULL, NULL),
(3081, '201812502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'İsmail', N'Bulut', '0559 302 16 81', 0, '2022-07-28 11:15:00', 0, NULL, '2018-09-10 14:10:00', 0, NULL, NULL),
(3082, '201912501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Kübra', N'Polat', '0530 302 16 82', 0, '2023-07-13 14:40:00', 0, NULL, '2019-09-09 11:00:00', 0, NULL, NULL),
(3083, '201912502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Levent', N'Karaca', '0531 302 16 83', 0, '2023-07-27 10:05:00', 0, NULL, '2019-09-09 15:30:00', 0, NULL, NULL),
(3084, '202012501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Melike', N'Aksoy', '0532 302 16 84', 0, '2024-07-15 15:50:00', 0, NULL, '2020-09-14 10:00:00', 0, NULL, NULL),
(3085, '202012502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Nihat', N'Dönmez', '0533 302 16 85', 0, '2024-07-29 11:20:00', 0, NULL, '2020-09-14 13:10:00', 0, NULL, NULL),
(3086, '202112501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Özge', N'Toprak', '0534 302 16 86', 0, '2026-07-15 14:10:00', 0, NULL, '2021-09-13 10:20:00', 0, NULL, NULL),
(3087, '202112502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Ramazan', N'Sönmez', '0535 302 16 87', 0, '2025-07-16 09:45:00', 0, NULL, '2021-09-13 14:30:00', 0, NULL, NULL),
(3088, '202212501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Sinem', N'Başaran', '0536 302 16 88', 0, '2026-07-17 11:35:00', 0, NULL, '2022-09-12 10:45:00', 0, NULL, NULL),
(3089, '202212502@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Tarık', N'Keskin', '0537 302 16 89', 0, '2026-07-23 16:15:00', 0, NULL, '2022-09-12 14:15:00', 0, NULL, NULL),
(3090, '201913501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Uğur', N'Dağlı', '0538 302 16 90', 0, '2023-07-19 10:30:00', 0, NULL, '2019-09-09 10:45:00', 0, NULL, NULL),
(3091, '202013501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Vildan', N'Gündüz', '0539 302 16 91', 0, '2024-07-16 14:45:00', 0, NULL, '2020-09-14 11:20:00', 0, NULL, NULL),
(3092, '202113501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Yasin', N'Çakır', '0540 302 16 92', 0, '2025-07-22 11:10:00', 0, NULL, '2021-09-13 13:15:00', 0, NULL, NULL),
(3093, '202213501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Zehra', N'Altun', '0541 302 16 93', 0, '2026-07-20 15:25:00', 0, NULL, '2022-09-12 10:00:00', 0, NULL, NULL),
(3094, '202115501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Barış', N'Ekinci', '0542 302 16 94', 0, '2025-07-17 10:00:00', 0, NULL, '2021-09-13 14:20:00', 0, NULL, NULL),
(3095, '202215501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Damla', N'Yavuzer', '0543 302 16 95', 0, '2026-07-15 16:40:00', 0, NULL, '2022-09-12 11:10:00', 0, NULL, NULL),
(3096, '202217501@ogr.yyu.edu.tr', 'jM5VmX8G1WWMcL9GkyYs1IizFn+qjNcwzqMmbRvDcTE=', 'YDCU2026SEEDSALTv1', 3, N'Caner', N'Torun', '0544 302 16 96', 0, '2026-07-24 11:50:00', 0, NULL, '2022-09-12 15:30:00', 0, NULL, NULL);

SET IDENTITY_INSERT dbo.Kullanicilar OFF;

SET IDENTITY_INSERT dbo.Ogrenciler ON;

INSERT INTO dbo.Ogrenciler (
    OgrenciID, KullaniciID, OgrenciNo, BolumID, DanismanID, KayitYili, Sinif,
    AktifMi, SilinmeTarihi, SilenKullaniciID
)
VALUES
(652, 3052, '201708501', 8,  30, 2017, 5, 0, NULL, NULL),
(653, 3053, '201708502', 8,  30, 2017, 5, 0, NULL, NULL),
(654, 3054, '201808501', 8,  30, 2018, 5, 0, NULL, NULL),
(655, 3055, '201808502', 8,  30, 2018, 5, 0, NULL, NULL),
(656, 3056, '201908501', 8,  30, 2019, 5, 0, NULL, NULL),
(657, 3057, '201908502', 8,  30, 2019, 5, 0, NULL, NULL),
(658, 3058, '202008501', 8,  30, 2020, 5, 0, NULL, NULL),
(659, 3059, '202008502', 8,  30, 2020, 5, 0, NULL, NULL),
(660, 3060, '202108501', 8,  30, 2021, 5, 0, NULL, NULL),
(661, 3061, '202108502', 8,  30, 2021, 5, 0, NULL, NULL),
(662, 3062, '202108503', 8,  30, 2021, 5, 0, NULL, NULL),
(663, 3063, '202208501', 8,  30, 2022, 5, 0, NULL, NULL),
(664, 3064, '202208502', 8,  30, 2022, 5, 0, NULL, NULL),
(665, 3065, '202208503', 8,  30, 2022, 5, 0, NULL, NULL),
(666, 3066, '201709501', 9,  34, 2017, 5, 0, NULL, NULL),
(667, 3067, '201809501', 9,  34, 2018, 5, 0, NULL, NULL),
(668, 3068, '201909501', 9,  34, 2019, 5, 0, NULL, NULL),
(669, 3069, '202009501', 9,  34, 2020, 5, 0, NULL, NULL),
(670, 3070, '202109501', 9,  34, 2021, 5, 0, NULL, NULL),
(671, 3071, '202209501', 9,  34, 2022, 5, 0, NULL, NULL),
(672, 3072, '202209502', 9,  34, 2022, 5, 0, NULL, NULL),
(673, 3073, '201710501', 10, 38, 2017, 5, 0, NULL, NULL),
(674, 3074, '201810501', 10, 38, 2018, 5, 0, NULL, NULL),
(675, 3075, '201910501', 10, 38, 2019, 5, 0, NULL, NULL),
(676, 3076, '202010501', 10, 38, 2020, 5, 0, NULL, NULL),
(677, 3077, '202110501', 10, 38, 2021, 5, 0, NULL, NULL),
(678, 3078, '202210501', 10, 38, 2022, 5, 0, NULL, NULL),
(679, 3079, '201712501', 12, 45, 2017, 5, 0, NULL, NULL),
(680, 3080, '201812501', 12, 45, 2018, 5, 0, NULL, NULL),
(681, 3081, '201812502', 12, 45, 2018, 5, 0, NULL, NULL),
(682, 3082, '201912501', 12, 45, 2019, 5, 0, NULL, NULL),
(683, 3083, '201912502', 12, 45, 2019, 5, 0, NULL, NULL),
(684, 3084, '202012501', 12, 45, 2020, 5, 0, NULL, NULL),
(685, 3085, '202012502', 12, 45, 2020, 5, 0, NULL, NULL),
(686, 3086, '202112501', 12, 45, 2021, 5, 0, NULL, NULL),
(687, 3087, '202112502', 12, 45, 2021, 5, 0, NULL, NULL),
(688, 3088, '202212501', 12, 45, 2022, 5, 0, NULL, NULL),
(689, 3089, '202212502', 12, 45, 2022, 5, 0, NULL, NULL),
(690, 3090, '201913501', 13, 49, 2019, 5, 0, NULL, NULL),
(691, 3091, '202013501', 13, 49, 2020, 5, 0, NULL, NULL),
(692, 3092, '202113501', 13, 49, 2021, 5, 0, NULL, NULL),
(693, 3093, '202213501', 13, 49, 2022, 5, 0, NULL, NULL),
(694, 3094, '202115501', 15, 56, 2021, 5, 0, NULL, NULL),
(695, 3095, '202215501', 15, 56, 2022, 5, 0, NULL, NULL),
(696, 3096, '202217501', 17, 63, 2022, 5, 0, NULL, NULL);

SET IDENTITY_INSERT dbo.Ogrenciler OFF;

-- Parça 2 ve Kümülatif Doğrulama:
SELECT COUNT(*) AS BuParcadakiMezun FROM dbo.Ogrenciler WHERE OgrenciID BETWEEN 652 AND 696; -- Beklenen: 45
SELECT COUNT(*) AS ToplamMezun FROM dbo.Ogrenciler WHERE Sinif = 5;                           -- Beklenen: 96
SELECT COUNT(*) AS HataliSilinmisMezun FROM dbo.Ogrenciler WHERE Sinif = 5 AND SilinmeTarihi IS NOT NULL; -- Beklenen: 0
SELECT KayitYili, COUNT(*) AS MezunSayisi FROM dbo.Ogrenciler WHERE Sinif = 5 GROUP BY KayitYili ORDER BY KayitYili; -- 2017:12, 2018:14, 2019:16, 2020:16, 2021:18, 2022:20
SELECT COUNT(*) AS GenelToplamOgrenci FROM dbo.Ogrenciler;                                    -- Beklenen: 683 (587 aktif + 96 mezun)
SELECT COUNT(*) AS GenelToplamKullanici FROM dbo.Kullanicilar;                                -- Beklenen: 764 (1 admin + 80 hoca + 587 aktif + 96 mezun)


/* ADIM 8..1 */

SET NOCOUNT ON;

INSERT INTO dbo.SeedDersKatalog (KatalogID, BolumID, DersKodu, DersAd, Kredi, ProgramYariyili, ZorunluMu, OrtakMi)
VALUES
-- BolumID 1: Bilgisayar Mühendisliği (BLM)
(101, 1, N'BLM101', N'Matematik I', 6, 1, 1, 0),
(102, 1, N'BLM103', N'Fizik I', 6, 1, 1, 0),
(103, 1, N'BLM105', N'Bilgisayar Mühendisliğine Giriş', 6, 1, 1, 0),
(104, 1, N'BLM107', N'Programlamaya Giriş ve Algoritmalar', 6, 1, 1, 0),

(105, 1, N'BLM102', N'Matematik II', 6, 2, 1, 0),
(106, 1, N'BLM104', N'Fizik II', 6, 2, 1, 0),
(107, 1, N'BLM106', N'Lineer Cebir', 6, 2, 1, 0),
(108, 1, N'BLM108', N'Nesneye Yönelik Programlama', 6, 2, 1, 0),

(109, 1, N'BLM201', N'Veri Yapıları', 6, 3, 1, 0),
(110, 1, N'BLM203', N'Ayrık Hesaplama Yapıları', 6, 3, 1, 0),
(111, 1, N'BLM205', N'Elektrik Devre Temelleri', 6, 3, 1, 0),
(112, 1, N'BLM207', N'Diferansiyel Denklemler', 6, 3, 1, 0),

(113, 1, N'BLM202', N'Algoritma Analizi ve Tasarımı', 6, 4, 1, 0),
(114, 1, N'BLM204', N'Sayısal Mantık Tasarımı', 6, 4, 1, 0),
(115, 1, N'BLM206', N'Olasılık ve İstatistik', 6, 4, 1, 0),
(116, 1, N'BLM208', N'Elektronik Devreler', 6, 4, 1, 0),

(117, 1, N'BLM301', N'İşletim Sistemleri', 8, 5, 1, 0),
(118, 1, N'BLM303', N'Veritabanı Yönetim Sistemleri', 8, 5, 1, 0),
(119, 1, N'BLM305', N'Mikroişlemciler ve Mikrodenetleyiciler', 7, 5, 1, 0),
(120, 1, N'BLM307', N'Web Teknolojileri ve Programlama', 7, 5, 0, 0),

(121, 1, N'BLM302', N'Bilgisayar Mimarisi ve Organizasyonu', 8, 6, 1, 0),
(122, 1, N'BLM304', N'Yazılım Mühendisliği', 8, 6, 1, 0),
(123, 1, N'BLM306', N'Biçimsel Diller ve Otomata Teorisi', 7, 6, 1, 0),
(124, 1, N'BLM308', N'Mobil Uygulama Geliştirme', 7, 6, 0, 0),

(125, 1, N'BLM401', N'Bilgisayar Ağları', 8, 7, 1, 0),
(126, 1, N'BLM403', N'Bitirme Tasarım Projesi I', 8, 7, 1, 0),
(127, 1, N'BLM405', N'Yapay Zekâya Giriş', 7, 7, 1, 0),
(128, 1, N'BLM407', N'Siber Güvenlik Temelleri', 7, 7, 0, 0),

(129, 1, N'BLM402', N'Bitirme Tasarım Projesi II', 10, 8, 1, 0),
(130, 1, N'BLM404', N'Dağıtık Sistemler', 8, 8, 1, 0),
(131, 1, N'BLM406', N'Mühendislik Etiği ve Proje Yönetimi', 6, 8, 1, 0),
(132, 1, N'BLM408', N'Bulut Bilişim ve Büyük Veri', 6, 8, 0, 0),

-- BolumID 2: Elektrik-Elektronik Mühendisliği (EEM)
(201, 2, N'EEM101', N'Matematik I', 6, 1, 1, 0),
(202, 2, N'EEM103', N'Fizik I', 6, 1, 1, 0),
(203, 2, N'EEM105', N'Elektrik-Elektronik Mühendisliğine Giriş', 6, 1, 1, 0),
(204, 2, N'EEM107', N'Mühendislikte Temel Programlama', 6, 1, 1, 0),

(205, 2, N'EEM102', N'Matematik II', 6, 2, 1, 0),
(206, 2, N'EEM104', N'Fizik II', 6, 2, 1, 0),
(207, 2, N'EEM106', N'Lineer Cebir', 6, 2, 1, 0),
(208, 2, N'EEM108', N'Mühendislik Çizimi ve Tasarımı', 6, 2, 1, 0),

(209, 2, N'EEM201', N'Devre Analizi I', 6, 3, 1, 0),
(210, 2, N'EEM203', N'Diferansiyel Denklemler', 6, 3, 1, 0),
(211, 2, N'EEM205', N'Elektromanyetik Alan Teorisi', 6, 3, 1, 0),
(212, 2, N'EEM207', N'Malzeme Bilimi ve Nanoteknoloji', 6, 3, 1, 0),

(213, 2, N'EEM202', N'Devre Analizi II', 6, 4, 1, 0),
(214, 2, N'EEM204', N'Elektronik I', 6, 4, 1, 0),
(215, 2, N'EEM206', N'Sinyaller ve Sistemler', 6, 4, 1, 0),
(216, 2, N'EEM208', N'Olasılık ve Rastgele Değişkenler', 6, 4, 1, 0),

(217, 2, N'EEM301', N'Elektronik II', 8, 5, 1, 0),
(218, 2, N'EEM303', N'Elektromanyetik Dalgalar', 8, 5, 1, 0),
(219, 2, N'EEM305', N'Elektromekanik Enerji Dönüşümü I', 7, 5, 1, 0),
(220, 2, N'EEM307', N'Sayısal Elektronik Laboratuvarı', 7, 5, 0, 0),

(221, 2, N'EEM302', N'Haberleşme Sistemleri', 8, 6, 1, 0),
(222, 2, N'EEM304', N'Otomatik Kontrol Sistemleri', 8, 6, 1, 0),
(223, 2, N'EEM306', N'Elektromekanik Enerji Dönüşümü II', 7, 6, 1, 0),
(224, 2, N'EEM308', N'Sayısal İşaret İşleme', 7, 6, 0, 0),

(225, 2, N'EEM401', N'Güç Elektroniği', 8, 7, 1, 0),
(226, 2, N'EEM403', N'Bitirme Tasarım Projesi I', 8, 7, 1, 0),
(227, 2, N'EEM405', N'Elektrik Güç Dağıtım Sistemleri', 7, 7, 1, 0),
(228, 2, N'EEM407', N'Yenilenebilir Enerji Kaynakları', 7, 7, 0, 0),

(229, 2, N'EEM402', N'Bitirme Tasarım Projesi II', 10, 8, 1, 0),
(230, 2, N'EEM404', N'Mikrodalga ve Antenler', 8, 8, 1, 0),
(231, 2, N'EEM406', N'Mühendislik Yönetimi ve İş Güvenliği', 6, 8, 1, 0),
(232, 2, N'EEM408', N'Optoelektronik ve Fotonik', 6, 8, 0, 0);

SELECT BolumID, ProgramYariyili, COUNT(*) AS DersSayisi, SUM(Kredi) AS ToplamAkts
FROM dbo.SeedDersKatalog GROUP BY BolumID, ProgramYariyili ORDER BY BolumID, ProgramYariyili;

/* ADIM 8..2 */

SET NOCOUNT ON;

INSERT INTO dbo.SeedDersKatalog (KatalogID, BolumID, DersKodu, DersAd, Kredi, ProgramYariyili, ZorunluMu, OrtakMi)
VALUES
-- BolumID 3: Makine Mühendisliği (MAK) - 32 ders (Yarıyıl 1-8)
(301, 3, N'MAK101', N'Matematik I', 6, 1, 1, 0),
(302, 3, N'MAK103', N'Fizik I', 6, 1, 1, 0),
(303, 3, N'MAK105', N'Makine Mühendisliğine Giriş', 6, 1, 1, 0),
(304, 3, N'MAK107', N'Teknik Resim', 6, 1, 1, 0),

(305, 3, N'MAK102', N'Matematik II', 6, 2, 1, 0),
(306, 3, N'MAK104', N'Fizik II', 6, 2, 1, 0),
(307, 3, N'MAK106', N'Lineer Cebir', 6, 2, 1, 0),
(308, 3, N'MAK108', N'Bilgisayar Destekli Teknik Çizim', 6, 2, 1, 0),

(309, 3, N'MAK201', N'Statik', 6, 3, 1, 0),
(310, 3, N'MAK203', N'Termodinamik I', 6, 3, 1, 0),
(311, 3, N'MAK205', N'Malzeme Bilimi', 6, 3, 1, 0),
(312, 3, N'MAK207', N'Diferansiyel Denklemler', 6, 3, 1, 0),

(313, 3, N'MAK202', N'Dinamik', 6, 4, 1, 0),
(314, 3, N'MAK204', N'Mukavemet I', 6, 4, 1, 0),
(315, 3, N'MAK206', N'Termodinamik II', 6, 4, 1, 0),
(316, 3, N'MAK208', N'İmalat Yöntemleri I', 6, 4, 1, 0),

(317, 3, N'MAK301', N'Akışkanlar Mekaniği I', 8, 5, 1, 0),
(318, 3, N'MAK303', N'Makine Elemanları I', 8, 5, 1, 0),
(319, 3, N'MAK305', N'Mukavemet II', 7, 5, 1, 0),
(320, 3, N'MAK307', N'İmalat Yöntemleri II', 7, 5, 0, 0),

(321, 3, N'MAK302', N'Isı Transferi', 8, 6, 1, 0),
(322, 3, N'MAK304', N'Makine Elemanları II', 8, 6, 1, 0),
(323, 3, N'MAK306', N'Sistem Dinamiği ve Kontrol', 7, 6, 1, 0),
(324, 3, N'MAK308', N'Mekanizma Tekniği', 7, 6, 0, 0),

(325, 3, N'MAK401', N'Bitirme Tasarım Projesi I', 8, 7, 1, 0),
(326, 3, N'MAK403', N'Makine Mühendisliği Tasarımı', 8, 7, 1, 0),
(327, 3, N'MAK405', N'Isıtma Havalandırma ve İklimlendirme', 7, 7, 1, 0),
(328, 3, N'MAK407', N'Sonlu Elemanlar Analizine Giriş', 7, 7, 0, 0),

(329, 3, N'MAK402', N'Bitirme Tasarım Projesi II', 10, 8, 1, 0),
(330, 3, N'MAK404', N'İçten Yanmalı Motorlar', 8, 8, 1, 0),
(331, 3, N'MAK406', N'Mühendislik Etiği ve İş Güvenliği', 6, 8, 1, 0),
(332, 3, N'MAK408', N'Yenilenebilir Enerji Sistemleri', 6, 8, 0, 0),

-- BolumID 4: Yazılım Mühendisliği (YZM) - 24 ders (Yarıyıl 1-6)
(401, 4, N'YZM101', N'Matematik I', 6, 1, 1, 0),
(402, 4, N'YZM103', N'Fizik I', 6, 1, 1, 0),
(403, 4, N'YZM105', N'Yazılım Mühendisliğine Giriş', 6, 1, 1, 0),
(404, 4, N'YZM107', N'Algoritma ve Programlamaya Giriş', 6, 1, 1, 0),

(405, 4, N'YZM102', N'Matematik II', 6, 2, 1, 0),
(406, 4, N'YZM104', N'Fizik II', 6, 2, 1, 0),
(407, 4, N'YZM106', N'Lineer Cebir', 6, 2, 1, 0),
(408, 4, N'YZM108', N'Nesneye Yönelik Programlama', 6, 2, 1, 0),

(409, 4, N'YZM201', N'Veri Yapıları ve Algoritmalar', 6, 3, 1, 0),
(410, 4, N'YZM203', N'Ayrık Matematik', 6, 3, 1, 0),
(411, 4, N'YZM205', N'Bilgisayar Mimarisi', 6, 3, 1, 0),
(412, 4, N'YZM207', N'Diferansiyel Denklemler', 6, 3, 1, 0),

(413, 4, N'YZM202', N'Yazılım Tasarım Kalıpları', 6, 4, 1, 0),
(414, 4, N'YZM204', N'Veritabanı Yönetim Sistemleri', 6, 4, 1, 0),
(415, 4, N'YZM206', N'Olasılık ve İstatistik', 6, 4, 1, 0),
(416, 4, N'YZM208', N'Web Tabanlı Programlama', 6, 4, 1, 0),

(417, 4, N'YZM301', N'İşletim Sistemleri', 8, 5, 1, 0),
(418, 4, N'YZM303', N'Yazılım Gereksinim Mühendisliği', 8, 5, 1, 0),
(419, 4, N'YZM305', N'Bilgisayar Ağları ve İletişim', 7, 5, 1, 0),
(420, 4, N'YZM307', N'Mobil Uygulama Geliştirme', 7, 5, 0, 0),

(421, 4, N'YZM302', N'Yazılım Test ve Kalite Güvencesi', 8, 6, 1, 0),
(422, 4, N'YZM304', N'Yazılım Proje Yönetimi', 8, 6, 1, 0),
(423, 4, N'YZM306', N'Yapay Zekâ ve Makine Öğrenmesi', 7, 6, 1, 0),
(424, 4, N'YZM308', N'Bulut Bilişim Mimarileri', 7, 6, 0, 0);

SELECT BolumID, ProgramYariyili, COUNT(*) AS DersSayisi, SUM(Kredi) AS ToplamAkts
FROM dbo.SeedDersKatalog 
WHERE BolumID IN (3, 4)
GROUP BY BolumID, ProgramYariyili 
ORDER BY BolumID, ProgramYariyili; 


/* ADIM 8..3 */

SET NOCOUNT ON;

INSERT INTO dbo.SeedDersKatalog (KatalogID, BolumID, DersKodu, DersAd, Kredi, ProgramYariyili, ZorunluMu, OrtakMi)
VALUES
-- BolumID 5: Matematik (MAT) - 32 ders (Yarıyıl 1-8)
(501, 5, N'MAT101', N'Analiz I', 6, 1, 1, 0),
(502, 5, N'MAT103', N'Soyut Matematik I', 6, 1, 1, 0),
(503, 5, N'MAT105', N'Lineer Cebir I', 6, 1, 1, 0),
(504, 5, N'MAT107', N'Fizik I', 6, 1, 1, 0),

(505, 5, N'MAT102', N'Analiz II', 6, 2, 1, 0),
(506, 5, N'MAT104', N'Soyut Matematik II', 6, 2, 1, 0),
(507, 5, N'MAT106', N'Lineer Cebir II', 6, 2, 1, 0),
(508, 5, N'MAT108', N'Fizik II', 6, 2, 1, 0),

(509, 5, N'MAT201', N'İleri Analiz I', 6, 3, 1, 0),
(510, 5, N'MAT203', N'Diferansiyel Denklemler I', 6, 3, 1, 0),
(511, 5, N'MAT205', N'Analitik Geometri I', 6, 3, 1, 0),
(512, 5, N'MAT207', N'Olasılık ve İstatistik', 6, 3, 1, 0),

(513, 5, N'MAT202', N'İleri Analiz II', 6, 4, 1, 0),
(514, 5, N'MAT204', N'Diferansiyel Denklemler II', 6, 4, 1, 0),
(515, 5, N'MAT206', N'Analitik Geometri II', 6, 4, 1, 0),
(516, 5, N'MAT208', N'Matematikte Bilgisayar Programlama', 6, 4, 1, 0),

(517, 5, N'MAT301', N'Cebir I', 8, 5, 1, 0),
(518, 5, N'MAT303', N'Reel Analiz', 8, 5, 1, 0),
(519, 5, N'MAT305', N'Topolojiye Giriş', 7, 5, 1, 0),
(520, 5, N'MAT307', N'Sayılar Teorisi', 7, 5, 0, 0),

(521, 5, N'MAT302', N'Cebir II', 8, 6, 1, 0),
(522, 5, N'MAT304', N'Kompleks Fonksiyonlar Teorisi', 8, 6, 1, 0),
(523, 5, N'MAT306', N'Diferansiyel Geometri', 7, 6, 1, 0),
(524, 5, N'MAT308', N'Kısmi Diferansiyel Denklemler', 7, 6, 0, 0),

(525, 5, N'MAT401', N'Fonksiyonel Analiz', 8, 7, 1, 0),
(526, 5, N'MAT403', N'Bitirme Projesi I', 8, 7, 1, 0),
(527, 5, N'MAT405', N'Nümerik Analiz I', 7, 7, 1, 0),
(528, 5, N'MAT407', N'Graf Teorisi', 7, 7, 0, 0),

(529, 5, N'MAT402', N'Bitirme Projesi II', 10, 8, 1, 0),
(530, 5, N'MAT404', N'Nümerik Analiz II', 8, 8, 1, 0),
(531, 5, N'MAT406', N'Optimizasyon Yöntemleri', 6, 8, 1, 0),
(532, 5, N'MAT408', N'Kriptografiye Giriş', 6, 8, 0, 0),

-- BolumID 6: Psikoloji (PSI) - 32 ders (Yarıyıl 1-8)
(601, 6, N'PSI101', N'Psikolojiye Giriş I', 6, 1, 1, 0),
(602, 6, N'PSI103', N'Sosyolojiye Giriş', 6, 1, 1, 0),
(603, 6, N'PSI105', N'Psikoloji Tarihi', 6, 1, 1, 0),
(604, 6, N'PSI107', N'Felsefeye Giriş', 6, 1, 1, 0),

(605, 6, N'PSI102', N'Psikolojiye Giriş II', 6, 2, 1, 0),
(606, 6, N'PSI104', N'Gelişim Psikolojisi I', 6, 2, 1, 0),
(607, 6, N'PSI106', N'Davranışın Biyolojik Temelleri', 6, 2, 1, 0),
(608, 6, N'PSI108', N'Sosyal Antropoloji', 6, 2, 1, 0),

(609, 6, N'PSI201', N'Gelişim Psikolojisi II', 6, 3, 1, 0),
(610, 6, N'PSI203', N'Sosyal Psikoloji I', 6, 3, 1, 0),
(611, 6, N'PSI205', N'Psikolojide Araştırma Yöntemleri I', 6, 3, 1, 0),
(612, 6, N'PSI207', N'Duyum ve Algı', 6, 3, 1, 0),

(613, 6, N'PSI202', N'Sosyal Psikoloji II', 6, 4, 1, 0),
(614, 6, N'PSI204', N'Öğrenme Psikolojisi', 6, 4, 1, 0),
(615, 6, N'PSI206', N'Psikolojide Araştırma Yöntemleri II', 6, 4, 1, 0),
(616, 6, N'PSI208', N'Psikolojide İstatistiksel Yöntemler', 6, 4, 1, 0),

(617, 6, N'PSI301', N'Bilişsel Psikoloji', 8, 5, 1, 0),
(618, 6, N'PSI303', N'Kişilik Kuramları', 8, 5, 1, 0),
(619, 6, N'PSI305', N'Klinik Psikolojiye Giriş', 7, 5, 1, 0),
(620, 6, N'PSI307', N'Sağlık Psikolojisi', 7, 5, 0, 0),

(621, 6, N'PSI302', N'Psikopatoloji I', 8, 6, 1, 0),
(622, 6, N'PSI304', N'Deneysel Psikoloji', 8, 6, 1, 0),
(623, 6, N'PSI306', N'Psikolojik Testler', 7, 6, 1, 0),
(624, 6, N'PSI308', N'Endüstri ve Örgüt Psikolojisi', 7, 6, 0, 0),

(625, 6, N'PSI401', N'Psikopatoloji II', 8, 7, 1, 0),
(626, 6, N'PSI403', N'Bitirme Tezi I', 8, 7, 1, 0),
(627, 6, N'PSI405', N'Psikolojik Danışma İlke ve Teknikleri', 7, 7, 1, 0),
(628, 6, N'PSI407', N'Nöropsikolojiye Giriş', 7, 7, 0, 0),

(629, 6, N'PSI402', N'Bitirme Tezi II', 10, 8, 1, 0),
(630, 6, N'PSI404', N'Psikolojide Etik İlkeler', 8, 8, 1, 0),
(631, 6, N'PSI406', N'Alan Çalışması ve Süpervizyon', 6, 8, 1, 0),
(632, 6, N'PSI408', N'Aile ve Çift Terapisine Giriş', 6, 8, 0, 0);

-- Saniyelik Hızlı Teyit (Kümülatif toplam: 64 BLM + 56 MAK/YZM + 64 MAT/PSI = 184 bekleniyor):
SELECT COUNT(*) AS ToplamKatalogDersSayisi FROM dbo.SeedDersKatalog; 


/* ADIM 8..4 */

SET NOCOUNT ON;

INSERT INTO dbo.SeedDersKatalog (KatalogID, BolumID, DersKodu, DersAd, Kredi, ProgramYariyili, ZorunluMu, OrtakMi)
VALUES
-- BolumID 7: Mütercim-Tercümanlık (İngilizce) (MTB) - 24 ders (Yarıyıl 1-6)
(701, 7, N'MTB101', N'Çeviriye Giriş', 6, 1, 1, 0),
(702, 7, N'MTB103', N'İngilizce Dilbilgisi ve Metin İncelemesi', 6, 1, 1, 0),
(703, 7, N'MTB105', N'Okuma ve Sözlü İfade Becerileri I', 6, 1, 1, 0),
(704, 7, N'MTB107', N'Yazılı Anlatım ve Kompozisyon', 6, 1, 1, 0),

(705, 7, N'MTB102', N'Çeviri Odaklı Metin Çözümlemesi', 6, 2, 1, 0),
(706, 7, N'MTB104', N'Dilbilime Giriş', 6, 2, 1, 0),
(707, 7, N'MTB106', N'Okuma ve Sözlü İfade Becerileri II', 6, 2, 1, 0),
(708, 7, N'MTB108', N'Karşılaştırmalı Dil İncelemeleri', 6, 2, 1, 0),

(709, 7, N'MTB201', N'Çeviri Kuramı I', 6, 3, 1, 0),
(710, 7, N'MTB203', N'Sosyal Bilimler Metinleri Çevirisi', 6, 3, 1, 0),
(711, 7, N'MTB205', N'Sözcükbilim ve Terminoloji', 6, 3, 1, 0),
(712, 7, N'MTB207', N'İkinci Yabancı Dil I (Almanca)', 6, 3, 1, 0),

(713, 7, N'MTB202', N'Çeviri Kuramı II', 6, 4, 1, 0),
(714, 7, N'MTB204', N'Edebiyat Çevirisi I', 6, 4, 1, 0),
(715, 7, N'MTB206', N'Ardıl Çeviriye Giriş', 6, 4, 1, 0),
(716, 7, N'MTB208', N'İkinci Yabancı Dil II (Almanca)', 6, 4, 1, 0),

(717, 7, N'MTB301', N'Hukuk Metinleri Çevirisi', 8, 5, 1, 0),
(718, 7, N'MTB303', N'Teknik ve Bilimsel Çeviri', 8, 5, 1, 0),
(719, 7, N'MTB305', N'Edebiyat Çevirisi II', 7, 5, 1, 0),
(720, 7, N'MTB307', N'Medya ve Gazetecilik Çevirisi', 7, 5, 0, 0),

(721, 7, N'MTB302', N'Simültane Çeviriye Giriş', 8, 6, 1, 0),
(722, 7, N'MTB304', N'İktisat ve Finans Metinleri Çevirisi', 8, 6, 1, 0),
(723, 7, N'MTB306', N'Çeviri Teknolojileri ve Yerelleştirme', 7, 6, 1, 0),
(724, 7, N'MTB308', N'Tıp ve Sağlık Metinleri Çevirisi', 7, 6, 0, 0),

-- BolumID 8: İşletme (ISL) - 32 ders (Yarıyıl 1-8)
(801, 8, N'ISL101', N'İşletme Bilimine Giriş', 6, 1, 1, 0),
(802, 8, N'ISL103', N'Genel Muhasebe I', 6, 1, 1, 0),
(803, 8, N'ISL105', N'Mikroiktisat', 6, 1, 1, 0),
(804, 8, N'ISL107', N'İşletme Matematiği I', 6, 1, 1, 0),

(805, 8, N'ISL102', N'Yönetim ve Organizasyon', 6, 2, 1, 0),
(806, 8, N'ISL104', N'Genel Muhasebe II', 6, 2, 1, 0),
(807, 8, N'ISL106', N'Makroiktisat', 6, 2, 1, 0),
(808, 8, N'ISL108', N'İşletme Matematiği II', 6, 2, 1, 0),

(809, 8, N'ISL201', N'Pazarlama İlkeleri', 6, 3, 1, 0),
(810, 8, N'ISL203', N'İşletme İstatistiği I', 6, 3, 1, 0),
(811, 8, N'ISL205', N'İşletme Finansı', 6, 3, 1, 0),
(812, 8, N'ISL207', N'Ticaret Hukuku', 6, 3, 1, 0),

(813, 8, N'ISL202', N'Pazarlama Yönetimi', 6, 4, 1, 0),
(814, 8, N'ISL204', N'İşletme İstatistiği II', 6, 4, 1, 0),
(815, 8, N'ISL206', N'Finansal Yönetim', 6, 4, 1, 0),
(816, 8, N'ISL208', N'Maliyet Muhasebesi', 6, 4, 1, 0),

(817, 8, N'ISL301', N'Üretim ve İşlemler Yönetimi', 8, 5, 1, 0),
(818, 8, N'ISL303', N'İnsan Kaynakları Yönetimi', 8, 5, 1, 0),
(819, 8, N'ISL305', N'Yönetim Muhasebesi', 7, 5, 1, 0),
(820, 8, N'ISL307', N'Tüketici Davranışları', 7, 5, 0, 0),

(821, 8, N'ISL302', N'Sayısal Karar Verme Yöntemleri', 8, 6, 1, 0),
(822, 8, N'ISL304', N'Finansal Tablolar Analizi', 8, 6, 1, 0),
(823, 8, N'ISL306', N'Örgütsel Davranış', 7, 6, 1, 0),
(824, 8, N'ISL308', N'Tedarik Zinciri Yönetimi', 7, 6, 0, 0),

(825, 8, N'ISL401', N'Stratejik Yönetim', 8, 7, 1, 0),
(826, 8, N'ISL403', N'Bitirme Projesi I', 8, 7, 1, 0),
(827, 8, N'ISL405', N'Uluslararası İşletmecilik', 7, 7, 1, 0),
(828, 8, N'ISL407', N'Girişimcilik ve KOBİ Yönetimi', 7, 7, 0, 0),

(829, 8, N'ISL402', N'Bitirme Projesi II', 10, 8, 1, 0),
(830, 8, N'ISL404', N'İş Hukuku ve Sosyal Güvenlik', 8, 8, 1, 0),
(831, 8, N'ISL406', N'İşletme Etiği ve Kurumsal Yönetim', 6, 8, 1, 0),
(832, 8, N'ISL408', N'Dijital Pazarlama ve E-Ticaret', 6, 8, 0, 0);

-- Saniyelik Hızlı Teyit (Kümülatif toplam: 184 + 56 = 240 bekleniyor):
SELECT COUNT(*) AS ToplamKatalogDersSayisi FROM dbo.SeedDersKatalog; 


/* ADIM 8..5 */

SET NOCOUNT ON;

INSERT INTO dbo.SeedDersKatalog (KatalogID, BolumID, DersKodu, DersAd, Kredi, ProgramYariyili, ZorunluMu, OrtakMi)
VALUES
-- BolumID 9: İktisat (IKT) - 32 ders (Yarıyıl 1-8)
(901, 9, N'IKT101', N'İktisada Giriş I', 6, 1, 1, 0),
(902, 9, N'IKT103', N'İktisatçılar İçin Matematik I', 6, 1, 1, 0),
(903, 9, N'IKT105', N'Genel Muhasebe', 6, 1, 1, 0),
(904, 9, N'IKT107', N'Hukukun Temel Kavramları', 6, 1, 1, 0),

(905, 9, N'IKT102', N'İktisada Giriş II', 6, 2, 1, 0),
(906, 9, N'IKT104', N'İktisatçılar İçin Matematik II', 6, 2, 1, 0),
(907, 9, N'IKT106', N'Sosyolojiye Giriş', 6, 2, 1, 0),
(908, 9, N'IKT108', N'İşletme Bilimine Giriş', 6, 2, 1, 0),

(909, 9, N'IKT201', N'Mikroiktisat I', 6, 3, 1, 0),
(910, 9, N'IKT203', N'Makroiktisat I', 6, 3, 1, 0),
(911, 9, N'IKT205', N'İktisat İstatistiği I', 6, 3, 1, 0),
(912, 9, N'IKT207', N'İktisadi Düşünceler Tarihi', 6, 3, 1, 0),

(913, 9, N'IKT202', N'Mikroiktisat II', 6, 4, 1, 0),
(914, 9, N'IKT204', N'Makroiktisat II', 6, 4, 1, 0),
(915, 9, N'IKT206', N'İktisat İstatistiği II', 6, 4, 1, 0),
(916, 9, N'IKT208', N'Kamu Maliyesi', 6, 4, 1, 0),

(917, 9, N'IKT301', N'Ekonometri I', 8, 5, 1, 0),
(918, 9, N'IKT303', N'Uluslararası İktisat I', 8, 5, 1, 0),
(919, 9, N'IKT305', N'Para Teorisi ve Politikası', 7, 5, 1, 0),
(920, 9, N'IKT307', N'Çalışma Ekonomisi', 7, 5, 0, 0),

(921, 9, N'IKT302', N'Ekonometri II', 8, 6, 1, 0),
(922, 9, N'IKT304', N'Uluslararası İktisat II', 8, 6, 1, 0),
(923, 9, N'IKT306', N'Büyüme ve Kalkınma Ekonomisi', 7, 6, 1, 0),
(924, 9, N'IKT308', N'Finansal Piyasalar ve Kurumlar', 7, 6, 0, 0),

(925, 9, N'IKT401', N'Türkiye Ekonomisi', 8, 7, 1, 0),
(926, 9, N'IKT403', N'Bitirme Projesi I', 8, 7, 1, 0),
(927, 9, N'IKT405', N'Uygulamalı Ekonometri', 7, 7, 1, 0),
(928, 9, N'IKT407', N'Davranışsal İktisat', 7, 7, 0, 0),

(929, 9, N'IKT402', N'Bitirme Projesi II', 10, 8, 1, 0),
(930, 9, N'IKT404', N'Dünya Ekonomisi ve Küreselleşme', 8, 8, 1, 0),
(931, 9, N'IKT406', N'İktisat Politikası', 6, 8, 1, 0),
(932, 9, N'IKT408', N'Çevre ve Enerji Ekonomisi', 6, 8, 0, 0),

-- BolumID 10: Uluslararası İlişkiler (ULI) - 32 ders (Yarıyıl 1-8)
(1001, 10, N'ULI101', N'Siyaset Bilimine Giriş I', 6, 1, 1, 0),
(1002, 10, N'ULI103', N'Uluslararası İlişkilere Giriş', 6, 1, 1, 0),
(1003, 10, N'ULI105', N'Siyasi Tarih I', 6, 1, 1, 0),
(1004, 10, N'ULI107', N'Sosyolojiye Giriş', 6, 1, 1, 0),

(1005, 10, N'ULI102', N'Siyaset Bilimine Giriş II', 6, 2, 1, 0),
(1006, 10, N'ULI104', N'Anayasa Hukuku', 6, 2, 1, 0),
(1007, 10, N'ULI106', N'Siyasi Tarih II', 6, 2, 1, 0),
(1008, 10, N'ULI108', N'Temel İktisat', 6, 2, 1, 0),

(1009, 10, N'ULI201', N'Uluslararası Hukuk I', 6, 3, 1, 0),
(1010, 10, N'ULI203', N'Uluslararası İlişkiler Teorileri I', 6, 3, 1, 0),
(1011, 10, N'ULI205', N'Siyasi Düşünceler Tarihi I', 6, 3, 1, 0),
(1012, 10, N'ULI207', N'Uluslararası Örgütler', 6, 3, 1, 0),

(1013, 10, N'ULI202', N'Uluslararası Hukuk II', 6, 4, 1, 0),
(1014, 10, N'ULI204', N'Uluslararası İlişkiler Teorileri II', 6, 4, 1, 0),
(1015, 10, N'ULI206', N'Siyasi Düşünceler Tarihi II', 6, 4, 1, 0),
(1016, 10, N'ULI208', N'Diplomasi Tarihi', 6, 4, 1, 0),

(1017, 10, N'ULI301', N'Türk Dış Politikası I', 8, 5, 1, 0),
(1018, 10, N'ULI303', N'Uluslararası Politik Ekonomi', 8, 5, 1, 0),
(1019, 10, N'ULI305', N'Uluslararası Güvenlik ve Strateji', 7, 5, 1, 0),
(1020, 10, N'ULI307', N'Avrupa Birliği ve Türkiye İlişkileri', 7, 5, 0, 0),

(1021, 10, N'ULI302', N'Türk Dış Politikası II', 8, 6, 1, 0),
(1022, 10, N'ULI304', N'Uluslararası Güncel Sorunlar', 8, 6, 1, 0),
(1023, 10, N'ULI306', N'Ortadoğu Siyaseti ve Jeopolitiği', 7, 6, 1, 0),
(1024, 10, N'ULI308', N'İnsan Hakları ve Demokratikleşme', 7, 6, 0, 0),

(1025, 10, N'ULI401', N'Bölgesel Güvenlik ve Çatışma Çözümü', 8, 7, 1, 0),
(1026, 10, N'ULI403', N'Bitirme Projesi I', 8, 7, 1, 0),
(1027, 10, N'ULI405', N'Kafkaslar ve Orta Asya Politikaları', 7, 7, 1, 0),
(1028, 10, N'ULI407', N'Uluslararası Göç ve Mülteci Hukuku', 7, 7, 0, 0),

(1029, 10, N'ULI402', N'Bitirme Projesi II', 10, 8, 1, 0),
(1030, 10, N'ULI404', N'Diplomatik Yazışma ve Müzakere Teknikleri', 8, 8, 1, 0),
(1031, 10, N'ULI406', N'Balkanlar ve Doğu Avrupa Siyaseti', 6, 8, 1, 0),
(1032, 10, N'ULI408', N'Küresel Enerji Politikaları', 6, 8, 0, 0);

-- Saniyelik Hızlı Teyit (Kümülatif toplam: 240 + 64 = 304 bekleniyor):
SELECT COUNT(*) AS ToplamKatalogDersSayisi FROM dbo.SeedDersKatalog;


/* ADIM 8.6 */

SET NOCOUNT ON;

INSERT INTO dbo.SeedDersKatalog (KatalogID, BolumID, DersKodu, DersAd, Kredi, ProgramYariyili, ZorunluMu, OrtakMi)
VALUES
-- BolumID 11: Siyaset Bilimi ve Kamu Yönetimi (SBK) - 24 ders (Yarıyıl 1-6)
(1101, 11, N'SBK101', N'Siyaset Bilimine Giriş I', 6, 1, 1, 0),
(1102, 11, N'SBK103', N'Hukukun Temel Kavramları', 6, 1, 1, 0),
(1103, 11, N'SBK105', N'Sosyolojiye Giriş', 6, 1, 1, 0),
(1104, 11, N'SBK107', N'Uygarlık Tarihi', 6, 1, 1, 0),

(1105, 11, N'SBK102', N'Siyaset Bilimine Giriş II', 6, 2, 1, 0),
(1106, 11, N'SBK104', N'Anayasa Hukukuna Giriş', 6, 2, 1, 0),
(1107, 11, N'SBK106', N'Temel İktisat', 6, 2, 1, 0),
(1108, 11, N'SBK108', N'Kamu Yönetimine Giriş', 6, 2, 1, 0),

(1109, 11, N'SBK201', N'Siyasi Düşünceler Tarihi I', 6, 3, 1, 0),
(1110, 11, N'SBK203', N'Türk Siyasal Hayatı I', 6, 3, 1, 0),
(1111, 11, N'SBK205', N'Yönetim Bilimi I', 6, 3, 1, 0),
(1112, 11, N'SBK207', N'İdare Hukuku I', 6, 3, 1, 0),

(1113, 11, N'SBK202', N'Siyasi Düşünceler Tarihi II', 6, 4, 1, 0),
(1114, 11, N'SBK204', N'Türk Siyasal Hayatı II', 6, 4, 1, 0),
(1115, 11, N'SBK206', N'Yönetim Bilimi II', 6, 4, 1, 0),
(1116, 11, N'SBK208', N'İdare Hukuku II', 6, 4, 1, 0),

(1117, 11, N'SBK301', N'Türk Anayasa Düzeni', 8, 5, 1, 0),
(1118, 11, N'SBK303', N'Kentleşme ve Çevre Politikaları', 8, 5, 1, 0),
(1119, 11, N'SBK305', N'Karşılaştırmalı Siyasal Sistemler', 7, 5, 1, 0),
(1120, 11, N'SBK307', N'Siyasal İletişim ve Kamuoyu', 7, 5, 0, 0),

(1121, 11, N'SBK302', N'Yerel Yönetimler', 8, 6, 1, 0),
(1122, 11, N'SBK304', N'Çağdaş Siyasal Akımlar', 8, 6, 1, 0),
(1123, 11, N'SBK306', N'Kamu Politikaları Analizi', 7, 6, 1, 0),
(1124, 11, N'SBK308', N'Bürokrasi ve Türk İdari Sistemi', 7, 6, 0, 0),

-- BolumID 12: Hemşirelik (HEM) - 32 ders (Yarıyıl 1-8)
(1201, 12, N'HEM101', N'İnsan Anatomisi', 6, 1, 1, 0),
(1202, 12, N'HEM103', N'Fizyoloji', 6, 1, 1, 0),
(1203, 12, N'HEM105', N'Hemşirelik Esasları I', 6, 1, 1, 0),
(1204, 12, N'HEM107', N'Tıbbi Biyokimya', 6, 1, 1, 0),

(1205, 12, N'HEM102', N'Hemşirelik Esasları II', 6, 2, 1, 0),
(1206, 12, N'HEM104', N'Tıbbi Mikrobiyoloji ve Parazitoloji', 6, 2, 1, 0),
(1207, 12, N'HEM106', N'Kişilerarası İlişkiler ve İletişim', 6, 2, 1, 0),
(1208, 12, N'HEM108', N'Sağlık Sosyolojisi', 6, 2, 1, 0),

(1209, 12, N'HEM201', N'İç Hastalıkları Hemşireliği', 6, 3, 1, 0),
(1210, 12, N'HEM203', N'Farmakoloji', 6, 3, 1, 0),
(1211, 12, N'HEM205', N'Patoloji', 6, 3, 1, 0),
(1212, 12, N'HEM207', N'Sağlığın Değerlendirilmesi ve Fiziksel Muayene', 6, 3, 1, 0),

(1213, 12, N'HEM202', N'Cerrahi Hastalıkları Hemşireliği', 6, 4, 1, 0),
(1214, 12, N'HEM204', N'Bulaşıcı Hastalıklar Hemşireliği', 6, 4, 1, 0),
(1215, 12, N'HEM206', N'Beslenme İlkeleri ve Diyet', 6, 4, 1, 0),
(1216, 12, N'HEM208', N'İlk Yardım ve Acil Bakım', 6, 4, 1, 0),

(1217, 12, N'HEM301', N'Kadın Sağlığı ve Hastalıkları Hemşireliği', 8, 5, 1, 0),
(1218, 12, N'HEM303', N'Sağlık Eğitimi ve Danışmanlık', 8, 5, 1, 0),
(1219, 12, N'HEM305', N'Biyoistatistik ve Araştırma Yöntemleri', 7, 5, 1, 0),
(1220, 12, N'HEM307', N'Yara Bakımı ve Stoma Hemşireliği', 7, 5, 0, 0),

(1221, 12, N'HEM302', N'Çocuk Sağlığı ve Hastalıkları Hemşireliği', 8, 6, 1, 0),
(1222, 12, N'HEM304', N'Ruh Sağlığı ve Psikiyatri Hemşireliği', 8, 6, 1, 0),
(1223, 12, N'HEM306', N'Epidemiyoloji', 7, 6, 1, 0),
(1224, 12, N'HEM308', N'Onkoloji Hemşireliği', 7, 6, 0, 0),

(1225, 12, N'HEM401', N'Halk Sağlığı Hemşireliği', 8, 7, 1, 0),
(1226, 12, N'HEM403', N'Hemşirelikte Yönetim ve Liderlik', 8, 7, 1, 0),
(1227, 12, N'HEM405', N'Klinik Karar Verme Becerileri', 7, 7, 1, 0),
(1228, 12, N'HEM407', N'Geriatri Hemşireliği', 7, 7, 0, 0),

(1229, 12, N'HEM402', N'İntörn Hemşirelik Uygulaması ve Bitirme Projesi', 10, 8, 1, 0),
(1230, 12, N'HEM404', N'Yoğun Bakım Hemşireliği', 8, 8, 1, 0),
(1231, 12, N'HEM406', N'Hemşirelikte Etik ve Deontoloji', 6, 8, 1, 0),
(1232, 12, N'HEM408', N'Palyatif Bakım Hemşireliği', 6, 8, 0, 0);

-- Saniyelik Hızlı Teyit (Kümülatif toplam: 304 + 56 = 360 bekleniyor):
SELECT COUNT(*) AS ToplamKatalogDersSayisi FROM dbo.SeedDersKatalog;


/* ADIM 8..7 */

SET NOCOUNT ON;

INSERT INTO dbo.SeedDersKatalog (KatalogID, BolumID, DersKodu, DersAd, Kredi, ProgramYariyili, ZorunluMu, OrtakMi)
VALUES
-- BolumID 13: Beslenme ve Diyetetik (BES) - 32 ders (Yarıyıl 1-8)
(1301, 13, N'BES101', N'Tıbbi Biyoloji ve Genetik', 6, 1, 1, 0),
(1302, 13, N'BES103', N'Temel Kimya', 6, 1, 1, 0),
(1303, 13, N'BES105', N'Beslenme İlkeleri I', 6, 1, 1, 0),
(1304, 13, N'BES107', N'Anatomi', 6, 1, 1, 0),

(1305, 13, N'BES102', N'Beslenme İlkeleri II', 6, 2, 1, 0),
(1306, 13, N'BES104', N'Organik Kimya', 6, 2, 1, 0),
(1307, 13, N'BES106', N'Fizyoloji', 6, 2, 1, 0),
(1308, 13, N'BES108', N'Demografik Yapı ve Sağlık', 6, 2, 1, 0),

(1309, 13, N'BES201', N'Besin Kimyası ve Analizleri I', 6, 3, 1, 0),
(1310, 13, N'BES203', N'Beslenme Biyokimyası I', 6, 3, 1, 0),
(1311, 13, N'BES205', N'Besin Mikrobiyolojisi', 6, 3, 1, 0),
(1312, 13, N'BES207', N'Anne ve Çocuk Beslenmesi', 6, 3, 1, 0),

(1313, 13, N'BES202', N'Besin Kimyası ve Analizleri II', 6, 4, 1, 0),
(1314, 13, N'BES204', N'Beslenme Biyokimyası II', 6, 4, 1, 0),
(1315, 13, N'BES206', N'Toplumda Beslenme Durumunun Saptanması', 6, 4, 1, 0),
(1316, 13, N'BES208', N'Yaşam Döngüsünde Beslenme', 6, 4, 1, 0),

(1317, 13, N'BES301', N'Hastalıklarda Diyet Tedavisi I', 8, 5, 1, 0),
(1318, 13, N'BES303', N'Toplu Beslenme Sistemleri I', 8, 5, 1, 0),
(1319, 13, N'BES305', N'Çocuk Hastalıklarında Beslenme Tedavisi', 7, 5, 1, 0),
(1320, 13, N'BES307', N'Sporcu Beslenmesi', 7, 5, 0, 0),

(1321, 13, N'BES302', N'Hastalıklarda Diyet Tedavisi II', 8, 6, 1, 0),
(1322, 13, N'BES304', N'Toplu Beslenme Sistemleri II', 8, 6, 1, 0),
(1323, 13, N'BES306', N'Besin Kontrolü ve Mevzuatı', 7, 6, 1, 0),
(1324, 13, N'BES308', N'Fonksiyonel Besinler ve Sağlık', 7, 6, 0, 0),

(1325, 13, N'BES401', N'Klinik Beslenme Stajı I', 8, 7, 1, 0),
(1326, 13, N'BES403', N'Mezuniyet Tezi ve Araştırma I', 8, 7, 1, 0),
(1327, 13, N'BES405', N'Toplum Sağlığı ve Beslenmesi Stajı', 7, 7, 1, 0),
(1328, 13, N'BES407', N'Yeme Davranışı Bozuklukları ve Diyet Tedavisi', 7, 7, 0, 0),

(1329, 13, N'BES402', N'Mezuniyet Tezi ve Araştırma II', 10, 8, 1, 0),
(1330, 13, N'BES404', N'Klinik Beslenme Stajı II', 8, 8, 1, 0),
(1331, 13, N'BES406', N'Diyetisyenlik Meslek Etiği ve Deontoloji', 6, 8, 1, 0),
(1332, 13, N'BES408', N'Enteral ve Parenteral Beslenme', 6, 8, 0, 0),

-- BolumID 14: Fizyoterapi ve Rehabilitasyon (FTR) - 24 ders (Yarıyıl 1-6)
(1401, 14, N'FTR101', N'Anatomi I', 6, 1, 1, 0),
(1402, 14, N'FTR103', N'Fizyoloji I', 6, 1, 1, 0),
(1403, 14, N'FTR105', N'Fizyoterapi ve Rehabilitasyona Giriş', 6, 1, 1, 0),
(1404, 14, N'FTR107', N'Tıbbi Biyoloji ve Genetik', 6, 1, 1, 0),

(1405, 14, N'FTR102', N'Anatomi II', 6, 2, 1, 0),
(1406, 14, N'FTR104', N'Fizyoloji II', 6, 2, 1, 0),
(1407, 14, N'FTR106', N'Temel Fizik ve Biyomekanik', 6, 2, 1, 0),
(1408, 14, N'FTR108', N'Psikososyal Rehabilitasyon', 6, 2, 1, 0),

(1409, 14, N'FTR201', N'Kinezyoloji I', 6, 3, 1, 0),
(1410, 14, N'FTR203', N'Temel Ölçme ve Değerlendirme', 6, 3, 1, 0),
(1411, 14, N'FTR205', N'Elektroterapi I', 6, 3, 1, 0),
(1412, 14, N'FTR207', N'Manipulatif Tedavi I (Masaj)', 6, 3, 1, 0),

(1413, 14, N'FTR202', N'Kinezyoloji II', 6, 4, 1, 0),
(1414, 14, N'FTR204', N'Tedavi Hareketleri Prensipleri', 6, 4, 1, 0),
(1415, 14, N'FTR206', N'Elektroterapi II', 6, 4, 1, 0),
(1416, 14, N'FTR208', N'Nöroanatomi ve Klinik Nöroloji', 6, 4, 1, 0),

(1417, 14, N'FTR301', N'Ortopedik Rehabilitasyon', 8, 5, 1, 0),
(1418, 14, N'FTR303', N'Nörolojik Rehabilitasyon', 8, 5, 1, 0),
(1419, 14, N'FTR305', N'Pediatrik Rehabilitasyon', 7, 5, 1, 0),
(1420, 14, N'FTR307', N'Sporcu Sağlığı ve Fizyoterapisi', 7, 5, 0, 0),

(1421, 14, N'FTR302', N'Pulmoner ve Kardiyak Rehabilitasyon', 8, 6, 1, 0),
(1422, 14, N'FTR304', N'Romatolojik Rehabilitasyon', 8, 6, 1, 0),
(1423, 14, N'FTR306', N'Ortez ve Protez Rehabilitasyonu', 7, 6, 1, 0),
(1424, 14, N'FTR308', N'Kadın Sağlığında Fizyoterapi', 7, 6, 0, 0);

-- Saniyelik Hızlı Teyit (Kümülatif toplam: 360 + 56 = 416 bekleniyor):
SELECT COUNT(*) AS ToplamKatalogDersSayisi FROM dbo.SeedDersKatalog;


/* ADIM 8..8 */

SET NOCOUNT ON;

INSERT INTO dbo.SeedDersKatalog (KatalogID, BolumID, DersKodu, DersAd, Kredi, ProgramYariyili, ZorunluMu, OrtakMi)
VALUES
-- BolumID 15: Rehberlik ve Psikolojik Danışmanlık (RPD) - 32 ders (Yarıyıl 1-8)
(1501, 15, N'RPD101', N'Eğitime Giriş', 6, 1, 1, 0),
(1502, 15, N'RPD103', N'Eğitim Sosyolojisi', 6, 1, 1, 0),
(1503, 15, N'RPD105', N'Psikolojiye Giriş', 6, 1, 1, 0),
(1504, 15, N'RPD107', N'Eğitim Felsefesi', 6, 1, 1, 0),

(1505, 15, N'RPD102', N'Eğitim Psikolojisi', 6, 2, 1, 0),
(1506, 15, N'RPD104', N'Gelişim Psikolojisi I', 6, 2, 1, 0),
(1507, 15, N'RPD106', N'Rehberlik ve Psikolojik Danışmaya Giriş', 6, 2, 1, 0),
(1508, 15, N'RPD108', N'Sosyal Psikoloji', 6, 2, 1, 0),

(1509, 15, N'RPD201', N'Gelişim Psikolojisi II', 6, 3, 1, 0),
(1510, 15, N'RPD203', N'Psikolojik Danışma İlke ve Teknikleri', 6, 3, 1, 0),
(1511, 15, N'RPD205', N'Yaşam Dönemleri ve Uyum Güçlükleri', 6, 3, 1, 0),
(1512, 15, N'RPD207', N'İstatistik ve Veri Analizi', 6, 3, 1, 0),

(1513, 15, N'RPD202', N'Öğrenme Psikolojisi', 6, 4, 1, 0),
(1514, 15, N'RPD204', N'Psikolojik Danışma Kuramları', 6, 4, 1, 0),
(1515, 15, N'RPD206', N'Test Dışı Teknikler', 6, 4, 1, 0),
(1516, 15, N'RPD208', N'Bireyle Psikolojik Danışma Uygulaması', 6, 4, 1, 0),

(1517, 15, N'RPD301', N'Grupla Psikolojik Danışma', 8, 5, 1, 0),
(1518, 15, N'RPD303', N'Davranış Bozuklukları', 8, 5, 1, 0),
(1519, 15, N'RPD305', N'Bireyi Tanıma Teknikleri', 7, 5, 1, 0),
(1520, 15, N'RPD307', N'Aile Danışmanlığı', 7, 5, 0, 0),

(1521, 15, N'RPD302', N'Mesleki Rehberlik ve Kariyer Danışmanlığı', 8, 6, 1, 0),
(1522, 15, N'RPD304', N'Psikolojik Testler', 8, 6, 1, 0),
(1523, 15, N'RPD306', N'Okullarda RPD Uygulamaları I', 7, 6, 1, 0),
(1524, 15, N'RPD308', N'Kriz ve Travma Danışmanlığı', 7, 6, 0, 0),

(1525, 15, N'RPD401', N'Okullarda RPD Uygulamaları II', 8, 7, 1, 0),
(1526, 15, N'RPD403', N'Araştırma Projesi I', 8, 7, 1, 0),
(1527, 15, N'RPD405', N'RPD''de Program Geliştirme', 7, 7, 1, 0),
(1528, 15, N'RPD407', N'Bağımlılık Psikolojisi ve Danışmanlığı', 7, 7, 0, 0),

(1529, 15, N'RPD402', N'Bitirme Projesi ve Saha Deneyimi', 10, 8, 1, 0),
(1530, 15, N'RPD404', N'RPD''de Meslek Etiği ve Yasal Konular', 8, 8, 1, 0),
(1531, 15, N'RPD406', N'Özel Eğitim ve Kaynaştırma', 6, 8, 1, 0),
(1532, 15, N'RPD408', N'Çözüm Odaklı Kısa Süreli Psikolojik Danışma', 6, 8, 0, 0),

-- BolumID 16: Okul Öncesi Öğretmenliği (OKO) - 24 ders (Yarıyıl 1-6)
(1601, 16, N'OKO101', N'Eğitime Giriş', 6, 1, 1, 0),
(1602, 16, N'OKO103', N'Eğitim Sosyolojisi', 6, 1, 1, 0),
(1603, 16, N'OKO105', N'Okul Öncesi Eğitime Giriş', 6, 1, 1, 0),
(1604, 16, N'OKO107', N'Çocuk Sağlığı ve İlk Yardım', 6, 1, 1, 0),

(1605, 16, N'OKO102', N'Eğitim Felsefesi', 6, 2, 1, 0),
(1606, 16, N'OKO104', N'Eğitim Psikolojisi', 6, 2, 1, 0),
(1607, 16, N'OKO106', N'Erken Çocukluk Döneminde Gelişim I', 6, 2, 1, 0),
(1608, 16, N'OKO108', N'Anne-Çocuk Beslenmesi', 6, 2, 1, 0),

(1609, 16, N'OKO201', N'Erken Çocukluk Döneminde Gelişim II', 6, 3, 1, 0),
(1610, 16, N'OKO203', N'Erken Çocuklukta Oyun Gelişimi ve Eğitimi', 6, 3, 1, 0),
(1611, 16, N'OKO205', N'Okul Öncesi Eğitim Programları', 6, 3, 1, 0),
(1612, 16, N'OKO207', N'Çocuk Edebiyatı', 6, 3, 1, 0),

(1613, 16, N'OKO202', N'Erken Çocuklukta Drama', 6, 4, 1, 0),
(1614, 16, N'OKO204', N'Erken Çocuklukta Müzik Eğitimi', 6, 4, 1, 0),
(1615, 16, N'OKO206', N'Erken Çocuklukta Fen ve Matematik Eğitimi', 6, 4, 1, 0),
(1616, 16, N'OKO208', N'Erken Çocuklukta Görsel Sanatlar Eğitimi', 6, 4, 1, 0),

(1617, 16, N'OKO301', N'Okul Öncesinde Öğrenme Merkezleri ve Materyal Tasarımı', 8, 5, 1, 0),
(1618, 16, N'OKO303', N'Erken Okuryazarlık Becerileri', 8, 5, 1, 0),
(1619, 16, N'OKO305', N'Erken Çocuklukta Özel Eğitim ve Kaynaştırma', 7, 5, 1, 0),
(1620, 16, N'OKO307', N'Okul Öncesinde Çevre Eğitimi ve Sürdürülebilirlik', 7, 5, 0, 0),

(1621, 16, N'OKO302', N'Erken Çocuklukta Sınıf Yönetimi', 8, 6, 1, 0),
(1622, 16, N'OKO304', N'Aile Eğitimi ve Katılımı', 8, 6, 1, 0),
(1623, 16, N'OKO306', N'Okul Öncesinde Ölçme ve Değerlendirme', 7, 6, 1, 0),
(1624, 16, N'OKO308', N'Çocuk Hakları ve Koruma', 7, 6, 0, 0);

-- Saniyelik Hızlı Teyit (Kümülatif toplam: 416 + 56 = 472 bekleniyor):
SELECT COUNT(*) AS ToplamKatalogDersSayisi FROM dbo.SeedDersKatalog; 


/* ADIM 8..9 */

SET NOCOUNT ON;

INSERT INTO dbo.SeedDersKatalog (KatalogID, BolumID, DersKodu, DersAd, Kredi, ProgramYariyili, ZorunluMu, OrtakMi)
VALUES
-- BolumID 17: Mimarlık (MIM) - 32 ders (Yarıyıl 1-8)
(1701, 17, N'MIM101', N'Temel Tasarım I', 6, 1, 1, 0),
(1702, 17, N'MIM103', N'Mimari Anlatım Teknikleri I', 6, 1, 1, 0),
(1703, 17, N'MIM105', N'Mimarlığa Giriş', 6, 1, 1, 0),
(1704, 17, N'MIM107', N'Matematik ve Geometri', 6, 1, 1, 0),

(1705, 17, N'MIM102', N'Temel Tasarım II', 6, 2, 1, 0),
(1706, 17, N'MIM104', N'Mimari Anlatım Teknikleri II', 6, 2, 1, 0),
(1707, 17, N'MIM106', N'Statik ve Mukavemet', 6, 2, 1, 0),
(1708, 17, N'MIM108', N'Mimarlık Tarihi I', 6, 2, 1, 0),

(1709, 17, N'MIM201', N'Mimari Tasarım I', 6, 3, 1, 0),
(1710, 17, N'MIM203', N'Yapı Elemanları I', 6, 3, 1, 0),
(1711, 17, N'MIM205', N'Yapı Malzemeleri', 6, 3, 1, 0),
(1712, 17, N'MIM207', N'Mimarlık Tarihi II', 6, 3, 1, 0),

(1713, 17, N'MIM202', N'Mimari Tasarım II', 6, 4, 1, 0),
(1714, 17, N'MIM204', N'Yapı Elemanları II', 6, 4, 1, 0),
(1715, 17, N'MIM206', N'Taşıyıcı Sistemler I', 6, 4, 1, 0),
(1716, 17, N'MIM208', N'Bilgisayar Destekli Tasarım', 6, 4, 1, 0),

(1717, 17, N'MIM301', N'Mimari Tasarım III', 8, 5, 1, 0),
(1718, 17, N'MIM303', N'Fiziksel Çevre Denetimi (Akustik ve Aydınlatma)', 8, 5, 1, 0),
(1719, 17, N'MIM305', N'Taşıyıcı Sistemler II', 7, 5, 1, 0),
(1720, 17, N'MIM307', N'Tarihi Çevre Koruma ve Restorasyon İlkeleri', 7, 5, 0, 0),

(1721, 17, N'MIM302', N'Mimari Tasarım IV', 8, 6, 1, 0),
(1722, 17, N'MIM304', N'Kentsel Tasarıma Giriş', 8, 6, 1, 0),
(1723, 17, N'MIM306', N'Yapı Fiziği ve Tesisat Bilgisi', 7, 6, 1, 0),
(1724, 17, N'MIM308', N'Sürdürülebilir Mimarlık ve Ekolojik Tasarım', 7, 6, 0, 0),

(1725, 17, N'MIM401', N'Mimari Tasarım V', 8, 7, 1, 0),
(1726, 17, N'MIM403', N'Bitirme Projesi Ön Çalışması', 8, 7, 1, 0),
(1727, 17, N'MIM405', N'İmar Hukuku ve Şantiye Yönetimi', 7, 7, 1, 0),
(1728, 17, N'MIM407', N'Parametrik Tasarım ve Dijital Modelleme', 7, 7, 0, 0),

(1729, 17, N'MIM402', N'Diploma Projesi ve Bitirme Tezi', 10, 8, 1, 0),
(1730, 17, N'MIM404', N'Çağdaş Mimarlık Kuramları', 8, 8, 1, 0),
(1731, 17, N'MIM406', N'Mesleki Uygulama ve Mimarlık Etiği', 6, 8, 1, 0),
(1732, 17, N'MIM408', N'Peyzaj Tasarımı ve Kentsel Açık Mekanlar', 6, 8, 0, 0),

-- BolumID 18: İç Mimarlık (ICM) - 24 ders (Yarıyıl 1-6)
(1801, 18, N'ICM101', N'Temel Tasarım I', 6, 1, 1, 0),
(1802, 18, N'ICM103', N'Teknik Çizim ve Perspektif I', 6, 1, 1, 0),
(1803, 18, N'ICM105', N'İç Mimarlığa Giriş', 6, 1, 1, 0),
(1804, 18, N'ICM107', N'Tasarımda Görsel Anlatım', 6, 1, 1, 0),

(1805, 18, N'ICM102', N'Temel Tasarım II', 6, 2, 1, 0),
(1806, 18, N'ICM104', N'Teknik Çizim ve Perspektif II', 6, 2, 1, 0),
(1807, 18, N'ICM106', N'Sanat ve Tasarım Tarihi', 6, 2, 1, 0),
(1808, 18, N'ICM108', N'Model Yapımı ve Maket Teknikleri', 6, 2, 1, 0),

(1809, 18, N'ICM201', N'İç Mimari Tasarım Stüdyosu I', 6, 3, 1, 0),
(1810, 18, N'ICM203', N'İç Mekan Malzeme ve Teknolojileri I', 6, 3, 1, 0),
(1811, 18, N'ICM205', N'Ergonomi ve Antropometri', 6, 3, 1, 0),
(1812, 18, N'ICM207', N'Mobilya Tarihi ve Gelişimi', 6, 3, 1, 0),

(1813, 18, N'ICM202', N'İç Mimari Tasarım Stüdyosu II', 6, 4, 1, 0),
(1814, 18, N'ICM204', N'İç Mekan Malzeme ve Teknolojileri II', 6, 4, 1, 0),
(1815, 18, N'ICM206', N'Bilgisayar Destekli İç Mekan Çizimi', 6, 4, 1, 0),
(1816, 18, N'ICM208', N'İç Mekanda Renk ve Doku', 6, 4, 1, 0),

(1817, 18, N'ICM301', N'İç Mimari Tasarım Stüdyosu III', 8, 5, 1, 0),
(1818, 18, N'ICM303', N'Mobilya Tasarımı ve Detaylandırma I', 8, 5, 1, 0),
(1819, 18, N'ICM305', N'İç Mekanda Aydınlatma Tasarımı', 7, 5, 1, 0),
(1820, 18, N'ICM307', N'Fuar ve Sergi Mekanı Tasarımı', 7, 5, 0, 0),

(1821, 18, N'ICM302', N'İç Mimari Tasarım Stüdyosu IV', 8, 6, 1, 0),
(1822, 18, N'ICM304', N'Mobilya Tasarımı ve Detaylandırma II', 8, 6, 1, 0),
(1823, 18, N'ICM306', N'İç Mekanda Akustik ve İklimlendirme', 7, 6, 1, 0),
(1824, 18, N'ICM308', N'Tarihi Mekanlarda Yeniden İşlevlendirme', 7, 6, 0, 0);

-- Saniyelik Hızlı Teyit (Kümülatif toplam: 472 + 56 = 528 bekleniyor):
SELECT COUNT(*) AS ToplamKatalogDersSayisi FROM dbo.SeedDersKatalog;


/* ADIM 8..10 */

SET NOCOUNT ON;

INSERT INTO dbo.SeedDersKatalog (KatalogID, BolumID, DersKodu, DersAd, Kredi, ProgramYariyili, ZorunluMu, OrtakMi)
VALUES
-- BolumID 19: Bilgisayar Programcılığı (BPR) - 16 ders (Yarıyıl 1-4)
(1901, 19, N'BPR101', N'Programlama Temelleri', 6, 1, 1, 0),
(1902, 19, N'BPR103', N'Web Tasarımının Temelleri', 6, 1, 1, 0),
(1903, 19, N'BPR105', N'Bilişim Teknolojileri ve Donanım', 6, 1, 1, 0),
(1904, 19, N'BPR107', N'Matematik', 6, 1, 1, 0),

(1905, 19, N'BPR102', N'Nesne Tabanlı Programlama I', 6, 2, 1, 0),
(1906, 19, N'BPR104', N'Veritabanı Yönetim Sistemleri I', 6, 2, 1, 0),
(1907, 19, N'BPR106', N'Ağ Temelleri ve Yönlendirme', 6, 2, 1, 0),
(1908, 19, N'BPR108', N'İnternet Programcılığı I', 6, 2, 1, 0),

(1909, 19, N'BPR201', N'Nesne Tabanlı Programlama II', 6, 3, 1, 0),
(1910, 19, N'BPR203', N'Veritabanı Yönetim Sistemleri II', 6, 3, 1, 0),
(1911, 19, N'BPR205', N'İnternet Programcılığı II', 6, 3, 1, 0),
(1912, 19, N'BPR207', N'Görsel Programlama I', 6, 3, 1, 0),

(1913, 19, N'BPR202', N'Mobil Uygulama Geliştirme', 6, 4, 1, 0),
(1914, 19, N'BPR204', N'Görsel Programlama II', 6, 4, 1, 0),
(1915, 19, N'BPR206', N'Sistem Analizi ve Tasarımı', 6, 4, 1, 0),
(1916, 19, N'BPR208', N'Açık Kaynak Yazılım Geliştirme', 6, 4, 1, 0),

-- BolumID 20: İşletme Yönetimi (ISY) - 16 ders (Yarıyıl 1-4)
(2001, 20, N'ISY101', N'Genel İşletme', 6, 1, 1, 0),
(2002, 20, N'ISY103', N'Genel Muhasebe I', 6, 1, 1, 0),
(2003, 20, N'ISY105', N'Hukukun Temel Kavramları', 6, 1, 1, 0),
(2004, 20, N'ISY107', N'Mikroekonomi', 6, 1, 1, 0),

(2005, 20, N'ISY102', N'Yönetim ve Organizasyon', 6, 2, 1, 0),
(2006, 20, N'ISY104', N'Genel Muhasebe II', 6, 2, 1, 0),
(2007, 20, N'ISY106', N'Ticaret Hukuku', 6, 2, 1, 0),
(2008, 20, N'ISY108', N'Makroekonomi', 6, 2, 1, 0),

(2009, 20, N'ISY201', N'Pazarlama İlkeleri', 6, 3, 1, 0),
(2010, 20, N'ISY203', N'Finansal Yönetim', 6, 3, 1, 0),
(2011, 20, N'ISY205', N'Maliyet Muhasebesi', 6, 3, 1, 0),
(2012, 20, N'ISY207', N'İş ve Sosyal Güvenlik Hukuku', 6, 3, 1, 0),

(2013, 20, N'ISY202', N'İnsan Kaynakları Yönetimi', 6, 4, 1, 0),
(2014, 20, N'ISY204', N'Üretim Yönetimi', 6, 4, 1, 0),
(2015, 20, N'ISY206', N'Türk Vergi Sistemi', 6, 4, 1, 0),
(2016, 20, N'ISY208', N'Girişimcilik ve KOBİ Yönetimi', 6, 4, 1, 0);

-- Saniyelik Hızlı Teyit (Kümülatif toplam: 528 + 32 = 560 bekleniyor):
SELECT COUNT(*) AS ToplamKatalogDersSayisi FROM dbo.SeedDersKatalog;



/* ADIM 8..11 */

SET NOCOUNT ON;

INSERT INTO dbo.SeedDersKatalog (KatalogID, BolumID, DersKodu, DersAd, Kredi, ProgramYariyili, ZorunluMu, OrtakMi)
VALUES
-- BolumID 21: Elektrik (ELK) - 16 ders (Yarıyıl 1-4)
(2101, 21, N'ELK101', N'Doğru Akım Devre Analizi', 6, 1, 1, 0),
(2102, 21, N'ELK103', N'Temel Elektrik ve Ölçme Tekniği', 6, 1, 1, 0),
(2103, 21, N'ELK105', N'Temel Elektronik', 6, 1, 1, 0),
(2104, 21, N'ELK107', N'Teknik ve Mesleki Çizim', 6, 1, 1, 0),

(2105, 21, N'ELK102', N'Alternatif Akım Devre Analizi', 6, 2, 1, 0),
(2106, 21, N'ELK104', N'Tesisata Giriş ve Aydınlatma Projeleri', 6, 2, 1, 0),
(2107, 21, N'ELK106', N'Sayısal Elektronik', 6, 2, 1, 0),
(2108, 21, N'ELK108', N'Bilgisayar Destekli Çizim (CAD)', 6, 2, 1, 0),

(2109, 21, N'ELK201', N'Elektrik Makineleri ve Sürücüler I', 6, 3, 1, 0),
(2110, 21, N'ELK203', N'Programlanabilir Mantıksal Denetleyiciler (PLC)', 6, 3, 1, 0),
(2111, 21, N'ELK205', N'Elektrik Enerji İletim ve Dağıtımı', 6, 3, 1, 0),
(2112, 21, N'ELK207', N'Endüstriyel Otomasyon Sistemleri', 6, 3, 1, 0),

(2113, 21, N'ELK202', N'Elektrik Makineleri ve Sürücüler II', 6, 4, 1, 0),
(2114, 21, N'ELK204', N'Elektrik Tesislerinde Güvenlik ve Topraklama', 6, 4, 1, 0),
(2115, 21, N'ELK206', N'Sistem Analizi ve Tasarımı', 6, 4, 1, 0),
(2116, 21, N'ELK208', N'Özel Tesisat ve Arıza Arama Teknikleri', 6, 4, 1, 0),

-- BolumID 22: Tıbbi Dokümantasyon ve Sekreterlik (TIB) - 16 ders (Yarıyıl 1-4)
(2201, 22, N'TIB101', N'Tıbbi Terminoloji I', 6, 1, 1, 0),
(2202, 22, N'TIB103', N'Tıbbi Dokümantasyon I', 6, 1, 1, 0),
(2203, 22, N'TIB105', N'Büro Yönetimi ve İletişim Teknikleri', 6, 1, 1, 0),
(2204, 22, N'TIB107', N'Klavyeli Yazım Teknikleri I', 6, 1, 1, 0),

(2205, 22, N'TIB102', N'Tıbbi Terminoloji II', 6, 2, 1, 0),
(2206, 22, N'TIB104', N'Tıbbi Dokümantasyon II', 6, 2, 1, 0),
(2207, 22, N'TIB106', N'Hastalıklar Bilgisi', 6, 2, 1, 0),
(2208, 22, N'TIB108', N'Klavyeli Yazım Teknikleri II', 6, 2, 1, 0),

(2209, 22, N'TIB201', N'Sağlık Kurumları Yönetimi', 6, 3, 1, 0),
(2210, 22, N'TIB203', N'Sağlık Bilişim Sistemleri ve Otomasyon', 6, 3, 1, 0),
(2211, 22, N'TIB205', N'Halkla İlişkiler ve Hasta İletişimi', 6, 3, 1, 0),
(2212, 22, N'TIB207', N'Tıbbi Arşivleme ve Dosyalama Teknikleri', 6, 3, 1, 0),

(2213, 22, N'TIB202', N'Sağlık Hukuku ve Mevzuatı', 6, 4, 1, 0),
(2214, 22, N'TIB204', N'Sağlık Kurumlarında Kalite ve Akreditasyon', 6, 4, 1, 0),
(2215, 22, N'TIB206', N'Biyoistatistik ve Sağlık Kayıtları Analizi', 6, 4, 1, 0),
(2216, 22, N'TIB208', N'Mesleki Uygulama ve Staj', 6, 4, 1, 0);

-- Saniyelik Hızlı Teyit (Kümülatif toplam: 560 + 32 = 592 bekleniyor):
SELECT COUNT(*) AS ToplamKatalogDersSayisi FROM dbo.SeedDersKatalog;

/* ADIM 8..12 */

SET NOCOUNT ON;

INSERT INTO dbo.SeedDersKatalog (KatalogID, BolumID, DersKodu, DersAd, Kredi, ProgramYariyili, ZorunluMu, OrtakMi)
VALUES
(2301, 23, N'AIIT101', N'Atatürk İlkeleri ve İnkılap Tarihi I', 3, 1, 1, 1),
(2302, 23, N'TDL101',  N'Türk Dili I', 3, 1, 1, 1),
(2303, 23, N'AIIT102', N'Atatürk İlkeleri ve İnkılap Tarihi II', 3, 2, 1, 1),
(2304, 23, N'TDL102',  N'Türk Dili II', 3, 2, 1, 1),
(2305, 23, N'YDL201',  N'Yabancı Dil I (İngilizce)', 3, 3, 1, 1),
(2306, 23, N'BIL201',  N'Temel Bilgi Teknolojileri Kullanımı', 3, 3, 1, 1),
(2307, 23, N'YDL202',  N'Yabancı Dil II (İngilizce)', 3, 4, 1, 1),
(2308, 23, N'KRP202',  N'Kariyer Planlama ve Girişimcilik', 3, 4, 1, 1);

-- Adım 8 Bitişi Genel Katalog Doğrulaması:
SELECT COUNT(*) AS ToplamKatalog,
       SUM(CAST(OrtakMi AS INT)) AS OrtakDers,
       COUNT(DISTINCT DersKodu) AS TekilKod
FROM dbo.SeedDersKatalog;


/* ADIM 9 */

SET NOCOUNT ON;

SET IDENTITY_INSERT dbo.Dersler ON;

WITH Donemler AS (
    SELECT DonemID 
    FROM (VALUES (16), (17), (18), (19)) AS v(DonemID)
),
AcilacakDersler AS (
    SELECT
        d.DonemID,
        k.KatalogID,
        k.BolumID,
        k.DersKodu,
        k.DersAd,
        k.Kredi,
        k.ProgramYariyili,
        k.ZorunluMu,
        k.OrtakMi,
        CAST(CEILING(k.ProgramYariyili / 2.0) AS tinyint) AS Sinif,
        ROW_NUMBER() OVER (
            PARTITION BY d.DonemID 
            ORDER BY k.BolumID, k.ProgramYariyili, k.KatalogID
        ) AS DersSiraDonem,
        ROW_NUMBER() OVER (
            PARTITION BY k.BolumID, d.DonemID 
            ORDER BY k.KatalogID
        ) AS DersSiraBolum
    FROM dbo.SeedDersKatalog k
    CROSS JOIN Donemler d
    WHERE (d.DonemID % 2) = (k.ProgramYariyili % 2)
      AND (
        -- Köklü bölümler (12 bölüm - 4 sınıf tam açık)
        k.BolumID IN (1, 2, 3, 5, 6, 8, 9, 10, 12, 13, 15, 17)
        -- 2024 açılışlı bölümler (6 bölüm - 3 sınıf)
        OR (k.BolumID IN (4, 7, 11, 14, 16, 18) AND d.DonemID >= 14 + k.ProgramYariyili)
        -- 2025 açılışlı MYO bölümleri (4 bölüm - 2 sınıf)
        OR (k.BolumID IN (19, 20, 21, 22) AND d.DonemID >= 16 + k.ProgramYariyili)
        -- Ortak dersler (Yarıyıl 1-4)
        OR (k.BolumID = 23 AND k.ProgramYariyili BETWEEN 1 AND 4)
      )
),
AktifOgretmenler AS (
    SELECT
        OgretmenID,
        BolumID,
        ROW_NUMBER() OVER (PARTITION BY BolumID ORDER BY OgretmenID) AS HocaSira,
        COUNT(*) OVER (PARTITION BY BolumID) AS HocaSayisi
    FROM dbo.Ogretmenler
    WHERE AktifMi = 1 AND OgretmenID NOT IN (79, 80)
),
OgrenciSayisiBolum AS (
    SELECT BolumID, Sinif, COUNT(*) AS Sayi
    FROM dbo.Ogrenciler
    WHERE AktifMi = 1
    GROUP BY BolumID, Sinif
),
OgrenciSayisiGenel AS (
    SELECT Sinif, COUNT(*) AS Sayi
    FROM dbo.Ogrenciler
    WHERE AktifMi = 1
    GROUP BY Sinif
),
DersHazirlik AS (
    SELECT
        (ad.DonemID * 1000 + ad.DersSiraDonem) AS DersID,
        ad.DonemID,
        ad.BolumID,
        o.OgretmenID,
        ad.DersKodu,
        ad.DersAd,
        ad.Kredi,
        ad.Sinif,
        ad.ZorunluMu,
        ad.OrtakMi,
        CASE
            WHEN ad.BolumID = 23 THEN COALESCE(osg.Sayi, 0)
            ELSE COALESCE(osb.Sayi, 0)
        END AS BeklenenRaw
    FROM AcilacakDersler ad
    JOIN AktifOgretmenler o 
        ON o.BolumID = ad.BolumID 
       AND o.HocaSira = ((ad.DersSiraBolum - 1) % o.HocaSayisi) + 1
    LEFT JOIN OgrenciSayisiBolum osb 
        ON osb.BolumID = ad.BolumID AND osb.Sinif = ad.Sinif
    LEFT JOIN OgrenciSayisiGenel osg 
        ON osg.Sinif = ad.Sinif
),
DersFinal AS (
    SELECT
        dh.DersID,
        dh.DonemID,
        dh.BolumID,
        dh.OgretmenID,
        dh.DersKodu,
        dh.DersAd,
        dh.Kredi,
        CASE 
            WHEN dh.BeklenenRaw = 0 THEN 8 
            ELSE dh.BeklenenRaw 
        END AS Beklenen,
        dh.Sinif,
        dh.ZorunluMu,
        dh.OrtakMi
    FROM DersHazirlik dh
)
INSERT INTO dbo.Dersler (
    DersID, DonemID, BolumID, OgretmenID, DersKodu, DersAd,
    Kredi, Kontenjan, DoluKontenjan, Sinif, ZorunluMu, OrtakMi, AktifMi
)
SELECT
    df.DersID,
    df.DonemID,
    df.BolumID,
    df.OgretmenID,
    df.DersKodu,
    df.DersAd,
    df.Kredi,
    CAST(
        CASE 
            WHEN (
                CASE 
                    WHEN df.ZorunluMu = 1 THEN CEILING(df.Beklenen * 1.8) + (df.DersID % 7)
                    ELSE CEILING(df.Beklenen * 1.15) + (df.DersID % 4)
                END
            ) < 10 THEN 10
            ELSE (
                CASE 
                    WHEN df.ZorunluMu = 1 THEN CEILING(df.Beklenen * 1.8) + (df.DersID % 7)
                    ELSE CEILING(df.Beklenen * 1.15) + (df.DersID % 4)
                END
            )
        END AS smallint
    ) AS Kontenjan,
    0 AS DoluKontenjan,
    df.Sinif,
    df.ZorunluMu,
    df.OrtakMi,
    1 AS AktifMi
FROM DersFinal df
ORDER BY df.DersID;

SET IDENTITY_INSERT dbo.Dersler OFF;

-- Doğrulama Sorguları
SELECT DonemID, COUNT(*) AS DersSayisi 
FROM dbo.Dersler 
GROUP BY DonemID 
ORDER BY DonemID;

SELECT COUNT(*) AS ToplamDers FROM dbo.Dersler;

-- Hoca - Bölüm Uyum Kontrolü (Beklenen: 0)
SELECT COUNT(*) AS HocaBolumUyumsuzlukSayisi 
FROM dbo.Dersler d 
JOIN dbo.Ogretmenler o ON d.OgretmenID = o.OgretmenID 
WHERE d.BolumID <> o.BolumID;


/* ADIM 10 */

SET NOCOUNT ON;

-- ═════════════════════════════════════════════════════════════════════════════
-- BÖLÜM A: ÖĞRENCİ PROFİL TABLOSU (SeedOgrenciProfil)
-- ═════════════════════════════════════════════════════════════════════════════

IF OBJECT_ID('dbo.SeedOgrenciProfil', 'U') IS NOT NULL 
    DROP TABLE dbo.SeedOgrenciProfil;

CREATE TABLE dbo.SeedOgrenciProfil (
    OgrenciID int PRIMARY KEY,
    Profil tinyint NOT NULL,             -- 1=Çok başarılı ... 5=Riskli
    OrtalamaPuan decimal(5,2) NOT NULL,  -- ders başına beklenen ham not
    BasarisizYuzde tinyint NOT NULL
);

INSERT INTO dbo.SeedOgrenciProfil (OgrenciID, Profil, OrtalamaPuan, BasarisizYuzde)
SELECT 
    OgrenciID,
    CASE 
        WHEN (OgrenciID % 100) BETWEEN 0 AND 9   THEN 1
        WHEN (OgrenciID % 100) BETWEEN 10 AND 34 THEN 2
        WHEN (OgrenciID % 100) BETWEEN 35 AND 69 THEN 3
        WHEN (OgrenciID % 100) BETWEEN 70 AND 89 THEN 4
        ELSE 5
    END AS Profil,
    CASE 
        WHEN (OgrenciID % 100) BETWEEN 0 AND 9   THEN 88.00
        WHEN (OgrenciID % 100) BETWEEN 10 AND 34 THEN 79.00
        WHEN (OgrenciID % 100) BETWEEN 35 AND 69 THEN 69.00
        WHEN (OgrenciID % 100) BETWEEN 70 AND 89 THEN 59.00
        ELSE 48.00
    END AS OrtalamaPuan,
    CASE 
        WHEN (OgrenciID % 100) BETWEEN 0 AND 9   THEN 1
        WHEN (OgrenciID % 100) BETWEEN 10 AND 34 THEN 4
        WHEN (OgrenciID % 100) BETWEEN 35 AND 69 THEN 11
        WHEN (OgrenciID % 100) BETWEEN 70 AND 89 THEN 23
        ELSE 36
    END AS BasarisizYuzde
FROM dbo.Ogrenciler;

-- ═════════════════════════════════════════════════════════════════════════════
-- BÖLÜM B: DERS SAATLERİ VE DERSLİK ATAMASI (DersSaatleri)
-- ═════════════════════════════════════════════════════════════════════════════

DELETE FROM dbo.DersSaatleri;

-- 1. Atanmış ders saatlerini takip eden geçici tablo ve indeksleri
IF OBJECT_ID('tempdb..#Assigned') IS NOT NULL DROP TABLE #Assigned;
CREATE TABLE #Assigned (
    DersID int NOT NULL,
    DonemID smallint NOT NULL,
    BolumID tinyint NOT NULL,
    Sinif tinyint NOT NULL,
    OgretmenID int NOT NULL,
    Gun tinyint NOT NULL,
    BaslangicSaati time(0) NOT NULL,
    BitisSaati time(7) NOT NULL,
    Derslik varchar(20) NOT NULL,
    BlokNo tinyint NOT NULL
);

CREATE NONCLUSTERED INDEX IX_Assigned_K1 ON #Assigned (DonemID, BolumID, Sinif, Gun, BaslangicSaati);
CREATE NONCLUSTERED INDEX IX_Assigned_K2 ON #Assigned (DonemID, OgretmenID, Gun, BaslangicSaati);
CREATE NONCLUSTERED INDEX IX_Assigned_K3 ON #Assigned (DonemID, Derslik, Gun, BaslangicSaati);

-- 2. Ortak Dersler (BolumID = 23) için Rezerve Slot ve Sabit Amfi Atamaları
INSERT INTO #Assigned (DersID, DonemID, BolumID, Sinif, OgretmenID, Gun, BaslangicSaati, BitisSaati, Derslik, BlokNo)
SELECT 
    d.DersID,
    d.DonemID,
    d.BolumID,
    d.Sinif,
    d.OgretmenID,
    CASE 
        WHEN d.DersKodu IN ('AIIT101', 'AIIT102') THEN 5
        WHEN d.DersKodu IN ('YDL201', 'YDL202')   THEN 5
        WHEN d.DersKodu IN ('TDL101', 'TDL102')   THEN 4
        WHEN d.DersKodu IN ('BIL201', 'KRP202')   THEN 5
    END AS Gun,
    CASE 
        WHEN d.DersKodu IN ('AIIT101', 'AIIT102') THEN CAST('08:30:00' AS time(0))
        WHEN d.DersKodu IN ('YDL201', 'YDL202')   THEN CAST('11:30:00' AS time(0))
        WHEN d.DersKodu IN ('TDL101', 'TDL102')   THEN CAST('17:30:00' AS time(0))
        WHEN d.DersKodu IN ('BIL201', 'KRP202')   THEN CAST('14:30:00' AS time(0))
    END AS BaslangicSaati,
    CASE 
        WHEN d.DersKodu IN ('AIIT101', 'AIIT102') THEN CAST('11:20:00' AS time(7))
        WHEN d.DersKodu IN ('YDL201', 'YDL202')   THEN CAST('14:20:00' AS time(7))
        WHEN d.DersKodu IN ('TDL101', 'TDL102')   THEN CAST('20:20:00' AS time(7))
        WHEN d.DersKodu IN ('BIL201', 'KRP202')   THEN CAST('17:20:00' AS time(7))
    END AS BitisSaati,
    CASE 
        WHEN d.DersKodu IN ('AIIT101', 'AIIT102') THEN 'AMFI-1'
        WHEN d.DersKodu IN ('TDL101', 'TDL102')   THEN 'AMFI-2'
        WHEN d.DersKodu IN ('YDL201', 'YDL202')   THEN 'AMFI-3'
        WHEN d.DersKodu IN ('BIL201', 'KRP202')   THEN 'AMFI-4'
    END AS Derslik,
    1 AS BlokNo
FROM dbo.Dersler d
WHERE d.BolumID = 23;

-- 3. Bölüm Derslerinin Kullanabileceği 16 Slot (4 Rezerve slot hariç)
IF OBJECT_ID('tempdb..#Slots') IS NOT NULL DROP TABLE #Slots;
CREATE TABLE #Slots (
    SlotID tinyint PRIMARY KEY,
    Gun tinyint NOT NULL,
    BaslangicSaati time(0) NOT NULL,
    BitisSaati time(7) NOT NULL
);

INSERT INTO #Slots (SlotID, Gun, BaslangicSaati, BitisSaati)
VALUES
(1,  1, '08:30:00', '11:20:00'),
(2,  1, '11:30:00', '14:20:00'),
(3,  1, '14:30:00', '17:20:00'),
(4,  1, '17:30:00', '20:20:00'),
(5,  2, '08:30:00', '11:20:00'),
(6,  2, '11:30:00', '14:20:00'),
(7,  2, '14:30:00', '17:20:00'),
(8,  2, '17:30:00', '20:20:00'),
(9,  3, '08:30:00', '11:20:00'),
(10, 3, '11:30:00', '14:20:00'),
(11, 3, '14:30:00', '17:20:00'),
(12, 3, '17:30:00', '20:20:00'),
(13, 4, '08:30:00', '11:20:00'),
(14, 4, '11:30:00', '14:20:00'),
(15, 4, '14:30:00', '17:20:00'),
(16, 5, '17:30:00', '20:20:00');

-- 4. 1..40 Arası Derslik Oda Numarası Havuzu
IF OBJECT_ID('tempdb..#Rooms') IS NOT NULL DROP TABLE #Rooms;
CREATE TABLE #Rooms (RoomNum int PRIMARY KEY);
DECLARE @rn int = 1;
WHILE @rn <= 40
BEGIN
    INSERT INTO #Rooms (RoomNum) VALUES (@rn);
    SET @rn = @rn + 1;
END;

-- 5. İşlenecek Ders Blokları Kuyruğu
IF OBJECT_ID('tempdb..#Queue') IS NOT NULL DROP TABLE #Queue;
CREATE TABLE #Queue (
    QueueID int IDENTITY(1,1) PRIMARY KEY,
    DersID int NOT NULL,
    DonemID smallint NOT NULL,
    BolumID tinyint NOT NULL,
    Sinif tinyint NOT NULL,
    OgretmenID int NOT NULL,
    BlokNo tinyint NOT NULL,
    Onek varchar(5) NOT NULL
);

WITH RawCourses AS (
    SELECT 
        d.DersID,
        d.DonemID,
        d.BolumID,
        d.Sinif,
        d.OgretmenID,
        d.Kredi,
        d.ZorunluMu,
        CASE 
            WHEN d.BolumID IN (1, 2, 3, 4)     THEN 'A' -- MUH
            WHEN d.BolumID IN (5, 6, 7)        THEN 'B' -- FEF
            WHEN d.BolumID IN (8, 9, 10, 11)   THEN 'C' -- IIBF
            WHEN d.BolumID IN (12, 13, 14)     THEN 'D' -- SBF
            WHEN d.BolumID IN (15, 16)         THEN 'E' -- EGF
            WHEN d.BolumID IN (17, 18)         THEN 'F' -- MTF
            WHEN d.BolumID IN (19, 20, 21, 22) THEN 'G' -- UMYO
            ELSE 'Z'
        END AS Onek
    FROM dbo.Dersler d
    WHERE d.BolumID <> 23
),
Expanded AS (
    SELECT DersID, DonemID, BolumID, Sinif, OgretmenID, 1 AS BlokNo, Onek
    FROM RawCourses
    UNION ALL
    SELECT DersID, DonemID, BolumID, Sinif, OgretmenID, 2 AS BlokNo, Onek
    FROM RawCourses
    WHERE ZorunluMu = 1 AND Kredi >= 7
)
INSERT INTO #Queue (DersID, DonemID, BolumID, Sinif, OgretmenID, BlokNo, Onek)
SELECT DersID, DonemID, BolumID, Sinif, OgretmenID, BlokNo, Onek
FROM Expanded
ORDER BY DonemID, BolumID, Sinif, DersID, BlokNo;

-- 6. Greedy Deterministik Atama Döngüsü
DECLARE @CurrentQueueID int = 1;
DECLARE @MaxQueueID int = (SELECT MAX(QueueID) FROM #Queue);

DECLARE @vDersID int, @vDonemID smallint, @vBolumID tinyint, @vSinif tinyint;
DECLARE @vOgretmenID int, @vBlokNo tinyint, @vOnek varchar(5);
DECLARE @vBlock1Gun tinyint;
DECLARE @vSelectedGun tinyint;
DECLARE @vSelectedBaslangic time(0);
DECLARE @vSelectedBitis time(7);
DECLARE @vSelectedDerslik varchar(20);

WHILE @CurrentQueueID <= @MaxQueueID
BEGIN
    SELECT 
        @vDersID      = DersID,
        @vDonemID     = DonemID,
        @vBolumID     = BolumID,
        @vSinif       = Sinif,
        @vOgretmenID  = OgretmenID,
        @vBlokNo      = BlokNo,
        @vOnek        = Onek
    FROM #Queue
    WHERE QueueID = @CurrentQueueID;

    IF @vBlokNo = 2
        SELECT @vBlock1Gun = Gun FROM #Assigned WHERE DersID = @vDersID AND BlokNo = 1;
    ELSE
        SET @vBlock1Gun = NULL;

    -- K1, K2 ve Blok 2 ayrı gün koşulunu sağlayan ilk slotu seç
    SELECT TOP (1)
        @vSelectedGun       = sl.Gun,
        @vSelectedBaslangic = sl.BaslangicSaati,
        @vSelectedBitis     = sl.BitisSaati
    FROM #Slots sl
    WHERE NOT EXISTS (
        SELECT 1 FROM #Assigned a
        WHERE a.DonemID = @vDonemID 
          AND a.BolumID = @vBolumID 
          AND a.Sinif   = @vSinif
          AND a.Gun     = sl.Gun 
          AND a.BaslangicSaati = sl.BaslangicSaati
    )
    AND NOT EXISTS (
        SELECT 1 FROM #Assigned a
        WHERE a.DonemID     = @vDonemID 
          AND a.OgretmenID  = @vOgretmenID
          AND a.Gun         = sl.Gun 
          AND a.BaslangicSaati = sl.BaslangicSaati
    )
    AND (@vBlokNo = 1 OR sl.Gun <> @vBlock1Gun)
    ORDER BY sl.SlotID;

    -- K3 koşulunu sağlayan havuzdaki ilk odayı seç
    SELECT TOP (1)
        @vSelectedDerslik = @vOnek + '-' + CAST(100 + r.RoomNum AS varchar(10))
    FROM #Rooms r
    WHERE NOT EXISTS (
        SELECT 1 FROM #Assigned a
        WHERE a.DonemID        = @vDonemID
          AND a.Derslik        = @vOnek + '-' + CAST(100 + r.RoomNum AS varchar(10))
          AND a.Gun            = @vSelectedGun
          AND a.BaslangicSaati = @vSelectedBaslangic
    )
    ORDER BY r.RoomNum;

    INSERT INTO #Assigned (
        DersID, DonemID, BolumID, Sinif, OgretmenID, 
        Gun, BaslangicSaati, BitisSaati, Derslik, BlokNo
    )
    VALUES (
        @vDersID, @vDonemID, @vBolumID, @vSinif, @vOgretmenID, 
        @vSelectedGun, @vSelectedBaslangic, @vSelectedBitis, @vSelectedDerslik, @vBlokNo
    );

    SET @CurrentQueueID = @CurrentQueueID + 1;
END;

-- 7. dbo.DersSaatleri Tablosuna Kalıcı Yazma
INSERT INTO dbo.DersSaatleri (DersID, Gun, BaslangicSaati, BitisSaati, Derslik)
SELECT DersID, Gun, BaslangicSaati, BitisSaati, Derslik
FROM #Assigned
ORDER BY DonemID, DersID, BlokNo;

-- ═════════════════════════════════════════════════════════════════════════════
-- DOĞRULAMA SORGULARI
-- ═════════════════════════════════════════════════════════════════════════════

SELECT COUNT(*) AS ProfilSayisi FROM dbo.SeedOgrenciProfil;

SELECT COUNT(*) AS DersSaati FROM dbo.DersSaatleri;

-- Çakışma kontrolü (üçü de 0 dönmeli)
SELECT COUNT(*) AS CakismaK1 FROM (
    SELECT d.DonemID, d.BolumID, d.Sinif, s.Gun, s.BaslangicSaati
    FROM dbo.DersSaatleri s 
    JOIN dbo.Dersler d ON d.DersID = s.DersID
    GROUP BY d.DonemID, d.BolumID, d.Sinif, s.Gun, s.BaslangicSaati 
    HAVING COUNT(*) > 1
) x;

SELECT COUNT(*) AS CakismaK2 FROM (
    SELECT d.DonemID, d.OgretmenID, s.Gun, s.BaslangicSaati
    FROM dbo.DersSaatleri s 
    JOIN dbo.Dersler d ON d.DersID = s.DersID
    GROUP BY d.DonemID, d.OgretmenID, s.Gun, s.BaslangicSaati 
    HAVING COUNT(*) > 1
) x;

SELECT COUNT(*) AS CakismaK3 FROM (
    SELECT d.DonemID, s.Derslik, s.Gun, s.BaslangicSaati
    FROM dbo.DersSaatleri s 
    JOIN dbo.Dersler d ON d.DersID = s.DersID
    GROUP BY d.DonemID, s.Derslik, s.Gun, s.BaslangicSaati 
    HAVING COUNT(*) > 1
) x;

GO

/* ADIM 11 */



SET NOCOUNT ON;

-- 1. Sınav Tiplerini Oku ve Doğrula
DECLARE @Vize tinyint, @Final tinyint, @Odev tinyint, @Kisa tinyint, @Lab tinyint;

SELECT TOP 1 @Vize  = SinavTipiID FROM dbo.SinavTipleri WHERE SinavTipiAd LIKE N'%Vize%';
SELECT TOP 1 @Final = SinavTipiID FROM dbo.SinavTipleri WHERE SinavTipiAd LIKE N'%Final%';
SELECT TOP 1 @Odev  = SinavTipiID FROM dbo.SinavTipleri WHERE SinavTipiAd LIKE N'%Ödev%' OR SinavTipiAd LIKE N'%Odev%';
SELECT TOP 1 @Kisa  = SinavTipiID FROM dbo.SinavTipleri WHERE SinavTipiAd LIKE N'%Kısa%' OR SinavTipiAd LIKE N'%Quiz%';
SELECT TOP 1 @Lab   = SinavTipiID FROM dbo.SinavTipleri WHERE SinavTipiAd LIKE N'%Lab%' OR SinavTipiAd LIKE N'%Uygulama%';

IF @Vize IS NULL OR @Final IS NULL 
    RAISERROR('Zorunlu sinav tipleri (Vize / Final) bulunamadi!', 16, 1);

-- Yeniden çalıştırma güvenliği
DELETE FROM dbo.Sinavlar;

-- 2. Dersliklerin İlk Bloğunu ve Desen Kararlarını Hazırla
WITH IlkDerslikler AS (
    SELECT 
        DersID, 
        Derslik,
        ROW_NUMBER() OVER (PARTITION BY DersID ORDER BY Gun, BaslangicSaati) AS rn
    FROM dbo.DersSaatleri
),
DersDesen AS (
    SELECT 
        d.DersID,
        d.DonemID,
        d.Kredi,
        ilk.Derslik,
        dn.BaslangicTarihi,
        dn.BitisTarihi,
        CASE 
            WHEN d.Kredi >= 9 THEN 
                CASE WHEN @Lab IS NOT NULL THEN 4 ELSE 1 END
            WHEN (d.DersID % 100) BETWEEN 55 AND 79 THEN 
                CASE WHEN @Odev IS NOT NULL THEN 2 ELSE 1 END
            WHEN (d.DersID % 100) BETWEEN 80 AND 91 THEN 
                CASE WHEN @Kisa IS NOT NULL THEN 3 ELSE 1 END
            WHEN (d.DersID % 100) BETWEEN 92 AND 99 THEN 
                CASE WHEN @Lab IS NOT NULL THEN 4 ELSE 1 END
            ELSE 1
        END AS Desen
    FROM dbo.Dersler d
    JOIN dbo.Donemler dn ON dn.DonemID = d.DonemID
    LEFT JOIN IlkDerslikler ilk ON ilk.DersID = d.DersID AND ilk.rn = 1
)
INSERT INTO dbo.Sinavlar (
    DersID, SinavTipiID, AgirlikYuzdesi, Tarih, Derslik, AktifMi, OlusturmaTarihi
)
SELECT 
    dd.DersID,
    ex.SinavTipiID,
    ex.AgirlikYuzdesi,
    CASE 
        WHEN dd.DonemID = 19 THEN NULL
        WHEN ex.Rol = 'VIZE' THEN 
            DATEADD(
                hour, 
                CASE (dd.DersID % 3) WHEN 0 THEN 10 WHEN 1 THEN 13 ELSE 15 END,
                CAST(DATEADD(day, 56, dd.BaslangicTarihi) AS datetime)
            )
        WHEN ex.Rol = 'ARA' THEN 
            DATEADD(
                hour, 
                CASE (dd.DersID % 3) WHEN 0 THEN 11 WHEN 1 THEN 14 ELSE 16 END,
                CAST(DATEADD(day, 70, dd.BaslangicTarihi) AS datetime)
            )
        WHEN ex.Rol = 'FINAL' THEN 
            DATEADD(
                hour, 
                CASE (dd.DersID % 3) WHEN 0 THEN 10 WHEN 1 THEN 13 ELSE 15 END,
                CAST(DATEADD(day, -10, dd.BitisTarihi) AS datetime)
            )
    END AS Tarih,
    COALESCE(dd.Derslik, 'A-101') AS Derslik,
    1 AS AktifMi,
    DATEADD(
        second, 
        (dd.DersID * 73) % 28800, 
        DATEADD(hour, 9, CAST(DATEADD(day, 3, dd.BaslangicTarihi) AS datetime))
    ) AS OlusturmaTarihi
FROM DersDesen dd
CROSS APPLY (
    SELECT 
        @Vize AS SinavTipiID, 
        CASE dd.Desen WHEN 1 THEN 40 WHEN 2 THEN 30 WHEN 3 THEN 30 WHEN 4 THEN 25 END AS AgirlikYuzdesi,
        'VIZE' AS Rol
    UNION ALL
    SELECT 
        @Final AS SinavTipiID, 
        CASE dd.Desen WHEN 1 THEN 60 WHEN 2 THEN 50 WHEN 3 THEN 60 WHEN 4 THEN 50 END AS AgirlikYuzdesi,
        'FINAL' AS Rol
    UNION ALL
    SELECT 
        CASE dd.Desen WHEN 2 THEN @Odev WHEN 3 THEN @Kisa WHEN 4 THEN @Lab END AS SinavTipiID,
        CASE dd.Desen WHEN 2 THEN 20 WHEN 3 THEN 10 WHEN 4 THEN 25 END AS AgirlikYuzdesi,
        'ARA' AS Rol
    WHERE dd.Desen IN (2, 3, 4)
) ex
ORDER BY dd.DersID, ex.SinavTipiID;

-- 3. Doğrulama Sorguları
SELECT COUNT(*) AS Sinav FROM dbo.Sinavlar;

SELECT COUNT(*) AS AgirligiBozukDers FROM (
    SELECT DersID 
    FROM dbo.Sinavlar 
    WHERE AktifMi = 1
    GROUP BY DersID 
    HAVING SUM(AgirlikYuzdesi) <> 100
) x;


GO

/* ADIM 12 */


SET NOCOUNT ON;

DELETE FROM dbo.DersSecimleri;

DECLARE @D smallint = 16;

WHILE @D <= 18
BEGIN
    -- ═════════════════════════════════════════════════════════════════════════════
    -- 1. ÖĞRENCİ LİSTESİ VE YARIYIL (y) HESAPLAMA (Mezunlar Dahil)
    -- ═════════════════════════════════════════════════════════════════════════════
    IF OBJECT_ID('tempdb..#AktifOgrenciler') IS NOT NULL DROP TABLE #AktifOgrenciler;
    
    WITH OgrenciHam AS (
        SELECT 
            o.OgrenciID, 
            o.BolumID, 
            o.DanismanID, 
            o.KayitYili, 
            o.Sinif,
            p.BasarisizYuzde,
            (2 * (o.KayitYili - 2017) + 1) AS IlkDonem,
            CASE 
                WHEN o.BolumID IN (1,2,3,5,6,8,9,10,12,13,15,17) THEN 8
                WHEN o.BolumID IN (4,7,11,14,16,18) THEN 6
                ELSE 4 
            END AS MaxY,
            CASE WHEN (o.OgrenciID % 7 = 0 AND o.KayitYili <= 2021) THEN 10 ELSE 8 END AS Sure
        FROM dbo.Ogrenciler o
        JOIN dbo.SeedOgrenciProfil p ON p.OgrenciID = o.OgrenciID
        WHERE o.SilinmeTarihi IS NULL
    ),
    OgrenciDonemFiltre AS (
        SELECT 
            oh.*,
            (oh.IlkDonem + oh.Sure - 1) AS MezunDonem,
            (@D - oh.IlkDonem + 1) AS yRaw
        FROM OgrenciHam oh
        WHERE @D >= oh.IlkDonem
          AND (oh.Sinif <> 5 OR @D <= (oh.IlkDonem + oh.Sure - 1))
    ),
    OgrenciYariyilHesap AS (
        SELECT 
            odf.*,
            CASE 
                WHEN odf.yRaw > odf.MaxY THEN 
                    CASE 
                        WHEN (odf.MaxY % 2) = (@D % 2) THEN odf.MaxY 
                        ELSE odf.MaxY - 1 
                    END
                ELSE odf.yRaw 
            END AS Yariyil
        FROM OgrenciDonemFiltre odf
    )
    SELECT *
    INTO #AktifOgrenciler
    FROM OgrenciYariyilHesap
    WHERE Yariyil >= 1;

    -- ═════════════════════════════════════════════════════════════════════════════
    -- 2. NORMAL DERS LİSTESİ
    -- ═════════════════════════════════════════════════════════════════════════════
    IF OBJECT_ID('tempdb..#NormalDersler') IS NOT NULL DROP TABLE #NormalDersler;
    SELECT ao.OgrenciID, k.KatalogID, k.Kredi, k.ZorunluMu, k.OrtakMi
    INTO #NormalDersler
    FROM #AktifOgrenciler ao
    JOIN dbo.SeedDersKatalog k ON k.ProgramYariyili = ao.Yariyil
        AND (k.BolumID = ao.BolumID OR (k.BolumID = 23 AND k.ProgramYariyili <= 4));

    -- ═════════════════════════════════════════════════════════════════════════════
    -- 3. BORÇ (ALTTAN) DERS LİSTESİ
    -- ═════════════════════════════════════════════════════════════════════════════
    IF OBJECT_ID('tempdb..#AllFailed') IS NOT NULL DROP TABLE #AllFailed;
    
    SELECT 
        ao.OgrenciID, 
        ao.Yariyil,
        k.KatalogID, 
        k.Kredi, 
        k.ZorunluMu, 
        k.OrtakMi,
        ROW_NUMBER() OVER (PARTITION BY ao.OgrenciID ORDER BY k.ProgramYariyili ASC, k.KatalogID ASC) AS FailRank
    INTO #AllFailed
    FROM #AktifOgrenciler ao
    JOIN dbo.SeedDersKatalog k ON k.ProgramYariyili < ao.Yariyil
        AND (k.ProgramYariyili % 2) = (ao.Yariyil % 2)
        AND (k.BolumID = ao.BolumID OR (k.BolumID = 23 AND k.ProgramYariyili <= 4))
    WHERE (ABS(CHECKSUM(CAST(ao.OgrenciID AS varchar(20)) + '|' + CAST(k.KatalogID AS varchar(20)) + '|BASARI_V1')) % 100) < ao.BasarisizYuzde;

    IF OBJECT_ID('tempdb..#BorcDersler') IS NOT NULL DROP TABLE #BorcDersler;
    
    SELECT f.OgrenciID, f.KatalogID, f.Kredi, f.ZorunluMu, f.OrtakMi
    INTO #BorcDersler
    FROM #AllFailed f
    CROSS APPLY (
        SELECT CASE WHEN f.Yariyil <= 2 THEN 0 ELSE (((f.Yariyil - 1) / 2) - 1) * 2 END AS PastSlots
    ) calc
    WHERE f.FailRank > calc.PastSlots 
      AND f.FailRank <= calc.PastSlots + 2;

    -- ═════════════════════════════════════════════════════════════════════════════
    -- 4. YÜK DENGELEME (AKTS <= 30 GARANTİSİ)
    -- ═════════════════════════════════════════════════════════════════════════════
    IF OBJECT_ID('tempdb..#BorcOzet') IS NOT NULL DROP TABLE #BorcOzet;
    SELECT 
        OgrenciID, 
        COUNT(*) AS BorcSayisi, 
        SUM(Kredi) AS BorcKredi
    INTO #BorcOzet
    FROM #BorcDersler
    GROUP BY OgrenciID;

    IF OBJECT_ID('tempdb..#KeptNormal') IS NOT NULL DROP TABLE #KeptNormal;
    
    SELECT n.OgrenciID, n.KatalogID
    INTO #KeptNormal
    FROM (
        SELECT 
            nd.OgrenciID, 
            nd.KatalogID, 
            nd.Kredi,
            ROW_NUMBER() OVER (
                PARTITION BY nd.OgrenciID 
                ORDER BY nd.ZorunluMu DESC, nd.OrtakMi ASC, nd.Kredi ASC, nd.KatalogID ASC
            ) AS KeepRank,
            COUNT(*) OVER (PARTITION BY nd.OgrenciID) AS TotalNormal,
            SUM(nd.Kredi) OVER (
                PARTITION BY nd.OgrenciID 
                ORDER BY nd.ZorunluMu DESC, nd.OrtakMi ASC, nd.Kredi ASC, nd.KatalogID ASC 
                ROWS UNBOUNDED PRECEDING
            ) AS RunningKredi
        FROM #NormalDersler nd
    ) n
    LEFT JOIN #BorcOzet bo ON bo.OgrenciID = n.OgrenciID
    WHERE n.KeepRank <= (n.TotalNormal - ISNULL(bo.BorcSayisi, 0))
      AND (n.RunningKredi + ISNULL(bo.BorcKredi, 0)) <= 30;

    IF OBJECT_ID('tempdb..#FinalSecim') IS NOT NULL DROP TABLE #FinalSecim;
    SELECT OgrenciID, KatalogID INTO #FinalSecim FROM #KeptNormal
    UNION ALL
    SELECT OgrenciID, KatalogID FROM #BorcDersler;

    -- ═════════════════════════════════════════════════════════════════════════════
    -- 5. SEÇİM HASH'LERİ, TARİHLER VE KAYIT
    -- ═════════════════════════════════════════════════════════════════════════════
    DECLARE @SecimBaslangic datetime, @SecimBitis datetime;
    SELECT @SecimBaslangic = SecimBaslangicTarihi, @SecimBitis = SecimBitisTarihi 
    FROM dbo.Donemler WHERE DonemID = @D;

    IF OBJECT_ID('tempdb..#Hashes') IS NOT NULL DROP TABLE #Hashes;
    SELECT 
        fs.OgrenciID, 
        d.DersID, 
        ao.DanismanID,
        ABS(CHECKSUM(CAST(fs.OgrenciID AS varchar(20)) + '|' + CAST(d.DersID AS varchar(20)) + '|DURUM')) % 100 AS DurumHash,
        ABS(CHECKSUM(CAST(fs.OgrenciID AS varchar(20)) + '|' + CAST(d.DersID AS varchar(20)) + '|TARIH')) % 1000 AS TarihHash,
        ABS(CHECKSUM(CAST(fs.OgrenciID AS varchar(20)) + '|' + CAST(d.DersID AS varchar(20)) + '|RED')) % 4 AS RedHash,
        DATEADD(
            minute, 
            (ABS(CHECKSUM(CAST(fs.OgrenciID AS varchar(20)) + '|' + CAST(d.DersID AS varchar(20)) + '|TARIH')) % 1000) 
            % ISNULL(NULLIF(DATEDIFF(minute, @SecimBaslangic, @SecimBitis), 0), 1440), 
            @SecimBaslangic
        ) AS SecimTarihiBase
    INTO #Hashes
    FROM #FinalSecim fs
    JOIN dbo.SeedDersKatalog k ON k.KatalogID = fs.KatalogID
    JOIN dbo.Dersler d ON d.DersKodu = k.DersKodu AND d.DonemID = @D
    JOIN #AktifOgrenciler ao ON ao.OgrenciID = fs.OgrenciID;

    -- 5.1 ONAYLANAN (0-95) VE BEKLEYEN (99) KAYITLAR (11 Kolon = 11 Değer)
    INSERT INTO dbo.DersSecimleri (
        OgrenciID, DersID, DonemID, AktifMi, DurumID, SecimTarihi,
        OnaylayanKullaniciID, OnayTarihi, RedNedeni, BirakmaTarihi, BirakanKullaniciID
    )
    SELECT 
        OgrenciID, DersID, @D, 1,
        CASE WHEN DurumHash = 99 THEN 1 ELSE 2 END,
        SecimTarihiBase,
        CASE WHEN DurumHash = 99 THEN NULL ELSE 1000 + DanismanID END,
        CASE WHEN DurumHash = 99 THEN NULL ELSE DATEADD(day, (TarihHash % 5) + 1, SecimTarihiBase) END,
        NULL, NULL, NULL
    FROM #Hashes
    WHERE DurumHash NOT BETWEEN 96 AND 98;

    -- 5.2 RED SENARYOSU BÖLÜM 1: Reddedilen Kayıt (11 Kolon = 11 Değer)
    INSERT INTO dbo.DersSecimleri (
        OgrenciID, DersID, DonemID, AktifMi, DurumID, SecimTarihi,
        OnaylayanKullaniciID, OnayTarihi, RedNedeni, BirakmaTarihi, BirakanKullaniciID
    )
    SELECT 
        OgrenciID, DersID, @D, 0, 3, 
        SecimTarihiBase,
        1000 + DanismanID,
        DATEADD(day, 2, SecimTarihiBase),
        CASE RedHash 
            WHEN 0 THEN N'Kredi limiti aşıldığı için reddedildi.'
            WHEN 1 THEN N'Ön koşul dersi tamamlanmamış.'
            WHEN 2 THEN N'Ders programında saat çakışması tespit edildi.'
            WHEN 3 THEN N'Danışman görüşmesi yapılmadığı için reddedildi.'
        END,
        NULL, NULL
    FROM #Hashes
    WHERE DurumHash BETWEEN 96 AND 98;

    -- 5.3 RED SENARYOSU BÖLÜM 2: Düzeltilen ve Onaylanan Kayıt (11 Kolon = 11 Değer)
    INSERT INTO dbo.DersSecimleri (
        OgrenciID, DersID, DonemID, AktifMi, DurumID, SecimTarihi,
        OnaylayanKullaniciID, OnayTarihi, RedNedeni, BirakmaTarihi, BirakanKullaniciID
    )
    SELECT 
        OgrenciID, DersID, @D, 1, 2, 
        DATEADD(day, 3, SecimTarihiBase),
        1000 + DanismanID,
        DATEADD(day, 3 + (TarihHash % 3) + 1, SecimTarihiBase),
        NULL, NULL, NULL
    FROM #Hashes
    WHERE DurumHash BETWEEN 96 AND 98;

    -- ═════════════════════════════════════════════════════════════════════════════
    -- 6. GÜVENLİK DUVARI: 30 AKTS KONTROLÜ
    -- ═════════════════════════════════════════════════════════════════════════════
    IF EXISTS (
        SELECT ds.OgrenciID
        FROM dbo.DersSecimleri ds
        JOIN dbo.Dersler d ON d.DersID = ds.DersID
        WHERE ds.DonemID = @D AND ds.AktifMi = 1
        GROUP BY ds.OgrenciID
        HAVING SUM(d.Kredi) > 30
    )
    BEGIN
        RAISERROR('Kredi limiti aşıldı! 30 AKTS koruma kuralı ihlal edildi.', 16, 1);
        BREAK;
    END

    SET @D = @D + 1;
END;

-- Doğrulama Çıktısı:
SELECT 
    DonemID, 
    COUNT(*) AS Satir, 
    SUM(CAST(AktifMi AS INT)) AS Aktif
FROM dbo.DersSecimleri 
GROUP BY DonemID 
ORDER BY DonemID;


/* ADIM 13 */


SET NOCOUNT ON;

-- DonemID 19'a ait önceden girilmiş kayıt varsa temizle
DELETE FROM dbo.DersSecimleri WHERE DonemID = 19;

-- ═════════════════════════════════════════════════════════════════════════════
-- 1. AKTİF ÖĞRENCİ LİSTESİ VE DÖNEM 19 YARIYIL (y) HESAPLAMA (587 Öğrenci)
-- ═════════════════════════════════════════════════════════════════════════════
IF OBJECT_ID('tempdb..#AktifOgrenciler') IS NOT NULL DROP TABLE #AktifOgrenciler;

WITH OgrenciHam AS (
    SELECT 
        o.OgrenciID, 
        o.BolumID, 
        o.DanismanID, 
        o.KayitYili, 
        o.Sinif,
        p.BasarisizYuzde,
        (2 * (o.KayitYili - 2017) + 1) AS IlkDonem,
        CASE 
            WHEN o.BolumID IN (1,2,3,5,6,8,9,10,12,13,15,17) THEN 8
            WHEN o.BolumID IN (4,7,11,14,16,18) THEN 6
            ELSE 4 
        END AS MaxY
    FROM dbo.Ogrenciler o
    JOIN dbo.SeedOgrenciProfil p ON p.OgrenciID = o.OgrenciID
    WHERE o.Sinif BETWEEN 1 AND 4 
      AND o.AktifMi = 1
),
OgrenciYariyilHesap AS (
    SELECT 
        oh.*,
        (19 - oh.IlkDonem + 1) AS yRaw,
        CASE 
            WHEN (19 - oh.IlkDonem + 1) > oh.MaxY THEN 
                CASE 
                    WHEN (oh.MaxY % 2) = (19 % 2) THEN oh.MaxY 
                    ELSE oh.MaxY - 1 
                END
            ELSE (19 - oh.IlkDonem + 1)
        END AS Yariyil
    FROM OgrenciHam oh
)
SELECT *
INTO #AktifOgrenciler
FROM OgrenciYariyilHesap;

-- ═════════════════════════════════════════════════════════════════════════════
-- 2. NORMAL DERS LİSTESİ
-- ═════════════════════════════════════════════════════════════════════════════
IF OBJECT_ID('tempdb..#NormalDersler') IS NOT NULL DROP TABLE #NormalDersler;

SELECT ao.OgrenciID, k.KatalogID, k.Kredi, k.ZorunluMu, k.OrtakMi
INTO #NormalDersler
FROM #AktifOgrenciler ao
JOIN dbo.SeedDersKatalog k ON k.ProgramYariyili = ao.Yariyil
    AND (k.BolumID = ao.BolumID OR (k.BolumID = 23 AND k.ProgramYariyili <= 4));

-- ═════════════════════════════════════════════════════════════════════════════
-- 3. BORÇ (ALTTAN) DERS LİSTESİ
-- ═════════════════════════════════════════════════════════════════════════════
IF OBJECT_ID('tempdb..#AllFailed') IS NOT NULL DROP TABLE #AllFailed;

SELECT 
    ao.OgrenciID, 
    ao.Yariyil,
    k.KatalogID, 
    k.Kredi, 
    k.ZorunluMu, 
    k.OrtakMi,
    ROW_NUMBER() OVER (PARTITION BY ao.OgrenciID ORDER BY k.ProgramYariyili ASC, k.KatalogID ASC) AS FailRank
INTO #AllFailed
FROM #AktifOgrenciler ao
JOIN dbo.SeedDersKatalog k ON k.ProgramYariyili < ao.Yariyil
    AND (k.ProgramYariyili % 2) = (ao.Yariyil % 2)
    AND (k.BolumID = ao.BolumID OR (k.BolumID = 23 AND k.ProgramYariyili <= 4))
WHERE (ABS(CHECKSUM(CAST(ao.OgrenciID AS varchar(20)) + '|' + CAST(k.KatalogID AS varchar(20)) + '|BASARI_V1')) % 100) < ao.BasarisizYuzde;

IF OBJECT_ID('tempdb..#BorcDersler') IS NOT NULL DROP TABLE #BorcDersler;

SELECT f.OgrenciID, f.KatalogID, f.Kredi, f.ZorunluMu, f.OrtakMi
INTO #BorcDersler
FROM #AllFailed f
CROSS APPLY (
    SELECT CASE WHEN f.Yariyil <= 2 THEN 0 ELSE (((f.Yariyil - 1) / 2) - 1) * 2 END AS PastSlots
) calc
WHERE f.FailRank > calc.PastSlots 
  AND f.FailRank <= calc.PastSlots + 2;

-- ═════════════════════════════════════════════════════════════════════════════
-- 4. YÜK DENGELEME (AKTS <= 30 GARANTİSİ)
-- ═════════════════════════════════════════════════════════════════════════════
IF OBJECT_ID('tempdb..#BorcOzet') IS NOT NULL DROP TABLE #BorcOzet;

SELECT 
    OgrenciID, 
    COUNT(*) AS BorcSayisi, 
    SUM(Kredi) AS BorcKredi
INTO #BorcOzet
FROM #BorcDersler
GROUP BY OgrenciID;

IF OBJECT_ID('tempdb..#KeptNormal') IS NOT NULL DROP TABLE #KeptNormal;

SELECT n.OgrenciID, n.KatalogID
INTO #KeptNormal
FROM (
    SELECT 
        nd.OgrenciID, 
        nd.KatalogID, 
        nd.Kredi,
        ROW_NUMBER() OVER (
            PARTITION BY nd.OgrenciID 
            ORDER BY nd.ZorunluMu DESC, nd.OrtakMi ASC, nd.Kredi ASC, nd.KatalogID ASC
        ) AS KeepRank,
        COUNT(*) OVER (PARTITION BY nd.OgrenciID) AS TotalNormal,
        SUM(nd.Kredi) OVER (
            PARTITION BY nd.OgrenciID 
            ORDER BY nd.ZorunluMu DESC, nd.OrtakMi ASC, nd.Kredi ASC, nd.KatalogID ASC 
            ROWS UNBOUNDED PRECEDING
        ) AS RunningKredi
    FROM #NormalDersler nd
) n
LEFT JOIN #BorcOzet bo ON bo.OgrenciID = n.OgrenciID
WHERE n.KeepRank <= (n.TotalNormal - ISNULL(bo.BorcSayisi, 0))
  AND (n.RunningKredi + ISNULL(bo.BorcKredi, 0)) <= 30;

IF OBJECT_ID('tempdb..#FinalSecim') IS NOT NULL DROP TABLE #FinalSecim;

SELECT OgrenciID, KatalogID INTO #FinalSecim FROM #KeptNormal
UNION ALL
SELECT OgrenciID, KatalogID FROM #BorcDersler;

-- ═════════════════════════════════════════════════════════════════════════════
-- 5. HASH'LER VE TARİH DAĞILIMLARI (2026-08-24 İLE 2026-09-02 ARASI)
-- ═════════════════════════════════════════════════════════════════════════════
IF OBJECT_ID('tempdb..#Hashes') IS NOT NULL DROP TABLE #Hashes;

SELECT 
    fs.OgrenciID, 
    d.DersID, 
    ao.DanismanID,
    ABS(CHECKSUM(CAST(fs.OgrenciID AS varchar(20)) + '|' + CAST(d.DersID AS varchar(20)) + '|DURUM19')) % 100 AS DurumHash,
    ABS(CHECKSUM(CAST(fs.OgrenciID AS varchar(20)) + '|' + CAST(d.DersID AS varchar(20)) + '|TARIH19')) % 100000 AS TarihHash,
    ABS(CHECKSUM(CAST(fs.OgrenciID AS varchar(20)) + '|' + CAST(d.DersID AS varchar(20)) + '|RED19')) % 4 AS RedHash
INTO #Hashes
FROM #FinalSecim fs
JOIN dbo.SeedDersKatalog k ON k.KatalogID = fs.KatalogID
JOIN dbo.Dersler d ON d.DersKodu = k.DersKodu AND d.DonemID = 19
JOIN #AktifOgrenciler ao ON ao.OgrenciID = fs.OgrenciID;

-- 5.1 ONAYLANDI (0-54) — DurumID = 2, AktifMi = 1
INSERT INTO dbo.DersSecimleri (
    OgrenciID, DersID, DonemID, AktifMi, DurumID, SecimTarihi,
    OnaylayanKullaniciID, OnayTarihi, RedNedeni, BirakmaTarihi, BirakanKullaniciID
)
SELECT 
    h.OgrenciID, 
    h.DersID, 
    19, 
    1, 
    2,
    calc.SecimTarihi,
    1000 + h.DanismanID,
    DATEADD(hour, 8 + (h.TarihHash % 9), DATEADD(day, (h.TarihHash % 4) + 1, calc.SecimTarihi)),
    NULL, 
    NULL, 
    NULL
FROM #Hashes h
CROSS APPLY (
    -- 24 Ağustos 09:00 - 28 Ağustos 18:00 arası (Onaylar 2 Eylül'ü asla aşmaz)
    SELECT DATEADD(minute, h.TarihHash % 6300, CAST('2026-08-24 09:00:00' AS datetime)) AS SecimTarihi
) calc
WHERE h.DurumHash BETWEEN 0 AND 54;

-- 5.2 BEKLİYOR (55-89) — DurumID = 1, AktifMi = 1
INSERT INTO dbo.DersSecimleri (
    OgrenciID, DersID, DonemID, AktifMi, DurumID, SecimTarihi,
    OnaylayanKullaniciID, OnayTarihi, RedNedeni, BirakmaTarihi, BirakanKullaniciID
)
SELECT 
    h.OgrenciID, 
    h.DersID, 
    19, 
    1, 
    1,
    DATEADD(minute, h.TarihHash % 13500, CAST('2026-08-24 09:00:00' AS datetime)),
    NULL, 
    NULL, 
    NULL, 
    NULL, 
    NULL
FROM #Hashes h
WHERE h.DurumHash BETWEEN 55 AND 89;

-- 5.3 RED SENARYOSU BÖLÜM 1 (90-96) — İlk Reddedilen Kayıt (DurumID = 3, AktifMi = 0)
INSERT INTO dbo.DersSecimleri (
    OgrenciID, DersID, DonemID, AktifMi, DurumID, SecimTarihi,
    OnaylayanKullaniciID, OnayTarihi, RedNedeni, BirakmaTarihi, BirakanKullaniciID
)
SELECT 
    h.OgrenciID, 
    h.DersID, 
    19, 
    0, 
    3,
    calc.SecimTarihi,
    1000 + h.DanismanID,
    DATEADD(day, 2, calc.SecimTarihi),
    CASE h.RedHash 
        WHEN 0 THEN N'Kredi limiti aşıldığı için reddedildi.'
        WHEN 1 THEN N'Ön koşul dersi tamamlanmamış.'
        WHEN 2 THEN N'Ders programında saat çakışması tespit edildi.'
        WHEN 3 THEN N'Danışman görüşmesi yapılmadığı için reddedildi.'
    END,
    NULL, 
    NULL
FROM #Hashes h
CROSS APPLY (
    SELECT DATEADD(minute, h.TarihHash % 3600, CAST('2026-08-24 09:00:00' AS datetime)) AS SecimTarihi
) calc
WHERE h.DurumHash BETWEEN 90 AND 96;

-- 5.4 RED SENARYOSU BÖLÜM 2 (90-96) — Düzeltilen ve Onaylanan Kayıt (DurumID = 2, AktifMi = 1)
INSERT INTO dbo.DersSecimleri (
    OgrenciID, DersID, DonemID, AktifMi, DurumID, SecimTarihi,
    OnaylayanKullaniciID, OnayTarihi, RedNedeni, BirakmaTarihi, BirakanKullaniciID
)
SELECT 
    h.OgrenciID, 
    h.DersID, 
    19, 
    1, 
    2,
    DATEADD(day, 3, calc.SecimTarihi), -- İlk red tarihinden 1 gün sonra
    1000 + h.DanismanID,
    DATEADD(hour, 8 + (h.TarihHash % 8), DATEADD(day, 3 + (h.TarihHash % 3) + 1, calc.SecimTarihi)),
    NULL, 
    NULL, 
    NULL
FROM #Hashes h
CROSS APPLY (
    SELECT DATEADD(minute, h.TarihHash % 3600, CAST('2026-08-24 09:00:00' AS datetime)) AS SecimTarihi
) calc
WHERE h.DurumHash BETWEEN 90 AND 96;

-- 5.5 BIRAKILMIŞ DERS (97-99) — Tek Satır (DurumID = 2, AktifMi = 0)
INSERT INTO dbo.DersSecimleri (
    OgrenciID, DersID, DonemID, AktifMi, DurumID, SecimTarihi,
    OnaylayanKullaniciID, OnayTarihi, RedNedeni, BirakmaTarihi, BirakanKullaniciID
)
SELECT 
    h.OgrenciID, 
    h.DersID, 
    19, 
    0, 
    2,
    calc.SecimTarihi,
    1000 + h.DanismanID,
    calc.OnayTarihi,
    NULL,
    DATEADD(hour, 9 + (h.TarihHash % 8), DATEADD(day, (h.TarihHash % 4) + 2, calc.OnayTarihi)),
    2000 + h.OgrenciID
FROM #Hashes h
CROSS APPLY (
    SELECT DATEADD(minute, h.TarihHash % 2160, CAST('2026-08-24 09:00:00' AS datetime)) AS SecimTarihi
) st
CROSS APPLY (
    SELECT st.SecimTarihi, DATEADD(hour, 8 + (h.TarihHash % 8), DATEADD(day, (h.TarihHash % 2) + 1, st.SecimTarihi)) AS OnayTarihi
) calc
WHERE h.DurumHash BETWEEN 97 AND 99;

-- ═════════════════════════════════════════════════════════════════════════════
-- 6. GÜVENLİK VE TUTARLILIK KONTROLLERİ
-- ═════════════════════════════════════════════════════════════════════════════
IF EXISTS (
    SELECT ds.OgrenciID
    FROM dbo.DersSecimleri ds
    JOIN dbo.Dersler d ON d.DersID = ds.DersID
    WHERE ds.DonemID = 19 AND ds.AktifMi = 1
    GROUP BY ds.OgrenciID
    HAVING SUM(d.Kredi) > 30
)
BEGIN
    RAISERROR('Kredi limiti aşıldı! DonemID 19 için 30 AKTS koruma kuralı ihlal edildi.', 16, 1);
END;

-- ═════════════════════════════════════════════════════════════════════════════
-- DOĞRULAMA SORGULARI
-- ═════════════════════════════════════════════════════════════════════════════

SELECT DurumID, COUNT(*) AS Adet 
FROM dbo.DersSecimleri 
WHERE DonemID = 19 
GROUP BY DurumID 
ORDER BY DurumID;

SELECT COUNT(DISTINCT OgrenciID) AS SecimYapanOgrenci 
FROM dbo.DersSecimleri 
WHERE DonemID = 19; -- Beklenen: 587

SELECT 
    COUNT(*) AS ToplamSatir, 
    SUM(CAST(AktifMi AS INT)) AS AktifSatir 
FROM dbo.DersSecimleri 
WHERE DonemID = 19;

-- Tarih Güvenlik Kontrolü (İleri tarih yazılmadığının teyidi):
SELECT 
    MIN(SecimTarihi) AS IlkSecim,
    MAX(SecimTarihi) AS SonSecim,
    MAX(OnayTarihi) AS SonOnay,
    MAX(BirakmaTarihi) AS SonBirakma
FROM dbo.DersSecimleri 
WHERE DonemID = 19;

GO

/* ADIM 14 */

SET NOCOUNT ON;

-- Yeniden çalıştırma güvenliği (D16, D17, D18 notlarını temizle)
DELETE n
FROM dbo.Notlar n
JOIN dbo.DersSecimleri ds ON ds.SecimID = n.SecimID
WHERE ds.DonemID IN (16, 17, 18);

-- ═════════════════════════════════════════════════════════════════════════════
-- 1. SINAV TİPLERİ VE DERS BİLEŞENLERİ HARİTASI
-- ═════════════════════════════════════════════════════════════════════════════
DECLARE @Vize tinyint, @Final tinyint;
SELECT TOP 1 @Vize  = SinavTipiID FROM dbo.SinavTipleri WHERE SinavTipiAd LIKE N'%Vize%';
SELECT TOP 1 @Final = SinavTipiID FROM dbo.SinavTipleri WHERE SinavTipiAd LIKE N'%Final%';

IF @Vize IS NULL OR @Final IS NULL 
    RAISERROR('Zorunlu sinav tipleri (Vize / Final) bulunamadi!', 16, 1);

IF OBJECT_ID('tempdb..#DersSinavlar') IS NOT NULL DROP TABLE #DersSinavlar;

SELECT 
    DersID,
    MAX(CASE WHEN SinavTipiID = @Vize THEN SinavID END) AS VizeSinavID,
    MAX(CASE WHEN SinavTipiID = @Vize THEN AgirlikYuzdesi END) AS VizeAgirlik,
    MAX(CASE WHEN SinavTipiID = @Vize THEN Tarih END) AS VizeTarih,
    
    MAX(CASE WHEN SinavTipiID = @Final THEN SinavID END) AS FinalSinavID,
    MAX(CASE WHEN SinavTipiID = @Final THEN AgirlikYuzdesi END) AS FinalAgirlik,
    MAX(CASE WHEN SinavTipiID = @Final THEN Tarih END) AS FinalTarih,
    
    MAX(CASE WHEN SinavTipiID NOT IN (@Vize, @Final) THEN SinavID END) AS AraSinavID,
    MAX(CASE WHEN SinavTipiID NOT IN (@Vize, @Final) THEN AgirlikYuzdesi END) AS AraAgirlik,
    MAX(CASE WHEN SinavTipiID NOT IN (@Vize, @Final) THEN Tarih END) AS AraTarih
INTO #DersSinavlar
FROM dbo.Sinavlar
WHERE AktifMi = 1
GROUP BY DersID;

-- ═════════════════════════════════════════════════════════════════════════════
-- 2. DÖNEM 16, 17, 18 SEÇİMLERİ VE HEDEF HAM NOTLARIN BELİRLENMESİ
-- ═════════════════════════════════════════════════════════════════════════════
IF OBJECT_ID('tempdb..#SecimHedef') IS NOT NULL DROP TABLE #SecimHedef;

SELECT 
    ds.SecimID,
    ds.OgrenciID,
    ds.DersID,
    ds.DonemID,
    d.OgretmenID,
    d.DersKodu,
    d.ZorunluMu,
    k.KatalogID,
    p.OrtalamaPuan,
    p.BasarisizYuzde,
    sin.VizeSinavID, sin.VizeAgirlik, sin.VizeTarih,
    sin.AraSinavID,  ISNULL(sin.AraAgirlik, 0) AS AraAgirlik, sin.AraTarih,
    sin.FinalSinavID, sin.FinalAgirlik, sin.FinalTarih,
    ABS(CHECKSUM(CAST(ds.SecimID AS varchar(20)) + '|' + CAST(ds.DersID AS varchar(20)) + '|OZEL')) % 100 AS OzelHash,
    CASE 
        WHEN (ABS(CHECKSUM(CAST(ds.OgrenciID AS varchar(20)) + '|' + CAST(k.KatalogID AS varchar(20)) + '|BASARI_V1')) % 100) < p.BasarisizYuzde 
        THEN 1 ELSE 0 
    END AS BasarisizMu
INTO #SecimHedef
FROM dbo.DersSecimleri ds
JOIN dbo.Dersler d ON d.DersID = ds.DersID
JOIN dbo.SeedDersKatalog k ON k.DersKodu = d.DersKodu
JOIN dbo.SeedOgrenciProfil p ON p.OgrenciID = ds.OgrenciID
JOIN #DersSinavlar sin ON sin.DersID = ds.DersID
WHERE ds.DonemID IN (16, 17, 18)
  AND ds.AktifMi = 1
  AND ds.DurumID = 2;

-- Muafiyet kuralı: s = 8 ve DersKodu YDL ile başlıyorsa hiç Not satırı üretilmez
DELETE FROM #SecimHedef 
WHERE OzelHash = 8 AND DersKodu LIKE 'YDL%';

IF OBJECT_ID('tempdb..#SecimPuanlar') IS NOT NULL DROP TABLE #SecimPuanlar;

SELECT 
    sh.*,
    calc.Hedef,
    calc.IsGirmedi
INTO #SecimPuanlar
FROM #SecimHedef sh
CROSS APPLY (
    SELECT 
        CASE 
            -- Devamsız (%2)
            WHEN sh.OzelHash BETWEEN 6 AND 7 THEN 
                CAST(10.00 + (ABS(CHECKSUM(CAST(sh.SecimID AS varchar(20)) + '|' + CAST(sh.DersID AS varchar(20)) + '|DEVAM')) % 21) AS decimal(5,2))
            -- Başarısız (Fail: 22..48)
            WHEN sh.BasarisizMu = 1 THEN 
                CAST(22.00 + (ABS(CHECKSUM(CAST(sh.SecimID AS varchar(20)) + '|' + CAST(sh.DersID AS varchar(20)) + '|FAIL')) % 27) AS decimal(5,2))
            -- Başarılı (Pass: 52..98)
            ELSE 
                CAST(
                    CASE 
                        WHEN (sh.OrtalamaPuan + ((ABS(CHECKSUM(CAST(sh.SecimID AS varchar(20)) + '|' + CAST(sh.DersID AS varchar(20)) + '|SAPMA')) % 100) - 50) * 0.30 + CASE WHEN sh.ZorunluMu = 1 THEN -2.00 ELSE 3.00 END) < 52.00 THEN 52.00
                        WHEN (sh.OrtalamaPuan + ((ABS(CHECKSUM(CAST(sh.SecimID AS varchar(20)) + '|' + CAST(sh.DersID AS varchar(20)) + '|SAPMA')) % 100) - 50) * 0.30 + CASE WHEN sh.ZorunluMu = 1 THEN -2.00 ELSE 3.00 END) > 98.00 THEN 98.00
                        ELSE (sh.OrtalamaPuan + ((ABS(CHECKSUM(CAST(sh.SecimID AS varchar(20)) + '|' + CAST(sh.DersID AS varchar(20)) + '|SAPMA')) % 100) - 50) * 0.30 + CASE WHEN sh.ZorunluMu = 1 THEN -2.00 ELSE 3.00 END)
                    END AS decimal(5,2)
                )
        END AS Hedef,
        CASE WHEN sh.OzelHash BETWEEN 0 AND 5 THEN 1 ELSE 0 END AS IsGirmedi
) calc;

-- ═════════════════════════════════════════════════════════════════════════════
-- 3. BİLEŞEN PUANLARININ HESAPLANMASI VE DOĞRULUK KONTROLÜ
-- ═════════════════════════════════════════════════════════════════════════════
IF OBJECT_ID('tempdb..#BilesenSonuc') IS NOT NULL DROP TABLE #BilesenSonuc;

SELECT 
    sp.SecimID,
    sp.DersID,
    sp.DonemID,
    sp.OgretmenID,
    sp.VizeSinavID,
    sp.VizeTarih,
    sp.AraSinavID,
    sp.AraTarih,
    sp.FinalSinavID,
    sp.FinalTarih,
    sp.IsGirmedi,
    CAST(ROUND(fin.FinalVize, 2) AS decimal(5,2)) AS VizePuan,
    CASE 
        WHEN sp.AraSinavID IS NOT NULL THEN CAST(ROUND(fin.FinalAra, 2) AS decimal(5,2)) 
        ELSE NULL 
    END AS AraPuan,
    CASE 
        WHEN sp.IsGirmedi = 1 THEN NULL 
        ELSE CAST(ROUND(fin.FinalFinal, 2) AS decimal(5,2)) 
    END AS FinalPuan
INTO #BilesenSonuc
FROM #SecimPuanlar sp
CROSS APPLY (
    SELECT 
        CASE 
            WHEN (sp.Hedef + ((ABS(CHECKSUM(CAST(sp.SecimID AS varchar(20)) + '|V')) % 21) - 10)) < 0 THEN 0.00
            WHEN (sp.Hedef + ((ABS(CHECKSUM(CAST(sp.SecimID AS varchar(20)) + '|V')) % 21) - 10)) > 100 THEN 100.00
            ELSE (sp.Hedef + ((ABS(CHECKSUM(CAST(sp.SecimID AS varchar(20)) + '|V')) % 21) - 10))
        END AS RawVize,
        CASE 
            WHEN sp.AraSinavID IS NULL THEN 0.00
            WHEN (sp.Hedef + ((ABS(CHECKSUM(CAST(sp.SecimID AS varchar(20)) + '|A')) % 25) - 8)) < 0 THEN 0.00
            WHEN (sp.Hedef + ((ABS(CHECKSUM(CAST(sp.SecimID AS varchar(20)) + '|A')) % 25) - 8)) > 100 THEN 100.00
            ELSE (sp.Hedef + ((ABS(CHECKSUM(CAST(sp.SecimID AS varchar(20)) + '|A')) % 25) - 8))
        END AS RawAra
) raw_comp
CROSS APPLY (
    SELECT (sp.Hedef * 100.0 - raw_comp.RawVize * sp.VizeAgirlik - raw_comp.RawAra * sp.AraAgirlik) / sp.FinalAgirlik AS RawFinal
) raw_final
CROSS APPLY (
    -- Sonuç 0-100 dışına çıkarsa Vize ve Ara değerleri hedefe kilitlenir
    SELECT 
        CASE WHEN raw_final.RawFinal BETWEEN 0.00 AND 100.00 THEN raw_comp.RawVize ELSE sp.Hedef END AS FinalVize,
        CASE WHEN raw_final.RawFinal BETWEEN 0.00 AND 100.00 THEN raw_comp.RawAra ELSE sp.Hedef END AS FinalAra,
        CASE WHEN raw_final.RawFinal BETWEEN 0.00 AND 100.00 THEN raw_final.RawFinal ELSE sp.Hedef END AS FinalFinal
) fin;

-- ═════════════════════════════════════════════════════════════════════════════
-- 4. dbo.Notlar TABLOSUNA YAZMA (D18 Mühürsüz Ders İstisnası Dahil)
-- ═════════════════════════════════════════════════════════════════════════════
INSERT INTO dbo.Notlar (
    SecimID, SinavID, Puan, GirenKullaniciID, GirilmeTarihi, GuncellemeTarihi, AktifMi
)
SELECT 
    bs.SecimID,
    comp.SinavID,
    comp.Puan,
    1000 + bs.OgretmenID AS GirenKullaniciID,
    calc_date.GirilmeTarihi,
    CASE 
        WHEN (ABS(CHECKSUM(CAST(bs.SecimID AS varchar(20)) + '|' + CAST(comp.SinavID AS varchar(20)) + '|GUNC_CHECK')) % 100) < 8 
        THEN DATEADD(day, 1 + (ABS(CHECKSUM(CAST(bs.SecimID AS varchar(20)) + '|' + CAST(comp.SinavID AS varchar(20)) + '|GUNC_DAY')) % 4), calc_date.GirilmeTarihi)
        ELSE NULL 
    END AS GuncellemeTarihi,
    1 AS AktifMi
FROM #BilesenSonuc bs
CROSS APPLY (
    SELECT bs.VizeSinavID AS SinavID, bs.VizeTarih AS SinavTarih, bs.VizePuan AS Puan, 'VIZE' AS Rol
    UNION ALL
    SELECT bs.AraSinavID, bs.AraTarih, bs.AraPuan, 'ARA'
    WHERE bs.AraSinavID IS NOT NULL
    UNION ALL
    SELECT bs.FinalSinavID, bs.FinalTarih, bs.FinalPuan, 'FINAL'
) comp
CROSS APPLY (
    SELECT DATEADD(
        minute,
        (ABS(CHECKSUM(CAST(bs.SecimID AS varchar(20)) + '|' + CAST(comp.SinavID AS varchar(20)) + '|MIN')) % 480),
        DATEADD(day, 3 + (ABS(CHECKSUM(CAST(bs.SecimID AS varchar(20)) + '|' + CAST(comp.SinavID AS varchar(20)) + '|GIRILME')) % 10), comp.SinavTarih)
    ) AS GirilmeTarihi
) calc_date
-- D18'de DersID % 13 = 0 olan mühürsüz derslerin sadece Vizesi girilir, Final ve Ara elenir
WHERE NOT (bs.DonemID = 18 AND (bs.DersID % 13 = 0) AND comp.Rol IN ('ARA', 'FINAL'));

-- ═════════════════════════════════════════════════════════════════════════════
-- DOĞRULAMA SORGULARI
-- ═════════════════════════════════════════════════════════════════════════════

SELECT COUNT(*) AS Not_ FROM dbo.Notlar;

SELECT COUNT(*) AS NullPuan FROM dbo.Notlar WHERE Puan IS NULL;

-- Başarısızlık ve Not Tutarlılığı Kontrolü (Beklenen: 0)
SELECT COUNT(*) AS AgirligiBozukVeyaTutarsizNot
FROM (
    SELECT 
        ds.SecimID,
        sh.BasarisizMu,
        SUM(n.Puan * s.AgirlikYuzdesi) / 100.0 AS AgirlikliOrtalama
    FROM dbo.Notlar n
    JOIN dbo.Sinavlar s ON s.SinavID = n.SinavID
    JOIN dbo.DersSecimleri ds ON ds.SecimID = n.SecimID
    JOIN #SecimHedef sh ON sh.SecimID = ds.SecimID
    WHERE n.Puan IS NOT NULL
    GROUP BY ds.SecimID, sh.BasarisizMu
    HAVING (sh.BasarisizMu = 1 AND SUM(n.Puan * s.AgirlikYuzdesi) / 100.0 >= 50.0)
        OR (sh.BasarisizMu = 0 AND SUM(n.Puan * s.AgirlikYuzdesi) / 100.0 < 50.0 AND MAX(sh.OzelHash) NOT BETWEEN 0 AND 7)
) x; 


GO
/* ADIM 14-FIX */

SET NOCOUNT ON;

-- 1. Sınav tiplerini al
DECLARE @Vize tinyint, @Final tinyint;
SELECT TOP 1 @Vize  = SinavTipiID FROM dbo.SinavTipleri WHERE SinavTipiAd LIKE N'%Vize%';
SELECT TOP 1 @Final = SinavTipiID FROM dbo.SinavTipleri WHERE SinavTipiAd LIKE N'%Final%';

-- 2. D18'in mühürsüz dersleri HARİÇ, ağırlıklı ortalaması basarisiz kararıyla çelişen derslerin Final notunu düzelt
;WITH NotOzet AS (
    SELECT 
        ds.SecimID,
        ds.DersID,
        ds.OgrenciID,
        k.KatalogID,
        p.BasarisizYuzde,
        CASE 
            WHEN (ABS(CHECKSUM(CAST(ds.OgrenciID AS varchar(20)) + '|' + CAST(k.KatalogID AS varchar(20)) + '|BASARI_V1')) % 100) < p.BasarisizYuzde 
            THEN 1 ELSE 0 
        END AS BasarisizMu,
        SUM(n.Puan * s.AgirlikYuzdesi) / 100.0 AS MevcutOrtalama,
        MAX(CASE WHEN s.SinavTipiID = @Final THEN n.NotID END) AS FinalNotID,
        MAX(CASE WHEN s.SinavTipiID = @Final THEN s.AgirlikYuzdesi END) AS FinalAgirlik,
        MAX(CASE WHEN s.SinavTipiID = @Final THEN n.Puan END) AS FinalPuan
    FROM dbo.Notlar n
    JOIN dbo.Sinavlar s ON s.SinavID = n.SinavID
    JOIN dbo.DersSecimleri ds ON ds.SecimID = n.SecimID
    JOIN dbo.Dersler d ON d.DersID = ds.DersID
    JOIN dbo.SeedDersKatalog k ON k.DersKodu = d.DersKodu
    JOIN dbo.SeedOgrenciProfil p ON p.OgrenciID = ds.OgrenciID
    WHERE ds.DonemID IN (16, 17, 18)
      AND ds.AktifMi = 1
      AND ds.DurumID = 2
      AND n.Puan IS NOT NULL
      -- D18 mühürsüz dersleri hariç tut (onlar zaten tamamlanmadı)
      AND NOT (ds.DonemID = 18 AND (ds.DersID % 13 = 0))
    GROUP BY ds.SecimID, ds.DersID, ds.OgrenciID, k.KatalogID, p.BasarisizYuzde
)
UPDATE n
SET n.Puan = CAST(
    CASE 
        -- Başarısız olması gerekirken >= 50 çıkmışsa: Ortalamayı ~42'ye çekecek Final puanı
        WHEN o.BasarisizMu = 1 AND o.MevcutOrtalama >= 50.0 THEN 
            CASE 
                WHEN (o.FinalPuan - ((o.MevcutOrtalama - 42.0) * 100.0 / o.FinalAgirlik)) < 0 THEN 0.00
                ELSE (o.FinalPuan - ((o.MevcutOrtalama - 42.0) * 100.0 / o.FinalAgirlik))
            END
        -- Başarılı olması gerekirken < 50 çıkmışsa: Ortalamayı ~58'e çekecek Final puanı
        WHEN o.BasarisizMu = 0 AND o.MevcutOrtalama < 50.0 THEN 
            CASE 
                WHEN (o.FinalPuan + ((58.0 - o.MevcutOrtalama) * 100.0 / o.FinalAgirlik)) > 100 THEN 100.00
                ELSE (o.FinalPuan + ((58.0 - o.MevcutOrtalama) * 100.0 / o.FinalAgirlik))
            END
        ELSE n.Puan
    END AS decimal(5,2)
)
FROM dbo.Notlar n
JOIN NotOzet o ON o.FinalNotID = n.NotID
WHERE (o.BasarisizMu = 1 AND o.MevcutOrtalama >= 50.0)
   OR (o.BasarisizMu = 0 AND o.MevcutOrtalama < 50.0);

-- 3. Düzeltilmiş Doğrulama Sorgusu (Beklenen: 0)
SELECT COUNT(*) AS AgirligiBozukVeyaTutarsizNot
FROM (
    SELECT 
        ds.SecimID,
        CASE 
            WHEN (ABS(CHECKSUM(CAST(ds.OgrenciID AS varchar(20)) + '|' + CAST(k.KatalogID AS varchar(20)) + '|BASARI_V1')) % 100) < p.BasarisizYuzde 
            THEN 1 ELSE 0 
        END AS BasarisizMu,
        SUM(n.Puan * s.AgirlikYuzdesi) / 100.0 AS AgirlikliOrtalama
    FROM dbo.Notlar n
    JOIN dbo.Sinavlar s ON s.SinavID = n.SinavID
    JOIN dbo.DersSecimleri ds ON ds.SecimID = n.SecimID
    JOIN dbo.Dersler d ON d.DersID = ds.DersID
    JOIN dbo.SeedDersKatalog k ON k.DersKodu = d.DersKodu
    JOIN dbo.SeedOgrenciProfil p ON p.OgrenciID = ds.OgrenciID
    WHERE n.Puan IS NOT NULL
      -- D18 mühürsüz dersler ve finaline girmeyenler hariç
      AND NOT (ds.DonemID = 18 AND (ds.DersID % 13 = 0))
      AND NOT EXISTS (
          SELECT 1 FROM dbo.Notlar n2 
          JOIN dbo.Sinavlar s2 ON s2.SinavID = n2.SinavID 
          WHERE n2.SecimID = ds.SecimID AND s2.SinavTipiID = @Final AND n2.Puan IS NULL
      )
    GROUP BY ds.SecimID, ds.OgrenciID, k.KatalogID, p.BasarisizYuzde
    HAVING (
        (CASE WHEN (ABS(CHECKSUM(CAST(ds.OgrenciID AS varchar(20)) + '|' + CAST(k.KatalogID AS varchar(20)) + '|BASARI_V1')) % 100) < p.BasarisizYuzde THEN 1 ELSE 0 END = 1 
         AND SUM(n.Puan * s.AgirlikYuzdesi) / 100.0 >= 50.0)
        OR 
        (CASE WHEN (ABS(CHECKSUM(CAST(ds.OgrenciID AS varchar(20)) + '|' + CAST(k.KatalogID AS varchar(20)) + '|BASARI_V1')) % 100) < p.BasarisizYuzde THEN 1 ELSE 0 END = 0 
         AND SUM(n.Puan * s.AgirlikYuzdesi) / 100.0 < 50.0)
    )
) x;


/* ADIM 15 */


SET NOCOUNT ON;

-- Yeniden çalıştırma güvenliği (D16, D17, D18 sonuçlarını temizle)
DELETE r
FROM dbo.DersNotSonuclari r
JOIN dbo.DersSecimleri s ON s.SecimID = r.SecimID
WHERE s.DonemID IN (16, 17, 18);

-- ═════════════════════════════════════════════════════════════════════════════
-- 1. SEÇİMLER VE NOTLARIN ÖZETLENMESİ
-- ═════════════════════════════════════════════════════════════════════════════
IF OBJECT_ID('tempdb..#SecimOzet') IS NOT NULL DROP TABLE #SecimOzet;

WITH NotOzet AS (
    SELECT 
        n.SecimID,
        COUNT(n.NotID) AS NotSayisi,
        COUNT(CASE WHEN n.Puan IS NULL THEN 1 END) AS NullSayisi,
        ROUND(SUM(n.Puan * s.AgirlikYuzdesi) / 100.0, 2) AS AgirlikliOrtalama
    FROM dbo.Notlar n
    JOIN dbo.Sinavlar s ON s.SinavID = n.SinavID
    WHERE n.AktifMi = 1
    GROUP BY n.SecimID
)
SELECT 
    ds.SecimID,
    ds.OgrenciID,
    ds.DersID,
    ds.DonemID,
    d.OgretmenID,
    d.DersKodu,
    dn.NotGirisBitisTarihi,
    ABS(CHECKSUM(CAST(ds.SecimID AS varchar(20)) + '|' + CAST(ds.DersID AS varchar(20)) + '|OZEL')) % 100 AS OzelHash,
    ISNULL(no.NotSayisi, 0) AS NotSayisi,
    ISNULL(no.NullSayisi, 0) AS NullSayisi,
    no.AgirlikliOrtalama
INTO #SecimOzet
FROM dbo.DersSecimleri ds
JOIN dbo.Dersler d ON d.DersID = ds.DersID
JOIN dbo.Donemler dn ON dn.DonemID = ds.DonemID
LEFT JOIN NotOzet no ON no.SecimID = ds.SecimID
WHERE ds.DonemID IN (16, 17, 18)
  AND ds.AktifMi = 1
  AND ds.DurumID = 2
  -- D18 mühürsüz dersler sonuç satırı hiç almaz
  AND NOT (ds.DonemID = 18 AND (ds.DersID % 13 = 0));

-- ═════════════════════════════════════════════════════════════════════════════
-- 2. HAM BAŞARI NOTU VE HEDEF HARF KODUNUN BELİRLENMESİ
-- ═════════════════════════════════════════════════════════════════════════════
IF OBJECT_ID('tempdb..#NotHesap') IS NOT NULL DROP TABLE #NotHesap;

SELECT 
    so.*,
    harf_karar.HamBasariNotu,
    harf_karar.TargetHarf
INTO #NotHesap
FROM #SecimOzet so
CROSS APPLY (
    SELECT 
        -- 1. D18 eksik kalan dersler (I - Incomplete)
        CASE 
            WHEN so.DonemID = 18 AND (so.SecimID % 211 = 0) THEN 'I'
            -- 2. Muafiyet (YDL dersi, Notlar satırı olmayan)
            WHEN so.OzelHash = 8 AND so.DersKodu LIKE 'YDL%' THEN 'MU'
            -- 3. Devamsızlık
            WHEN so.OzelHash BETWEEN 6 AND 7 THEN 'DZ'
            -- 4. Girmedi (Herhangi bir bileşen NULL ise veya not hiç yoksa)
            WHEN so.NullSayisi > 0 OR so.NotSayisi = 0 THEN 'GR'
            -- 5. Normal barem
            ELSE NULL
        END AS TargetHarf,
        CASE 
            WHEN so.DonemID = 18 AND (so.SecimID % 211 = 0) THEN NULL
            WHEN so.OzelHash = 8 AND so.DersKodu LIKE 'YDL%' THEN NULL
            WHEN so.NullSayisi > 0 OR so.NotSayisi = 0 THEN NULL
            ELSE so.AgirlikliOrtalama
        END AS HamBasariNotu
) harf_karar;

-- ═════════════════════════════════════════════════════════════════════════════
-- 3. HarfNotlari TABLOSUNDAN DİNAMİK EŞLEŞTİRME VE MÜHÜRLEME
-- ═════════════════════════════════════════════════════════════════════════════
INSERT INTO dbo.DersNotSonuclari (
    SecimID, HarfNotuID, HamBasariNotu, Katsayi, BasariliMi,
    IsSealed, MuhurleyenKullaniciID, MuhurTarihi, HesaplamaTarihi, OlusturmaTarihi, AktifMi
)
SELECT 
    nh.SecimID,
    h_match.HarfNotuID,
    nh.HamBasariNotu,
    h_match.Katsayi,
    h_match.BasariliMi,
    seal.IsSealed,
    muh.MuhurleyenKullaniciID,
    muh.MuhurTarihi,
    calc_t.HesaplamaTarihi,
    calc_t.HesaplamaTarihi AS OlusturmaTarihi,
    1 AS AktifMi
FROM #NotHesap nh
CROSS APPLY (
    SELECT TOP 1 
        hn.HarfNotuID, 
        hn.Katsayi, 
        hn.BasariliMi
    FROM dbo.HarfNotlari hn
    WHERE (
        -- Özel Harf Eşleşmesi (GR, DZ, MU, I)
        nh.TargetHarf IS NOT NULL AND hn.Harf = nh.TargetHarf
    )
    OR (
        -- Barem Eşleşmesi (AA .. FF)
        nh.TargetHarf IS NULL 
        AND hn.AltBarem IS NOT NULL 
        AND hn.UstBarem IS NOT NULL 
        AND (
            (nh.HamBasariNotu >= hn.AltBarem AND nh.HamBasariNotu <= hn.UstBarem)
            OR (ROUND(nh.HamBasariNotu, 0) >= hn.AltBarem AND ROUND(nh.HamBasariNotu, 0) <= hn.UstBarem)
        )
    )
    ORDER BY 
        CASE WHEN nh.TargetHarf IS NOT NULL THEN 1 ELSE 2 END,
        CASE WHEN nh.HamBasariNotu BETWEEN hn.AltBarem AND hn.UstBarem THEN 1 ELSE 2 END,
        hn.AltBarem DESC
) h_match
CROSS APPLY (
    SELECT 
        CASE 
            WHEN nh.DonemID IN (16, 17) THEN 1
            WHEN nh.DonemID = 18 AND (nh.DersID % 29 = 0) THEN 0
            ELSE 1
        END AS IsSealed
) seal
CROSS APPLY (
    SELECT 
        CASE 
            WHEN seal.IsSealed = 0 THEN NULL
            WHEN nh.DonemID = 18 THEN 
                DATEADD(hour, 10 + (nh.SecimID % 8), CAST(DATEADD(day, (nh.SecimID % 9), '2026-06-18') AS datetime))
            ELSE 
                DATEADD(hour, 10 + (nh.SecimID % 8), CAST(DATEADD(day, - (2 + (nh.SecimID % 7)), nh.NotGirisBitisTarihi) AS datetime))
        END AS MuhurTarihi,
        CASE WHEN seal.IsSealed = 1 THEN 1000 + nh.OgretmenID ELSE NULL END AS MuhurleyenKullaniciID
) muh
CROSS APPLY (
    SELECT 
        CASE 
            WHEN seal.IsSealed = 1 THEN DATEADD(day, -1, muh.MuhurTarihi)
            ELSE DATEADD(hour, 9 + (nh.SecimID % 8), CAST(DATEADD(day, (nh.SecimID % 5), '2026-06-18') AS datetime))
        END AS HesaplamaTarihi
) calc_t;

-- ═════════════════════════════════════════════════════════════════════════════
-- DOĞRULAMA SORGULARI
-- ═════════════════════════════════════════════════════════════════════════════

SELECT s.DonemID, COUNT(*) AS Sonuc, SUM(CAST(r.IsSealed AS INT)) AS Muhurlu
FROM dbo.DersNotSonuclari r 
JOIN dbo.DersSecimleri s ON s.SecimID = r.SecimID
GROUP BY s.DonemID 
ORDER BY s.DonemID;

SELECT h.Harf, COUNT(*) AS Adet 
FROM dbo.DersNotSonuclari r
JOIN dbo.HarfNotlari h ON h.HarfNotuID = r.HarfNotuID 
GROUP BY h.Harf 
ORDER BY COUNT(*) DESC;


/* ADIM 16 */

SET NOCOUNT ON;

-- Yeniden çalıştırma güvenliği (Katman B: DonemID 1..15 özetlerini temizle)
DELETE FROM dbo.OgrenciDonemOzetleri WHERE DonemID <= 15;

-- ═════════════════════════════════════════════════════════════════════════════
-- 1. ÖĞRENCİ - DÖNEM (1..15) EŞLEŞMESİ VE ANO / KAZANILAN AKTS HESAPLAMA
-- ═════════════════════════════════════════════════════════════════════════════
IF OBJECT_ID('tempdb..#HamOzetler') IS NOT NULL DROP TABLE #HamOzetler;

WITH OgrenciKural AS (
    SELECT 
        o.OgrenciID,
        o.BolumID,
        o.Sinif,
        p.Profil,
        p.BasarisizYuzde,
        (2 * (o.KayitYili - 2017) + 1) AS IlkDonem,
        CASE 
            WHEN o.BolumID IN (1,2,3,5,6,8,9,10,12,13,15,17) THEN 8
            WHEN o.BolumID IN (4,7,11,14,16,18) THEN 6
            ELSE 4 
        END AS MaxY,
        CASE WHEN (o.OgrenciID % 7 = 0 AND o.KayitYili <= 2021) THEN 10 ELSE 8 END AS Sure,
        CASE p.Profil
            WHEN 1 THEN 3.70
            WHEN 2 THEN 3.10
            WHEN 3 THEN 2.50
            WHEN 4 THEN 1.95
            WHEN 5 THEN 1.35
        END AS HedefGno
    FROM dbo.Ogrenciler o
    JOIN dbo.SeedOgrenciProfil p ON p.OgrenciID = o.OgrenciID
    WHERE o.SilinmeTarihi IS NULL
),
OgrenciDonemKapsam AS (
    SELECT 
        ok.OgrenciID,
        d.DonemID,
        d.BitisTarihi,
        (d.DonemID - ok.IlkDonem + 1) AS Yariyil,
        ok.Profil,
        ok.BasarisizYuzde,
        ok.HedefGno
    FROM OgrenciKural ok
    CROSS JOIN dbo.Donemler d
    WHERE d.DonemID <= 15
      AND d.DonemID >= ok.IlkDonem
      AND (
          (ok.Sinif = 5 AND d.DonemID <= (ok.IlkDonem + ok.Sure - 1))
          OR 
          (ok.Sinif <> 5 AND d.DonemID <= (ok.IlkDonem + ok.MaxY - 1))
      )
),
HesaplananDegerler AS (
    SELECT 
        odk.OgrenciID,
        odk.DonemID,
        odk.BitisTarihi,
        30 AS DonemAkts,
        -- ANO: hedefGno - ilkYilCezasi + ogrenmeEgrisi + gurultu
        CAST(
            CASE 
                WHEN (
                    ROUND(
                        odk.HedefGno 
                        - (CASE WHEN odk.Yariyil <= 2 THEN 0.25 ELSE 0.00 END) 
                        + ((odk.Yariyil - 1) * 0.045) 
                        + (((ABS(CHECKSUM(CAST(odk.OgrenciID AS varchar(20)) + '|' + CAST(odk.DonemID AS varchar(20)) + '|ANO')) % 100) - 50) / 100.0) * 0.55
                    , 2)
                ) < 0.60 THEN 0.60
                WHEN (
                    ROUND(
                        odk.HedefGno 
                        - (CASE WHEN odk.Yariyil <= 2 THEN 0.25 ELSE 0.00 END) 
                        + ((odk.Yariyil - 1) * 0.045) 
                        + (((ABS(CHECKSUM(CAST(odk.OgrenciID AS varchar(20)) + '|' + CAST(odk.DonemID AS varchar(20)) + '|ANO')) % 100) - 50) / 100.0) * 0.55
                    , 2)
                ) > 4.00 THEN 4.00
                ELSE ROUND(
                    odk.HedefGno 
                    - (CASE WHEN odk.Yariyil <= 2 THEN 0.25 ELSE 0.00 END) 
                    + ((odk.Yariyil - 1) * 0.045) 
                    + (((ABS(CHECKSUM(CAST(odk.OgrenciID AS varchar(20)) + '|' + CAST(odk.DonemID AS varchar(20)) + '|ANO')) % 100) - 50) / 100.0) * 0.55
                , 2)
            END AS decimal(4,2)
        ) AS Ano,
        -- KazanilanAkts
        CAST(
            30 - (
                CASE 
                    -- Profil 1 ve 2 için %70 ihtimalle düşen AKTS = 0
                    WHEN odk.Profil IN (1, 2) AND (ABS(CHECKSUM(CAST(odk.OgrenciID AS varchar(20)) + '|' + CAST(odk.DonemID AS varchar(20)) + '|DUSEN_ZERO')) % 100) < 70 THEN 0
                    ELSE (
                        CASE 
                            WHEN CAST(ROUND(ROUND(30.0 * odk.BasarisizYuzde / 100.0, 0) / 6.0, 0) * 6 AS smallint) > 12 THEN 12
                            ELSE CAST(ROUND(ROUND(30.0 * odk.BasarisizYuzde / 100.0, 0) / 6.0, 0) * 6 AS smallint)
                        END
                    )
                END
            ) AS smallint
        ) AS KazanilanAkts
    FROM OgrenciDonemKapsam odk
)
SELECT *
INTO #HamOzetler
FROM HesaplananDegerler;

-- ═════════════════════════════════════════════════════════════════════════════
-- 2. KÜMÜLATİF GNO VE AKTS HESAPLANIP TABLOYA YAZILMASI
-- ═════════════════════════════════════════════════════════════════════════════
INSERT INTO dbo.OgrenciDonemOzetleri (
    OgrenciID, DonemID, DonemAkts, KazanilanAkts, KumulatifAkts,
    Ano, Gno, HesaplamaTarihi, OlusturmaTarihi, AktifMi
)
SELECT 
    h.OgrenciID,
    h.DonemID,
    h.DonemAkts,
    h.KazanilanAkts,
    SUM(h.KazanilanAkts) OVER (
        PARTITION BY h.OgrenciID 
        ORDER BY h.DonemID 
        ROWS UNBOUNDED PRECEDING
    ) AS KumulatifAkts,
    h.Ano,
    CAST(
        CASE 
            WHEN ROUND(AVG(CAST(h.Ano AS decimal(6,3))) OVER (
                PARTITION BY h.OgrenciID 
                ORDER BY h.DonemID 
                ROWS UNBOUNDED PRECEDING
            ), 2) > 4.00 THEN 4.00
            WHEN ROUND(AVG(CAST(h.Ano AS decimal(6,3))) OVER (
                PARTITION BY h.OgrenciID 
                ORDER BY h.DonemID 
                ROWS UNBOUNDED PRECEDING
            ), 2) < 0.00 THEN 0.00
            ELSE ROUND(AVG(CAST(h.Ano AS decimal(6,3))) OVER (
                PARTITION BY h.OgrenciID 
                ORDER BY h.DonemID 
                ROWS UNBOUNDED PRECEDING
            ), 2)
        END AS decimal(4,2)
    ) AS Gno,
    DATEADD(day, 20, h.BitisTarihi) AS HesaplamaTarihi,
    DATEADD(day, 20, h.BitisTarihi) AS OlusturmaTarihi,
    1 AS AktifMi
FROM #HamOzetler h
ORDER BY h.OgrenciID, h.DonemID;

-- ═════════════════════════════════════════════════════════════════════════════
-- DOĞRULAMA SORGULARI
-- ═════════════════════════════════════════════════════════════════════════════

SELECT COUNT(*) AS KatmanB FROM dbo.OgrenciDonemOzetleri WHERE DonemID <= 15;

SELECT 
    MIN(Ano) AS MinAno, 
    MAX(Ano) AS MaxAno, 
    MIN(Gno) AS MinGno, 
    MAX(Gno) AS MaxGno, 
    AVG(Gno) AS AvgGno 
FROM dbo.OgrenciDonemOzetleri 
WHERE DonemID <= 15;

GO
/* ADIM 17 */

SET NOCOUNT ON;

-- Yeniden çalıştırma güvenliği (Katman A: DonemID 16, 17, 18 özetlerini temizle)
DELETE FROM dbo.OgrenciDonemOzetleri WHERE DonemID >= 16;

DECLARE @D smallint = 16;

WHILE @D <= 18
BEGIN
    -- ═════════════════════════════════════════════════════════════════════════════
    -- 1. DÖNEMİN HESAPLAMA TARİHİ (Son mühür tarihinden 1 gün sonra)
    -- ═════════════════════════════════════════════════════════════════════════════
    DECLARE @HesaplamaTarihi datetime;
    
    SELECT @HesaplamaTarihi = DATEADD(day, 1, MAX(r.MuhurTarihi))
    FROM dbo.DersNotSonuclari r
    JOIN dbo.DersSecimleri s ON s.SecimID = r.SecimID
    WHERE s.DonemID = @D AND r.IsSealed = 1;

    -- Mühür tarihi bulunamazsa dönemin bitiş tarihinden 15 gün sonrasına sabitle
    IF @HesaplamaTarihi IS NULL
        SELECT @HesaplamaTarihi = DATEADD(day, 15, BitisTarihi) FROM dbo.Donemler WHERE DonemID = @D;

    -- ═════════════════════════════════════════════════════════════════════════════
    -- 2. DÖNEMİN GERÇEK NOTLARINDAN ANO VE KAZANILAN AKTS HESABI
    -- ═════════════════════════════════════════════════════════════════════════════
    IF OBJECT_ID('tempdb..#DonemNotHesap') IS NOT NULL DROP TABLE #DonemNotHesap;

    SELECT 
        s.OgrenciID,
        -- Sadece GnoyaKatilirMi = 1 olan derslerin kredileri dönem AKTS yüküne girer
        SUM(CASE WHEN h.GnoyaKatilirMi = 1 THEN d.Kredi ELSE 0 END) AS DonemAkts,
        -- Başarılı olunan tüm derslerin kredisi kazanılır (MU dahil)
        SUM(CASE WHEN h.BasariliMi = 1 THEN d.Kredi ELSE 0 END) AS KazanilanAkts,
        CAST(
            ROUND(
                SUM(CASE WHEN h.GnoyaKatilirMi = 1 THEN h.Katsayi * d.Kredi ELSE 0.00 END) 
                / NULLIF(SUM(CASE WHEN h.GnoyaKatilirMi = 1 THEN d.Kredi ELSE 0 END), 0), 
                2
            ) AS decimal(4,2)
        ) AS Ano
    INTO #DonemNotHesap
    FROM dbo.DersSecimleri s
    JOIN dbo.Dersler d ON d.DersID = s.DersID
    JOIN dbo.DersNotSonuclari r ON r.SecimID = s.SecimID
    JOIN dbo.HarfNotlari h ON h.HarfNotuID = r.HarfNotuID
    WHERE s.DonemID = @D
      AND s.AktifMi = 1
      AND s.DurumID = 2
      AND r.AktifMi = 1
    GROUP BY s.OgrenciID;

    -- ═════════════════════════════════════════════════════════════════════════════
    -- 3. ÖNCEKİ DÖNEMLERDEN GNO VE KÜMÜLATİF AKTS ZİNCİRLEMESİ
    -- ═════════════════════════════════════════════════════════════════════════════
    IF OBJECT_ID('tempdb..#OncekiOzet') IS NOT NULL DROP TABLE #OncekiOzet;

    WITH SiraliOnceki AS (
        SELECT 
            o.OgrenciID,
            o.Gno,
            o.KumulatifAkts,
            ROW_NUMBER() OVER (PARTITION BY o.OgrenciID ORDER BY o.DonemID DESC) AS rn
        FROM dbo.OgrenciDonemOzetleri o
        WHERE o.DonemID < @D
    ),
    ToplamAktsOnceki AS (
        SELECT 
            o.OgrenciID,
            SUM(o.DonemAkts) AS OncekiToplamAkts
        FROM dbo.OgrenciDonemOzetleri o
        WHERE o.DonemID < @D
        GROUP BY o.OgrenciID
    )
    SELECT 
        so.OgrenciID,
        so.Gno AS OncekiGno,
        so.KumulatifAkts AS OncekiKumulatifAkts,
        ISNULL(tao.OncekiToplamAkts, 0) AS OncekiToplamAkts
    INTO #OncekiOzet
    FROM SiraliOnceki so
    LEFT JOIN ToplamAktsOnceki tao ON tao.OgrenciID = so.OgrenciID
    WHERE so.rn = 1;

    -- ═════════════════════════════════════════════════════════════════════════════
    -- 4. BİRLEŞTİRME, GNO HESAPLAMA (0.00 - 4.00 KIRPMA) VE TABLOYA YAZMA
    -- ═════════════════════════════════════════════════════════════════════════════
    INSERT INTO dbo.OgrenciDonemOzetleri (
        OgrenciID, DonemID, DonemAkts, KazanilanAkts, KumulatifAkts,
        Ano, Gno, HesaplamaTarihi, OlusturmaTarihi, AktifMi
    )
    SELECT 
        dnh.OgrenciID,
        @D AS DonemID,
        dnh.DonemAkts,
        dnh.KazanilanAkts,
        ISNULL(oo.OncekiKumulatifAkts, 0) + dnh.KazanilanAkts AS KumulatifAkts,
        dnh.Ano,
        CAST(
            CASE 
                -- Önceki dönem kaydı yoksa Gno doğrudan Ano'dan başlar
                WHEN oo.OncekiGno IS NULL OR (oo.OncekiToplamAkts + dnh.DonemAkts) = 0 THEN 
                    CASE 
                        WHEN dnh.Ano > 4.00 THEN 4.00 
                        WHEN dnh.Ano < 0.00 THEN 0.00 
                        ELSE dnh.Ano 
                    END
                ELSE
                    CASE 
                        WHEN ROUND((oo.OncekiGno * oo.OncekiToplamAkts + dnh.Ano * dnh.DonemAkts) / (oo.OncekiToplamAkts + dnh.DonemAkts), 2) > 4.00 THEN 4.00
                        WHEN ROUND((oo.OncekiGno * oo.OncekiToplamAkts + dnh.Ano * dnh.DonemAkts) / (oo.OncekiToplamAkts + dnh.DonemAkts), 2) < 0.00 THEN 0.00
                        ELSE ROUND((oo.OncekiGno * oo.OncekiToplamAkts + dnh.Ano * dnh.DonemAkts) / (oo.OncekiToplamAkts + dnh.DonemAkts), 2)
                    END
            END AS decimal(4,2)
        ) AS Gno,
        @HesaplamaTarihi AS HesaplamaTarihi,
        @HesaplamaTarihi AS OlusturmaTarihi,
        1 AS AktifMi
    FROM #DonemNotHesap dnh
    LEFT JOIN #OncekiOzet oo ON oo.OgrenciID = dnh.OgrenciID
    ORDER BY dnh.OgrenciID;

    SET @D = @D + 1;
END;

-- ═════════════════════════════════════════════════════════════════════════════
-- DOĞRULAMA SORGULARI
-- ═════════════════════════════════════════════════════════════════════════════

SELECT 
    DonemID, 
    COUNT(*) AS OzetSayisi, 
    ROUND(AVG(Ano), 2) AS OrtAno, 
    ROUND(AVG(Gno), 2) AS OrtGno
FROM dbo.OgrenciDonemOzetleri 
WHERE DonemID >= 16 
GROUP BY DonemID 
ORDER BY DonemID;

SELECT COUNT(*) AS ToplamOzet FROM dbo.OgrenciDonemOzetleri;


/* ADIM 18 */

SET NOCOUNT ON;

-- ═════════════════════════════════════════════════════════════════════════════
-- 1. GERÇEK SEÇİM SAYILARINI HESAPLA (AktifMi = 1 VE DurumID IN (1, 2))
-- ═════════════════════════════════════════════════════════════════════════════
IF OBJECT_ID('tempdb..#GercekDolu') IS NOT NULL DROP TABLE #GercekDolu;

SELECT 
    d.DersID,
    d.Kontenjan,
    COUNT(s.SecimID) AS GercekDolu
INTO #GercekDolu
FROM dbo.Dersler d
LEFT JOIN dbo.DersSecimleri s 
    ON s.DersID = d.DersID 
   AND s.AktifMi = 1 
   AND s.DurumID IN (1, 2)
GROUP BY d.DersID, d.Kontenjan;

-- ═════════════════════════════════════════════════════════════════════════════
-- 2. KONTENJAN YETERSİZLİĞİ OLAN DERSLERİ YÜKSELT (Kontenjan = GercekDolu + 3)
-- ═════════════════════════════════════════════════════════════════════════════
DECLARE @YukseltilenDersSayisi int;

UPDATE d
SET d.Kontenjan = g.GercekDolu + 3
FROM dbo.Dersler d
JOIN #GercekDolu g ON g.DersID = d.DersID
WHERE g.GercekDolu > d.Kontenjan;

SET @YukseltilenDersSayisi = @@ROWCOUNT;
PRINT N'Kontenjanı yetersiz olduğu için yükseltilen ders sayısı: ' + CAST(@YukseltilenDersSayisi AS nvarchar(10));

-- ═════════════════════════════════════════════════════════════════════════════
-- 3. DoluKontenjan DEĞERLERİNİ SENKRONİZE ET
-- ═════════════════════════════════════════════════════════════════════════════
UPDATE d
SET d.DoluKontenjan = g.GercekDolu
FROM dbo.Dersler d
JOIN #GercekDolu g ON g.DersID = d.DersID;

-- ═════════════════════════════════════════════════════════════════════════════
-- 4. DOĞRULAMA SORGULARI
-- ═════════════════════════════════════════════════════════════════════════════

-- 1. Uyumsuzluk Kontrolü (Beklenen: 0)
SELECT COUNT(*) AS Uyumsuz 
FROM dbo.Dersler d
WHERE d.DoluKontenjan <> (
    SELECT COUNT(*) 
    FROM dbo.DersSecimleri s
    WHERE s.DersID = d.DersID 
      AND s.AktifMi = 1 
      AND s.DurumID IN (1, 2)
);

-- 2. Kontenjan Aşım Kontrolü (CK_Dersler_DoluKontenjan ihlali - Beklenen: 0)
SELECT COUNT(*) AS Asim 
FROM dbo.Dersler 
WHERE DoluKontenjan > Kontenjan;

-- 3. Aktif Dönem (DonemID 19) En Yüksek Doluluk Oranına Sahip 10 Ders
SELECT TOP 10 
    DersKodu, 
    Kontenjan, 
    DoluKontenjan,
    CAST(100.0 * DoluKontenjan / Kontenjan AS decimal(5,1)) AS DolulukYuzde
FROM dbo.Dersler 
WHERE DonemID = 19 
ORDER BY 1.0 * DoluKontenjan / Kontenjan DESC;


/* ADIM 19 */

SET NOCOUNT ON;

-- Yeniden çalıştırma güvenliği
DELETE FROM dbo.IslemLoglari;

-- ═════════════════════════════════════════════════════════════════════════════
-- 1. DERS SEÇİM LOGLARI (220 Satır) — RolID 3 (Öğrenci)
-- ═════════════════════════════════════════════════════════════════════════════
INSERT INTO dbo.IslemLoglari (
    KullaniciID, IslemTipi, TabloAdi, KayitID, EskiDeger, YeniDeger, 
    Aciklama, IP, Tarih, AiAnalizDurumu, AiJsonContext
)
SELECT TOP (220)
    o.KullaniciID,
    'DersSecim',
    'DersSecimleri',
    ds.SecimID,
    NULL,
    N'DurumID=1',
    N'Ders seçimi yapıldı: ' + d.DersKodu + N' - ' + d.DersAd,
    '10.20.' + CAST(o.KullaniciID % 250 AS varchar(3)) + '.' + CAST((o.KullaniciID * 7) % 250 AS varchar(3)),
    ds.SecimTarihi,
    0,
    NULL
FROM dbo.DersSecimleri ds
JOIN dbo.Ogrenciler o ON o.OgrenciID = ds.OgrenciID
JOIN dbo.Dersler d ON d.DersID = ds.DersID
ORDER BY ds.SecimID;

-- ═════════════════════════════════════════════════════════════════════════════
-- 2. SEÇİM ONAY LOGLARI (140 Satır) — RolID 2 (Danışman)
-- ═════════════════════════════════════════════════════════════════════════════
INSERT INTO dbo.IslemLoglari (
    KullaniciID, IslemTipi, TabloAdi, KayitID, EskiDeger, YeniDeger, 
    Aciklama, IP, Tarih, AiAnalizDurumu, AiJsonContext
)
SELECT TOP (140)
    ds.OnaylayanKullaniciID,
    'SecimOnay',
    'DersSecimleri',
    ds.SecimID,
    N'DurumID=1',
    N'DurumID=2',
    N'Ders seçimi onaylandı: ' + d.DersKodu + N' - ' + d.DersAd,
    '10.20.' + CAST(ds.OnaylayanKullaniciID % 250 AS varchar(3)) + '.' + CAST((ds.OnaylayanKullaniciID * 7) % 250 AS varchar(3)),
    ds.OnayTarihi,
    0,
    NULL
FROM dbo.DersSecimleri ds
JOIN dbo.Dersler d ON d.DersID = ds.DersID
WHERE ds.DurumID = 2 
  AND ds.OnaylayanKullaniciID IS NOT NULL 
  AND ds.OnayTarihi IS NOT NULL
ORDER BY ds.SecimID;

-- ═════════════════════════════════════════════════════════════════════════════
-- 3. SEÇİM RED LOGLARI (35 Satır) — RolID 2 (Danışman)
-- ═════════════════════════════════════════════════════════════════════════════
INSERT INTO dbo.IslemLoglari (
    KullaniciID, IslemTipi, TabloAdi, KayitID, EskiDeger, YeniDeger, 
    Aciklama, IP, Tarih, AiAnalizDurumu, AiJsonContext
)
SELECT TOP (35)
    ds.OnaylayanKullaniciID,
    'SecimRed',
    'DersSecimleri',
    ds.SecimID,
    N'DurumID=1',
    N'DurumID=3',
    ds.RedNedeni,
    '10.20.' + CAST(ds.OnaylayanKullaniciID % 250 AS varchar(3)) + '.' + CAST((ds.OnaylayanKullaniciID * 7) % 250 AS varchar(3)),
    ds.OnayTarihi,
    0,
    NULL
FROM dbo.DersSecimleri ds
WHERE ds.DurumID = 3 
  AND ds.OnaylayanKullaniciID IS NOT NULL
ORDER BY ds.SecimID;

-- ═════════════════════════════════════════════════════════════════════════════
-- 4. NOT GİRİŞİ LOGLARI (90 Satır) — RolID 2 (Öğretmen)
-- ═════════════════════════════════════════════════════════════════════════════
INSERT INTO dbo.IslemLoglari (
    KullaniciID, IslemTipi, TabloAdi, KayitID, EskiDeger, YeniDeger, 
    Aciklama, IP, Tarih, AiAnalizDurumu, AiJsonContext
)
SELECT TOP (90)
    n.GirenKullaniciID,
    'NotGirisi',
    'Notlar',
    n.NotID,
    CASE WHEN n.GuncellemeTarihi IS NOT NULL THEN CAST(CAST(n.Puan - 4.00 AS decimal(5,2)) AS nvarchar(20)) ELSE NULL END,
    CAST(n.Puan AS nvarchar(20)),
    d.DersKodu + N' ' + st.SinavTipiAd + N' puanı girildi',
    '10.20.' + CAST(n.GirenKullaniciID % 250 AS varchar(3)) + '.' + CAST((n.GirenKullaniciID * 7) % 250 AS varchar(3)),
    n.GirilmeTarihi,
    0,
    NULL
FROM dbo.Notlar n
JOIN dbo.Sinavlar s ON s.SinavID = n.SinavID
JOIN dbo.SinavTipleri st ON st.SinavTipiID = s.SinavTipiID
JOIN dbo.DersSecimleri ds ON ds.SecimID = n.SecimID
JOIN dbo.Dersler d ON d.DersID = ds.DersID
WHERE n.Puan IS NOT NULL
ORDER BY n.NotID;

-- ═════════════════════════════════════════════════════════════════════════════
-- 5. MÜHÜRLEME LOGLARI (40 Satır) — RolID 2 (Öğretmen)
-- ═════════════════════════════════════════════════════════════════════════════
INSERT INTO dbo.IslemLoglari (
    KullaniciID, IslemTipi, TabloAdi, KayitID, EskiDeger, YeniDeger, 
    Aciklama, IP, Tarih, AiAnalizDurumu, AiJsonContext
)
SELECT TOP (40)
    r.MuhurleyenKullaniciID,
    'Muhurleme',
    'DersNotSonuclari',
    r.SonucID,
    N'IsSealed=0',
    N'IsSealed=1',
    N'Ders notları mühürlendi: ' + d.DersKodu + N' - ' + d.DersAd,
    '10.20.' + CAST(r.MuhurleyenKullaniciID % 250 AS varchar(3)) + '.' + CAST((r.MuhurleyenKullaniciID * 7) % 250 AS varchar(3)),
    r.MuhurTarihi,
    0,
    NULL
FROM dbo.DersNotSonuclari r
JOIN dbo.DersSecimleri ds ON ds.SecimID = r.SecimID
JOIN dbo.Dersler d ON d.DersID = ds.DersID
WHERE r.IsSealed = 1 
  AND r.MuhurleyenKullaniciID IS NOT NULL
ORDER BY r.SonucID;

-- ═════════════════════════════════════════════════════════════════════════════
-- 6. MÜHÜR AÇMA LOGLARI (12 Satır) — RolID 1 (Admin)
-- ═════════════════════════════════════════════════════════════════════════════
INSERT INTO dbo.IslemLoglari (
    KullaniciID, IslemTipi, TabloAdi, KayitID, EskiDeger, YeniDeger, 
    Aciklama, IP, Tarih, AiAnalizDurumu, AiJsonContext
)
SELECT TOP (12)
    1,
    'MuhurAcma',
    'DersNotSonuclari',
    r.SonucID,
    N'IsSealed=1',
    N'IsSealed=0',
    N'Yönetici mührü açtı: ' + d.DersKodu,
    '10.20.1.7',
    DATEADD(hour, 4, DATEADD(day, 1, r.MuhurTarihi)),
    0,
    NULL
FROM dbo.DersNotSonuclari r
JOIN dbo.DersSecimleri ds ON ds.SecimID = r.SecimID
JOIN dbo.Dersler d ON d.DersID = ds.DersID
WHERE r.IsSealed = 1
ORDER BY r.SonucID DESC;

-- ═════════════════════════════════════════════════════════════════════════════
-- 7. EKLEME LOGLARI (25 Satır: 10 Ders, 10 Öğrenci, 5 Bölüm) — RolID 1 (Admin)
-- ═════════════════════════════════════════════════════════════════════════════
INSERT INTO dbo.IslemLoglari (
    KullaniciID, IslemTipi, TabloAdi, KayitID, EskiDeger, YeniDeger, 
    Aciklama, IP, Tarih, AiAnalizDurumu, AiJsonContext
)
SELECT TOP (10)
    1,
    'Ekle',
    'Dersler',
    d.DersID,
    NULL,
    N'DersID=' + CAST(d.DersID AS nvarchar(20)),
    N'Yeni ders tanımlandı: ' + d.DersKodu + N' (' + d.DersAd + N')',
    '10.20.1.7',
    DATEADD(day, (d.DersID % 10), CAST('2025-08-20 09:30:00' AS datetime)),
    0,
    NULL
FROM dbo.Dersler d
ORDER BY d.DersID;

INSERT INTO dbo.IslemLoglari (
    KullaniciID, IslemTipi, TabloAdi, KayitID, EskiDeger, YeniDeger, 
    Aciklama, IP, Tarih, AiAnalizDurumu, AiJsonContext
)
SELECT TOP (10)
    1,
    'Ekle',
    'Ogrenciler',
    o.OgrenciID,
    NULL,
    N'OgrenciID=' + CAST(o.OgrenciID AS nvarchar(20)),
    N'Yeni öğrenci kaydı oluşturuldu: ' + o.OgrenciNo,
    '10.20.1.7',
    DATEADD(day, (o.OgrenciID % 10), CAST('2025-09-01 10:15:00' AS datetime)),
    0,
    NULL
FROM dbo.Ogrenciler o
ORDER BY o.OgrenciID;

INSERT INTO dbo.IslemLoglari (
    KullaniciID, IslemTipi, TabloAdi, KayitID, EskiDeger, YeniDeger, 
    Aciklama, IP, Tarih, AiAnalizDurumu, AiJsonContext
)
SELECT TOP (5)
    1,
    'Ekle',
    'Bolumler',
    b.BolumID,
    NULL,
    N'BolumKodu=' + b.BolumKodu,
    N'Yeni bölüm eklendi: ' + b.BolumAd,
    '10.20.1.7',
    DATEADD(day, b.BolumID, CAST('2025-02-05 14:00:00' AS datetime)),
    0,
    NULL
FROM dbo.Bolumler b
ORDER BY b.BolumID;

-- ═════════════════════════════════════════════════════════════════════════════
-- 8. GÜNCELLEME LOGLARI (20 Satır) — RolID 1 (Admin)
-- ═════════════════════════════════════════════════════════════════════════════
INSERT INTO dbo.IslemLoglari (
    KullaniciID, IslemTipi, TabloAdi, KayitID, EskiDeger, YeniDeger, 
    Aciklama, IP, Tarih, AiAnalizDurumu, AiJsonContext
)
SELECT TOP (20)
    1,
    'Guncelle',
    'Dersler',
    d.DersID,
    N'Kontenjan=' + CAST(d.Kontenjan - 5 AS nvarchar(20)),
    N'Kontenjan=' + CAST(d.Kontenjan AS nvarchar(20)),
    N'Ders kontenjanı güncellendi: ' + d.DersKodu,
    '10.20.1.7',
    DATEADD(day, (d.DersID % 15), CAST('2026-02-15 11:00:00' AS datetime)),
    0,
    NULL
FROM dbo.Dersler d
ORDER BY d.DersID;

-- ═════════════════════════════════════════════════════════════════════════════
-- 9. SİLME LOGLARI (8 Satır) — RolID 1 (Admin)
-- ═════════════════════════════════════════════════════════════════════════════
INSERT INTO dbo.IslemLoglari (
    KullaniciID, IslemTipi, TabloAdi, KayitID, EskiDeger, YeniDeger, 
    Aciklama, IP, Tarih, AiAnalizDurumu, AiJsonContext
)
SELECT TOP (8)
    1,
    'Sil',
    'DersSecimleri',
    ds.SecimID,
    N'AktifMi=1, DurumID=' + CAST(ds.DurumID AS nvarchar(10)),
    N'AktifMi=0, DurumID=4 (Iptal)',
    N'Yönetici tarafından hatalı ders seçimi kaydı silindi: SecimID=' + CAST(ds.SecimID AS nvarchar(10)),
    '10.20.1.7',
    DATEADD(hour, (ds.SecimID % 48), CAST('2026-03-01 14:00:00' AS datetime)),
    0,
    NULL
FROM dbo.DersSecimleri ds
WHERE ds.DonemID = 18
ORDER BY ds.SecimID;

-- ═════════════════════════════════════════════════════════════════════════════
-- 10. DÖNEM KAPATMA LOGLARI (6 Satır) — RolID 1 (Admin)
-- ═════════════════════════════════════════════════════════════════════════════
INSERT INTO dbo.IslemLoglari (
    KullaniciID, IslemTipi, TabloAdi, KayitID, EskiDeger, YeniDeger, 
    Aciklama, IP, Tarih, AiAnalizDurumu, AiJsonContext
)
SELECT
    1,
    'DonemKapatma',
    'Donemler',
    dn.DonemID,
    N'AktifMi=1',
    N'AktifMi=0',
    N'Akademik dönem kapatıldı ve arşivlendi: DonemID=' + CAST(dn.DonemID AS nvarchar(10)),
    '10.20.1.7',
    DATEADD(day, 25, dn.BitisTarihi),
    0,
    NULL
FROM dbo.Donemler dn
WHERE dn.DonemID BETWEEN 13 AND 18
ORDER BY dn.DonemID;

-- ═════════════════════════════════════════════════════════════════════════════
-- 11. BAŞARILI GİRİŞ LOGLARI (32 Satır) — Karışık Roller
-- ═════════════════════════════════════════════════════════════════════════════
-- Admin (2 satır)
INSERT INTO dbo.IslemLoglari (
    KullaniciID, IslemTipi, TabloAdi, KayitID, EskiDeger, YeniDeger, 
    Aciklama, IP, Tarih, AiAnalizDurumu, AiJsonContext
)
VALUES
(1, 'Giris', NULL, NULL, NULL, NULL, N'Kullanıcı sisteme giriş yaptı', '10.20.1.7', '2026-08-24 08:30:00', 0, N'{"kaynak":"web","tarayici":"Chrome"}'),
(1, 'Giris', NULL, NULL, NULL, NULL, N'Kullanıcı sisteme giriş yaptı', '10.20.1.7', '2026-09-02 09:00:00', 0, N'{"kaynak":"web","tarayici":"Chrome"}');

-- Öğretmenler (10 satır)
INSERT INTO dbo.IslemLoglari (
    KullaniciID, IslemTipi, TabloAdi, KayitID, EskiDeger, YeniDeger, 
    Aciklama, IP, Tarih, AiAnalizDurumu, AiJsonContext
)
SELECT TOP (10)
    k.KullaniciID,
    'Giris',
    NULL,
    NULL,
    NULL,
    NULL,
    N'Kullanıcı sisteme giriş yaptı',
    '10.20.' + CAST(k.KullaniciID % 250 AS varchar(3)) + '.' + CAST((k.KullaniciID * 7) % 250 AS varchar(3)),
    DATEADD(minute, (k.KullaniciID % 400), CAST('2026-08-25 09:00:00' AS datetime)),
    0,
    CASE WHEN ROW_NUMBER() OVER (ORDER BY k.KullaniciID) <= 2 THEN N'{"kaynak":"web","tarayici":"Chrome"}' ELSE NULL END
FROM dbo.Kullanicilar k
WHERE k.RolID = 2 AND k.AktifMi = 1
ORDER BY k.KullaniciID;

-- Öğrenciler (20 satır)
INSERT INTO dbo.IslemLoglari (
    KullaniciID, IslemTipi, TabloAdi, KayitID, EskiDeger, YeniDeger, 
    Aciklama, IP, Tarih, AiAnalizDurumu, AiJsonContext
)
SELECT TOP (20)
    k.KullaniciID,
    'Giris',
    NULL,
    NULL,
    NULL,
    NULL,
    N'Kullanıcı sisteme giriş yaptı',
    '10.20.' + CAST(k.KullaniciID % 250 AS varchar(3)) + '.' + CAST((k.KullaniciID * 7) % 250 AS varchar(3)),
    DATEADD(minute, (k.KullaniciID % 600), CAST('2026-08-26 10:00:00' AS datetime)),
    0,
    CASE WHEN ROW_NUMBER() OVER (ORDER BY k.KullaniciID) = 1 THEN N'{"kaynak":"web","tarayici":"Chrome"}' ELSE NULL END
FROM dbo.Kullanicilar k
WHERE k.RolID = 3 AND k.AktifMi = 1
ORDER BY k.KullaniciID;

-- ═════════════════════════════════════════════════════════════════════════════
-- 12. BAŞARISIZ GİRİŞ LOGLARI (10 Satır)
-- ═════════════════════════════════════════════════════════════════════════════
INSERT INTO dbo.IslemLoglari (
    KullaniciID, IslemTipi, TabloAdi, KayitID, EskiDeger, YeniDeger, 
    Aciklama, IP, Tarih, AiAnalizDurumu, AiJsonContext
)
SELECT TOP (10)
    k.KullaniciID,
    'GirisBasarisiz',
    NULL,
    NULL,
    NULL,
    NULL,
    N'Hatalı parola denemesi',
    '10.20.' + CAST(k.KullaniciID % 250 AS varchar(3)) + '.' + CAST((k.KullaniciID * 7) % 250 AS varchar(3)),
    DATEADD(minute, (k.KullaniciID % 300), CAST('2026-08-27 13:00:00' AS datetime)),
    0,
    NULL
FROM dbo.Kullanicilar k
WHERE k.RolID IN (2, 3) AND k.AktifMi = 1
ORDER BY k.KullaniciID DESC;

-- ═════════════════════════════════════════════════════════════════════════════
-- 13. GÜVENLİK TESTİ SATIRLARI (2 Satır) — XSS Doğrulama
-- ═════════════════════════════════════════════════════════════════════════════
INSERT INTO dbo.IslemLoglari (
    KullaniciID, IslemTipi, TabloAdi, KayitID, EskiDeger, YeniDeger, 
    Aciklama, IP, Tarih, AiAnalizDurumu, AiJsonContext
)
VALUES
(
    1, 
    'Guncelle', 
    'Test', 
    1, 
    N'TestEski', 
    N'TestYeni', 
    N'<script>alert("XSS-TEST-1")</script>', 
    '10.20.1.7', 
    '2026-09-01 12:00:00', 
    0, 
    NULL
),
(
    1, 
    'Guncelle', 
    'Test', 
    2, 
    N'TestEski', 
    N'TestYeni', 
    N'"><img src=x onerror=alert(''XSS-TEST-2'')>', 
    '10.20.1.7', 
    '2026-09-01 12:05:00', 
    0, 
    NULL
);

-- ═════════════════════════════════════════════════════════════════════════════
-- DOĞRULAMA SORGULARI
-- ═════════════════════════════════════════════════════════════════════════════

SELECT IslemTipi, COUNT(*) AS Adet 
FROM dbo.IslemLoglari 
GROUP BY IslemTipi 
ORDER BY COUNT(*) DESC;

SELECT COUNT(*) AS ToplamLogSayisi FROM dbo.IslemLoglari;

SELECT COUNT(*) AS JsonDoluLogSayisi FROM dbo.IslemLoglari WHERE AiJsonContext IS NOT NULL;

-- XSS Güvenlik Testi Kayıtlarını Gözlemleme:
SELECT TOP 2 TabloAdi, IslemTipi, Aciklama 
FROM dbo.IslemLoglari 
WHERE TabloAdi = 'Test';


/* ADIM 19.1 - KULLANICI ŞİFRE VE E-POSTA DÜZENLEME */
SET NOCOUNT ON;

-- 1. Tüm kullanıcıların şifresini 'yyu1234' yap
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Kullanicilar') AND name = 'ParolaHash')
BEGIN
    UPDATE dbo.Kullanicilar 
    SET ParolaHash = LOWER(CONVERT(varchar(64), HASHBYTES('SHA2_256', 'yyu1234'), 2));
END;

-- 2. Admin e-posta domainini @loxilabs.me yap
UPDATE dbo.Kullanicilar
SET Eposta = LEFT(Eposta, CHARINDEX('@', Eposta) - 1) + '@loxilabs.me'
WHERE KullaniciID = 1 OR Eposta LIKE '%admin%';

-- 3. Öğrenci e-posta domainini @ogr.yyu.edu.tr yap
UPDATE dbo.Kullanicilar
SET Eposta = LEFT(Eposta, CHARINDEX('@', Eposta) - 1) + '@ogr.yyu.edu.tr'
WHERE RolID = 3 AND CHARINDEX('@', Eposta) > 0;

-- 4. Öğretmen / Personel e-posta domainini @yyu.edu.tr yap
UPDATE dbo.Kullanicilar
SET Eposta = LEFT(Eposta, CHARINDEX('@', Eposta) - 1) + '@yyu.edu.tr'
WHERE RolID <> 3 AND KullaniciID <> 1 AND CHARINDEX('@', Eposta) > 0;

/* ADIM 19.2 - PARÇA 3 KAPANIŞ VE SAĞLIK DOĞRULAMASI */
-- Tablo Sayımları:
SELECT 'Dersler' t, COUNT(*) n FROM dbo.Dersler
UNION ALL SELECT 'DersSaatleri', COUNT(*) FROM dbo.DersSaatleri
UNION ALL SELECT 'Sinavlar', COUNT(*) FROM dbo.Sinavlar
UNION ALL SELECT 'DersSecimleri', COUNT(*) FROM dbo.DersSecimleri
UNION ALL SELECT 'Notlar', COUNT(*) FROM dbo.Notlar
UNION ALL SELECT 'DersNotSonuclari', COUNT(*) FROM dbo.DersNotSonuclari
UNION ALL SELECT 'OgrenciDonemOzetleri', COUNT(*) FROM dbo.OgrenciDonemOzetleri
UNION ALL SELECT 'IslemLoglari', COUNT(*) FROM dbo.IslemLoglari;

-- Bütünlük Kontrolleri (Hepsi 0 dönmeli):
SELECT COUNT(*) AS UyumsuzNot FROM dbo.Notlar n LEFT JOIN dbo.DersSecimleri s ON s.SecimID = n.SecimID WHERE s.SecimID IS NULL;
SELECT COUNT(*) AS UyumsuzSonuc FROM dbo.DersNotSonuclari r JOIN dbo.DersSecimleri s ON s.SecimID = r.SecimID WHERE s.AktifMi = 0;
SELECT COUNT(*) AS HataliAnoGno FROM dbo.OgrenciDonemOzetleri WHERE Ano < 0 OR Ano > 4 OR Gno < 0 OR Gno > 4;
SELECT COUNT(*) AS KontenjanAsimi FROM dbo.Dersler WHERE DoluKontenjan > Kontenjan;



/* CHECKPOINT */

/* UPDATE STEPS FOR GNO */


USE [DersSecimDB];
GO

SET NOCOUNT ON;

BEGIN TRANSACTION;

-- ═════════════════════════════════════════════════════════════════════════════
-- 1. ADIM: GNO < 2.00 OLAN SINAMALI ÖĞRENCİLERİ VE FAZLA DERSLERİ BELİRLE
-- ═════════════════════════════════════════════════════════════════════════════
IF OBJECT_ID('tempdb..#BırakılacakSecimler') IS NOT NULL DROP TABLE #BırakılacakSecimler;

WITH SonGno AS (
    -- Öğrencilerin Dönem 19 öncesindeki en güncel transkript GNO'sunu al
    SELECT 
        o.OgrenciID,
        o.Gno,
        ROW_NUMBER() OVER (PARTITION BY o.OgrenciID ORDER BY o.DonemID DESC) AS rn
    FROM dbo.OgrenciDonemOzetleri o
    WHERE o.DonemID < 19
),
SinamaliOgrenciler AS (
    SELECT OgrenciID, Gno
    FROM SonGno
    WHERE rn = 1 AND Gno < 2.00
),
AktifSecimlerD19 AS (
    -- Sadece Sınamalı öğrencilerin Dönem 19'daki aktif dersleri
    SELECT 
        ds.SecimID,
        ds.OgrenciID,
        ds.DersID,
        d.DersKodu,
        d.DersAd,
        d.Kredi,
        d.ZorunluMu,
        d.OrtakMi,
        so.Gno
    FROM dbo.DersSecimleri ds
    JOIN dbo.Dersler d ON d.DersID = ds.DersID
    JOIN SinamaliOgrenciler so ON so.OgrenciID = ds.OgrenciID
    WHERE ds.DonemID = 19 
      AND ds.AktifMi = 1 
      AND ds.DurumID IN (1, 2)
),
KrediOnceliklendirme AS (
    -- Öncelik: Zorunlu dersler ve bölüm dersleri korunur, seçmeliler/ortaklar önce elenir
    SELECT 
        s.*,
        SUM(s.Kredi) OVER (PARTITION BY s.OgrenciID) AS EskiToplamKredi,
        SUM(s.Kredi) OVER (
            PARTITION BY s.OgrenciID 
            ORDER BY s.ZorunluMu DESC, s.OrtakMi ASC, s.Kredi ASC, s.SecimID ASC
            ROWS UNBOUNDED PRECEDING
        ) AS KümülatifKredi
    FROM AktifSecimlerD19 s
)
-- 24 AKTS sınırını aşan (24'ün üzerine binen) seçimleri ayıkla
SELECT 
    SecimID,
    OgrenciID,
    DersID,
    DersKodu,
    DersAd,
    Kredi,
    Gno,
    EskiToplamKredi
INTO #BırakılacakSecimler
FROM KrediOnceliklendirme
WHERE KümülatifKredi > 24;

-- ═════════════════════════════════════════════════════════════════════════════
-- 2. ADIM: FAZLA DERSLERİ SEÇİMLERDEN TEMİZLE (HİÇ ALINMAMIŞ HALE GETİR)
-- ═════════════════════════════════════════════════════════════════════════════

-- Varsa bu seçimlere ait log referanslarını temizle
DELETE l
FROM dbo.IslemLoglari l
JOIN #BırakılacakSecimler b ON b.SecimID = l.KayitID
WHERE l.TabloAdi = 'DersSecimleri';

-- Ders seçim tablosundan kaldır
DELETE ds
FROM dbo.DersSecimleri ds
JOIN #BırakılacakSecimler b ON b.SecimID = ds.SecimID;

PRINT N'Sınamalı öğrencilerden kaldırılan toplam ders seçimi sayısı: ' + CAST(@@ROWCOUNT AS nvarchar(10));

-- ═════════════════════════════════════════════════════════════════════════════
-- 3. ADIM: DERSLERİN DoluKontenjan DEĞERLERİNİ SENKRONİZE ET
-- ═════════════════════════════════════════════════════════════════════════════
UPDATE d
SET d.DoluKontenjan = ISNULL(g.GercekDolu, 0)
FROM dbo.Dersler d
LEFT JOIN (
    SELECT DersID, COUNT(*) AS GercekDolu
    FROM dbo.DersSecimleri
    WHERE AktifMi = 1 AND DurumID IN (1, 2)
    GROUP BY DersID
) g ON g.DersID = d.DersID
WHERE d.DonemID = 19;

COMMIT TRANSACTION;
GO


/* ADIM 20 */