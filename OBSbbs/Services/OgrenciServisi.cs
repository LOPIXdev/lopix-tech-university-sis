using global::OBSbbs.Helpers;
using global::OBSbbs.Models.Entity;
using global::OBSbbs.Models.ViewModels;
using global::OBSbbs.Ortak;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace OBSbbs.Services
{
    public class OgrenciServisi
    {
        // 1. Öğrenci Listeleme ve Dinamik Filtreleme (4.5.6)
        public SonucModel<List<OgrenciViewModel>> Listele(string ogrenciNo = null, string adSoyad = null, int? bolumId = null, int? danismanId = null, bool? sadeceAktifler = null)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    // Sorguyu hemen veritabanına göndermemek için IQueryable olarak başlatıyoruz
                    var sorgu = db.Ogrenciler.AsQueryable();

                    if (sadeceAktifler.HasValue)
                        sorgu = sorgu.Where(o => o.AktifMi == sadeceAktifler.Value);

                    if (!string.IsNullOrWhiteSpace(ogrenciNo))
                        sorgu = sorgu.Where(o => o.OgrenciNo.Contains(ogrenciNo.Trim()));

                    if (!string.IsNullOrWhiteSpace(adSoyad))
                    {
                        var aranan = adSoyad.Trim().ToLower();
                        sorgu = sorgu.Where(o => (o.Kullanicilar.Ad + " " + o.Kullanicilar.Soyad).ToLower().Contains(aranan));
                    }

                    if (bolumId.HasValue && bolumId > 0)
                        sorgu = sorgu.Where(o => o.BolumID == bolumId.Value);

                    if (danismanId.HasValue && danismanId > 0)
                        sorgu = sorgu.Where(o => o.DanismanID == danismanId.Value);

                    var liste = sorgu
                        .OrderBy(o => o.Sinif)
                        .ThenBy(o => o.OgrenciNo)
                        .Select(o => new OgrenciViewModel
                        {
                            OgrenciID = o.OgrenciID,
                            KullaniciID = o.KullaniciID,
                            OgrenciNo = o.OgrenciNo,
                            Ad = o.Kullanicilar.Ad,
                            Soyad = o.Kullanicilar.Soyad,
                            BolumID = o.BolumID,
                            DanismanID = o.DanismanID ?? 0,
                            BolumAd = o.Bolumler.BolumAd,
                            DanismanAdSoyad = o.Ogretmenler.Unvan + " " + o.Ogretmenler.Kullanicilar.Ad + " " + o.Ogretmenler.Kullanicilar.Soyad,
                            Sinif = o.Sinif,
                            KayitYili = o.KayitYili,
                            Eposta = o.Kullanicilar.Eposta,
                            AktifMi = o.AktifMi == true
                        }).ToList();

                    return SonucModel<List<OgrenciViewModel>>.BasariliSonuc(liste);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("OgrenciServisi.Listele hatası", ex);
                return SonucModel<List<OgrenciViewModel>>.HataSonuc("Öğrenci listesi alınamadı.");
            }
        }

        // 2. ID'ye Göre Getir (Düzenleme İçin)
        public SonucModel<OgrenciViewModel> GetirById(int ogrenciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogr = db.Ogrenciler.FirstOrDefault(o => o.OgrenciID == ogrenciId);
                    if (ogr == null) return SonucModel<OgrenciViewModel>.HataSonuc("Öğrenci bulunamadı.");

                    var model = new OgrenciViewModel
                    {
                        OgrenciID = ogr.OgrenciID,
                        KullaniciID = ogr.KullaniciID,
                        OgrenciNo = ogr.OgrenciNo,
                        Ad = ogr.Kullanicilar.Ad,
                        Soyad = ogr.Kullanicilar.Soyad,
                        BolumID = ogr.BolumID,
                        DanismanID = ogr.DanismanID ?? 0,
                        Sinif = ogr.Sinif,
                        KayitYili = ogr.KayitYili,
                        Eposta = ogr.Kullanicilar.Eposta,
                        AktifMi = ogr.AktifMi == true
                    };

                    DoldurDropdownlar(model, ogr.BolumID, db);
                    return SonucModel<OgrenciViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"OgrenciServisi.GetirById({ogrenciId}) hatası", ex);
                return SonucModel<OgrenciViewModel>.HataSonuc("Öğrenci bilgisi alınamadı.");
            }
        }

        // 3. 4.5.2 & 4.5.1: Yeni Öğrenci Ekleme (Transaction)
        public SonucModel Ekle(OgrenciViewModel model, int islemYapanKullaniciId)
        {
            if (string.IsNullOrWhiteSpace(model.Parola))
                return SonucModel.HataSonuc("Yeni öğrenci kaydında parola zorunludur.");

            // Danışman Bölüm ve Aktiflik Uyumu Doğrulaması
            using (var dogrulamaDb = new DersSecimDBEntities())
            {
                var danismanKontrol = DanismanGecerliMi(dogrulamaDb, model.DanismanID, model.BolumID);
                if (!danismanKontrol.Basarili) return danismanKontrol;
            }

            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    string epostaGirdisi = model.Eposta.Trim().ToLower();
                    if (epostaGirdisi.Contains("@"))
                    {
                        epostaGirdisi = epostaGirdisi.Split('@')[0];
                    }
                    string temizEposta = epostaGirdisi + "@ogr.ydcu.edu.tr";
                    if (temizEposta.Length > 50)
                        return SonucModel.HataSonuc("Oluşan e-posta adresi çok uzun (en fazla 50 karakter). Lütfen daha kısa bir kullanıcı adı giriniz.");
                    if (db.Kullanicilar.Any(k => k.Eposta.ToLower() == temizEposta))
                    {
                        return SonucModel.HataSonuc($"'{temizEposta}' e-posta adresi sistemde zaten kayıtlı.");
                    }
                    string temizOgrenciNo = model.OgrenciNo.Trim();
                    if (db.Ogrenciler.Any(o => o.OgrenciNo == temizOgrenciNo))
                        return SonucModel.HataSonuc($"'{model.OgrenciNo}' numaralı öğrenci zaten var.");

                    using (var tx = db.Database.BeginTransaction())
                    {
                        try
                        {
                            string salt = Guid.NewGuid().ToString("N");
                            string hash = SifreHelper.Hashle(model.Parola, salt);

                            var yeniKullanici = new Kullanicilar
                            {
                                Ad = model.Ad.Trim(),
                                Soyad = model.Soyad.Trim(),
                                Eposta = temizEposta,
                                ParolaSalt = salt,
                                ParolaHash = hash,
                                RolID = (int)RolTipi.Ogrenci,
                                AktifMi = true,
                                BasarisizGirisSayisi = 0,
                                OlusturmaTarihi = DateTime.Now
                            };

                            db.Kullanicilar.Add(yeniKullanici);
                            db.SaveChanges();

                            var yeniOgrenci = new Ogrenciler
                            {
                                KullaniciID = yeniKullanici.KullaniciID,
                                OgrenciNo = temizOgrenciNo,
                                BolumID = model.BolumID,
                                DanismanID = model.DanismanID,
                                KayitYili = model.KayitYili,
                                Sinif = (byte)model.Sinif,
                                AktifMi = true
                            };

                            db.Ogrenciler.Add(yeniOgrenci);
                            db.SaveChanges();

                            tx.Commit();
                            LogHelper.Islem($"[4.5.2] Yeni Öğrenci eklendi: {model.OgrenciNo} - {model.Ad} {model.Soyad} (Ekleyen: {islemYapanKullaniciId})");
                            return SonucModel.BasariliSonuc("Öğrenci başarıyla kaydedildi.");
                        }
                        catch (Exception innerEx)
                        {
                            tx.Rollback();
                            LogHelper.Hata("OgrenciServisi.Ekle transaction hatası", innerEx);
                            return SonucModel.HataSonuc("Kayıt sırasında veritabanı hatası oluştu.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("OgrenciServisi.Ekle genel hata", ex);
                return SonucModel.HataSonuc("İşlem gerçekleştirilemedi.");
            }
        }

        // 4. Güncelleme
        public SonucModel Guncelle(OgrenciViewModel model, int islemYapanId)
        {
            // Danışman Bölüm ve Aktiflik Uyumu Doğrulaması
            using (var dogrulamaDb = new DersSecimDBEntities())
            {
                var danismanKontrol = DanismanGecerliMi(dogrulamaDb, model.DanismanID, model.BolumID);
                if (!danismanKontrol.Basarili) return danismanKontrol;
            }

            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    using (var transaction = db.Database.BeginTransaction())
                    {
                        var ogr = db.Ogrenciler.FirstOrDefault(o => o.OgrenciID == model.OgrenciID);
                        if (ogr == null) return SonucModel.HataSonuc("Güncellenecek öğrenci bulunamadı.");

                        // 1. E-posta Formatlama ve Kendi Haricindeki Tekillik Kontrolü
                        string epostaGirdisi = (model.Eposta ?? "").Trim().ToLower();
                        if (epostaGirdisi.Contains("@"))
                        {
                            epostaGirdisi = epostaGirdisi.Split('@')[0];
                        }
                        string temizEposta = epostaGirdisi + "@ogr.ydcu.edu.tr";

                        if (temizEposta.Length > 50)
                            return SonucModel.HataSonuc("Oluşan e-posta adresi çok uzun (en fazla 50 karakter). Lütfen daha kısa bir kullanıcı adı giriniz.");

                        if (db.Kullanicilar.Any(k => k.Eposta.ToLower() == temizEposta && k.KullaniciID != ogr.KullaniciID))
                        {
                            return SonucModel.HataSonuc($"'{temizEposta}' e-posta adresi başka bir kullanıcıya ait.");
                        }

                        // 2. Kullanıcılar Tablosu Güncellemesi
                        ogr.Kullanicilar.Ad = model.Ad.Trim();
                        ogr.Kullanicilar.Soyad = model.Soyad.Trim();
                        ogr.Kullanicilar.Eposta = temizEposta;

                        // Parola kutusu doluysa şifreyi güncelle (yeni salt oluşturarak), boşsa eski şifreyi koru
                        if (!string.IsNullOrWhiteSpace(model.Parola))
                        {
                            string yeniSalt = Guid.NewGuid().ToString("N");
                            ogr.Kullanicilar.ParolaSalt = yeniSalt;
                            ogr.Kullanicilar.ParolaHash = SifreHelper.Hashle(model.Parola, yeniSalt);
                        }

                        // 3. Öğrenciler Tablosu Güncellemesi
                        ogr.OgrenciNo = model.OgrenciNo.Trim();
                        ogr.BolumID = model.BolumID;
                        ogr.DanismanID = model.DanismanID;
                        ogr.Sinif = (byte)model.Sinif;
                        ogr.KayitYili = model.KayitYili;

                        db.SaveChanges();
                        transaction.Commit();

                        LogHelper.Islem($"[4.5.8] Öğrenci güncellendi. ÖğrenciNo: {ogr.OgrenciNo}, YapanID: {islemYapanId}");
                        return SonucModel.BasariliSonuc("Öğrenci bilgileri başarıyla güncellendi.");
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("OgrenciServisi.Guncelle hatası", ex);
                return SonucModel.HataSonuc("Güncelleme işlemi sırasında bir veritabanı hatası oluştu.");
            }
        }

        // 4.1 Canlı (AJAX) e-posta müsaitlik kontrolü — Ekle/Düzenle formunda anlık geri bildirim.
        //     Düzenlemede kaydın kendisi haricOgrenciId ile dışlanır; asıl doğrulama kayıt anında yapılır.
        public SonucModel<bool> EpostaMusaitMi(string epostaKullaniciAdi, int? haricOgrenciId)
        {
            try
            {
                string yerel = (epostaKullaniciAdi ?? "").Trim().ToLower();
                if (yerel.Contains("@")) yerel = yerel.Split('@')[0];
                if (yerel.Length == 0)
                    return SonucModel<bool>.BasariliSonuc(false, "E-posta kullanıcı adı boş bırakılamaz.");

                string tamEposta = yerel + "@ogr.ydcu.edu.tr";
                if (tamEposta.Length > 50)
                    return SonucModel<bool>.BasariliSonuc(false, "E-posta adresi çok uzun (en fazla 50 karakter).");

                int haric = haricOgrenciId ?? 0;
                using (var db = new DersSecimDBEntities())
                {
                    int haricKullaniciId = haric == 0 ? 0
                        : db.Ogrenciler.Where(o => o.OgrenciID == haric).Select(o => o.KullaniciID).FirstOrDefault();

                    bool kullaniliyor = db.Kullanicilar.Any(k => k.KullaniciID != haricKullaniciId && k.Eposta.ToLower() == tamEposta);
                    return kullaniliyor
                        ? SonucModel<bool>.BasariliSonuc(false, $"'{tamEposta}' adresi sistemde zaten kayıtlı.")
                        : SonucModel<bool>.BasariliSonuc(true, $"'{tamEposta}' adresi kullanılabilir.");
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("OgrenciServisi.EpostaMusaitMi hatası", ex);
                return SonucModel<bool>.HataSonuc("E-posta şu an kontrol edilemedi.");
            }
        }

        // 5. 4.5.4: Soft-Delete (Geçmiş Korunarak Pasifleştirme)
        public SonucModel Pasiflestir(int ogrenciId, int islemYapanKullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogr = db.Ogrenciler.FirstOrDefault(o => o.OgrenciID == ogrenciId);
                    if (ogr == null) return SonucModel.HataSonuc("Öğrenci bulunamadı.");

                    using (var tx = db.Database.BeginTransaction())
                    {
                        try
                        {
                            byte bekliyor = (byte)SecimDurumu.Bekliyor;

                            // 1. Yalnızca ONAY BEKLEYEN seçimler iptal edilir (Akademik kayıtlar korunur)
                            var bekleyenSecimler = db.DersSecimleri
                                .Where(ds => ds.OgrenciID == ogrenciId && ds.AktifMi == true && ds.DurumID == bekliyor)
                                .ToList();

                            foreach (var secim in bekleyenSecimler)
                            {
                                secim.AktifMi = false;
                                secim.BirakmaTarihi = DateTime.Now;
                                secim.BirakanKullaniciID = islemYapanKullaniciId;
                            }

                            ogr.AktifMi = false;
                            if (ogr.Kullanicilar != null) ogr.Kullanicilar.AktifMi = false;

                            db.SaveChanges();

                            // 2. Kontenjan iadesi - Atomik
                            foreach (var secim in bekleyenSecimler)
                            {
                                db.Database.ExecuteSqlCommand(
                                    "UPDATE dbo.Dersler SET DoluKontenjan = DoluKontenjan - 1 WHERE DersID = @p0 AND DoluKontenjan > 0",
                                    secim.DersID);
                            }
                            tx.Commit();

                            LogHelper.Islem($"[4.5.4] Öğrenci pasife alındı (Ders geçmişi korundu): OgrenciID={ogrenciId} (İşlem Yapan: {islemYapanKullaniciId})");
                            return SonucModel.BasariliSonuc("Öğrenci pasife alındı. Ders seçim geçmişi korundu.");
                        }
                        catch (Exception innerEx)
                        {
                            tx.Rollback();
                            LogHelper.Hata("OgrenciServisi.Pasiflestir hatası", innerEx);
                            return SonucModel.HataSonuc("İşlem geri alındı.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("OgrenciServisi.Pasiflestir genel hata", ex);
                return SonucModel.HataSonuc("İşlem gerçekleştirilemedi.");
            }
        }

        // 6. 4.5.4.5: Geri Al (Aktifleştir)
        public SonucModel Aktiflestir(int ogrenciId, int islemYapanKullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogr = db.Ogrenciler.FirstOrDefault(o => o.OgrenciID == ogrenciId);
                    if (ogr == null) return SonucModel.HataSonuc("Öğrenci bulunamadı.");

                    using (var tx = db.Database.BeginTransaction())
                    {
                        try
                        {
                            ogr.AktifMi = true;
                            if (ogr.Kullanicilar != null) ogr.Kullanicilar.AktifMi = true;

                            db.SaveChanges();
                            tx.Commit();
                            LogHelper.Islem($"Öğrenci yeniden aktifleştirildi: OgrenciID={ogrenciId} (İşlem Yapan: {islemYapanKullaniciId})");
                            return SonucModel.BasariliSonuc("Öğrenci başarıyla aktifleştirildi.");
                        }
                        catch (Exception)
                        {
                            tx.Rollback();
                            return SonucModel.HataSonuc("İşlem geri alındı.");
                        }
                    }
                }
            }
            catch (Exception)
            {
                return SonucModel.HataSonuc("İşlem gerçekleştirilemedi.");
            }
        }

        public List<SelectListItem> DanismanlariGetirByBolumId(int bolumId, byte? sinif = null)
        {
            using (var db = new DersSecimDBEntities())
            {
                var ogretmenler = db.Ogretmenler
                    .Where(o => o.BolumID == bolumId && o.AktifMi == true)
                    .Select(o => new
                    {
                        o.OgretmenID,
                        o.Unvan,
                        Ad = o.Kullanicilar.Ad,
                        Soyad = o.Kullanicilar.Soyad
                    })
                    .OrderBy(o => o.OgretmenID)
                    .ToList();

                if (!ogretmenler.Any())
                    return new List<SelectListItem>();

                // Sınıf seviyesine göre ilgili bölümdeki koordinatör hocayı belirleme mantığı (1-4 Sınıf)
                int seciliIndex = 0;
                if (sinif.HasValue && sinif.Value >= 1 && sinif.Value <= 4)
                {
                    seciliIndex = (sinif.Value - 1) % ogretmenler.Count;
                }

                int varsayilanOgretmenId = ogretmenler[seciliIndex].OgretmenID;

                return ogretmenler
                    .Select(o => new SelectListItem
                    {
                        Value = o.OgretmenID.ToString(),
                        Text = (o.OgretmenID == varsayilanOgretmenId && sinif.HasValue
                                ? $"★ {o.Unvan} {o.Ad} {o.Soyad} ({sinif}. Sınıf Danışmanı)"
                                : $"{o.Unvan} {o.Ad} {o.Soyad}"),
                        Selected = (o.OgretmenID == varsayilanOgretmenId)
                    }).ToList();
            }
        }

        // 8. Form Dropdown Doldurucu
        public void DoldurDropdownlar(OgrenciViewModel model, int? seciliBolumId = null, DersSecimDBEntities db = null)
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
                    .Select(b => new SelectListItem { Value = b.BolumID.ToString(), Text = b.BolumAd }).ToList();

                if (seciliBolumId.HasValue)
                {
                    byte? sinifSeviyesi = model.Sinif > 0 ? (byte?)model.Sinif : (byte?)1;
                    model.DanismanlarListesi = DanismanlariGetirByBolumId(seciliBolumId.Value, sinifSeviyesi);
                }
            }
            finally
            {
                if (kendiDbAcildi) db.Dispose();
            }
        }

        // 4.5.5 + FXF: Öğrenci Detay, Aktif Dönem Dersleri ve Akademik Analitik Paneli.
        //   islemYapanKullaniciId / rolId, salt-okunur TranskriptServisi çağrısının yetki
        //   zinciri için gereklidir (admin herkesi görür). Şemaya dokunulmaz.
        public SonucModel<OgrenciViewModel> GetirDetay(int ogrenciId, int islemYapanKullaniciId, int rolId)
        {
            try
            {
                OgrenciViewModel model;

                using (var db = new DersSecimDBEntities())
                {
                    var ogr = db.Ogrenciler
                        .Include(o => o.Kullanicilar)
                        .Include(o => o.Bolumler)
                        .Include(o => o.Ogretmenler.Kullanicilar)
                        .FirstOrDefault(o => o.OgrenciID == ogrenciId);

                    if (ogr == null)
                    {
                        return SonucModel<OgrenciViewModel>.HataSonuc("Öğrenci bulunamadı.");
                    }

                    model = new OgrenciViewModel
                    {
                        OgrenciID = ogr.OgrenciID,
                        KullaniciID = ogr.KullaniciID,
                        OgrenciNo = ogr.OgrenciNo,
                        Ad = ogr.Kullanicilar?.Ad,
                        Soyad = ogr.Kullanicilar?.Soyad,
                        BolumAd = ogr.Bolumler?.BolumAd,
                        DanismanID = ogr.DanismanID ?? 0,
                        DanismanAdSoyad = ogr.Ogretmenler != null
                            ? $"{ogr.Ogretmenler.Unvan} {ogr.Ogretmenler.Kullanicilar?.Ad} {ogr.Ogretmenler.Kullanicilar?.Soyad}"
                            : "Atanmamış",
                        Sinif = ogr.Sinif,
                        KayitYili = ogr.KayitYili,
                        Eposta = ogr.Kullanicilar?.Eposta,
                        AktifMi = ogr.AktifMi == true,
                        HedefAkts = Sabitler.MEZUNIYET_TOPLAM_AKTS
                    };

                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                    if (aktifDonem != null)
                    {
                        byte bekliyor = (byte)SecimDurumu.Bekliyor;
                        byte onaylandi = (byte)SecimDurumu.Onaylandi;
                        byte reddedildi = (byte)SecimDurumu.Reddedildi;

                        var secimler = db.DersSecimleri
                            .Include(ds => ds.Dersler.Ogretmenler.Kullanicilar)
                            .Where(ds => ds.OgrenciID == ogrenciId && ds.DonemID == aktifDonem.DonemID && ds.AktifMi == true)
                            .ToList();

                        foreach (var secim in secimler)
                        {
                            model.SecilenDersler.Add(new OgrenciDersDetayViewModel
                            {
                                DersID = secim.DersID,
                                OgretmenID = secim.Dersler.OgretmenID,
                                DersKodu = secim.Dersler.DersKodu,
                                DersAd = secim.Dersler.DersAd,
                                Kredi = secim.Dersler.Kredi,
                                OgretmenAdSoyad = secim.Dersler.Ogretmenler != null
                                    ? $"{secim.Dersler.Ogretmenler.Kullanicilar?.Ad} {secim.Dersler.Ogretmenler.Kullanicilar?.Soyad}"
                                    : "Atanmamış",
                                Durum = ((SecimDurumu)secim.DurumID).ToAciklama() // Extension metot ile tek merkezden
                            });
                        }

                        // BR-06: Bekliyor ve Onaylandı durumundaki derslerin kredisi toplanır
                        model.AktifDonemToplamKredi = secimler
                            .Where(ds => ds.DurumID == bekliyor || ds.DurumID == onaylandi)
                            .Sum(ds => (int?)ds.Dersler.Kredi) ?? 0;

                        if (!secimler.Any())
                            model.AktifDonemOnayDurumu = "Ders Seçimi Yapılmadı";
                        else if (secimler.Any(ds => ds.DurumID == reddedildi))
                            model.AktifDonemOnayDurumu = "Reddedilmiş Dersler Var";
                        else if (secimler.Any(ds => ds.DurumID == bekliyor))
                            model.AktifDonemOnayDurumu = "Danışman Onayı Bekliyor";
                        else
                            model.AktifDonemOnayDurumu = "Tüm Seçimler Onaylandı";
                    }
                    else
                    {
                        model.AktifDonemOnayDurumu = "Sistemde Aktif Dönem Bulunmamaktadır";
                    }
                }

                // ---- FXF: Akademik analitik (salt okunur, mühürlü transkript verisi) ----
                // Opsiyoneldir: transkript alınamazsa temel detay yine gösterilir.
                try
                {
                    var trSonuc = new TranskriptServisi().GetirTranskriptYetkili(ogrenciId, islemYapanKullaniciId, rolId);
                    if (trSonuc.Basarili && trSonuc.Veri != null)
                    {
                        var t = trSonuc.Veri;

                        model.FakulteAd = t.FakulteAd;
                        model.GuncelGno = t.GuncelGno;
                        model.ToplamKazanilanKredi = t.ToplamKazanilanKredi;
                        model.ToplamKazanilanAkts = t.ToplamKazanilanAkts;
                        model.BasariliDersSayisi = t.BasariliDersSayisi;
                        model.BasarisizDersSayisi = t.BasarisizDersSayisi;
                        model.AkademikVeriVar = !t.HicNotYok;
                        model.GecmisDonemler = t.Donemler ?? new List<DonemNotlariViewModel>();

                        model.GnoTrend = model.GecmisDonemler
                            .Select(d => new OgrenciGnoNoktaViewModel { DonemAd = d.GosterimAdi, Ano = d.Ano, Gno = d.Gno })
                            .ToList();

                        foreach (var kv in (t.HarfDagilimi ?? new Dictionary<string, int>()))
                        {
                            switch ((kv.Key ?? "").Trim().ToUpperInvariant())
                            {
                                case "AA":
                                case "BA":
                                case "BB":
                                case "CB":
                                case "CC":
                                    model.HarfBasariliAdet += kv.Value;
                                    break;
                                case "DC":
                                case "DD":
                                    model.HarfSartliAdet += kv.Value;
                                    break;
                                case "FD":
                                case "FF":
                                case "DZ":
                                case "GR":
                                case "W":
                                    model.HarfBasarisizAdet += kv.Value;
                                    break;
                            }
                        }

                        var tekrar = new List<OgrenciTekrarDersViewModel>();
                        foreach (var don in model.GecmisDonemler)
                        {
                            foreach (var ders in (don.Dersler ?? new List<NotSatiriViewModel>()))
                            {
                                if (ders.TekrarEdildi) continue;   // sonraki dönemde tekrar alınmış eski deneme
                                string h = (ders.Harf ?? "").Trim().ToUpperInvariant();
                                bool sartli = h == "DC" || h == "DD";
                                bool basarisiz = h == "FD" || h == "FF" || h == "DZ" || h == "GR" || h == "W";
                                if (!sartli && !basarisiz) continue;

                                tekrar.Add(new OgrenciTekrarDersViewModel
                                {
                                    DersKodu = ders.DersKodu,
                                    DersAd = ders.DersAd,
                                    DonemAd = ders.DonemAd,
                                    Harf = ders.Harf,
                                    Kredi = ders.Kredi,
                                    SartliMi = sartli
                                });
                            }
                        }
                        model.TekrarDersleri = tekrar;
                        model.AlttanSartliDersSayisi = tekrar.Count;
                    }
                }
                catch (Exception exTr)
                {
                    LogHelper.Hata($"OgrenciServisi.GetirDetay akademik zenginleştirme hatası (OgrenciID={ogrenciId}).", exTr);
                }

                return SonucModel<OgrenciViewModel>.BasariliSonuc(model);
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"OgrenciServisi.GetirDetay({ogrenciId}) sırasında hata.", ex);
                return SonucModel<OgrenciViewModel>.HataSonuc("Detay bilgisi yüklenirken hata oluştu.");
            }
        }

        // --- FAZ 5.1 ÖĞRENCİ DASHBOARD ÖZETİ ---
        public SonucModel<OgrenciDashboardViewModel> GetirDashboardOzet(int ogrenciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogr = db.Ogrenciler
                        .Include(o => o.Kullanicilar)
                        .Include(o => o.Bolumler)
                        .Include(o => o.Ogretmenler.Kullanicilar)
                        .FirstOrDefault(o => o.OgrenciID == ogrenciId);

                    if (ogr == null) return SonucModel<OgrenciDashboardViewModel>.HataSonuc("Öğrenci kaydı bulunamadı.");

                    var model = new OgrenciDashboardViewModel();

                    // 5.1.1 Karşılama Bilgileri
                    model.AdSoyad = ogr.Kullanicilar.Ad + " " + ogr.Kullanicilar.Soyad;
                    model.OgrenciNo = ogr.OgrenciNo;
                    model.BolumAd = ogr.Bolumler.BolumAd;
                    model.Sinif = ogr.Sinif;
                    model.KayitYili = ogr.KayitYili;

                    // 5.1.2 Danışman Bilgi Kartı
                    if (ogr.Ogretmenler != null)
                    {
                        model.DanismanUnvanAdSoyad = ogr.Ogretmenler.Unvan + " " + ogr.Ogretmenler.Kullanicilar.Ad + " " + ogr.Ogretmenler.Kullanicilar.Soyad;
                        model.DanismanEposta = ogr.Ogretmenler.Kullanicilar.Eposta;
                    }
                    else
                    {
                        model.DanismanUnvanAdSoyad = "Danışman Atanmamış";
                        model.DanismanEposta = "-";
                    }

                    // 5.1.3 & 5.1.5 Aktif Dönem ve Pencere Durumu
                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                    if (aktifDonem != null)
                    {
                        model.AktifDonemVarMi = true;
                        model.AktifDonemAd = aktifDonem.DonemAd;

                        // FXF — mini takvim + "Önemli Tarihler" widget'ı için (salt okuma).
                        model.DonemBaslangicTarihi = aktifDonem.BaslangicTarihi;
                        model.DonemBitisTarihi = aktifDonem.BitisTarihi;
                        model.SecimBaslangicTarihi = aktifDonem.SecimBaslangicTarihi;
                        model.SecimBitisTarihi = aktifDonem.SecimBitisTarihi;
                        model.NotGirisBaslangicTarihi = aktifDonem.NotGirisBaslangicTarihi;
                        model.NotGirisBitisTarihi = aktifDonem.NotGirisBitisTarihi;

                        var simdi = DateTime.Now;
                        bool manuelKapali = aktifDonem.SecimManuelKapali == true;

                        if (manuelKapali)
                        {
                            model.SecimPenceresiAcikMi = false;
                            model.KalanSureMesaji = "Ders seçim işlemleri yönetim tarafından geçici olarak durdurulmuştur.";
                        }
                        else if (aktifDonem.SecimBaslangicTarihi.HasValue && simdi < aktifDonem.SecimBaslangicTarihi.Value)
                        {
                            model.SecimPenceresiAcikMi = false;
                            var fark = aktifDonem.SecimBaslangicTarihi.Value - simdi;
                            model.KalanSureMesaji = $"Ders seçimlerinin başlamasına {fark.Days} gün {fark.Hours} saat kaldı.";
                        }
                        else if (aktifDonem.SecimBitisTarihi.HasValue && simdi > aktifDonem.SecimBitisTarihi.Value)
                        {
                            model.SecimPenceresiAcikMi = false;
                            model.KalanSureMesaji = "Ders seçim süresi sona ermiştir.";
                        }
                        else if (aktifDonem.SecimBitisTarihi.HasValue)
                        {
                            model.SecimPenceresiAcikMi = true;
                            var fark = aktifDonem.SecimBitisTarihi.Value - simdi;
                            model.KalanSureMesaji = $"Ders seçimi bitimine {fark.Days} gün {fark.Hours} saat kaldı.";
                        }

                        // 5.1.4 İstatistik ve Özet Kartları
                        byte bekliyor = (byte)SecimDurumu.Bekliyor;
                        byte onaylandi = (byte)SecimDurumu.Onaylandi;
                        byte reddedildi = (byte)SecimDurumu.Reddedildi;

                        var secimler = db.DersSecimleri.Include(ds => ds.Dersler)
                            .Include("Dersler.DersSaatleri")
                            .Where(ds => ds.OgrenciID == ogrenciId && ds.DonemID == aktifDonem.DonemID && ds.AktifMi == true)
                            .ToList();

                        model.SecilenDersSayisi = secimler.Count;
                        model.OnayBekleyenSayisi = secimler.Count(s => s.DurumID == bekliyor);
                        model.OnaylananSayisi = secimler.Count(s => s.DurumID == onaylandi);
                        model.ReddedilenSayisi = secimler.Count(s => s.DurumID == reddedildi);

                        // BR-06 Uyarınca Toplam Kredi Yalnızca Bekleyen ve Onaylananlardan Hesaplanır
                        model.ToplamKredi = secimler
                            .Where(s => s.DurumID == bekliyor || s.DurumID == onaylandi)
                            .Sum(s => (int?)s.Dersler.Kredi) ?? 0;

                        // FXF — mini takvimde tekrarlayan ders günleri (1=Pzt .. 7=Paz).
                        model.HaftalikDersGunleri = secimler
                            .Where(s => s.DurumID == bekliyor || s.DurumID == onaylandi)
                            .Where(s => s.Dersler != null && s.Dersler.DersSaatleri != null)
                            .SelectMany(s => s.Dersler.DersSaatleri.Select(x => (int)x.Gun))
                            .Distinct()
                            .OrderBy(g => g)
                            .ToList();
                    }
                    else
                    {
                        model.AktifDonemVarMi = false;
                        model.SecimPenceresiAcikMi = false;
                        model.KalanSureMesaji = "Sistemde aktif bir akademik dönem tanımlanmamıştır.";
                    }

                    return SonucModel<OgrenciDashboardViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"OgrenciServisi.GetirDashboardOzet(OgrenciID={ogrenciId}) sırasında hata.", ex);
                return SonucModel<OgrenciDashboardViewModel>.HataSonuc("Dashboard verileri yüklenirken bir hata oluştu.");
            }
        }

        // --- FXB — Öğrenci "Profilim" / "Danışmanım" ekranları (salt okuma) ---
        // IDOR: OgrenciID dışarıdan ALINMAZ, KullaniciID'den türetilir.
        public SonucModel<OgrenciProfilViewModel> GetirProfil(int kullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogr = db.Ogrenciler
                        .Include(o => o.Kullanicilar)
                        .Include(o => o.Bolumler)
                        .Include(o => o.Ogretmenler.Kullanicilar)
                        .Include(o => o.Ogretmenler.Bolumler)
                        .FirstOrDefault(o => o.KullaniciID == kullaniciId);

                    if (ogr == null)
                        return SonucModel<OgrenciProfilViewModel>.HataSonuc("Öğrenci kaydı bulunamadı.");

                    var m = new OgrenciProfilViewModel
                    {
                        OgrenciNo = ogr.OgrenciNo,
                        AdSoyad = (ogr.Kullanicilar.Ad + " " + ogr.Kullanicilar.Soyad).Trim(),
                        Eposta = ogr.Kullanicilar.Eposta,
                        BolumAd = ogr.Bolumler != null ? ogr.Bolumler.BolumAd : "-",
                        KayitYili = ogr.KayitYili,
                        Sinif = ogr.Sinif,
                        AktifMi = ogr.AktifMi
                    };

                    if (ogr.Ogretmenler != null && ogr.Ogretmenler.Kullanicilar != null)
                    {
                        m.DanismanAtanmisMi = true;
                        m.DanismanUnvan = ogr.Ogretmenler.Unvan;
                        m.DanismanUnvanAdSoyad = (ogr.Ogretmenler.Unvan + " " + ogr.Ogretmenler.Kullanicilar.Ad + " " + ogr.Ogretmenler.Kullanicilar.Soyad).Trim();
                        m.DanismanEposta = ogr.Ogretmenler.Kullanicilar.Eposta;
                        m.DanismanBolumAd = ogr.Ogretmenler.Bolumler != null ? ogr.Ogretmenler.Bolumler.BolumAd : "-";
                    }

                    return SonucModel<OgrenciProfilViewModel>.BasariliSonuc(m);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"OgrenciServisi.GetirProfil(KullaniciID={kullaniciId}) hatası.", ex);
                return SonucModel<OgrenciProfilViewModel>.HataSonuc("Profil bilgileri yüklenirken hata oluştu.");
            }
        }

        // [Veri Bütünlüğü] Danışman Bölüm ve Aktiflik Uyumu Kontrolü
        private SonucModel DanismanGecerliMi(DersSecimDBEntities db, int? danismanId, int bolumId)
        {
            if (!danismanId.HasValue || danismanId <= 0) return SonucModel.BasariliSonuc();

            var ogretmen = db.Ogretmenler.FirstOrDefault(o => o.OgretmenID == danismanId.Value);
            if (ogretmen == null) return SonucModel.HataSonuc("Seçilen danışman sistemde bulunamadı.");
            if (!ogretmen.AktifMi) return SonucModel.HataSonuc("Pasif durumdaki bir öğretim görevlisi danışman olarak atanamaz.");
            if (ogretmen.BolumID != bolumId) return SonucModel.HataSonuc("[Veri Bütünlüğü] Danışman, öğrencinin bölümüyle aynı bölüme ait olmalıdır.");

            return SonucModel.BasariliSonuc();
        }
    }
}