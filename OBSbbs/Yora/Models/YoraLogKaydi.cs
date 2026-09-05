using System;

namespace OBSbbs.Yora.Models
{
    /// <summary>
    /// <c>dbo.YoraKosuLoglari</c> tablosunun kolonlariyla birebir POCO
    /// (bkz. Yora/Sql/FFB1_YoraGolgeSema.sql, TABLO 6). LogID identity oldugu
    /// icin burada tasinmaz; toplu yazma sirasinda veritabani uretir.
    /// </summary>
    public class YoraLogKaydi
    {
        /// <summary>Kaydin ait oldugu simulasyon kosusu.</summary>
        public Guid KosuID { get; set; }

        /// <summary>Olayin UTC zaman damgasi (milisaniye hassasiyetli).</summary>
        public DateTime ZamanUtc { get; set; }

        /// <summary>1=Bilgi(yesil), 2=Uyari(sari), 3=Hata(kirmizi), 4=Kritik.</summary>
        public byte Seviye { get; set; }

        /// <summary>orn "9.3". YoraFazKatalogu'ndan gelir; bulunamazsa null.</summary>
        public string FazKodu { get; set; }

        /// <summary>orn "KONTENJAN_YARISI". YoraFazKatalogu'nun anahtaridir.</summary>
        public string SenaryoKodu { get; set; }

        /// <summary>orn "BR-08". Is kurali reddi degilse null.</summary>
        public string BrKodu { get; set; }

        /// <summary>Golge ogrencinin numarasi. Ilgisizse null.</summary>
        public string OgrenciNo { get; set; }

        /// <summary>Golge dersin kodu. Ilgisizse null.</summary>
        public string DersKodu { get; set; }

        /// <summary>Ekranda/logda gosterilecek insan okunur mesaj. NOT NULL.</summary>
        public string Mesaj { get; set; }

        /// <summary>Olculen sure, ms. Olculmediyse null (Bolum 6: "—" gosterilir).</summary>
        public int? SureMs { get; set; }
    }
}
