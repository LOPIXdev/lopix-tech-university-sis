using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using System.Web.Hosting;
using OBSbbs.Yeda.Models;

namespace OBSbbs.Yeda.Services
{
    /// <summary>
    /// Seans notu akisinin beyni: gozlem paketi + sohbet gecmisini modele
    /// "NOT ÜRET" talimatiyla gonderir, donen satirlari
    /// <see cref="NotVerisi"/>'ye ayristirir ve (istenirse) Notion yazimini
    /// ARKA PLANDA baslatir.
    ///
    /// <para>
    /// KULLANICIYI BEKLETMEZ: Notion yazimi
    /// <see cref="NotionaYazFireAndForget"/> ile istek bittikten sonra
    /// calisir; controller not hazir olur olmaz doner.
    /// </para>
    ///
    /// SOZLESME: Hicbir metodu exception firlatmaz. Tamamen RAM tabanlidir.
    /// </summary>
    public static class SeansOzetServisi
    {
        /// <summary>Modele RAG eslesmesi icin verilen sabit sorgu.</summary>
        private const string RagSorgusu = "seans özeti";

        /// <summary>Modelin talimata uymadigi durumda kullanilan baslik.</summary>

        /// <summary>Ayristirilamayan cevapta teknik detay yerine yazilan metin.</summary>

        /// <summary>
        /// Nota alinacak en fazla islem. Persona da modele "en fazla 6 islem"
        /// diyor; bu, modelin talimati asmasi halinde devreye giren kod
        /// tarafindaki karsiligidir.
        /// </summary>
        private const int MaxIslem = 6;

        // --- Ayristirma etiketleri ---
        // Model ASCII bicimi ("BASLIK:") yazmakla yukumludur, ama Turkce
        // klavyeli bir modelin "BAŞLIK:" / "TEKNİK:" yazmasi cok olasidir;
        // ikisi de kabul edilir. Karsilastirma ORDINAL yapilir: Turkce
        // I/i donusumu kulturel karsilastirmada tuzak uretir.
        private static readonly string[] BaslikEtiketleri = { "BASLIK:", "BAŞLIK:" };
        private static readonly string[] IslemEtiketleri = { "ISLEM:", "İSLEM:", "İŞLEM:", "ISLEM :" };
        private static readonly string[] TeknikEtiketleri = { "TEKNIK:", "TEKNİK:" };
        private static readonly string[] KaynakEtiketleri = { "KAYNAK:" };

        /// <summary>
        /// Modelden bir seans notu uretir ve ayristirir.
        /// AI cagrisi basarisiz olursa null doner (cagiran karar verir).
        /// </summary>
        /// <param name="sohbetGecmisi">
        /// Istemciden gelen sohbet satirlari. null/bos olabilir.
        /// </param>
        public static async Task<NotVerisi> NotUretAsync(List<string> sohbetGecmisi)
        {
            string language = Ui.Language;
            try
            {
                // (a) Cift kanalli gozlem paketi. Topla() kendi hatalarini yutar.
                GozlemPaketi paket = DataFusionService.Topla(RagSorgusu);

                // (b) Kullanici metni: paket + sohbet gecmisi + talimat.
                string kullaniciMetni = KullaniciMetniniKur(paket, sohbetGecmisi);

                // (c) Modele sor. Paketi ZATEN kurduk; SorAsync yerine
                //     HazirMetinleSorAsync kullanilir ki paket iki kez gitmesin.
                AiCevap cevap = await YedaAiService
                    .HazirMetinleSorAsync(kullaniciMetni)
                    .ConfigureAwait(false);

                // (d) Basarisizsa null.
                if (cevap == null || !cevap.Basarili || string.IsNullOrWhiteSpace(cevap.Metin))
                {
                    return null;
                }

                // (e) Satir satir ayristir.
                NotVerisi not = CevabiAyristir(cevap.Metin, language);

                // (f) Tarih onekini KOD tarafinda ekle; modele guvenilmez.
                not.Baslik = DateTime.Now.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) +
                             " — " + not.Baslik;

                return not;
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("[YEDA][NOT] NotUretAsync beklenmeyen hata: " + ex.GetType().Name);
                return null;
            }
        }

        /// <summary>
        /// Notion yazimini ARKA PLANDA baslatir ve hemen doner.
        /// <paramref name="geriBildirim"/> yazim bittiginde (basarili ya da
        /// degil) cagrilir; null olabilir.
        /// </summary>
        public static void NotionaYazFireAndForget(NotVerisi not, Action<NotionSonuc> geriBildirim)
        {
            try
            {
                if (not == null || not.Islemler == null || not.Islemler.Count == 0)
                {
                    return;
                }

                // Blok ARKA PLANDA degil BURADA kurulur: ucuz bir islem ve
                // boylece arka plan isi yalnizca ag cagrisindan ibaret kalir.
                object blok = MarkdownNotionCevirici.NotBlokuOlustur(not.Baslik, not.Islemler);

                HostingEnvironment.QueueBackgroundWorkItem(async iptal =>
                {
                    NotionSonuc sonuc;

                    try
                    {
                        sonuc = await NotionClient
                            .BloklariEkleAsync(new List<object> { blok })
                            .ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        // NotionClient zaten yutar; bu ikinci savunma katmanidir.
                        Trace.TraceWarning("[YEDA][NOT] Arka plan Notion yazimi hatasi: " +
                            ex.GetType().Name);

                        sonuc = new NotionSonuc
                        {
                            Basarili = false,
                            HataTipi = NotionSonuc.HataApi,
                            HataMesaji = "Notion yazımı tamamlanamadı."
                        };
                    }

                    try
                    {
                        if (geriBildirim != null)
                        {
                            geriBildirim(sonuc);
                        }
                    }
                    catch (Exception ex)
                    {
                        Trace.TraceWarning("[YEDA][NOT] Notion geri bildirimi hatasi: " +
                            ex.GetType().Name);
                    }
                });
            }
            catch (Exception ex)
            {
                // QueueBackgroundWorkItem barindirma ortami disinda
                // InvalidOperationException atabilir; not akisi bundan etkilenmez.
                Trace.TraceWarning("[YEDA][NOT] Arka plan isi kuyruga alinamadi: " +
                    ex.GetType().Name);
            }
        }

        // ---------------------------------------------------------------------
        // Yardimcilar
        // ---------------------------------------------------------------------

        /// <summary>
        /// Paket metni + sohbet gecmisi + NOT ÜRET talimatini birlestirir.
        /// </summary>
        private static string KullaniciMetniniKur(GozlemPaketi paket, List<string> sohbetGecmisi)
        {
            var sb = new StringBuilder();

            sb.Append(DataFusionService.PaketiMetneCevir(paket));
            sb.Append(Environment.NewLine).Append(Environment.NewLine);
            sb.Append("## SOHBET GEÇMİŞİ").Append(Environment.NewLine);

            if (sohbetGecmisi != null)
            {
                for (int i = 0; i < sohbetGecmisi.Count; i++)
                {
                    string satir = sohbetGecmisi[i];

                    if (!string.IsNullOrWhiteSpace(satir))
                    {
                        sb.Append(satir.Trim()).Append(Environment.NewLine);
                    }
                }
            }

            sb.Append(Environment.NewLine);
            sb.Append("## TALİMAT").Append(Environment.NewLine);
            sb.Append("NOT ÜRET");

            return sb.ToString();
        }

        /// <summary>
        /// Model cevabini satir satir gezen basit durum makinesi.
        /// Bir ISLEM satiri yeni maddeyi acar; TEKNIK ve KAYNAK satirlari
        /// O AN ACIK olan maddeye yazilir.
        /// Hicbir ISLEM satiri yakalanamazsa TUM METIN tek bir maddeye konur.
        /// </summary>
        private static NotVerisi CevabiAyristir(string metin, string language)
        {
            var not = new NotVerisi();
            string yedekBaslik = Ui.Text("Yeda.SessionNote", language);
            string baslik = null;
            IslemMaddesi acikMadde = null;

            string[] satirlar = (metin ?? string.Empty)
                .Replace("\r\n", "\n")
                .Replace('\r', '\n')
                .Split('\n');

            for (int i = 0; i < satirlar.Length; i++)
            {
                string satir = SatiriTemizle(satirlar[i]);

                if (satir.Length == 0)
                {
                    continue;
                }

                string deger;

                if (EtiketiAyikla(satir, BaslikEtiketleri, out deger))
                {
                    if (baslik == null && deger.Length > 0)
                    {
                        baslik = deger;
                    }
                    continue;
                }

                if (EtiketiAyikla(satir, IslemEtiketleri, out deger))
                {
                    // Onceki madde kapanir, yenisi acilir.
                    MaddeyiEkle(not, acikMadde);
                    acikMadde = new IslemMaddesi { Aciklama = deger };
                    continue;
                }

                if (EtiketiAyikla(satir, TeknikEtiketleri, out deger))
                {
                    // Bir onceki ISLEM'e ait oldugu varsayilir. Acik madde
                    // yoksa (model TEKNIK'i once yazdiysa) satir atilir.
                    if (acikMadde != null && string.IsNullOrWhiteSpace(acikMadde.TeknikDetay))
                    {
                        acikMadde.TeknikDetay = deger;
                    }
                    continue;
                }

                if (EtiketiAyikla(satir, KaynakEtiketleri, out deger))
                {
                    if (acikMadde != null && string.IsNullOrWhiteSpace(acikMadde.KaynakReferans))
                    {
                        acikMadde.KaynakReferans = deger;
                    }
                    continue;
                }

                // Etiketsiz satir: onceki etiketin devami sayilir (model
                // uzun bir aciklamayi alt satira tasimis olabilir).
                DevamSatiriniEkle(acikMadde, satir);
            }

            // Dongu sonunda acik kalan madde de listeye girer.
            MaddeyiEkle(not, acikMadde);

            // Model talimata hic uymadiysa: ham metni TEK madde yap.
            if (not.Islemler.Count == 0)
            {
                not.Baslik = yedekBaslik;
                not.Islemler.Add(new IslemMaddesi
                {
                    Aciklama = (metin ?? string.Empty).Trim(),
                    TeknikDetay = Ui.Text("Yeda.NoteUnstructured", language),
                    KaynakReferans = null
                });

                return not;
            }

            not.Baslik = string.IsNullOrWhiteSpace(baslik) ? yedekBaslik : baslik;
            return not;
        }

        /// <summary>
        /// Aciklamasi dolu maddeyi listeye ekler. <see cref="MaxIslem"/>
        /// asildiysa sessizce atilir.
        /// </summary>
        private static void MaddeyiEkle(NotVerisi not, IslemMaddesi madde)
        {
            if (madde == null || string.IsNullOrWhiteSpace(madde.Aciklama))
            {
                return;
            }

            if (not.Islemler.Count >= MaxIslem)
            {
                return;
            }

            not.Islemler.Add(madde);
        }

        /// <summary>
        /// Etiketsiz devam satirini o an acik olan maddenin EN SON doldurulmus
        /// alanina ekler. Acik madde yoksa satir yok sayilir.
        /// </summary>
        private static void DevamSatiriniEkle(IslemMaddesi madde, string satir)
        {
            if (madde == null)
            {
                return;
            }

            if (!string.IsNullOrWhiteSpace(madde.KaynakReferans))
            {
                madde.KaynakReferans += " " + satir;
            }
            else if (!string.IsNullOrWhiteSpace(madde.TeknikDetay))
            {
                madde.TeknikDetay += " " + satir;
            }
            else if (!string.IsNullOrWhiteSpace(madde.Aciklama))
            {
                madde.Aciklama += " " + satir;
            }
        }

        /// <summary>
        /// Satirin basindaki madde isaretlerini ve kalin isaretlerini atar.
        /// GEREKCE: persona "madde isareti ekleme" dese de modeller sik sik
        /// "- ISLEM: ..." veya "**ISLEM:** ..." yazar; format bu yuzden
        /// bozulmamalidir.
        /// </summary>
        private static string SatiriTemizle(string ham)
        {
            if (string.IsNullOrEmpty(ham))
            {
                return string.Empty;
            }

            string satir = ham.Trim();

            while (satir.Length > 0 &&
                   (satir[0] == '-' || satir[0] == '*' || satir[0] == '•' || satir[0] == '#'))
            {
                satir = satir.Substring(1).Trim();
            }

            return satir.Replace("**", string.Empty).Trim();
        }

        /// <summary>
        /// Satir verilen etiketlerden biriyle basliyorsa true doner ve
        /// etiketten sonraki degeri <paramref name="deger"/>'e yazar.
        /// Karsilastirma ORDINAL + buyuk harf duyarsizdir (etiketler ASCII).
        /// </summary>
        private static bool EtiketiAyikla(string satir, string[] etiketler, out string deger)
        {
            deger = string.Empty;

            for (int i = 0; i < etiketler.Length; i++)
            {
                string etiket = etiketler[i];

                if (satir.Length >= etiket.Length &&
                    satir.StartsWith(etiket, StringComparison.OrdinalIgnoreCase))
                {
                    deger = satir.Substring(etiket.Length).Trim();
                    return true;
                }
            }

            return false;
        }
    }
}
