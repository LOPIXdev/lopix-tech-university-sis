using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using OBSbbs.Yora;
using OBSbbs.Yora.Services;

namespace OBSbbs.Yora.Models
{
    /// <summary>
    /// Bir senaryo calistirmasi boyunca <see cref="Core.IYoraSenaryo.CalistirAsync"/>'e
    /// gecilen baglam. Senaryolar DbContext'i DOGRUDAN ACMAZ; ihtiyac duyduklari
    /// kosu kimligi, iptal jetonu, golge katalog listeleri ve log erisimi bu
    /// nesne uzerinden gelir.
    /// <para>
    /// Golge ogrenci/ders ID listeleri <see cref="Core.YoraSenaryoMotoru"/>
    /// tarafindan CalistirAsync cagrisindan HEMEN once, o anki golge katalogdan
    /// TAZE okunur (ayni SELECT + ORDER BY deseni: bkz. Services/YoraYukUretici.cs).
    /// Listeler salt-okunurdur; senaryo govdesi bunlari degistiremez.
    /// </para>
    /// </summary>
    public sealed class YoraSenaryoBaglami
    {
        /// <summary>Senaryonun calistigi aktif kosunun kimligi.</summary>
        public Guid KosuID { get; }

        /// <summary>Kosu durdurulursa/motor kapatilirsa tetiklenen iptal jetonu.</summary>
        public CancellationToken IptalJetonu { get; }

        /// <summary>Golge ogrenci kimliklerinin salt-okunur, tazelenmis listesi.</summary>
        public IReadOnlyList<int> GolgeOgrenciIdleri { get; }

        /// <summary>Golge ders kimliklerinin salt-okunur, tazelenmis listesi.</summary>
        public IReadOnlyList<int> GolgeDersIdleri { get; }

        /// <summary><see cref="YoraLogServisi"/>'ye kosu/senaryo kimligi onceden doldurulmus erisim.</summary>
        public YoraSenaryoLogYazici Log { get; }

        internal YoraSenaryoBaglami(Guid kosuId, CancellationToken iptalJetonu, string senaryoKodu,
            IReadOnlyList<int> golgeOgrenciIdleri, IReadOnlyList<int> golgeDersIdleri)
        {
            KosuID = kosuId;
            IptalJetonu = iptalJetonu;
            GolgeOgrenciIdleri = golgeOgrenciIdleri ?? new List<int>();
            GolgeDersIdleri = golgeDersIdleri ?? new List<int>();
            Log = new YoraSenaryoLogYazici(kosuId, senaryoKodu);
        }
    }

    /// <summary>
    /// <see cref="YoraLogServisi"/>'nin statik yazicilarina KosuID/SenaryoKodu
    /// onceden doldurulmus (curried) sekilde erisim saglayan ince cephe.
    /// Senaryo govdesinin her cagrida kosuId/senaryoKodu tekrarlamasini onler.
    /// Hicbir metot exception sizdirmaz (alttaki YoraLogServisi zaten sizdirmaz).
    /// </summary>
    public sealed class YoraSenaryoLogYazici
    {
        private readonly Guid _kosuId;
        private readonly string _senaryoKodu;

        internal YoraSenaryoLogYazici(Guid kosuId, string senaryoKodu)
        {
            _kosuId = kosuId;
            _senaryoKodu = senaryoKodu;
        }

        /// <summary>Basarili bir golge islem (Seviye 1 / Bilgi / yesil).</summary>
        public void Bilgi(string ogrenciNo, string dersKodu, string mesaj, int? sureMs = null)
        {
            try
            {
                YoraLogServisi.BasariliSecim(_kosuId, _senaryoKodu, ogrenciNo, dersKodu, mesaj, sureMs);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " YoraSenaryoLogYazici.Bilgi hatasi: " + ex.Message);
            }
        }

        /// <summary>Is kurali reddi (Seviye 2 / Uyari / sari) — HATA DEGILDIR.</summary>
        public void UyariReddi(string brKodu, string ogrenciNo, string dersKodu, string mesaj, int? sureMs = null)
        {
            try
            {
                YoraLogServisi.IsKuraliReddi(_kosuId, _senaryoKodu, brKodu, ogrenciNo, dersKodu, mesaj, sureMs);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " YoraSenaryoLogYazici.UyariReddi hatasi: " + ex.Message);
            }
        }

        /// <summary>Guvenlik olayi (Seviye 4 / Kritik).</summary>
        public void Guvenlik(string mesaj, string ogrenciNo = null, string dersKodu = null)
        {
            try
            {
                YoraLogServisi.GuvenlikOlayi(_kosuId, _senaryoKodu, mesaj, ogrenciNo, dersKodu);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " YoraSenaryoLogYazici.Guvenlik hatasi: " + ex.Message);
            }
        }

        /// <summary>Alt yapisal sistem olayi (Seviye 3, kritik=true iken Seviye 4).</summary>
        public void Sistem(string mesaj, bool kritik = false, int? sureMs = null)
        {
            try
            {
                YoraLogServisi.SistemOlayi(_kosuId, _senaryoKodu, mesaj, kritik, sureMs);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " YoraSenaryoLogYazici.Sistem hatasi: " + ex.Message);
            }
        }
    }
}
