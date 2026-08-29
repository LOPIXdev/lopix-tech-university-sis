using Newtonsoft.Json;
using System;

namespace OBSbbs.Yeda.Models
{
    /// <summary>
    /// Tek bir HTTP istegine ait telemetri kaydi. Tamamen RAM tabanlidir;
    /// veritabaniyla, EF ile veya herhangi bir kalicilik katmaniyla iliskisi yoktur.
    /// Salt POCO: is mantigi icermez, Newtonsoft.Json ile serialize edilebilir.
    /// </summary>
    public class TelemetryEntry
    {
        /// <summary>Guid("N") ilk 8 karakter; istemcide satir anahtari.</summary>
        public string Id { get; set; }

        /// <summary>YedaSeans.MevcutId() degeri.</summary>
        public string SeansId { get; set; }

        /// <summary>Istek baslangici (DateTime.Now).</summary>
        public DateTime Zaman { get; set; }

        public string Controller { get; set; }

        public string Action { get; set; }

        /// <summary>"/OgrenciDers/Sec" biciminde tam yol.</summary>
        public string Route { get; set; }

        /// <summary>GET / POST.</summary>
        public string HttpMetodu { get; set; }

        /// <summary>200, 302, 403, 500 ...</summary>
        public int DurumKodu { get; set; }

        /// <summary>Stopwatch.ElapsedMilliseconds.</summary>
        public long SureMs { get; set; }

        public string Ip { get; set; }

        public bool AjaxMi { get; set; }

        /// <summary>Maskelenmis action parametreleri, formatli JSON.</summary>
        public string ParametrelerJson { get; set; }

        /// <summary>YedaSeans.MevcutRol() degeri.</summary>
        public string SimuleRol { get; set; }

        /// <summary>Exception varsa mesaji, yoksa null.</summary>
        public string HataMesaji { get; set; }

        /// <summary>
        /// AJAX action'larinin dondurdugu is kurali sonucu.
        /// Yalnizca sonuc bir <c>JsonResult</c> ise ve Data nesnesinde
        /// hem "Basarili" (bool) hem "Mesaj" (string) ozellikleri varsa
        /// (SonucModel deseni) doldurulur; aksi halde null.
        /// Bicim: <c>"Basarili: false | Mesaj: [BR-07] Saat Çakışması: ..."</c>
        /// </summary>
        public string IsSonucu { get; set; }

        /// <summary>
        /// Durum kodu sinifi: 2xx-&gt;"basarili", 3xx-&gt;"yonlendirme",
        /// 4xx-&gt;"istemciHatasi", 5xx-&gt;"sunucuHatasi", diger-&gt;"bilinmiyor".
        /// </summary>
        public string DurumSinifi
        {
            get
            {
                if (DurumKodu >= 200 && DurumKodu < 300) return "basarili";
                if (DurumKodu >= 300 && DurumKodu < 400) return "yonlendirme";
                if (DurumKodu >= 400 && DurumKodu < 500) return "istemciHatasi";
                if (DurumKodu >= 500 && DurumKodu < 600) return "sunucuHatasi";
                return "bilinmiyor";
            }
        }

        /// <summary>
        /// Sure sinifi: &lt;100ms-&gt;"hizli", &lt;500ms-&gt;"normal",
        /// &lt;1500ms-&gt;"yavas", diger-&gt;"kritik".
        /// </summary>
        public string HizSinifi
        {
            get
            {
                if (SureMs < 100) return "hizli";
                if (SureMs < 500) return "normal";
                if (SureMs < 1500) return "yavas";
                return "kritik";
            }
        }
    }
}
