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
                            OgrenciID = s.OgrenciID,
                            OgrenciNo = s.Ogrenciler.OgrenciNo,
                            OgrenciAdSoyad = s.Ogrenciler.Kullanicilar.Ad + " " + s.Ogrenciler.Kullanicilar.Soyad,
                            BolumAd = s.Ogrenciler.Bolumler.BolumAd,
                            DersKodu = s.Dersler.DersKodu,
                            DersAd = s.Dersler.DersAd,
                            SecimTarihi = s.SecimTarihi
                        }).ToList();

                    // 4. 5. KPI - Sistemdeki toplam sınav sayısı
                    model.ToplamSinavSayisi = db.Sinavlar.Count();

                    // 5. Grafik 1 - Fakülte bazında aktif öğrenci yoğunluğu
                    var fakulteGruplari = db.Ogrenciler
                        .Where(o => o.AktifMi == true)
                        .GroupBy(o => o.Bolumler.Fakulteler.FakulteAd)
                        .Select(g => new { FakulteAd = g.Key, Sayi = g.Count() })
                        .ToList();

                    model.FakulteOgrenciDagilimi = fakulteGruplari
                        .OrderByDescending(g => g.Sayi)
                        .Select(g => new FakulteOgrenciDagilimViewModel
                        {
                            FakulteAd = string.IsNullOrWhiteSpace(g.FakulteAd) ? "Tanımsız" : g.FakulteAd,
                            OgrenciSayisi = g.Sayi
                        })
                        .ToList();

                    // 6. Grafik 2 - Aktif dönemdeki ders seçimi onay durumu dağılımı
                    byte onaylananDurumId = (byte)SecimDurumu.Onaylandi;
                    byte reddedilenDurumId = (byte)SecimDurumu.Reddedildi;

                    if (aktifDonem != null)
                    {
                        int aktifDonemId = aktifDonem.DonemID;
                        var donemSecimleri = db.DersSecimleri
                            .Where(s => s.AktifMi == true && s.DonemID == aktifDonemId);

                        model.OnaylananSecimSayisi = donemSecimleri.Count(s => s.DurumID == onaylananDurumId);
                        model.ReddedilenSecimSayisi = donemSecimleri.Count(s => s.DurumID == reddedilenDurumId);
                    }
                    else
                    {
                        model.OnaylananSecimSayisi = 0;
                        model.ReddedilenSecimSayisi = 0;
                    }

                    // 7. Alt Panel - Son 10 sistem işlemi (IslemLoglari + Kullanicilar manuel LEFT JOIN)
                    var sonLoglar = (from l in db.IslemLoglari
                                     join k in db.Kullanicilar on l.KullaniciID equals k.KullaniciID into gj
                                     from k in gj.DefaultIfEmpty()
                                     orderby l.IslemID descending
                                     select new
                                     {
                                         l.IslemID,
                                         l.Tarih,
                                         KullaniciAd = k != null ? k.Ad : null,
                                         KullaniciSoyad = k != null ? k.Soyad : null,
                                         l.KullaniciID,
                                         l.IslemTipi,
                                         l.TabloAdi,
                                         l.Aciklama
                                     })
                                     .Take(10)
                                     .ToList();

                    model.SonSistemLoglari = sonLoglar
                        .Select(x => new SistemLogOzetViewModel
                        {
                            LogID = x.IslemID,
                            IslemTarihi = x.Tarih,
                            KullaniciAdSoyad = AdSoyadCoz(x.KullaniciAd, x.KullaniciSoyad, x.KullaniciID),
                            IslemTipi = string.IsNullOrWhiteSpace(x.IslemTipi) ? "—" : x.IslemTipi,
                            ModulTabloAdi = string.IsNullOrWhiteSpace(x.TabloAdi) ? "—" : x.TabloAdi,
                            Aciklama = x.Aciklama
                        })
                        .ToList();

                    return SonucModel<AdminDashboardViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("AdminServisi.GetirDashboardOzet sırasında hata oluştu.", ex);
                return SonucModel<AdminDashboardViewModel>.HataSonuc("Dashboard verileri yüklenirken bir hata oluştu.");
            }
        }

        // IslemLoglari.KullaniciID null olabilir veya kullanıcı silinmiş olabilir; okunabilir bir etiket üretir.
        private static string AdSoyadCoz(string ad, string soyad, int? kullaniciId)
        {
            string tam = string.Join(" ", new[] { ad, soyad }.Where(p => !string.IsNullOrWhiteSpace(p))).Trim();
            if (!string.IsNullOrWhiteSpace(tam)) return tam;
            return kullaniciId.HasValue ? ("Kullanıcı #" + kullaniciId.Value) : "Sistem / Anonim";
        }
    }
}