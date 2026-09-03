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
    // FXB — Öğrencinin mezuniyet koşullarını DENETLEYEN servis.
    //
    // 🔴 BU SERVİS YENİ HESAPLAMA YAPMAZ.
    //    GNO / kazanılan AKTS  -> GnoServisi.GetirAkademikDurum
    //    alttan ders sayısı    -> DersGecmisiServisi.GetirGecmis
    //    Aynı hesabı ikinci kez ve farklı biçimde yapmak, iki ekranın farklı
    //    sonuç göstermesine yol açardı. Bu servis o değerleri sadece kriter
    //    cümlelerine çevirir.
    //
    // 🔴 SALT OKUMA SERVİSİ. IslemCalistirici / SaveChanges / entity değişikliği
    //    YOKTUR. Tek istisna: yetkisiz erişim denemesinin denetim kaydı
    //    (DenetimHelper.YazBagimsiz) — bu iş verisi yazımı değil, güvenlik
    //    ihlali kaydıdır (TranskriptServisi ile aynı kabul).
    //
    // 🔴 MÜFREDAT MODÜLÜ YOK: Models/Entity/ içinde müfredat / zorunlu ders
    //    tablosu bulunmuyor. Bu yüzden K4 (Zorunlu Dersler) kriteri her zaman
    //    "Denetlenemedi" (Saglandi == null) döner — exception FIRLATILMAZ,
    //    kriter sessizce atlanmaz. Müfredat entity'si eklendiğinde KriterZorunluDersler
    //    metodu gerçek karşılaştırmayı yapacak şekilde güncellenmelidir.
    //
    // 🔴 BU SERVİS EXCEPTION SIZDIRMAZ. Hesabı olmayan / notu olmayan öğrenci
    //    için tüm kriterler false döner, boş ama GEÇERLİ model üretilir.
    public class MezuniyetServisi
    {
        // =====================================================================
        // METOT 1 — Tek öğrencinin mezuniyet denetimi (db DIŞARIDAN)
        // =====================================================================

        // db DIŞARIDAN ALINIR (referans desen: GnoServisi.HesaplaVeKaydet,
        // DersGecmisiServisi.GetirGecmis). Burada new DersSecimDBEntities() YAPILMAZ.
        public SonucModel<MezuniyetDurumuViewModel> Denetle(int ogrenciId, DersSecimDBEntities db)
        {
            if (db == null)
                return SonucModel<MezuniyetDurumuViewModel>.HataSonuc("Denetim için veritabanı bağlamı verilmedi.");

            try
            {
                var ogrenci = db.Ogrenciler
                    .Include(o => o.Kullanicilar)
                    .Include(o => o.Bolumler.Fakulteler)
                    .Include(o => o.Ogretmenler.Kullanicilar)
                    .FirstOrDefault(o => o.OgrenciID == ogrenciId);

                if (ogrenci == null)
                    return SonucModel<MezuniyetDurumuViewModel>.HataSonuc("Öğrenci kaydı bulunamadı.");

                var model = KunyeKur(ogrenci);

                // -------------------------------------------------------------
                // Mevcut servislerden ham değerler (YENİDEN HESAPLANMAZ).
                // -------------------------------------------------------------
                decimal? gno = null;
                int kazanilanAkts = 0;

                var akademik = new GnoServisi().GetirAkademikDurum(ogrenciId);
                if (akademik != null && akademik.Basarili && akademik.Veri != null)
                {
                    gno = akademik.Veri.GuncelGno;
                    kazanilanAkts = akademik.Veri.ToplamKazanilanAkts;
                }

                int alttanDersSayisi = 0;
                int basariliDersSayisi = 0;

                var gecmis = new DersGecmisiServisi().GetirGecmis(ogrenciId, db);
                if (gecmis != null)
                {
                    alttanDersSayisi = gecmis.AlttanDersKodlari != null ? gecmis.AlttanDersKodlari.Count : 0;
                    basariliDersSayisi = gecmis.BasariliDersKodlari != null ? gecmis.BasariliDersKodlari.Count : 0;
                }

                model.Gno = gno;
                model.KazanilanAkts = kazanilanAkts;
                model.GerekenAkts = Sabitler.MEZUNIYET_TOPLAM_AKTS;
                model.AlttanDersSayisi = alttanDersSayisi;
                model.KalanDersTahmini = KalanDersTahminiHesapla(kazanilanAkts, basariliDersSayisi);

                // -------------------------------------------------------------
                // DÖRT KRİTER — sırayla.
                // -------------------------------------------------------------
                var kriterler = KriterleriKur(gno, kazanilanAkts, alttanDersSayisi);
                model.Kriterler.AddRange(kriterler);

                DegerlendirmeyiUygula(model, kriterler);

                return SonucModel<MezuniyetDurumuViewModel>.BasariliSonuc(model);
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"MezuniyetServisi.Denetle(OgrenciID={ogrenciId}) hatası.", ex);
                return SonucModel<MezuniyetDurumuViewModel>.HataSonuc("Mezuniyet durumu denetlenirken bir hata oluştu.");
            }
        }

        // =====================================================================
        // METOT 2 — Oturumdaki kullanıcının KENDİ mezuniyet denetimi
        // =====================================================================

        // 🔴 IDOR: OgrenciID dışarıdan ALINMAZ, KullaniciID'den türetilir
        // (TranskriptServisi / DersGecmisiServisi deseninin aynısı).
        public SonucModel<MezuniyetDurumuViewModel> DenetleKendi(int kullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogrenci = db.Ogrenciler.FirstOrDefault(o => o.KullaniciID == kullaniciId);

                    if (ogrenci == null)
                        return SonucModel<MezuniyetDurumuViewModel>.HataSonuc("Öğrenci kaydı bulunamadı.");

                    return Denetle(ogrenci.OgrenciID, db);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"MezuniyetServisi.DenetleKendi(KullaniciID={kullaniciId}) hatası.", ex);
                return SonucModel<MezuniyetDurumuViewModel>.HataSonuc("Mezuniyet durumu denetlenirken bir hata oluştu.");
            }
        }

        // =====================================================================
        // METOT 3 — Danışman / admin için YETKİLİ denetim
        // =====================================================================

        // 🔴 OgrenciID DIŞARIDAN alınır → IDOR riski gerçektir; yetki zinciri
        // gövdeden ÖNCE, koşulsuz çalışır. [BR-31] kontrolü TranskriptServisi.
        // GetirTranskriptYetkili ile BİREBİR AYNIDIR (ortak YetkiKontrol yardımcısı).
        public SonucModel<MezuniyetDurumuViewModel> DenetleYetkili(int hedefOgrenciId, int islemYapanKullaniciId, int rolId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var yetki = YetkiKontrol(db, hedefOgrenciId, islemYapanKullaniciId, rolId);
                    if (!yetki.Basarili)
                        return SonucModel<MezuniyetDurumuViewModel>.HataSonuc(yetki.Mesaj);

                    return Denetle(hedefOgrenciId, db);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"MezuniyetServisi.DenetleYetkili(OgrenciID={hedefOgrenciId}, IslemYapan={islemYapanKullaniciId}) hatası.", ex);
                return SonucModel<MezuniyetDurumuViewModel>.HataSonuc("Mezuniyet durumu denetlenirken bir hata oluştu.");
            }
        }

        // =====================================================================
        // METOT 4 — Bir bölümün tüm aktif öğrencileri için ÖZET denetim
        // =====================================================================

        // 🔴 SADECE ADMIN. [BR-33] Değilse reddedilir + yetkisiz erişim loglanır.
        // 🔴 N+1 YOK: GNO'lar, kümülatif AKTS'ler ve alttan dersler öğrenci başına
        //    servis çağrısıyla DEĞİL, TOPLU sorgularla çekilir; değerlendirme
        //    bellekte yapılır.
        // 🔴 Sayfalama: varsayılan 50 (parametre ile değiştirilebilir).
        //    Kriter detayı taşınmaz — sadece MezunOlabilirMi ve sayısal özetler.
        public SonucModel<List<MezuniyetDurumuViewModel>> BolumDenetle(int bolumId, int rolId, int sayfa = 1, int sayfaBoyutu = 50)
        {
            try
            {
                if (rolId != (int)RolTipi.Admin)
                {
                    DenetimHelper.YazBagimsiz(0, IslemTipi.YetkisizErisim, "Bolumler", bolumId,
                        $"[BR-33] BolumID={bolumId} toplu mezuniyet denetimine yetkisiz erişim denemesi reddedildi (rol uygun değil).");

                    return SonucModel<List<MezuniyetDurumuViewModel>>.HataSonuc(
                        "[BR-33] Toplu mezuniyet denetimi yalnızca Admin tarafından yapılabilir.");
                }

                if (sayfa < 1) sayfa = 1;
                if (sayfaBoyutu < 1 || sayfaBoyutu > 200) sayfaBoyutu = 50;

                using (var db = new DersSecimDBEntities())
                {
                    // Sayfadaki öğrenciler — künye TEK sorguda.
                    var ogrenciler = db.Ogrenciler
                        .Include(o => o.Kullanicilar)
                        .Include(o => o.Bolumler.Fakulteler)
                        .Include(o => o.Ogretmenler.Kullanicilar)
                        .Where(o => o.BolumID == bolumId && o.AktifMi)
                        .OrderBy(o => o.OgrenciNo)
                        .Skip((sayfa - 1) * sayfaBoyutu)
                        .Take(sayfaBoyutu)
                        .ToList();

                    var liste = new List<MezuniyetDurumuViewModel>();

                    if (!ogrenciler.Any())
                        return SonucModel<List<MezuniyetDurumuViewModel>>.BasariliSonuc(
                            liste, "Bu bölümde aktif öğrenci bulunmuyor.");

                    var ogrenciIdler = ogrenciler.Select(o => o.OgrenciID).ToList();

                    // -----------------------------------------------------------
                    // TOPLU 1 — GNO + kümülatif AKTS (OgrenciDonemOzetleri).
                    // Her öğrencinin EN SON dönemi geçerlidir (GnoServisi ölçütü).
                    // -----------------------------------------------------------
                    var ozetler = db.OgrenciDonemOzetleri
                        .Where(o => ogrenciIdler.Contains(o.OgrenciID) && o.AktifMi)
                        .Select(o => new
                        {
                            o.OgrenciID,
                            o.Donemler.AkademikYil,
                            o.Donemler.DonemTipi,
                            o.DonemID,
                            o.Gno,
                            o.KumulatifAkts
                        })
                        .ToList();

                    var sonOzetHarita = ozetler
                        .GroupBy(o => o.OgrenciID)
                        .ToDictionary(
                            g => g.Key,
                            g => g.OrderBy(x => x.AkademikYil, StringComparer.Ordinal)
                                  .ThenBy(x => x.DonemTipi)
                                  .ThenBy(x => x.DonemID)
                                  .Last());

                    // -----------------------------------------------------------
                    // TOPLU 2 — Alttan ders sayısı (DersNotSonuclari).
                    // Mühür + tekrar ölçütü DersGecmisiServisi ile BİREBİR AYNI:
                    // (OgrenciID, DersKodu) bazında son deneme BasariliMi != true ise alttandır.
                    // -----------------------------------------------------------
                    var notlar = db.DersNotSonuclari
                        .Where(s => s.IsSealed == true
                                    && s.AktifMi == true
                                    && s.DersSecimleri.AktifMi == true
                                    && ogrenciIdler.Contains(s.DersSecimleri.OgrenciID))
                        .Select(s => new
                        {
                            s.DersSecimleri.OgrenciID,
                            s.DersSecimleri.Dersler.DersKodu,
                            s.DersSecimleri.Donemler.AkademikYil,
                            s.DersSecimleri.Donemler.DonemTipi,
                            s.DersSecimleri.DonemID,
                            s.BasariliMi
                        })
                        .ToList();

                    var sonDenemeler = notlar
                        .Where(n => !string.IsNullOrWhiteSpace(n.DersKodu))
                        .GroupBy(n => new { n.OgrenciID, Kod = n.DersKodu.Trim().ToUpperInvariant() })
                        .Select(g => g.OrderBy(x => x.AkademikYil, StringComparer.Ordinal)
                                      .ThenBy(x => x.DonemTipi)
                                      .ThenBy(x => x.DonemID)
                                      .Last())
                        .ToList();

                    var alttanHarita = sonDenemeler
                        .Where(x => x.BasariliMi != true)
                        .GroupBy(x => x.OgrenciID)
                        .ToDictionary(g => g.Key, g => g.Count());

                    var basariliHarita = sonDenemeler
                        .Where(x => x.BasariliMi == true)
                        .GroupBy(x => x.OgrenciID)
                        .ToDictionary(g => g.Key, g => g.Count());

                    // -----------------------------------------------------------
                    // Bellekte değerlendirme.
                    // -----------------------------------------------------------
                    foreach (var ogrenci in ogrenciler)
                    {
                        var model = KunyeKur(ogrenci);

                        decimal? gno = null;
                        int kazanilanAkts = 0;
                        if (sonOzetHarita.TryGetValue(ogrenci.OgrenciID, out var sonOzet))
                        {
                            gno = sonOzet.Gno;
                            kazanilanAkts = sonOzet.KumulatifAkts ?? 0;
                        }

                        int alttan;
                        if (!alttanHarita.TryGetValue(ogrenci.OgrenciID, out alttan)) alttan = 0;

                        int basarili;
                        if (!basariliHarita.TryGetValue(ogrenci.OgrenciID, out basarili)) basarili = 0;

                        model.Gno = gno;
                        model.KazanilanAkts = kazanilanAkts;
                        model.GerekenAkts = Sabitler.MEZUNIYET_TOPLAM_AKTS;
                        model.AlttanDersSayisi = alttan;
                        model.KalanDersTahmini = KalanDersTahminiHesapla(kazanilanAkts, basarili);

                        // Kriterler hesaplanır ama modele EKLENMEZ (özet denetim).
                        var kriterler = KriterleriKur(gno, kazanilanAkts, alttan);
                        DegerlendirmeyiUygula(model, kriterler);

                        liste.Add(model);
                    }

                    return SonucModel<List<MezuniyetDurumuViewModel>>.BasariliSonuc(
                        liste, $"{liste.Count} öğrenci denetlendi (sayfa {sayfa}).");
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"MezuniyetServisi.BolumDenetle(BolumID={bolumId}) hatası.", ex);
                return SonucModel<List<MezuniyetDurumuViewModel>>.HataSonuc("Toplu mezuniyet denetimi sırasında bir hata oluştu.");
            }
        }

        // ---------------------------------------------------------------------
        // ORTAK YARDIMCILAR
        // ---------------------------------------------------------------------

        // [BR-31] Öğretim görevlisi YALNIZCA kendi danışanını görebilir; Admin
        // herkesi görür; diğer roller reddedilir. TranskriptServisi.
        // GetirTranskriptYetkili ile birebir aynı — kod tekrarı yapmamak için burada.
        private SonucModel YetkiKontrol(DersSecimDBEntities db, int hedefOgrenciId, int islemYapanKullaniciId, int rolId)
        {
            bool isAdmin = rolId == (int)RolTipi.Admin;

            if (!isAdmin && rolId != (int)RolTipi.OgretimGorevlisi)
            {
                DenetimHelper.YazBagimsiz(islemYapanKullaniciId, IslemTipi.YetkisizErisim, "Ogrenciler", hedefOgrenciId,
                    $"[BR-31] OgrenciID={hedefOgrenciId} mezuniyet durumuna yetkisiz erişim denemesi reddedildi (rol uygun değil).");

                return SonucModel.HataSonuc("[BR-31] Bu sayfayı görüntüleme yetkiniz bulunmuyor.");
            }

            if (!isAdmin)
            {
                var ogrenci = db.Ogrenciler.FirstOrDefault(o => o.OgrenciID == hedefOgrenciId);
                if (ogrenci == null)
                    return SonucModel.HataSonuc("Öğrenci bulunamadı.");

                var islemYapanOgretmen = db.Ogretmenler.FirstOrDefault(o => o.KullaniciID == islemYapanKullaniciId);

                if (islemYapanOgretmen == null || ogrenci.DanismanID != islemYapanOgretmen.OgretmenID)
                {
                    DenetimHelper.YazBagimsiz(islemYapanKullaniciId, IslemTipi.YetkisizErisim, "Ogrenciler", hedefOgrenciId,
                        $"[BR-31] OgrenciID={hedefOgrenciId} mezuniyet durumuna yetkisiz erişim denemesi reddedildi.");

                    return SonucModel.HataSonuc("[BR-31] Sadece kendi danışanlarınızın akademik durumunu görüntüleyebilirsiniz.");
                }
            }

            return SonucModel.BasariliSonuc();
        }

        // Künye alanları. TranskriptServisi.TranskriptKur ile aynı null-güvenli kabul.
        private static MezuniyetDurumuViewModel KunyeKur(Ogrenciler ogrenci)
        {
            return new MezuniyetDurumuViewModel
            {
                OgrenciID = ogrenci.OgrenciID,
                OgrenciNo = ogrenci.OgrenciNo,
                AdSoyad = ogrenci.Kullanicilar != null
                    ? ogrenci.Kullanicilar.Ad + " " + ogrenci.Kullanicilar.Soyad
                    : "-",
                BolumAd = ogrenci.Bolumler != null ? ogrenci.Bolumler.BolumAd : "-",
                FakulteAd = ogrenci.Bolumler != null && ogrenci.Bolumler.Fakulteler != null
                    ? ogrenci.Bolumler.Fakulteler.FakulteAd
                    : "-",
                KayitYili = ogrenci.KayitYili,
                Sinif = ogrenci.Sinif,
                DanismanAdSoyad = ogrenci.Ogretmenler != null && ogrenci.Ogretmenler.Kullanicilar != null
                    ? ogrenci.Ogretmenler.Unvan + " " + ogrenci.Ogretmenler.Kullanicilar.Ad + " " + ogrenci.Ogretmenler.Kullanicilar.Soyad
                    : "Atanmamış"
            };
        }

        // DÖRT KRİTER — Denetle ve BolumDenetle AYNI mantığı kullanır.
        private static List<MezuniyetKriteri> KriterleriKur(decimal? gno, int kazanilanAkts, int alttanDersSayisi)
        {
            int gerekenAkts = Sabitler.MEZUNIYET_TOPLAM_AKTS;
            var kriterler = new List<MezuniyetKriteri>();

            // K1 — AKTS YETERLİLİĞİ
            decimal? k1Ilerleme = gerekenAkts > 0
                ? Math.Min(100m, Math.Round((decimal)kazanilanAkts * 100m / gerekenAkts, 1))
                : (decimal?)null;

            kriterler.Add(new MezuniyetKriteri
            {
                KriterAd = "AKTS Yeterliliği",
                // Dersler tablosunda AktsKredi kolonu YOK; GnoServisi de kredi üzerinden toplar.
                Aciklama = "AKTS verisi bulunmadığından kredi üzerinden hesaplanmıştır.",
                Saglandi = kazanilanAkts >= gerekenAkts,
                MevcutDurum = $"{kazanilanAkts} AKTS",
                HedefDurum = $"{gerekenAkts} AKTS",
                IlerlemeYuzdesi = k1Ilerleme
            });

            // K2 — GENEL NOT ORTALAMASI
            // 🔴 Gno null ise Saglandi = false (mezun OLAMAZ), "denetlenemedi" DEĞİL:
            //    notu olmayan öğrenci kesin olarak mezun olamaz.
            decimal baraj = Sabitler.MEZUNIYET_GNO_BARAJI;
            decimal? k2Ilerleme = gno.HasValue && baraj > 0
                ? Math.Min(100m, Math.Round(gno.Value * 100m / baraj, 1))
                : (decimal?)null;

            kriterler.Add(new MezuniyetKriteri
            {
                KriterAd = "Genel Not Ortalaması",
                Aciklama = gno.HasValue
                    ? "GNO, kayıtlı dönem özetlerinden okunmuştur (yeniden hesaplanmamıştır)."
                    : "Öğrencinin hesaplanmış bir GNO'su bulunmuyor.",
                Saglandi = gno.HasValue && gno.Value >= baraj,
                MevcutDurum = gno.HasValue ? $"GNO: {gno.Value:0.00}" : "GNO: -",
                HedefDurum = $"En az {baraj:0.00}",
                IlerlemeYuzdesi = k2Ilerleme
            });

            // K3 — BAŞARISIZ DERS YOKLUĞU
            kriterler.Add(new MezuniyetKriteri
            {
                KriterAd = "Başarısız Ders Yokluğu",
                Aciklama = "Alttan ders sayısı ders geçmişinden alınmıştır (yeniden hesaplanmamıştır).",
                Saglandi = alttanDersSayisi == 0,
                MevcutDurum = $"{alttanDersSayisi} başarısız ders",
                HedefDurum = "0 başarısız ders",
                IlerlemeYuzdesi = alttanDersSayisi == 0 ? 100m : (decimal?)null
            });

            // K4 — ZORUNLU DERSLER
            // 🔴 Müfredat entity'si YOK → DENETLENEMEDI (Saglandi == null).
            //    Exception yok, sessiz atlama yok.
            kriterler.Add(new MezuniyetKriteri
            {
                KriterAd = "Zorunlu Dersler",
                Aciklama = "Müfredat modülü tanımlı olmadığından zorunlu ders denetimi yapılamamıştır.",
                Saglandi = null,
                MevcutDurum = "Denetlenemedi",
                HedefDurum = "Tüm zorunlu dersler başarılmış olmalı",
                IlerlemeYuzdesi = null
            });

            return kriterler;
        }

        // MezunOlabilirMi / DenetlenemeyenVar / GenelDurum — TEK yerde.
        private static void DegerlendirmeyiUygula(MezuniyetDurumuViewModel model, List<MezuniyetKriteri> kriterler)
        {
            // 🔴 Saglandi == null olan kriter varsa MezunOlabilirMi FALSE olur.
            model.MezunOlabilirMi = kriterler.All(k => k.Saglandi == true);
            model.DenetlenemeyenVar = kriterler.Any(k => k.Saglandi == null);

            int eksik = kriterler.Count(k => k.Saglandi == false);
            int denetlenemeyen = kriterler.Count(k => k.Saglandi == null);

            if (model.MezunOlabilirMi)
                model.GenelDurum = "Mezuniyet koşullarını sağlıyor";
            else if (eksik == 0 && denetlenemeyen > 0)
                model.GenelDurum = "Kısmen denetlenebildi";
            else
                model.GenelDurum = eksik == 1 ? "1 kriter eksik" : $"{eksik} kriter eksik";
        }

        // Kalan AKTS'nin öğrencinin KENDİ ortalama ders kredisine bölünmesiyle
        // bulunan KABA tahmin. Öğrencinin başarılı dersi yoksa 3 kredi varsayılır.
        // Bu YENİ bir akademik hesap değildir; yalnızca ekran için bir gösterge.
        private static int KalanDersTahminiHesapla(int kazanilanAkts, int basariliDersSayisi)
        {
            int gerekenAkts = Sabitler.MEZUNIYET_TOPLAM_AKTS;
            int kalanAkts = Math.Max(0, gerekenAkts - kazanilanAkts);
            if (kalanAkts == 0) return 0;

            decimal ortKredi = basariliDersSayisi > 0 && kazanilanAkts > 0
                ? (decimal)kazanilanAkts / basariliDersSayisi
                : 3m;

            if (ortKredi <= 0) ortKredi = 3m;

            return (int)Math.Ceiling(kalanAkts / ortKredi);
        }
    }
}
