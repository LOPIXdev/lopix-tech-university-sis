using System;
using System.Collections.Generic;

namespace OBSbbs.Yora.Models
{
    /// <summary>
    /// <see cref="Services.YoraKosuServisi.SistemiEskiHalineDondur"/> kapanis
    /// ozeti. Bu nesne, 7 golge tablo TRUNCATE edilmeden HEMEN ONCE RAM'de
    /// kurulur ve caller'a DOGRUDAN dondurulur — kalici kaynagi budur, DB'deki
    /// (YoraKosulari.OzetJson) yazim sadece bir durabilite sigortasidir (bkz.
    /// YoraKosuServisi.SistemiEskiHalineDondur XML doc'u).
    /// </summary>
    public class YoraGeriAlmaRaporu
    {
        /// <summary>Kapatilan kosunun kimligi. Zaten Bosta bir sistemde null olabilir.</summary>
        public Guid? KosuID { get; set; }

        /// <summary>Kosu boyunca RAM sayacinda biriken toplam/basarili/hatali islem sayilari.</summary>
        public long ToplamIslem { get; set; }

        public long BasariliIslem { get; set; }

        public long HataliIslem { get; set; }

        /// <summary>YoraTohumServisi.Temizle() basarili oldu mu.</summary>
        public bool TemizlikBasarili { get; set; }

        /// <summary>TRUNCATE'den hemen once olculen, her golge tablonun sildigi satir sayisi.</summary>
        public Dictionary<string, int> SilinenSatirSayilari { get; set; } = new Dictionary<string, int>();

        /// <summary>TRUNCATE sonrasi alinan dogrulama raporu (golge tablolar 0, gercek tablolar degismedi).</summary>
        public YoraDogrulamaRaporu DogrulamaSonrasi { get; set; }
    }
}
