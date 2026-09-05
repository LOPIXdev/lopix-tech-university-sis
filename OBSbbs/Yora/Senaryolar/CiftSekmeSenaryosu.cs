using System;
using System.Collections.Generic;
using System.Linq;
using OBSbbs.Helpers;
using OBSbbs.Yora.Models;
using OBSbbs.Yora.Services;

namespace OBSbbs.Yora.Senaryolar
{
    /// <summary>
    /// SENARYO 3 — "Cift Sekme / Mukerrer Secim" (Faz 5.5 / BR-04).
    ///
    /// <para>
    /// <b>Ne kanitliyor:</b> AYNI ogrenci, AYNI ders icin iki istegi ayni anda
    /// gonderse bile golgede TEK aktif secim satiri olusur. Savunma iki
    /// katmanlidir: (1) zincirin Adim 0'indaki UPDLOCK/HOLDLOCK ayni ogrenci
    /// satiri icin istekleri siraya sokar, boylece ikinci istek Adim 6'da
    /// birincinin kaydini gorur ve [BR-04] alir; (2) kilit bir sekilde
    /// asilirsa son savunma hatti filtreli essiz indekstir
    /// (UX_YoraSimSecimleri_Aktif) — o da [BR-04] uretir ve transaction geri
    /// alindigi icin atomik kontenjan artisi iade edilir.
    /// </para>
    /// <para>
    /// <b>Hangi olcumu raporluyor:</b> (a) iki istegin salinma ani arasindaki
    /// gercek fark, (b) hangi savunma katmaninin devreye girdigi (zincir Adim 6
    /// mi, essiz indeks mi), (c) yaris sonrasi (Kosu, Ogrenci, Ders) icin
    /// SAYILAN aktif satir sayisi.
    /// </para>
    /// <para>
    /// <b>Kontenjan neden bol birakiliyor:</b> reddin sebebi kontenjan OLMASIN
    /// diye. Kontenjan 1 birakilsaydi iki istek atomik sinirda yarisir, ikincisi
    /// [BR-08] alabilir ve mukerrer kurali hic sinanmamis olurdu. Payin 2 degil
    /// 4 olmasi, ayni saniyede arka plandaki kör yukun ayni dersi secme
    /// ihtimaline karsidir. Bu bir sahne hazirligidir, sonucun kendisi degildir.
    /// </para>
    /// </summary>
    public sealed class CiftSekmeSenaryosu : YoraSenaryoTemeli
    {
        /// <summary>Cift sekme daima 2 istektir; bu sayi bir yapilandirma degeri DEGILDIR.</summary>
        private const int SekmeSayisi = 2;

        /// <summary>Uygun ders ararken taranacak EN FAZLA aday ders.</summary>
        private const int AdayDersTaramaSiniri = 40;

        /// <summary>Kontenjan sahnesi: 4 bos koltuk — reddin sebebi kontenjan olmasin.</summary>
        private const int SahneKontenjan = 4;

        /// <summary>Essiz indeks ihlalinin YoraSimSecimServisi'ndeki mesaj imzasi.</summary>
        private const string EssizIndeksImzasi = "essiz indeks";

        public override string Kod
        {
            get { return "CIFT_SEKME"; }
        }

        public override string Ad
        {
            get { return "Çift Sekme / Tekrarlanan Seçim"; }
        }

        public override string Aciklama
        {
            get
            {
                return "Aynı öğrencinin iki sekmeden aynı anda gönderdiği isteklerden yalnızca birinin " +
                       "kayıt oluşturduğunu, diğerinin [BR-04] ile reddedildiğini kanıtlar.";
            }
        }

        public override int TahminiSureSn
        {
            get { return 8; }
        }

        protected override YoraSenaryoSonucu Calistir(YoraSenaryoBaglami baglam)
        {
            var bulgular = new List<string>();
            Guid kosuId = baglam.KosuID;

            // -----------------------------------------------------------------
            // 1) Dersi henuz secmemis TEK bir aday ogrenci bul
            // -----------------------------------------------------------------
            GolgeDers ders = null;
            GolgeOgrenci ogrenci = null;
            int taranan = 0;

            foreach (int dersId in baglam.GolgeDersIdleri)
            {
                if (baglam.IptalJetonu.IsCancellationRequested)
                {
                    return Basarisiz("Koşu iptal edildiği için senaryo yarım kaldı.", bulgular);
                }

                if (taranan >= AdayDersTaramaSiniri)
                {
                    break;
                }

                if (DersRezerveMi(kosuId, dersId))
                {
                    continue;
                }

                taranan++;

                GolgeDers aday = DersOku(dersId);
                if (aday == null)
                {
                    continue;
                }

                List<GolgeOgrenci> adaylar = UygunOgrencileriBul(kosuId, aday, 1);
                if (adaylar.Count == 0)
                {
                    continue;
                }

                if (!DersRezerveEt(kosuId, aday.DersID))
                {
                    continue;
                }

                ders = aday;
                ogrenci = adaylar[0];
                break;
            }

            if (ders == null || ogrenci == null)
            {
                bulgular.Add("Taranan aday ders sayısı: " + taranan + " (üst sınır " + AdayDersTaramaSiniri + ").");
                bulgular.Add("Dersi henüz seçmemiş, kredisi yeten ve saati çakışmayan bir gölge öğrenci " +
                             "bulunamadı; çift sekme denemesi kurulamadı.");

                return Basarisiz("Çift sekme senaryosu için uygun gölge ders/öğrenci bulunamadı; " +
                                 "ölçüm üretilmedi.", bulgular);
            }

            // -----------------------------------------------------------------
            // 2) SAHNE: kontenjan 2 / dolu 0
            // -----------------------------------------------------------------
            var tohumServisi = new YoraTohumServisi();
            SonucModel sahneSonucu = tohumServisi.SenaryoIcinAyarla(kosuId, ders.DersID, SahneKontenjan, 0);

            if (sahneSonucu == null || !sahneSonucu.Basarili)
            {
                return Basarisiz("Çift sekme sahnesi kurulamadı: " +
                    (sahneSonucu != null ? sahneSonucu.Mesaj : "sonuç alınamadı."), bulgular);
            }

            GolgeDers sahne = DersOku(ders.DersID);
            if (sahne == null)
            {
                return Basarisiz("Sahne kurulumu doğrulanamadı: gölge ders okunamadı.", bulgular);
            }

            bulgular.Add("Ders: " + sahne.DersKodu + " – " + sahne.DersAd + " (DersID=" + sahne.DersID + "), " +
                         "öğrenci: " + ogrenci.OgrenciNo + ".");
            bulgular.Add("SAHNE: ölçülen Kontenjan=" + sahne.Kontenjan + ", DoluKontenjan=" + sahne.DoluKontenjan +
                         ". Kontenjan bilerek boş bırakıldı; reddin sebebi kontenjan olmasın, sınanan kural " +
                         "tekrarlanan seçim reddi olsun diye.");

            // -----------------------------------------------------------------
            // 3) Bariyer: AYNI ogrenci, AYNI ders, 2 istek
            // -----------------------------------------------------------------
            var katilimcilar = new List<YarisKatilimcisi>(SekmeSayisi);
            for (int i = 0; i < SekmeSayisi; i++)
            {
                katilimcilar.Add(new YarisKatilimcisi
                {
                    OgrenciID = ogrenci.OgrenciID,
                    OgrenciNo = ogrenci.OgrenciNo,
                    DersID = sahne.DersID,
                    DersKodu = sahne.DersKodu
                });
            }

            YarisRaporu yaris = BariyerliCalistir(kosuId, katilimcilar, baglam.IptalJetonu);

            if (!yaris.BariyerTamamlandiMi)
            {
                bulgular.Add("UYARI: hazırlık toleransı (" + BariyerHazirlikToleransSn +
                             " sn) doldu; istekler tam eşzamanlı salınamamış olabilir.");
            }

            if (!yaris.TumGorevlerBittiMi)
            {
                bulgular.Add("UYARI: bitiş toleransı (" + BariyerBitisToleransSn +
                             " sn) doldu; en az bir istek hâlâ sürüyor. Görevler ZORLA SONLANDIRILMADI.");
            }

            foreach (YarisKaydi kayit in yaris.Kayitlar)
            {
                if (kayit.Basarili)
                {
                    baglam.Log.Bilgi(kayit.OgrenciNo, kayit.DersKodu,
                        "Birinci sekme kaydı oluşturdu: " + kayit.Mesaj, kayit.SureMs);
                }
                else if (!string.IsNullOrEmpty(kayit.BrKodu) && kayit.BrKodu.StartsWith("BR-", StringComparison.Ordinal))
                {
                    baglam.Log.UyariReddi(kayit.BrKodu, kayit.OgrenciNo, kayit.DersKodu, kayit.Mesaj, kayit.SureMs);
                }
                else
                {
                    baglam.Log.Sistem("Çift sekme isteği #" + kayit.Sira + " sonuçsuz: " +
                        (kayit.Mesaj ?? "(mesaj yok)"), false, kayit.SureMs);
                }
            }

            if (yaris.SalinmaFarkiOlculduMu)
            {
                bulgular.Add("İstekler arası fark: " + Sayi(yaris.SalinmaFarkiMs, 3) + " ms");
            }
            else
            {
                bulgular.Add("İstekler arası fark: " + OlculmemisIsaret +
                             " (ölçülemedi: bariyerden 2'den az istek salındı).");
            }

            var sureParcalari = yaris.Kayitlar
                .Select(k => "#" + k.Sira + "=" + k.SureMs + " ms/" + k.DenemeSayisi + " deneme")
                .ToList();
            bulgular.Add("Ölçülen süreler: " + string.Join(", ", sureParcalari) + ".");

            // -----------------------------------------------------------------
            // 4) Hangi savunma katmani devreye girdi
            // -----------------------------------------------------------------
            YarisKaydi indeksKaydi = yaris.Kayitlar.FirstOrDefault(k =>
                !k.Basarili && k.Mesaj != null &&
                k.Mesaj.IndexOf(EssizIndeksImzasi, StringComparison.OrdinalIgnoreCase) >= 0);

            bool indeksDevredeydi = indeksKaydi != null;

            if (indeksDevredeydi)
            {
                bulgular.Add("Filtreli eşsiz indeks (UX_YoraSimSecimleri_Aktif) DEVREYE GİRDİ: ikinci istek " +
                             "zincirin Adım 6 kontrolünü geçmiş, kaydı veritabanı reddetmiştir. Transaction " +
                             "geri alındığı için atomik kontenjan artışı da iade edilmiştir.");
            }
            else
            {
                bulgular.Add("Filtreli eşsiz indeks (UX_YoraSimSecimleri_Aktif) devreye GİRMEDİ: red, zincirin " +
                             "Adım 6 tekrar kontrolünden geldi. Beklenen davranış budur — Adım 0'daki " +
                             "UPDLOCK/HOLDLOCK aynı öğrenci satırı için iki isteği sıraya soktuğundan ikinci " +
                             "istek birincinin kaydını görür. İndeks, kilidin aşılması hâlinde devreye girecek " +
                             "son savunma hattıdır.");
            }

            // -----------------------------------------------------------------
            // 5) DOGRULAMA — aktif satir sayisi TAM 1 olmali
            // -----------------------------------------------------------------
            int aktifSatir = AktifSecimSayisi(kosuId, ogrenci.OgrenciID, sahne.DersID);

            object olcumler = Olcumler(sahne, ogrenci, yaris, aktifSatir, indeksDevredeydi);

            if (aktifSatir < 0)
            {
                bulgular.Add("Aktif satır sayısı " + OlculmemisIsaret + " (sorgu başarısız).");
                return Basarisiz("Çift sekme doğrulaması yapılamadı: aktif satır sayısı okunamadı.",
                    bulgular, olcumler);
            }

            bulgular.Add("Ölçülen aktif seçim satırı (Koşu+Öğrenci+Ders): " + aktifSatir + ".");

            if (aktifSatir != 1)
            {
                string kritikMesaj = "KRİTİK: aynı öğrenci+ders için aktif satır sayısı " + aktifSatir +
                                     " ölçüldü; tam 1 olmalıydı. Tekrarlanan seçim koruması tutmadı.";

                bulgular.Add(kritikMesaj + " Bu, sistemin çöktüğü anlamına gelir ve gizlenmez.");
                baglam.Log.Sistem(kritikMesaj, true);

                return Basarisiz(kritikMesaj, bulgular, olcumler);
            }

            int basarili = yaris.BasariliSayisi;
            int br04 = yaris.KodSayisi("BR-04");

            bulgular.Add("Sonuç dağılımı: " + basarili + " başarılı, " + br04 + " adet [BR-04] reddi.");

            if (basarili != 1 || br04 != SekmeSayisi - 1)
            {
                var kodlar = yaris.Kayitlar
                    .Select(k => "#" + k.Sira + "=" + (k.Basarili ? "başarılı" :
                        (string.IsNullOrEmpty(k.BrKodu) ? "(kodsuz)" : k.BrKodu)))
                    .ToList();

                string mesaj = "Beklenen dağılım (1 başarılı + 1 [BR-04]) ölçülmedi: " +
                               string.Join(", ", kodlar) + ". Tek aktif satır kuralı ihlal EDİLMEDİ " +
                               "(ölçülen aktif satır = 1), ancak isteklerden biri farklı bir sonuç aldı.";

                bulgular.Add(mesaj);
                return Basarisiz(mesaj, bulgular, olcumler);
            }

            bulgular.Add("DOĞRULAMA: tek aktif satır kuralı tuttu; istekler eşzamanlı gönderildiği hâlde " +
                         "yalnızca biri kayıt oluşturdu.");

            return BasariliSonuc(bulgular, olcumler);
        }

        private static object Olcumler(GolgeDers sahne, GolgeOgrenci ogrenci, YarisRaporu yaris,
            int aktifSatir, bool indeksDevredeydi)
        {
            return new
            {
                dersId = sahne.DersID,
                dersKodu = sahne.DersKodu,
                ogrenciId = ogrenci.OgrenciID,
                ogrenciNo = ogrenci.OgrenciNo,
                sahneKontenjan = sahne.Kontenjan,
                sekmeSayisi = SekmeSayisi,
                bariyerTamamlandi = yaris.BariyerTamamlandiMi,
                tumGorevlerBitti = yaris.TumGorevlerBittiMi,
                salinmaFarkiOlculdu = yaris.SalinmaFarkiOlculduMu,
                salinmaFarkiMs = yaris.SalinmaFarkiOlculduMu ? (double?)yaris.SalinmaFarkiMs : null,
                basariliSayisi = yaris.BasariliSayisi,
                br04Sayisi = yaris.KodSayisi("BR-04"),
                aktifSatirSayisi = aktifSatir < 0 ? (int?)null : aktifSatir,
                essizIndeksDevredeydi = indeksDevredeydi,
                kayitlar = yaris.Kayitlar.Select(k => new
                {
                    sira = k.Sira,
                    salindi = k.Salindi,
                    salinmaOfsetMs = k.SalinmaOfsetMs,
                    salinmaUtc = k.SalinmaUtc,
                    basarili = k.Basarili,
                    brKodu = k.BrKodu,
                    sureMs = k.SureMs,
                    denemeSayisi = k.DenemeSayisi
                }).ToList()
            };
        }
    }
}
