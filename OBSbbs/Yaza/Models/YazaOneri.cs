using System;
using System.Collections.Generic;

namespace OBSbbs.Yaza.Models
{
    /// <summary>
    /// Kapi 1'de (Oneri) ekranda gosterilen "diff karti"nin tam modeli.
    /// <para>
    /// Bu nesne olusturuldugunda sistem durumu DEGISMEZ. Yalnizca kullaniciya
    /// "sunu su sekilde degistirecegim" onerisini sunar. Sandbox / Canli kapilarina
    /// gecis ayri adimlardir.
    /// </para>
    /// </summary>
    public class YazaOneri
    {
        /// <summary>Bu oneriyi izleyen islem kodu (YazaIslemGecmisi.IslemKodu).</summary>
        public Guid IslemKodu { get; set; }

        /// <summary>Degistirilecek katalog anahtari.</summary>
        public string Anahtar { get; set; }

        /// <summary>Kullaniciya gosterilecek okunur baslik.</summary>
        public string Baslik { get; set; }

        /// <summary>Ayarin su anki ham degeri.</summary>
        public string EskiDeger { get; set; }

        /// <summary>Onerilen yeni ham deger (normalize edilmis).</summary>
        public string YeniDeger { get; set; }

        /// <summary>Eski degerin okunur gosterimi (bool -&gt; "Acik"/"Kapali" gibi).</summary>
        public string EskiDegerGosterim { get; set; }

        /// <summary>Yeni degerin okunur gosterimi.</summary>
        public string YeniDegerGosterim { get; set; }

        /// <summary>Risk seviyesi: 1 = Dusuk, 2 = Orta, 3 = Yuksek.</summary>
        public byte RiskSeviyesi { get; set; }

        /// <summary>Risk seviyesinin okunur etiketi.</summary>
        public string RiskEtiketi { get; set; }

        /// <summary>Risk seviyesine karsilik gelen renk sinifi (Bootstrap).</summary>
        public string RiskRengi { get; set; }

        /// <summary>Bu degisiklikten etkilenen dosyalar.</summary>
        public List<string> EtkilenenDosyalar { get; set; }

        /// <summary>Bu degisiklikten etkilenen ekranlar.</summary>
        public List<string> EtkilenenEkranlar { get; set; }

        /// <summary>Yazilim bilmeyen kullaniciya gore 1-2 cumlelik ozet.</summary>
        public string KullaniciOzeti { get; set; }

        /// <summary>Gelistirici icin teknik aciklama.</summary>
        public string TeknikOzet { get; set; }

        /// <summary>Izin verilen aralik metni ("15 - 45" gibi); yoksa null.</summary>
        public string IzinVerilenAralik { get; set; }

        /// <summary>Oneriyi ureten cozucu: "gemini" | "yerel" | "senaryo".</summary>
        public string Kaynak { get; set; }

        /// <summary>Onerinin olusturulma zamani.</summary>
        public DateTime OlusturmaTarihi { get; set; }

        /// <summary>Yeni bir oneri iskeleti olusturur (bos listelerle).</summary>
        public YazaOneri()
        {
            EtkilenenDosyalar = new List<string>();
            EtkilenenEkranlar = new List<string>();
            OlusturmaTarihi = DateTime.Now;
        }
    }
}
