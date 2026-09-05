using System.Collections.Generic;
using OBSbbs.Yora.Models;
using OBSbbs.Yora.Services;

namespace OBSbbs.Yora.Senaryolar
{
    /// <summary>
    /// SENARYO 2 — "Alttan Ders ve Tekrar Mantigi" (Faz 8.2 / BR-32).
    ///
    /// <para>
    /// <b>BU SENARYO DEVRE DISIDIR — GOVDESI KASTEN YAZILMAMISTIR.</b>
    /// </para>
    /// <para>
    /// Gerekce (uydurma degil, gosterilebilir bir veri eksikligi):
    /// <see cref="YoraSimSecimServisi"/> zincirinde <b>Adim 9 [BR-32]</b>
    /// (gecmiste basariyla tamamlanmis ders reddi) UYGULANMAMIS, FFB 3.2'ye
    /// ERTELENMISTIR — bkz. <see cref="YoraSimSecimServisi.BR32_UYGULANDI"/>.
    /// Golge sema (Yora/Sql/FFB1_YoraGolgeSema.sql) ve tohumlama
    /// (<see cref="YoraTohumServisi"/>) DersGecmisiServisi'nin iki listesinden
    /// yalnizca <c>AlttanDersKodlari</c>'ni tasir; <c>YoraSimOgrenciler</c>'de
    /// basarili ders kodlarini tutan bir kolon YOKTUR. AlttanDersKodlari'nin
    /// TERSI "gecildi" DEMEK DEGILDIR (listede olmayan bir ders "hic alinmadi"
    /// da olabilir), dolayisiyla "gecilmis dersin reddi" bu kosuda OLCULEMEZ.
    /// </para>
    /// <para>
    /// <b>Neden yine de kayitli:</b> senaryo listesinden gizlenmesi, jürinin
    /// eksigi gormemesi anlamina gelirdi. Bolum 6 geregi eksik OLDUGU GIBI
    /// raporlanir; uydurma basari DONDURULMEZ ve bu senaryo hicbir golge secim
    /// denemesi YAPMAZ.
    /// </para>
    /// <para>
    /// <b>Yeniden acmak icin gereken (FFB 3.x):</b> (1) golge semaya
    /// <c>BasariliDersKodlari</c> kolonu, (2) tohumlamada bu kolonun
    /// DersGecmisiServisi'nden doldurulmasi, (3) zincire Adim 9'un Adim 8'den
    /// SONRA / atomik sinirin USTUNE eklenmesi (CLAUDE_FXB_REFERANS.md R2).
    /// Ucu de bu gorevin kapsami disindadir.
    /// </para>
    /// </summary>
    public sealed class AlttanDersOncelikSenaryosu : YoraSenaryoTemeli
    {
        public override string Kod
        {
            get { return "ALTTAN_DERS_ONCELIK"; }
        }

        public override string Ad
        {
            get { return "Alttan Ders ve Tekrar Mantığı"; }
        }

        public override string Aciklama
        {
            get
            {
                return "DEVRE DIŞI: zincirde Adım 9 [BR-32] uygulanmadığı ve gölge şemada başarılı ders " +
                       "kodları tutulmadığı için geçilmiş ders reddi ölçülemez.";
            }
        }

        public override int TahminiSureSn
        {
            get { return 1; }
        }

        protected override YoraSenaryoSonucu Calistir(YoraSenaryoBaglami baglam)
        {
            // Sabit dogrudan if icinde okunursa derleyici govdeyi "erisilemez kod"
            // sayar; bu yuzden once yerel degiskene alinir. Bayrak ileride true
            // olursa senaryo yine de UYDURMA basari dondurmez, gövdenin yazilmasi
            // gerektigini soyler.
            bool br32Uygulandi = YoraSimSecimServisi.BR32_UYGULANDI;

            var bulgular = new List<string>
            {
                "SENARYO DEVRE DIŞI — veri yetersiz. Hiçbir gölge seçim denemesi yapılmadı, ölçüm üretilmedi."
            };

            string hataMesaji;

            if (br32Uygulandi)
            {
                bulgular.Add("Zincirde Adım 9 [BR-32] artık uygulanmış görünüyor " +
                             "(YoraSimSecimServisi.BR32_UYGULANDI=true), ancak bu senaryonun gövdesi " +
                             "henüz yazılmadı. Uydurma sonuç döndürülmemiştir.");

                hataMesaji = "Senaryo 2 devre dışı: Adım 9 uygulanmış olsa da senaryo gövdesi yazılmadı.";
            }
            else
            {
                bulgular.Add("Gerekçe 1: YoraSimSecimServisi zincirinde Adım 9 [BR-32] uygulanmadı " +
                             "(BR32_UYGULANDI=false; FFB 3.2'ye ertelendi).");
                bulgular.Add("Gerekçe 2: Gölge şemada YoraSimOgrenciler.BasariliDersKodlari kolonu yok. " +
                             "AlttanDersKodlari'nın tersi \"geçildi\" anlamına gelmez — listede olmayan bir " +
                             "ders \"hiç alınmadı\" da olabilir; bu ayrımı yapamayan bir kontrol her yeni " +
                             "dersi [BR-32] ile reddederdi.");
                bulgular.Add("Sonuç: \"alttan dersin izin görmesi\" ve \"geçilmiş dersin reddi\" iddialarının " +
                             "ikincisi bu koşuda ölçülemez; senaryo bütün olarak devre dışı bırakılmıştır.");
                bulgular.Add("Yeniden açmak için: (1) gölge şemaya BasariliDersKodlari kolonu, " +
                             "(2) tohumlamada DersGecmisiServisi'nden doldurulması, " +
                             "(3) zincire Adım 9'un Adım 8'den sonra eklenmesi gerekir.");

                hataMesaji = "Senaryo 2 devre dışı: Adım 9 [BR-32] eksik olduğu için geçilmiş ders reddi ölçülemez.";
            }

            // Seviye 2 (sari uyari) kasitlidir: bu bir calisma zamani hatasi
            // (Seviye 3) degildir, kapsam disi birakilmis bir olcumdur.
            baglam.Log.UyariReddi(null, null, null, hataMesaji);

            var olcumler = new
            {
                durum = "devre_disi",
                br32Uygulandi = br32Uygulandi,
                denemeSayisi = 0,
                sebep = hataMesaji
            };

            return Basarisiz(hataMesaji, bulgular, olcumler);
        }
    }
}
