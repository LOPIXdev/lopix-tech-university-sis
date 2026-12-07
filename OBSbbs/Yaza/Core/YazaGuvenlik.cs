using System;
using System.Collections.Concurrent;
using System.Configuration;
using OBSbbs.Helpers;

namespace OBSbbs.Yaza.Core
{
    /// <summary>
    /// YAZA gizli giriş kapısının parola ve hız-sınırı mantığı.
    /// <para>
    /// Parola <c>Web.config</c> içindeki <c>appSettings["YazaParola"]</c> anahtarından
    /// okunur; değer izlenmeyen <c>Secrets.local.config</c> dosyasından gelir. Anahtar yoksa,
    /// boşsa veya bir redaksiyon işareti içeriyorsa konsol KAPALI kalır: gömülü varsayılan
    /// parola YOKTUR (CLEAN-03, fail-closed).
    /// </para>
    /// <para>
    /// Hız sınırı ana projedeki <c>Helpers/GirisHizSiniri.cs</c> desenini örnek alır
    /// ama ONA DOKUNMAZ; tamamen ayrı, statik bir sayaç tutar.
    /// </para>
    /// </summary>
    public static class YazaGuvenlik
    {
        /// <summary>Hız-sınırı penceresi (dakika).</summary>
        private const int PencereDakika = 5;

        /// <summary>Pencere içinde izin verilen azami başarısız deneme.</summary>
        private const int MaxBasarisiz = 10;

        private sealed class Sayac
        {
            public int Basarisiz;
            public DateTime PencereBaslangic;
        }

        private static readonly ConcurrentDictionary<string, Sayac> _sayaclar =
            new ConcurrentDictionary<string, Sayac>();

        /// <summary>
        /// Geçerli konsol parolası. Yapılandırılmamışsa (anahtar yok, boş veya
        /// redaksiyon işareti) boş string döner.
        /// </summary>
        public static string Parola
        {
            get
            {
                return GizliAyar.Temizle(ConfigurationManager.AppSettings["YazaParola"]);
            }
        }

        /// <summary>Konsol parolası geçerli biçimde yapılandırılmış mı?</summary>
        public static bool Yapilandirildi
        {
            get { return Parola.Length > 0; }
        }

        /// <summary>
        /// Girilen parolanın doğru olup olmadığını döndürür. Karşılaştırma
        /// trim'li ve <see cref="StringComparison.Ordinal"/>'dir.
        /// </summary>
        public static bool ParolaDogruMu(string girilen)
        {
            // Parola yapılandırılmamışsa hiçbir girdi (boş girdi dahil) kabul edilmez.
            string beklenen = Parola;
            if (girilen == null || beklenen.Length == 0)
            {
                return false;
            }

            return string.Equals(girilen.Trim(), beklenen, StringComparison.Ordinal);
        }

        /// <summary>
        /// Verilen IP için hız sınırının aşılıp aşılmadığını döndürür.
        /// Sayacı ARTIRMAZ; yalnızca mevcut durumu okur.
        /// </summary>
        public static bool HizSiniriAsildiMi(string ip)
        {
            if (string.IsNullOrEmpty(ip))
            {
                return false;
            }

            Sayac sayac;
            if (!_sayaclar.TryGetValue(ip, out sayac))
            {
                return false;
            }

            lock (sayac)
            {
                if ((DateTime.Now - sayac.PencereBaslangic).TotalMinutes > PencereDakika)
                {
                    sayac.Basarisiz = 0;
                    sayac.PencereBaslangic = DateTime.Now;
                    return false;
                }

                return sayac.Basarisiz >= MaxBasarisiz;
            }
        }

        /// <summary>Verilen IP için başarısız deneme sayacını bir artırır.</summary>
        public static void BasarisizDeneme(string ip)
        {
            if (string.IsNullOrEmpty(ip))
            {
                return;
            }

            Sayac sayac = _sayaclar.GetOrAdd(ip,
                _ => new Sayac { PencereBaslangic = DateTime.Now });

            lock (sayac)
            {
                if ((DateTime.Now - sayac.PencereBaslangic).TotalMinutes > PencereDakika)
                {
                    sayac.Basarisiz = 0;
                    sayac.PencereBaslangic = DateTime.Now;
                }

                sayac.Basarisiz++;
            }
        }

        /// <summary>Başarılı girişten sonra ilgili IP'nin sayacını sıfırlar.</summary>
        public static void Sifirla(string ip)
        {
            if (string.IsNullOrEmpty(ip))
            {
                return;
            }

            Sayac kaldirilan;
            _sayaclar.TryRemove(ip, out kaldirilan);
        }
    }
}
