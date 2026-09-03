using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Models.ViewModels;

namespace OBSbbs.Services
{
    // FXB — Öğrencinin ders geçmişini (tekrar / alttan ders) çözen SAF servis.
    //
    // SAF SERVİS: veritabanına YAZMAZ, DenetimHelper çağırmaz, IslemCalistirici
    // kullanmaz, SaveChanges çağırmaz.
    // GEREKÇE: bu servis DersSecimServisi'nin transaction bloğu İÇİNDEN çağrılacak;
    // kendi transaction'ını açan veya yan etki üreten bir servis o blokta güvenli
    // değildir (retry baştan çalışır).
    //
    // DERS KİMLİĞİ DersKodu'DUR: aynı ders her dönem yeni bir DersID ile açılır
    // (UQ_Dersler_DersKodu_DonemID). Gruplama DersID ile yapılırsa hiçbir tekrar
    // tanınamaz.
    //
    // BAŞARI ÖLÇÜTÜ DersNotSonuclari.BasariliMi'DİR, harf notu DEĞİLDİR. Koşullu
    // geçme kararını (GNO >= baraj ise DC/DD başarılı) GnoServisi bu alana zaten
    // işlemiştir; harfe bakmak aynı kuralı ikinci kez ve tutarsız uygulamak olurdu.
    // BasariliMi == null "değerlendirilmemiş" demektir, "başarısız" DEĞİL.
    //
    // MÜHÜR ŞARTI: yalnızca IsSealed == true kayıtlar geçmiş sayılır.
    //
    // BU SERVİS HİÇBİR KOŞULDA EXCEPTION FIRLATMAZ. Ders seçim akışında fırlayan
    // bir exception öğrencinin ders seçmesini tamamen engeller; sorgu başarısız
    // olursa BOŞ ama GEÇERLİ bir geçmiş döner.
    public class DersGecmisiServisi
    {
        // =====================================================================
        // METOT 1 — Öğrencinin tüm mühürlü ders geçmişi (TEK sorgu)
        // =====================================================================

        // db DIŞARIDAN ALINIR (referans desen: DersSecimServisi.KrediHesapla,
        // GnoServisi.HesaplaVeKaydet). Burada new DersSecimDBEntities() YAPILMAZ:
        // çağıranın transaction'ı ve context'i kullanılır.
        public OgrenciDersGecmisi GetirGecmis(int ogrenciId, DersSecimDBEntities db)
        {
            var gecmis = new OgrenciDersGecmisi { OgrenciID = ogrenciId };

            // Bağlam verilmemişse bile boş geçerli nesne döner; çağıran akış kırılmaz.
            if (db == null)
            {
                LogHelper.Hata($"DersGecmisiServisi.GetirGecmis(OgrenciID={ogrenciId}) için veritabanı bağlamı verilmedi.");
                return gecmis;
            }

            try
            {
                // -------------------------------------------------------------
                // ADIM 1 — TÜM mühürlü sonuçlar TEK sorguda.
                // N+1 TUZAĞI: navigasyonlar Include ile getirilir; ders başına
                // ek sorgu ATILMAZ (bu metot ders seçim akışında çağrılacak).
                // Filtreler TranskriptServisi.MuhurluKayitlariGetir ile birebir aynıdır.
                // -------------------------------------------------------------
                var kayitlar = db.DersNotSonuclari
                    .Include(s => s.DersSecimleri.Dersler)
                    .Include(s => s.DersSecimleri.Donemler)
                    .Include(s => s.HarfNotlari)
                    .Where(s => s.IsSealed == true              // <- MÜHÜR ŞARTI
                                && s.AktifMi == true
                                && s.DersSecimleri.AktifMi == true
                                && s.DersSecimleri.OgrenciID == ogrenciId)
                    .ToList();

                // Navigasyonu eksik (veri bütünlüğü bozuk) veya ders kodu boş
                // satırlar geçmişe alınmaz; kimlik ölçütü DersKodu olduğu için
                // kodsuz satır sınıflandırılamaz.
                var gecerliKayitlar = kayitlar
                    .Where(s => s.DersSecimleri != null
                                && s.DersSecimleri.Dersler != null
                                && s.DersSecimleri.Donemler != null
                                && !string.IsNullOrWhiteSpace(s.DersSecimleri.Dersler.DersKodu))
                    .ToList();

                // Hiç not kaydı olmayan öğrenci NORMAL durumdur (yeni kayıt):
                // null DÖNÜLMEZ, exception FIRLATILMAZ.
                if (!gecerliKayitlar.Any())
                    return gecmis;

                // -------------------------------------------------------------
                // ADIM 2 — DersKodu bazında gruplama ve son deneme tespiti.
                //
                // "EN SON" ÖLÇÜTÜ: AkademikYil (Ordinal) -> DonemTipi -> DonemID.
                // GnoServisi.HesaplaVeKaydet ADIM 2 ve TranskriptServisi.
                // GuncelDenemeleriBul ile BİREBİR AYNIDIR. Ölçüt farklılaşırsa
                // transkript, GNO ve alttan ders listesi birbirini tutmaz.
                // DonemTipi artan sıra kronolojiktir (1=Güz, 2=Bahar, 3=Yaz);
                // DonemID yalnızca eşitlik bozucudur.
                // -------------------------------------------------------------
                foreach (var grup in gecerliKayitlar.GroupBy(
                             s => s.DersSecimleri.Dersler.DersKodu.Trim(),
                             StringComparer.OrdinalIgnoreCase))
                {
                    var sirali = grup
                        .OrderBy(s => s.DersSecimleri.Donemler.AkademikYil, StringComparer.Ordinal)
                        .ThenBy(s => s.DersSecimleri.Donemler.DonemTipi)
                        .ThenBy(s => s.DersSecimleri.DonemID)
                        .Select(s => KayitKur(s))
                        .ToList();

                    gecmis.TumKayitlar.AddRange(sirali);

                    var sonDeneme = sirali[sirali.Count - 1];

                    var durum = new DersDurumuViewModel
                    {
                        DersKodu = grup.Key,
                        DahaOnceAlindi = true,
                        DenemeSayisi = sirali.Count,
                        SonDeneme = sonDeneme,
                        SonHarf = string.IsNullOrEmpty(sonDeneme.Harf) ? "-" : sonDeneme.Harf,
                        // SADECE SON DENEME belirleyicidir: ilk denemede geçip not
                        // yükseltmede kalan öğrencinin durumu BAŞARISIZDIR.
                        BasariylaTamamlandi = sonDeneme.BasariliMi == true
                    };

                    durum.AlttanDersMi = durum.DahaOnceAlindi && !durum.BasariylaTamamlandi;
                    durum.DurumAciklama = AciklamaKur(durum);

                    // Aynı anahtar iki kez üretilemez (GroupBy garantisi); yine de
                    // körü körüne indeksleme yerine kontrollü ekleme yapılır.
                    if (!gecmis.DersKoduBazliDurum.ContainsKey(durum.DersKodu))
                        gecmis.DersKoduBazliDurum.Add(durum.DersKodu, durum);
                }

                // -------------------------------------------------------------
                // ADIM 3 — Özet listeler.
                // -------------------------------------------------------------
                foreach (var durum in gecmis.DersKoduBazliDurum.Values)
                {
                    if (durum.BasariylaTamamlandi)
                        gecmis.BasariliDersKodlari.Add(durum.DersKodu);
                    else if (durum.AlttanDersMi)
                        gecmis.AlttanDersKodlari.Add(durum.DersKodu);
                }

                gecmis.AlttanDersKodlari.Sort(StringComparer.Ordinal);
                gecmis.BasariliDersKodlari.Sort(StringComparer.Ordinal);

                // Ekranda okunabilir sıra: ders kodu, sonra kronoloji.
                gecmis.TumKayitlar = gecmis.TumKayitlar
                    .OrderBy(k => k.DersKodu, StringComparer.Ordinal)
                    .ThenBy(k => k.AkademikYil, StringComparer.Ordinal)
                    .ThenBy(k => k.DonemTipi)
                    .ThenBy(k => k.DonemID)
                    .ToList();

                return gecmis;
            }
            catch (Exception ex)
            {
                // Ders seçim akışını kırmamak için hata YUTULMAZ, LOGLANIR ve
                // BOŞ GEÇERLİ nesne dönülür. (Ham catch{} değildir.)
                LogHelper.Hata($"DersGecmisiServisi.GetirGecmis(OgrenciID={ogrenciId}) hatası. Boş geçmiş dönüldü.", ex);
                return new OgrenciDersGecmisi { OgrenciID = ogrenciId };
            }
        }

        // =====================================================================
        // METOT 2 — Tek ders kodunun durumu (SAF FONKSİYON, DB'ye GİTMEZ)
        // =====================================================================

        // Geçmiş BİR KEZ çekilir (Metot 1), sonra her ders için bu metot çağrılır.
        // Ders başına veritabanına gidilmesi bu ayrımla engellenir.
        public DersDurumuViewModel DersDurumu(OgrenciDersGecmisi gecmis, string dersKodu)
        {
            string anahtar = dersKodu == null ? string.Empty : dersKodu.Trim();

            // Kayıt yoksa "alınmamış" varsayılanı döner; null DÖNÜLMEZ.
            var varsayilan = new DersDurumuViewModel
            {
                DersKodu = anahtar,
                DahaOnceAlindi = false,
                BasariylaTamamlandi = false,
                DenemeSayisi = 0,
                SonDeneme = null,
                SonHarf = "-",
                AlttanDersMi = false,
                DurumAciklama = "Bu ders daha önce alınmamış."
            };

            if (gecmis == null || gecmis.DersKoduBazliDurum == null || anahtar.Length == 0)
                return varsayilan;

            DersDurumuViewModel durum;
            if (gecmis.DersKoduBazliDurum.TryGetValue(anahtar, out durum) && durum != null)
                return durum;

            return varsayilan;
        }

        // =====================================================================
        // METOT 3 — Ekranlar için: oturumdaki kullanıcının KENDİ geçmişi
        // =====================================================================

        // IDOR: OgrenciID dışarıdan ALINMAZ, KullaniciID'den türetilir
        // (TranskriptServisi'ndeki desenin aynısı). Salt okuma olduğu için kendi
        // using bloğunu açar; transaction gerektirmez.
        public SonucModel<OgrenciDersGecmisi> GetirGecmisKendi(int kullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogrenci = db.Ogrenciler.FirstOrDefault(o => o.KullaniciID == kullaniciId);

                    if (ogrenci == null)
                        return SonucModel<OgrenciDersGecmisi>.HataSonuc("Öğrenci kaydı bulunamadı.");

                    var gecmis = GetirGecmis(ogrenci.OgrenciID, db);

                    return SonucModel<OgrenciDersGecmisi>.BasariliSonuc(gecmis);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"DersGecmisiServisi.GetirGecmisKendi(KullaniciID={kullaniciId}) hatası.", ex);
                return SonucModel<OgrenciDersGecmisi>.HataSonuc("Ders geçmişi okunurken bir hata oluştu.");
            }
        }

        // =====================================================================
        // METOT 4 — Ekranlar için: yetki kontrolü ÇAĞIRANDA olan okuma
        // =====================================================================

        // 🔴 IDOR: OgrenciID doğrudan DIŞARIDAN kabul edilir, burada YETKİ
        // KONTROLÜ YOKTUR. Yalnızca çağıran taraf zaten bir yetki kontrolünden
        // geçmişse kullanılmalıdır (örn. TranskriptServisi.GetirTranskriptYetkili
        // [BR-31] sonrası, ya da OnayServisi.GetirOnayPaneli [BR-13] sonrası).
        // Aynı güven deseni: GnoServisi.GetirAkademikDurum(ogrenciId).
        public SonucModel<OgrenciDersGecmisi> GetirGecmisById(int ogrenciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var gecmis = GetirGecmis(ogrenciId, db);
                    return SonucModel<OgrenciDersGecmisi>.BasariliSonuc(gecmis);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"DersGecmisiServisi.GetirGecmisById(OgrenciID={ogrenciId}) hatası.", ex);
                return SonucModel<OgrenciDersGecmisi>.HataSonuc("Ders geçmişi okunurken bir hata oluştu.");
            }
        }

        // ---------------------------------------------------------------------
        // Yardımcılar
        // ---------------------------------------------------------------------

        // Entity -> gösterim kaydı. Katsayı önce mühürlenmiş sonucun kendi anlık
        // görüntüsünden okunur (barem matrisi sonradan değişse bile sabit kalmalı),
        // yoksa matristen alınır — TranskriptServisi.SatirKur ile aynı kabul.
        private static DersGecmisiKaydi KayitKur(DersNotSonuclari kayit)
        {
            var ders = kayit.DersSecimleri.Dersler;
            var donem = kayit.DersSecimleri.Donemler;
            var harf = kayit.HarfNotlari;

            return new DersGecmisiKaydi
            {
                DersKodu = ders.DersKodu.Trim(),
                DersAd = ders.DersAd,
                DersID = ders.DersID,
                DonemID = donem.DonemID,
                DonemAd = donem.DonemAd,
                AkademikYil = donem.AkademikYil,
                DonemTipi = donem.DonemTipi,
                Harf = harf != null && !string.IsNullOrEmpty(harf.Harf) ? harf.Harf : "-",
                Katsayi = kayit.Katsayi ?? (harf != null ? harf.Katsayi : null),
                BasariliMi = kayit.BasariliMi,
                Kredi = ders.Kredi,
                MuhurTarihi = kayit.MuhurTarihi
            };
        }

        // Türkçe tek satırlık özet. Harfe BAKARAK KARAR VERMEZ; sadece BasariliMi
        // ile belirlenmiş durumu kelimeye çevirir.
        private static string AciklamaKur(DersDurumuViewModel durum)
        {
            string harf = string.IsNullOrEmpty(durum.SonHarf) ? "-" : durum.SonHarf;
            string denemeMetni = durum.DenemeSayisi + " kez alındı";

            if (durum.BasariylaTamamlandi)
                return $"{denemeMetni}, son notu {harf} — başarıyla tamamlandı.";

            // BasariliMi == null: not mühürlenmiş ama başarı değerlendirmesi
            // (GNO / koşullu geçme) henüz işlenmemiş. Başarısız DEĞİLDİR, ancak
            // "tamamlandı" da sayılmaz.
            if (durum.SonDeneme != null && !durum.SonDeneme.BasariliMi.HasValue)
                return $"{denemeMetni}, son notu {harf} — başarı durumu henüz değerlendirilmedi.";

            return $"{denemeMetni}, son notu {harf} — alttan ders.";
        }
    }
}
