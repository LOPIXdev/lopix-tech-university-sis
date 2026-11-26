using OBSbbs.Filters;
using OBSbbs.Helpers;
using OBSbbs.Ortak;
using OBSbbs.Yeda.Filters;
using OBSbbs.Yora.Core;
using OBSbbs.Yora.Models;
using OBSbbs.Yora.Services;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace OBSbbs.Yora.Controllers
{
    /// <summary>
    /// YORA operator/teshis ekranlarinin controller'i.
    /// <para>
    /// [TelemetriDisi] GEREKCESI: YORA ekranlari saniyede onlarca istek
    /// uretecek (ping, test yayini, ileride canli telemetri polling'i); bu
    /// istekler YEDA'nin telemetri tamponunu doldurup okuyucu panelinin
    /// baglamini bozar. Bu yuzden bu controller YEDA telemetrisinden tamamen
    /// muaftir.
    /// </para>
    /// <para>
    /// Bu controller'da LINQ ve is kurali YOKTUR — hepsi <see cref="YoraKosuServisi"/>'ne
    /// delege edilir (CLAUDE.md FFB gorevi gerekcesi).
    /// </para>
    /// </summary>
    [RolYetki(RolTipi.Admin)]
    [TelemetriDisi]
    public class YoraController : Controller
    {
        private readonly YoraKosuServisi _kosuServisi = new YoraKosuServisi();
        private readonly YoraSahneServisi _sahneServisi = new YoraSahneServisi();

        /// <summary>YORA SignalR teshis ekrani. Kendi minimal layout'unu kullanir.</summary>
        [HttpGet]
        public ActionResult Teshis()
        {
            if (!YoraAyar.Aktif)
            {
                return HttpNotFound();
            }

            ViewBag.GrupOperator = YoraSabitler.GRUP_OPERATOR;
            return View("~/Yora/Views/Yora/Teshis.cshtml");
        }

        /// <summary>YORA komuta merkezi (juri sunum ekrani). Kendi koyu layout'unu kullanir.</summary>
        [HttpGet]
        public ActionResult Merkez()
        {
            if (!YoraAyar.Aktif)
            {
                return HttpNotFound();
            }

            ViewBag.GrupOperator = YoraSabitler.GRUP_OPERATOR;
            return View("~/Yora/Views/Yora/Merkez.cshtml");
        }

        [AllowAnonymous]
        public ActionResult Gecis()
        {
            return View();
        }

        /// <summary>Yeni bir simulasyon kosusu baslatir.</summary>
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult Baslat(string senaryoAdi)
        {
            if (!YoraAyar.Aktif)
            {
                return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.YORAIsDisabled")));
            }

            var sonuc = _kosuServisi.KosuBaslat(SessionHelper.KullaniciID, senaryoAdi, Ui.Language);
            return Json(sonuc);
        }

        /// <summary>Calisan kosuyu durdurur (golge veriyi silmez).</summary>
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult Durdur()
        {
            if (!YoraAyar.Aktif)
            {
                return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.YORAIsDisabled")));
            }

            var sonuc = _kosuServisi.KosuDurdur();
            return Json(sonuc);
        }

        /// <summary>Sovun "tek tik" duzenlemesi: kosuyu durdurur, kapanis ozetini alir ve golge dunyayi tamamen siler.</summary>
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult GeriAl()
        {
            if (!YoraAyar.Aktif)
            {
                return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.YORAIsDisabled")));
            }

            var sonuc = _kosuServisi.SistemiEskiHalineDondur(SessionHelper.KullaniciID);
            return Json(sonuc);
        }

        /// <summary>
        /// Gercek tablolara dokunulmadigini kanitlayan salt-okuma raporu +
        /// "kosu oncesi / su an / fark" kiyaslamasi (FFB 4.3 dogrulama paneli).
        /// GET ve POST kabul eder: GET -&gt; eski Teshis ekrani; POST -&gt;
        /// Merkez'in App.ajaxGonder cagrisi. Salt-okuma oldugu icin
        /// anti-forgery zorunlu degildir.
        /// </summary>
        [AcceptVerbs(HttpVerbs.Get | HttpVerbs.Post)]
        public JsonResult Dogrulama()
        {
            if (!YoraAyar.Aktif)
            {
                return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.YORAIsDisabled")), JsonRequestBehavior.AllowGet);
            }

            var sonuc = _kosuServisi.DogrulamaKiyasla();
            return Json(sonuc, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public async Task<ActionResult> TestYuk(int hedef = 100, bool baslat = false, bool durdur = false)
        {
            var motor = OBSbbs.Yora.Services.YoraYukUretici.Ornek;

            if (durdur)
            {
                await motor.Durdur();
                return Json(new { Mesaj = Ui.Text("YoraServer.LoadEngineStopped"), Durum = motor.AnlikDurum() }, JsonRequestBehavior.AllowGet);
            }

            var kosuId = OBSbbs.Yora.Core.YoraKosuDurumu.AktifKosuId;
            if (!kosuId.HasValue)
            {
                return Content(Ui.Text("YoraServer.StartARunInYORADiagnosticsFirst"));
            }

            var durum = motor.AnlikDurum();

            // Motor kapaliysa ve baslatma istendiyse
            if (!durum.Calisiyor && baslat)
            {
                OBSbbs.Yora.Services.YoraLogServisi.TahliyeBaslat();
                // Task.Run ile fire-and-forget baslat (istegi kilitlemesin)
                _ = Task.Run(() => motor.Baslat(kosuId.Value, CancellationToken.None));
                await Task.Delay(300); // Katalog yuklensin
            }

            // Jüri vitesi: hedefi degistir
            motor.HedefiDegistir(hedef);

            durum = motor.AnlikDurum();
            return Json(new
            {
                Calisiyor = durum.Calisiyor,
                Hedef = durum.HedefEszamanli,
                CalisanGorev = durum.CalisanGorevSayisi,
                AktifDb = durum.AktifDbIslemi,
                KapiKuyrugu = durum.KapiKuyrukDerinligi,
                KapiKapasitesi = durum.DbKapiKapasitesi,
                Sonlanmayan = durum.SonlanmayanGorevSayisi
            }, JsonRequestBehavior.AllowGet);
        }

        /// <summary>Kodu verilen senaryoyu calistirir. Is kurali burada YOKTUR, tamami <see cref="YoraSenaryoMotoru"/>'ne delege edilir.</summary>
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public async Task<JsonResult> SenaryoCalistir(string kod)
        {
            if (!YoraAyar.Aktif)
            {
                return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.YORAIsDisabled")));
            }

            var sonuc = await YoraSenaryoMotoru.CalistirAsync(kod, YoraKosuDurumu.IptalTokenu);

            // FFB 6.1: senaryo sonucunu kapanis paketinin RAM tamponuna kaydet.
            YoraRaporPaketiServisi.SenaryoSonucuKaydet(YoraKosuDurumu.AktifKosuId, sonuc);

            return Json(sonuc);
        }

        /// <summary>
        /// Tek dugmeli sahne akisini baslatir (hazirlik → geri sayim → dusuk
        /// hedefli yuk → isinma → senaryo zinciri → serbest mod). Cagri ANINDA
        /// doner; sahne fire-and-forget arka planda calisir (bkz.
        /// <see cref="YoraSahneServisi.SahneBaslat"/> cagirana notu) — istek is
        /// parcacigi sunum boyunca TUTULMAZ.
        /// </summary>
        /// <param name="geriSayimAtla">
        /// true ise Adim 2 (geri sayim) atlanir — prova/test kosulari icin
        /// Merkez ekranindaki onay kutusundan gelir, varsayilan false.
        /// </param>
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult SahneBaslat(bool geriSayimAtla = false)
        {
            if (!YoraAyar.Aktif)
            {
                return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.YORAIsDisabled")));
            }

            int operatorKullaniciId = SessionHelper.KullaniciID;
            string language = Ui.Language;
            _ = Task.Run(() => _sahneServisi.SahneBaslat(operatorKullaniciId, geriSayimAtla, language));

            return Json(SonucModel.BasariliSonuc(Ui.Text("YoraServer.StartingScene")));
        }

        /// <summary>Calisan sahneyi (hangi adimda olursa olsun) ve altindaki kosuyu/yuku durdurur.</summary>
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult SahneDurdur()
        {
            if (!YoraAyar.Aktif)
            {
                return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.YORAIsDisabled")));
            }

            var sonuc = _sahneServisi.SahneDurdur();
            return Json(sonuc);
        }

        /// <summary>
        /// <b>YIKICI ISLEM (FFB 5.1-ek5).</b> Bir oturumu tamamen bastan
        /// baslatir: koşu calisiyorsa durdurur, golge veriyi siler, kumanda
        /// PIN'ini (ve ona bagli tum acik kumanda oturumlarini) gecersiz kilar,
        /// RAM log/telemetri tamponlarini bosaltir ve tum baglı istemcilere
        /// "seansSifirlandi" paketiyle haber verir.
        /// <para>
        /// <b>Durdur/GeriAl'dan farki:</b> onlar PIN'e ARTIK DOKUNMAZ (PIN
        /// yasam dongusu koşununkinden bagimsizdir); bu action PIN'i olduren
        /// TEK yerdir. Is kurali burada YOKTUR, tamami
        /// <see cref="YoraKosuServisi.SeansiSifirla"/>'ya delege edilir.
        /// </para>
        /// </summary>
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult SeansiSifirla()
        {
            if (!YoraAyar.Aktif)
            {
                return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.YORAIsDisabled")));
            }

            var sonuc = _kosuServisi.SeansiSifirla(SessionHelper.KullaniciID);
            return Json(sonuc);
        }

        /// <summary>
        /// <b>Operatorun kumanda kodu uretme dugmesi (FFB 5.1-ek4).</b> O anki
        /// koşu icin yeni bir 4 haneli PIN uretir ve ekrana dondurur; juri bu
        /// kodu QR ile actigi kumanda ekranina elle girer.
        /// <para>
        /// Yalnizca koşu <see cref="YoraKosuAsamasi.Calisiyor"/> iken calisir:
        /// kod, koşu kimligine baglidir ve koşu bitince
        /// <see cref="YoraKosuServisi"/> tarafindan temizlenir. Her cagri
        /// ONCEKI KODU VE ONA BAGLI TUM ACIK KUMANDA OTURUMLARINI gecersiz
        /// kilar — "kodu yanlis kisi gordu" durumunun cozumu tek tiktir.
        /// </para>
        /// <para>
        /// Is kurali burada YOKTUR; uretim/gecersiz kilma
        /// <see cref="YoraPinYoneticisi"/>'ne delege edilir. PIN yalnizca bu
        /// yanitta, oturum acmis operatore doner; loglanmaz.
        /// </para>
        /// </summary>
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult KumandaKoduUret()
        {
            if (!YoraAyar.Aktif)
            {
                return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.YORAIsDisabled")));
            }

            if (YoraKosuDurumu.Durum != YoraKosuAsamasi.Calisiyor)
            {
                return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.ARemoteCodeCanOnlyBeGeneratedDuringAn")));
            }

            Guid? kosuId = YoraKosuDurumu.AktifKosuId;

            if (!kosuId.HasValue)
            {
                return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.NoActiveRunWasFound")));
            }

            string pin = YoraPinYoneticisi.YeniPinUret(kosuId.Value);

            if (string.IsNullOrEmpty(pin))
            {
                return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.CouldNotGenerateARemoteCode")));
            }

            var sonuc = SonucModel.BasariliSonuc(Ui.Text("YoraServer.RemoteCodeGenerated"));
            sonuc.Veri = new
            {
                pin = pin,
                gecerlilikDakika = YoraAyar.PinGecerlilikDakika
            };

            return Json(sonuc);
        }

        /// <summary>
        /// FFB 6.1 — Kosuyu durdurur ve rapor paketini uretip dondurur ama golge
        /// dunyayi TEMIZLEMEZ ("once raporu gor, sonra temizle" sirasi icin).
        /// Is kurali yoktur; <see cref="YoraKosuServisi.KosuyuSonlandir"/>'a delege edilir.
        /// </summary>
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult Sonlandir()
        {
            if (!YoraAyar.Aktif)
            {
                return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.YORAIsDisabled")));
            }

            var sonuc = _kosuServisi.KosuyuSonlandir();
            return Json(sonuc);
        }

        /// <summary>
        /// FFB 6.1 — Bir kosunun rapor paketini dondurur (teshis/onizleme).
        /// <paramref name="kosuId"/> verilmezse en son kosunun paketi doner.
        /// Salt-okuma oldugu icin anti-forgery zorunlu degildir.
        /// </summary>
        [HttpGet]
        public JsonResult RaporPaketi(Guid? kosuId)
        {
            if (!YoraAyar.Aktif)
            {
                return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.YORAIsDisabled")), JsonRequestBehavior.AllowGet);
            }

            YoraRaporPaketi paket = kosuId.HasValue
                ? YoraRaporPaketiServisi.Getir(kosuId.Value)
                : YoraRaporPaketiServisi.SonPaket();

            if (paket == null)
            {
                return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.ReportPackageNotFound")), JsonRequestBehavior.AllowGet);
            }

            var sonuc = SonucModel.BasariliSonuc(Ui.Text("YoraServer.ReportPackageRetrieved"));
            sonuc.Veri = paket;
            return Json(sonuc, JsonRequestBehavior.AllowGet);
        }

        /// <summary>
        /// FFB 6.2 — Kosunun KAPANIS RAPORUNU uretir (markdown). Once LLM
        /// denenir, basarisiz olursa yerel analist devreye girer; rapor MUTLAKA
        /// uretilir (Katman 3 yoktur). Is kurali burada YOKTUR, tamami
        /// <see cref="YoraAnalizServisi.RaporUret"/>'e delege edilir.
        /// <para>
        /// Uzun surebilecegi icin (bkz. <c>Yora.RaporZamanAsimiSn</c>) cagri
        /// asenkrondur; AI hatasi ekrana DEGIL yalnizca Trace'e yazilir, ekrana
        /// giden tek sey raporun kendisi ve kaynak etiketidir ("ai" | "yerel").
        /// </para>
        /// <para>
        /// <paramref name="kosuId"/> NULLABLE'dir ve verilmezse EN SON dondurulan
        /// paketin kosusuna duser. Gerekce (Bolum 10): nullable OLMAYAN bir
        /// <c>Guid</c> parametresi istekte eksik gelirse MVC model binder'i metot
        /// govdesine HIC GIRMEDEN exception firlatir ve juri ekraninda sari olum
        /// ekrani cikar; bu dal buradaki try/catch'lerle yakalanamaz.
        /// </para>
        /// </summary>
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public async Task<JsonResult> RaporUret(Guid? kosuId)
        {
            // DIKKAT: yanit DOGRUDAN anonim nesne olarak donulur, SonucModel<T>
            // ILE DEGIL. Gerekce: SonucModel<T> taban siniftaki 'object Veri'yi
            // 'new T Veri' ile ezdigi icin JavaScriptSerializer JSON'a IKI adet
            // "Veri" basiyor (biri dolu YoraAnalizSonucu, digeri null taban alan);
            // tarayici hangisini aldigi belirsiz oluyor ve res.Veri null gelebiliyor.
            if (!YoraAyar.Aktif)
            {
                return Json(new { Basarili = false, Mesaj = Ui.Text("YoraServer.YORAIsDisabled"), Veri = (object)null });
            }

            Guid? hedef = kosuId;

            if (!hedef.HasValue)
            {
                YoraRaporPaketi sonPaket = YoraRaporPaketiServisi.SonPaket();
                hedef = sonPaket != null ? (Guid?)sonPaket.KosuID : null;
            }

            if (!hedef.HasValue)
            {
                return Json(new
                {
                    Basarili = false,
                    Mesaj = Ui.Text("YoraServer.NoRunIsAvailableToReportOnEndA"),
                    Veri = (object)null
                });
            }

            SonucModel<YoraAnalizSonucu> sonuc = await YoraAnalizServisi.RaporUret(hedef.Value, Ui.Language);
            return Json(new
            {
                Basarili = sonuc.Basarili,
                Mesaj = sonuc.Mesaj,
                Veri = sonuc.Veri
            });
        }

        /// <summary>
        /// FFB 6.2 — Uretilmis kapanis raporunu MARKDOWN olarak dondurur (once
        /// RAM, yoksa diskten). Rapor metni kendi kaynak altbilgisini
        /// ("ai" | "yerel") tasir, bu yuzden ayrica bir zarf gerekmez.
        /// Salt-okuma oldugu icin anti-forgery zorunlu degildir.
        /// <paramref name="kosuId"/> verilmezse EN SON uretilen rapor doner
        /// (nullable olma gerekcesi icin bkz. <see cref="RaporUret"/>).
        /// </summary>
        [HttpGet]
        public ActionResult RaporGetir(Guid? kosuId)
        {
            if (!YoraAyar.Aktif)
            {
                return HttpNotFound();
            }

            YoraAnalizSonucu rapor = kosuId.HasValue
                ? YoraAnalizServisi.Getir(kosuId.Value)
                : YoraAnalizServisi.SonRapor();

            if (rapor == null || string.IsNullOrWhiteSpace(rapor.Markdown))
            {
                return HttpNotFound();
            }

            return Content(rapor.Markdown, "text/markdown", System.Text.Encoding.UTF8);
        }

        /// <summary>
        /// FFB 6.3 — Uretilmis kapanis raporunu operatorun komutuyla Notion'a
        /// gonderir (bagimsiz <see cref="YoraNotionServisi"/>). ASLA otomatik
        /// degildir; yalnizca modal icindeki [Notion'a Gonder] butonu cagirir.
        /// Is kurali burada YOKTUR, tamami servise delege edilir.
        /// <para>
        /// <paramref name="kosuId"/> NULLABLE'dir (bkz. <see cref="RaporUret"/>
        /// gerekcesi); null/bos gelirse <c>YoraRaporPaketiServisi.SonPaket()</c>
        /// uzerinden EN SON kosuya duser.
        /// </para>
        /// <para>
        /// Yanit DOGRUDAN anonim nesnedir (<c>SonucModel&lt;string&gt;</c> ILE
        /// DEGIL): <c>Basarili</c>, <c>Mesaj</c>, ve basarida <c>Veri</c> =
        /// eklenen rapor blogunun URL'si. Gerekce icin bkz. <see cref="RaporUret"/>
        /// — cift "Veri" serilestirme cakismasi.
        /// </para>
        /// </summary>
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public async Task<ActionResult> NotionaGonder(Guid? kosuId)
        {
            if (!YoraAyar.Aktif)
            {
                return Json(new { Basarili = false, Mesaj = Ui.Text("YoraServer.YORAIsDisabled"), Veri = (object)null });
            }

            Guid? hedef = kosuId;

            // kosuId null/bos gelirse son kosuya otomatik dus — islemi guvene al.
            if (!hedef.HasValue || hedef.Value == Guid.Empty)
            {
                YoraRaporPaketi sonPaket = YoraRaporPaketiServisi.SonPaket();
                hedef = sonPaket != null ? (Guid?)sonPaket.KosuID : null;
            }

            if (!hedef.HasValue || hedef.Value == Guid.Empty)
            {
                return Json(new
                {
                    Basarili = false,
                    Mesaj = Ui.Text("YoraServer.NoReportIsAvailableToSendEndARun"),
                    Veri = (object)null
                });
            }

            SonucModel<string> sonuc = await YoraNotionServisi.GonderAsync(hedef.Value);
            return Json(new
            {
                Basarili = sonuc.Basarili,
                Mesaj = sonuc.Mesaj,
                Veri = sonuc.Veri
            });
        }

        /// <summary>Kayitli tum senaryolarin listesi (ekranin senaryo secim panelini doldurmasi icin).</summary>
        [HttpGet]
        public JsonResult SenaryoListesi()
        {
            if (!YoraAyar.Aktif)
            {
                return Json(SonucModel.HataSonuc(Ui.Text("YoraServer.YORAIsDisabled")), JsonRequestBehavior.AllowGet);
            }

            var liste = YoraSenaryoMotoru.TumSenaryolar()
                .Select(s => new
                {
                    kod = s.Kod,
                    ad = Ui.Code("YoraScenarioTitle.", s.Kod, s.Ad),
                    aciklama = Ui.Language == "en" ? Ui.Code("YoraScenarioDescription.", s.Kod, s.Aciklama) : s.Aciklama,
                    tahminiSureSn = s.TahminiSureSn
                })
                .ToList();

            return Json(liste, JsonRequestBehavior.AllowGet);
        }



    }
}
