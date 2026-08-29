using System;
using System.Collections.Generic;

namespace OBSbbs.Yeda.Models
{
    /// <summary>
    /// Cift kanalli gozlem katmaninin tek cikti nesnesi: bir soru anindaki
    /// TUM baglam burada birlesir.
    ///   Kanal 1 -> AgKayitlari      (YEDA telemetrisi / HTTP tarafi)
    ///   Kanal 2 -> DenetimKayitlari (AiLogDispatcher / backend is tarafi)
    ///   Destek  -> BilgiParcalari   (RAG egitim seti referanslari)
    /// Ayrica modele hazir sayisal ozet (istatistikler) tasir; boylece model
    /// toplama/ortalama gibi islemleri kendisi yapmak zorunda kalmaz.
    /// Salt POCO: is mantigi icermez, tamamen RAM tabanlidir.
    /// </summary>
    public class GozlemPaketi
    {
        public GozlemPaketi()
        {
            // Listeler ASLA null olmaz; tuketici tarafta null kontrolu gerektirmesin.
            AgKayitlari = new List<TelemetryEntry>();
            DenetimKayitlari = new List<DenetimKaydi>();
            BilgiParcalari = new List<RagChunk>();
            UretimZamani = DateTime.Now;
        }

        /// <summary>YedaSeans.MevcutId() degeri. Oturum yoksa null.</summary>
        public string SeansId { get; set; }

        /// <summary>YedaSeans.MevcutRol() degeri (simule edilen rol). Yoksa null.</summary>
        public string SimuleRol { get; set; }

        /// <summary>Paketin toplandigi an.</summary>
        public DateTime UretimZamani { get; set; }

        /// <summary>Telemetri kayitlari, EN YENI USTTE.</summary>
        public List<TelemetryEntry> AgKayitlari { get; set; }

        /// <summary>Backend denetim loglari, EN YENI USTTE. Cozulemeyenler de dahildir.</summary>
        public List<DenetimKaydi> DenetimKayitlari { get; set; }

        /// <summary>RAG aramasindan donen egitim seti parcalari. Soru bossa bos kalir.</summary>
        public List<RagChunk> BilgiParcalari { get; set; }

        /// <summary>Kullanicinin sordugu ham soru (bos olabilir).</summary>
        public string KullaniciSorusu { get; set; }

        // ------------------------------------------------------------------
        // Istatistik ozeti (AgKayitlari uzerinden hesaplanir)
        // ------------------------------------------------------------------

        /// <summary>Seanstaki toplam istek sayisi.</summary>
        public int ToplamIstek { get; set; }

        /// <summary>Ortalama istek suresi (ms). Kayit yoksa 0.</summary>
        public double OrtalamaSureMs { get; set; }

        /// <summary>En yavas istegin suresi (ms). Kayit yoksa 0.</summary>
        public long EnYavasSureMs { get; set; }

        /// <summary>En yavas istegin route'u. Kayit yoksa null.</summary>
        public string EnYavasRoute { get; set; }

        /// <summary>Durum kodu 400+ olan veya hata mesaji tasiyan istek sayisi.</summary>
        public int HataliIstekSayisi { get; set; }

        /// <summary>HTTP metodu POST olan istek sayisi.</summary>
        public int PostSayisi { get; set; }
    }
}
