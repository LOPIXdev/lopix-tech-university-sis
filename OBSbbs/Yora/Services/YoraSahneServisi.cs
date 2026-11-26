using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OBSbbs.Helpers;
using OBSbbs.Yora.Core;

namespace OBSbbs.Yora.Services
{
    /// <summary>Bir sahne kosumunun yasam dongusundeki asamalari (Parca 4'un 7 adimi).</summary>
    public enum YoraSahneAdimi
    {
        /// <summary>Hicbir sahne calismiyor.</summary>
        Bosta,

        /// <summary>Adim 1: KosuBaslat (Temizle+Tohumla) arka planda calisiyor.</summary>
        Hazirlik,

        /// <summary>Adim 2: geri sayim yayiniyor. Tohumlama hazirliktan uzun surerse bu asamada bekler.</summary>
        GeriSayim,

        /// <summary>Adim 3: yuk uretici dusuk hedefle baslatildi.</summary>
        YukBaslangici,

        /// <summary>Adim 4: kor yuk isiniyor, grafikler oturuyor.</summary>
        Isinma,

        /// <summary>Adim 5: kayitli senaryolar sirayla calisiyor.</summary>
        SenaryoZinciri,

        /// <summary>Adim 6: senaryolar bitti, kor yuk devam ediyor, kumanda serbest. Sahne burada BEKLER.</summary>
        Serbest,

        /// <summary>Sahne operator tarafindan (SahneDurdur) veya iptal ile durduruldu.</summary>
        Durduruldu,

        /// <summary>Kurtarilamayan bir hata (tipik olarak Adim 1'de tohumlama basarisizligi).</summary>
        Hata
    }

    /// <summary>
    /// Jüri sunumunun tek dugmeli SAHNE AKISI: hazirlik → geri sayim → dusuk
    /// hedefle yuk baslangici → isinma → senaryo zinciri → serbest mod. Kapanis
    /// (Adim 7) BU SINIFIN KAPSAMI DISIDIR — operator tarafindan ayrica
    /// tetiklenir (Parca 7).
    ///
    /// <para>
    /// <b>Bu sinif is kurali URETMEZ.</b> Golge dunya kurulumu
    /// <see cref="YoraKosuServisi"/>'ye, yuk uretimi <see cref="YoraYukUretici"/>'ye,
    /// senaryo calistirma <see cref="YoraSenaryoMotoru"/>'ne delege edilir. Bu
    /// sinifin tek isi bu ucunu SIRALI bir sahne senaryosuna DIZMEK ve her adim
    /// degisiminde <see cref="YoraYayinci"/> uzerinden "sahne" paketi yayinlamaktir.
    /// </para>
    ///
    /// <para>
    /// <b>Dayaniklilik (CLAUDE_YORA.md Bolum 10).</b> Adim 4/5/6'daki her adim
    /// KENDI try/catch'i icindedir: beklenmedik bir istisna (cagrilan servisten
    /// sizarsa) loglanir ve akis SONRAKI ADIMA GECER — sahne cokmez. TEK
    /// ISTISNA Adim 1'dir: <see cref="YoraKosuServisi.KosuBaslat"/> basarisiz
    /// donerse (golge dunya tohumlanamadi — "yakit yok") akis burada ACIKCA
    /// DURUR ve <see cref="YoraSahneAdimi.Hata"/>'ya gecer; sonraki hicbir adim
    /// baslamaz, cunku hepsi bir <c>KosuID</c>'ye baglidir.
    /// </para>
    /// <para>
    /// Operator durdurmasi (<see cref="SahneDurdur"/>) ise bir HATA DEGIL,
    /// KASITLI bir iptaldir: bekleme noktalarinda <see cref="OperationCanceledException"/>
    /// olarak yukselir, tum ara adimlar ATLANIR (loglanip devam EDILMEZ) ve akis
    /// dogrudan <see cref="YoraSahneAdimi.Durduruldu"/>'ya gecer.
    /// </para>
    /// <para>
    /// <b>Uygulama geri donusumu:</b> ayrica bir <c>IRegisteredObject</c> kaydi
    /// GEREKMEZ — <see cref="YoraYukUretici"/> zaten kayitlidir ve app pool
    /// recycle'da <see cref="YoraKosuDurumu"/>'nu "Hata"ya gecirir (bkz. o
    /// sinifin <c>IRegisteredObject.Stop</c> uygulamasi); sahne bu tek gercegi
    /// tekrar KURMAZ, yalnizca <see cref="AnlikAdim"/> ile kendi asamasini
    /// ayrica raporlar.
    /// </para>
    /// <para>
    /// <b>Ayni anda tek sahne.</b> <see cref="SahneBaslat"/> calisirken gelen
    /// ikinci cagri, calisan sahneyi ETKILEMEDEN reddedilir (YoraSenaryoMotoru
    /// ile ayni desen).
    /// </para>
    /// <para>
    /// Hicbir public metot exception sizdirmaz.
    /// </para>
    /// </summary>
    public class YoraSahneServisi
    {
        /// <summary><see cref="YoraKosuServisi.KosuBaslat"/>'a gecilen betimleyici (kalici kunyeye yazilir, is mantigina girmez).</summary>
        private const string SAHNE_SENARYO_ADI = "YORA Sahne Akisi";

        private static readonly object _kilit = new object();
        private static YoraSahneAdimi _adim = YoraSahneAdimi.Bosta;
        private static CancellationTokenSource _sahneKaynak;
        private static int _calisiyorBayrak; // 0 = bosta, 1 = bir sahne calisiyor

        private static readonly YoraKosuServisi _kosuServisi = new YoraKosuServisi();

        // =====================================================================
        // API 1 — SahneBaslat
        // =====================================================================

        /// <summary>
        /// Sahne akisinin TAMAMINI baslatir ve Adim 6'da (Serbest Mod) operator
        /// <see cref="SahneDurdur"/> cagirana kadar SUREN bir Task dondurur.
        /// <para>
        /// <b>Cagirana not:</b> bu Task JÜRİ SUNUMU boyunca tamamlanmaz. Bir MVC
        /// action'dan cagriliyorsa <c>Task.Run(() =&gt; ...SahneBaslat(id))</c> ile
        /// fire-and-forget baslatilmali, istek is parcacigi TUTULMAMALIDIR
        /// (bkz. <see cref="YoraYukUretici.Baslat"/> ile ayni desen).
        /// </para>
        /// </summary>
        /// <param name="operatorKullaniciId">Sahneyi baslatan operator (kalici kunyeye yazilir).</param>
        /// <param name="geriSayimAtla">
        /// true ise Adim 2'nin (geri sayim) saniyelik tikleri hic yayinlanmaz;
        /// hazirlik (tohumlama) sessizce arka planda beklenir. Prova/test
        /// kosuları icindir — jüri sunumunda geri sayimin gorsel etkisi
        /// istendigi icin varsayilan <c>false</c>'tur.
        /// </param>
        public async Task<SonucModel> SahneBaslat(int operatorKullaniciId, bool geriSayimAtla, string language)
        {
            try
            {
                if (!YoraAyar.Aktif)
                {
                    return SonucModel.HataSonuc("YORA modulu kapali.");
                }

                if (Interlocked.CompareExchange(ref _calisiyorBayrak, 1, 0) != 0)
                {
                    LogHelper.Uyari(YoraSabitler.LOG_ONEKI_SIM +
                        " Sahne zaten calisiyor; ikinci SahneBaslat cagrisi reddedildi.");
                    return SonucModel.HataSonuc("Sahne zaten calisiyor.");
                }

                var kaynak = new CancellationTokenSource();
                lock (_kilit)
                {
                    _sahneKaynak = kaynak;
                }

                try
                {
                    return await SahneAkisiniCalistir(operatorKullaniciId, kaynak.Token, geriSayimAtla, language).ConfigureAwait(false);
                }
                finally
                {
                    lock (_kilit)
                    {
                        if (ReferenceEquals(_sahneKaynak, kaynak))
                        {
                            _sahneKaynak = null;
                        }
                    }

                    try
                    {
                        kaynak.Dispose();
                    }
                    catch (Exception ex)
                    {
                        Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " Sahne kaynagi dispose edilemedi: " + ex.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " SahneBaslat sirasinda beklenmeyen hata.", ex);
                AdimiDegistir(YoraSahneAdimi.Hata, null, ex.Message);
                return SonucModel.HataSonuc("Sahne beklenmeyen hata ile durdu.");
            }
            finally
            {
                Interlocked.Exchange(ref _calisiyorBayrak, 0);
            }
        }

        /// <summary>Adim 1-6'yi sirayla yurutur; kasitli durdurmayi (iptal) hatadan ayirir.</summary>
        private async Task<SonucModel> SahneAkisiniCalistir(int operatorKullaniciId, CancellationToken jeton, bool geriSayimAtla, string language)
        {
            HazirlikSonucu hazirlik = await HazirlikVeGeriSayimYap(operatorKullaniciId, jeton, geriSayimAtla, language).ConfigureAwait(false);

            // Adim 2'nin KAPANIS sinyali: cikis yolu ne olursa olsun (basari,
            // hazirlik hatasi, geri sayim sirasinda iptal, atlanmis geri sayim)
            // istemcideki tam ekran geri sayim katmanini kapatir. Sunucu daha
            // once yalnizca kalan=1'e kadar tik gonderiyordu (kalan=0 HICBIR
            // ZAMAN yayinlanmiyordu); istemci "kalan<=0 -> gizle" kuralini
            // dogru uyguluyor olsa da bu paket hic gelmedigi icin katman "1"de
            // TAKILI kaliyordu. TEK nokta: buradan sonraki her dal (Hata/
            // YukBaslangici) icin ayri ayri kapatma kodu YAZILMASIN diye.
            YoraYayinci.Ekle(YoraYayinci.OLAY_TIPI_GERISAYIM, hazirlik.KosuId ?? YoraKosuDurumu.AktifKosuId,
                new { kalan = 0, toplam = YoraAyar.GeriSayimSn });

            if (!hazirlik.Basarili)
            {
                // TEK ISTISNA (sinif dokumantasyonu): tohumlama basarisiz olursa
                // AKIS ACIKCA DURUR, sonraki adimlar baslamaz.
                AdimiDegistir(YoraSahneAdimi.Hata, hazirlik.KosuId, hazirlik.Mesaj);
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " Sahne hazirlanamadi: " + hazirlik.Mesaj);
                return SonucModel.HataSonuc("Sahne hazirlanamadi: " + hazirlik.Mesaj);
            }

            Guid kosuId = hazirlik.KosuId.Value;

            // Yuk yolu (Adim 3: motor) ve senaryolar (Adim 5) log/metrik
            // URETMEYE baslamadan ONCE tahliye zamanlayicisi ve telemetri
            // ornekleyicisi AYAKTA olmalidir; aksi halde ilk saniyelerin
            // kayitlari kuyrukta birikir ama hicbir zaman bosaltilmaz/
            // orneklenmez (ikisi de kendi ici try/catch ile exception
            // sizdirmaz, bu yuzden ayrica sarilmaz).
            YoraLogServisi.TahliyeBaslat();
            YoraTelemetriServisi.Baslat(kosuId);

            try
            {
                YukBaslatAdimi(kosuId);
                await IsinmaAdimi(kosuId, jeton).ConfigureAwait(false);
                await SenaryoZinciriAdimi(kosuId, jeton).ConfigureAwait(false);
                await ServbestModAdimi(kosuId, jeton).ConfigureAwait(false);

                AdimiDegistir(YoraSahneAdimi.Durduruldu, kosuId, "Sahne kendiliginden bitti.");
                return SonucModel.BasariliSonuc("Sahne tamamlandi.");
            }
            catch (OperationCanceledException)
            {
                AdimiDegistir(YoraSahneAdimi.Durduruldu, kosuId, "Sahne operator tarafindan durduruldu.");
                LogHelper.Bilgi(YoraSabitler.LOG_ONEKI_SIM + " Sahne durduruldu. KosuID=" + kosuId + ".");
                return SonucModel.BasariliSonuc("Sahne durduruldu.");
            }
        }

        // =====================================================================
        // Adim 1 + 2 — HAZIRLIK (sessiz, arka plan) + GERI SAYIM (eszamanli)
        // =====================================================================

        /// <summary>
        /// KosuBaslat'i arka planda baslatir ve (atlanmadiysa) AYNI ANDA geri
        /// sayimi yayinlar. Tohumlama geri sayimdan UZUN surerse geri sayim
        /// 1'de BEKLER ve "Sistem hazirlaniyor..." paketi gonderilir — sifira
        /// inip hicbir sey olmamasi YASAKTIR (gorev talimati); geri sayimin
        /// GERCEK kapanisi (kalan=0) <see cref="SahneAkisiniCalistir"/>'da bu
        /// metot donduktan HEMEN sonra, TEK noktadan yayinlanir.
        /// </summary>
        /// <param name="geriSayimAtla">true ise saniyelik tikler hic yayinlanmaz; hazirlik sessizce beklenir.</param>
        private static async Task<HazirlikSonucu> HazirlikVeGeriSayimYap(int operatorKullaniciId, CancellationToken jeton, bool geriSayimAtla, string language)
        {
            AdimiDegistir(YoraSahneAdimi.Hazirlik, null, "Kosu baslatiliyor, golge dunya tohumlaniyor.");

            Task<SonucModel<Guid>> hazirlikGorevi =
                Task.Run(() => _kosuServisi.KosuBaslat(operatorKullaniciId, SAHNE_SENARYO_ADI, language));

            if (!geriSayimAtla)
            {
                AdimiDegistir(YoraSahneAdimi.GeriSayim, null);

                int toplamSn = YoraAyar.GeriSayimSn;

                for (int kalan = toplamSn; kalan >= 1; kalan--)
                {
                    if (jeton.IsCancellationRequested)
                    {
                        return new HazirlikSonucu { Basarili = false, Mesaj = "Sahne, geri sayim sirasinda durduruldu." };
                    }

                    YoraYayinci.Ekle(YoraYayinci.OLAY_TIPI_GERISAYIM, YoraKosuDurumu.AktifKosuId,
                        new { kalan = kalan, toplam = toplamSn });

                    try
                    {
                        await Task.Delay(1000, jeton).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        return new HazirlikSonucu { Basarili = false, Mesaj = "Sahne, geri sayim sirasinda durduruldu." };
                    }
                }

                if (!hazirlikGorevi.IsCompleted)
                {
                    // Gorev talimati: sifira basip hicbir sey olmamasi YASAK. Geri
                    // sayim toplam suresi doldu ama hazirlik henuz bitmedi; ekrana
                    // acikca "hazirlaniyor" durumu bildirilir ve BEKLENIR.
                    AdimiDegistir(YoraSahneAdimi.Hazirlik, YoraKosuDurumu.AktifKosuId, "Sistem hazırlanıyor...");
                }
            }
            else if (jeton.IsCancellationRequested)
            {
                return new HazirlikSonucu { Basarili = false, Mesaj = "Sahne, hazirlik sirasinda durduruldu." };
            }

            SonucModel<Guid> hazirlikSonucu;
            try
            {
                hazirlikSonucu = await hazirlikGorevi.ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " Sahne hazirlik gorevinden istisna sizdi.", ex);
                return new HazirlikSonucu
                {
                    Basarili = false,
                    Mesaj = "Hazirlik gorevi beklenmeyen hata ile sonlandi: " + ex.Message
                };
            }

            if (hazirlikSonucu == null || !hazirlikSonucu.Basarili)
            {
                string mesaj = hazirlikSonucu != null ? hazirlikSonucu.Mesaj : "Kosu baslatilamadi (sonuc alinamadi).";
                return new HazirlikSonucu { Basarili = false, Mesaj = mesaj };
            }

            return new HazirlikSonucu { Basarili = true, KosuId = hazirlikSonucu.Veri };
        }

        private sealed class HazirlikSonucu
        {
            public bool Basarili { get; set; }
            public Guid? KosuId { get; set; }
            public string Mesaj { get; set; }
        }

        // =====================================================================
        // Adim 3 — YUK BASLANGICI (dusuk hedef)
        // =====================================================================

        /// <summary>
        /// Yuk ureticiyi <see cref="YoraAyar.BaslangicHedefi"/> ile baslatir.
        /// GEREKCE (gorev talimati): sov dusukten baslayip jürinin vitesiyle
        /// tirmanmali; bastan tavana cikarsak kumandanin etkisi gorunmez.
        /// Motor <see cref="YoraKosuDurumu.IptalTokenu"/> ile baslatilir —
        /// boylece <see cref="SahneDurdur"/>'un cagirdigi
        /// <see cref="YoraKosuServisi.KosuDurdur"/> yuku de durdurur.
        /// </summary>
        private static void YukBaslatAdimi(Guid kosuId)
        {
            try
            {
                AdimiDegistir(YoraSahneAdimi.YukBaslangici, kosuId, "Yuk dusuk hedefle baslatiliyor.");

                YoraYukUretici motor = YoraYukUretici.Ornek;
                SonucModel hedefSonucu = motor.HedefiDegistir(YoraAyar.BaslangicHedefi);

                if (!hedefSonucu.Basarili)
                {
                    LogHelper.Uyari(YoraSabitler.LOG_ONEKI_SIM + " Sahne: baslangic hedefi ayarlanamadi: " + hedefSonucu.Mesaj);
                }

                // Fire-and-forget: bu Task kosu bitene kadar surer, sahne akisi
                // onu BEKLEMEZ (bkz. YoraYukUretici.Baslat cagirana notu).
                _ = Task.Run(() => motor.Baslat(kosuId, YoraKosuDurumu.IptalTokenu));
            }
            catch (Exception ex)
            {
                // Bolum 10: adim cokmez, sahne akisi SONRAKI ADIMA gecer.
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " Sahne: yuk baslangici adiminda hata (sonraki adima geciliyor).", ex);
            }
        }

        // =====================================================================
        // Adim 4 — ISINMA
        // =====================================================================

        /// <summary><see cref="YoraAyar.IsinmaSuresiSn"/> boyunca yalnizca kor yuk akar, grafikler oturur.</summary>
        private static async Task IsinmaAdimi(Guid kosuId, CancellationToken jeton)
        {
            try
            {
                int sureSn = YoraAyar.IsinmaSuresiSn;
                AdimiDegistir(YoraSahneAdimi.Isinma, kosuId, "Kor yuk " + sureSn + " sn isiniyor.");

                if (sureSn > 0)
                {
                    await Task.Delay(TimeSpan.FromSeconds(sureSn), jeton).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                // Kasitli durdurma: cagiran tarafa YUKSELTILIR, sonraki adima GECILMEZ.
                throw;
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " Sahne: isinma adiminda hata (sonraki adima geciliyor).", ex);
            }
        }

        // =====================================================================
        // Adim 5 — SENARYO ZINCIRI
        // =====================================================================

        /// <summary>
        /// <see cref="YoraAyar.SenaryoSirasi"/>'ndaki kodlari SIRAYLA calistirir,
        /// aralarinda <see cref="YoraAyar.SenaryoAraSn"/> bekler. Listede olup
        /// motorda KAYITLI OLMAYAN kod atlanir (loglanir, akis durmaz). Bir
        /// senaryo basarisiz olursa (CalistirAsync zaten exception yutar)
        /// zincir DEVAM EDER.
        /// </summary>
        private static async Task SenaryoZinciriAdimi(Guid kosuId, CancellationToken jeton)
        {
            string[] sira = YoraAyar.SenaryoSirasi;

            AdimiDegistir(YoraSahneAdimi.SenaryoZinciri, kosuId, "Sira: " + string.Join(",", sira));

            var kayitliKodlar = new HashSet<string>(
                Core.YoraSenaryoMotoru.TumSenaryolar().Select(s => s.Kod),
                StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < sira.Length; i++)
            {
                if (jeton.IsCancellationRequested)
                {
                    throw new OperationCanceledException(jeton);
                }

                string kod = sira[i];

                if (!kayitliKodlar.Contains(kod))
                {
                    LogHelper.Uyari(YoraSabitler.LOG_ONEKI_SIM +
                        " Sahne senaryo sirasinda bilinmeyen/kayitsiz kod atlandi: '" + kod + "'.");
                    continue;
                }

                try
                {
                    // CalistirAsync kendi ici exception yutar (Bolum 10); yine de
                    // cevredeki cagriyi (orn. jeton ile ilgisiz bir sorunu) izole
                    // etmek icin burada da sarilir.
                    await Core.YoraSenaryoMotoru.CalistirAsync(kod, jeton).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " Sahne: senaryo '" + kod +
                        "' beklenmeyen hata ile sonlandi (zincir devam ediyor).", ex);
                }

                bool sonSenaryoMu = i == sira.Length - 1;
                if (sonSenaryoMu)
                {
                    continue;
                }

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(YoraAyar.SenaryoAraSn), jeton).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
            }
        }

        // =====================================================================
        // Adim 6 — SERBEST MOD
        // =====================================================================

        /// <summary>
        /// Senaryolar bitince kor yuk akmaya devam eder, jüri kumandayla oynar.
        /// Sahne burada BEKLER, kendiliginden BITMEZ — yalnizca
        /// <see cref="SahneDurdur"/> (veya kosu durursa) cikar.
        /// </summary>
        private static async Task ServbestModAdimi(Guid kosuId, CancellationToken jeton)
        {
            AdimiDegistir(YoraSahneAdimi.Serbest, kosuId, "Senaryolar bitti; kor yuk devam ediyor, kumanda serbest.");

            await Task.Delay(Timeout.Infinite, jeton).ConfigureAwait(false);
        }

        // =====================================================================
        // API 2 — SahneDurdur
        // =====================================================================

        /// <summary>
        /// Calisan sahneyi (hangi adimda olursa olsun) durdurur: sahne iptal
        /// jetonunu tetikler (bekleme noktalarindan cikilir) ve alttaki
        /// kosuyu/yuku de durdurur (<see cref="YoraKosuServisi.KosuDurdur"/>) —
        /// aksi halde kor yuk sahnenin gozetimi olmadan sonsuza kadar akardi.
        /// Golge veriyi SILMEZ (bu Kapanis'in isi, Parca 7).
        /// </summary>
        public SonucModel SahneDurdur()
        {
            try
            {
                CancellationTokenSource kaynak;
                lock (_kilit)
                {
                    kaynak = _sahneKaynak;
                }

                if (kaynak == null)
                {
                    return SonucModel.HataSonuc("Calisan bir sahne yok.");
                }

                try
                {
                    kaynak.Cancel();
                }
                catch (Exception ex)
                {
                    Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " SahneDurdur.Cancel hatasi: " + ex.Message);
                }

                SonucModel kosuSonuc = _kosuServisi.KosuDurdur();
                if (!kosuSonuc.Basarili)
                {
                    LogHelper.Uyari(YoraSabitler.LOG_ONEKI_SIM + " SahneDurdur: kosu durdurulamadi: " + kosuSonuc.Mesaj);
                }

                return SonucModel.BasariliSonuc("Sahne durduruluyor.");
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " SahneDurdur sirasinda beklenmeyen hata.", ex);
                return SonucModel.HataSonuc("Sahne durdurulamadi (beklenmeyen hata).");
            }
        }

        // =====================================================================
        // API 3 — AnlikAdim (ekran gostergesi icin)
        // =====================================================================

        /// <summary>Sahnenin o andaki OLCULMUS asamasi. Exception sizdirmaz.</summary>
        public YoraSahneAdimi AnlikAdim()
        {
            try
            {
                lock (_kilit)
                {
                    return _adim;
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " AnlikAdim hatasi: " + ex.Message);
                return YoraSahneAdimi.Bosta;
            }
        }

        // =====================================================================
        // Yardimci
        // =====================================================================

        /// <summary>Adimi degistirir ve YoraYayinci'ye "sahne" tipi paket ekler. Exception sizdirmaz.</summary>
        private static void AdimiDegistir(YoraSahneAdimi yeniAdim, Guid? kosuId, string bilgi = null)
        {
            try
            {
                lock (_kilit)
                {
                    _adim = yeniAdim;
                }

                YoraYayinci.Ekle(YoraYayinci.OLAY_TIPI_SAHNE, kosuId, new
                {
                    adim = yeniAdim.ToString(),
                    bilgi = bilgi
                });
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " AdimiDegistir hatasi: " + ex.Message);
            }
        }
    }
}
