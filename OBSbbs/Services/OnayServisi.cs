using global::OBSbbs.Helpers;
using global::OBSbbs.Models.Entity;
using global::OBSbbs.Models.ViewModels;
using global::OBSbbs.Ortak;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace OBSbbs.Services
{
    // 6.3.8: Admin ve Danışman Ortak Servisi
    public class OnayServisi
    {
        private readonly DersSecimServisi _dersSecimServisi = new DersSecimServisi();
        private readonly KrediLimitiServisi _krediLimitiServisi = new KrediLimitiServisi();

        // 6.3.1 & 6.3.2: Paneli Yükleme ve Yetki Kontrolü
        public SonucModel<OnayPaneliViewModel> GetirOnayPaneli(int ogrenciId, int islemYapanKullaniciId, int rolId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    bool isAdmin = rolId == (int)RolTipi.Admin;

                    var ogr = db.Ogrenciler
                        .Include(o => o.Kullanicilar)
                        .Include(o => o.Bolumler)
                        .Include(o => o.Ogretmenler.Kullanicilar)
                        .FirstOrDefault(o => o.OgrenciID == ogrenciId && o.AktifMi == true);

                    if (ogr == null) return SonucModel<OnayPaneliViewModel>.HataSonuc("Öğrenci bulunamadı.");

                    // 6.3.1 (BR-13) IDOR Koruması: Admin değilse, öğrencinin danışmanı bu oturumdaki öğretmen mi?
                    if (!isAdmin)
                    {
                        var islemYapanOgretmen = db.Ogretmenler.FirstOrDefault(o => o.KullaniciID == islemYapanKullaniciId);
                        if (islemYapanOgretmen == null || ogr.DanismanID != islemYapanOgretmen.OgretmenID)
                        {
                            DenetimHelper.YazBagimsiz(islemYapanKullaniciId, IslemTipi.YetkisizErisim, $"[BR-13] OgrenciID={ogrenciId} onay paneline yetkisiz erişim denemesi reddedildi.");
                            return SonucModel<OnayPaneliViewModel>.HataSonuc("[BR-13] Yetkisiz işlem: Yalnızca kendi danışanlarınızın derslerini onaylayabilirsiniz.");
                        }
                    }

                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                    if (aktifDonem == null) return SonucModel<OnayPaneliViewModel>.HataSonuc("Aktif dönem bulunmuyor.");

                    // Faz 6 Dönem Mühür Koruması (BR-20 Altyapısı)
                    if (aktifDonem.KapatildiMi == true) return SonucModel<OnayPaneliViewModel>.HataSonuc("[BR-20] Bu dönem kapatıldığı için üzerinde işlem yapılamaz.");

                    var model = new OnayPaneliViewModel
                    {
                        OgrenciID = ogr.OgrenciID,
                        OgrenciNo = ogr.OgrenciNo,
                        AdSoyad = $"{ogr.Kullanicilar.Ad} {ogr.Kullanicilar.Soyad}",
                        BolumAd = ogr.Bolumler != null ? ogr.Bolumler.BolumAd : "-",
                        Sinif = ogr.Sinif,
                        DanismanAdSoyad = ogr.Ogretmenler != null ? $"{ogr.Ogretmenler.Unvan} {ogr.Ogretmenler.Kullanicilar.Ad} {ogr.Ogretmenler.Kullanicilar.Soyad}" : "Atanmamış",
                        AktifDonem = aktifDonem.DonemAd,
                        ToplamKredi = _dersSecimServisi.KrediHesapla(ogrenciId, aktifDonem.DonemID, db),
                        // FXB7.4: Aynı açık db ile — ikinci bağlantı açılmaz.
                        KrediLimiti = _krediLimitiServisi.GetirOgrenciLimiti(ogrenciId, db)
                    };

                    var secimler = db.DersSecimleri
                        .Include(ds => ds.Dersler.DersSaatleri)
                        .Where(ds => ds.OgrenciID == ogrenciId && ds.DonemID == aktifDonem.DonemID && ds.AktifMi == true)
                        .OrderBy(ds => ds.DurumID).ThenByDescending(ds => ds.SecimTarihi)
                        .ToList();

                    byte bekliyor = (byte)SecimDurumu.Bekliyor;
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;

                    model.ToplamDersSayisi = secimler.Count(s => s.DurumID == bekliyor || s.DurumID == onaylandi);

                    foreach (var secim in secimler)
                    {
                        var saatler = secim.Dersler.DersSaatleri.OrderBy(s => s.Gun).ThenBy(s => s.BaslangicSaati)
                            .Select(s => $"{((GunTipi)s.Gun).ToString()} {s.BaslangicSaati:hh\\:mm}-{s.BitisSaati:hh\\:mm}").ToList();

                        model.Dersler.Add(new OnayBekleyenDersViewModel
                        {
                            SecimID = secim.SecimID,
                            DersKodu = secim.Dersler.DersKodu,
                            DersAd = secim.Dersler.DersAd,
                            Kredi = secim.Dersler.Kredi,
                            GunSaatBilgisi = saatler.Any() ? string.Join(", ", saatler) : "Tanımsız",
                            SecimTarihi = secim.SecimTarihi,
                            DurumID = secim.DurumID,
                            DurumMetni = ((SecimDurumu)secim.DurumID).ToAciklama(),
                            DurumCss = ((SecimDurumu)secim.DurumID).ToRozetCss(),
                            RedNedeni = secim.RedNedeni
                        });
                    }

                    return SonucModel<OnayPaneliViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"OnayServisi.GetirOnayPaneli(OgrenciID={ogrenciId}) hatası.", ex);
                return SonucModel<OnayPaneliViewModel>.HataSonuc("Panel yüklenirken hata oluştu.");
            }
        }

        // 6.3.4: Onaylama Akışı
        public SonucModel DersOnayla(int secimId, int islemYapanKullaniciId, int rolId)
        {
            return IslemCalistirici.TransactionIle(db =>
            {
                var secim = db.DersSecimleri.Include(ds => ds.Ogrenciler).FirstOrDefault(ds => ds.SecimID == secimId && ds.AktifMi == true);
                if (secim == null) return SonucModel.HataSonuc("Seçim kaydı bulunamadı.");

                // 6.3.1: IDOR Koruması
                if (rolId != (int)RolTipi.Admin)
                {
                    var ogretmen = db.Ogretmenler.FirstOrDefault(o => o.KullaniciID == islemYapanKullaniciId);
                    if (ogretmen == null || secim.Ogrenciler.DanismanID != ogretmen.OgretmenID)
                        return SonucModel.HataSonuc("[BR-13] Sadece kendi danışanınızın derslerini onaylayabilirsiniz.");
                }

                // 6.3.4.1: Çift işlem koruması
                if (secim.DurumID != (byte)SecimDurumu.Bekliyor)
                    return SonucModel.HataSonuc("Bu ders zaten onaylanmış veya reddedilmiş.");

                // Dönem Aktiflik ve Mühür Kontrolü
                var donemKontrol = DonemIslemeAcikMi(db, secim.DonemID);
                if (!donemKontrol.Basarili) return donemKontrol;

                // 6.3.4.2: Durum Güncelleme
                secim.DurumID = (byte)SecimDurumu.Onaylandi;
                secim.OnaylayanKullaniciID = islemYapanKullaniciId;
                secim.OnayTarihi = DateTime.Now;

                db.SaveChanges();

                // 6.3.4.3: Log
                DenetimHelper.Yaz(db, islemYapanKullaniciId, IslemTipi.Onay, "DersSecimleri", secim.SecimID, $"'{secim.DersID}' ID'li ders seçimi onaylandı.");

                return SonucModel.BasariliSonuc("Ders başarıyla onaylandı.");
            });
        }

        // 6.3.5: Reddetme Akışı (K-2 Atomik İade ile)
        public SonucModel DersReddet(int secimId, string redNedeni, int islemYapanKullaniciId, int rolId)
        {
            if (string.IsNullOrWhiteSpace(redNedeni) || redNedeni.Length < 10)
                return SonucModel.HataSonuc("Lütfen en az 10 karakterlik geçerli bir red nedeni giriniz.");

            return IslemCalistirici.TransactionIle(db =>
            {
                var secim = db.DersSecimleri.Include(ds => ds.Ogrenciler).FirstOrDefault(ds => ds.SecimID == secimId && ds.AktifMi == true);
                if (secim == null) return SonucModel.HataSonuc("Seçim kaydı bulunamadı.");

                // IDOR
                if (rolId != (int)RolTipi.Admin)
                {
                    var ogretmen = db.Ogretmenler.FirstOrDefault(o => o.KullaniciID == islemYapanKullaniciId);
                    if (ogretmen == null || secim.Ogrenciler.DanismanID != ogretmen.OgretmenID)
                        return SonucModel.HataSonuc("[BR-13] Sadece kendi danışanınızın derslerini reddedebilirsiniz.");
                }

                if (secim.DurumID != (byte)SecimDurumu.Bekliyor)
                    return SonucModel.HataSonuc("Bu ders zaten onaylanmış veya reddedilmiş.");

                // Dönem Aktiflik ve Mühür Kontrolü
                var donemKontrol = DonemIslemeAcikMi(db, secim.DonemID);
                if (!donemKontrol.Basarili) return donemKontrol;

                // 6.3.5.2: Durum Güncelleme
                secim.DurumID = (byte)SecimDurumu.Reddedildi;
                secim.RedNedeni = redNedeni;
                secim.OnaylayanKullaniciID = islemYapanKullaniciId;
                secim.OnayTarihi = DateTime.Now;

                db.SaveChanges();

                // 6.3.5.3: Kontenjanın Atomik Olarak Geri Verilmesi (K-2)
                db.Database.ExecuteSqlCommand("UPDATE dbo.Dersler SET DoluKontenjan = DoluKontenjan - 1 WHERE DersID = @p0 AND DoluKontenjan > 0", secim.DersID);

                // 6.3.5.5: Log
                DenetimHelper.Yaz(db, islemYapanKullaniciId, IslemTipi.Red, "DersSecimleri", secim.SecimID, $"Ders seçimi reddedildi. Kontenjan iade edildi. Nedeni: {redNedeni}");

                return SonucModel.BasariliSonuc("Ders reddedildi ve kontenjan sisteme iade edildi.");
            });
        }

        // 6.3.6: Toplu Onaylama
        public SonucModel TopluOnayla(int ogrenciId, int islemYapanKullaniciId, int rolId)
        {
            return IslemCalistirici.TransactionIle(db =>
            {
                bool isAdmin = rolId == (int)RolTipi.Admin;
                var ogr = db.Ogrenciler.FirstOrDefault(o => o.OgrenciID == ogrenciId && o.AktifMi == true);
                if (ogr == null) return SonucModel.HataSonuc("Öğrenci bulunamadı.");

                if (!isAdmin)
                {
                    var ogretmen = db.Ogretmenler.FirstOrDefault(o => o.KullaniciID == islemYapanKullaniciId);
                    if (ogretmen == null || ogr.DanismanID != ogretmen.OgretmenID)
                        return SonucModel.HataSonuc("[BR-13] Yetkisiz işlem.");
                }

                var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                if (aktifDonem == null) return SonucModel.HataSonuc("Aktif dönem bulunmuyor.");

                var donemKontrol = DonemIslemeAcikMi(db, aktifDonem.DonemID);
                if (!donemKontrol.Basarili) return donemKontrol;

                byte bekliyor = (byte)SecimDurumu.Bekliyor;

                var bekleyenSecimler = db.DersSecimleri
                    .Where(ds => ds.OgrenciID == ogrenciId && ds.DonemID == aktifDonem.DonemID && ds.AktifMi == true && ds.DurumID == bekliyor)
                    .ToList();

                if (!bekleyenSecimler.Any()) return SonucModel.HataSonuc("Onaylanacak ders bulunamadı.");

                int basarili = 0;
                foreach (var secim in bekleyenSecimler)
                {
                    secim.DurumID = (byte)SecimDurumu.Onaylandi;
                    secim.OnaylayanKullaniciID = islemYapanKullaniciId;
                    secim.OnayTarihi = DateTime.Now;
                    basarili++;
                }

                db.SaveChanges();
                DenetimHelper.Yaz(db, islemYapanKullaniciId, IslemTipi.Onay, "DersSecimleri", 0, $"OgrenciID={ogrenciId} için {basarili} ders toplu onaylandı.");

                return SonucModel.BasariliSonuc($"{basarili} adet bekleyen ders başarıyla onaylandı.");
            });
        }

        // FXB — Danışmanın KENDİ verdiği onay/red kararları (tüm dönemler, salt okuma).
        // IDOR riski yok: yalnızca OnaylayanKullaniciID == kullaniciId satırları döner.
        // Yeni hesaplama / DB yazma / DenetimHelper çağrısı YOKTUR.
        public SonucModel<KararGecmisiViewModel> GetirKararGecmisi(int kullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;
                    byte reddedildi = (byte)SecimDurumu.Reddedildi;

                    var kayitlar = db.DersSecimleri
                        .Include(ds => ds.Dersler)
                        .Include(ds => ds.Donemler)
                        .Include(ds => ds.Ogrenciler.Kullanicilar)
                        .Where(ds => ds.OnaylayanKullaniciID == kullaniciId
                                     && (ds.DurumID == onaylandi || ds.DurumID == reddedildi))
                        .OrderByDescending(ds => ds.OnayTarihi)
                        .ToList();

                    var model = new KararGecmisiViewModel();

                    foreach (var k in kayitlar)
                    {
                        model.Kararlar.Add(new KararSatiriViewModel
                        {
                            SecimID = k.SecimID,
                            OgrenciNo = k.Ogrenciler != null ? k.Ogrenciler.OgrenciNo : "-",
                            OgrenciAdSoyad = (k.Ogrenciler != null && k.Ogrenciler.Kullanicilar != null)
                                ? $"{k.Ogrenciler.Kullanicilar.Ad} {k.Ogrenciler.Kullanicilar.Soyad}"
                                : "-",
                            DersKodu = k.Dersler != null ? k.Dersler.DersKodu : "-",
                            DersAd = k.Dersler != null ? k.Dersler.DersAd : "-",
                            Kredi = k.Dersler != null ? k.Dersler.Kredi : 0,
                            DonemAd = k.Donemler != null ? k.Donemler.DonemAd : "-",
                            KararTarihi = k.OnayTarihi,
                            DurumID = k.DurumID,
                            DurumMetni = ((SecimDurumu)k.DurumID).ToAciklama(),
                            DurumCss = ((SecimDurumu)k.DurumID).ToRozetCss(),
                            RedNedeni = k.RedNedeni
                        });
                    }

                    model.ToplamOnay = model.Kararlar.Count(x => x.DurumID == onaylandi);
                    model.ToplamRed = model.Kararlar.Count(x => x.DurumID == reddedildi);

                    return SonucModel<KararGecmisiViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"OnayServisi.GetirKararGecmisi(KullaniciID={kullaniciId}) hatası.", ex);
                return SonucModel<KararGecmisiViewModel>.HataSonuc("Karar geçmişi yüklenirken hata oluştu.");
            }
        }

        // FXB — Öğrencinin KENDİ ders seçimlerine danışman/yönetici tarafından
        // verilmiş onay/red kararları (tüm dönemler, salt okuma). IDOR: OgrenciID
        // çağıran controller'da SessionHelper.OgrenciID'den alınır.
        public SonucModel<KararGecmisiViewModel> GetirOgrenciKararGecmisi(int ogrenciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;
                    byte reddedildi = (byte)SecimDurumu.Reddedildi;

                    var kayitlar = db.DersSecimleri
                        .Include(ds => ds.Dersler)
                        .Include(ds => ds.Donemler)
                        .Where(ds => ds.OgrenciID == ogrenciId
                                     && (ds.DurumID == onaylandi || ds.DurumID == reddedildi))
                        .OrderByDescending(ds => ds.OnayTarihi)
                        .ToList();

                    // Kararı veren kişilerin adları — TEK sorgu (N+1 yok).
                    var kararVerenIdler = kayitlar
                        .Where(k => k.OnaylayanKullaniciID.HasValue)
                        .Select(k => k.OnaylayanKullaniciID.Value)
                        .Distinct()
                        .ToList();

                    var kararVerenAdlari = kararVerenIdler.Any()
                        ? db.Kullanicilar
                            .Where(k => kararVerenIdler.Contains(k.KullaniciID))
                            .Select(k => new { k.KullaniciID, k.Ad, k.Soyad })
                            .ToList()
                            .ToDictionary(k => k.KullaniciID, k => (k.Ad + " " + k.Soyad).Trim())
                        : new Dictionary<int, string>();

                    var model = new KararGecmisiViewModel();

                    foreach (var k in kayitlar)
                    {
                        string kararVeren = "—";
                        if (k.OnaylayanKullaniciID.HasValue && kararVerenAdlari.ContainsKey(k.OnaylayanKullaniciID.Value))
                            kararVeren = kararVerenAdlari[k.OnaylayanKullaniciID.Value];

                        model.Kararlar.Add(new KararSatiriViewModel
                        {
                            SecimID = k.SecimID,
                            DersKodu = k.Dersler != null ? k.Dersler.DersKodu : "-",
                            DersAd = k.Dersler != null ? k.Dersler.DersAd : "-",
                            Kredi = k.Dersler != null ? k.Dersler.Kredi : 0,
                            DonemAd = k.Donemler != null ? k.Donemler.DonemAd : "-",
                            KararTarihi = k.OnayTarihi,
                            DurumID = k.DurumID,
                            DurumMetni = ((SecimDurumu)k.DurumID).ToAciklama(),
                            DurumCss = ((SecimDurumu)k.DurumID).ToRozetCss(),
                            RedNedeni = k.RedNedeni,
                            KararVeren = kararVeren
                        });
                    }

                    model.ToplamOnay = model.Kararlar.Count(x => x.DurumID == onaylandi);
                    model.ToplamRed = model.Kararlar.Count(x => x.DurumID == reddedildi);

                    return SonucModel<KararGecmisiViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"OnayServisi.GetirOgrenciKararGecmisi(OgrenciID={ogrenciId}) hatası.", ex);
                return SonucModel<KararGecmisiViewModel>.HataSonuc("Karar geçmişi yüklenirken hata oluştu.");
            }
        }

        private SonucModel DonemIslemeAcikMi(DersSecimDBEntities db, int donemId)
        {
            var donem = db.Donemler.FirstOrDefault(d => d.DonemID == donemId);
            if (donem == null) return SonucModel.HataSonuc("[BR-01] İşlem yapılacak dönem bulunamadı.");
            if (donem.KapatildiMi == true) return SonucModel.HataSonuc("[BR-20] Bu dönem mühürlenmiştir; üzerinde değişiklik yapılamaz.");
            if (donem.AktifMi != true) return SonucModel.HataSonuc("[BR-01] Bu dönem artık aktif değildir; onay/red işlemi yapılamaz.");

            return SonucModel.BasariliSonuc();
        }
    }
}