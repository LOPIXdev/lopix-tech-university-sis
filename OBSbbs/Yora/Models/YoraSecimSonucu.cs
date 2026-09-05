namespace OBSbbs.Yora.Models
{
    /// <summary>
    /// <see cref="Services.YoraSimSecimServisi.SimDersSec"/> sonucunun tek satirlik
    /// kunyesi. Gercek <c>DersSecimServisi.DersSec</c> yalnizca bir mesaj dondurur;
    /// golge ikiz bunun yaninda telemetri icin gereken ALANLARI da dondurur cunku
    /// simulasyon yolunda DenetimHelper CAGRILMAZ (CLAUDE_YORA.md Bolum 5) ve log
    /// satirini cagiran taraf (FFB 2.2) TOPLU olarak YoraKosuLoglari'na yazar.
    /// <para>
    /// <b>Gerceklik sozlesmesi (Bolum 6):</b> olculmemis hicbir alan uydurulmaz.
    /// Olculemeyen sayisal alanlar <c>null</c> birakilir (ekranda "—" gosterilir),
    /// sifir/tahmini deger YAZILMAZ. <see cref="KalanKontenjan"/> bu yuzden
    /// nullable'dir: atomik sinira ulasilmadan reddedilen bir istekte kontenjanin
    /// o andaki degeri OLCULMEMISTIR.
    /// </para>
    /// </summary>
    public class YoraSecimSonucu
    {
        /// <summary>Secim gerceklesti mi (kayit YoraSimSecimleri'ne yazildi mi).</summary>
        public bool Basarili { get; set; }

        /// <summary>
        /// Reddin is kurali kodu, orn "BR-08". Basarili islemde null olur.
        /// Zincir disi (altyapisal) hatalarda BR alani kirletilmez, "YORA-" onekli
        /// kod kullanilir (bkz. YoraSimSecimServisi.KOD_DEADLOCK / KOD_HATA).
        /// </summary>
        public string BrKodu { get; set; }

        /// <summary>Ekranda/logda gosterilecek insan okunur mesaj.</summary>
        public string Mesaj { get; set; }

        /// <summary>Golge ogrencinin numarasi. Ogrenci bulunamadiysa null kalir.</summary>
        public string OgrenciNo { get; set; }

        /// <summary>Golge dersin kodu. Ders bulunamadiysa null kalir.</summary>
        public string DersKodu { get; set; }

        /// <summary>
        /// Bu secim alttan (tekrar) ders mi. Kaynak: YoraSimOgrenciler.AlttanDersKodlari
        /// (tohumlamada DersGecmisiServisi ile hesaplanmisti).
        /// </summary>
        public bool AlttanMi { get; set; }

        /// <summary>
        /// Islemin uctan uca suresi, ms. TRANSACTION BLOGUNUN DISINDA olculur:
        /// deadlock retry'i blogu bastan calistirdigi icin blok icinde olculen
        /// sure yalnizca son denemeyi gosterir ve gercegi carpitirdi. Bu deger
        /// TUM denemelerin toplamidir; kac deneme yapildigi <see cref="DenemeSayisi"/>
        /// alaninda ayrica dondurulur.
        /// </summary>
        public int SureMs { get; set; }

        /// <summary>
        /// Islem kac kez denendi (1 = retry olmadi). OBSbbsRetryStrategy deadlock/
        /// timeout durumunda blogu bastan calistirdiginda artar.
        /// </summary>
        public int DenemeSayisi { get; set; }

        /// <summary>
        /// Atomik kontenjan artisindan SONRA olculen kalan kontenjan.
        /// null = OLCULMEDI (atomik sinira gelmeden reddedildi) → ekranda "—".
        /// [BR-08] reddinde 0'dir ve bu OLCULMUS bir degerdir (UPDATE 0 satir etkiledi).
        /// </summary>
        public int? KalanKontenjan { get; set; }

        /// <summary>
        /// Bu islem son bos koltugu kapti mi (basarili secim sonrasi kalan kontenjan 0).
        /// Kontenjan yarisi senaryosunda "yarisi kazanan" satiri budur.
        /// </summary>
        public bool YarisKazanildiMi { get; set; }

        /// <summary>
        /// [BR-07] adiminda <c>Ayarlar.CakismaKontroluAktif</c> bayraginin okunan degeri.
        /// YAZA bu bayragi calisma zamaninda kapatabilir; kapaliyken SaatCakismaHelper
        /// HER ZAMAN "cakismiyor" doner. Sunum sirasinda "cakisma neden yakalanmadi"
        /// sorusunun cevabi bu alandir; bu yuzden her satirda tasinir.
        /// </summary>
        public bool CakismaKontroluAktifMi { get; set; }

        /// <summary>Islemi yapan golge ogrencinin kimligi (cagiran tarafin korelasyonu icin).</summary>
        public int OgrenciID { get; set; }

        /// <summary>Secilmek istenen golge dersin kimligi (cagiran tarafin korelasyonu icin).</summary>
        public int DersID { get; set; }
    }
}
