using System;
using System.Collections.Generic;
using System.Linq;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Models.ViewModels;

namespace OBSbbs.Services
{
    public class BolumServisi
    {
        // 1. Tüm Bölümleri Listele (Aktiflik filtresine göre)
        public SonucModel<List<BolumViewModel>> Listele(bool? sadeceAktifler = null, int? fakulteId = null)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var sorgu = db.Bolumler.AsQueryable();

                    if (sadeceAktifler.HasValue)
                    {
                        sorgu = sorgu.Where(b => b.AktifMi == sadeceAktifler.Value);
                    }

                    if (fakulteId.HasValue)
                    {
                        sorgu = sorgu.Where(b => b.FakulteID == fakulteId.Value);
                    }

                    // FakulteAd navigation ile tek sorguda (LEFT JOIN) çekilir; fakültesiz bölümde null döner.
                    var liste = sorgu.Select(b => new BolumViewModel
                    {
                        BolumID = b.BolumID,
                        BolumKodu = b.BolumKodu,
                        BolumAd = b.BolumAd,
                        AktifMi = b.AktifMi,
                        OlusturmaTarihi = b.OlusturmaTarihi,
                        AktifOgrenciSayisi = b.Ogrenciler.Count(o => o.AktifMi),
                        AktifDersSayisi = b.Dersler.Count(d => d.AktifMi),
                        FakulteID = b.FakulteID,
                        FakulteAd = b.Fakulteler.FakulteAd
                    }).OrderBy(b => b.BolumAd).ToList();

                    return SonucModel<List<BolumViewModel>>.BasariliSonuc(liste);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("BolumServisi.Listele sırasında hata oluştu.", ex);
                return SonucModel<List<BolumViewModel>>.HataSonuc("Bölüm listesi alınırken bir hata oluştu.");
            }
        }

        // 2. ID ile Tek Bölüm Getir (Düzenleme ekranı için)
        public SonucModel<BolumViewModel> GetirById(int id)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var bolum = db.Bolumler
                        .Where(b => b.BolumID == id)
                        .Select(b => new BolumViewModel
                        {
                            BolumID = b.BolumID,
                            BolumKodu = b.BolumKodu,
                            BolumAd = b.BolumAd,
                            AktifMi = b.AktifMi,
                            OlusturmaTarihi = b.OlusturmaTarihi,
                            FakulteID = b.FakulteID,
                            FakulteAd = b.Fakulteler.FakulteAd
                        }).FirstOrDefault();

                    if (bolum == null)
                        return SonucModel<BolumViewModel>.HataSonuc("Aranan bölüm bulunamadı.");

                    return SonucModel<BolumViewModel>.BasariliSonuc(bolum);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"BolumServisi.GetirById (ID: {id}) sırasında hata oluştu.", ex);
                return SonucModel<BolumViewModel>.HataSonuc("Bölüm bilgisi yüklenirken bir hata oluştu.");
            }
        }

        // 3. Yeni Bölüm Ekle
        public SonucModel Ekle(BolumViewModel model, int kullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    // Kural 4.2.2: Aynı kod veya ada sahip aktif bölüm kontrolü
                    string temizKod = (model.BolumKodu ?? "").Trim();
                    string temizAd = (model.BolumAd ?? "").Trim();

                    bool varMi = db.Bolumler.Any(b => b.AktifMi && (b.BolumKodu == temizKod || b.BolumAd == temizAd));

                    if (varMi)
                        return SonucModel.HataSonuc("Bu bölüm kodu veya bölüm adı ile kayıtlı aktif bir bölüm zaten var.");

                    var yeniBolum = new Bolumler
                    {
                        BolumKodu = model.BolumKodu.Trim().ToUpper(),
                        BolumAd = model.BolumAd.Trim(),
                        AktifMi = true,
                        OlusturmaTarihi = DateTime.Now,
                        FakulteID = model.FakulteID
                    };

                    db.Bolumler.Add(yeniBolum);
                    db.SaveChanges();

                    LogHelper.IslemYaz(kullaniciId, "Ekle", "Bolumler", yeniBolum.BolumID, $"Yeni bölüm eklendi: {yeniBolum.BolumAd} ({yeniBolum.BolumKodu})");

                    return SonucModel.BasariliSonuc("Bölüm başarıyla kaydedildi.");
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("BolumServisi.Ekle sırasında hata oluştu.", ex);
                return SonucModel.HataSonuc("Bölüm kaydedilirken bir sistem hatası oluştu.");
            }
        }

        // 4. Bölüm Güncelle
        public SonucModel Guncelle(BolumViewModel model, int kullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var bolum = db.Bolumler.Find(model.BolumID);
                    if (bolum == null)
                        return SonucModel.HataSonuc("Güncellenecek bölüm bulunamadı.");

                    // Kendisi hariç aynı kod/isim kontrolü
                    string temizKod = (model.BolumKodu ?? "").Trim();
                    string temizAd = (model.BolumAd ?? "").Trim();
                    int hedefId = model.BolumID;

                    bool cakismaVarMi = db.Bolumler.Any(b => b.BolumID != hedefId && b.AktifMi && (b.BolumKodu == temizKod || b.BolumAd == temizAd));

                    if (cakismaVarMi)
                        return SonucModel.HataSonuc("Girilen bölüm kodu veya adı başka bir aktif bölüm tarafından kullanılıyor.");

                    bolum.BolumKodu = model.BolumKodu.Trim().ToUpper();
                    bolum.BolumAd = model.BolumAd.Trim();
                    bolum.FakulteID = model.FakulteID;
                    bolum.GuncellemeTarihi = DateTime.Now;

                    db.SaveChanges();

                    LogHelper.IslemYaz(kullaniciId, "Guncelle", "Bolumler", bolum.BolumID, $"Bölüm güncellendi: {bolum.BolumAd}");

                    return SonucModel.BasariliSonuc("Bölüm bilgileri güncellendi.");
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"BolumServisi.Guncelle (ID: {model.BolumID}) sırasında hata oluştu.", ex);
                return SonucModel.HataSonuc("Bölüm güncellenirken bir hata oluştu.");
            }
        }

        // 4.1 Bölüm kodu müsait mi? — Ekle/Düzenle formunda canlı (AJAX) geri bildirim.
        // Düzenlemede kaydın kendisi haricId ile dışlanır; asıl doğrulama kayıt anında da yapılır.
        public SonucModel<bool> KoduMusaitMi(string bolumKodu, int? haricId)
        {
            try
            {
                string temizKod = (bolumKodu ?? "").Trim().ToUpper();
                if (temizKod.Length < 2 || temizKod.Length > 10)
                    return SonucModel<bool>.BasariliSonuc(false, "Bölüm kodu 2 ile 10 karakter arasında olmalıdır.");

                int haric = haricId ?? 0;
                using (var db = new DersSecimDBEntities())
                {
                    bool kullaniliyor = db.Bolumler.Any(b => b.BolumID != haric && b.AktifMi && b.BolumKodu == temizKod);
                    return kullaniliyor
                        ? SonucModel<bool>.BasariliSonuc(false, $"'{temizKod}' kodu başka bir aktif bölüm tarafından kullanılıyor.")
                        : SonucModel<bool>.BasariliSonuc(true, "Bu bölüm kodu kullanılabilir.");
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("BolumServisi.KoduMusaitMi hatası", ex);
                return SonucModel<bool>.HataSonuc("Bölüm kodu şu an kontrol edilemedi.");
            }
        }

        // 5. Bölümü Pasife Al (Soft Delete — BR-11 Kuralı)
        public SonucModel Pasiflestir(int id, int kullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var bolum = db.Bolumler.Find(id);
                    if (bolum == null)
                        return SonucModel.HataSonuc("İşlem yapılacak bölüm bulunamadı.");

                    // BR-11: Bağlı aktif öğrenci veya ders var mı?
                    int aktifOgrenciSayisi = db.Ogrenciler.Count(o => o.BolumID == id && o.AktifMi);
                    int aktifDersSayisi = db.Dersler.Count(d => d.BolumID == id && d.AktifMi);

                    if (aktifOgrenciSayisi > 0 || aktifDersSayisi > 0)
                    {
                        return SonucModel.HataSonuc($"Bu bölüm pasife alınamaz! Bölüme bağlı {aktifOgrenciSayisi} aktif öğrenci ve {aktifDersSayisi} aktif ders bulunmaktadır.");
                    }

                    bolum.AktifMi = false;
                    bolum.GuncellemeTarihi = DateTime.Now;

                    db.SaveChanges();

                    LogHelper.IslemYaz(kullaniciId, "Pasiflestir", "Bolumler", bolum.BolumID, $"Bölüm pasife alındı: {bolum.BolumAd}");

                    return SonucModel.BasariliSonuc("Bölüm başarıyla pasife alındı.");
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"BolumServisi.Pasiflestir (ID: {id}) sırasında hata oluştu.", ex);
                return SonucModel.HataSonuc("Bölüm pasife alınırken bir hata oluştu.");
            }
        }

        // 6. Bölümü Geri Al (Yeniden Aktifleştir)
        public SonucModel Aktiflestir(int id, int kullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var bolum = db.Bolumler.Find(id);
                    if (bolum == null)
                        return SonucModel.HataSonuc("Bölüm bulunamadı.");

                    bolum.AktifMi = true;
                    bolum.GuncellemeTarihi = DateTime.Now;

                    db.SaveChanges();

                    LogHelper.IslemYaz(kullaniciId, "Aktiflestir", "Bolumler", bolum.BolumID, $"Bölüm yeniden aktifleştirildi: {bolum.BolumAd}");

                    return SonucModel.BasariliSonuc("Bölüm yeniden aktifleştirildi.");
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"BolumServisi.Aktiflestir (ID: {id}) sırasında hata oluştu.", ex);
                return SonucModel.HataSonuc("Bölüm aktifleştirilirken bir hata oluştu.");
            }
        }
    }
}