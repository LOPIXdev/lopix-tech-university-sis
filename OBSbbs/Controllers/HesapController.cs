using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;
using System;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;

namespace OBSbbs.Controllers
{
    public class HesapController : Controller
    {
        // GET: /Hesap/Giris
        [HttpGet]
        public ActionResult Giris()
        {
            // Kullanıcının aktif bir oturumu (Session) var mı kontrol ediyoruz
            if (Session[Sabitler.SESSION_KULLANICI_ID] != null && Session[Sabitler.SESSION_ROL_ID] != null)
            {
                int rolId = (int)Session[Sabitler.SESSION_ROL_ID];
                return RoleGoreYonlendir(rolId);
            }

            // Oturum yoksa temiz model ile giriş sayfasını aç
            return View(new GirisViewModel());
        }

        //TEMP****s
        public ActionResult SifreSifirla()
        {
            using (var db = new OBSbbs.Models.Entity.DersSecimDBEntities())
            {
                var tumKullanicilar = System.Linq.Enumerable.ToList(db.Kullanicilar);
                if (!tumKullanicilar.Any())
                {
                    return Content("Sistemde kayıtlı kullanıcı bulunamadı.");
                }

                foreach (var kullanici in tumKullanicilar)
                {
                    string yeniSalt = Guid.NewGuid().ToString("N");
                    kullanici.ParolaSalt = yeniSalt;
                    kullanici.ParolaHash = Helpers.SifreHelper.Hashle("***REDACTED-K06***", yeniSalt);
                }

                db.SaveChanges();
                return Content($"Başarılı! Toplam {tumKullanicilar.Count} kullanıcının şifresi '***REDACTED-K06***' olarak güncellendi.");
            }
        }

        // POST: /Hesap/Giris
        [HttpPost]
        [ValidateAntiForgeryToken] // 3.1.5: CSRF Saldırılarını Önler
        public ActionResult Giris(GirisViewModel model)
        {
            // 3.1.4.1: Model validasyonu (E-posta/Şifre boş mu?)
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    // 3.1.4.2: E-postaya göre aktif kullanıcıyı çek
                    var eposta = model.TamEposta;
                    var kullanici = db.Kullanicilar.FirstOrDefault(k => k.Eposta == eposta && k.AktifMi == true);

                    // 3.1.4.3: Kullanıcı Bulunamadı (Enumeration Açığını Önleme)
                    if (kullanici == null)
                    {
                        TempData["Hata"] = "E-posta veya parola hatalı.";
                        return View(model);
                    }

                    // 3.1.4.4: Hesap Kilitli mi Kontrolü
                    if (kullanici.KilitBitisTarihi.HasValue && kullanici.KilitBitisTarihi.Value > DateTime.Now)
                    {
                        var kalanDakika = (kullanici.KilitBitisTarihi.Value - DateTime.Now).Minutes;
                        TempData["Hata"] = $"Hesabınız kilitlenmiştir. Lütfen {kalanDakika} dakika sonra tekrar deneyiniz.";
                        return View(model);
                    }

                    // 3.1.4.5: Parola Doğrulama (Salt parametresi eklendi)
                    bool parolaDogruMu = SifreHelper.Dogrula(model.Parola, kullanici.ParolaHash, kullanici.ParolaSalt);

                    // 3.1.4.6: Başarısız Giriş Senaryosu
                    if (!parolaDogruMu)
                    {
                        kullanici.BasarisizGirisSayisi += 1;

                        if (kullanici.BasarisizGirisSayisi >= 5)
                        {
                            kullanici.KilitBitisTarihi = DateTime.Now.AddMinutes(15);
                            LogHelper.IslemYaz(db, kullanici.KullaniciID, "Güvenlik", "5 hatalı giriş, hesap kilitlendi.", Request.UserHostAddress);
                            TempData["Hata"] = "Peş peşe 5 hatalı giriş yaptığınız için hesabınız 15 dakika süreyle kilitlenmiştir.";
                        }
                        else
                        {
                            TempData["Hata"] = "E-posta veya parola hatalı.";
                        }

                        db.SaveChanges();
                        return View(model);
                    }

                    // 3.1.4.7: Başarılı Giriş -> Sıfırlamalar
                    kullanici.BasarisizGirisSayisi = 0;
                    kullanici.KilitBitisTarihi = null;
                    kullanici.SonGirisTarihi = DateTime.Now;

                    // 3.1.4.8: Role Göre Profil (Bağlantılı) Kaydını Çekme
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

                    // 3.1.4.9: Session ve Auth Ticket Doldurulması
                    Session[Sabitler.SESSION_KULLANICI_ID] = kullanici.KullaniciID;
                    Session[Sabitler.SESSION_ROL_ID] = kullanici.RolID;
                    Session[Sabitler.SESSION_AD_SOYAD] = $"{kullanici.Ad} {kullanici.Soyad}";

                    if (ogrenciId.HasValue) Session["OgrenciID"] = ogrenciId;
                    if (bolumId.HasValue) Session["BolumID"] = bolumId;
                    if (danismanId.HasValue) Session["DanismanID"] = danismanId;
                    if (ogretmenId.HasValue) Session["OgretmenID"] = ogretmenId;

                    // 3.3.1: Kalıcı (Persistent) veya Oturumluk Cookie Üretimi
                    DateTime biletOlusturma = DateTime.Now;
                    DateTime biletBitis = model.BeniHatirla ? biletOlusturma.AddDays(14) : biletOlusturma.AddMinutes(30);

                    // Çerezin içine kullanıcı ID ve Rol bilgisini gömüyoruz (3.3.3 için veri saklama)
                    string kullaniciVerisi = $"{kullanici.KullaniciID}|{kullanici.RolID}";

                    var authTicket = new FormsAuthenticationTicket(
                        version: 1,
                        name: kullanici.Eposta,
                        issueDate: biletOlusturma,
                        expiration: biletBitis,
                        isPersistent: model.BeniHatirla, // Beni Hatırla işaretliyse true
                        userData: kullaniciVerisi,       // Session kopsa bile okunabilecek veri
                        cookiePath: FormsAuthentication.FormsCookiePath
                    );

                    // Bileti şifrele ve Cookie olarak yanıt başlığına ekle
                    string sifreliBilet = FormsAuthentication.Encrypt(authTicket);
                    var authCookie = new HttpCookie(FormsAuthentication.FormsCookieName, sifreliBilet)
                    {
                        HttpOnly = true,
                        Path = FormsAuthentication.FormsCookiePath
                    };

                    if (model.BeniHatirla)
                    {
                        authCookie.Expires = biletBitis; // Kalıcı çerez için diske yazma tarihi
                    }

                    Response.Cookies.Add(authCookie);

                    // Forms Auth Cookie Üretimi (Beni Hatırla mantığıyla)
                    FormsAuthentication.SetAuthCookie(kullanici.Eposta, model.BeniHatirla);

                    // 3.1.4.10: Aktif Dönem Sorgusu
                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                    if (aktifDonem != null)
                    {
                        Session["AktifDonemID"] = aktifDonem.DonemID;
                    }

                    // 3.1.4.12: Başarılı Giriş Logu
                    LogHelper.IslemYaz(db, kullanici.KullaniciID, "Giriş", "Sisteme başarılı giriş yapıldı.", Request.UserHostAddress);

                    // Değişiklikleri Veritabanına Yansıt
                    db.SaveChanges();

                    // 3.1.4.11: Role Göre Panel Yönlendirmesi
                    return RoleGoreYonlendir(kullanici.RolID);
                }
            }
            catch (Exception)
            {
                TempData["Hata"] = Sabitler.HATA_BEKLENMEYEN;
                return View(model);
            }
        }

        // GET: /Hesap/Cikis
        [HttpGet]
        public ActionResult Cikis()
        {
            // 3.2.2: Çıkış Yapan Kullanıcıyı ve IP'yi Tespit Edip Loglama (Session silinmeden önce!)
            if (Session[Sabitler.SESSION_KULLANICI_ID] != null)
            {
                int kullaniciId = (int)Session[Sabitler.SESSION_KULLANICI_ID];
                string ipAdresi = Request.UserHostAddress;

                LogHelper.IslemYaz(null, kullaniciId, "Çıkış", "Kullanıcı güvenli oturum kapatma gerçekleştirdi.", ipAdresi);
            }

            // 3.2.1 - Katman 1: Session içerisindeki tüm nesneleri temizle
            Session.Clear();

            // 3.2.1 - Katman 2: Sunucu oturumunu tamamen sonlandır
            Session.Abandon();

            // 3.2.1 - Katman 3: Forms Authentication oturumunu kapat
            FormsAuthentication.SignOut();

            // 3.2.1 - Katman 4: Tarayıcıdaki kimlik doğrulama çerezini (Cookie) fiziksel olarak sil
            if (Request.Cookies[FormsAuthentication.FormsCookieName] != null)
            {
                var authCookie = new HttpCookie(FormsAuthentication.FormsCookieName, "")
                {
                    Expires = DateTime.Now.AddDays(-1),
                    HttpOnly = true
                };
                Response.Cookies.Add(authCookie);
            }

            // ASP.NET varsayılan Session ID çerezini sıfırla
            if (Request.Cookies["ASP.NET_SessionId"] != null)
            {
                var sessionCookie = new HttpCookie("ASP.NET_SessionId", "")
                {
                    Expires = DateTime.Now.AddDays(-1),
                    HttpOnly = true
                };
                Response.Cookies.Add(sessionCookie);
            }

            // 3.2.3: Giriş sayfasına yönlendir
            return RedirectToAction("Giris", "Hesap");
        }

        #region Yardımcı Metotlar (Private Helpers)

        /// <summary>
        /// Kullanıcının rolüne göre ilgili yönetim paneline yönlendirme yapar.
        /// </summary>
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

        #endregion
    }
}