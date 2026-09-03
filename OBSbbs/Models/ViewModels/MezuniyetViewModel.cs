using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace OBSbbs.Models.ViewModels
{
    // FXB — Mezuniyet denetimi gösterim modelleri.
    //
    // Bu modeller SALT OKUMA çıktısı taşır; hiçbir tabloya karşılık gelmez,
    // hiçbir yere yazılmaz. Doldurma sorumluluğu Services/MezuniyetServisi.cs'tedir.
    //
    // MezuniyetServisi YENİ HESAPLAMA YAPMAZ: GNO, kazanılan AKTS ve alttan ders
    // sayısı mevcut servislerden (GnoServisi / DersGecmisiServisi) OLDUĞU GİBİ
    // alınır. Bu modeller o değerleri sadece kriter cümlelerine çevirir.

    // Tek bir mezuniyet kriterinin sonucu.
    public class MezuniyetKriteri
    {
        [Display(Name = "Kriter")]
        public string KriterAd { get; set; }

        [Display(Name = "Açıklama")]
        public string Aciklama { get; set; }

        // null = DENETLENEMEDI (örn. müfredat modülü yok). false = kriter sağlanmadı.
        // Bu ayrım önemlidir: "denetlenemedi" ile "sağlanmadı" aynı şey değildir,
        // ancak İKİSİ DE öğrenciyi mezun EDEMEZ.
        [Display(Name = "Sağlandı")]
        public bool? Saglandi { get; set; }

        [Display(Name = "Mevcut Durum")]
        public string MevcutDurum { get; set; }

        [Display(Name = "Hedef")]
        public string HedefDurum { get; set; }

        // Kriterin ne kadarının tamamlandığı (0-100). Hesaplanamıyorsa null.
        [Display(Name = "İlerleme (%)")]
        public decimal? IlerlemeYuzdesi { get; set; }
    }

    // Bir öğrencinin mezuniyet denetiminin tam sonucu.
    public class MezuniyetDurumuViewModel
    {
        public MezuniyetDurumuViewModel()
        {
            this.Kriterler = new List<MezuniyetKriteri>();
        }

        public int OgrenciID { get; set; }

        [Display(Name = "Öğrenci No")]
        public string OgrenciNo { get; set; }

        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; }

        [Display(Name = "Bölüm")]
        public string BolumAd { get; set; }

        [Display(Name = "Fakülte")]
        public string FakulteAd { get; set; }

        [Display(Name = "Kayıt Yılı")]
        public int? KayitYili { get; set; }

        [Display(Name = "Sınıf")]
        public byte? Sinif { get; set; }

        [Display(Name = "Danışman")]
        public string DanismanAdSoyad { get; set; }

        // Toplu denetimde (BolumDenetle) bu liste BİLEREK boş bırakılır —
        // orada yalnızca MezunOlabilirMi ve sayısal özetler taşınır.
        public List<MezuniyetKriteri> Kriterler { get; set; }

        // TÜM kriterler Saglandi == true ise true. Saglandi == null (denetlenemedi)
        // olan bir kriter bile varsa FALSE.
        [Display(Name = "Mezun Olabilir")]
        public bool MezunOlabilirMi { get; set; }

        [Display(Name = "Denetlenemeyen Kriter Var")]
        public bool DenetlenemeyenVar { get; set; }

        [Display(Name = "GNO")]
        public decimal? Gno { get; set; }

        [Display(Name = "Kazanılan AKTS")]
        public int KazanilanAkts { get; set; }

        [Display(Name = "Gereken AKTS")]
        public int GerekenAkts { get; set; }

        [Display(Name = "Alttan Ders Sayısı")]
        public int AlttanDersSayisi { get; set; }

        // Kalan AKTS'nin öğrencinin kendi ortalama ders kredisine bölünmesiyle
        // bulunan KABA tahmin. Kesin bir müfredat sayımı DEĞİLDİR.
        [Display(Name = "Kalan Ders (Tahmini)")]
        public int KalanDersTahmini { get; set; }

        // "Mezuniyet koşullarını sağlıyor" / "3 kriter eksik" / "Kısmen denetlenebildi"
        [Display(Name = "Genel Durum")]
        public string GenelDurum { get; set; }
    }
}
