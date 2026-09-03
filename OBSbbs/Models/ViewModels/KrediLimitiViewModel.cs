using OBSbbs.Ortak;

namespace OBSbbs.Models.ViewModels
{
    // FXB7 — Öğrencinin GNO'suna göre hesaplanan kredi limiti kademesi.
    //
    // Bu model SADECE hesap sonucunu taşır; içinde iş kuralı yoktur.
    // TabanLimit her zaman Ayarlar.MaksimumKredi'nin ham değeridir — YAZA bu ayarı
    // değiştirdiğinde dört kademe birlikte kayar.
    public class KrediLimitiViewModel
    {
        public int OgrenciID { get; set; }

        // Hesaba esas alınan GNO. null ise öğrencinin okunabilir bir dönem özeti yoktur.
        public decimal? Gno { get; set; }

        public KrediKademesi Kademe { get; set; }

        // Kademenin ekranda gösterilecek Türkçe adı ("Üstün Başarı" gibi).
        public string KademeAd { get; set; }

        // Ayarlar.MaksimumKredi ham değeri (kademe düzeltmesi uygulanmamış).
        public int TabanLimit { get; set; }

        // Kademe düzeltmesi: +6 / -6 / 0.
        public int Duzeltme { get; set; }

        // Uygulanacak nihai limit. Sabitler.KREDI_LIMITI_TABAN alt sınırı uygulanmıştır.
        public int EtkinLimit { get; set; }

        // Öğrenciye gösterilecek Türkçe açıklama.
        public string Aciklama { get; set; }

        // false = yeni kayıt; öğrencinin okunabilir bir GNO'su yok.
        public bool GnoBazliMi { get; set; }
    }
}
