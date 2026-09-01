using System;
using System.Linq;
using System.Web.Mvc;
using System.Web.Routing;
using OBSbbs.Helpers;
using OBSbbs.Yaza.Core;

namespace OBSbbs.Yaza
{
    /// <summary>
    /// YAZA modülünün açılış (bootstrap) noktası. <c>Global.asax.cs</c> içindeki
    /// <c>Application_Start</c> metodunun EN SONUNDAN tek satırla çağrılır.
    /// <para>
    /// <b>Sözleşme:</b> <see cref="Baslat"/> hiçbir koşulda exception fırlatmaz.
    /// Fırlatırsa ana uygulama açılmaz; bu kabul edilemez. Herhangi bir hatada
    /// <see cref="Hazir"/> false kalır, <see cref="SonHata"/> doldurulur, olay
    /// <c>[YAZA]</c> önekiyle loglanır ve site normal şekilde çalışmaya devam eder.
    /// </para>
    /// <para>
    /// YAZA devre dışıyken (katalog erişilemez/boş) ana çekirdek davranışı birebir
    /// aynı kalır; yalnızca <c>/yaza-konsol</c> rotası eklenmez.
    /// </para>
    /// </summary>
    public static class YazaBootstrap
    {
        /// <summary>Çift çalıştırmaya karşı koruyan kilit.</summary>
        private static readonly object _kilit = new object();

        /// <summary>Rota bir kez eklendikten sonra tekrar eklenmesini engeller.</summary>
        private static bool _rotaEklendi;

        /// <summary>YAZA modülü kullanıma hazır mı? Hata halinde false kalır.</summary>
        public static bool Hazir { get; private set; }

        /// <summary>Son açılış hatasının kısa açıklaması; sorun yoksa null.</summary>
        public static string SonHata { get; private set; }

        /// <summary>
        /// YAZA modülünü başlatır: katalog tablosuna erişimi doğrular ve
        /// <c>/yaza-konsol</c> rotasını mevcut Default rotasından ÖNCE kaydeder.
        /// Tüm gövde try/catch içindedir.
        /// </summary>
        public static void Baslat()
        {
            lock (_kilit)
            {
                try
                {
                    Hazir = false;
                    SonHata = null;

                    // 1) Katalog tablosuna erişilebiliyor mu?
                    int kayitSayisi;
                    try
                    {
                        kayitSayisi = YazaKatalog.Tumu().Count;
                    }
                    catch (Exception ex)
                    {
                        SonHata = "Katalog okunamadı: " + ex.Message;
                        LogHelper.Hata("[YAZA] Bootstrap - YazaAyar kataloğuna erişilemedi; " +
                                       "modül devre dışı başlatıldı.", ex);
                        return;
                    }

                    if (kayitSayisi <= 0)
                    {
                        SonHata = "YazaAyar kataloğu boş ya da erişilemez.";
                        LogHelper.Uyari("[YAZA] Bootstrap - katalog boş; modül devre dışı " +
                                        "başlatıldı. SQL kurulum betiği çalıştırıldı mı?");
                        return;
                    }

                    // 2) Rota kaydı (Default rotasından ÖNCE)
                    RotayiKaydet();

                    // 3) YAZA view motoru (mevcut motorlar Clear EDİLMEZ, başa eklenir)
                    GorunumMotoruKaydet();

                    // 4) Sandbox (Kapı 2) kancası. Bu TEK SATIR, çalışma-zamanı
                    //    override mekanizmasını çekirdeğe bağlar. Ortak/Ayarlar.cs
                    //    dosyasına dokunulmaz; kanca dışarıdan doldurulur.
                    OBSbbs.Ortak.Ayarlar.SandboxCozucu = YazaSandboxDurum.Coz;

                    // 5) Otomatik geri alma guvenlik agi.
                    //    a) YETIM ISLEM TOPARLAMA: uygulama yeniden basladiginda,
                    //       onceki oturumdan kalmis ve suresi dolmus canli islemleri
                    //       hemen geri al.
                    //    b) 30 sn'de bir tarayan zamanlayiciyi kur.
                    //    Ikisi de kendi icinde try/catch'lidir; yine de sarmalanir:
                    //    guvenlik agi kurulamasa bile modul calismaya devam etmeli.
                    try
                    {
                        YazaOtomatikGeriAlma.Tara();
                        YazaOtomatikGeriAlma.Baslat();
                    }
                    catch (Exception guvenlikAgiHatasi)
                    {
                        LogHelper.Hata("[YAZA] Otomatik geri alma guvenlik agi kurulamadi; " +
                                       "modul yine de calismaya devam ediyor.", guvenlikAgiHatasi);
                    }

                    Hazir = true;
                    LogHelper.Bilgi("[YAZA] Modül hazır. Katalog kayıt sayısı: " + kayitSayisi + ".");
                }
                catch (Exception ex)
                {
                    // Buraya düşmek, ana uygulamanın açılmasını ASLA engellememeli.
                    Hazir = false;
                    SonHata = ex.Message;

                    try
                    {
                        LogHelper.Hata("[YAZA] Bootstrap sırasında beklenmeyen hata; " +
                                       "modül devre dışı, site normal çalışıyor.", ex);
                    }
                    catch
                    {
                        // Loglama bile patlarsa sessizce yut: site açılmalı.
                    }
                }
            }
        }

        /// <summary>YAZA rotasının adı.</summary>
        private const string RotaAdi = "YazaGateway";

        /// <summary>YAZA sandbox rotasının adı.</summary>
        private const string SandboxRotaAdi = "YazaSandbox";

        /// <summary>
        /// <c>/yaza-konsol/{action}/{id}</c> ve <c>/yaza-sandbox/{action}/{id}</c>
        /// rotalarını route tablosunun BAŞINA (<c>Insert(0, ...)</c>) ekler;
        /// böylece mevcut Default rotasından önce eşleşirler.
        /// <c>RouteConfig.cs</c> dosyasına dokunulmaz.
        /// </summary>
        private static void RotayiKaydet()
        {
            if (_rotaEklendi)
            {
                return;
            }

            RouteCollection rotalar = RouteTable.Routes;

            using (rotalar.GetWriteLock())
            {
                Route rota = new Route(
                    "yaza-konsol/{action}/{id}",
                    new RouteValueDictionary(new
                    {
                        controller = "YazaGateway",
                        action = "Giris",
                        id = UrlParameter.Optional
                    }),
                    new MvcRouteHandler());

                rota.DataTokens = new RouteValueDictionary();
                rota.DataTokens["Namespaces"] = new[] { "OBSbbs.Yaza.Controllers" };
                rota.DataTokens["UseNamespaceFallback"] = false;
                rota.DataTokens["RouteName"] = RotaAdi;

                Route sandboxRota = new Route(
                    "yaza-sandbox/{action}/{id}",
                    new RouteValueDictionary(new
                    {
                        controller = "YazaSandbox",
                        action = "Index",
                        id = UrlParameter.Optional
                    }),
                    new MvcRouteHandler());

                sandboxRota.DataTokens = new RouteValueDictionary();
                sandboxRota.DataTokens["Namespaces"] = new[] { "OBSbbs.Yaza.Controllers" };
                sandboxRota.DataTokens["UseNamespaceFallback"] = false;
                sandboxRota.DataTokens["RouteName"] = SandboxRotaAdi;

                // Default rotasından ÖNCE eşleşmeleri için en başa eklenir.
                // Sandbox rotası önce eklenir ki nihai sıralamada yaza-konsol üstte kalsın.
                rotalar.Insert(0, sandboxRota);
                rotalar.Insert(0, rota);
                _rotaEklendi = true;
            }
        }

        /// <summary>Rota bir kez eklendikten sonra tekrar eklenmesini engeller.</summary>
        private static bool _motorEklendi;

        /// <summary>
        /// <see cref="YazaViewEngine"/>'i view motoru zincirinin BAŞINA ekler.
        /// Mevcut motorlar <c>Clear()</c> EDİLMEZ.
        /// </summary>
        private static void GorunumMotoruKaydet()
        {
            if (_motorEklendi || ViewEngines.Engines.OfType<YazaViewEngine>().Any())
            {
                _motorEklendi = true;
                return;
            }

            ViewEngines.Engines.Insert(0, new YazaViewEngine());
            _motorEklendi = true;
        }
    }
}
