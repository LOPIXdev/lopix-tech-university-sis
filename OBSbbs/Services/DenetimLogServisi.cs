using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;
using System;
using System.Linq;

namespace OBSbbs.Services
{
    // FXB 8.3: Sistem Kayıtları (Denetim Logu) servisi.
    //
    // Bu servis SADECE OKUR, hiçbir şey yazmaz. Bu yüzden IslemCalistirici.TransactionIle
    // kullanılmaz; düz using (var db = ...) yeterlidir. Hata durumunda LogHelper değil,
    // SonucModel<T>.HataSonuc döndürülür (loglama LogHelper.Hata ile yapılır).
    public class DenetimLogServisi
    {
        private const int VarsayilanSayfaBoyutu = 50;
        private const int EnFazlaSayfaBoyutu = 200;

        public SonucModel<DenetimLogListeViewModel> Listele(
            string islemTipi, int? kullaniciId, string tabloAdi,
            DateTime? baslangic, DateTime? bitis, string arama,
            int sayfa, int sayfaBoyutu)
        {
            try
            {
                if (sayfa < 1) sayfa = 1;
                if (sayfaBoyutu < 1 || sayfaBoyutu > EnFazlaSayfaBoyutu) sayfaBoyutu = VarsayilanSayfaBoyutu;

                using (var db = new DersSecimDBEntities())
                {
                    // IslemLoglari EDMX'te Kullanicilar'a navigation property taşımıyor;
                    // kullanıcı adını tek sorguda almak için manuel LEFT JOIN yapıyoruz (N+1 yok).
                    var q = from l in db.IslemLoglari
                            join k in db.Kullanicilar on l.KullaniciID equals k.KullaniciID into gj
                            from k in gj.DefaultIfEmpty()
                            select new { Log = l, Kullanici = k };

                    // --- Opsiyonel filtreler: null/boş gelen uygulanmaz ---
                    if (!string.IsNullOrWhiteSpace(islemTipi))
                    {
                        string it = islemTipi.Trim();
                        q = q.Where(x => x.Log.IslemTipi == it);
                    }

                    if (kullaniciId.HasValue && kullaniciId.Value > 0)
                    {
                        int kid = kullaniciId.Value;
                        q = q.Where(x => x.Log.KullaniciID == kid);
                    }

                    if (!string.IsNullOrWhiteSpace(tabloAdi))
                    {
                        string ta = tabloAdi.Trim();
                        q = q.Where(x => x.Log.TabloAdi != null && x.Log.TabloAdi.Contains(ta));
                    }

                    if (baslangic.HasValue)
                    {
                        DateTime bas = baslangic.Value.Date;
                        q = q.Where(x => x.Log.Tarih >= bas);
                    }

                    if (bitis.HasValue)
                    {
                        // Bitiş günü dahil edilsin diye ertesi günün başına kadar alıyoruz.
                        DateTime bitisSonu = bitis.Value.Date.AddDays(1);
                        q = q.Where(x => x.Log.Tarih < bitisSonu);
                    }

                    if (!string.IsNullOrWhiteSpace(arama))
                    {
                        string ar = arama.Trim();
                        // Aciklama içinde arama. EF'in parametreli LINQ Contains'i SQL LIKE
                        // desenini otomatik ESCAPE ettiği için '[YAZA]' gibi köşeli parantezli
                        // aramalar joker karakter sorunu yaşamadan doğru çalışır.
                        q = q.Where(x => x.Log.Aciklama != null && x.Log.Aciklama.Contains(ar));
                    }

                    int toplam = q.Count();

                    // Sıralama: en yeni üstte (log ID'sine göre azalan). Sayfalama ZORUNLU.
                    var sayfaVerisi = q
                        .OrderByDescending(x => x.Log.IslemID)
                        .Skip((sayfa - 1) * sayfaBoyutu)
                        .Take(sayfaBoyutu)
                        .Select(x => new
                        {
                            x.Log.IslemID,
                            x.Log.Tarih,
                            x.Log.KullaniciID,
                            KullaniciAd = x.Kullanici != null ? x.Kullanici.Ad : null,
                            KullaniciSoyad = x.Kullanici != null ? x.Kullanici.Soyad : null,
                            x.Log.IslemTipi,
                            x.Log.TabloAdi,
                            x.Log.KayitID,
                            x.Log.Aciklama,
                            x.Log.EskiDeger,
                            x.Log.YeniDeger
                        })
                        .ToList();

                    var model = new DenetimLogListeViewModel
                    {
                        ToplamKayit = toplam,
                        Sayfa = sayfa,
                        SayfaBoyutu = sayfaBoyutu,
                        ToplamSayfa = (int)Math.Ceiling(toplam / (double)sayfaBoyutu),
                        FiltreIslemTipi = islemTipi,
                        FiltreKullaniciId = kullaniciId,
                        FiltreTabloAdi = tabloAdi,
                        FiltreBaslangic = baslangic,
                        FiltreBitis = bitis,
                        FiltreArama = arama,
                        IslemTipleri = Enum.GetNames(typeof(IslemTipi)).OrderBy(t => t).ToList()
                    };

                    foreach (var x in sayfaVerisi)
                    {
                        model.Kayitlar.Add(new DenetimLogSatirViewModel
                        {
                            LogID = x.IslemID,
                            IslemTarihi = x.Tarih,
                            KullaniciAdSoyad = AdSoyadCoz(x.KullaniciAd, x.KullaniciSoyad, x.KullaniciID),
                            KullaniciID = x.KullaniciID,
                            IslemTipi = x.IslemTipi,
                            TabloAdi = x.TabloAdi,
                            KayitID = x.KayitID,
                            Aciklama = x.Aciklama,
                            EskiDeger = x.EskiDeger,
                            YeniDeger = x.YeniDeger
                        });
                    }

                    return SonucModel<DenetimLogListeViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("DenetimLogServisi.Listele hatası.", ex);
                return SonucModel<DenetimLogListeViewModel>.HataSonuc("Sistem kayıtları yüklenirken bir hata oluştu.");
            }
        }

        // Tek kaydın ham detayı (EskiDeger / YeniDeger JSON'u dahil) - modal için.
        public SonucModel<DenetimLogSatirViewModel> Getir(int logId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var x = (from l in db.IslemLoglari
                             join k in db.Kullanicilar on l.KullaniciID equals k.KullaniciID into gj
                             from k in gj.DefaultIfEmpty()
                             where l.IslemID == logId
                             select new
                             {
                                 l.IslemID,
                                 l.Tarih,
                                 l.KullaniciID,
                                 KullaniciAd = k != null ? k.Ad : null,
                                 KullaniciSoyad = k != null ? k.Soyad : null,
                                 l.IslemTipi,
                                 l.TabloAdi,
                                 l.KayitID,
                                 l.Aciklama,
                                 l.EskiDeger,
                                 l.YeniDeger
                             }).FirstOrDefault();

                    if (x == null)
                        return SonucModel<DenetimLogSatirViewModel>.HataSonuc("Kayıt bulunamadı.");

                    var satir = new DenetimLogSatirViewModel
                    {
                        LogID = x.IslemID,
                        IslemTarihi = x.Tarih,
                        KullaniciAdSoyad = AdSoyadCoz(x.KullaniciAd, x.KullaniciSoyad, x.KullaniciID),
                        KullaniciID = x.KullaniciID,
                        IslemTipi = x.IslemTipi,
                        TabloAdi = x.TabloAdi,
                        KayitID = x.KayitID,
                        Aciklama = x.Aciklama,
                        EskiDeger = x.EskiDeger,
                        YeniDeger = x.YeniDeger
                    };

                    return SonucModel<DenetimLogSatirViewModel>.BasariliSonuc(satir);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata(string.Format("DenetimLogServisi.Getir(logId={0}) hatası.", logId), ex);
                return SonucModel<DenetimLogSatirViewModel>.HataSonuc("Kayıt detayı yüklenirken bir hata oluştu.");
            }
        }

        private static string AdSoyadCoz(string ad, string soyad, int? kullaniciId)
        {
            string tam = string.Join(" ", new[] { ad, soyad }.Where(p => !string.IsNullOrWhiteSpace(p))).Trim();
            if (!string.IsNullOrWhiteSpace(tam)) return tam;
            return kullaniciId.HasValue ? ("Kullanıcı #" + kullaniciId.Value) : "Sistem / Anonim";
        }
    }
}
