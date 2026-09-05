using System;
using System.Collections.Generic;

namespace OBSbbs.Yeda.Core
{
    /// <summary>
    /// Controller adindan egitim setindeki faz/bolum numaralarina STATIK esleme.
    ///
    /// DIKKAT: Bu harita ELLE BAKIMLIDIR ve bilincli olarak oyledir.
    /// Otomatik cikarim (isim benzerligi, reflection, konvansiyon tahmini)
    /// YAPILMAZ. Yeni bir controller eklendiginde buraya bir satir eklenir,
    /// o kadar. GEREKCE: yanlis tahmin edilmis bir faz esdegeri, hic esleme
    /// olmamasindan daha zararlidir; RAG sonuclarini sessizce kirletir.
    ///
    /// Tamamen RAM tabanlidir, hicbir metodu exception firlatmaz ve
    /// ASLA null dondurmez (bulunamayan durumda bos dizi doner).
    /// </summary>
    public static class FazHaritasi
    {
        private static readonly string[] Bos = new string[0];

        /// <summary>
        /// Controller adi (kucuk harf) -> ilgili egitim seti bolum numaralari.
        /// Kaynak: Staj_Egitim_Seti.md ve Staj_proje_progress.md basliklari.
        /// </summary>
        private static readonly Dictionary<string, string[]> _bolumler =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                { "hesap",         new[] { "3.1", "3.2", "3.3", "3.4" } },
                { "admin",         new[] { "4.1" } },
                { "adminfakulte",  new[] { "4.2" } },
                { "adminbolum",    new[] { "4.2" } },
                { "admindonem",    new[] { "4.3" } },
                { "adminogretmen", new[] { "4.4" } },
                { "adminogrenci",  new[] { "4.5" } },
                { "adminders",     new[] { "4.6" } },
                { "ogrenci",       new[] { "5.1" } },
                { "ogrencilers",   new[] { "5.3", "5.4" } },
                { "ogrencider",    new[] { "5.3", "5.4" } },
                { "ogrenciders",   new[] { "5.2", "5.3", "5.4" } },
                { "ogretmen",      new[] { "6.1", "6.2", "6.3" } },
                { "danisman",      new[] { "6.1", "6.2" } },
                { "onay",          new[] { "6.3" } },
                { "notgiris",      new[] { "6.1", "6.3" } },
                { "adminnot",      new[] { "6.3", "8.3" } },
                { "hata",          new[] { "2.4", "8.2" } },
                { "home",          new[] { "2.3" } },
                { "adminlog",      new[] { "8.3" } },
                { "devsandbox",    new[] { "8.4" } },
                { "yora",          new[] { "0.4" } }
            };

        /// <summary>
        /// "controller|action" (kucuk harf) -> arama sorgusunu zenginlestiren
        /// alan terimleri. Kullanicinin sorusu genelde baglamsizdir; asil ipucu
        /// son istegin hangi ekranda yapildigidir.
        /// </summary>
        private static readonly Dictionary<string, string[]> _anahtarKelimeler =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                // --- Hesap / oturum ---
                { "hesap|giris",                  new[] { "giriş ekranı", "oturum açma", "kimlik doğrulama", "parola" } },
                { "hesap|cikis",                  new[] { "çıkış", "oturum kapatma", "session temizleme" } },
                { "hesap|rolegoreyonlendir",      new[] { "yetkilendirme duvarı", "rol yönlendirme" } },

                // --- Admin ---
                { "admin|index",                  new[] { "admin dashboard", "yönetim paneli" } },

                { "adminbolum|index",             new[] { "bölüm tanımlamaları", "liste ekranı" } },
                { "adminbolum|ekle",              new[] { "bölüm tanımlamaları", "kayıt ekleme", "doğrulama" } },
                { "adminbolum|duzenle",           new[] { "bölüm tanımlamaları", "kayıt güncelleme" } },
                { "adminbolum|durum",             new[] { "bölüm tanımlamaları", "pasife alma", "silme politikası" } },

                { "admindonem|index",             new[] { "dönem tanımlamaları", "liste ekranı" } },
                { "admindonem|ekle",              new[] { "dönem tanımlamaları", "kayıt ekleme" } },
                { "admindonem|duzenle",           new[] { "dönem tanımlamaları", "kayıt güncelleme" } },
                { "admindonem|aktifyap",          new[] { "dönem tanımlamaları", "aktif dönem", "ders seçim penceresi" } },
                { "admindonem|kapat",             new[] { "dönem tanımlamaları", "dönem kapatma" } },
                { "admindonem|manuelsecimdurumu", new[] { "dönem tanımlamaları", "ders seçim penceresi" } },
                { "admindonem|pasiflestir",       new[] { "dönem tanımlamaları", "pasife alma" } },

                { "adminogretmen|index",          new[] { "öğretmen tanımlamaları", "liste ekranı" } },
                { "adminogretmen|ekle",           new[] { "öğretmen tanımlamaları", "kayıt ekleme" } },
                { "adminogretmen|duzenle",        new[] { "öğretmen tanımlamaları", "kayıt güncelleme" } },
                { "adminogretmen|detay",          new[] { "öğretmen tanımlamaları", "detay ekranı" } },

                { "adminogrenci|index",           new[] { "öğrenci tanımlamaları", "liste ekranı" } },
                { "adminogrenci|ekle",            new[] { "öğrenci tanımlamaları", "kayıt ekleme", "danışman ataması" } },
                { "adminogrenci|duzenle",         new[] { "öğrenci tanımlamaları", "kayıt güncelleme" } },
                { "adminogrenci|detay",           new[] { "öğrenci tanımlamaları", "detay ekranı" } },
                { "adminogrenci|onaypaneli",      new[] { "öğrenci tanımlamaları", "onay paneli", "alttan ders" } },
                { "adminogrenci|akademik",        new[] { "transkript", "akademik durum", "GNO", "harf notu", "alttan ders", "tekrar", "başarısız ders", "koşullu geçme" } },

                { "adminders|index",              new[] { "ders tanımlamaları", "liste ekranı" } },
                { "adminders|ekle",               new[] { "ders tanımlamaları", "kredi", "kontenjan", "ders saatleri" } },
                { "adminders|duzenle",            new[] { "ders tanımlamaları", "kredi", "kontenjan" } },
                { "adminders|pasiflestir",        new[] { "ders tanımlamaları", "pasife alma", "silme politikası" } },
                { "adminders|aktiflestir",        new[] { "ders tanımlamaları", "aktife alma" } },

                // --- Ogrenci ---
                { "ogrenci|index",                new[] { "öğrenci dashboard", "kredi özeti" } },
                { "ogrenci|notlarim",             new[] { "not görüntüleme", "transkript", "GNO", "harf notu", "ortalama", "alttan ders", "tekrar", "başarısız ders", "koşullu geçme" } },
                { "ogrenci|dersdetay",            new[] { "not görüntüleme", "sınav puanı", "ham başarı notu" } },
                { "ogrenci|transkript",           new[] { "transkript", "GNO", "akademik geçmiş", "harf notu" } },
                { "ogrenci|mezuniyet",            new[] { "mezuniyet", "mezuniyet denetimi", "AKTS", "kriter", "zorunlu ders", "GNO", "alttan ders" } },
                { "ogrenci|program",              new[] { "haftalık ders programı", "ders programı", "ders saatleri", "haftalık plan", "derslik", "çakışma" } },

                { "ogrenciders|sec",              new[] { "ders seçimi", "kredi limiti", "çakışma kontrolü", "iş kuralları", "alttan ders", "tekrar", "başarısız ders", "koşullu geçme" } },
                { "ogrenciders|dersec",           new[] { "ders seçimi", "kredi limiti", "çakışma kontrolü", "iş kuralları", "alttan ders", "tekrar", "başarısız ders", "koşullu geçme" } },
                { "ogrenciders|toplusec",         new[] { "toplu ders seçimi", "kredi limiti", "çakışma kontrolü", "iş kuralları" } },
                { "ogrenciders|secilenler",       new[] { "seçilen dersler", "ders bırakma", "kredi limiti", "alttan ders", "tekrar" } },
                { "ogrenciders|birak",            new[] { "ders bırakma", "kredi limiti", "iş kuralları" } },

                // --- Ogretmen / danisman ---
                { "ogretmen|index",               new[] { "danışman dashboard", "öğrenci listesi" } },
                { "ogretmen|danisanlarim",        new[] { "danışan listesi", "danışmanlık" } },
                { "ogretmen|onaypaneli",          new[] { "onay paneli", "ders onayı", "red gerekçesi", "alttan ders" } },
                { "ogretmen|ogrenciakademik",     new[] { "transkript", "akademik durum", "GNO", "danışan", "alttan ders", "tekrar", "başarısız ders", "koşullu geçme" } },

                { "notgiris|derslerim",           new[] { "not girişi", "sınav puanı", "vize", "final", "değerlendirme", "ders listesi" } },
                { "notgiris|program",             new[] { "ders programı", "haftalık program", "haftalık ders programı", "derslik", "saat", "ders saatleri", "çakışma", "öğrenci sayısı" } },
                { "notgiris|index",               new[] { "not girişi", "sınav puanı", "vize", "final", "değerlendirme" } },
                { "notgiris|kaydet",              new[] { "not girişi", "sınav puanı", "not kaydetme" } },

                // --- Altyapi ---
                { "adminlog|index",               new[] { "sistem kayıtları", "denetim logu", "işlem geçmişi", "audit trail", "log görüntüleme" } },
                { "adminlog|detay",               new[] { "denetim logu", "eski değer yeni değer", "değişiklik detayı" } },
                { "home|index",                   new[] { "arayüz altyapısı", "layout" } },
                { "hata|sayfabulunamadi",         new[] { "hata sayfaları", "routing", "404" } },
                { "hata|sunucuhatasi",            new[] { "hata sayfaları", "loglama stratejisi", "500" } },
                { "hata|yetkisizerisim",          new[] { "yetkilendirme duvarı", "hata sayfaları" } },
                { "devsandbox|index",             new[] { "geliştirici sandbox", "test ekranı" } }
            };

        /// <summary>
        /// Action bilinmediginde veya eslesmediginde kullanilan controller duzeyi
        /// terimler. Bu ara katman da ELLE bakimlidir.
        /// </summary>
        private static readonly Dictionary<string, string[]> _controllerKelimeleri =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                { "hesap",         new[] { "giriş ekranı", "oturum", "yetkilendirme" } },
                { "admin",         new[] { "admin dashboard", "yönetim paneli" } },
                { "adminbolum",    new[] { "bölüm tanımlamaları" } },
                { "admindonem",    new[] { "dönem tanımlamaları" } },
                { "adminogretmen", new[] { "öğretmen tanımlamaları" } },
                { "adminogrenci",  new[] { "öğrenci tanımlamaları" } },
                { "adminders",     new[] { "ders tanımlamaları" } },
                { "ogrenci",       new[] { "öğrenci dashboard" } },
                { "ogrencilers",   new[] { "ders seçimi", "seçilen dersler" } },
                { "ogrencider",    new[] { "ders seçimi", "seçilen dersler" } },
                { "ogrenciders",   new[] { "ders seçimi", "iş kuralları", "seçilen dersler" } },
                { "ogretmen",      new[] { "danışman dashboard", "onay paneli" } },
                { "danisman",      new[] { "danışman dashboard", "danışan listesi" } },
                { "onay",          new[] { "onay paneli", "ders onayı" } },
                { "hata",          new[] { "hata sayfaları", "loglama stratejisi" } },
                { "home",          new[] { "arayüz altyapısı" } },
                { "adminlog",      new[] { "sistem kayıtları", "denetim logu", "işlem geçmişi", "audit" } },
                { "devsandbox",    new[] { "geliştirici sandbox" } }
            };

        /// <summary>
        /// Controller'in ilgili oldugu egitim seti bolum numaralarini dondurur.
        /// Bulunamazsa BOS DIZI doner; asla null donmez.
        /// </summary>
        public static string[] BolumleriGetir(string controllerAdi)
        {
            try
            {
                string anahtar = Anahtar(controllerAdi);
                if (anahtar.Length == 0)
                {
                    return Bos;
                }

                string[] bulunan;
                if (!_bolumler.TryGetValue(anahtar, out bulunan) || bulunan == null)
                {
                    return Bos;
                }

                // Kopya dondurulur: cagiran taraf ic haritayi degistiremesin.
                return (string[])bulunan.Clone();
            }
            catch (Exception)
            {
                return Bos;
            }
        }

        /// <summary>
        /// Arama sorgusunu zenginlestirecek alan terimlerini uretir.
        /// Sirasiyla: controller|action eslesmesi -> controller duzeyi eslesme ->
        /// son care olarak controller adinin kendisi.
        /// Controller adi yoksa BOS DIZI doner; asla null donmez.
        /// </summary>
        public static string[] AnahtarKelimeler(string controllerAdi, string actionAdi)
        {
            try
            {
                string c = Anahtar(controllerAdi);
                if (c.Length == 0)
                {
                    return Bos;
                }

                string a = Anahtar(actionAdi);
                string[] bulunan;

                if (a.Length > 0 &&
                    _anahtarKelimeler.TryGetValue(c + "|" + a, out bulunan) &&
                    bulunan != null)
                {
                    return (string[])bulunan.Clone();
                }

                if (_controllerKelimeleri.TryGetValue(c, out bulunan) && bulunan != null)
                {
                    return (string[])bulunan.Clone();
                }

                return new[] { controllerAdi.Trim() };
            }
            catch (Exception)
            {
                return Bos;
            }
        }

        /// <summary>
        /// Ad normalizasyonu: bosluklari kirpar, "Controller" sonekini duserir,
        /// kucuk harfe cevirir. (Telemetri Controller adini soneksiz yazar;
        /// sonek temizligi savunma amaclidir.)
        /// </summary>
        private static string Anahtar(string ad)
        {
            if (string.IsNullOrWhiteSpace(ad))
            {
                return string.Empty;
            }

            string temiz = ad.Trim();

            if (temiz.Length > "Controller".Length &&
                temiz.EndsWith("Controller", StringComparison.OrdinalIgnoreCase))
            {
                temiz = temiz.Substring(0, temiz.Length - "Controller".Length);
            }

            return temiz.ToLowerInvariant();
        }
    }
}
