using System;
using System.Collections.Concurrent;
using OBSbbs.Yeda.Models;

namespace OBSbbs.Yeda.Core
{
    /// <summary>
    /// Arka planda tamamlanan Notion yazimlarinin sonucunu, sonucu soracak
    /// bir sonraki HTTP istegine kadar RAM'de tutar. Seans anahtari basina
    /// TEK (en son) sonuc saklanir.
    ///
    /// <para>
    /// NEDEN SESSION DEGIL: Notion yazimi
    /// <c>HostingEnvironment.QueueBackgroundWorkItem</c> ile istek bittikten
    /// SONRA calisir. O noktada <c>HttpContext.Current</c> null'dur, dolayisiyla
    /// Session'a yazmak mumkun degildir; istek nesnesini yakalayip sonradan
    /// yazmak da (thread-safe olmadigi ve InProc disi session modlarinda
    /// serilestirme istek sonunda bittigi icin) guvenilir degildir.
    /// Bu depo ayni islevi CLAUDE.md kural 9 ile uyumlu sekilde,
    /// tamamen RAM uzerinde saglar.
    /// </para>
    ///
    /// Veritabanina dokunmaz. Hicbir metodu exception firlatmaz.
    /// </summary>
    public static class NotionDurumDeposu
    {
        /// <summary>
        /// Ayni anda tutulan en fazla seans kaydi. Asilirsa depo tamamen
        /// bosaltilir. GEREKCE: bu bir onbellek degil kisa omurlu bir posta
        /// kutusudur; sinirsiz buyumesi bellek sizintisi olur.
        /// </summary>
        private const int MaxKayit = 500;

        private static readonly ConcurrentDictionary<string, NotionSonuc> _depo =
            new ConcurrentDictionary<string, NotionSonuc>(StringComparer.Ordinal);

        /// <summary>
        /// Bir seans icin son Notion sonucunu yazar (varsa uzerine yazar).
        /// Anahtar veya sonuc bos ise hicbir sey yapmaz.
        /// </summary>
        public static void Yaz(string anahtar, NotionSonuc sonuc)
        {
            if (string.IsNullOrEmpty(anahtar) || sonuc == null)
            {
                return;
            }

            try
            {
                if (_depo.Count >= MaxKayit)
                {
                    _depo.Clear();
                }

                _depo[anahtar] = sonuc;
            }
            catch (Exception)
            {
                // Durum bildirimi kaybolabilir; bu, not akisini bozmaz.
            }
        }

        /// <summary>
        /// Seansin son Notion sonucunu okur. Henuz sonuc yoksa null doner
        /// (yazim SURUYOR anlamina gelir).
        /// </summary>
        public static NotionSonuc Oku(string anahtar)
        {
            if (string.IsNullOrEmpty(anahtar))
            {
                return null;
            }

            try
            {
                NotionSonuc sonuc;
                return _depo.TryGetValue(anahtar, out sonuc) ? sonuc : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Seansin onceki sonucunu siler.
        /// GEREKCE: yeni bir not baslatilirken ONCEKI sonuc silinmezse,
        /// istemci daha ilk yoklamada eski basari kaydini gorup yazim
        /// bitti sanir.
        /// </summary>
        public static void Temizle(string anahtar)
        {
            if (string.IsNullOrEmpty(anahtar))
            {
                return;
            }

            try
            {
                NotionSonuc atilan;
                _depo.TryRemove(anahtar, out atilan);
            }
            catch (Exception)
            {
                // Yutulur: temizlenememesi en fazla bayat bir durum gosterir.
            }
        }
    }
}
