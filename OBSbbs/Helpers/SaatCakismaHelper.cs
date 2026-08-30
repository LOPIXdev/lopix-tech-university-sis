using System;
using OBSbbs.Models.Entity;
using OBSbbs.Ortak;

namespace OBSbbs.Helpers
{
    public static class SaatCakismaHelper
    {
        // 5.2.2.4: Saf Fonksiyon (Pure Function) - Hiçbir yere bağlı değil, sadece girdi alır çıktı verir.
        public static bool CakisiyorMu(DersSaatleri mevcutSaat, DersSaatleri yeniSaat)
        {
            // YAZA Faz 0.3: Çakışma denetimi kapatıldıysa hiçbir ders çakışmıyor sayılır.
            if (!Ayarlar.CakismaKontroluAktif) return false;

            // 5.2.2.3: Günler farklıysa zaten çakışma yoktur (Ucuz Eleme)
            if (mevcutSaat.Gun != yeniSaat.Gun)
                return false;

            // 5.2.2.4.1: Aynı gündeyse aralık kesişim testi uygulanır.
            // Sınır durumu: 11:00'da bitip 11:00'da başlayan dersler bu formül sayesinde çakışmaz.
            // Yönler çok kritik: (YeniBaşlangıç < MevcutBitiş) VE (MevcutBaşlangıç < YeniBitiş)
            return (yeniSaat.BaslangicSaati < mevcutSaat.BitisSaati) && (mevcutSaat.BaslangicSaati < yeniSaat.BitisSaati);
        }
    }
}