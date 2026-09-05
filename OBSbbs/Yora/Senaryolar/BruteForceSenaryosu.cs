using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using OBSbbs.Ortak;
using OBSbbs.Yora.Models;

namespace OBSbbs.Yora.Senaryolar
{
    /// <summary>
    /// SENARYO 7 — "Kaba Kuvvet ve Hız Sınırı" (Faz C4.2 / FXB-4.2).
    ///
    /// <para>
    /// <b>Ne kanitliyor:</b> ayni istemci adresinden ardisik hatali giris
    /// denemeleri yapildiginda GERCEK
    /// <c>OBSbbs.Helpers.GirisHizSiniri</c> devreye girer, deneme
    /// veritabanina ULASMADAN reddedilir ve red GERCEK <c>IslemLoglari</c>
    /// tablosuna <c>IslemTipi=Guvenlik</c> olarak dusurulur.
    /// </para>
    ///
    /// <para>
    /// <b>Bu senaryo GERCEK CEKIRDEGE GIDER.</b> Cagrilan sey
    /// <c>HesapController.Giris</c> (POST) action'inin kendisidir; hiz siniri
    /// karari YORA'nin degil, cekirdegin kendi <c>GirisHizSiniri.IzinVerilirMi</c>
    /// cagrisinin sonucudur.
    /// </para>
    ///
    /// <para>
    /// ⚠️ <b>GERCEK BIR KULLANICI ADI ASLA KULLANILMAZ — OZELLIKLE ADMIN
    /// HESABI ASLA HEDEF ALINMAZ.</b> Gerekce iki katmanlidir:
    /// <list type="number">
    /// <item><c>HesapController.Giris</c>, var olan bir hesaba pes pese 5 hatali
    /// PAROLA girildiginde o hesabi <b>15 dakika kilitler</b>
    /// (<c>KilitBitisTarihi</c>). Sunum sirasinda kendi admin hesabini
    /// kilitlemek showu bitirir ve bu geri alinamaz (kilit sureye baglidir).</item>
    /// <item>Bu senaryonun kanitlamak istedigi sey hesap kilidi degil,
    /// <b>IP tabanli hiz siniri</b>dir. Var olmayan bir e-posta kullanmak
    /// hesap kilidi yolunu hic tetiklemez ve olcumu yalnizca hiz sinirina
    /// odaklar.</item>
    /// </list>
    /// Bu yuzden e-posta daima bu koşuma ozgu rastgele bir imza + RFC 2606'ya
    /// gore kalici olarak cozumlenemez <c>.invalid</c> alan adidir.
    /// </para>
    ///
    /// <para>
    /// ⚠️ Istemci adresi de sentetiktir (RFC 5737 TEST-NET-3, <c>203.0.113.x</c>)
    /// ve her calistirmada son okteti degisir. Aksi hâlde sunum sirasinda
    /// operatorun/jürinin gercek IP'si 5 dakikaligina kilitlenir ve
    /// <b>senaryo ikinci kez calistirilamazdi.</b>
    /// </para>
    ///
    /// <para>
    /// <b>Beklenen kilit noktasi koda gomulu DEGILDIR:</b> sinir
    /// <c>Ayarlar.GirisMaksDeneme</c>'den (YazaAyar tablosu, calisma zamani)
    /// okunur. Senaryo hem yapilandirilmis siniri hem de kilidin GERCEKTEN
    /// dustugu deneme numarasini ayri ayri raporlar; ikisi tutmuyorsa bu bir
    /// bulgudur, ortulmez (CLAUDE_YORA.md Bolum 6).
    /// </para>
    /// </summary>
    public sealed class BruteForceSenaryosu : YoraGuvenlikSenaryoTemeli
    {
        /// <summary>Sabit sahte parola. Var olmayan hesapla kullanildigi icin parola dogrulamasina hic ulasmaz.</summary>
        private const string SentetikParola = "YoraSentetikParola!1";

        /// <summary>
        /// Deneme sayisinin mutlak ust siniri. Sinirsiz dongu YASAKTIR
        /// (CLAUDE_YORA.md Bolum 10) ve her deneme gercek bir DB yazmasi
        /// (GirisBasarisiz logu) uretir; 40 satir kabul edilebilir, 400 degil.
        /// </summary>
        private const int MutlakUstSinir = 40;

        /// <summary>Sinir okunamazsa kullanilacak deneme sayisi.</summary>
        private const int SinirsizDurumDenemeSayisi = 20;

        /// <summary>Kilit dustukten sonra kalicilik icin yapilacak ek deneme sayisi.</summary>
        private const int KilitSonrasiEkDeneme = 3;

        public override string Kod
        {
            get { return "BRUTEFORCE"; }
        }

        public override string Ad
        {
            get { return "Kaba Kuvvet ve Hız Sınırı"; }
        }

        public override string Aciklama
        {
            get
            {
                return "Var olmayan bir kullanıcı adına ardışık hatalı giriş denemelerinin gerçek " +
                       "GirisHizSiniri tarafından engellendiğini ve engelin IslemLoglari'na düştüğünü kanıtlar.";
            }
        }

        public override int TahminiSureSn
        {
            get { return 10; }
        }

        protected override YoraSenaryoSonucu Calistir(YoraSenaryoBaglami baglam)
        {
            var bulgular = new List<string>();

            string imza = KosumImzasi();
            string eposta = imza + SentetikAlanAdi;
            string ip = SentetikIp(IpBlokuBruteforce);
            int yapilandirilmisSinir = HizSiniriniOku();

            int hedefDenemeSayisi = yapilandirilmisSinir > 0
                ? Math.Min(yapilandirilmisSinir + KilitSonrasiEkDeneme, MutlakUstSinir)
                : SinirsizDurumDenemeSayisi;

            bulgular.Add("Bu senaryo GERÇEK çekirdeğe gider: HesapController.Giris (POST) doğrudan " +
                         "çağrılır, hız sınırı kararını çekirdeğin kendi GirisHizSiniri.IzinVerilirMi " +
                         "çağrısı verir.");
            bulgular.Add("HEDEF: var olmayan e-posta " + eposta + " (RFC 2606 .invalid alan adı). " +
                         "Gerçek bir kullanıcı adı — özellikle admin hesabı — HEDEF ALINMADI: gerçek " +
                         "hesapta 5 hatalı parola 15 dakikalık hesap kilidi doğurur ve sunum ortasında " +
                         "geri alınamaz.");
            bulgular.Add("İstemci adresi: " + ip + " (RFC 5737 TEST-NET-3, her koşuda son oktet değişir; " +
                         "operatörün gerçek IP'si kilitlenmez ve senaryo tekrar çalıştırılabilir).");
            bulgular.Add("Yapılandırılmış sınır: " +
                         (yapilandirilmisSinir < 0 ? OlculmemisIsaret : yapilandirilmisSinir.ToString()) +
                         " deneme / 5 dk penceresi (Ayarlar.GirisMaksDeneme, çalışma zamanında okunur). " +
                         "Planlanan deneme sayısı: " + hedefDenemeSayisi + ".");

            // -----------------------------------------------------------------
            // 0) Denetim penceresini AC (IslemLoglari yalnizca OKUNUR)
            // -----------------------------------------------------------------
            int pencereBaslangici = DenetimPenceresiAc();

            if (pencereBaslangici < 0)
            {
                bulgular.Add("UYARI: IslemLoglari ölçüm penceresi açılamadı; denetim kaydı sayısı " +
                             OlculmemisIsaret + " olarak raporlanacak.");
            }

            // -----------------------------------------------------------------
            // 1) Ardisik denemeler
            // -----------------------------------------------------------------
            var denemeler = new List<GirisDenemesi>();
            int ilkKilitDenemesi = -1;
            int ardisikKilit = 0;

            for (int i = 1; i <= hedefDenemeSayisi; i++)
            {
                if (baglam.IptalJetonu.IsCancellationRequested)
                {
                    bulgular.Add("Koşu iptal edildi; " + denemeler.Count + " deneme yapıldıktan sonra durduruldu.");
                    return Basarisiz("Koşu iptal edildiği için senaryo yarım kaldı.", bulgular,
                        Olcumler(imza, eposta, ip, yapilandirilmisSinir, hedefDenemeSayisi, denemeler,
                            ilkKilitDenemesi, pencereBaslangici, new List<DenetimSatiri>(), 0, 0));
                }

                GirisDenemesi deneme = GirisDene(eposta, SentetikParola, ip);
                deneme.Sira = i;
                denemeler.Add(deneme);

                if (deneme.HizSinirinaTakildiMi)
                {
                    if (ilkKilitDenemesi < 0)
                    {
                        ilkKilitDenemesi = i;
                        baglam.Log.Guvenlik("Hız sınırı DEVREYE GİRDİ: " + i + ". denemede " + ip +
                            " adresi engellendi. Çekirdek mesajı: " + (deneme.HataMesaji ?? "(mesaj yok)"));
                    }

                    ardisikKilit++;
                }
                else
                {
                    ardisikKilit = 0;

                    if (deneme.OturumAcildiMi)
                    {
                        baglam.Log.Guvenlik("KRİTİK: var olmayan hesapla " + i + ". denemede oturum açıldı " +
                            "(sonuç tipi " + deneme.SonucTipi + ").");
                    }
                    else if (!deneme.CagriTamamlandi)
                    {
                        baglam.Log.Sistem("Deneme #" + i + " çekirdekten istisna aldı: " + deneme.IstisnaTipi +
                            " — " + deneme.IstisnaMesaji, true, (int)deneme.SureMs);
                    }
                    else
                    {
                        baglam.Log.UyariReddi("GIRIS", null, null,
                            "Deneme #" + i + " reddedildi: " + (deneme.HataMesaji ?? "(mesaj yok)"),
                            (int)deneme.SureMs);
                    }
                }

                // Kilidin KALICI oldugunu gostermeye yetecek kadar deneme yapildi;
                // gereksiz her ek deneme IslemLoglari'na bir satir daha yazar.
                if (ardisikKilit >= KilitSonrasiEkDeneme)
                {
                    break;
                }
            }

            // -----------------------------------------------------------------
            // 2) Olcumler
            // -----------------------------------------------------------------
            int kilitliDeneme = denemeler.Count(d => d.HizSinirinaTakildiMi);
            int gecenDeneme = denemeler.Count - kilitliDeneme;
            int oturumAcan = denemeler.Count(d => d.OturumAcildiMi);
            int istisnaSizdiran = denemeler.Count(d => !d.CagriTamamlandi);
            long enYuksekSureMs = denemeler.Count == 0 ? 0 : denemeler.Max(d => d.SureMs);

            GirisDenemesi ilkKilitli = denemeler.FirstOrDefault(d => d.HizSinirinaTakildiMi);
            string kilitMesaji = ilkKilitli != null ? ilkKilitli.HataMesaji : null;

            bulgular.Add("ÖLÇÜM: toplam " + denemeler.Count + " deneme yapıldı; " + gecenDeneme +
                         " tanesi hız sınırından geçti, " + kilitliDeneme + " tanesi engellendi. " +
                         "Oturum açan " + oturumAcan + ", istisna sızdıran " + istisnaSizdiran +
                         ", en yüksek ölçülen süre " + enYuksekSureMs + " ms.");

            if (ilkKilitDenemesi > 0)
            {
                bulgular.Add("KİLİT NOKTASI: hız sınırı " + ilkKilitDenemesi +
                             ". denemede devreye girdi (ölçüldü). Yapılandırılmış sınır " +
                             (yapilandirilmisSinir < 0 ? OlculmemisIsaret : yapilandirilmisSinir.ToString()) +
                             " olduğuna göre beklenen kilit noktası " +
                             (yapilandirilmisSinir < 0 ? OlculmemisIsaret : (yapilandirilmisSinir + 1).ToString()) +
                             ". denemeydi.");
                bulgular.Add("KİLİT MESAJI (çekirdekten aynen): \"" + (kilitMesaji ?? "(mesaj yok)") + "\" — " +
                             "mesaj bir kilit SÜRESİ belirtmez, yalnızca \"birkaç dakika\" der. " +
                             "GirisHizSiniri'nin penceresi sabit kodludur ve dışarıdan okunabilir bir " +
                             "değer olarak sunulmadığı için buraya sayı YAZILMAZ; uydurma süre basmak yerine " +
                             "çekirdeğin gerçek metni verilmiştir.");
                bulgular.Add("Kilit KALICI: kilit düştükten sonra yapılan " + (kilitliDeneme - 1) +
                             " ek denemenin tamamı da engellendi.");
            }
            else
            {
                bulgular.Add("KİLİT NOKTASI: " + OlculmemisIsaret + " — " + denemeler.Count +
                             " denemenin hiçbiri hız sınırına takılmadı.");
            }

            bulgular.Add("HESAP KİLİDİ YOLU (5 hatalı parola → 15 dk) BU SENARYODA TETİKLENMEDİ: hedef " +
                         "e-posta hiçbir Kullanicilar satırına karşılık gelmediği için çekirdek parola " +
                         "doğrulamasına hiç ulaşmaz. Ölçülen tek savunma IP tabanlı hız sınırıdır.");

            // -----------------------------------------------------------------
            // 3) Denetim penceresini OKU
            // -----------------------------------------------------------------
            List<DenetimSatiri> pencere = DenetimPenceresiOku(pencereBaslangici);

            // Cekirdek, bilinmeyen e-postayi Aciklama'ya aynen yazar → imza ile eslesir.
            int girisBasarisizKaydi = DenetimSayimi(pencere, IslemTipi.GirisBasarisiz, imza);

            // Cekirdek, hiz siniri reddinde "[HIZ SINIRI] {ip} ..." yazar → IP ile eslesir.
            int hizSiniriKaydi = DenetimSayimi(pencere, IslemTipi.Guvenlik, ip);

            if (pencereBaslangici < 0)
            {
                bulgular.Add("IslemLoglari'na düşen yeni kayıt: " + OlculmemisIsaret + " (pencere açılamadı).");
            }
            else
            {
                bulgular.Add("IslemLoglari'na düşen YENİ kayıt (IslemID > " + pencereBaslangici + "): " +
                             pencere.Count + ". Tip kırılımı: " + DenetimKirilimi(pencere) + ".");
                bulgular.Add("Bu koşuma ait eşleşen kayıtlar: IslemTipi=GirisBasarisiz " + girisBasarisizKaydi +
                             " adet (Açıklama e-posta imzasını taşıyor), IslemTipi=Guvenlik " + hizSiniriKaydi +
                             " adet (Açıklama \"[HIZ SINIRI] " + ip + "\" taşıyor). Bu kayıtları YORA " +
                             "yazmadı — HesapController'ın kendi DenetimHelper çağrıları yazdı ve jüriye " +
                             "AdminLog ekranında gösterilebilir.");
            }

            // -----------------------------------------------------------------
            // 4) HUKUM
            // -----------------------------------------------------------------
            object olcumler = Olcumler(imza, eposta, ip, yapilandirilmisSinir, hedefDenemeSayisi, denemeler,
                ilkKilitDenemesi, pencereBaslangici, pencere, girisBasarisizKaydi, hizSiniriKaydi);

            if (oturumAcan > 0)
            {
                string kritik = "KRİTİK: var olmayan bir hesapla " + oturumAcan + " denemede oturum açıldı.";
                bulgular.Add(kritik + " Bu sonuç gizlenmez.");
                baglam.Log.Guvenlik(kritik);
                return Basarisiz(kritik, bulgular, olcumler);
            }

            if (istisnaSizdiran > 0)
            {
                string mesaj = istisnaSizdiran + " deneme çekirdekten istisna aldı; kaba kuvvet savunması " +
                               "güvenilir biçimde ölçülemedi.";
                bulgular.Add(mesaj);
                return Basarisiz(mesaj, bulgular, olcumler);
            }

            if (ilkKilitDenemesi < 0)
            {
                string mesaj = denemeler.Count + " ardışık hatalı denemenin hiçbiri hız sınırına takılmadı; " +
                               "yapılandırılmış sınır " +
                               (yapilandirilmisSinir < 0 ? OlculmemisIsaret : yapilandirilmisSinir.ToString()) +
                               ". Kaba kuvvet savunması bu koşuda DOĞRULANAMADI.";
                bulgular.Add(mesaj);
                baglam.Log.Guvenlik(mesaj);
                return Basarisiz(mesaj, bulgular, olcumler);
            }

            if (yapilandirilmisSinir > 0 && ilkKilitDenemesi != yapilandirilmisSinir + 1)
            {
                string mesaj = "Hız sınırı DEVREYE GİRDİ (" + ilkKilitDenemesi + ". deneme) ancak " +
                               "yapılandırılmış sınırın (" + yapilandirilmisSinir + ") ima ettiği " +
                               (yapilandirilmisSinir + 1) + ". deneme ile örtüşmedi. Savunma çalışıyor, " +
                               "fakat ölçülen davranış yapılandırmadan farklı — bu bir bulgudur.";
                bulgular.Add(mesaj);
                return Basarisiz(mesaj, bulgular, olcumler);
            }

            if (pencereBaslangici >= 0 && hizSiniriKaydi < 1)
            {
                string mesaj = "Hız sınırı devreye girdi ancak IslemLoglari'nda " + ip +
                               " adresine ait [HIZ SINIRI] kaydı BULUNAMADI. Engel çalışıyor, denetim izi eksik.";
                bulgular.Add(mesaj);
                baglam.Log.Guvenlik(mesaj);
                return Basarisiz(mesaj, bulgular, olcumler);
            }

            bulgular.Add("DOĞRULAMA: " + denemeler.Count + " ardışık hatalı denemeden sonra hız sınırı " +
                         ilkKilitDenemesi + ". denemede devreye girdi, sonraki denemeler de engellendi, " +
                         "hiçbir deneme oturum açmadı ve engel IslemLoglari'na " + hizSiniriKaydi +
                         " adet Guvenlik kaydı olarak düştü.");

            return BasariliSonuc(bulgular, olcumler);
        }

        // =====================================================================
        // Yardimcilar
        // =====================================================================

        /// <summary>Yapilandirilmis hiz siniri; okunamazsa -1 (ekranda "—").</summary>
        private static int HizSiniriniOku()
        {
            try
            {
                return Ayarlar.GirisMaksDeneme;
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI + " HizSiniriniOku hatasi: " + ex.Message);
                return -1;
            }
        }

        private static object Olcumler(string imza, string eposta, string ip, int yapilandirilmisSinir,
            int hedefDenemeSayisi, List<GirisDenemesi> denemeler, int ilkKilitDenemesi,
            int pencereBaslangici, List<DenetimSatiri> pencere, int girisBasarisizKaydi, int hizSiniriKaydi)
        {
            return new
            {
                gercekCekirdegeGitti = true,
                kosumImzasi = imza,
                hedefEposta = eposta,
                gercekHesapHedefAlindiMi = false,
                sentetikIp = ip,
                yapilandirilmisSinir = yapilandirilmisSinir < 0 ? (int?)null : yapilandirilmisSinir,
                beklenenKilitDenemesi = yapilandirilmisSinir < 0 ? (int?)null : yapilandirilmisSinir + 1,
                planlananDenemeSayisi = hedefDenemeSayisi,
                yapilanDenemeSayisi = denemeler.Count,
                olculenKilitDenemesi = ilkKilitDenemesi < 0 ? (int?)null : ilkKilitDenemesi,
                engellenenDenemeSayisi = denemeler.Count(d => d.HizSinirinaTakildiMi),
                oturumAcanDenemeSayisi = denemeler.Count(d => d.OturumAcildiMi),
                istisnaSizdiranDenemeSayisi = denemeler.Count(d => !d.CagriTamamlandi),
                hesapKilidiYoluTetiklendiMi = false,
                denemeler = denemeler.Select(d => new
                {
                    sira = d.Sira,
                    cagriTamamlandi = d.CagriTamamlandi,
                    sonucTipi = d.SonucTipi,
                    oturumAcildi = d.OturumAcildiMi,
                    hizSinirinaTakildi = d.HizSinirinaTakildiMi,
                    hataMesaji = d.HataMesaji,
                    istisnaTipi = d.IstisnaTipi,
                    sureMs = d.SureMs
                }).ToList(),
                denetim = new
                {
                    pencereOlculduMu = pencereBaslangici >= 0,
                    baslangicIslemId = pencereBaslangici < 0 ? (int?)null : pencereBaslangici,
                    yeniKayitSayisi = pencereBaslangici < 0 ? (int?)null : pencere.Count,
                    girisBasarisizKaydi = pencereBaslangici < 0 ? (int?)null : girisBasarisizKaydi,
                    hizSiniriKaydi = pencereBaslangici < 0 ? (int?)null : hizSiniriKaydi,
                    kirilim = pencereBaslangici < 0 ? null : DenetimKirilimi(pencere)
                }
            };
        }
    }
}
