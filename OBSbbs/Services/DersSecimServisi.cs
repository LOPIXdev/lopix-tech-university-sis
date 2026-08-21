using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;

namespace OBSbbs.Services
{
    public class DersSecimServisi
    {
        // 5.2.3: Kredi Hesaplama Kuralları (BR-06)
        public int KrediHesapla(int ogrenciId, int donemId, DersSecimDBEntities db)
        {
            byte bekliyor = (byte)SecimDurumu.Bekliyor;
            byte onaylandi = (byte)SecimDurumu.Onaylandi;

            int toplamKredi = db.DersSecimleri
                .Where(ds => ds.OgrenciID == ogrenciId && ds.DonemID == donemId && ds.AktifMi == true)
                .Where(ds => ds.DurumID == bekliyor || ds.DurumID == onaylandi)
                .Sum(ds => (int?)ds.Dersler.Kredi) ?? 0;

            return toplamKredi;
        }

        // 5.2.1: 9 Adımlı Doğrulama Zinciri ve Atomik Ders Seçim Motoru
        public SonucModel DersSec(int ogrenciId, int dersId, int oturumdakiKullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    // 5.2.1.1 / Adım 1: Oturum ve Kimlik Doğrulaması (IDOR - BR-13)
                    var ogr = db.Ogrenciler
                        .Include(o => o.Kullanicilar)
                        .FirstOrDefault(o => o.OgrenciID == ogrenciId);

                    // Değişiklik: null durumu ile yetki durumunu ayırdık
                    if (ogr == null || ogr.KullaniciID != oturumdakiKullaniciId)
                    {
                        return SonucModel.HataSonuc("[BR-13] Yetkisiz işlem: Yalnızca kendi adınıza ders seçimi yapabilirsiniz.");
                    }

                    // 5.2.1.2 / Adım 2: Aktif Dönem Kontrolü (BR-01)
                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                    if (aktifDonem == null)
                    {
                        return SonucModel.HataSonuc("[BR-01] Sistemde aktif bir akademik dönem bulunmamaktadır.");
                    }

                    // 5.2.1.3 / Adım 3: Seçim Penceresi ve Manuel Kilit Kontrolü (BR-02)
                    if (aktifDonem.SecimManuelKapali == true)
                    {
                        return SonucModel.HataSonuc("[BR-02] Ders seçim işlemleri yönetim tarafından geçici olarak durdurulmuştur.");
                    }

                    var simdi = DateTime.Now;
                    if (!aktifDonem.SecimBaslangicTarihi.HasValue || !aktifDonem.SecimBitisTarihi.HasValue ||
                        simdi < aktifDonem.SecimBaslangicTarihi.Value || simdi > aktifDonem.SecimBitisTarihi.Value)
                    {
                        return SonucModel.HataSonuc("[BR-02] Ders seçim süresi dışındasınız. Seçim penceresi kapalıdır.");
                    }

                    // 5.2.1.4 / Adım 4: Öğrenci Durumu ve Danışman Kontrolü (BR-03)
                    if (!ogr.AktifMi || ogr.Kullanicilar.AktifMi == false)
                    {
                        return SonucModel.HataSonuc("[BR-03] Öğrenci kaydınız pasif durumda olduğu için ders seçimi yapamazsınız.");
                    }

                    if (!ogr.DanismanID.HasValue || ogr.DanismanID <= 0)
                    {
                        return SonucModel.HataSonuc("[BR-03] Akademik danışmanınız atanmadığı için ders seçimi yapamazsınız.");
                    }

                    // 5.2.1.5 / Adım 5: Ders Geçerliliği ve Bölüm Uyumu (BR-05)
                    var secilecekDers = db.Dersler
                        .Include(d => d.DersSaatleri)
                        .FirstOrDefault(d => d.DersID == dersId);

                    if (secilecekDers == null || !secilecekDers.AktifMi)
                    {
                        return SonucModel.HataSonuc("[BR-05] Seçilmek istenen ders sistemde bulunamadı veya pasif durumda.");
                    }

                    if (secilecekDers.DonemID != aktifDonem.DonemID)
                    {
                        return SonucModel.HataSonuc("[BR-05] Bu ders aktif akademik döneme ait değildir.");
                    }

                    if (secilecekDers.BolumID != ogr.BolumID && !secilecekDers.OrtakMi)
                    {
                        return SonucModel.HataSonuc("[BR-05] Bu ders sizin bölümünüze ait değildir.");
                    }

                    // 5.2.1.6 / Adım 6: Mükerrer Seçim Kontrolü (BR-04)
                    byte bekliyor = (byte)SecimDurumu.Bekliyor;
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;

                    bool dahaOnceSecilmis = db.DersSecimleri.Any(ds =>
                        ds.OgrenciID == ogrenciId &&
                        ds.DersID == dersId &&
                        ds.DonemID == aktifDonem.DonemID &&
                        ds.AktifMi == true &&
                        (ds.DurumID == bekliyor || ds.DurumID == onaylandi));

                    if (dahaOnceSecilmis)
                    {
                        return SonucModel.HataSonuc($"[BR-04] '{secilecekDers.DersKodu}' kodlu dersi bu dönem zaten seçtiniz.");
                    }

                    // 5.2.1.7 / Adım 7: Kredi Limiti Kontrolü (BR-06)
                    int mevcutKredi = KrediHesapla(ogrenciId, aktifDonem.DonemID, db);
                    if (mevcutKredi + secilecekDers.Kredi > Sabitler.MAKSIMUM_KREDI)
                    {
                        return SonucModel.HataSonuc(
                            $"[BR-06] Kredi limitini ({Sabitler.MAKSIMUM_KREDI} Kredi) aşıyorsunuz! Mevcut: {mevcutKredi} Kredi, Ders: {secilecekDers.Kredi} Kredi.");
                    }

                    // 5.2.1.8 / Adım 8: Saat Çakışması Kontrolü (BR-07 & 5.2.2)
                    var seciliDersIdler = db.DersSecimleri
                        .Where(ds => ds.OgrenciID == ogrenciId && ds.DonemID == aktifDonem.DonemID && ds.AktifMi == true && (ds.DurumID == bekliyor || ds.DurumID == onaylandi))
                        .Select(ds => ds.DersID)
                        .ToList();

                    var mevcutDersSaatleri = db.DersSaatleri
                        .Include(ds => ds.Dersler)
                        .Where(ds => seciliDersIdler.Contains(ds.DersID))
                        .ToList();

                    var yeniDersSaatleri = secilecekDers.DersSaatleri.ToList();

                    foreach (var yeniSaat in yeniDersSaatleri)
                    {
                        foreach (var mevcutSaat in mevcutDersSaatleri)
                        {
                            if (SaatCakismaHelper.CakisiyorMu(mevcutSaat, yeniSaat))
                            {
                                string gunAdi = Enum.GetName(typeof(GunTipi), (GunTipi)yeniSaat.Gun);
                                return SonucModel.HataSonuc(
                                    $"[BR-07] Saat Çakışması: '{secilecekDers.DersKodu}' dersi ile daha önce seçtiğiniz '{mevcutSaat.Dersler.DersKodu}' dersi {gunAdi} günü ({mevcutSaat.BaslangicSaati:hh\\:mm}-{mevcutSaat.BitisSaati:hh\\:mm}) çakışmaktadır.");
                            }
                        }
                    }
                }

                // 5.2.1.9 / Adım 9: Kontenjan Güncelleme ve Atomik Kayıt (BR-08 & Concurrency Koruması)
                return IslemCalistirici.TransactionIle(txDb =>
                {
                    // ADR 2.7: Race condition'a karşı atomik SQL UPDATE
                    int etkilenenSatir = txDb.Database.ExecuteSqlCommand(
                        "UPDATE dbo.Dersler SET DoluKontenjan = DoluKontenjan + 1 WHERE DersID = @p0 AND DoluKontenjan < Kontenjan",
                        dersId);

                    if (etkilenenSatir == 0)
                    {
                        return SonucModel.HataSonuc("[BR-08] Dersin kontenjanı az önce doldu veya yetersizdir.");
                    }

                    var aktifDonem = txDb.Donemler.First(d => d.AktifMi == true);
                    var ders = txDb.Dersler.Find(dersId);

                    var yeniSecim = new DersSecimleri
                    {
                        OgrenciID = ogrenciId,
                        DersID = dersId,
                        DonemID = aktifDonem.DonemID,
                        SecimTarihi = DateTime.Now,
                        DurumID = (byte)SecimDurumu.Bekliyor,
                        AktifMi = true
                    };

                    txDb.DersSecimleri.Add(yeniSecim);
                    txDb.SaveChanges();

                    // Denetim İzi (Audit Log)
                    DenetimHelper.Yaz(
                        txDb,
                        oturumdakiKullaniciId,
                        IslemTipi.DersSecimi,
                        "DersSecimleri",
                        yeniSecim.SecimID,
                        $"Öğrenci (ID={ogrenciId}) '{ders.DersKodu} - {ders.DersAd}' dersini başarıyla seçti.");

                    return SonucModel.BasariliSonuc($"'{ders.DersKodu} - {ders.DersAd}' dersi başarıyla seçildi.");
                });
            }
            catch (DbUpdateException ex)
            {
                var sqlEx = ex.GetBaseException() as SqlException;
                if (sqlEx != null && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
                {
                    return SonucModel.HataSonuc("[BR-04] Bu dersi zaten seçtiniz (Çift işlem engellendi).");
                }

                LogHelper.Hata("DersSecimServisi.DersSec veritabanı kısıt hatası", ex);
                return SonucModel.HataSonuc("Ders seçimi sırasında bir veritabanı kısıt hatası oluştu.");
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"DersSecimServisi.DersSec(OgrenciID={ogrenciId}, DersID={dersId}) sırasında beklenmeyen hata.", ex);
                return SonucModel.HataSonuc("Ders seçimi sırasında beklenmeyen bir sistem hatası oluştu.");
            }
        }

        // 5.3.1 & 5.3.3: Seçilebilir Dersler Listesini Hazırlama
        public SonucModel<DersSecimViewModel> GetirSecilebilirDersler(int ogrenciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogr = db.Ogrenciler.FirstOrDefault(o => o.OgrenciID == ogrenciId);
                    if (ogr == null) return SonucModel<DersSecimViewModel>.HataSonuc("Öğrenci bulunamadı.");

                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                    if (aktifDonem == null) return SonucModel<DersSecimViewModel>.HataSonuc("Aktif dönem bulunmuyor.");

                    var model = new DersSecimViewModel
                    {
                        DonemBilgisi = aktifDonem.DonemAd,
                        MevcutToplamKredi = KrediHesapla(ogrenciId, aktifDonem.DonemID, db)
                    };

                    // 5.3.8: Seçim Penceresi Kontrolü
                    var simdi = DateTime.Now;
                    if (aktifDonem.SecimManuelKapali == true)
                    {
                        model.SecimAcikMi = false;
                        model.KapanmaMesaji = "Seçim işlemleri yönetim tarafından geçici olarak durdurulmuştur.";
                    }
                    else if (aktifDonem.SecimBaslangicTarihi.HasValue && simdi < aktifDonem.SecimBaslangicTarihi.Value)
                    {
                        model.SecimAcikMi = false;
                        model.KapanmaMesaji = "Ders seçim dönemi henüz başlamamıştır.";
                    }
                    else if (aktifDonem.SecimBitisTarihi.HasValue && simdi > aktifDonem.SecimBitisTarihi.Value)
                    {
                        model.SecimAcikMi = false;
                        model.KapanmaMesaji = "Ders seçim süresi sona ermiştir.";
                    }
                    else
                    {
                        model.SecimAcikMi = true;
                    }

                    // Öğrencinin ZATEN seçtiği (Bekliyor veya Onaylandı) derslerin ID'leri (5.3.3.2)
                    byte bekliyor = (byte)SecimDurumu.Bekliyor;
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;

                    var seciliDersIdler = db.DersSecimleri
                        .Where(ds => ds.OgrenciID == ogrenciId && ds.DonemID == aktifDonem.DonemID && ds.AktifMi == true)
                        .Where(ds => ds.DurumID == bekliyor || ds.DurumID == onaylandi)
                        .Select(ds => ds.DersID)
                        .ToList();

                    // 5.3.3: Listeleme Filtresi (Aktif dönem, Öğrencinin bölümü VEYA Ortak Ders, Aktif Ders)
                    var dersler = db.Dersler
                        .Include(d => d.Ogretmenler.Kullanicilar)
                        .Include(d => d.DersSaatleri)
                        .Where(d => d.DonemID == aktifDonem.DonemID && d.AktifMi == true && (d.BolumID == ogr.BolumID || d.OrtakMi == true))
                        .OrderBy(d => d.Sinif).ThenBy(d => d.DersKodu)
                        .ToList();

                    foreach (var ders in dersler)
                    {
                        // 5.3.2: Gün/Saat bloklarını string olarak birleştirme
                        var saatlerListesi = new List<string>();
                        foreach (var saat in ders.DersSaatleri.OrderBy(s => s.Gun).ThenBy(s => s.BaslangicSaati))
                        {
                            string gunAd = Enum.GetName(typeof(GunTipi), (GunTipi)saat.Gun);
                            saatlerListesi.Add($"{gunAd} {saat.BaslangicSaati:hh\\:mm}-{saat.BitisSaati:hh\\:mm}");
                        }

                        model.SecilebilirDersler.Add(new SecilebilirDersViewModel
                        {
                            DersID = ders.DersID,
                            DersKodu = ders.DersKodu,
                            DersAd = ders.DersAd,
                            OgretmenAd = ders.Ogretmenler != null ? $"{ders.Ogretmenler.Unvan} {ders.Ogretmenler.Kullanicilar.Ad} {ders.Ogretmenler.Kullanicilar.Soyad}" : "Atanmamış",
                            Kredi = ders.Kredi,
                            Kontenjan = ders.Kontenjan,
                            DoluKontenjan = ders.DoluKontenjan,
                            GunSaatBilgisi = saatlerListesi.Any() ? string.Join(", ", saatlerListesi) : "Saat Tanımsız",
                            ZatenSecildiMi = seciliDersIdler.Contains(ders.DersID) // 5.3.3.2 Kuralı
                        });
                    }

                    return SonucModel<DersSecimViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"DersSecimServisi.GetirSecilebilirDersler(OgrenciID={ogrenciId}) hatası.", ex);
                return SonucModel<DersSecimViewModel>.HataSonuc("Ders listesi yüklenirken sistem hatası oluştu.");
            }
        }

        // 5.4.1 - 5.4.4: Öğrencinin Seçtiği Dersleri Listeleme Motoru
        public SonucModel<SecilenDerslerViewModel> GetirSecilenDersler(int ogrenciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                    if (aktifDonem == null) return SonucModel<SecilenDerslerViewModel>.HataSonuc("Aktif dönem bulunmuyor.");

                    var model = new SecilenDerslerViewModel
                    {
                        DonemBilgisi = aktifDonem.DonemAd,
                        ToplamKredi = KrediHesapla(ogrenciId, aktifDonem.DonemID, db)
                    };

                    // Bırakma işlemleri için seçim penceresi kontrolü
                    var simdi = DateTime.Now;
                    model.SecimAcikMi = !(aktifDonem.SecimManuelKapali == true ||
                                          (aktifDonem.SecimBaslangicTarihi.HasValue && simdi < aktifDonem.SecimBaslangicTarihi.Value) ||
                                          (aktifDonem.SecimBitisTarihi.HasValue && simdi > aktifDonem.SecimBitisTarihi.Value));

                    // 5.4.1: Sadece bu döneme ait olan, soft delete yapılmamış kayıtlar
                    var secimler = db.DersSecimleri
                        .Include(ds => ds.Dersler.Ogretmenler.Kullanicilar)
                        .Include(ds => ds.Dersler.DersSaatleri)
                        .Where(ds => ds.OgrenciID == ogrenciId && ds.DonemID == aktifDonem.DonemID && ds.AktifMi == true)
                        .OrderByDescending(ds => ds.SecimTarihi)
                        .ToList();

                    byte bekliyor = (byte)SecimDurumu.Bekliyor;
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;

                    foreach (var secim in secimler)
                    {
                        var saatler = new List<string>();
                        foreach (var saat in secim.Dersler.DersSaatleri.OrderBy(s => s.Gun).ThenBy(s => s.BaslangicSaati))
                        {
                            string gunAd = Enum.GetName(typeof(GunTipi), (GunTipi)saat.Gun);
                            saatler.Add($"{gunAd} {saat.BaslangicSaati:hh\\:mm}-{saat.BitisSaati:hh\\:mm}");
                        }

                        model.Dersler.Add(new SecilenDersDetayViewModel
                        {
                            SecimID = secim.SecimID,
                            DersKodu = secim.Dersler.DersKodu,
                            DersAd = secim.Dersler.DersAd,
                            OgretmenAd = secim.Dersler.Ogretmenler != null ? $"{secim.Dersler.Ogretmenler.Unvan} {secim.Dersler.Ogretmenler.Kullanicilar.Ad} {secim.Dersler.Ogretmenler.Kullanicilar.Soyad}" : "Atanmamış",
                            Kredi = secim.Dersler.Kredi,
                            GunSaatBilgisi = saatler.Any() ? string.Join(", ", saatler) : "Saat Tanımsız",
                            SecimTarihi = secim.SecimTarihi,
                            DurumID = secim.DurumID,
                            DurumMetni = Enum.GetName(typeof(SecimDurumu), secim.DurumID),
                            RedNedeni = secim.RedNedeni,
                            // 5.4.5.1: Sadece "Bekliyor" durumundaki dersler pencere açıksa bırakılabilir.
                            BirakilabilirMi = model.SecimAcikMi && secim.DurumID == bekliyor
                        });
                    }

                    // 5.4.4: Sadece Bekliyor ve Onaylandı durumundaki derslerin sayısı (Reddedilenler sayılmaz)
                    model.ToplamDersSayisi = secimler.Count(s => s.DurumID == bekliyor || s.DurumID == onaylandi);

                    return SonucModel<SecilenDerslerViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"DersSecimServisi.GetirSecilenDersler(OgrenciID={ogrenciId}) hatası.", ex);
                return SonucModel<SecilenDerslerViewModel>.HataSonuc("Seçilen dersler yüklenirken sistem hatası oluştu.");
            }
        }

        // 5.4.5: Ders Bırakma (Silme) İşlemi Motoru - BR-09
        public SonucModel DersBirak(int secimId, int ogrenciId, int kullaniciId)
        {
            try
            {
                return IslemCalistirici.TransactionIle(db =>
                {
                    var secim = db.DersSecimleri
                        .Include(ds => ds.Dersler)
                        .FirstOrDefault(ds => ds.SecimID == secimId && ds.AktifMi == true);

                    if (secim == null) return SonucModel.HataSonuc("Ders seçimi bulunamadı veya daha önce iptal edilmiş.");
                    if (secim.OgrenciID != ogrenciId) return SonucModel.HataSonuc("[BR-13] Yetkisiz işlem: Sadece kendi seçtiğiniz dersleri bırakabilirsiniz.");

                    // 5.4.5.1 / BR-09 Kuralı: Sadece "Bekliyor" durumundaki dersler bırakılabilir.
                    if (secim.DurumID != (byte)SecimDurumu.Bekliyor)
                    {
                        return SonucModel.HataSonuc("[BR-09] Yalnızca 'Bekliyor' durumundaki dersleri bırakabilirsiniz. Onaylanmış veya reddedilmiş dersler silinemez.");
                    }

                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                    var simdi = DateTime.Now;

                    if (aktifDonem == null || aktifDonem.SecimManuelKapali == true ||
                       (aktifDonem.SecimBaslangicTarihi.HasValue && simdi < aktifDonem.SecimBaslangicTarihi.Value) ||
                       (aktifDonem.SecimBitisTarihi.HasValue && simdi > aktifDonem.SecimBitisTarihi.Value))
                    {
                        return SonucModel.HataSonuc("[BR-09] Ders seçim işlemleri kapalı olduğu için ders bırakamazsınız.");
                    }

                    // 5.4.5.2: Soft Delete ve Kontenjanın Atomik Olarak Geri Verilmesi
                    secim.AktifMi = false;
                    secim.BirakmaTarihi = DateTime.Now;
                    secim.BirakanKullaniciID = kullaniciId;

                    if (secim.Dersler.DoluKontenjan > 0)
                    {
                        secim.Dersler.DoluKontenjan -= 1;
                    }

                    db.SaveChanges();

                    // 5.4.5.4: Denetim Logu
                    DenetimHelper.Yaz(db, kullaniciId, IslemTipi.DersSecimi, "DersSecimleri", secim.SecimID,
                                      $"Öğrenci '{secim.Dersler.DersKodu}' kodlu ders seçimini iptal etti. Kontenjan iade edildi.");

                    return SonucModel.BasariliSonuc($"'{secim.Dersler.DersKodu}' kodlu ders başarıyla bırakıldı.");
                });
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"DersSecimServisi.DersBirak(SecimID={secimId}) hatası.", ex);
                return SonucModel.HataSonuc("Ders bırakma işlemi sırasında sistem hatası oluştu.");
            }
        }
    }
}