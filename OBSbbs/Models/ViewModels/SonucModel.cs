using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace OBSbbs.Helpers
{
    // Eski yapıyı koruyan ve yeni statik metotlar eklenen temel sınıf
    public class SonucModel
    {
        public bool Basarili { get; set; }
        public string Mesaj { get; set; }
        public string HataKodu { get; set; }
        public object Veri { get; set; }

        public static SonucModel BasariliSonuc(string mesaj = "")
        {
            return new SonucModel { Basarili = true, Mesaj = mesaj };
        }

        public static SonucModel HataSonuc(string mesaj)
        {
            return new SonucModel { Basarili = false, Mesaj = mesaj };
        }
    }

    // Faz 4 (BolumServisi vb.) için eklenen Generic Versiyon
    public class SonucModel<T> : SonucModel
    {
        public new T Veri { get; set; } // Temel sınıftaki object Veri'yi ezer

        public static SonucModel<T> BasariliSonuc(T veri, string mesaj = "")
        {
            return new SonucModel<T> { Basarili = true, Mesaj = mesaj, Veri = veri };
        }

        public static new SonucModel<T> HataSonuc(string mesaj)
        {
            return new SonucModel<T> { Basarili = false, Mesaj = mesaj };
        }
    }
}