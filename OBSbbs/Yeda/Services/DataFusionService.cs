using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using OBSbbs.Services;
using OBSbbs.Yeda.Core;
using OBSbbs.Yeda.Models;

namespace OBSbbs.Yeda.Services
{
    /// <summary>
    /// CIFT KANALLI GOZLEM KATMANI.
    /// Iki bagimsiz kaynagi tek bir baglamda birlestirir:
    ///   Kanal 1: TelemetryBuffer  -> HTTP/ag tarafi (YEDA'nin kendi telemetrisi)
    ///   Kanal 2: AiLogDispatcher  -> backend is tarafi (ana cekirdegin denetim kuyrugu)
    /// Uzerine RAG egitim seti referanslarini ekler ve modele verilecek nihai
    /// Turkce baglam metnini uretir.
    ///
    /// Tamamen RAM tabanlidir. Ana cekirdekten YALNIZCA AiLogDispatcher'i OKUR,
    /// hicbir seyini degistirmez. Hicbir metodu exception firlatmaz.
    /// </summary>
    public static class DataFusionService
    {
        /// <summary>Modele verilecek metnin ust siniri.</summary>
        private const int MaksimumMetinKarakteri = 12000;

        /// <summary>Tek bir RAG chunk'i icin karakter siniri.</summary>
        private const int ChunkKarakterSiniri = 1200;

        /// <summary>Bir chunk'i yazmaya deger kilan en dusuk kalan butce.</summary>
        private const int EnAzChunkKarakteri = 200;

        /// <summary>Denetim kaydinin Context alani icin gosterim siniri.</summary>
        private const int ContextGosterimSiniri = 300;

        // ==================================================================
        // 1) TOPLAMA
        // ==================================================================

        /// <summary>
        /// Mevcut seansin tum gozlem verisini tek pakette toplar.
        /// Herhangi bir kanal patlarsa o kanal bos kalir, digerleri yine doner.
        /// </summary>
        /// <param name="soru">Kullanicinin sorusu. Bos ise RAG aramasi yapilmaz.</param>
        /// <param name="ragAdet">Getirilecek en fazla RAG parcasi sayisi.</param>
        public static GozlemPaketi Topla(string soru, int ragAdet = 3)
        {
            var paket = new GozlemPaketi();
            paket.KullaniciSorusu = soru;

            try
            {
                paket.SeansId = YedaSeans.MevcutId();
                paket.SimuleRol = YedaSeans.MevcutRol();

                // (a) Kanal 1 — ag trafigi (en yeni ustte gelir).
                List<TelemetryEntry> ag = AgKayitlariniAl();
                paket.AgKayitlari = ag;

                // HttpContext yoksa (arka plan cagrisi) seans bilgisini kayitlardan tamamla.
                if (string.IsNullOrEmpty(paket.SeansId) && ag.Count > 0)
                {
                    paket.SeansId = ag[0].SeansId;
                }

                if (string.IsNullOrEmpty(paket.SimuleRol) && ag.Count > 0)
                {
                    paket.SimuleRol = ag[0].SimuleRol;
                }

                // (b) Kanal 2 — backend denetim loglari.
                paket.DenetimKayitlari = DenetimKayitlariniAl();

                // (c) RAG referanslari.
                paket.BilgiParcalari = BilgiParcalariniAl(soru, ag, ragAdet);

                // (d) Istatistikler.
                IstatistikHesapla(paket);
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[YEDA] DataFusionService.Topla hatasi: " + ex.Message);
            }

            return paket;
        }

        private static List<TelemetryEntry> AgKayitlariniAl()
        {
            try
            {
                List<TelemetryEntry> liste = TelemetryBuffer.MevcutSeansiGetir();
                if (liste == null)
                {
                    return new List<TelemetryEntry>();
                }

                return liste.Where(k => k != null).ToList();
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[YEDA] DataFusionService ag kanali hatasi: " + ex.Message);
                return new List<TelemetryEntry>();
            }
        }

        /// <summary>
        /// AiLogDispatcher kuyrugunu okur ve her elemani reflection ile cevirir.
        /// Cozulemeyen kayitlar ATILMAZ: modele "cozulemedi" olarak bildirilecegi
        /// icin isaretli halde listede kalirlar (bosluk da bir bilgidir).
        /// Kuyruk eskiden yeniye siralidir; ag kanaliyla ayni okuma yonunu
        /// vermek icin ters cevrilir (en yeni ustte).
        /// </summary>
        private static List<DenetimKaydi> DenetimKayitlariniAl()
        {
            var sonuc = new List<DenetimKaydi>();

            try
            {
                List<object> ham = AiLogDispatcher.GetRecentLogsForAi();
                if (ham == null)
                {
                    return sonuc;
                }

                for (int i = ham.Count - 1; i >= 0; i--)
                {
                    sonuc.Add(DenetimKaydi.Cevir(ham[i]));
                }
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[YEDA] DataFusionService denetim kanali hatasi: " + ex.Message);
            }

            return sonuc;
        }

        /// <summary>
        /// RAG aramasi. Soru bos ise hic arama yapilmaz.
        /// GEREKCE: Kullanicinin sorusu genelde baglamsizdir ("az once ne yaptim").
        /// Asil ipucu son istegin kendisindedir; bu yuzden son ag kaydinin
        /// Controller/Action bilgisi iki sekilde kullanilir:
        ///   1) FazHaritasi.BolumleriGetir -> aramaya ONCELIKLI BOLUM olarak verilir
        ///      (kelime eslesmesinden daha guvenilir sinyal, +50 puan).
        ///   2) FazHaritasi.AnahtarKelimeler -> sorgu metnine alan terimleri eklenir.
        /// </summary>
        private static List<RagChunk> BilgiParcalariniAl(string soru, List<TelemetryEntry> ag, int ragAdet)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(soru))
                {
                    return new List<RagChunk>();
                }

                string controller = null;
                string action = null;

                if (ag != null && ag.Count > 0)
                {
                    controller = ag[0].Controller;
                    action = ag[0].Action;
                }

                string[] oncelikliBolumler = FazHaritasi.BolumleriGetir(controller);

                // Harita terimleri YALNIZCA soru baglamsizken sorguya eklenir.
                // GEREKCE: harita sinyali zaten oncelikliBolumler ile geciyor.
                // Terimleri bir de sorgu metnine eklemek ayni sinyali baslik/icerik
                // puani olarak IKINCI KEZ saydiriyor ve kullanicinin kendi terimlerini
                // gomuyordu ("kredi limiti" sorusu, AdminDonem ekranindayken hep
                // 4.3 Donem Tanimlamalari donduruyordu). Soru zaten spesifikse
                // kullanicinin kelimeleri belirleyici olmalidir.
                string[] anahtarKelimeler = RagIndexService.SoruSpesifikMi(soru)
                    ? new string[0]
                    : FazHaritasi.AnahtarKelimeler(controller, action);

                var sorgu = new StringBuilder(soru.Trim());

                if (!string.IsNullOrWhiteSpace(controller))
                {
                    sorgu.Append(' ').Append(controller.Trim());
                }

                if (!string.IsNullOrWhiteSpace(action))
                {
                    sorgu.Append(' ').Append(action.Trim());
                }

                for (int i = 0; i < anahtarKelimeler.Length; i++)
                {
                    if (!string.IsNullOrWhiteSpace(anahtarKelimeler[i]))
                    {
                        sorgu.Append(' ').Append(anahtarKelimeler[i]);
                    }
                }

                // Kullanicinin HAM sorusu ayrica gecilir: kapsama bonusu, bizim
                // ekledigimiz controller/harita terimleri yuzunden sulanmasin.
                List<RagChunk> bulunan = RagIndexService.Ara(
                    sorgu.ToString(), ragAdet, oncelikliBolumler, soru.Trim());
                if (bulunan == null)
                {
                    return new List<RagChunk>();
                }

                return bulunan.Where(c => c != null).ToList();
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[YEDA] DataFusionService RAG kanali hatasi: " + ex.Message);
                return new List<RagChunk>();
            }
        }

        /// <summary>
        /// Ag kayitlarindan sayisal ozeti cikarir.
        /// Kayit yoksa tum degerler 0 kalir; SIFIRA BOLME yapilmaz.
        /// </summary>
        private static void IstatistikHesapla(GozlemPaketi paket)
        {
            List<TelemetryEntry> ag = paket.AgKayitlari;

            if (ag == null || ag.Count == 0)
            {
                paket.ToplamIstek = 0;
                paket.OrtalamaSureMs = 0;
                paket.EnYavasSureMs = 0;
                paket.EnYavasRoute = null;
                paket.HataliIstekSayisi = 0;
                paket.PostSayisi = 0;
                return;
            }

            long toplamSure = 0;
            long enYavas = -1;
            string enYavasRoute = null;
            int hatali = 0;
            int post = 0;

            foreach (TelemetryEntry k in ag)
            {
                toplamSure += k.SureMs;

                if (k.SureMs > enYavas)
                {
                    enYavas = k.SureMs;
                    enYavasRoute = RouteCoz(k);
                }

                if (k.DurumKodu >= 400 || !string.IsNullOrEmpty(k.HataMesaji))
                {
                    hatali++;
                }

                if (string.Equals(k.HttpMetodu, "POST", StringComparison.OrdinalIgnoreCase))
                {
                    post++;
                }
            }

            paket.ToplamIstek = ag.Count;
            paket.OrtalamaSureMs = (double)toplamSure / ag.Count;
            paket.EnYavasSureMs = enYavas < 0 ? 0 : enYavas;
            paket.EnYavasRoute = enYavasRoute;
            paket.HataliIstekSayisi = hatali;
            paket.PostSayisi = post;
        }

        // ==================================================================
        // 2) METNE CEVIRME
        // ==================================================================

        /// <summary>
        /// Modele verilecek NIHAI BAGLAM METNI. Ham JSON dump degil,
        /// okunabilir Turkce bolumler uretir. Bos bolumler atlanmaz,
        /// "(kayıt yok)" yazilir — cunku bosluk da modele bilgi verir.
        /// Metin 12000 karakteri asarsa YALNIZCA RAG parcalari kirpilir;
        /// ag ve denetim loglarina dokunulmaz (gozlem verisi asil degerdir).
        /// </summary>
        public static string PaketiMetneCevir(GozlemPaketi paket)
        {
            if (paket == null)
            {
                return "## SEANS BİLGİSİ" + Environment.NewLine + "(paket yok)" + Environment.NewLine;
            }

            try
            {
                var sb = new StringBuilder();

                SeansBolumu(sb, paket);
                AgBolumu(sb, paket);
                IstatistikBolumu(sb, paket);
                DenetimBolumu(sb, paket);
                RagBolumu(sb, paket);

                return sb.ToString();
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[YEDA] DataFusionService.PaketiMetneCevir hatasi: " + ex.Message);
                return MinimalMetin(paket);
            }
        }

        private static void SeansBolumu(StringBuilder sb, GozlemPaketi paket)
        {
            sb.AppendLine("## SEANS BİLGİSİ");
            sb.AppendLine(
                "Simüle rol: " + Bos(paket.SimuleRol) +
                " | Seans: " + Bos(paket.SeansId) +
                " | Zaman: " + paket.UretimZamani.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));

            if (!string.IsNullOrWhiteSpace(paket.KullaniciSorusu))
            {
                sb.AppendLine("Kullanıcı sorusu: " + paket.KullaniciSorusu.Trim());
            }

            sb.AppendLine();
        }

        private static void AgBolumu(StringBuilder sb, GozlemPaketi paket)
        {
            List<TelemetryEntry> ag = paket.AgKayitlari ?? new List<TelemetryEntry>();

            sb.AppendLine("## AĞ TRAFİĞİ (son " + ag.Count + " istek, en yeni üstte)");

            if (ag.Count == 0)
            {
                sb.AppendLine("(kayıt yok)");
                sb.AppendLine();
                return;
            }

            for (int i = 0; i < ag.Count; i++)
            {
                TelemetryEntry k = ag[i];

                sb.AppendLine(
                    "[" + (i + 1) + "] " +
                    (string.IsNullOrEmpty(k.HttpMetodu) ? "?" : k.HttpMetodu.ToUpperInvariant()) + " " +
                    RouteCoz(k) + " -> " + k.DurumKodu +
                    " (" + k.SureMs + " ms)" +
                    (k.AjaxMi ? " [ajax]" : string.Empty));

                // Parametreler zaten TelemetryAttribute tarafindan maskelenmis gelir.
                // Burada TEKRAR maskeleme yapilmaz; yalnizca cok satirli JSON tek satira
                // indirgenir, "***MASKELENDI***" ifadesi oldugu gibi korunur.
                string parametreler = TekSatir(k.ParametrelerJson);
                if (parametreler.Length > 0 && parametreler != "{}")
                {
                    sb.AppendLine("    Parametreler: " + parametreler);
                }

                // AJAX action'larinin is kurali sonucu (orn BR-07 saat cakismasi).
                // HTTP 200 donen ama is kurali acisindan basarisiz olan istekleri
                // modele acikca bildirir.
                string isSonucu = TekSatir(k.IsSonucu);
                if (isSonucu.Length > 0)
                {
                    sb.AppendLine("    Sonuç: " + isSonucu);
                }

                if (!string.IsNullOrWhiteSpace(k.HataMesaji))
                {
                    sb.AppendLine("    Hata: " + TekSatir(k.HataMesaji));
                }
            }

            sb.AppendLine();
        }

        private static void IstatistikBolumu(StringBuilder sb, GozlemPaketi paket)
        {
            sb.AppendLine("## İSTATİSTİK");

            if (paket.ToplamIstek == 0)
            {
                sb.AppendLine("(kayıt yok)");
                sb.AppendLine();
                return;
            }

            sb.AppendLine(
                "Toplam " + paket.ToplamIstek + " istek" +
                " | Ortalama " + paket.OrtalamaSureMs.ToString("F1", CultureInfo.InvariantCulture) + " ms" +
                " | En yavaş: " + Bos(paket.EnYavasRoute) + " (" + paket.EnYavasSureMs + " ms)" +
                " | Hatalı: " + paket.HataliIstekSayisi +
                " | POST: " + paket.PostSayisi);

            sb.AppendLine();
        }

        private static void DenetimBolumu(StringBuilder sb, GozlemPaketi paket)
        {
            List<DenetimKaydi> loglar = paket.DenetimKayitlari ?? new List<DenetimKaydi>();

            sb.AppendLine("## DENETİM LOGLARI (backend, en yeni üstte)");

            if (loglar.Count == 0)
            {
                sb.AppendLine("(kayıt yok)");
                sb.AppendLine();
                return;
            }

            for (int i = 0; i < loglar.Count; i++)
            {
                DenetimKaydi log = loglar[i];
                if (log == null)
                {
                    continue;
                }

                string saat = log.Cozuldu
                    ? log.Zaman.ToString("HH:mm:ss", CultureInfo.InvariantCulture)
                    : "??:??:??";

                var satir = new StringBuilder();
                satir.Append("[").Append(i + 1).Append("] ").Append(saat);
                satir.Append(" | ").Append(Bos(log.IslemTipi));
                satir.Append(" | ").Append(Bos(TekSatir(log.Aciklama)));

                if (log.KullaniciId.HasValue)
                {
                    satir.Append(" | KullanıcıID: ").Append(log.KullaniciId.Value);
                }

                if (!log.Cozuldu)
                {
                    // Kayit atilmadi, ama modele guvenilmez oldugu bildiriliyor.
                    satir.Append(" | (kayıt çözülemedi)");
                }

                sb.AppendLine(satir.ToString());

                string context = TekSatir(log.Context);
                if (context.Length > 0 && context != "{}")
                {
                    sb.AppendLine("    Context: " + Kirp(context, ContextGosterimSiniri));
                }
            }

            sb.AppendLine();
        }

        private static void RagBolumu(StringBuilder sb, GozlemPaketi paket)
        {
            List<RagChunk> parcalar = paket.BilgiParcalari ?? new List<RagChunk>();

            sb.AppendLine("## EĞİTİM SETİ REFERANSLARI");

            if (parcalar.Count == 0)
            {
                sb.AppendLine("(kayıt yok)");
                return;
            }

            int atlanan = 0;

            for (int i = 0; i < parcalar.Count; i++)
            {
                RagChunk chunk = parcalar[i];
                if (chunk == null)
                {
                    continue;
                }

                string referans = chunk.Referans ?? string.Empty;

                // Kalan butce: toplam sinir - simdiye kadar yazilan - baslik satiri - kapanis notu payi.
                int kalan = MaksimumMetinKarakteri - sb.Length - referans.Length - 160;

                if (kalan < EnAzChunkKarakteri)
                {
                    atlanan = parcalar.Count - i;
                    break;
                }

                int sinir = kalan < ChunkKarakterSiniri ? kalan : ChunkKarakterSiniri;

                sb.AppendLine("[" + referans + "]");
                sb.AppendLine(Kirp(chunk.Icerik ?? string.Empty, sinir));
                sb.AppendLine();
            }

            if (atlanan > 0)
            {
                sb.AppendLine("(yer kısıtı nedeniyle " + atlanan + " referans metne alınmadı)");
            }
        }

        /// <summary>
        /// Metin uretimi patlarsa modele en azindan seans bilgisini veren
        /// minimal bir metin dondurulur; tamamen bos donulmez.
        /// </summary>
        private static string MinimalMetin(GozlemPaketi paket)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("## SEANS BİLGİSİ");
                sb.AppendLine(
                    "Simüle rol: " + Bos(paket.SimuleRol) +
                    " | Seans: " + Bos(paket.SeansId) +
                    " | Zaman: " + paket.UretimZamani.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                sb.AppendLine("(bağlam metni üretilirken hata oluştu; gözlem verisi bu istekte aktarılamadı)");
                return sb.ToString();
            }
            catch (Exception)
            {
                return "## SEANS BİLGİSİ" + Environment.NewLine + "(bilinmiyor)" + Environment.NewLine;
            }
        }

        // ==================================================================
        // Yardimcilar
        // ==================================================================

        private static string RouteCoz(TelemetryEntry k)
        {
            if (k == null)
            {
                return "(bilinmiyor)";
            }

            if (!string.IsNullOrWhiteSpace(k.Route))
            {
                return k.Route;
            }

            string c = k.Controller ?? string.Empty;
            string a = k.Action ?? string.Empty;

            if (c.Length == 0 && a.Length == 0)
            {
                return "(bilinmiyor)";
            }

            return "/" + c + "/" + a;
        }

        private static string Bos(string deger)
        {
            return string.IsNullOrWhiteSpace(deger) ? "(bilinmiyor)" : deger.Trim();
        }

        /// <summary>
        /// Cok satirli metni tek satira indirger (ardisik bosluklar tek bosluga iner).
        /// Icerigi DEGISTIRMEZ: maskeleme yapmaz, "***MASKELENDI***" gibi ifadeler korunur.
        /// </summary>
        private static string TekSatir(string metin)
        {
            if (string.IsNullOrWhiteSpace(metin))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(metin.Length);
            bool bosluktaydi = false;

            foreach (char ch in metin)
            {
                bool bosluk = ch == '\r' || ch == '\n' || ch == '\t' || ch == ' ';

                if (bosluk)
                {
                    bosluktaydi = true;
                    continue;
                }

                if (bosluktaydi && sb.Length > 0)
                {
                    sb.Append(' ');
                }

                bosluktaydi = false;
                sb.Append(ch);
            }

            return sb.ToString();
        }

        private static string Kirp(string metin, int sinir)
        {
            if (string.IsNullOrEmpty(metin) || sinir <= 0)
            {
                return string.Empty;
            }

            if (metin.Length <= sinir)
            {
                return metin;
            }

            const string ek = " …[kırpıldı]";

            if (sinir <= ek.Length)
            {
                return metin.Substring(0, sinir);
            }

            return metin.Substring(0, sinir - ek.Length) + ek;
        }
    }
}
