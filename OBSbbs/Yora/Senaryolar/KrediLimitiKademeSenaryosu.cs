using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OBSbbs.Helpers;
using OBSbbs.Ortak;
using OBSbbs.Yora.Models;
using OBSbbs.Yora.Services;

namespace OBSbbs.Yora.Senaryolar
{
    /// <summary>
    /// SENARYO 4 — "GNO Kademeli Kredi Limiti" (Faz 7.4 / BR-06).
    ///
    /// <para>
    /// <b>Ne kanitliyor:</b> kredi limiti herkes icin ayni degildir; her ogrenci
    /// KENDI GNO kademesinin limitinde [BR-06] ile durdurulur. Uc kademe
    /// (sinamali / normal / ustun basari) ayni kosuda yan yana olculur.
    /// </para>
    /// <para>
    /// <b>Hangi olcumu raporluyor:</b> her kademe icin (a) ogrencinin golge
    /// limiti, (b) reddin geldigi andaki OLCULEN kullanilmis kredi, (c)
    /// reddedilen dersin kredisi, (d) deneme/basari sayilari ve yol boyunca
    /// alinan diger kodlar.
    /// </para>
    /// <para>
    /// <b>Limit nereden geliyor:</b> <c>YoraSimOgrenciler.KrediLimiti</c>'nden.
    /// O deger tohumlamada gercek <c>KrediLimitiServisi</c> ile
    /// hesaplanmisti (GNO kademesi GERCEK); senaryo limiti YENIDEN HESAPLAMAZ ve
    /// koda gomulu bir limit KULLANMAZ. Kademe sinirlari da
    /// <see cref="Sabitler.SINAMALI_GNO_BARAJI"/> /
    /// <see cref="Sabitler.USTUN_BASARI_GNO_BARAJI"/> sabitlerinden okunur.
    /// </para>
    /// <para>
    /// <b>Kontenjana DOKUNMAZ:</b> bu senaryo hicbir dersin kontenjanini
    /// degistirmez ve ders rezerve etmez; yalnizca baska senaryolarin rezerve
    /// ettigi derslerden uzak durur. Boylece Senaryo 1/3'un sahnesini bozmaz.
    /// </para>
    /// </summary>
    public sealed class KrediLimitiKademeSenaryosu : YoraSenaryoTemeli
    {
        /// <summary>Bir ogrenci icin yapilacak EN FAZLA secim denemesi (sinirsiz dongu yok).</summary>
        private const int MaksDenemeSayisi = 40;

        /// <summary>Her turda cekilecek aday ders sayisi.</summary>
        private const int AdayDersAdedi = 5;

        public override string Kod
        {
            get { return "KREDI_LIMITI_KADEME"; }
        }

        public override string Ad
        {
            get { return "GNO Kademeli Kredi Limiti"; }
        }

        public override string Aciklama
        {
            get
            {
                return "Sınamalı, normal ve üstün başarılı öğrencilerin her birinin KENDİ GNO kademesine ait " +
                       "kredi limitinde [BR-06] ile durdurulduğunu kanıtlar.";
            }
        }

        public override int TahminiSureSn
        {
            get { return 25; }
        }

        protected override YoraSenaryoSonucu Calistir(YoraSenaryoBaglami baglam)
        {
            var bulgular = new List<string>();
            Guid kosuId = baglam.KosuID;

            bulgular.Add("Kademe sınırları: sınamalı GNO < " + Ondalik(Sabitler.SINAMALI_GNO_BARAJI) +
                         ", üstün başarı GNO >= " + Ondalik(Sabitler.USTUN_BASARI_GNO_BARAJI) +
                         " (Ortak/Sabitler.cs'ten okundu). Limitler tohumlamada KrediLimitiServisi ile " +
                         "hesaplanıp YoraSimOgrenciler.KrediLimiti'ne yazılmıştı; burada yalnızca okunur.");

            var kademeler = new List<KademeTanimi>
            {
                new KademeTanimi("Sınamalı", null, Sabitler.SINAMALI_GNO_BARAJI),
                new KademeTanimi("Normal", Sabitler.SINAMALI_GNO_BARAJI, Sabitler.USTUN_BASARI_GNO_BARAJI),
                new KademeTanimi("Üstün Başarı", Sabitler.USTUN_BASARI_GNO_BARAJI, null)
            };

            var sonuclar = new List<KademeSonucu>();

            foreach (KademeTanimi kademe in kademeler)
            {
                if (baglam.IptalJetonu.IsCancellationRequested)
                {
                    bulgular.Add("Koşu iptal edildi; kalan kademeler ölçülemedi.");
                    break;
                }

                GolgeOgrenci ogrenci = KademeOgrencisiBul(kademe.AltSinir, kademe.UstSinir);

                if (ogrenci == null)
                {
                    bulgular.Add(kademe.Ad + " kademesinde (" + kademe.AralikMetni() +
                                 ") gölge öğrenci bulunamadı; bu kademe ölçülemedi.");

                    sonuclar.Add(new KademeSonucu { Kademe = kademe.Ad, OgrenciBulundu = false });
                    continue;
                }

                KademeSonucu sonuc = KademeyiSina(baglam, kosuId, kademe, ogrenci);
                sonuclar.Add(sonuc);
                bulgular.Add(sonuc.Bulgu);
            }

            // -----------------------------------------------------------------
            // Karsilastirma satiri — YALNIZCA olculen kademeler yazilir
            // -----------------------------------------------------------------
            List<KademeSonucu> olculenler = sonuclar.Where(s => s.LimitReddiAlindi).ToList();

            if (olculenler.Count > 0)
            {
                var parcalar = olculenler
                    .Select(s => s.Kademe + " " + s.DurdurulanKredi + " kredide (limit " + s.Limit + ")")
                    .ToList();

                bulgular.Add("Kademe karşılaştırması: " + string.Join(", ", parcalar) +
                             " durduruldu. Değerlerin tamamı ölçülmüştür.");
            }
            else
            {
                bulgular.Add("Hiçbir kademede [BR-06] reddine ulaşılamadı; karşılaştırma " +
                             OlculmemisIsaret + ".");
            }

            object olcumler = new
            {
                sinamaliBaraji = Sabitler.SINAMALI_GNO_BARAJI,
                ustunBaraji = Sabitler.USTUN_BASARI_GNO_BARAJI,
                kademeler = sonuclar.Select(s => new
                {
                    kademe = s.Kademe,
                    ogrenciBulundu = s.OgrenciBulundu,
                    ogrenciNo = s.OgrenciNo,
                    gno = s.Gno,
                    limit = s.OgrenciBulundu ? (int?)s.Limit : null,
                    baslangicKredi = s.OgrenciBulundu ? (int?)s.BaslangicKredi : null,
                    limitReddiAlindi = s.LimitReddiAlindi,
                    durdurulanKredi = s.LimitReddiAlindi ? (int?)s.DurdurulanKredi : null,
                    reddedilenDersKredisi = s.LimitReddiAlindi ? (int?)s.ReddedilenDersKredisi : null,
                    reddedilenDersKodu = s.ReddedilenDersKodu,
                    denemeSayisi = s.DenemeSayisi,
                    basariliSecim = s.BasariliSecim,
                    digerKodlar = s.DigerKodlar
                }).ToList()
            };

            // -----------------------------------------------------------------
            // DOGRULAMA — limit asilmis mi (asilmissa GIZLENMEZ)
            // -----------------------------------------------------------------
            KademeSonucu asan = sonuclar.FirstOrDefault(s => s.LimitAsildi);

            if (asan != null)
            {
                string kritikMesaj = "KRİTİK: " + asan.Kademe + " kademesindeki " + asan.OgrenciNo +
                                     " numaralı öğrencinin kullandığı kredi (" + asan.DurdurulanKredi +
                                     ") kendi limitini (" + asan.Limit + ") aştı; [BR-06] tutmadı.";

                bulgular.Add(kritikMesaj + " Bu, sistemin çöktüğü anlamına gelir ve gizlenmez.");
                baglam.Log.Sistem(kritikMesaj, true);

                return Basarisiz(kritikMesaj, bulgular, olcumler);
            }

            if (olculenler.Count == 0)
            {
                return Basarisiz("Hiçbir kademede kredi limiti reddi ölçülemedi; senaryo iddiasını " +
                                 "kanıtlayamadı.", bulgular, olcumler);
            }

            bulgular.Add("DOĞRULAMA: ölçülen " + olculenler.Count + " kademenin her birinde öğrenci KENDİ " +
                         "limitinde durduruldu; hiçbir öğrenci limitini aşmadı.");

            if (olculenler.Count < kademeler.Count)
            {
                bulgular.Add("Eksik kademe sayısı: " + (kademeler.Count - olculenler.Count) +
                             ". Eksik kademeler yukarıda gerekçesiyle yazılmıştır; uydurma değer üretilmemiştir.");
            }

            return BasariliSonuc(bulgular, olcumler);
        }

        // =====================================================================
        // Tek kademenin sinanmasi
        // =====================================================================

        private static KademeSonucu KademeyiSina(YoraSenaryoBaglami baglam, Guid kosuId,
            KademeTanimi kademe, GolgeOgrenci ogrenci)
        {
            var sonuc = new KademeSonucu
            {
                Kademe = kademe.Ad,
                OgrenciBulundu = true,
                OgrenciID = ogrenci.OgrenciID,
                OgrenciNo = ogrenci.OgrenciNo,
                Gno = ogrenci.Gno,
                Limit = ogrenci.KrediLimiti,
                BaslangicKredi = KullanilanKrediOku(kosuId, ogrenci.OgrenciID),
                DigerKodlar = new List<string>()
            };

            var secimServisi = new YoraSimSecimServisi();
            var denenenDersler = new HashSet<int>();

            while (sonuc.DenemeSayisi < MaksDenemeSayisi)
            {
                if (baglam.IptalJetonu.IsCancellationRequested)
                {
                    sonuc.IptalEdildi = true;
                    break;
                }

                List<GolgeDers> adaylar = UygunDersleriBul(kosuId, ogrenci, AdayDersAdedi);

                GolgeDers ders = adaylar.FirstOrDefault(d =>
                    !denenenDersler.Contains(d.DersID) && !DersRezerveMi(kosuId, d.DersID));

                if (ders == null)
                {
                    sonuc.AdayTukendi = true;
                    break;
                }

                denenenDersler.Add(ders.DersID);
                sonuc.DenemeSayisi++;

                SonucModel<YoraSecimSonucu> cevap =
                    secimServisi.SimDersSec(kosuId, ogrenci.OgrenciID, ders.DersID);

                YoraSecimSonucu veri = cevap != null ? cevap.Veri : null;

                if (veri == null)
                {
                    sonuc.DigerKodlar.Add(YoraSimSecimServisi.KOD_HATA);
                    baglam.Log.Sistem("Kredi limiti denemesi sonuçsuz döndü (Veri=null), öğrenci " +
                                      ogrenci.OgrenciNo + ".");
                    continue;
                }

                if (veri.Basarili)
                {
                    sonuc.BasariliSecim++;
                    baglam.Log.Bilgi(veri.OgrenciNo, veri.DersKodu, veri.Mesaj, veri.SureMs);
                    continue;
                }

                if (string.Equals(veri.BrKodu, "BR-06", StringComparison.Ordinal))
                {
                    sonuc.LimitReddiAlindi = true;
                    sonuc.ReddedilenDersKodu = veri.DersKodu;
                    sonuc.ReddedilenDersKredisi = ders.Kredi;

                    baglam.Log.UyariReddi(veri.BrKodu, veri.OgrenciNo, veri.DersKodu, veri.Mesaj, veri.SureMs);
                    break;
                }

                sonuc.DigerKodlar.Add(string.IsNullOrEmpty(veri.BrKodu) ? "(kodsuz)" : veri.BrKodu);

                if (!string.IsNullOrEmpty(veri.BrKodu) && veri.BrKodu.StartsWith("BR-", StringComparison.Ordinal))
                {
                    baglam.Log.UyariReddi(veri.BrKodu, veri.OgrenciNo, veri.DersKodu, veri.Mesaj, veri.SureMs);
                }
                else
                {
                    baglam.Log.Sistem("Kredi limiti denemesi altyapısal sonuç aldı (" +
                        (veri.BrKodu ?? "kodsuz") + "): " + veri.Mesaj, false, veri.SureMs);
                }
            }

            // Reddin geldigi andaki kullanilmis kredi OLCULUR (mesaj metninden
            // ayristirilmaz): golge secimlerin kredi toplami.
            sonuc.DurdurulanKredi = KullanilanKrediOku(kosuId, ogrenci.OgrenciID);
            sonuc.LimitAsildi = sonuc.DurdurulanKredi >= 0 && sonuc.DurdurulanKredi > sonuc.Limit;

            sonuc.Bulgu = BulguYaz(sonuc);
            return sonuc;
        }

        private static string BulguYaz(KademeSonucu s)
        {
            string kunye = s.Kademe + " öğrenci " + s.OgrenciNo +
                           " (GNO " + (s.Gno.HasValue ? Ondalik(s.Gno.Value) : OlculmemisIsaret) +
                           ", limit " + s.Limit + ", koşu başındaki kredisi " +
                           (s.BaslangicKredi >= 0 ? s.BaslangicKredi.ToString(CultureInfo.InvariantCulture) : OlculmemisIsaret) +
                           ")";

            string kuyruk = " Deneme: " + s.DenemeSayisi + ", başarılı seçim: " + s.BasariliSecim +
                            (s.DigerKodlar.Count > 0
                                ? ", yol boyunca alınan diğer kodlar: " + string.Join("/", s.DigerKodlar)
                                : string.Empty) + ".";

            if (s.LimitReddiAlindi)
            {
                string kredi = s.DurdurulanKredi >= 0
                    ? s.DurdurulanKredi.ToString(CultureInfo.InvariantCulture)
                    : OlculmemisIsaret;

                return kunye + ": " + kredi + " kredide durduruldu — " +
                       (string.IsNullOrEmpty(s.ReddedilenDersKodu) ? "aday ders" : s.ReddedilenDersKodu) +
                       " dersi (" + s.ReddedilenDersKredisi + " kredi) [BR-06] ile reddedildi." + kuyruk;
            }

            if (s.IptalEdildi)
            {
                return kunye + ": koşu iptal edildiği için ölçüm tamamlanamadı." + kuyruk;
            }

            if (s.AdayTukendi)
            {
                return kunye + ": [BR-06] reddine ulaşılamadı, uygun aday ders tükendi; bu kademe ölçülemedi." +
                       kuyruk;
            }

            return kunye + ": [BR-06] reddine " + MaksDenemeSayisi +
                   " deneme sınırı içinde ulaşılamadı; bu kademe ölçülemedi." + kuyruk;
        }

        private static string Ondalik(decimal deger)
        {
            return deger.ToString("0.00", CultureInfo.InvariantCulture);
        }

        // =====================================================================
        // Ic tipler
        // =====================================================================

        private sealed class KademeTanimi
        {
            public string Ad { get; private set; }
            public decimal? AltSinir { get; private set; }
            public decimal? UstSinir { get; private set; }

            public KademeTanimi(string ad, decimal? altSinir, decimal? ustSinir)
            {
                Ad = ad;
                AltSinir = altSinir;
                UstSinir = ustSinir;
            }

            public string AralikMetni()
            {
                if (AltSinir.HasValue && UstSinir.HasValue)
                {
                    return "GNO " + Ondalik(AltSinir.Value) + " – " + Ondalik(UstSinir.Value) + " arası";
                }

                if (UstSinir.HasValue)
                {
                    return "GNO < " + Ondalik(UstSinir.Value);
                }

                if (AltSinir.HasValue)
                {
                    return "GNO >= " + Ondalik(AltSinir.Value);
                }

                return "sınırsız";
            }
        }

        private sealed class KademeSonucu
        {
            public string Kademe { get; set; }
            public bool OgrenciBulundu { get; set; }
            public int OgrenciID { get; set; }
            public string OgrenciNo { get; set; }
            public decimal? Gno { get; set; }
            public int Limit { get; set; }
            public int BaslangicKredi { get; set; }
            public int DenemeSayisi { get; set; }
            public int BasariliSecim { get; set; }
            public bool LimitReddiAlindi { get; set; }
            public int DurdurulanKredi { get; set; }
            public int ReddedilenDersKredisi { get; set; }
            public string ReddedilenDersKodu { get; set; }
            public bool AdayTukendi { get; set; }
            public bool IptalEdildi { get; set; }
            public bool LimitAsildi { get; set; }
            public List<string> DigerKodlar { get; set; }
            public string Bulgu { get; set; }
        }
    }
}
