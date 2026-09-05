using System;
using System.Collections.Generic;

namespace OBSbbs.Yora.Models
{
    /// <summary>
    /// Bir senaryo calistirmasinin sonuc kunyesi. <see cref="Core.YoraSenaryoMotoru"/>
    /// tarafindan hem ekrana (SignalR "senaryo" olayi) hem de kapanis raporunun
    /// girdisi olarak kullanilir.
    /// <para>
    /// <see cref="FazKodu"/> senaryo govdesi tarafindan DOLDURULMAZ: motor bunu
    /// <see cref="Core.YoraFazKatalogu"/>'ndan otomatik cozer (CLAUDE_YORA.md
    /// Bolum 9 — determinizm kurali, AI'ya/senaryoya faz numarasi sordurulmaz).
    /// </para>
    /// </summary>
    public sealed class YoraSenaryoSonucu
    {
        /// <summary>Senaryo basariyla mi tamamlandi (govdesi cöktüyse motor bunu false yapar).</summary>
        public bool Basarili { get; set; }

        /// <summary><see cref="Core.IYoraSenaryo.Kod"/> ile ayni; motor tarafindan otomatik doldurulur.</summary>
        public string Kod { get; set; }

        /// <summary><see cref="Core.IYoraSenaryo.Ad"/> ile ayni; motor tarafindan otomatik doldurulur.</summary>
        public string Ad { get; set; }

        public DateTime BaslangicUtc { get; set; }

        public DateTime BitisUtc { get; set; }

        public long SureMs { get; set; }

        /// <summary>Ekranda madde madde gosterilecek bulgular. ASLA null degildir.</summary>
        public List<string> Bulgular { get; set; } = new List<string>();

        /// <summary>Senaryoya ozel ham olculmus degerler (JSON). Kapanis raporunun girdisidir.</summary>
        public string OlcumlerJson { get; set; }

        /// <summary>Katalogdan otomatik cozulen faz kodu (orn. "FC-9.3"). Senaryo govdesi bunu YAZMAZ.</summary>
        public string FazKodu { get; set; }

        /// <summary>Basarisizsa hata mesaji; basarili sonucta null.</summary>
        public string HataMesaji { get; set; }
    }
}
