using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using OBSbbs.Models.Entity;
using OBSbbs.Yora.Core;
using OBSbbs.Yora.Models;

namespace OBSbbs.Yora.Services
{
    /// <summary>
    /// Simulasyon loglarinin TEK yazma kapisi. Sicak (yuk uretim) yoldan
    /// ayriktir: <see cref="Ekle"/> ve yardimci ureticiler RAM kuyruguna atar,
    /// ANINDA veritabanina YAZMAZ.
    /// <para>
    /// Saniyede 1 kez calisan bir zamanlayici kuyrugu bosaltip
    /// <see cref="YoraSabitler.TABLO_KOSU_LOG"/> (YoraKosuLoglari) tablosuna
    /// TEK sorguda TOPLU yazar (SqlBulkCopy) ve ayni tahliyede kayitlari
    /// <see cref="YoraYayinci.Ekle"/> ile SignalR kuyruguna da verir (tek
    /// okuma, iki hedef). Satir satir INSERT YASAKTIR.
    /// </para>
    /// <para>
    /// Tahliye hatasi simulasyonu DURDURMAZ: hata Trace'e yazilir, dequeue
    /// edilmis kayitlar kuyruga geri konur ve bir sonraki tahliyede tekrar
    /// denenir. Hicbir public metot exception sizdirmaz.
    /// </para>
    /// <para>
    /// Seviye eslemesi (ekran renkleri buradan gelir): 1=Bilgi(yesil) basarili
    /// islem; 2=Uyari(sari) is kurali reddi (BR-XX) — BU BIR HATA DEGILDIR,
    /// sistemin dogru calismasidir, ekranda sari olmasi kasitlidir; 3=Hata
    /// (kirmizi) beklenmeyen exception/timeout/deadlock; 4=Kritik guvenlik
    /// olayi/kapasite siniri.
    /// </para>
    /// </summary>
    public static class YoraLogServisi
    {
        public const byte SEVIYE_BILGI = 1;
        public const byte SEVIYE_UYARI = 2;
        public const byte SEVIYE_HATA = 3;
        public const byte SEVIYE_KRITIK = 4;

        /// <summary>YoraKosuLoglari.Mesaj kolonu NVARCHAR(500) — asan mesaj kirpilir.</summary>
        private const int MesajUstSinir = 500;

        private static readonly ConcurrentQueue<YoraLogKaydi> _kuyruk = new ConcurrentQueue<YoraLogKaydi>();

        private static readonly object _kilit = new object();

        private static Timer _zamanlayici;

        private static bool _calisiyor;

        private static long _dusurulenKayitSayisi;

        /// <summary>
        /// Kuyruk tasmasi nedeniyle FIFO olarak dusurulen (hic DB'ye ulasamayan)
        /// kayit sayisi. Kapanis raporunda gosterilir — veri kaybi gizlenmez.
        /// </summary>
        public static long DusurulenKayitSayisi
        {
            get { return Interlocked.Read(ref _dusurulenKayitSayisi); }
        }

        // =====================================================================
        // Son loglar RAM tamponu — yalnizca yeniden baglanan istemciye "son N
        // log" vermek icindir (bkz. YoraHub.DurumuGetir/SonLoglar). KALICI
        // KAYNAK DEGILDIR; kalici kaynak her zaman DB'dir (TopluYazVeYayinla).
        // =====================================================================

        private const int SonLoglarTamponBoyutu = 200;

        private static readonly object _sonLoglarKilit = new object();

        private static readonly LinkedList<object> _sonLoglar = new LinkedList<object>();

        /// <summary>
        /// RAM tamponundaki son en fazla <paramref name="adet"/> logu, en
        /// eskiden en yeniye siralanmis olarak dondurur. 1-200 arasina kirpilir.
        /// Hic log yoksa bos liste doner (ASLA null).
        /// </summary>
        public static List<object> SonLoglari(int adet)
        {
            try
            {
                int kirpilan = adet;
                if (kirpilan < 1) kirpilan = 1;
                if (kirpilan > SonLoglarTamponBoyutu) kirpilan = SonLoglarTamponBoyutu;

                lock (_sonLoglarKilit)
                {
                    return _sonLoglar.Skip(Math.Max(0, _sonLoglar.Count - kirpilan)).ToList();
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " SonLoglari hatasi: " + ex.Message);
                return new List<object>();
            }
        }

        /// <summary>
        /// FFB 5.1-ek5 — <c>YoraKosuServisi.SeansiSifirla</c> tarafindan cagirilir:
        /// RAM'deki "son loglar" tamponunu bosaltir. <b>KALICI DB verisine
        /// DOKUNMAZ</b> (bu tampon zaten TABLO_KOSU_LOG'un bir kopyasi degil,
        /// yalnizca yeniden baglanan istemciye ilk goruntu vermek icindir —
        /// bkz. sinif dokumantasyonu). Onceki koşunun log kalintisinin yeni
        /// koşuya <c>YoraHub.DurumuGetir</c> ile sizmasini onler. Bekleyen
        /// yazma kuyrugunu (<c>_kuyruk</c>) veya dusurulen kayit sayacini
        /// ETKILEMEZ — onlar zaten DB'ye akan gercek veridir, sifirlanmazlar.
        /// Exception sizdirmaz.
        /// </summary>
        public static void SonLoglariSifirla()
        {
            try
            {
                lock (_sonLoglarKilit)
                {
                    _sonLoglar.Clear();
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " SonLoglariSifirla hatasi: " + ex.Message);
            }
        }

        private static void SonLoglaraEkle(object yayinNesnesi)
        {
            lock (_sonLoglarKilit)
            {
                _sonLoglar.AddLast(yayinNesnesi);

                while (_sonLoglar.Count > SonLoglarTamponBoyutu)
                {
                    _sonLoglar.RemoveFirst();
                }
            }
        }

        // =====================================================================
        // TEK YAZMA KAPISI
        // =====================================================================

        /// <summary>
        /// Bir log kaydini RAM kuyruguna ekler. ANINDA DB'ye YAZMAZ. Kuyruk
        /// <see cref="YoraSabitler.LogKuyrukBoyutu"/> sinirini asarsa en eski
        /// kayit dusurulur ve <see cref="DusurulenKayitSayisi"/> artar.
        /// </summary>
        public static void Ekle(YoraLogKaydi kayit)
        {
            try
            {
                if (kayit == null || string.IsNullOrEmpty(kayit.Mesaj))
                {
                    return;
                }

                _kuyruk.Enqueue(kayit);

                YoraLogKaydi atilan;
                while (_kuyruk.Count > YoraSabitler.LogKuyrukBoyutu && _kuyruk.TryDequeue(out atilan))
                {
                    Interlocked.Increment(ref _dusurulenKayitSayisi);
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " YoraLogServisi.Ekle hatasi: " + ex.Message);
            }
        }

        // =====================================================================
        // Yardimci ureticiler — cagiran taraf faz numarasi/string birlestirme YAPMAZ
        // =====================================================================

        /// <summary>Basarili bir golge ders secimi (Seviye 1 / Bilgi / yesil).</summary>
        public static void BasariliSecim(Guid kosuId, string senaryoKodu, string ogrenciNo, string dersKodu,
            string mesaj, int? sureMs)
        {
            Ekle(Kur(kosuId, SEVIYE_BILGI, senaryoKodu, null, ogrenciNo, dersKodu, mesaj, sureMs));
        }

        /// <summary>
        /// Is kurali reddi (Seviye 2 / Uyari / sari). Bu bir HATA DEGILDIR;
        /// sistemin kuralı dogru uyguladiginin kanitidir.
        /// </summary>
        public static void IsKuraliReddi(Guid kosuId, string senaryoKodu, string brKodu, string ogrenciNo,
            string dersKodu, string mesaj, int? sureMs)
        {
            Ekle(Kur(kosuId, SEVIYE_UYARI, senaryoKodu, brKodu, ogrenciNo, dersKodu, mesaj, sureMs));
        }

        /// <summary>Guvenlik olayi (Seviye 4 / Kritik): IDOR/SQL enjeksiyon/yetkisiz erisim/bruteforce.</summary>
        public static void GuvenlikOlayi(Guid kosuId, string senaryoKodu, string mesaj,
            string ogrenciNo = null, string dersKodu = null)
        {
            Ekle(Kur(kosuId, SEVIYE_KRITIK, senaryoKodu, null, ogrenciNo, dersKodu, mesaj, null));
        }

        /// <summary>
        /// Alt yapisal sistem olayi: beklenmeyen exception/timeout/deadlock
        /// (Seviye 3 / Hata) veya kapasite siniri (kritik=true iken Seviye 4).
        /// </summary>
        public static void SistemOlayi(Guid kosuId, string senaryoKodu, string mesaj,
            bool kritik = false, int? sureMs = null)
        {
            Ekle(Kur(kosuId, kritik ? SEVIYE_KRITIK : SEVIYE_HATA, senaryoKodu, null, null, null, mesaj, sureMs));
        }

        private static YoraLogKaydi Kur(Guid kosuId, byte seviye, string senaryoKodu, string brKodu,
            string ogrenciNo, string dersKodu, string mesaj, int? sureMs)
        {
            try
            {
                YoraFazKaydi katalogKaydi = YoraFazKatalogu.Bul(senaryoKodu);
                string etiket = YoraFazKatalogu.Etiket(senaryoKodu);

                string tamMesaj = mesaj ?? string.Empty;
                if (!string.IsNullOrEmpty(etiket))
                {
                    tamMesaj = tamMesaj + " " + etiket;
                }

                if (tamMesaj.Length > MesajUstSinir)
                {
                    tamMesaj = tamMesaj.Substring(0, MesajUstSinir);
                }

                return new YoraLogKaydi
                {
                    KosuID = kosuId,
                    ZamanUtc = DateTime.UtcNow,
                    Seviye = seviye,
                    FazKodu = katalogKaydi != null ? katalogKaydi.FazKodu : null,
                    SenaryoKodu = senaryoKodu,
                    BrKodu = brKodu,
                    OgrenciNo = ogrenciNo,
                    DersKodu = dersKodu,
                    Mesaj = tamMesaj,
                    SureMs = sureMs
                };
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " YoraLogServisi.Kur hatasi: " + ex.Message);

                return new YoraLogKaydi
                {
                    KosuID = kosuId,
                    ZamanUtc = DateTime.UtcNow,
                    Seviye = seviye,
                    Mesaj = string.IsNullOrEmpty(mesaj) ? "(mesaj yok)" : mesaj,
                    SureMs = sureMs
                };
            }
        }

        // =====================================================================
        // Tahliye (flush) zamanlayicisi
        // =====================================================================

        /// <summary>
        /// Saniyede 1 kez calisan tahliye zamanlayicisini baslatir. Zaten
        /// calisiyorsa hicbir sey yapmaz (idempotent).
        /// </summary>
        public static void TahliyeBaslat()
        {
            try
            {
                lock (_kilit)
                {
                    if (_calisiyor)
                    {
                        return;
                    }

                    _zamanlayici = new Timer(TahliyeCalistir, null, 1000, 1000);
                    _calisiyor = true;
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " YoraLogServisi.TahliyeBaslat hatasi: " + ex.Message);
            }
        }

        /// <summary>Tahliye zamanlayicisini durdurur ve duzgunce dispose eder.</summary>
        public static void TahliyeDurdur()
        {
            try
            {
                lock (_kilit)
                {
                    if (_zamanlayici != null)
                    {
                        _zamanlayici.Dispose();
                        _zamanlayici = null;
                    }

                    _calisiyor = false;
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " YoraLogServisi.TahliyeDurdur hatasi: " + ex.Message);
            }
        }

        /// <summary>
        /// Kuyrugu bosaltir, TOPLU INSERT yapar ve ayni tahliyede SignalR
        /// kuyruguna da verir. Hata durumunda dequeue edilmis kayitlar kuyruga
        /// GERI KONUR (veri kaybolmaz) ve bir sonraki tick'te tekrar denenir.
        /// </summary>
        private static void TahliyeCalistir(object state)
        {
            if (_kuyruk.IsEmpty)
            {
                return;
            }

            var toplu = new List<YoraLogKaydi>();
            YoraLogKaydi kayit;

            while (_kuyruk.TryDequeue(out kayit))
            {
                toplu.Add(kayit);
            }

            if (toplu.Count == 0)
            {
                return;
            }

            try
            {
                TopluYazVeYayinla(toplu);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_SIM + " YoraLogServisi tahliye hatasi (kayit=" +
                                  toplu.Count + "), kuyruga geri konuyor: " + ex.Message);

                for (int i = 0; i < toplu.Count; i++)
                {
                    _kuyruk.Enqueue(toplu[i]);
                }
            }
        }

        private static void TopluYazVeYayinla(List<YoraLogKaydi> toplu)
        {
            using (var db = new DersSecimDBEntities())
            {
                var conn = (SqlConnection)db.Database.Connection;
                bool bizActi = false;
                if (conn.State != ConnectionState.Open)
                {
                    conn.Open();
                    bizActi = true;
                }

                try
                {
                    DataTable tablo = TabloOlustur(toplu);

                    using (SqlTransaction tx = conn.BeginTransaction())
                    {
                        try
                        {
                            using (var bulk = new SqlBulkCopy(conn, SqlBulkCopyOptions.Default, tx))
                            {
                                bulk.DestinationTableName = "dbo.[" + YoraSabitler.TABLO_KOSU_LOG + "]";
                                bulk.BulkCopyTimeout = 60;

                                foreach (DataColumn kolon in tablo.Columns)
                                {
                                    bulk.ColumnMappings.Add(kolon.ColumnName, kolon.ColumnName);
                                }

                                bulk.WriteToServer(tablo);
                            }

                            tx.Commit();
                        }
                        catch
                        {
                            tx.Rollback();
                            throw;
                        }
                    }
                }
                finally
                {
                    if (bizActi)
                    {
                        conn.Close();
                    }
                }
            }

            // Ayni tahliyede SignalR kuyruguna da ver — tek okuma, iki hedef.
            for (int i = 0; i < toplu.Count; i++)
            {
                object yayinNesnesi = YayinNesnesiOlustur(toplu[i]);
                SonLoglaraEkle(yayinNesnesi);
                YoraYayinci.Ekle(YoraYayinci.OLAY_TIPI_LOG, toplu[i].KosuID, yayinNesnesi);
            }
        }

        private static object YayinNesnesiOlustur(YoraLogKaydi k)
        {
            return new
            {
                kosuId = k.KosuID,
                zamanUtc = k.ZamanUtc,
                seviye = k.Seviye,
                fazKodu = k.FazKodu,
                senaryoKodu = k.SenaryoKodu,
                brKodu = k.BrKodu,
                ogrenciNo = k.OgrenciNo,
                dersKodu = k.DersKodu,
                mesaj = k.Mesaj,
                sureMs = k.SureMs
            };
        }

        private static DataTable TabloOlustur(List<YoraLogKaydi> kayitlar)
        {
            var tablo = new DataTable();
            tablo.Columns.Add("KosuID", typeof(Guid));
            tablo.Columns.Add("ZamanUtc", typeof(DateTime));
            tablo.Columns.Add("Seviye", typeof(byte));
            tablo.Columns.Add("FazKodu", typeof(string));
            tablo.Columns.Add("SenaryoKodu", typeof(string));
            tablo.Columns.Add("BrKodu", typeof(string));
            tablo.Columns.Add("OgrenciNo", typeof(string));
            tablo.Columns.Add("DersKodu", typeof(string));
            tablo.Columns.Add("Mesaj", typeof(string));
            tablo.Columns.Add("SureMs", typeof(int));

            foreach (var k in kayitlar)
            {
                tablo.Rows.Add(
                    k.KosuID,
                    k.ZamanUtc,
                    k.Seviye,
                    (object)k.FazKodu ?? DBNull.Value,
                    (object)k.SenaryoKodu ?? DBNull.Value,
                    (object)k.BrKodu ?? DBNull.Value,
                    (object)k.OgrenciNo ?? DBNull.Value,
                    (object)k.DersKodu ?? DBNull.Value,
                    k.Mesaj,
                    (object)k.SureMs ?? DBNull.Value);
            }

            return tablo;
        }
    }
}
