using System;

namespace OBSbbs.Yora.Models
{
    /// <summary>
    /// Bir kosunun KAPANIS RAPORU (FFB 6.2). Icerik markdown metindir; bu tip
    /// yalnizca metni ve metnin KUNYESINI tasir.
    /// <para>
    /// <b>Kaynak etiketi ZORUNLUDUR</b> (CLAUDE_YORA.md Bolum 8): rapor bir AI
    /// ciktisi mi (<see cref="Kaynak"/> = "ai") yoksa yerel kural tabanli
    /// uretici mi (<see cref="Kaynak"/> = "yerel") urettigi ekranda ve dosyada
    /// AYIRT EDILEBILIR olmalidir. AI ciktisi bir METRIK degil, bir YORUMDUR.
    /// </para>
    /// <para>
    /// Uretimin kendisi <see cref="Services.YoraAnalizServisi"/>'nin isidir ve
    /// IKI KATMANLIDIR: LLM basarisiz olursa yerel analist devreye girer.
    /// Ucuncu katman (sessizlik) YOKTUR — sunumun kapanisi bos kalamaz.
    /// </para>
    /// </summary>
    public sealed class YoraAnalizSonucu
    {
        /// <summary>Raporun ait oldugu kosu.</summary>
        public Guid KosuID { get; set; }

        /// <summary>Raporun tam metni (markdown). ASLA bos donmez.</summary>
        public string Markdown { get; set; }

        /// <summary>"ai" | "yerel". Bkz. sinif dokumantasyonu — ZORUNLU alandir.</summary>
        public string Kaynak { get; set; }

        /// <summary>
        /// AI ciktisiysa kullanilan model adi (Yora.Ai.RaporModel &rarr;
        /// Yeda.Ai.Model). Yerel uretimde <c>null</c> — koda gomulu model adi
        /// YASAK oldugu icin burada da uydurulmaz.
        /// </summary>
        public string ModelAdi { get; set; }

        /// <summary>Uretimin OLCULEN suresi (ms), AI cagrisi dahil.</summary>
        public long UretimSureMs { get; set; }

        /// <summary>
        /// Modele gonderilen istem metninin karakter sayisi. AI hic
        /// cagrilmadiysa da doldurulur (istem yine kurulur); tavani
        /// <c>Yora.RaporMaksKarakter</c>'dir.
        /// </summary>
        public int KullanilanKarakterSayisi { get; set; }

        /// <summary>Uretim ani (UTC).</summary>
        public DateTime UretimUtc { get; set; }

        /// <summary>Diske yazildiysa dosya adi (paketin yanina, .md olarak).</summary>
        public string DiskDosyaAdi { get; set; }

        /// <summary>
        /// Katman 2'ye (yerel analist) DUSULDUYSE sebebi (zaman asimi / kota /
        /// yapilandirma / bicim). AI basariliysa <c>null</c>. Bu alan ekranda
        /// gosterilmek zorunda degildir ama gizlenmez de: "yerel" etiketinin
        /// NEDENINI tasir.
        /// </summary>
        public string DususSebebi { get; set; }
    }
}
