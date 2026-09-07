using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;

namespace OBSbbs.Services
{
    // FXB — Fakülte yönetimi. YENİ desen: yazma işlemleri IslemCalistirici.TransactionIle
    // içinde, her yazma DenetimHelper.Yaz ile loglanır.
    public class FakulteServisi
    {
        private static string TipAd(byte tip)
        {
            switch (tip)
            {
                case (byte)FakulteTipi.Fakulte: return "Fakülte";
                case (byte)FakulteTipi.Enstitu: return "Enstitü";
                case (byte)FakulteTipi.Yuksekokul: return "Yüksekokul";
                case (byte)FakulteTipi.MeslekYuksekokulu: return "Meslek Yüksekokulu";
                default: return "Bilinmiyor";
            }
        }

        // 1. Listeleme — salt okuma, transaction gerekmez.
        public SonucModel<List<FakulteViewModel>> Listele(bool? sadeceAktifler = null)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var sorgu = db.Fakulteler.AsQueryable();
                    if (sadeceAktifler.HasValue)
                        sorgu = sorgu.Where(f => f.AktifMi == sadeceAktifler.Value);

                    var fakulteler = sorgu
                        .Select(f => new
                        {
                            f.FakulteID,
                            f.FakulteKodu,
                            f.FakulteAd,
                            f.FakulteTipi,
                            f.AktifMi,
                            f.OlusturmaTarihi
                        })
                        .OrderBy(f => f.FakulteAd)
                        .ToList();

                    // N+1 tuzağından kaçış: aktif bölüm sayıları tek sorguda.
                    var bolumSayilari = db.Bolumler
                        .Where(b => b.AktifMi && b.FakulteID != null)
                        .GroupBy(b => b.FakulteID)
                        .Select(g => new { FakulteID = g.Key, Adet = g.Count() })
                        .ToList()
                        .Where(x => x.FakulteID.HasValue)
                        .ToDictionary(x => x.FakulteID.Value, x => x.Adet);

                    var liste = fakulteler.Select(f => new FakulteViewModel
                    {
                        FakulteID = f.FakulteID,
                        FakulteKodu = f.FakulteKodu,
                        FakulteAd = f.FakulteAd,
                        FakulteTipi = f.FakulteTipi,
                        FakulteTipiAd = TipAd(f.FakulteTipi),
                        AktifMi = f.AktifMi,
                        OlusturmaTarihi = f.OlusturmaTarihi,
                        BagliBolumSayisi = bolumSayilari.ContainsKey(f.FakulteID) ? bolumSayilari[f.FakulteID] : 0
                    }).ToList();

                    return SonucModel<List<FakulteViewModel>>.BasariliSonuc(liste);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("FakulteServisi.Listele sırasında hata oluştu.", ex);
                return SonucModel<List<FakulteViewModel>>.HataSonuc("Fakülte listesi alınırken bir hata oluştu.");
            }
        }

        // 2. ID ile getir — salt okuma.
        public SonucModel<FakulteViewModel> GetirById(int id)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var f = db.Fakulteler
                        .Where(x => x.FakulteID == id)
                        .Select(x => new
                        {
                            x.FakulteID,
                            x.FakulteKodu,
                            x.FakulteAd,
                            x.FakulteTipi,
                            x.AktifMi,
                            x.OlusturmaTarihi
                        })
                        .FirstOrDefault();

                    if (f == null)
                        return SonucModel<FakulteViewModel>.HataSonuc("Aranan fakülte bulunamadı.");

                    int bagliBolum = db.Bolumler.Count(b => b.AktifMi && b.FakulteID == id);

                    return SonucModel<FakulteViewModel>.BasariliSonuc(new FakulteViewModel
                    {
                        FakulteID = f.FakulteID,
                        FakulteKodu = f.FakulteKodu,
                        FakulteAd = f.FakulteAd,
                        FakulteTipi = f.FakulteTipi,
                        FakulteTipiAd = TipAd(f.FakulteTipi),
                        AktifMi = f.AktifMi,
                        OlusturmaTarihi = f.OlusturmaTarihi,
                        BagliBolumSayisi = bagliBolum
                    });
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"FakulteServisi.GetirById (ID: {id}) sırasında hata oluştu.", ex);
                return SonucModel<FakulteViewModel>.HataSonuc("Fakülte bilgisi yüklenirken bir hata oluştu.");
            }
        }

        // 3. Ekle
        public SonucModel Ekle(FakulteViewModel model, int kullaniciId)
        {
            return IslemCalistirici.TransactionIle(db =>
            {
                string temizKod = (model.FakulteKodu ?? "").Trim().ToUpper();
                string temizAd = (model.FakulteAd ?? "").Trim();

                if (!Enum.IsDefined(typeof(FakulteTipi), model.FakulteTipi))
                    return SonucModel.HataSonuc("Geçersiz fakülte tipi seçildi.");

                bool varMi = db.Fakulteler.Any(f => f.AktifMi && (f.FakulteKodu == temizKod || f.FakulteAd == temizAd));
                if (varMi)
                    return SonucModel.HataSonuc("Bu fakülte kodu veya fakülte adı ile kayıtlı aktif bir fakülte zaten var.");

                var yeni = new Fakulteler
                {
                    FakulteKodu = temizKod,
                    FakulteAd = temizAd,
                    FakulteTipi = model.FakulteTipi,
                    AktifMi = true,
                    OlusturmaTarihi = DateTime.Now
                };

                db.Fakulteler.Add(yeni);
                db.SaveChanges();

                DenetimHelper.Yaz(db, kullaniciId, IslemTipi.Ekle, "Fakulteler", yeni.FakulteID,
                    $"Yeni fakülte eklendi: {yeni.FakulteAd} ({yeni.FakulteKodu}) - {TipAd(yeni.FakulteTipi)}");

                return SonucModel.BasariliSonuc("Fakülte başarıyla kaydedildi.");
            });
        }

        // 4. Güncelle
        public SonucModel Guncelle(FakulteViewModel model, int kullaniciId)
        {
            return IslemCalistirici.TransactionIle(db =>
            {
                var fakulte = db.Fakulteler.FirstOrDefault(f => f.FakulteID == model.FakulteID);
                if (fakulte == null)
                    return SonucModel.HataSonuc("Güncellenecek fakülte bulunamadı.");

                if (!Enum.IsDefined(typeof(FakulteTipi), model.FakulteTipi))
                    return SonucModel.HataSonuc("Geçersiz fakülte tipi seçildi.");

                string temizKod = (model.FakulteKodu ?? "").Trim().ToUpper();
                string temizAd = (model.FakulteAd ?? "").Trim();
                int hedefId = model.FakulteID;

                bool cakismaVarMi = db.Fakulteler.Any(f => f.FakulteID != hedefId && f.AktifMi &&
                    (f.FakulteKodu == temizKod || f.FakulteAd == temizAd));
                if (cakismaVarMi)
                    return SonucModel.HataSonuc("Girilen fakülte kodu veya adı başka bir aktif fakülte tarafından kullanılıyor.");

                var eski = new
                {
                    fakulte.FakulteKodu,
                    fakulte.FakulteAd,
                    FakulteTipi = TipAd(fakulte.FakulteTipi)
                };
                var yeni = new
                {
                    FakulteKodu = temizKod,
                    FakulteAd = temizAd,
                    FakulteTipi = TipAd(model.FakulteTipi)
                };

                fakulte.FakulteKodu = temizKod;
                fakulte.FakulteAd = temizAd;
                fakulte.FakulteTipi = model.FakulteTipi;
                fakulte.GuncellemeTarihi = DateTime.Now;

                db.SaveChanges();

                DenetimHelper.Yaz(db, kullaniciId, IslemTipi.Guncelle, "Fakulteler", fakulte.FakulteID,
                    $"Fakülte güncellendi: {fakulte.FakulteAd}",
                    JsonConvert.SerializeObject(eski),
                    JsonConvert.SerializeObject(yeni));

                return SonucModel.BasariliSonuc("Fakülte bilgileri güncellendi.");
            });
        }

        // 4.1 Fakülte kodu müsait mi? — Ekle/Düzenle formunda canlı (AJAX) geri bildirim.
        // Düzenlemede kaydın kendisi haricId ile dışlanır; asıl doğrulama kayıt anında da yapılır.
        public SonucModel<bool> KoduMusaitMi(string fakulteKodu, int? haricId)
        {
            try
            {
                string temizKod = (fakulteKodu ?? "").Trim().ToUpper();
                if (temizKod.Length < 2 || temizKod.Length > 20)
                    return SonucModel<bool>.BasariliSonuc(false, "Fakülte kodu 2 ile 20 karakter arasında olmalıdır.");

                int haric = haricId ?? 0;
                using (var db = new DersSecimDBEntities())
                {
                    bool kullaniliyor = db.Fakulteler.Any(f => f.FakulteID != haric && f.AktifMi && f.FakulteKodu == temizKod);
                    return kullaniliyor
                        ? SonucModel<bool>.BasariliSonuc(false, $"'{temizKod}' kodu başka bir aktif fakülte tarafından kullanılıyor.")
                        : SonucModel<bool>.BasariliSonuc(true, "Bu fakülte kodu kullanılabilir.");
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("FakulteServisi.KoduMusaitMi hatası", ex);
                return SonucModel<bool>.HataSonuc("Fakülte kodu şu an kontrol edilemedi.");
            }
        }

        // 5. Pasifleştir — soft delete. Bağlı aktif bölüm varsa engelle.
        public SonucModel Pasiflestir(int id, int kullaniciId)
        {
            return IslemCalistirici.TransactionIle(db =>
            {
                var fakulte = db.Fakulteler.FirstOrDefault(f => f.FakulteID == id);
                if (fakulte == null)
                    return SonucModel.HataSonuc("İşlem yapılacak fakülte bulunamadı.");

                int aktifBolumSayisi = db.Bolumler.Count(b => b.FakulteID == id && b.AktifMi);
                if (aktifBolumSayisi > 0)
                {
                    return SonucModel.HataSonuc(
                        $"Bu fakülteye bağlı {aktifBolumSayisi} adet aktif bölüm bulunmaktadır. " +
                        "Önce bölümleri başka bir fakülteye taşıyın veya pasifleştirin.");
                }

                fakulte.AktifMi = false;
                fakulte.GuncellemeTarihi = DateTime.Now;
                db.SaveChanges();

                DenetimHelper.Yaz(db, kullaniciId, IslemTipi.Pasiflestir, "Fakulteler", fakulte.FakulteID,
                    $"Fakülte pasife alındı: {fakulte.FakulteAd}");

                return SonucModel.BasariliSonuc("Fakülte başarıyla pasife alındı.");
            });
        }

        // 6. Aktifleştir
        public SonucModel Aktiflestir(int id, int kullaniciId)
        {
            return IslemCalistirici.TransactionIle(db =>
            {
                var fakulte = db.Fakulteler.FirstOrDefault(f => f.FakulteID == id);
                if (fakulte == null)
                    return SonucModel.HataSonuc("Fakülte bulunamadı.");

                fakulte.AktifMi = true;
                fakulte.GuncellemeTarihi = DateTime.Now;
                db.SaveChanges();

                DenetimHelper.Yaz(db, kullaniciId, IslemTipi.Aktiflestir, "Fakulteler", fakulte.FakulteID,
                    $"Fakülte yeniden aktifleştirildi: {fakulte.FakulteAd}");

                return SonucModel.BasariliSonuc("Fakülte yeniden aktifleştirildi.");
            });
        }
    }
}
