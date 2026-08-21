using System;
using System.Collections.Generic;
using System.Linq;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;

namespace OBSbbs.Services
{
    public class AdminServisi
    {
        public SonucModel<AdminDashboardViewModel> GetirDashboardOzet()
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var model = new AdminDashboardViewModel();

                    // 1. İstatistik Sayaçları (bool? uyuşmazlığı için == true eklendi)
                    model.ToplamAktifOgrenci = db.Ogrenciler.Count(o => o.AktifMi == true);
                    model.ToplamAktifOgretmen = db.Ogretmenler.Count(o => o.AktifMi == true);
                    model.ToplamAktifDers = db.Dersler.Count(d => d.AktifMi == true);

                    // 2. Aktif Dönem Kontrolü (BR-01, BR-02)
                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                    if (aktifDonem != null)
                    {
                        model.AktifDonemVarMi = true;
                        model.AktifDonemAdi = aktifDonem.DonemAd;
                        model.SecimBaslangicTarihi = aktifDonem.SecimBaslangicTarihi;
                        model.SecimBitisTarihi = aktifDonem.SecimBitisTarihi;

                        var simdi = DateTime.Now;
                        bool manuelKapali = aktifDonem.SecimManuelKapali == true;
                        bool tarihAraliginda = aktifDonem.SecimBaslangicTarihi.HasValue &&
                                               aktifDonem.SecimBitisTarihi.HasValue &&
                                               simdi >= aktifDonem.SecimBaslangicTarihi.Value &&
                                               simdi <= aktifDonem.SecimBitisTarihi.Value;

                        model.DersSecimiAcikMi = !manuelKapali && tarihAraliginda;
                    }
                    else
                    {
                        model.AktifDonemVarMi = false;
                        model.DersSecimiAcikMi = false;
                        model.AktifDonemAdi = "Tanımlı Değil";
                    }

                    // 3. Onay Bekleyen Ders Seçimleri (DurumID = 2 OnayBekliyor)
                    byte bekleyenDurumId = (byte)SecimDurumu.Bekliyor;
                    model.OnayBekleyenSecimSayisi = db.DersSecimleri.Count(ds => ds.DurumID == bekleyenDurumId && ds.AktifMi == true);

                    model.OnayBekleyenSecimSayisi = db.DersSecimleri
                        .Count(s => s.AktifMi == true && s.DurumID == bekleyenDurumId);

                    // Son 10 bekleyen seçimi listele
                    model.BekleyenSecimler = db.DersSecimleri
                        .Where(s => s.AktifMi == true && s.DurumID == bekleyenDurumId)
                        .OrderByDescending(s => s.SecimTarihi)
                        .Take(10)
                        .Select(s => new BekleyenSecimOzetViewModel
                        {
                            SecimID = s.SecimID,
                            OgrenciNo = s.Ogrenciler.OgrenciNo,
                            OgrenciAdSoyad = s.Ogrenciler.Kullanicilar.Ad + " " + s.Ogrenciler.Kullanicilar.Soyad,
                            BolumAd = s.Ogrenciler.Bolumler.BolumAd,
                            DersKodu = s.Dersler.DersKodu,
                            DersAd = s.Dersler.DersAd,
                            SecimTarihi = s.SecimTarihi
                        }).ToList();

                    return SonucModel<AdminDashboardViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("AdminServisi.GetirDashboardOzet sırasında hata oluştu.", ex);
                return SonucModel<AdminDashboardViewModel>.HataSonuc("Dashboard verileri yüklenirken bir hata oluştu.");
            }
        }
    }
}