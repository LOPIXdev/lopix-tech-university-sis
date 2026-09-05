using System;

namespace OBSbbs.Yora.Models
{
    /// <summary>
    /// Canli spikerin TEK girdi birimi: bir yayin penceresinde (bkz.
    /// <c>YoraAyar.CanliPencereSn</c>) biriken telemetri orneklerinin ozeti.
    /// Hem AI cagrisinin (Katman 1) hem yerel sablon ureticinin (Katman 2)
    /// girdisi AYNI bu nesnedir; boylece iki katman ayni gercekligi anlatir.
    /// <para>
    /// <b>Bolum 6 sozlesmesi:</b> bu nesnedeki her <c>null</c> "O DEGER
    /// OLCULEMEDI" demektir ve ekranda "—" olarak gosterilir; sifir ASLA
    /// uydurulmaz. Cagiran taraf (spiker servisi) null alanlari AI'ya HIC
    /// GONDERMEZ, yerel sablon da o alani kullanan cumleyi SECMEZ.
    /// </para>
    /// <para>
    /// <b>Sifir gercek bir olcumdur:</b> <see cref="HataSayisi"/> ve
    /// <see cref="IslemSaniyedeOrtalama"/> icin 0 degeri "olculmedi" degil,
    /// "gercekten hicbir sey olmadi" anlamina gelir (bkz.
    /// <c>YoraTelemetriServisi</c> "Sifir islemli pencere").
    /// </para>
    /// Salt POCO'dur: is kurali icermez, DB'ye dokunmaz.
    /// </summary>
    public sealed class YoraPencereOzeti
    {
        /// <summary>Ozetin ait oldugu kosu. Kosu yoksa null.</summary>
        public Guid? KosuId { get; set; }

        /// <summary>Pencerenin baslangic/bitis anlari (UTC).</summary>
        public DateTime BaslangicUtc { get; set; }

        /// <summary>Bkz. <see cref="BaslangicUtc"/>.</summary>
        public DateTime BitisUtc { get; set; }

        /// <summary>Pencerenin uzunlugu, saniye (yapilandirmadan gelir, olcum degildir).</summary>
        public int PencereSn { get; set; }

        /// <summary>
        /// Bu pencerede toplanan telemetri orneği sayisi. 0 ise pencere
        /// TAMAMEN olcumsuzdur: spiker hicbir sey yayinlamaz (Katman 3).
        /// </summary>
        public int OrnekSayisi { get; set; }

        // --- Eszamanlilik (GERCEK OLCUM) ---

        /// <summary>Pencerenin ILK ornegindeki eszamanli kullanici sayisi.</summary>
        public int? EszamanliBaslangic { get; set; }

        /// <summary>Pencerenin SON ornegindeki eszamanli kullanici sayisi.</summary>
        public int? EszamanliBitis { get; set; }

        // --- Islem hizi (GERCEK OLCUM) ---

        /// <summary>
        /// Penceredeki saniyelik islem sayilarinin ortalamasi (islem/sn).
        /// 0 gercek bir olcumdur: o pencerede hicbir islem tamamlanmadi.
        /// </summary>
        public decimal? IslemSaniyedeOrtalama { get; set; }

        // --- Gecikme ---

        /// <summary>
        /// Penceredeki ISLEM GORMUS orneklerin ortalama gecikmesi (ms).
        /// Hic islem tamamlanmadiysa null (0 islemli pencerenin "0 ms"
        /// degeri bir olcum DEGILDIR, bkz. YoraTelemetriServisi).
        /// </summary>
        public int? OrtalamaGecikmeMs { get; set; }

        /// <summary>
        /// <see cref="OrtalamaGecikmeMs"/>'in BIR ONCEKI pencereye gore
        /// farki (ms). Iki pencereden biri olculemediyse null.
        /// Pozitif = yavasladi, negatif = hizlandi.
        /// </summary>
        public int? GecikmeDegisimMs { get; set; }

        /// <summary>
        /// Penceredeki saniyelik P95 olcumlerinin EN YUKSEGI (ms).
        /// <b>Yeniden hesaplanmis bir yuzdelik DEGILDIR</b> — ham sureler
        /// pencere sonunda artik elde olmadigi icin, olculmus 1 saniyelik
        /// P95'lerin en kotusu secilir (pencerenin "en kotu saniyesi").
        /// Hic P95 olculmediyse null.
        /// </summary>
        public int? P95GecikmeMs { get; set; }

        // --- Kapasite (GERCEK OLCUM) ---

        /// <summary>
        /// Pencerenin SON ornegindeki islem kapisi dolulugu (%).
        /// <b>SQL Server connection pool'u DEGILDIR</b>; YORA'nin kendi DB
        /// kapisinin doluluk oranidir (bkz.
        /// <c>YoraTelemetriServisi.EkranEtiketiHavuzKullanim</c>).
        /// </summary>
        public decimal? IslemKapisiYuzde { get; set; }

        /// <summary>Pencerenin SON ornegindeki kuyruk derinligi (DB kapisinda bekleyen).</summary>
        public int? KuyrukDerinligi { get; set; }

        /// <summary>Pencerenin SON ornegindeki CPU kullanimi (%). Olculemediyse null.</summary>
        public decimal? CpuYuzde { get; set; }

        // --- Olaylar ---

        /// <summary>
        /// Pencerede uretilen Seviye&gt;=3 (hata/kritik) log sayisi. Kaynak:
        /// <c>YoraLogServisi</c>'nin RAM tamponu; 0 gercek bir olcumdur.
        /// </summary>
        public int HataSayisi { get; set; }

        /// <summary>
        /// Pencere boyunca artan kumulatif deadlock/timeout sayacinin
        /// penceredeki ARTISI. Olculemediyse null.
        /// </summary>
        public int? DeadlockArtisi { get; set; }

        /// <summary>
        /// 0-3 alarm seviyesi (CPU / islem kapisi / P95 esiklerinin en kotusu).
        /// Hicbir sinyal olculemediyse null — 0 uydurulmaz.
        /// </summary>
        public int? AlarmSeviyesi { get; set; }

        // --- Senaryo (KODDAN gelir, AI'ya URETTIRILMEZ) ---

        /// <summary>
        /// Pencerede calisan senaryonun kodu (orn "KONTENJAN_YARISI"),
        /// yoksa null. Log kayitlarindan okunur, tahmin edilmez.
        /// </summary>
        public string SenaryoKodu { get; set; }

        /// <summary>
        /// <see cref="SenaryoKodu"/>'nun <c>YoraFazKatalogu</c>'ndan gelen
        /// faz etiketi (orn "(FC-9.3 Live Test)"). Katalogda yoksa bos
        /// string — CLAUDE_YORA.md Bolum 9 geregi yanlis etiket basmaktansa
        /// hic basilmaz ve AI'ya faz numarasi SORDURULMAZ.
        /// </summary>
        public string SenaryoFazEtiketi { get; set; }

        /// <summary>
        /// Penceredeki en yuksek seviyeli log kaydinin BR kodu (orn "BR-08"),
        /// yoksa null. AI'ya yalnizca VERILIR; urettirilmez.
        /// </summary>
        public string BrKodu { get; set; }

        /// <summary>
        /// Ozette yorumlanabilir en az bir olcum var mi? Pencerede hic ornek
        /// yoksa false doner ve spiker SUSAR (Katman 3).
        /// </summary>
        public bool OlcumVarMi
        {
            get { return OrnekSayisi > 0; }
        }
    }
}
