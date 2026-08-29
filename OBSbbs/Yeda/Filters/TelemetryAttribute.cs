using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OBSbbs.Yeda.Core;
using OBSbbs.Yeda.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Web.Mvc;

namespace OBSbbs.Yeda.Filters
{
    /// <summary>
    /// Her istegin suresini, sonucunu ve parametrelerini RAM tabanli
    /// <see cref="TelemetryBuffer"/>'a yazan YEDA sidecar filtresi.
    /// GlobalFilters'a kaydedilir; bu yuzden TUM govdeler try/catch ile sarilidir.
    /// Telemetri sessizce basarisiz olabilir, ana uygulama olamaz.
    /// </summary>
    public class TelemetryAttribute : ActionFilterAttribute
    {
        /// <summary>Maskelenmis parametrelerin yerine yazilan sabit.</summary>
        private const string MaskeMetni = "***MASKELENDI***";

        /// <summary>Serilestirme basarisiz oldugunda yazilan yedek metin.</summary>
        private const string SerilestirilemediMetni = "[serilestirilemedi]";

        /// <summary>
        /// Maskelenmis parametre JSON'unun HttpContext.Items anahtari.
        /// Yalnizca bu filtrenin iki metodu arasinda tasindigi icin
        /// YedaSabitler'e degil, burada private olarak tutulur.
        /// </summary>
        private const string ParametreItemsAnahtari = "YEDA_PARAMS";

        /// <summary>
        /// Maskeleme gezinmesinin inebilecegi en fazla seviye.
        /// GEREKCE: Ozyinelemeli gezinme cok derin bir nesne agacinda
        /// StackOverflowException uretebilir; bu istisna yakalanamaz ve
        /// tum uygulama surecini oldurur.
        /// </summary>
        private const int MaskeDerinlikSiniri = 24;

        /// <summary>Is sonucu mesajinin telemetriye yazilan en fazla uzunlugu.</summary>
        private const int IsSonucuMesajSiniri = 500;

        /// <summary>
        /// Action parametreleri icin serilestirme ayarlari.
        /// GEREKCE: EF entity'leri navigation property'ler yuzunden birbirine
        /// referans verir; ReferenceLoopHandling.Ignore ve MaxDepth olmadan
        /// serilestirme sonsuz donguye/StackOverflow'a girer.
        /// </summary>
        private static readonly JsonSerializerSettings _jsonAyarlari = new JsonSerializerSettings
        {
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
            NullValueHandling = NullValueHandling.Include,
            MaxDepth = 4,
            Formatting = Formatting.Indented
        };

        // ---------------------------------------------------------------------
        // Istek basi: sayaci baslat, parametreleri maskeleyip sakla
        // ---------------------------------------------------------------------

        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            try
            {
                if (filterContext == null || !YedaAyar.TelemetriAktif)
                {
                    return;
                }

                // Action veya controller [TelemetriDisi] ile isaretlenmis mi?
                if (TelemetriDisiMi(filterContext.ActionDescriptor))
                {
                    return;
                }

                // YEDA'nin kendi endpoint'leri buffer'i kirletmemeli.
                string controllerAdi = ControllerAdiAl(filterContext);
                if (TelemetriDisiControllerMi(controllerAdi))
                {
                    return;
                }

                // Simule oturum baslatilmamissa hicbir sey kaydedilmez.
                if (string.IsNullOrEmpty(YedaSeans.MevcutId()))
                {
                    return;
                }

                Stopwatch sayac = Stopwatch.StartNew();
                filterContext.HttpContext.Items[YedaSabitler.HttpContextStopwatchAnahtari] = sayac;
                filterContext.HttpContext.Items[ParametreItemsAnahtari] =
                    ParametreleriSerilestir(filterContext.ActionParameters);
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[YEDA] TelemetryAttribute.OnActionExecuting hatasi: " + ex.Message);
            }
        }

        // ---------------------------------------------------------------------
        // Istek sonu: sayaci durdur, kaydi tampona yaz
        // ---------------------------------------------------------------------

        public override void OnResultExecuted(ResultExecutedContext filterContext)
        {
            try
            {
                if (filterContext == null || !YedaAyar.TelemetriAktif)
                {
                    return;
                }

                string controllerAdi = ControllerAdiAl(filterContext);
                if (TelemetriDisiControllerMi(controllerAdi))
                {
                    return;
                }

                string seansId = YedaSeans.MevcutId();
                if (string.IsNullOrEmpty(seansId))
                {
                    return;
                }

                // Sayac yoksa OnActionExecuting bu istegi zaten elemistir
                // ([TelemetriDisi] dahil) — sessizce cik.
                Stopwatch sayac = filterContext.HttpContext.Items[YedaSabitler.HttpContextStopwatchAnahtari] as Stopwatch;
                if (sayac == null)
                {
                    return;
                }

                sayac.Stop();
                filterContext.HttpContext.Items.Remove(YedaSabitler.HttpContextStopwatchAnahtari);

                string parametreler = filterContext.HttpContext.Items[ParametreItemsAnahtari] as string;
                filterContext.HttpContext.Items.Remove(ParametreItemsAnahtari);

                TelemetryEntry kayit = new TelemetryEntry
                {
                    Id = Guid.NewGuid().ToString("N").Substring(0, 8),
                    SeansId = seansId,
                    Zaman = DateTime.Now,
                    Controller = controllerAdi,
                    Action = ActionAdiAl(filterContext),
                    Route = filterContext.HttpContext.Request.Path,
                    HttpMetodu = filterContext.HttpContext.Request.HttpMethod,
                    DurumKodu = filterContext.HttpContext.Response.StatusCode,
                    SureMs = sayac.ElapsedMilliseconds,
                    Ip = IpCozumle(filterContext),
                    AjaxMi = filterContext.HttpContext.Request.IsAjaxRequest(),
                    ParametrelerJson = parametreler,
                    SimuleRol = YedaSeans.MevcutRol(),
                    HataMesaji = filterContext.Exception == null ? null : filterContext.Exception.Message,
                    IsSonucu = IsSonucuCoz(filterContext.Result)
                };

                TelemetryBuffer.Ekle(kayit);
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[YEDA] TelemetryAttribute.OnResultExecuted hatasi: " + ex.Message);
            }
        }

        // ---------------------------------------------------------------------
        // Yardimcilar
        // ---------------------------------------------------------------------

        /// <summary>
        /// Sonuc bir <see cref="JsonResult"/> ise ve Data nesnesinde hem
        /// "Basarili" (bool) hem "Mesaj" (string) ozellikleri varsa, bu ikisini
        /// tek satirlik bir ozete cevirir. Aksi halde null doner.
        /// <para>
        /// GEREKCE: DersSecAjax gibi AJAX action'lari ortak bir SonucModel
        /// desenini (Basarili + Mesaj) anonim tip icine kopyalar. Bu ikili
        /// yakalandiginda telemetri, HTTP 200 donen ama IS KURALI acisindan
        /// basarisiz olan istekleri (orn BR-07 saat cakismasi) ayirt edebilir.
        /// </para>
        /// <para>
        /// DersID / GuncelKredi / DoluKontenjan gibi ek alanlara DOKUNULMAZ;
        /// yalnizca Basarili+Mesaj ikilisi hedeflenir. Ikisinden biri yoksa
        /// veya tipi uymuyorsa null donulur.
        /// </para>
        /// Hicbir kosulda exception firlatmaz — bu bir GLOBAL filtredir.
        /// </summary>
        private static string IsSonucuCoz(ActionResult sonuc)
        {
            try
            {
                JsonResult json = sonuc as JsonResult;
                if (json == null || json.Data == null)
                {
                    return null;
                }

                object veri = json.Data;
                Type tip = veri.GetType();

                // Buyuk/kucuk harf duyarsiz arama: "Basarili" de "basarili" da yakalanir.
                const System.Reflection.BindingFlags bayraklar =
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.IgnoreCase;

                System.Reflection.PropertyInfo basariliOzellik = tip.GetProperty("Basarili", bayraklar);
                System.Reflection.PropertyInfo mesajOzellik = tip.GetProperty("Mesaj", bayraklar);

                if (basariliOzellik == null || mesajOzellik == null)
                {
                    return null;
                }

                // Indeksli ozellikler okunamaz; okunabilirlik de sart.
                if (!basariliOzellik.CanRead || !mesajOzellik.CanRead ||
                    basariliOzellik.GetIndexParameters().Length > 0 ||
                    mesajOzellik.GetIndexParameters().Length > 0)
                {
                    return null;
                }

                object basariliDeger = basariliOzellik.GetValue(veri, null);
                object mesajDeger = mesajOzellik.GetValue(veri, null);

                // Tip sozlesmesi: Basarili bool, Mesaj string olmali.
                if (!(basariliDeger is bool))
                {
                    return null;
                }

                if (mesajDeger != null && !(mesajDeger is string))
                {
                    return null;
                }

                string mesaj = (string)mesajDeger ?? string.Empty;

                // MASKELEME YAPILMAZ: bu, kullaniciya zaten gosterilen bir is
                // kurali mesajidir (orn "[BR-07] Saat Cakismasi: ..."), hassas
                // veri degildir. Parametre maskelemesi ayri bir yoldan islenir.
                if (mesaj.Length > IsSonucuMesajSiniri)
                {
                    mesaj = mesaj.Substring(0, IsSonucuMesajSiniri) + "…";
                }

                return "Basarili: " + ((bool)basariliDeger ? "true" : "false") + " | Mesaj: " + mesaj;
            }
            catch (Exception ex)
            {
                // Reflection/erisim hatasi: telemetri alani bos kalir, istek etkilenmez.
                Trace.WriteLine("[YEDA] IsSonucuCoz hatasi (yok sayildi): " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Action veya onun controller'i [TelemetriDisi] ile isaretlenmis mi?
        /// </summary>
        private static bool TelemetriDisiMi(ActionDescriptor tanim)
        {
            if (tanim == null)
            {
                return false;
            }

            if (tanim.IsDefined(typeof(TelemetriDisiAttribute), true))
            {
                return true;
            }

            return tanim.ControllerDescriptor != null &&
                   tanim.ControllerDescriptor.IsDefined(typeof(TelemetriDisiAttribute), true);
        }

        /// <summary>Controller adi YEDA'nin kendi controller listesinde mi?</summary>
        private static bool TelemetriDisiControllerMi(string controllerAdi)
        {
            if (string.IsNullOrEmpty(controllerAdi))
            {
                return false;
            }

            for (int i = 0; i < YedaSabitler.TelemetriDisiControllerlar.Length; i++)
            {
                if (string.Equals(YedaSabitler.TelemetriDisiControllerlar[i], controllerAdi,
                                  StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string ControllerAdiAl(ControllerContext baglam)
        {
            if (baglam == null || baglam.RouteData == null)
            {
                return null;
            }

            object deger = baglam.RouteData.Values["controller"];
            return deger == null ? null : deger.ToString();
        }

        private static string ActionAdiAl(ControllerContext baglam)
        {
            if (baglam == null || baglam.RouteData == null)
            {
                return null;
            }

            object deger = baglam.RouteData.Values["action"];
            return deger == null ? null : deger.ToString();
        }

        /// <summary>
        /// Action parametrelerini hassas alanlari maskeleyerek formatli JSON'a cevirir.
        /// <para>
        /// Maskeleme YALNIZCA ust seviyede degil, TUM ic ice nesnelerde ve dizilerde
        /// ozyinelemeli olarak uygulanir. Ornek: <c>model: { Parola: "..." }</c>
        /// yapisinda <c>Parola</c> da maskelenir.
        /// </para>
        /// Serilestirme basarisiz olursa sabit bir yedek metin doner; asla firlatmaz.
        /// </summary>
        private static string ParametreleriSerilestir(IDictionary<string, object> parametreler)
        {
            try
            {
                if (parametreler == null || parametreler.Count == 0)
                {
                    return "{}";
                }

                JsonSerializer serilestirici = JsonSerializer.Create(_jsonAyarlari);
                JObject kok = new JObject();

                foreach (KeyValuePair<string, object> ikili in parametreler)
                {
                    // Ust seviye hassas parametre hic serilestirilmeden maskelenir.
                    if (MaskelenecekMi(ikili.Key))
                    {
                        kok[ikili.Key] = MaskeMetni;
                        continue;
                    }

                    kok[ikili.Key] = ikili.Value == null
                        ? (JToken)JValue.CreateNull()
                        : JToken.FromObject(ikili.Value, serilestirici);
                }

                // Ic ice tum seviyeleri tara ve maskele.
                MaskeleDerin(kok, 0);

                return kok.ToString(Formatting.Indented);
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[YEDA] Parametre serilestirme hatasi: " + ex.Message);
                return SerilestirilemediMetni;
            }
        }

        /// <summary>
        /// JSON agacini ozyinelemeli gezerek hassas adli tum ozellikleri maskeler.
        /// <para>
        /// Elle yazilmis gezinme tercih edildi. GEREKCE: <c>DescendantsAndSelf()</c>
        /// ile gezerken ayni agac uzerinde deger degistirmek enumerasyonu bozar
        /// (InvalidOperationException). Burada her seviyede once ozellik listesinin
        /// kopyasi alinir, degisiklik guvenle o kopya uzerinden yapilir.
        /// </para>
        /// </summary>
        private static void MaskeleDerin(JToken dugum, int derinlik)
        {
            if (dugum == null || derinlik > MaskeDerinlikSiniri)
            {
                return;
            }

            JObject nesne = dugum as JObject;
            if (nesne != null)
            {
                List<JProperty> ozellikler = nesne.Properties().ToList();
                for (int i = 0; i < ozellikler.Count; i++)
                {
                    JProperty ozellik = ozellikler[i];

                    if (MaskelenecekMi(ozellik.Name))
                    {
                        ozellik.Value = MaskeMetni;
                        continue;
                    }

                    MaskeleDerin(ozellik.Value, derinlik + 1);
                }

                return;
            }

            JArray dizi = dugum as JArray;
            if (dizi != null)
            {
                for (int i = 0; i < dizi.Count; i++)
                {
                    MaskeleDerin(dizi[i], derinlik + 1);
                }
            }
        }

        /// <summary>
        /// Anahtar adi hassas alan listesindeki bir ifadeyi iceriyor mu
        /// (kucuk harf, contains kontrolu).
        /// </summary>
        private static bool MaskelenecekMi(string anahtar)
        {
            if (string.IsNullOrEmpty(anahtar))
            {
                return false;
            }

            string kucuk = anahtar.ToLowerInvariant();
            return YedaSabitler.MaskelenecekAlanlar.Any(alan => kucuk.Contains(alan));
        }

        /// <summary>
        /// Istemci IP'sini cozumler. Cloudflare tuneli arkasinda calisildigi icin
        /// once "CF-Connecting-IP", sonra "X-Forwarded-For" (ilk deger),
        /// en son Request.UserHostAddress kullanilir. "::1" -> "localhost".
        /// </summary>
        private static string IpCozumle(ControllerContext baglam)
        {
            try
            {
                if (baglam == null || baglam.HttpContext == null || baglam.HttpContext.Request == null)
                {
                    return null;
                }

                var istek = baglam.HttpContext.Request;

                string ip = istek.Headers["CF-Connecting-IP"];

                if (string.IsNullOrWhiteSpace(ip))
                {
                    string iletilen = istek.Headers["X-Forwarded-For"];
                    if (!string.IsNullOrWhiteSpace(iletilen))
                    {
                        // "istemci, proxy1, proxy2" biciminde olabilir; ilki gercek istemcidir.
                        ip = iletilen.Split(',')[0];
                    }
                }

                if (string.IsNullOrWhiteSpace(ip))
                {
                    ip = istek.UserHostAddress;
                }

                if (string.IsNullOrWhiteSpace(ip))
                {
                    return null;
                }

                ip = ip.Trim();
                return ip == "::1" ? "localhost" : ip;
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[YEDA] IP cozumleme hatasi: " + ex.Message);
                return null;
            }
        }
    }
}
