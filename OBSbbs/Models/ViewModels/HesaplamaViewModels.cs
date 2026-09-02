using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace OBSbbs.Models.ViewModels
{
    // FXB4 — Ham başarı notu / harf notu hesaplama modelleri.
    // Bu modeller SADECE hesaplama sonucunu taşır; hiçbir tabloya karşılık gelmez,
    // hiçbir yere yazılmaz. Mühürleme (DersNotSonuclari) sonraki fazın konusudur.

    // Tek bir değerlendirme bileşeninin hesaplama girdisi.
    // Puan NULL ise "puan girilmemiş" demektir; "0 aldı" ile karıştırılmamalıdır.
    public class HamNotGirdisi
    {
        public int SinavID { get; set; }

        [Display(Name = "Ağırlık (%)")]
        public int AgirlikYuzdesi { get; set; }

        [Display(Name = "Puan")]
        public decimal? Puan { get; set; }
    }

    // Bir öğrencinin bir dersteki hesaplama çıktısı.
    public class HesaplamaSonucu
    {
        [Display(Name = "Ham Başarı Notu")]
        public decimal? HamBasariNotu { get; set; }

        public byte? HarfNotuID { get; set; }

        [Display(Name = "Harf")]
        public string Harf { get; set; }

        [Display(Name = "Katsayı")]
        public decimal? Katsayi { get; set; }

        [Display(Name = "GNO'ya Katılır")]
        public bool GnoyaKatilir { get; set; }

        [Display(Name = "Koşullu")]
        public bool KosulluMu { get; set; }

        // Bileşenlerden en az biri NULL'du; NULL olanlar 0 kabul edilerek hesaplandı.
        public bool EksikPuanVar { get; set; }

        // Bileşenlerin TAMAMI NULL'du; öğrenci hiçbir sınava girmemiştir (GR adayı).
        public bool HicPuanYok { get; set; }

        // Çağıran tarafa (ve mühürleme ekranında hocaya) gösterilecek insan okunur açıklama.
        [Display(Name = "Açıklama")]
        public string Aciklama { get; set; }
    }

    // -------------------------------------------------------------------------
    // FXB4.5 — ANO / GNO / AKTS özet modelleri.
    // Bu modeller de yalnızca hesap çıktısını taşır; OgrenciDonemOzetleri
    // tablosuna türetilmiş verinin SADECE saklanabilir alt kümesi yazılır.
    // -------------------------------------------------------------------------

    // Bir öğrencinin tek bir dönemdeki akademik özeti.
    public class DonemOzetSonucu
    {
        public int DonemID { get; set; }

        [Display(Name = "Dönem")]
        public string DonemAd { get; set; }

        // O dönemde alınan derslerin toplam kredisi (GNO'ya katılmayanlar dahil).
        [Display(Name = "Dönem Kredisi")]
        public int DonemKredi { get; set; }

        // O dönemde BasariliMi == true olan derslerin toplam kredisi.
        [Display(Name = "Kazanılan Kredi")]
        public int KazanilanKredi { get; set; }

        [Display(Name = "Dönem AKTS")]
        public int DonemAkts { get; set; }

        [Display(Name = "Kazanılan AKTS")]
        public int KazanilanAkts { get; set; }

        // Dönem not ortalaması. O dönemde GNO'ya katılan ders yoksa null (0 değil).
        [Display(Name = "ANO")]
        public decimal? Ano { get; set; }

        // O DÖNEME KADARKİ kümülatif genel not ortalaması (GNO trendi için).
        [Display(Name = "GNO")]
        public decimal? Gno { get; set; }

        [Display(Name = "Kümülatif Kredi")]
        public int KumulatifKredi { get; set; }

        [Display(Name = "Kümülatif AKTS")]
        public int KumulatifAkts { get; set; }

        [Display(Name = "Ders Sayısı")]
        public int DersSayisi { get; set; }
    }

    // Bir öğrencinin kaydedilmiş akademik durumu (salt okuma çıktısı).
    public class OgrenciAkademikDurum
    {
        public OgrenciAkademikDurum()
        {
            this.DonemOzetleri = new List<DonemOzetSonucu>();
        }

        public int OgrenciID { get; set; }

        [Display(Name = "Güncel GNO")]
        public decimal? GuncelGno { get; set; }

        [Display(Name = "Toplam Kazanılan AKTS")]
        public int ToplamKazanilanAkts { get; set; }

        public List<DonemOzetSonucu> DonemOzetleri { get; set; }

        [Display(Name = "Son Hesaplama")]
        public DateTime? SonHesaplama { get; set; }
    }

    // -------------------------------------------------------------------------
    // FXB4.6 — Mühür ön izleme modelleri.
    // Ön izleme SALT OKUMADIR: mühürlemeden önce hocanın "ne mühürlenecek"
    // sorusunu görmesi içindir. Hiçbir alanı veritabanına yazılmaz.
    // -------------------------------------------------------------------------

    // Ön izleme tablosunun tek satırı (bir öğrencinin mühürlenecek sonucu).
    public class MuhurOnizlemeSatiri
    {
        public int SecimID { get; set; }
        public int OgrenciID { get; set; }

        [Display(Name = "Öğrenci No")]
        public string OgrenciNo { get; set; }

        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; }

        [Display(Name = "Ham Not")]
        public decimal? HamNot { get; set; }

        [Display(Name = "Harf")]
        public string Harf { get; set; }

        [Display(Name = "Katsayı")]
        public decimal? Katsayi { get; set; }

        // Bazı bileşenleri girilmemiş; mühürlenirse 0 kabul edilecek.
        public bool EksikPuanVar { get; set; }

        // Hiçbir bileşene girmemiş; GR olarak mühürlenecek.
        public bool HicPuanYok { get; set; }

        [Display(Name = "Açıklama")]
        public string Aciklama { get; set; }
    }

    // Bir dersin mühür ön izlemesi.
    public class MuhurOnizlemeViewModel
    {
        public MuhurOnizlemeViewModel()
        {
            this.Satirlar = new List<MuhurOnizlemeSatiri>();
            this.Engeller = new List<string>();
        }

        public int DersID { get; set; }

        [Display(Name = "Ders Kodu")]
        public string DersKodu { get; set; }

        [Display(Name = "Ders Adı")]
        public string DersAd { get; set; }

        [Display(Name = "Dönem")]
        public string DonemAd { get; set; }

        public List<MuhurOnizlemeSatiri> Satirlar { get; set; }

        [Display(Name = "Toplam Öğrenci")]
        public int ToplamOgrenci { get; set; }

        [Display(Name = "Eksik Puanlı Öğrenci")]
        public int EksikPuanliOgrenciSayisi { get; set; }

        [Display(Name = "Hiç Puanı Olmayan")]
        public int HicPuanYokSayisi { get; set; }

        // Engeller listesi hem ENGEL hem UYARI satırı taşır ("UYARI:" önekli olanlar
        // mühürlemeyi durdurmaz). Bu bayrak Engeller.Count'tan TÜRETİLMEZ.
        [Display(Name = "Mühürlenebilir")]
        public bool MuhurlenebilirMi { get; set; }

        public List<string> Engeller { get; set; }
    }
}
