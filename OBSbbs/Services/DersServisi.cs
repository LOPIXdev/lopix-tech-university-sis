using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using Newtonsoft.Json;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;

namespace OBSbbs.Services
{
    public class DersServisi
    {
        // 1. Ders Listeleme ve Dinamik Filtreleme (4.6.5 Doluluk formatı dahil)
        public SonucModel<List<DersViewModel>> Listele(string dersKodu = null, string dersAd = null, int? bolumId = null, int? donemId = null, int? ogretmenId = null, bool? sadeceAktifler = null)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var sorgu = db.Dersler.AsQueryable();

                    if (sadeceAktifler.HasValue)
                        sorgu = sorgu.Where(d => d.AktifMi == sadeceAktifler.Value);

                    if (!string.IsNullOrWhiteSpace(dersKodu))
                        sorgu = sorgu.Where(d => d.DersKodu.Contains(dersKodu.Trim()));

                    if (!string.IsNullOrWhiteSpace(dersAd))
                    {
                        var aranan = dersAd.Trim().ToLower();
                        sorgu = sorgu.Where(d => d.DersAd.ToLower().Contains(aranan));
                    }

                    if (bolumId.HasValue && bolumId > 0)
                        sorgu = sorgu.Where(d => d.BolumID == bolumId.Value);

                    if (donemId.HasValue && donemId > 0)
                        sorgu = sorgu.Where(d => d.DonemID == donemId.Value);

                    if (ogretmenId.HasValue && ogretmenId > 0)
                        sorgu = sorgu.Where(d => d.OgretmenID == ogretmenId.Value);

                    var liste = sorgu
                        .OrderBy(d => d.Sinif)
                        .ThenBy(d => d.DersKodu)
                        .Select(d => new DersViewModel
                        {
                            DersID = d.DersID,
                            DersKodu = d.DersKodu,
                            DersAd = d.DersAd,
                            Kredi = d.Kredi,
                            Kontenjan = d.Kontenjan,
                            DoluKontenjan = d.DoluKontenjan,
                            OgretmenID = d.OgretmenID,
                            BolumID = d.BolumID,
                            DonemID = d.DonemID,
                            Sinif = (byte)(d.Sinif ?? 0), // Nullable byte cast hatası düzeltildi
                            ZorunluMu = d.ZorunluMu,
                            AktifMi = d.AktifMi == true,
                            BolumAd = d.Bolumler.BolumAd,
                            DonemAd = d.Donemler.DonemAd,
                            OgretmenAdSoyad = d.Ogretmenler.Unvan + " " + d.Ogretmenler.Kullanicilar.Ad + " " + d.Ogretmenler.Kullanicilar.Soyad
                        }).ToList();

                    return SonucModel<List<DersViewModel>>.BasariliSonuc(liste);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("DersServisi.Listele hatası", ex);
                return SonucModel<List<DersViewModel>>.HataSonuc("Ders listesi alınamadı.");
            }
        }

        // 2. ID'ye Göre Ders ve Program Getirme
        public SonucModel<DersViewModel> GetirById(int dersId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ders = db.Dersler.FirstOrDefault(d => d.DersID == dersId);
                    if (ders == null) return SonucModel<DersViewModel>.HataSonuc("Ders bulunamadı.");

                    var model = new DersViewModel
                    {
                        DersID = ders.DersID,
                        DersKodu = ders.DersKodu,
                        DersAd = ders.DersAd,
                        Kredi = ders.Kredi,
                        Kontenjan = ders.Kontenjan,
                        DoluKontenjan = ders.DoluKontenjan,
                        OgretmenID = ders.OgretmenID,
                        BolumID = ders.BolumID,
                        DonemID = ders.DonemID,
                        Sinif = (byte)(ders.Sinif ?? 0), // Nullable byte cast hatası düzeltildi
                        ZorunluMu = ders.ZorunluMu,
                        AktifMi = ders.AktifMi == true,
                        DersSaatleri = db.DersSaatleri // DersProgrami tablosu DersSaatleri olarak güncellendi
                            .Where(dp => dp.DersID == dersId)
                            .Select(dp => new DersSaatiViewModel
                            {
                                ProgramID = dp.DersSaatID,
                                DersID = dp.DersID,
                                Gun = dp.Gun,
                                BaslangicSaati = dp.BaslangicSaati,
                                BitisSaati = dp.BitisSaati,
                                Derslik = dp.Derslik
                            }).ToList()
                    };

                    foreach (var saat in model.DersSaatleri)
                    {
                        saat.GunAdi = Enum.GetName(typeof(GunTipi), (GunTipi)saat.Gun);
                    }

                    DoldurDropdownlar(model, db);
                    return SonucModel<DersViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"DersServisi.GetirById({dersId}) hatası", ex);
                return SonucModel<DersViewModel>.HataSonuc("Ders bilgisi yüklenemedi.");
            }
        }

        // 3. 4.6.2: Çakışma Doğrulama Motoru (İş Kuralları)
        public SonucModel SaatleriDogrula(List<DersSaatiViewModel> saatler, int dersId, int ogretmenId, int donemId, DersSecimDBEntities db)
        {
            if (saatler == null || !saatler.Any())
                return SonucModel.BasariliSonuc();

            // Kural 1 & 4.6.2.2: Kendi içinde başlangıç/bitiş ve çakışma kontrolü
            for (int i = 0; i < saatler.Count; i++)
            {
                var s1 = saatler[i];
                if (s1.BaslangicSaati >= s1.BitisSaati)
                {
                    string gunAdi = Enum.GetName(typeof(GunTipi), (GunTipi)s1.Gun);
                    return SonucModel.HataSonuc($"{gunAdi} günü için başlangıç saati bitiş saatinden önce olmalıdır.");
                }

                for (int j = i + 1; j < saatler.Count; j++)
                {
                    var s2 = saatler[j];
                    if (s1.Gun == s2.Gun)
                    {
                        // Çakışma Formülü: StartA < EndB && StartB < EndA
                        if (s1.BaslangicSaati < s2.BitisSaati && s2.BaslangicSaati < s1.BitisSaati)
                        {
                            string gunAdi = Enum.GetName(typeof(GunTipi), (GunTipi)s1.Gun);
                            return SonucModel.HataSonuc($"Dersin kendi saatleri çakışıyor! ({gunAdi}: {s1.BaslangicSaati:hh\\:mm}-{s1.BitisSaati:hh\\:mm} ile {s2.BaslangicSaati:hh\\:mm}-{s2.BitisSaati:hh\\:mm})");
                        }
                    }
                }
            }

            // 4.6.2.3 & BR-12: Öğretmen Çakışması Kontrolü
            var ogretmenDigerProgramlar = db.DersSaatleri
                .Where(dp => dp.DersID != dersId &&
                             dp.Dersler.OgretmenID == ogretmenId &&
                             dp.Dersler.DonemID == donemId &&
                             dp.Dersler.AktifMi == true)
                .Select(dp => new { dp.Gun, dp.BaslangicSaati, dp.BitisSaati, dp.Dersler.DersKodu, dp.Dersler.DersAd })
                .ToList();

            foreach (var yeniSaat in saatler)
            {
                var cakisim = ogretmenDigerProgramlar.FirstOrDefault(p =>
                    p.Gun == yeniSaat.Gun &&
                    p.BaslangicSaati < yeniSaat.BitisSaati &&
                    yeniSaat.BaslangicSaati < p.BitisSaati);

                if (cakisim != null)
                {
                    string gunAdi = Enum.GetName(typeof(GunTipi), (GunTipi)yeniSaat.Gun);
                    return SonucModel.HataSonuc($"Öğretim görevlisinin bu saatte başka bir dersi var! Çakışan Ders: {cakisim.DersKodu} - {cakisim.DersAd} ({gunAdi} {cakisim.BaslangicSaati:hh\\:mm}-{cakisim.BitisSaati:hh\\:mm})");
                }
            }

            // 4.6.2.4: Derslik Çakışması Kontrolü
            var derslikDigerProgramlar = db.DersSaatleri
                .Where(dp => dp.DersID != dersId &&
                             dp.Dersler.DonemID == donemId &&
                             dp.Dersler.AktifMi == true)
                .Select(dp => new { dp.Gun, dp.BaslangicSaati, dp.BitisSaati, dp.Derslik, dp.Dersler.DersKodu })
                .ToList();

            foreach (var yeniSaat in saatler)
            {
                if (!string.IsNullOrWhiteSpace(yeniSaat.Derslik))
                {
                    var cakisim = derslikDigerProgramlar.FirstOrDefault(p =>
                        p.Gun == yeniSaat.Gun &&
                        p.Derslik.Trim().ToLower() == yeniSaat.Derslik.Trim().ToLower() &&
                        p.BaslangicSaati < yeniSaat.BitisSaati &&
                        yeniSaat.BaslangicSaati < p.BitisSaati);

                    if (cakisim != null)
                    {
                        string gunAdi = Enum.GetName(typeof(GunTipi), (GunTipi)yeniSaat.Gun);
                        return SonucModel.HataSonuc($"'{yeniSaat.Derslik}' dersliği bu saatte dolu! ({cakisim.DersKodu} dersi - {gunAdi} {cakisim.BaslangicSaati:hh\\:mm}-{cakisim.BitisSaati:hh\\:mm})");
                    }
                }
            }

            return SonucModel.BasariliSonuc();
        }

        // 3.1 Ders kodu benzersizliği — TEK KAYNAK (Ekle, Güncelle ve canlı AJAX kontrolü aynı yeri kullanır).
        // Benzersizlik kapsamı: DersKodu + DonemID (aynı kod farklı dönemlerde geçerlidir).
        // Düzenlemede kaydın KENDİSİ haricDersId ile dışlanır; pasif ders çakışması ayrı mesajla bildirilir.
        private bool DersKoduCakisiyorMu(DersSecimDBEntities db, string temizKod, int donemId, int? haricDersId, out string mesaj)
        {
            mesaj = null;
            int haric = haricDersId ?? 0;

            var cakisan = db.Dersler
                .Where(d => d.DersKodu == temizKod && d.DonemID == donemId && d.DersID != haric)
                .Select(d => new { d.AktifMi })
                .FirstOrDefault();

            if (cakisan == null) return false;

            mesaj = cakisan.AktifMi
                ? $"'{temizKod}' kodlu ders seçilen dönemde zaten tanımlı."
                : $"'{temizKod}' kodu seçilen dönemde pasif durumdaki bir derse ait. Aynı kodu kullanmak için önce o dersi yeniden aktifleştirin.";
            return true;
        }

        // 3.2 Ders kodu müsait mi? — Ekle/Düzenle formundaki canlı (AJAX) geri bildirim için.
        // haricDersId: düzenlenen dersin kendi ID'si (Ekle'de null). Sunucu kaydında ayrıca doğrulanır.
        public SonucModel<bool> DersKoduMusaitMi(string dersKodu, int donemId, int? haricDersId)
        {
            try
            {
                string temizKod = (dersKodu ?? "").Trim().ToUpper();

                if (temizKod.Length < 2 || temizKod.Length > 15)
                    return SonucModel<bool>.BasariliSonuc(false, "Ders kodu 2 ile 15 karakter arasında olmalıdır.");

                if (donemId <= 0)
                    return SonucModel<bool>.BasariliSonuc(false, "Önce bir dönem seçiniz.");

                using (var db = new DersSecimDBEntities())
                {
                    if (!db.Donemler.Any(d => d.DonemID == donemId))
                        return SonucModel<bool>.BasariliSonuc(false, "Seçilen dönem bulunamadı.");

                    string cakismaMesaji;
                    if (DersKoduCakisiyorMu(db, temizKod, donemId, haricDersId, out cakismaMesaji))
                        return SonucModel<bool>.BasariliSonuc(false, cakismaMesaji);

                    return SonucModel<bool>.BasariliSonuc(true, "Bu ders kodu bu dönemde kullanılabilir.");
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("DersServisi.DersKoduMusaitMi hatası", ex);
                // Canlı kontrol hata verirse form BLOKLANMAZ; asıl doğrulama kayıt anında yapılır.
                return SonucModel<bool>.HataSonuc("Ders kodu şu an kontrol edilemedi.");
            }
        }

        // 4. Yeni Ders Ekleme
        public SonucModel Ekle(DersViewModel model, int islemYapanId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    string temizKod = model.DersKodu.Trim().ToUpper();
                    string kodCakismaMesaji;
                    if (DersKoduCakisiyorMu(db, temizKod, model.DonemID, null, out kodCakismaMesaji))
                    {
                        return SonucModel.HataSonuc(kodCakismaMesaji);
                    }

                    // Ders saatleri çakışma doğrulaması
                    var dogrulama = SaatleriDogrula(model.DersSaatleri, 0, model.OgretmenID, model.DonemID, db);
                    if (!dogrulama.Basarili) return dogrulama;

                    using (var tx = db.Database.BeginTransaction())
                    {
                        try
                        {
                            var yeniDers = new Dersler
                            {
                                DersKodu = temizKod,
                                DersAd = model.DersAd.Trim(),
                                Kredi = model.Kredi,
                                Kontenjan = model.Kontenjan,
                                DoluKontenjan = 0,
                                OgretmenID = model.OgretmenID,
                                BolumID = model.BolumID,
                                DonemID = model.DonemID,
                                Sinif = model.Sinif,
                                ZorunluMu = model.ZorunluMu,
                                AktifMi = true
                            };

                            db.Dersler.Add(yeniDers);
                            db.SaveChanges(); // DersID oluştu

                            // Saatlerin eklenmesi
                            if (model.DersSaatleri != null && model.DersSaatleri.Any())
                            {
                                foreach (var saat in model.DersSaatleri)
                                {
                                    db.DersSaatleri.Add(new DersSaatleri
                                    {
                                        DersID = yeniDers.DersID,
                                        Gun = saat.Gun,
                                        BaslangicSaati = saat.BaslangicSaati,
                                        BitisSaati = saat.BitisSaati,
                                        Derslik = saat.Derslik.Trim()
                                    });
                                }
                                db.SaveChanges();
                            }

                            tx.Commit();
                            LogHelper.Islem($"[4.6.1] Yeni ders eklendi: {yeniDers.DersKodu} - {yeniDers.DersAd} (Yapan: {islemYapanId})");
                            return SonucModel.BasariliSonuc("Ders ve haftalık program başarıyla eklendi.");
                        }
                        catch (Exception innerEx)
                        {
                            tx.Rollback();
                            // innerEx doğrudan metoda eklendiğinde patlıyorsa (Kullanılmayan değişken hatası), metne gömüldü
                            LogHelper.Hata("DersServisi.Ekle transaction hatası: " + innerEx.Message);
                            return SonucModel.HataSonuc("Ders kaydı sırasında veritabanı hatası oluştu.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("DersServisi.Ekle genel hata", ex);
                return SonucModel.HataSonuc("İşlem gerçekleştirilemedi.");
            }
        }

        // 5. 4.6.3: Ders Güncelleme (Kontenjan Kuralı Dahil)
        public SonucModel Guncelle(DersViewModel model, int islemYapanId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ders = db.Dersler.FirstOrDefault(d => d.DersID == model.DersID);
                    if (ders == null) return SonucModel.HataSonuc("Güncellenecek ders bulunamadı.");

                    // 4.6.3: Kontenjan güncelleme kuralı
                    if (model.Kontenjan < ders.DoluKontenjan)
                    {
                        return SonucModel.HataSonuc($"Yeni kontenjan ({model.Kontenjan}), mevcut kayıtlı öğrenci sayısından ({ders.DoluKontenjan}) küçük olamaz.");
                    }

                    // =========================================================================
                    // BR-05 & BR-06: Aktif Seçim Varken Dönem/Bölüm Kilidi ve Kredi Aşım Kontrolü
                    // =========================================================================
                    byte bekliyor = (byte)SecimDurumu.Bekliyor;
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;

                    bool aktifSecimVar = db.DersSecimleri.Any(ds => ds.DersID == ders.DersID && ds.AktifMi == true && (ds.DurumID == bekliyor || ds.DurumID == onaylandi));

                    if (aktifSecimVar)
                    {
                        if (ders.DonemID != model.DonemID)
                            return SonucModel.HataSonuc("[BR-05] Bu derse ait aktif ders seçimleri bulunduğu için dersin dönemi değiştirilemez.");

                        if (ders.BolumID != model.BolumID)
                            return SonucModel.HataSonuc("[BR-05] Bu derse ait aktif ders seçimleri bulunduğu için dersin bölümü değiştirilemez.");

                        if (ders.Kredi != model.Kredi)
                        {
                            int fark = model.Kredi - ders.Kredi;
                            if (fark > 0)
                            {
                                var etkilenenOgrenciler = db.DersSecimleri
                                    .Where(ds => ds.DersID == ders.DersID && ds.AktifMi == true && (ds.DurumID == bekliyor || ds.DurumID == onaylandi))
                                    .Select(ds => ds.OgrenciID).Distinct().ToList();

                                var secimServisi = new DersSecimServisi();

                                // FXB7.2: Limit artık öğrenci bazlıdır; sabit Ayarlar.MaksimumKredi ile
                                // karşılaştırmak sınamalı öğrenci için sessiz tutarsızlık üretiyordu.
                                // N+1 ÖNLEMİ: GetirOgrenciLimiti öğrenci başına çağrılmaz; etkilenen tüm
                                // öğrencilerin dönem özetleri TEK sorguda çekilip son dönem GNO'su
                                // bellekte bulunur, kademe saf Hesapla(gno) metoduyla hesaplanır.
                                // Sıralama ölçütü KrediLimitiServisi/GnoServisi ile BİREBİR aynıdır.
                                var donemOzetleri = db.OgrenciDonemOzetleri
                                    .Where(o => etkilenenOgrenciler.Contains(o.OgrenciID) && o.AktifMi)
                                    .Select(o => new
                                    {
                                        o.OgrenciID,
                                        o.DonemID,
                                        o.Donemler.AkademikYil,
                                        o.Donemler.DonemTipi,
                                        o.Gno
                                    })
                                    .ToList();

                                var sonGnolar = donemOzetleri
                                    .GroupBy(o => o.OgrenciID)
                                    .ToDictionary(
                                        g => g.Key,
                                        g => g.OrderBy(o => o.AkademikYil, StringComparer.Ordinal)
                                              .ThenBy(o => o.DonemTipi)
                                              .ThenBy(o => o.DonemID)
                                              .Last().Gno);

                                var krediLimitiServisi = new KrediLimitiServisi();

                                foreach (var ogrId in etkilenenOgrenciler)
                                {
                                    int mevcut = secimServisi.KrediHesapla(ogrId, ders.DonemID, db);

                                    decimal? ogrGno;
                                    if (!sonGnolar.TryGetValue(ogrId, out ogrGno))
                                        ogrGno = null; // özeti yok → yeni kayıt kademesi (taban limit)

                                    int etkinLimit = krediLimitiServisi.Hesapla(ogrGno).EtkinLimit;

                                    if (mevcut + fark > etkinLimit)
                                        return SonucModel.HataSonuc($"[BR-06] Kredi artırılamaz: Bu dersi seçmiş en az bir öğrencinin toplam kredisi kendi kredi limitini ({etkinLimit} Kredi) aşacaktır.");
                                }
                            }
                        }
                    }

                    string temizKod = model.DersKodu.Trim().ToUpper();
                    string kodCakismaMesaji;
                    if (DersKoduCakisiyorMu(db, temizKod, model.DonemID, model.DersID, out kodCakismaMesaji))
                    {
                        return SonucModel.HataSonuc(kodCakismaMesaji);
                    }

                    var dogrulama = SaatleriDogrula(model.DersSaatleri, model.DersID, model.OgretmenID, model.DonemID, db);
                    if (!dogrulama.Basarili) return dogrulama;

                    using (var tx = db.Database.BeginTransaction())
                    {
                        try
                        {
                            ders.DersKodu = temizKod;
                            ders.DersAd = model.DersAd.Trim();
                            ders.Kredi = model.Kredi;
                            ders.Kontenjan = model.Kontenjan;
                            ders.OgretmenID = model.OgretmenID;
                            ders.BolumID = model.BolumID;
                            ders.DonemID = model.DonemID;
                            ders.Sinif = model.Sinif;
                            ders.ZorunluMu = model.ZorunluMu;

                            // Mevcut saatleri temizleyip yenilerini ekleme
                            var eskiSaatler = db.DersSaatleri.Where(dp => dp.DersID == ders.DersID).ToList();
                            db.DersSaatleri.RemoveRange(eskiSaatler);

                            if (model.DersSaatleri != null && model.DersSaatleri.Any())
                            {
                                foreach (var saat in model.DersSaatleri)
                                {
                                    db.DersSaatleri.Add(new DersSaatleri
                                    {
                                        DersID = ders.DersID,
                                        Gun = saat.Gun,
                                        BaslangicSaati = saat.BaslangicSaati,
                                        BitisSaati = saat.BitisSaati,
                                        Derslik = saat.Derslik.Trim()
                                    });
                                }
                            }

                            db.SaveChanges();
                            tx.Commit();

                            LogHelper.Islem($"[4.6.3] Ders güncellendi: {ders.DersKodu} (Yapan: {islemYapanId})");
                            return SonucModel.BasariliSonuc("Ders bilgileri ve saatleri başarıyla güncellendi.");
                        }
                        catch (Exception innerEx)
                        {
                            tx.Rollback();
                            LogHelper.Hata("DersServisi.Guncelle transaction hatası: " + innerEx.Message);
                            return SonucModel.HataSonuc("Güncelleme sırasında hata oluştu.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("DersServisi.Guncelle genel hata", ex);
                return SonucModel.HataSonuc("İşlem gerçekleştirilemedi.");
            }
        }

        // 6. 4.6.4: Pasife Alma ve Seçim Koruma Kuralı (BR-11)
        public SonucModel Pasiflestir(int dersId, int islemYapanId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ders = db.Dersler.FirstOrDefault(d => d.DersID == dersId);
                    if (ders == null) return SonucModel.HataSonuc("Ders bulunamadı.");

                    // BR-11: Onaylanmış seçimi varsa pasife alınamaz
                    byte onayliDurum = (byte)SecimDurumu.Onaylandi;
                    // --- YENİ (EKLENECEK KISIM) ---
                    bool onayliSecimVar = db.DersSecimleri.Any(ds => ds.DersID == dersId && ds.DurumID == onayliDurum && ds.AktifMi == true);
                    if (onayliSecimVar) return SonucModel.HataSonuc("Ders pasife alınamaz! Bu dersi onaylanmış olarak alan öğrenciler var. (BR-11)");

                    int bekleyenSayisi = db.DersSecimleri.Count(ds => ds.DersID == dersId && ds.AktifMi == true && ds.DurumID == (byte)Ortak.SecimDurumu.Bekliyor);
                    if (bekleyenSayisi > 0)
                        return SonucModel.HataSonuc($"[BR-11] Bu derse ait {bekleyenSayisi} adet onay bekleyen seçim var. Ders pasife alınamaz; önce bu seçimler sonuçlandırılmalıdır.");

                    ders.AktifMi = false;
                    db.SaveChanges();

                    LogHelper.Islem($"[4.6.4] Ders pasife alındı: {ders.DersKodu} (Yapan: {islemYapanId})");
                    return SonucModel.BasariliSonuc("Ders başarıyla pasife alındı.");
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("DersServisi.Pasiflestir hatası", ex);
                return SonucModel.HataSonuc("İşlem gerçekleştirilemedi.");
            }
        }

        // 7. Aktifleştirme
        public SonucModel Aktiflestir(int dersId, int islemYapanId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ders = db.Dersler.FirstOrDefault(d => d.DersID == dersId);
                    if (ders == null) return SonucModel.HataSonuc("Ders bulunamadı.");

                    ders.AktifMi = true;
                    db.SaveChanges();

                    LogHelper.Islem($"Ders yeniden aktifleştirildi: {ders.DersKodu} (Yapan: {islemYapanId})");
                    return SonucModel.BasariliSonuc("Ders başarıyla aktifleştirildi.");
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("DersServisi.Aktiflestir hatası", ex);
                return SonucModel.HataSonuc("İşlem gerçekleştirilemedi.");
            }
        }

        // 7.1 FXB3 — Bir dersin sınav bileşenlerini (Vize/Final/Ödev + ağırlık %) topluca kaydeder.
        // UPSERT + soft-delete; ağırlık toplamı Sabitler.SINAV_AGIRLIK_TOPLAMI olmalıdır.
        // NOT: Mühürlü ders kontrolü (DersNotSonuclari) sonraki fazın konusudur, burada yapılmaz.
        public SonucModel SinavlariKaydet(int dersId, List<DersSinavViewModel> sinavlar, int kullaniciId)
        {
            return IslemCalistirici.TransactionIle(db =>
            {
                // 1. Ders var mı, aktif mi
                var ders = db.Dersler.FirstOrDefault(d => d.DersID == dersId);
                if (ders == null || ders.AktifMi != true)
                    return SonucModel.HataSonuc("İşlem yapılacak ders bulunamadı veya aktif değil.");

                var gelen = sinavlar ?? new List<DersSinavViewModel>();

                // 2. Aynı sınav tipi listede iki kez
                if (gelen.GroupBy(s => s.SinavTipiID).Any(g => g.Count() > 1))
                    return SonucModel.HataSonuc("Aynı sınav tipi birden fazla bileşen olarak eklenemez.");

                // 3. Ağırlık aralığı
                if (gelen.Any(s => s.AgirlikYuzdesi < 1 || s.AgirlikYuzdesi > 100))
                    return SonucModel.HataSonuc("Her sınav bileşeninin ağırlık yüzdesi 1 ile 100 arasında olmalıdır.");

                // 4. Ağırlık toplamı (en az bir bileşen varsa)
                int toplam = gelen.Sum(s => (int)s.AgirlikYuzdesi);
                if (gelen.Any() && toplam != Sabitler.SINAV_AGIRLIK_TOPLAMI)
                    return SonucModel.HataSonuc($"[BR-24] Sınav bileşenlerinin ağırlık toplamı {Sabitler.SINAV_AGIRLIK_TOPLAMI} olmalıdır. Şu anki toplam: {toplam}.");

                // Geçerli/aktif sınav tipi mi
                var gecerliTipler = db.SinavTipleri.Where(t => t.AktifMi).Select(t => t.SinavTipiID).ToList();
                if (gelen.Any(s => !gecerliTipler.Contains(s.SinavTipiID)))
                    return SonucModel.HataSonuc("Geçersiz veya pasif bir sınav tipi seçildi.");

                // 5-6. UPSERT + soft delete (retry idempotent: satırlar her çalışmada taze okunur)
                var mevcutSatirlar = db.Sinavlar.Where(s => s.DersID == dersId).ToList();

                var eskiJson = JsonConvert.SerializeObject(
                    mevcutSatirlar.Where(s => s.AktifMi)
                        .Select(s => new { s.SinavTipiID, s.AgirlikYuzdesi }).ToList());

                var gelenTipler = gelen.Select(s => s.SinavTipiID).ToList();

                // Listeden çıkarılanlar: fiziksel silme YOK, AktifMi = false
                foreach (var satir in mevcutSatirlar.Where(s => s.AktifMi && !gelenTipler.Contains(s.SinavTipiID)))
                    satir.AktifMi = false;

                foreach (var g in gelen)
                {
                    // (DersID, SinavTipiID) ile pasif kayıt varsa onu geri aç (UQ_Sinavlar_Ders_Tip ihlalini önler)
                    var mevcut = mevcutSatirlar.FirstOrDefault(s => s.SinavTipiID == g.SinavTipiID);
                    if (mevcut != null)
                    {
                        mevcut.AktifMi = true;
                        mevcut.AgirlikYuzdesi = g.AgirlikYuzdesi;
                        mevcut.Tarih = g.Tarih;
                        mevcut.Derslik = g.Derslik?.Trim() ?? "";
                    }
                    else
                    {
                        db.Sinavlar.Add(new Sinavlar
                        {
                            DersID = dersId,
                            SinavTipiID = g.SinavTipiID,
                            AgirlikYuzdesi = g.AgirlikYuzdesi,
                            Tarih = g.Tarih,
                            Derslik = g.Derslik?.Trim() ?? "",
                            AktifMi = true,
                            OlusturmaTarihi = DateTime.Now
                        });
                    }
                }

                db.SaveChanges();

                // 7. Denetim: eski ve yeni bileşen dağılımı JSON
                var yeniJson = JsonConvert.SerializeObject(
                    gelen.Select(s => new { s.SinavTipiID, s.AgirlikYuzdesi }).ToList());

                DenetimHelper.Yaz(db, kullaniciId, IslemTipi.Guncelle, "Sinavlar", dersId,
                    $"[FXB3] '{ders.DersKodu}' dersinin sınav bileşenleri güncellendi.", eskiJson, yeniJson);

                return SonucModel.BasariliSonuc("Sınav bileşenleri başarıyla kaydedildi.");
            });
        }

        // 8. Dropdown Doldurucu
        public void DoldurDropdownlar(DersViewModel model, DersSecimDBEntities db = null)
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

                model.DonemlerListesi = db.Donemler
                    .Where(d => d.AktifMi == true)
                    .OrderByDescending(d => d.DonemID)
                    .Select(d => new SelectListItem { Value = d.DonemID.ToString(), Text = d.DonemAd }).ToList();

                var ogretmenler = db.Ogretmenler
                    .Where(o => o.AktifMi == true)
                    .Select(o => new
                    {
                        o.OgretmenID,
                        o.Unvan,
                        Ad = o.Kullanicilar.Ad,
                        Soyad = o.Kullanicilar.Soyad
                    }).ToList();

                model.OgretmenlerListesi = ogretmenler
                    .OrderBy(o => o.Ad)
                    .Select(o => new SelectListItem
                    {
                        Value = o.OgretmenID.ToString(),
                        Text = o.Unvan + " " + o.Ad + " " + o.Soyad
                    }).ToList();
            }
            finally
            {
                if (kendiDbAcildi) db.Dispose();
            }
        }
    }
}