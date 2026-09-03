using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace OBSbbs.Models.ViewModels
{
    // FXB — Öğrencinin ders geçmişi (tekrar / alttan ders) gösterim modelleri.
    //
    // DERS KİMLİĞİ DersKodu'DUR, DersID DEĞİLDİR: aynı ders her dönem yeni bir
    // DersID ile açılır (UQ_Dersler_DersKodu_DonemID). "Öğrenci BLM101'i geçti mi"
    // sorusu DersKodu ile sorulur; DersID ile sorulursa hiçbir tekrar tanınamaz.
    //
    // Bu modellerin İÇİNE YALNIZCA MÜHÜRLENMİŞ (DersNotSonuclari.IsSealed == true)
    // sonuçlar konur. Mühürsüz not henüz resmi değildir ve ders seçim kararını
    // etkilemez. Doldurma sorumluluğu Services/DersGecmisiServisi.cs'tedir.

    // Öğrencinin bir dersi bir dönemde alma denemesinin tek satırlık özeti.
    public class DersGecmisiKaydi
    {
        [Display(Name = "Ders Kodu")]
        public string DersKodu { get; set; }

        [Display(Name = "Ders Adı")]
        public string DersAd { get; set; }

        // O dönem açılan dersin kimliği. Kimlik ölçütü DEĞİLDİR, sadece bilgidir.
        public int DersID { get; set; }

        public int DonemID { get; set; }

        [Display(Name = "Dönem")]
        public string DonemAd { get; set; }

        // Donemler.AkademikYil kolonu nvarchar'dır ("2024-2025"), int DEĞİLDİR.
        // GnoServisi ve TranskriptServisi de bu alanı string olarak sıralar.
        [Display(Name = "Akademik Yıl")]
        public string AkademikYil { get; set; }

        // 1=Güz, 2=Bahar, 3=Yaz (DonemServisi.TipToByte ile aynı anlam).
        public byte DonemTipi { get; set; }

        [Display(Name = "Harf")]
        public string Harf { get; set; }

        [Display(Name = "Katsayı")]
        public decimal? Katsayi { get; set; }

        // null = henüz değerlendirilmemiş. BAŞARISIZ ANLAMINA GELMEZ.
        [Display(Name = "Başarılı")]
        public bool? BasariliMi { get; set; }

        [Display(Name = "Kredi")]
        public int Kredi { get; set; }

        [Display(Name = "Mühür Tarihi")]
        public DateTime? MuhurTarihi { get; set; }
    }

    // "Öğrenci bu ders koduyla ne yapmış" sorusunun tek nesnedeki cevabı.
    public class DersDurumuViewModel
    {
        [Display(Name = "Ders Kodu")]
        public string DersKodu { get; set; }

        [Display(Name = "Daha Önce Alındı")]
        public bool DahaOnceAlindi { get; set; }

        // SADECE SON DENEMEYE bakılarak belirlenir (GNO'daki "son not geçerli"
        // kuralıyla tutarlıdır): ilk denemede geçip not yükseltmede kalan öğrenci
        // için bu alan false'tur.
        [Display(Name = "Başarıyla Tamamlandı")]
        public bool BasariylaTamamlandi { get; set; }

        [Display(Name = "Deneme Sayısı")]
        public int DenemeSayisi { get; set; }

        // Hiç kayıt yoksa null.
        public DersGecmisiKaydi SonDeneme { get; set; }

        [Display(Name = "Son Harf")]
        public string SonHarf { get; set; }

        // Alındı ama (son denemede) başarıyla tamamlanmadı.
        [Display(Name = "Alttan Ders")]
        public bool AlttanDersMi { get; set; }

        [Display(Name = "Durum")]
        public string DurumAciklama { get; set; }
    }

    // Öğrencinin tüm mühürlü geçmişi. Bir kez çekilir, sonra ders kodu bazında
    // bellek içinde sorgulanır (ders başına veritabanına gidilmez).
    public class OgrenciDersGecmisi
    {
        public OgrenciDersGecmisi()
        {
            // Ders kodu karşılaştırması harf büyüklüğünden bağımsızdır; SQL Server
            // varsayılan collation'ı da (CI) böyle davranır.
            DersKoduBazliDurum = new Dictionary<string, DersDurumuViewModel>(StringComparer.OrdinalIgnoreCase);
            TumKayitlar = new List<DersGecmisiKaydi>();
            AlttanDersKodlari = new List<string>();
            BasariliDersKodlari = new List<string>();
        }

        public int OgrenciID { get; set; }

        // Anahtar: DersKodu (trim'lenmiş). Değer: o ders kodunun toplu durumu.
        public Dictionary<string, DersDurumuViewModel> DersKoduBazliDurum { get; set; }

        // Tekrarlar dahil TÜM mühürlü denemeler (eski denemeler elenmez).
        public List<DersGecmisiKaydi> TumKayitlar { get; set; }

        // Alınmış ama son denemede başarıyla tamamlanmamış ders kodları.
        public List<string> AlttanDersKodlari { get; set; }

        // Son denemesi BasariliMi == true olan ders kodları.
        public List<string> BasariliDersKodlari { get; set; }
    }
}
