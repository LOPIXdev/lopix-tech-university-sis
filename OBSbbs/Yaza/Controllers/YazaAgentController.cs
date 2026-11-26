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
                        mesaj = Ui.Text("YazaServer.EnterTheChangeYouWantToMake")
                    });
                }

                string temiz = mesaj.Trim();
                if (temiz.Length > 1000)
                {
                    return J(new
                    {
                        tip = "anlasilmadi",
                        mesaj = Ui.Text("YazaServer.YourMessageIsTooLongMaximum1000Characters") +
                                Ui.Text("YazaServer.ShortenYourRequestAndTryAgain")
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
                    mesaj = Ui.Text("YazaServer.AnUnexpectedErrorOccurredTryAgain")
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
                        mesaj = Ui.Text("YazaServer.SelectTheProposalToDiscard")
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
                            mesaj = Ui.Text("YazaServer.ThisProposalIsNoLongerAvailableReloadThePage")
                        });
                    }

                    if (!string.Equals(mevcutDurum, YazaSabitler.DURUM_ONERILDI,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        return J(new
                        {
                            basarili = false,
                            mesaj = Ui.Text("YazaServer.ThisProposalHasAlreadyBeenProcessed") + YazaUi.Status(mevcutDurum) +
                                    Ui.Text("YazaServer.ItCannotBeCancelledAgain")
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
                            mesaj = Ui.Text("YazaServer.AnotherOperationChangedThisProposal") +
                                    Ui.Text("YazaServer.ReloadThePage")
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
                    mesaj = Ui.Text("YazaServer.AnUnexpectedErrorOccurredTryAgain")
                });
            }
        }

        // -----------------------------------------------------------------
        // Kapi 2: Sandbox (test ortami)
        // -----------------------------------------------------------------

        /// <summary>
        /// "Onerildi" durumundaki bir oneriyi TEST ORTAMINDA uygular:
        /// deger yalnizca <see cref="YazaSandboxDurum"/> uzerinde calisma-zamani
        /// override olarak tutulur, <b>veritabanina YAZILMAZ</b>. Yalnizca
        /// <c>YazaIslemGecmisi.Durum</c> alani 'SandboxAktif' yapilir.
        /// <para>
        /// Test oturumu uygulama seviyesindedir: konsol admin olarak acikken
        /// baska bir tarayici penceresinde ogrenci olarak dogrulanabilir.
        /// <see cref="YazaSabitler.SANDBOX_DAKIKA"/> dakika sonra kendiliginden kapanir.
        /// </para>
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult SandboxBaslat(Guid islemKodu)
        {
            try
            {
                if (islemKodu == Guid.Empty)
                {
                    return J(new
                    {
                        basarili = false,
                        mesaj = Ui.Text("YazaServer.SelectTheProposalToApplyInTheTestEnvironment")
                    });
                }

                // 1) Islem satirini oku ve durumunu dogrula.
                IslemOzetSatir satir;
                using (DersSecimDBEntities db = new DersSecimDBEntities())
                {
                    const string secSql =
                        "SELECT TOP 1 Anahtar, EskiDeger, YeniDeger, Durum " +
                        "FROM dbo.YazaIslemGecmisi WHERE IslemKodu = @p0 ORDER BY IslemID DESC";
                    satir = db.Database.SqlQuery<IslemOzetSatir>(secSql, islemKodu).FirstOrDefault();
                }

                if (satir == null)
                {
                    return J(new
                    {
                        basarili = false,
                        mesaj = Ui.Text("YazaServer.ThisProposalIsNoLongerAvailableReloadThePage")
                    });
                }

                if (!string.Equals(satir.Durum, YazaSabitler.DURUM_ONERILDI,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return J(new
                    {
                        basarili = false,
                        mesaj = Ui.Text("YazaServer.ThisProposalHasAlreadyBeenProcessed") + YazaUi.Status(satir.Durum) +
                                Ui.Text("YazaServer.ItCannotBeAppliedInTheTestEnvironmentAgain")
                    });
                }

                // 1b) Whitelist ve sinir denetimi: deger, uygulanmadan hemen once
                //     ikinci kez katalogdan gecirilir. LLM'e hicbir dogrulama birakilmaz.
                YazaDogrulamaSonucu dogrulama =
                    YazaKatalog.Dogrula(satir.Anahtar, satir.YeniDeger);

                bool engelleyiciHata = !dogrulama.Gecerli &&
                    !string.Equals(dogrulama.HataKodu, "AYNI_DEGER",
                        StringComparison.OrdinalIgnoreCase);

                if (engelleyiciHata)
                {
                    YazaDenetim.Yaz(KullaniciId(),
                        "Sandbox reddedildi (dogrulama: " + dogrulama.HataKodu + ") [" +
                        islemKodu + "] " + satir.Anahtar + ".");

                    return J(new
                    {
                        basarili = false,
                        mesaj = dogrulama.HataMesaji
                    });
                }

                YazaAyarTanim tanim = dogrulama.Tanim ?? YazaKatalog.Bul(satir.Anahtar);
                string uygulanacakDeger = dogrulama.Gecerli && dogrulama.NormalizeDeger != null
                    ? dogrulama.NormalizeDeger
                    : satir.YeniDeger;
                string canliDeger = tanim != null ? tanim.Deger : satir.EskiDeger;

                // 2) Halihazirda baska bir test oturumu var mi?
                if (YazaSandboxDurum.Aktif)
                {
                    return J(new
                    {
                        basarili = false,
                        mesaj = Ui.Text("YazaServer.ATestSessionIsAlreadyActiveEndItBefore")
                    });
                }

                // 3) Test oturumunu baslat (SADECE RAM; DB'ye yazma YOK).
                YazaSandboxDurum.Baslat(islemKodu, satir.Anahtar, canliDeger,
                    uygulanacakDeger, YazaSabitler.SANDBOX_DAKIKA);

                if (!YazaSandboxDurum.Aktif)
                {
                    return J(new
                    {
                        basarili = false,
                        mesaj = Ui.Text("YazaServer.TheTestEnvironmentCouldNotBePreparedTryAgain")
                    });
                }

                // 4) Degisiklik ANINDA gorunsun: ayar cache'i dusurulur.
                Ortak.Ayarlar.CacheTemizle();

                // 5) Gecmis satirini 'SandboxAktif' yap. Kosullu UPDATE ayni zamanda
                //    es zamanlilik korumasidir: satir bu arada degistiyse geri alinir.
                int etkilenen;
                using (DersSecimDBEntities db = new DersSecimDBEntities())
                {
                    const string updSql =
                        "UPDATE dbo.YazaIslemGecmisi SET Durum = @p1 " +
                        "WHERE IslemKodu = @p0 AND Durum = @p2";

                    etkilenen = db.Database.ExecuteSqlCommand(updSql,
                        islemKodu, YazaSabitler.DURUM_SANDBOX, YazaSabitler.DURUM_ONERILDI);
                }

                if (etkilenen <= 0)
                {
                    YazaSandboxDurum.Durdur();
                    Ortak.Ayarlar.CacheTemizle();

                    return J(new
                    {
                        basarili = false,
                        mesaj = Ui.Text("YazaServer.AnotherOperationChangedThisProposal") +
                                Ui.Text("YazaServer.ReloadThePage")
                    });
                }

                if (Session != null)
                {
                    Session[YazaSabitler.SESSION_AKTIF_ISLEM] = islemKodu.ToString();
                }

                // 6) Denetim
                YazaDenetim.Yaz(KullaniciId(),
                    "Sandbox baslatildi [" + islemKodu + "] " + satir.Anahtar + ": '" +
                    (canliDeger ?? string.Empty) + "' -> '" + (uygulanacakDeger ?? string.Empty) +
                    "'. Sure: " + YazaSabitler.SANDBOX_DAKIKA +
                    " dk. Veritabanina YAZILMADI.");

                // 7) Yanit
                return J(new
                {
                    basarili = true,
                    sandboxUrl = "/yaza-sandbox",
                    kalanSaniye = YazaSandboxDurum.KalanSaniye,
                    anahtar = satir.Anahtar,
                    eskiDegerGosterim = Gosterim(tanim != null ? tanim.VeriTipi : null, canliDeger),
                    yeniDegerGosterim = Gosterim(tanim != null ? tanim.VeriTipi : null, uygulanacakDeger),
                    adimlar = new[]
                    {
                        Ui.Text("YazaServer.PreparingTestEnvironment"),
                        Ui.Text("YazaServer.LoadingTheNewValueIntoMemory"),
                        Ui.Text("YazaServer.TheRuleEngineWasReconfigured"),
                        Ui.Text("YazaServer.NoDatabaseWriteWasMade"),
                        Ui.Text("YazaServer.TheTestEnvironmentIsReady")
                    }
                });
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Agent.SandboxBaslat sirasinda beklenmeyen hata " +
                               "(islemKodu=" + islemKodu + ").", ex);

                // Yarim kalmis bir override birakma.
                try
                {
                    YazaSandboxDurum.Durdur();
                    Ortak.Ayarlar.CacheTemizle();
                }
                catch
                {
                    // yutulur
                }

                return J(new
                {
                    basarili = false,
                    mesaj = Ui.Text("YazaServer.AnUnexpectedErrorOccurredTryAgain")
                });
            }
        }

        /// <summary>
        /// Aktif test oturumunu sonlandirir: calisma-zamani override kalkar, sistem
        /// canli degerlere doner ve islem <c>Durum='Onerildi'</c> ile Kapi 1'e geri
        /// alinir. Veritabanindaki ayar degeri hicbir asamada degismemistir.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult SandboxDurdur(Guid islemKodu)
        {
            try
            {
                if (islemKodu == Guid.Empty)
                {
                    return J(new
                    {
                        basarili = false,
                        mesaj = Ui.Text("YazaServer.SelectTheTestSessionToEnd")
                    });
                }

                // Baskasinin test oturumunu kapatma: aktif oturum farkli bir isleme
                // aitse dokunulmaz.
                if (YazaSandboxDurum.Aktif && YazaSandboxDurum.AktifIslemKodu != islemKodu)
                {
                    return J(new
                    {
                        basarili = false,
                        mesaj = Ui.Text("YazaServer.AnotherTestSessionIsActive") +
                                Ui.Text("YazaServer.ThereIsNoTestToEndForThisProposal")
                    });
                }

                YazaSandboxDurum.Durdur();
                Ortak.Ayarlar.CacheTemizle();

                using (DersSecimDBEntities db = new DersSecimDBEntities())
                {
                    const string updSql =
                        "UPDATE dbo.YazaIslemGecmisi SET Durum = @p1 " +
                        "WHERE IslemKodu = @p0 AND Durum = @p2";

                    db.Database.ExecuteSqlCommand(updSql,
                        islemKodu, YazaSabitler.DURUM_ONERILDI, YazaSabitler.DURUM_SANDBOX);
                }

                YazaDenetim.Yaz(KullaniciId(),
                    "Sandbox sonlandirildi [" + islemKodu + "]. Durum -> Onerildi. " +
                    "Sistem canli degerlere dondu.");

                return J(new { basarili = true });
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Agent.SandboxDurdur sirasinda beklenmeyen hata " +
                               "(islemKodu=" + islemKodu + ").", ex);

                return J(new
                {
                    basarili = false,
                    mesaj = Ui.Text("YazaServer.AnUnexpectedErrorOccurredTryAgain")
                });
            }
        }

        /// <summary>
        /// Sandbox oturumu sirasinda ogrencinin test amacli olusturdugu, hala
        /// "Bekliyor" durumundaki ders secim kayitlarini siler. Onaylanmis/reddedilmis
        /// hicbir kayda dokunulmaz (bkz. <see cref="YazaSandboxTemizlik"/>).
        /// <para>
        /// Yalnizca sandbox su an aktifken YA DA son 1 saat icinde calismissa izin
        /// verilir; aksi halde nazik red doner.
        /// </para>
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult SandboxVeriTemizle()
        {
            try
            {
                DateTime? baslangic = YazaSandboxDurum.Aktif
                    ? YazaSandboxDurum.BaslangicZamani
                    : YazaSandboxDurum.SonBaslangicZamani;

                DateTime? sonAktivite = YazaSandboxDurum.SonAktiviteZamani;

                bool izinliMi = YazaSandboxDurum.Aktif ||
                    (sonAktivite.HasValue &&
                     (DateTime.Now - sonAktivite.Value) <= TimeSpan.FromHours(1));

                if (!izinliMi || !baslangic.HasValue)
                {
                    return J(new
                    {
                        basarili = false,
                        mesaj = Ui.Text("YazaServer.NoTestSessionIsAvailableForCleanup") +
                                Ui.Text("YazaServer.OnlyDataFromAnActiveSessionOrASession") +
                                Ui.Text("YazaServer.CanBeCleared")
                    });
                }

                int silinen = YazaSandboxTemizlik.Temizle(baslangic.Value);

                YazaDenetim.Yaz(KullaniciId(),
                    "Sandbox test verisi temizlendi. Baslangic=" +
                    baslangic.Value.ToString("yyyy-MM-dd HH:mm:ss") +
                    ", silinen kayit sayisi=" + silinen + ".");

                return J(new
                {
                    basarili = true,
                    silinenSayisi = silinen,
                    mesaj = silinen + Ui.Text("YazaServer.TestRecordsCleared")
                });
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Agent.SandboxVeriTemizle sirasinda beklenmeyen hata.", ex);
                return J(new
                {
                    basarili = false,
                    mesaj = Ui.Text("YazaServer.AnUnexpectedErrorOccurredTryAgain")
                });
            }
        }

        // -----------------------------------------------------------------
        // Kapi 3: Canli
        // -----------------------------------------------------------------

        /// <summary>
        /// Bir oneriyi GERCEK veritabanina uygular (Kapi 3).
        /// <para>
        /// Yalnizca <c>Onerildi</c> ya da <c>SandboxAktif</c> durumundaki islemler
        /// canliya alinabilir. Sandbox aciksa once kapatilir: artik RAM override'i
        /// degil, gercek deger gecerlidir.
        /// </para>
        /// <para>
        /// Asil yazma <see cref="YazaBridge.Yaz"/> icinde, transaction ile yapilir;
        /// donen <c>EskiDeger</c> <b>geri alma icin kritiktir</b> ve islem gecmisine
        /// yazilir. Degisiklik <see cref="YazaSabitler.OTOMATIK_GERI_ALMA_DK"/>
        /// dakika icinde onaylanmazsa geri alinabilir olarak isaretlenir.
        /// </para>
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult CanliyaAl(Guid islemKodu)
        {
            try
            {
                if (islemKodu == Guid.Empty)
                {
                    return J(new
                    {
                        basarili = false,
                        mesaj = Ui.Text("YazaServer.SelectTheChangeToPromoteToLive")
                    });
                }

                // 1) Islem satirini oku ve durumunu dogrula.
                IslemOzetSatir satir;
                using (DersSecimDBEntities db = new DersSecimDBEntities())
                {
                    const string secSql =
                        "SELECT TOP 1 Anahtar, EskiDeger, YeniDeger, Durum " +
                        "FROM dbo.YazaIslemGecmisi WHERE IslemKodu = @p0 ORDER BY IslemID DESC";
                    satir = db.Database.SqlQuery<IslemOzetSatir>(secSql, islemKodu).FirstOrDefault();
                }

                if (satir == null)
                {
                    return J(new
                    {
                        basarili = false,
                        mesaj = Ui.Text("YazaServer.ThisProposalIsNoLongerAvailableReloadThePage")
                    });
                }

                bool sandboxDurumu = string.Equals(satir.Durum, YazaSabitler.DURUM_SANDBOX,
                    StringComparison.OrdinalIgnoreCase);
                bool oneriDurumu = string.Equals(satir.Durum, YazaSabitler.DURUM_ONERILDI,
                    StringComparison.OrdinalIgnoreCase);

                if (!sandboxDurumu && !oneriDurumu)
                {
                    return J(new
                    {
                        basarili = false,
                        mesaj = Ui.Text("YazaServer.ThisProposalHasAlreadyBeenProcessed") + YazaUi.Status(satir.Durum) +
                                Ui.Text("YazaServer.ItCannotBePromotedToLiveAgain")
                    });
                }

                // 2) Sandbox aciksa kapat: canli degere geciyoruz.
                bool sandboxKapatildi = false;
                if (YazaSandboxDurum.Aktif && YazaSandboxDurum.AktifIslemKodu == islemKodu)
                {
                    YazaSandboxDurum.Durdur();
                    Ortak.Ayarlar.CacheTemizle();
                    sandboxKapatildi = true;
                }

                YazaAyarTanim tanim = YazaKatalog.Bul(satir.Anahtar);

                // 3) ASIL YAZMA. Katalog dogrulamasi ve transaction bunun icinde.
                YazaYazmaSonucu sonuc = YazaBridge.Yaz(satir.Anahtar, satir.YeniDeger);

                // 4) Basarisiz: islem reddedildi olarak kapatilir, DB degismedi.
                if (!sonuc.Basarili)
                {
                    using (DersSecimDBEntities db = new DersSecimDBEntities())
                    {
                        const string redSql =
                            "UPDATE dbo.YazaIslemGecmisi " +
                            "SET Durum = @p1, SonlandirmaTarihi = GETDATE() " +
                            "WHERE IslemKodu = @p0 AND Durum IN (@p2, @p3)";

                        db.Database.ExecuteSqlCommand(redSql,
                            islemKodu, YazaSabitler.DURUM_REDDEDILDI,
                            YazaSabitler.DURUM_ONERILDI, YazaSabitler.DURUM_SANDBOX);
                    }

                    YazaDenetim.Yaz(KullaniciId(),
                        "Canliya alma reddedildi [" + islemKodu + "] " + satir.Anahtar +
                        ": " + (sonuc.HataMesaji ?? string.Empty));

                    return J(new { basarili = false, mesaj = sonuc.HataMesaji });
                }

                // 5) Basarili: gecmis satirini guncelle. EskiDeger GERI ALMA ICIN
                //    KRITIKTIR; koseli UPDATE ayni zamanda es zamanlilik korumasidir.
                int etkilenen;
                using (DersSecimDBEntities db = new DersSecimDBEntities())
                {
                    const string updSql =
                        "UPDATE dbo.YazaIslemGecmisi " +
                        "SET EskiDeger = @p1, Durum = @p2, CanliyaAlmaTarihi = GETDATE(), " +
                        "    OtomatikGeriAlmaSonu = DATEADD(minute, @p3, GETDATE()) " +
                        "WHERE IslemKodu = @p0 AND Durum IN (@p4, @p5)";

                    etkilenen = db.Database.ExecuteSqlCommand(updSql,
                        islemKodu,
                        sonuc.EskiDeger ?? (object)DBNull.Value,
                        YazaSabitler.DURUM_CANLI,
                        YazaSabitler.OTOMATIK_GERI_ALMA_DK,
                        YazaSabitler.DURUM_ONERILDI,
                        YazaSabitler.DURUM_SANDBOX);
                }

                if (etkilenen <= 0)
                {
                    // Degisiklik DB'ye islendi ama gecmis satiri guncellenemedi:
                    // geri alma yigini bu kaydi goremeyecegi icin acikca uyarilir.
                    LogHelper.Hata("[YAZA] Canliya alma yazildi fakat islem gecmisi " +
                                   "guncellenemedi. Geri alma bu kayit icin calismayabilir. " +
                                   "IslemKodu=" + islemKodu + ", anahtar=" + satir.Anahtar +
                                   ", eskiDeger='" + (sonuc.EskiDeger ?? string.Empty) + "'.");
                }

                // 6) Denetim: eski/yeni deger dolu; ana sistemin log ekraninda gorunur.
                string hedefTablo = tanim != null && !string.IsNullOrWhiteSpace(tanim.HedefTablo)
                    ? tanim.HedefTablo.Trim()
                    : "YazaAyar";
                string baslik = tanim != null && !string.IsNullOrWhiteSpace(tanim.Baslik)
                    ? tanim.Baslik.Trim()
                    : satir.Anahtar;

                YazaDenetim.YazDetayli(KullaniciId(), IslemTipi.Guncelle, hedefTablo,
                    baslik + " canliya alindi.",
                    sonuc.EskiDeger,
                    sonuc.YeniDeger);

                // 7) Yanit
                string veriTipi = tanim != null ? tanim.VeriTipi : null;
                string hedefKolon = tanim != null && !string.IsNullOrWhiteSpace(tanim.HedefKolon)
                    ? tanim.HedefKolon.Trim()
                    : "Deger";

                List<string> adimlar = new List<string>();
                if (sandboxKapatildi)
                {
                    adimlar.Add(Ui.Text("YazaServer.EndingTheTestEnvironment"));
                }
                adimlar.Add(Ui.Text("YazaServer.StartingADatabaseTransaction"));
                adimlar.Add(Ui.Text("YazaServer.PreviousValueSaved") +
                            Gosterim(veriTipi, sonuc.EskiDeger));
                adimlar.Add("UPDATE " + hedefTablo + " SET " + hedefKolon + " = '" +
                            (sonuc.YeniDeger ?? string.Empty) + "' - " +
                            sonuc.EtkilenenSatir + Ui.Text("YazaServer.RowsAffected"));
                adimlar.Add(Ui.Text("YazaServer.TransactionCommitted"));
                adimlar.Add(Ui.Text("YazaServer.CacheClearedTheChangeIsNowActive"));
                adimlar.Add(Ui.Text("YazaServer.AuditRecordCreated"));

                return J(new
                {
                    basarili = true,
                    eskiDeger = sonuc.EskiDeger,
                    yeniDeger = sonuc.YeniDeger,
                    eskiDegerGosterim = Gosterim(veriTipi, sonuc.EskiDeger),
                    yeniDegerGosterim = Gosterim(veriTipi, sonuc.YeniDeger),
                    otomatikGeriAlmaSaniye = YazaSabitler.OTOMATIK_GERI_ALMA_DK * 60,
                    adimlar = adimlar
                });
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Agent.CanliyaAl sirasinda beklenmeyen hata " +
                               "(islemKodu=" + islemKodu + ").", ex);

                return J(new
                {
                    basarili = false,
                    mesaj = Ui.Text("YazaServer.AnUnexpectedErrorOccurredTryAgain")
                });


            }
        }

        /// <summary>
        /// Canliya alinmis bir degisikligi geri alir (kullanici istegiyle).
        /// Asil is <see cref="YazaRollback.GeriAl"/> icinde yapilir.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult GeriAl(Guid islemKodu)
        {
            try
            {
                YazaYazmaSonucu sonuc =
                    YazaRollback.GeriAl(islemKodu, YazaRollback.SEBEP_KULLANICI);

                if (!sonuc.Basarili)
                {
                    return J(new { basarili = false, mesaj = sonuc.HataMesaji });
                }

                YazaAyarTanim tanim = null;
                try
                {
                    tanim = YazaKatalog.Bul(AnahtarBul(islemKodu));
                }
                catch
                {
                    // gosterim kozmetiktir; basarisizsa ham deger doner
                }

                string veriTipi = tanim != null ? tanim.VeriTipi : null;

                return J(new
                {
                    basarili = true,
                    eskiDeger = sonuc.EskiDeger,
                    yeniDeger = sonuc.YeniDeger,
                    eskiDegerGosterim = Gosterim(veriTipi, sonuc.EskiDeger),
                    yeniDegerGosterim = Gosterim(veriTipi, sonuc.YeniDeger),
                    mesaj = Ui.Text("YazaServer.TheChangeWasRolledBackAndThePreviousValue")
                });
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Agent.GeriAl sirasinda beklenmeyen hata " +
                               "(islemKodu=" + islemKodu + ").", ex);

                return J(new
                {
                    basarili = false,
                    mesaj = Ui.Text("YazaServer.AnUnexpectedErrorOccurredTryAgain")
                });
            }
        }

        /// <summary>
        /// Kapi 3 onayi: canliya alinmis degisikligi KALICI yapar. Otomatik geri
        /// alma penceresi kapatilir (<c>OtomatikGeriAlmaSonu = NULL</c>) ve islem
        /// sonlandirilir. Bu noktadan sonra degisiklik geri alinamaz.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Onayla(Guid islemKodu)
        {
            try
            {
                if (islemKodu == Guid.Empty)
                {
                    return J(new
                    {
                        basarili = false,
                        mesaj = Ui.Text("YazaServer.SelectTheChangeToConfirm")
                    });
                }

                IslemOzetSatir satir;
                int etkilenen;
                using (DersSecimDBEntities db = new DersSecimDBEntities())
                {
                    const string secSql =
                        "SELECT TOP 1 Anahtar, EskiDeger, YeniDeger, Durum " +
                        "FROM dbo.YazaIslemGecmisi WHERE IslemKodu = @p0 ORDER BY IslemID DESC";
                    satir = db.Database.SqlQuery<IslemOzetSatir>(secSql, islemKodu).FirstOrDefault();

                    if (satir == null)
                    {
                        return J(new
                        {
                            basarili = false,
                            mesaj = Ui.Text("YazaServer.ThisOperationIsNoLongerAvailableReloadThePage")
                        });
                    }

                    if (!string.Equals(satir.Durum, YazaSabitler.DURUM_CANLI,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        return J(new
                        {
                            basarili = false,
                            mesaj = Ui.Text("YazaServer.OnlyALiveChangeCanBeConfirmed") +
                                    Ui.Text("YazaServer.CurrentStatus") + YazaUi.Status(satir.Durum) + "."
                        });
                    }

                    const string updSql =
                        "UPDATE dbo.YazaIslemGecmisi " +
                        "SET Durum = @p1, OtomatikGeriAlmaSonu = NULL, " +
                        "    SonlandirmaTarihi = GETDATE() " +
                        "WHERE IslemKodu = @p0 AND Durum = @p2";

                    etkilenen = db.Database.ExecuteSqlCommand(updSql,
                        islemKodu, YazaSabitler.DURUM_ONAYLANDI, YazaSabitler.DURUM_CANLI);
                }

                if (etkilenen <= 0)
                {
                    return J(new
                    {
                        basarili = false,
                        mesaj = Ui.Text("YazaServer.AnotherOperationChangedThisRecord") +
                                Ui.Text("YazaServer.ReloadThePage")
                    });
                }

                if (Session != null &&
                    string.Equals(Session[YazaSabitler.SESSION_AKTIF_ISLEM] as string,
                        islemKodu.ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    Session.Remove(YazaSabitler.SESSION_AKTIF_ISLEM);
                }

                YazaAyarTanim tanim = YazaKatalog.Bul(satir.Anahtar);
                string hedefTablo = tanim != null && !string.IsNullOrWhiteSpace(tanim.HedefTablo)
                    ? tanim.HedefTablo.Trim()
                    : "YazaAyar";
                string baslik = tanim != null && !string.IsNullOrWhiteSpace(tanim.Baslik)
                    ? tanim.Baslik.Trim()
                    : satir.Anahtar;

                YazaDenetim.YazDetayli(KullaniciId(), IslemTipi.Guncelle, hedefTablo,
                    baslik + " degisikligi kalici olarak onaylandi. " +
                    "Otomatik geri alma penceresi kapatildi.",
                    satir.EskiDeger,
                    satir.YeniDeger);

                return J(new
                {
                    basarili = true,
                    mesaj = Ui.Text("YazaServer.TheChangeWasConfirmedPermanently")
                });
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Agent.Onayla sirasinda beklenmeyen hata " +
                               "(islemKodu=" + islemKodu + ").", ex);

                return J(new
                {
                    basarili = false,
                    mesaj = Ui.Text("YazaServer.AnUnexpectedErrorOccurredTryAgain")
                });
            }
        }

        /// <summary>
        /// Sag panel icin guncel sistem durumu: katalog degerleri, sandbox ozeti,
        /// aktif islem ozeti. 10 saniyede bir cagrilir.
        /// <para>
        /// Sandbox bilgisi Session'dan DEGIL, uygulama seviyesindeki
        /// <see cref="YazaSandboxDurum"/>'dan okunur.
        /// </para>
        /// </summary>
        [HttpGet]
        public JsonResult Durum()
        {
            try
            {
                // Konsol acikken otomatik geri alma, 30 sn'lik zamanlayicidan
                // BAGIMSIZ olarak GARANTI calissin: bu endpoint 10 sn'de bir cagrilir.
                YazaOtomatikGeriAlma.Tara();

                object sandboxOzeti = YazaSandboxDurum.DurumOzeti();
                bool sandbox = YazaSandboxDurum.Aktif;

                var ayarlar = YazaKatalog.Tumu()
                    .Where(t => t != null)
                    .Select(t => new
                    {
                        anahtar = t.Anahtar,
                        baslik = YazaUi.Setting(t.Anahtar, t.Baslik),
                        deger = t.Deger,
                        gosterim = Gosterim(t.VeriTipi, t.Deger),
                        sandboxGosterim = SandboxGosterim(t),
                        aralik = AralikMetni(t),
                        riskEtiketi = YazaUi.Risk(t.RiskSeviyesi),
                        riskRengi = t.RiskRengi
                    })
                    .ToList();

                object aktifIslem = null;
                string kod = Session != null
                    ? Session[YazaSabitler.SESSION_AKTIF_ISLEM] as string
                    : null;

                // Session bir islem kodu tasimiyorsa (sayfa yenilendi / baska sekme /
                // oturum dustu): gecmiste henuz sonlanmamis en son islemi bul.
                // Oturum kurtarma (yaza.js -> oturumGeriYukle) bu veriyi kullanir.
                if (string.IsNullOrWhiteSpace(kod))
                {
                    kod = DevamEdenIslemKodu();
                }

                if (!string.IsNullOrWhiteSpace(kod))
                {
                    aktifIslem = AktifIslemOzeti(kod);
                }

                return J(new
                {
                    tip = "durum",
                    sandboxAktif = sandbox,
                    sandbox = sandboxOzeti,
                    otomatikGeriAlma = YazaOtomatikGeriAlma.DurumOzeti(),
                    aktifIslem = aktifIslem,
                    sonIslemler = SonIslemler(),
                    ayarlar = ayarlar
                });
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Agent.Durum sirasinda beklenmeyen hata.", ex);
                return J(new { tip = "hata", mesaj = Ui.Text("YazaServer.CouldNotLoadStatus") });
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
                Baslik = YazaUi.Setting(tanim.Anahtar, tanim.Baslik),
                EskiDeger = tanim.Deger,
                YeniDeger = dogrulama.NormalizeDeger,
                EskiDegerGosterim = Gosterim(tanim.VeriTipi, tanim.Deger),
                YeniDegerGosterim = Gosterim(tanim.VeriTipi, dogrulama.NormalizeDeger),
                RiskSeviyesi = tanim.RiskSeviyesi,
                RiskEtiketi = YazaUi.Risk(tanim.RiskSeviyesi),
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

        /// <summary>
        /// Session bir islem kodu tasimiyorsa, <c>YazaIslemGecmisi</c>'nde henuz
        /// sonlanmamis (<c>Onerildi</c> / <c>SandboxAktif</c> / <c>Canli</c>) en son
        /// islemin kodunu dondurur; yoksa null. Oturum kurtarma icindir.
        /// </summary>
        private static string DevamEdenIslemKodu()
        {
            try
            {
                const string sql =
                    "SELECT TOP 1 IslemKodu FROM dbo.YazaIslemGecmisi " +
                    "WHERE Durum IN (@p0, @p1, @p2) ORDER BY IslemID DESC";

                using (DersSecimDBEntities db = new DersSecimDBEntities())
                {
                    List<Guid> liste = db.Database.SqlQuery<Guid>(sql,
                        YazaSabitler.DURUM_ONERILDI,
                        YazaSabitler.DURUM_SANDBOX,
                        YazaSabitler.DURUM_CANLI).ToList();

                    return liste.Count > 0 ? liste[0].ToString() : null;
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Devam eden islem kodu okunamadi.", ex);
                return null;
            }
        }

        /// <summary>
        /// Aktif islemin ozetini <c>YazaIslemGecmisi</c>'nden okur ve eksik alanlari
        /// katalogdan / <c>AksiyonJson</c>'dan yeniden insa eder. Oturum kurtarma
        /// (yaza.js -> <c>oturumGeriYukle</c>) tum kart tiplerini bu veriyle yeniden cizer.
        /// <para>Hata halinde null; asla exception sizdirmaz.</para>
        /// </summary>
        private object AktifIslemOzeti(string islemKodu)
        {
            try
            {
                Guid g;
                if (!Guid.TryParse(islemKodu, out g))
                {
                    return null;
                }

                DevamSatir satir;
                using (DersSecimDBEntities db = new DersSecimDBEntities())
                {
                    const string sql =
                        "SELECT TOP 1 IslemKodu, Anahtar, EskiDeger, YeniDeger, Durum, " +
                        "  DogalDilIstek, AksiyonJson, OtomatikGeriAlmaSonu " +
                        "FROM dbo.YazaIslemGecmisi WHERE IslemKodu = @p0 ORDER BY IslemID DESC";

                    satir = db.Database.SqlQuery<DevamSatir>(sql, g).FirstOrDefault();
                }

                if (satir == null)
                {
                    return null;
                }

                // Katalogdan yeniden insa: baslik, tip, risk, etki alani, aralik.
                YazaAyarTanim tanim = null;
                try
                {
                    tanim = YazaKatalog.Bul(satir.Anahtar);
                }
                catch
                {
                    // katalog kozmetiktir; asagida null-guvenli devam edilir
                }

                string veriTipi = tanim != null ? tanim.VeriTipi : null;

                List<string> dosyalar = new List<string>();
                List<string> ekranlar = new List<string>();
                if (tanim != null)
                {
                    EtkiBol(tanim.EtkiAlani, out dosyalar, out ekranlar);
                }

                // AksiyonJson -> KullaniciOzeti / TeknikOzet / Kaynak.
                string kullaniciOzeti = null;
                string teknikOzet = null;
                string kaynak = null;
                if (!string.IsNullOrWhiteSpace(satir.AksiyonJson))
                {
                    try
                    {
                        YazaAksiyon a = JsonConvert.DeserializeObject<YazaAksiyon>(satir.AksiyonJson);
                        if (a != null)
                        {
                            kullaniciOzeti = a.KullaniciOzeti;
                            teknikOzet = a.TeknikOzet;
                            kaynak = a.Kaynak;
                        }
                    }
                    catch
                    {
                        // bozuk JSON kurtarmayi engellememeli
                    }
                }

                // Duruma ozel kalan sureler.
                int sandboxKalanSaniye = 0;
                if (string.Equals(satir.Durum, YazaSabitler.DURUM_SANDBOX, StringComparison.OrdinalIgnoreCase)
                    && YazaSandboxDurum.Aktif
                    && YazaSandboxDurum.AktifIslemKodu == satir.IslemKodu)
                {
                    sandboxKalanSaniye = YazaSandboxDurum.KalanSaniye;
                }

                int otomatikGeriAlmaKalanSaniye = 0;
                if (string.Equals(satir.Durum, YazaSabitler.DURUM_CANLI, StringComparison.OrdinalIgnoreCase)
                    && satir.OtomatikGeriAlmaSonu.HasValue)
                {
                    double kalan = (satir.OtomatikGeriAlmaSonu.Value - DateTime.Now).TotalSeconds;
                    otomatikGeriAlmaKalanSaniye = kalan <= 0 ? 0 : (int)Math.Floor(kalan);
                }

                return new
                {
                    islemKodu = satir.IslemKodu.ToString(),
                    durum = satir.Durum,
                    anahtar = satir.Anahtar,
                    baslik = YazaUi.Setting(satir.Anahtar, tanim?.Baslik),
                    veriTipi = veriTipi,
                    eskiDeger = satir.EskiDeger,
                    yeniDeger = satir.YeniDeger,
                    eskiDegerGosterim = Gosterim(veriTipi, satir.EskiDeger),
                    yeniDegerGosterim = Gosterim(veriTipi, satir.YeniDeger),
                    dogalDilIstek = satir.DogalDilIstek,
                    kullaniciOzeti = kullaniciOzeti,
                    teknikOzet = teknikOzet,
                    kaynak = kaynak,
                    riskSeviyesi = tanim != null ? (int)tanim.RiskSeviyesi : 0,
                    riskEtiketi = tanim != null ? YazaUi.Risk(tanim.RiskSeviyesi) : null,
                    riskRengi = tanim != null ? tanim.RiskRengi : "secondary",
                    izinVerilenAralik = tanim != null ? AralikMetni(tanim) : null,
                    etkilenenEkranlar = ekranlar,
                    etkilenenDosyalar = dosyalar,
                    sandboxKalanSaniye = sandboxKalanSaniye,
                    otomatikGeriAlmaKalanSaniye = otomatikGeriAlmaKalanSaniye
                };
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Aktif islem ozeti alinamadi (kod=" + islemKodu + ").", ex);
                return null;
            }
        }

        /// <summary>Oturum kurtarma icin genis islem satiri (ham SQL doldurur).</summary>
        private class DevamSatir
        {
            public Guid IslemKodu { get; set; }
            public string Anahtar { get; set; }
            public string EskiDeger { get; set; }
            public string YeniDeger { get; set; }
            public string Durum { get; set; }
            public string DogalDilIstek { get; set; }
            public string AksiyonJson { get; set; }
            public DateTime? OtomatikGeriAlmaSonu { get; set; }
        }

        /// <summary>
        /// Bir islem kodunun ait oldugu katalog anahtarini dondurur; bulunamazsa null.
        /// Yalnizca gosterim bicimlendirmesi icin kullanilir, hata halinde null doner.
        /// </summary>
        private static string AnahtarBul(Guid islemKodu)
        {
            try
            {
                const string sql =
                    "SELECT TOP 1 Anahtar FROM dbo.YazaIslemGecmisi " +
                    "WHERE IslemKodu = @p0 ORDER BY IslemID DESC";

                using (DersSecimDBEntities db = new DersSecimDBEntities())
                {
                    return db.Database.SqlQuery<string>(sql, islemKodu).FirstOrDefault();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Islem anahtari okunamadi (islemKodu=" +
                               islemKodu + ").", ex);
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
                    ekranlar.Add(Ui.Code("Yaza.Impact.", s, s));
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
                    return Ui.Text("Yaza.EnabledValue");
                }
                if (v.Equals("false", StringComparison.OrdinalIgnoreCase) || v == "0")
                {
                    return Ui.Text("Yaza.DisabledValue");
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

        /// <summary>
        /// Sag panelin en altindaki "SON ISLEMLER" blogu icin son 3 YAZA islemini
        /// kompakt ozetler. Hata halinde BOS liste (asla exception sizdirmaz).
        /// </summary>
        private static List<object> SonIslemler()
        {
            List<object> liste = new List<object>();

            try
            {
                foreach (YazaIslemOzeti k in YazaRollback.Gecmis(3))
                {
                    if (k == null)
                    {
                        continue;
                    }

                    string veriTipi = null;
                    try
                    {
                        YazaAyarTanim t = YazaKatalog.Bul(k.Anahtar);
                        veriTipi = t != null ? t.VeriTipi : null;
                    }
                    catch
                    {
                        // katalog kozmetiktir
                    }

                    string baslik = YazaUi.Setting(k.Anahtar, k.Baslik);
                    string eski = Gosterim(veriTipi, k.EskiDeger);
                    string yeni = Gosterim(veriTipi, k.YeniDeger);

                    string ozet = baslik;
                    if (!string.IsNullOrWhiteSpace(eski) || !string.IsNullOrWhiteSpace(yeni))
                    {
                        ozet = baslik + " " + eski + "→" + yeni;
                    }

                    liste.Add(new
                    {
                        saat = k.OlusturmaTarihi.ToString("HH:mm"),
                        ozet = ozet,
                        durum = YazaUi.Status(k.Durum),
                        durumRengi = DurumRengi(k.Durum)
                    });
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Son islemler ozeti alinamadi.", ex);
            }

            return liste;
        }


        /// <summary>Durum kodu -&gt; yaza.css rozet renk sinifi.</summary>
        private static string DurumRengi(string durum)
        {
            switch ((durum ?? string.Empty).Trim())
            {
                case "SandboxAktif": return "warning";
                case "Canli": return "info";
                case "Onaylandi": return "success";
                case "OtomatikGeriAlindi": return "orange";
                case "Reddedildi": return "danger";
                default: return "secondary";
            }
        }

        /// <summary>
        /// Bir katalog satirinin test ortamindaki gorunen degeri. Aktif bir sandbox
        /// bu anahtari override etmiyorsa null doner (sag panelde satir gosterilmez).
        /// </summary>
        private static string SandboxGosterim(YazaAyarTanim tanim)
        {
            if (tanim == null)
            {
                return null;
            }

            string sandboxDeger = YazaSandboxDurum.Coz(tanim.Anahtar);
            return sandboxDeger == null ? null : Gosterim(tanim.VeriTipi, sandboxDeger);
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
                        basliklar.Add("- " + YazaUi.Setting(t.Anahtar, t.Baslik.Trim()));
                    }
                }
            }
            catch
            {
                // katalog okunamadi; asagida bos listeyle devam
            }

            string liste = basliklar.Count > 0
                ? string.Join("\n", basliklar)
                : Ui.Text("YazaServer.SettingsListUnavailable");

            return Ui.Text("YazaServer.IDidnTUnderstandThatRequestSettingsICan") + liste;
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
