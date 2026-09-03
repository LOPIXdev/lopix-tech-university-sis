using System;
using System.Linq;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;

namespace OBSbbs.Services
{
    // FXB7 — GNO'ya göre kredi limiti kademesi hesaplayan SAF servis.
    //
    // SORUMLULUK SINIRI:
    //   - Veritabanına YAZMAZ. DenetimHelper çağırmaz. IslemCalistirici kullanmaz.
    //   - Kendi bağlantısını yalnızca ekranlar için olan Metot 3'te açar.
    //   GEREKÇE: bu servis DersSecimServisi'nin transaction bloğunun İÇİNDEN
    //   çağrılacaktır; yan etkisi olmamalı ve ikinci bir bağlantı açmamalıdır.
    //
    // Ayarlar.MaksimumKredi DEVRE DIŞI BIRAKILMAMIŞTIR: dört kademenin de TABANIDIR.
    // YAZA bu ayarı çalışma zamanında değiştirdiğinde tek hamlede dört kademe kayar.
    public class KrediLimitiServisi
    {
        // =====================================================================
        // METOT 1 — SAF FONKSİYON. Veritabanına hiç gitmez, sadece aritmetik.
        // Tek başına test edilebilir olması KASITLIDIR.
        // =====================================================================

        // Sınır davranışı: gno == 2.00 NORMAL, gno == 3.00 ÜSTÜN BAŞARI.
        // Karşılaştırmalar bu yüzden < ve >= ile yazılmıştır.
        // Tüm aritmetik decimal üzerindedir; double KULLANILMAZ.
        public KrediLimitiViewModel Hesapla(decimal? gno)
        {
            var model = new KrediLimitiViewModel
            {
                Gno = gno,
                // TabanLimit her zaman ham ayar değeridir; kademe onu kaydırır, ezmez.
                TabanLimit = Ayarlar.MaksimumKredi
            };

            if (!gno.HasValue)
            {
                model.Kademe = KrediKademesi.YeniKayit;
                model.KademeAd = "Yeni Kayıt";
                model.Duzeltme = 0;
                model.GnoBazliMi = false;
                model.Aciklama = "İlk dönem öğrencisi olduğunuz için standart kredi limiti uygulanmaktadır.";
            }
            else
            {
                model.GnoBazliMi = true;

                if (gno.Value < Sabitler.SINAMALI_GNO_BARAJI)
                {
                    // Kısıt miktarı YAZA ile çalışma zamanında değişebilir; tek okuma yapılıp
                    // hem Duzeltme'de hem açıklama metninde AYNI değer kullanılır.
                    int kisit = Ayarlar.KrediKisitSinamali;

                    model.Kademe = KrediKademesi.Sinamali;
                    model.KademeAd = "Sınamalı";
                    model.Duzeltme = -kisit;
                    model.Aciklama =
                        $"Genel not ortalamanız {Sabitler.SINAMALI_GNO_BARAJI:0.00}'ın altında olduğu için kredi " +
                        $"limitiniz {kisit} kredi düşürülmüştür. " +
                        "Ortalamanızı yükselterek standart limite dönebilirsiniz.";
                }
                else if (gno.Value >= Sabitler.USTUN_BASARI_GNO_BARAJI)
                {
                    int bonus = Ayarlar.KrediBonusUstun;

                    model.Kademe = KrediKademesi.UstunBasari;
                    model.KademeAd = "Üstün Başarı";
                    model.Duzeltme = bonus;
                    model.Aciklama =
                        $"Üstün başarı gösterdiğiniz için kredi limitiniz {bonus} kredi artırılmıştır.";
                }
                else
                {
                    model.Kademe = KrediKademesi.Normal;
                    model.KademeAd = "Normal";
                    model.Duzeltme = 0;
                    model.Aciklama = "Standart kredi limiti uygulanmaktadır.";
                }
            }

            // ALT SINIR KORUMASI (ZORUNLU): düzeltme sonrası limit KREDI_LIMITI_TABAN'ın
            // altına inemez, aksi halde sınamalı öğrenci hiç ders alamaz hale gelebilir.
            model.EtkinLimit = Math.Max(model.TabanLimit + model.Duzeltme, Sabitler.KREDI_LIMITI_TABAN);

            return model;
        }

        // =====================================================================
        // METOT 2 — Öğrencinin kayıtlı GNO'sunu okur ve Metot 1'e devreder.
        // =====================================================================

        // db DIŞARIDAN ALINIR (referans desen: DersSecimServisi.KrediHesapla).
        // İçeride new DersSecimDBEntities() YAPILMAZ.
        //
        // GNO BURADA HESAPLANMAZ, OgrenciDonemOzetleri'nden OKUNUR. Hesaplamak
        // her ders seçiminde tüm transkripti taramak anlamına gelirdi.
        //
        // BU METOT HİÇBİR KOŞULDA EXCEPTION FIRLATMAZ: ders seçim akışının içinde
        // çalışır ve buradan sızan bir hata öğrencinin ders seçmesini tümden
        // engellerdi. Sorgu başarısız olursa güvenli varsayılan olan yeni kayıt
        // kademesine (standart limit) düşülür.
        public KrediLimitiViewModel GetirOgrenciLimiti(int ogrenciId, DersSecimDBEntities db)
        {
            decimal? gno = null;

            if (db != null)
            {
                try
                {
                    // Sıralama ölçütü GnoServisi ile BİREBİR aynıdır:
                    // AkademikYil (Ordinal) -> DonemTipi -> DonemID.
                    // AkademikYil string olduğu ve StringComparer.Ordinal SQL'e
                    // çevrilemediği için sıralama bellek içinde yapılır; bir öğrencinin
                    // dönem sayısı küçük olduğundan bu maliyet ihmal edilebilir.
                    var satirlar = db.OgrenciDonemOzetleri
                        .Where(o => o.OgrenciID == ogrenciId && o.AktifMi)
                        .Select(o => new
                        {
                            o.DonemID,
                            o.Donemler.AkademikYil,
                            o.Donemler.DonemTipi,
                            o.Gno
                        })
                        .ToList();

                    if (satirlar.Count > 0)
                    {
                        var sonDonem = satirlar
                            .OrderBy(o => o.AkademikYil, StringComparer.Ordinal)
                            .ThenBy(o => o.DonemTipi)
                            .ThenBy(o => o.DonemID)
                            .Last();

                        gno = sonDonem.Gno;
                    }
                }
                catch (Exception ex)
                {
                    // Sessizce yutulmuyor (loglanıyor), ancak çağırana fırlatılmıyor.
                    LogHelper.Uyari(
                        $"[KrediLimitiServisi] OgrenciID={ogrenciId} için GNO okunamadı, standart limite düşülüyor: {ex.Message}");
                    gno = null;
                }
            }

            // Kayıt yok, Gno null veya sorgu hatası → yeni kayıt kademesi (standart limit).
            var model = Hesapla(gno);
            model.OgrenciID = ogrenciId;
            return model;
        }

        // =====================================================================
        // METOT 3 — Ekranlar için. Kendi using bloğunu açar.
        // =====================================================================

        // OgrenciID DIŞARIDAN ALINMAZ (IDOR riski): oturumdaki KullaniciID'den türetilir.
        public SonucModel<KrediLimitiViewModel> GetirOgrenciLimitiKendi(int kullaniciId)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var ogrenci = db.Ogrenciler.FirstOrDefault(o => o.KullaniciID == kullaniciId);
                    if (ogrenci == null)
                        return SonucModel<KrediLimitiViewModel>.HataSonuc("Oturumunuza ait bir öğrenci kaydı bulunamadı.");

                    var model = GetirOgrenciLimiti(ogrenci.OgrenciID, db);
                    return SonucModel<KrediLimitiViewModel>.BasariliSonuc(model);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"KrediLimitiServisi.GetirOgrenciLimitiKendi(KullaniciID={kullaniciId}) hatası.", ex);
                return SonucModel<KrediLimitiViewModel>.HataSonuc("Kredi limiti bilgisi okunurken bir hata oluştu.");
            }
        }
    }
}
