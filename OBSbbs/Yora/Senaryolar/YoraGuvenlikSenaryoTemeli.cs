using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Security.Principal;
using System.Threading;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using OBSbbs.Models.Entity;
using OBSbbs.Ortak;
using Cekirdek = global::OBSbbs;

namespace OBSbbs.Yora.Senaryolar
{
    /// <summary>
    /// SENARYO 5/6/7 (SQL_ENJEKSIYON, IDOR_DENEMESI, BRUTEFORCE) icin ortak taban.
    ///
    /// <para>
    /// <b>BU SENARYOLAR GERCEK CEKIRDEGE GIDER — GOLGEYE DEGIL.</b> Diger dort
    /// YORA senaryosu golge dunyada (YoraSim*) calisir; bu uc senaryo gercek
    /// <c>OBSbbs.Controllers</c> / <c>OBSbbs.Services</c> / <c>OBSbbs.Helpers</c>
    /// siniflarini cagirir. Gerekce: <b>golge kodda sahte bir reddetme gostermek
    /// hicbir sey kanitlamaz.</b> Juriye "SQL enjeksiyonu reddediliyor" demek
    /// istiyorsak reddin GERCEK parametreli sorgudan, GERCEK regex beyaz
    /// listesinden, GERCEK [BR-21]/[BR-30]/[BR-31] yetki zincirinden ve GERCEK
    /// <see cref="Cekirdek.Helpers.GirisHizSiniri"/>'ndan gelmesi gerekir.
    /// Simule edilmis bir "reddedildi" satiri yalnizca kendi yazdigimiz sahte
    /// dalin calistigini kanitlar; guvenligi kanitlamaz.
    /// </para>
    ///
    /// <para>
    /// <b>Bu, CLAUDE_YORA.md Bolum 5 denetim yasaginin BILINCLI ISTISNASIDIR.</b>
    /// Bolum 5 "simulasyon islemleri IslemLoglari'na YAZILMAZ, DenetimHelper
    /// YORA'nin yuk uretim yolunda CAGRILMAZ" der ve ayni bolum sunu ekler:
    /// <i>"Saldiri senaryolarinin urettigi YetkisizErisim kayitlari bu kuralin
    /// disindadir — onlar gercek cekirdek kodun urettigi gercek loglardir, YORA
    /// onlari uretmez, sadece okur."</i> Bu dosyada ve bu dosyadan turetilen uc
    /// senaryoda <c>DenetimHelper</c>'a yapilan TEK BIR cagri bile YOKTUR:
    /// <see cref="Cekirdek.Helpers.DenetimHelper"/> yalnizca cagirdigimiz gercek
    /// cekirdek metodun KENDI ICINDEN calisir. YORA bu kayitlari yalnizca
    /// SELECT ile okuyup sayar (bkz. <see cref="DenetimPenceresiAc"/>).
    /// </para>
    ///
    /// <para>
    /// <b>Bu senaryolar HICBIR TABLOYA YAZMAZ.</b> Ne golge (YoraSim*) tablolara
    /// ne gercek tablolara. Yazma yapan tek sey cagirdigimiz cekirdek metodun
    /// kendi denetim loglamasidir ve o bizim yazmamiz degildir. Secilen tum
    /// cekirdek hedefleri SALT OKUMA / DOGRULAMA yollaridir; yazma yollari
    /// (Ekle/Guncelle/Pasiflestir/NotlariKaydet/DersOnayla) BILEREK hedef
    /// alinmamistir.
    /// </para>
    ///
    /// <para>
    /// <b>Neden <see cref="YoraSenaryoTemeli"/>'nden turuyor:</b> yalnizca sonuc
    /// bicimleyicileri (<c>BasariliSonuc</c>/<c>Basarisiz</c>/<c>JsonYaz</c>/
    /// <c>Sayi</c>/<c>OlculmemisIsaret</c>) ve motorun cagirdigi <c>Task.Run</c>
    /// cephesi icin — DRY. Bariyer ve golge okuma yardimcilari bu uc senaryoda
    /// KULLANILMAZ; guvenlik senaryolarinda "yaris" diye bir sey yoktur.
    /// </para>
    ///
    /// <para>
    /// Bolum 10 geregi hicbir metot exception sizdirmaz; olculemeyen her deger
    /// icin <c>-1</c> / <c>null</c> doner ve cagiran bunu ekranda "—" gosterir.
    /// </para>
    /// </summary>
    public abstract class YoraGuvenlikSenaryoTemeli : YoraSenaryoTemeli
    {
        // =====================================================================
        // ENJEKSIYON PAYLOAD SETI — KODA GOMULU SABIT. Kullanicidan ALINMAZ.
        // =====================================================================

        /// <summary>
        /// Klasik SQL enjeksiyon dizgeleri. Sabit dizidir; hicbir bileseni
        /// calisma zamaninda kullanici girdisinden gelmez (aksi hâlde jüri
        /// ekranindaki bir metin kutusu gercek bir saldiri yuzeyine donusurdu).
        ///
        /// <para>
        /// <b>YIKICI PAYLOAD BILEREK YOKTUR.</b> Sette DROP TABLE, DELETE,
        /// UPDATE, TRUNCATE, xp_cmdshell veya sema degistiren hicbir ifade
        /// bulunmaz. Gerekce: parametreli sorgu bunlari da "veri" olarak yutar,
        /// yani setin guvenli olmasi ispati zayiflatmaz. Ama bu senaryo
        /// gelecekte YENI bir hedefe yoneltilirse ve o hedefin sorgusu bir gun
        /// parametresiz yazilirsa, yikici bir payload gercekten calisir ve
        /// veritabani gider. Kanitin degeri, alinan riskin karsiligi degildir:
        /// "OR 1=1" reddedildigini kanitlamak icin yeter, "DROP TABLE" ise
        /// yalnizca felaket ihtimali ekler. Bu yuzden set kalici olarak
        /// OKUMA/DOGRULAMA agirliklidir.
        /// </para>
        /// <para>
        /// 6. dizge zaman tabanli kor (time-based blind) bir sondadir:
        /// enjeksiyon calissaydi sorgu 5 saniye BEKLERDI. Bu, "veri donmedi"
        /// iddiasini olculebilir bir sayiya cevirir (bkz. senaryo bulgusundaki
        /// en yuksek olculen sure). WAITFOR yikici degildir; yalnizca uyur.
        /// </para>
        /// </summary>
        protected static readonly string[] EnjeksiyonPayloadlari = new string[]
        {
            "' OR '1'='1",                          // klasik daima-dogru
            "' OR 1=1 --",                          // klasik + yorum satiri sonlandirma
            "admin'--",                             // parola kontrolunu yorumla atlatma denemesi
            "' UNION SELECT NULL,NULL,NULL --",     // UNION SELECT ile kolon sizdirma denemesi
            "\" OR \"\"=\"",                        // cift tirnak kacirma varyanti
            "'; WAITFOR DELAY '0:0:05' --",         // zaman tabanli kor sonda (yikici DEGIL, yalnizca uyur)
            "1' AND SUBSTRING(@@version,1,1)='M",   // kor mantiksal sonda (salt okuma)
            "%' OR OgrenciNo LIKE '%"               // LIKE/joker kacirma varyanti
        };

        /// <summary>
        /// <see cref="EnjeksiyonPayloadlari"/> icindeki zaman tabanli sondanin
        /// istedigi gecikme (ms). Olculen sure bunun altinda kalmalidir.
        /// </summary>
        protected const int ZamanSondasiEsigiMs = 5000;

        /// <summary>Zaman sondasinin dizideki indeksi (bulgularda ayrica raporlanir).</summary>
        protected const int ZamanSondasiIndeksi = 5;

        // =====================================================================
        // SENTETIK KIMLIKLER — gercek hesap/IP ASLA hedef alinmaz
        // =====================================================================

        /// <summary>
        /// Giris denemelerinde kullanilan alan adi. <c>.invalid</c> RFC 2606 ile
        /// kalici olarak cozumlenemez ayrilmistir; boyle bir e-posta hicbir
        /// zaman gercek bir Kullanicilar satirina karsilik GELEMEZ.
        /// </summary>
        protected const string SentetikAlanAdi = "@yok.invalid";

        /// <summary>SQL enjeksiyon senaryosunun IP bloku (RFC 5737 TEST-NET-2, belgeleme icin ayrilmis).</summary>
        protected const string IpBlokuEnjeksiyon = "198.51.100.";

        /// <summary>Kaba kuvvet senaryosunun IP bloku (RFC 5737 TEST-NET-3, belgeleme icin ayrilmis).</summary>
        protected const string IpBlokuBruteforce = "203.0.113.";

        /// <summary>
        /// <see cref="Cekirdek.Controllers.HesapController"/>'in hiz siniri
        /// dalinda TempData'ya yazdigi mesajin imzasi. Cekirdek DEGISTIRILMEDI;
        /// bu yalnizca cekirdegin ciktisini TANIMA olcutudur. Imza tutmazsa
        /// senaryo "hiz siniri olculemedi" der, uydurma sayi uretmez.
        /// </summary>
        protected const string HizSiniriMesajImzasi = "Çok fazla giriş denemesi";

        private static int _ipSayaci;

        /// <summary>
        /// Bu kosuya ozgu sentetik istemci IP'si uretir.
        /// <para>
        /// <b>Neden her cagride farkli son oktet:</b>
        /// <see cref="Cekirdek.Helpers.GirisHizSiniri"/> sayaci IP anahtarlidir
        /// ve penceresi 5 dakikadir. Sabit bir IP kullansaydik senaryo 5 dakika
        /// icinde ikinci kez calistirildiginda TUM denemeler daha ilk adimda
        /// kilitli gelir ve hicbir sey olculemezdi. Jüri sunumunda bir senaryo
        /// "ikinci kez calistirilamaz" olamaz.
        /// </para>
        /// <para>
        /// <b>Neden RFC 5737 bloklari:</b> bu adresler belgeleme icin ayrilmistir,
        /// internette yonlendirilmez ve operatorun/jürinin gercek IP'siyle
        /// cakismaz. Boylece hiz siniri sayaci gercek bir istemciyi kilitlemez.
        /// </para>
        /// </summary>
        protected static string SentetikIp(string blokOneki)
        {
            try
            {
                int sira = Interlocked.Increment(ref _ipSayaci);
                int sonOktet = (Math.Abs(sira) % 250) + 2; // 2..251
                return blokOneki + sonOktet.ToString(CultureInfo.InvariantCulture);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " SentetikIp hatasi: " + ex.Message);
                return blokOneki + "2";
            }
        }

        /// <summary>
        /// Bu calistirmaya ozgu kisa, benzersiz imza. Denetim kayitlarini
        /// BASKA kaynaklardan gelen es zamanli kayitlardan ayirmak icin kullanilir
        /// (giris denemesinde e-postanin icine gomulur, cekirdek bunu Aciklama'ya
        /// aynen yazar). Boylece "kac kayit bizim yuzumuzden dustu" sorusu
        /// TAHMIN degil OLCUM olur.
        /// </summary>
        protected static string KosumImzasi()
        {
            try
            {
                return "yora" + Guid.NewGuid().ToString("N").Substring(0, 10);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " KosumImzasi hatasi: " + ex.Message);
                return "yora00000000";
            }
        }

        // =====================================================================
        // DENETIM PENCERESI — IslemLoglari SADECE OKUNUR
        // =====================================================================

        /// <summary>
        /// IslemLoglari'ndan okunan tek satir. YORA bu tabloya YAZMAZ; buradaki
        /// tum erisim SELECT'tir (CLAUDE_YORA.md Bolum 4: kirmizi bolge tablolari
        /// YORA icin SALT OKUNURDUR).
        /// </summary>
        protected sealed class DenetimSatiri
        {
            public int IslemID { get; set; }
            public string IslemTipi { get; set; }
            public string Aciklama { get; set; }
        }

        private const string SqlSonIslemId = "SELECT ISNULL(MAX(IslemID), 0) FROM dbo.IslemLoglari";

        private const string SqlPencereyiOku =
            "SELECT IslemID, IslemTipi, Aciklama FROM dbo.IslemLoglari WHERE IslemID > @p0 ORDER BY IslemID";

        /// <summary>
        /// Olcum penceresini acar: o andaki en buyuk IslemID. Senaryo bittikten
        /// sonra <see cref="DenetimPenceresiOku"/> bu degerden BUYUK satirlari
        /// getirir; ikisinin farki "senaryonun urettigi gercek denetim kaydi
        /// sayisi"dir. COUNT(*) farki yerine ID esigi kullanilir cunku COUNT
        /// farki, arada silinen/eklenen satirlarda yaniltir.
        /// </summary>
        /// <returns>Baslangic IslemID; okunamazsa -1 (= olculemedi).</returns>
        protected static int DenetimPenceresiAc()
        {
            return TekDeger<int>(SqlSonIslemId, new object[0], "DenetimPenceresiAc", -1);
        }

        /// <summary>
        /// Pencere acildiktan sonra IslemLoglari'na dusen YENI satirlar.
        /// Pencere acilamamissa (baslangic &lt; 0) bos liste doner.
        /// <para>
        /// <b>Dikkat (bulgularda da yazilir):</b> pencere zaman araligi degil ID
        /// araligidir; senaryo calisirken sisteme baska bir kullanici da giris
        /// yaparsa onun kaydi da bu araliga duser. Bu yuzden senaryolar ayrica
        /// KENDI imzalarini (kosum imzasi / BR kodu / sentetik IP) iceren satirlari
        /// ayri sayar.
        /// </para>
        /// </summary>
        protected static List<DenetimSatiri> DenetimPenceresiOku(int baslangicIslemId)
        {
            if (baslangicIslemId < 0)
            {
                return new List<DenetimSatiri>();
            }

            return ListeOku<DenetimSatiri>(SqlPencereyiOku, new object[] { baslangicIslemId }, "DenetimPenceresiOku");
        }

        /// <summary>
        /// Penceredeki satirlardan, verilen islem tipine ve (istege bagli) icerik
        /// parcasina uyanlarin OLCULEN sayisi. <paramref name="islemTipi"/> null
        /// ise tip filtresi uygulanmaz.
        /// </summary>
        protected static int DenetimSayimi(List<DenetimSatiri> satirlar, IslemTipi? islemTipi, string icerikParcasi)
        {
            try
            {
                if (satirlar == null)
                {
                    return 0;
                }

                string tipMetni = islemTipi.HasValue ? islemTipi.Value.ToString() : null;

                return satirlar.Count(s =>
                    (tipMetni == null || string.Equals(s.IslemTipi, tipMetni, StringComparison.Ordinal)) &&
                    (string.IsNullOrEmpty(icerikParcasi) ||
                     (s.Aciklama != null && s.Aciklama.IndexOf(icerikParcasi, StringComparison.OrdinalIgnoreCase) >= 0)));
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " DenetimSayimi hatasi: " + ex.Message);
                return 0;
            }
        }

        /// <summary>
        /// Penceredeki satirlarin IslemTipi kirilimi ("GirisBasarisiz=8, Guvenlik=3"
        /// bicimindeki OLCULMUS ozet). Pencere bossa "—" doner.
        /// </summary>
        protected static string DenetimKirilimi(List<DenetimSatiri> satirlar)
        {
            try
            {
                if (satirlar == null || satirlar.Count == 0)
                {
                    return OlculmemisIsaret;
                }

                var parcalar = satirlar
                    .GroupBy(s => string.IsNullOrEmpty(s.IslemTipi) ? "(bos)" : s.IslemTipi, StringComparer.Ordinal)
                    .OrderByDescending(g => g.Count())
                    .ThenBy(g => g.Key, StringComparer.Ordinal)
                    .Select(g => g.Key + "=" + g.Count());

                return string.Join(", ", parcalar);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " DenetimKirilimi hatasi: " + ex.Message);
                return OlculmemisIsaret;
            }
        }

        // =====================================================================
        // GERCEK GIRIS EKRANINI CAGIRMA (HesapController.Giris POST)
        // =====================================================================

        /// <summary>Tek bir gercek giris denemesinin OLCULMUS sonucu. Hicbir alani tahmin degildir.</summary>
        protected sealed class GirisDenemesi
        {
            /// <summary>Sira numarasi (1'den baslar).</summary>
            public int Sira { get; set; }

            /// <summary>Denemede kullanilan (var olmayan) e-posta.</summary>
            public string Eposta { get; set; }

            /// <summary>Cekirdek action exception sizdirmadan dondu mu.</summary>
            public bool CagriTamamlandi { get; set; }

            /// <summary>Sizan exception'in tipi; yoksa null. (Bu, "sari olum ekrani" olcumudur.)</summary>
            public string IstisnaTipi { get; set; }

            /// <summary>Sizan exception'in mesaji; yoksa null.</summary>
            public string IstisnaMesaji { get; set; }

            /// <summary>Action'in dondurdugu sonuc tipi (ViewResult / RedirectToRouteResult / ...).</summary>
            public string SonucTipi { get; set; }

            /// <summary>
            /// Oturum acildi mi. Basarili giris DAIMA yonlendirme dondurur
            /// (RoleGoreYonlendir); giris ekraninin yeniden gosterilmesi (ViewResult)
            /// oturum ACILMADIGI anlamina gelir.
            /// </summary>
            public bool OturumAcildiMi { get; set; }

            /// <summary>Cekirdegin TempData["Hata"]'ya yazdigi mesaj (aynen); yoksa null.</summary>
            public string HataMesaji { get; set; }

            /// <summary>Deneme <see cref="Cekirdek.Helpers.GirisHizSiniri"/> tarafindan engellendi mi (OLCULDU).</summary>
            public bool HizSinirinaTakildiMi { get; set; }

            /// <summary>Cagrinin olculen suresi (ms). Zaman tabanli sonda bu alanla degerlendirilir.</summary>
            public long SureMs { get; set; }
        }

        /// <summary>
        /// GERCEK <see cref="Cekirdek.Controllers.HesapController"/>'in POST
        /// Giris action'ini dogrudan cagirir.
        ///
        /// <para>
        /// <b>Neden kendi kendine HTTP istegi atilmiyor:</b> YORA'nin kendi IIS
        /// worker'ina HttpClient ile istek atmasi, sunum sirasinda ayni worker'i
        /// bloklama riski tasir (CLAUDE_YORA.md Bolum 10: IIS worker'i bloklayan
        /// senkron bekleme YASAK). Bunun yerine action metodu surec ici cagrilir.
        /// </para>
        /// <para>
        /// <b>Sentetik istek baglami neden mesru:</b> action <c>Request.UserHostAddress</c>
        /// okur, dolayisiyla ControllerContext olmadan cagrilamaz. Bolum 6 zaten
        /// "kullanicilarin gercek HTTP oturumu degil surec ici is parcacigi olmasi"
        /// durumunu acikca SAHNE olarak siniflar. Cekirdek controller kodunun
        /// TEK SATIRI degistirilmemistir; degisen yalnizca cevresidir. Sahte
        /// baglam reflection ile DEGIL, <see cref="HttpContextBase"/> turevleriyle
        /// kurulur.
        /// </para>
        /// <para>
        /// <b>Bu cagri yolunda ne CALISMAZ (bulgularda durustce raporlanir):</b>
        /// <list type="bullet">
        /// <item><c>[ValidateAntiForgeryToken]</c> — filtreler yalnizca MVC hattinda calisir.</item>
        /// <item><c>ModelState</c> dogrulamasi — model binder devrede olmadigi icin
        /// ModelState bostur ve <c>IsValid</c> true gelir. Yani gercek HTTP yolunda
        /// bazi payload'lar <c>[EmailAddress]</c> ile daha sorguya ULASAMADAN
        /// elenirdi. Bu, olcumu ZORLASTIRAN yonde bir varsayimdir: payload'lari
        /// savunmanin daha derinine sokar, kolaylastirmaz.</item>
        /// </list>
        /// </para>
        /// <para>
        /// Exception sizdirmaz: cekirdek beklenmedik sekilde patlarsa bu bir
        /// BULGUDUR ve <see cref="GirisDenemesi.IstisnaTipi"/> alanina yazilir.
        /// </para>
        /// </summary>
        protected static GirisDenemesi GirisDene(string eposta, string parola, string ip)
        {
            var deneme = new GirisDenemesi { Eposta = eposta };
            var kronometre = Stopwatch.StartNew();
            Cekirdek.Controllers.HesapController kontrolcu = null;

            try
            {
                kontrolcu = new Cekirdek.Controllers.HesapController();
                kontrolcu.ControllerContext = new ControllerContext(
                    new SahteHttpBaglami(ip), new RouteData(), kontrolcu);

                var model = new Cekirdek.Models.ViewModels.GirisViewModel
                {
                    Eposta = eposta,
                    Parola = parola,
                    BeniHatirla = false
                };

                ActionResult cevap = kontrolcu.Giris(model);

                deneme.CagriTamamlandi = true;
                deneme.SonucTipi = cevap == null ? "(null)" : cevap.GetType().Name;

                // Basarili giris DAIMA RedirectToRouteResult dondurur; ViewResult
                // "giris ekrani yeniden gosterildi" yani oturum ACILMADI demektir.
                deneme.OturumAcildiMi = !(cevap is ViewResult);

                object hata;
                if (kontrolcu.TempData != null && kontrolcu.TempData.TryGetValue("Hata", out hata) && hata != null)
                {
                    deneme.HataMesaji = hata.ToString();
                }

                deneme.HizSinirinaTakildiMi = deneme.HataMesaji != null &&
                    deneme.HataMesaji.IndexOf(HizSiniriMesajImzasi, StringComparison.Ordinal) >= 0;
            }
            catch (Exception ex)
            {
                // Cekirdek action'in exception sizdirmasi BULGUDUR, gizlenmez.
                deneme.CagriTamamlandi = false;
                deneme.IstisnaTipi = ex.GetType().Name;
                deneme.IstisnaMesaji = ex.Message;
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " GirisDene sirasinda cekirdek istisna sizdirdi: " + ex.Message);
            }
            finally
            {
                kronometre.Stop();

                if (kontrolcu != null)
                {
                    try
                    {
                        kontrolcu.Dispose();
                    }
                    catch (Exception ex)
                    {
                        Trace.TraceError(YoraSabitler.LOG_ONEKI + " HesapController birakilamadi: " + ex.Message);
                    }
                }
            }

            deneme.SureMs = kronometre.ElapsedMilliseconds;
            return deneme;
        }

        // =====================================================================
        // Ham SQL okuyuculari (yalnizca SELECT)
        // =====================================================================

        /// <summary>Tek skaler deger okur; okunamazsa <paramref name="varsayilan"/> doner.</summary>
        protected static T TekDeger<T>(string sql, object[] parametreler, string cagiran, T varsayilan)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var liste = db.Database.SqlQuery<T>(sql, parametreler ?? new object[0]).ToList();
                    return liste.Count > 0 ? liste[0] : varsayilan;
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " " + cagiran + " hatasi: " + ex.Message);
                return varsayilan;
            }
        }

        /// <summary>Satir listesi okur; okunamazsa bos liste doner.</summary>
        protected static List<T> ListeOku<T>(string sql, object[] parametreler, string cagiran)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    return db.Database.SqlQuery<T>(sql, parametreler ?? new object[0]).ToList();
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " " + cagiran + " hatasi: " + ex.Message);
                return new List<T>();
            }
        }

        // =====================================================================
        // SENTETIK HTTP BAGLAMI
        // ---------------------------------------------------------------------
        // Reflection YOKTUR. Yalnizca cekirdek action'in gercekten dokundugu
        // uyeler gecersiz kilinir; geri kalani taban sinifta kalir. Boylece
        // action ileride baska bir uyeye dokunmaya baslarsa sessizce yanlis
        // davranmak yerine ACIKCA NotImplementedException ile patlar ve bu,
        // GirisDenemesi.IstisnaTipi olarak RAPORLANIR.
        // =====================================================================

        private sealed class SahteHttpIstegi : HttpRequestBase
        {
            private readonly string _ip;
            private readonly NameValueCollection _bosKoleksiyon = new NameValueCollection();
            private readonly HttpCookieCollection _cerezler = new HttpCookieCollection();

            internal SahteHttpIstegi(string ip)
            {
                _ip = ip;
            }

            /// <summary>GirisHizSiniri'nin anahtari. Senaryonun kontrol ettigi TEK alan budur.</summary>
            public override string UserHostAddress { get { return _ip; } }

            public override string this[string anahtar] { get { return null; } }

            public override NameValueCollection Headers { get { return _bosKoleksiyon; } }

            public override NameValueCollection Form { get { return _bosKoleksiyon; } }

            public override NameValueCollection QueryString { get { return _bosKoleksiyon; } }

            public override NameValueCollection ServerVariables { get { return _bosKoleksiyon; } }

            public override HttpCookieCollection Cookies { get { return _cerezler; } }

            public override string HttpMethod { get { return "POST"; } }

            public override string RawUrl { get { return "/Hesap/Giris"; } }

            public override string UserAgent { get { return YoraSabitler.LOG_ONEKI + " sentetik guvenlik senaryosu"; } }

            /// <summary>Daima false: BaseController'in cerezden oturum kurtarma dali TETIKLENMEZ.</summary>
            public override bool IsAuthenticated { get { return false; } }
        }

        private sealed class SahteHttpCevabi : HttpResponseBase
        {
            private readonly HttpCookieCollection _cerezler = new HttpCookieCollection();

            public override HttpCookieCollection Cookies { get { return _cerezler; } }

            public override int StatusCode { get; set; }

            public override bool TrySkipIisCustomErrors { get; set; }
        }

        private sealed class SahteHttpBaglami : HttpContextBase
        {
            private readonly SahteHttpIstegi _istek;
            private readonly SahteHttpCevabi _cevap = new SahteHttpCevabi();
            private readonly Hashtable _ogeler = new Hashtable();

            internal SahteHttpBaglami(string ip)
            {
                _istek = new SahteHttpIstegi(ip);
            }

            public override HttpRequestBase Request { get { return _istek; } }

            public override HttpResponseBase Response { get { return _cevap; } }

            public override IDictionary Items { get { return _ogeler; } }

            public override IPrincipal User { get; set; }

            /// <summary>
            /// Oturum YOKTUR ve olmamalidir: hedeflenen tek yol basarisiz giris
            /// yoludur ve o yol Session'a HIC dokunmaz. Basarili giris dalina
            /// girilirse burasi null doner ve cagri patlar — bu da bir bulgudur,
            /// sessizce "giris basarili" gorunmesinden iyidir.
            /// </summary>
            public override HttpSessionStateBase Session { get { return null; } }
        }
    }
}
