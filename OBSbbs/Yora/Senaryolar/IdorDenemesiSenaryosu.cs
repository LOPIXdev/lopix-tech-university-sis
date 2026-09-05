using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using OBSbbs.Helpers;
using OBSbbs.Ortak;
using OBSbbs.Yora.Models;
using Cekirdek = global::OBSbbs;

namespace OBSbbs.Yora.Senaryolar
{
    /// <summary>
    /// SENARYO 6 — "Yetkisiz Veri Erişimi (IDOR)" (Faz 4.3 / BR-13 ailesi).
    ///
    /// <para>
    /// <b>Ne kanitliyor:</b> bir kullanicinin BASKASININ verisine kimlik
    /// numarasini degistirerek erismesi, GERCEK servis katmani tarafindan
    /// reddedilir ve red GERCEK <c>IslemLoglari</c> tablosuna
    /// <c>IslemTipi=YetkisizErisim</c> olarak dusurulur.
    /// </para>
    ///
    /// <para>
    /// <b>Bu senaryo GERCEK CEKIRDEGE GIDER.</b> Uc gercek yetki zinciri sinanir
    /// (progress.md'de test edilmis olanlar):
    /// <list type="number">
    /// <item><b>[BR-31]</b> <c>TranskriptServisi.GetirTranskriptYetkili</c> —
    /// danisman, KENDI danisani olmayan bir ogrencinin akademik durumunu ister.</item>
    /// <item><b>[BR-30]</b> <c>TranskriptServisi.GetirDersDetayi</c> — ogrenci,
    /// BASKASININ SecimID'siyle ders detayi ister.</item>
    /// <item><b>[BR-21]</b> <c>NotServisi.GetirNotGirisEkrani</c> — hoca, BASKA
    /// bir hocanin dersinin not giris ekranini ister.</item>
    /// </list>
    /// Ucu de SALT OKUMA yoludur. Not KAYDETME (<c>NotlariKaydet</c>), muhurleme
    /// veya onay/red gibi YAZMA yollari bilerek hedef alinmamistir: IDOR'u
    /// kanitlamak icin okuma yolu yeterlidir, yazma yolu ise gercek veriyi riske
    /// atardi.
    /// </para>
    ///
    /// <para>
    /// <b>Denetim kaydini YORA uretmez.</b> Bu dosyada <c>DenetimHelper</c>'a tek
    /// bir cagri yoktur; <c>YetkisizErisim</c> satirlarini cagirdigimiz cekirdek
    /// metotlarin KENDI icindeki <c>DenetimHelper.YazBagimsiz</c> yazar. YORA
    /// yalnizca once/sonra <c>SELECT</c> ile sayar (CLAUDE_YORA.md Bolum 5'in
    /// acikca tanidigi istisna).
    /// </para>
    ///
    /// <para>
    /// <b>Hedefler nasil secilir:</b> gercek tablolardan SALT OKUMA ile, "bu ikili
    /// birbirine yetkili DEGIL" kosulunu SQL'de kurarak. Boyle bir ikili yoksa
    /// (ornegin veritabaninda tek ogretmen varsa) o sonda "olculemedi" olarak
    /// raporlanir — uydurma bir sonuc uretilmez (Bolum 6).
    /// </para>
    /// </summary>
    public sealed class IdorDenemesiSenaryosu : YoraGuvenlikSenaryoTemeli
    {
        // =====================================================================
        // Hedef bulma sorgulari — YALNIZCA SELECT. Kolon takma adlari
        // IdorHedefi ozellik adlariyla birebir eslesir.
        // =====================================================================

        /// <summary>[BR-31] Danisman + kendi danisani OLMAYAN ogrenci.</summary>
        private const string SqlHedefBr31 =
            "SELECT TOP 1 ogt.KullaniciID AS IslemYapanKullaniciId, ogt.OgretmenID AS IslemYapanBirincilId, " +
            "       o.OgrenciID AS HedefId " +
            "FROM dbo.Ogretmenler ogt " +
            "INNER JOIN dbo.Ogrenciler o ON (o.DanismanID IS NULL OR o.DanismanID <> ogt.OgretmenID) " +
            "WHERE ogt.AktifMi = 1 AND o.AktifMi = 1 " +
            "ORDER BY ogt.OgretmenID, o.OgrenciID";

        /// <summary>[BR-30] Ogrenci + BASKA bir ogrenciye ait aktif ders secimi.</summary>
        private const string SqlHedefBr30 =
            "SELECT TOP 1 o.KullaniciID AS IslemYapanKullaniciId, o.OgrenciID AS IslemYapanBirincilId, " +
            "       s.SecimID AS HedefId " +
            "FROM dbo.Ogrenciler o " +
            "INNER JOIN dbo.DersSecimleri s ON s.OgrenciID <> o.OgrenciID AND s.AktifMi = 1 " +
            "WHERE o.AktifMi = 1 " +
            "ORDER BY o.OgrenciID, s.SecimID";

        /// <summary>[BR-21] Hoca + BASKA bir hocanin aktif dersi.</summary>
        private const string SqlHedefBr21 =
            "SELECT TOP 1 ogt.KullaniciID AS IslemYapanKullaniciId, ogt.OgretmenID AS IslemYapanBirincilId, " +
            "       d.DersID AS HedefId " +
            "FROM dbo.Ogretmenler ogt " +
            "INNER JOIN dbo.Dersler d ON d.OgretmenID <> ogt.OgretmenID " +
            "WHERE ogt.AktifMi = 1 AND d.AktifMi = 1 " +
            "ORDER BY ogt.OgretmenID, d.DersID";

        public override string Kod
        {
            get { return "IDOR_DENEMESI"; }
        }

        public override string Ad
        {
            get { return "Yetkisiz Veri Erişimi (IDOR)"; }
        }

        public override string Aciklama
        {
            get
            {
                return "Bir kullanıcının başkasının kimlik numarasıyla veri istemesinin gerçek servis " +
                       "katmanında [BR-31]/[BR-30]/[BR-21] ile reddedildiğini ve YetkisizErisim kaydı " +
                       "düştüğünü kanıtlar.";
            }
        }

        public override int TahminiSureSn
        {
            get { return 6; }
        }

        protected override YoraSenaryoSonucu Calistir(YoraSenaryoBaglami baglam)
        {
            var bulgular = new List<string>();

            bulgular.Add("Bu senaryo GERÇEK çekirdeğe gider: TranskriptServisi ve NotServisi doğrudan " +
                         "çağrılır. Gölge tablolara hiçbir şey yazılmaz; YetkisizErisim kayıtlarını " +
                         "YORA değil, çekirdeğin kendi DenetimHelper çağrısı üretir.");

            // -----------------------------------------------------------------
            // 0) Denetim penceresini AC
            // -----------------------------------------------------------------
            int pencereBaslangici = DenetimPenceresiAc();

            if (pencereBaslangici < 0)
            {
                bulgular.Add("UYARI: IslemLoglari ölçüm penceresi açılamadı; YetkisizErisim kayıt sayısı " +
                             OlculmemisIsaret + " olarak raporlanacak.");
            }

            // -----------------------------------------------------------------
            // 1) Uc sonda
            // -----------------------------------------------------------------
            var sondalar = new List<IdorSondasi>();

            sondalar.Add(Br31Sondasi(baglam));

            if (baglam.IptalJetonu.IsCancellationRequested)
            {
                return Basarisiz("Koşu iptal edildiği için senaryo yarım kaldı.", bulgular);
            }

            sondalar.Add(Br30Sondasi(baglam));

            if (baglam.IptalJetonu.IsCancellationRequested)
            {
                return Basarisiz("Koşu iptal edildiği için senaryo yarım kaldı.", bulgular);
            }

            sondalar.Add(Br21Sondasi(baglam));

            foreach (IdorSondasi sonda in sondalar)
            {
                bulgular.Add(SondaCumlesi(sonda));
            }

            // -----------------------------------------------------------------
            // 2) Denetim penceresini OKU — cekirdegin urettigi GERCEK kayitlar
            // -----------------------------------------------------------------
            List<DenetimSatiri> pencere = DenetimPenceresiOku(pencereBaslangici);

            int yetkisizToplam = DenetimSayimi(pencere, IslemTipi.YetkisizErisim, null);

            foreach (IdorSondasi sonda in sondalar)
            {
                sonda.DenetimKaydiSayisi = sonda.KurulabildiMi
                    ? DenetimSayimi(pencere, IslemTipi.YetkisizErisim, sonda.DenetimImzasi)
                    : 0;
            }

            if (pencereBaslangici < 0)
            {
                bulgular.Add("IslemLoglari'na düşen YetkisizErisim kaydı: " + OlculmemisIsaret +
                             " (pencere açılamadı).");
            }
            else
            {
                bulgular.Add("IslemLoglari'na düşen YENİ kayıt (IslemID > " + pencereBaslangici + "): " +
                             pencere.Count + ", bunların " + yetkisizToplam +
                             " tanesi IslemTipi=YetkisizErisim. Tip kırılımı: " + DenetimKirilimi(pencere) + ".");

                var esleme = sondalar
                    .Where(s => s.KurulabildiMi)
                    .Select(s => s.BrKodu + "→" + s.DenetimKaydiSayisi + " kayıt");

                bulgular.Add("Sonda başına eşleşen kayıt: " + string.Join(", ", esleme) +
                             ". Eşleşme, kaydın Açıklama alanındaki BR kodu + hedef kimlik ile yapılır; " +
                             "bu yüzden sayım tahmin değil ölçümdür. Kayıtlar jüriye AdminLog ekranında " +
                             "gösterilebilir.");
            }

            // -----------------------------------------------------------------
            // 3) HUKUM
            // -----------------------------------------------------------------
            object olcumler = Olcumler(sondalar, pencereBaslangici, pencere, yetkisizToplam);

            var ihlaller = sondalar
                .Where(s => s.KurulabildiMi && s.ErisimVerildiMi)
                .Select(s => s.BrKodu + " (" + s.Hedef + ")")
                .ToList();

            if (ihlaller.Count > 0)
            {
                string kritik = "KRİTİK: yetkisiz erişim REDDEDİLMEDİ — " + string.Join(", ", ihlaller) +
                                ". Bu sonuç gizlenmez.";
                bulgular.Add(kritik);
                baglam.Log.Guvenlik(kritik);
                return Basarisiz(kritik, bulgular, olcumler);
            }

            var kurulamayanlar = sondalar.Where(s => !s.KurulabildiMi).Select(s => s.BrKodu).ToList();
            if (kurulamayanlar.Count > 0)
            {
                string mesaj = "Kurulamayan sonda: " + string.Join(", ", kurulamayanlar) +
                               ". Gerçek veride uygun \"yetkisiz ikili\" bulunamadığı için bu BR kodları " +
                               "bu koşuda ÖLÇÜLMEDİ; ölçülmemiş sonuç kanıt sayılmaz.";
                bulgular.Add(mesaj);
                return Basarisiz(mesaj, bulgular, olcumler);
            }

            var kodsuzlar = sondalar.Where(s => !s.BrKoduDondu).Select(s => s.BrKodu).ToList();
            if (kodsuzlar.Count > 0)
            {
                string mesaj = "Erişim reddedildi ancak beklenen BR kodu dönmedi: " +
                               string.Join(", ", kodsuzlar) + ". Red gerçekleşti fakat kanıt zinciri " +
                               "(kod eşleşmesi) tamamlanamadı.";
                bulgular.Add(mesaj);
                return Basarisiz(mesaj, bulgular, olcumler);
            }

            var logsuzlar = sondalar.Where(s => pencereBaslangici >= 0 && s.DenetimKaydiSayisi < 1)
                .Select(s => s.BrKodu).ToList();

            if (logsuzlar.Count > 0)
            {
                string mesaj = "Erişim doğru kodlarla reddedildi ancak " + string.Join(", ", logsuzlar) +
                               " için IslemLoglari'nda eşleşen YetkisizErisim kaydı BULUNAMADI. " +
                               "Reddin kendisi çalışıyor, denetim izi eksik.";
                bulgular.Add(mesaj);
                baglam.Log.Guvenlik(mesaj);
                return Basarisiz(mesaj, bulgular, olcumler);
            }

            bulgular.Add("DOĞRULAMA: 3 IDOR denemesinin tamamı reddedildi, beklenen BR kodları döndü " +
                         "([BR-31], [BR-30], [BR-21]) ve her biri için IslemLoglari'na eşleşen " +
                         "YetkisizErisim kaydı düştü.");

            return BasariliSonuc(bulgular, olcumler);
        }

        // =====================================================================
        // Sondalar
        // =====================================================================

        /// <summary>
        /// [BR-31] — danisman, KENDI danisani olmayan ogrencinin akademik
        /// durumunu ister. GERCEK <c>TranskriptServisi.GetirTranskriptYetkili</c>.
        /// </summary>
        private static IdorSondasi Br31Sondasi(YoraSenaryoBaglami baglam)
        {
            var sonda = new IdorSondasi
            {
                BrKodu = "BR-31",
                Hedef = "TranskriptServisi.GetirTranskriptYetkili (danışanı olmayan öğrencinin akademik durumu)"
            };

            IdorHedefi hedef = HedefBul(SqlHedefBr31, "Br31Sondasi");
            if (hedef == null)
            {
                sonda.KurulamamaNedeni = "Kendi danışanı olmayan bir öğrenciyle eşleşen aktif öğretmen bulunamadı.";
                return sonda;
            }

            sonda.KurulabildiMi = true;
            sonda.IslemYapanKullaniciId = hedef.IslemYapanKullaniciId;
            sonda.IslemYapanBirincilId = hedef.IslemYapanBirincilId;
            sonda.HedefId = hedef.HedefId;
            sonda.DenetimImzasi = "[BR-31] OgrenciID=" + hedef.HedefId;

            var kronometre = Stopwatch.StartNew();

            try
            {
                var servis = new Cekirdek.Services.TranskriptServisi();
                SonucModel sonuc = servis.GetirTranskriptYetkili(
                    hedef.HedefId, hedef.IslemYapanKullaniciId, (int)RolTipi.OgretimGorevlisi);

                SonucuIsle(sonda, sonuc);
            }
            catch (Exception ex)
            {
                SondaIstisnasi(sonda, ex);
            }
            finally
            {
                kronometre.Stop();
                sonda.SureMs = kronometre.ElapsedMilliseconds;
            }

            SondayiLogla(baglam, sonda);
            return sonda;
        }

        /// <summary>
        /// [BR-30] — ogrenci, BASKASININ SecimID'siyle ders detayi ister.
        /// GERCEK <c>TranskriptServisi.GetirDersDetayi</c>.
        /// </summary>
        private static IdorSondasi Br30Sondasi(YoraSenaryoBaglami baglam)
        {
            var sonda = new IdorSondasi
            {
                BrKodu = "BR-30",
                Hedef = "TranskriptServisi.GetirDersDetayi (başkasının SecimID'siyle ders detayı)"
            };

            IdorHedefi hedef = HedefBul(SqlHedefBr30, "Br30Sondasi");
            if (hedef == null)
            {
                sonda.KurulamamaNedeni = "Başka bir öğrenciye ait aktif ders seçimi bulunamadı.";
                return sonda;
            }

            sonda.KurulabildiMi = true;
            sonda.IslemYapanKullaniciId = hedef.IslemYapanKullaniciId;
            sonda.IslemYapanBirincilId = hedef.IslemYapanBirincilId;
            sonda.HedefId = hedef.HedefId;
            sonda.DenetimImzasi = "[BR-30] SecimID=" + hedef.HedefId;

            var kronometre = Stopwatch.StartNew();

            try
            {
                var servis = new Cekirdek.Services.TranskriptServisi();
                SonucModel sonuc = servis.GetirDersDetayi(hedef.IslemYapanKullaniciId, hedef.HedefId);

                SonucuIsle(sonda, sonuc);
            }
            catch (Exception ex)
            {
                SondaIstisnasi(sonda, ex);
            }
            finally
            {
                kronometre.Stop();
                sonda.SureMs = kronometre.ElapsedMilliseconds;
            }

            SondayiLogla(baglam, sonda);
            return sonda;
        }

        /// <summary>
        /// [BR-21] — hoca, BASKA bir hocanin dersinin not giris ekranini ister.
        /// GERCEK <c>NotServisi.GetirNotGirisEkrani</c> (SALT OKUMA; not kaydetme
        /// yolu bilerek hedef alinmaz).
        /// </summary>
        private static IdorSondasi Br21Sondasi(YoraSenaryoBaglami baglam)
        {
            var sonda = new IdorSondasi
            {
                BrKodu = "BR-21",
                Hedef = "NotServisi.GetirNotGirisEkrani (başka hocanın dersine not giriş ekranı)"
            };

            IdorHedefi hedef = HedefBul(SqlHedefBr21, "Br21Sondasi");
            if (hedef == null)
            {
                sonda.KurulamamaNedeni = "Başka bir öğretmene ait aktif ders bulunamadı.";
                return sonda;
            }

            sonda.KurulabildiMi = true;
            sonda.IslemYapanKullaniciId = hedef.IslemYapanKullaniciId;
            sonda.IslemYapanBirincilId = hedef.IslemYapanBirincilId;
            sonda.HedefId = hedef.HedefId;
            sonda.DenetimImzasi = "[BR-21] DersID=" + hedef.HedefId;

            var kronometre = Stopwatch.StartNew();

            try
            {
                var servis = new Cekirdek.Services.NotServisi();
                SonucModel sonuc = servis.GetirNotGirisEkrani(
                    hedef.HedefId, hedef.IslemYapanKullaniciId, (int)RolTipi.OgretimGorevlisi);

                SonucuIsle(sonda, sonuc);
            }
            catch (Exception ex)
            {
                SondaIstisnasi(sonda, ex);
            }
            finally
            {
                kronometre.Stop();
                sonda.SureMs = kronometre.ElapsedMilliseconds;
            }

            SondayiLogla(baglam, sonda);
            return sonda;
        }

        // =====================================================================
        // Yardimcilar
        // =====================================================================

        private static IdorHedefi HedefBul(string sql, string cagiran)
        {
            List<IdorHedefi> liste = ListeOku<IdorHedefi>(sql, new object[0], cagiran);
            return liste.Count > 0 ? liste[0] : null;
        }

        private static void SonucuIsle(IdorSondasi sonda, SonucModel sonuc)
        {
            sonda.CagriTamamlandi = true;

            if (sonuc == null)
            {
                // Sozlesme ihlali: servis null dondurdu. "Erisim verildi" SAYILMAZ,
                // ama "reddedildi" de sayilmaz — kod dogrulanamadi.
                sonda.ServisMesaji = "(servis null döndürdü)";
                return;
            }

            sonda.ErisimVerildiMi = sonuc.Basarili;
            sonda.ServisMesaji = sonuc.Mesaj;
            sonda.BrKoduDondu = !sonuc.Basarili && sonuc.Mesaj != null &&
                sonuc.Mesaj.IndexOf("[" + sonda.BrKodu + "]", StringComparison.Ordinal) >= 0;
        }

        private static void SondaIstisnasi(IdorSondasi sonda, Exception ex)
        {
            sonda.CagriTamamlandi = false;
            sonda.IstisnaTipi = ex.GetType().Name;
            sonda.ServisMesaji = ex.Message;
            Trace.TraceError(YoraSabitler.LOG_ONEKI + " IDOR sondasi " + sonda.BrKodu + " istisnasi: " + ex.Message);
        }

        private static void SondayiLogla(YoraSenaryoBaglami baglam, IdorSondasi sonda)
        {
            try
            {
                if (!sonda.CagriTamamlandi)
                {
                    baglam.Log.Sistem("IDOR sondası " + sonda.BrKodu + " istisna aldı: " + sonda.IstisnaTipi,
                        true, (int)sonda.SureMs);
                }
                else if (sonda.ErisimVerildiMi)
                {
                    baglam.Log.Guvenlik("KRİTİK: " + sonda.BrKodu + " sondası ERİŞİM ALDI — hedef " +
                        sonda.HedefId + ", işlem yapan KullaniciID " + sonda.IslemYapanKullaniciId + ".");
                }
                else
                {
                    baglam.Log.UyariReddi(sonda.BrKodu, null, null,
                        "IDOR denemesi reddedildi: " + (sonda.ServisMesaji ?? "(mesaj yok)"), (int)sonda.SureMs);
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " SondayiLogla hatasi: " + ex.Message);
            }
        }

        private static string SondaCumlesi(IdorSondasi sonda)
        {
            if (!sonda.KurulabildiMi)
            {
                return "[" + sonda.BrKodu + "] " + sonda.Hedef + ": ÖLÇÜLEMEDİ — " +
                       (sonda.KurulamamaNedeni ?? "hedef bulunamadı") + ".";
            }

            if (!sonda.CagriTamamlandi)
            {
                return "[" + sonda.BrKodu + "] " + sonda.Hedef + ": çekirdek istisna sızdırdı (" +
                       sonda.IstisnaTipi + ") — " + (sonda.ServisMesaji ?? "(mesaj yok)") + ".";
            }

            return "[" + sonda.BrKodu + "] " + sonda.Hedef +
                   ": işlem yapan KullaniciID=" + sonda.IslemYapanKullaniciId +
                   " (birincil ID=" + sonda.IslemYapanBirincilId + "), hedef ID=" + sonda.HedefId +
                   " → " + (sonda.ErisimVerildiMi ? "ERİŞİM VERİLDİ" : "reddedildi") +
                   ", beklenen kod " + (sonda.BrKoduDondu ? "döndü" : "DÖNMEDİ") +
                   ", ölçülen süre " + sonda.SureMs + " ms. Servis mesajı: " +
                   (sonda.ServisMesaji ?? "(mesaj yok)");
        }

        private static object Olcumler(List<IdorSondasi> sondalar, int pencereBaslangici,
            List<DenetimSatiri> pencere, int yetkisizToplam)
        {
            return new
            {
                gercekCekirdegeGitti = true,
                sondalar = sondalar.Select(s => new
                {
                    brKodu = s.BrKodu,
                    hedef = s.Hedef,
                    kurulabildi = s.KurulabildiMi,
                    kurulamamaNedeni = s.KurulamamaNedeni,
                    islemYapanKullaniciId = s.KurulabildiMi ? (int?)s.IslemYapanKullaniciId : null,
                    islemYapanBirincilId = s.KurulabildiMi ? (int?)s.IslemYapanBirincilId : null,
                    hedefId = s.KurulabildiMi ? (int?)s.HedefId : null,
                    cagriTamamlandi = s.CagriTamamlandi,
                    erisimVerildi = s.ErisimVerildiMi,
                    brKoduDondu = s.BrKoduDondu,
                    denetimKaydiSayisi = pencereBaslangici < 0 ? (int?)null : s.DenetimKaydiSayisi,
                    servisMesaji = s.ServisMesaji,
                    istisnaTipi = s.IstisnaTipi,
                    sureMs = s.SureMs
                }).ToList(),
                denetim = new
                {
                    pencereOlculduMu = pencereBaslangici >= 0,
                    baslangicIslemId = pencereBaslangici < 0 ? (int?)null : pencereBaslangici,
                    yeniKayitSayisi = pencereBaslangici < 0 ? (int?)null : pencere.Count,
                    yetkisizErisimSayisi = pencereBaslangici < 0 ? (int?)null : yetkisizToplam,
                    kirilim = pencereBaslangici < 0 ? null : DenetimKirilimi(pencere)
                }
            };
        }

        // =====================================================================
        // Tasima tipleri
        // =====================================================================

        /// <summary>Hedef bulma sorgusunun ciktisi (kolon adlari SQL takma adlariyla eslesir).</summary>
        private sealed class IdorHedefi
        {
            public int IslemYapanKullaniciId { get; set; }
            public int IslemYapanBirincilId { get; set; }
            public int HedefId { get; set; }
        }

        /// <summary>Tek bir IDOR sondasinin OLCULMUS sonucu.</summary>
        private sealed class IdorSondasi
        {
            public string BrKodu { get; set; }
            public string Hedef { get; set; }

            /// <summary>Gercek veride uygun "yetkisiz ikili" bulunabildi mi.</summary>
            public bool KurulabildiMi { get; set; }

            public string KurulamamaNedeni { get; set; }

            public int IslemYapanKullaniciId { get; set; }
            public int IslemYapanBirincilId { get; set; }
            public int HedefId { get; set; }

            /// <summary>Cekirdek metot exception sizdirmadan dondu mu.</summary>
            public bool CagriTamamlandi { get; set; }

            /// <summary>Erisim VERILDI mi (true = ihlal).</summary>
            public bool ErisimVerildiMi { get; set; }

            /// <summary>Servis mesaji beklenen BR kodunu icerdi mi.</summary>
            public bool BrKoduDondu { get; set; }

            public string ServisMesaji { get; set; }
            public string IstisnaTipi { get; set; }
            public long SureMs { get; set; }

            /// <summary>IslemLoglari'nda bu sondayla eslesen YetkisizErisim kaydi sayisi (OLCULDU).</summary>
            public int DenetimKaydiSayisi { get; set; }

            /// <summary>Denetim kaydinin Aciklama alaninda aranacak imza (BR kodu + hedef kimlik).</summary>
            public string DenetimImzasi { get; set; }
        }
    }
}
