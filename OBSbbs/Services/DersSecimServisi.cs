using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;

namespace OBSbbs.Services
{
    public class DersSecimServisi
    {
        // FXB7.2 — Kredi limiti artık sabit değil, GNO kademesine göre hesaplanır.
        // Servis SAFTIR (yazmaz, kendi bağlantısını açmaz); transaction içinden çağrılabilir.
        private readonly KrediLimitiServisi _krediLimitiServisi = new KrediLimitiServisi();

        // FXB8.2 — Geçilmiş/alttan ders tespiti. Bu servis de SAFTIR (yazmaz, kendi
        // bağlantısını açmaz, denetim yazmaz); transaction içinden çağrılabilir.
        // Constructor imzası DEĞİŞTİRİLMEDİ: mevcut bağımlılık deseniyle aynı şekilde
        // alan olarak tutulur, böylece bu sınıfı new'leyen hiçbir çağıran etkilenmez.
        private readonly DersGecmisiServisi _dersGecmisiServisi = new DersGecmisiServisi();

        // 5.2.3: Kredi Hesaplama Kuralları (BR-06)
        public int KrediHesapla(int ogrenciId, int donemId, DersSecimDBEntities db)
        {
            byte bekliyor = (byte)SecimDurumu.Bekliyor;
            byte onaylandi = (byte)SecimDurumu.Onaylandi;

            int toplamKredi = db.DersSecimleri
                .Where(ds => ds.OgrenciID == ogrenciId && ds.DonemID == donemId && ds.AktifMi == true)
                .Where(ds => ds.DurumID == bekliyor || ds.DurumID == onaylandi)
                .Sum(ds => (int?)ds.Dersler.Kredi) ?? 0;

            return toplamKredi;
        }

        // FXB8.3 — "ALTTAN" rozetinin tooltip metni. Görüntülenen deneme numarası,
        // öğrencinin şu ana kadarki DenemeSayisi + 1'dir (bu seçim gerçekleşirse
        // olacak yeni deneme); DersGecmisiServisi'ndeki DenemeSayisi geçmiş
        // denemeleri sayar, henüz yapılmamış olanı SAYMAZ.
        private static string TekrarTooltipKur(DersDurumuViewModel durum)
        {
            if (!durum.AlttanDersMi) return null;

            string harf = string.IsNullOrEmpty(durum.SonHarf) ? "-" : durum.SonHarf;
            int yeniDenemeNo = durum.DenemeSayisi + 1;

            return $"Bu dersi daha önce aldınız ancak başarılı olamadınız. Son notunuz: {harf}. Bu {yeniDenemeNo}. denemeniz olacak.";
        }

        // 5.2.1 & Faz 9.2: TOCTOU Korumalı, Atomik Kontenjan Kilitlemeli ve Transaction Güvenli Ders Seçim Motoru
        public SonucModel DersSec(int ogrenciId, int dersId, int oturumdakiKullaniciId)
        {
            try
            {
                return IslemCalistirici.TransactionIle(db =>
                {
                    db.Database.ExecuteSqlCommand(
    "SELECT OgrenciID FROM dbo.Ogrenciler WITH (UPDLOCK, HOLDLOCK) WHERE OgrenciID = @p0",
    ogrenciId);
                    // 9.2.1 & K-1: Eşzamanlı Kredi/Çakışma atlatmasını önlemek için Öğrenci satırına UPDLOCK atılır.
                    db.Database.ExecuteSqlCommand(
                        "SELECT OgrenciID FROM dbo.Ogrenciler WITH (UPDLOCK, HOLDLOCK) WHERE OgrenciID = @p0",
                        ogrenciId);

                    // Adım 1: Oturum ve Kimlik Doğrulaması (IDOR - BR-13)
                    var ogr = db.Ogrenciler.Include(o => o.Kullanicilar).FirstOrDefault(o => o.OgrenciID == ogrenciId);
                    if (ogr == null || ogr.KullaniciID != oturumdakiKullaniciId)
                    {
                        DenetimHelper.YazBagimsiz(oturumdakiKullaniciId, IslemTipi.YetkisizErisim, "DersSecimleri",
                            $"[BR-13] IDOR denemesi: OgrenciID={ogrenciId} adına ders seçimi girişimi reddedildi (DersID={dersId}).");
                        return SonucModel.HataSonuc("[BR-13] Yetkisiz işlem: Yalnızca kendi adınıza ders seçimi yapabilirsiniz.");
                    }

                    // Adım 2: Aktif Dönem Kontrolü (BR-01)
                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                    if (aktifDonem == null)
                        return SonucModel.HataSonuc("[BR-01] Sistemde aktif bir akademik dönem bulunmamaktadır.");

                    // Adım 3: Seçim Penceresi ve Manuel Kilit Kontrolü (BR-02)
                    if (aktifDonem.SecimManuelKapali == true)
                        return SonucModel.HataSonuc("[BR-02] Ders seçim işlemleri geçici olarak durdurulmuştur.");

                    var simdi = DateTime.Now;
                    if (!aktifDonem.SecimBaslangicTarihi.HasValue || !aktifDonem.SecimBitisTarihi.HasValue ||
                        simdi < aktifDonem.SecimBaslangicTarihi.Value || simdi > aktifDonem.SecimBitisTarihi.Value)
                    {
                        return SonucModel.HataSonuc("[BR-02] Ders seçim süresi dışındasınız. Seçim penceresi kapalıdır.");
                    }

                    // Adım 4: Öğrenci Durumu ve Danışman Kontrolü (BR-03)
                    if (!ogr.AktifMi || ogr.Kullanicilar.AktifMi == false)
                        return SonucModel.HataSonuc("[BR-03] Öğrenci kaydınız pasif durumda.");
                    if (!ogr.DanismanID.HasValue || ogr.DanismanID <= 0)
                        return SonucModel.HataSonuc("[BR-03] Akademik danışmanınız atanmamış.");

                    // Adım 5: Ders Geçerliliği ve Bölüm Uyumu (BR-05)
                    var secilecekDers = db.Dersler.Include(d => d.DersSaatleri).FirstOrDefault(d => d.DersID == dersId);
                    if (secilecekDers == null || !secilecekDers.AktifMi)
                        return SonucModel.HataSonuc("[BR-05] Seçilmek istenen ders bulunamadı.");
                    if (secilecekDers.DonemID != aktifDonem.DonemID)
                        return SonucModel.HataSonuc("[BR-05] Bu ders aktif akademik döneme ait değildir.");
                    if (secilecekDers.BolumID != ogr.BolumID && !secilecekDers.OrtakMi)
                        return SonucModel.HataSonuc("[BR-05] Bu ders bölümünüze ait değildir.");

                    // Adım 6: Mükerrer Seçim Kontrolü (BR-04)
                    byte bekliyor = (byte)SecimDurumu.Bekliyor;
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;

                    bool dahaOnceSecilmis = db.DersSecimleri.Any(ds =>
                        ds.OgrenciID == ogrenciId &&
                        ds.DersID == dersId &&
                        ds.DonemID == aktifDonem.DonemID &&
                        ds.AktifMi == true &&
                        (ds.DurumID == bekliyor || ds.DurumID == onaylandi));

                    if (dahaOnceSecilmis)
                        return SonucModel.HataSonuc($"[BR-04] '{secilecekDers.DersKodu}' kodlu dersi bu dönem zaten seçtiniz.");

                    // Adım 7: Kredi Limiti Kontrolü (BR-06)
                    // FXB7.2: Limit kaynağı Ayarlar.MaksimumKredi (sabit) yerine öğrencinin
                    // GNO kademesinden gelen EtkinLimit'tir. Aynı db nesnesi geçirilir ki
                    // okuma transaction'ın ve UPDLOCK'un içinde kalsın.
                    int mevcutKredi = KrediHesapla(ogrenciId, aktifDonem.DonemID, db);
                    var krediLimiti = _krediLimitiServisi.GetirOgrenciLimiti(ogrenciId, db);
                    if (mevcutKredi + secilecekDers.Kredi > krediLimiti.EtkinLimit)
                    {
                        return SonucModel.HataSonuc(
                            $"[BR-06] Kredi limitiniz aşılıyor. Mevcut: {mevcutKredi} Kredi, eklenmek istenen: {secilecekDers.Kredi} Kredi, limitiniz: {krediLimiti.EtkinLimit} Kredi ({krediLimiti.KademeAd}). {krediLimiti.Aciklama}");
                    }

                    // Adım 8: Saat Çakışması Kontrolü (BR-07)
                    var seciliDersIdler = db.DersSecimleri
                        .Where(ds => ds.OgrenciID == ogrenciId && ds.DonemID == aktifDonem.DonemID && ds.AktifMi == true && (ds.DurumID == bekliyor || ds.DurumID == onaylandi))
                        .Select(ds => ds.DersID)
                        .ToList();

                    var mevcutDersSaatleri = db.DersSaatleri
                        .Include(ds => ds.Dersler)
                        .Where(ds => seciliDersIdler.Contains(ds.DersID))
                        .ToList();

                    var yeniDersSaatleri = secilecekDers.DersSaatleri.ToList();

                    foreach (var yeniSaat in yeniDersSaatleri)
                    {
                        foreach (var mevcutSaat in mevcutDersSaatleri)
                        {
                            if (SaatCakismaHelper.CakisiyorMu(mevcutSaat, yeniSaat))
                            {
                                string gunAdi = ((GunTipi)yeniSaat.Gun).ToString();
                                return SonucModel.HataSonuc(
                                    $"[BR-07] Saat Çakışması: '{secilecekDers.DersKodu}' dersi ile '{mevcutSaat.Dersler.DersKodu}' dersi {gunAdi} günü ({mevcutSaat.BaslangicSaati:hh\\:mm}-{mevcutSaat.BitisSaati:hh\\:mm}) çakışmaktadır.");
                            }
                        }
                    }

                    // Adım 9: Mükerrer GEÇİLMİŞ Ders Kontrolü (BR-32)
                    // Adım 6'daki [BR-04]'ten FARKLIDIR ve onun yerine GEÇMEZ:
                    //   [BR-04] aynı DersID  → "bu dersi BU DÖNEM zaten seçtin".
                    //   [BR-32] aynı DersKodu → "bu dersi GEÇMİŞ bir dönemde geçtin".
                    // Ders kimliği DersKodu'dur; aynı ders her dönem yeni DersID ile açılır.
                    // Aynı db nesnesi geçirilir (yeni bağlantı açılmaz) ki okuma
                    // transaction'ın ve Adım 0'daki UPDLOCK'un içinde kalsın.
                    // Not yükseltme senaryosu KAPSAM DIŞIDIR: geçilmiş ders yeniden alınamaz.
                    var dersGecmisi = _dersGecmisiServisi.GetirGecmis(ogrenciId, db);
                    var dersDurumu = _dersGecmisiServisi.DersDurumu(dersGecmisi, secilecekDers.DersKodu);

                    if (dersDurumu.BasariylaTamamlandi)
                    {
                        return SonucModel.HataSonuc(
                            $"[BR-32] '{secilecekDers.DersKodu}' dersini daha önce {dersDurumu.SonHarf} notuyla başarıyla tamamladınız. Bu ders yeniden seçilemez.");
                    }

                    // Adım 10: Tekrar (alttan ders) Bilgilendirmesi.
                    // HİÇBİR ŞEYİ REDDETMEZ — alttan ders seçimi serbesttir.
                    // Bilgi yalnızca aşağıdaki MEVCUT DenetimHelper.Yaz çağrılarının
                    // açıklama metnine eklenir; YENİ bir denetim çağrısı EKLENMEZ
                    // (transaction retry'ında mükerrer log kaydı üretirdi).
                    string tekrarNotu = string.Empty;
                    if (dersDurumu.AlttanDersMi)
                    {
                        tekrarNotu = $" (Tekrar: {dersDurumu.DenemeSayisi}. deneme, önceki not: {dersDurumu.SonHarf})";
                    }

                    // 9.2.2 & 9.2.3: ATOMİK KONTENJAN ARTIŞI (Row-Level Lock)
                    // DoluKontenjan < Kontenjan şartı sağlandığı anda 1 artırılır; yer yoksa 0 satır etkilenir.
                    int etkilenen = db.Database.ExecuteSqlCommand(
                        "UPDATE dbo.Dersler SET DoluKontenjan = DoluKontenjan + 1 WHERE DersID = @p0 AND DoluKontenjan < Kontenjan",
                        dersId);

                    if (etkilenen == 0)
                    {
                        return SonucModel.HataSonuc("[BR-08] Bu dersin kontenjanı az önce doldu. Lütfen başka bir ders seçin.");
                    }

                    // 9.2.4: Seçim Kaydını Oluşturma veya Reddedilmiş Kaydı Sıfırlama
                    var mevcutSecim = db.DersSecimleri.FirstOrDefault(ds =>
                        ds.OgrenciID == ogrenciId &&
                        ds.DersID == dersId &&
                        ds.DonemID == aktifDonem.DonemID &&
                        ds.AktifMi == true);

                    if (mevcutSecim != null)
                    {
                        if (mevcutSecim.DurumID == (byte)SecimDurumu.Bekliyor || mevcutSecim.DurumID == (byte)SecimDurumu.Onaylandi)
                        {
                            return SonucModel.HataSonuc("[BR-06] Bu ders zaten seçim listenizde bulunmaktadır.");
                        }

                        // Eğer daha önce REDDEDİLMİŞ ise kaydı tekrar 'Bekliyor' durumuna al
                        if (mevcutSecim.DurumID == (byte)SecimDurumu.Reddedildi)
                        {
                            mevcutSecim.DurumID = (byte)SecimDurumu.Bekliyor;
                            mevcutSecim.SecimTarihi = DateTime.Now;
                            mevcutSecim.RedNedeni = null;
                            mevcutSecim.OnaylayanKullaniciID = null;
                            mevcutSecim.OnayTarihi = null;

                            db.SaveChanges();

                            DenetimHelper.Yaz(db, oturumdakiKullaniciId, IslemTipi.DersSecimi, "DersSecimleri", mevcutSecim.SecimID, $"Öğrenci '{secilecekDers.DersKodu}' dersini tekrar seçti (Red durumu sıfırlandı).{tekrarNotu}");
                            return SonucModel.BasariliSonuc($"'{secilecekDers.DersKodu} - {secilecekDers.DersAd}' dersi başarıyla seçildi.");
                        }
                    }

                    // Hiç kaydı yoksa yeni seçim satırı ekle
                    var yeniSecim = new DersSecimleri
                    {
                        OgrenciID = ogrenciId,
                        DersID = dersId,
                        DonemID = aktifDonem.DonemID,
                        SecimTarihi = DateTime.Now,
                        DurumID = (byte)SecimDurumu.Bekliyor,
                        AktifMi = true
                    };

                    db.DersSecimleri.Add(yeniSecim);
                    db.SaveChanges();

                    DenetimHelper.Yaz(db, oturumdakiKullaniciId, IslemTipi.DersSecimi, "DersSecimleri", yeniSecim.SecimID, $"Öğrenci '{secilecekDers.DersKodu}' dersini seçti.{tekrarNotu}");
                    return SonucModel.BasariliSonuc($"'{secilecekDers.DersKodu} - {secilecekDers.DersAd}' dersi başarıyla seçildi.");
                });
            }
            catch (DbUpdateException ex)
            {
                // 9.2.6: SQL Server Çift Kayıt (Unique Index) İhlali (2601 / 2627)
                var sqlEx = ex.GetBaseException() as SqlException;
                if (sqlEx != null && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
                {
                    return SonucModel.HataSonuc("Bu dersi zaten seçtiniz!");
                }

                LogHelper.Hata($"DersSecimServisi.DersSec(OgrenciID={ogrenciId}, DersID={dersId}) DB kural ihlali.", ex);
                return SonucModel.HataSonuc("İşlem sırasında bir veritabanı kuralı ihlal edildi.");
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"DersSecimServisi.DersSec(OgrenciID={ogrenciId}, DersID={dersId}) hatası.", ex);
                return SonucModel.HataSonuc("Ders seçimi işlemi sırasında beklenmeyen bir hata oluştu.");
            }
        }

        // 5.3.1 & 5.3.3: Seçilebilir Dersler Listesini Hazırlama
        public SonucModel<DersSecimViewModel> GetirSecilebilirDersler(int ogrenciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogr = db.Ogrenciler.FirstOrDefault(o => o.OgrenciID == ogrenciId);
                    if (ogr == null) return SonucModel<DersSecimViewModel>.HataSonuc("Öğrenci bulunamadı.");

                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                    if (aktifDonem == null) return SonucModel<DersSecimViewModel>.HataSonuc("Aktif dönem bulunmuyor.");

                    // FXB7.3: Ekranda gösterilecek limit artık öğrencinin GNO kademesine göre
                    // hesaplanan EtkinLimit'tir (aynı kaynak, DersSec Adım 7'de kullanılan).
                    var krediLimiti = _krediLimitiServisi.GetirOgrenciLimiti(ogrenciId, db);

                    var model = new DersSecimViewModel
                    {
                        DonemBilgisi = aktifDonem.DonemAd,
                        MevcutToplamKredi = KrediHesapla(ogrenciId, aktifDonem.DonemID, db),
                        EtkinLimit = krediLimiti.EtkinLimit,
                        KrediLimiti = krediLimiti
                    };

                    // 5.3.8: Seçim Penceresi Kontrolü
                    var simdi = DateTime.Now;
                    if (aktifDonem.SecimManuelKapali == true)
                    {
                        model.SecimAcikMi = false;
                        model.KapanmaMesaji = "Seçim işlemleri yönetim tarafından geçici olarak durdurulmuştur.";
                    }
                    else if (aktifDonem.SecimBaslangicTarihi.HasValue && simdi < aktifDonem.SecimBaslangicTarihi.Value)
                    {
                        model.SecimAcikMi = false;
                        model.KapanmaMesaji = "Ders seçim dönemi henüz başlamamıştır.";
                    }
                    else if (aktifDonem.SecimBitisTarihi.HasValue && simdi > aktifDonem.SecimBitisTarihi.Value)
                    {
                        model.SecimAcikMi = false;
                        model.KapanmaMesaji = "Ders seçim süresi sona ermiştir.";
                    }
                    else
                    {
                        model.SecimAcikMi = true;
                    }

                    // Öğrencinin ZATEN seçtiği (Bekliyor veya Onaylandı) derslerin ID'leri
                    byte bekliyor = (byte)SecimDurumu.Bekliyor;
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;

                    var seciliDersIdler = db.DersSecimleri
                        .Where(ds => ds.OgrenciID == ogrenciId && ds.DonemID == aktifDonem.DonemID && ds.AktifMi == true)
                        .Where(ds => ds.DurumID == bekliyor || ds.DurumID == onaylandi)
                        .Select(ds => ds.DersID)
                        .ToList();

                    // 5.3.3: Listeleme Filtresi
                    var dersler = db.Dersler
                        .Include(d => d.Ogretmenler.Kullanicilar)
                        .Include(d => d.DersSaatleri)
                        .Where(d => d.DonemID == aktifDonem.DonemID && d.AktifMi == true && (d.BolumID == ogr.BolumID || d.OrtakMi == true))
                        .OrderBy(d => d.Sinif).ThenBy(d => d.DersKodu)
                        .ToList();

                    // FXB8.3 — Öğrencinin ders geçmişi TEK KEZ çekilir (ders başına DEĞİL),
                    // sonra her ders için saf DersDurumu() ile bellek içinde sorgulanır.
                    var dersGecmisi = _dersGecmisiServisi.GetirGecmis(ogrenciId, db);

                    foreach (var ders in dersler)
                    {
                        // [BR-32] ile tutarlı: daha önce başarıyla tamamlanmış ders LİSTEYE
                        // HİÇ EKLENMEZ (öğrenciyi tıklayıp sunucudan hata almaya zorlamamak
                        // için). Sunucu tarafı DersSec Adım 9 son savunma hattı olarak kalır.
                        var dersDurumu = _dersGecmisiServisi.DersDurumu(dersGecmisi, ders.DersKodu);
                        if (dersDurumu.BasariylaTamamlandi)
                            continue;

                        var saatlerListesi = new List<string>();
                        foreach (var saat in ders.DersSaatleri.OrderBy(s => s.Gun).ThenBy(s => s.BaslangicSaati))
                        {
                            string gunAd = ((GunTipi)saat.Gun).ToString();
                            saatlerListesi.Add($"{gunAd} {saat.BaslangicSaati:hh\\:mm}-{saat.BitisSaati:hh\\:mm}");
                        }

                        model.SecilebilirDersler.Add(new SecilebilirDersViewModel
                        {
                            DersID = ders.DersID,
                            DersKodu = ders.DersKodu,
                            DersAd = ders.DersAd,
                            OgretmenAd = ders.Ogretmenler != null ? $"{ders.Ogretmenler.Unvan} {ders.Ogretmenler.Kullanicilar.Ad} {ders.Ogretmenler.Kullanicilar.Soyad}" : "Atanmamış",
                            Kredi = ders.Kredi,
                            Kontenjan = ders.Kontenjan,
                            DoluKontenjan = ders.DoluKontenjan,
                            GunSaatBilgisi = saatlerListesi.Any() ? string.Join(", ", saatlerListesi) : "Saat Tanımsız",
                            ZatenSecildiMi = seciliDersIdler.Contains(ders.DersID),
                            AlttanDersMi = dersDurumu.AlttanDersMi,
                            DenemeSayisi = dersDurumu.DenemeSayisi,
                            OncekiHarf = dersDurumu.SonHarf,
                            TekrarAciklama = TekrarTooltipKur(dersDurumu)
                        });
                    }

                    // Alttan dersler listenin BAŞINA alınır. OrderByDescending KARARLI
                    // (stable) sıralamadır: eşit AlttanDersMi değerine sahip satırlar
                    // arasında yukarıdaki Sinif/DersKodu sırası KORUNUR.
                    model.SecilebilirDersler = model.SecilebilirDersler
                        .OrderByDescending(d => d.AlttanDersMi)
                        .ToList();

                    return SonucModel<DersSecimViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"DersSecimServisi.GetirSecilebilirDersler(OgrenciID={ogrenciId}) hatası.", ex);
                return SonucModel<DersSecimViewModel>.HataSonuc("Ders listesi yüklenirken sistem hatası oluştu.");
            }
        }

        // 5.4.1 - 5.4.4: Öğrencinin Seçtiği Dersleri Listeleme Motoru
        public SonucModel<SecilenDerslerViewModel> GetirSecilenDersler(int ogrenciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                    if (aktifDonem == null) return SonucModel<SecilenDerslerViewModel>.HataSonuc("Aktif dönem bulunmuyor.");

                    // FXB7.5: Sec.cshtml'de (FXB7.3) kullanılan aynı kaynak/alan — sabit
                    // Ayarlar.MaksimumKredi değil, öğrencinin GNO kademesine göre EtkinLimit.
                    var model = new SecilenDerslerViewModel
                    {
                        DonemBilgisi = aktifDonem.DonemAd,
                        ToplamKredi = KrediHesapla(ogrenciId, aktifDonem.DonemID, db),
                        EtkinLimit = _krediLimitiServisi.GetirOgrenciLimiti(ogrenciId, db).EtkinLimit
                    };

                    var simdi = DateTime.Now;
                    model.SecimAcikMi = !(aktifDonem.SecimManuelKapali == true ||
                                          (aktifDonem.SecimBaslangicTarihi.HasValue && simdi < aktifDonem.SecimBaslangicTarihi.Value) ||
                                          (aktifDonem.SecimBitisTarihi.HasValue && simdi > aktifDonem.SecimBitisTarihi.Value));

                    var secimler = db.DersSecimleri
                        .Include(ds => ds.Dersler.Ogretmenler.Kullanicilar)
                        .Include(ds => ds.Dersler.DersSaatleri)
                        .Where(ds => ds.OgrenciID == ogrenciId && ds.DonemID == aktifDonem.DonemID && ds.AktifMi == true)
                        .OrderByDescending(ds => ds.SecimTarihi)
                        .ToList();

                    byte bekliyor = (byte)SecimDurumu.Bekliyor;
                    byte onaylandi = (byte)SecimDurumu.Onaylandi;

                    // FXB8.3 — Sec.cshtml ile aynı desen: geçmiş TEK KEZ çekilir, ders
                    // başına sorgu atılmaz. Burada mühürlü geçmiş sadece BİLGİLENDİRME
                    // rozeti içindir; bu dönemki seçimin durumunu (Bekliyor/Onaylandı/
                    // Reddedildi) hiçbir şekilde ETKİLEMEZ.
                    var dersGecmisi = _dersGecmisiServisi.GetirGecmis(ogrenciId, db);

                    foreach (var secim in secimler)
                    {
                        var saatler = new List<string>();
                        foreach (var saat in secim.Dersler.DersSaatleri.OrderBy(s => s.Gun).ThenBy(s => s.BaslangicSaati))
                        {
                            string gunAd = ((GunTipi)saat.Gun).ToString();
                            saatler.Add($"{gunAd} {saat.BaslangicSaati:hh\\:mm}-{saat.BitisSaati:hh\\:mm}");
                        }

                        var dersDurumu = _dersGecmisiServisi.DersDurumu(dersGecmisi, secim.Dersler.DersKodu);

                        model.Dersler.Add(new SecilenDersDetayViewModel
                        {
                            SecimID = secim.SecimID,
                            DersKodu = secim.Dersler.DersKodu,
                            DersAd = secim.Dersler.DersAd,
                            OgretmenAd = secim.Dersler.Ogretmenler != null ? $"{secim.Dersler.Ogretmenler.Unvan} {secim.Dersler.Ogretmenler.Kullanicilar.Ad} {secim.Dersler.Ogretmenler.Kullanicilar.Soyad}" : "Atanmamış",
                            Kredi = secim.Dersler.Kredi,
                            GunSaatBilgisi = saatler.Any() ? string.Join(", ", saatler) : "Saat Tanımsız",
                            SecimTarihi = secim.SecimTarihi,
                            DurumID = secim.DurumID,
                            DurumMetni = ((SecimDurumu)secim.DurumID).ToAciklama(),
                            RedNedeni = secim.RedNedeni,
                            BirakilabilirMi = model.SecimAcikMi && secim.DurumID == bekliyor,
                            AlttanDersMi = dersDurumu.AlttanDersMi,
                            OncekiHarf = dersDurumu.SonHarf,
                            TekrarAciklama = TekrarTooltipKur(dersDurumu)
                        });
                    }

                    model.ToplamDersSayisi = secimler.Count(s => s.DurumID == bekliyor || s.DurumID == onaylandi);

                    return SonucModel<SecilenDerslerViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"DersSecimServisi.GetirSecilenDersler(OgrenciID={ogrenciId}) hatası.", ex);
                return SonucModel<SecilenDerslerViewModel>.HataSonuc("Seçilen dersler yüklenirken sistem hatası oluştu.");
            }
        }

        // 5.4.5 & Faz 9.2.7: Ders Bırakma İşlemi - BR-09 & Atomik Kontenjan İadesi
        public SonucModel DersBirak(int secimId, int ogrenciId, int kullaniciId)
        {
            try
            {
                return IslemCalistirici.TransactionIle(db =>
                {
                    var secim = db.DersSecimleri
                        .Include(ds => ds.Dersler)
                        .FirstOrDefault(ds => ds.SecimID == secimId && ds.AktifMi == true);

                    if (secim == null)
                        return SonucModel.HataSonuc("Ders seçimi bulunamadı veya daha önce iptal edilmiş.");
                    if (secim.OgrenciID != ogrenciId)
                    {
                        DenetimHelper.YazBagimsiz(kullaniciId, IslemTipi.YetkisizErisim, "DersSecimleri", secimId,
                            $"[BR-13] IDOR denemesi: Başkasına ait SecimID={secimId} bırakılmaya çalışıldı.");
                        return SonucModel.HataSonuc("[BR-13] Yetkisiz işlem: Sadece kendi seçtiğiniz dersleri bırakabilirsiniz.");
                    }

                    // BR-09 Kuralı: Sadece "Bekliyor" durumundaki dersler bırakılabilir.
                    if (secim.DurumID != (byte)SecimDurumu.Bekliyor)
                    {
                        return SonucModel.HataSonuc("[BR-09] Yalnızca 'Bekliyor' durumundaki dersleri bırakabilirsiniz. Onaylanmış veya reddedilmiş dersler silinemez.");
                    }

                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                    var simdi = DateTime.Now;

                    if (aktifDonem == null || aktifDonem.SecimManuelKapali == true ||
                       (aktifDonem.SecimBaslangicTarihi.HasValue && simdi < aktifDonem.SecimBaslangicTarihi.Value) ||
                       (aktifDonem.SecimBitisTarihi.HasValue && simdi > aktifDonem.SecimBitisTarihi.Value))
                    {
                        return SonucModel.HataSonuc("[BR-09] Ders seçim işlemleri kapalı olduğu için ders bırakamazsınız.");
                    }

                    int birakilanDersId = secim.DersID;
                    string birakilanDersKodu = secim.Dersler.DersKodu;

                    // 1. Soft Delete
                    secim.AktifMi = false;
                    secim.BirakmaTarihi = DateTime.Now;
                    secim.BirakanKullaniciID = kullaniciId;

                    db.SaveChanges();

                    // 2. Faz 9.2.7: Atomik Kontenjan İadesi (DoluKontenjan > 0 kuralı ile eksiye düşme engellenir)
                    db.Database.ExecuteSqlCommand(
                        "UPDATE dbo.Dersler SET DoluKontenjan = DoluKontenjan - 1 WHERE DersID = @p0 AND DoluKontenjan > 0",
                        birakilanDersId);

                    // 3. Denetim Logu
                    DenetimHelper.Yaz(
                        db,
                        kullaniciId,
                        IslemTipi.SecimBirakma,  // <-- Doğu işlem tipi ile güncellendi
                        "DersSecimleri",
                        secim.SecimID,
                        $"Öğrenci '{birakilanDersKodu}' kodlu ders seçimini iptal etti. Kontenjan iade edildi.");

                    return SonucModel.BasariliSonuc($"'{birakilanDersKodu}' kodlu ders başarıyla bırakıldı.");
                });
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"DersSecimServisi.DersBirak(SecimID={secimId}) hatası.", ex);
                return SonucModel.HataSonuc("Ders iptali sırasında sistemsel bir hata oluştu.");
            }
        }
    }
}