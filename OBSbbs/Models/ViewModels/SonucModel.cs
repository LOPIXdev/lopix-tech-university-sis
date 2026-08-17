using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace DersSecimSistemi.Helpers
{
    public class SonucModel
    {
        public bool Basarili { get; set; }  // İşlem başarılıysa true döner

        public string Mesaj { get; set; }  // Kullanıcıya alert vs. basılacak mesaj

        public string HataKodu { get; set; }  // Hata varsa hata kodunu buraya atarız

        public object Veri { get; set; }   // Her türlü listeyi veya modeli taşıyabilmesi için object verdik

    }
}