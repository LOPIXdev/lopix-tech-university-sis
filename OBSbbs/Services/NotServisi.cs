using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using Newtonsoft.Json;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;

namespace OBSbbs.Services
{
    // FXB3 — Not sistemi servisi. Salt-okunur listeleme metotları (FXB3) +
    // not giriş ekranı ve ham puan kaydı (FXB3.4). Hiçbir metot exception sızdırmaz, HataSonuc döner.
    // Harf notu / ham başarı notu / GNO / mühürleme bu serviste YOKTUR; sonraki fazın konusudur.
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

        // =====================================================================
        // FXB3.4 — NOT GİRİŞ EKRANI (salt okuma) ve HAM PUAN KAYDI (transaction)
        // =====================================================================

        // Bir dersin not giriş ekranını hazırlar. Salt okuma -> transaction gerekmez.
        // Ekran her durumda açılır; giriş kapalıysa NotGirisiAcikMi=false + KapanmaMesaji ile salt-okunur gösterilir.
        public SonucModel<NotGirisViewModel> GetirNotGirisEkrani(int dersId, int islemYapanKullaniciId, int rolId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    // ADIM 1: Ders var mı, aktif mi
                    var ders = db.Dersler
                        .Include(d => d.Donemler)
                        .FirstOrDefault(d => d.DersID == dersId && d.AktifMi == true);

                    if (ders == null)
                        return SonucModel<NotGirisViewModel>.HataSonuc("Ders bulunamadı veya aktif değil.");

                    // ADIM 2: IDOR / yetki zinciri (BR-21) — OnayServisi'ndeki BR-13 deseninin muadili.
                    var yetki = DersNotYetkiKontrol(db, ders, islemYapanKullaniciId, rolId, "not giriş ekranına");
                    if (!yetki.Basarili)
                        return SonucModel<NotGirisViewModel>.HataSonuc(yetki.Mesaj);

                    bool isAdmin = rolId == (int)RolTipi.Admin;
                    var donem = ders.Donemler;

                    var model = new NotGirisViewModel
                    {
                        DersID = ders.DersID,
                        DersKodu = ders.DersKodu,
                        DersAd = ders.DersAd,
                        DonemID = ders.DonemID,
                        DonemAd = donem != null ? donem.DonemAd : "-",
                        DonemMuhurlu = donem != null && donem.KapatildiMi,
                        NotGirisBaslangicTarihi = donem != null ? donem.NotGirisBaslangicTarihi : null,
                        NotGirisBitisTarihi = donem != null ? donem.NotGirisBitisTarihi : null,
                        NotGirisiAcikMi = true
                    };

                    // ADIM 3: Sınav bileşenleri (sütun başlıkları). Hiç yoksa hata değil, boş liste.
                    model.Sinavlar = db.Sinavlar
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

                    model.AgirlikToplami = model.Sinavlar.Sum(s => (int)s.AgirlikYuzdesi);
                    model.AgirliklarGecerliMi = model.AgirlikToplami == Sabitler.SINAV_AGIRLIK_TOPLAMI;

                    // ADIM 4: Öğrenci listesi — SADECE onaylanmış ve aktif ders kayıtları.
                    // Bekleyen (danışman onayı yok) veya bırakılmış kayıtlar listelenmez.
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;

                    var secimler = db.DersSecimleri
                        .Include(ds => ds.Ogrenciler.Kullanicilar)
                        .Where(ds => ds.DersID == dersId && ds.DurumID == onaylandi && ds.AktifMi == true)
                        .OrderBy(ds => ds.Ogrenciler.OgrenciNo)
                        .ToList();

                    var secimIdler = secimler.Select(s => s.SecimID).ToList();

                    // ADIM 5: Mevcut puanlar — TEK sorgu, bellekte gruplama (N+1 yok).
                    var notHaritasi = new Dictionary<string, decimal?>();
                    // ADIM 6: Mühür durumu — TEK sorgu, SADECE OKUMA.
                    var muhurHaritasi = new Dictionary<int, bool>();

                    if (secimIdler.Any())
                    {
                        var notlar = db.Notlar
                            .Where(n => secimIdler.Contains(n.SecimID) && n.AktifMi)
                            .Select(n => new { n.SecimID, n.SinavID, n.Puan })
                            .ToList();

                        foreach (var n in notlar)
                            notHaritasi[NotAnahtari(n.SecimID, n.SinavID)] = n.Puan;

                        var muhurler = db.DersNotSonuclari
                            .Where(s => secimIdler.Contains(s.SecimID) && s.AktifMi)
                            .Select(s => new { s.SecimID, s.IsSealed })
                            .ToList();

                        foreach (var m in muhurler)
                            muhurHaritasi[m.SecimID] = muhurHaritasi.ContainsKey(m.SecimID)
                                ? (muhurHaritasi[m.SecimID] || m.IsSealed)
                                : m.IsSealed;
                    }

                    foreach (var secim in secimler)
                    {
                        var ogr = secim.Ogrenciler;

                        var satir = new NotGirisSatirViewModel
                        {
                            SecimID = secim.SecimID,
                            OgrenciID = secim.OgrenciID,
                            OgrenciNo = ogr != null ? ogr.OgrenciNo : "-",
                            AdSoyad = (ogr != null && ogr.Kullanicilar != null)
                                ? $"{ogr.Kullanicilar.Ad} {ogr.Kullanicilar.Soyad}"
                                : "-",
                            Sinif = ogr != null ? ogr.Sinif : (byte)0,
                            MuhurluMu = muhurHaritasi.ContainsKey(secim.SecimID) && muhurHaritasi[secim.SecimID]
                        };

                        // Her bileşen için hücre açılır; kayıt yoksa null ("girilmedi") kalır.
                        foreach (var sinav in model.Sinavlar)
                        {
                            decimal? puan;
                            satir.Puanlar[sinav.SinavID] =
                                notHaritasi.TryGetValue(NotAnahtari(secim.SecimID, sinav.SinavID), out puan) ? puan : null;
                        }

                        model.Satirlar.Add(satir);
                    }

                    // ADIM 7: Not giriş penceresi durumu. Öncelik: dönem mührü > tarih penceresi > bileşen yokluğu.
                    if (model.DonemMuhurlu)
                    {
                        model.NotGirisiAcikMi = false;
                        model.KapanmaMesaji = "[BR-20] Bu dönem mühürlenmiştir; üzerinde değişiklik yapılamaz.";
                    }
                    else if (!isAdmin && !NotGirisPenceresiAcikMi(donem))
                    {
                        // Tarihler NULL ise pencere kısıtı UYGULANMAZ; admin için tarih kısıtı baypas edilir.
                        model.NotGirisiAcikMi = false;
                        model.KapanmaMesaji = NotGirisPenceresiMesaji(donem);
                    }
                    else if (!model.Sinavlar.Any())
                    {
                        model.NotGirisiAcikMi = false;
                        model.KapanmaMesaji = "Bu ders için değerlendirme bileşenleri henüz tanımlanmamış.";
                    }

                    return SonucModel<NotGirisViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"NotServisi.GetirNotGirisEkrani(DersID={dersId}) hatası.", ex);
                return SonucModel<NotGirisViewModel>.HataSonuc("Not giriş ekranı yüklenirken hata oluştu.");
            }
        }

        // Bir dersin ham sınav puanlarını toplu (atomik) kaydeder. UPSERT: UNIQUE(SecimID, SinavID).
        // Bu metot harf notu / ham başarı / GNO hesaplamaz, mühürlemez; sadece Notlar tablosuna yazar.
        public SonucModel NotlariKaydet(int dersId, List<NotKayitSatiri> satirlar, int islemYapanKullaniciId, int rolId)
        {
            if (satirlar == null || !satirlar.Any())
                return SonucModel.HataSonuc("Kaydedilecek not satırı gönderilmedi.");

            // Aynı POST içinde mükerrer (SecimID, SinavID) çifti UNIQUE kısıtını ihlal eder.
            var mukerrerVar = satirlar
                .GroupBy(s => NotAnahtari(s.SecimID, s.SinavID))
                .Any(g => g.Count() > 1);

            if (mukerrerVar)
                return SonucModel.HataSonuc("Aynı öğrenci ve bileşen için birden fazla puan gönderildi.");

            try
            {
                return IslemCalistirici.TransactionIle(db =>
                {
                    // 1) Ders var mı, aktif mi
                    var ders = db.Dersler
                        .Include(d => d.Donemler)
                        .FirstOrDefault(d => d.DersID == dersId && d.AktifMi == true);

                    if (ders == null) return SonucModel.HataSonuc("Ders bulunamadı veya aktif değil.");

                    // 2) IDOR / yetki zinciri (BR-21) — GetirNotGirisEkrani ile aynı kontrol.
                    var yetki = DersNotYetkiKontrol(db, ders, islemYapanKullaniciId, rolId, "not kaydetme işlemine");
                    if (!yetki.Basarili) return yetki;

                    bool isAdmin = rolId == (int)RolTipi.Admin;
                    var donem = ders.Donemler;
                    if (donem == null) return SonucModel.HataSonuc("[BR-01] Dersin bağlı olduğu dönem bulunamadı.");

                    // 3) Dönem mührü — admin dahil kimse baypas edemez.
                    if (donem.KapatildiMi)
                        return SonucModel.HataSonuc("[BR-20] Bu dönem mühürlenmiştir; üzerinde değişiklik yapılamaz.");

                    // 4) Tarih penceresi (admin muaf, ancak baypas denetim logunda açıkça belirtilir).
                    bool tarihKisitiBaypas = false;
                    if (!NotGirisPenceresiAcikMi(donem))
                    {
                        if (!isAdmin) return SonucModel.HataSonuc(NotGirisPenceresiMesaji(donem));
                        tarihKisitiBaypas = true;
                    }

                    // 5) Gelen SecimID'ler gerçekten bu derse mi ait, onaylı ve aktif mi (istemciye güvenilmez).
                    var gelenSecimIdler = satirlar.Select(s => s.SecimID).Distinct().ToList();
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;

                    int gecerliSecimSayisi = db.DersSecimleri
                        .Count(ds => gelenSecimIdler.Contains(ds.SecimID)
                                     && ds.DersID == dersId
                                     && ds.DurumID == onaylandi
                                     && ds.AktifMi == true);

                    if (gecerliSecimSayisi != gelenSecimIdler.Count)
                        return SonucModel.HataSonuc("Gönderilen öğrenci kayıtlarından en az biri bu derse ait değil ya da ders kaydı onaylı/aktif değil.");

                    // 6) Gelen SinavID'ler gerçekten bu dersin bileşeni mi
                    var gelenSinavIdler = satirlar.Select(s => s.SinavID).Distinct().ToList();

                    int gecerliSinavSayisi = db.Sinavlar
                        .Count(s => gelenSinavIdler.Contains(s.SinavID) && s.DersID == dersId && s.AktifMi);

                    if (gecerliSinavSayisi != gelenSinavIdler.Count)
                        return SonucModel.HataSonuc("Gönderilen değerlendirme bileşenlerinden en az biri bu derse ait değil ya da aktif değil.");

                    // 7) Mühür kontrolü — SADECE OKUMA.
                    bool muhurluVar = db.DersNotSonuclari
                        .Any(s => gelenSecimIdler.Contains(s.SecimID) && s.AktifMi && s.IsSealed);

                    if (muhurluVar)
                        return SonucModel.HataSonuc("[BR-23] Bu dersin notları mühürlenmiştir; değiştirilemez.");

                    // 8) Puan validasyonu. null ise NULL kaydedilir, 0 değil ("girilmedi" != "0 aldı").
                    foreach (var satir in satirlar)
                    {
                        if (satir.Puan.HasValue && (satir.Puan.Value < 0m || satir.Puan.Value > 100m))
                            return SonucModel.HataSonuc($"Geçersiz puan: {satir.Puan.Value}. Puan 0 ile 100 arasında olmalıdır.");
                    }

                    // UPSERT — ilgili tüm mevcut kayıtlar TEK sorguda önden çekilir (döngü içinde sorgu yok).
                    // AktifMi filtresi uygulanmaz: UNIQUE(SecimID, SinavID) pasif satır için de geçerlidir.
                    var mevcutNotlar = db.Notlar
                        .Where(n => gelenSecimIdler.Contains(n.SecimID) && gelenSinavIdler.Contains(n.SinavID))
                        .ToList();

                    var notHaritasi = new Dictionary<string, Notlar>();
                    foreach (var n in mevcutNotlar)
                        notHaritasi[NotAnahtari(n.SecimID, n.SinavID)] = n;

                    DateTime simdi = DateTime.Now;
                    int eklenen = 0;
                    int guncellenen = 0;

                    var eskiDegerler = new List<object>();
                    var yeniDegerler = new List<object>();

                    foreach (var satir in satirlar)
                    {
                        string anahtar = NotAnahtari(satir.SecimID, satir.SinavID);

                        Notlar mevcut;
                        if (notHaritasi.TryGetValue(anahtar, out mevcut))
                        {
                            // İdempotanlık: değer aynıysa dokunma, loga da yazma.
                            if (mevcut.Puan == satir.Puan && mevcut.AktifMi) continue;

                            eskiDegerler.Add(new { SecimID = satir.SecimID, SinavID = satir.SinavID, Puan = mevcut.Puan });
                            yeniDegerler.Add(new { SecimID = satir.SecimID, SinavID = satir.SinavID, Puan = satir.Puan });

                            mevcut.Puan = satir.Puan;
                            mevcut.AktifMi = true;
                            mevcut.GuncellemeTarihi = simdi;
                            guncellenen++;
                        }
                        else
                        {
                            var yeniNot = new Notlar
                            {
                                SecimID = satir.SecimID,
                                SinavID = satir.SinavID,
                                Puan = satir.Puan,
                                GirenKullaniciID = islemYapanKullaniciId,
                                GirilmeTarihi = simdi,
                                AktifMi = true
                            };

                            db.Notlar.Add(yeniNot);
                            notHaritasi[anahtar] = yeniNot;

                            eskiDegerler.Add(new { SecimID = satir.SecimID, SinavID = satir.SinavID, Puan = (decimal?)null });
                            yeniDegerler.Add(new { SecimID = satir.SecimID, SinavID = satir.SinavID, Puan = satir.Puan });
                            eklenen++;
                        }
                    }

                    if (eklenen == 0 && guncellenen == 0)
                        return SonucModel.BasariliSonuc("Değişiklik yok: gönderilen puanlar mevcut kayıtlarla aynı.");

                    db.SaveChanges();

                    // Denetim: mevcut bir not değiştiyse NotGuncelleme, aksi halde NotGirisi.
                    // Not değişiminde eskiDeger + yeniDeger JSON'u ZORUNLUDUR (KÇ-4) — yalnızca DEĞİŞEN satırlar yazılır.
                    var islemTipi = guncellenen > 0 ? IslemTipi.NotGuncelleme : IslemTipi.NotGirisi;

                    string aciklama = $"DersID={dersId} ({ders.DersKodu}) not girişi: {eklenen} yeni puan eklendi, {guncellenen} puan güncellendi.";
                    if (tarihKisitiBaypas) aciklama += " (Admin, tarih kısıtı baypas edildi)";

                    DenetimHelper.Yaz(db, islemYapanKullaniciId, islemTipi, "Notlar", dersId, aciklama,
                        JsonConvert.SerializeObject(eskiDegerler),
                        JsonConvert.SerializeObject(yeniDegerler));

                    return SonucModel.BasariliSonuc($"{eklenen} not eklendi, {guncellenen} not güncellendi.");
                });
            }
            catch (DbUpdateException ex)
            {
                var sqlEx = ex.GetBaseException() as SqlException;
                if (sqlEx != null && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
                {
                    LogHelper.Hata($"NotServisi.NotlariKaydet(DersID={dersId}) mükerrer not kaydı engellendi.", ex);
                    return SonucModel.HataSonuc("Bu notlar aynı anda başka bir oturumdan kaydedilmiş. Lütfen sayfayı yenileyip tekrar deneyin.");
                }

                LogHelper.Hata($"NotServisi.NotlariKaydet(DersID={dersId}) DB kural ihlali.", ex);
                return SonucModel.HataSonuc("Not kaydı sırasında bir veritabanı kuralı ihlal edildi.");
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"NotServisi.NotlariKaydet(DersID={dersId}) hatası.", ex);
                return SonucModel.HataSonuc("Notlar kaydedilirken beklenmeyen bir hata oluştu.");
            }
        }

        // ---------------------------------------------------------------------
        // Yardımcılar
        // ---------------------------------------------------------------------

        // BR-21 IDOR koruması: admin muaf, diğerleri yalnızca KENDİ verdiği dersin notuna erişebilir.
        // İhlal kaydı YazBagimsiz ile yazılır: işlem geri alınsa bile güvenlik kaydı kalıcı olmalıdır.
        private SonucModel DersNotYetkiKontrol(DersSecimDBEntities db, Dersler ders, int islemYapanKullaniciId, int rolId, string baglam)
        {
            if (rolId == (int)RolTipi.Admin) return SonucModel.BasariliSonuc();

            var ogretmen = db.Ogretmenler.FirstOrDefault(o => o.KullaniciID == islemYapanKullaniciId);
            if (ogretmen == null || ders.OgretmenID != ogretmen.OgretmenID)
            {
                DenetimHelper.YazBagimsiz(islemYapanKullaniciId, IslemTipi.YetkisizErisim,
                    $"[BR-21] DersID={ders.DersID} {baglam} yetkisiz erişim denemesi reddedildi.");

                return SonucModel.HataSonuc("[BR-21] Sadece kendi verdiğiniz derslerin notlarını görüntüleyebilir ve girebilirsiniz.");
            }

            return SonucModel.BasariliSonuc();
        }

        // Tarihler NULL ise kısıt UYGULANMAZ (açık kabul edilir): mevcut dönem kayıtlarında bu kolonlar boştur,
        // NULL'u "kapalı" saymak hiçbir hocanın not girememesi demek olurdu.
        private static bool NotGirisPenceresiAcikMi(Donemler donem)
        {
            if (donem == null) return true;

            DateTime simdi = DateTime.Now;

            if (donem.NotGirisBaslangicTarihi.HasValue && simdi < donem.NotGirisBaslangicTarihi.Value) return false;
            if (donem.NotGirisBitisTarihi.HasValue && simdi > donem.NotGirisBitisTarihi.Value) return false;

            return true;
        }

        private static string NotGirisPenceresiMesaji(Donemler donem)
        {
            string baslangic = (donem != null && donem.NotGirisBaslangicTarihi.HasValue)
                ? donem.NotGirisBaslangicTarihi.Value.ToString("dd.MM.yyyy HH:mm") : "-";
            string bitis = (donem != null && donem.NotGirisBitisTarihi.HasValue)
                ? donem.NotGirisBitisTarihi.Value.ToString("dd.MM.yyyy HH:mm") : "-";

            return $"[BR-22] Not giriş dönemi dışındasınız. Not girişi {baslangic} - {bitis} tarihleri arasında yapılabilir.";
        }

        // (SecimID, SinavID) çiftinin bellek içi sözlük anahtarı.
        private static string NotAnahtari(int secimId, int sinavId)
        {
            return secimId + "-" + sinavId;
        }
    }
}
