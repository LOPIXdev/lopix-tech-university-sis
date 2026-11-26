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
    [RolYetki(RolTipi.Ogrenci)]
    public class OgrenciController : BaseController
    {
        private readonly OgrenciServisi _ogrenciServisi = new OgrenciServisi();
        private readonly GnoServisi _gnoServisi = new GnoServisi();
        private readonly TranskriptServisi _transkriptServisi = new TranskriptServisi();
        private readonly KrediLimitiServisi _krediLimitiServisi = new KrediLimitiServisi();
        private readonly DersGecmisiServisi _dersGecmisiServisi = new DersGecmisiServisi();
        private readonly MezuniyetServisi _mezuniyetServisi = new MezuniyetServisi();
        private readonly DersProgramiServisi _dersProgramiServisi = new DersProgramiServisi();
        private readonly DonemServisi _donemServisi = new DonemServisi();
        private readonly OnayServisi _onayServisi = new OnayServisi();
        private readonly DersSecimServisi _dersSecimServisi = new DersSecimServisi();

        [HttpGet]
        public ActionResult Index()
        {
            int ogrenciId = SessionHelper.OgrenciID;

            var sonuc = _ogrenciServisi.GetirDashboardOzet(ogrenciId);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new OgrenciDashboardViewModel());
            }

            // FXB — Akademik Durum kartı için GNO/AKTS eklemesi (salt okuma, hesaplama yapmaz).
            // Kayıt yoksa GuncelGno null kalır; "0.00" ile karıştırılmaz.
            var akademikDurum = _gnoServisi.GetirAkademikDurum(ogrenciId);
            if (akademikDurum.Basarili && akademikDurum.Veri != null)
            {
                sonuc.Veri.GuncelGno = akademikDurum.Veri.GuncelGno;
                sonuc.Veri.ToplamKazanilanAkts = akademikDurum.Veri.ToplamKazanilanAkts;
            }

            // FXB7.4 — Akademik Durum kartında kredi limiti/kademe göstermek için ek okuma.
            // GuncelGno ile AYNI desen: salt-okunur, dashboard'un ana akışına dokunmaz.
            var krediLimitiSonuc = _krediLimitiServisi.GetirOgrenciLimitiKendi(SessionHelper.KullaniciID);
            if (krediLimitiSonuc.Basarili && krediLimitiSonuc.Veri != null)
            {
                sonuc.Veri.KrediLimiti = krediLimitiSonuc.Veri;
            }

            // FXB8.4 — Akademik Durum kartında alttan ders özeti. GuncelGno ile AYNI
            // desen: salt-okunur, dashboard'un ana akışına dokunmaz.
            var gecmisSonuc = _dersGecmisiServisi.GetirGecmisKendi(SessionHelper.KullaniciID);
            if (gecmisSonuc.Basarili && gecmisSonuc.Veri != null)
            {
                var alttanDurumlar = gecmisSonuc.Veri.DersKoduBazliDurum.Values.Where(d => d.AlttanDersMi).ToList();
                sonuc.Veri.AlttanDersSayisi = alttanDurumlar.Count;
                sonuc.Veri.AlttanDersKredi = alttanDurumlar.Sum(d => d.SonDeneme != null ? d.SonDeneme.Kredi : 0);
            }

            // FXF — Ana dashboard: dönemsel ANO/GNO trendi + fakülte + kazanılan kredi
            // (GuncelGno ile AYNI desen: salt-okunur, ana akışa dokunmaz).
            var dashTr = _transkriptServisi.GetirTranskript(SessionHelper.KullaniciID);
            if (dashTr.Basarili && dashTr.Veri != null)
            {
                var t = dashTr.Veri;
                sonuc.Veri.FakulteAd = t.FakulteAd;
                if (sonuc.Veri.KayitYili <= 0) { sonuc.Veri.KayitYili = t.KayitYili; }
                sonuc.Veri.KazanilanKredi = t.ToplamKazanilanKredi;
                sonuc.Veri.AkademikVeriVar = !t.HicNotYok;
                sonuc.Veri.GnoTrend = (t.Donemler ?? new List<DonemNotlariViewModel>())
                    .Select(d => new OgrenciGnoNoktaViewModel { DonemAd = d.GosterimAdi, Ano = d.Ano, Gno = d.Gno })
                    .ToList();
            }

            // FXF — Ana dashboard: aktif dönemde seçilen dersler listesi (salt okuma).
            var dashSecim = _dersSecimServisi.GetirSecilenDersler(ogrenciId);
            if (dashSecim.Basarili && dashSecim.Veri != null)
            {
                sonuc.Veri.BuDonemDersler = dashSecim.Veri.Dersler ?? new List<SecilenDersDetayViewModel>();
            }

            return View(sonuc.Veri);
        }

        // FXB — Öğrencinin kendi notlarını gördüğü ekran. Dönem seçici için notu
        // olan dönemlerin listesi GetirTranskript'ten türetilir (yalnızca mühürlü
        // notu olan dönemler döner).
        [HttpGet]
        public ActionResult Notlarim(int? donemId)
        {
            int kullaniciId = SessionHelper.KullaniciID;

            var transkriptSonuc = _transkriptServisi.GetirTranskript(kullaniciId);
            var donemSecenekleri = transkriptSonuc.Basarili
                ? transkriptSonuc.Veri.Donemler
                : new System.Collections.Generic.List<DonemNotlariViewModel>();

            // İlk açılış: URL'de donemId yoksa hiçbir dönemin verisini otomatik
            // yükleme. Kullanıcı dropdown'dan bir dönem seçene kadar ekranda
            // yalnızca "Lütfen dönem seçiniz" boş durumu gösterilir.
            if (!donemId.HasValue)
            {
                ViewBag.DonemSecenekleri = new SelectList(donemSecenekleri, "DonemID", "GosterimAdi");
                return View(new DonemNotlariViewModel
                {
                    DonemSecilmedi = true,
                    HicNotYok = donemSecenekleri.Count == 0
                });
            }

            var sonuc = _transkriptServisi.GetirDonemNotlari(kullaniciId, donemId);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new DonemNotlariViewModel { HicNotYok = true });
            }

            ViewBag.DonemSecenekleri = new SelectList(donemSecenekleri, "DonemID", "GosterimAdi", sonuc.Veri.DonemID);

            // FXB8.4 — "Tekrar Alınması Gereken Dersler" bölümü. Mevcut Notlarim
            // akışına (dönem notları) EKLENİR, davranışını DEĞİŞTİRMEZ — geçmiş
            // sonucu başarısız olsa bile sayfa normal şekilde döner (boş liste).
            var gecmisSonuc = _dersGecmisiServisi.GetirGecmisKendi(kullaniciId);
            ViewBag.AlttanDersler = gecmisSonuc.Basarili && gecmisSonuc.Veri != null
                ? gecmisSonuc.Veri.DersKoduBazliDurum.Values.Where(d => d.AlttanDersMi)
                    .OrderBy(d => d.DersKodu, System.StringComparer.Ordinal).ToList()
                : new System.Collections.Generic.List<DersDurumuViewModel>();

            return View(sonuc.Veri);
        }

        // Ders detay modalının içeriği. FXB kuralı gereği ham $.ajax yasak olduğundan
        // App.ajaxGonder (POST) kullanılır; bu yüzden action POST + AjaxValidateAntiForgeryToken'dır
        // (bkz. AdminLogController.Detay ile aynı desen).
        [HttpPost]
        [AjaxValidateAntiForgeryToken]
        public JsonResult DersDetay(int secimId)
        {
            int kullaniciId = SessionHelper.KullaniciID;

            var sonuc = _transkriptServisi.GetirDersDetayi(kullaniciId, secimId);

            if (!sonuc.Basarili)
                return Json(new { Basarili = false, Mesaj = Ui.Message(sonuc.Mesaj) });

            var satir = sonuc.Veri.Dersler.Count > 0 ? sonuc.Veri.Dersler[0] : null;
            if (satir == null)
                return Json(new { Basarili = false, Mesaj = Ui.Message("Ders detayı bulunamadı.") });

            return Json(new
            {
                Basarili = true,
                DersKodu = satir.DersKodu,
                DersAd = satir.DersAd,
                Harf = satir.Harf,
                HamBasariNotu = satir.HamBasariNotu,
                MuhurTarihi = satir.MuhurTarihi.HasValue ? satir.MuhurTarihi.Value.ToString("dd.MM.yyyy HH:mm") : null,
                SinavPuanlari = satir.SinavPuanlari
            });
        }

        // Tam transkript ekranı. View sonraki adımda yazılacaktır; bu adımda yalnızca
        // action + servis çağrısı eklenir.
        [HttpGet]
        public ActionResult Transkript()
        {
            int kullaniciId = SessionHelper.KullaniciID;

            var sonuc = _transkriptServisi.GetirTranskript(kullaniciId);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new TranskriptViewModel { HicNotYok = true });
            }

            return View(sonuc.Veri);
        }

        // FXB — Öğrencinin mezuniyet ön denetimini gördüğü ekran. Yeni hesaplama
        // YAPILMAZ; MezuniyetServisi mevcut servisleri birleştirir. Salt okuma.
        [HttpGet]
        public ActionResult Mezuniyet()
        {
            int kullaniciId = SessionHelper.KullaniciID;

            var sonuc = _mezuniyetServisi.DenetleKendi(kullaniciId);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new MezuniyetDurumuViewModel());
            }

            // "Eksik Dersler" bölümündeki alttan ders tablosu FXB8'deki (Notlarım)
            // formatla AYNIDIR; aynı kaynaktan (DersGecmisiServisi) beslenir.
            // Geçmiş sorgusu başarısız olsa bile sayfa normal döner (boş liste).
            var gecmisSonuc = _dersGecmisiServisi.GetirGecmisKendi(kullaniciId);
            ViewBag.AlttanDersler = gecmisSonuc.Basarili && gecmisSonuc.Veri != null
                ? gecmisSonuc.Veri.DersKoduBazliDurum.Values.Where(d => d.AlttanDersMi)
                    .OrderBy(d => d.DersKodu, System.StringComparer.Ordinal).ToList()
                : new System.Collections.Generic.List<DersDurumuViewModel>();

            return View(sonuc.Veri);
        }

        // FXB — Öğrencinin tüm mühürlü ders geçmişi (tekrar / alttan dersler).
        // SALT OKUMA. OgrenciID oturumdaki KullaniciID'den türetilir (IDOR).
        [HttpGet]
        public ActionResult DersGecmisim()
        {
            var sonuc = _dersGecmisiServisi.GetirGecmisKendi(SessionHelper.KullaniciID);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new OgrenciDersGecmisi());
            }

            return View(sonuc.Veri);
        }

        // FXB — Öğrencinin kendi profil / hesap bilgileri (salt okuma).
        // FXF — Profil ekranı, öğrenci portalı akademik özet paneline dönüştürüldü:
        //       kimlik + KPI + ANO/GNO trendi + harf dağılımı + bu dönem dersleri +
        //       mezuniyet şartları. TÜM veri salt-okunur servislerden gelir; yeni
        //       hesaplama / DB yazımı YOK.
        [HttpGet]
        public ActionResult Profilim()
        {
            int kullaniciId = SessionHelper.KullaniciID;
            int ogrenciId = SessionHelper.OgrenciID;

            var sonuc = _ogrenciServisi.GetirProfil(kullaniciId);
            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new OgrenciProfilViewModel());
            }

            var model = sonuc.Veri;
            model.HedefAkts = Sabitler.MEZUNIYET_TOPLAM_AKTS;

            // --- Transkript (mühürlü) : GNO, trend, harf dağılımı, kredi/AKTS, ders sayıları ---
            var tr = _transkriptServisi.GetirTranskript(kullaniciId);
            if (tr.Basarili && tr.Veri != null)
            {
                var t = tr.Veri;
                model.FakulteAd = t.FakulteAd;
                model.GuncelGno = t.GuncelGno;
                model.KazanilanAkts = t.ToplamKazanilanAkts;
                model.BasariliDersSayisi = t.BasariliDersSayisi;
                model.BasarisizDersSayisi = t.BasarisizDersSayisi;
                model.ToplamDersSayisi = t.ToplamDersSayisi;
                model.AkademikVeriVar = !t.HicNotYok;

                model.GnoTrend = (t.Donemler ?? new List<DonemNotlariViewModel>())
                    .Select(d => new OgrenciGnoNoktaViewModel { DonemAd = d.GosterimAdi, Ano = d.Ano, Gno = d.Gno })
                    .ToList();

                foreach (var kv in (t.HarfDagilimi ?? new Dictionary<string, int>()))
                {
                    switch ((kv.Key ?? "").Trim().ToUpperInvariant())
                    {
                        case "AA": case "BA": case "BB": case "CB": case "CC": model.HarfBasariliAdet += kv.Value; break;
                        case "DC": case "DD": model.HarfSartliAdet += kv.Value; break;
                        case "FD": case "FF": case "DZ": case "GR": case "W": model.HarfBasarisizAdet += kv.Value; break;
                    }
                }
            }

            // --- Mezuniyet ön denetimi ---
            var mez = _mezuniyetServisi.DenetleKendi(kullaniciId);
            if (mez.Basarili && mez.Veri != null)
            {
                var mz = mez.Veri;
                model.MezuniyetKriterleri = mz.Kriterler ?? new List<MezuniyetKriteri>();
                model.MezunOlabilirMi = mz.MezunOlabilirMi;
                model.MezuniyetDenetlenemeyenVar = mz.DenetlenemeyenVar;
                model.MezuniyetGenelDurum = mz.GenelDurum;
                if (mz.KazanilanAkts > 0) { model.KazanilanAkts = mz.KazanilanAkts; }
                if (mz.GerekenAkts > 0) { model.HedefAkts = mz.GerekenAkts; }
            }

            // --- Bu dönem seçilen dersler + kredi yükü + seçim penceresi ---
            var secim = _dersSecimServisi.GetirSecilenDersler(ogrenciId);
            if (secim.Basarili && secim.Veri != null)
            {
                var sc = secim.Veri;
                model.AktifDonemAd = sc.DonemBilgisi;
                model.SecimPenceresiAcikMi = sc.SecimAcikMi;
                model.AktifDonemKredi = sc.ToplamKredi;
                model.KrediLimiti = sc.EtkinLimit;
                model.BuDonemDersler = sc.Dersler ?? new List<SecilenDersDetayViewModel>();

                byte bekliyor = (byte)SecimDurumu.Bekliyor;
                byte reddedildi = (byte)SecimDurumu.Reddedildi;
                if (model.BuDonemDersler.Count == 0)
                {
                    model.SecimDurumMetni = "Ders Seçimi Yapılmadı";
                    model.SecimDurumTonu = "notr";
                }
                else if (model.BuDonemDersler.Any(d => d.DurumID == reddedildi))
                {
                    model.SecimDurumMetni = "Reddedilen Ders Var";
                    model.SecimDurumTonu = "uyari";
                }
                else if (model.BuDonemDersler.Any(d => d.DurumID == bekliyor))
                {
                    model.SecimDurumMetni = "Danışman Onayı Bekliyor";
                    model.SecimDurumTonu = "notr";
                }
                else
                {
                    model.SecimDurumMetni = "Danışman Tarafından Onaylandı";
                    model.SecimDurumTonu = "iyi";
                }
            }
            else
            {
                model.SecimDurumMetni = "Aktif Dönem Yok";
                model.SecimDurumTonu = "notr";
            }

            // --- Takip edilmesi gereken dersler (başarısız + DC/DD şartlı) ---
            var gecmis = _dersGecmisiServisi.GetirGecmisKendi(kullaniciId);
            if (gecmis.Basarili && gecmis.Veri != null)
            {
                model.TakipDersleri = gecmis.Veri.DersKoduBazliDurum.Values
                    .Where(d => d.AlttanDersMi || d.SonHarf == "DC" || d.SonHarf == "DD")
                    .OrderBy(d => d.DersKodu, System.StringComparer.Ordinal)
                    .ToList();
            }
            model.TakipDersSayisi = model.TakipDersleri.Count;

            return View(model);
        }

        // FXB — Danışman bilgisi + danışmanın öğrencinin seçimlerine verdiği
        // onay/red kararlarının geçmişi (salt okuma).
        [HttpGet]
        public ActionResult Danismanim()
        {
            var profil = _ogrenciServisi.GetirProfil(SessionHelper.KullaniciID);

            if (!profil.Basarili)
            {
                TempData["Hata"] = profil.Mesaj;
                return View(new DanismanimViewModel());
            }

            var kararlar = _onayServisi.GetirOgrenciKararGecmisi(SessionHelper.OgrenciID);

            return View(new DanismanimViewModel
            {
                Profil = profil.Veri,
                KararGecmisi = kararlar.Basarili ? kararlar.Veri : new KararGecmisiViewModel()
            });
        }

        // FXB — Öğrencinin haftalık ders programı. SALT OKUMA: yeni hesaplama yok,
        // DB yazma yok. OgrenciID oturumdaki KullaniciID'den türetilir (IDOR koruması).
        [HttpGet]
        public ActionResult Program(int? donemId, bool sadeceOnayli = false)
        {
            int kullaniciId = SessionHelper.KullaniciID;

            var sonuc = _dersProgramiServisi.GetirOgrenciProgrami(kullaniciId, donemId, sadeceOnayli);

            // Dönem seçici seçenekleri (Notlarim ile aynı desen: servis + SelectList).
            var donemListesi = _donemServisi.Listele();
            int? seciliDonem = sonuc.Basarili && sonuc.Veri != null ? sonuc.Veri.DonemID : donemId;
            ViewBag.DonemSecenekleri = new SelectList(
                donemListesi.Basarili ? donemListesi.Veri : new System.Collections.Generic.List<DonemViewModel>(),
                "DonemID", "DonemAd", seciliDonem);
            ViewBag.SadeceOnayli = sadeceOnayli;

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Mesaj;
                return View(new DersProgramiViewModel { BosMu = true });
            }

            return View(sonuc.Veri);
        }
    }
}
