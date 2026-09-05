using System.Threading.Tasks;
using OBSbbs.Yora.Models;

namespace OBSbbs.Yora.Core
{
    /// <summary>
    /// Her YORA senaryosunun uymasi gereken sozlesme. Senaryo govdeleri (FFB
    /// 3.2/3.3) bu arayuzu uygular; kayit <see cref="YoraSenaryoMotoru"/>'nun
    /// kendi statik yapicisinda yapilir (reflection ile kesif YOKTUR).
    /// <para>
    /// Bir senaryo DbContext'i DOGRUDAN ACMAZ: gerekli her sey
    /// <see cref="YoraSenaryoBaglami"/> uzerinden gelir (gölge katalog salt-okuma
    /// listeleri, log erisimi, iptal jetonu). Golge tablolara yazma ihtiyaci
    /// varsa bu, <see cref="Services.YoraSimSecimServisi"/> ile ayni erisim
    /// deseniyle (ham parametreli SQL, tablo adi YoraSabitler'den) senaryo
    /// govdesinin kendi sorumlulugudur.
    /// </para>
    /// </summary>
    public interface IYoraSenaryo
    {
        /// <summary>Senaryo kodu. <see cref="YoraFazKatalogu"/>'ndaki senaryo kodu ile AYNI olmalidir.</summary>
        string Kod { get; }

        /// <summary>Jüri ekraninda gorunecek Turkce ad.</summary>
        string Ad { get; }

        /// <summary>Senaryonun ne kanitladigini anlatan tek cumle.</summary>
        string Aciklama { get; }

        /// <summary>Tahmini calisma suresi (saniye). Ekranda "sahne aciliyor" gostergesi icin kullanilir.</summary>
        int TahminiSureSn { get; }

        /// <summary>
        /// Senaryoyu calistirir ve sonucunu dondurur. HICBIR KOSULDA
        /// beklemek disinda bir sozlesme varsaymaz: exception firlatirsa
        /// <see cref="YoraSenaryoMotoru"/> bunu yakalar, senaryoyu basarisiz
        /// isaretler ve kosuyu durdurmaz.
        /// </summary>
        Task<YoraSenaryoSonucu> CalistirAsync(YoraSenaryoBaglami baglam);
    }
}
