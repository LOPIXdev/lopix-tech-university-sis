using OBSbbs.Yeda.Core;
using OBSbbs.Yeda.Filters;
using OBSbbs.Yeda.Models;
using OBSbbs.Yeda.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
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

        /// <summary>Kullanicinin sorusunu kabul etmeden once uygulanan sinirlar.</summary>
        private const int SoruMaksimumUzunluk = 1000;

        /// <summary>Ardisik AI cagrilari arasindaki en az bosluk.</summary>
        private static readonly TimeSpan HizSinirAraligi = TimeSpan.FromSeconds(2);

        /// <summary>Son kabul edilen AI cagrisinin zamanini tutan Session anahtari.</summary>
        private const string SonIstekZamaniAnahtari = "YEDA_SOR_SON_ISTEK";

        /// <summary>
        /// Sohbet motoru uc noktasi. Kullanicinin sorusunu cift kanalli gozlem
        /// baglamiyla birlikte AI saglayicisina iletir.
        /// <para>
        /// SALT OKUMA: burada uretilen AiCevap, AiLogDispatcher'a YAZILMAZ.
        /// AiLogDispatcher yalnizca ana cekirdegin backend olaylarini tutar;
        /// YEDA'nin kendi AI cevaplari onun bir parcasi degildir.
        /// </para>
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> Sor(string soru)
        {
            if (string.IsNullOrWhiteSpace(soru) || soru.Length > SoruMaksimumUzunluk)
            {
                return Json(new { basarili = false, mesaj = Ui.Text("Yeda.QuestionLength") });
            }

            if (HizSinirindaMi())
            {
                return Json(new { basarili = false, mesaj = Ui.Text("Yeda.AiBusy") });
            }

            SonIstekZamaniniGuncelle();

            AiCevap cevap = await YedaAiService.SorAsync(soru);

            return Json(new
            {
                basarili = cevap.Basarili,
                mesaj = cevap.Basarili ? cevap.Metin : cevap.HataMesaji,
                hataTipi = cevap.HataTipi,
                sureMs = cevap.SureMs,
                kaynaklar = cevap.Kaynaklar
            });
        }

        /// <summary>
        /// Basit hiz siniri: Session'daki son kabul edilen istek zamanindan bu yana
        /// <see cref="HizSinirAraligi"/>'ndan az sure gecmisse true doner.
        /// Session yoksa (arka plan/beklenmedik baglam) sinir UYGULANMAZ.
        /// GEREKCE: kullanici Enter'a ust uste basarsa API kotasi bosa gitmesin.
        /// </summary>
        private bool HizSinirindaMi()
        {
            if (Session == null)
            {
                return false;
            }

            object ham = Session[SonIstekZamaniAnahtari];
            if (!(ham is DateTime))
            {
                return false;
            }

            return (DateTime.UtcNow - (DateTime)ham) < HizSinirAraligi;
        }

        private void SonIstekZamaniniGuncelle()
        {
            if (Session != null)
            {
                Session[SonIstekZamaniAnahtari] = DateTime.UtcNow;
            }
        }



        // ---------------------------------------------------------------------
        // Seans notu akisi
        // ---------------------------------------------------------------------

        /// <summary>Istemciden kabul edilen en uzun sohbet gecmisi.</summary>
        private const int GecmisMaksimumUzunluk = 50000;

        /// <summary>Iki not istegi arasindaki en az bosluk.</summary>
        private static readonly TimeSpan NotHizSinirAraligi = TimeSpan.FromSeconds(30);

        /// <summary>Son kabul edilen not istegi zamanini tutan Session anahtari.</summary>
        private const string SonNotZamaniAnahtari = "YEDA_NOT_SON_ISTEK";

        /// <summary>
        /// Seans notu uc noktasi. Modelden notu uretir, Notion yazimini ARKA
        /// PLANDA baslatir ve Notion'u BEKLEMEDEN hemen doner.
        /// <para>
        /// Sohbet panelinde yalnizca <c>Aciklama</c> satirlari gosterilir;
        /// teknik detay ve kaynak referansi sadece Notion'a gider — bu yuzden
        /// yanitta da sadece aciklamalar tasinir.
        /// </para>
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> Ozetle(string gecmis)
        {
            if (NotHizSinirindaMi())
            {
                return Json(new { basarili = false, mesaj = Ui.Text("Yeda.NoteRateLimit") });
            }

            SonNotZamaniniGuncelle();

            NotVerisi not = await SeansOzetServisi.NotUretAsync(GecmisiSatirlaraBol(gecmis));

            if (not == null)
            {
                return Json(new { basarili = false, mesaj = Ui.Text("Yeda.NoteFailed") });
            }

            // Notion yazimi baslamadan ONCE onceki sonucu sil; aksi halde
            // istemci ilk yoklamada eski sonucu gorup bitti sanar.
            string anahtar = NotionDurumAnahtari();
            NotionDurumDeposu.Temizle(anahtar);

            bool kuyrukta = false;

            if (YedaAyar.NotionAktif)
            {
                // DIKKAT: geri bildirim ARKA PLANDA calisir; icinde Session'a
                // veya HttpContext'e dokunulmaz (bkz. NotionDurumDeposu).
                SeansOzetServisi.NotionaYazFireAndForget(
                    not,
                    sonuc => NotionDurumDeposu.Yaz(anahtar, sonuc));

                kuyrukta = true;
            }

            return Json(new
            {
                basarili = true,
                baslik = not.Baslik,
                islemler = AciklamalariAl(not),
                notionKuyrukta = kuyrukta,
                mesaj = kuyrukta ? Ui.Text("Yeda.NotePending") : Ui.Text("Yeda.NoteReady")
            });
        }

        /// <summary>
        /// Arka plandaki Notion yaziminin son durumu.
        /// Henuz sonuc yoksa <c>tamamlandi = false</c> doner (yazim suruyor).
        /// </summary>
        [HttpGet]
        public JsonResult NotionDurum()
        {
            NotionSonuc sonuc = NotionDurumDeposu.Oku(NotionDurumAnahtari());

            if (sonuc == null)
            {
                return JsonOku(new { tamamlandi = false, basarili = false, mesaj = (string)null });
            }

            return JsonOku(new
            {
                tamamlandi = true,
                basarili = sonuc.Basarili,
                mesaj = sonuc.Basarili
                    ? Ui.Text("YedaScript.SavedToNotion")
                    : Ui.Text("Yeda.NotionFailed")
            });
        }

        /// <summary>
        /// Notion durum deposunun seans anahtari. Once YEDA seans kimligi,
        /// yoksa ASP.NET oturum kimligi kullanilir.
        /// </summary>
        private string NotionDurumAnahtari()
        {
            string id = YedaSeans.MevcutId();

            if (!string.IsNullOrEmpty(id))
            {
                return id;
            }

            return Session != null ? Session.SessionID : null;
        }

        /// <summary>
        /// Istemciden gelen \n ayrilmis gecmisi satirlara boler.
        /// <see cref="GecmisMaksimumUzunluk"/> asilirsa BASTAN kirpilir:
        /// sohbetin SON kismi en guncel ve en degerli olandir.
        /// </summary>
        private static List<string> GecmisiSatirlaraBol(string gecmis)
        {
            var satirlar = new List<string>();

            if (string.IsNullOrWhiteSpace(gecmis))
            {
                return satirlar;
            }

            string metin = gecmis;

            if (metin.Length > GecmisMaksimumUzunluk)
            {
                metin = metin.Substring(metin.Length - GecmisMaksimumUzunluk);
            }

            string[] parcalar = metin.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

            for (int i = 0; i < parcalar.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(parcalar[i]))
                {
                    satirlar.Add(parcalar[i].Trim());
                }
            }

            return satirlar;
        }

        /// <summary>
        /// Nottaki islemleri sohbet panelinde gosterilecek sade aciklama
        /// listesine indirger. Teknik detay ve kaynak DISARI VERILMEZ.
        /// </summary>
        private static List<string> AciklamalariAl(NotVerisi not)
        {
            var liste = new List<string>();

            if (not == null || not.Islemler == null)
            {
                return liste;
            }

            for (int i = 0; i < not.Islemler.Count; i++)
            {
                IslemMaddesi islem = not.Islemler[i];

                if (islem != null && !string.IsNullOrWhiteSpace(islem.Aciklama))
                {
                    liste.Add(islem.Aciklama);
                }
            }

            return liste;
        }

        /// <summary>
        /// Not istekleri icin hiz siniri. Session yoksa sinir UYGULANMAZ.
        /// GEREKCE: her not bir AI cagrisi + bir Notion yazimidir; ust uste
        /// tetiklenmesi hem kotayi hem Notion sayfasini kirletir.
        /// </summary>
        private bool NotHizSinirindaMi()
        {
            if (Session == null)
            {
                return false;
            }

            object ham = Session[SonNotZamaniAnahtari];
            if (!(ham is DateTime))
            {
                return false;
            }

            return (DateTime.UtcNow - (DateTime)ham) < NotHizSinirAraligi;
        }

        private void SonNotZamaniniGuncelle()
        {
            if (Session != null)
            {
                Session[SonNotZamaniAnahtari] = DateTime.UtcNow;
            }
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
        /// <para>
        /// GUVENLIK: bu action zaten sinif seviyesindeki <see cref="YedaKapiAttribute"/>
        /// ile korunur — modul kapaliyken (<see cref="YedaAyar.Aktif"/> false) 404,
        /// kapi kapaliyken 401/yonlendirme doner; buraya asla dogrudan ulasilamaz.
        /// </para>
        /// <para>
        /// DONMEYENLER: API anahtarinin, Notion token'inin ve Notion sayfa
        /// ID'sinin KENDISI hicbir kosulda dondurulmez; yalnizca "ayarlandi"
        /// bilgisi (true/false) verilir. Sunucu yolu, makine adi, .NET surumu
        /// gibi ortam bilgisi de KASITLI OLARAK yoktur.
        /// </para>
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
                apiKey = new { ayarlandi = !string.IsNullOrWhiteSpace(YedaAyar.ApiKey) },
                notion = new
                {
                    tokenAyarlandi = !string.IsNullOrWhiteSpace(YedaAyar.NotionToken),
                    sayfaAyarlandi = !string.IsNullOrWhiteSpace(YedaAyar.NotionSayfaId)
                }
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
