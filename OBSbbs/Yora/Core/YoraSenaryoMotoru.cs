using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Yora.Models;
using OBSbbs.Yora.Services;

namespace OBSbbs.Yora.Core
{
    /// <summary>
    /// YORA senaryolarinin TEK calistirma kapisi. Senaryo govdeleri (FFB 3.2/3.3)
    /// bu motora KENDI STATIK YAPICISINDA kaydedilir — reflection ile kesif
    /// KULLANILMAZ, kayit listesi acik ve elle bakimlidir (Yeda/Core/FazHaritasi.cs
    /// ile ayni disiplin).
    /// <para>
    /// <b>Hata izolasyonu (CLAUDE_YORA.md Bolum 10'un dogrudan sonucu).</b> Bir
    /// senaryonun govdesi (<see cref="IYoraSenaryo.CalistirAsync"/>) exception
    /// firlatirsa <see cref="CalistirAsync"/> bunu YAKALAR: senaryo BASARISIZ
    /// olarak isaretlenir, Seviye 3 sistem olayi olarak loglanir, ama NE MOTOR
    /// NE DE AKTIF KOSU DURUR. Bir senaryonun çökmesi jüri sunumunun ortasinda
    /// showu bitirmez; yalnizca o senaryonun sonucu basarisiz gorunur.
    /// </para>
    /// <para>
    /// <b>Ayni anda tek senaryo.</b> Bir senaryo calisirken gelen ikinci
    /// <see cref="CalistirAsync"/> cagrisi calisan senaryoyu iptal ETMEZ,
    /// dogrudan reddedilir.
    /// </para>
    /// </summary>
    public static class YoraSenaryoMotoru
    {
        // =====================================================================
        // Golge katalog on-yuklemesi icin ham SQL. YoraYukUretici.SqlOgrenciIdleri/
        // SqlDersIdleri ile AYNI desen: tablo adi YoraSabitler'den, ORDER BY ile
        // deterministik sira. Motor bu listeleri her CalistirAsync cagrisinda
        // TAZE okur (senaryo yuk motorunun aksine sicak yolda calismaz).
        // =====================================================================

        private const string SqlOgrenciIdleri =
            "SELECT OgrenciID FROM dbo.[" + YoraSabitler.TABLO_SIM_OGRENCILER + "] ORDER BY OgrenciID";

        private const string SqlDersIdleri =
            "SELECT DersID FROM dbo.[" + YoraSabitler.TABLO_SIM_DERSLER + "] ORDER BY DersID";

        // =====================================================================
        // Kayit listesi — ACIK, elle bakimli. Reflection KULLANILMAZ.
        // =====================================================================

        private static readonly Dictionary<string, IYoraSenaryo> _kayitlar =
            new Dictionary<string, IYoraSenaryo>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Senaryo gövdeleri bu statik yapicida kaydedilir. Kayit sirasi ekranda
        /// gorunecek sira ile aynidir; reflection ile kesif KULLANILMAZ.
        /// <para>
        /// ALTTAN_DERS_ONCELIK bilerek kayitlidir ama govdesi DEVRE DISIDIR:
        /// zincirde Adim 9 [BR-32] uygulanmadigi icin "gecilmis ders reddi"
        /// olculemez (bkz. Senaryolar/AlttanDersOncelikSenaryosu.cs). Listeden
        /// gizlemek, jürinin eksigi gormemesi demek olurdu.
        /// </para>
        /// </summary>
        static YoraSenaryoMotoru()
        {
            try
            {
                Kayit(new Senaryolar.KontenjanYarisiSenaryosu());
                Kayit(new Senaryolar.AlttanDersOncelikSenaryosu());
                Kayit(new Senaryolar.CiftSekmeSenaryosu());
                Kayit(new Senaryolar.KrediLimitiKademeSenaryosu());

                // Guvenlik senaryolari (FFB 9.4 / 4.3 / C4.2). Yukaridaki dort
                // senaryodan farkli olarak bunlar GOLGE DUNYADA DEGIL, GERCEK
                // cekirdek controller/servis/helper katmaninda calisir ve
                // urettikleri denetim kayitlari cekirdegin kendi
                // DenetimHelper cagrilarindan gelir (CLAUDE_YORA.md Bolum 5'in
                // acikca tanidigi istisna). Ayrintili gerekce:
                // Senaryolar/YoraGuvenlikSenaryoTemeli.cs.
                Kayit(new Senaryolar.SqlEnjeksiyonSenaryosu());
                Kayit(new Senaryolar.IdorDenemesiSenaryosu());
                Kayit(new Senaryolar.BruteForceSenaryosu());
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " YoraSenaryoMotoru statik yapici hatasi: " + ex.Message);
            }


        }

        private static void Kayit(IYoraSenaryo senaryo)
        {
            try
            {
                if (senaryo == null || string.IsNullOrWhiteSpace(senaryo.Kod))
                {
                    return;
                }

                _kayitlar[senaryo.Kod.Trim()] = senaryo;
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " YoraSenaryoMotoru.Kayit hatasi: " + ex.Message);
            }
        }

        /// <summary>Ekranin listeleyecegi tum kayitli senaryolarin salt-okunur listesi. ASLA null donmez.</summary>
        public static IReadOnlyList<IYoraSenaryo> TumSenaryolar()
        {
            try
            {
                return new List<IYoraSenaryo>(_kayitlar.Values);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " YoraSenaryoMotoru.TumSenaryolar hatasi: " + ex.Message);
                return new List<IYoraSenaryo>();
            }
        }

        // =====================================================================
        // Ayni anda tek senaryo kilidi. 0 = bosta, 1 = bir senaryo calisiyor.
        // =====================================================================

        private static int _calisiyorBayrak;

        /// <summary>
        /// Kodu verilen senaryoyu calistirir. Sozlesme (CLAUDE_YORA.md Bolum 10
        /// geregi hicbir dalda exception disariya sizmaz):
        /// <list type="number">
        /// <item>Senaryo bulunamazsa hata sonucu.</item>
        /// <item><see cref="YoraKosuDurumu.Durum"/> "Calisiyor" degilse hata sonucu.</item>
        /// <item>Ayni anda baska bir senaryo calisiyorsa reddedilir.</item>
        /// <item>Baslangic logu (Seviye 1) + "senaryo" olay tipiyle "basliyor" paketi.</item>
        /// <item>Govde calistirilir, sure olculur.</item>
        /// <item>Sonuc logu + "senaryo" olay tipiyle sonuc paketi.</item>
        /// <item>Govde cokerse: BASARISIZ isaretlenir, Seviye 3 loglanir, motor/kosu DEVAM EDER.</item>
        /// </list>
        /// </summary>
        public static async Task<YoraSenaryoSonucu> CalistirAsync(string kod, CancellationToken jeton)
        {
            try
            {
                IYoraSenaryo senaryo;
                if (string.IsNullOrWhiteSpace(kod) || !_kayitlar.TryGetValue(kod.Trim(), out senaryo))
                {
                    return HataSonucu(kod, "Senaryo bulunamadi: '" + kod + "'.");
                }

                if (YoraKosuDurumu.Durum != YoraKosuAsamasi.Calisiyor)
                {
                    return HataSonucu(senaryo.Kod, "Senaryo yalnizca aktif kosuda calistirilabilir (Durum=" +
                        YoraKosuDurumu.Durum + ").");
                }

                if (Interlocked.CompareExchange(ref _calisiyorBayrak, 1, 0) != 0)
                {
                    return HataSonucu(senaryo.Kod, "Baska bir senaryo zaten calisiyor; ayni anda yalnizca bir senaryo calistirilabilir.");
                }

                try
                {
                    return await CalistirIcAsync(senaryo, jeton).ConfigureAwait(false);
                }
                finally
                {
                    Interlocked.Exchange(ref _calisiyorBayrak, 0);
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " YoraSenaryoMotoru.CalistirAsync beklenmeyen hata: " + ex.Message);
                return HataSonucu(kod, "Senaryo calistirilamadi (beklenmeyen hata).");
            }
        }

        private static async Task<YoraSenaryoSonucu> CalistirIcAsync(IYoraSenaryo senaryo, CancellationToken jeton)
        {
            Guid kosuId = YoraKosuDurumu.AktifKosuId ?? Guid.Empty;
            string fazKodu = FazKoduCoz(senaryo.Kod);

            YoraLogServisi.SistemOlayi(kosuId, senaryo.Kod, "Senaryo basliyor: '" + senaryo.Ad + "'.");
            YoraYayinci.Ekle(YoraYayinci.OLAY_TIPI_SENARYO, kosuId, new
            {
                kod = senaryo.Kod,
                ad = senaryo.Ad,
                aciklama = senaryo.Aciklama,
                tahminiSureSn = senaryo.TahminiSureSn,
                durum = "basliyor"
            });

            DateTime baslangicUtc = DateTime.UtcNow;
            var kronometre = Stopwatch.StartNew();
            YoraSenaryoSonucu sonuc;

            try
            {
                IReadOnlyList<int> ogrenciIdleri = GolgeIdleriniOku(SqlOgrenciIdleri);
                IReadOnlyList<int> dersIdleri = GolgeIdleriniOku(SqlDersIdleri);

                var baglam = new YoraSenaryoBaglami(kosuId, jeton, senaryo.Kod, ogrenciIdleri, dersIdleri);

                sonuc = await senaryo.CalistirAsync(baglam).ConfigureAwait(false);

                if (sonuc == null)
                {
                    // Sozlesme ihlali: govde null dondurdu. Bu GERCEK bir sorundur, gizlenmez.
                    sonuc = new YoraSenaryoSonucu
                    {
                        Basarili = false,
                        HataMesaji = "Senaryo govdesi sonuc dondurmedi (null)."
                    };
                }
            }
            catch (Exception ex)
            {
                // Bolum 10: senaryonun cokmesi showu bitirmez. Motor/kosu DEVAM EDER.
                LogHelper.Hata(YoraSabitler.LOG_ONEKI + " Senaryo '" + senaryo.Kod + "' calisirken cöktü.", ex);

                sonuc = new YoraSenaryoSonucu
                {
                    Basarili = false,
                    HataMesaji = "Senaryo calisirken beklenmeyen hata: " + ex.Message
                };
            }

            kronometre.Stop();

            sonuc.Kod = senaryo.Kod;
            sonuc.Ad = senaryo.Ad;
            sonuc.FazKodu = fazKodu;
            sonuc.BaslangicUtc = baslangicUtc;
            if (sonuc.BitisUtc == default(DateTime))
            {
                sonuc.BitisUtc = DateTime.UtcNow;
            }
            if (sonuc.SureMs <= 0)
            {
                sonuc.SureMs = kronometre.ElapsedMilliseconds;
            }
            if (sonuc.Bulgular == null)
            {
                sonuc.Bulgular = new List<string>();
            }

            YoraLogServisi.SistemOlayi(kosuId, senaryo.Kod,
                sonuc.Basarili
                    ? "Senaryo tamamlandi: '" + sonuc.Ad + "'."
                    : "Senaryo basarisiz: '" + sonuc.Ad + "' — " + (sonuc.HataMesaji ?? "(belirtilmedi)"),
                !sonuc.Basarili,
                SureyiKirp(sonuc.SureMs));

            YoraYayinci.Ekle(YoraYayinci.OLAY_TIPI_SENARYO, kosuId, sonuc);

            return sonuc;
        }

        // =====================================================================
        // Yardimcilar
        // =====================================================================

        private static string FazKoduCoz(string senaryoKodu)
        {
            try
            {
                YoraFazKaydi kayit = YoraFazKatalogu.Bul(senaryoKodu);
                return kayit != null ? kayit.FazKodu : null;
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " YoraSenaryoMotoru.FazKoduCoz hatasi: " + ex.Message);
                return null;
            }
        }

        private static IReadOnlyList<int> GolgeIdleriniOku(string sql)
        {
            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    return db.Database.SqlQuery<int>(sql).ToList();
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " YoraSenaryoMotoru.GolgeIdleriniOku hatasi: " + ex.Message);
                return new List<int>();
            }
        }

        private static YoraSenaryoSonucu HataSonucu(string kod, string mesaj)
        {
            DateTime simdi = DateTime.UtcNow;
            return new YoraSenaryoSonucu
            {
                Basarili = false,
                Kod = kod,
                Ad = kod,
                BaslangicUtc = simdi,
                BitisUtc = simdi,
                SureMs = 0,
                Bulgular = new List<string>(),
                HataMesaji = mesaj
            };
        }

        /// <summary>YoraKosuLoglari.SureMs kolonu INT'tir; tasma olmadan kirpilir.</summary>
        private static int SureyiKirp(long ms)
        {
            if (ms < 0) return 0;
            if (ms > int.MaxValue) return int.MaxValue;
            return (int)ms;
        }




    }
}
