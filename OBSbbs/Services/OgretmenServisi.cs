using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using System.Data.Entity; // Faz 6 Include işlemleri için eklendi
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;

namespace OBSbbs.Services
{
    public class OgretmenServisi
    {
        // 1. Tüm Öğretmenleri Listele
        public SonucModel<List<OgretmenViewModel>> Listele(bool? sadeceAktifler = null)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var sorgu = db.Ogretmenler.AsQueryable();

                    if (sadeceAktifler.HasValue)
                    {
                        sorgu = sorgu.Where(o => o.AktifMi == sadeceAktifler.Value);
                    }

                    var liste = sorgu
                        .OrderBy(o => o.Bolumler.BolumAd)
                        .ThenBy(o => o.Kullanicilar.Ad)
                        .Select(o => new OgretmenViewModel
                        {
                            OgretmenID = o.OgretmenID,
                            KullaniciID = o.KullaniciID,
                            Ad = o.Kullanicilar.Ad,
                            Soyad = o.Kullanicilar.Soyad,
                            Unvan = o.Unvan,
                            SicilNo = o.SicilNo,
                            BolumID = o.BolumID,
                            BolumAd = o.Bolumler.BolumAd,
                            Eposta = o.Kullanicilar.Eposta,
                            AktifMi = o.AktifMi == true,
                            AktifDanisanSayisi = db.Ogrenciler.Count(ogr => ogr.DanismanID == o.OgretmenID && ogr.AktifMi == true),
                            AktifDersSayisi = db.Dersler.Count(d => d.OgretmenID == o.OgretmenID && d.AktifMi == true)
                        })
                        .ToList();

                    return SonucModel<List<OgretmenViewModel>>.BasariliSonuc(liste);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("OgretmenServisi.Listele sırasında hata.", ex);
                return SonucModel<List<OgretmenViewModel>>.HataSonuc("Öğretmen listesi yüklenirken hata oluştu.");
            }
        }

        // 2. ID'ye Göre Öğretmen Getir (Düzenleme Formu İçin)
        public SonucModel<OgretmenViewModel> GetirById(int ogretmenId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogretmen = db.Ogretmenler.FirstOrDefault(o => o.OgretmenID == ogretmenId);
                    if (ogretmen == null)
                    {
                        return SonucModel<OgretmenViewModel>.HataSonuc("Öğretim görevlisi bulunamadı.");
                    }

                    var model = new OgretmenViewModel
                    {
                        OgretmenID = ogretmen.OgretmenID,
                        KullaniciID = ogretmen.KullaniciID,
                        Ad = ogretmen.Kullanicilar.Ad,
                        Soyad = ogretmen.Kullanicilar.Soyad,
                        Unvan = ogretmen.Unvan,
                        SicilNo = ogretmen.SicilNo,
                        BolumID = ogretmen.BolumID,
                        BolumAd = ogretmen.Bolumler.BolumAd,
                        Eposta = ogretmen.Kullanicilar.Eposta,
                        AktifMi = ogretmen.AktifMi == true
                    };

                    DoldurDropdownlar(model, db);
                    return SonucModel<OgretmenViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"OgretmenServisi.GetirById(OgretmenID={ogretmenId}) sırasında hata.", ex);
                return SonucModel<OgretmenViewModel>.HataSonuc("Öğretmen bilgisi getirilemedi.");
            }
        }

        // 3. 4.4.5: Öğretmen Detay Bilgisi (Danışanlar ve Dersler)
        public SonucModel<OgretmenViewModel> GetirDetay(int ogretmenId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogretmen = db.Ogretmenler.FirstOrDefault(o => o.OgretmenID == ogretmenId);
                    if (ogretmen == null)
                    {
                        return SonucModel<OgretmenViewModel>.HataSonuc("Öğretim görevlisi bulunamadı.");
                    }

                    var model = new OgretmenViewModel
                    {
                        OgretmenID = ogretmen.OgretmenID,
                        KullaniciID = ogretmen.KullaniciID,
                        Ad = ogretmen.Kullanicilar.Ad,
                        Soyad = ogretmen.Kullanicilar.Soyad,
                        Unvan = ogretmen.Unvan,
                        SicilNo = ogretmen.SicilNo,
                        BolumID = ogretmen.BolumID,
                        BolumAd = ogretmen.Bolumler.BolumAd,
                        Eposta = ogretmen.Kullanicilar.Eposta,
                        AktifMi = ogretmen.AktifMi == true,

                        // Danışan Öğrenciler
                        DanisanOgrenciler = db.Ogrenciler
                            .Where(ogr => ogr.DanismanID == ogretmen.OgretmenID)
                            .Select(ogr => new OgretmenDanisanOgrenciViewModel
                            {
                                OgrenciID = ogr.OgrenciID,
                                OgrenciNo = ogr.OgrenciNo,
                                AdSoyad = ogr.Kullanicilar.Ad + " " + ogr.Kullanicilar.Soyad,
                                Sinif = ogr.Sinif.ToString(),
                                Eposta = ogr.Kullanicilar.Eposta,
                                AktifMi = ogr.AktifMi == true
                            }).ToList(),

                        // Verdiği Dersler
                        VerdigiDersler = db.Dersler
                            .Where(d => d.OgretmenID == ogretmen.OgretmenID)
                            .Select(d => new OgretmenDersViewModel
                            {
                                DersID = d.DersID,
                                DersKodu = d.DersKodu,
                                DersAd = d.DersAd,
                                Kredi = d.Kredi,
                                Kontenjan = d.Kontenjan,
                                DoluKontenjan = d.DoluKontenjan,
                                AktifMi = d.AktifMi == true
                            }).ToList()
                    };

                    model.AktifDanisanSayisi = model.DanisanOgrenciler.Count(d => d.AktifMi);
                    model.AktifDersSayisi = model.VerdigiDersler.Count(d => d.AktifMi);

                    return SonucModel<OgretmenViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"OgretmenServisi.GetirDetay(OgretmenID={ogretmenId}) sırasında hata.", ex);
                return SonucModel<OgretmenViewModel>.HataSonuc("Detay bilgisi yüklenirken hata oluştu.");
            }
        }

        // 4. 4.4.2: İki Tabloya Birden Yazma (Transaction Zorunlu)
        public SonucModel Ekle(OgretmenViewModel model, int islemYapanKullaniciId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(model.Parola))
                {
                    return SonucModel.HataSonuc("Yeni öğretmen kaydında parola zorunludur.");
                }

                using (var db = new DersSecimDBEntities())
                {
                    // 1. E-posta Tekillik Kontrolü
                    string epostaGirdisi = (model.Eposta ?? "").Trim().ToLower();
                    if (epostaGirdisi.Contains("@"))
                    {
                        epostaGirdisi = epostaGirdisi.Split('@')[0];
                    }
                    string temizEposta = epostaGirdisi + "@ydcu.edu.tr";

                    if (db.Kullanicilar.Any(k => k.Eposta.ToLower() == temizEposta))
                    {
                        return SonucModel.HataSonuc($"'{temizEposta}' e-posta adresi sistemde zaten kayıtlı.");
                    }

                    // 2. Sicil No Tekillik Kontrolü
                    string temizSicilNo = model.SicilNo.Trim();
                    if (db.Ogretmenler.Any(o => o.SicilNo == temizSicilNo))
                    {
                        return SonucModel.HataSonuc($"'{model.SicilNo}' sicil numarası başka bir öğretmene ait.");
                    }

                    // 3. İki Tablo Atomik Transaction Bloğu
                    using (var tx = db.Database.BeginTransaction())
                    {
                        try
                        {
                            // Adım A: Kullanicilar Tablosuna Ekleme
                            string salt = Guid.NewGuid().ToString("N");
                            string hash = SifreHelper.Hashle(model.Parola, salt);

                            var yeniKullanici = new Kullanicilar
                            {
                                Ad = model.Ad.Trim(),
                                Soyad = model.Soyad.Trim(),
                                Eposta = temizEposta,
                                ParolaSalt = salt,
                                ParolaHash = hash,
                                RolID = (int)RolTipi.OgretimGorevlisi,
                                AktifMi = true,
                                BasarisizGirisSayisi = 0,
                                OlusturmaTarihi = DateTime.Now
                            };

                            db.Kullanicilar.Add(yeniKullanici);
                            db.SaveChanges();

                            // Adım B: Ogretmenler Tablosuna Ekleme
                            var yeniOgretmen = new Ogretmenler
                            {
                                KullaniciID = yeniKullanici.KullaniciID,
                                BolumID = model.BolumID,
                                SicilNo = temizSicilNo,
                                Unvan = model.Unvan.Trim(),
                                AktifMi = true
                            };

                            db.Ogretmenler.Add(yeniOgretmen);
                            db.SaveChanges();

                            tx.Commit();

                            LogHelper.Islem($"[4.4.2] Yeni Öğretmen eklendi: {model.Unvan} {model.Ad} {model.Soyad} (OgretmenID: {yeniOgretmen.OgretmenID}, KullaniciID: {yeniKullanici.KullaniciID}, Ekleyen: {islemYapanKullaniciId})");
                            return SonucModel.BasariliSonuc("Öğretim görevlisi başarıyla sisteme kaydedildi.");
                        }
                        catch (Exception innerEx)
                        {
                            tx.Rollback();
                            LogHelper.Hata("OgretmenServisi.Ekle transaction hatası", innerEx);
                            return SonucModel.HataSonuc("Kayıt sırasında veritabanı hatası oluştu, işlem geri alındı.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("OgretmenServisi.Ekle genel hata", ex);
                return SonucModel.HataSonuc("İşlem gerçekleştirilemedi.");
            }
        }

        // 5. 4.4.3: Öğretmen Güncelleme (Parola Boşsa Değiştirilmez)
        public SonucModel Guncelle(OgretmenViewModel model, int islemYapanKullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogretmen = db.Ogretmenler.FirstOrDefault(o => o.OgretmenID == model.OgretmenID);
                    if (ogretmen == null)
                    {
                        return SonucModel.HataSonuc("Güncellenecek öğretmen kaydı bulunamadı.");
                    }

                    var kullanici = db.Kullanicilar.FirstOrDefault(k => k.KullaniciID == ogretmen.KullaniciID);
                    if (kullanici == null)
                    {
                        return SonucModel.HataSonuc("Öğretmene bağlı kullanıcı hesabı bulunamadı.");
                    }

                    string temizEposta = model.Eposta.Trim().ToLower();
                    if (db.Kullanicilar.Any(k => k.KullaniciID != kullanici.KullaniciID && k.Eposta.ToLower() == temizEposta))
                    {
                        return SonucModel.HataSonuc($"'{model.Eposta}' e-posta adresi başka bir kullanıcı tarafından kullanılıyor.");
                    }

                    string temizSicilNo = model.SicilNo.Trim();
                    if (db.Ogretmenler.Any(o => o.OgretmenID != model.OgretmenID && o.SicilNo == temizSicilNo))
                    {
                        return SonucModel.HataSonuc($"'{model.SicilNo}' sicil numarası başka bir öğretmene ait.");
                    }

                    using (var tx = db.Database.BeginTransaction())
                    {
                        try
                        {
                            kullanici.Ad = model.Ad.Trim();
                            kullanici.Soyad = model.Soyad.Trim();
                            kullanici.Eposta = temizEposta;

                            if (!string.IsNullOrWhiteSpace(model.Parola))
                            {
                                string yeniSalt = Guid.NewGuid().ToString("N");
                                kullanici.ParolaSalt = yeniSalt;
                                kullanici.ParolaHash = SifreHelper.Hashle(model.Parola, yeniSalt);
                            }

                            ogretmen.BolumID = model.BolumID;
                            ogretmen.SicilNo = temizSicilNo;
                            ogretmen.Unvan = model.Unvan.Trim();

                            db.SaveChanges();
                            tx.Commit();

                            LogHelper.Islem($"Öğretmen güncellendi: {ogretmen.Unvan} {kullanici.Ad} {kullanici.Soyad} (OgretmenID: {ogretmen.OgretmenID}, Güncelleyen: {islemYapanKullaniciId})");
                            return SonucModel.BasariliSonuc("Öğretmen bilgileri başarıyla güncellendi.");
                        }
                        catch (Exception innerEx)
                        {
                            tx.Rollback();
                            LogHelper.Hata($"OgretmenServisi.Guncelle transaction hatası (OgretmenID={model.OgretmenID})", innerEx);
                            return SonucModel.HataSonuc("Güncelleme sırasında hata oluştu, işlem geri alındı.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"OgretmenServisi.Guncelle genel hata (OgretmenID={model.OgretmenID})", ex);
                return SonucModel.HataSonuc("İşlem gerçekleştirilemedi.");
            }
        }

        // 6. 4.4.4: BR-11 Devir Kuralı ile Pasifleştirme
        public SonucModel Pasiflestir(int ogretmenId, int islemYapanKullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogretmen = db.Ogretmenler.FirstOrDefault(o => o.OgretmenID == ogretmenId);
                    if (ogretmen == null)
                    {
                        return SonucModel.HataSonuc("Öğretim görevlisi bulunamadı.");
                    }

                    int aktifDanisan = db.Ogrenciler.Count(ogr => ogr.DanismanID == ogretmenId && ogr.AktifMi == true);
                    int aktifDers = db.Dersler.Count(d => d.OgretmenID == ogretmenId && d.AktifMi == true);

                    if (aktifDanisan > 0 || aktifDers > 0)
                    {
                        return SonucModel.HataSonuc(
                            $"[BR-11] Bu öğretim görevlisi pasife alınamaz! Üzerinde {aktifDanisan} aktif danışan öğrenci ve {aktifDers} aktif ders bulunmaktadır. Lütfen önce devir işlemlerini tamamlayınız.");
                    }

                    using (var tx = db.Database.BeginTransaction())
                    {
                        try
                        {
                            ogretmen.AktifMi = false;
                            if (ogretmen.Kullanicilar != null)
                            {
                                ogretmen.Kullanicilar.AktifMi = false;
                            }

                            db.SaveChanges();
                            tx.Commit();

                            LogHelper.Islem($"[BR-11] Öğretmen pasife alındı: OgretmenID={ogretmenId}, KullaniciID={ogretmen.KullaniciID} (İşlem Yapan: {islemYapanKullaniciId})");
                            return SonucModel.BasariliSonuc("Öğretim görevlisi ve kullanıcı hesabı başarıyla pasife alındı.");
                        }
                        catch (Exception innerEx)
                        {
                            tx.Rollback();
                            LogHelper.Hata($"OgretmenServisi.Pasiflestir transaction hatası (OgretmenID={ogretmenId})", innerEx);
                            return SonucModel.HataSonuc("Pasife alma işlemi geri alındı.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"OgretmenServisi.Pasiflestir genel hata (OgretmenID={ogretmenId})", ex);
                return SonucModel.HataSonuc("İşlem gerçekleştirilemedi.");
            }
        }

        // 6.2: Öğretmeni Yeniden Aktifleştir
        public SonucModel Aktiflestir(int ogretmenId, int islemYapanKullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogretmen = db.Ogretmenler.FirstOrDefault(o => o.OgretmenID == ogretmenId);
                    if (ogretmen == null)
                    {
                        return SonucModel.HataSonuc("Öğretim görevlisi bulunamadı.");
                    }

                    using (var tx = db.Database.BeginTransaction())
                    {
                        try
                        {
                            ogretmen.AktifMi = true;
                            if (ogretmen.Kullanicilar != null)
                            {
                                ogretmen.Kullanicilar.AktifMi = true;
                            }

                            db.SaveChanges();
                            tx.Commit();

                            LogHelper.Islem($"Öğretmen yeniden aktifleştirildi: OgretmenID={ogretmenId}, KullaniciID={ogretmen.KullaniciID} (İşlem Yapan: {islemYapanKullaniciId})");
                            return SonucModel.BasariliSonuc("Öğretim görevlisi ve kullanıcı hesabı yeniden aktifleştirildi.");
                        }
                        catch (Exception innerEx)
                        {
                            tx.Rollback();
                            LogHelper.Hata($"OgretmenServisi.Aktiflestir transaction hatası (OgretmenID={ogretmenId})", innerEx);
                            return SonucModel.HataSonuc("Aktifleştirme işlemi geri alındı.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"OgretmenServisi.Aktiflestir genel hata (OgretmenID={ogretmenId})", ex);
                return SonucModel.HataSonuc("İşlem gerçekleştirilemedi.");
            }
        }

        // 7. Dropdown Yardımcısı
        public void DoldurDropdownlar(OgretmenViewModel model, DersSecimDBEntities db = null)
        {
            bool kendiDbAcildi = false;
            if (db == null)
            {
                db = new DersSecimDBEntities();
                kendiDbAcildi = true;
            }

            try
            {
                model.BolumlerListesi = db.Bolumler
                    .Where(b => b.AktifMi == true)
                    .OrderBy(b => b.BolumAd)
                    .Select(b => new SelectListItem
                    {
                        Value = b.BolumID.ToString(),
                        Text = b.BolumAd
                    }).ToList();

                model.UnvanlarListesi = new List<SelectListItem>
                {
                    new SelectListItem { Text = "Prof. Dr.", Value = "Prof. Dr." },
                    new SelectListItem { Text = "Doç. Dr.", Value = "Doç. Dr." },
                    new SelectListItem { Text = "Dr. Öğr. Üyesi", Value = "Dr. Öğr. Üyesi" },
                    new SelectListItem { Text = "Öğr. Gör.", Value = "Öğr. Gör." },
                    new SelectListItem { Text = "Arş. Gör.", Value = "Arş. Gör." }
                };
            }
            finally
            {
                if (kendiDbAcildi)
                {
                    db.Dispose();
                }
            }
        }

        // =====================================================================
        // FAZ 6: DANIŞMAN PANELİ VE ONAY MEKANİZMASI (DASHBOARD VE LİSTE A)
        // =====================================================================

        // 6.1.1: Dashboard Özet Kartları
        public SonucModel<OgretmenDashboardViewModel> GetirDashboard(int ogretmenKullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogretmen = db.Ogretmenler.FirstOrDefault(o => o.KullaniciID == ogretmenKullaniciId && o.AktifMi == true);
                    if (ogretmen == null) return SonucModel<OgretmenDashboardViewModel>.HataSonuc("Öğretmen kaydı bulunamadı.");

                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                    int donemId = aktifDonem != null ? aktifDonem.DonemID : 0;

                    var model = new OgretmenDashboardViewModel();

                    // Danışan İstatistikleri
                    var danisanlar = db.Ogrenciler.Where(o => o.DanismanID == ogretmen.OgretmenID && o.AktifMi == true).ToList();
                    var danisanIdListesi = danisanlar.Select(o => o.OgrenciID).ToList();

                    model.ToplamDanisanSayisi = danisanlar.Count;

                    // Bu dönemki seçim istatistikleri
                    var buDonemkiSecimler = db.DersSecimleri
                        .Where(ds => ds.DonemID == donemId && ds.AktifMi == true && danisanIdListesi.Contains(ds.OgrenciID))
                        .ToList();

                    byte bekliyor = (byte)SecimDurumu.Bekliyor;
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;
                    byte reddedildi = (byte)SecimDurumu.Reddedildi;

                    model.OnayBekleyenSecimSayisi = buDonemkiSecimler.Count(s => s.DurumID == bekliyor);
                    model.OnaylananSecimSayisi = buDonemkiSecimler.Count(s => s.DurumID == onaylandi);
                    model.ReddedilenSecimSayisi = buDonemkiSecimler.Count(s => s.DurumID == reddedildi);

                    return SonucModel<OgretmenDashboardViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"OgretmenServisi.GetirDashboard(KullaniciID={ogretmenKullaniciId}) hatası.", ex);
                return SonucModel<OgretmenDashboardViewModel>.HataSonuc("Dashboard bilgileri yüklenirken hata oluştu.");
            }
        }

        // 6.1.2.1: Liste A - Dersimi Seçen Öğrenciler (Salt Okunur)
        public SonucModel<List<DersimiSecenOgrenciViewModel>> GetirDersimiSecenler(int ogretmenKullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogretmen = db.Ogretmenler.FirstOrDefault(o => o.KullaniciID == ogretmenKullaniciId && o.AktifMi == true);
                    if (ogretmen == null) return SonucModel<List<DersimiSecenOgrenciViewModel>>.HataSonuc("Öğretmen bulunamadı.");

                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                    if (aktifDonem == null) return SonucModel<List<DersimiSecenOgrenciViewModel>>.BasariliSonuc(new List<DersimiSecenOgrenciViewModel>());

                    // Sadece bu öğretmenin verdiği derslere yapılmış, aktif ve iptal edilmemiş seçimler
                    var secimler = db.DersSecimleri
                        .Include(ds => ds.Dersler)
                        .Include(ds => ds.Ogrenciler.Kullanicilar)
                        .Include(ds => ds.Ogrenciler.Bolumler)
                        .Where(ds => ds.Dersler.OgretmenID == ogretmen.OgretmenID
                                  && ds.DonemID == aktifDonem.DonemID
                                  && ds.AktifMi == true)
                        .OrderBy(ds => ds.Dersler.DersKodu)
                        .ThenBy(ds => ds.Ogrenciler.OgrenciNo)
                        .ToList();

                    var liste = secimler.Select(s => new DersimiSecenOgrenciViewModel
                    {
                        DersKoduVeAd = $"{s.Dersler.DersKodu} - {s.Dersler.DersAd}",
                        OgrenciNo = s.Ogrenciler.OgrenciNo,
                        AdSoyad = $"{s.Ogrenciler.Kullanicilar.Ad} {s.Ogrenciler.Kullanicilar.Soyad}",
                        Bolum = s.Ogrenciler.Bolumler != null ? s.Ogrenciler.Bolumler.BolumAd : "Bölüm Tanımsız",
                        SecimTarihi = s.SecimTarihi,
                        DurumMetni = ((SecimDurumu)s.DurumID).ToAciklama(),
                        DurumCss = ((SecimDurumu)s.DurumID).ToRozetCss()
                    }).ToList();

                    return SonucModel<List<DersimiSecenOgrenciViewModel>>.BasariliSonuc(liste);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"OgretmenServisi.GetirDersimiSecenler(KullaniciID={ogretmenKullaniciId}) hatası.", ex);
                return SonucModel<List<DersimiSecenOgrenciViewModel>>.HataSonuc("Liste yüklenirken hata oluştu.");
            }
        }

        // 6.2: Danışan Listesi (Liste B)
        public SonucModel<List<DanisanOgrenciViewModel>> GetirDanisanlar(int ogretmenKullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogretmen = db.Ogretmenler.FirstOrDefault(o => o.KullaniciID == ogretmenKullaniciId && o.AktifMi == true);
                    if (ogretmen == null) return SonucModel<List<DanisanOgrenciViewModel>>.HataSonuc("Öğretmen bulunamadı.");

                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                    int donemId = aktifDonem != null ? aktifDonem.DonemID : 0;

                    byte bekliyor = (byte)SecimDurumu.Bekliyor;
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;

                    // Yalnızca bu öğretmenin danışmanı olduğu aktif öğrenciler
                    var danisanlar = db.Ogrenciler
                        .Include(o => o.Kullanicilar)
                        .Where(o => o.DanismanID == ogretmen.OgretmenID && o.AktifMi == true)
                        .ToList();

                    var danisanIdListesi = danisanlar.Select(o => o.OgrenciID).ToList();

                    // Bu öğrencilerin aktif dönemdeki seçimleri
                    var secimler = db.DersSecimleri
                        .Include(ds => ds.Dersler)
                        .Where(ds => ds.DonemID == donemId && ds.AktifMi == true && danisanIdListesi.Contains(ds.OgrenciID))
                        .ToList();

                    var liste = new List<DanisanOgrenciViewModel>();

                    foreach (var ogr in danisanlar)
                    {
                        var ogrSecimler = secimler.Where(s => s.OgrenciID == ogr.OgrenciID).ToList();

                        liste.Add(new DanisanOgrenciViewModel
                        {
                            OgrenciID = ogr.OgrenciID,
                            OgrenciNo = ogr.OgrenciNo,
                            AdSoyad = $"{ogr.Kullanicilar.Ad} {ogr.Kullanicilar.Soyad}",
                            Sinif = ogr.Sinif,
                            // Kredi ve Ders Sayısı hesabında reddedilenler sayılmaz
                            SecilenDersSayisi = ogrSecimler.Count(s => s.DurumID == bekliyor || s.DurumID == onaylandi),
                            ToplamKredi = ogrSecimler.Where(s => s.DurumID == bekliyor || s.DurumID == onaylandi).Sum(s => (int?)s.Dersler.Kredi) ?? 0,
                            BekleyenOnaySayisi = ogrSecimler.Count(s => s.DurumID == bekliyor)
                        });
                    }

                    // Varsayılan sıralama: Numaraya göre
                    return SonucModel<List<DanisanOgrenciViewModel>>.BasariliSonuc(liste.OrderBy(x => x.OgrenciNo).ToList());
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"OgretmenServisi.GetirDanisanlar(KullaniciID={ogretmenKullaniciId}) hatası.", ex);
                return SonucModel<List<DanisanOgrenciViewModel>>.HataSonuc("Danışan listesi yüklenirken hata oluştu.");
            }
        }
    }
}