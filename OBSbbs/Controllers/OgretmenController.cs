using OBSbbs.Filters;
using OBSbbs.Helpers;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;
using OBSbbs.Services;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;

namespace OBSbbs.Controllers
{
    [RolYetki(RolTipi.OgretimGorevlisi)]
    public class OgretmenController : BaseController
    {
        private readonly OgretmenServisi _ogretmenServisi = new OgretmenServisi();
        private readonly OnayServisi _onayServisi = new OnayServisi();
        private readonly TranskriptServisi _transkriptServisi = new TranskriptServisi();
        private readonly GnoServisi _gnoServisi = new GnoServisi();
        private readonly DersGecmisiServisi _dersGecmisiServisi = new DersGecmisiServisi();
        private readonly MezuniyetServisi _mezuniyetServisi = new MezuniyetServisi();
        private readonly DersProgramiServisi _dersProgramiServisi = new DersProgramiServisi();
        private readonly DonemServisi _donemServisi = new DonemServisi();

        // 6.1.1 & 6.1.3: Danışman Dashboard ve Liste A (Dersimi Seçenler)
        [HttpGet]
        public ActionResult Index()
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int ogretmenId = SessionHelper.OgretmenID;

            var dashboardSonuc = _ogretmenServisi.GetirDashboard(kullaniciId);
            var listeASonuc = _ogretmenServisi.GetirDersimiSecenler(kullaniciId);

            if (!dashboardSonuc.Basarili)
            {
                TempData["Hata"] = dashboardSonuc.Mesaj;
                return View(new OgretmenDashboardViewModel());
            }

            var model = dashboardSonuc.Veri;

            // FXF — Ana dashboard: kimlik + ders yükü + haftalık program + danışan detay.
            // GetirDetay zaten zengin (task 3'te yeniden yazıldı); salt-okunur, ana akışa dokunmaz.
            var detaySonuc = _ogretmenServisi.GetirDetay(ogretmenId);
            if (detaySonuc.Basarili && detaySonuc.Veri != null)
            {
                var d = detaySonuc.Veri;
                model.UnvanAdSoyad = d.UnvanAdSoyad;
                model.BolumAd = d.BolumAd;
                model.FakulteAd = d.FakulteAd;
                model.SicilNo = d.SicilNo;
                if (string.IsNullOrWhiteSpace(model.AktifDonemAd)) { model.AktifDonemAd = d.AktifDonemAd; }
                model.AktifDersSayisi = d.AktifDersSayisi;
                model.ToplamUlasilanOgrenci = d.ToplamUlasilanOgrenci;
                model.ToplamOnayliSecim = d.ToplamOnayliSecim;
                model.MuhurlenmisNotSayisi = d.MuhurlenmisNotSayisi;
                model.VerdigiDersler = d.VerdigiDersler ?? new List<OgretmenDersViewModel>();
                model.DanisanOgrenciler = d.DanisanOgrenciler ?? new List<OgretmenDanisanOgrenciViewModel>();

                var aktifDersler = model.VerdigiDersler.Where(x => x.AktifMi).ToList();
                model.HaftalikKredi = aktifDersler.Sum(x => x.Kredi);
                model.ToplamKontenjan = aktifDersler.Sum(x => x.Kontenjan);
                model.DoluKontenjanToplam = aktifDersler.Sum(x => x.DoluKontenjan);

                model.HaftalikDersGunleri = (d.HaftalikProgram ?? new List<OgretmenProgramSlotViewModel>())
                    .Select(p => (int)p.Gun)
                    .Distinct()
                    .OrderBy(g => g)
                    .ToList();
            }

            ViewBag.ListeA = listeASonuc.Veri;
            return View(model);
        }

        // 6.2: Danışan Listesi Ekranı (Liste B)
        [HttpGet]
        public ActionResult Danisanlarim()
        {
            int kullaniciId = SessionHelper.KullaniciID;
            var sonuc = _ogretmenServisi.GetirDanisanlar(kullaniciId);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new List<DanisanOgrenciViewModel>());
            }

            return View(sonuc.Veri);
        }

        // 6.3: Ders Onay Paneli
        [HttpGet]
        public ActionResult OnayPaneli(int ogrenciId)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _onayServisi.GetirOnayPaneli(ogrenciId, kullaniciId, rolId);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction("Danisanlarim");
            }

            // FXB14.4 — Danışman onay kararını akademik durumu görmeden veriyordu.
            // Yalnızca GÖSTERİM amaçlı ek okuma; onay/red akışına ve [BR-13] kontrolüne
            // dokunmaz. Kayıt yoksa null kalır, ekranda "—" gösterilir.
            var akademikDurum = _gnoServisi.GetirAkademikDurum(ogrenciId);
            if (akademikDurum.Basarili && akademikDurum.Veri != null)
            {
                ViewBag.OgrenciGno = akademikDurum.Veri.GuncelGno;
                ViewBag.OgrenciKazanilanAkts = akademikDurum.Veri.ToplamKazanilanAkts;
            }

            // FXB8.4 — Alttan ders bilgisi. GetirOnayPaneli içinde [BR-13] zaten
            // geçildiği (aksi halde yukarıda RedirectToAction ile dönülür) için
            // GetirGecmisById burada AYNI güven sınırında, ek yetki kontrolü YOKTUR.
            var gecmisSonuc = _dersGecmisiServisi.GetirGecmisById(ogrenciId);
            if (gecmisSonuc.Basarili && gecmisSonuc.Veri != null)
            {
                ViewBag.AlttanDersSayisi = gecmisSonuc.Veri.DersKoduBazliDurum.Values.Count(d => d.AlttanDersMi);
                ViewBag.AlttanDersKodlari = gecmisSonuc.Veri.DersKoduBazliDurum.Values
                    .Where(d => d.AlttanDersMi)
                    .Select(d => d.DersKodu)
                    .ToList();
            }

            return View(sonuc.Veri);
        }

        // FXB14.4 — Danışanın akademik durumu (salt okunur).
        // Yetki [BR-31] ile SERVİSTE denetlenir; sınıf seviyesindeki
        // [RolYetki(RolTipi.OgretimGorevlisi)] duvarı olduğu gibi korunur.
        [HttpGet]
        public ActionResult OgrenciAkademik(int ogrenciId)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _transkriptServisi.GetirTranskriptYetkili(ogrenciId, kullaniciId, rolId);

            // Yetkisiz erişimde BOŞ EKRAN GÖSTERİLMEZ: mesajla birlikte listeye dönülür.
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction("Danisanlarim");
            }

            ViewBag.AdminErisimi = false;
            ViewBag.GeriUrl = Url.Action("Danisanlarim", "Ogretmen");
            ViewBag.GeriMetin = "Danışanlarım";
            ViewBag.OgrenciID = ogrenciId;

            // FXB8.4 — "Tekrar Alınması Gereken Dersler" bölümü. GetirTranskriptYetkili
            // [BR-31] kontrolünden BAŞARIYLA geçtiği için (aksi halde yukarıda
            // RedirectToAction ile dönülür), GetirGecmisById AYNI güven sınırında
            // AYRI bir yetki kontrolü olmadan çağrılabilir.
            var gecmisSonuc = _dersGecmisiServisi.GetirGecmisById(ogrenciId);
            ViewBag.AlttanDersler = gecmisSonuc.Basarili && gecmisSonuc.Veri != null
                ? gecmisSonuc.Veri.DersKoduBazliDurum.Values.Where(d => d.AlttanDersMi)
                    .OrderBy(d => d.DersKodu, System.StringComparer.Ordinal).ToList()
                : new System.Collections.Generic.List<DersDurumuViewModel>();

            // FXB — Mezuniyet Denetimi bölümü. [BR-31] kontrolünden BAŞARIYLA geçilmiş
            // öğrenci için; DenetleYetkili aynı yetkiyi kendi içinde ikinci kez doğrular.
            var mezSonuc = _mezuniyetServisi.DenetleYetkili(ogrenciId, kullaniciId, rolId);
            ViewBag.Mezuniyet = mezSonuc.Basarili ? mezSonuc.Veri : null;

            return View(sonuc.Veri);
        }

        // FXB — Danışanın haftalık ders programı (salt okuma).
        // [BR-13] IDOR kontrolü serviste; yetkisiz erişimde boş ekran yerine
        // mesajla birlikte Danışanlarım listesine dönülür.
        [HttpGet]
        public ActionResult DanisanProgram(int ogrenciId, int? donemId, bool sadeceOnayli = false)
        {
            int kullaniciId = SessionHelper.KullaniciID;

            var sonuc = _dersProgramiServisi.GetirDanisanProgrami(kullaniciId, ogrenciId, donemId, sadeceOnayli);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction("Danisanlarim");
            }

            var donemListesi = _donemServisi.Listele();
            ViewBag.DonemSecenekleri = new SelectList(
                donemListesi.Basarili ? donemListesi.Veri : new List<DonemViewModel>(),
                "DonemID", "DonemAd", sonuc.Veri.DonemID);
            ViewBag.SadeceOnayli = sadeceOnayli;
            ViewBag.OgrenciID = ogrenciId;

            // Başlıkta gösterilecek öğrenci künyesi — aynı danışman güven sınırında.
            var danisanlar = _ogretmenServisi.GetirDanisanlar(kullaniciId);
            if (danisanlar.Basarili && danisanlar.Veri != null)
            {
                var o = danisanlar.Veri.FirstOrDefault(x => x.OgrenciID == ogrenciId);
                if (o != null)
                {
                    ViewBag.OgrenciAdSoyad = o.AdSoyad;
                    ViewBag.OgrenciNo = o.OgrenciNo;
                }
            }

            return View(sonuc.Veri);
        }

        // FXB — Danışmanın kendi onay/red kararlarının geçmişi (tüm dönemler, salt okuma).
        [HttpGet]
        public ActionResult KararGecmisim()
        {
            var sonuc = _onayServisi.GetirKararGecmisi(SessionHelper.KullaniciID);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new KararGecmisiViewModel());
            }

            return View(sonuc.Veri);
        }

        // FXB — Öğretim görevlisinin kendi akademik profili. Admin'deki "Öğretmen Detay"
        // ekranıyla (OgretmenServisi.GetirDetay) aynı veriyi kullanır; yalnızca kendi
        // kaydına kilitlidir (OgretmenID oturumdan alınır) ve salt-okunurdur.
        [HttpGet]
        public ActionResult Profilim()
        {
            var sonuc = _ogretmenServisi.GetirDetay(SessionHelper.OgretmenID);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new OgretmenViewModel());
            }

            return View(sonuc.Veri);
        }

        // 7.3.1: Tekil Ders Onaylama (AJAX)
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult DersOnayla(int secimId, int ogrenciId)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _onayServisi.DersOnayla(secimId, kullaniciId, rolId);
            return Json(new { Basarili = sonuc.Basarili, Mesaj = Ui.Message(sonuc.Mesaj) });
        }

        // 7.3.2 & 7.3.3: Ders Reddetme (AJAX)
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult DersReddet(int secimId, int ogrenciId, string redNedeni)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _onayServisi.DersReddet(secimId, redNedeni, kullaniciId, rolId);
            return Json(new { Basarili = sonuc.Basarili, Mesaj = Ui.Message(sonuc.Mesaj) });
        }

        // 7.3.1: Toplu Onay İşlemi (AJAX)
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult TopluOnayla(int ogrenciId)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _onayServisi.TopluOnayla(ogrenciId, kullaniciId, rolId);
            return Json(new { Basarili = sonuc.Basarili, Mesaj = Ui.Message(sonuc.Mesaj) });
        }
    }
}