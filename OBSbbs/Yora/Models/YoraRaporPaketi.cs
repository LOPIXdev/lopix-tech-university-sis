using System;
using System.Collections.Generic;

namespace OBSbbs.Yora.Models
{
    /// <summary>
    /// Bir simulasyon kosusunun TUM hikayesini tek nesnede tasiyan POCO
    /// (FFB 6.1). AI cagrisi YOKTUR: bu paket yalnizca Yora golge tablolarindan
    /// OKUNAN ve HESAPLANAN olgulari tutar; serbest metin/rapor uretimi FFB 6.2,
    /// Notion ve ekran FFB 6.3 isidir.
    /// <para>
    /// <b>Gerceklik sozlesmesi (CLAUDE_YORA.md Bolum 6):</b> hesaplanamayan her
    /// metrik <c>null</c> birakilir, 0 YAZILMAZ. Ekran bu alanlari "—" gosterir.
    /// </para>
    /// <para>
    /// <b>Uretim sirasi (KRITIK):</b> <see cref="Services.YoraRaporPaketiServisi.Uret"/>
    /// golge tablolardan okur; bu yuzden golge dunya TEMIZLENMEDEN (TRUNCATE
    /// edilmeden) ONCE cagrilmalidir. Temizlikten sonra cagrilirsa paket bostur.
    /// </para>
    /// </summary>
    public sealed class YoraRaporPaketi
    {
        // =====================================================================
        // KUNYE
        // =====================================================================

        public Guid KosuID { get; set; }
        public DateTime? BaslangicUtc { get; set; }
        public DateTime? BitisUtc { get; set; }

        /// <summary>Kosu suresi (sn). Baslangic/bitis bilinemiyorsa null.</summary>
        public double? ToplamSureSn { get; set; }

        public string SenaryoAdi { get; set; }
        public int? OperatorKullaniciID { get; set; }
        public string MakineAdi { get; set; }
        public string YoraSurumu { get; set; }

        // =====================================================================
        // YUK OZETI
        // =====================================================================

        /// <summary>Kosu boyunca olculen en yuksek anlik eszamanli sanal kullanici sayisi.</summary>
        public int? MaksEszamanli { get; set; }

        /// <summary>Zaman serisi ornekleri uzerinden ortalama eszamanlilik.</summary>
        public double? OrtalamaEszamanli { get; set; }

        public long ToplamIslem { get; set; }
        public long BasariliIslem { get; set; }
        public long HataliIslem { get; set; }

        /// <summary>BasariliIslem / ToplamIslem (0..1). ToplamIslem 0 ise null.</summary>
        public double? BasariOrani { get; set; }

        // =====================================================================
        // PERFORMANS
        // =====================================================================

        public decimal? MaksTps { get; set; }
        public decimal? OrtalamaTps { get; set; }

        /// <summary>
        /// Trafikli (IslemSaniyede &gt; 0) saniyelik orneklerin OrtalamaGecikmeMs
        /// degerlerinin en dusugu. Ham islem suresi kalici tutulmadigi icin bu
        /// "en dusuk saniyelik ortalama"dir, tekil en hizli islem DEGILDIR.
        /// </summary>
        public int? MinGecikmeMs { get; set; }

        public int? OrtalamaGecikmeMs { get; set; }

        /// <summary>Serideki en yuksek saniyelik P95 (yoksa en yuksek saniyelik ortalama).</summary>
        public int? MaksGecikmeMs { get; set; }

        /// <summary>Trafikli orneklerin saniyelik ortalama gecikme dagilimi uzerinden 95. yuzdelik.</summary>
        public int? P95GecikmeMs { get; set; }

        /// <summary>Ayni dagilim uzerinden 99. yuzdelik. En az 20 trafikli ornek yoksa null (anlamsiz).</summary>
        public int? P99GecikmeMs { get; set; }

        /// <summary>
        /// NULL: kuyruk derinligi YoraMetrikOrnekleri semasinda tutulmuyor
        /// (yalnizca RAM/SignalR anlik goruntusunde), kapanis serisine girmiyor.
        /// </summary>
        public int? MaksKuyrukDerinligi { get; set; }

        /// <summary>Kosu boyunca kumulatif deadlock/timeout sayaci (serideki en yuksek deger).</summary>
        public int? ToplamDeadlock { get; set; }

        /// <summary>Olculebildiyse en yuksek CPU %'si; PerformanceCounter erisilemezse null.</summary>
        public decimal? MaksCpuYuzde { get; set; }

        // =====================================================================
        // ZAMAN SERISI OZETI
        // =====================================================================

        /// <summary>
        /// Ham 600 satir DEGIL: kosu N esit dilime bolunur (N = 12) ve her dilim
        /// icin ortalama eszamanli/tps/gecikme verilir.
        /// <para>
        /// <b>GEREKCE:</b> modele (FFB 6.2) ham zaman serisini vermek baglam
        /// penceresini doldurur ve analiz kalitesini DUSURUR; egilim ozeti hem
        /// daha kompakt hem de daha isabetli sonuc verir.
        /// </para>
        /// </summary>
        public List<YoraZamanDilimi> ZamanSerisiOzeti { get; set; } = new List<YoraZamanDilimi>();

        // =====================================================================
        // HATA DAGILIMI
        // =====================================================================

        /// <summary>BR kodu bazinda log sayimi (orn. "BR-04": 132, "BR-08": 47).</summary>
        public Dictionary<string, int> HataBrDagilimi { get; set; } = new Dictionary<string, int>();

        /// <summary>Seviye bazinda log sayimi ("1"=bilgi, "2"=uyari/BR reddi, "3"=hata, "4"=kritik).</summary>
        public Dictionary<string, int> HataSeviyeDagilimi { get; set; } = new Dictionary<string, int>();

        /// <summary>En sik gorulen 5 uyari/hata/kritik mesaji + sayilari.</summary>
        public List<YoraHataMesajOzeti> EnSikHatalar { get; set; } = new List<YoraHataMesajOzeti>();

        // =====================================================================
        // SENARYO SONUCLARI
        // =====================================================================

        /// <summary>
        /// Bu kosuda calistirilan senaryolarin sonuclari (bulgular ve
        /// OlcumlerJson dahil). Kaynak: <see cref="Services.YoraRaporPaketiServisi.SenaryoSonucuKaydet"/>
        /// ile toplanan RAM tamponu.
        /// </summary>
        public List<YoraSenaryoSonucu> SenaryoSonuclari { get; set; } = new List<YoraSenaryoSonucu>();

        // =====================================================================
        // GUVENLIK
        // =====================================================================

        /// <summary>Guvenlik senaryolarinin urettigi reddedilen deneme (log) sayisi. Guvenlik senaryosu yoksa null.</summary>
        public int? ReddedilenDenemeSayisi { get; set; }

        /// <summary>Reddedilen denemelerin senaryo/tip bazinda dagilimi.</summary>
        public Dictionary<string, int> ReddedilenTipDagilimi { get; set; } = new Dictionary<string, int>();

        /// <summary>
        /// Guvenlik senaryolarinin cekirdek uzerinde urettigi GERCEK IslemLoglari
        /// kayit sayisi (senaryolarin OlcumlerJson.denetim.yeniKayitSayisi
        /// toplami). Olculemezse null.
        /// </summary>
        public int? UretilenIslemLoglariKaydi { get; set; }

        // =====================================================================
        // BUTUNLUK KANITI (gercek tablolara dokunulmadi)
        // =====================================================================

        /// <summary>Kosu baslangicinda alinan salt-okuma anligoruntu (YoraKosuServisi._kosuTabani).</summary>
        public YoraDogrulamaRaporu DogrulamaTabani { get; set; }

        /// <summary>Paket uretilirken (temizlikten ONCE) alinan salt-okuma dogrulama raporu.</summary>
        public YoraDogrulamaRaporu DogrulamaAnlik { get; set; }

        /// <summary>
        /// Golge dunya TRUNCATE edildikten SONRA alinan dogrulama raporu. Paket
        /// ilk donduruldugunda null olur; <see cref="Services.YoraKosuServisi.SistemiEskiHalineDondur"/>
        /// temizlikten sonra doldurup paketi tekrar dondurur.
        /// </summary>
        public YoraDogrulamaRaporu DogrulamaSonrasi { get; set; }

        /// <summary>
        /// Gercek tablo sayilarinin taban ile anlik arasindaki farki (hepsi 0
        /// olmali). Anahtarlar: DersSecimleriSatirSayisi, DerslerDoluKontenjanToplami,
        /// IslemLoglariSatirSayisi.
        /// </summary>
        public Dictionary<string, long> GercekTabloFarki { get; set; } = new Dictionary<string, long>();

        // =====================================================================
        // ORTAM
        // =====================================================================

        /// <summary>Rapor "hangi sinirlar altinda olculdu" diyebilsin diye ortam kunyesi.</summary>
        public YoraOrtamKunyesi Ortam { get; set; }

        // =====================================================================
        // DUSURULEN KAYIT (veri kaybini gizleme — Bolum 6)
        // =====================================================================

        /// <summary>Log kuyrugu tasmasi nedeniyle hic DB'ye ulasamadan dusurulen kayit sayisi.</summary>
        public long DusurulenLogKaydiSayisi { get; set; }

        // =====================================================================
        // META
        // =====================================================================

        public DateTime UretimUtc { get; set; }

        /// <summary>Diske yazildiysa dosya adi (yeniden dondurmede ayni dosya guncellenir).</summary>
        public string DiskDosyaAdi { get; set; }

        /// <summary>Uretim sirasinda alinan kararlar / eksik olculen alanlarin gerekceleri.</summary>
        public List<string> UretimNotlari { get; set; } = new List<string>();
    }

    /// <summary>Zaman serisi ozetinin tek dilimi (kosu 12 esit parcaya bolunur).</summary>
    public sealed class YoraZamanDilimi
    {
        public int Sira { get; set; }
        public DateTime BaslangicUtc { get; set; }
        public DateTime BitisUtc { get; set; }

        public double? OrtalamaEszamanli { get; set; }
        public decimal? OrtalamaTps { get; set; }
        public double? OrtalamaGecikmeMs { get; set; }

        /// <summary>NULL: kuyruk derinligi kalici seride tutulmuyor (bkz. <see cref="YoraRaporPaketi.MaksKuyrukDerinligi"/>).</summary>
        public double? OrtalamaKuyruk { get; set; }

        /// <summary>Bu dilime dusen kalici telemetri ornegi sayisi (0 olabilir).</summary>
        public int OrnekSayisi { get; set; }
    }

    /// <summary>En sik gorulen bir log mesajinin ozeti.</summary>
    public sealed class YoraHataMesajOzeti
    {
        public string Mesaj { get; set; }
        public int Sayi { get; set; }

        /// <summary>Bu mesajin gorulen en dusuk seviyesi (1..4).</summary>
        public byte Seviye { get; set; }
    }

    /// <summary>Kosunun hangi sinirlar altinda olculdugunu tasiyan ortam kunyesi.</summary>
    public sealed class YoraOrtamKunyesi
    {
        public int MaksimumEszamanli { get; set; }
        public int MaksimumDbEszamanli { get; set; }
        public int KumandaTavani { get; set; }

        /// <summary>connectionString'ten okunabildiyse Max Pool Size; yoksa null.</summary>
        public int? MaxPoolSize { get; set; }

        public int TickHz { get; set; }
    }
}
