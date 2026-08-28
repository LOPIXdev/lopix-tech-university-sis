using System.Web.Mvc;
using OBSbbs.Services;
using OBSbbs.Filters;
using OBSbbs.Ortak;

namespace OBSbbs.Controllers
{
    // Gizli Geliştirici Paneli: Menülerde yer almaz, sadece URL ile erişilir (Sandbox / Shadow Mode)
    [RolYetki(RolTipi.Admin)]
    public class DevSandboxController : BaseController
    {
        public ActionResult Index()
        {
            // Veritabanını yormadan, doğrudan RAM üzerindeki AI kuyruğunu (Son 10 olay) çekiyoruz
            var sonOlaylar = AiLogDispatcher.GetRecentLogsForAi();
            return View(sonOlaylar);
        }

        // POST: /DevSandbox/AiAnalizCalistir
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult AiAnalizCalistir()
        {
            var loglar = AiLogDispatcher.GetRecentLogsForAi();
            if (loglar == null || loglar.Count == 0)
            {
                return Json(new { basarili = false, rapor = "Analiz edilecek yeterli log verisi bulunamadı (Bellek kuyruğu boş)." });
            }

            // Simüle edilmiş AI Güvenlik ve Sistem Analizi Raporu (Dry-Run)
            // Gerçek projede bu kısımda kuyruktaki JSON verileri Gemini API'ye gönderilebilir.
            string aiRaporu = "🤖 [AI GÖLGE ANALİZ RAPORU]\n" +
                              "- Sonuç: Sistem güvenliği kararlı. Son hareketlerde kaba kuvvet (Brute-Force) tetiklenmiş ve hesap başarıyla korumaya alınmıştır.\n" +
                              "- Öneri: IP tabanlı rate-limiting eşiği izlenmeye devam edilmelidir.\n" +
                              "- Durum: Hiçbir veritabanı verisi değiştirilmedi (Sandbox Sandbox Modu Aktif).";

            return Json(new { basarili = true, rapor = aiRaporu, toplamOlay = loglar.Count });
        }
    }
}