using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace OBSbbs.Yora.Core
{
    /// <summary>
    /// Anonim mobil kumanda kapisinin <b>KATMAN 4</b> hiz siniri: IP basina
    /// saniyede <see cref="YoraAyar.KumandaSaniyeBasiIstek"/> istekten fazlasi
    /// reddedilir.
    /// <para>
    /// <b>Desen kaynagi:</b> <c>Helpers/GirisHizSiniri.cs</c>'in bellek ici
    /// <see cref="ConcurrentDictionary{TKey,TValue}"/> + kayan pencere sayaci
    /// deseni TAKLIT edilmistir. O dosyaya DOKUNULMAMISTIR: giris ekraninin
    /// penceresi 5 DAKIKA (parola deneme sayisi), buradaki pencere 1 SANIYEDIR
    /// (istek akisi); iki farkli amaci tek sayaca bindirmek ikisini de bozardi.
    /// </para>
    /// <para>
    /// <b>X-Forwarded-For notu (ONEMLI).</b> Cloudflare arkasindayiz; istegi
    /// yapan gercek istemcinin adresi <c>Request.UserHostAddress</c>'te DEGIL,
    /// <c>X-Forwarded-For</c> basliginda olabilir. Bu baslik OKUNUR ama ONA
    /// GUVENILMEZ: istemci tarafindan serbestce uydurulabilir (spoof). Bu yuzden
    /// anahtar <b>hem uzak IP hem de iletilen deger</b> ile uretilir
    /// (<see cref="AnahtarUret"/>). Sonuc olarak:
    /// <list type="bullet">
    /// <item>Ayni Cloudflare kenar sunucusundan gelen FARKLI juri uyeleri ayni
    /// kovaya dusup birbirini kilitlemez (iletilen deger ayirir).</item>
    /// <item>Basligi surekli degistiren bir saldirgan yine de yeni kovalar
    /// uretebilir; bu katman <b>guvenlik siniri DEGILDIR</b>, kazara sel
    /// (F5'e yaslanan bir telefon, otomatik yenileyen sekme) ve kaba tekrar
    /// icin bir emniyet supabidir. Gercek yetki siniri KATMAN 1'dir (token).</item>
    /// </list>
    /// </para>
    /// <para>
    /// Hicbir public metot exception sizdirmaz (CLAUDE_YORA.md Bolum 10).
    /// Beklenmeyen bir ic hatada <see cref="IzinVerilirMi"/> <c>true</c> doner
    /// (fail-open): bozulan bir sayac yuzunden juri kumandasinin sunum ortasinda
    /// olmesi, sayacin o an calismamasindan daha kotudur; kapinin asil kilidi
    /// zaten Katman 1'dir.
    /// </para>
    /// </summary>
    public static class YoraKumandaHizSiniri
    {
        private const string LOG_ONEKI = YoraSabitler.LOG_ONEKI + "[KUMANDA]";

        /// <summary>Kayan pencere genisligi (saniye). Ayar DEGIL, bu sinifin tanimidir: "saniye basina istek".</summary>
        private const int PencereSaniye = 1;

        /// <summary>
        /// Sozluk anahtarinin en fazla uzunlugu. X-Forwarded-For disaridan
        /// gelir ve cok uzun olabilir; kesilmezse bellekte sisme yapar.
        /// </summary>
        private const int AnahtarMaksUzunluk = 120;

        /// <summary>Sozluk bu sayiyi asinca bayat kayitlar temizlenir.</summary>
        private const int TemizlikEsigi = 2000;

        /// <summary>Bu kadar saniyedir dokunulmamis kayit bayattir.</summary>
        private const int BayatlamaSaniye = 60;

        /// <summary>Anahtari olmayan (IP okunamayan) istekler icin ortak kova.</summary>
        private const string BILINMEYEN = "-";

        private sealed class Sayac
        {
            public int Istek;
            public DateTime PencereBaslangic;
            public DateTime SonDokunma;
        }

        private static readonly ConcurrentDictionary<string, Sayac> _sayaclar =
            new ConcurrentDictionary<string, Sayac>(StringComparer.Ordinal);

        /// <summary>Ayni anda tek temizlik calissin diye 0/1 bayrak.</summary>
        private static int _temizlikBayragi;

        /// <summary>
        /// Hiz siniri anahtarini uretir. Uzak IP ve (varsa) iletilen adres
        /// BIRLIKTE kullanilir; gerekce icin sinif dokumantasyonundaki
        /// "X-Forwarded-For notu"na bakiniz. ASLA null donmez.
        /// </summary>
        /// <param name="uzakIp">TCP baglantisinin karsi ucu (<c>Request.UserHostAddress</c>) — GUVENILIR.</param>
        /// <param name="forwardedBasligi">Ham <c>X-Forwarded-For</c> basligi — GUVENILMEZ, yalnizca ayristirma amacli.</param>
        public static string AnahtarUret(string uzakIp, string forwardedBasligi)
        {
            try
            {
                string uzak = Temizle(uzakIp);
                string iletilen = Temizle(IlkForwardedDegeri(forwardedBasligi));

                string anahtar = uzak + "|" + iletilen;

                return anahtar.Length > AnahtarMaksUzunluk
                    ? anahtar.Substring(0, AnahtarMaksUzunluk)
                    : anahtar;
            }
            catch (Exception ex)
            {
                Trace.TraceError(LOG_ONEKI + " AnahtarUret hatasi: " + ex.Message);
                return BILINMEYEN;
            }
        }

        /// <summary>
        /// <paramref name="anahtar"/> icin bu saniyede bir istek daha yapilmasina
        /// izin verilir mi. Cagri sayaci HER ZAMAN artirir (reddedilen istek de
        /// pencereye yazilir), boylece sinira dayanan bir istemci geri cekilmeden
        /// pencereyi acamaz.
        /// </summary>
        public static bool IzinVerilirMi(string anahtar)
        {
            try
            {
                if (string.IsNullOrEmpty(anahtar))
                {
                    anahtar = BILINMEYEN;
                }

                int sinir = YoraAyar.KumandaSaniyeBasiIstek;
                DateTime simdi = DateTime.UtcNow;

                Sayac sayac = _sayaclar.GetOrAdd(anahtar,
                    _ => new Sayac { PencereBaslangic = simdi, SonDokunma = simdi });

                bool izin;

                lock (sayac)
                {
                    if ((simdi - sayac.PencereBaslangic).TotalSeconds >= PencereSaniye)
                    {
                        sayac.Istek = 0;
                        sayac.PencereBaslangic = simdi;
                    }

                    sayac.Istek++;
                    sayac.SonDokunma = simdi;
                    izin = sayac.Istek <= sinir;
                }

                GerekirseTemizle(simdi);

                return izin;
            }
            catch (Exception ex)
            {
                // Fail-open: bkz. sinif dokumantasyonu.
                Trace.TraceError(LOG_ONEKI + " IzinVerilirMi hatasi (istek gecirildi): " + ex.Message);
                return true;
            }
        }

        /// <summary>
        /// Test/teshis icin sayaclari sifirlar. Uretim akisinda cagrilmaz.
        /// </summary>
        public static void Sifirla()
        {
            try
            {
                _sayaclar.Clear();
            }
            catch (Exception ex)
            {
                Trace.TraceError(LOG_ONEKI + " Sifirla hatasi: " + ex.Message);
            }
        }

        // -----------------------------------------------------------------
        // Yardimcilar
        // -----------------------------------------------------------------

        /// <summary>
        /// <c>X-Forwarded-For: istemci, proxy1, proxy2</c> zincirinin ILK
        /// (istemciye en yakin) degerini dondurur. Bos/yoksa <see cref="BILINMEYEN"/>.
        /// </summary>
        private static string IlkForwardedDegeri(string baslik)
        {
            if (string.IsNullOrWhiteSpace(baslik))
            {
                return BILINMEYEN;
            }

            int virgul = baslik.IndexOf(',');
            string ilk = virgul >= 0 ? baslik.Substring(0, virgul) : baslik;

            ilk = ilk.Trim();
            return ilk.Length == 0 ? BILINMEYEN : ilk;
        }

        /// <summary>
        /// Anahtar parcasini normalize eder: bos ise <see cref="BILINMEYEN"/>,
        /// ayirici ve kontrol karakterleri ayiklanir (disaridan gelen deger
        /// sozluk anahtarini bozamasin).
        /// </summary>
        private static string Temizle(string parca)
        {
            if (string.IsNullOrWhiteSpace(parca))
            {
                return BILINMEYEN;
            }

            var sonuc = new System.Text.StringBuilder(parca.Length);

            for (int i = 0; i < parca.Length; i++)
            {
                char c = parca[i];

                if (c == '|' || char.IsControl(c) || char.IsWhiteSpace(c))
                {
                    continue;
                }

                sonuc.Append(c);
            }

            return sonuc.Length == 0 ? BILINMEYEN : sonuc.ToString();
        }

        /// <summary>
        /// Sozluk <see cref="TemizlikEsigi"/>'ni astiysa bayat kayitlari siler.
        /// Ayni anda yalnizca bir temizlik calisir; temizlik basarisiz olursa
        /// istek akisi ETKILENMEZ.
        /// </summary>
        private static void GerekirseTemizle(DateTime simdi)
        {
            try
            {
                if (_sayaclar.Count <= TemizlikEsigi)
                {
                    return;
                }

                if (Interlocked.CompareExchange(ref _temizlikBayragi, 1, 0) != 0)
                {
                    return;
                }

                try
                {
                    var silinecekler = new List<string>();

                    foreach (KeyValuePair<string, Sayac> cift in _sayaclar)
                    {
                        DateTime sonDokunma;
                        lock (cift.Value)
                        {
                            sonDokunma = cift.Value.SonDokunma;
                        }

                        if ((simdi - sonDokunma).TotalSeconds > BayatlamaSaniye)
                        {
                            silinecekler.Add(cift.Key);
                        }
                    }

                    for (int i = 0; i < silinecekler.Count; i++)
                    {
                        Sayac atilan;
                        _sayaclar.TryRemove(silinecekler[i], out atilan);
                    }
                }
                finally
                {
                    Interlocked.Exchange(ref _temizlikBayragi, 0);
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(LOG_ONEKI + " GerekirseTemizle hatasi: " + ex.Message);
            }
        }
    }
}
