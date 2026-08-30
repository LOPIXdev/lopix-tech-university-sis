using System;
using Newtonsoft.Json;

namespace OBSbbs.Yaza.Models
{
    /// <summary>
    /// <c>dbo.YazaIslemGecmisi</c> satirinin islem gecmisi ekrani icin hazirlanmis
    /// ozeti.
    /// <para>
    /// Bu tip EDMX'e EKLENMEZ; <c>Database.SqlQuery&lt;YazaIslemOzeti&gt;(...)</c> ile
    /// ham SQL uzerinden doldurulur. Set edilebilir alan adlari SELECT'teki kolon
    /// (ya da alias) adlariyla BIREBIR ayni olmalidir.
    /// </para>
    /// <para>
    /// <see cref="Baslik"/> <c>YazaIslemGecmisi</c>'nde tutulmaz; sorguda
    /// <c>dbo.YazaAyar</c> ile LEFT JOIN yapilarak alias'lanir. Ayar katalogdan
    /// kalkmis olabilecegi icin JOIN LEFT'tir ve bulunamazsa anahtarin kendisi
    /// gosterilir.
    /// </para>
    /// </summary>
    public class YazaIslemOzeti
    {
        /// <summary>Islemin dis dunyaya acilan kimligi (Guid).</summary>
        public Guid IslemKodu { get; set; }

        /// <summary>Degistirilen katalog anahtari, orn "MAKSIMUM_KREDI".</summary>
        public string Anahtar { get; set; }

        /// <summary>Ayarin okunur basligi (katalogdan JOIN ile gelir).</summary>
        public string Baslik { get; set; }

        /// <summary>
        /// Canliya alinmadan hemen once okunmus onceki deger. Yalnizca
        /// <c>Durum='Canli'</c> ve sonrasindaki satirlarda doludur; geri almanin
        /// kaynagidir.
        /// </summary>
        public string EskiDeger { get; set; }

        /// <summary>Uygulanmasi istenen / uygulanmis yeni deger.</summary>
        public string YeniDeger { get; set; }

        /// <summary>
        /// Islemin yasam dongusundeki durumu; <see cref="YazaSabitler"/> icindeki
        /// DURUM_* sabitlerinden biri.
        /// </summary>
        public string Durum { get; set; }

        /// <summary>Islemi baslatan kullanicinin adi soyadi; bilinmiyorsa null.</summary>
        public string KullaniciAdi { get; set; }

        /// <summary>Kullanicinin konsola yazdigi ham dogal dil istegi.</summary>
        public string DogalDilIstek { get; set; }

        /// <summary>Onerinin olusturuldugu an (Kapi 1).</summary>
        public DateTime OlusturmaTarihi { get; set; }

        /// <summary>
        /// Islemin kapandigi an (onaylandi / geri alindi / reddedildi);
        /// hala acikken null.
        /// </summary>
        public DateTime? SonlandirmaTarihi { get; set; }

        // -----------------------------------------------------------------
        // Hesaplanan uyeler (tabloda kolonu yoktur; SqlQuery bunlari yok sayar)
        // -----------------------------------------------------------------

        /// <summary>
        /// Bu islem su an geri alinabilir mi? Yalnizca canliya alinmis ama henuz
        /// kalici olarak onaylanmamis islemler geri alinabilir.
        /// </summary>
        [JsonProperty("geriAlinabilirMi")]
        public bool GeriAlinabilirMi
        {
            get
            {
                return string.Equals(Durum, YazaSabitler.DURUM_CANLI,
                    StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}
