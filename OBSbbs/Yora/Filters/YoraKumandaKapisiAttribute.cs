using System;
using System.Diagnostics;
using System.Text;
using System.Web;
using System.Web.Mvc;
using OBSbbs.Helpers;
using OBSbbs.Yora.Core;

namespace OBSbbs.Yora.Filters
{
    /// <summary>
    /// <b>PROJEDEKI TEK ANONIM YAZMA YOLUNUN KAPISI.</b> Juri, telefonundan
    /// QR ile acilan kumanda ekranindan oturum acmadan yuk vitesini cevirir;
    /// bu attribute o yolun onundeki DORT KATMANLI kilittir. Katmanlar SIRAYLA
    /// isletilir ve ilk basarisizlikta istek KESILIR — hicbiri atlanamaz.
    ///
    /// <list type="number">
    /// <item><b>KATMAN 1 — OTURUM BELIRTECI (FFB 5.1-ek4'te DEGISTI).</b>
    /// Eskiden query/form alani <c>t</c>, Web.config'teki statik
    /// <c>Yora.Kumanda.Token</c> ile karsilastiriliyordu; o ayar KALDIRILDI.
    /// Artik <c>belirtec</c> alaniyla gelen deger
    /// <see cref="YoraPinYoneticisi.BelirtecGecerliMi"/> ile dogrulanir: HMAC
    /// imzasi, nesil, koşu kimligi ve sure BIRLIKTE kontrol edilir (karsilastirma
    /// yine sabit zamanlidir, bkz. <c>YoraPinYoneticisi.SabitZamanliEsit</c>).
    /// Belirteci alabilmenin TEK yolu, operatorun o koşu icin urettigi 4 haneli
    /// PIN'i <c>YoraKumandaController.PinDogrula</c>'ya dogru girmektir. Aktif
    /// PIN yoksa (koşu kapali, kod uretilmemis, kod temizlenmis, sure dolmus)
    /// kapi TAMAMEN KAPALIDIR. Engeledigi: yetkisiz her ucuncu kisi — ustelik
    /// eski mimariden farkli olarak, QR'i bir kez goren kisinin SUREKLI gecerli
    /// bir sirra sahip olmasi da engellenir (QR artik sir TASIMAZ, yalnizca
    /// adrese goturur).
    /// <para>
    /// PIN giris ekrani ve PIN dogrulama cagrisi bu katmandan MUAFTIR
    /// (<see cref="YoraKumandaBelirtecMuafiAttribute"/>) — aksi halde belirteci
    /// alabilmek icin belirtec gerekirdi. Muaf action'lar Katman 2/3/4'ten
    /// AYNEN gecer: yani PIN denemeleri de koşu kontrolune ve hiz sinirina
    /// tabidir.
    /// </para></item>
    ///
    /// <item><b>KATMAN 2 — MODUL.</b> <see cref="YoraAyar.Aktif"/> false ise
    /// 404. Engeledigi: <c>Yora.Enabled=false</c> ile "kapatilmis" sanilan bir
    /// sistemde kumandanin sessizce ayakta kalmasi (tek anahtar geri alma
    /// plani, CLAUDE_YORA.md Bolum 10).</item>
    ///
    /// <item><b>KATMAN 3 — KOSU.</b> YAZMA istekleri (GET disi) yalnizca
    /// <see cref="YoraKosuDurumu.Durum"/> <see cref="YoraKosuAsamasi.Calisiyor"/>
    /// iken kabul edilir. OKUMA istekleri (GET) her durumda bilgi verebilir.
    /// Engeledigi: kosu yokken/hazirlanirken/dururken motora vites verilip
    /// durum makinesinin bozulmasi. <b>PIN dogrulama da bir POST'tur</b>,
    /// dolayisiyla koşu calismiyorken kimse PIN denemesi bile yapamaz.</item>
    ///
    /// <item><b>KATMAN 4 — HIZ SINIRI.</b> IP basina saniyede
    /// <see cref="YoraAyar.KumandaSaniyeBasiIstek"/> istek
    /// (<see cref="YoraKumandaHizSiniri"/>). Engeledigi: F5'e yaslanan bir
    /// telefonun veya kaba bir betigin sunum sirasinda motoru/DB'yi sel
    /// altinda birakmasi; ayrica PIN denemelerinin hizini da bu katman keser.</item>
    /// </list>
    ///
    /// <para>
    /// <b>Katman sirasi ve kaba kuvvet.</b> Sira degismedi: belirtec ONCE, hiz
    /// siniri SONRA. Eski mimaride bu, "token tahmin denemeleri yavaslatilmiyor"
    /// anlamina geliyordu ve tek savunma token'in uzunluguydu. Yeni mimaride
    /// tahmin edilebilecek sey 4 haneli PIN'dir ve o denemeler MUAF yoldan
    /// (PinDogrula) gelir; oradaki denemeler hem Katman 4'e hem de
    /// <c>YoraPinYoneticisi</c>'nin PIN basina deneme sayacina takilir — 10
    /// hatali giriste kod kendini gecersiz kilar.
    /// </para>
    /// <para>
    /// <b>Denetim (CLAUDE_YORA.md Bolum 5).</b> Reddedilen istekler yalnizca
    /// <see cref="Trace"/>'e <c>[YORA][KUMANDA]</c> onekiyle yazilir;
    /// <c>IslemLoglari</c>'na ve <c>DenetimHelper</c>'a TEK SATIR gitmez —
    /// anonim ve yuksek frekansli trafik gercek denetim tablosunu kirletmemeli.
    /// Gonderilen belirtec/PIN DEGERI hicbir log satirina yazilmaz.
    /// </para>
    /// <para>
    /// Hicbir kosulda exception sizdirmaz; kapinin kendisi patlarsa istek
    /// <b>fail-closed</b> olarak 404 ile kesilir.
    /// </para>
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method,
                    AllowMultiple = false, Inherited = true)]
    public sealed class YoraKumandaKapisiAttribute : ActionFilterAttribute
    {
        /// <summary>Kapinin Trace oneki. Reddedilen her istek bu onekle yazilir.</summary>
        public const string LOG_ONEKI = YoraSabitler.LOG_ONEKI + "[KUMANDA]";

        /// <summary>Belirtecin tasinabilecegi tek alan adi (query string veya form).</summary>
        public const string BELIRTEC_ALANI = "belirtec";

        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            try
            {
                if (filterContext == null)
                {
                    return;
                }

                HttpContextBase baglam = filterContext.HttpContext;
                HttpRequestBase istek = baglam != null ? baglam.Request : null;

                if (istek == null)
                {
                    // Baglam yoksa dogrulayacak hicbir seyimiz de yok: fail-closed.
                    filterContext.Result = new HttpNotFoundResult();
                    return;
                }

                bool yazmaIstegi = YazmaIstegiMi(istek);
                bool jsonBekleniyor = yazmaIstegi || AjaxMi(istek);

                // ---------- KATMAN 1: OTURUM BELIRTECI ----------
                // PIN ekrani ve PIN dogrulama muaftir (bkz. sinif dokumantasyonu).
                if (!BelirtecMuafiMi(filterContext) && !BelirtecGecerliMi(istek))
                {
                    Reddet(filterContext, 403, "Kumanda oturumu geçersiz. Lütfen kodu yeniden girin.",
                        YoraPinYoneticisi.PinVarMi
                            ? "Katman 1 - belirtec gecersiz/eksik/suresi dolmus"
                            : "Katman 1 - aktif PIN yok, kapi kapali",
                        jsonBekleniyor);
                    return;
                }

                // ---------- KATMAN 2: MODUL ----------
                if (!YoraAyar.Aktif)
                {
                    TraceReddi("Katman 2 - Yora.Enabled=false", istek, 404);
                    filterContext.Result = new HttpNotFoundResult();
                    return;
                }

                // ---------- KATMAN 3: KOSU ----------
                // Okuma (GET) her durumda bilgi verebilir; yazma yalnizca kosu
                // gercekten calisiyorken kabul edilir.
                if (yazmaIstegi && YoraKosuDurumu.Durum != YoraKosuAsamasi.Calisiyor)
                {
                    Reddet(filterContext, 409,
                        "Şu anda çalışan bir koşu yok; kumanda devre dışı.",
                        "Katman 3 - kosu asamasi=" + YoraKosuDurumu.Durum,
                        jsonBekleniyor);
                    return;
                }

                // ---------- KATMAN 4: HIZ SINIRI ----------
                string anahtar = YoraKumandaHizSiniri.AnahtarUret(
                    istek.UserHostAddress,
                    istek.Headers != null ? istek.Headers["X-Forwarded-For"] : null);

                if (!YoraKumandaHizSiniri.IzinVerilirMi(anahtar))
                {
                    Reddet(filterContext, 429,
                        "Çok fazla istek gönderildi, lütfen biraz bekleyin.",
                        "Katman 4 - hiz siniri (" + YoraAyar.KumandaSaniyeBasiIstek + "/sn)",
                        jsonBekleniyor);
                    return;
                }
            }
            catch (Exception ex)
            {
                // Kapinin kendisi patladiysa istegi GECIRMEYIZ (fail-closed).
                try
                {
                    Trace.TraceError(LOG_ONEKI + " Kapi beklenmeyen hata verdi, istek reddedildi: " + ex.Message);

                    if (filterContext != null)
                    {
                        filterContext.Result = new HttpNotFoundResult();
                    }
                }
                catch
                {
                    // Loglama bile patlarsa sessizce yut; sunum devam etmeli.
                }
            }
        }

        // -----------------------------------------------------------------
        // KATMAN 1 yardimcilari
        // -----------------------------------------------------------------

        /// <summary>
        /// Action, Katman 1'den muaf mi (PIN ekrani / PIN dogrulama).
        /// Hata halinde <c>false</c> doner: supheli durumda kapi KAPALI kalir.
        /// </summary>
        private static bool BelirtecMuafiMi(ActionExecutingContext filterContext)
        {
            try
            {
                return filterContext.ActionDescriptor != null &&
                       filterContext.ActionDescriptor.IsDefined(typeof(YoraKumandaBelirtecMuafiAttribute), true);
            }
            catch (Exception ex)
            {
                Trace.TraceError(LOG_ONEKI + " Muafiyet okunamadi (kapi kapali kabul edildi): " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Istekteki belirteci cozer ve <see cref="YoraPinYoneticisi"/>'ye
        /// dogrulatir. Karsilastirmanin kendisi (imza esitligi) orada SABIT
        /// ZAMANLI yapilir; burada yalnizca degeri okuruz.
        /// <para>
        /// Deger <c>Request.Unvalidated</c> uzerinden okunur: belirtec base64url
        /// imza icerir ve ASP.NET istek dogrulamasini (request validation)
        /// tetikleyen bir karakter tasirsa normal okuma
        /// <see cref="HttpRequestValidationException"/> firlatir; bu, sari ekran
        /// demektir (Bolum 10 ihlali).
        /// </para>
        /// </summary>
        private static bool BelirtecGecerliMi(HttpRequestBase istek)
        {
            string gelen = BelirtecOku(istek);

            if (string.IsNullOrEmpty(gelen))
            {
                return false;
            }

            return YoraPinYoneticisi.BelirtecGecerliMi(gelen);
        }

        private static string BelirtecOku(HttpRequestBase istek)
        {
            try
            {
                UnvalidatedRequestValuesBase ham = istek.Unvalidated;

                string deger = ham != null && ham.QueryString != null
                    ? ham.QueryString[BELIRTEC_ALANI]
                    : null;

                if (!string.IsNullOrEmpty(deger))
                {
                    return deger;
                }

                return ham != null && ham.Form != null ? ham.Form[BELIRTEC_ALANI] : null;
            }
            catch (Exception ex)
            {
                // Govde okunamadi/bozuk: belirtec yok kabul edilir (fail-closed).
                Trace.TraceError(LOG_ONEKI + " Belirtec okunamadi: " + ex.Message);
                return null;
            }
        }

        // -----------------------------------------------------------------
        // Ortak yardimcilar
        // -----------------------------------------------------------------

        /// <summary>
        /// Istek bir YAZMA istegi mi (Katman 3 bunun uzerinden karar verir).
        /// GET disindaki her fiil yazma sayilir; kumandanin tek yazma yolu
        /// <c>POST Vites</c>'tir (<c>POST PinDogrula</c> yazma DEGILDIR ama
        /// bilerek ayni kefeye konur: koşu yokken PIN denemesi de anlamsizdir).
        /// </summary>
        private static bool YazmaIstegiMi(HttpRequestBase istek)
        {
            string fiil = istek.HttpMethod;

            if (string.IsNullOrEmpty(fiil))
            {
                // Fiil okunamiyorsa en kotuyu varsay: yazma gibi davran.
                return true;
            }

            return !string.Equals(fiil, "GET", StringComparison.OrdinalIgnoreCase) &&
                   !string.Equals(fiil, "HEAD", StringComparison.OrdinalIgnoreCase);
        }

        private static bool AjaxMi(HttpRequestBase istek)
        {
            try
            {
                return istek.IsAjaxRequest();
            }
            catch (Exception ex)
            {
                Trace.TraceError(LOG_ONEKI + " AjaxMi hatasi: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Istegi keser: durum kodunu yazar, gerekcesini Trace'e dusurur ve
        /// istemcinin bekledigi bicimde (JSON / duz metin) kisa bir govde doner.
        /// Govdede teknik ayrinti YOKTUR — hangi katmanin kestigi yalnizca
        /// sunucu Trace'inde durur.
        /// </summary>
        private static void Reddet(ActionExecutingContext filterContext, int durumKodu,
                                   string kullaniciMesaji, string gerekce, bool jsonBekleniyor)
        {
            HttpRequestBase istek = filterContext.HttpContext.Request;

            TraceReddi(gerekce, istek, durumKodu);

            try
            {
                HttpResponseBase cevap = filterContext.HttpContext.Response;
                cevap.StatusCode = durumKodu;
                cevap.TrySkipIisCustomErrors = true;
            }
            catch (Exception ex)
            {
                Trace.TraceError(LOG_ONEKI + " Durum kodu yazilamadi: " + ex.Message);
            }

            if (jsonBekleniyor)
            {
                filterContext.Result = new JsonResult
                {
                    Data = SonucModel.HataSonuc(kullaniciMesaji),
                    JsonRequestBehavior = JsonRequestBehavior.AllowGet
                };
                return;
            }

            filterContext.Result = new ContentResult
            {
                Content = kullaniciMesaji,
                ContentType = "text/plain",
                ContentEncoding = Encoding.UTF8
            };
        }

        /// <summary>
        /// Reddi Trace'e yazar. <b>Belirtec/PIN degeri asla loglanmaz</b>;
        /// yalnizca fiil, yol, uzak IP ve varsa iletilen adres yazilir.
        /// </summary>
        private static void TraceReddi(string gerekce, HttpRequestBase istek, int durumKodu)
        {
            try
            {
                string fiil = istek != null ? istek.HttpMethod : "?";
                string yol = istek != null && istek.Path != null ? istek.Path : "?";
                string ip = istek != null ? istek.UserHostAddress : "?";
                string iletilen = istek != null && istek.Headers != null
                    ? istek.Headers["X-Forwarded-For"]
                    : null;

                Trace.TraceWarning(LOG_ONEKI + " REDDEDILDI [" + gerekce + "] -> HTTP " + durumKodu +
                                   " | " + fiil + " " + yol +
                                   " | uzakIp=" + (string.IsNullOrEmpty(ip) ? "-" : ip) +
                                   " | xff=" + (string.IsNullOrEmpty(iletilen) ? "-" : iletilen));
            }
            catch
            {
                // Loglama hatasi istegin reddini etkilemez.
            }
        }
    }

    /// <summary>
    /// <b>KATMAN 1 MUAFIYETI.</b> Bu isaretin konuldugu action, kumanda
    /// kapisinin belirtec kontrolunden gecmez; Katman 2 (modul), Katman 3
    /// (koşu) ve Katman 4 (hiz siniri) AYNEN uygulanir.
    /// <para>
    /// Yalnizca IKI action icindir: PIN giris ekrani (<c>GET Index</c>) ve PIN
    /// dogrulama (<c>POST PinDogrula</c>). Gerekce basit: belirtec ancak PIN
    /// dogrulanarak alinabilir, dolayisiyla bu iki yol belirtec isteseydi
    /// kimse belirtec alamazdi. <b>Ucuncu bir action'a eklenmemelidir</b> —
    /// eklenirse o action anonim ve korumasiz hale gelir.
    /// </para>
    /// <para>
    /// Ayri bir dosya yerine kapinin kendi dosyasinda durur: anlami yalnizca
    /// bu kapiyla vardir ve okuyucunun muafiyeti kapiyla birlikte gormesi
    /// gerekir.
    /// </para>
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class YoraKumandaBelirtecMuafiAttribute : Attribute
    {
    }
}
