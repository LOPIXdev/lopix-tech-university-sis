using System.Collections.Generic;

namespace OBSbbs.Yeda.Models
{
    /// <summary>
    /// Bir AI cagrisinin sonucu. Saglayicidan (Gemini / Anthropic) bagimsizdir:
    /// tum saglayicilar cevabi bu tipe cevirir.
    ///
    /// SOZLESME: AI katmanindan ASLA exception disari cikmaz; her hata
    /// <see cref="Basarili"/> = false olan bir AiCevap'a donusur.
    /// Salt POCO, tamamen RAM tabanlidir.
    /// </summary>
    public class AiCevap
    {
        public AiCevap()
        {
            Kaynaklar = new List<string>();
            HataTipi = HataYok;
        }

        // --- HataTipi icin gecerli degerler ---

        /// <summary>Hata yok.</summary>
        public const string HataYok = "yok";

        /// <summary>Ayar/anahtar/model hatasi. Kullanici mudahalesi gerekir, RETRY EDILMEZ.</summary>
        public const string HataYapilandirma = "yapilandirma";

        /// <summary>Aga erisilemedi (DNS, TLS, baglanti). Retry edilebilir.</summary>
        public const string HataAg = "ag";

        /// <summary>Istek sure sinirini asti.</summary>
        public const string HataZamanAsimi = "zaman_asimi";

        /// <summary>Istek/kota limiti doldu (429).</summary>
        public const string HataKota = "kota";

        /// <summary>Saglayici tarafinda hata veya bos/filtrelenmis yanit.</summary>
        public const string HataApi = "api";

        /// <summary>Siniflandirilamayan hata.</summary>
        public const string HataBilinmeyen = "bilinmeyen";

        /// <summary>Cagri basarili mi? false ise <see cref="Metin"/> guvenilir degildir.</summary>
        public bool Basarili { get; set; }

        /// <summary>Modelin urettigi cevap metni. Hata halinde null olabilir.</summary>
        public string Metin { get; set; }

        /// <summary>
        /// Hata sinifi: "yok", "yapilandirma", "ag", "zaman_asimi",
        /// "kota", "api", "bilinmeyen".
        /// </summary>
        public string HataTipi { get; set; }

        /// <summary>
        /// Kullaniciya gosterilebilir hata aciklamasi.
        /// DIKKAT: buraya API anahtari veya ham yanit govdesi YAZILMAZ.
        /// </summary>
        public string HataMesaji { get; set; }

        /// <summary>Cagrinin toplam suresi (ms).</summary>
        public long SureMs { get; set; }

        /// <summary>Saglayicinin bildirdigi toplam token sayisi. Bilinmiyorsa 0.</summary>
        public int KullanilanToken { get; set; }

        /// <summary>
        /// Cevaba baglam olarak verilen RAG parcalarinin referanslari
        /// (orn "Faz 4: Başlık 4.3 — Dönem Tanımlamaları"). Asla null olmaz.
        /// </summary>
        public List<string> Kaynaklar { get; set; }
    }
}
