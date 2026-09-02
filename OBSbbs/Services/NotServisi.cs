using System;
using System.Collections.Generic;
using System.Linq;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;

namespace OBSbbs.Services
{
    // FXB3 — Not sistemi servisi. Bu fazda YALNIZCA salt-okunur metotlar içerir;
    // yazma yok -> transaction gerekmez. Hata durumunda exception fırlatmaz, HataSonuc döner.
    public class NotServisi
    {
        // Aktif harf notu baremlerini Sira'ya göre sıralı döndürür.
        public SonucModel<List<HarfNotuViewModel>> HarfNotlariniGetir()
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var liste = db.HarfNotlari
                        .Where(h => h.AktifMi)
                        .OrderBy(h => h.Sira)
                        .Select(h => new HarfNotuViewModel
                        {
                            HarfNotuID = h.HarfNotuID,
                            Harf = h.Harf,
                            Katsayi = h.Katsayi,
                            AltBarem = h.AltBarem,
                            UstBarem = h.UstBarem,
                            BasariliMi = h.BasariliMi,
                            KosulluMu = h.KosulluMu,
                            GnoyaKatilirMi = h.GnoyaKatilirMi,
                            Sira = h.Sira
                        })
                        .ToList();

                    return SonucModel<List<HarfNotuViewModel>>.BasariliSonuc(liste);
                }
            }
            catch (Exception)
            {
                return SonucModel<List<HarfNotuViewModel>>.HataSonuc(Sabitler.HATA_BEKLENMEYEN);
            }
        }

        // Aktif sınav tiplerini Sira'ya göre sıralı döndürür.
        public SonucModel<List<SinavTipiViewModel>> SinavTipleriniGetir()
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var liste = db.SinavTipleri
                        .Where(s => s.AktifMi)
                        .OrderBy(s => s.Sira)
                        .Select(s => new SinavTipiViewModel
                        {
                            SinavTipiID = s.SinavTipiID,
                            SinavTipiAd = s.SinavTipiAd,
                            Sira = s.Sira
                        })
                        .ToList();

                    return SonucModel<List<SinavTipiViewModel>>.BasariliSonuc(liste);
                }
            }
            catch (Exception)
            {
                return SonucModel<List<SinavTipiViewModel>>.HataSonuc(Sabitler.HATA_BEKLENMEYEN);
            }
        }

        // Bir dersin tanımlı sınav bileşenlerini, sınav tipi adıyla birlikte döndürür.
        // N+1'den kaçınmak için sınav tipi adı join ile aynı sorguda çekilir.
        public SonucModel<List<DersSinavViewModel>> DersSinavlariniGetir(int dersId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var liste = db.Sinavlar
                        .Where(s => s.AktifMi && s.DersID == dersId)
                        .OrderBy(s => s.SinavTipleri.Sira)
                        .Select(s => new DersSinavViewModel
                        {
                            SinavID = s.SinavID,
                            DersID = s.DersID,
                            SinavTipiID = s.SinavTipiID,
                            SinavTipiAd = s.SinavTipleri.SinavTipiAd,
                            AgirlikYuzdesi = s.AgirlikYuzdesi,
                            Tarih = s.Tarih,
                            Derslik = s.Derslik
                        })
                        .ToList();

                    return SonucModel<List<DersSinavViewModel>>.BasariliSonuc(liste);
                }
            }
            catch (Exception)
            {
                return SonucModel<List<DersSinavViewModel>>.HataSonuc(Sabitler.HATA_BEKLENMEYEN);
            }
        }
    }
}
