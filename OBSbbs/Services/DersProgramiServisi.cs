using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;

namespace OBSbbs.Services
{
    // FXB — Haftalık ders programı SERVİSİ.
    //
    // SORUMLULUK SINIRI (KrediLimitiServisi ile aynı felsefe):
    //   - Veritabanına YAZMAZ. DenetimHelper / IslemCalistirici KULLANMAZ.
    //   - Yalnızca ekran için kendi using bloğunu açar.
    //   - Hiçbir public metodu exception SIZDIRMAZ; hata halinde SonucModel.HataSonuc döner.
    //
    // OgrenciID / OgretmenID DIŞARIDAN ALINMAZ (IDOR): oturumdaki KullaniciID'den türetilir.
    public class DersProgramiServisi
    {
        // Ders koduna göre deterministik renk için sabit pastel palet.
        // string.GetHashCode() .NET Framework'te AppDomain başına rastgele
        // olabildiğinden KULLANILMAZ; kendi kararlı hash'imizi üretiriz.
        private static readonly string[] _renkPaleti =
        {
            "#E3F2FD", "#E8F5E9", "#FFF3E0", "#F3E5F5", "#E0F7FA",
            "#FCE4EC", "#F1F8E9", "#FFF8E1", "#EDE7F6", "#E0F2F1"
        };

        // =====================================================================
        // ÖĞRENCİ PROGRAMI
        // =====================================================================
        public SonucModel<DersProgramiViewModel> GetirOgrenciProgrami(int kullaniciId, int? donemId, bool sadeceOnayli = false)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogrenci = db.Ogrenciler.FirstOrDefault(o => o.KullaniciID == kullaniciId);
                    if (ogrenci == null)
                        return SonucModel<DersProgramiViewModel>.HataSonuc("Oturumunuza ait bir öğrenci kaydı bulunamadı.");

                    var donem = donemId.HasValue
                        ? db.Donemler.FirstOrDefault(d => d.DonemID == donemId.Value)
                        : db.Donemler.FirstOrDefault(d => d.AktifMi == true);

                    if (donem == null)
                        return SonucModel<DersProgramiViewModel>.HataSonuc("Görüntülenecek bir akademik dönem bulunamadı.");

                    var model = new DersProgramiViewModel
                    {
                        DonemID = donem.DonemID,
                        DonemAd = donem.DonemAd
                    };

                    byte bekliyor = (byte)SecimDurumu.Bekliyor;
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;

                    // N+1 TUZAĞI: ders saatleri ve öğretmen TEK sorguda Include ile çekilir.
                    // Reddedilmiş (DurumID == Reddedildi) seçimler zaten AŞAĞIDAKİ filtreyle
                    // dışarıda kalır (programda görünmemeli).
                    var sorgu = db.DersSecimleri
                        .Include(ds => ds.Dersler.DersSaatleri)
                        .Include(ds => ds.Dersler.Ogretmenler.Kullanicilar)
                        .Where(ds => ds.OgrenciID == ogrenci.OgrenciID
                                     && ds.DonemID == donem.DonemID
                                     && ds.AktifMi == true);

                    sorgu = sadeceOnayli
                        ? sorgu.Where(ds => ds.DurumID == onaylandi)
                        : sorgu.Where(ds => ds.DurumID == bekliyor || ds.DurumID == onaylandi);

                    var secimler = sorgu.ToList();

                    foreach (var secim in secimler)
                    {
                        HucreleriEkle(model, secim.Dersler, secim.DurumID,
                            ((SecimDurumu)secim.DurumID).ToAciklama());
                    }

                    OzetHesapla(model);
                    return SonucModel<DersProgramiViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"DersProgramiServisi.GetirOgrenciProgrami(KullaniciID={kullaniciId}) hatası.", ex);
                return SonucModel<DersProgramiViewModel>.HataSonuc("Ders programı yüklenirken bir hata oluştu.");
            }
        }

        // =====================================================================
        // ÖĞRETİM GÖREVLİSİ / ADMİN PROGRAMI
        // =====================================================================
        // SUNUCU TARAFI IDOR KORUMASI: yalnızca Admin rolü başka bir öğretim
        // görevlisinin programını görebilir. Öğretim görevlisi rolünde
        // hedefOgretmenId TÜMÜYLE YOK SAYILIR; program her zaman oturumdaki
        // KullaniciID'den türetilir. Bu kontrol ekranda gizlemekle YETİNMEZ,
        // burada da uygulanır.
        public SonucModel<DersProgramiViewModel> GetirOgretmenProgrami(int kullaniciId, int rolId, int? donemId, int? hedefOgretmenId = null)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    bool isAdmin = rolId == (int)RolTipi.Admin;

                    var donem = donemId.HasValue
                        ? db.Donemler.FirstOrDefault(d => d.DonemID == donemId.Value)
                        : db.Donemler.FirstOrDefault(d => d.AktifMi == true);

                    if (donem == null)
                        return SonucModel<DersProgramiViewModel>.HataSonuc("Görüntülenecek bir akademik dönem bulunamadı.");

                    var model = new DersProgramiViewModel
                    {
                        DonemID = donem.DonemID,
                        DonemAd = donem.DonemAd
                    };

                    int ogretmenId;
                    if (isAdmin)
                    {
                        // Admin henüz bir öğretim görevlisi seçmediyse: boş model döner.
                        if (!hedefOgretmenId.HasValue || hedefOgretmenId.Value <= 0)
                        {
                            model.BosMu = true;
                            model.GunAdlari = GunAdlariUret(new List<byte>());
                            return SonucModel<DersProgramiViewModel>.BasariliSonuc(model);
                        }
                        ogretmenId = hedefOgretmenId.Value;
                    }
                    else
                    {
                        var ogretmen = db.Ogretmenler.FirstOrDefault(o => o.KullaniciID == kullaniciId);
                        if (ogretmen == null)
                            return SonucModel<DersProgramiViewModel>.HataSonuc("Oturumunuza ait bir öğretim görevlisi kaydı bulunamadı.");
                        ogretmenId = ogretmen.OgretmenID;
                    }

                    var dersler = db.Dersler
                        .Include(d => d.DersSaatleri)
                        .Include(d => d.Ogretmenler.Kullanicilar)
                        .Where(d => d.OgretmenID == ogretmenId
                                    && d.DonemID == donem.DonemID
                                    && d.AktifMi == true)
                        .ToList();

                    // Hücre başına onaylı öğrenci sayısı: TEK gruplu sorgu (N+1 yok).
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;
                    var dersIdler = dersler.Select(d => d.DersID).ToList();
                    var sayimlar = db.DersSecimleri
                        .Where(ds => dersIdler.Contains(ds.DersID) && ds.AktifMi == true && ds.DurumID == onaylandi)
                        .GroupBy(ds => ds.DersID)
                        .Select(g => new { DersID = g.Key, Adet = g.Count() })
                        .ToDictionary(x => x.DersID, x => x.Adet);

                    foreach (var ders in dersler)
                    {
                        int adet;
                        sayimlar.TryGetValue(ders.DersID, out adet);
                        HucreleriEkle(model, ders, onaylandi, "Kesinleşmiş", adet);
                    }

                    OzetHesapla(model);
                    return SonucModel<DersProgramiViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"DersProgramiServisi.GetirOgretmenProgrami(KullaniciID={kullaniciId}) hatası.", ex);
                return SonucModel<DersProgramiViewModel>.HataSonuc("Ders programı yüklenirken bir hata oluştu.");
            }
        }

        // =====================================================================
        // DANIŞAN PROGRAMI (danışman, salt okuma)
        // =====================================================================
        // SUNUCU TARAFI IDOR KORUMASI ([BR-13]): yalnızca oturumdaki öğretim
        // görevlisinin DANIŞMANI OLDUĞU aktif öğrencinin programı görüntülenebilir.
        // Kontrol ekranda gizlemekle YETİNMEZ, burada da uygulanır.
        public SonucModel<DersProgramiViewModel> GetirDanisanProgrami(int danismanKullaniciId, int ogrenciId, int? donemId, bool sadeceOnayli = false)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogretmen = db.Ogretmenler.FirstOrDefault(o => o.KullaniciID == danismanKullaniciId);
                    if (ogretmen == null)
                        return SonucModel<DersProgramiViewModel>.HataSonuc("Oturumunuza ait bir öğretim görevlisi kaydı bulunamadı.");

                    var ogrenci = db.Ogrenciler.FirstOrDefault(o => o.OgrenciID == ogrenciId && o.AktifMi == true);
                    if (ogrenci == null)
                        return SonucModel<DersProgramiViewModel>.HataSonuc("Öğrenci bulunamadı.");

                    // Bu servisin sorumluluk sınırı gereği DenetimHelper çağrılmaz;
                    // yetkisiz erişim yalnızca reddedilir (salt-okuma ekranı).
                    if (ogrenci.DanismanID != ogretmen.OgretmenID)
                        return SonucModel<DersProgramiViewModel>.HataSonuc("[BR-13] Yalnızca kendi danışanınızın ders programını görüntüleyebilirsiniz.");

                    var donem = donemId.HasValue
                        ? db.Donemler.FirstOrDefault(d => d.DonemID == donemId.Value)
                        : db.Donemler.FirstOrDefault(d => d.AktifMi == true);

                    if (donem == null)
                        return SonucModel<DersProgramiViewModel>.HataSonuc("Görüntülenecek bir akademik dönem bulunamadı.");

                    var model = new DersProgramiViewModel
                    {
                        DonemID = donem.DonemID,
                        DonemAd = donem.DonemAd
                    };

                    byte bekliyor = (byte)SecimDurumu.Bekliyor;
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;

                    var sorgu = db.DersSecimleri
                        .Include(ds => ds.Dersler.DersSaatleri)
                        .Include(ds => ds.Dersler.Ogretmenler.Kullanicilar)
                        .Where(ds => ds.OgrenciID == ogrenci.OgrenciID
                                     && ds.DonemID == donem.DonemID
                                     && ds.AktifMi == true);

                    sorgu = sadeceOnayli
                        ? sorgu.Where(ds => ds.DurumID == onaylandi)
                        : sorgu.Where(ds => ds.DurumID == bekliyor || ds.DurumID == onaylandi);

                    foreach (var secim in sorgu.ToList())
                        HucreleriEkle(model, secim.Dersler, secim.DurumID,
                            ((SecimDurumu)secim.DurumID).ToAciklama());

                    OzetHesapla(model);
                    return SonucModel<DersProgramiViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"DersProgramiServisi.GetirDanisanProgrami(KullaniciID={danismanKullaniciId}, OgrenciID={ogrenciId}) hatası.", ex);
                return SonucModel<DersProgramiViewModel>.HataSonuc("Ders programı yüklenirken bir hata oluştu.");
            }
        }

        // =====================================================================
        // YARDIMCILAR
        // =====================================================================
        private static void HucreleriEkle(DersProgramiViewModel model, Dersler ders, byte durumId, string durumAd, int ogrenciSayisi = 0)
        {
            if (ders == null || ders.DersSaatleri == null) return;

            string ogretmenAd = (ders.Ogretmenler != null && ders.Ogretmenler.Kullanicilar != null)
                ? $"{ders.Ogretmenler.Unvan} {ders.Ogretmenler.Kullanicilar.Ad} {ders.Ogretmenler.Kullanicilar.Soyad}".Trim()
                : "Atanmamış";

            string renk = RenkKoduUret(ders.DersKodu);

            foreach (var saat in ders.DersSaatleri)
            {
                model.Hucreler.Add(new ProgramHucresi
                {
                    DersID = ders.DersID,
                    DersKodu = ders.DersKodu,
                    DersAd = ders.DersAd,
                    OgretmenAdSoyad = ogretmenAd,
                    Derslik = string.IsNullOrWhiteSpace(saat.Derslik) ? "-" : saat.Derslik,
                    Baslangic = saat.BaslangicSaati,
                    Bitis = saat.BitisSaati,
                    Gun = saat.Gun,
                    DurumID = durumId,
                    DurumAd = durumAd,
                    RenkKodu = renk,
                    Kredi = ders.Kredi,
                    OgrenciSayisi = ogrenciSayisi
                });
            }
        }

        private static void OzetHesapla(DersProgramiViewModel model)
        {
            if (model.Hucreler.Count == 0)
            {
                model.BosMu = true;
                model.GunAdlari = GunAdlariUret(new List<byte>());
                return;
            }

            var farkliBaslangiclar = model.Hucreler
                .Select(h => h.Baslangic)
                .Distinct()
                .OrderBy(t => t)
                .ToList();

            foreach (var h in model.Hucreler)
                h.SaatSirasi = farkliBaslangiclar.IndexOf(h.Baslangic);

            model.EnErkenSaat = model.Hucreler.Min(h => h.Baslangic);
            model.EnGecSaat = model.Hucreler.Max(h => h.Bitis);
            model.GunAdlari = GunAdlariUret(model.Hucreler.Select(h => h.Gun).Distinct().ToList());
            model.ToplamDersSaati = (int)Math.Round(model.Hucreler.Sum(h => (h.Bitis - h.Baslangic).TotalHours), MidpointRounding.AwayFromZero);
            model.ToplamKredi = model.Hucreler.GroupBy(h => h.DersID).Sum(g => g.First().Kredi);
            model.BosMu = false;
        }

        // Pazartesi–Cuma her zaman; Cumartesi/Pazar yalnızca o günde ders varsa.
        // Gün adları Ortak/Enums.cs'teki GunTipi enum'ından üretilir (hardcode yok).
        private static List<string> GunAdlariUret(List<byte> dersOlanGunler)
        {
            var sonuc = new List<string>();
            foreach (GunTipi gun in Enum.GetValues(typeof(GunTipi)))
            {
                byte g = (byte)gun;
                bool herZamanGoster = g >= (byte)GunTipi.Pazartesi && g <= (byte)GunTipi.Cuma;
                if (herZamanGoster || dersOlanGunler.Contains(g))
                    sonuc.Add(gun.ToString());
            }
            return sonuc;
        }

        private static string RenkKoduUret(string dersKodu)
        {
            if (string.IsNullOrEmpty(dersKodu)) return _renkPaleti[0];

            int hash = 0;
            foreach (char c in dersKodu.Trim().ToUpperInvariant())
                hash = unchecked(hash * 31 + c);

            int idx = Math.Abs(hash % _renkPaleti.Length);
            return _renkPaleti[idx];
        }
    }
}
