using OBSbbs.Yeda.Core;
using OBSbbs.Yeda.Filters;
using OBSbbs.Yeda.Models;
using OBSbbs.Yeda.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Web.Mvc;

namespace OBSbbs.Yeda.Controllers
{
    /// <summary>
    /// YEDA sidecar modulunun salt-okunur JSON uc noktalari.
    /// <para>
    /// Ana projedeki BaseController'dan DEGIL, dogrudan <see cref="Controller"/>'dan
    /// turer. GEREKCE: BaseController'a baglanmak sidecar izolasyonunu kirar;
    /// ana cekirdegin davranis degisiklikleri YEDA'ya sizmamalidir.
    /// </para>
    /// <para>
    /// Sinif [TelemetriDisi] ile isaretlidir: YEDA'nin kendi polling istekleri
    /// telemetri tamponunu kirletmez.
    /// </para>
    /// </summary>
    
    [TelemetriDisi]
    [YedaKapi]
    public class YedaController : Controller
    {
        /// <summary>
        /// Mevcut seansin telemetri akisi (en yeni ustte).
        /// Telemetri kapaliysa bos liste ve aktif=false doner.
        /// </summary>
        [HttpGet]
        public JsonResult Akis()
        {
            if (!YedaAyar.TelemetriAktif)
            {
                return JsonOku(new { aktif = false, kayitlar = new object[0] });
            }

            List<TelemetryEntry> kayitlar = TelemetryBuffer.MevcutSeansiGetir();

            return JsonOku(new
            {
                aktif = true,
                seansId = YedaSeans.MevcutId(),
                adet = kayitlar.Count,
                kayitlar = kayitlar
            });
        }

        [HttpGet]
        public ContentResult FusionTest(string q)
        {
            var paket = DataFusionService.Topla(q ?? "ders seçimi nasıl çalışıyor");
            return Content(DataFusionService.PaketiMetneCevir(paket), "text/plain");
        }



        /// <summary>
        /// Mevcut seansin tamponunda verilen Id'ye sahip kaydin tam halini dondurur.
        /// Bulunamazsa { bulundu = false } doner.
        /// </summary>
        [HttpGet]
        public JsonResult Detay(string id)
        {
            if (!YedaAyar.TelemetriAktif || string.IsNullOrEmpty(id))
            {
                return JsonOku(new { bulundu = false });
            }

            List<TelemetryEntry> kayitlar = TelemetryBuffer.MevcutSeansiGetir();

            for (int i = 0; i < kayitlar.Count; i++)
            {
                TelemetryEntry kayit = kayitlar[i];
                if (kayit != null &&
                    string.Equals(kayit.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return JsonOku(new { bulundu = true, kayit = kayit });
                }
            }

            return JsonOku(new { bulundu = false });
        }

        /// <summary>
        /// Teshis uc noktasi: modulun anahtarlari, mevcut seans ve tampon durumu.
        /// API anahtarinin kendisi ASLA dondurulmez; yalnizca ayarli olup olmadigi bildirilir.
        /// </summary>
        [HttpGet]
        public JsonResult Durum()
        {
            return JsonOku(new
            {
                aktif = YedaAyar.Aktif,
                telemetriAktif = YedaAyar.TelemetriAktif,
                aiAktif = YedaAyar.AiAktif,
                notionAktif = YedaAyar.NotionAktif,
                seansId = YedaSeans.MevcutId(),
                simuleRol = YedaSeans.MevcutRol(),
                bufferAdet = TelemetryBuffer.MevcutSeansiGetir().Count,
                ragChunkAdet = RagChunkAdediniAl(),
                seansSayisi = TelemetryBuffer.SeansSayisi(),
                apiKey = new { ayarlandi = !string.IsNullOrWhiteSpace(YedaAyar.ApiKey) }
            });
        }

        // ---------------------------------------------------------------------
        // Yardimcilar
        // ---------------------------------------------------------------------

        /// <summary>
        /// Salt-okunur GET yanitlari icin standart JsonResult uretir.
        /// MaxJsonLength genisletilmistir; GEREKCE: 20 kayitlik tamponun
        /// formatli parametre JSON'lari varsayilan 100 KB sinirini asabilir ve
        /// bu durumda JavaScriptSerializer istisna firlatir.
        /// </summary>
        private static JsonResult JsonOku(object veri)
        {
            return new JsonResult
            {
                Data = veri,
                JsonRequestBehavior = JsonRequestBehavior.AllowGet,
                MaxJsonLength = int.MaxValue
            };
        }

        /// <summary>
        /// RAG indeksindeki chunk sayisi. Indeks ilk erisimde kurulur;
        /// dosya/IO sorununda teshis uc noktasi patlamasin diye -1 doner.
        /// </summary>
        private static int RagChunkAdediniAl()
        {
            try
            {
                return RagIndexService.Index.Count;
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[YEDA] YedaController.Durum RAG sayimi hatasi: " + ex.Message);
                return -1;
            }
        }
    }
}
