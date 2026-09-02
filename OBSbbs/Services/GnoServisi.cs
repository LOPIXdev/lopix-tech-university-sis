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
    // FXB4.5 — ANO / GNO / AKTS hesaplama motoru.
    //
    // SORUMLULUK SINIRI:
    //   - OgrenciDonemOzetleri: TÜRETİLMİŞ VERİ DEPOSU, bu servisin sorumluluğundadır (UPSERT edilir).
    //   - DersNotSonuclari: SADECE OKUNUR + BasariliMi işaretlemesi yapılır (koşullu geçme kuralı).
    //     Ham not, harf notu ve mühür alanlarına DOKUNULMAZ.
    //   - Mühürleme ve ekran bu serviste YOKTUR.
    //
    // AKIŞ TEK YÖNLÜ VE TEK GEÇİŞLİDİR: GNO hesabı BasariliMi alanına HİÇ bakmaz
    // (yalnızca Katsayi + GnoyaKatilirMi kullanır), bu yüzden iteratif/özyinelemeli
    // bir yakınsama döngüsüne gerek yoktur ve böyle bir döngü YAZILMAMIŞTIR.
    public class GnoServisi
    {
        // GNO tutarlılık sınırları. Bunlar barem/katsayı DEĞİLDİR (barem tabloda tutulur);
        // hesabın kendisinin bozulup bozulmadığını yakalayan sağlık kontrolüdür.
        private const decimal GNO_ALT_SINIR = 0.00m;
        private const decimal GNO_UST_SINIR = 4.00m;

        // =====================================================================
        // METOT 1 — Bir öğrencinin tüm dönemlerini hesapla ve özet tablosuna yaz
        // =====================================================================

        // db DIŞARIDAN ALINIR (referans desen: DersSecimServisi.KrediHesapla).
        // Bu metot kendi transaction'ını AÇMAZ ve db.SaveChanges() ÇAĞIRMAZ;
        // her ikisini de çağıran taraf sağlar.
        public SonucModel HesaplaVeKaydet(int ogrenciId, DersSecimDBEntities db)
        {
            if (db == null)
                return SonucModel.HataSonuc("Hesaplama için veritabanı bağlamı verilmedi.");

            try
            {
                // -------------------------------------------------------------
                // ADIM 1 — Öğrencinin TÜM not sonuçları, TEK sorguda.
                // Bırakılmış (DersSecimleri.AktifMi == false) seçimler HESABA KATILMAZ;
                // bu filtre atlanırsa bırakılan dersler ortalamayı bozar.
                // -------------------------------------------------------------
                var kayitlar = db.DersNotSonuclari
                    .Include(s => s.DersSecimleri.Dersler)
                    .Include(s => s.DersSecimleri.Donemler)
                    .Include(s => s.HarfNotlari)
                    .Where(s => s.AktifMi
                                && s.HarfNotuID != null
                                && s.DersSecimleri.AktifMi == true
                                && s.DersSecimleri.OgrenciID == ogrenciId)
                    .ToList();

                // Navigasyonu eksik (veri bütünlüğü bozuk) satırlar hesaba alınmaz.
                var gecerliKayitlar = kayitlar
                    .Where(s => s.DersSecimleri != null
                                && s.DersSecimleri.Dersler != null
                                && s.DersSecimleri.Donemler != null
                                && s.HarfNotlari != null)
                    .ToList();

                // Hiç sonucu olmayan öğrenci hata değildir; yazılacak özet de yoktur.
                if (!gecerliKayitlar.Any())
                    return SonucModel.BasariliSonuc("Öğrencinin hesaplanacak ders sonucu bulunmuyor.");

                // -------------------------------------------------------------
                // ADIM 2 — TEKRAR EDİLEN DERS KURALI (GNO'ya yalnızca son deneme girer).
                // Aynı DersKodu farklı dönemlerde alınmış olabilir. Elenen denemeler
                // SİLİNMEZ, sadece GNO'ya girmez; transkriptte görünmeye devam eder.
                // "En son" ölçütü: AkademikYil -> DonemTipi -> DonemID.
                // DonemTipi anlamı DonemServisi.TipToByte/ByteToTip'ten doğrulandı:
                // 1=Güz, 2=Bahar, 3=Yaz — yani artan sıra kronolojik sıradır.
                // DonemID yalnızca eşitlik bozucu (tie-breaker) olarak eklenmiştir.
                // -------------------------------------------------------------
                var gnoyaGirenler = gecerliKayitlar
                    .GroupBy(s => s.DersSecimleri.Dersler.DersKodu)
                    .Select(g => g
                        .OrderBy(s => s.DersSecimleri.Donemler.AkademikYil, StringComparer.Ordinal)
                        .ThenBy(s => s.DersSecimleri.Donemler.DonemTipi)
                        .ThenBy(s => s.DersSecimleri.DonemID)
                        .Last())
                    .ToList();

                // Dönemlerin kronolojik sırası — kümülatif GNO için gerekli.
                var donemler = gecerliKayitlar
                    .Select(s => s.DersSecimleri.Donemler)
                    .GroupBy(d => d.DonemID)
                    .Select(g => g.First())
                    .OrderBy(d => d.AkademikYil, StringComparer.Ordinal)
                    .ThenBy(d => d.DonemTipi)
                    .ThenBy(d => d.DonemID)
                    .ToList();

                var donemSirasi = new Dictionary<int, int>();
                for (int i = 0; i < donemler.Count; i++)
                    donemSirasi[donemler[i].DonemID] = i;

                // -------------------------------------------------------------
                // ADIM 4 (önce) — Kümülatif GNO. Koşullu geçme işaretlemesi buna
                // dayandığı için ADIM 6'dan ÖNCE hesaplanır. Tek geçiş, döngü yok.
                // -------------------------------------------------------------
                decimal? genelGno = OrtalamaHesapla(gnoyaGirenler);

                var sinirKontrol = GnoSinirKontrol(genelGno, "GNO");
                if (!sinirKontrol.Basarili) return sinirKontrol;

                // -------------------------------------------------------------
                // ADIM 6 — KOŞULLU GEÇME İŞARETLEMESİ (tek geçiş).
                // KosulluMu (DC/DD) dersler GNO barajına, diğerleri harfin kendi
                // BasariliMi değerine bağlıdır. GNO sonradan barajın altına düşerse
                // geçmiş DC/DD dersleri yeniden başarısız işaretlenir — bu KASITLIDIR.
                // -------------------------------------------------------------
                bool kosulluGecerli = genelGno.HasValue
                                      && genelGno.Value >= Sabitler.KOSULLU_GECME_GNO_BARAJI;

                foreach (var kayit in gecerliKayitlar)
                {
                    bool yeniDurum = kayit.HarfNotlari.KosulluMu
                        ? kosulluGecerli
                        : kayit.HarfNotlari.BasariliMi;

                    // İdempotanlık: değer aynıysa entity'ye dokunulmaz (gereksiz UPDATE yok).
                    if (kayit.BasariliMi != yeniDurum)
                        kayit.BasariliMi = yeniDurum;
                }

                // -------------------------------------------------------------
                // ADIM 3 + 5 — Dönem bazında ANO, kredi ve AKTS toplamları.
                // ANO'da tekrar filtresi UYGULANMAZ: ANO o dönemde ne alındığını gösterir.
                // Ağırlık olarak Dersler.Kredi kullanılır, AKTS DEĞİL — bu projede AKTS
                // iş yükü göstergesidir, ortalama ağırlığı değildir.
                // -------------------------------------------------------------
                var donemKayitHaritasi = gecerliKayitlar
                    .GroupBy(s => s.DersSecimleri.DonemID)
                    .ToDictionary(g => g.Key, g => g.ToList());

                var ozetler = new List<DonemOzetSonucu>();

                for (int i = 0; i < donemler.Count; i++)
                {
                    var donem = donemler[i];
                    var donemKayitlari = donemKayitHaritasi[donem.DonemID];

                    decimal? ano = OrtalamaHesapla(donemKayitlari);

                    var anoKontrol = GnoSinirKontrol(ano, donem.DonemAd + " dönemi ANO");
                    if (!anoKontrol.Basarili) return anoKontrol;

                    // O döneme kadarki kümülatif (tekrar filtreli) küme.
                    int suAnkiSira = i;
                    var kumulatifKume = gnoyaGirenler
                        .Where(s => donemSirasi[s.DersSecimleri.DonemID] <= suAnkiSira)
                        .ToList();

                    decimal? kumulatifGno = OrtalamaHesapla(kumulatifKume);

                    var kumKontrol = GnoSinirKontrol(kumulatifGno, donem.DonemAd + " dönemi kümülatif GNO");
                    if (!kumKontrol.Basarili) return kumKontrol;

                    // Kazanılan = ADIM 6'da işaretlenmiş BasariliMi == true olanlar.
                    var basarililar = donemKayitlari.Where(s => s.BasariliMi == true).ToList();

                    int donemKredi = donemKayitlari.Sum(s => s.DersSecimleri.Dersler.Kredi);
                    int kazanilanKredi = basarililar.Sum(s => s.DersSecimleri.Dersler.Kredi);

                    // Kümülatif kazanılan kredi/AKTS: tekrar filtreli kümeden, başarılı olanlar.
                    var kumulatifBasarililar = kumulatifKume.Where(s => s.BasariliMi == true).ToList();
                    int kumulatifKredi = kumulatifBasarililar.Sum(s => s.DersSecimleri.Dersler.Kredi);

                    ozetler.Add(new DonemOzetSonucu
                    {
                        DonemID = donem.DonemID,
                        DonemAd = donem.DonemAd,
                        DonemKredi = donemKredi,
                        KazanilanKredi = kazanilanKredi,
                        // Dersler tablosunda AktsKredi kolonu HENÜZ YOK (müfredat fazında eklenecek).
                        // Şimdilik AKTS alanları Kredi ile doldurulur; kolon eklendiğinde bu metot
                        // güncellenmelidir (aşağıdaki dört atama AktsKredi'ye çevrilecek).
                        DonemAkts = donemKredi,
                        KazanilanAkts = kazanilanKredi,
                        Ano = ano,
                        Gno = kumulatifGno,
                        KumulatifKredi = kumulatifKredi,
                        KumulatifAkts = kumulatifKredi,
                        DersSayisi = donemKayitlari.Count
                    });
                }

                // -------------------------------------------------------------
                // ADIM 7 — OgrenciDonemOzetleri UPSERT (idempotent).
                // UNIQUE(OgrenciID, DonemID) var; körü körüne Add YAPILMAZ.
                // Mevcut kayıtlar TEK sorguda çekilir (döngü içinde sorgu yok).
                // -------------------------------------------------------------
                var ozetDonemIdler = ozetler.Select(o => o.DonemID).ToList();

                var mevcutOzetler = db.OgrenciDonemOzetleri
                    .Where(o => o.OgrenciID == ogrenciId && ozetDonemIdler.Contains(o.DonemID))
                    .ToList();

                var mevcutHarita = new Dictionary<int, OgrenciDonemOzetleri>();
                foreach (var o in mevcutOzetler)
                    mevcutHarita[o.DonemID] = o;

                DateTime simdi = DateTime.Now;
                int eklenen = 0;
                int guncellenen = 0;

                foreach (var ozet in ozetler)
                {
                    OgrenciDonemOzetleri satir;

                    if (mevcutHarita.TryGetValue(ozet.DonemID, out satir))
                    {
                        guncellenen++;
                    }
                    else
                    {
                        satir = new OgrenciDonemOzetleri
                        {
                            OgrenciID = ogrenciId,
                            DonemID = ozet.DonemID,
                            OlusturmaTarihi = simdi
                        };

                        db.OgrenciDonemOzetleri.Add(satir);
                        mevcutHarita[ozet.DonemID] = satir;
                        eklenen++;
                    }

                    // Buraya SADECE DersNotSonuclari'ndan yeniden üretilebilen türetilmiş veri yazılır.
                    satir.DonemAkts = ozet.DonemAkts;
                    satir.KazanilanAkts = ozet.KazanilanAkts;
                    satir.Ano = ozet.Ano;
                    satir.Gno = ozet.Gno;
                    satir.KumulatifAkts = ozet.KumulatifAkts;
                    satir.HesaplamaTarihi = simdi;
                    satir.AktifMi = true;
                }

                // db.SaveChanges() BİLEREK ÇAĞRILMAZ — çağıran transaction bloğu yapar.

                string gnoMetni = genelGno.HasValue ? genelGno.Value.ToString("0.00") : "-";

                return SonucModel.BasariliSonuc(
                    $"GNO {gnoMetni}. {ozetler.Count} dönem özeti hazırlandı ({eklenen} yeni, {guncellenen} güncelleme).");
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"GnoServisi.HesaplaVeKaydet(OgrenciID={ogrenciId}) hatası.", ex);
                return SonucModel.HataSonuc("GNO hesaplaması sırasında beklenmeyen bir hata oluştu.");
            }
        }

        // =====================================================================
        // METOT 2 — Kaydedilmiş akademik durumu oku (HESAPLAMA YAPMAZ)
        // =====================================================================

        // Salt okuma olduğu için kendi using bloğunu açar. Sonraki fazlar bunu sık
        // çağıracak; her çağrıda yeniden hesaplamak sistemi yavaşlatırdı.
        public SonucModel<OgrenciAkademikDurum> GetirAkademikDurum(int ogrenciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ham = db.OgrenciDonemOzetleri
                        .Where(o => o.OgrenciID == ogrenciId && o.AktifMi)
                        .Select(o => new
                        {
                            o.DonemID,
                            o.Donemler.DonemAd,
                            o.Donemler.AkademikYil,
                            o.Donemler.DonemTipi,
                            o.DonemAkts,
                            o.KazanilanAkts,
                            o.Ano,
                            o.Gno,
                            o.KumulatifAkts,
                            o.HesaplamaTarihi
                        })
                        .ToList();

                    var model = new OgrenciAkademikDurum { OgrenciID = ogrenciId };

                    // Kayıt yoksa boş liste + null GNO döner, exception fırlatılmaz.
                    if (!ham.Any())
                        return SonucModel<OgrenciAkademikDurum>.BasariliSonuc(model);

                    var sirali = ham
                        .OrderBy(o => o.AkademikYil, StringComparer.Ordinal)
                        .ThenBy(o => o.DonemTipi)
                        .ThenBy(o => o.DonemID)
                        .ToList();

                    foreach (var o in sirali)
                    {
                        model.DonemOzetleri.Add(new DonemOzetSonucu
                        {
                            DonemID = o.DonemID,
                            DonemAd = o.DonemAd,
                            // DonemKredi / KazanilanKredi / KumulatifKredi / DersSayisi kolonları
                            // OgrenciDonemOzetleri tablosunda YOKTUR. AKTS alanları şu an Kredi ile
                            // aynı değeri taşıdığı için kredi alanlarına onlar yansıtılır.
                            DonemKredi = o.DonemAkts ?? 0,
                            KazanilanKredi = o.KazanilanAkts ?? 0,
                            DonemAkts = o.DonemAkts ?? 0,
                            KazanilanAkts = o.KazanilanAkts ?? 0,
                            Ano = o.Ano,
                            Gno = o.Gno,
                            KumulatifKredi = o.KumulatifAkts ?? 0,
                            KumulatifAkts = o.KumulatifAkts ?? 0,
                            DersSayisi = 0
                        });
                    }

                    var sonDonem = sirali.Last();
                    model.GuncelGno = sonDonem.Gno;
                    model.ToplamKazanilanAkts = sonDonem.KumulatifAkts ?? 0;

                    var hesaplamaTarihleri = sirali
                        .Where(o => o.HesaplamaTarihi.HasValue)
                        .Select(o => o.HesaplamaTarihi.Value)
                        .ToList();

                    model.SonHesaplama = hesaplamaTarihleri.Any()
                        ? (DateTime?)hesaplamaTarihleri.Max()
                        : null;

                    return SonucModel<OgrenciAkademikDurum>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"GnoServisi.GetirAkademikDurum(OgrenciID={ogrenciId}) hatası.", ex);
                return SonucModel<OgrenciAkademikDurum>.HataSonuc("Akademik durum okunurken bir hata oluştu.");
            }
        }

        // =====================================================================
        // METOT 3 — Bir dönemde sonucu olan tüm öğrenciler için toplu hesap
        // =====================================================================

        // Her öğrenci KENDİ transaction'ında işlenir, hepsi tek dev transaction'da DEĞİL:
        // 500 öğrencilik tek transaction kilitlenme ve timeout üretir; ayrıca bir
        // öğrencide hata olursa 499'unun hesabı boşa giderdi.
        // Uzun sürebilir — içine mail/HTTP/dosya yan etkisi KONULMAMIŞTIR.
        public SonucModel TopluHesapla(int donemId, int islemYapanKullaniciId)
        {
            List<int> ogrenciIdler;

            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    ogrenciIdler = db.DersNotSonuclari
                        .Where(s => s.AktifMi
                                    && s.HarfNotuID != null
                                    && s.DersSecimleri.AktifMi == true
                                    && s.DersSecimleri.DonemID == donemId)
                        .Select(s => s.DersSecimleri.OgrenciID)
                        .Distinct()
                        .ToList();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"GnoServisi.TopluHesapla(DonemID={donemId}) öğrenci listesi alınamadı.", ex);
                return SonucModel.HataSonuc("Toplu hesaplama için öğrenci listesi alınamadı.");
            }

            if (!ogrenciIdler.Any())
                return SonucModel.BasariliSonuc("Bu dönemde hesaplanacak ders sonucu bulunan öğrenci yok.");

            int basariliSayisi = 0;
            var hataliOgrenciler = new List<int>();

            foreach (int ogrenciId in ogrenciIdler)
            {
                int suAnkiOgrenci = ogrenciId;

                try
                {
                    var sonuc = IslemCalistirici.TransactionIle(db =>
                    {
                        var ic = HesaplaVeKaydet(suAnkiOgrenci, db);
                        if (!ic.Basarili) return ic;

                        // SaveChanges burada, yani transaction'ın İÇİNDE çağrılır.
                        db.SaveChanges();
                        return ic;
                    });

                    if (sonuc != null && sonuc.Basarili) basariliSayisi++;
                    else hataliOgrenciler.Add(suAnkiOgrenci);
                }
                catch (Exception ex)
                {
                    // Bir öğrencinin hatası tüm partiyi durdurmaz; atlanır ve listelenir.
                    LogHelper.Hata($"GnoServisi.TopluHesapla(DonemID={donemId}) OgrenciID={suAnkiOgrenci} atlandı.", ex);
                    hataliOgrenciler.Add(suAnkiOgrenci);
                }
            }

            string hataListesi = hataliOgrenciler.Any()
                ? string.Join(", ", hataliOgrenciler.Take(50)) + (hataliOgrenciler.Count > 50 ? ", ..." : string.Empty)
                : "-";

            string ozet = $"{basariliSayisi} öğrenci hesaplandı, {hataliOgrenciler.Count} öğrencide hata: [{hataListesi}]";

            // Denetim kaydı: her öğrenci kendi transaction'ında olduğu için bağımsız yazılır.
            DenetimHelper.YazBagimsiz(islemYapanKullaniciId, IslemTipi.Guncelle, "OgrenciDonemOzetleri", donemId,
                $"DonemID={donemId} toplu GNO/ANO hesaplaması: {ozet}");

            if (basariliSayisi == 0)
                return SonucModel.HataSonuc("Hiçbir öğrenci hesaplanamadı. " + ozet);

            return SonucModel.BasariliSonuc(ozet);
        }

        // ---------------------------------------------------------------------
        // Yardımcılar
        // ---------------------------------------------------------------------

        // Σ(Katsayi × Kredi) / Σ(Kredi).
        // SADECE HarfNotlari.GnoyaKatilirMi == true olan dersler dahildir (MU, W, I hariç).
        // Katsayi öncelikle sonuç satırının kendi anlık görüntüsünden okunur (mühürlenmiş
        // sonuç, barem matrisi sonradan değişse bile sabit kalmalıdır); yoksa matristen alınır.
        // Payda 0 ise null döner, 0 DEĞİL.
        private static decimal? OrtalamaHesapla(List<DersNotSonuclari> kayitlar)
        {
            if (kayitlar == null || kayitlar.Count == 0) return null;

            decimal agirlikliToplam = 0m;
            int toplamKredi = 0;

            foreach (var kayit in kayitlar)
            {
                var harf = kayit.HarfNotlari;
                if (harf == null || !harf.GnoyaKatilirMi) continue;

                decimal? katsayi = kayit.Katsayi ?? harf.Katsayi;
                if (!katsayi.HasValue) continue;

                int kredi = kayit.DersSecimleri.Dersler.Kredi;
                if (kredi <= 0) continue;

                agirlikliToplam += katsayi.Value * kredi;
                toplamKredi += kredi;
            }

            if (toplamKredi <= 0) return null;

            // AwayFromZero: varsayılan banker's rounding akademik olarak yanlış yönde kırpar.
            return Math.Round(agirlikliToplam / toplamKredi, 2, MidpointRounding.AwayFromZero);
        }

        // Ortalama fiziksel sınırların dışına çıkarsa değer KIRPILMAZ; hesap hatalı
        // demektir ve görünür olmalıdır.
        private static SonucModel GnoSinirKontrol(decimal? deger, string etiket)
        {
            if (!deger.HasValue) return SonucModel.BasariliSonuc();

            if (deger.Value < GNO_ALT_SINIR || deger.Value > GNO_UST_SINIR)
                return SonucModel.HataSonuc(
                    $"[BR-27] Hesaplanan {etiket} değeri {deger.Value} geçerli aralığın ({GNO_ALT_SINIR:0.00} - {GNO_UST_SINIR:0.00}) dışında. " +
                    "Harf notu katsayıları veya ders kredileri hatalı olabilir; hesap kaydedilmedi.");

            return SonucModel.BasariliSonuc();
        }
    }
}
