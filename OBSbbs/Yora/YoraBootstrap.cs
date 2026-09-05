using System;
using System.Diagnostics;
using System.Linq;
using System.Web.Mvc;
using OBSbbs.Yora.Core;

namespace OBSbbs.Yora
{
    /// <summary>
    /// YORA modulunun acilis (bootstrap) noktasi. <c>Global.asax.cs</c> icindeki
    /// <c>Application_Start</c> metodunun EN SONUNDAN, <c>YazaBootstrap.Baslat()</c>
    /// satirinin ALTINA tek satirla cagirilir.
    /// <para>
    /// <b>Sozlesme:</b> <see cref="Baslat"/> hicbir kosulda exception firlatmaz.
    /// Firlatirsa ana uygulama acilmaz; bu kabul edilemez. Herhangi bir hatada
    /// olay <c>[YORA]</c> onekiyle Trace'e yazilir ve sessizce donulur.
    /// </para>
    /// <para>
    /// <see cref="YoraAyar.Aktif"/> false iken (Web.config'teki tek anahtar
    /// geri alma plani) hicbir sey yapilmaz: view motoru eklenmez, ana
    /// cekirdek davranisi birebir eskisi gibi kalir.
    /// </para>
    /// </summary>
    public static class YoraBootstrap
    {
        /// <summary>Cift calistirmaya karsi koruyan kilit.</summary>
        private static readonly object _kilit = new object();

        /// <summary>View motoru bir kez eklendikten sonra tekrar eklenmesini engeller.</summary>
        private static bool _motorEklendi;

        /// <summary>
        /// YORA modulunu baslatir. <see cref="YoraAyar.Aktif"/> false ise
        /// hicbir sey yapmadan doner. Tum govde try/catch icindedir; idempotenttir
        /// (iki kez cagrilirsa ikinci view motoru eklenmez).
        /// </summary>
        public static void Baslat()
        {
            lock (_kilit)
            {
                try
                {
                    if (!YoraAyar.Aktif)
                    {
                        return;
                    }

                    GorunumMotoruKaydet();

                    // Toplu yayin zamanlayicisi: kuyrukta olay birikse bile
                    // zamanlayici calismiyorsa hicbir paket istemciye ulasmaz.
                    YoraYayinci.Baslat();
                }
                catch (Exception ex)
                {
                    try
                    {
                        Trace.TraceError(YoraSabitler.LOG_ONEKI + " Bootstrap sirasinda beklenmeyen hata; " +
                                          "modul devre disi, site normal calisiyor: " + ex.Message);
                    }
                    catch
                    {
                        // Loglama bile patlarsa sessizce yut: site acilmali.
                    }
                }
            }
        }

        /// <summary>
        /// <see cref="YoraViewEngine"/>'i view motoru zincirinin BASINA ekler.
        /// Mevcut motorlar <c>Clear()</c> EDILMEZ.
        /// </summary>
        private static void GorunumMotoruKaydet()
        {
            if (_motorEklendi || ViewEngines.Engines.OfType<YoraViewEngine>().Any())
            {
                _motorEklendi = true;
                return;
            }

            ViewEngines.Engines.Insert(0, new YoraViewEngine());
            _motorEklendi = true;
        }
    }
}
