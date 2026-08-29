namespace OBSbbs.Yeda.Models
{
    /// <summary>
    /// RAG indeksinin tek bir parcasi (chunk). Bir markdown basliginin altindaki
    /// temizlenmis ham metni ve o basligin baglam bilgisini tutar.
    /// Tamamen RAM tabanlidir; veritabaniyla iliskisi yoktur.
    /// </summary>
    public class RagChunk
    {
        /// <summary>Kaynak dosya adi (orn "Staj_Egitim_Seti.md").</summary>
        public string Kaynak { get; set; }

        /// <summary>Faz numarasi (orn "4"). Faza ait degilse null.</summary>
        public string FazNo { get; set; }

        /// <summary>Faz basligi (orn "FAZ 4 — Admin Paneli ve Tanimlama Modulleri (CRUD)").</summary>
        public string FazBaslik { get; set; }

        /// <summary>Bolum numarasi (orn "4.3"). Faz koku veya numarasiz baslik ise null.</summary>
        public string BolumNo { get; set; }

        /// <summary>Bolum basligi (orn "Donem Tanimlamalari").</summary>
        public string BolumBaslik { get; set; }

        /// <summary>Basligin altindaki temizlenmis ham metin.</summary>
        public string Icerik { get; set; }

        /// <summary>Dosyadaki baslangic satiri (1 tabanli).</summary>
        public int SatirNo { get; set; }

        /// <summary>
        /// Bolumun icerigindeki toggle/alt-liste satirlarindan tespit edilen,
        /// egitim setinde bu bolumu bulmaya yarayan somut arama ifadesi
        /// (orn "Services/OgrenciServisi.cs" veya "Services/OgrenciServisi.cs
        /// oluşturuldu"). Boyle bir satir yoksa null.
        /// </summary>
        public string AramaIpucu { get; set; }

        /// <summary>
        /// Insan tarafindan okunabilir referans etiketi.
        /// Orn: "Faz 4: Baslik 4.3 — Donem Tanimlamalari".
        /// AramaIpucu doluysa sonuna "(arama ipucu: '...')" eklenir.
        /// </summary>
        public string Referans
        {
            get
            {
                if (!string.IsNullOrEmpty(FazNo) && !string.IsNullOrEmpty(BolumNo))
                {
                    string temel = "Faz " + FazNo + ": Başlık " + BolumNo + " — " + (BolumBaslik ?? string.Empty);

                    if (!string.IsNullOrEmpty(AramaIpucu))
                    {
                        return temel + " (arama ipucu: '" + AramaIpucu + "')";
                    }

                    return temel;
                }

                if (!string.IsNullOrEmpty(FazNo))
                {
                    return "Faz " + FazNo + " — " + (FazBaslik ?? string.Empty);
                }

                if (!string.IsNullOrEmpty(BolumBaslik))
                {
                    return BolumBaslik;
                }

                if (!string.IsNullOrEmpty(FazBaslik))
                {
                    return FazBaslik;
                }

                return Kaynak ?? string.Empty;
            }
        }
    }
}
