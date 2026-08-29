using System.Threading.Tasks;
using OBSbbs.Yeda.Models;

namespace OBSbbs.Yeda.Services
{
    /// <summary>
    /// AI saglayici sozlesmesi. YEDA'nin geri kalani yalnizca bu arayuzu bilir;
    /// Gemini mi Anthropic mi kullanildigi <see cref="YedaAiService"/> disinda
    /// hicbir yeri ilgilendirmez.
    ///
    /// SOZLESME: <see cref="SorAsync"/> ASLA exception firlatmaz.
    /// Her hata, Basarili=false olan bir <see cref="AiCevap"/> olarak doner.
    /// </summary>
    public interface IYedaAiSaglayici
    {
        /// <summary>Saglayicinin kisa adi ("gemini", "anthropic"). Teshis/log icin.</summary>
        string Ad { get; }

        /// <summary>
        /// Modele tek turluk bir soru gonderir.
        /// </summary>
        /// <param name="sistemTalimati">Persona / sistem talimati.</param>
        /// <param name="kullaniciMetni">Gozlem baglami + kullanici sorusu.</param>
        Task<AiCevap> SorAsync(string sistemTalimati, string kullaniciMetni);
    }
}
