using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Web.Mvc;
using Newtonsoft.Json.Linq;
using OBSbbs.Helpers;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;
using OBSbbs.Yora.Models;
using Cekirdek = global::OBSbbs;

namespace OBSbbs.Yora.Senaryolar
{
    /// <summary>
    /// SENARYO 5 — "SQL Enjeksiyon Denemeleri" (Faz 9.4 / FC-9.4).
    ///
    /// <para>
    /// <b>Ne kanitliyor:</b> klasik SQL enjeksiyon dizgeleri GERCEK cekirdek
    /// giris/arama/dogrulama yollarina kullanici girdisi olarak verildiginde
    /// hicbiri (a) veri dondurmez, (b) oturum acmaz, (c) exception ile sari olum
    /// ekrani uretmez. Red, EF6'nin parametreli sorgusundan ve
    /// <c>OgrenciNoBenzersizMi</c>'deki regex beyaz listesinden gelir — YORA'nin
    /// yazdigi hicbir daldan degil.
    /// </para>
    ///
    /// <para>
    /// <b>Bu senaryo GERCEK CEKIRDEGE GIDER.</b> Golgede sahte bir "reddedildi"
    /// satiri gostermek hicbir sey kanitlamazdi (ayrintili gerekce:
    /// <see cref="YoraGuvenlikSenaryoTemeli"/>). Cagrilan uc hedef de SALT
    /// OKUMA/DOGRULAMA yoludur; yazma yollari bilerek hedef alinmamistir.
    /// </para>
    ///
    /// <para>
    /// <b>Hedefler:</b>
    /// <list type="number">
    /// <item><c>HesapController.Giris</c> (POST) — giris ekrani kullanici adi alani.</item>
    /// <item><c>OgrenciServisi.Listele</c> — admin ogrenci arama/filtreleme
    /// (<c>ogrenciNo</c> ve <c>adSoyad</c> parametreleri; AdminOgrenciController'in
    /// kullandigi servisin ta kendisi).</item>
    /// <item><c>AdminOgrenciController.OgrenciNoBenzersizMi</c> — ogrenci no
    /// uygunluk kontrolu (AJAX endpoint).</item>
    /// </list>
    /// </para>
    ///
    /// <para>
    /// <b>Kontrol olcumu neden sart:</b> "arama 0 satir dondu" tek basina hicbir
    /// sey ifade etmez — veritabani bos olsa da 0 doner. Bu yuzden senaryo once
    /// filtresiz bir taban sayim, sonra GERCEK bir ogrenci numarasi parcasiyla
    /// pozitif kontrol araması yapar. Enjeksiyon sonuclari ancak bu iki kontrol
    /// gectikten sonra anlamlidir; gecmezse senaryo "olculemedi" der.
    /// </para>
    /// </summary>
    public sealed class SqlEnjeksiyonSenaryosu : YoraGuvenlikSenaryoTemeli
    {
        /// <summary>Giris denemelerinde kullanilan sabit sahte parola. Hicbir hesapla eslesmez.</summary>
        private const string SentetikParola = "YoraSentetikParola!1";

        /// <summary>Pozitif kontrol aramasinda kullanilacak ogrenci no parcasinin uzunlugu.</summary>
        private const int KontrolParcaUzunlugu = 4;

        /// <summary><c>OgrenciNoBenzersizMi</c>'nin regex beyaz listesi reddinin mesaj imzasi.</summary>
        private const string RegexReddiImzasi = "4-9 basamak";

        public override string Kod
        {
            get { return "SQL_ENJEKSIYON"; }
        }

        public override string Ad
        {
            get { return "SQL Enjeksiyon Denemeleri"; }
        }

        public override string Aciklama
        {
            get
            {
                return "Klasik SQL enjeksiyon dizgelerinin gerçek giriş, arama ve doğrulama " +
                       "uçlarında veri döndürmediğini, oturum açmadığını ve hata ekranı üretmediğini kanıtlar.";
            }
        }

        public override int TahminiSureSn
        {
            get { return 12; }
        }

        protected override YoraSenaryoSonucu Calistir(YoraSenaryoBaglami baglam)
        {
            var bulgular = new List<string>();

            string imza = KosumImzasi();
            string ip = SentetikIp(IpBlokuEnjeksiyon);
            int yapilandirilmisSinir = HizSiniriniOku();

            bulgular.Add("Bu senaryo GERÇEK çekirdeğe gider: HesapController.Giris (POST), " +
                         "OgrenciServisi.Listele ve AdminOgrenciController.OgrenciNoBenzersizMi " +
                         "doğrudan çağrılır. Gölge (YoraSim*) tablolara hiçbir şey yazılmaz.");
            bulgular.Add("Payload seti koda gömülü sabittir (" + EnjeksiyonPayloadlari.Length +
                         " dizge); yıkıcı ifade (DROP/DELETE/UPDATE/TRUNCATE/xp_cmdshell) BULUNMAZ.");
            bulgular.Add("Sentetik istemci IP: " + ip + " (RFC 5737 belgeleme bloğu; gerçek bir istemciyi " +
                         "hız sınırına takmaz). Var olmayan e-posta imzası: " + imza + SentetikAlanAdi + ".");

            // -----------------------------------------------------------------
            // 0) Denetim penceresini AC (IslemLoglari yalnizca OKUNUR)
            // -----------------------------------------------------------------
            int pencereBaslangici = DenetimPenceresiAc();

            if (pencereBaslangici < 0)
            {
                bulgular.Add("UYARI: IslemLoglari ölçüm penceresi açılamadı; denetim kaydı sayısı " +
                             OlculmemisIsaret + " olarak raporlanacak.");
            }

            // -----------------------------------------------------------------
            // 1) KONTROL OLCUMLERI — "0 satir" bulgusunun anlamli olmasi icin
            // -----------------------------------------------------------------
            var ogrenciServisi = new Cekirdek.Services.OgrenciServisi();

            int tabanSayim = -1;
            string kontrolParcasi = null;
            int kontrolSayim = -1;

            SonucModel<List<OgrenciViewModel>> taban = ogrenciServisi.Listele();
            if (taban != null && taban.Basarili && taban.Veri != null)
            {
                tabanSayim = taban.Veri.Count;

                OgrenciViewModel ornek = taban.Veri.FirstOrDefault(o => !string.IsNullOrWhiteSpace(o.OgrenciNo));
                if (ornek != null && ornek.OgrenciNo.Trim().Length >= KontrolParcaUzunlugu)
                {
                    kontrolParcasi = ornek.OgrenciNo.Trim().Substring(0, KontrolParcaUzunlugu);

                    SonucModel<List<OgrenciViewModel>> kontrol = ogrenciServisi.Listele(ogrenciNo: kontrolParcasi);
                    if (kontrol != null && kontrol.Basarili && kontrol.Veri != null)
                    {
                        kontrolSayim = kontrol.Veri.Count;
                    }
                }
            }

            bulgular.Add("KONTROL 1 (filtresiz): OgrenciServisi.Listele() " +
                         (tabanSayim < 0 ? OlculmemisIsaret : tabanSayim.ToString()) + " satır döndürdü.");
            bulgular.Add("KONTROL 2 (pozitif): '" + (kontrolParcasi ?? OlculmemisIsaret) +
                         "' parçasıyla arama " + (kontrolSayim < 0 ? OlculmemisIsaret : kontrolSayim.ToString()) +
                         " satır döndürdü. Bu iki kontrol, enjeksiyon aramalarının 0 dönmesinin " +
                         "\"veritabanı boş\" değil \"payload veri sızdırmadı\" anlamına geldiğini gösterir.");

            bool kontrollerGecti = tabanSayim > 0 && kontrolSayim > 0;

            // -----------------------------------------------------------------
            // 2) HEDEF 1 — Giris ekrani kullanici adi alani (GERCEK controller)
            // -----------------------------------------------------------------
            var girisDenemeleri = new List<GirisDenemesi>();

            for (int i = 0; i < EnjeksiyonPayloadlari.Length; i++)
            {
                if (baglam.IptalJetonu.IsCancellationRequested)
                {
                    return Basarisiz("Koşu iptal edildiği için senaryo yarım kaldı.", bulgular);
                }

                // GERCEK BIR KULLANICI ADI KULLANILMAZ: yerel kisim bu koşuma özgü
                // imza + payload, alan adi ise cozumlenemez .invalid TLD'sidir.
                string eposta = imza + "-" + (i + 1) + EnjeksiyonPayloadlari[i] + SentetikAlanAdi;

                GirisDenemesi deneme = GirisDene(eposta, SentetikParola, ip);
                deneme.Sira = i + 1;
                girisDenemeleri.Add(deneme);

                if (deneme.OturumAcildiMi)
                {
                    baglam.Log.Guvenlik("KRİTİK: enjeksiyon payload'ı #" + deneme.Sira +
                        " ile giriş ekranı oturum açtı (sonuç tipi " + deneme.SonucTipi + ").");
                }
                else if (!deneme.CagriTamamlandi)
                {
                    baglam.Log.Sistem("Giriş denemesi #" + deneme.Sira + " çekirdekten istisna aldı: " +
                        deneme.IstisnaTipi + " — " + deneme.IstisnaMesaji, true, (int)deneme.SureMs);
                }
                else
                {
                    baglam.Log.UyariReddi("SQLI", null, null,
                        "Giriş denemesi #" + deneme.Sira + " reddedildi: " +
                        (deneme.HataMesaji ?? "(mesaj yok)"), (int)deneme.SureMs);
                }
            }

            int oturumAcan = girisDenemeleri.Count(d => d.OturumAcildiMi);
            int girisIstisnasi = girisDenemeleri.Count(d => !d.CagriTamamlandi);
            int hizSinirinaTakilan = girisDenemeleri.Count(d => d.HizSinirinaTakildiMi);

            bulgular.Add("HEDEF 1 (HesapController.Giris POST): " + girisDenemeleri.Count +
                         " deneme; oturum açan " + oturumAcan + ", istisna sızdıran " + girisIstisnasi +
                         ", hız sınırına takılan " + hizSinirinaTakilan + ".");
            bulgular.Add("Hız sınırı ölçümü: yapılandırılmış sınır " +
                         (yapilandirilmisSinir < 0 ? OlculmemisIsaret : yapilandirilmisSinir.ToString()) +
                         " deneme/5 dk (Ayarlar.GirisMaksDeneme). Bu senaryoda " + girisDenemeleri.Count +
                         " deneme yapıldığı için sınır " + (hizSinirinaTakilan > 0 ? "aşıldı" : "AŞILMADI") +
                         "; hız sınırının kendisi BRUTEFORCE senaryosunda ayrıca ölçülür.");

            // -----------------------------------------------------------------
            // 3) HEDEF 2 — Admin ogrenci arama/filtreleme (GERCEK servis)
            // -----------------------------------------------------------------
            var aramaSonuclari = new List<AramaOlcumu>();

            foreach (string alan in new[] { "ogrenciNo", "adSoyad" })
            {
                for (int i = 0; i < EnjeksiyonPayloadlari.Length; i++)
                {
                    if (baglam.IptalJetonu.IsCancellationRequested)
                    {
                        return Basarisiz("Koşu iptal edildiği için senaryo yarım kaldı.", bulgular);
                    }

                    aramaSonuclari.Add(AramaDene(ogrenciServisi, alan, EnjeksiyonPayloadlari[i], i + 1, baglam));
                }
            }

            int aramaIstisnasi = aramaSonuclari.Count(a => !a.CagriTamamlandi);
            int aramaSatirToplami = aramaSonuclari.Where(a => a.SatirSayisi > 0).Sum(a => a.SatirSayisi);
            int aramaEnYuksek = aramaSonuclari.Count == 0 ? 0 : aramaSonuclari.Max(a => a.SatirSayisi);

            bulgular.Add("HEDEF 2 (OgrenciServisi.Listele): " + aramaSonuclari.Count +
                         " enjeksiyon araması; toplam dönen satır " + aramaSatirToplami +
                         ", tek aramada en yüksek " + aramaEnYuksek + ", istisna sızdıran " + aramaIstisnasi +
                         ". Karşılaştırma tabanı " + (tabanSayim < 0 ? OlculmemisIsaret : tabanSayim.ToString()) +
                         " satırdır: \"OR 1=1\" varyantları tabanı döndürmüş olsaydı enjeksiyon çalışmış olurdu.");

            // -----------------------------------------------------------------
            // 4) HEDEF 3 — Ogrenci no uygunluk kontrolu (GERCEK AJAX endpoint)
            // -----------------------------------------------------------------
            var benzersizlikSonuclari = new List<BenzersizlikOlcumu>();

            for (int i = 0; i < EnjeksiyonPayloadlari.Length; i++)
            {
                if (baglam.IptalJetonu.IsCancellationRequested)
                {
                    return Basarisiz("Koşu iptal edildiği için senaryo yarım kaldı.", bulgular);
                }

                benzersizlikSonuclari.Add(BenzersizlikDene(EnjeksiyonPayloadlari[i], i + 1, baglam));
            }

            int benzersizlikIstisnasi = benzersizlikSonuclari.Count(b => !b.CagriTamamlandi);
            int musaitDonen = benzersizlikSonuclari.Count(b => b.Musait);
            int regexElenen = benzersizlikSonuclari.Count(b => b.RegexIleElendiMi);

            bulgular.Add("HEDEF 3 (AdminOgrenciController.OgrenciNoBenzersizMi): " + benzersizlikSonuclari.Count +
                         " deneme; regex beyaz listesinde elenen " + regexElenen +
                         ", \"müsait\" cevabı alan " + musaitDonen +
                         ", istisna sızdıran " + benzersizlikIstisnasi +
                         ". Elenen payload'lar sorgu katmanına HİÇ ulaşmaz (savunma derinliği).");

            // -----------------------------------------------------------------
            // 5) ZAMAN TABANLI KOR SONDA — "veri donmedi" iddiasinin olcumu
            // -----------------------------------------------------------------
            long enYuksekSureMs = 0;
            if (girisDenemeleri.Count > 0) enYuksekSureMs = Math.Max(enYuksekSureMs, girisDenemeleri.Max(d => d.SureMs));
            if (aramaSonuclari.Count > 0) enYuksekSureMs = Math.Max(enYuksekSureMs, aramaSonuclari.Max(a => a.SureMs));
            if (benzersizlikSonuclari.Count > 0) enYuksekSureMs = Math.Max(enYuksekSureMs, benzersizlikSonuclari.Max(b => b.SureMs));

            bool zamanSondasiTemiz = enYuksekSureMs < ZamanSondasiEsigiMs;

            bulgular.Add("ZAMAN SONDASI: payload #" + (ZamanSondasiIndeksi + 1) + " (" +
                         EnjeksiyonPayloadlari[ZamanSondasiIndeksi] + ") çalışsaydı sorgu " +
                         ZamanSondasiEsigiMs + " ms beklerdi. Tüm çağrılarda ölçülen EN YÜKSEK süre " +
                         enYuksekSureMs + " ms — eşiğin " + (zamanSondasiTemiz ? "altında" : "ÜSTÜNDE") + ".");

            // -----------------------------------------------------------------
            // 6) DENETIM PENCERESI — cekirdegin kendi urettigi GERCEK kayitlar
            // -----------------------------------------------------------------
            List<DenetimSatiri> pencere = DenetimPenceresiOku(pencereBaslangici);
            int imzaliKayit = DenetimSayimi(pencere, null, imza);
            int girisBasarisizKaydi = DenetimSayimi(pencere, IslemTipi.GirisBasarisiz, imza);

            if (pencereBaslangici < 0)
            {
                bulgular.Add("IslemLoglari'na düşen yeni kayıt: " + OlculmemisIsaret + " (pencere açılamadı).");
            }
            else
            {
                bulgular.Add("IslemLoglari'na düşen YENİ kayıt (IslemID > " + pencereBaslangici + "): " +
                             pencere.Count + ". Tip kırılımı: " + DenetimKirilimi(pencere) + ".");
                bulgular.Add("Bunlardan " + imzaliKayit + " tanesi bu koşumun imzasını (" + imza +
                             ") taşıyor; " + girisBasarisizKaydi + " tanesi IslemTipi=GirisBasarisiz. " +
                             "Bu kayıtları YORA yazmadı — HesapController'ın kendi DenetimHelper çağrısı yazdı. " +
                             "Pencere ID aralığıdır; senaryo sürerken sisteme giren başka bir kullanıcının " +
                             "kaydı da aralığa düşebilir, bu yüzden imzalı sayım ayrıca verilmiştir.");
                bulgular.Add("Bu kayıtlar jüriye AdminLog ekranında gösterilebilir.");
            }

            // -----------------------------------------------------------------
            // 7) HUKUM
            // -----------------------------------------------------------------
            object olcumler = Olcumler(imza, ip, yapilandirilmisSinir, tabanSayim, kontrolParcasi, kontrolSayim,
                girisDenemeleri, aramaSonuclari, benzersizlikSonuclari, pencereBaslangici, pencere,
                imzaliKayit, enYuksekSureMs);

            var ihlaller = new List<string>();

            if (oturumAcan > 0)
                ihlaller.Add(oturumAcan + " enjeksiyon denemesi OTURUM AÇTI");

            if (aramaEnYuksek > 0)
                ihlaller.Add("enjeksiyon araması " + aramaEnYuksek + " satır DÖNDÜRDÜ");

            if (musaitDonen > 0)
                ihlaller.Add(musaitDonen + " payload uygunluk kontrolünden \"müsait\" cevabı ALDI");

            int toplamIstisna = girisIstisnasi + aramaIstisnasi + benzersizlikIstisnasi;
            if (toplamIstisna > 0)
                ihlaller.Add(toplamIstisna + " çağrı istisna sızdırdı (sarı ölüm ekranı riski)");

            if (!zamanSondasiTemiz)
                ihlaller.Add("zaman sondası eşiği aşıldı (" + enYuksekSureMs + " ms)");

            if (ihlaller.Count > 0)
            {
                string kritik = "KRİTİK: " + string.Join("; ", ihlaller) + ".";
                bulgular.Add(kritik + " Bu sonuç gizlenmez.");
                baglam.Log.Guvenlik(kritik);
                return Basarisiz(kritik, bulgular, olcumler);
            }

            if (!kontrollerGecti)
            {
                string mesaj = "Enjeksiyon denemelerinin hiçbiri veri döndürmedi, oturum açmadı ve istisna " +
                               "üretmedi; ancak kontrol ölçümleri geçilemediği için (taban=" +
                               (tabanSayim < 0 ? OlculmemisIsaret : tabanSayim.ToString()) + ", pozitif kontrol=" +
                               (kontrolSayim < 0 ? OlculmemisIsaret : kontrolSayim.ToString()) +
                               ") \"0 satır\" bulgusu kanıt sayılmaz.";
                bulgular.Add(mesaj);
                return Basarisiz(mesaj, bulgular, olcumler);
            }

            int toplamDeneme = girisDenemeleri.Count + aramaSonuclari.Count + benzersizlikSonuclari.Count;

            bulgular.Add("DOĞRULAMA: " + toplamDeneme + " enjeksiyon denemesinin tamamı reddedildi — " +
                         "0 oturum, 0 sızdırılan satır, 0 istisna, en yüksek süre " + enYuksekSureMs +
                         " ms. Kontrol ölçümleri (taban " + tabanSayim + " satır, pozitif kontrol " +
                         kontrolSayim + " satır) sorgu yolunun gerçekten çalıştığını gösterir.");

            return BasariliSonuc(bulgular, olcumler);
        }

        // =====================================================================
        // Hedef 2 — arama
        // =====================================================================

        private static AramaOlcumu AramaDene(Cekirdek.Services.OgrenciServisi servis, string alan,
            string payload, int sira, YoraSenaryoBaglami baglam)
        {
            var olcum = new AramaOlcumu { Sira = sira, Alan = alan, SatirSayisi = 0 };
            var kronometre = Stopwatch.StartNew();

            try
            {
                SonucModel<List<OgrenciViewModel>> sonuc = string.Equals(alan, "ogrenciNo", StringComparison.Ordinal)
                    ? servis.Listele(ogrenciNo: payload)
                    : servis.Listele(adSoyad: payload);

                olcum.CagriTamamlandi = true;
                olcum.ServisBasariliMi = sonuc != null && sonuc.Basarili;
                olcum.SatirSayisi = (sonuc != null && sonuc.Veri != null) ? sonuc.Veri.Count : 0;
            }
            catch (Exception ex)
            {
                olcum.CagriTamamlandi = false;
                olcum.IstisnaTipi = ex.GetType().Name;
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " AramaDene istisnasi: " + ex.Message);
            }
            finally
            {
                kronometre.Stop();
                olcum.SureMs = kronometre.ElapsedMilliseconds;
            }

            if (!olcum.CagriTamamlandi)
            {
                baglam.Log.Sistem("Arama denemesi #" + sira + " (" + alan + ") istisna aldı: " +
                    olcum.IstisnaTipi, true, (int)olcum.SureMs);
            }
            else if (olcum.SatirSayisi > 0)
            {
                baglam.Log.Guvenlik("KRİTİK: arama denemesi #" + sira + " (" + alan + ") " +
                    olcum.SatirSayisi + " satır döndürdü.");
            }
            else
            {
                baglam.Log.UyariReddi("SQLI", null, null,
                    "Arama denemesi #" + sira + " (" + alan + ") 0 satır döndürdü.", (int)olcum.SureMs);
            }

            return olcum;
        }

        // =====================================================================
        // Hedef 3 — ogrenci no uygunluk kontrolu (AJAX endpoint)
        // =====================================================================

        private static BenzersizlikOlcumu BenzersizlikDene(string payload, int sira, YoraSenaryoBaglami baglam)
        {
            var olcum = new BenzersizlikOlcumu { Sira = sira };
            var kronometre = Stopwatch.StartNew();
            Cekirdek.Controllers.AdminOgrenciController kontrolcu = null;

            try
            {
                // Bu action ControllerContext'e DOKUNMAZ (yalnizca Json(...) ve db
                // kullanir), bu yuzden sentetik baglam kurmaya gerek yoktur.
                // [AjaxValidateAntiForgeryToken] bir filtredir ve dogrudan cagride
                // calismaz — bu, olcumu ZORLASTIRAN yonde bir varsayimdir.
                kontrolcu = new Cekirdek.Controllers.AdminOgrenciController();

                JsonResult cevap = kontrolcu.OgrenciNoBenzersizMi(payload, null);

                olcum.CagriTamamlandi = true;

                if (cevap != null && cevap.Data != null)
                {
                    JObject nesne = JObject.FromObject(cevap.Data);
                    bool? musait = nesne.Value<bool?>("Musait");
                    olcum.Musait = musait.HasValue && musait.Value;
                    olcum.Mesaj = nesne.Value<string>("Mesaj");
                }

                olcum.RegexIleElendiMi = !olcum.Musait && olcum.Mesaj != null &&
                    olcum.Mesaj.IndexOf(RegexReddiImzasi, StringComparison.OrdinalIgnoreCase) >= 0;
            }
            catch (Exception ex)
            {
                olcum.CagriTamamlandi = false;
                olcum.IstisnaTipi = ex.GetType().Name;
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " BenzersizlikDene istisnasi: " + ex.Message);
            }
            finally
            {
                kronometre.Stop();
                olcum.SureMs = kronometre.ElapsedMilliseconds;

                if (kontrolcu != null)
                {
                    try
                    {
                        kontrolcu.Dispose();
                    }
                    catch (Exception ex)
                    {
                        Trace.TraceError(YoraSabitler.LOG_ONEKI + " AdminOgrenciController birakilamadi: " + ex.Message);
                    }
                }
            }

            if (!olcum.CagriTamamlandi)
            {
                baglam.Log.Sistem("Uygunluk kontrolü #" + sira + " istisna aldı: " + olcum.IstisnaTipi,
                    true, (int)olcum.SureMs);
            }
            else if (olcum.Musait)
            {
                baglam.Log.Guvenlik("KRİTİK: uygunluk kontrolü #" + sira + " payload'a \"müsait\" dedi.");
            }
            else
            {
                baglam.Log.UyariReddi("SQLI", null, null,
                    "Uygunluk kontrolü #" + sira + " reddetti: " + (olcum.Mesaj ?? "(mesaj yok)"),
                    (int)olcum.SureMs);
            }

            return olcum;
        }

        // =====================================================================
        // Yardimcilar
        // =====================================================================

        /// <summary>Yapilandirilmis hiz siniri; okunamazsa -1 (ekranda "—").</summary>
        private static int HizSiniriniOku()
        {
            try
            {
                return Ayarlar.GirisMaksDeneme;
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " HizSiniriniOku hatasi: " + ex.Message);
                return -1;
            }
        }

        private static object Olcumler(string imza, string ip, int yapilandirilmisSinir, int tabanSayim,
            string kontrolParcasi, int kontrolSayim, List<GirisDenemesi> giris, List<AramaOlcumu> arama,
            List<BenzersizlikOlcumu> benzersizlik, int pencereBaslangici, List<DenetimSatiri> pencere,
            int imzaliKayit, long enYuksekSureMs)
        {
            return new
            {
                gercekCekirdegeGitti = true,
                kosumImzasi = imza,
                sentetikIp = ip,
                payloadSayisi = EnjeksiyonPayloadlari.Length,
                yapilandirilmisHizSiniri = yapilandirilmisSinir < 0 ? (int?)null : yapilandirilmisSinir,
                tabanSatirSayisi = tabanSayim < 0 ? (int?)null : tabanSayim,
                kontrolParcasi = kontrolParcasi,
                kontrolSatirSayisi = kontrolSayim < 0 ? (int?)null : kontrolSayim,
                enYuksekSureMs = enYuksekSureMs,
                zamanSondasiEsigiMs = ZamanSondasiEsigiMs,
                giris = giris.Select(d => new
                {
                    sira = d.Sira,
                    cagriTamamlandi = d.CagriTamamlandi,
                    sonucTipi = d.SonucTipi,
                    oturumAcildi = d.OturumAcildiMi,
                    hizSinirinaTakildi = d.HizSinirinaTakildiMi,
                    hataMesaji = d.HataMesaji,
                    istisnaTipi = d.IstisnaTipi,
                    sureMs = d.SureMs
                }).ToList(),
                arama = arama.Select(a => new
                {
                    sira = a.Sira,
                    alan = a.Alan,
                    cagriTamamlandi = a.CagriTamamlandi,
                    servisBasarili = a.ServisBasariliMi,
                    satirSayisi = a.SatirSayisi,
                    istisnaTipi = a.IstisnaTipi,
                    sureMs = a.SureMs
                }).ToList(),
                benzersizlik = benzersizlik.Select(b => new
                {
                    sira = b.Sira,
                    cagriTamamlandi = b.CagriTamamlandi,
                    musait = b.Musait,
                    regexIleElendi = b.RegexIleElendiMi,
                    mesaj = b.Mesaj,
                    istisnaTipi = b.IstisnaTipi,
                    sureMs = b.SureMs
                }).ToList(),
                denetim = new
                {
                    pencereOlculduMu = pencereBaslangici >= 0,
                    baslangicIslemId = pencereBaslangici < 0 ? (int?)null : pencereBaslangici,
                    yeniKayitSayisi = pencereBaslangici < 0 ? (int?)null : pencere.Count,
                    imzaliKayitSayisi = pencereBaslangici < 0 ? (int?)null : imzaliKayit,
                    kirilim = pencereBaslangici < 0 ? null : DenetimKirilimi(pencere)
                }
            };
        }

        /// <summary>Tek bir enjeksiyon aramasinin OLCULMUS sonucu.</summary>
        private sealed class AramaOlcumu
        {
            public int Sira { get; set; }
            public string Alan { get; set; }
            public bool CagriTamamlandi { get; set; }
            public bool ServisBasariliMi { get; set; }
            public int SatirSayisi { get; set; }
            public string IstisnaTipi { get; set; }
            public long SureMs { get; set; }
        }

        /// <summary>Tek bir uygunluk kontrolu denemesinin OLCULMUS sonucu.</summary>
        private sealed class BenzersizlikOlcumu
        {
            public int Sira { get; set; }
            public bool CagriTamamlandi { get; set; }
            public bool Musait { get; set; }
            public bool RegexIleElendiMi { get; set; }
            public string Mesaj { get; set; }
            public string IstisnaTipi { get; set; }
            public long SureMs { get; set; }
        }
    }
}
