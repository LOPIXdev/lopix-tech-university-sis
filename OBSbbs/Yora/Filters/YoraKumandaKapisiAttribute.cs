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
    /// <item><b>KATMAN 1 — TOKEN.</b> Query string <c>t</c> veya form alani
    /// <c>t</c> ile gelen deger <see cref="YoraAyar.KumandaToken"/> ile
    /// <see cref="SabitZamanliEsit">SABIT ZAMANLI</see> karsilastirilir.
    /// <c>string ==</c> ilk farkli karakterde erken cikar ve karsilastirma
    /// suresinden token'in ne kadarinin dogru tahmin edildigi olculebilir;
    /// buradaki karsilastirma erken cikmaz. Token Web.config'te BOS ise kapi
    /// TAMAMEN KAPALIDIR, herkes reddedilir — yapilandirilmamis bir anonim
    /// endpoint acik kalmamalidir. Engeledigi: yetkisiz her ucuncu kisi.</item>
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
    /// durum makinesinin bozulmasi.</item>
    ///
    /// <item><b>KATMAN 4 — HIZ SINIRI.</b> IP basina saniyede
    /// <see cref="YoraAyar.KumandaSaniyeBasiIstek"/> istek
    /// (<see cref="YoraKumandaHizSiniri"/>). Engeledigi: F5'e yaslanan bir
    /// telefonun veya kaba bir betigin sunum sirasinda motoru/DB'yi sel
    /// altinda birakmasi.</item>
    /// </list>
    ///
    /// <para>
    /// <b>Katman sirasi ve bir siniri.</b> Sira gorevde verildigi gibidir:
    /// token ONCE, hiz siniri SONRA. Dolayisiyla hiz siniri, token TAHMIN
    /// denemelerini yavaslatmaz; token'in kaba kuvvete karsi tek savunmasi
    /// UZUN VE RASTGELE olmasidir. Web.config'e zayif/tahmin edilebilir bir
    /// deger yazilmamalidir.
    /// </para>
    /// <para>
    /// <b>Denetim (CLAUDE_YORA.md Bolum 5).</b> Reddedilen istekler yalnizca
    /// <see cref="Trace"/>'e <c>[YORA][KUMANDA]</c> onekiyle yazilir;
    /// <c>IslemLoglari</c>'na ve <c>DenetimHelper</c>'a TEK SATIR gitmez —
    /// anonim ve yuksek frekansli trafik gercek denetim tablosunu kirletmemeli.
    /// Gonderilen token DEGERI hicbir log satirina yazilmaz.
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

        /// <summary>Token'in tasinabilecegi tek alan adi (query string veya form).</summary>
        private const string TOKEN_ALANI = "t";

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

                // ---------- KATMAN 1: TOKEN ----------
                if (!TokenGecerliMi(istek))
                {
                    Reddet(filterContext, 403, "Kumanda erişimi reddedildi.",
                        string.IsNullOrEmpty(YoraAyar.KumandaToken)
                            ? "Katman 1 - token yapilandirilmamis, kapi kapali"
                            : "Katman 1 - token gecersiz/eksik",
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
        /// Istekteki token'i cozer ve beklenen degerle sabit zamanli karsilastirir.
        /// <para>
        /// Deger <c>Request.Unvalidated</c> uzerinden okunur: token rastgele bir
        /// dizedir ve ASP.NET istek dogrulamasini (request validation) tetikleyen
        /// bir karakter icerirse normal okuma <see cref="HttpRequestValidationException"/>
        /// firlatir; bu, sari ekran demektir (Bolum 10 ihlali).
        /// </para>
        /// </summary>
        private static bool TokenGecerliMi(HttpRequestBase istek)
        {
            string beklenen = YoraAyar.KumandaToken;

            // Yapilandirilmamis token = KAPI TAMAMEN KAPALI. Bu dal gizli bir
            // degere bagli olmadigi icin sabit zamanli olmak zorunda degildir.
            if (string.IsNullOrEmpty(beklenen))
            {
                return false;
            }

            string gelen = TokenOku(istek);

            if (string.IsNullOrEmpty(gelen))
            {
                return false;
            }

            return SabitZamanliEsit(gelen, beklenen);
        }

        private static string TokenOku(HttpRequestBase istek)
        {
            try
            {
                UnvalidatedRequestValuesBase ham = istek.Unvalidated;

                string deger = ham != null && ham.QueryString != null
                    ? ham.QueryString[TOKEN_ALANI]
                    : null;

                if (!string.IsNullOrEmpty(deger))
                {
                    return deger;
                }

                return ham != null && ham.Form != null ? ham.Form[TOKEN_ALANI] : null;
            }
            catch (Exception ex)
            {
                // Govde okunamadi/bozuk: token yok kabul edilir (fail-closed).
                Trace.TraceError(LOG_ONEKI + " Token okunamadi: " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// SABIT ZAMANLI dize karsilastirmasi: ilk farkli karakterde ERKEN
        /// CIKMAZ, farklari tek bir bit maskesinde biriktirir ve daima iki
        /// dizeden UZUN olani boyunca doner. Uzunluk farki da maskeye katilir.
        /// <para>
        /// Bu bir demo projesidir, ancak dogru deseni ogretmek de projenin
        /// amacidir: erken cikan bir karsilastirma, karsilastirma suresini
        /// olcen bir saldirgana token'i karakter karakter ilerleterek bulma
        /// imkani verir (zamanlama saldirisi).
        /// </para>
        /// </summary>
        private static bool SabitZamanliEsit(string gelen, string beklenen)
        {
            if (gelen == null || beklenen == null)
            {
                return false;
            }

            int fark = gelen.Length ^ beklenen.Length;

            int uzunluk = gelen.Length > beklenen.Length ? gelen.Length : beklenen.Length;

            for (int i = 0; i < uzunluk; i++)
            {
                char a = i < gelen.Length ? gelen[i] : '\0';
                char b = i < beklenen.Length ? beklenen[i] : '\0';

                fark |= a ^ b;
            }

            return fark == 0;
        }

        // -----------------------------------------------------------------
        // Ortak yardimcilar
        // -----------------------------------------------------------------

        /// <summary>
        /// Istek bir YAZMA istegi mi (Katman 3 bunun uzerinden karar verir).
        /// GET disindaki her fiil yazma sayilir; kumandanin tek yazma yolu
        /// <c>POST Vites</c>'tir.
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
        /// Reddi Trace'e yazar. <b>Token degeri asla loglanmaz</b>; yalnizca
        /// fiil, yol, uzak IP ve varsa iletilen adres yazilir.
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
}
