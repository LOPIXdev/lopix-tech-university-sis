using global::OBSbbs.Filters;
using global::OBSbbs.Helpers;
using global::OBSbbs.Models.Entity;
using global::OBSbbs.Models.ViewModels;
using global::OBSbbs.Ortak;
using global::OBSbbs.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;

namespace OBSbbs.Controllers
{
    [RolYetki(RolTipi.Admin)]
    public class AdminOgrenciController : BaseController
    {
        private readonly OgrenciServisi _ogrenciServisi = new OgrenciServisi();
        private readonly OnayServisi _onayServisi = new OnayServisi();
        private readonly TranskriptServisi _transkriptServisi = new TranskriptServisi();
        private readonly GnoServisi _gnoServisi = new GnoServisi();
        private readonly MezuniyetServisi _mezuniyetServisi = new MezuniyetServisi();
        private readonly DersGecmisiServisi _dersGecmisiServisi = new DersGecmisiServisi();

        [HttpGet]
        public JsonResult DanismanlariGetir(int bolumId, byte? sinif)
        {
            try
            {
                var liste = _ogrenciServisi.DanismanlariGetirByBolumId(bolumId, sinif);
                return Json(liste, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                LogHelper.Hata($"AdminOgrenci.DanismanlariGetir(BolumID={bolumId}, Sinif={sinif}) sırasında hata oluştu.", ex);
                return Json(new List<SelectListItem>(), JsonRequestBehavior.AllowGet);
            }
        }

        // 1. Öğrenci Listesi, Filtreleme ve Sayfalama (4.5.6 & 4.5.7)
        [HttpGet]
            public ActionResult Index()
    {
        var formModel = new OgrenciViewModel();
        _ogrenciServisi.DoldurDropdownlar(formModel);
        ViewBag.BolumlerListesi = formModel.BolumlerListesi;

        using (var db = new DersSecimDBEntities())
        {
            ViewBag.DanismanlarListesi = db.Ogretmenler
                .Where(o => o.AktifMi == true)
                .Select(o => new SelectListItem
                {
                    Value = o.OgretmenID.ToString(),
                    Text = o.Unvan + " " + o.Kullanicilar.Ad + " " + o.Kullanicilar.Soyad
                }).ToList();
        }

        var sonuc = _ogrenciServisi.Listele(null, null, null, null, null);
        if (!sonuc.Basarili)
        {
            TempData["Hata"] = sonuc.Mesaj;
            return View(new List<OgrenciViewModel>());
        }

        var liste = sonuc.Veri ?? new List<OgrenciViewModel>();

        // Birebir yazdığın sırayla en üstte dizilecek öğrenciler
        var sabitlenecekNumaralar = new List<string>
{
    "202202001",
    "202203001",
    "202201001",
    "202201002",
    "202208001",
    "202601001",
    "202209001",
    "202210001",
    "202212001",
    "202215001",
    "202317001",
    "202601002",
    "202601002",
    "202601003",
    "202601004"
};

        var siraliListe = liste
            .OrderBy(x => {
                int index = sabitlenecekNumaralar.IndexOf(x.OgrenciNo?.ToString());
                return index == -1 ? int.MaxValue : index; // Listede olanları tam sırasıyla (0, 1, 2...) en üste dizer
            })
            .ToList();

        return View(siraliListe);
    }

        // Yeni Öğrenci Ekleme Formu (DÜZELTİLDİ: NullReference Hatası Giderildi)
        [HttpGet]
        public ActionResult Ekle()
        {
            var model = new OgrenciViewModel();

            // Dropdownları doldur (Bölümler listesi yüklenir)
            _ogrenciServisi.DoldurDropdownlar(model, null);

            // Bölüm seçilmeden önce danışman listesi boş başlatılır
            model.DanismanlarListesi = new List<SelectListItem>();

            return View(model);
        }

        // 4.5.8: Düzenleme Ekranı (GET)
        [HttpGet]
        public ActionResult Duzenle(int id)
        {
            var sonuc = _ogrenciServisi.GetirById(id);
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            var model = sonuc.Veri;

            // E-posta alanını formda gösterirken uzantıyı kırparak sadece kullanıcı adını veriyoruz
            if (!string.IsNullOrEmpty(model.Eposta) && model.Eposta.Contains("@"))
            {
                model.Eposta = model.Eposta.Split('@')[0];
            }

            _ogrenciServisi.DoldurDropdownlar(model, model.BolumID);
            return View(model);
        }

        // 4.5.8: Düzenleme İşlemi (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Duzenle(OgrenciViewModel model)
        {
            // Düzenleme işleminde parola zorunlu değildir, boşsa eskisini korur
            ModelState.Remove("Parola");

            if (model.DanismanID <= 0)
            {
                ModelState.AddModelError("DanismanID", Ui.Message("Lütfen bir danışman seçiniz."));
            }

            BaglamaHatasiTurkcelestir("BolumID", "Lütfen bir bölüm seçiniz.");
            BaglamaHatasiTurkcelestir("Sinif", "Lütfen sınıf seviyesini seçiniz.");

            if (!ModelState.IsValid)
            {
                _ogrenciServisi.DoldurDropdownlar(model, model.BolumID > 0 ? (int?)model.BolumID : null);
                return View(model);
            }

            int islemYapanId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _ogrenciServisi.Guncelle(model, islemYapanId);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            TempData["Hata"] = sonuc.Mesaj;
            _ogrenciServisi.DoldurDropdownlar(model, model.BolumID > 0 ? (int?)model.BolumID : null);
            return View(model);
        }

        // 4.5.5: Detay Ekranı
        [HttpGet]
        public ActionResult Detay(int id)
        {
            var sonuc = _ogrenciServisi.GetirDetay(id, SessionHelper.KullaniciID, SessionHelper.RolID);
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            return View(sonuc.Veri);
        }

        // 4.5.4: Soft-Delete (Geçmiş Korunarak Pasifleştirme)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Pasiflestir(int id)
        {
            int islemYapanId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _ogrenciServisi.Pasiflestir(id, islemYapanId);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
            }
            else
            {
                TempData["Hata"] = sonuc.Mesaj;
            }

            return RedirectToAction("Index");
        }

        // 4.5.4.5: Geri Al (Aktifleştir)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Aktiflestir(int id)
        {
            int islemYapanId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _ogrenciServisi.Aktiflestir(id, islemYapanId);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
            }
            else
            {
                TempData["Hata"] = sonuc.Mesaj;
            }

            return RedirectToAction("Index");
        }

        // Yeni Öğrenci Kaydet
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Ekle(OgrenciViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Parola))
            {
                ModelState.AddModelError("Parola", Ui.Message("Yeni öğrenci kaydında parola zorunludur."));
            }

            if (model.DanismanID <= 0)
            {
                ModelState.AddModelError("DanismanID", Ui.Message("Lütfen bir danışman seçiniz."));
            }

            BaglamaHatasiTurkcelestir("BolumID", "Lütfen bir bölüm seçiniz.");
            BaglamaHatasiTurkcelestir("Sinif", "Lütfen sınıf seviyesini seçiniz.");

            if (!ModelState.IsValid)
            {
                _ogrenciServisi.DoldurDropdownlar(model, model.BolumID > 0 ? (int?)model.BolumID : null);
                return View(model);
            }

            int islemYapanId = Convert.ToInt32(Session["KullaniciID"]);
            var sonuc = _ogrenciServisi.Ekle(model, islemYapanId);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            TempData["Hata"] = sonuc.Mesaj;
            _ogrenciServisi.DoldurDropdownlar(model, model.BolumID > 0 ? (int?)model.BolumID : null);
            return View(model);
        }

        [HttpGet]
        public ActionResult OnayPaneli(int ogrenciId)
        {
            var sonuc = _onayServisi.GetirOnayPaneli(ogrenciId, SessionHelper.KullaniciID, SessionHelper.RolID);
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }
            // FXB14.4 — Onay ekranındaki GNO/AKTS şeridi için salt-okunur ek veri.
            // Onay/red akışına ve mevcut davranışa dokunmaz; kayıt yoksa "—" gösterilir.
            var akademikDurum = _gnoServisi.GetirAkademikDurum(ogrenciId);
            if (akademikDurum.Basarili && akademikDurum.Veri != null)
            {
                ViewBag.OgrenciGno = akademikDurum.Veri.GuncelGno;
                ViewBag.OgrenciKazanilanAkts = akademikDurum.Veri.ToplamKazanilanAkts;
            }

            // DİKKAT: Öğretmen ile birebir aynı arayüzü render ediyoruz (Kod tekrarını önledik)
            return View("~/Views/Ogretmen/OnayPaneli.cshtml", sonuc.Veri);
        }

        // FXB14.4 — Öğrencinin akademik durumu (salt okunur).
        // Aynı servis, admin rolüyle çağrılır; Ogretmen ile AYNI view render edilir.
        [HttpGet]
        public ActionResult Akademik(int id)
        {
            var sonuc = _transkriptServisi.GetirTranskriptYetkili(id, SessionHelper.KullaniciID, SessionHelper.RolID);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction("Index");
            }

            ViewBag.AdminErisimi = true;
            ViewBag.GeriUrl = Url.Action("Index", "AdminOgrenci");
            ViewBag.GeriMetin = "Öğrenciler";
            ViewBag.OgrenciID = id;

            // FXB — Mezuniyet Denetimi bölümü. GetirTranskriptYetkili [BR-31]
            // kontrolünden geçilmiş öğrenci için; DenetleYetkili yetkiyi kendi
            // içinde ikinci kez doğrular.
            var mezSonuc = _mezuniyetServisi.DenetleYetkili(id, SessionHelper.KullaniciID, SessionHelper.RolID);
            ViewBag.Mezuniyet = mezSonuc.Basarili ? mezSonuc.Veri : null;

            // FXF — "Tekrar / Alttan Dersler" bölümü için (öğretmen path'i ile parite).
            // GetirTranskriptYetkili [BR-31] kontrolünden geçildiği için GetirGecmisById
            // aynı güven sınırında ek yetki kontrolü olmadan çağrılabilir.
            var gecmisSonuc = _dersGecmisiServisi.GetirGecmisById(id);
            ViewBag.AlttanDersler = gecmisSonuc.Basarili && gecmisSonuc.Veri != null
                ? gecmisSonuc.Veri.DersKoduBazliDurum.Values.Where(d => d.AlttanDersMi)
                    .OrderBy(d => d.DersKodu, System.StringComparer.Ordinal).ToList()
                : new System.Collections.Generic.List<DersDurumuViewModel>();

            return View("~/Views/Ogretmen/OgrenciAkademik.cshtml", sonuc.Veri);
        }

        // FXB — Bir bölümdeki tüm aktif öğrencilerin toplu mezuniyet ön denetimi
        // (SALT OKUNUR). Bölüm seçilmeden denetim YAPILMAZ; yük kontrolü için.
        [HttpGet]
        public ActionResult MezuniyetDenetim(int? bolumId, int sayfa = 1)
        {
            var formModel = new OgrenciViewModel();
            _ogrenciServisi.DoldurDropdownlar(formModel, bolumId);
            ViewBag.BolumlerListesi = formModel.BolumlerListesi;

            int sayfaNo = sayfa < 1 ? 1 : sayfa;
            const int sayfaBoyutu = 50;

            ViewBag.SeciliBolumId = bolumId;
            ViewBag.Sayfa = sayfaNo;
            ViewBag.SayfaBoyutu = sayfaBoyutu;
            ViewBag.ToplamOgrenci = 0;

            if (!bolumId.HasValue || bolumId.Value <= 0)
                return View(new List<MezuniyetDurumuViewModel>());

            var sonuc = _mezuniyetServisi.BolumDenetle(bolumId.Value, SessionHelper.RolID, sayfaNo, sayfaBoyutu);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new List<MezuniyetDurumuViewModel>());
            }

            // Özet satırı için bölümdeki toplam aktif öğrenci sayısı (mevcut servis).
            var toplamSonuc = _ogrenciServisi.Listele(bolumId: bolumId.Value, sadeceAktifler: true);
            ViewBag.ToplamOgrenci = toplamSonuc.Basarili && toplamSonuc.Veri != null
                ? toplamSonuc.Veri.Count
                : (sonuc.Veri != null ? sonuc.Veri.Count : 0);

            return View(sonuc.Veri ?? new List<MezuniyetDurumuViewModel>());
        }

        // FXB — Toplu listeden tek öğrenci detayı. Ayrı bir ekran yerine mevcut
        // akademik durum ekranına (Mezuniyet Denetimi bölümü dahil) yönlendirilir.
        [HttpGet]
        public ActionResult MezuniyetDetay(int id)
        {
            return RedirectToAction("Akademik", new { id = id });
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

        // 7.3.2 & 7.3.3: Ders Reddetme ve Anlık Kredi Hesaplaması (AJAX)
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult DersReddet(int secimId, int ogrenciId, string redNedeni)
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int rolId = SessionHelper.RolID;

            var sonuc = _onayServisi.DersReddet(secimId, redNedeni, kullaniciId, rolId);

            // Red işlemi onaylı krediyi düşüreceği için güncel krediyi hesaplayıp arayüze iletiyoruz
            int guncelKredi = 0;
            if (sonuc.Basarili)
            {
                using (var db = new DersSecimDBEntities())
                {
                    var aktifDonem = db.Donemler.FirstOrDefault(d => d.AktifMi == true);
                    if (aktifDonem != null)
                        guncelKredi = new DersSecimServisi().KrediHesapla(ogrenciId, aktifDonem.DonemID, db);
                }
            }

            return Json(new { Basarili = sonuc.Basarili, Mesaj = Ui.Message(sonuc.Mesaj), GuncelKredi = guncelKredi });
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

        // 7.4.4: Form gönderilmeden önce Öğrenci Numarası benzersizlik kontrolü (AJAX)
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult OgrenciNoBenzersizMi(string ogrenciNo, int? haricTutulacakOgrenciId)
        {
            if (string.IsNullOrWhiteSpace(ogrenciNo))
                return Json(new { Musait = false, Mesaj = Ui.Message("Öğrenci numarası boş bırakılamaz.") });

            string temizNo = ogrenciNo.Trim();

            // Sadece rakam ve 4-9 hane kontrolü
            if (!System.Text.RegularExpressions.Regex.IsMatch(temizNo, @"^[0-9]{4,9}$"))
            {
                return Json(new { Musait = false, Mesaj = Ui.Message("Numara 4-9 basamaklı sadece rakamlardan oluşmalıdır.") });
            }

            using (var db = new DersSecimDBEntities())
            {
                bool kullaniliyor = db.Ogrenciler.Any(o => o.OgrenciNo == temizNo && o.OgrenciID != (haricTutulacakOgrenciId ?? 0));
                return Json(new
                {
                    Musait = !kullaniliyor,
                    Mesaj = Ui.Message(kullaniliyor ? "Bu öğrenci numarası zaten kullanımda." : "Bu numara kullanılabilir.")
                });
            }
        }

        // Canlı (AJAX) e-posta müsaitlik kontrolü — Ekle/Düzenle formu.
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult EpostaMusaitMi(string eposta, int? haricTutulacakOgrenciId)
        {
            var s = _ogrenciServisi.EpostaMusaitMi(eposta, haricTutulacakOgrenciId);
            return Json(new { Kontrol = s.Basarili, Musait = s.Basarili && s.Veri, Mesaj = Ui.Message(s.Mesaj) });
        }

        // 7.4.3: Sayfa yenilenmeden Öğrenci Pasifleştirme (AJAX)
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult PasiflestirAjax(int ogrenciId)
        {
            // Artık controller içinde db açmıyoruz; tüm atomik iade ve iptal mantığını yürüten servisi çağırıyoruz.
            int kullaniciId = Helpers.SessionHelper.KullaniciID;
            var sonuc = _ogrenciServisi.Pasiflestir(ogrenciId, kullaniciId);
            return Json(new { Basarili = sonuc.Basarili, Mesaj = Ui.Message(sonuc.Mesaj) });
        }
    }
}