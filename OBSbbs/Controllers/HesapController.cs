using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;
using System;
using System.Data.Entity;
using System.Linq;
using System.Web.SessionState;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using System.Web.Security;

namespace OBSbbs.Controllers
{
    public class HesapController : Controller
    {
        protected override void Initialize(RequestContext requestContext)
        {
            base.Initialize(requestContext);
            Ui.ApplyFrameworkLanguage();
        }

        // GET: /Hesap/Giris
        [HttpGet]
        public ActionResult Giris()
        {
            if (Session[Sabitler.SESSION_KULLANICI_ID] != null && Session[Sabitler.SESSION_ROL_ID] != null)
            {
                int rolId = (int)Session[Sabitler.SESSION_ROL_ID];
                return RoleGoreYonlendir(rolId);
            }

            return View(new GirisViewModel());
        }

        // POST: /Hesap/Giris
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Giris(GirisViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // --- Hız Sınırı (Rate Limiting) Kontrolü ---
            string istekIp = Request.UserHostAddress;
            if (!Helpers.GirisHizSiniri.IzinVerilirMi(istekIp))
            {
                Helpers.DenetimHelper.YazBagimsiz(null, Ortak.IslemTipi.Guvenlik, $"[HIZ SINIRI] {istekIp} adresinden aşırı giriş denemesi engellendi.");
                TempData["Hata"] = "Çok fazla giriş denemesi yapıldı. Lütfen birkaç dakika sonra tekrar deneyiniz.";
                return View(model);
            }

            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    var eposta = model.TamEposta?.Trim().ToLower();

                    // 1. Önce aktif/pasif ayrımı yapmadan kullanıcıyı bul
                    var kullanici = db.Kullanicilar.FirstOrDefault(k => k.Eposta.ToLower() == eposta);

                    if (kullanici == null)
                    {
                        // Bilinmeyen e-posta ile giriş denemesi (KullaniciID = null)
                        DenetimHelper.YazBagimsiz(null, IslemTipi.GirisBasarisiz, $"Bilinmeyen e-posta ({eposta}) ile başarısız giriş denemesi.");
                        TempData["Hata"] = "E-posta veya parola hatalı.";
                        return View(model);
                    }

                    // 2. Kullanıcı bulunduysa ancak pasif durumdaysa net uyarı ver
                    if (!kullanici.AktifMi)
                    {
                        DenetimHelper.YazBagimsiz(kullanici.KullaniciID, IslemTipi.YetkisizErisim, $"Pasif hesap ({eposta}) ile giriş denenmeye çalışıldı.");
                        TempData["Hata"] = "Hesabınız pasife alınmıştır. Lütfen öğrenci işleri / danışmanınız ile iletişime geçiniz.";
                        return View(model);
                    }

                    // 3. Hesap kilitli mi kontrolü
                    if (kullanici.KilitBitisTarihi.HasValue && kullanici.KilitBitisTarihi.Value > DateTime.Now)
                    {
                        var kalanDakika = (int)Math.Ceiling((kullanici.KilitBitisTarihi.Value - DateTime.Now).TotalMinutes);
                        // 8.3: Kilitli hesaba giriş denemesi
                        DenetimHelper.YazBagimsiz(kullanici.KullaniciID, IslemTipi.YetkisizErisim, $"Kilitli hesaba giriş deneniyor. Kalan süre: {kalanDakika} dk.");
                        TempData["Hata"] = $"Hesabınız kilitlenmiştir. Lütfen {kalanDakika} dakika sonra tekrar deneyiniz.";
                        return View(model);
                    }

                    bool parolaDogruMu = SifreHelper.Dogrula(model.Parola, kullanici.ParolaHash, kullanici.ParolaSalt);
                    if (!parolaDogruMu)
                    {
                        kullanici.BasarisizGirisSayisi += 1;

                        if (kullanici.BasarisizGirisSayisi >= 5)
                        {
                            kullanici.KilitBitisTarihi = DateTime.Now.AddMinutes(15);
                            // 8.3: Hesap kilitlenme olayı
                            DenetimHelper.YazBagimsiz(kullanici.KullaniciID, IslemTipi.GirisBasarisiz, "5 hatalı giriş, hesap kilitlendi.");
                            TempData["Hata"] = "Peş peşe 5 hatalı giriş yaptığınız için hesabınız 15 dakika süreyle kilitlenmiştir.";
                        }
                        else
                        {
                            // 8.3: Hatalı şifre girişi
                            DenetimHelper.YazBagimsiz(kullanici.KullaniciID, IslemTipi.GirisBasarisiz, $"Hatalı şifre girişi. Deneme: {kullanici.BasarisizGirisSayisi}/5");
                            TempData["Hata"] = "E-posta veya parola hatalı.";
                        }

                        db.SaveChanges();
                        return View(model);
                    }

                    // =========================================================================
                    // 9.4 & Session Fixation Koruması:
                    // SADECE içeriği temizliyoruz. Cookie'yi silersek sistem bizi dışarı atar!
                    // =========================================================================
                    OturumKimliginiYenile(); // Yeni ve güvenli Session ID üretildi
                    kullanici.BasarisizGirisSayisi = 0;
                    kullanici.KilitBitisTarihi = null;
                    kullanici.SonGirisTarihi = DateTime.Now;

                    int rolId = kullanici.RolID;
                    int? ogrenciId = null, bolumId = null, danismanId = null, ogretmenId = null;
                    if (rolId == (int)RolTipi.Ogrenci)
                    {
                        var ogrenci = db.Ogrenciler.FirstOrDefault(o => o.KullaniciID == kullanici.KullaniciID);
                        if (ogrenci != null)
                        {
                            ogrenciId = ogrenci.OgrenciID;
                            bolumId = ogrenci.BolumID;
                            danismanId = ogrenci.DanismanID;
                        }
                    }
                    else if (rolId == (int)RolTipi.OgretimGorevlisi)
                    {
                        var ogretmen = db.Ogretmenler.FirstOrDefault(o => o.KullaniciID == kullanici.KullaniciID);
                        if (ogretmen != null)
                        {
                            ogretmenId = ogretmen.OgretmenID;
                        }
                    }

                    // Yeni oturum alanlarının atanması
                    Session[Sabitler.SESSION_KULLANICI_ID] = kullanici.KullaniciID;
                    Session[Sabitler.SESSION_ROL_ID] = (int)kullanici.RolID;
                    Session[Sabitler.SESSION_ROL] = (byte)kullanici.RolID; // EKSİK OLAN VE LOGLAMAYI BOZAN ANAHTAR
                    Session[Sabitler.SESSION_AD_SOYAD] = $"{kullanici.Ad} {kullanici.Soyad}";
                    Session["Eposta"] = kullanici.Eposta;

                    if (ogrenciId.HasValue) Session["OgrenciID"] = ogrenciId;
                    if (bolumId.HasValue) Session["BolumID"] = bolumId;
                    if (danismanId.HasValue) Session["DanismanID"] = danismanId;
                    if (ogretmenId.HasValue) Session["OgretmenID"] = ogretmenId;

                    DateTime biletOlusturma = DateTime.Now;
                    DateTime biletBitis = model.BeniHatirla ? biletOlusturma.AddDays(14) : biletOlusturma.AddMinutes(30);
                    string kullaniciVerisi = $"{kullanici.KullaniciID}|{kullanici.RolID}";

                    var authTicket = new FormsAuthenticationTicket(
                        version: 1,
                        name: kullanici.Eposta,
                        issueDate: biletOlusturma,
                        expiration: biletBitis,
                        isPersistent: model.BeniHatirla,
                        userData: kullaniciVerisi,
                        cookiePath: FormsAuthentication.FormsCookiePath
                    );

                    string sifreliBilet = FormsAuthentication.Encrypt(authTicket);
                    var authCookie = new HttpCookie(FormsAuthentication.FormsCookieName, sifreliBilet)
                    {
                        HttpOnly = true,
                        Path = FormsAuthentication.FormsCookiePath
                    };

                    if (model.BeniHatirla)
                    {
                        authCookie.Expires = biletBitis;
                    }

                    Response.Cookies.Add(authCookie);

                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                    if (aktifDonem != null)
                    {
                        Session["AktifDonemID"] = aktifDonem.DonemID;
                    }

                    // 8.3: Başarılı Giriş Logu
                    DenetimHelper.YazBagimsiz(kullanici.KullaniciID, IslemTipi.GirisBasarili, "Sisteme başarılı giriş yapıldı.");

                    db.SaveChanges();
                    return RoleGoreYonlendir(kullanici.RolID);
                }
            }
            // --- YENİ (EKLENECEK KISIM) ---
            catch (Exception ex)
            {
                Helpers.LogHelper.Hata($"HesapController.Giris beklenmeyen hata (Eposta: {model?.Eposta}).", ex);
                TempData["Hata"] = Ortak.Sabitler.HATA_BEKLENMEYEN;
                return View(model);
            }
        }

        // GET: /Hesap/Cikis
        [HttpGet]
        public ActionResult Cikis()
        {
            if (Session[Sabitler.SESSION_KULLANICI_ID] != null)
            {
                int kullaniciId = (int)Session[Sabitler.SESSION_KULLANICI_ID];
                // 8.3: Güvenli Çıkış Logu
                DenetimHelper.YazBagimsiz(kullaniciId, IslemTipi.Cikis, "Kullanıcı güvenli oturum kapatma gerçekleştirdi.");
            }

            Session.Clear();
            Session.Abandon();
            FormsAuthentication.SignOut();

            if (Request.Cookies[FormsAuthentication.FormsCookieName] != null)
            {
                var authCookie = new HttpCookie(FormsAuthentication.FormsCookieName, "")
                {
                    Expires = DateTime.Now.AddDays(-1),
                    HttpOnly = true
                };
                Response.Cookies.Add(authCookie);
            }

            if (Request.Cookies["ASP.NET_SessionId"] != null)
            {
                var sessionCookie = new HttpCookie("ASP.NET_SessionId", "")
                {
                    Expires = DateTime.Now.AddDays(-1),
                    HttpOnly = true
                };
                Response.Cookies.Add(sessionCookie);
            }

            return RedirectToAction("Giris", "Hesap");
        }

        #region Yardımcı Metotlar 

        private ActionResult RoleGoreYonlendir(int rolId)
        {
            switch ((RolTipi)rolId)
            {
                case RolTipi.Admin:
                    return RedirectToAction("Index", "Admin");
                case RolTipi.OgretimGorevlisi:
                    return RedirectToAction("Index", "Ogretmen");
                case RolTipi.Ogrenci:
                    return RedirectToAction("Index", "Ogrenci");
                default:
                    return View(new GirisViewModel());
            }
        }

        private void OturumKimliginiYenile()
        {
            // Eski anonim/geçersiz oturum nesnelerini sunucu belleğinden temizle
            Session.Clear();
            Session.RemoveAll();
        }

        #endregion


    }
}