using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OBSbbs.Yeda.Core;
using OBSbbs.Yeda.Models;

namespace OBSbbs.Yeda.Services
{
    /// <summary>
    /// Notion API (v1) icin ince istemci. YEDA seans ozetlerini kullanicinin
    /// Notion sayfasindaki bir hedef blogun altina yazar.
    ///
    /// SOZLESME: Hicbir metodu disariya exception SIZDIRMAZ; her hata
    /// <see cref="NotionSonuc"/> nesnesine donusur.
    /// DIKKAT: Notion token'i hicbir kosulda loglanmaz, hata mesajina konmaz.
    /// Tamamen RAM tabanlidir; veritabanina dokunmaz.
    /// </summary>
    public static class NotionClient
    {
        // --- API sabitleri ---

        private const string TabanUrl = "https://api.notion.com/v1";

        /// <summary>Notion API surumu. Sabit tutulur; degistirmek kirici olabilir.</summary>
        private const string NotionSurumu = "2022-06-28";

        /// <summary>Istek basina sure siniri (saniye).</summary>
        private const int ZamanAsimiSaniye = 20;

        /// <summary>Notion tek PATCH istegine en fazla 100 alt blok kabul eder.</summary>
        private const int MaxBlokPerIstek = 100;

        /// <summary>Cocuk listeleme sirasinda gezilecek en fazla sayfa (page_size=100).</summary>
        private const int MaxSayfalama = 5;

        /// <summary>Hedef blok kimliginin RAM'de tutulma suresi.</summary>
        private static readonly TimeSpan CacheOmru = TimeSpan.FromMinutes(10);

        /// <summary>Hedef blok olarak kabul edilen blok tipleri.</summary>
        private static readonly string[] BaslikTipleri = { "heading_1", "heading_2", "heading_3", "toggle" };

        /// <summary>
        /// Yeniden deneme bekleme sureleri. Uzunlugu = en fazla deneme sayisi (2).
        /// </summary>
        private static readonly int[] BeklemeMs = { 2000, 5000 };

        /// <summary>Yeniden denenebilir HTTP durum kodlari: kota ve gecici sunucu hatalari.</summary>
        private static readonly int[] TekrarDenenebilirKodlar = { 429, 500, 502, 503, 504 };

        /// <summary>
        /// TEK ORNEK HttpClient. Her cagrida yenisini uretmek soket tukenmesine
        /// (socket exhaustion) yol acar; static tutulur ve process boyunca yasar.
        /// </summary>
        private static readonly HttpClient _istemci;

        // --- Hedef blok cache'i ---

        private static readonly object _cacheKilit = new object();
        private static string _cacheBlokId;
        private static DateTime _cacheZamaniUtc = DateTime.MinValue;

        /// <summary>
        /// Cache anahtari olarak kullanilan sayfa ID. Ayar degisirse (veya farkli
        /// bir sayfaya yazilirsa) eski hedef kullanilmasin diye tutulur.
        /// </summary>
        private static string _cacheSayfaId;

        static NotionClient()
        {
            try
            {
                // GEREKCE: .NET Framework 4.8'de bazi ortamlarda TLS 1.2 varsayilan
                // degildir. Bu satir olmadan istek "baglanti kapatildi" ile duser ve
                // teshisi cok zordur. |= ile mevcut protokoller korunur.
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("[YEDA][NOTION] TLS 1.2 ayarlanamadi: " + ex.Message);
            }

            _istemci = new HttpClient();
            _istemci.Timeout = TimeSpan.FromSeconds(ZamanAsimiSaniye);
        }

        // ==================== Genel API ====================

        /// <summary>
        /// Verilen Notion bloklarini hedef blogun altina ekler.
        /// Liste 100'den uzunsa 100'luk gruplara bolunerek sirayla gonderilir.
        /// </summary>
        /// <param name="notionBloklari">
        /// Notion blok nesneleri (JObject veya serilestirilebilir POCO/anonim tip).
        /// </param>
        public static async Task<NotionSonuc> BloklariEkleAsync(List<object> notionBloklari)
        {
            Stopwatch kronometre = Stopwatch.StartNew();
            var sonuc = new NotionSonuc();

            try
            {
                // (a) Modul kapaliysa hicbir ag cagrisi yapilmaz.
                if (!YedaAyar.NotionAktif)
                {
                    return Hata(sonuc, kronometre, NotionSonuc.HataYapilandirma,
                        "Notion entegrasyonu kapali (Yeda.Notion.Enabled).");
                }

                // (b) Token / sayfa ID eksikse cagri anlamsizdir.
                if (string.IsNullOrWhiteSpace(YedaAyar.NotionToken))
                {
                    return Hata(sonuc, kronometre, NotionSonuc.HataYapilandirma,
                        "Notion token'i tanimli degil (YEDA_NOTION_TOKEN veya Yeda.Notion.Token).");
                }

                if (string.IsNullOrWhiteSpace(YedaAyar.NotionSayfaId))
                {
                    return Hata(sonuc, kronometre, NotionSonuc.HataYapilandirma,
                        "Notion sayfa ID'si tanimli degil (Yeda.Notion.PageId).");
                }

                if (notionBloklari == null || notionBloklari.Count == 0)
                {
                    // Yazacak bir sey yok; bu bir hata degildir.
                    sonuc.Basarili = true;
                    sonuc.HataTipi = NotionSonuc.HataYok;
                    kronometre.Stop();
                    sonuc.SureMs = kronometre.ElapsedMilliseconds;
                    return sonuc;
                }

                // (c) Hedef blogu bul (veya olustur).
                string hedefId = await HedefBlokBulAsync().ConfigureAwait(false);
                sonuc.HedefBlokId = hedefId;

                // (d) 100'luk gruplar halinde ekle.
                int eklenen = 0;

                for (int basla = 0; basla < notionBloklari.Count; basla += MaxBlokPerIstek)
                {
                    int adet = Math.Min(MaxBlokPerIstek, notionBloklari.Count - basla);
                    List<object> grup = notionBloklari.GetRange(basla, adet);

                    string govde = JsonConvert.SerializeObject(new { children = grup });

                    await IstekAsync(new HttpMethod("PATCH"),
                        TabanUrl + "/blocks/" + Uri.EscapeDataString(hedefId) + "/children",
                        govde).ConfigureAwait(false);

                    // (e) Yalnizca gercekten kabul edilen gruplar sayilir; bir grup
                    // reddedilirse IstekAsync firlatir ve buraya hic gelinmez.
                    eklenen += adet;
                }

                sonuc.Basarili = true;
                sonuc.HataTipi = NotionSonuc.HataYok;
                sonuc.EklenenBlokSayisi = eklenen;
                kronometre.Stop();
                sonuc.SureMs = kronometre.ElapsedMilliseconds;
                return sonuc;
            }
            catch (NotionHata ex)
            {
                return Hata(sonuc, kronometre, ex.HataTipi, ex.Aciklama);
            }
            catch (Exception ex)
            {
                // Beklenmeyen her sey de sonuca donusur; disariya sizmaz.
                Trace.TraceWarning("[YEDA][NOTION] Beklenmeyen hata: " + ex.GetType().Name);
                return Hata(sonuc, kronometre, NotionSonuc.HataApi,
                    "Notion islemi beklenmeyen bir nedenle tamamlanamadi.");
            }
        }

        /// <summary>
        /// Hedef blok cache'ini temizler. Ayar degistiginde veya kullanici
        /// Notion'da yapiyi degistirdiginde cagrilabilir.
        /// </summary>
        public static void CacheTemizle()
        {
            lock (_cacheKilit)
            {
                _cacheBlokId = null;
                _cacheSayfaId = null;
                _cacheZamaniUtc = DateTime.MinValue;
            }
        }

        // ==================== Hedef blok cozumleme ====================

        /// <summary>
        /// Sayfadaki hedef blogu bulur; yoksa sayfanin sonunda olusturur.
        /// Sonuc 10 dakika RAM'de cache'lenir.
        /// Basarisizlikta <see cref="NotionHata"/> firlatir; bu istisna sinif
        /// disina cikmaz, <see cref="BloklariEkleAsync"/> tarafindan yakalanir.
        /// </summary>
        private static async Task<string> HedefBlokBulAsync()
        {
            string sayfaId = YedaAyar.NotionSayfaId.Trim();

            // GEREKCE: her seans ozetinde tum sayfayi bastan taramak gereksiz
            // ag trafigi ve gecikme demektir.
            string cache = CachedenOku(sayfaId);
            if (!string.IsNullOrEmpty(cache))
            {
                return cache;
            }

            string baslik = (YedaAyar.NotionBaslik ?? string.Empty).Trim();
            string imlec = null;

            for (int sayfa = 0; sayfa < MaxSayfalama; sayfa++)
            {
                string url = TabanUrl + "/blocks/" + Uri.EscapeDataString(sayfaId) +
                             "/children?page_size=100";

                if (!string.IsNullOrEmpty(imlec))
                {
                    url += "&start_cursor=" + Uri.EscapeDataString(imlec);
                }

                JObject yanit = await IstekAsync(HttpMethod.Get, url, null).ConfigureAwait(false);

                string bulunan = BloklardaBaslikAra(yanit, baslik);
                if (!string.IsNullOrEmpty(bulunan))
                {
                    CacheYaz(sayfaId, bulunan);
                    return bulunan;
                }

                bool devam = yanit != null && yanit.Value<bool?>("has_more") == true;
                imlec = yanit == null ? null : (string)yanit["next_cursor"];

                if (!devam || string.IsNullOrEmpty(imlec))
                {
                    break;
                }
            }

            // GEREKCE: Kullanici Notion'da hedef blogu silmis olabilir.
            // Entegrasyon bu yuzden bozulmamali; baslik yeniden olusturulur.
            string yeniId = await BaslikOlusturAsync(sayfaId, baslik).ConfigureAwait(false);
            CacheYaz(sayfaId, yeniId);
            return yeniId;
        }

        /// <summary>
        /// Bir children yanitindaki bloklar icinde hedef basligi arar.
        /// Bulunursa blok ID'sini, bulunamazsa null doner.
        /// </summary>
        private static string BloklardaBaslikAra(JObject yanit, string baslik)
        {
            if (yanit == null || string.IsNullOrEmpty(baslik))
            {
                return null;
            }

            JArray bloklar = yanit["results"] as JArray;
            if (bloklar == null)
            {
                return null;
            }

            foreach (JToken blokToken in bloklar)
            {
                JObject blok = blokToken as JObject;
                if (blok == null)
                {
                    continue;
                }

                string tip = (string)blok["type"];
                if (!BaslikTipiMi(tip))
                {
                    continue;
                }

                string metin = ZenginMetinBirlestir(blok[tip] as JObject);

                // Karsilastirma: trim + buyuk/kucuk harf duyarsiz (ordinal).
                if (string.Equals(metin.Trim(), baslik, StringComparison.OrdinalIgnoreCase))
                {
                    string id = (string)blok["id"];
                    if (!string.IsNullOrEmpty(id))
                    {
                        return id;
                    }
                }
            }

            return null;
        }

        private static bool BaslikTipiMi(string tip)
        {
            if (string.IsNullOrEmpty(tip))
            {
                return false;
            }

            for (int i = 0; i < BaslikTipleri.Length; i++)
            {
                if (string.Equals(tip, BaslikTipleri[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Bir blok govdesindeki rich_text dizisinin plain_text degerlerini birlestirir.
        /// </summary>
        private static string ZenginMetinBirlestir(JObject blokGovdesi)
        {
            if (blokGovdesi == null)
            {
                return string.Empty;
            }

            JArray zengin = blokGovdesi["rich_text"] as JArray;
            if (zengin == null)
            {
                return string.Empty;
            }

            var sb = new StringBuilder();

            foreach (JToken parca in zengin)
            {
                string metin = (string)parca["plain_text"];
                if (!string.IsNullOrEmpty(metin))
                {
                    sb.Append(metin);
                }
            }

            return sb.ToString();
        }

        /// <summary>
        /// Sayfanin SONUNA hedef basligi (heading_2) ekler ve olusan blogun
        /// ID'sini doner. PATCH children varsayilan olarak sona ekler.
        /// </summary>
        private static async Task<string> BaslikOlusturAsync(string sayfaId, string baslik)
        {
            var govde = new
            {
                children = new object[]
                {
                    new
                    {
                        @object = "block",
                        type = "heading_2",
                        heading_2 = new
                        {
                            rich_text = new object[]
                            {
                                new { type = "text", text = new { content = baslik } }
                            }
                        }
                    }
                }
            };

            JObject yanit = await IstekAsync(new HttpMethod("PATCH"),
                TabanUrl + "/blocks/" + Uri.EscapeDataString(sayfaId) + "/children",
                JsonConvert.SerializeObject(govde)).ConfigureAwait(false);

            JArray sonuclar = yanit == null ? null : yanit["results"] as JArray;

            if (sonuclar == null || sonuclar.Count == 0)
            {
                throw new NotionHata(NotionSonuc.HataApi,
                    "Hedef baslik olusturuldu ancak Notion blok kimligi dondurmedi.");
            }

            string id = (string)sonuclar[0]["id"];

            if (string.IsNullOrEmpty(id))
            {
                throw new NotionHata(NotionSonuc.HataApi,
                    "Hedef baslik olusturuldu ancak Notion blok kimligi dondurmedi.");
            }

            return id;
        }

        // ==================== Cache ====================

        private static string CachedenOku(string sayfaId)
        {
            lock (_cacheKilit)
            {
                if (string.IsNullOrEmpty(_cacheBlokId))
                {
                    return null;
                }

                if (!string.Equals(_cacheSayfaId, sayfaId, StringComparison.Ordinal))
                {
                    return null;
                }

                if (DateTime.UtcNow - _cacheZamaniUtc > CacheOmru)
                {
                    return null;
                }

                return _cacheBlokId;
            }
        }

        private static void CacheYaz(string sayfaId, string blokId)
        {
            lock (_cacheKilit)
            {
                _cacheSayfaId = sayfaId;
                _cacheBlokId = blokId;
                _cacheZamaniUtc = DateTime.UtcNow;
            }
        }

        // ==================== HTTP katmani ====================

        /// <summary>
        /// Notion'a istek gonderir ve JSON yanitini doner.
        /// Basarisiz her durum <see cref="NotionHata"/> olarak firlatilir.
        /// </summary>
        private static async Task<JObject> IstekAsync(HttpMethod yontem, string url, string jsonGovde)
        {
            HttpDeneme son = null;

            for (int deneme = 0; deneme <= BeklemeMs.Length; deneme++)
            {
                if (deneme > 0)
                {
                    await Task.Delay(BeklemeMs[deneme - 1]).ConfigureAwait(false);
                }

                son = await TekDenemeAsync(yontem, url, jsonGovde).ConfigureAwait(false);

                if (!TekrarDenenirMi(son))
                {
                    break;
                }
            }

            if (son == null)
            {
                throw new NotionHata(NotionSonuc.HataApi, "Notion'a istek gonderilemedi.");
            }

            if (!son.YanitAlindi)
            {
                throw new NotionHata(NotionSonuc.HataAg, son.TasimaHataMesaji);
            }

            if (!son.Basarili)
            {
                throw DurumKodunuHatayaCevir(son.DurumKodu);
            }

            try
            {
                return string.IsNullOrWhiteSpace(son.Govde)
                    ? new JObject()
                    : JObject.Parse(son.Govde);
            }
            catch (JsonException)
            {
                throw new NotionHata(NotionSonuc.HataApi, "Notion yaniti okunamadi (gecersiz JSON).");
            }
        }

        private static async Task<HttpDeneme> TekDenemeAsync(HttpMethod yontem, string url, string jsonGovde)
        {
            try
            {
                using (var istek = new HttpRequestMessage(yontem, url))
                {
                    // GEREKCE: token her istekte header'a konur, HttpClient'in
                    // DefaultRequestHeaders'ina yazilmaz; boylece ayar degisirse
                    // eski token process omru boyunca takili kalmaz.
                    istek.Headers.Authorization =
                        new AuthenticationHeaderValue("Bearer", YedaAyar.NotionToken);
                    istek.Headers.Add("Notion-Version", NotionSurumu);

                    if (jsonGovde != null)
                    {
                        istek.Content = new StringContent(jsonGovde, Encoding.UTF8, "application/json");
                    }

                    using (HttpResponseMessage yanit = await _istemci.SendAsync(istek).ConfigureAwait(false))
                    {
                        string govde = string.Empty;

                        if (yanit.Content != null)
                        {
                            govde = await yanit.Content.ReadAsStringAsync().ConfigureAwait(false);
                        }

                        return new HttpDeneme
                        {
                            YanitAlindi = true,
                            Basarili = yanit.IsSuccessStatusCode,
                            DurumKodu = (int)yanit.StatusCode,
                            Govde = govde
                        };
                    }
                }
            }
            catch (TaskCanceledException)
            {
                // Disaridan iptal token'i verilmiyor; bu her zaman Timeout demektir.
                return new HttpDeneme
                {
                    TasimaHataMesaji = "Notion istegi " + ZamanAsimiSaniye + " saniyede tamamlanmadi."
                };
            }
            catch (HttpRequestException)
            {
                // DIKKAT: istisna mesaji istek detayi tasiyabilir; kullaniciya
                // token sizdirma riski olmayan sabit metin verilir.
                return new HttpDeneme
                {
                    TasimaHataMesaji = "Notion'a baglanilamadi (ag hatasi)."
                };
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("[YEDA][NOTION] Istek hatasi: " + ex.GetType().Name);
                return new HttpDeneme
                {
                    TasimaHataMesaji = "Notion istegi tamamlanamadi."
                };
            }
        }

        /// <summary>
        /// Yeniden deneme kurali: SADECE 429 ve 5xx, en fazla 2 kez (2sn, 5sn).
        /// 400/401/403/404 kalici hatalardir. Ag hatasi ve zaman asimi da
        /// tekrarlanmaz: 20 sn x 3 deneme kullaniciyi ekranda bekletir.
        /// </summary>
        private static bool TekrarDenenirMi(HttpDeneme deneme)
        {
            if (deneme == null || !deneme.YanitAlindi || deneme.Basarili)
            {
                return false;
            }

            for (int i = 0; i < TekrarDenenebilirKodlar.Length; i++)
            {
                if (deneme.DurumKodu == TekrarDenenebilirKodlar[i])
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// HTTP durum kodunu kullaniciya gosterilebilir bir hataya cevirir.
        /// DIKKAT: ham yanit govdesi ve token buraya ASLA girmez.
        /// </summary>
        private static NotionHata DurumKodunuHatayaCevir(int durumKodu)
        {
            switch (durumKodu)
            {
                case 400:
                    return new NotionHata(NotionSonuc.HataApi, "Blok formati reddedildi.");
                case 401:
                    return new NotionHata(NotionSonuc.HataYetki, "Notion token'i gecersiz.");
                case 403:
                    return new NotionHata(NotionSonuc.HataYetki,
                        "Integration bu sayfaya bagli degil. Notion'da sayfa > ... > Connections'tan ekle.");
                case 404:
                    return new NotionHata(NotionSonuc.HataBulunamadi,
                        "Sayfa ID bulunamadi veya erisim yok.");
                case 429:
                    return new NotionHata(NotionSonuc.HataApi,
                        "Notion istek limiti. Biraz sonra tekrar dene.");
                default:
                    return new NotionHata(NotionSonuc.HataApi,
                        "Notion beklenmeyen bir yanit dondurdu (HTTP " + durumKodu + ").");
            }
        }

        // ==================== Yardimci tipler ====================

        /// <summary>Tek bir HTTP denemesinin ham sonucu.</summary>
        private sealed class HttpDeneme
        {
            /// <summary>Sunucudan bir HTTP yaniti alindi mi? false ise tasima hatasi vardir.</summary>
            public bool YanitAlindi { get; set; }

            /// <summary>2xx mi?</summary>
            public bool Basarili { get; set; }

            /// <summary>HTTP durum kodu. Yanit alinamadiysa 0.</summary>
            public int DurumKodu { get; set; }

            /// <summary>Ham yanit govdesi. Kullaniciya OLDUGU GIBI gosterilmez.</summary>
            public string Govde { get; set; }

            /// <summary>Tasima katmani hatasinin guvenli mesaji (token icermez).</summary>
            public string TasimaHataMesaji { get; set; }
        }

        /// <summary>
        /// Sinif ICINDE hata tasimak icin kullanilan ozel istisna.
        /// GEREKCE: <see cref="HedefBlokBulAsync"/> imzasi string doner; hata
        /// bilgisini thread-safe tasimanin en temiz yolu budur.
        /// Bu tip private'dir, sinif disina ASLA cikmaz.
        /// </summary>
        private sealed class NotionHata : Exception
        {
            public NotionHata(string hataTipi, string aciklama)
                : base(aciklama)
            {
                HataTipi = hataTipi;
                Aciklama = aciklama;
            }

            /// <summary>NotionSonuc.Hata* sabitlerinden biri.</summary>
            public string HataTipi { get; private set; }

            /// <summary>Kullaniciya gosterilebilir aciklama.</summary>
            public string Aciklama { get; private set; }
        }

        // ==================== Ortak yardimcilar ====================

        private static NotionSonuc Hata(NotionSonuc sonuc, Stopwatch kronometre,
            string hataTipi, string mesaj)
        {
            kronometre.Stop();
            sonuc.Basarili = false;
            sonuc.HataTipi = hataTipi;
            sonuc.HataMesaji = mesaj;
            sonuc.SureMs = kronometre.ElapsedMilliseconds;

            // Sayfa/blok bulunamadiysa cache'te bayat bir kayit kalmasin.
            if (string.Equals(hataTipi, NotionSonuc.HataBulunamadi, StringComparison.Ordinal))
            {
                CacheTemizle();
            }

            return sonuc;
        }
    }
}
