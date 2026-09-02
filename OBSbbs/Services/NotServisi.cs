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
                            .Select(s => new { s.SecimID, s.IsSealed, s.MuhurTarihi, s.MuhurleyenKullaniciID })
                            .ToList();

                        foreach (var m in muhurler)
                            muhurHaritasi[m.SecimID] = muhurHaritasi.ContainsKey(m.SecimID)
                                ? (muhurHaritasi[m.SecimID] || m.IsSealed)
                                : m.IsSealed;

                        // FXB4.8 — ders-seviyesi mühür meta bilgisi (bant için).
                        // Mühür kısmi olamayacağı için (bkz. DersiMuhurle) tek bir mühürlü satırın
                        // tarihi/mühürleyeni dersin tamamı için geçerlidir; en son mühürleneni alınır.
                        var enSonMuhur = muhurler
                            .Where(m => m.IsSealed && m.MuhurTarihi.HasValue)
                            .OrderByDescending(m => m.MuhurTarihi.Value)
                            .FirstOrDefault();

                        if (enSonMuhur != null)
                        {
                            model.MuhurTarihi = enSonMuhur.MuhurTarihi;

                            if (enSonMuhur.MuhurleyenKullaniciID.HasValue)
                            {
                                var muhurleyen = db.Kullanicilar
                                    .Where(k => k.KullaniciID == enSonMuhur.MuhurleyenKullaniciID.Value)
                                    .Select(k => new { k.Ad, k.Soyad })
                                    .FirstOrDefault();

                                if (muhurleyen != null)
                                    model.MuhurleyenAdSoyad = $"{muhurleyen.Ad} {muhurleyen.Soyad}";
                            }
                        }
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

                    // FXB4.8 — ders-seviyesi mühür bayrağı: TÜM satırlar mühürlüyse ders mühürlüdür
                    // (mühür kısmi olamaz, bkz. DersiMuhurle). Öğrenci yoksa mühürlü sayılmaz.
                    model.DersMuhurluMu = model.Satirlar.Any() && model.Satirlar.All(s => s.MuhurluMu);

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

        // =====================================================================
        // FXB4.6 — DERS MÜHÜRLEME
        //
        // Mühürleme bu sistemin EN GERİ DÖNÜLMEZ işlemidir: mühürlenen not
        // öğrenciye ilan edilmiş sayılır. Bu yüzden buradaki her kontrol
        // YAZMADAN ÖNCE çalışır ve tek bir öğrencide bile sorun varsa
        // hiç kimse mühürlenmez (kısmi mühür yasaktır).
        // =====================================================================

        // Mühür zincirinin bağımlı olduğu servisler. İkisi de durum (state) tutmaz,
        // bu yüzden alan olarak tek örnek yeterlidir.
        private readonly HarfNotuServisi _harfNotuServisi = new HarfNotuServisi();
        private readonly GnoServisi _gnoServisi = new GnoServisi();

        // ---------------------------------------------------------------------
        // METOT 1 — MÜHÜR ÖN İZLEME (SALT OKUMA)
        // ---------------------------------------------------------------------

        // Hiçbir şey yazmaz; mühürlemeden ÖNCE "ne olacak" sorusunu yanıtlar.
        // Yapılandırma hatası (bileşen yok / ağırlık 100 değil / barem eksik) bu
        // metodu HATAYA düşürmez: hata mesajı Engeller listesine yazılır ve ekran
        // sebebi göstererek açılır. Aksi halde hoca neyin yanlış olduğunu göremezdi.
        public SonucModel<MuhurOnizlemeViewModel> MuhurOnizleme(int dersId, int islemYapanKullaniciId, int rolId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    // 1) Ders var mı, aktif mi
                    var ders = db.Dersler
                        .Include(d => d.Donemler)
                        .FirstOrDefault(d => d.DersID == dersId && d.AktifMi == true);

                    if (ders == null)
                        return SonucModel<MuhurOnizlemeViewModel>.HataSonuc("Ders bulunamadı veya aktif değil.");

                    // 2) IDOR / yetki zinciri (BR-21) — bu dosyadaki mevcut desenin aynısı.
                    var yetki = DersNotYetkiKontrol(db, ders, islemYapanKullaniciId, rolId, "mühür ön izlemesine");
                    if (!yetki.Basarili)
                        return SonucModel<MuhurOnizlemeViewModel>.HataSonuc(yetki.Mesaj);

                    var donem = ders.Donemler;

                    var model = new MuhurOnizlemeViewModel
                    {
                        DersID = ders.DersID,
                        DersKodu = ders.DersKodu,
                        DersAd = ders.DersAd,
                        DonemAd = donem != null ? donem.DonemAd : "-",
                        MuhurlenebilirMi = true
                    };

                    // MuhurlenebilirMi ayrı bayrakla yönetilir; Engeller listesi UYARI da taşır.
                    bool engelVar = false;

                    // 3) Dönem mührü
                    if (donem == null)
                    {
                        model.Engeller.Add("[BR-01] Dersin bağlı olduğu dönem bulunamadı.");
                        engelVar = true;
                    }
                    else if (donem.KapatildiMi)
                    {
                        model.Engeller.Add("[BR-20] Bu dönem mühürlenmiştir; üzerinde değişiklik yapılamaz.");
                        engelVar = true;
                    }

                    // 4) Onaylı ve aktif ders kayıtları — bırakılmış/bekleyen kayıtlar dahil değildir.
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;

                    var secimler = db.DersSecimleri
                        .Include(ds => ds.Ogrenciler.Kullanicilar)
                        .Where(ds => ds.DersID == dersId && ds.DurumID == onaylandi && ds.AktifMi == true)
                        .OrderBy(ds => ds.Ogrenciler.OgrenciNo)
                        .ToList();

                    if (!secimler.Any())
                    {
                        model.Engeller.Add("Bu derste onaylanmış ve aktif ders kaydı bulunan öğrenci yok; mühürlenecek not yok.");
                        model.MuhurlenebilirMi = false;
                        return SonucModel<MuhurOnizlemeViewModel>.BasariliSonuc(model);
                    }

                    model.ToplamOgrenci = secimler.Count;

                    var secimIdler = secimler.Select(s => s.SecimID).ToList();

                    // 5) Ders zaten (kısmen veya tamamen) mühürlü mü — TEK sorgu, salt okuma.
                    bool muhurluVar = db.DersNotSonuclari
                        .Any(s => secimIdler.Contains(s.SecimID) && s.AktifMi && s.IsSealed);

                    if (muhurluVar)
                    {
                        model.Engeller.Add("[BR-23] Bu dersin notları zaten mühürlenmiş. Değişiklik için önce admin tarafından mühür açılmalıdır.");
                        engelVar = true;
                    }

                    // 6) Hesaplama — SAF servis, hiçbir şey yazmaz. Aynı db ile çağrılır.
                    var hesap = _harfNotuServisi.DersIcinHesapla(dersId, db);

                    if (!hesap.Basarili)
                    {
                        // [BR-24] ağırlık toplamı / [BR-26] bileşen yok / [BR-25] barem hatası.
                        model.Engeller.Add(hesap.Mesaj);
                        model.MuhurlenebilirMi = false;
                        return SonucModel<MuhurOnizlemeViewModel>.BasariliSonuc(model);
                    }

                    var sonuclar = hesap.Veri;

                    foreach (var secim in secimler)
                    {
                        var ogr = secim.Ogrenciler;

                        var satir = new MuhurOnizlemeSatiri
                        {
                            SecimID = secim.SecimID,
                            OgrenciID = secim.OgrenciID,
                            OgrenciNo = ogr != null ? ogr.OgrenciNo : "-",
                            AdSoyad = (ogr != null && ogr.Kullanicilar != null)
                                ? $"{ogr.Kullanicilar.Ad} {ogr.Kullanicilar.Soyad}"
                                : "-"
                        };

                        HesaplamaSonucu hs;
                        if (sonuclar != null && sonuclar.TryGetValue(secim.SecimID, out hs) && hs != null)
                        {
                            satir.HamNot = hs.HamBasariNotu;
                            satir.Harf = hs.Harf;
                            satir.Katsayi = hs.Katsayi;
                            satir.EksikPuanVar = hs.EksikPuanVar;
                            satir.HicPuanYok = hs.HicPuanYok;
                            satir.Aciklama = hs.Aciklama;
                        }
                        else
                        {
                            // Hesap üretilememiş satır: mühürleme kısmi kalırdı, engel sayılır.
                            satir.Aciklama = "Bu öğrenci için hesaplama sonucu üretilemedi.";
                            engelVar = true;
                        }

                        model.Satirlar.Add(satir);
                    }

                    model.EksikPuanliOgrenciSayisi = model.Satirlar.Count(s => s.EksikPuanVar);
                    model.HicPuanYokSayisi = model.Satirlar.Count(s => s.HicPuanYok);

                    // EKSİK PUAN ENGEL DEĞİL, UYARIDIR.
                    // Gerekçe: sınava girmeyen öğrenci olması normaldir; bunu engele
                    // çevirmek hocayı kilitler ve hiçbir dersin mühürlenmesine izin vermez.
                    if (model.EksikPuanliOgrenciSayisi > 0)
                        model.Engeller.Add($"UYARI: {model.EksikPuanliOgrenciSayisi} öğrencinin bazı sınav puanları girilmemiş. Mühürlenirse bu puanlar 0 kabul edilecektir.");

                    if (model.HicPuanYokSayisi > 0)
                        model.Engeller.Add($"UYARI: {model.HicPuanYokSayisi} öğrenci hiçbir değerlendirme bileşenine girmemiş; GR (girmedi) olarak mühürlenecektir.");

                    model.MuhurlenebilirMi = !engelVar;

                    return SonucModel<MuhurOnizlemeViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"NotServisi.MuhurOnizleme(DersID={dersId}) hatası.", ex);
                return SonucModel<MuhurOnizlemeViewModel>.HataSonuc("Mühür ön izlemesi hazırlanırken bir hata oluştu.");
            }
        }

        // ---------------------------------------------------------------------
        // METOT 2 — DERSİ MÜHÜRLE (ATOMİK)
        // ---------------------------------------------------------------------

        // Tek transaction. İş kuralı reddi exception ile değil HataSonuc ile ifade edilir.
        // Blok içinde DB DIŞI yan etki (mail/dosya/HTTP) YOKTUR: deadlock retry blogu
        // baştan çalıştırır, yan etki mükerrer tetiklenirdi.
        //
        // GNO HESABI BU TRANSACTION'IN İÇİNDE DEĞİLDİR (bkz. MuhurSonrasiGnoGuncelle).
        public SonucModel DersiMuhurle(int dersId, int islemYapanKullaniciId, int rolId, bool eksikPuanOnaylandi)
        {
            try
            {
                return IslemCalistirici.TransactionIle(db =>
                {
                    // 1) Ders var mı, aktif mi
                    var ders = db.Dersler
                        .Include(d => d.Donemler)
                        .FirstOrDefault(d => d.DersID == dersId && d.AktifMi == true);

                    if (ders == null) return SonucModel.HataSonuc("Ders bulunamadı veya aktif değil.");

                    // 2) IDOR / yetki zinciri (BR-21) — admin muaf.
                    var yetki = DersNotYetkiKontrol(db, ders, islemYapanKullaniciId, rolId, "not mühürleme işlemine");
                    if (!yetki.Basarili) return yetki;

                    // 3) Dönem mührü — admin dahil kimse baypas edemez.
                    var donem = ders.Donemler;
                    if (donem == null) return SonucModel.HataSonuc("[BR-01] Dersin bağlı olduğu dönem bulunamadı.");

                    if (donem.KapatildiMi)
                        return SonucModel.HataSonuc("[BR-20] Bu dönem mühürlenmiştir; üzerinde değişiklik yapılamaz.");

                    // 4) Değerlendirme bileşenleri tanımlı mı ve ağırlık toplamı 100 mü.
                    //    HarfNotuServisi de bunu doğrular; burada ÖNCE ve AÇIKÇA kontrol edilir
                    //    ki mühürleme reddi doğru kodla (BR-24/BR-26) raporlanabilsin.
                    var bilesenler = db.Sinavlar
                        .Where(s => s.DersID == dersId && s.AktifMi)
                        .Select(s => new { s.SinavID, s.AgirlikYuzdesi })
                        .ToList();

                    if (!bilesenler.Any())
                        return SonucModel.HataSonuc("[BR-26] Bu ders için değerlendirme bileşenleri tanımlanmamış.");

                    int agirlikToplami = bilesenler.Sum(b => (int)b.AgirlikYuzdesi);

                    if (agirlikToplami != Sabitler.SINAV_AGIRLIK_TOPLAMI)
                        return SonucModel.HataSonuc($"[BR-24] Sınav bileşenlerinin ağırlık toplamı 100 değil (%{agirlikToplami}). Mühürleme yapılamaz.");

                    // 5) Onaylı ve aktif ders kaydı olan öğrenciler.
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;

                    var secimler = db.DersSecimleri
                        .Include(ds => ds.Ogrenciler)
                        .Where(ds => ds.DersID == dersId && ds.DurumID == onaylandi && ds.AktifMi == true)
                        .ToList();

                    if (!secimler.Any())
                        return SonucModel.HataSonuc("Bu derste onaylanmış ve aktif ders kaydı bulunan öğrenci yok; mühürlenecek not yok.");

                    var secimIdler = secimler.Select(s => s.SecimID).ToList();

                    // 6) ZATEN MÜHÜRLÜ MÜ — bir ders ya TAMAMEN mühürlüdür ya değildir.
                    //    Tek bir mühürlü satır bile varsa yeniden mühürleme reddedilir;
                    //    mühür açma yetkisi admindedir.
                    bool muhurluVar = db.DersNotSonuclari
                        .Any(s => secimIdler.Contains(s.SecimID) && s.AktifMi && s.IsSealed);

                    if (muhurluVar)
                        return SonucModel.HataSonuc("[BR-23] Bu dersin notları zaten mühürlenmiş. Değişiklik için önce admin tarafından mühür açılmalıdır.");

                    // 7) Hesaplama. SAF servis olduğu için burada çağrılması hiçbir şey YAZMAZ;
                    //    eksik puan kapısı (adım 8) bu sonuca ihtiyaç duyduğu için kapıdan
                    //    ÖNCE, ama ilk yazmadan (adım 9) ÖNCE çalışır.
                    //    AYNI db ile çağrılır; yeni bağlantı açılsaydı transaction dışında kalırdı.
                    var hesap = _harfNotuServisi.DersIcinHesapla(dersId, db);

                    if (!hesap.Basarili) return SonucModel.HataSonuc(hesap.Mesaj);

                    var sonuclar = hesap.Veri;

                    if (sonuclar == null || sonuclar.Count == 0)
                        return SonucModel.HataSonuc("Mühürlenecek hesaplama sonucu üretilemedi.");

                    // 8) EKSİK PUAN KAPISI — hocanın bilinçli onayını ister.
                    //    Engel değildir; onaylanırsa devam eder ve onay denetim loguna yazılır.
                    int eksikPuanli = sonuclar.Values.Count(s => s != null && s.EksikPuanVar);

                    if (eksikPuanli > 0 && !eksikPuanOnaylandi)
                        return SonucModel.HataSonuc($"[BR-30] {eksikPuanli} öğrencinin bazı sınav puanları girilmemiş. Bu öğrenciler için girilmemiş puanlar 0 kabul edilecektir. Devam etmek için onaylayın.");

                    // 9) DersNotSonuclari UPSERT — UNIQUE(SecimID) var, körü körüne Add YAPILMAZ.
                    //    Mevcut kayıtlar TEK sorguda çekilir (döngü içinde sorgu yok).
                    //    AktifMi filtresi uygulanmaz: UNIQUE kısıtı pasif satır için de geçerlidir.
                    var mevcutSonuclar = db.DersNotSonuclari
                        .Where(s => secimIdler.Contains(s.SecimID))
                        .ToList();

                    var sonucHaritasi = new Dictionary<int, DersNotSonuclari>();
                    foreach (var s in mevcutSonuclar)
                        sonucHaritasi[s.SecimID] = s;

                    var ogrenciNoHaritasi = new Dictionary<int, string>();
                    foreach (var secim in secimler)
                        ogrenciNoHaritasi[secim.SecimID] = (secim.Ogrenciler != null && !string.IsNullOrWhiteSpace(secim.Ogrenciler.OgrenciNo))
                            ? secim.Ogrenciler.OgrenciNo
                            : "SecimID:" + secim.SecimID;

                    DateTime simdi = DateTime.Now;
                    int eklenen = 0;
                    int guncellenen = 0;

                    var muhurKaydi = new List<object>();
                    var harfDagilimi = new Dictionary<string, int>();

                    foreach (int secimId in secimIdler)
                    {
                        HesaplamaSonucu hs;

                        // Kısmi mühür oluşmaması için tek bir eksik sonuç bile işlemi iptal eder.
                        if (!sonuclar.TryGetValue(secimId, out hs) || hs == null)
                            return SonucModel.HataSonuc($"SecimID={secimId} için hesaplama sonucu üretilemedi. Kısmi mühür oluşmaması için mühürleme iptal edildi.");

                        DersNotSonuclari satir;

                        if (sonucHaritasi.TryGetValue(secimId, out satir))
                        {
                            guncellenen++;
                        }
                        else
                        {
                            satir = new DersNotSonuclari
                            {
                                SecimID = secimId,
                                OlusturmaTarihi = simdi
                            };

                            db.DersNotSonuclari.Add(satir);
                            sonucHaritasi[secimId] = satir;
                            eklenen++;
                        }

                        satir.HamBasariNotu = hs.HamBasariNotu;
                        satir.HarfNotuID = hs.HarfNotuID;
                        satir.Katsayi = hs.Katsayi;
                        satir.HesaplamaTarihi = simdi;
                        satir.IsSealed = true;
                        satir.MuhurTarihi = simdi;
                        satir.MuhurleyenKullaniciID = islemYapanKullaniciId;
                        satir.AktifMi = true;

                        // BasariliMi BURADA DOLDURULMAZ. Koşullu geçme (DC/DD) kuralı GNO'ya
                        // bağlıdır ve GNO henüz hesaplanmamıştır; şimdi doldurmak yanlış bir
                        // başarı bilgisini mühürlemek olurdu. GnoServisi.HesaplaVeKaydet doldurur.
                        satir.BasariliMi = null;

                        string ogrenciNo = ogrenciNoHaritasi.ContainsKey(secimId) ? ogrenciNoHaritasi[secimId] : "-";
                        string harf = string.IsNullOrWhiteSpace(hs.Harf) ? "-" : hs.Harf;

                        muhurKaydi.Add(new { OgrenciNo = ogrenciNo, Harf = harf, HamNot = hs.HamBasariNotu });

                        if (harfDagilimi.ContainsKey(harf)) harfDagilimi[harf] = harfDagilimi[harf] + 1;
                        else harfDagilimi[harf] = 1;
                    }

                    db.SaveChanges();

                    // 10) Denetim. Mühürleme öncesi durum "mühürsüz"dür, bu yüzden eskiDeger null.
                    //     yeniDeger JSON'u mühürlenen notların kaydıdır; 50'den fazla öğrencide
                    //     satır satır JSON log tablosunu şişirdiği için harf dağılımı özeti yazılır.
                    string yeniDegerJson = muhurKaydi.Count > 50
                        ? JsonConvert.SerializeObject(new { OgrenciSayisi = muhurKaydi.Count, HarfDagilimi = harfDagilimi })
                        : JsonConvert.SerializeObject(muhurKaydi);

                    string aciklama = $"DersID={dersId} ({ders.DersKodu}) notları mühürlendi: {muhurKaydi.Count} öğrenci ({eklenen} yeni sonuç, {guncellenen} güncelleme).";

                    if (eksikPuanli > 0)
                        aciklama += $" {eksikPuanli} öğrencide eksik puan hoca onayıyla 0 kabul edildi.";

                    DenetimHelper.Yaz(db, islemYapanKullaniciId, IslemTipi.NotMuhurleme, "DersNotSonuclari", dersId,
                        aciklama, null, yeniDegerJson);

                    return SonucModel.BasariliSonuc($"{muhurKaydi.Count} öğrencinin notu mühürlendi.");
                });
            }
            catch (DbUpdateException ex)
            {
                var sqlEx = ex.GetBaseException() as SqlException;
                if (sqlEx != null && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
                {
                    LogHelper.Hata($"NotServisi.DersiMuhurle(DersID={dersId}) mükerrer sonuç kaydı engellendi.", ex);
                    return SonucModel.HataSonuc("Bu ders aynı anda başka bir oturumdan mühürlenmiş. Lütfen sayfayı yenileyip tekrar deneyin.");
                }

                LogHelper.Hata($"NotServisi.DersiMuhurle(DersID={dersId}) DB kural ihlali.", ex);
                return SonucModel.HataSonuc("Mühürleme sırasında bir veritabanı kuralı ihlal edildi. Hiçbir not mühürlenmedi.");
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"NotServisi.DersiMuhurle(DersID={dersId}) hatası.", ex);
                return SonucModel.HataSonuc("Mühürleme sırasında beklenmeyen bir hata oluştu. Hiçbir not mühürlenmedi.");
            }
        }

        // ---------------------------------------------------------------------
        // METOT 3 — MÜHÜR SONRASI GNO GÜNCELLEME
        // ---------------------------------------------------------------------

        // DersiMuhurle BAŞARIYLA döndükten SONRA, AYRI bir adım olarak çağrılır.
        //
        // Neden mühür transaction'ının içinde değil: 50 öğrencinin tüm akademik
        // geçmişini mühür transaction'ına sokmak, deadlock retry'da çok ağır bir
        // bloğu baştan çalıştırır. GNO türetilmiş veridir; bu metot başarısız olsa
        // bile MÜHÜR GEÇERLİ KALIR ve GNO admin ekranından yeniden üretilebilir.
        //
        // BU METODUN BAŞARISIZ OLMASI MÜHRÜ GERİ ALMAZ — bilinçli tasarımdır;
        // çağıran taraf kullanıcıya durumu net bildirmelidir.
        public SonucModel MuhurSonrasiGnoGuncelle(int dersId, int islemYapanKullaniciId)
        {
            List<int> ogrenciIdler;

            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;

                    ogrenciIdler = db.DersSecimleri
                        .Where(ds => ds.DersID == dersId && ds.DurumID == onaylandi && ds.AktifMi == true)
                        .Select(ds => ds.OgrenciID)
                        .Distinct()
                        .ToList();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"NotServisi.MuhurSonrasiGnoGuncelle(DersID={dersId}) öğrenci listesi alınamadı.", ex);
                return SonucModel.HataSonuc("Mühürleme tamamlandı, ancak akademik ortalama güncellemesi için öğrenci listesi alınamadı; Admin panelinden yeniden hesaplama yapılabilir.");
            }

            if (!ogrenciIdler.Any())
                return SonucModel.BasariliSonuc("Mühürleme tamamlandı. Ortalaması güncellenecek öğrenci bulunamadı.");

            int basariliSayisi = 0;
            var hataliOgrenciler = new List<int>();

            foreach (int ogrenciId in ogrenciIdler)
            {
                int suAnkiOgrenci = ogrenciId;

                try
                {
                    // Öğrenci başına AYRI transaction; tek dev transaction KURULMAZ.
                    var sonuc = IslemCalistirici.TransactionIle(db =>
                    {
                        var ic = _gnoServisi.HesaplaVeKaydet(suAnkiOgrenci, db);
                        if (!ic.Basarili) return ic;

                        db.SaveChanges();
                        return ic;
                    });

                    if (sonuc != null && sonuc.Basarili) basariliSayisi++;
                    else hataliOgrenciler.Add(suAnkiOgrenci);
                }
                catch (Exception ex)
                {
                    // İlk hatada durulmaz: bir öğrencinin hatası diğerlerinin hesabını engellemez.
                    LogHelper.Hata($"NotServisi.MuhurSonrasiGnoGuncelle(DersID={dersId}) OgrenciID={suAnkiOgrenci} atlandı.", ex);
                    hataliOgrenciler.Add(suAnkiOgrenci);
                }
            }

            string mesaj = $"Mühürleme tamamlandı. {basariliSayisi} öğrencinin akademik ortalaması güncellendi.";

            if (hataliOgrenciler.Any())
            {
                mesaj += $" {hataliOgrenciler.Count} öğrencide hesaplama hatası oluştu; Admin panelinden yeniden hesaplama yapılabilir.";

                string hataListesi = string.Join(", ", hataliOgrenciler.Take(50))
                                     + (hataliOgrenciler.Count > 50 ? ", ..." : string.Empty);

                // Her öğrenci kendi transaction'ında olduğu için denetim kaydı bağımsız yazılır.
                DenetimHelper.YazBagimsiz(islemYapanKullaniciId, IslemTipi.Guncelle, "OgrenciDonemOzetleri", dersId,
                    $"DersID={dersId} mühür sonrası GNO güncellemesi: {basariliSayisi} başarılı, {hataliOgrenciler.Count} hatalı [{hataListesi}]");
            }

            // Hiç kimse hesaplanamadıysa çağıran uyarılır; MÜHÜR YİNE DE GEÇERLİDİR.
            if (basariliSayisi == 0)
                return SonucModel.HataSonuc(mesaj);

            return SonucModel.BasariliSonuc(mesaj);
        }

        // =====================================================================
        // FXB4.7 — MÜHÜR AÇMA ve YENİDEN HESAPLAMA (SADECE ADMIN)
        //
        // Mühür açma sistemin EN AYRICALIKLI işlemidir: notu ilan edilmiş bir dersi
        // yeniden düzenlenebilir hale getirir. Bu yüzden rol kontrolü IDOR
        // kontrolünden AYRI ve daha katıdır — dersin kendi hocası bile yapamaz.
        // =====================================================================

        // ---------------------------------------------------------------------
        // METOT 1 — MÜHÜR AÇ
        // ---------------------------------------------------------------------

        // Mühür açmak KİLİDİ KALDIRMAKTIR, VERİYİ SİLMEK DEĞİLDİR:
        // HamBasariNotu / HarfNotuID / Katsayi / BasariliMi alanlarına DOKUNULMAZ,
        // böylece hoca notu düzeltip yeniden mühürleyene kadar eski hesap görünür.
        // Fiziksel DELETE yapılmaz.
        public SonucModel MuhruAc(int dersId, string gerekce, int islemYapanKullaniciId, int rolId)
        {
            // 1) ROL KAPISI — IDOR kontrolünden ayrıdır ve ondan katıdır.
            //    Denetim kaydı YazBagimsiz ile yazılır: işlem geri alınsa bile
            //    güvenlik izi kalıcı olmalıdır.
            if (rolId != (int)RolTipi.Admin)
            {
                DenetimHelper.YazBagimsiz(islemYapanKullaniciId, IslemTipi.YetkisizErisim,
                    $"[BR-28] DersID={dersId} mühür açma denemesi reddedildi (rol yetersiz).");

                return SonucModel.HataSonuc("[BR-28] Mühür açma işlemi yalnızca Admin tarafından yapılabilir.");
            }

            // 2) GEREKÇE ZORUNLU — işlemin hukuki izidir, boş geçilemez.
            string temizGerekce = gerekce != null ? gerekce.Trim() : string.Empty;

            if (temizGerekce.Length < 10)
                return SonucModel.HataSonuc("[BR-29] Mühür açma işlemi için en az 10 karakterlik bir gerekçe zorunludur.");

            try
            {
                return IslemCalistirici.TransactionIle(db =>
                {
                    var ders = db.Dersler
                        .Include(d => d.Donemler)
                        .FirstOrDefault(d => d.DersID == dersId && d.AktifMi == true);

                    if (ders == null) return SonucModel.HataSonuc("Ders bulunamadı veya aktif değil.");

                    var donem = ders.Donemler;
                    if (donem == null) return SonucModel.HataSonuc("[BR-01] Dersin bağlı olduğu dönem bulunamadı.");

                    // 3) DÖNEM MÜHRÜ DERS MÜHRÜNÜN ÜSTÜNDEDİR — admin bile buradan aşamaz.
                    if (donem.KapatildiMi)
                        return SonucModel.HataSonuc("[BR-20] Bu dönem mühürlenmiştir; üzerinde değişiklik yapılamaz. Önce dönem mührü açılmalıdır.");

                    // 4) Açılacak mühür var mı. AktifMi filtresi UYGULANMAZ: pasif bir satır
                    //    kilitli kalırsa ders bir daha asla mühürlenemezdi.
                    var muhurluSatirlar = db.DersNotSonuclari
                        .Include(s => s.DersSecimleri.Ogrenciler)
                        .Include(s => s.HarfNotlari)
                        .Where(s => s.DersSecimleri.DersID == dersId && s.IsSealed)
                        .ToList();

                    if (!muhurluSatirlar.Any())
                        return SonucModel.HataSonuc("Bu ders zaten mühürsüz; açılacak mühür bulunmuyor.");

                    // 5) Mühürlü halin özeti — DEĞİŞTİRMEDEN ÖNCE alınır (denetimin eskiDeger'i).
                    var eskiKayitlar = new List<object>();
                    var harfDagilimi = new Dictionary<string, int>();

                    foreach (var satir in muhurluSatirlar)
                    {
                        string ogrenciNo = (satir.DersSecimleri != null && satir.DersSecimleri.Ogrenciler != null
                                            && !string.IsNullOrWhiteSpace(satir.DersSecimleri.Ogrenciler.OgrenciNo))
                            ? satir.DersSecimleri.Ogrenciler.OgrenciNo
                            : "SecimID:" + satir.SecimID;

                        string harf = (satir.HarfNotlari != null && !string.IsNullOrWhiteSpace(satir.HarfNotlari.Harf))
                            ? satir.HarfNotlari.Harf
                            : "-";

                        eskiKayitlar.Add(new
                        {
                            OgrenciNo = ogrenciNo,
                            Harf = harf,
                            HamNot = satir.HamBasariNotu,
                            MuhurTarihi = satir.MuhurTarihi
                        });

                        if (harfDagilimi.ContainsKey(harf)) harfDagilimi[harf] = harfDagilimi[harf] + 1;
                        else harfDagilimi[harf] = 1;
                    }

                    // 6) KİLİDİ KALDIR. Hesaplanmış alanlara DOKUNULMAZ.
                    foreach (var satir in muhurluSatirlar)
                    {
                        satir.IsSealed = false;
                        satir.MuhurTarihi = null;
                        satir.MuhurleyenKullaniciID = null;
                    }

                    db.SaveChanges();

                    // 7) Denetim — GEREKÇE METNİ MUTLAKA KAYDA GİRER.
                    string eskiDegerJson = eskiKayitlar.Count > 50
                        ? JsonConvert.SerializeObject(new { OgrenciSayisi = eskiKayitlar.Count, HarfDagilimi = harfDagilimi })
                        : JsonConvert.SerializeObject(eskiKayitlar);

                    DenetimHelper.Yaz(db, islemYapanKullaniciId, IslemTipi.MuhurAcma, "DersNotSonuclari", dersId,
                        $"DersID={dersId} ({ders.DersKodu}) mührü açıldı ({muhurluSatirlar.Count} öğrenci). Gerekçe: {temizGerekce}",
                        eskiDegerJson, null);

                    return SonucModel.BasariliSonuc($"{muhurluSatirlar.Count} öğrencinin mührü açıldı. Ders yeniden düzenlenebilir durumda.");
                });
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"NotServisi.MuhruAc(DersID={dersId}) hatası.", ex);
                return SonucModel.HataSonuc("Mühür açma sırasında beklenmeyen bir hata oluştu. Mühür açılmadı.");
            }
        }

        // ---------------------------------------------------------------------
        // METOT 2 — YENİDEN HESAPLA
        // ---------------------------------------------------------------------

        // Mühürlü bir dersin hesaplanmış alanlarını, ham puanlara DOKUNMADAN tazeler.
        // Kullanım amacı: harf notu baremi düzeltildiğinde veya GNO hesabı hatalı
        // çalıştığında düzeltme yapmak.
        //
        // IsSealed / MuhurTarihi / MuhurleyenKullaniciID DEĞİŞTİRİLMEZ:
        // yeniden hesaplama bir DÜZELTMEDİR, mühür açma DEĞİLDİR.
        // Notlar tablosuna hiçbir yazma yapılmaz.
        public SonucModel YenidenHesapla(int dersId, int islemYapanKullaniciId, int rolId)
        {
            // ROL KAPISI — MuhruAc ile aynı katılıkta.
            if (rolId != (int)RolTipi.Admin)
            {
                DenetimHelper.YazBagimsiz(islemYapanKullaniciId, IslemTipi.YetkisizErisim,
                    $"[BR-28] DersID={dersId} yeniden hesaplama denemesi reddedildi (rol yetersiz).");

                return SonucModel.HataSonuc("[BR-28] Yeniden hesaplama işlemi yalnızca Admin tarafından yapılabilir.");
            }

            SonucModel hesapSonucu;

            try
            {
                hesapSonucu = IslemCalistirici.TransactionIle(db =>
                {
                    var ders = db.Dersler
                        .Include(d => d.Donemler)
                        .FirstOrDefault(d => d.DersID == dersId && d.AktifMi == true);

                    if (ders == null) return SonucModel.HataSonuc("Ders bulunamadı veya aktif değil.");

                    var donem = ders.Donemler;
                    if (donem == null) return SonucModel.HataSonuc("[BR-01] Dersin bağlı olduğu dönem bulunamadı.");

                    // Dönem mührü bu tabloya yazan HER metotta geçerlidir (bkz. MuhruAc adım 3).
                    if (donem.KapatildiMi)
                        return SonucModel.HataSonuc("[BR-20] Bu dönem mühürlenmiştir; üzerinde değişiklik yapılamaz. Önce dönem mührü açılmalıdır.");

                    // Hesap — SAF servis, aynı db ile çağrılır, hiçbir şey yazmaz.
                    var hesap = _harfNotuServisi.DersIcinHesapla(dersId, db);
                    if (!hesap.Basarili) return SonucModel.HataSonuc(hesap.Mesaj);

                    var yeniSonuclar = hesap.Veri;
                    if (yeniSonuclar == null || yeniSonuclar.Count == 0)
                        return SonucModel.HataSonuc("Yeniden hesaplanacak sonuç üretilemedi.");

                    // MEVCUT satırlar tazelenir; olmayan satır OLUŞTURULMAZ.
                    // Gerekçe: yeni satır IsSealed=false doğar ve dersi kısmi mühürlü
                    // hale getirirdi. Eksik satır varsa sayısı bildirilir, mühürleme gerekir.
                    var mevcutSatirlar = db.DersNotSonuclari
                        .Include(s => s.DersSecimleri.Ogrenciler)
                        .Include(s => s.HarfNotlari)
                        .Where(s => s.DersSecimleri.DersID == dersId)
                        .ToList();

                    if (!mevcutSatirlar.Any())
                        return SonucModel.HataSonuc("Bu derste hesaplanmış not sonucu bulunmuyor; önce mühürleme yapılmalıdır.");

                    DateTime simdi = DateTime.Now;
                    int tazelenen = 0;

                    var eskiKayitlar = new List<object>();
                    var degisenler = new List<object>();

                    foreach (var satir in mevcutSatirlar)
                    {
                        HesaplamaSonucu hs;
                        if (!yeniSonuclar.TryGetValue(satir.SecimID, out hs) || hs == null) continue;

                        // Karşılaştırma DEĞİŞTİRMEDEN ÖNCE yapılır.
                        bool degistiMi = satir.HamBasariNotu != hs.HamBasariNotu
                                         || satir.HarfNotuID != hs.HarfNotuID
                                         || satir.Katsayi != hs.Katsayi;

                        // İdempotanlık: hiçbir alan değişmediyse entity'ye dokunulmaz.
                        if (!degistiMi) continue;

                        string ogrenciNo = (satir.DersSecimleri != null && satir.DersSecimleri.Ogrenciler != null
                                            && !string.IsNullOrWhiteSpace(satir.DersSecimleri.Ogrenciler.OgrenciNo))
                            ? satir.DersSecimleri.Ogrenciler.OgrenciNo
                            : "SecimID:" + satir.SecimID;

                        string eskiHarf = (satir.HarfNotlari != null && !string.IsNullOrWhiteSpace(satir.HarfNotlari.Harf))
                            ? satir.HarfNotlari.Harf
                            : "-";

                        string yeniHarf = string.IsNullOrWhiteSpace(hs.Harf) ? "-" : hs.Harf;

                        eskiKayitlar.Add(new
                        {
                            OgrenciNo = ogrenciNo,
                            Harf = eskiHarf,
                            HamNot = satir.HamBasariNotu,
                            Katsayi = satir.Katsayi
                        });

                        degisenler.Add(new
                        {
                            OgrenciNo = ogrenciNo,
                            EskiHarf = eskiHarf,
                            YeniHarf = yeniHarf,
                            EskiHamNot = satir.HamBasariNotu,
                            YeniHamNot = hs.HamBasariNotu
                        });

                        // SADECE hesaplanmış alanlar tazelenir.
                        // IsSealed / MuhurTarihi / MuhurleyenKullaniciID / BasariliMi DEĞİŞTİRİLMEZ
                        // (BasariliMi koşullu geçme kuralı gereği GnoServisi tarafından doldurulur).
                        satir.HamBasariNotu = hs.HamBasariNotu;
                        satir.HarfNotuID = hs.HarfNotuID;
                        satir.Katsayi = hs.Katsayi;
                        satir.HesaplamaTarihi = simdi;

                        tazelenen++;
                    }

                    int sonucuOlmayan = yeniSonuclar.Count - mevcutSatirlar.Count(s => yeniSonuclar.ContainsKey(s.SecimID));

                    if (tazelenen == 0)
                        return SonucModel.BasariliSonuc("Değişiklik yok: yeniden hesaplama mevcut sonuçlarla aynı çıktı.");

                    db.SaveChanges();

                    // Denetim — HARF NOTU DEĞİŞENLER AÇIKÇA GÖRÜNÜR.
                    int harfDegisenSayisi = degisenler.Count;

                    string eskiDegerJson = eskiKayitlar.Count > 50
                        ? JsonConvert.SerializeObject(new { OgrenciSayisi = eskiKayitlar.Count })
                        : JsonConvert.SerializeObject(eskiKayitlar);

                    string yeniDegerJson = degisenler.Count > 50
                        ? JsonConvert.SerializeObject(new { DegisenSayisi = harfDegisenSayisi })
                        : JsonConvert.SerializeObject(new { Degisenler = degisenler });

                    string aciklama = $"DersID={dersId} ({ders.DersKodu}) not sonuçları yeniden hesaplandı: {tazelenen} kayıt tazelendi.";
                    if (sonucuOlmayan > 0)
                        aciklama += $" {sonucuOlmayan} öğrencinin sonuç kaydı yok, atlandı.";

                    DenetimHelper.Yaz(db, islemYapanKullaniciId, IslemTipi.Guncelle, "DersNotSonuclari", dersId,
                        aciklama, eskiDegerJson, yeniDegerJson);

                    return SonucModel.BasariliSonuc($"{tazelenen} öğrencinin not sonucu yeniden hesaplandı.");
                });
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"NotServisi.YenidenHesapla(DersID={dersId}) hatası.", ex);
                return SonucModel.HataSonuc("Yeniden hesaplama sırasında beklenmeyen bir hata oluştu. Hiçbir sonuç değiştirilmedi.");
            }

            if (!hesapSonucu.Basarili) return hesapSonucu;

            // GNO tazeleme transaction'ın DIŞINDA, öğrenci başına ayrı bloklarda çalışır
            // (bkz. MuhurSonrasiGnoGuncelle). Başarısız olması yeniden hesaplamayı geri almaz.
            var gnoSonucu = MuhurSonrasiGnoGuncelle(dersId, islemYapanKullaniciId);

            // O metot mühürleme akışı için yazıldığından mesajı "Mühürleme tamamlandı."
            // ile başlar; burada bağlam yeniden hesaplama olduğu için o önek atılır.
            string gnoMesaji = gnoSonucu.Mesaj != null
                ? gnoSonucu.Mesaj.Replace("Mühürleme tamamlandı. ", string.Empty)
                : string.Empty;

            return SonucModel.BasariliSonuc((hesapSonucu.Mesaj + " " + gnoMesaji).Trim());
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
