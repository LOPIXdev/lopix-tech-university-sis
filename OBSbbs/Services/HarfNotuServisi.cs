using System;
using System.Collections.Generic;
using System.Linq;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;

namespace OBSbbs.Services
{
    // FXB4 — Ham başarı notu hesaplama ve harf notu atama servisi.
    //
    // BU SERVİS SAF (yan etkisiz) OLMAK ZORUNDADIR:
    //   - Veritabanına YAZMAZ (INSERT/UPDATE/DELETE/SaveChanges yok).
    //   - DenetimHelper / LogHelper.Bilgi ile denetim kaydı ÜRETMEZ (yalnızca hata logu).
    //   - IslemCalistirici.TransactionIle KULLANMAZ.
    // Gerekçe: yan etkisi olmadığı için mühürleme, önizleme ve toplu hesap ekranlarından
    // güvenle çağrılabilir ve tek başına test edilebilir. Bu izolasyon bozulmamalıdır.
    //
    // Mühürleme, GNO/ANO hesabı ve DersNotSonuclari / OgrenciDonemOzetleri yazımı
    // bu serviste YOKTUR; sonraki fazın konusudur.
    public class HarfNotuServisi
    {
        // =====================================================================
        // METOT 1 — Ham başarı notu
        // =====================================================================

        // Formül: Σ(Puan × AgirlikYuzdesi) / 100
        //
        // Eksik puan kuralı (bu fazın temel semantik kararı):
        //   - TÜM bileşenler NULL  -> hicPuanYok = true, dönüş NULL (harf notu GR olacak).
        //   - BAZI bileşenler NULL -> eksikPuanVar = true, NULL olan bileşen 0 KABUL EDİLİR.
        //     Gerçek OBS davranışı budur: vizeye girmeyip finale giren öğrenci vizesinden
        //     0 alır, notsuz kalmaz. Durum çağırana bildirilir, mühürlemede hoca uyarılır.
        //   - Bileşen listesi BOŞ  -> NULL dön, exception fırlatma.
        //
        // Aritmetik decimal üzerinden yapılır (double kayan nokta hatası akademik olarak kabul edilemez).
        // Yuvarlama MidpointRounding.AwayFromZero ile yapılır: varsayılan banker's rounding
        // 89.995'i 89.99'a indirip öğrenciyi BA yerine BB'ye düşürebilirdi.
        public decimal? HamBasariNotuHesapla(List<HamNotGirdisi> girdiler, out bool eksikPuanVar, out bool hicPuanYok)
        {
            eksikPuanVar = false;
            hicPuanYok = false;

            if (girdiler == null || girdiler.Count == 0)
                return null;

            int puanliBilesenSayisi = girdiler.Count(g => g != null && g.Puan.HasValue);

            if (puanliBilesenSayisi == 0)
            {
                hicPuanYok = true;
                return null;
            }

            if (puanliBilesenSayisi < girdiler.Count)
                eksikPuanVar = true;

            decimal agirlikliToplam = 0m;

            foreach (var girdi in girdiler)
            {
                if (girdi == null) continue;

                // NULL bileşen 0 kabul edilir (yukarıdaki eksik puan kuralı).
                decimal puan = girdi.Puan ?? 0m;
                agirlikliToplam += puan * girdi.AgirlikYuzdesi;
            }

            decimal hamNot = agirlikliToplam / 100m;

            return Math.Round(hamNot, 2, MidpointRounding.AwayFromZero);
        }

        // =====================================================================
        // METOT 2 — Harf notu ataması
        // =====================================================================

        // Harf notu matrisi PARAMETRE OLARAK ALINIR, içeride sorgulanmaz:
        // 50 öğrencilik bir ders için bu metot 50 kez çağrılır; her çağrıda tabloyu
        // sorgulamak N+1 üretir. Matrisi çağıran taraf bir kez çeker.
        //
        // Katsayı ve barem değerleri KODA GÖMÜLMEZ. "if (hamNot >= 90) return AA" gibi
        // bir satır yasaktır; tüm eşleme harfMatrisi listesinden yapılır (FXB3 kararı).
        //
        // Sınır değeri: baremler .99 ile bittiği için (85.00-89.99 = BA, 90.00-100.00 = AA)
        // karşılaştırma <= ile yapılır, ek aritmetik düzeltme GEREKMEZ.
        public SonucModel<HesaplamaSonucu> HarfNotuAta(decimal? hamNot, List<HarfNotuViewModel> harfMatrisi, bool hicPuanYok)
        {
            if (harfMatrisi == null || harfMatrisi.Count == 0)
                return SonucModel<HesaplamaSonucu>.HataSonuc(
                    "[BR-25] Harf notu barem tablosu boş. Harf notu ataması yapılamaz.");

            // 1) Öğrenci hiçbir bileşene girmemiş -> GR.
            if (hicPuanYok)
            {
                var grKaydi = harfMatrisi.FirstOrDefault(h =>
                    h != null && !string.IsNullOrWhiteSpace(h.Harf) &&
                    string.Equals(h.Harf.Trim(), "GR", StringComparison.OrdinalIgnoreCase));

                if (grKaydi == null)
                    return SonucModel<HesaplamaSonucu>.HataSonuc(
                        "[BR-25] 'GR' (girmedi) harf notu tanımlı değil. Harf notu barem tablosu eksik veya hatalı.");

                var grSonuc = SonucOlustur(grKaydi, null);
                grSonuc.HicPuanYok = true;
                grSonuc.Aciklama = "Hiçbir değerlendirme bileşenine puan girilmemiş; GR (girmedi) atandı.";

                return SonucModel<HesaplamaSonucu>.BasariliSonuc(grSonuc);
            }

            // 2) Ham not üretilememiş (bileşen yok / girdi boş).
            if (!hamNot.HasValue)
                return SonucModel<HesaplamaSonucu>.HataSonuc("Ham not hesaplanamadı.");

            // 3) Barem eşlemesi — yalnızca AltBarem ve UstBarem dolu kayıtlar aday.
            //    GR gibi baremsiz kayıtlar bu aramaya doğal olarak katılmaz.
            var eslesen = harfMatrisi
                .Where(h => h != null && h.AltBarem.HasValue && h.UstBarem.HasValue)
                .OrderBy(h => h.Sira)
                .FirstOrDefault(h => h.AltBarem.Value <= hamNot.Value && hamNot.Value <= h.UstBarem.Value);

            // 4) Eşleşme yoksa sessizce FF atanmaz, null dönülmez: bu bir yapılandırma
            //    hatasıdır ve görünür olmalıdır.
            if (eslesen == null)
                return SonucModel<HesaplamaSonucu>.HataSonuc(
                    $"[BR-25] Ham başarı notu {hamNot.Value} için harf notu aralığı bulunamadı. " +
                    "Harf notu barem tablosu eksik veya hatalı.");

            // 5) Bulunan kaydın alanlarını sonuca doldur.
            return SonucModel<HesaplamaSonucu>.BasariliSonuc(SonucOlustur(eslesen, hamNot));
        }

        // =====================================================================
        // METOT 3 — Bir dersin tüm onaylı öğrencileri için hesaplama
        // =====================================================================

        // db PARAMETRE OLARAK DIŞARIDAN ALINIR; içeride new DersSecimDBEntities() YAPILMAZ.
        // Referans desen: DersSecimServisi.KrediHesapla. Gerekçe: bu metot ileride bir
        // transaction bloğunun içinden çağrılacak; kendi bağlantısını açarsa transaction
        // dışında kalır.
        //
        // BU METOT HİÇBİR ŞEYE YAZMAZ. Sadece hesaplayıp döndürür.
        // Dönüş: SecimID -> HesaplamaSonucu sözlüğü.
        public SonucModel<Dictionary<int, HesaplamaSonucu>> DersIcinHesapla(int dersId, DersSecimDBEntities db)
        {
            if (db == null)
                return SonucModel<Dictionary<int, HesaplamaSonucu>>.HataSonuc(
                    "Hesaplama için veritabanı bağlamı verilmedi.");

            try
            {
                // 1) Dersin aktif değerlendirme bileşenleri (tek sorgu).
                var bilesenler = db.Sinavlar
                    .Where(s => s.DersID == dersId && s.AktifMi)
                    .OrderBy(s => s.SinavTipleri.Sira)
                    .Select(s => new
                    {
                        s.SinavID,
                        s.AgirlikYuzdesi,
                        SinavTipiAd = s.SinavTipleri.SinavTipiAd
                    })
                    .ToList();

                if (!bilesenler.Any())
                    return SonucModel<Dictionary<int, HesaplamaSonucu>>.HataSonuc(
                        "[BR-26] Bu ders için değerlendirme bileşenleri tanımlanmamış.");

                // 2) Ağırlık toplamı kontrolü — mühürleme öncesi son savunma hattı, atlanamaz.
                int agirlikToplami = bilesenler.Sum(b => (int)b.AgirlikYuzdesi);

                if (agirlikToplami != Sabitler.SINAV_AGIRLIK_TOPLAMI)
                    return SonucModel<Dictionary<int, HesaplamaSonucu>>.HataSonuc(
                        $"[BR-24] Sınav bileşenlerinin ağırlık toplamı 100 değil (%{agirlikToplami}). Hesaplama yapılamaz.");

                // 3) Onaylı ve aktif ders kayıtları (tek sorgu).
                byte onaylandi = (byte)SecimDurumu.Onaylandi;

                var secimIdler = db.DersSecimleri
                    .Where(ds => ds.DersID == dersId && ds.DurumID == onaylandi && ds.AktifMi == true)
                    .Select(ds => ds.SecimID)
                    .ToList();

                var sonuclar = new Dictionary<int, HesaplamaSonucu>();

                // Öğrenci yoksa bu bir hata değildir; boş sözlük döner.
                if (!secimIdler.Any())
                    return SonucModel<Dictionary<int, HesaplamaSonucu>>.BasariliSonuc(sonuclar);

                // 4) Tüm öğrencilerin TÜM notları TEK sorguda (N+1 tuzağı: döngü içinde sorgu yok).
                var notlar = db.Notlar
                    .Where(n => secimIdler.Contains(n.SecimID) && n.AktifMi)
                    .Select(n => new { n.SecimID, n.SinavID, n.Puan })
                    .ToList();

                var notHaritasi = new Dictionary<string, decimal?>();
                foreach (var n in notlar)
                    notHaritasi[NotAnahtari(n.SecimID, n.SinavID)] = n.Puan;

                // 5) Harf notu matrisi TEK KEZ çekilir (her öğrenci için değil).
                var harfMatrisi = db.HarfNotlari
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

                if (!harfMatrisi.Any())
                    return SonucModel<Dictionary<int, HesaplamaSonucu>>.HataSonuc(
                        "[BR-25] Aktif harf notu barem tanımı bulunamadı. Harf notu barem tablosu eksik veya hatalı.");

                // 6) Her öğrenci için Metot 1 + Metot 2.
                foreach (int secimId in secimIdler)
                {
                    var girdiler = new List<HamNotGirdisi>();
                    var eksikBilesenAdlari = new List<string>();

                    foreach (var bilesen in bilesenler)
                    {
                        decimal? puan;
                        if (!notHaritasi.TryGetValue(NotAnahtari(secimId, bilesen.SinavID), out puan))
                            puan = null;

                        if (!puan.HasValue)
                            eksikBilesenAdlari.Add(string.IsNullOrWhiteSpace(bilesen.SinavTipiAd)
                                ? "Bileşen #" + bilesen.SinavID
                                : bilesen.SinavTipiAd);

                        girdiler.Add(new HamNotGirdisi
                        {
                            SinavID = bilesen.SinavID,
                            AgirlikYuzdesi = bilesen.AgirlikYuzdesi,
                            Puan = puan
                        });
                    }

                    bool eksikPuanVar;
                    bool hicPuanYok;
                    decimal? hamNot = HamBasariNotuHesapla(girdiler, out eksikPuanVar, out hicPuanYok);

                    var atama = HarfNotuAta(hamNot, harfMatrisi, hicPuanYok);

                    // Barem hatası tek bir öğrencide bile çıksa bu bir yapılandırma hatasıdır;
                    // yarım bir sonuç kümesi döndürmek yerine tüm hesap durdurulur.
                    if (!atama.Basarili)
                        return SonucModel<Dictionary<int, HesaplamaSonucu>>.HataSonuc(atama.Mesaj);

                    var sonuc = atama.Veri;
                    sonuc.EksikPuanVar = eksikPuanVar;

                    if (eksikPuanVar)
                        sonuc.Aciklama = string.Join(", ", eksikBilesenAdlari) + " girilmemiş, 0 kabul edildi.";

                    sonuclar[secimId] = sonuc;
                }

                return SonucModel<Dictionary<int, HesaplamaSonucu>>.BasariliSonuc(sonuclar);
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"HarfNotuServisi.DersIcinHesapla(DersID={dersId}) hatası.", ex);
                return SonucModel<Dictionary<int, HesaplamaSonucu>>.HataSonuc(
                    "Not hesaplaması sırasında beklenmeyen bir hata oluştu.");
            }
        }

        // ---------------------------------------------------------------------
        // Yardımcılar
        // ---------------------------------------------------------------------

        // Matris kaydını sonuç modeline çevirir. Katsayı/barem burada da koda gömülmez.
        private static HesaplamaSonucu SonucOlustur(HarfNotuViewModel harf, decimal? hamNot)
        {
            return new HesaplamaSonucu
            {
                HamBasariNotu = hamNot,
                HarfNotuID = harf.HarfNotuID,
                Harf = harf.Harf,
                Katsayi = harf.Katsayi,
                GnoyaKatilir = harf.GnoyaKatilirMi,
                KosulluMu = harf.KosulluMu,
                Aciklama = string.Empty
            };
        }

        // (SecimID, SinavID) çiftinin bellek içi sözlük anahtarı — NotServisi ile aynı desen.
        private static string NotAnahtari(int secimId, int sinavId)
        {
            return secimId + "-" + sinavId;
        }
    }
}
