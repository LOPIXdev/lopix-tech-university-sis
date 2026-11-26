using System;
using System.Diagnostics;
using System.Text;
using System.Web.Mvc;
using OBSbbs.Helpers;
using OBSbbs.Yeda.Filters;
using OBSbbs.Yora.Core;
using OBSbbs.Yora.Filters;
using OBSbbs.Yora.Services;

namespace OBSbbs.Yora.Controllers
{
    /// <summary>
    /// Juri'nin telefonundan (QR ile) actigi ANONIM mobil kumandanin
    /// controller'i. <b>Projedeki tek anonim yazma yolu budur</b>; erisimin
    /// tamami <see cref="YoraKumandaKapisiAttribute"/>'nin dort katmanindan
    /// gecer (token → modul → kosu → hiz siniri).
    ///
    /// <para>
    /// <b>[AllowAnonymous] GEREKCESI.</b> Juri uyesi OBS'de kullanici degildir;
    /// sunum ortasinda kimseye kullanici adi/parola verilmez. Kimlik yerine
    /// KISA OMURLU PAYLASILAN SIR (operatorun urettigi 4 haneli PIN ve onun
    /// karsiliginda verilen imzali belirtec) kullanilir ve bu kimligin yetkisi
    /// bilerek TEK bir eyleme indirgenmistir: <b>vites</b>.
    /// Baslat/durdur/geri al/senaryo yetkileri bu controller'da YOKTUR ve
    /// eklenmeyecektir — onlar oturum acmis operatorun
    /// (<see cref="YoraController"/>, <c>[RolYetki(RolTipi.Admin)]</c>) isidir.
    /// </para>
    ///
    /// <para>
    /// <b>[TelemetriDisi] GEREKCESI (CLAUDE_FXB.md Bolum 4.5 geregi raporlanan
    /// karar).</b> Bu controller'a gelen istekler (a) ANONIM ve OTURUMSUZDUR,
    /// (b) YUKSEK FREKANSLIDIR (kumanda ekrani <see cref="Durum"/>'u surekli
    /// yoklar, juri vitesi arka arkaya cevirir). YEDA'nin telemetrisi SEANS
    /// BAZLIDIR: bu istekler oturumsuz olduklari icin ya sahte/bos bir seansa
    /// yazilir ya da her istekte yeni seans acar; her iki durumda da tampon
    /// dolar ve okuyucu panelinin BAGLAMI BOZULUR (gercek kullanici akisi,
    /// anonim vites trafiginin altinda kaybolur). Bu yuzden controller YEDA
    /// telemetrisinden tamamen muaftir.
    /// </para>
    ///
    /// <para>
    /// <b>CSRF NOTU — projedeki kuralin BILINCLI ve SINIRLI istisnasi.</b>
    /// Projenin butun yazma action'lari <c>[AjaxValidateAntiForgeryToken]</c>
    /// kullanir; bu controller KULLANMAZ. Sebep teknik bir zorunluluktur:
    /// anti-forgery token, oturum cerezine bagli bir kullanici kimligi
    /// gerektirir — anonim ve cerezsiz bir istemcide uretilecek/dogrulanacak
    /// bir token YOKTUR. Yerine <b>Katman 1'in belirteci</b> gecer:
    /// saldirganin kurbanin tarayicisina istek yaptirabilmesi CSRF icin
    /// yeterlidir, ama bu endpoint'e yazabilmek icin belirteci BILMESI gerekir
    /// ve belirtec cerezde/depoda tasinmadigi (yalnizca sayfanin JS degiskeninde
    /// durdugu) icin tarayici onu kendiliginden eklemez. Yani sirri bilen zaten
    /// dogrudan istek atabilir, bilmeyen kurban uzerinden de atamaz. Istisnanin
    /// yuzeyi tek bir eylemle (vites) sinirli ve etkisi geri alinabilir (bir
    /// sonraki vites eski degeri geri getirir).
    /// </para>
    ///
    /// <para>
    /// Bu controller'da LINQ ve is kurali YOKTUR; hepsi
    /// <see cref="YoraKumandaServisi"/>'ne delege edilir.
    /// </para>
    /// </summary>
    [AllowAnonymous]
    [TelemetriDisi]
    [YoraKumandaKapisi]
    public class YoraKumandaController : Controller
    {
        private const string LOG_ONEKI = YoraSabitler.LOG_ONEKI + "[KUMANDA]";

        /// <summary>Kumanda arayuzunun view yolu (PIN ekrani + vites ekrani ayni dosyadadir).</summary>
        private const string ARAYUZ_YOLU = "~/Yora/Views/YoraKumanda/Index.cshtml";

        /// <summary>
        /// Bir kumanda oturumunun BASARIYLA kurulduğunu operator ekranina
        /// bildiren SignalR olay tipi (FFB 5.1-ek6). <see cref="YoraKumandaServisi.OLAY_TIPI_KUMANDA"/>
        /// ("kumanda" — VITES degisimi) ile KARISTIRILMAMALIDIR; bu ayri bir
        /// olaydir ve yalnizca <see cref="PinDogrula"/> basarili donunce
        /// (yani bir belirtec URETILDIGINDE) bir kez yayinlanir.
        /// <para>
        /// Sabit bilerek burada durur, <see cref="YoraYayinci"/>'ye
        /// EKLENMEMISTIR — <see cref="YoraKumandaServisi.OLAY_TIPI_KUMANDA"/>
        /// ile AYNI desen (CLAUDE_YORA.md "dur, sor" kurali: o dosya bu
        /// gorevin dokunma listesinde degildir).
        /// </para>
        /// </summary>
        public const string OLAY_TIPI_KUMANDA_BAGLANDI = "kumandaBaglandi";

        private readonly YoraKumandaServisi _kumandaServisi = new YoraKumandaServisi();

        /// <summary>
        /// QR'in actigi sayfa: <b>PIN GIRIS EKRANI</b> (FFB 5.1-ek4).
        /// <para>
        /// Artik <c>t</c> parametresi ALMAZ — QR sir tasimaz, sabit bir adrestir.
        /// Sayfa her acilista Ekran 1 (kod girisi) ile baslar; belirtec yalnizca
        /// JS degiskeninde yasadigi icin sayfa yenilendiginde kod yeniden
        /// istenir (kasitli: bkz. <see cref="YoraPinYoneticisi"/>).
        /// </para>
        /// <para>
        /// Bu action Katman 1'den MUAFTIR
        /// (<see cref="YoraKumandaBelirtecMuafiAttribute"/>): belirteci almanin
        /// yolu bu sayfadan gecer. View dosyasi cozulemezse exception
        /// FIRLATILMAZ (Bolum 10), duz metin doner.
        /// </para>
        /// </summary>
        [HttpGet]
        [YoraKumandaBelirtecMuafi]
        public ActionResult Index()
        {
            try
            {
                // NOT: bu ekran SignalR KULLANMAZ (bkz. Index.cshtml script
                // yorumu — telefon tarayicisinda kopma riski nedeniyle polling
                // tercih edildi), dolayisiyla GRUP_KUMANDA'ya KATILMAZ.
                if (!ArayuzHazirMi())
                {
                    return Content(
                        Ui.Text("YoraServer.TheYORARemoteIsAvailableButItsInterfaceCould"),
                        "text/plain",
                        Encoding.UTF8);
                }

                return View(ARAYUZ_YOLU);
            }
            catch (Exception ex)
            {
                Trace.TraceError(LOG_ONEKI + " Index hatasi: " + ex.Message);

                return Content(Ui.Text("YoraServer.CouldNotOpenTheRemoteInterface"), "text/plain", Encoding.UTF8);
            }
        }

        /// <summary>
        /// <b>KAPI GIRISI:</b> operatorun ekrandan okuttugu 4 haneli PIN'i
        /// dogrular ve basariliysa kisa omurlu, HMAC imzali bir oturum belirteci
        /// dondurur. Istemci bu belirteci yalnizca JS degiskeninde tutar
        /// (localStorage/cookie YASAK) ve sonraki her istekte geri gonderir.
        /// <para>
        /// Katman 1'den muaftir (belirtec ancak buradan alinir), ama Katman 2/3/4
        /// AYNEN uygulanir: koşu calismiyorken PIN denemesi bile kabul edilmez
        /// ve denemeler IP basina hiz sinirina takilir. Ustune
        /// <see cref="YoraPinYoneticisi"/> PIN basina hatali deneme sayar; sinir
        /// asilinca kod kendini gecersiz kilar (kaba kuvvet freni).
        /// </para>
        /// <para>
        /// Basarisiz yanit TEKNIK AYRINTI VERMEZ: "kod yanlis mi, suresi mi
        /// doldu, deneme hakki mi bitti" ayrimi istemciye sizmaz — hepsi ayni
        /// nazik mesaji alir.
        /// </para>
        /// </summary>
        [HttpPost]
        [YoraKumandaBelirtecMuafi]
        public JsonResult PinDogrula(string pin)
        {
            try
            {
                if (!YoraPinYoneticisi.Dogrula(pin))
                {
                    return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.InvalidCodeTryAgain")));
                }

                string belirtec = YoraPinYoneticisi.BelirtecUret();

                if (string.IsNullOrEmpty(belirtec))
                {
                    // PIN dogruydu ama arada gecersiz kilindi (koşu durdu vb.).
                    return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.InvalidCodeTryAgain")));
                }

                // FFB 5.1-ek6: operator ekranina "bir kumanda baglandi" haberi.
                // YoraYayinci'nin normal (batching) kuyrugundan gider — bu olay
                // her PIN dogrulamasinda bir kez olusur, saniyede binlerce
                // OLMADIGI icin akilli kisitlamaya/anlik yayina IHTIYAC yoktur.
                YoraYayinci.Ekle(OLAY_TIPI_KUMANDA_BAGLANDI, YoraKosuDurumu.AktifKosuId, new { });

                var sonuc = SonucModel.BasariliSonuc(Ui.Text("YoraServer.RemoteUnlocked"));
                sonuc.Veri = new
                {
                    belirtec = belirtec,
                    gecerlilikDakika = YoraAyar.PinGecerlilikDakika
                };

                return Json(sonuc);
            }
            catch (Exception ex)
            {
                Trace.TraceError(LOG_ONEKI + " PinDogrula hatasi: " + ex.Message);
                return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.CouldNotVerifyTheCode")));
            }
        }

        /// <summary>
        /// Juri vitesi: hedefi ayarlar. <paramref name="yuzde"/> disaridan gelir
        /// ve serviste <c>[0, 100]</c> araligina KIRPILIR.
        /// <para>
        /// Yalnizca kosu "Calisiyor" iken ve GECERLI BELIRTECLE calisir —
        /// Katman 3 ve Katman 1 bunlari bu metoda gelmeden once kontrol eder.
        /// </para>
        /// </summary>
        /// <param name="yuzde">Istenen yuk yuzdesi (kirpilir).</param>
        /// <param name="belirtec">
        /// Oturum belirteci. Dogrulamasi <see cref="YoraKumandaKapisiAttribute"/>
        /// Katman 1'de YAPILMISTIR; imzasi tutmayan istek buraya HIC ULASMAZ.
        /// Parametre, sozlesmenin gorunur olmasi icin imzada durur.
        /// </param>
        [HttpPost]
        public JsonResult Vites(int yuzde, string belirtec)
        {
            try
            {
                return Json(_kumandaServisi.VitesUygula(yuzde));
            }
            catch (Exception ex)
            {
                Trace.TraceError(LOG_ONEKI + " Vites hatasi: " + ex.Message);
                return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.CouldNotApplyTheLoadLevel")));
            }
        }

        /// <summary>
        /// Kumanda ekraninin yokladigi HAFIF durum JSON'u: mevcut yuzde,
        /// eszamanli kullanici, islem/sn ve alarm seviyesi. Okuma action'i
        /// oldugu icin kosu calismasa da bilgi verir (Katman 3 yalnizca yazma
        /// isteklerini keser) — ama Katman 1 BURADA DA gecerlidir: gecerli
        /// belirteci olmayan bir istemci durum bilgisi de alamaz, dolayisiyla
        /// PIN ekranindaki bir tarayici polling'e hic baslamaz.
        /// </summary>
        [HttpGet]
        public JsonResult Durum()
        {
            try
            {
                return Json(_kumandaServisi.DurumOzeti(), JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Trace.TraceError(LOG_ONEKI + " Durum hatasi: " + ex.Message);
                return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.CouldNotRetrieveStatus")), JsonRequestBehavior.AllowGet);
            }
        }

        /// <summary>
        /// <see cref="ARAYUZ_YOLU"/> view dosyasi cozulebiliyor mu. Hata
        /// halinde "hazir degil" kabul edilir (fail-safe).
        /// </summary>
        private bool ArayuzHazirMi()
        {
            try
            {
                ViewEngineResult sonuc = ViewEngines.Engines.FindView(ControllerContext, ARAYUZ_YOLU, null);

                if (sonuc == null || sonuc.View == null)
                {
                    return false;
                }

                sonuc.ViewEngine.ReleaseView(ControllerContext, sonuc.View);
                return true;
            }
            catch (Exception ex)
            {
                Trace.TraceError(LOG_ONEKI + " Arayuz view'i cozulemedi: " + ex.Message);
                return false;
            }
        }
    }
}
