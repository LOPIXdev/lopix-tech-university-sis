// --- YENİ (EKLENECEK KISIM) ---
using System;
using System.Collections.Concurrent;

namespace OBSbbs.Helpers
{
    public static class GirisHizSiniri
    {
        private class Sayac { public int Deneme; public DateTime PencereBaslangic; }

        private static readonly ConcurrentDictionary<string, Sayac> _sayaclar = new ConcurrentDictionary<string, Sayac>();

        private const int MaxDeneme = 15;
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
                return sayac.Deneme <= MaxDeneme;
            }
        }
    }
}