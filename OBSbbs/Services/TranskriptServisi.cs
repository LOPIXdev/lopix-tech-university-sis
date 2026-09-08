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
    // FXB — Öğrencinin kendi notlarını, dönem özetini ve transkriptini okuyan servis.
    //
    // SALT OKUMA SERVİSİDİR. IslemCalistirici / SaveChanges / entity değişikliği YOKTUR.
    // Tek istisna: Metot 2'deki yetkisiz erişim denemesinin denetim kaydı — bu iş
    // verisi yazımı değil, güvenlik ihlali kaydıdır.
    //
    // MÜHÜR DUVARI: Öğrenciye YALNIZCA DersNotSonuclari.IsSealed == true kayıtlar
    // gösterilir. Mühürsüz sonuç öğretim görevlisinin taslağıdır ve ham puanları
    // dahil hiçbir parçası öğrenciye sızdırılmaz. Bu filtre HER public metotta
    // AYRI AYRI uygulanır; "üst metot zaten filtreledi" varsayımı yapılmaz.
    //
    // IDOR: OgrenciID istemciden ASLA alınmaz. Tüm public metotlar oturumdaki
    // KullaniciID'den OgrenciIdBul ile türetir. Dışarıdan OgrenciID kabul eden
    // bir öğrenci metodu bu sınıfta BİLEREK YOKTUR.
    //
    // Hesaplama burada YAPILMAZ: ANO/GNO/AKTS değerleri OgrenciDonemOzetleri'nden
    // OKUNUR. Hesap GnoServisi'nin işidir ve transaction gerektirir.
    public class TranskriptServisi
    {
        // ---------------------------------------------------------------------
        // ORTAK PRIVATE YARDIMCILAR
        // ---------------------------------------------------------------------

        // Oturumdaki kullanıcının öğrenci kaydı. Bulunamazsa null.
        private int? OgrenciIdBul(DersSecimDBEntities db, int kullaniciId)
        {
            var ogrenci = db.Ogrenciler.FirstOrDefault(o => o.KullaniciID == kullaniciId);
            return ogrenci == null ? (int?)null : ogrenci.OgrenciID;
        }

        // MÜHÜR DUVARI + IDOR filtreleri TEK YERDE, TEK SORGUDA.
        // Ders başına ek sorgu atılmaz; navigasyonlar Include ile getirilir.
        // Not: dönem kısıtı bilerek uygulanmaz — tekrar işaretlemesi öğrencinin
        // TÜM geçmişini görmeyi gerektirir (bkz. GuncelDenemeleriBul). Dönem süzmesi
        // çağıran metotta bellek içinde yapılır, ikinci sorgu açılmaz.
        private List<DersNotSonuclari> MuhurluKayitlariGetir(DersSecimDBEntities db, int ogrenciId)
        {
            var kayitlar = db.DersNotSonuclari
                .Include(s => s.DersSecimleri.Dersler)
                .Include(s => s.DersSecimleri.Donemler)
                .Include(s => s.HarfNotlari)
                .Where(s => s.IsSealed == true              // <- MÜHÜR DUVARI
                            && s.AktifMi == true
                            && s.DersSecimleri.AktifMi == true
                            && s.DersSecimleri.OgrenciID == ogrenciId)
                .ToList();

            // Navigasyonu eksik (veri bütünlüğü bozuk) satırlar gösterilmez.
            return kayitlar
                .Where(s => s.DersSecimleri != null
                            && s.DersSecimleri.Dersler != null
                            && s.DersSecimleri.Donemler != null)
                .ToList();
        }

        // TEKRAR ÖLÇÜTÜ — GnoServisi.HesaplaVeKaydet ADIM 2 ile BİREBİR AYNI:
        // DersKodu bazında grupla, AkademikYil (Ordinal) -> DonemTipi -> DonemID
        // sırasının SONUNCUSU geçerli denemedir. Ölçüt farklılaşırsa transkript ile
        // GNO birbirini tutmaz.
        // Dönen küme: geçerli (tekrar edilmemiş) denemelerin SonucID'leri.
        private HashSet<int> GuncelDenemeleriBul(List<DersNotSonuclari> kayitlar)
        {
            var guncel = new HashSet<int>();

            foreach (var grup in kayitlar.GroupBy(s => s.DersSecimleri.Dersler.DersKodu))
            {
                var sonDeneme = grup
                    .OrderBy(s => s.DersSecimleri.Donemler.AkademikYil, StringComparer.Ordinal)
                    .ThenBy(s => s.DersSecimleri.Donemler.DonemTipi)
                    .ThenBy(s => s.DersSecimleri.DonemID)
                    .Last();

                guncel.Add(sonDeneme.SonucID);
            }

            return guncel;
        }

        // Kronolojik dönem sırası (GnoServisi ile aynı ölçüt).
        private List<Donemler> DonemleriSirala(IEnumerable<Donemler> donemler)
        {
            return donemler
                .GroupBy(d => d.DonemID)
                .Select(g => g.First())
                .OrderBy(d => d.AkademikYil, StringComparer.Ordinal)
                .ThenBy(d => d.DonemTipi)
                .ThenBy(d => d.DonemID)
                .ToList();
        }

        private NotSatiriViewModel SatirKur(DersNotSonuclari kayit, HashSet<int> guncelDenemeler)
        {
            var ders = kayit.DersSecimleri.Dersler;
            var donem = kayit.DersSecimleri.Donemler;
            var harf = kayit.HarfNotlari;

            return new NotSatiriViewModel
            {
                SecimID = kayit.SecimID,
                DersKodu = ders.DersKodu,
                DersAd = ders.DersAd,
                Kredi = ders.Kredi,
                // Dersler tablosunda AktsKredi kolonu HENÜZ YOK (müfredat fazında eklenecek);
                // GnoServisi'ndeki geçici kabulle aynı şekilde Kredi yansıtılır.
                Akts = ders.Kredi,
                DonemID = donem.DonemID,
                DonemAd = donem.DonemAd,
                AkademikYil = donem.AkademikYil,
                HamBasariNotu = kayit.HamBasariNotu,
                Harf = harf != null ? harf.Harf : "-",
                // Mühürlenmiş sonucun kendi anlık katsayısı önceliklidir (barem sonradan değişse bile).
                Katsayi = kayit.Katsayi ?? (harf != null ? harf.Katsayi : null),
                BasariliMi = kayit.BasariliMi,
                GnoyaKatildi = harf != null && harf.GnoyaKatilirMi,
                TekrarEdildi = !guncelDenemeler.Contains(kayit.SonucID),
                MuhurTarihi = kayit.MuhurTarihi
            };
        }

        // OgrenciDonemOzetleri'nden dönem özetini modele işler. Kayıt yoksa
        // OzetHazirMi = false kalır — BURADA HESAPLAMA YAPILMAZ.
        private void OzetiUygula(DersSecimDBEntities db, int ogrenciId, DonemNotlariViewModel model)
        {
            var ozet = db.OgrenciDonemOzetleri
                .FirstOrDefault(o => o.OgrenciID == ogrenciId
                                     && o.DonemID == model.DonemID
                                     && o.AktifMi);

            if (ozet == null) return;

            model.OzetHazirMi = true;
            model.Ano = ozet.Ano;
            model.Gno = ozet.Gno;
            model.DonemAkts = ozet.DonemAkts ?? 0;
            model.KazanilanAkts = ozet.KazanilanAkts ?? 0;
            // OgrenciDonemOzetleri'nde ayrı kredi kolonu yoktur; AKTS alanları şu an
            // Kredi ile aynı değeri taşıdığı için kredi alanlarına onlar yansıtılır
            // (GnoServisi.GetirAkademikDurum ile aynı kabul).
            model.DonemKredi = ozet.DonemAkts ?? 0;
            model.KazanilanKredi = ozet.KazanilanAkts ?? 0;
        }

        // =====================================================================
        // METOT 1 — Tek dönemin not listesi
        // =====================================================================
        public SonucModel<DonemNotlariViewModel> GetirDonemNotlari(int kullaniciId, int? donemId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    int? ogrenciId = OgrenciIdBul(db, kullaniciId);
                    if (!ogrenciId.HasValue)
                        return SonucModel<DonemNotlariViewModel>.HataSonuc("Öğrenci kaydı bulunamadı.");

                    // MÜHÜR DUVARI bu metotta ayrıca uygulanır.
                    var kayitlar = MuhurluKayitlariGetir(db, ogrenciId.Value);

                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);

                    // Hedef dönem: parametre > aktif dönem > notu olan EN SON dönem.
                    Donemler hedefDonem = null;

                    if (donemId.HasValue)
                    {
                        hedefDonem = db.Donemler.FirstOrDefault(d => d.DonemID == donemId.Value);
                        if (hedefDonem == null)
                            return SonucModel<DonemNotlariViewModel>.HataSonuc("Dönem bulunamadı.");
                    }
                    else if (aktifDonem != null)
                    {
                        hedefDonem = aktifDonem;
                    }
                    else if (kayitlar.Any())
                    {
                        hedefDonem = DonemleriSirala(kayitlar.Select(s => s.DersSecimleri.Donemler)).Last();
                    }

                    // Ne hedef dönem ne de tek bir mühürlü not var → boş durum, HATA DEĞİL.
                    if (hedefDonem == null)
                    {
                        var bos = new DonemNotlariViewModel { HicNotYok = true };
                        return SonucModel<DonemNotlariViewModel>.BasariliSonuc(
                            bos, "Görüntülenecek açıklanmış not bulunmuyor.");
                    }

                    var model = new DonemNotlariViewModel
                    {
                        DonemID = hedefDonem.DonemID,
                        DonemAd = hedefDonem.DonemAd,
                        AkademikYil = hedefDonem.AkademikYil,
                        AktifDonemMi = aktifDonem != null && aktifDonem.DonemID == hedefDonem.DonemID,
                        HicNotYok = !kayitlar.Any()
                    };

                    // Tekrar işaretlemesi tüm geçmişe bakar, sonra dönem süzülür.
                    var guncelDenemeler = GuncelDenemeleriBul(kayitlar);

                    model.Dersler = kayitlar
                        .Where(s => s.DersSecimleri.DonemID == hedefDonem.DonemID)
                        .OrderBy(s => s.DersSecimleri.Dersler.DersKodu, StringComparer.Ordinal)
                        .Select(s => SatirKur(s, guncelDenemeler))
                        .ToList();

                    OzetiUygula(db, ogrenciId.Value, model);

                    return SonucModel<DonemNotlariViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata(string.Format("TranskriptServisi.GetirDonemNotlari(KullaniciID={0}, DonemID={1}) hatası.", kullaniciId, donemId), ex);
                return SonucModel<DonemNotlariViewModel>.HataSonuc("Dönem notları okunurken bir hata oluştu.");
            }
        }

        // =====================================================================
        // METOT 2 — Bir dersin sınav bazında puan kırılımı
        // =====================================================================
        public SonucModel<DonemNotlariViewModel> GetirDersDetayi(int kullaniciId, int secimId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    int? ogrenciId = OgrenciIdBul(db, kullaniciId);
                    if (!ogrenciId.HasValue)
                        return SonucModel<DonemNotlariViewModel>.HataSonuc("Öğrenci kaydı bulunamadı.");

                    var secim = db.DersSecimleri
                        .Include(ds => ds.Dersler)
                        .Include(ds => ds.Donemler)
                        .FirstOrDefault(ds => ds.SecimID == secimId && ds.AktifMi == true);

                    // [BR-30] IDOR: kayıt gerçekten BU öğrencinin mi?
                    if (secim == null || secim.OgrenciID != ogrenciId.Value)
                    {
                        DenetimHelper.YazBagimsiz(kullaniciId, IslemTipi.YetkisizErisim, "DersSecimleri", secimId,
                            string.Format("[BR-30] SecimID={0} ders detayına yetkisiz erişim denemesi reddedildi.", secimId));

                        return SonucModel<DonemNotlariViewModel>.HataSonuc("[BR-30] Bu kayda erişim yetkiniz yok.");
                    }

                    // MÜHÜR DUVARI bu metotta AYRICA uygulanır: mühürsüz dersin
                    // ham puan kırılımı da gizlidir.
                    var sonuc = db.DersNotSonuclari
                        .Include(s => s.HarfNotlari)
                        .FirstOrDefault(s => s.SecimID == secimId
                                             && s.AktifMi == true
                                             && s.IsSealed == true);

                    if (sonuc == null)
                        return SonucModel<DonemNotlariViewModel>.HataSonuc(
                            "Bu dersin notları henüz açıklanmamıştır.");

                    // Navigasyon aynı context'te yüklü "secim" üzerinden bağlanır (ek sorgu yok).
                    // EF ilişki düzeltmesi zaten bağlamış olabilir; entity DEĞİŞTİRİLMEZ.
                    if (sonuc.DersSecimleri == null) sonuc.DersSecimleri = secim;

                    var model = new DonemNotlariViewModel
                    {
                        DonemID = secim.DonemID,
                        DonemAd = secim.Donemler.DonemAd,
                        AkademikYil = secim.Donemler.AkademikYil,
                        AktifDonemMi = secim.Donemler.AktifMi == true
                    };

                    // Bu çağrı tek derse odaklıdır; tekrar işareti burada anlamsız
                    // olduğundan satır "güncel deneme" kabul edilir.
                    var tekli = new HashSet<int>();
                    tekli.Add(sonuc.SonucID);

                    var satir = SatirKur(sonuc, tekli);

                    // Dersin AKTİF sınav bileşenleri + öğrencinin puanları.
                    // Notu girilmemiş bileşen de listelenir (Puan null kalır) ki
                    // ağırlık dağılımı eksiksiz görünsün.
                    var sinavlar = db.Sinavlar
                        .Include(sv => sv.SinavTipleri)
                        .Where(sv => sv.DersID == secim.DersID && sv.AktifMi == true)
                        .ToList();

                    var puanlar = db.Notlar
                        .Where(n => n.SecimID == secimId && n.AktifMi == true)
                        .ToList();

                    satir.SinavPuanlari = sinavlar
                        .OrderBy(sv => sv.SinavTipleri != null ? sv.SinavTipleri.Sira : (byte)0)
                        .ThenBy(sv => sv.SinavID)
                        .Select(sv => new SinavPuaniViewModel
                        {
                            SinavTipiAd = sv.SinavTipleri != null ? sv.SinavTipleri.SinavTipiAd : "-",
                            AgirlikYuzdesi = sv.AgirlikYuzdesi,
                            Puan = puanlar
                                .Where(n => n.SinavID == sv.SinavID)
                                .Select(n => n.Puan)
                                .FirstOrDefault()
                        })
                        .ToList();

                    model.Dersler.Add(satir);

                    OzetiUygula(db, ogrenciId.Value, model);

                    return SonucModel<DonemNotlariViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata(string.Format("TranskriptServisi.GetirDersDetayi(KullaniciID={0}, SecimID={1}) hatası.", kullaniciId, secimId), ex);
                return SonucModel<DonemNotlariViewModel>.HataSonuc("Ders detayı okunurken bir hata oluştu.");
            }
        }

        // =====================================================================
        // METOT 3 — Tüm akademik geçmiş (transkript)
        // =====================================================================
        public SonucModel<TranskriptViewModel> GetirTranskript(int kullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogrenci = OgrenciKunyeGetir(db).FirstOrDefault(o => o.KullaniciID == kullaniciId);

                    if (ogrenci == null)
                        return SonucModel<TranskriptViewModel>.HataSonuc("Öğrenci kaydı bulunamadı.");

                    return TranskriptKur(db, ogrenci);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata(string.Format("TranskriptServisi.GetirTranskript(KullaniciID={0}) hatası.", kullaniciId), ex);
                return SonucModel<TranskriptViewModel>.HataSonuc("Transkript okunurken bir hata oluştu.");
            }
        }

        // =====================================================================
        // METOT 3-B — Danışman / admin için YETKİLİ transkript görüntüleme
        // =====================================================================
        //
        // DİKKAT: Bu metot OgrenciID'yi DIŞARIDAN alır. Sınıfın diğer public
        // metotlarından farklı olarak IDOR riski burada gerçektir; bu yüzden
        // yetki zinciri gövdeden ÖNCE, koşulsuz çalışır.
        //
        // [BR-31] Öğretim görevlisi YALNIZCA kendi danışanlarının akademik
        // durumunu görüntüleyebilir. Kendi dersini seçen ama danışanı OLMAYAN
        // öğrencinin transkripti görünmez. Admin herkesi görür.
        //
        // MÜHÜR DUVARI burada da geçerlidir: gövde ortak TranskriptKur'dur ve
        // veriyi MuhurluKayitlariGetir'den alır; mühürsüz sonuç bu ekrana da sızmaz.
        public SonucModel<TranskriptViewModel> GetirTranskriptYetkili(int hedefOgrenciId, int islemYapanKullaniciId, int rolId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    bool isAdmin = rolId == (int)RolTipi.Admin;

                    // Öğrenci rolü bu metoda ASLA erişemez. Controller seviyesinde de
                    // engellidir; burada ikinci kez reddedilir (savunma katmanı).
                    if (!isAdmin && rolId != (int)RolTipi.OgretimGorevlisi)
                    {
                        DenetimHelper.YazBagimsiz(islemYapanKullaniciId, IslemTipi.YetkisizErisim,
                            string.Format("[BR-31] OgrenciID={0} akademik durumuna yetkisiz erişim denemesi reddedildi (rol uygun değil).", hedefOgrenciId));

                        return SonucModel<TranskriptViewModel>.HataSonuc(
                            "[BR-31] Bu sayfayı görüntüleme yetkiniz bulunmuyor.");
                    }

                    var ogrenci = OgrenciKunyeGetir(db).FirstOrDefault(o => o.OgrenciID == hedefOgrenciId);

                    if (ogrenci == null)
                        return SonucModel<TranskriptViewModel>.HataSonuc("Öğrenci bulunamadı.");

                    // [BR-31] IDOR koruması — OnayServisi.GetirOnayPaneli'ndeki
                    // [BR-13] deseniyle birebir aynı kontrol.
                    if (!isAdmin)
                    {
                        var islemYapanOgretmen = db.Ogretmenler.FirstOrDefault(o => o.KullaniciID == islemYapanKullaniciId);

                        if (islemYapanOgretmen == null || ogrenci.DanismanID != islemYapanOgretmen.OgretmenID)
                        {
                            DenetimHelper.YazBagimsiz(islemYapanKullaniciId, IslemTipi.YetkisizErisim,
                                string.Format("[BR-31] OgrenciID={0} akademik durumuna yetkisiz erişim denemesi reddedildi.", hedefOgrenciId));

                            return SonucModel<TranskriptViewModel>.HataSonuc(
                                "[BR-31] Sadece kendi danışanlarınızın akademik durumunu görüntüleyebilirsiniz.");
                        }
                    }

                    return TranskriptKur(db, ogrenci);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata(string.Format("TranskriptServisi.GetirTranskriptYetkili(OgrenciID={0}, IslemYapan={1}) hatası.", hedefOgrenciId, islemYapanKullaniciId), ex);
                return SonucModel<TranskriptViewModel>.HataSonuc("Akademik durum okunurken bir hata oluştu.");
            }
        }

        // Künye alanları için ortak Include zinciri. İki public metot da aynı
        // navigasyonları kullanır; filtre (KullaniciID / OgrenciID) çağırana aittir.
        private IQueryable<Ogrenciler> OgrenciKunyeGetir(DersSecimDBEntities db)
        {
            return db.Ogrenciler
                .Include(o => o.Kullanicilar)
                .Include(o => o.Bolumler.Fakulteler)
                .Include(o => o.Ogretmenler.Kullanicilar);
        }

        // ORTAK GÖVDE — kod tekrarı yapılmaz, MÜHÜR FİLTRESİ TEK YERDE kalır.
        // Yetki kontrolü çağıranın sorumluluğundadır; bu metot doğrudan çağrılmaz.
        // Kendi try/catch'i YOKTUR: hata, çağıran public metodun catch'ine düşer.
        private SonucModel<TranskriptViewModel> TranskriptKur(DersSecimDBEntities db, Ogrenciler ogrenci)
        {
            int ogrenciId = ogrenci.OgrenciID;

            var model = new TranskriptViewModel
            {
                OgrenciNo = ogrenci.OgrenciNo,
                AdSoyad = ogrenci.Kullanicilar != null
                    ? ogrenci.Kullanicilar.Ad + " " + ogrenci.Kullanicilar.Soyad
                    : "-",
                BolumAd = ogrenci.Bolumler != null ? ogrenci.Bolumler.BolumAd : "-",
                FakulteAd = ogrenci.Bolumler != null && ogrenci.Bolumler.Fakulteler != null
                    ? ogrenci.Bolumler.Fakulteler.FakulteAd
                    : "-",
                Sinif = ogrenci.Sinif,
                KayitYili = ogrenci.KayitYili,
                DanismanAdSoyad = ogrenci.Ogretmenler != null && ogrenci.Ogretmenler.Kullanicilar != null
                    ? ogrenci.Ogretmenler.Unvan + " " + ogrenci.Ogretmenler.Kullanicilar.Ad + " " + ogrenci.Ogretmenler.Kullanicilar.Soyad
                    : "Atanmamış",
                DanismanOgretmenID = ogrenci.DanismanID
            };

            // MÜHÜR DUVARI bu metotta AYRICA uygulanır.
            var kayitlar = MuhurluKayitlariGetir(db, ogrenciId);

            if (!kayitlar.Any())
            {
                model.HicNotYok = true;
                return SonucModel<TranskriptViewModel>.BasariliSonuc(
                    model, "Henüz açıklanmış notunuz bulunmuyor.");
            }

            var guncelDenemeler = GuncelDenemeleriBul(kayitlar);
            var satirlar = kayitlar.Select(s => SatirKur(s, guncelDenemeler)).ToList();

            var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);

            // Dönem özetleri TEK sorguda; dönem başına sorgu atılmaz.
            var ozetler = db.OgrenciDonemOzetleri
                .Where(o => o.OgrenciID == ogrenciId && o.AktifMi)
                .ToList();

            var ozetHarita = new Dictionary<int, OgrenciDonemOzetleri>();
            foreach (var o in ozetler)
                ozetHarita[o.DonemID] = o;

            var siraliDonemler = DonemleriSirala(kayitlar.Select(s => s.DersSecimleri.Donemler));

            foreach (var donem in siraliDonemler)
            {
                var donemModel = new DonemNotlariViewModel
                {
                    DonemID = donem.DonemID,
                    DonemAd = donem.DonemAd,
                    AkademikYil = donem.AkademikYil,
                    AktifDonemMi = aktifDonem != null && aktifDonem.DonemID == donem.DonemID,
                    Dersler = satirlar
                        .Where(s => s.DonemID == donem.DonemID)
                        .OrderBy(s => s.DersKodu, StringComparer.Ordinal)
                        .ToList()
                };

                OgrenciDonemOzetleri ozet;
                if (ozetHarita.TryGetValue(donem.DonemID, out ozet))
                {
                    donemModel.OzetHazirMi = true;
                    donemModel.Ano = ozet.Ano;
                    donemModel.Gno = ozet.Gno;
                    donemModel.DonemAkts = ozet.DonemAkts ?? 0;
                    donemModel.KazanilanAkts = ozet.KazanilanAkts ?? 0;
                    donemModel.DonemKredi = ozet.DonemAkts ?? 0;
                    donemModel.KazanilanKredi = ozet.KazanilanAkts ?? 0;
                }

                model.Donemler.Add(donemModel);
            }

            // GNO BURADA HESAPLANMAZ: en son dönemin KAYITLI değeri okunur.
            var ozetliDonemler = siraliDonemler
                .Where(d => ozetHarita.ContainsKey(d.DonemID))
                .ToList();

            if (ozetliDonemler.Any())
            {
                var sonOzet = ozetHarita[ozetliDonemler.Last().DonemID];
                model.GuncelGno = sonOzet.Gno;
                model.ToplamKazanilanAkts = sonOzet.KumulatifAkts ?? 0;
                // Ayrı kümülatif kredi kolonu yok; AKTS ile aynı değer yansıtılır.
                model.ToplamKazanilanKredi = sonOzet.KumulatifAkts ?? 0;
            }

            model.ToplamDersSayisi = satirlar.Count;
            model.BasariliDersSayisi = satirlar.Count(s => s.BasariliMi == true);
            model.BasarisizDersSayisi = satirlar.Count(s => s.BasariliMi == false);

            // Harf dağılımı: tekrar edilen (eski) denemeler HARİÇ.
            foreach (var satir in satirlar.Where(s => !s.TekrarEdildi && !string.IsNullOrEmpty(s.Harf)))
            {
                if (model.HarfDagilimi.ContainsKey(satir.Harf))
                    model.HarfDagilimi[satir.Harf] = model.HarfDagilimi[satir.Harf] + 1;
                else
                    model.HarfDagilimi[satir.Harf] = 1;
            }

            var tarihler = new List<DateTime>();
            tarihler.AddRange(kayitlar.Where(s => s.MuhurTarihi.HasValue).Select(s => s.MuhurTarihi.Value));
            tarihler.AddRange(ozetler.Where(o => o.HesaplamaTarihi.HasValue).Select(o => o.HesaplamaTarihi.Value));

            model.SonGuncelleme = tarihler.Any() ? (DateTime?)tarihler.Max() : null;

            return SonucModel<TranskriptViewModel>.BasariliSonuc(model);
        }

        // =====================================================================
        // METOT 4 — ANO/GNO trend serisi (grafik verisi)
        // =====================================================================
        public SonucModel<List<GnoTrendNoktasi>> GetirGnoTrendi(int kullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    int? ogrenciId = OgrenciIdBul(db, kullaniciId);
                    if (!ogrenciId.HasValue)
                        return SonucModel<List<GnoTrendNoktasi>>.HataSonuc("Öğrenci kaydı bulunamadı.");

                    int hedefOgrenciId = ogrenciId.Value;

                    var ham = db.OgrenciDonemOzetleri
                        .Where(o => o.OgrenciID == hedefOgrenciId && o.AktifMi)
                        .Select(o => new
                        {
                            o.DonemID,
                            o.Donemler.DonemAd,
                            o.Donemler.AkademikYil,
                            o.Donemler.DonemTipi,
                            o.Ano,
                            o.Gno
                        })
                        .ToList();

                    var liste = new List<GnoTrendNoktasi>();

                    // Kayıt yoksa boş liste — hata değil.
                    if (!ham.Any())
                        return SonucModel<List<GnoTrendNoktasi>>.BasariliSonuc(liste);

                    var sirali = ham
                        .OrderBy(o => o.AkademikYil, StringComparer.Ordinal)
                        .ThenBy(o => o.DonemTipi)
                        .ThenBy(o => o.DonemID)
                        .ToList();

                    for (int i = 0; i < sirali.Count; i++)
                    {
                        // Ano/Gno null ise nokta LİSTEYE GİRER ama değer null kalır.
                        // 0'a çevrilmez: "0 GNO" ile "hesaplanmadı" farklı şeylerdir.
                        liste.Add(new GnoTrendNoktasi
                        {
                            DonemAd = sirali[i].DonemAd,
                            AkademikYil = sirali[i].AkademikYil,
                            Ano = sirali[i].Ano,
                            Gno = sirali[i].Gno,
                            Sira = i + 1
                        });
                    }

                    return SonucModel<List<GnoTrendNoktasi>>.BasariliSonuc(liste);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata(string.Format("TranskriptServisi.GetirGnoTrendi(KullaniciID={0}) hatası.", kullaniciId), ex);
                return SonucModel<List<GnoTrendNoktasi>>.HataSonuc("GNO trendi okunurken bir hata oluştu.");
            }
        }
    }
}
