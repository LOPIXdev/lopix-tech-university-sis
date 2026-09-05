using System.Collections.Generic;

namespace OBSbbs.Yora.Models
{
    /// <summary>
    /// <see cref="Services.YoraKosuServisi.DogrulamaRaporu"/> icin salt-okuma
    /// sonucu. Gercek tablolara TEK SATIR bile yazilmadigini jüriye
    /// KANITLAMAK icindir (CLAUDE_YORA.md Bolum 4 ve 6).
    /// </summary>
    public class YoraDogrulamaRaporu
    {
        /// <summary>Gercek DersSecimleri tablosunun toplam satir sayisi (SADECE okunur).</summary>
        public int DersSecimleriSatirSayisi { get; set; }

        /// <summary>Gercek Dersler tablosundaki DoluKontenjan toplami (SADECE okunur).</summary>
        public int DerslerDoluKontenjanToplami { get; set; }

        /// <summary>Gercek IslemLoglari tablosunun toplam satir sayisi (SADECE okunur).</summary>
        public int IslemLoglariSatirSayisi { get; set; }

        /// <summary>7 golge tablonun her birinin o anki satir sayisi (tablo adi -> sayi).</summary>
        public Dictionary<string, int> GolgeTabloSatirSayilari { get; set; } = new Dictionary<string, int>();
    }
}
