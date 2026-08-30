using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace OBSbbs.Yaza.Models
{
    /// <summary>
    /// <c>dbo.YazaAyar</c> katalog tablosunun bir satirini temsil eden POCO.
    /// <para>
    /// Bu tip EDMX'e EKLENMEZ; <c>Database.SqlQuery&lt;YazaAyarTanim&gt;(...)</c> ile
    /// ham SQL uzerinden doldurulur. Bu yuzden asagidaki set edilebilir alan adlari
    /// SELECT'teki kolon adlariyla BIREBIR ayni olmalidir.
    /// </para>
    /// <para>
    /// Katalog, YAZA'nin degistirmesine izin verilen is kurallarinin beyaz listesidir.
    /// Bu tabloda olmayan hicbir sey degistirilemez.
    /// </para>
    /// </summary>
    public class YazaAyarTanim
    {
        // -----------------------------------------------------------------
        // Tablo kolonlariyla birebir eslesen alanlar
        // -----------------------------------------------------------------

        /// <summary>Birincil anahtar (<c>YazaAyar.AyarID</c>).</summary>
        public int AyarID { get; set; }

        /// <summary>Ayarin benzersiz mantiksal anahtari, orn "MAKSIMUM_KREDI".</summary>
        public string Anahtar { get; set; }

        /// <summary>Ayarin su anki gecerli degeri (metin olarak saklanir).</summary>
        public string Deger { get; set; }

        /// <summary>Fabrika/varsayilan deger; "sifirla" islemlerinde kullanilir.</summary>
        public string VarsayilanDeger { get; set; }

        /// <summary>Deger tipi: "int" | "bool" | "date" | "string".</summary>
        public string VeriTipi { get; set; }

        /// <summary>Alt sinir (int/date icin anlamli); tanimsizsa null.</summary>
        public string MinDeger { get; set; }

        /// <summary>Ust sinir (int/date icin anlamli); tanimsizsa null.</summary>
        public string MaxDeger { get; set; }

        /// <summary>Kullaniciya gosterilecek okunur baslik.</summary>
        public string Baslik { get; set; }

        /// <summary>Ayarin ne ise yaradigini anlatan aciklama; null olabilir.</summary>
        public string Aciklama { get; set; }

        /// <summary>
        /// Bu ayarin etkiledigi dosya/ekranlarin JSON dizisi (metin).
        /// Ayristirilmis hali icin <see cref="EtkiAlani"/> kullanilir.
        /// </summary>
        public string EtkiAlaniJson { get; set; }

        /// <summary>Risk seviyesi: 1 = Dusuk, 2 = Orta, 3 = Yuksek.</summary>
        public byte RiskSeviyesi { get; set; }

        /// <summary>Degisikligin uygulanacagi gercek tablo, orn "Donemler".</summary>
        public string HedefTablo { get; set; }

        /// <summary>Degisikligin uygulanacagi gercek kolon; <c>YazaAyar</c> hedefliyse null.</summary>
        public string HedefKolon { get; set; }

        /// <summary>Katalogda aktif mi? Pasif satirlar YAZA'ya hic gorunmez.</summary>
        public bool Aktif { get; set; }

        /// <summary>
        /// Bu ayar Kapi 2 (Sandbox) ile test ortaminda denenebilir mi?
        /// <para>
        /// Sandbox override'i RAM'de tutulur ve cekirdege
        /// <c>Ortak.Ayarlar.SandboxCozucu</c> uzerinden baglanir;
        /// <c>Ortak.Ayarlar</c> ise yalnizca <c>dbo.YazaAyar</c> anahtarlarini okur.
        /// Bu yuzden <see cref="HedefTablo"/>'su gercek bir is tablosu olan
        /// (orn. <c>Donemler</c>) ayarlarda override ilgili servislere GORUNMEZ:
        /// o servisler degeri dogrudan kendi tablosundan okur. Bu satirlar
        /// <c>02_YazaSandboxDestekli.sql</c> ile false isaretlenir ve dogrudan
        /// Kapi 3 (Canli + geri alma) ile yonetilir.
        /// </para>
        /// </summary>
        public bool SandboxDestekli { get; set; }

        /// <summary>Son guncelleme zamani; hic guncellenmediyse null.</summary>
        public DateTime? GuncellemeTarihi { get; set; }

        // -----------------------------------------------------------------
        // Hesaplanan uyeler (tabloda kolonu yoktur; SqlQuery bunlari yok sayar)
        // -----------------------------------------------------------------

        /// <summary>
        /// <see cref="EtkiAlaniJson"/> icindeki metni <c>List&lt;string&gt;</c> olarak
        /// ayristirir. Icerik bos, bozuk veya ayristirilamazsa BOS liste doner
        /// (hicbir kosulda exception firlatmaz).
        /// </summary>
        [JsonIgnore]
        public List<string> EtkiAlani
        {
            get
            {
                if (string.IsNullOrWhiteSpace(EtkiAlaniJson))
                {
                    return new List<string>();
                }

                try
                {
                    List<string> liste = JsonConvert.DeserializeObject<List<string>>(EtkiAlaniJson);
                    return liste ?? new List<string>();
                }
                catch (Exception)
                {
                    // Bozuk JSON katalog satirini kullanilamaz kilmamali.
                    return new List<string>();
                }
            }
        }

        /// <summary>
        /// <see cref="RiskSeviyesi"/> degerinin okunur Turkce etiketi.
        /// 1: "Dusuk", 2: "Orta", 3: "Yuksek", diger: "Bilinmiyor".
        /// </summary>
        [JsonIgnore]
        public string RiskEtiketi
        {
            get
            {
                switch (RiskSeviyesi)
                {
                    case 1: return "Düşük";
                    case 2: return "Orta";
                    case 3: return "Yüksek";
                    default: return "Bilinmiyor";
                }
            }
        }

        /// <summary>
        /// <see cref="RiskSeviyesi"/> degerine karsilik gelen Bootstrap 5 renk sinifi.
        /// 1: "success", 2: "warning", 3: "danger", diger: "secondary".
        /// </summary>
        [JsonIgnore]
        public string RiskRengi
        {
            get
            {
                switch (RiskSeviyesi)
                {
                    case 1: return "success";
                    case 2: return "warning";
                    case 3: return "danger";
                    default: return "secondary";
                }
            }
        }
    }
}
