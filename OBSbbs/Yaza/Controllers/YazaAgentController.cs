using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using Newtonsoft.Json;
using OBSbbs.Filters;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Ortak;
using OBSbbs.Yaza.Core;
using OBSbbs.Yaza.Models;

namespace OBSbbs.Yaza.Controllers
{
    /// <summary>
    /// YAZA konsolunun ajan (sohbet) uc noktasi. Konsol.cshtml buradaki
    /// <see cref="Sor"/> ve <see cref="Durum"/> action'larina AJAX ile baglanir.
    /// <para>
    /// <b>Iki katmanli koruma:</b> (1) <see cref="RolYetkiAttribute"/> ile yalnizca
    /// ana sistemde oturum acmis <see cref="RolTipi.Admin"/>; (2) <see cref="YazaYetkiAttribute"/>
    /// ile YAZA parola kapisinin gecilmis olmasi.
    /// </para>
    /// <para>
    /// <b>3 kapi:</b> Bu controller yalnizca <b>Kapi 1 (Oneri)</b>'yi uygular:
    /// bir <see cref="YazaOneri"/> uretir ve <c>YazaIslemGecmisi</c>'ne
    /// <c>Durum='Onerildi'</c> ile yazar. Sistem durumu (katalog degeri, DB) DEGISMEZ.
    /// Sandbox ve Canli kapilari sonraki fazlarda eklenecektir.
    /// </para>
    /// <para>
    /// Hicbir public action exception sizdirmaz: her sey try/catch icindedir, hata
    /// halinde nazik bir JSON doner ve sari hata sayfasi ASLA gorunmez.
    /// </para>
    /// </summary>
    [RolYetki(RolTipi.Admin)]
    [YazaYetki]
    public class YazaAgentController : Controller
    {
        // -----------------------------------------------------------------
        // Kapi 1: Oneri
        // -----------------------------------------------------------------

        /// <summary>
        /// Kullanicinin dogal dil istegini cozumler ve tipine gore yanit uretir.
        /// "AYAR_DEGISTIR" niyeti katalog dogrulamasindan gecerse bir
        /// <see cref="YazaOneri"/> olusturulur ve gecmise "Onerildi" ile yazilir.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Sor(string mesaj)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(mesaj))
                {
                    return J(new
                    {
                        tip = "anlasilmadi",
                        mesaj = "Once ne yapmak istediginizi yazmaniz gerekiyor."
                    });
                }

                string temiz = mesaj.Trim();
                if (temiz.Length > 1000)
                {
                    return J(new
                    {
                        tip = "anlasilmadi",
                        mesaj = "Mesajiniz cok uzun (en fazla 1000 karakter). " +
                                "Lutfen istediginizi daha kisa ifade edin."
                    });
                }

                YazaAksiyon aksiyon = YazaCozumleyici.Coz(temiz);
                if (aksiyon == null)
                {
                    return J(new { tip = "anlasilmadi", mesaj = AnlasilmadiMetni() });
                }

                switch ((aksiyon.Tip ?? string.Empty).Trim().ToUpperInvariant())
                {
                    case "RED":
                        YazaDenetim.Yaz(KullaniciId(),
                            "Talep reddedildi (yetki disi). Istek: " + temiz);
                        return J(new
                        {
                            tip = "red",
                            mesaj = aksiyon.RedGerekcesi ?? aksiyon.KullaniciOzeti
                        });

                    case "BILGI":
                        return J(new { tip = "bilgi", mesaj = aksiyon.KullaniciOzeti });

                    case "AYAR_DEGISTIR":
                        return AyarDegistir(temiz, aksiyon);

                    default:
                        return J(new { tip = "anlasilmadi", mesaj = AnlasilmadiMetni() });
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Agent.Sor sirasinda beklenmeyen hata.", ex);
                return J(new
                {
                    tip = "hata",
                    mesaj = "Beklenmeyen bir sorun olustu. Tekrar deneyin."
                });
            }
        }

        // -----------------------------------------------------------------
        // Kapi 1: Vazgecme (oneriyi reddet)
        // -----------------------------------------------------------------

        /// <summary>
        /// "Onerildi" durumundaki bir oneriyi kullanici istegiyle iptal eder:
        /// <c>YazaIslemGecmisi</c> satiri <c>Durum='Reddedildi'</c>,
        /// <c>SonlandirmaTarihi=GETDATE()</c> yapilir. Hicbir DB degeri (katalog,
        /// hedef tablo) degismez. Islem yoksa ya da durumu "Onerildi" degilse
        /// nazik hata doner.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Vazgec(Guid islemKodu)
        {
            try
            {
                if (islemKodu == Guid.Empty)
                {
                    return J(new
                    {
                        basarili = false,
                        mesaj = "Hangi oneriden vazgecmek istediginizi anlayamadim."
                    });
                }

                string mevcutDurum;
                using (DersSecimDBEntities db = new DersSecimDBEntities())
                {
                    const string secSql =
                        "SELECT TOP 1 Durum FROM dbo.YazaIslemGecmisi WHERE IslemKodu = @p0";
                    mevcutDurum = db.Database.SqlQuery<string>(secSql, islemKodu).FirstOrDefault();

                    if (mevcutDurum == null)
                    {
                        return J(new
                        {
                            basarili = false,
                            mesaj = "Bu oneri artik kayitlarda yok. Sayfayi yenileyip tekrar deneyin."
                        });
                    }

                    if (!string.Equals(mevcutDurum, YazaSabitler.DURUM_ONERILDI,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        return J(new
                        {
                            basarili = false,
                            mesaj = "Bu oneri zaten islem gormus (" + mevcutDurum +
                                    "). Tekrar iptal edilemez."
                        });
                    }

                    const string updSql =
                        "UPDATE dbo.YazaIslemGecmisi " +
                        "SET Durum = @p1, SonlandirmaTarihi = GETDATE() " +
                        "WHERE IslemKodu = @p0 AND Durum = @p2";

                    int etkilenen = db.Database.ExecuteSqlCommand(updSql,
                        islemKodu, YazaSabitler.DURUM_REDDEDILDI, YazaSabitler.DURUM_ONERILDI);

                    if (etkilenen <= 0)
                    {
                        return J(new
                        {
                            basarili = false,
                            mesaj = "Oneri bu sirada baska bir islem tarafindan degistirildi. " +
                                    "Sayfayi yenileyin."
                        });
                    }
                }

                if (Session != null &&
                    string.Equals(Session[YazaSabitler.SESSION_AKTIF_ISLEM] as string,
                        islemKodu.ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    Session.Remove(YazaSabitler.SESSION_AKTIF_ISLEM);
                }

                YazaDenetim.Yaz(KullaniciId(),
                    "Oneriden vazgecildi [" + islemKodu + "]. Durum -> Reddedildi.");

                return J(new { basarili = true });
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Agent.Vazgec sirasinda beklenmeyen hata " +
                               "(islemKodu=" + islemKodu + ").", ex);
                return J(new
                {
                    basarili = false,
                    mesaj = "Beklenmeyen bir sorun olustu. Tekrar deneyin."
                });
            }
        }

        /// <summary>
        /// Sag panel icin guncel sistem durumu: katalog degerleri, sandbox aktif mi,
        /// aktif islem ozeti. 10 saniyede bir cagrilir.
        /// </summary>
        [HttpGet]
        public JsonResult Durum()
        {
            try
            {
                bool sandbox = Session != null &&
                               Session[YazaSabitler.SESSION_SANDBOX] is bool sb && sb;

                Dictionary<string, string> overrideler =
                    Session != null
                        ? Session[YazaSabitler.SESSION_SANDBOX_DEGERLER] as Dictionary<string, string>
                        : null;

                var ayarlar = YazaKatalog.Tumu()
                    .Where(t => t != null)
                    .Select(t => new
                    {
                        anahtar = t.Anahtar,
                        baslik = t.Baslik,
                        deger = t.Deger,
                        gosterim = Gosterim(t.VeriTipi, t.Deger),
                        sandboxGosterim = (sandbox && overrideler != null &&
                                           overrideler.ContainsKey(t.Anahtar))
                            ? Gosterim(t.VeriTipi, overrideler[t.Anahtar])
                            : null,
                        aralik = AralikMetni(t),
                        riskEtiketi = t.RiskEtiketi,
                        riskRengi = t.RiskRengi
                    })
                    .ToList();

                object aktifIslem = null;
                string kod = Session != null
                    ? Session[YazaSabitler.SESSION_AKTIF_ISLEM] as string
                    : null;
                if (!string.IsNullOrWhiteSpace(kod))
                {
                    aktifIslem = AktifIslemOzeti(kod);
                }

                return J(new
                {
                    tip = "durum",
                    sandboxAktif = sandbox,
                    aktifIslem = aktifIslem,
                    ayarlar = ayarlar
                });
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Agent.Durum sirasinda beklenmeyen hata.", ex);
                return J(new { tip = "hata", mesaj = "Durum bilgisi su an alinamadi." });
            }
        }

        // -----------------------------------------------------------------
        // Ozel yardimcilar
        // -----------------------------------------------------------------

        /// <summary>
        /// "AYAR_DEGISTIR" niyetini katalog dogrulamasindan gecirir; gecerliyse
        /// <see cref="YazaOneri"/> uretir, gecmise yazar ve doner.
        /// </summary>
        private JsonResult AyarDegistir(string dogalDil, YazaAksiyon aksiyon)
        {
            YazaDogrulamaSonucu dogrulama =
                YazaKatalog.Dogrula(aksiyon.Anahtar, aksiyon.YeniDeger);

            if (!dogrulama.Gecerli)
            {
                YazaDenetim.Yaz(KullaniciId(),
                    "Oneri reddedildi (dogrulama: " + dogrulama.HataKodu + "). Istek: " + dogalDil);

                return J(new
                {
                    tip = "red",
                    mesaj = dogrulama.HataMesaji,
                    hataKodu = dogrulama.HataKodu
                });
            }

            YazaAyarTanim tanim = dogrulama.Tanim;

            List<string> dosyalar;
            List<string> ekranlar;
            EtkiBol(tanim.EtkiAlani, out dosyalar, out ekranlar);

            YazaOneri oneri = new YazaOneri
            {
                IslemKodu = Guid.NewGuid(),
                Anahtar = tanim.Anahtar,
                Baslik = tanim.Baslik,
                EskiDeger = tanim.Deger,
                YeniDeger = dogrulama.NormalizeDeger,
                EskiDegerGosterim = Gosterim(tanim.VeriTipi, tanim.Deger),
                YeniDegerGosterim = Gosterim(tanim.VeriTipi, dogrulama.NormalizeDeger),
                RiskSeviyesi = tanim.RiskSeviyesi,
                RiskEtiketi = tanim.RiskEtiketi,
                RiskRengi = tanim.RiskRengi,
                EtkilenenDosyalar = dosyalar,
                EtkilenenEkranlar = ekranlar,
                KullaniciOzeti = aksiyon.KullaniciOzeti,
                TeknikOzet = aksiyon.TeknikOzet,
                IzinVerilenAralik = AralikMetni(tanim),
                Kaynak = aksiyon.Kaynak
            };

            GecmiseYaz(oneri, dogalDil, GuvenliJson(aksiyon));

            if (Session != null)
            {
                Session[YazaSabitler.SESSION_AKTIF_ISLEM] = oneri.IslemKodu.ToString();
            }

            YazaDenetim.Yaz(KullaniciId(),
                "Oneri olusturuldu [" + oneri.IslemKodu + "] " + tanim.Anahtar + ": '" +
                (oneri.EskiDeger ?? string.Empty) + "' -> '" + (oneri.YeniDeger ?? string.Empty) +
                "'. Istek: " + dogalDil);

            return J(new { tip = "oneri", oneri = oneri });
        }

        /// <summary>
        /// Oneriyi <c>dbo.YazaIslemGecmisi</c>'ne <c>Durum='Onerildi'</c> ile yazar.
        /// Parametreli ham SQL; EDMX'e dokunulmaz. Yazma basarisiz olursa akis
        /// kesilmez, hata <c>[YAZA]</c> onekiyle loglanir.
        /// </summary>
        private void GecmiseYaz(YazaOneri oneri, string dogalDil, string aksiyonJson)
        {
            try
            {
                const string sql =
                    "INSERT INTO dbo.YazaIslemGecmisi " +
                    "(IslemKodu, Anahtar, EskiDeger, YeniDeger, Durum, KullaniciID, " +
                    " KullaniciAdi, DogalDilIstek, AksiyonJson) " +
                    "VALUES (@p0, @p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8)";

                using (DersSecimDBEntities db = new DersSecimDBEntities())
                {
                    db.Database.ExecuteSqlCommand(sql,
                        oneri.IslemKodu,
                        oneri.Anahtar ?? (object)DBNull.Value,
                        oneri.EskiDeger ?? (object)DBNull.Value,
                        oneri.YeniDeger ?? (object)DBNull.Value,
                        YazaSabitler.DURUM_ONERILDI,
                        KullaniciId() > 0 ? (object)KullaniciId() : DBNull.Value,
                        AdSoyad() ?? (object)DBNull.Value,
                        dogalDil ?? (object)DBNull.Value,
                        aksiyonJson ?? (object)DBNull.Value);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Oneri gecmise yazilamadi (IslemKodu=" +
                               oneri.IslemKodu + ").", ex);
            }
        }

        /// <summary>Aktif islemin kisa ozetini <c>YazaIslemGecmisi</c>'nden okur.</summary>
        private object AktifIslemOzeti(string islemKodu)
        {
            try
            {
                Guid g;
                if (!Guid.TryParse(islemKodu, out g))
                {
                    return null;
                }

                const string sql =
                    "SELECT TOP 1 Anahtar, EskiDeger, YeniDeger, Durum " +
                    "FROM dbo.YazaIslemGecmisi WHERE IslemKodu = @p0 ORDER BY IslemID DESC";

                using (DersSecimDBEntities db = new DersSecimDBEntities())
                {
                    IslemOzetSatir satir =
                        db.Database.SqlQuery<IslemOzetSatir>(sql, g).FirstOrDefault();

                    if (satir == null)
                    {
                        return null;
                    }

                    return new
                    {
                        islemKodu = islemKodu,
                        anahtar = satir.Anahtar,
                        eskiDeger = satir.EskiDeger,
                        yeniDeger = satir.YeniDeger,
                        durum = satir.Durum
                    };
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Aktif islem ozeti alinamadi (kod=" + islemKodu + ").", ex);
                return null;
            }
        }

        /// <summary><c>YazaIslemGecmisi</c> ozet satiri (ham SQL doldurur).</summary>
        private class IslemOzetSatir
        {
            public string Anahtar { get; set; }
            public string EskiDeger { get; set; }
            public string YeniDeger { get; set; }
            public string Durum { get; set; }
        }

        /// <summary>Etki alani girdilerini "Ekran" ile baslayanlar / digerleri diye ayirir.</summary>
        private static void EtkiBol(List<string> kaynak, out List<string> dosyalar,
            out List<string> ekranlar)
        {
            dosyalar = new List<string>();
            ekranlar = new List<string>();

            if (kaynak == null)
            {
                return;
            }

            foreach (string ham in kaynak)
            {
                if (string.IsNullOrWhiteSpace(ham))
                {
                    continue;
                }

                string s = ham.Trim();
                if (s.StartsWith("Ekran", StringComparison.OrdinalIgnoreCase))
                {
                    ekranlar.Add(s);
                }
                else
                {
                    dosyalar.Add(s);
                }
            }
        }

        /// <summary>Ham degeri tipine gore okunur metne cevirir (bool -&gt; Acik/Kapali, date -&gt; dd.MM.yyyy).</summary>
        private static string Gosterim(string veriTipi, string ham)
        {
            string tip = (veriTipi ?? "string").Trim().ToLowerInvariant();
            string v = (ham ?? string.Empty).Trim();

            if (tip == "bool")
            {
                if (v.Equals("true", StringComparison.OrdinalIgnoreCase) || v == "1")
                {
                    return "Acik";
                }
                if (v.Equals("false", StringComparison.OrdinalIgnoreCase) || v == "0")
                {
                    return "Kapali";
                }
                return v;
            }

            if (tip == "date")
            {
                DateTime d;
                if (DateTime.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ||
                    DateTime.TryParse(v, CultureInfo.CurrentCulture, DateTimeStyles.None, out d))
                {
                    return d.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
                }
                return v;
            }

            return v;
        }

        /// <summary>Izin verilen aralik metni ("15 - 45"); sinir yoksa null.</summary>
        private static string AralikMetni(YazaAyarTanim tanim)
        {
            bool minVar = !string.IsNullOrWhiteSpace(tanim.MinDeger);
            bool maxVar = !string.IsNullOrWhiteSpace(tanim.MaxDeger);

            if (!minVar && !maxVar)
            {
                return null;
            }

            return (minVar ? tanim.MinDeger.Trim() : "?") + " - " +
                   (maxVar ? tanim.MaxDeger.Trim() : "?");
        }

        /// <summary>"ANLASILMADI" yanitina eklenen katalog basliklari listesi.</summary>
        private static string AnlasilmadiMetni()
        {
            List<string> basliklar = new List<string>();

            try
            {
                foreach (YazaAyarTanim t in YazaKatalog.Tumu())
                {
                    if (t != null && !string.IsNullOrWhiteSpace(t.Baslik))
                    {
                        basliklar.Add("- " + t.Baslik.Trim());
                    }
                }
            }
            catch
            {
                // katalog okunamadi; asagida bos listeyle devam
            }

            string liste = basliklar.Count > 0
                ? string.Join("\n", basliklar)
                : "(ayar listesi su an yuklenemedi)";

            return "Bu istegi anlayamadim. Su an degistirebildigim ayarlar:\n" + liste;
        }

        private static string GuvenliJson(object nesne)
        {
            try
            {
                return JsonConvert.SerializeObject(nesne);
            }
            catch
            {
                return null;
            }
        }

        private static int KullaniciId()
        {
            try
            {
                return SessionHelper.KullaniciID;
            }
            catch
            {
                return 0;
            }
        }

        private static string AdSoyad()
        {
            try
            {
                string ad = SessionHelper.AdSoyad;
                return string.IsNullOrWhiteSpace(ad) ? null : ad;
            }
            catch
            {
                return null;
            }
        }

        private JsonResult J(object data)
        {
            return new JsonResult
            {
                Data = data,
                JsonRequestBehavior = JsonRequestBehavior.AllowGet
            };
        }
    }
}
