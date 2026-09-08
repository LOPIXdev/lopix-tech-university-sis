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

        // 3. 4.4.5 + FXF: Öğretmen Akademik Profil Detayı (kimlik + KPI + dersler + danışanlar + haftalık program).
        //    Şemaya dokunulmaz; tüm veriler mevcut ilişkiler üzerinden birkaç toplu sorguyla (N+1 yok) toplanır.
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

                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                    int aktifDonemId = aktifDonem != null ? aktifDonem.DonemID : 0;

                    byte bekliyor = (byte)SecimDurumu.Bekliyor;
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;
                    byte reddedildi = (byte)SecimDurumu.Reddedildi;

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
                        FakulteAd = ogretmen.Bolumler != null && ogretmen.Bolumler.Fakulteler != null
                            ? ogretmen.Bolumler.Fakulteler.FakulteAd
                            : null,
                        Eposta = ogretmen.Kullanicilar.Eposta,
                        AktifMi = ogretmen.AktifMi == true,
                        Telefon = ogretmen.Kullanicilar.Telefon,
                        SistemeKayitTarihi = ogretmen.Kullanicilar.OlusturmaTarihi,
                        SonGirisTarihi = ogretmen.Kullanicilar.SonGirisTarihi,
                        AktifDonemAd = aktifDonem != null ? aktifDonem.DonemAd : null
                    };

                    // ---- Öğretmenin dersleri (tüm dönemler; mevcut davranış korunur) ----
                    var dersHam = db.Dersler
                        .Where(d => d.OgretmenID == ogretmen.OgretmenID)
                        .Select(d => new
                        {
                            d.DersID,
                            d.DersKodu,
                            d.DersAd,
                            d.Kredi,
                            d.Kontenjan,
                            d.DoluKontenjan,
                            d.AktifMi,
                            d.Sinif,
                            d.DonemID,
                            DonemAd = d.Donemler.DonemAd,
                            DonemAktifMi = d.Donemler.AktifMi
                        })
                        .OrderBy(d => d.DersKodu)
                        .ToList();

                    var dersIdListesi = dersHam.Select(x => x.DersID).ToList();

                    // ---- Ders saatleri (program özeti + haftalık program) ----
                    var saatHam = db.DersSaatleri
                        .Where(s => dersIdListesi.Contains(s.DersID))
                        .Select(s => new { s.DersID, s.Gun, s.BaslangicSaati, s.BitisSaati, s.Derslik })
                        .ToList();

                    // ---- Öğretmenin derslerine yapılmış aktif seçimler ----
                    var secimHam = db.DersSecimleri
                        .Where(ds => dersIdListesi.Contains(ds.DersID) && ds.AktifMi == true)
                        .Select(ds => new { ds.SecimID, ds.DersID, ds.OgrenciID, ds.DurumID })
                        .ToList();

                    var onayliSecimIdler = secimHam.Where(s => s.DurumID == onaylandi).Select(s => s.SecimID).ToList();

                    var muhurluSecimIdSet = onayliSecimIdler.Count > 0
                        ? new HashSet<int>(db.DersNotSonuclari
                            .Where(n => onayliSecimIdler.Contains(n.SecimID) && n.AktifMi && n.IsSealed)
                            .Select(n => n.SecimID)
                            .ToList())
                        : new HashSet<int>();

                    model.ToplamUlasilanOgrenci = secimHam
                        .Where(s => s.DurumID != reddedildi)
                        .Select(s => s.OgrenciID)
                        .Distinct()
                        .Count();
                    model.ToplamOnayliSecim = onayliSecimIdler.Count;
                    model.MuhurlenmisNotSayisi = muhurluSecimIdSet.Count;

                    var saatlerByDers = saatHam
                        .GroupBy(s => s.DersID)
                        .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Gun).ThenBy(x => x.BaslangicSaati).ToList());

                    model.VerdigiDersler = dersHam.Select(d =>
                    {
                        int onayli = secimHam.Count(s => s.DersID == d.DersID && s.DurumID == onaylandi);
                        int muhurlu = secimHam.Count(s => s.DersID == d.DersID && s.DurumID == onaylandi && muhurluSecimIdSet.Contains(s.SecimID));

                        string notDurumu;
                        string ton;
                        if (onayli == 0) { notDurumu = "Öğrenci Yok"; ton = "slate"; }
                        else if (muhurlu >= onayli) { notDurumu = "Mühürlü"; ton = "emerald"; }
                        else if (muhurlu > 0) { notDurumu = "Kısmi Mühür"; ton = "amber"; }
                        else { notDurumu = "Not Bekliyor"; ton = "blue"; }

                        string programOzeti = null;
                        if (saatlerByDers.ContainsKey(d.DersID))
                        {
                            programOzeti = string.Join("  •  ", saatlerByDers[d.DersID].Select(x =>
                                GunKisaAdi(x.Gun) + " " + x.BaslangicSaati.ToString(@"hh\:mm") + "–" + x.BitisSaati.ToString(@"hh\:mm")
                                + (string.IsNullOrWhiteSpace(x.Derslik) ? "" : " (" + x.Derslik.Trim() + ")")));
                        }

                        return new OgretmenDersViewModel
                        {
                            DersID = d.DersID,
                            DersKodu = d.DersKodu,
                            DersAd = d.DersAd,
                            Kredi = d.Kredi,
                            Kontenjan = d.Kontenjan,
                            DoluKontenjan = d.DoluKontenjan,
                            AktifMi = d.AktifMi == true,
                            Sinif = d.Sinif,
                            DonemID = d.DonemID,
                            DonemAd = d.DonemAd,
                            DonemAktifMi = d.DonemAktifMi == true,
                            ProgramOzeti = programOzeti,
                            NotDurumu = notDurumu,
                            NotDurumuTonu = ton,
                            OnayliOgrenciSayisi = onayli
                        };
                    }).ToList();

                    // ---- Danışan öğrenciler (tüm danışanlar; mevcut davranış korunur) ----
                    var danisanHam = db.Ogrenciler
                        .Where(o => o.DanismanID == ogretmen.OgretmenID)
                        .Select(o => new
                        {
                            o.OgrenciID,
                            o.OgrenciNo,
                            Ad = o.Kullanicilar.Ad,
                            Soyad = o.Kullanicilar.Soyad,
                            o.Sinif,
                            Eposta = o.Kullanicilar.Eposta,
                            o.AktifMi,
                            BolumAd = o.Bolumler.BolumAd
                        })
                        .ToList();

                    var danisanIdListesi = danisanHam.Select(x => x.OgrenciID).ToList();

                    var danisanSecimHam = db.DersSecimleri
                        .Where(ds => danisanIdListesi.Contains(ds.OgrenciID) && ds.DonemID == aktifDonemId && ds.AktifMi == true)
                        .Select(ds => new { ds.OgrenciID, ds.DurumID })
                        .ToList();

                    var ozetHam = db.OgrenciDonemOzetleri
                        .Where(o => danisanIdListesi.Contains(o.OgrenciID) && o.AktifMi && o.Gno != null)
                        .Select(o => new { o.OgrenciID, o.DonemID, o.Gno })
                        .ToList();

                    var gnoByOgrenci = ozetHam
                        .GroupBy(o => o.OgrenciID)
                        .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.DonemID).First().Gno);

                    model.DanisanOgrenciler = danisanHam.Select(o =>
                    {
                        int bekleyen = danisanSecimHam.Count(s => s.OgrenciID == o.OgrenciID && s.DurumID == bekliyor);
                        int onayliDers = danisanSecimHam.Count(s => s.OgrenciID == o.OgrenciID && s.DurumID == onaylandi);
                        return new OgretmenDanisanOgrenciViewModel
                        {
                            OgrenciID = o.OgrenciID,
                            OgrenciNo = o.OgrenciNo,
                            AdSoyad = o.Ad + " " + o.Soyad,
                            Sinif = o.Sinif.ToString(),
                            Eposta = o.Eposta,
                            AktifMi = o.AktifMi == true,
                            BolumAd = o.BolumAd,
                            Gno = gnoByOgrenci.ContainsKey(o.OgrenciID) ? gnoByOgrenci[o.OgrenciID] : (decimal?)null,
                            SecilenDersSayisi = bekleyen + onayliDers,
                            BekleyenOnaySayisi = bekleyen,
                            OnaylananDersSayisi = onayliDers
                        };
                    }).OrderBy(x => x.OgrenciNo).ToList();

                    model.AktifDanisanSayisi = model.DanisanOgrenciler.Count(d => d.AktifMi);
                    model.AktifDersSayisi = model.VerdigiDersler.Count(d => d.AktifMi);
                    model.DanisanBekleyenOnayToplam = model.DanisanOgrenciler.Sum(d => d.BekleyenOnaySayisi);

                    // ---- Haftalık program (yalnızca aktif dönemin aktif dersleri) ----
                    var dersBilgiById = dersHam.ToDictionary(x => x.DersID, x => x);
                    model.HaftalikProgram = saatHam
                        .Where(s => dersBilgiById.ContainsKey(s.DersID)
                                    && dersBilgiById[s.DersID].AktifMi == true
                                    && dersBilgiById[s.DersID].DonemAktifMi == true)
                        .Select(s => new OgretmenProgramSlotViewModel
                        {
                            Gun = s.Gun,
                            GunAdi = GunTamAdi(s.Gun),
                            GunKisa = GunKisaAdi(s.Gun),
                            Baslangic = s.BaslangicSaati,
                            Bitis = s.BitisSaati,
                            DersKodu = dersBilgiById[s.DersID].DersKodu,
                            DersAd = dersBilgiById[s.DersID].DersAd,
                            Derslik = s.Derslik
                        })
                        .OrderBy(x => x.Gun).ThenBy(x => x.Baslangic)
                        .ToList();

                    return SonucModel<OgretmenViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"OgretmenServisi.GetirDetay(OgretmenID={ogretmenId}) sırasında hata.", ex);
                return SonucModel<OgretmenViewModel>.HataSonuc("Detay bilgisi yüklenirken hata oluştu.");
            }
        }

        private static string GunTamAdi(byte gun)
        {
            switch (gun)
            {
                case 1: return "Pazartesi";
                case 2: return "Salı";
                case 3: return "Çarşamba";
                case 4: return "Perşembe";
                case 5: return "Cuma";
                case 6: return "Cumartesi";
                case 7: return "Pazar";
                default: return "-";
            }
        }

        private static string GunKisaAdi(byte gun)
        {
            switch (gun)
            {
                case 1: return "Pzt";
                case 2: return "Sal";
                case 3: return "Çar";
                case 4: return "Per";
                case 5: return "Cum";
                case 6: return "Cmt";
                case 7: return "Paz";
                default: return "-";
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

                    if (temizEposta.Length > 50)
                        return SonucModel.HataSonuc("Oluşan e-posta adresi çok uzun (en fazla 50 karakter). Lütfen daha kısa bir kullanıcı adı giriniz.");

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

                    string epostaGirdisi = (model.Eposta ?? "").Trim().ToLower();
                    if (epostaGirdisi.Contains("@"))
                        epostaGirdisi = epostaGirdisi.Split('@')[0];
                    string temizEposta = epostaGirdisi + "@ydcu.edu.tr";

                    if (temizEposta.Length > 50)
                        return SonucModel.HataSonuc("Oluşan e-posta adresi çok uzun (en fazla 50 karakter). Lütfen daha kısa bir kullanıcı adı giriniz.");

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

        // 5.1 Canlı (AJAX) müsaitlik kontrolleri — Ekle/Düzenle formunda anlık geri bildirim.
        //     Düzenlemede kaydın kendisi haricOgretmenId ile dışlanır; asıl doğrulama kayıt anında yapılır.
        public SonucModel<bool> SicilNoMusaitMi(string sicilNo, int? haricOgretmenId)
        {
            try
            {
                string temiz = (sicilNo ?? "").Trim();
                if (temiz.Length == 0 || temiz.Length > 20)
                    return SonucModel<bool>.BasariliSonuc(false, "Sicil No boş bırakılamaz ve en fazla 20 karakter olabilir.");

                int haric = haricOgretmenId ?? 0;
                using (var db = new DersSecimDBEntities())
                {
                    bool kullaniliyor = db.Ogretmenler.Any(o => o.OgretmenID != haric && o.SicilNo == temiz);
                    return kullaniliyor
                        ? SonucModel<bool>.BasariliSonuc(false, "Bu sicil numarası başka bir öğretim görevlisine ait.")
                        : SonucModel<bool>.BasariliSonuc(true, "Bu sicil numarası kullanılabilir.");
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("OgretmenServisi.SicilNoMusaitMi hatası", ex);
                return SonucModel<bool>.HataSonuc("Sicil No şu an kontrol edilemedi.");
            }
        }

        public SonucModel<bool> EpostaMusaitMi(string epostaKullaniciAdi, int? haricOgretmenId)
        {
            try
            {
                string yerel = (epostaKullaniciAdi ?? "").Trim().ToLower();
                if (yerel.Contains("@")) yerel = yerel.Split('@')[0];
                if (yerel.Length == 0)
                    return SonucModel<bool>.BasariliSonuc(false, "E-posta kullanıcı adı boş bırakılamaz.");

                string tamEposta = yerel + "@ydcu.edu.tr";
                if (tamEposta.Length > 50)
                    return SonucModel<bool>.BasariliSonuc(false, "E-posta adresi çok uzun (en fazla 50 karakter).");

                int haric = haricOgretmenId ?? 0;
                using (var db = new DersSecimDBEntities())
                {
                    int haricKullaniciId = haric == 0 ? 0
                        : db.Ogretmenler.Where(o => o.OgretmenID == haric).Select(o => o.KullaniciID).FirstOrDefault();

                    bool kullaniliyor = db.Kullanicilar.Any(k => k.KullaniciID != haricKullaniciId && k.Eposta.ToLower() == tamEposta);
                    return kullaniliyor
                        ? SonucModel<bool>.BasariliSonuc(false, $"'{tamEposta}' adresi sistemde zaten kayıtlı.")
                        : SonucModel<bool>.BasariliSonuc(true, $"'{tamEposta}' adresi kullanılabilir.");
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("OgretmenServisi.EpostaMusaitMi hatası", ex);
                return SonucModel<bool>.HataSonuc("E-posta şu an kontrol edilemedi.");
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

                    // FXF — Ana dashboard mini takvimi / geri sayımı için dönem tarihleri (salt okuma).
                    model.AktifDonemVarMi = aktifDonem != null;
                    if (aktifDonem != null)
                    {
                        model.AktifDonemAd = aktifDonem.DonemAd;
                        model.DonemBaslangicTarihi = aktifDonem.BaslangicTarihi;
                        model.DonemBitisTarihi = aktifDonem.BitisTarihi;
                        model.SecimBaslangicTarihi = aktifDonem.SecimBaslangicTarihi;
                        model.SecimBitisTarihi = aktifDonem.SecimBitisTarihi;
                        model.NotGirisBaslangicTarihi = aktifDonem.NotGirisBaslangicTarihi;
                        model.NotGirisBitisTarihi = aktifDonem.NotGirisBitisTarihi;
                    }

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

        // =====================================================================
        // FXB3.5 — NOT GİRİŞİ "DERSLERİM" LİSTESİ (salt okuma)
        // =====================================================================

        // Admin ise tüm aktif dersleri, öğretim görevlisi ise sadece kendi verdiği dersleri döndürür.
        // Her ders için onaylı öğrenci sayısı, tanımlı sınav sayısı, ağırlık toplamı ve mühür durumu
        // TEK'er sorguda (GroupBy) hesaplanır — N+1 yok.
        public SonucModel<List<NotGirisDersViewModel>> GetirDerslerim(int islemYapanKullaniciId, int rolId, int? donemId = null)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    bool isAdmin = rolId == (int)RolTipi.Admin;

                    int ogretmenId = 0;
                    if (!isAdmin)
                    {
                        var ogretmen = db.Ogretmenler.FirstOrDefault(o => o.KullaniciID == islemYapanKullaniciId);
                        if (ogretmen == null) return SonucModel<List<NotGirisDersViewModel>>.HataSonuc("Öğretmen kaydı bulunamadı.");
                        ogretmenId = ogretmen.OgretmenID;
                    }

                    int hedefDonemId;
                    if (donemId.HasValue)
                    {
                        hedefDonemId = donemId.Value;
                    }
                    else
                    {
                        var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                        if (aktifDonem == null) return SonucModel<List<NotGirisDersViewModel>>.BasariliSonuc(new List<NotGirisDersViewModel>());
                        hedefDonemId = aktifDonem.DonemID;
                    }

                    var dersSorgu = db.Dersler
                        .Include(d => d.Donemler)
                        .Include(d => d.Bolumler)
                        .Include(d => d.Ogretmenler.Kullanicilar)
                        .Where(d => d.AktifMi == true && d.DonemID == hedefDonemId);

                    if (!isAdmin)
                        dersSorgu = dersSorgu.Where(d => d.OgretmenID == ogretmenId);

                    var dersler = dersSorgu.OrderBy(d => d.DersKodu).ToList();

                    if (!dersler.Any())
                        return SonucModel<List<NotGirisDersViewModel>>.BasariliSonuc(new List<NotGirisDersViewModel>());

                    var dersIdler = dersler.Select(d => d.DersID).ToList();
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;

                    // Onaylı öğrenci sayısı + mühür durumu için gereken SecimID'ler — TEK sorgu.
                    var onayliSecimler = db.DersSecimleri
                        .Where(ds => dersIdler.Contains(ds.DersID) && ds.DurumID == onaylandi && ds.AktifMi == true)
                        .Select(ds => new { ds.DersID, ds.SecimID })
                        .ToList();

                    var onayliSayilar = onayliSecimler
                        .GroupBy(x => x.DersID)
                        .ToDictionary(g => g.Key, g => g.Count());

                    var secimIdToDersId = onayliSecimler.ToDictionary(x => x.SecimID, x => x.DersID);
                    var secimIdler = onayliSecimler.Select(x => x.SecimID).ToList();

                    // Mühür durumu — TEK sorgu, SADECE OKUMA.
                    var muhurluSayilar = new Dictionary<int, int>();
                    // FXB — Admin Not Yönetimi ekranı için: ders başına en son mühür tarihi/mühürleyen.
                    var muhurTarihiByDers = new Dictionary<int, DateTime>();
                    var muhurleyenIdByDers = new Dictionary<int, int>();
                    if (secimIdler.Any())
                    {
                        var muhurler = db.DersNotSonuclari
                            .Where(s => secimIdler.Contains(s.SecimID) && s.AktifMi && s.IsSealed)
                            .Select(s => new { s.SecimID, s.MuhurTarihi, s.MuhurleyenKullaniciID })
                            .ToList();

                        muhurluSayilar = muhurler
                            .GroupBy(m => secimIdToDersId[m.SecimID])
                            .ToDictionary(g => g.Key, g => g.Count());

                        foreach (var grup in muhurler.GroupBy(m => secimIdToDersId[m.SecimID]))
                        {
                            var enSon = grup.Where(m => m.MuhurTarihi.HasValue)
                                             .OrderByDescending(m => m.MuhurTarihi.Value)
                                             .FirstOrDefault();
                            if (enSon == null) continue;

                            muhurTarihiByDers[grup.Key] = enSon.MuhurTarihi.Value;
                            if (enSon.MuhurleyenKullaniciID.HasValue)
                                muhurleyenIdByDers[grup.Key] = enSon.MuhurleyenKullaniciID.Value;
                        }
                    }

                    var muhurleyenAdSoyadById = new Dictionary<int, string>();
                    if (muhurleyenIdByDers.Any())
                    {
                        var muhurleyenIdler = muhurleyenIdByDers.Values.Distinct().ToList();
                        muhurleyenAdSoyadById = db.Kullanicilar
                            .Where(k => muhurleyenIdler.Contains(k.KullaniciID))
                            .Select(k => new { k.KullaniciID, k.Ad, k.Soyad })
                            .ToList()
                            .ToDictionary(k => k.KullaniciID, k => (k.Ad + " " + k.Soyad).Trim());
                    }

                    // Sınav bileşenleri: sayı + ağırlık toplamı — TEK sorgu.
                    var sinavOzet = db.Sinavlar
                        .Where(s => dersIdler.Contains(s.DersID) && s.AktifMi)
                        .GroupBy(s => s.DersID)
                        .Select(g => new { DersID = g.Key, Sayi = g.Count(), Toplam = g.Sum(x => (int)x.AgirlikYuzdesi) })
                        .ToList()
                        .ToDictionary(x => x.DersID, x => x);

                    // Bileşen özeti (Örn: "Vize %40, Final %60") — TEK sorgu, SinavTipleri.Sira sırasıyla.
                    var bilesenSatirlari = db.Sinavlar
                        .Where(s => dersIdler.Contains(s.DersID) && s.AktifMi)
                        .Select(s => new { s.DersID, s.SinavTipleri.SinavTipiAd, s.SinavTipleri.Sira, s.AgirlikYuzdesi })
                        .ToList();

                    var bilesenOzetiByDers = bilesenSatirlari
                        .GroupBy(x => x.DersID)
                        .ToDictionary(
                            g => g.Key,
                            g => string.Join(", ", g.OrderBy(x => x.Sira)
                                                    .Select(x => x.SinavTipiAd + " %" + x.AgirlikYuzdesi)));

                    var liste = new List<NotGirisDersViewModel>();

                    foreach (var ders in dersler)
                    {
                        int onayliSayi = onayliSayilar.ContainsKey(ders.DersID) ? onayliSayilar[ders.DersID] : 0;
                        int muhurluSayi = muhurluSayilar.ContainsKey(ders.DersID) ? muhurluSayilar[ders.DersID] : 0;

                        int tanimliSinavSayisi = 0;
                        int agirlikToplami = 0;
                        if (sinavOzet.ContainsKey(ders.DersID))
                        {
                            tanimliSinavSayisi = sinavOzet[ders.DersID].Sayi;
                            agirlikToplami = sinavOzet[ders.DersID].Toplam;
                        }

                        bool bilesenlerHazirMi = agirlikToplami == Sabitler.SINAV_AGIRLIK_TOPLAMI;
                        // Bu dersin onaylı öğrencisi yoksa "mühürlü" denemez; onaylı öğrenci varsa hepsi mühürlü olmalı.
                        bool muhurluMu = onayliSayi > 0 && muhurluSayi == onayliSayi;

                        var donem = ders.Donemler;
                        bool donemMuhurlu = donem != null && donem.KapatildiMi;
                        bool tarihAcik = isAdmin || NotGirisPenceresiAcikMi(donem);

                        string durumEtiketi;
                        bool notGirisiAcikMi;

                        if (!bilesenlerHazirMi)
                        {
                            durumEtiketi = "Bileşen tanımlanmamış";
                            notGirisiAcikMi = false;
                        }
                        else if (donemMuhurlu || muhurluMu)
                        {
                            durumEtiketi = "Mühürlü";
                            notGirisiAcikMi = false;
                        }
                        else if (!tarihAcik)
                        {
                            durumEtiketi = "Not giriş dönemi dışında";
                            notGirisiAcikMi = false;
                        }
                        else
                        {
                            durumEtiketi = "Not girişi açık";
                            notGirisiAcikMi = true;
                        }

                        DateTime? muhurTarihi = muhurTarihiByDers.ContainsKey(ders.DersID) ? muhurTarihiByDers[ders.DersID] : (DateTime?)null;
                        string muhurleyenAdSoyad = null;
                        if (muhurleyenIdByDers.ContainsKey(ders.DersID))
                        {
                            int mid = muhurleyenIdByDers[ders.DersID];
                            muhurleyenAdSoyad = muhurleyenAdSoyadById.ContainsKey(mid) ? muhurleyenAdSoyadById[mid] : null;
                        }

                        liste.Add(new NotGirisDersViewModel
                        {
                            DersID = ders.DersID,
                            DersKodu = ders.DersKodu,
                            DersAd = ders.DersAd,
                            Kredi = ders.Kredi,
                            Sinif = ders.Sinif,
                            DonemID = ders.DonemID,
                            DonemAd = donem != null ? donem.DonemAd : "-",
                            BolumAd = ders.Bolumler != null ? ders.Bolumler.BolumAd : "-",
                            OnayliOgrenciSayisi = onayliSayi,
                            TanimliSinavSayisi = tanimliSinavSayisi,
                            AgirlikToplami = agirlikToplami,
                            BilesenOzeti = bilesenOzetiByDers.ContainsKey(ders.DersID) ? bilesenOzetiByDers[ders.DersID] : null,
                            BilesenlerHazirMi = bilesenlerHazirMi,
                            MuhurluMu = muhurluMu,
                            NotGirisiAcikMi = notGirisiAcikMi,
                            DurumEtiketi = durumEtiketi,
                            OgretmenAdSoyad = (ders.Ogretmenler != null && ders.Ogretmenler.Kullanicilar != null)
                                ? (ders.Ogretmenler.Kullanicilar.Ad + " " + ders.Ogretmenler.Kullanicilar.Soyad).Trim()
                                : "-",
                            MuhurTarihi = muhurTarihi,
                            MuhurleyenAdSoyad = muhurleyenAdSoyad
                        });
                    }

                    return SonucModel<List<NotGirisDersViewModel>>.BasariliSonuc(liste);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"OgretmenServisi.GetirDerslerim(KullaniciID={islemYapanKullaniciId}) hatası.", ex);
                return SonucModel<List<NotGirisDersViewModel>>.HataSonuc("Ders listesi yüklenirken hata oluştu.");
            }
        }

        // Tarihler NULL ise kısıt UYGULANMAZ. NotServisi.NotGirisPenceresiAcikMi ile birebir aynı
        // mantık; bu ekran salt-okunur bir özet gösterdiği için servisler arası küçük bir kural
        // kopyası olarak bilinçli tutuldu (asıl yazma denetimi NotServisi.NotlariKaydet'tedir).
        private static bool NotGirisPenceresiAcikMi(Donemler donem)
        {
            if (donem == null) return true;

            System.DateTime simdi = System.DateTime.Now;

            if (donem.NotGirisBaslangicTarihi.HasValue && simdi < donem.NotGirisBaslangicTarihi.Value) return false;
            if (donem.NotGirisBitisTarihi.HasValue && simdi > donem.NotGirisBitisTarihi.Value) return false;

            return true;
        }
    }
}