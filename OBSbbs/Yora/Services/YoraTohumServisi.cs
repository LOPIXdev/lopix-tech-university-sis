using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Services;
using OBSbbs.Yora.Models;

namespace OBSbbs.Yora.Services
{
    /// <summary>
    /// YORA'nin golge dunyasini dolduran ve temizleyen tek servis.
    /// <para>
    /// ERISIM DESENI: <see cref="YoraSabitler"/>'deki 7 golge tablo hicbiri
    /// EDMX'e eklenmemistir; hepsine <see cref="System.Data.Entity.Database.ExecuteSqlCommand"/>
    /// veya <see cref="SqlBulkCopy"/> ile, tablo adi HER ZAMAN YoraSabitler
    /// sabitlerinden gelecek sekilde erisilir. Kullanici girdisiyle string
    /// birlestirme YASAKTIR (YazaBridge.KolonDogrula ile ayni doktrin).
    /// </para>
    /// <para>
    /// Bu servis BASKA IS YAPMAZ: gercek tablolara SADECE SELECT ile okur,
    /// golge tablolara YAZAR. CLAUDE_YORA.md Bolum 4 (Golge Bolge Doktrini)
    /// ve Bolum 5 (Denetim Kurali) buradan gecerlidir: DenetimHelper hicbir
    /// public metotta CAGRILMAZ.
    /// </para>
    /// </summary>
    public class YoraTohumServisi
    {
        // =====================================================================
        // METOT 1 — Temizle: golge dunyayi bosaltir
        // =====================================================================

        /// <summary>
        /// Yedi golge tablonun tamamini TRUNCATE eder.
        /// <para>
        /// Bu metot yalnizca Yora* tablolarina dokunur. Buraya gercek tablo adi
        /// eklenmesi CLAUDE_YORA.md Bolum 4 ihlalidir.
        /// </para>
        /// <para>
        /// CLAUDE_YORA.md Bolum 4 geregi bu tablolarda TRUNCATE serbesttir
        /// (temizlik mekanizmasinin kendisidir). Silme sirasi FK olmadigi icin
        /// onemsiz olsa da deterministik sabit sirada yazilmistir.
        /// </para>
        /// </summary>
        public SonucModel Temizle()
        {
            // Cocuk -> ebeveyn sirasi (FK yok ama okunabilirlik icin sabit sira).
            string[] siraliTablolar =
            {
                YoraSabitler.TABLO_SIM_SECIMLERI,
                YoraSabitler.TABLO_SIM_DERSLER,
                YoraSabitler.TABLO_SIM_OGRENCILER,
                YoraSabitler.TABLO_SIM_DERS_SAATLERI,
                YoraSabitler.TABLO_METRIK_ORNEKLERI,
                YoraSabitler.TABLO_KOSU_LOG,
                YoraSabitler.TABLO_KOSULARI
            };

            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    foreach (string tablo in siraliTablolar)
                    {
                        // Tablo adi daima yukaridaki sabit dizinden gelir; hicbir
                        // disaridan gelen deger bu string'e karismaz.
                        db.Database.ExecuteSqlCommand("TRUNCATE TABLE dbo.[" + tablo + "]");
                    }
                }

                LogHelper.Bilgi(YoraSabitler.LOG_ONEKI_SIM + " Golge dunya temizlendi (" +
                                 siraliTablolar.Length + " tablo).");

                return SonucModel.BasariliSonuc("Golge dunya temizlendi.");
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " Golge dunya temizlenirken hata olustu.", ex);
                return SonucModel.HataSonuc("Golge dunya temizlenemedi: " + ex.Message);
            }
        }

        // =====================================================================
        // METOT 2 — Tohumla: gercek dunyadan SADECE OKUYARAK golge dunyayi kurar
        // =====================================================================

        /// <summary>
        /// Gercek tablolardan (Ogrenciler, Dersler, DersSaatleri) SADECE SELECT
        /// ile okur; golge tablolara (YoraSimOgrenciler, YoraSimDersler,
        /// YoraSimDersSaatleri) toplu yazar. YoraSimSecimleri BURADA
        /// DOLDURULMAZ — o, kosu sirasinda simulasyonun kendisi tarafindan
        /// uretilir.
        /// <para>
        /// <b>Transaction istisnasi (CLAUDE_YORA.md'ye ek gerekce):</b> tum
        /// yazma <see cref="IslemCalistirici.TransactionIle"/> icinde YAPILMAZ.
        /// Binlerce satirlik toplu yazmayi tek transaction'a almak (a) deadlock
        /// retry'inda butun tohumlamayi bastan calistirir, (b) log dosyasini
        /// gereksiz sisirir. Bunun yerine her golge tablo icin AYRI, KISA bir
        /// SqlTransaction acilir ve o tabloya ozel commit edilir: bir tablonun
        /// yazimi basarisiz olursa yalnizca o tablo geri alinir, digerleri
        /// etkilenmez (bu, tohumlama sirasinin idempotent olmasi gerektigi
        /// anlamina gelir — cagiran taraf hata halinde <see cref="Temizle"/>
        /// ile bastan baslamalidir).
        /// </para>
        /// </summary>
        public SonucModel<YoraTohumSonucu> Tohumla(YoraTohumAyari ayar)
        {
            if (ayar == null)
            {
                ayar = new YoraTohumAyari();
            }

            var toplamKronometre = Stopwatch.StartNew();

            try
            {
                using (var db = new DersSecimDBEntities())
                {
                    // -----------------------------------------------------
                    // 1) Aktif ogrenciler — deterministik sira: OgrenciID ASC.
                    //    "Mezun olmayan" = AktifMi ve silinmemis.
                    // -----------------------------------------------------
                    var ogrenciler = db.Ogrenciler
                        .Where(o => o.AktifMi && o.SilinmeTarihi == null)
                        .OrderBy(o => o.OgrenciID)
                        .Take(Math.Max(ayar.OgrenciSayisi, 0))
                        .Select(o => new
                        {
                            o.OgrenciID,
                            o.OgrenciNo,
                            o.BolumID,
                            o.Sinif,
                            Ad = o.Kullanicilar.Ad,
                            Soyad = o.Kullanicilar.Soyad
                        })
                        .ToList();

                    // -----------------------------------------------------
                    // 2) Ogrenci basina GNO/kredi limiti/alttan ders.
                    //    KrediLimitiServisi ve DersGecmisiServisi coklu-ogrenci
                    //    toplu okuma sunmuyor (SAF servis sozlesmesi geregi tek
                    //    ogrenci icin tasarlanmislar) — bu yuzden dongude,
                    //    ogrenci basina cagrilir. Sure olculur ve rapora yazilir.
                    // -----------------------------------------------------
                    var krediServisi = new KrediLimitiServisi();
                    var gecmisServisi = new DersGecmisiServisi();

                    var ogrenciSatirlari = new List<GolgeOgrenciSatiri>(ogrenciler.Count);

                    var hesaplamaKronometre = Stopwatch.StartNew();
                    foreach (var o in ogrenciler)
                    {
                        var limitModel = krediServisi.GetirOgrenciLimiti(o.OgrenciID, db);
                        var gecmis = gecmisServisi.GetirGecmis(o.OgrenciID, db);

                        ogrenciSatirlari.Add(new GolgeOgrenciSatiri
                        {
                            OgrenciID = o.OgrenciID,
                            OgrenciNo = o.OgrenciNo,
                            AdSoyad = ((o.Ad ?? string.Empty) + " " + (o.Soyad ?? string.Empty)).Trim(),
                            BolumID = o.BolumID,
                            Sinif = o.Sinif,
                            Gno = limitModel.Gno,
                            KrediLimiti = limitModel.EtkinLimit,
                            AlttanDersKodlari = gecmis.AlttanDersKodlari != null && gecmis.AlttanDersKodlari.Count > 0
                                ? string.Join(",", gecmis.AlttanDersKodlari)
                                : null
                        });
                    }
                    hesaplamaKronometre.Stop();

                    // -----------------------------------------------------
                    // 3) Aktif donemdeki dersler.
                    // -----------------------------------------------------
                    IQueryable<Dersler> dersSorgusu = db.Dersler
                        .Where(d => d.AktifMi && d.Donemler.AktifMi == true)
                        .OrderBy(d => d.DersID);

                    if (ayar.DersSayisi > 0 && ayar.DersSayisi < int.MaxValue)
                    {
                        dersSorgusu = dersSorgusu.Take(ayar.DersSayisi);
                    }

                    var dersler = dersSorgusu.ToList();

                    var dersIdListesi = dersler.Select(d => d.DersID).ToList();

                    // -----------------------------------------------------
                    // 4) Secilen derslerin saatleri (cakisma senaryosu icin sart).
                    // -----------------------------------------------------
                    var saatler = db.DersSaatleri
                        .Where(s => dersIdListesi.Contains(s.DersID))
                        .ToList();

                    // -----------------------------------------------------
                    // 5) Golgeye TOPLU yaz (SqlBulkCopy) — satir satir INSERT YOK.
                    //    Baglanti mevcut DbContext'in baglantisindan alinir.
                    // -----------------------------------------------------
                    var conn = (SqlConnection)db.Database.Connection;
                    bool bizActi = false;
                    if (conn.State != ConnectionState.Open)
                    {
                        conn.Open();
                        bizActi = true;
                    }

                    try
                    {
                        TopluYaz(conn, YoraSabitler.TABLO_SIM_OGRENCILER, OgrenciTablosuOlustur(ogrenciSatirlari));
                        TopluYaz(conn, YoraSabitler.TABLO_SIM_DERSLER, DersTablosuOlustur(dersler));
                        TopluYaz(conn, YoraSabitler.TABLO_SIM_DERS_SAATLERI, SaatTablosuOlustur(saatler));
                    }
                    finally
                    {
                        if (bizActi)
                        {
                            conn.Close();
                        }
                    }

                    toplamKronometre.Stop();

                    var sonuc = new YoraTohumSonucu
                    {
                        OgrenciSayisi = ogrenciSatirlari.Count,
                        DersSayisi = dersler.Count,
                        SaatSayisi = saatler.Count,
                        ToplamSureMs = toplamKronometre.ElapsedMilliseconds,
                        OgrenciBasinaHesaplamaSureMs = hesaplamaKronometre.ElapsedMilliseconds
                    };

                    LogHelper.Bilgi(YoraSabitler.LOG_ONEKI_SIM + " Tohumlama tamamlandi. Ogrenci=" +
                                     sonuc.OgrenciSayisi + ", Ders=" + sonuc.DersSayisi + ", Saat=" +
                                     sonuc.SaatSayisi + ", ToplamMs=" + sonuc.ToplamSureMs +
                                     ", HesaplamaMs=" + sonuc.OgrenciBasinaHesaplamaSureMs + ".");

                    return SonucModel<YoraTohumSonucu>.BasariliSonuc(sonuc, "Golge dunya tohumlandi.");
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " Tohumlama sirasinda hata olustu.", ex);
                return SonucModel<YoraTohumSonucu>.HataSonuc("Golge dunya tohumlanamadi: " + ex.Message);
            }
        }

        // =====================================================================
        // METOT 3 — SenaryoIcinAyarla: senaryo sahnesini kurar
        // =====================================================================

        /// <summary>
        /// Golge tabloda tek bir dersin kontenjan ciftini bir senaryo icin
        /// ayarlar (orn. "Kontenjan=1, DoluKontenjan=0" ile tek koltuk yarisi).
        ///
        /// <para>
        /// <b>Bu bir SAHNE hazirligidir (CLAUDE_YORA.md Bolum 6).</b> Bolum 6
        /// "kontenjanlarin senaryo icin onceden ayarlanmis olmasini" acikca sahne
        /// olarak sayar; yarisin kendisi, kilitler ve olculen sureler GERCEKTIR.
        /// Bu metot bir senaryonun SONUCUNU belirlemez, yalnizca KOSULUNU kurar.
        /// </para>
        /// <para>
        /// <b>SADECE <c>YoraSimDersler</c>'e yazar.</b> Gercek <c>Dersler</c>
        /// tablosuna (ve baska hicbir kirmizi bolge tablosuna) TEK SATIR bile
        /// yazmaz — CLAUDE_YORA.md Bolum 4. DenetimHelper CAGRILMAZ (Bolum 5).
        /// </para>
        /// <para>
        /// <b>CHECK kisiti:</b> golge semada
        /// <c>CK_YoraSimDersler_Kontenjan (DoluKontenjan &gt;= 0 AND DoluKontenjan &lt;= Kontenjan)</c>
        /// vardir. Dogrulama SQL'e birakilmaz, ONCE burada yapilir: boylece jüri
        /// ekraninda SqlException degil, anlasilir bir hata mesaji gorulur. Iki
        /// kolon TEK ifadede yazildigi icin ara bir durumda kisit ihlal edilmez.
        /// </para>
        /// <para>
        /// <b>KosuID neden parametre:</b> golge ders katalogu kosu bazli DEGILDIR
        /// (tek katalog, tum kosular ayni satirlari kullanir), bu yuzden kosuId
        /// filtreye girmez; yalnizca hangi kosunun sahnesini kurdugumuzun log
        /// satirinda gorunmesi icin alinir. Bu, ayni anda tek kosu kuralinin
        /// (bkz. YoraKosuDurumu) dogal sonucudur.
        /// </para>
        /// <para>Exception sizdirmaz; hata halinde HataSonuc doner.</para>
        /// </summary>
        /// <param name="kosuId">Sahnenin kurulacagi kosu (yalnizca loglanir).</param>
        /// <param name="dersId">Golge ders kimligi.</param>
        /// <param name="kontenjan">Yeni kontenjan (0 veya pozitif).</param>
        /// <param name="doluKontenjan">Yeni dolu kontenjan; <paramref name="kontenjan"/> degerini ASAMAZ.</param>
        public SonucModel SenaryoIcinAyarla(Guid kosuId, int dersId, int kontenjan, int doluKontenjan)
        {
            try
            {
                if (dersId <= 0)
                {
                    return SonucModel.HataSonuc("Gecersiz DersID (" + dersId + ").");
                }

                if (kontenjan < 0)
                {
                    return SonucModel.HataSonuc("Kontenjan negatif olamaz (" + kontenjan + ").");
                }

                if (doluKontenjan < 0)
                {
                    return SonucModel.HataSonuc("DoluKontenjan negatif olamaz (" + doluKontenjan + ").");
                }

                // CK_YoraSimDersler_Kontenjan'in C# tarafindaki ikizi.
                if (doluKontenjan > kontenjan)
                {
                    return SonucModel.HataSonuc("DoluKontenjan (" + doluKontenjan +
                        ") kontenjandan (" + kontenjan + ") buyuk olamaz; CHECK kisiti buna izin vermez.");
                }

                int etkilenen;

                using (var db = new DersSecimDBEntities())
                {
                    // Tablo adi YoraSabitler sabitinden gelir; disaridan gelen hicbir
                    // deger SQL metnine karismaz, uc deger de parametredir.
                    etkilenen = db.Database.ExecuteSqlCommand(SqlSenaryoKontenjanAyarla,
                        kontenjan, doluKontenjan, dersId);
                }

                if (etkilenen == 0)
                {
                    return SonucModel.HataSonuc("Golge ders bulunamadi (DersID=" + dersId + ").");
                }

                LogHelper.Bilgi(YoraSabitler.LOG_ONEKI_SIM + " Senaryo sahnesi kuruldu. KosuID=" + kosuId +
                                 ", DersID=" + dersId + ", Kontenjan=" + kontenjan +
                                 ", DoluKontenjan=" + doluKontenjan + ".");

                return SonucModel.BasariliSonuc("Golge ders kontenjani senaryo icin ayarlandi (Kontenjan=" +
                    kontenjan + ", DoluKontenjan=" + doluKontenjan + ").");
            }
            catch (Exception ex)
            {
                LogHelper.Hata(YoraSabitler.LOG_ONEKI_SIM + " SenaryoIcinAyarla hatasi (DersID=" + dersId + ").", ex);
                return SonucModel.HataSonuc("Senaryo kontenjani ayarlanamadi: " + ex.Message);
            }
        }

        /// <summary>
        /// Iki kolonu TEK ifadede yazan sahne guncellemesi. Ayri iki UPDATE
        /// yazilsaydi ara durumda CHECK kisiti ihlal edilebilirdi.
        /// </summary>
        private const string SqlSenaryoKontenjanAyarla =
            "UPDATE dbo.[" + YoraSabitler.TABLO_SIM_DERSLER + "] " +
            "SET Kontenjan = @p0, DoluKontenjan = @p1 WHERE DersID = @p2";

        // =====================================================================
        // Yardimcilar — DataTable insasi ve toplu yazma
        // =====================================================================

        private sealed class GolgeOgrenciSatiri
        {
            public int OgrenciID;
            public string OgrenciNo;
            public string AdSoyad;
            public int BolumID;
            public byte? Sinif;
            public decimal? Gno;
            public int KrediLimiti;
            public string AlttanDersKodlari;
        }

        private static DataTable OgrenciTablosuOlustur(List<GolgeOgrenciSatiri> satirlar)
        {
            var tablo = new DataTable();
            tablo.Columns.Add("OgrenciID", typeof(int));
            tablo.Columns.Add("OgrenciNo", typeof(string));
            tablo.Columns.Add("AdSoyad", typeof(string));
            tablo.Columns.Add("BolumID", typeof(int));
            tablo.Columns.Add("Sinif", typeof(byte));
            tablo.Columns.Add("Gno", typeof(decimal));
            tablo.Columns.Add("KrediLimiti", typeof(int));
            tablo.Columns.Add("AlttanDersKodlari", typeof(string));

            foreach (var s in satirlar)
            {
                tablo.Rows.Add(
                    s.OgrenciID,
                    s.OgrenciNo,
                    s.AdSoyad,
                    s.BolumID,
                    (object)s.Sinif ?? DBNull.Value,
                    (object)s.Gno ?? DBNull.Value,
                    s.KrediLimiti,
                    (object)s.AlttanDersKodlari ?? DBNull.Value);
            }

            return tablo;
        }

        private static DataTable DersTablosuOlustur(List<Dersler> dersler)
        {
            var tablo = new DataTable();
            tablo.Columns.Add("DersID", typeof(int));
            tablo.Columns.Add("DersKodu", typeof(string));
            tablo.Columns.Add("DersAd", typeof(string));
            tablo.Columns.Add("Kredi", typeof(int));
            tablo.Columns.Add("Kontenjan", typeof(int));
            tablo.Columns.Add("DoluKontenjan", typeof(int));
            tablo.Columns.Add("BolumID", typeof(int));
            tablo.Columns.Add("OgretmenID", typeof(int));

            foreach (var d in dersler)
            {
                tablo.Rows.Add(
                    d.DersID,
                    d.DersKodu,
                    d.DersAd,
                    d.Kredi,
                    d.Kontenjan,
                    0, // DoluKontenjan: gercek doluluk tasinmaz, temiz bir yaris zemini
                    d.BolumID,
                    d.OgretmenID);
            }

            return tablo;
        }

        private static DataTable SaatTablosuOlustur(List<DersSaatleri> saatler)
        {
            var tablo = new DataTable();
            tablo.Columns.Add("DersID", typeof(int));
            tablo.Columns.Add("Gun", typeof(byte));
            tablo.Columns.Add("BaslangicSaati", typeof(TimeSpan));
            tablo.Columns.Add("BitisSaati", typeof(TimeSpan));

            foreach (var s in saatler)
            {
                tablo.Rows.Add(
                    s.DersID,
                    s.Gun,
                    s.BaslangicSaati,
                    s.BitisSaati);
            }

            return tablo;
        }

        /// <summary>
        /// Bir DataTable'i verilen golge tabloya SqlBulkCopy ile yazar. Kendi
        /// KISA transaction'ini acar ve commit eder (bkz. Tohumla XML doc'u).
        /// Tablo adi cagirandan degil, YoraSabitler sabitinden gelir.
        /// </summary>
        private static void TopluYaz(SqlConnection conn, string tabloAdi, DataTable veri)
        {
            if (veri.Rows.Count == 0)
            {
                return;
            }

            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    using (var bulk = new SqlBulkCopy(conn, SqlBulkCopyOptions.Default, tx))
                    {
                        bulk.DestinationTableName = "dbo.[" + tabloAdi + "]";
                        bulk.BulkCopyTimeout = 120;

                        foreach (DataColumn kolon in veri.Columns)
                        {
                            bulk.ColumnMappings.Add(kolon.ColumnName, kolon.ColumnName);
                        }

                        bulk.WriteToServer(veri);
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
    }
}
