using System;

namespace OBSbbs.Helpers
{
    /// <summary>
    /// Gizli yapilandirma degerleri (parola, API anahtari, token, ozel sayfa ID'si)
    /// icin ortak dogrulama (CLEAN-03).
    /// <para>
    /// Depo gecmisi temizlenirken gercek degerlerin yerine "***REDACTED-..." isaretleri
    /// yazildi. Bu isaretler HERKESCE BILINEN metinlerdir ve hicbir kosulda gecerli bir
    /// parola veya anahtar olarak kabul edilmemelidir.
    /// </para>
    /// <para>
    /// Kural: deger bos/bosluk ise VEYA "REDACTED" iceriyorsa "yapilandirilmamis" sayilir
    /// ve ilgili ozellik KAPALI kalir (fail-closed). Gercek degerler izlenmeyen
    /// Secrets.local.config dosyasinda veya ortam degiskenlerinde tutulur.
    /// </para>
    /// </summary>
    public static class GizliAyar
    {
        /// <summary>Redaksiyon isaretlerinin ortak parcasi.</summary>
        private const string IsaretParcasi = "REDACTED";

        /// <summary>Deger bir redaksiyon isareti / yer tutucu iceriyor mu?</summary>
        public static bool YerTutucuMu(string deger)
        {
            return deger != null && deger.IndexOf(IsaretParcasi, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>Deger kullanilabilir bir gizli deger mi (bos degil, isaret degil)?</summary>
        public static bool GecerliMi(string deger)
        {
            return !string.IsNullOrWhiteSpace(deger) && !YerTutucuMu(deger);
        }

        /// <summary>Gecerliyse trim'li degeri, degilse bos string doner.</summary>
        public static string Temizle(string ham)
        {
            return GecerliMi(ham) ? ham.Trim() : string.Empty;
        }
    }
}
