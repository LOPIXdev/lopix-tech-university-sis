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
    /// TEK KULLANIMLIK PAYLASILAN SIR (Katman 1 token) kullanilir ve bu
    /// kimligin yetkisi bilerek TEK bir eyleme indirgenmistir: <b>vites</b>.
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
    /// bir token YOKTUR. Yerine <b>Katman 1'in paylasilan sirri</b> gecer:
    /// saldirganin kurbanin tarayicisina istek yaptirabilmesi CSRF icin
    /// yeterlidir, ama bu endpoint'e yazabilmek icin token'i BILMESI gerekir
    /// ve token cerezde tasinmadigi icin tarayici onu kendiliginden eklemez.
    /// Yani sirri bilen zaten dogrudan istek atabilir, bilmeyen kurban
    /// uzerinden de atamaz. Istisnanin yuzeyi tek bir eylemle (vites) sinirli
    /// ve etkisi geri alinabilir (bir sonraki vites eski degeri geri getirir).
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

        /// <summary>Kumanda arayuzunun view yolu. Dosya FFB 5.2'de olusturulacaktir.</summary>
        private const string ARAYUZ_YOLU = "~/Yora/Views/YoraKumanda/Index.cshtml";

        private readonly YoraKumandaServisi _kumandaServisi = new YoraKumandaServisi();

        /// <summary>
        /// Kumanda arayuzu (QR'in actigi sayfa). Icerik FFB 5.2'de doldurulacak.
        /// <para>
        /// View dosyasi henuz yoksa exception FIRLATILMAZ (Bolum 10): kapinin
        /// calistigini soyleyen duz metin doner. Boylece 5.2'den once QR/kapi
        /// testi yapilabilir ve juri onunde sari ekran riski olusmaz.
        /// </para>
        /// </summary>
        /// <param name="t">Kapi token'i. Dogrulamasi <see cref="YoraKumandaKapisiAttribute"/>'de YAPILMISTIR; burada yalnizca arayuze tasinir.</param>
        [HttpGet]
        public ActionResult Index(string t)
        {
            try
            {
                // Token zaten Katman 1'den gecti; sonraki Vites/Durum
                // isteklerinde geri gonderebilmek icin view'a tasiyoruz.
                // NOT: bu ekran SignalR KULLANMAZ (bkz. Index.cshtml script
                // yorumu — telefon tarayicisinda kopma riski nedeniyle
                // polling tercih edildi), dolayisiyla GRUP_KUMANDA'ya
                // KATILMAZ; burada tasinmasina gerek yoktur.
                ViewBag.Token = t;

                if (!ArayuzHazirMi())
                {
                    return Content(
                        "YORA kumanda kapısı çalışıyor. Arayüz henüz kurulmadı (FFB 5.2).",
                        "text/plain",
                        Encoding.UTF8);
                }

                return View(ARAYUZ_YOLU);
            }
            catch (Exception ex)
            {
                Trace.TraceError(LOG_ONEKI + " Index hatasi: " + ex.Message);

                return Content("Kumanda arayüzü açılamadı.", "text/plain", Encoding.UTF8);
            }
        }

        /// <summary>
        /// Juri vitesi: hedefi ayarlar. <paramref name="yuzde"/> disaridan gelir
        /// ve serviste <c>[0, 100]</c> araligina KIRPILIR.
        /// <para>
        /// Yalnizca kosu "Calisiyor" iken calisir — Katman 3 bunu bu metoda
        /// gelmeden once kontrol eder.
        /// </para>
        /// </summary>
        [HttpPost]
        public JsonResult Vites(int yuzde)
        {
            try
            {
                return Json(_kumandaServisi.VitesUygula(yuzde));
            }
            catch (Exception ex)
            {
                Trace.TraceError(LOG_ONEKI + " Vites hatasi: " + ex.Message);
                return Json(SonucModel.HataSonuc("Vites uygulanamadı."));
            }
        }

        /// <summary>
        /// Kumanda ekraninin yokladigi HAFIF durum JSON'u: mevcut yuzde,
        /// eszamanli kullanici, islem/sn ve alarm seviyesi. Okuma action'i
        /// oldugu icin kosu calismasa da bilgi verir (Katman 3 yalnizca yazma
        /// isteklerini keser).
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
                return Json(SonucModel.HataSonuc("Durum alınamadı."), JsonRequestBehavior.AllowGet);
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
