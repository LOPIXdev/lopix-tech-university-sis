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
        [Display(Name = nameof(UiAnnotations.Criterion), ResourceType = typeof(UiAnnotations))]
        public string KriterAd { get; set; }

        [Display(Name = nameof(UiAnnotations.Description), ResourceType = typeof(UiAnnotations))]
        public string Aciklama { get; set; }

        // null = DENETLENEMEDI (örn. müfredat modülü yok). false = kriter sağlanmadı.
        // Bu ayrım önemlidir: "denetlenemedi" ile "sağlanmadı" aynı şey değildir,
        // ancak İKİSİ DE öğrenciyi mezun EDEMEZ.
        [Display(Name = nameof(UiAnnotations.Met2), ResourceType = typeof(UiAnnotations))]
        public bool? Saglandi { get; set; }

        [Display(Name = nameof(UiAnnotations.CurrentStatus), ResourceType = typeof(UiAnnotations))]
        public string MevcutDurum { get; set; }

        [Display(Name = nameof(UiAnnotations.Target), ResourceType = typeof(UiAnnotations))]
        public string HedefDurum { get; set; }

        // Kriterin ne kadarının tamamlandığı (0-100). Hesaplanamıyorsa null.
        [Display(Name = nameof(UiAnnotations.Progress), ResourceType = typeof(UiAnnotations))]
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

        [Display(Name = nameof(UiAnnotations.StudentNo), ResourceType = typeof(UiAnnotations))]
        public string OgrenciNo { get; set; }

        [Display(Name = nameof(UiAnnotations.FullName2), ResourceType = typeof(UiAnnotations))]
        public string AdSoyad { get; set; }

        [Display(Name = nameof(UiAnnotations.Department), ResourceType = typeof(UiAnnotations))]
        public string BolumAd { get; set; }

        [Display(Name = nameof(UiAnnotations.Faculty3), ResourceType = typeof(UiAnnotations))]
        public string FakulteAd { get; set; }

        [Display(Name = nameof(UiAnnotations.EnrollmentYear), ResourceType = typeof(UiAnnotations))]
        public int? KayitYili { get; set; }

        [Display(Name = nameof(UiAnnotations.Year9), ResourceType = typeof(UiAnnotations))]
        public byte? Sinif { get; set; }

        [Display(Name = nameof(UiAnnotations.Advisor), ResourceType = typeof(UiAnnotations))]
        public string DanismanAdSoyad { get; set; }

        // Toplu denetimde (BolumDenetle) bu liste BİLEREK boş bırakılır —
        // orada yalnızca MezunOlabilirMi ve sayısal özetler taşınır.
        public List<MezuniyetKriteri> Kriterler { get; set; }

        // TÜM kriterler Saglandi == true ise true. Saglandi == null (denetlenemedi)
        // olan bir kriter bile varsa FALSE.
        [Display(Name = nameof(UiAnnotations.EligibleForGraduation), ResourceType = typeof(UiAnnotations))]
        public bool MezunOlabilirMi { get; set; }

        [Display(Name = nameof(UiAnnotations.CriteriaNotAssessed), ResourceType = typeof(UiAnnotations))]
        public bool DenetlenemeyenVar { get; set; }

        [Display(Name = nameof(UiAnnotations.CumulativeGpa3), ResourceType = typeof(UiAnnotations))]
        public decimal? Gno { get; set; }

        [Display(Name = nameof(UiAnnotations.EctsCreditsEarned3), ResourceType = typeof(UiAnnotations))]
        public int KazanilanAkts { get; set; }

        [Display(Name = nameof(UiAnnotations.RequiredEctsCredits), ResourceType = typeof(UiAnnotations))]
        public int GerekenAkts { get; set; }

        [Display(Name = nameof(UiAnnotations.CoursesToRetake2), ResourceType = typeof(UiAnnotations))]
        public int AlttanDersSayisi { get; set; }

        // Kalan AKTS'nin öğrencinin kendi ortalama ders kredisine bölünmesiyle
        // bulunan KABA tahmin. Kesin bir müfredat sayımı DEĞİLDİR.
        [Display(Name = nameof(UiAnnotations.RemainingCoursesEstimate), ResourceType = typeof(UiAnnotations))]
        public int KalanDersTahmini { get; set; }

        // "Mezuniyet koşullarını sağlıyor" / "3 kriter eksik" / "Kısmen denetlenebildi"
        [Display(Name = nameof(UiAnnotations.OverallStatus), ResourceType = typeof(UiAnnotations))]
        public string GenelDurum { get; set; }
    }
}
