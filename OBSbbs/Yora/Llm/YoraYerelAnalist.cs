using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using OBSbbs.Yora.Models;
using OBSbbs.Yora.Services;

namespace OBSbbs.Yora.Llm
{
    /// <summary>
    /// Kapanis raporunun KATMAN 2'si: LLM olmadan, YALNIZCA
    /// <see cref="YoraRaporPaketi"/>'ndeki olculmus degerlerden yapilandirilmis
    /// bir rapor uretir. <see cref="YoraYerelSpiker"/> ile ayni doktrin —
    /// LLM erisilemedigi, zaman asimina ugradigi veya kota verdigi durumda YORA
    /// SUSMAZ; sunumun kapanisi bos kalamaz (CLAUDE_YORA.md Bolum 10).
    ///
    /// <para>
    /// <b>Bu rapor "yorumsuz ama eksiksiz"tir.</b> Personadaki 9 baslik da
    /// doldurulur, ancak serbest yorum yerine (a) OLCUM TABLOLARI ve (b) kural
    /// tabanli kisa degerlendirme cumleleri konur ("P95 gecikme {x} ms; islem
    /// kapisi {y}% doluluga ulasti"). Kural tabanli cumleler bir modelin
    /// cikarimi degildir; esikleri KODDA yazili, tekrarlanabilir ifadelerdir.
    /// </para>
    ///
    /// <para>
    /// <b>Bolum 6 sozlesmesi:</b> paketteki her <c>null</c> "olculemedi"
    /// demektir ve ekrana <see cref="Olculmemis"/> ("—") olarak yazilir. Hicbir
    /// alan varsayilan/uydurma degerle doldurulmaz, bir degerin yoklugundan
    /// olumlu ya da olumsuz sonuc CIKARILMAZ.
    /// </para>
    ///
    /// <para>
    /// <b>Bolum 9 (determinizm):</b> faz etiketleri ve [BR-XX] kodlari paketten
    /// (dolayisiyla <c>YoraFazKatalogu</c>'ndan ve gercek zincirden) gelir;
    /// burada UYDURULMAZ.
    /// </para>
    ///
    /// Hicbir metot exception firlatmaz; en kotu durumda kismi ama gecerli bir
    /// markdown doner.
    /// </summary>
    public static class YoraYerelAnalist
    {
        /// <summary>Olculmemis degerin rapor karsiligi (Bolum 6).</summary>
        private const string Olculmemis = "—";

        /// <summary>Kural tabanli degerlendirmelerde "islem kapisi doygun" sayilan esik (%).</summary>
        private const decimal KapiDoygunlukEsigiYuzde = 85m;

        /// <summary>Kural tabanli degerlendirmelerde "gecikme dikkat cekici" sayilan esik (ms).</summary>
        private const int GecikmeDikkatEsigiMs = 500;

        /// <summary>Basari oraninda "dusuk" sayilan esik (0..1).</summary>
        private const double BasariOraniDusukEsigi = 0.50d;

        private static readonly CultureInfo Kultur = KulturCoz();

        // =====================================================================
        // Ana giris
        // =====================================================================

        /// <summary>
        /// Paketten 9 baslikli, eksiksiz bir markdown raporu uretir.
        /// <paramref name="paket"/> null ise dahi ASLA null donmez: bu durumda
        /// "olcum yok" diyen ama yine 9 baslik tasiyan bir iskelet doner
        /// (Katman 3 YOKTUR).
        /// </summary>
        public static string Uret(YoraRaporPaketi paket)
        {
            var sb = new StringBuilder();

            try
            {
                if (paket == null)
                {
                    return OlcumsuzIskelet();
                }

                Bolum1(sb, paket);
                Bolum2(sb, paket);
                Bolum3(sb, paket);
                Bolum4(sb, paket);
                Bolum5(sb, paket);
                Bolum6(sb, paket);
                Bolum7(sb, paket);
                Bolum8(sb, paket);
                Bolum9(sb, paket);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " YoraYerelAnalist.Uret hatasi: " + ex.Message);

                sb.AppendLine();
                sb.AppendLine("> **Not:** Bu rapor üretilirken bir hata oluştu ve rapor yarım kalmış olabilir. " +
                              "Eksik bölümler gizlenmemiştir.");
            }

            string metin = sb.ToString().Trim();
            return metin.Length > 0 ? metin : OlcumsuzIskelet();
        }

        // =====================================================================
        // 1. Yönetici Özeti
        // =====================================================================

        private static void Bolum1(StringBuilder sb, YoraRaporPaketi p)
        {
            sb.AppendLine("## 1. Yönetici Özeti");
            sb.AppendLine();

            sb.AppendLine("Bu rapor, `" + p.KosuID + "` kimlikli simülasyon koşusunun ölçülen telemetrisinden " +
                          "kural tabanlı olarak üretilmiştir; serbest yorum içermez. Koşu süresi " +
                          Sn(p.ToplamSureSn) + ", ölçülen en yüksek eşzamanlılık " + Say(p.MaksEszamanli) +
                          ", toplam işlem " + SayUzun(p.ToplamIslem) + " (" + SayUzun(p.BasariliIslem) + " başarılı / " +
                          SayUzun(p.HataliIslem) + " reddedilen), başarı oranı " + Oran(p.BasariOrani) + ".");

            sb.AppendLine();
            sb.AppendLine("En yüksek işlem hızı " + Ondalik(p.MaksTps) + "/sn, ortalama gecikme " +
                          Ms(p.OrtalamaGecikmeMs) + ", P95 gecikme " + Ms(p.P95GecikmeMs) + ", ölçülen toplam " +
                          "deadlock/zaman aşımı " + Say(p.ToplamDeadlock) + ".");

            sb.AppendLine();
            sb.AppendLine(ButunlukCumlesi(p));

            sb.AppendLine();
            sb.AppendLine("Ölçüm gölge tablolarda yapılmıştır; geçerlilik sınırları için 8. bölüme bakınız.");
            sb.AppendLine();
        }

        // =====================================================================
        // 2. Yük Profili ve Doygunluk Analizi
        // =====================================================================

        private static void Bolum2(StringBuilder sb, YoraRaporPaketi p)
        {
            sb.AppendLine("## 2. Yük Profili ve Doygunluk Analizi");
            sb.AppendLine();

            sb.AppendLine("| Ölçüm | Değer |");
            sb.AppendLine("|---|---|");
            sb.AppendLine("| Maksimum eşzamanlı sanal kullanıcı | " + Say(p.MaksEszamanli) + " |");
            sb.AppendLine("| Ortalama eşzamanlı sanal kullanıcı | " + Ondalik2(p.OrtalamaEszamanli) + " |");
            sb.AppendLine("| Maksimum işlem hızı | " + Ondalik(p.MaksTps) + " /sn |");
            sb.AppendLine("| Ortalama işlem hızı | " + Ondalik(p.OrtalamaTps) + " /sn |");
            sb.AppendLine("| Toplam / başarılı / reddedilen işlem | " + SayUzun(p.ToplamIslem) + " / " +
                          SayUzun(p.BasariliIslem) + " / " + SayUzun(p.HataliIslem) + " |");
            sb.AppendLine("| Başarı oranı | " + Oran(p.BasariOrani) + " |");

            if (p.Ortam != null)
            {
                sb.AppendLine("| Yapılandırılmış eşzamanlılık tavanı | " + Say(p.Ortam.MaksimumEszamanli) + " |");
                sb.AppendLine("| DB kapısı kapasitesi | " + Say(p.Ortam.MaksimumDbEszamanli) + " |");
                sb.AppendLine("| Kumanda tavanı | " + Say(p.Ortam.KumandaTavani) + " |");
                sb.AppendLine("| connectionString Max Pool Size | " + Say(p.Ortam.MaxPoolSize) + " |");
            }

            sb.AppendLine();
            sb.AppendLine(DoygunlukCumlesi(p));

            sb.AppendLine();
            sb.AppendLine("### Zaman serisi eğilimi");
            sb.AppendLine();

            if (p.ZamanSerisiOzeti == null || p.ZamanSerisiOzeti.Count == 0)
            {
                sb.AppendLine("Zaman serisi özeti bu koşu için ölçülemedi.");
            }
            else
            {
                sb.AppendLine("Koşu " + p.ZamanSerisiOzeti.Count +
                              " eşit dilime bölünmüştür (ham örnek serisi değil, dilim ortalamalarıdır).");
                sb.AppendLine();
                sb.AppendLine("| # | Ort. eşzamanlı | Ort. tps | Ort. gecikme (ms) | Örnek |");
                sb.AppendLine("|---|---|---|---|---|");

                foreach (YoraZamanDilimi d in p.ZamanSerisiOzeti)
                {
                    sb.AppendLine("| " + d.Sira + " | " + Ondalik2(d.OrtalamaEszamanli) + " | " +
                                  Ondalik(d.OrtalamaTps) + " | " + Ondalik2(d.OrtalamaGecikmeMs) + " | " +
                                  d.OrnekSayisi + " |");
                }
            }

            sb.AppendLine();
        }

        // =====================================================================
        // 3. Gecikme ve Kuyruk Davranışı
        // =====================================================================

        private static void Bolum3(StringBuilder sb, YoraRaporPaketi p)
        {
            sb.AppendLine("## 3. Gecikme ve Kuyruk Davranışı");
            sb.AppendLine();

            sb.AppendLine("| Ölçüm | Değer |");
            sb.AppendLine("|---|---|");
            sb.AppendLine("| En düşük saniyelik ortalama gecikme | " + Ms(p.MinGecikmeMs) + " |");
            sb.AppendLine("| Ortalama gecikme | " + Ms(p.OrtalamaGecikmeMs) + " |");
            sb.AppendLine("| P95 gecikme | " + Ms(p.P95GecikmeMs) + " |");
            sb.AppendLine("| P99 gecikme | " + Ms(p.P99GecikmeMs) + " |");
            sb.AppendLine("| Ölçülen en yüksek gecikme | " + Ms(p.MaksGecikmeMs) + " |");
            sb.AppendLine("| Maksimum kuyruk derinliği | " + Say(p.MaksKuyrukDerinligi) + " |");
            sb.AppendLine("| Maksimum CPU | " + Yuzde(p.MaksCpuYuzde) + " |");

            sb.AppendLine();
            sb.AppendLine("Gecikme değerleri saniyelik örneklerin ortalamaları üzerinden hesaplanmıştır; " +
                          "tekil işlem süreleri kalıcı olarak tutulmadığı için bunlar dağılımın kendisi " +
                          "değil, saniyelik ortalamaların dağılımıdır.");

            sb.AppendLine();

            if (!p.MaksKuyrukDerinligi.HasValue)
            {
                sb.AppendLine("**Kuyruk derinliği bu koşuda ölçülmedi:** `YoraMetrikOrnekleri` şemasında " +
                              "`KuyrukDerinligi` kolonu bulunmamaktadır; değer yalnızca canlı RAM/SignalR " +
                              "akışında taşınır ve kapanış serisine girmez. Bu, kuyruk birikmediği anlamına " +
                              "**gelmez**; ölçülmediği anlamına gelir.");
            }

            sb.AppendLine();
            sb.AppendLine(GecikmeCumlesi(p));
            sb.AppendLine();
        }

        // =====================================================================
        // 4. Eşzamanlılık ve Kilitleme Bulguları
        // =====================================================================

        private static void Bolum4(StringBuilder sb, YoraRaporPaketi p)
        {
            sb.AppendLine("## 4. Eşzamanlılık ve Kilitleme Bulguları");
            sb.AppendLine();

            sb.AppendLine("Ölçülen toplam deadlock / zaman aşımı olayı: **" + Say(p.ToplamDeadlock) + "**. " +
                          "Bu sayaç kümülatiftir ve yeniden deneme hakkı tükenmiş işlemleri de kapsar.");

            sb.AppendLine();

            int br08 = BrSayisi(p, "BR-08");
            int br04 = BrSayisi(p, "BR-04");

            sb.AppendLine("Atomik kontenjan sınırı (`UPDATE ... WHERE DoluKontenjan < Kontenjan`) tarafından " +
                          "reddedilen istek sayısı [BR-08]: **" + br08 + "**. Mükerrer seçim reddi [BR-04]: **" +
                          br04 + "**.");

            sb.AppendLine();

            if (p.HataBrDagilimi != null && p.HataBrDagilimi.Count > 0)
            {
                sb.AppendLine("### İş kuralı reddi dağılımı");
                sb.AppendLine();
                sb.AppendLine("| Kural | Sayı |");
                sb.AppendLine("|---|---|");

                foreach (KeyValuePair<string, int> kv in p.HataBrDagilimi.OrderByDescending(x => x.Value))
                {
                    sb.AppendLine("| " + kv.Key + " | " + kv.Value + " |");
                }
            }
            else
            {
                sb.AppendLine("Bu koşuda BR kodu taşıyan iş kuralı reddi kaydedilmedi.");
            }

            sb.AppendLine();
            sb.AppendLine(KilitlemeCumlesi(p, br08));
            sb.AppendLine();
        }

        // =====================================================================
        // 5. İş Kuralı Doğrulama Sonuçları
        // =====================================================================

        private static void Bolum5(StringBuilder sb, YoraRaporPaketi p)
        {
            sb.AppendLine("## 5. İş Kuralı Doğrulama Sonuçları");
            sb.AppendLine();

            if (p.SenaryoSonuclari == null || p.SenaryoSonuclari.Count == 0)
            {
                sb.AppendLine("Bu koşuda kayda geçen senaryo çalıştırması bulunmamaktadır. Yukarıdaki iş " +
                              "kuralı reddi dağılımı kör yük üreticisinden gelmektedir; senaryo bazlı " +
                              "doğrulama yapılmamıştır.");
                sb.AppendLine();
                return;
            }

            foreach (YoraSenaryoSonucu s in p.SenaryoSonuclari)
            {
                if (s == null)
                {
                    continue;
                }

                string baslik = (s.Ad ?? s.Kod ?? "(adsız senaryo)");
                if (!string.IsNullOrWhiteSpace(s.FazKodu))
                {
                    baslik += " — " + s.FazKodu.Trim();
                }

                sb.AppendLine("### " + baslik);
                sb.AppendLine();
                sb.AppendLine("- Kod: `" + (s.Kod ?? Olculmemis) + "`");
                sb.AppendLine("- Sonuç: **" + (s.Basarili ? "doğrulandı" : "doğrulanamadı") + "**");
                sb.AppendLine("- Ölçülen süre: " + s.SureMs.ToString("N0", Kultur) + " ms");

                if (!s.Basarili && !string.IsNullOrWhiteSpace(s.HataMesaji))
                {
                    sb.AppendLine("- Gerekçe: " + TekSatir(s.HataMesaji));
                }

                if (s.Bulgular != null && s.Bulgular.Count > 0)
                {
                    sb.AppendLine();
                    sb.AppendLine("Bulgular:");
                    sb.AppendLine();

                    foreach (string bulgu in s.Bulgular)
                    {
                        if (!string.IsNullOrWhiteSpace(bulgu))
                        {
                            sb.AppendLine("- " + TekSatir(bulgu));
                        }
                    }
                }

                sb.AppendLine();
            }

            if (!YoraSimSecimServisi.BR32_UYGULANDI)
            {
                sb.AppendLine("**[BR-32] (geçilmiş ders reddi) bu koşuda UYGULANMAMIŞTIR.** Gölge şemada " +
                              "`YoraSimOgrenciler.BasariliDersKodlari` kolonu bulunmadığı için kural " +
                              "simüle edilememiştir; yokluğu bir başarı bulgusu olarak okunamaz.");
                sb.AppendLine();
            }
        }

        // =====================================================================
        // 6. Güvenlik Katmanı Gözlemleri
        // =====================================================================

        private static void Bolum6(StringBuilder sb, YoraRaporPaketi p)
        {
            sb.AppendLine("## 6. Güvenlik Katmanı Gözlemleri");
            sb.AppendLine();

            bool veriVar = p.ReddedilenDenemeSayisi.HasValue || p.UretilenIslemLoglariKaydi.HasValue;

            if (!veriVar)
            {
                sb.AppendLine("Bu koşuda güvenlik senaryosu logu veya ölçümü bulunamadı; güvenlik katmanı " +
                              "hakkında bu veriyle bir gözlem yapılamaz.");
                sb.AppendLine();
                return;
            }

            sb.AppendLine("| Ölçüm | Değer |");
            sb.AppendLine("|---|---|");
            sb.AppendLine("| Reddedilen saldırı/yetkisiz erişim denemesi | " + Say(p.ReddedilenDenemeSayisi) + " |");
            sb.AppendLine("| Çekirdeğin ürettiği gerçek `IslemLoglari` kaydı | " +
                          Say(p.UretilenIslemLoglariKaydi) + " |");

            if (p.ReddedilenTipDagilimi != null && p.ReddedilenTipDagilimi.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("| Tip | Sayı |");
                sb.AppendLine("|---|---|");

                foreach (KeyValuePair<string, int> kv in p.ReddedilenTipDagilimi.OrderByDescending(x => x.Value))
                {
                    sb.AppendLine("| " + kv.Key + " | " + kv.Value + " |");
                }
            }

            sb.AppendLine();
            sb.AppendLine("`IslemLoglari` kayıtlarını YORA üretmemiştir; bunlar çağrılan gerçek çekirdek " +
                          "kodun kendi denetim çağrılarından doğmuştur. YORA bu tabloyu yalnızca okur.");
            sb.AppendLine();
            sb.AppendLine("Bu bölüm yalnızca bu koşuda ölçülen davranışı tanımlar; sistemin genel güvenlik " +
                          "durumu hakkında bir hüküm içermez.");
            sb.AppendLine();
        }

        // =====================================================================
        // 7. Darboğaz Tespitleri ve Optimizasyon Önerileri
        // =====================================================================

        private static void Bolum7(StringBuilder sb, YoraRaporPaketi p)
        {
            sb.AppendLine("## 7. Darboğaz Tespitleri ve Optimizasyon Önerileri");
            sb.AppendLine();
            sb.AppendLine("Aşağıdaki maddeler kural tabanlıdır: eşikleri kodda yazılıdır ve aynı ölçümlerle " +
                          "aynı sonucu verir. Hiçbiri bir model çıkarımı değildir ve tümü gerçek şemada " +
                          "**doğrulanmalıdır**.");
            sb.AppendLine();

            var maddeler = new List<string>();

            if (p.ToplamDeadlock.HasValue && p.ToplamDeadlock.Value > 0)
            {
                maddeler.Add("Koşuda " + p.ToplamDeadlock.Value + " deadlock/zaman aşımı ölçüldü. " +
                             "`YoraSimSecimleri` üzerindeki `IX_YoraSimSecimleri_Kosu_Ders` indeksi " +
                             "`DurumID` ve `AktifMi` kolonlarını INCLUDE edecek şekilde kapsayıcı indekse " +
                             "çevrilerek mükerrer/kredi sorgularının anahtar aramasından (key lookup) " +
                             "kurtarılması, kilit tutma süresini kısaltabilir — doğrulanmalı.");
            }

            if (p.MaksGecikmeMs.HasValue && p.MaksGecikmeMs.Value >= GecikmeDikkatEsigiMs)
            {
                maddeler.Add("Ölçülen en yüksek gecikme " + p.MaksGecikmeMs.Value + " ms ile " +
                             GecikmeDikkatEsigiMs + " ms eşiğinin üzerindedir. Zincirdeki Adım 8 (saat " +
                             "çakışması) `YoraSimDersSaatleri` tablosunu `IX_YoraSimDersSaatleri_DersID` " +
                             "üzerinden döver; bu indekse `Gun`, `BaslangicSaati` ve `BitisSaati` " +
                             "kolonlarının INCLUDE edilmesi kapsayıcı hale getirir — doğrulanmalı.");
            }

            if (p.Ortam != null && p.Ortam.MaxPoolSize.HasValue &&
                p.Ortam.MaksimumDbEszamanli >= p.Ortam.MaxPoolSize.Value)
            {
                maddeler.Add("DB kapısı kapasitesi (" + p.Ortam.MaksimumDbEszamanli + ") connectionString " +
                             "Max Pool Size değerine (" + p.Ortam.MaxPoolSize.Value + ") eşit veya ondan " +
                             "büyüktür. Bu yapılandırmada havuz tükenmesi (\"Timeout expired\") ölçülen yük " +
                             "davranışını değil aracın kendi sınırını yansıtır; `Yora.MaksimumDbEszamanli` " +
                             "düşürülmelidir.");
            }

            if (p.BasariOrani.HasValue && p.BasariOrani.Value < BasariOraniDusukEsigi)
            {
                maddeler.Add("Başarı oranı " + Oran(p.BasariOrani) + " ile %" +
                             (BasariOraniDusukEsigi * 100).ToString("N0", Kultur) + " eşiğinin altındadır. " +
                             "Reddedilen işlemlerin çoğunluğu iş kuralı reddi mi (Seviye 2) yoksa altyapı " +
                             "hatası mı (Seviye 3) olduğu 4. bölümdeki dağılımdan ayrıştırılmalı; ikisi " +
                             "farklı sonuçlardır.");
            }

            if (p.DusurulenLogKaydiSayisi > 0)
            {
                maddeler.Add("Log kuyruğunda " + p.DusurulenLogKaydiSayisi + " kayıt taşma nedeniyle " +
                             "düşürüldü. `YoraSabitler.LogKuyrukBoyutu` yükseltilmeli veya tahliye " +
                             "periyodu kısaltılmalıdır; aksi hâlde yüksek yükte rapor girdisi eksilir.");
            }

            if (p.EnSikHatalar != null && p.EnSikHatalar.Count > 0)
            {
                YoraHataMesajOzeti enSik = p.EnSikHatalar[0];
                maddeler.Add("En sık kaydedilen olay (" + enSik.Sayi + " kez, seviye " + enSik.Seviye + "): " +
                             TekSatir(enSik.Mesaj) + " Bu olayın hangi zincir adımından doğduğu " +
                             "izlenmelidir.");
            }

            if (maddeler.Count == 0)
            {
                sb.AppendLine("Kural tabanlı eşiklerin hiçbiri bu koşuda aşılmadı. Bu, darboğaz olmadığı " +
                              "anlamına gelmez; yalnızca kodda tanımlı eşiklerin tetiklenmediği anlamına gelir.");
            }
            else
            {
                foreach (string madde in maddeler)
                {
                    sb.AppendLine("- " + madde);
                }
            }

            sb.AppendLine();
        }

        // =====================================================================
        // 8. Ölçüm Sınırlılıkları ve Geçerlilik Notu  (ZORUNLU — yumuşatılamaz)
        // =====================================================================

        private static void Bolum8(StringBuilder sb, YoraRaporPaketi p)
        {
            sb.AppendLine("## 8. Ölçüm Sınırlılıkları ve Geçerlilik Notu");
            sb.AppendLine();

            sb.AppendLine("**Bu test gölge tablolarda koşmuştur.** Tüm yazma işlemleri `dbo.YoraSim*` / " +
                          "`dbo.Yora*` ön ekli izole tablolarda gerçekleşmiştir; gerçek üretim tablolarına " +
                          "(`DersSecimleri`, `Dersler`, `Ogrenciler`, `IslemLoglari` …) tek satır " +
                          "yazılmamıştır.");
            sb.AppendLine();

            sb.AppendLine("**Gölge şema gerçek şemanın birebir kopyası değildir.** İndeks kümesi, tablo " +
                          "boyutu, veri dağılımı ve dolayısıyla sorgu planları ile istatistik davranışı " +
                          "**BİREBİR AYNI DEĞİLDİR**. Somut farklar:");
            sb.AppendLine();
            sb.AppendLine("- Gölge tablolarda gerçek tablolara **yabancı anahtar (FK) yoktur**; izolasyon " +
                          "kasıtlıdır ama FK doğrulama maliyeti de ölçüme girmemiştir.");
            sb.AppendLine("- `YoraSimDersler` üzerinde gerçek `Dersler` tablosunda **bulunmayan** bir CHECK " +
                          "kısıtı vardır (`DoluKontenjan <= Kontenjan`).");
            sb.AppendLine("- Gölge tablolar tek koşuluk veri taşır; gerçek tabloların satır sayısı ve " +
                          "kardinalitesi farklıdır, bu da optimizatörün indeks seçimini değiştirir.");
            sb.AppendLine("- Gölge şemada `OrtakMi` ve `BasariliDersKodlari` kolonları yoktur; ilgili kural " +
                          "dalları ya daha katı çalışmış ya da hiç çalışmamıştır.");
            sb.AppendLine();

            sb.AppendLine("**Bu nedenle bu rapordaki gecikme, darboğaz ve indeks bulguları gerçek şemaya " +
                          "taşınırken yeniden doğrulanmalıdır.** 7. bölümdeki hiçbir öneri, gerçek şemada " +
                          "ölçüm tekrarlanmadan uygulanmamalıdır.");
            sb.AppendLine();

            sb.AppendLine("Sahne olan diğer unsurlar: sanal kullanıcılar gerçek HTTP oturumu değil süreç içi " +
                          "iş parçacıklarıdır; kontenjanlar senaryolar için önceden ayarlanmıştır. Buna " +
                          "karşılık eşzamanlılık, `UPDLOCK/HOLDLOCK` kilitleri, atomik kontenjan " +
                          "`UPDATE`'i, deadlock yeniden denemesi, kredi limiti, saat çakışması ve ölçülen " +
                          "süreler gerçektir.");
            sb.AppendLine();

            var eksikler = new List<string>();
            if (!p.MaksKuyrukDerinligi.HasValue) eksikler.Add("maksimum kuyruk derinliği");
            if (!p.MaksCpuYuzde.HasValue) eksikler.Add("CPU kullanımı");
            if (!p.P99GecikmeMs.HasValue) eksikler.Add("P99 gecikme");
            if (!p.ToplamSureSn.HasValue) eksikler.Add("toplam koşu süresi");
            if (!p.BasariOrani.HasValue) eksikler.Add("başarı oranı");

            if (eksikler.Count > 0)
            {
                sb.AppendLine("**Bu koşuda ölçülemeyen metrikler:** " + string.Join(", ", eksikler) +
                              ". Bu metrikler rapor boyunca \"" + Olculmemis + "\" ile gösterilmiştir ve " +
                              "hiçbir yargıya temel alınmamıştır.");
                sb.AppendLine();
            }

            if (p.DusurulenLogKaydiSayisi > 0)
            {
                sb.AppendLine("**Veri kaybı:** log kuyruğu taşması nedeniyle **" + p.DusurulenLogKaydiSayisi +
                              "** kayıt veritabanına hiç ulaşamadan düşürülmüştür. 4. ve 7. bölümdeki log " +
                              "tabanlı sayımlar bu ölçüde eksiktir.");
                sb.AppendLine();
            }
            else
            {
                sb.AppendLine("Log kuyruğunda taşma nedeniyle düşürülen kayıt yoktur (0).");
                sb.AppendLine();
            }

            sb.AppendLine("**Bütünlük kanıtı.** " + ButunlukCumlesi(p));
            sb.AppendLine();

            if (p.GercekTabloFarki != null && p.GercekTabloFarki.Count > 0)
            {
                sb.AppendLine("| Gerçek tablo ölçümü | Koşu öncesi/sonrası fark |");
                sb.AppendLine("|---|---|");

                foreach (KeyValuePair<string, long> kv in p.GercekTabloFarki)
                {
                    sb.AppendLine("| " + kv.Key + " | " + kv.Value.ToString("N0", Kultur) + " |");
                }

                sb.AppendLine();
            }
        }

        // =====================================================================
        // 9. Sonraki Adımlar
        // =====================================================================

        private static void Bolum9(StringBuilder sb, YoraRaporPaketi p)
        {
            sb.AppendLine("## 9. Sonraki Adımlar");
            sb.AppendLine();

            var adimlar = new List<string>();

            adimlar.Add("7. bölümdeki indeks önerilerini gerçek şemada, gerçek veri hacmiyle ve " +
                        "gerçek sorgu planlarıyla doğrula; gölge ölçümü tek başına gerekçe sayma.");

            if (p.ToplamDeadlock.HasValue && p.ToplamDeadlock.Value > 0)
            {
                adimlar.Add("Deadlock grafiğini (SQL Server extended events) açıp " + p.ToplamDeadlock.Value +
                            " olayın hangi kilit çiftinden doğduğunu tespit et.");
            }

            if (!p.MaksKuyrukDerinligi.HasValue)
            {
                adimlar.Add("`YoraMetrikOrnekleri` şemasına `KuyrukDerinligi` kolonunu ekle; kuyruk " +
                            "davranışı şu anda kapanış raporunda hiç ölçülemiyor.");
            }

            if (!YoraSimSecimServisi.BR32_UYGULANDI)
            {
                adimlar.Add("`YoraSimOgrenciler` tablosuna `BasariliDersKodlari` kolonunu ekleyip [BR-32] " +
                            "zincir adımını simülasyona dahil et; kural şu anda hiç doğrulanmıyor.");
            }

            if (p.DusurulenLogKaydiSayisi > 0)
            {
                adimlar.Add("Log kuyruğu kapasitesini yükselt; bu koşuda " + p.DusurulenLogKaydiSayisi +
                            " kayıt kaybedildi ve sayımlar eksik kaldı.");
            }

            if (p.SenaryoSonuclari != null && p.SenaryoSonuclari.Any(s => s != null && !s.Basarili))
            {
                adimlar.Add("Doğrulanamayan senaryoları (5. bölüm) tek tek tekrar çalıştır; " +
                            "\"doğrulanamadı\" sonucu ölçüm eksikliği de olabilir, gerçek bir kural " +
                            "ihlali de.");
            }

            int say = 0;
            foreach (string adim in adimlar)
            {
                say++;
                if (say > 5)
                {
                    break;
                }

                sb.AppendLine(say + ". " + adim);
            }

            sb.AppendLine();
        }

        // =====================================================================
        // Kural tabanli degerlendirme cumleleri
        // =====================================================================

        private static string DoygunlukCumlesi(YoraRaporPaketi p)
        {
            if (p.Ortam == null || !p.MaksEszamanli.HasValue || p.Ortam.MaksimumEszamanli <= 0)
            {
                return "Doygunluk değerlendirmesi için gereken tavan veya eşzamanlılık ölçümü eksik.";
            }

            decimal oran = (decimal)p.MaksEszamanli.Value * 100m / p.Ortam.MaksimumEszamanli;

            return "Ölçülen en yüksek eşzamanlılık, yapılandırılmış tavanın %" +
                   Math.Round(oran, 1).ToString("0.#", Kultur) + "'ine karşılık gelir. " +
                   (oran >= KapiDoygunlukEsigiYuzde
                       ? "Tavana yaklaşıldığı için ölçülen gecikmeler aracın kendi sınırını da içeriyor olabilir; " +
                         "tavan yükseltilerek ölçüm tekrarlanmalı."
                       : "Tavan bu koşuda sınırlayıcı olmamıştır.");
        }

        private static string GecikmeCumlesi(YoraRaporPaketi p)
        {
            if (!p.P95GecikmeMs.HasValue)
            {
                return "P95 gecikme ölçülemediği için gecikme davranışı hakkında kural tabanlı bir " +
                       "değerlendirme yapılmadı.";
            }

            return "P95 gecikme " + p.P95GecikmeMs.Value + " ms" +
                   (p.MaksGecikmeMs.HasValue ? "; ölçülen tepe " + p.MaksGecikmeMs.Value + " ms" : string.Empty) +
                   ". " +
                   (p.P95GecikmeMs.Value >= GecikmeDikkatEsigiMs
                       ? "Değer " + GecikmeDikkatEsigiMs + " ms eşiğinin üzerindedir; 7. bölümdeki indeks " +
                         "önerileri bu bulguya dayanır."
                       : "Değer " + GecikmeDikkatEsigiMs + " ms eşiğinin altındadır.");
        }

        private static string KilitlemeCumlesi(YoraRaporPaketi p, int br08)
        {
            if (br08 > 0)
            {
                return "Atomik sınır çalışmıştır: " + br08 + " istek, koşul ile `UPDATE`'in aynı ifadede " +
                       "olması sayesinde kontenjan dolduktan sonra reddedilmiştir. Bu, koşullu güncellemenin " +
                       "TOCTOU açığını kapattığının ölçülmüş kanıtıdır.";
            }

            if (p.ToplamDeadlock.HasValue && p.ToplamDeadlock.Value == 0)
            {
                return "Bu koşuda ne kontenjan reddi ne de deadlock ölçüldü; kilitleme davranışı baskı " +
                       "altında sınanmamış olabilir. Yük seviyesi yükseltilerek ölçüm tekrarlanmalı.";
            }

            return "Kontenjan reddi ölçülmedi; kilitleme davranışı hakkındaki bulgular yalnızca deadlock " +
                   "sayacına dayanmaktadır.";
        }

        private static string ButunlukCumlesi(YoraRaporPaketi p)
        {
            if (p.GercekTabloFarki == null || p.GercekTabloFarki.Count == 0)
            {
                return "Gerçek tablo bütünlük karşılaştırması bu koşuda ölçülemedi (koşu tabanı yakalanamamış olabilir).";
            }

            bool hepsiSifir = p.GercekTabloFarki.Values.All(v => v == 0);

            if (hepsiSifir)
            {
                return "Koşu öncesi ve sonrası karşılaştırmasında gerçek tabloların satır sayıları ve " +
                       "kontenjan toplamları **değişmemiştir** (tüm farklar 0).";
            }

            return "**DİKKAT:** koşu öncesi/sonrası karşılaştırmasında gerçek tablo ölçümlerinde sıfırdan " +
                   "farklı değişim tespit edildi. Bu bulgu gizlenmemiştir; aşağıdaki fark tablosu " +
                   "incelenmelidir.";
        }

        // =====================================================================
        // Yardimcilar
        // =====================================================================

        private static int BrSayisi(YoraRaporPaketi p, string brKodu)
        {
            try
            {
                int sayi;
                if (p.HataBrDagilimi != null && p.HataBrDagilimi.TryGetValue(brKodu, out sayi))
                {
                    return sayi;
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " BrSayisi hatasi: " + ex.Message);
            }

            return 0;
        }

        private static string OlcumsuzIskelet()
        {
            var sb = new StringBuilder();

            sb.AppendLine("## 1. Yönetici Özeti");
            sb.AppendLine();
            sb.AppendLine("Bu koşu için rapor paketi bulunamadığından hiçbir metrik okunamamıştır. " +
                          "Aşağıdaki bölümler yapı gereği yazılmıştır; içerikleri ölçüm yokluğundan boştur.");
            sb.AppendLine();

            string[] basliklar =
            {
                "2. Yük Profili ve Doygunluk Analizi",
                "3. Gecikme ve Kuyruk Davranışı",
                "4. Eşzamanlılık ve Kilitleme Bulguları",
                "5. İş Kuralı Doğrulama Sonuçları",
                "6. Güvenlik Katmanı Gözlemleri",
                "7. Darboğaz Tespitleri ve Optimizasyon Önerileri"
            };

            foreach (string baslik in basliklar)
            {
                sb.AppendLine("## " + baslik);
                sb.AppendLine();
                sb.AppendLine("Ölçüm bulunmadığı için bu bölüm doldurulamadı.");
                sb.AppendLine();
            }

            sb.AppendLine("## 8. Ölçüm Sınırlılıkları ve Geçerlilik Notu");
            sb.AppendLine();
            sb.AppendLine("Bu test gölge tablolarda (`dbo.YoraSim*`) koşar; gölge şema gerçek üretim " +
                          "şemasının birebir kopyası değildir ve indeks/istatistik davranışı birebir aynı " +
                          "değildir. Bu koşuda hiçbir ölçüm okunamadığı için raporun geçerliliği yoktur; " +
                          "koşu tekrarlanmalıdır.");
            sb.AppendLine();
            sb.AppendLine("## 9. Sonraki Adımlar");
            sb.AppendLine();
            sb.AppendLine("1. Koşuyu tekrar çalıştır ve rapor paketinin temizlikten ÖNCE dondurulduğunu doğrula.");

            return sb.ToString().Trim();
        }

        private static string TekSatir(string metin)
        {
            if (string.IsNullOrWhiteSpace(metin))
            {
                return Olculmemis;
            }

            return metin.Replace("\r", " ").Replace("\n", " ").Replace("|", "/").Trim();
        }

        private static string Say(int? deger)
        {
            return deger.HasValue ? deger.Value.ToString("N0", Kultur) : Olculmemis;
        }

        /// <summary>
        /// <c>long</c> icin AYRI AD tasir (asiri yukleme DEGIL): duz bir
        /// <c>int</c> argumani hem <c>int?</c> hem <c>long</c> asiri yuklemesine
        /// esit uzaklikta oldugu icin cagri BELIRSIZ kalirdi.
        /// </summary>
        private static string SayUzun(long deger)
        {
            return deger.ToString("N0", Kultur);
        }

        private static string Ms(int? deger)
        {
            return deger.HasValue ? deger.Value.ToString("N0", Kultur) + " ms" : Olculmemis;
        }

        private static string Sn(double? deger)
        {
            return deger.HasValue ? deger.Value.ToString("0.#", Kultur) + " sn" : Olculmemis;
        }

        private static string Ondalik(decimal? deger)
        {
            return deger.HasValue ? Math.Round(deger.Value, 2).ToString("0.##", Kultur) : Olculmemis;
        }

        private static string Ondalik2(double? deger)
        {
            return deger.HasValue ? Math.Round(deger.Value, 2).ToString("0.##", Kultur) : Olculmemis;
        }

        private static string Yuzde(decimal? deger)
        {
            return deger.HasValue ? "%" + Math.Round(deger.Value, 1).ToString("0.#", Kultur) : Olculmemis;
        }

        private static string Oran(double? oran)
        {
            return oran.HasValue ? "%" + Math.Round(oran.Value * 100d, 1).ToString("0.#", Kultur) : Olculmemis;
        }

        private static CultureInfo KulturCoz()
        {
            try
            {
                return CultureInfo.GetCultureInfo("tr-TR");
            }
            catch (Exception ex)
            {
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI +
                    " tr-TR kulturu bulunamadi, Invariant kullaniliyor: " + ex.Message);
                return CultureInfo.InvariantCulture;
            }
        }
    }
}
