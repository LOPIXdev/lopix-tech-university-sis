using System.Web.Mvc;
using OBSbbs.Filters;
using OBSbbs.Helpers;
using OBSbbs.Ortak;
using OBSbbs.Yaza.Core;
using OBSbbs.Yaza.Llm;

namespace OBSbbs.Yaza.Controllers
{
    /// <summary>
    /// YAZA konsolunun gizli giriş kapısı (Gateway).
    /// <para>
    /// <b>İki katmanlı koruma:</b>
    /// (1) <see cref="RolYetkiAttribute"/> ile tüm controller yalnızca ana sistemde
    /// oturum açmış <see cref="RolTipi.Admin"/> kullanıcılara açıktır;
    /// (2) <see cref="YazaYetkiAttribute"/> ile <see cref="Konsol"/> ve
    /// <see cref="Cikis"/> ayrıca YAZA parola kapısının geçilmiş olmasını ister.
    /// </para>
    /// <para>
    /// <see cref="Controller"/>'dan türer, <c>BaseController</c>'dan DEĞİL: onun
    /// oturum onarım mantığına bağımlı olmak istemiyoruz.
    /// </para>
    /// </summary>
    [RolYetki(RolTipi.Admin)]
    public class YazaGatewayController : Controller
    {
        /// <summary>Parola giriş ekranı. Zaten yetkiliyse doğrudan konsola gider.</summary>
        [HttpGet]
        public ActionResult Giris()
        {
            if (SessionHelper.KullaniciID <= 0)
            {
                return RedirectToAction("Giris", "Hesap");
            }

            if (KapiGecildiMi())
            {
                return RedirectToAction("Konsol");
            }

            return View();
        }

        /// <summary>Parola gönderimi. Parola hiçbir koşulda view'a geri yazılmaz.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult GirisYap(string parola)
        {
            if (SessionHelper.KullaniciID <= 0)
            {
                return RedirectToAction("Giris", "Hesap");
            }

            string ip = Request.UserHostAddress ?? "127.0.0.1";

            if (YazaGuvenlik.HizSiniriAsildiMi(ip))
            {
                YazaDenetim.Yaz(SessionHelper.KullaniciID,
                    "YAZA konsol erişimi hız sınırı nedeniyle engellendi. IP: " + ip);
                ViewBag.Hata = "Çok fazla başarısız deneme. Lütfen bir süre sonra tekrar deneyin.";
                return View("Giris");
            }

            if (!YazaGuvenlik.ParolaDogruMu(parola))
            {
                YazaGuvenlik.BasarisizDeneme(ip);
                YazaDenetim.Yaz(SessionHelper.KullaniciID,
                    "YAZA konsol erişimi reddedildi (hatalı parola). IP: " + ip);

                // Konsol havası: parolanın yanlış olduğunu bile söyleme.
                ViewBag.Hata = "Erişim reddedildi.";
                return View("Giris");
            }

            Session[YazaSabitler.SESSION_YETKI] = true;
            YazaGuvenlik.Sifirla(ip);
            YazaDenetim.Yaz(SessionHelper.KullaniciID, "YAZA konsoluna erişim sağlandı.");

            return RedirectToAction("Konsol");
        }

        /// <summary>
        /// Konsol ekranı. Faz 2 iskeleti: katalogdaki ayarları ve güncel değerlerini
        /// listeler; ajan arayüzü Faz 3'te eklenecektir.
        /// </summary>
        [YazaYetki]
        [HttpGet]
        public ActionResult Konsol()
        {
            return View(YazaKatalog.Tumu());
        }

        /// <summary>
        /// İşlem geçmişi ekranı: son 30 YAZA işlemini (öneri / sandbox / canlı /
        /// onay / geri alma / red) en yeni önce listeler. Salt görüntülemedir;
        /// yalnızca <c>Canli</c> durumundaki satırlar için "Geri Al" düğmesi
        /// gösterilir ve o iş <see cref="Controllers.YazaAgentController.GeriAl"/>
        /// üzerinden yapılır.
        /// </summary>
        [YazaYetki]
        [HttpGet]
        public ActionResult Gecmis()
        {
            return View(YazaRollback.Gecmis(30));
        }

        /// <summary>Konsoldan çıkış: tüm YAZA_* oturum anahtarlarını temizler.</summary>
        [YazaYetki]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Cikis()
        {
            if (Session != null)
            {
                Session.Remove(YazaSabitler.SESSION_YETKI);
                Session.Remove(YazaSabitler.SESSION_SANDBOX);
                Session.Remove(YazaSabitler.SESSION_SANDBOX_DEGERLER);
                Session.Remove(YazaSabitler.SESSION_AKTIF_ISLEM);
            }

            YazaDenetim.Yaz(SessionHelper.KullaniciID, "YAZA konsolundan çıkış yapıldı.");
            return RedirectToAction("Giris");
        }

        /// <summary>
        /// Teşhis ekranı: ortam değişkeninin (YAZA_GEMINI_API_KEY) doğru okunup
        /// okunmadığını ve Gemini istemcisinin aktif olup olmadığını düz metin
        /// olarak gösterir. API anahtarının kendisi ASLA yazılmaz.
        /// </summary>
        [YazaYetki]
        [HttpGet]
        public ActionResult Saglik()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("YAZA Sağlık Kontrolü");
            sb.AppendLine("--------------------");
            sb.AppendLine("Katalog satır sayısı = " + YazaKatalog.Tumu().Count);
            sb.AppendLine("Gemini Aktif = " + GeminiIstemci.Aktif +
                          " | SonHata = " + (GeminiIstemci.SonHata ?? "(yok)"));
            sb.AppendLine("Son Gemini süresi (ms) = " + GeminiIstemci.SonSureMs);

            return Content(sb.ToString(), "text/plain");
        }

        // -----------------------------------------------------------------

        /// <summary>YAZA parola kapısı bu oturumda geçilmiş mi?</summary>
        private bool KapiGecildiMi()
        {
            return Session != null
                && Session[YazaSabitler.SESSION_YETKI] is bool b && b;
        }
    }
}
