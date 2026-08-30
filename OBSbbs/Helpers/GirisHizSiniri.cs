// --- YENİ (EKLENECEK KISIM) ---
using System;
using System.Collections.Concurrent;
using OBSbbs.Ortak;

namespace OBSbbs.Helpers
{
    public static class GirisHizSiniri
    {
        private class Sayac { public int Deneme; public DateTime PencereBaslangic; }

        private static readonly ConcurrentDictionary<string, Sayac> _sayaclar = new ConcurrentDictionary<string, Sayac>();

        // MaxDeneme, YAZA modülü tarafından çalışma zamanında değiştirilebilmesi için
        // Ortak/Ayarlar.cs -> Ayarlar.GirisMaksDeneme'ye taşınmıştır. (YAZA Faz 0.3)
        private const int PencereDakika = 5;

        public static bool IzinVerilirMi(string ip)
        {
            if (string.IsNullOrEmpty(ip)) return true;

            var sayac = _sayaclar.GetOrAdd(ip, _ => new Sayac { PencereBaslangic = DateTime.Now });

            lock (sayac)
            {
                if ((DateTime.Now - sayac.PencereBaslangic).TotalMinutes > PencereDakika)
                {
                    sayac.Deneme = 0;
                    sayac.PencereBaslangic = DateTime.Now;
                }

                sayac.Deneme++;
                return sayac.Deneme <= Ayarlar.GirisMaksDeneme;
            }
        }
    }
}