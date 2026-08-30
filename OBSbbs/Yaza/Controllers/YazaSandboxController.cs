using System;
using System.Web.Mvc;
using OBSbbs.Yaza.Core;
using OBSbbs.Yaza.Models;

namespace OBSbbs.Yaza.Controllers
{
    /// <summary>
    /// Test (sandbox) oturumunun ogrenciye gosterilen inis sayfasi.
    /// <para>
    /// <b>Bilincli olarak [YazaYetki] KOYULMAZ:</b> sandbox'i test eden kisi
    /// ogrenci olarak giris yapmis olacak, YAZA yetkisi olmayacak. Bu controller
    /// yalnizca aktif bir test oturumu varsa ANLAMLI bilgi gosterir; kendisi
    /// hicbir ayari degistirmez, hicbir DB yazmasi yapmaz.
    /// </para>
    /// </summary>
    public class YazaSandboxController : Controller
    {
        /// <summary>
        /// Aktif test oturumu varsa ozet + geri sayim + gercek ekran baglantilarini,
        /// yoksa basit bir bilgi sayfasi gosterir. Hicbir public action exception
        /// sizdirmaz.
        /// </summary>
        [AllowAnonymous]
        [HttpGet]
        public ActionResult Index()
        {
            try
            {
                bool aktif = YazaSandboxDurum.Aktif;

                if (!aktif)
                {
                    return View("SandboxYok");
                }

                string anahtar = YazaSandboxDurum.AktifAnahtar;
                YazaAyarTanim tanim = null;
                try
                {
                    tanim = YazaKatalog.Bul(anahtar);
                }
                catch
                {
                    // katalog erisilemezse baslik yerine anahtar gosterilir
                }

                YazaSandboxOzetModel model = new YazaSandboxOzetModel
                {
                    Anahtar = anahtar,
                    Baslik = (tanim != null && !string.IsNullOrWhiteSpace(tanim.Baslik))
                        ? tanim.Baslik
                        : anahtar,
                    EskiDeger = YazaSandboxDurum.EskiDeger,
                    YeniDeger = YazaSandboxDurum.YeniDeger,
                    KalanSaniye = YazaSandboxDurum.KalanSaniye
                };

                return View("Index", model);
            }
            catch (Exception)
            {
                // Bu ekran ogrenciye gorunur; sari hata sayfasi ASLA cikmamali.
                return View("SandboxYok");
            }
        }
    }

    /// <summary>Index.cshtml icin sade goruntu modeli.</summary>
    public class YazaSandboxOzetModel
    {
        public string Anahtar { get; set; }
        public string Baslik { get; set; }
        public string EskiDeger { get; set; }
        public string YeniDeger { get; set; }
        public int KalanSaniye { get; set; }
    }
}
