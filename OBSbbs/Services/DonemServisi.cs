using global::OBSbbs.Helpers;
using global::OBSbbs.Models.Entity;
using global::OBSbbs.Models.ViewModels;
using global::OBSbbs.Ortak;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OBSbbs.Services
{
    public class DonemServisi
    {
        // YARDIMCI METOTLAR: String/Byte çevirimini merkezileştiriyoruz (Mimariyi korur)
        private byte TipToByte(string tip) => tip == "Güz" ? (byte)1 : (tip == "Bahar" ? (byte)2 : (byte)3);
        private string ByteToTip(byte tip) => tip == 1 ? "Güz" : (tip == 2 ? "Bahar" : "Yaz");

        public SonucModel<List<DonemViewModel>> Listele(bool? sadeceAktifler = null)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var sorgu = db.Donemler.AsQueryable();
                    if (sadeceAktifler.HasValue) sorgu = sorgu.Where(d => d.AktifMi == sadeceAktifler.Value);

                    var liste = sorgu.OrderByDescending(d => d.BaslangicTarihi).ToList()
                        .Select(d => new DonemViewModel
                        {
                            DonemID = d.DonemID,
                            DonemAd = d.DonemAd,
                            AkademikYil = d.AkademikYil,
                            DonemTipi = ByteToTip(d.DonemTipi),
                            BaslangicTarihi = Convert.ToDateTime(d.BaslangicTarihi),
                            BitisTarihi = Convert.ToDateTime(d.BitisTarihi),
                            SecimBaslangicTarihi = Convert.ToDateTime(d.SecimBaslangicTarihi),
                            SecimBitisTarihi = Convert.ToDateTime(d.SecimBitisTarihi),
                            AktifMi = d.AktifMi == true,
                            SecimManuelKapali = d.SecimManuelKapali == true,
                            NotGirisBaslangicTarihi = d.NotGirisBaslangicTarihi,
                            NotGirisBitisTarihi = d.NotGirisBitisTarihi,
                            SecimYapanOgrenciSayisi = db.DersSecimleri.Where(s => s.AktifMi == true).Select(s => s.OgrenciID).Distinct().Count()
                        }).ToList();

                    return SonucModel<List<DonemViewModel>>.BasariliSonuc(liste);
                }
            }
            catch (Exception)
            {
                return SonucModel<List<DonemViewModel>>.HataSonuc("Dönem listesi yüklenirken hata oluştu.");
            }
        }

        public SonucModel<DonemViewModel> GetirById(int donemId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var donem = db.Donemler.FirstOrDefault(d => d.DonemID == donemId);
                    if (donem == null) return SonucModel<DonemViewModel>.HataSonuc("Belirtilen dönem bulunamadı.");

                    return SonucModel<DonemViewModel>.BasariliSonuc(new DonemViewModel
                    {
                        DonemID = donem.DonemID,
                        DonemAd = donem.DonemAd,
                        AkademikYil = donem.AkademikYil,
                        DonemTipi = ByteToTip(donem.DonemTipi),
                        BaslangicTarihi = Convert.ToDateTime(donem.BaslangicTarihi),
                        BitisTarihi = donem.BitisTarihi ?? donem.BaslangicTarihi.AddMonths(4),
                        SecimBaslangicTarihi = donem.SecimBaslangicTarihi ?? donem.BaslangicTarihi.AddDays(-14),
                        SecimBitisTarihi = donem.SecimBitisTarihi ?? donem.BaslangicTarihi.AddDays(-1),
                        AktifMi = donem.AktifMi == true,
                        SecimManuelKapali = donem.SecimManuelKapali == true,
                        NotGirisBaslangicTarihi = donem.NotGirisBaslangicTarihi,
                        NotGirisBitisTarihi = donem.NotGirisBitisTarihi
                    });
                }
            }
            catch (Exception)
            {
                return SonucModel<DonemViewModel>.HataSonuc("Dönem bilgisi getirilemedi.");
            }
        }

        public SonucModel Ekle(DonemViewModel model, int kullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    byte tipByte = TipToByte(model.DonemTipi); // String'i Byte'a çevir

                    if (db.Donemler.Any(d => d.AkademikYil == model.AkademikYil && d.DonemTipi == tipByte))
                    {
                        return SonucModel.HataSonuc($"'{model.AkademikYil} - {model.DonemTipi}' dönemi sistemde zaten tanımlı.");
                    }
                    // 1. Tarihlerin Kendi İçinde Mantık Kontrolü
                    if (model.BaslangicTarihi >= model.BitisTarihi)
                    {
                        return SonucModel.HataSonuc("Dönem başlangıç tarihi, dönem bitiş tarihinden önce olmalıdır.");
                    }

                    if (model.SecimBaslangicTarihi >= model.SecimBitisTarihi)
                    {
                        return SonucModel.HataSonuc("Ders seçim başlangıç tarihi, seçim bitiş tarihinden önce olmalıdır.");
                    }

                    // 2. Kesin Öncelik Kontrolü (Eşitlik kabul edilmez, seçim dönem başlamadan önce bitmelidir)
                    if (model.SecimBitisTarihi >= model.BaslangicTarihi)
                    {
                        return SonucModel.HataSonuc("Ders seçimi, dönem başlangıç tarihinden kesinlikle önce tamamlanmış olmalıdır.");
                    }

                    // FXB3 — Not girişi aralığı: ikisi de doluysa bitiş > başlangıç
                    if (model.NotGirisBaslangicTarihi.HasValue && model.NotGirisBitisTarihi.HasValue
                        && model.NotGirisBitisTarihi.Value <= model.NotGirisBaslangicTarihi.Value)
                    {
                        return SonucModel.HataSonuc("Not girişi bitiş tarihi, başlangıç tarihinden sonra olmalıdır.");
                    }

                    var yeniDonem = new Donemler
                    {
                        DonemAd = model.DonemAd.Trim(),
                        AkademikYil = model.AkademikYil.Trim(),
                        DonemTipi = tipByte,
                        BaslangicTarihi = model.BaslangicTarihi,
                        BitisTarihi = model.BitisTarihi,
                        SecimBaslangicTarihi = model.SecimBaslangicTarihi,
                        SecimBitisTarihi = model.SecimBitisTarihi,
                        NotGirisBaslangicTarihi = model.NotGirisBaslangicTarihi,
                        NotGirisBitisTarihi = model.NotGirisBitisTarihi,
                        AktifMi = false,
                        SecimManuelKapali = false
                    };

                    db.Donemler.Add(yeniDonem);
                    db.SaveChanges();

                    return SonucModel.BasariliSonuc("Dönem başarıyla eklendi.");
                }
            }
            catch (System.Data.Entity.Validation.DbEntityValidationException valEx)
            {
                var hataMesaji = string.Join(" | ", valEx.EntityValidationErrors.SelectMany(v => v.ValidationErrors).Select(e => e.PropertyName + ": " + e.ErrorMessage));
                return SonucModel.HataSonuc("Doğrulama Hatası: " + hataMesaji);
            }
            catch (Exception ex)
            {
                Helpers.LogHelper.Hata("DonemServisi veritabanı hatası", ex);
                return SonucModel.HataSonuc(Ortak.Sabitler.HATA_BEKLENMEYEN);
            }
        }

        public SonucModel Guncelle(DonemViewModel model, int kullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var donem = db.Donemler.FirstOrDefault(d => d.DonemID == model.DonemID);
                    if (donem == null) return SonucModel.HataSonuc("Güncellenecek dönem bulunamadı.");

                    byte tipByte = TipToByte(model.DonemTipi);

                    if (db.Donemler.Any(d => d.DonemID != model.DonemID && d.AkademikYil == model.AkademikYil && d.DonemTipi == tipByte))
                    {
                        return SonucModel.HataSonuc("Bu kombinasyona sahip başka bir dönem mevcut.");
                    }
                    // 1. Tarihlerin Kendi İçinde Mantık Kontrolü
                    if (model.BaslangicTarihi >= model.BitisTarihi)
                    {
                        return SonucModel.HataSonuc("Dönem başlangıç tarihi, dönem bitiş tarihinden önce olmalıdır.");
                    }

                    if (model.SecimBaslangicTarihi >= model.SecimBitisTarihi)
                    {
                        return SonucModel.HataSonuc("Ders seçim başlangıç tarihi, seçim bitiş tarihinden önce olmalıdır.");
                    }

                    // 2. Kesin Öncelik Kontrolü (Eşitlik kabul edilmez, seçim dönem başlamadan önce bitmelidir)
                    if (model.SecimBitisTarihi >= model.BaslangicTarihi)
                    {
                        return SonucModel.HataSonuc("Ders seçimi, dönem başlangıç tarihinden kesinlikle önce tamamlanmış olmalıdır.");
                    }

                    // FXB3 — Not girişi aralığı: ikisi de doluysa bitiş > başlangıç
                    if (model.NotGirisBaslangicTarihi.HasValue && model.NotGirisBitisTarihi.HasValue
                        && model.NotGirisBitisTarihi.Value <= model.NotGirisBaslangicTarihi.Value)
                    {
                        return SonucModel.HataSonuc("Not girişi bitiş tarihi, başlangıç tarihinden sonra olmalıdır.");
                    }

                    donem.DonemAd = model.DonemAd.Trim();
                    donem.AkademikYil = model.AkademikYil.Trim();
                    donem.DonemTipi = tipByte;
                    donem.BaslangicTarihi = model.BaslangicTarihi;
                    donem.BitisTarihi = model.BitisTarihi;
                    donem.SecimBaslangicTarihi = model.SecimBaslangicTarihi;
                    donem.SecimBitisTarihi = model.SecimBitisTarihi;
                    donem.NotGirisBaslangicTarihi = model.NotGirisBaslangicTarihi;
                    donem.NotGirisBitisTarihi = model.NotGirisBitisTarihi;
                    donem.SecimManuelKapali = model.SecimManuelKapali;

                    db.SaveChanges();
                    return SonucModel.BasariliSonuc("Dönem başarıyla güncellendi.");
                }
            }
            catch (Exception ex)
            {
                var detay = ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message;
                return SonucModel.HataSonuc("Güncelleme Hatası: " + detay);
            }
        }

        // Canlı (AJAX) müsaitlik: aynı akademik yıl + dönem tipi kombinasyonu başka bir dönemde var mı?
        // Düzenlemede kaydın kendisi haricId ile dışlanır; asıl doğrulama kayıt anında da yapılır.
        public SonucModel<bool> KombinasyonMusaitMi(string akademikYil, string donemTipi, int? haricId)
        {
            try
            {
                string yil = (akademikYil ?? "").Trim();
                if (yil.Length == 0 || string.IsNullOrWhiteSpace(donemTipi))
                    return SonucModel<bool>.BasariliSonuc(false, "Önce akademik yıl ve dönem tipini giriniz.");

                byte tipByte = TipToByte(donemTipi);
                int haric = haricId ?? 0;
                using (var db = new DersSecimDBEntities())
                {
                    bool kullaniliyor = db.Donemler.Any(d => d.DonemID != haric && d.AkademikYil == yil && d.DonemTipi == tipByte);
                    return kullaniliyor
                        ? SonucModel<bool>.BasariliSonuc(false, $"'{yil} - {donemTipi}' dönemi sistemde zaten tanımlı.")
                        : SonucModel<bool>.BasariliSonuc(true, $"'{yil} - {donemTipi}' dönemi için kayıt uygun.");
                }
            }
            catch (Exception ex)
            {
                Helpers.LogHelper.Hata("DonemServisi.KombinasyonMusaitMi hatası", ex);
                return SonucModel<bool>.HataSonuc("Dönem kombinasyonu şu an kontrol edilemedi.");
            }
        }

        public SonucModel AktifYap(int donemId, int kullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var hedefDonem = db.Donemler.FirstOrDefault(d => d.DonemID == donemId);
                    if (hedefDonem == null) return SonucModel.HataSonuc("Dönem bulunamadı.");
                    if (hedefDonem.AktifMi == true) return SonucModel.BasariliSonuc("Dönem zaten aktif.");

                    using (var tx = db.Database.BeginTransaction())
                    {
                        try
                        {
                            var aktifDonemler = db.Donemler.Where(d => d.AktifMi == true).ToList();
                            foreach (var d in aktifDonemler) d.AktifMi = false;

                            hedefDonem.AktifMi = true;
                            db.SaveChanges();
                            tx.Commit();
                            return SonucModel.BasariliSonuc($"'{hedefDonem.DonemAd}' başarıyla aktif yapıldı.");
                        }
                        catch (Exception)
                        {
                            tx.Rollback();
                            return SonucModel.HataSonuc("Dönem aktifleştirme iptal edildi.");
                        }
                    }
                }
            }
            catch (Exception)
            {
                return SonucModel.HataSonuc("İşlem sırasında hata oluştu.");
            }
        }

        public SonucModel Pasiflestir(int donemId, int kullaniciId)
        {
            using (var db = new DersSecimDBEntities())
            {
                var donem = db.Donemler.FirstOrDefault(d => d.DonemID == donemId);
                if (donem == null) return SonucModel.HataSonuc("Dönem bulunamadı.");
                donem.AktifMi = false;
                db.SaveChanges();
                return SonucModel.BasariliSonuc($"'{donem.DonemAd}' pasif yapıldı.");
            }
        }

        public SonucModel ManuelSecimDurumDegistir(int donemId, bool manuelKapali, int kullaniciId)
        {
            using (var db = new DersSecimDBEntities())
            {
                var donem = db.Donemler.FirstOrDefault(d => d.DonemID == donemId);
                if (donem == null) return SonucModel.HataSonuc("Dönem bulunamadı.");
                donem.SecimManuelKapali = manuelKapali;
                db.SaveChanges();
                return SonucModel.BasariliSonuc($"Seçim penceresi {(manuelKapali ? "kapatıldı" : "açıldı")}.");
            }
        }

        // [BR-20] Dönem Mühürleme / Kapatma İşlemi
        public SonucModel Kapat(int donemId, int kullaniciId)
        {
            return IslemCalistirici.TransactionIle(db =>
            {
                var donem = db.Donemler.FirstOrDefault(d => d.DonemID == donemId);
                if (donem == null) return SonucModel.HataSonuc("Dönem bulunamadı.");
                if (donem.KapatildiMi == true) return SonucModel.HataSonuc("Bu dönem zaten mühürlenmiş.");

                byte bekliyor = (byte)SecimDurumu.Bekliyor;
                int bekleyen = db.DersSecimleri.Count(s => s.DonemID == donemId && s.AktifMi == true && s.DurumID == bekliyor);

                if (bekleyen > 0)
                    return SonucModel.HataSonuc($"[BR-20] Dönem mühürlenemez: {bekleyen} adet onay bekleyen ders seçimi var. Önce hepsi sonuçlandırılmalı.");

                donem.KapatildiMi = true;
                donem.KapatilmaTarihi = DateTime.Now;
                donem.KapatanKullaniciID = kullaniciId;
                donem.AktifMi = false;
                donem.SecimManuelKapali = true;

                db.SaveChanges();

                DenetimHelper.Yaz(db, kullaniciId, IslemTipi.Guncelle, "Donemler", donemId,
                    $"[BR-20] '{donem.DonemAd}' dönemi mühürlendi (kapatıldı).");

                return SonucModel.BasariliSonuc($"'{donem.DonemAd}' dönemi mühürlendi. Bu dönem üzerinde artık değişiklik yapılamaz.");
            });
        }
    }
}