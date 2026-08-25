using System;
using System.Collections.Generic;
using System.Linq;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Models.ViewModels;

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
                        BitisTarihi = Convert.ToDateTime(donem.BitisTarihi),
                        SecimBaslangicTarihi = Convert.ToDateTime(donem.SecimBaslangicTarihi),
                        SecimBitisTarihi = Convert.ToDateTime(donem.SecimBitisTarihi),
                        AktifMi = donem.AktifMi == true,
                        SecimManuelKapali = donem.SecimManuelKapali == true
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

                    var yeniDonem = new Donemler
                    {
                        DonemAd = model.DonemAd.Trim(),
                        AkademikYil = model.AkademikYil.Trim(),
                        DonemTipi = tipByte,
                        BaslangicTarihi = model.BaslangicTarihi,
                        BitisTarihi = model.BitisTarihi,
                        SecimBaslangicTarihi = model.SecimBaslangicTarihi,
                        SecimBitisTarihi = model.SecimBitisTarihi,
                        AktifMi = false,
                        SecimManuelKapali = false
                    };

                    db.Donemler.Add(yeniDonem);
                    db.SaveChanges(); // <-- GERÇEK SQL HATASI BURADA PATLAYACAK

                    return SonucModel.BasariliSonuc("Dönem başarıyla eklendi.");
                }
            }
            // SQL VEYA ENTITY HATASINI YAKALAYIP EKRANA BASAN BLOK
            catch (System.Data.Entity.Validation.DbEntityValidationException valEx)
            {
                var hataMesaji = string.Join(" | ", valEx.EntityValidationErrors.SelectMany(v => v.ValidationErrors).Select(e => e.PropertyName + ": " + e.ErrorMessage));
                return SonucModel.HataSonuc("Doğrulama Hatası: " + hataMesaji);
            }
            catch (Exception ex)
            {
                var detay = ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message;
                return SonucModel.HataSonuc("Veritabanı Kayıt Hatası: " + detay);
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
                    donem.DonemAd = model.DonemAd.Trim();
                    donem.AkademikYil = model.AkademikYil.Trim();
                    donem.DonemTipi = tipByte;
                    donem.BaslangicTarihi = model.BaslangicTarihi;
                    donem.BitisTarihi = model.BitisTarihi;
                    donem.SecimBaslangicTarihi = model.SecimBaslangicTarihi;
                    donem.SecimBitisTarihi = model.SecimBitisTarihi;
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
    }
}