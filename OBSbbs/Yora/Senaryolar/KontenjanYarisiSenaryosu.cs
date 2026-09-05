using System;
using System.Collections.Generic;
using System.Linq;
using OBSbbs.Helpers;
using OBSbbs.Yora.Core;
using OBSbbs.Yora.Models;
using OBSbbs.Yora.Services;

namespace OBSbbs.Yora.Senaryolar
{
    /// <summary>
    /// SENARYO 1 — "Kontenjan Savasi" (Faz 9.3 / BR-08).
    ///
    /// <para>
    /// <b>Ne kanitliyor:</b> tek koltuk icin N istek AYNI ANDA yarissa bile
    /// kontenjanin asilmasi IMKANSIZDIR. Kaniti ureten sey senaryo degil,
    /// <see cref="YoraSimSecimServisi"/> zincirindeki atomik sinirdir:
    /// <c>UPDATE ... SET DoluKontenjan = DoluKontenjan + 1 WHERE DoluKontenjan &lt; Kontenjan</c>.
    /// Sart ile guncelleme AYNI ifadede oldugu icin kazanani SQL Server'in satir
    /// kilidi belirler; kaybedene 0 satir doner ve zincir [BR-08] uretir.
    /// </para>
    /// <para>
    /// <b>Hangi olcumu raporluyor:</b> (a) ilk ve son istegin bariyerden salinma
    /// ani arasindaki GERCEK fark (ms), (b) her istegin uctan uca suresi ve
    /// deneme sayisi, (c) yaris sonrasi olculen DoluKontenjan/Kontenjan cifti,
    /// (d) kazanan ve kaybedenlerin aldigi kodlar.
    /// </para>
    /// <para>
    /// <b>Senaryo SONUCU KURMAZ (Bolum 6):</b> burada tek "sahne" hazirligi
    /// kontenjanin 1'e cekilmesidir — kimin kazanacagina dair TEK BIR SATIR bile
    /// yoktur. Kazanan her kosuda degisebilir; rapor ne olculduyse onu yazar.
    /// </para>
    /// </summary>
    public sealed class KontenjanYarisiSenaryosu : YoraSenaryoTemeli
    {
        /// <summary>Bir yaris icin en az bu kadar katilimci gerekir; tek istekle yaris olmaz.</summary>
        private const int EnAzKatilimci = 2;

        /// <summary>Uygun ders ararken taranacak EN FAZLA aday ders (sinirsiz tarama yok).</summary>
        private const int AdayDersTaramaSiniri = 40;

        public override string Kod
        {
            get { return "KONTENJAN_YARISI"; }
        }

        public override string Ad
        {
            get { return "Kontenjan Savaşı"; }
        }

        public override string Aciklama
        {
            get
            {
                return "Tek koltuk için eşzamanlı yarışta atomik UPDATE ve UPDLOCK sayesinde " +
                       "kontenjanın aşılamadığını kanıtlar.";
            }
        }

        public override int TahminiSureSn
        {
            get { return 10; }
        }

        protected override YoraSenaryoSonucu Calistir(YoraSenaryoBaglami baglam)
        {
            var bulgular = new List<string>();
            Guid kosuId = baglam.KosuID;

            int istenenKatilimci = YoraAyar.YarisKatilimciSayisi;

            // -----------------------------------------------------------------
            // 1) Yaris dersi ve katilimci adaylari (KOSUL kurulumu)
            // -----------------------------------------------------------------
            GolgeDers ders = null;
            List<GolgeOgrenci> adaylar = null;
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

                List<GolgeOgrenci> adayOgrenciler = UygunOgrencileriBul(kosuId, aday, istenenKatilimci);
                if (adayOgrenciler.Count < EnAzKatilimci)
                {
                    continue;
                }

                if (!DersRezerveEt(kosuId, aday.DersID))
                {
                    continue;
                }

                ders = aday;
                adaylar = adayOgrenciler;
                break;
            }

            if (ders == null || adaylar == null)
            {
                bulgular.Add("Taranan aday ders sayısı: " + taranan + " (üst sınır " + AdayDersTaramaSiniri + ").");
                bulgular.Add("Bu koşuda dersi henüz seçmemiş, kredisi yeten ve saati çakışmayan en az " +
                             EnAzKatilimci + " gölge öğrenci bulunamadı; yarış kurulamadı.");

                return Basarisiz("Yarış için uygun gölge ders/öğrenci bulunamadı; ölçüm üretilmedi.", bulgular);
            }

            // -----------------------------------------------------------------
            // 2) SAHNE: kontenjan 1, dolu 0 (Bolum 6'nin acikca izin verdigi tek
            //    hazirlik). Iki kolon TEK ifadede yazilir; CK_YoraSimDersler_Kontenjan
            //    kisiti bu yuzden ara bir durumda ihlal edilmez.
            // -----------------------------------------------------------------
            var tohumServisi = new YoraTohumServisi();
            SonucModel sahneSonucu = tohumServisi.SenaryoIcinAyarla(kosuId, ders.DersID, 1, 0);

            if (sahneSonucu == null || !sahneSonucu.Basarili)
            {
                return Basarisiz("Yarış sahnesi kurulamadı: " +
                    (sahneSonucu != null ? sahneSonucu.Mesaj : "sonuç alınamadı."), bulgular);
            }

            GolgeDers sahne = DersOku(ders.DersID);
            if (sahne == null)
            {
                return Basarisiz("Sahne kurulumu doğrulanamadı: gölge ders okunamadı.", bulgular);
            }

            bulgular.Add("Yarış dersi: " + sahne.DersKodu + " – " + sahne.DersAd + " (DersID=" + sahne.DersID + ").");
            bulgular.Add("SAHNE: kontenjan senaryo için ayarlandı; ölçülen Kontenjan=" + sahne.Kontenjan +
                         ", DoluKontenjan=" + sahne.DoluKontenjan +
                         ". Verinin gölge tabloda olması ve kontenjanın önceden ayarlanması sahnedir; " +
                         "eşzamanlılık, kilitler ve ölçülen süreler gerçektir.");

            // -----------------------------------------------------------------
            // 3) Bariyer: N istek tek sinyalle salinir
            // -----------------------------------------------------------------
            int katilimciSayisi = Math.Min(istenenKatilimci, adaylar.Count);

            var katilimcilar = new List<YarisKatilimcisi>(katilimciSayisi);
            for (int i = 0; i < katilimciSayisi; i++)
            {
                katilimcilar.Add(new YarisKatilimcisi
                {
                    OgrenciID = adaylar[i].OgrenciID,
                    OgrenciNo = adaylar[i].OgrenciNo,
                    DersID = sahne.DersID,
                    DersKodu = sahne.DersKodu
                });
            }

            bulgular.Add("Katılımcı: " + katilimciSayisi + " sanal öğrenci " +
                         "(Yora.YarisKatilimciSayisi=" + istenenKatilimci + ", uygun aday=" + adaylar.Count + ").");

            YarisRaporu yaris = BariyerliCalistir(kosuId, katilimcilar, baglam.IptalJetonu);

            if (!yaris.BariyerTamamlandiMi)
            {
                bulgular.Add("UYARI: hazırlık toleransı (" + BariyerHazirlikToleransSn +
                             " sn) doldu; yarış tüm katılımcılar hazır olmadan salındı. " +
                             "Aşağıdaki eşzamanlılık ölçümü bu koşulla okunmalıdır.");
            }

            if (!yaris.TumGorevlerBittiMi)
            {
                bulgular.Add("UYARI: bitiş toleransı (" + BariyerBitisToleransSn +
                             " sn) doldu; en az bir istek hâlâ sürüyor. Görevler ZORLA SONLANDIRILMADI.");
            }

            // -----------------------------------------------------------------
            // 4) Log satirlari (faz etiketi YoraFazKatalogu'ndan OTOMATIK gelir)
            // -----------------------------------------------------------------
            foreach (YarisKaydi kayit in yaris.Kayitlar)
            {
                if (kayit.Basarili)
                {
                    baglam.Log.Bilgi(kayit.OgrenciNo, kayit.DersKodu,
                        "Yarışı kazandı: " + kayit.Mesaj, kayit.SureMs);
                }
                else if (!string.IsNullOrEmpty(kayit.BrKodu) && kayit.BrKodu.StartsWith("BR-", StringComparison.Ordinal))
                {
                    baglam.Log.UyariReddi(kayit.BrKodu, kayit.OgrenciNo, kayit.DersKodu, kayit.Mesaj, kayit.SureMs);
                }
                else
                {
                    baglam.Log.Sistem("Yarış katılımcısı #" + kayit.Sira + " sonuçsuz: " +
                        (kayit.Mesaj ?? "(mesaj yok)"), false, kayit.SureMs);
                }
            }

            // -----------------------------------------------------------------
            // 5) OLCUM: istekler arasi gercek fark
            // -----------------------------------------------------------------
            if (yaris.SalinmaFarkiOlculduMu)
            {
                bulgular.Add("İstekler arası fark: " + Sayi(yaris.SalinmaFarkiMs, 3) + " ms");
            }
            else
            {
                bulgular.Add("İstekler arası fark: " + OlculmemisIsaret +
                             " (ölçülemedi: bariyerden 2'den az istek salındı).");
            }

            List<YarisKaydi> salinanlar = yaris.Kayitlar.Where(k => k.Salindi).ToList();
            bulgular.Add("Bariyerden salınan istek sayısı: " + salinanlar.Count + "/" + yaris.Kayitlar.Count + ".");

            // -----------------------------------------------------------------
            // 6) Kazanan / kaybedenler
            // -----------------------------------------------------------------
            YarisKaydi kazanan = yaris.Kayitlar.FirstOrDefault(k => k.Basarili);

            if (kazanan != null)
            {
                // ZORUNLU CUMLE (gerceklik sozlesmesi): mevcut sistemde kontenjan
                // onceligi kurali YOKTUR; alttan ders bilgisi yalnizca secim
                // kaydina islenir. Bu cumle DEGISTIRILMEZ.
                bulgular.Add("Yarışı " + kazanan.OgrenciNo + " kazandı (alttan: " +
                             (kazanan.AlttanMi ? "evet" : "hayır") +
                             "). Sistem alttan ders bilgisini seçim kaydına işledi; " +
                             "kontenjan önceliği kuralı kapsam dışıdır.");
            }
            else
            {
                bulgular.Add("Yarışı kimse kazanmadı: bariyer açıldığında koltuk zaten doluydu " +
                             "(arka plandaki kör yük aynı dersi seçmiş olabilir). Bu ölçülmüş bir sonuçtur, " +
                             "kontenjan kuralının ihlali değildir.");
            }

            // Katilimcilarin alttan durumu: kaynak YoraSimOgrenciler.AlttanDersKodlari
            // (tohumlamada DersGecmisiServisi ile hesaplanmisti) — yeniden hesaplanmaz.
            var alttanParcalari = new List<string>();
            for (int i = 0; i < katilimcilar.Count; i++)
            {
                GolgeOgrenci aday = adaylar[i];
                alttanParcalari.Add(aday.OgrenciNo + "=" +
                    (AlttanDersMi(aday.AlttanDersKodlari, sahne.DersKodu) ? "evet" : "hayır"));
            }

            bulgular.Add("Katılımcıların alttan ders durumu: " + string.Join(", ", alttanParcalari) + ".");

            int br08 = yaris.KodSayisi("BR-08");
            var digerKodlar = yaris.Kayitlar
                .Where(k => !k.Basarili && !string.Equals(k.BrKodu, "BR-08", StringComparison.Ordinal))
                .Select(k => "#" + k.Sira + "=" + (string.IsNullOrEmpty(k.BrKodu) ? "(kodsuz)" : k.BrKodu))
                .ToList();

            bulgular.Add("Kaybedenler: " + br08 + " istek [BR-08] aldı" +
                         (digerKodlar.Count > 0
                            ? "; beklenen kod dışında kalanlar: " + string.Join(", ", digerKodlar) + "."
                            : "."));

            var sureParcalari = yaris.Kayitlar
                .Select(k => "#" + k.Sira + "=" + k.SureMs + " ms/" + k.DenemeSayisi + " deneme")
                .ToList();
            bulgular.Add("Ölçülen süreler: " + string.Join(", ", sureParcalari) + ".");

            // -----------------------------------------------------------------
            // 7) DOGRULAMA — kontenjan asildi mi (asilmissa GIZLENMEZ)
            // -----------------------------------------------------------------
            GolgeDers son = DersOku(sahne.DersID);
            if (son == null)
            {
                bulgular.Add("Yarış sonrası kontenjan " + OlculmemisIsaret + " (gölge ders okunamadı).");
                return Basarisiz("Yarış sonrası doğrulama yapılamadı: gölge ders okunamadı.", bulgular,
                    Olcumler(sahne, null, yaris, katilimciSayisi));
            }

            bulgular.Add("Yarış sonrası ölçülen: DoluKontenjan=" + son.DoluKontenjan +
                         ", Kontenjan=" + son.Kontenjan + ".");

            bool asim = son.DoluKontenjan > son.Kontenjan;
            bool fazlaKazanan = yaris.BasariliSayisi > 1;

            object olcumler = Olcumler(sahne, son, yaris, katilimciSayisi);

            if (asim || fazlaKazanan)
            {
                string kritikMesaj = asim
                    ? "KRİTİK: kontenjan aşıldı! DoluKontenjan=" + son.DoluKontenjan +
                      " > Kontenjan=" + son.Kontenjan + "."
                    : "KRİTİK: tek koltuk için " + yaris.BasariliSayisi +
                      " istek birden başarılı oldu; atomik sınır tutmadı.";

                bulgular.Add(kritikMesaj + " Bu, sistemin çöktüğü anlamına gelir ve gizlenmez.");

                baglam.Log.Sistem(kritikMesaj, true);

                return Basarisiz(kritikMesaj, bulgular, olcumler);
            }

            bulgular.Add("DOĞRULAMA: DoluKontenjan (" + son.DoluKontenjan + ") <= Kontenjan (" + son.Kontenjan +
                         ") ve başarılı istek sayısı " + yaris.BasariliSayisi +
                         "; kontenjan aşımı YOK, atomik sınır tuttu.");

            return BasariliSonuc(bulgular, olcumler);
        }

        // =====================================================================
        // Yardimcilar
        // =====================================================================

        /// <summary>
        /// Virgulle ayrik alttan ders kodlari listesinde arama. Karsilastirma
        /// zincirdeki ile AYNI sozlesmedir (trim + OrdinalIgnoreCase); zincirin
        /// kendi yardimcisi private oldugu icin degistirilmeden kopyalanmistir.
        /// </summary>
        private static bool AlttanDersMi(string alttanDersKodlari, string dersKodu)
        {
            if (string.IsNullOrWhiteSpace(alttanDersKodlari) || string.IsNullOrWhiteSpace(dersKodu))
            {
                return false;
            }

            string[] parcalar = alttanDersKodlari.Split(',');
            for (int i = 0; i < parcalar.Length; i++)
            {
                if (string.Equals(parcalar[i].Trim(), dersKodu.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static object Olcumler(GolgeDers sahne, GolgeDers son, YarisRaporu yaris, int katilimciSayisi)
        {
            return new
            {
                dersId = sahne.DersID,
                dersKodu = sahne.DersKodu,
                sahneKontenjan = sahne.Kontenjan,
                sahneDoluKontenjan = sahne.DoluKontenjan,
                katilimciSayisi = katilimciSayisi,
                bariyerTamamlandi = yaris.BariyerTamamlandiMi,
                tumGorevlerBitti = yaris.TumGorevlerBittiMi,
                salinmaFarkiOlculdu = yaris.SalinmaFarkiOlculduMu,
                salinmaFarkiMs = yaris.SalinmaFarkiOlculduMu ? (double?)yaris.SalinmaFarkiMs : null,
                basariliSayisi = yaris.BasariliSayisi,
                br08Sayisi = yaris.KodSayisi("BR-08"),
                sonKontenjan = son != null ? (int?)son.Kontenjan : null,
                sonDoluKontenjan = son != null ? (int?)son.DoluKontenjan : null,
                kayitlar = yaris.Kayitlar.Select(k => new
                {
                    sira = k.Sira,
                    ogrenciNo = k.OgrenciNo,
                    salindi = k.Salindi,
                    salinmaOfsetMs = k.SalinmaOfsetMs,
                    salinmaUtc = k.SalinmaUtc,
                    basarili = k.Basarili,
                    brKodu = k.BrKodu,
                    sureMs = k.SureMs,
                    denemeSayisi = k.DenemeSayisi,
                    kalanKontenjan = k.KalanKontenjan,
                    alttanMi = k.AlttanMi
                }).ToList()
            };
        }
    }
}
