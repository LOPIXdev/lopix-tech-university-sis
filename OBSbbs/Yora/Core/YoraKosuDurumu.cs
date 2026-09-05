using System;
using System.Diagnostics;
using System.Threading;
using OBSbbs.Helpers;

namespace OBSbbs.Yora.Core
{
    /// <summary>Bir simulasyon kosusunun yasam dongusundeki asamalari.</summary>
    public enum YoraKosuAsamasi
    {
        Bosta,
        Hazirlaniyor,
        Calisiyor,
        Durduruluyor,
        Durduruldu,
        Tamamlandi,
        Hata
    }

    /// <summary>
    /// Aktif kosunun RAM'deki TEK gercegi. Static, thread-safe.
    /// <para>
    /// Bu sinif DB'ye dokunmaz, DenetimHelper cagirmaz (CLAUDE_YORA.md Bolum 5);
    /// yalnizca surecin kendi belleginde durum ve sayac tutar. Kalici kayit
    /// (YoraKosulari satiri) <see cref="Services.YoraKosuServisi"/>'nin isidir.
    /// </para>
    /// <para>
    /// <b>Tek kosu kurali:</b> <see cref="Baslat"/> zaten Bosta disinda bir
    /// asamadayken cagrilirsa HataSonuc doner ve mevcut durumu degistirmez.
    /// </para>
    /// <para>
    /// Hicbir public metot exception sizdirmaz.
    /// </para>
    /// </summary>
    public static class YoraKosuDurumu
    {
        private static readonly object _kilit = new object();

        private static Guid? _aktifKosuId;
        private static YoraKosuAsamasi _asama = YoraKosuAsamasi.Bosta;
        private static DateTime? _baslangicUtc;
        private static string _senaryoAdi;
        private static int _eszamanliHedef;
        private static CancellationTokenSource _iptalTokenKaynagi;

        private static long _toplamIslem;
        private static long _basariliIslem;
        private static long _hataliIslem;

        // ---------------------------------------------------------------
        // Salt-okunur durum
        // ---------------------------------------------------------------

        public static Guid? AktifKosuId
        {
            get { lock (_kilit) { return _aktifKosuId; } }
        }

        public static YoraKosuAsamasi Durum
        {
            get { lock (_kilit) { return _asama; } }
        }

        public static DateTime? BaslangicUtc
        {
            get { lock (_kilit) { return _baslangicUtc; } }
        }

        public static string SenaryoAdi
        {
            get { lock (_kilit) { return _senaryoAdi; } }
        }

        /// <summary>
        /// "dur" komutunun yuk ureticisine ulasma yolu. Kosu yoksa
        /// <see cref="CancellationToken.None"/> doner (asla null).
        /// </summary>
        public static CancellationToken IptalTokenu
        {
            get
            {
                lock (_kilit)
                {
                    return _iptalTokenKaynagi != null ? _iptalTokenKaynagi.Token : CancellationToken.None;
                }
            }
        }

        /// <summary>
        /// Mobil kumandanin vitesi bunu degistirir. Yuk uretici bu degeri
        /// periyodik okuyarak eszamanliligini ayarlar. Negatif deger 0'a kirpilir.
        /// </summary>
        public static int EszamanliHedef
        {
            get { return Volatile.Read(ref _eszamanliHedef); }
            set { Volatile.Write(ref _eszamanliHedef, value < 0 ? 0 : value); }
        }

        public static long ToplamIslem
        {
            get { return Interlocked.Read(ref _toplamIslem); }
        }

        public static long BasariliIslem
        {
            get { return Interlocked.Read(ref _basariliIslem); }
        }

        public static long HataliIslem
        {
            get { return Interlocked.Read(ref _hataliIslem); }
        }

        // ---------------------------------------------------------------
        // Yasam dongusu metotlari
        // ---------------------------------------------------------------

        /// <summary>
        /// Yeni bir kosu icin RAM slotunu ayirir ve asamayi Hazirlaniyor yapar.
        /// Baska bir kosu zaten Bosta/Durduruldu/Tamamlandi/Hata disindaysa
        /// (yani Hazirlaniyor/Calisiyor/Durduruluyor ise) HataSonuc doner ve
        /// hicbir sey degismez — AYNI ANDA TEK KOSU kurali budur.
        /// </summary>
        public static SonucModel<Guid> Baslat(string senaryoAdi, int eszamanliHedef)
        {
            try
            {
                lock (_kilit)
                {
                    if (_asama == YoraKosuAsamasi.Hazirlaniyor ||
                        _asama == YoraKosuAsamasi.Calisiyor ||
                        _asama == YoraKosuAsamasi.Durduruluyor)
                    {
                        return SonucModel<Guid>.HataSonuc(
                            "Zaten calisan bir kosu var (KosuID=" + _aktifKosuId + ", Durum=" + _asama + ").");
                    }

                    Guid yeniKosuId = Guid.NewGuid();

                    _aktifKosuId = yeniKosuId;
                    _senaryoAdi = senaryoAdi;
                    _baslangicUtc = DateTime.UtcNow;
                    _asama = YoraKosuAsamasi.Hazirlaniyor;

                    _iptalTokenKaynagi?.Dispose();
                    _iptalTokenKaynagi = new CancellationTokenSource();

                    Interlocked.Exchange(ref _toplamIslem, 0);
                    Interlocked.Exchange(ref _basariliIslem, 0);
                    Interlocked.Exchange(ref _hataliIslem, 0);

                    DurumYayinla(yeniKosuId, YoraKosuAsamasi.Hazirlaniyor, senaryoAdi);
                    return SonucModel<Guid>.BasariliSonuc(yeniKosuId, "Kosu slotu ayrildi.");
                }
            }
            catch (Exception ex)
            {
                TraceHata("Baslat", ex);
                return SonucModel<Guid>.HataSonuc("Kosu baslatilamadi (beklenmeyen hata).");
            }
        }

        /// <summary>Hazirlik (tohumlama) basariyla bitince asamayi Calisiyor yapar.</summary>
        public static SonucModel CalisiyorIsaretle()
        {
            try
            {
                lock (_kilit)
                {
                    if (_asama != YoraKosuAsamasi.Hazirlaniyor)
                    {
                        return SonucModel.HataSonuc("Kosu Hazirlaniyor asamasinda degil (Durum=" + _asama + ").");
                    }

                    _asama = YoraKosuAsamasi.Calisiyor;
                    DurumYayinla(_aktifKosuId, YoraKosuAsamasi.Calisiyor, _senaryoAdi);
                    return SonucModel.BasariliSonuc("Kosu calisiyor.");
                }
            }
            catch (Exception ex)
            {
                TraceHata("CalisiyorIsaretle", ex);
                return SonucModel.HataSonuc("Durum guncellenemedi (beklenmeyen hata).");
            }
        }

        /// <summary>
        /// Operator "dur" dedi. Iptal token'ini tetikler (yuk uretici bunu
        /// gorup durur) ve asamayi Durduruluyor -> Durduruldu yapar. Golge
        /// veriyi SILMEZ.
        /// </summary>
        public static SonucModel Durdur()
        {
            try
            {
                lock (_kilit)
                {
                    if (_asama == YoraKosuAsamasi.Bosta)
                    {
                        return SonucModel.HataSonuc("Calisan bir kosu yok.");
                    }

                    _asama = YoraKosuAsamasi.Durduruluyor;

                    try
                    {
                        _iptalTokenKaynagi?.Cancel();
                    }
                    catch (Exception ex)
                    {
                        TraceHata("Durdur.Cancel", ex);
                    }

                    _asama = YoraKosuAsamasi.Durduruldu;
                    DurumYayinla(_aktifKosuId, YoraKosuAsamasi.Durduruldu, _senaryoAdi);
                    return SonucModel.BasariliSonuc("Kosu durduruldu.");
                }
            }
            catch (Exception ex)
            {
                TraceHata("Durdur", ex);
                return SonucModel.HataSonuc("Kosu durdurulamadi (beklenmeyen hata).");
            }
        }

        /// <summary>Kosu kendi akisinda dogal olarak bitince cagirilir.</summary>
        public static SonucModel Tamamla()
        {
            try
            {
                lock (_kilit)
                {
                    if (_asama != YoraKosuAsamasi.Calisiyor)
                    {
                        return SonucModel.HataSonuc("Kosu Calisiyor asamasinda degil (Durum=" + _asama + ").");
                    }

                    _asama = YoraKosuAsamasi.Tamamlandi;
                    DurumYayinla(_aktifKosuId, YoraKosuAsamasi.Tamamlandi, _senaryoAdi);
                    return SonucModel.BasariliSonuc("Kosu tamamlandi.");
                }
            }
            catch (Exception ex)
            {
                TraceHata("Tamamla", ex);
                return SonucModel.HataSonuc("Kosu tamamlanamadi (beklenmeyen hata).");
            }
        }

        /// <summary>Hazirlik veya yuk yolunda kurtarilamayan bir hata olustugunda cagirilir.</summary>
        public static SonucModel IsaretleHata(string mesaj)
        {
            try
            {
                lock (_kilit)
                {
                    _asama = YoraKosuAsamasi.Hata;
                    DurumYayinla(_aktifKosuId, YoraKosuAsamasi.Hata, _senaryoAdi);
                    return SonucModel.BasariliSonuc("Kosu hata durumuna isaretlendi: " + mesaj);
                }
            }
            catch (Exception ex)
            {
                TraceHata("IsaretleHata", ex);
                return SonucModel.HataSonuc("Hata durumu isaretlenemedi (beklenmeyen hata).");
            }
        }

        /// <summary>
        /// Golge veriyi ILGILENDIRMEZ (o YoraTohumServisi.Temizle'nin isi).
        /// Yalnizca RAM slotunu bosaltir; SistemiEskiHalineDondur'un son adimi
        /// budur.
        /// </summary>
        public static SonucModel Sifirla()
        {
            try
            {
                lock (_kilit)
                {
                    _aktifKosuId = null;
                    _asama = YoraKosuAsamasi.Bosta;
                    _baslangicUtc = null;
                    _senaryoAdi = null;
                    _eszamanliHedef = 0;

                    try
                    {
                        _iptalTokenKaynagi?.Dispose();
                    }
                    catch (Exception ex)
                    {
                        TraceHata("Sifirla.Dispose", ex);
                    }

                    _iptalTokenKaynagi = null;

                    Interlocked.Exchange(ref _toplamIslem, 0);
                    Interlocked.Exchange(ref _basariliIslem, 0);
                    Interlocked.Exchange(ref _hataliIslem, 0);

                    DurumYayinla(null, YoraKosuAsamasi.Bosta, null);
                    return SonucModel.BasariliSonuc("Kosu durumu sifirlandi.");
                }
            }
            catch (Exception ex)
            {
                TraceHata("Sifirla", ex);
                return SonucModel.HataSonuc("Durum sifirlanamadi (beklenmeyen hata).");
            }
        }

        /// <summary>Yuk yolundan cagirilir: her islem sonucu sayaclara ekler. Exception sizdirmaz.</summary>
        public static void IslemKaydet(bool basarili)
        {
            try
            {
                Interlocked.Increment(ref _toplamIslem);
                if (basarili)
                {
                    Interlocked.Increment(ref _basariliIslem);
                }
                else
                {
                    Interlocked.Increment(ref _hataliIslem);
                }
            }
            catch (Exception ex)
            {
                TraceHata("IslemKaydet", ex);
            }
        }

        /// <summary>
        /// Kosu asama gecisini SignalR uzerinden operator ekranina yayinlar
        /// (<see cref="YoraYayinci.OLAY_TIPI_DURUM"/> sozlesmesi — o sinifta
        /// TANIMLI ama sinif dokumantasyonunun kendisinin de belirttigi gibi
        /// hicbir yerden CAGRILMIYORDU; ust bar rozeti bu yuzden yalnizca
        /// DurumuGetir/F5 ile guncelleniyordu, canli yansimiyordu).
        /// <para>
        /// TEK KAYNAK burasidir: her asama gecisi (Baslat/CalisiyorIsaretle/
        /// Durdur/Tamamla/IsaretleHata/Sifirla) kendi icinden bu metodu
        /// cagirir, boylece hicbir gecis unutulmaz. Exception sizdirmaz.
        /// </para>
        /// </summary>
        private static void DurumYayinla(Guid? kosuId, YoraKosuAsamasi asama, string senaryoAdi)
        {
            try
            {
                YoraYayinci.Ekle(YoraYayinci.OLAY_TIPI_DURUM, kosuId, new
                {
                    kosuDurumu = asama.ToString(),
                    senaryoAdi = senaryoAdi
                });
            }
            catch (Exception ex)
            {
                TraceHata("DurumYayinla", ex);
            }
        }

        private static void TraceHata(string metot, Exception ex)
        {
            try
            {
                Trace.TraceError("[YORA] YoraKosuDurumu." + metot + " beklenmeyen hata: " + ex.Message);
            }
            catch
            {
                // Loglama bile patlarsa sessizce yut.
            }
        }
    }
}
