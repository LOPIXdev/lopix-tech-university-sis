# Staj proje progress

---

# ✎﹏﹏﹏﹏ CORE﹏﹏﹏✎・・・・・・・・・・

# FAZ 0 Analiz, Ortam ve Altyapı Kurulumu

- Her ekranın bir kodu olacak şimdilik ezberleme karşına çıkarsa kullan işte tablo:

| Ekran Kodu | Ekran | Doküman md. | Controller | Ana Action’lar | Rol |
| --- | --- | --- | --- | --- | --- |
| E-01 | Giriş | 1–4 | Hesap | Giris (GET/POST), Cikis | Herkes |
| E-02 | Öğrenci Dashboard | 5–6 | Ogrenci | Index | Öğrenci |
| E-03 | Ders Seçimi | 7–11 | OgrenciDers | Sec (GET), DersSec (POST/JSON), TopluSec | Öğrenci |
| E-04 | Seçilen Dersler | 12–13 | OgrenciDers | Secilenler, SecimBirak (POST) | Öğrenci |
| E-05 | Danışman Paneli / Dersimi Seçenler | 14–15 | Danisman | Index, DersimiSecenler | Öğretmen |
| E-06 | Danışan Listesi | 16 | Danisman | Danisanlarim | Öğretmen |
| E-07 | Onay Paneli | 17–19 | Onay | Panel, Onayla (POST/JSON), Reddet (POST/JSON) | Öğretmen, Admin |
| E-08 | Admin Dashboard | 20–21 | Admin | Index, BekleyenOnaylar | Admin |
| E-09 | Öğrenci Tanımlama | 22–23 | AdminOgrenci | Index, Ekle, Duzenle, Durum, Detay | Admin |
| E-10 | Öğretmen Tanımlama | 24–25 | AdminOgretmen | Index, Ekle, Duzenle, Durum | Admin |
| E-11 | Ders Tanımlama | 26–27 | AdminDers | Index, Ekle, Duzenle, Durum, Saatler | Admin |
| E-12 | Dönem Tanımlama | 28–29 | AdminDonem | Index, Ekle, Duzenle, Aktiflestir, SecimAcKapat | Admin |
| E-13 | Bölüm Tanımlama | 30 | AdminBolum | Index, Ekle, Duzenle, Durum | Admin |
| E-14 | Hata Sayfaları | — | Hata | SayfaBulunamadi, SunucuHatasi, YetkisizErisim | Herkes |
| E-15 | Sistem Kayıtları *(COULD)* | — | AdminLog | Index | Admin |

**Not: Toplam:** 14 zorunlu ekran grubu, ~45 action. Bu, 17 günde yapılabilir bir hacimdir — **ancak sadece Faz 4’teki ortak CRUD şablonuna sadık kalırsan.** Her modülü sıfırdan tasarlarsan yetişmez.

- Senaryo notları
    - 0.1.2.1 Reddedilen bir ders öğrenci tarafından **tekrar seçilebilir mi?** → **Karar: Evet.** Reddedilen kayıt pasife alınır, yeni kayıt açılır. (Bu, unique index tasarımını etkiler → bkz. 5.9)
    - 0.1.2.2 Öğrenci **onaylanmış** bir dersi silebilir mi? → **Karar: Hayır.** Sadece “Bekliyor” durumundaki seçim silinebilir.
    - 0.1.2.3 Öğrenci sadece **kendi bölümünün** derslerini mi görür? → **Karar: Evet** (doküman gereği). Ancak “Ortak/Servis Ders” için `Dersler.OrtakMi` bayrağı ekle; ileride genişletilebilir.
    - 0.1.2.4 Kredi limiti 30, **hangi durumdaki dersler sayılır?** → **Karar: Bekliyor + Onaylandı.** Reddedilen sayılmaz. GNO kredi limiti proje bitiminde vakit kalırsa genişletilme notu olarak eklendi.
    - 0.1.2.5 Danışman **reddettiği** dersi sonradan onaylayabilir mi? → **Karar: Evet**, ancak red nedeni loglanır ve geçmiş `IslemLoglari`’nda kalır.
    - 0.1.2.6 Aynı anda kaç dönem “aktif” olabilir? → **Karar: Yalnızca 1.** Yeni dönem aktifleştirilirken diğerleri otomatik pasife alınır (transaction ile).
- **Kapsam Dışı (WON'T HAVE) Karar Listesi:**
• Transkript / Not Girişi / GNO Hesabı  
• E-posta (SMTP) Bildirimleri  
• Ön Koşullu Ders Yapısı  
• Çoklu Dil Desteği  
*Gerekçe:* 17 günlük geliştirme süresinde sistem güvenliği, saat çakışması algoritması ve eşzamanlılık (concurrency) çözümlerine odaklanmak amacıyla bu özellikler kapsam dışı bırakılmıştır.
- **0.3 B Planı — Çevrimdışı (Local) Versiyon Kontrolü:**
    - Şirket ağı kısıtlamaları nedeniyle versiyonlama **Local Git Repo** üzerinden yürütülecektir.
    - Günlük commit disiplini yerelde sürdürülecek, faz bitimlerinde `.sql` ve kod yedekleri kişisel ortama güvenli şekilde aktarılacaktır.
    - Yerel repo (depo) oluşturuldu:
        
        ![image.png](image.png)
        
    - Yerel Faz 0 reposu oluşturuldu bundan sonra her faz bitiminde yerel repo güncellenecek.

# FAZ 1 — Veritabanı Tasarımı ve Modelleme

## 1.1 Kavramsal Tasarım

- 1.1.1 Varlıklar listelenir: Kullanıcı, Rol, Öğrenci, Öğretmen, Bölüm, Dönem, Ders, DersSaati, DersSeçimi, SeçimDurumu, Log, İşlemLogu. Varlık sayısı proje için fazlasıyla yeterli.
- 1.1.2 İlişkiler ve kardinaliteler çıkarıldı:
    - Bölüm (1) — (N) Öğrenci
    - Bölüm (1) — (N) Ders
    - Öğretmen (1) — (N) Öğrenci *(danışmanlık ilişkisi)*
    - Öğretmen (1) — (N) Ders *(dersi veren)*
    - Dönem (1) — (N) Ders
    - Ders (1) — (N) DersSaati
    - Öğrenci (N) — (N) Ders → **DersSecimleri** ara tablosu ile çözülür (ek alanlar taşıdığı için basit junction değil, tam varlıktır)
    - Kullanıcı (1) — (0..1) Öğrenci **veya** (0..1) Öğretmen

## 1.2 Fiziksel Tasarım (SSMS’te Tablo Oluşturma)

- `DersSecimDB` SSMS üzerinden database oluşturuldu
- Tüm tablolar kurallara uygun planlandığı gibi eksiksiz oluşturuldu. Örnek tablo:

![image.png](image%201.png)

---

*1.3+ HandBook from OPUS 5 MAX:*

[FAZ 1_3 Kisitlar Indeksler Butunluk ElKitabi.md](FAZ_1_3_Kisitlar_Indeksler_Butunluk_ElKitabi.md)

## 1.3 Kısıtlar, İndeksler ve Bütünlük

- Önce ciddi araştırmalar yapılıp eğitim notları çıkartıldı detaylı hem kavramlar hem manuel uygulama hem de kodlama kısmı parça parça, sonrasında manuel ve elle birkaç tanesi uygulandı geriye kalanları ai üzerinden hızlandırmak işlemi tamamlandı.
    - *AI FULL CODE:*
        
        ```sql
        USE DersSecimDB;
        GO
        
        -- ==========================================
        -- 1.3.2 FOREIGN KEY İLİŞKİLERİ (NO ACTION)
        -- ==========================================
        ALTER TABLE dbo.Kullanicilar ADD CONSTRAINT FK_Kullanicilar_Roller FOREIGN KEY (RolID) REFERENCES dbo.Roller (RolID) ON DELETE NO ACTION;
        ALTER TABLE dbo.Ogretmenler ADD CONSTRAINT FK_Ogretmenler_Kullanicilar FOREIGN KEY (KullaniciID) REFERENCES dbo.Kullanicilar (KullaniciID) ON DELETE NO ACTION;
        ALTER TABLE dbo.Ogretmenler ADD CONSTRAINT FK_Ogretmenler_Bolumler FOREIGN KEY (BolumID) REFERENCES dbo.Bolumler (BolumID) ON DELETE NO ACTION;
        ALTER TABLE dbo.Ogrenciler ADD CONSTRAINT FK_Ogrenciler_Kullanicilar FOREIGN KEY (KullaniciID) REFERENCES dbo.Kullanicilar (KullaniciID) ON DELETE NO ACTION;
        ALTER TABLE dbo.Ogrenciler ADD CONSTRAINT FK_Ogrenciler_Bolumler FOREIGN KEY (BolumID) REFERENCES dbo.Bolumler (BolumID) ON DELETE NO ACTION;
        ALTER TABLE dbo.Ogrenciler ADD CONSTRAINT FK_Ogrenciler_Ogretmenler_Danisman FOREIGN KEY (DanismanID) REFERENCES dbo.Ogretmenler (OgretmenID) ON DELETE NO ACTION;
        ALTER TABLE dbo.Dersler ADD CONSTRAINT FK_Dersler_Ogretmenler FOREIGN KEY (OgretmenID) REFERENCES dbo.Ogretmenler (OgretmenID) ON DELETE NO ACTION;
        ALTER TABLE dbo.Dersler ADD CONSTRAINT FK_Dersler_Bolumler FOREIGN KEY (BolumID) REFERENCES dbo.Bolumler (BolumID) ON DELETE NO ACTION;
        ALTER TABLE dbo.Dersler ADD CONSTRAINT FK_Dersler_Donemler FOREIGN KEY (DonemID) REFERENCES dbo.Donemler (DonemID) ON DELETE NO ACTION;
        ALTER TABLE dbo.DersSaatleri ADD CONSTRAINT FK_DersSaatleri_Dersler FOREIGN KEY (DersID) REFERENCES dbo.Dersler (DersID) ON DELETE NO ACTION;
        ALTER TABLE dbo.DersSecimleri ADD CONSTRAINT FK_DersSecimleri_Ogrenciler FOREIGN KEY (OgrenciID) REFERENCES dbo.Ogrenciler (OgrenciID) ON DELETE NO ACTION;
        ALTER TABLE dbo.DersSecimleri ADD CONSTRAINT FK_DersSecimleri_Dersler FOREIGN KEY (DersID) REFERENCES dbo.Dersler (DersID) ON DELETE NO ACTION;
        ALTER TABLE dbo.DersSecimleri ADD CONSTRAINT FK_DersSecimleri_Donemler FOREIGN KEY (DonemID) REFERENCES dbo.Donemler (DonemID) ON DELETE NO ACTION;
        ALTER TABLE dbo.DersSecimleri ADD CONSTRAINT FK_DersSecimleri_SecimDurumlari FOREIGN KEY (DurumID) REFERENCES dbo.SecimDurumlari (DurumID) ON DELETE NO ACTION;
        
        -- ==========================================
        -- 1.3.3 UNIQUE KISITLAR & FİLTRELİ İNDEKS
        -- ==========================================
        ALTER TABLE dbo.Kullanicilar ADD CONSTRAINT UQ_Kullanicilar_Eposta UNIQUE (Eposta);
        ALTER TABLE dbo.Ogrenciler ADD CONSTRAINT UQ_Ogrenciler_OgrenciNo UNIQUE (OgrenciNo);
        ALTER TABLE dbo.Ogrenciler ADD CONSTRAINT UQ_Ogrenciler_KullaniciID UNIQUE (KullaniciID);
        ALTER TABLE dbo.Ogretmenler ADD CONSTRAINT UQ_Ogretmenler_KullaniciID UNIQUE (KullaniciID);
        ALTER TABLE dbo.Dersler ADD CONSTRAINT UQ_Dersler_DersKodu_DonemID UNIQUE (DersKodu, DonemID);
        
        -- Projenin kalbi: Aktifken aynı dersi iki kez seçmeyi engeller, bırakınca tekrar seçtirir.
        CREATE UNIQUE NONCLUSTERED INDEX UX_DersSecimleri_Ogrenci_Ders_Donem_Aktif 
        ON dbo.DersSecimleri (OgrenciID, DersID, DonemID) WHERE AktifMi = 1;
        
        -- ==========================================
        -- 1.3.4 CHECK KISITLARI (Veri Mantığı)
        -- ==========================================
        ALTER TABLE dbo.Dersler ADD CONSTRAINT CK_Dersler_Kredi CHECK (Kredi >= 1 AND Kredi <= 15);
        ALTER TABLE dbo.Dersler ADD CONSTRAINT CK_Dersler_Kontenjan CHECK (Kontenjan > 0);
        ALTER TABLE dbo.Dersler ADD CONSTRAINT CK_Dersler_DoluKontenjan CHECK (DoluKontenjan >= 0 AND DoluKontenjan <= Kontenjan);
        ALTER TABLE dbo.DersSaatleri ADD CONSTRAINT CK_DersSaatleri_SaatSirasi CHECK (BitisSaati > BaslangicSaati);
        ALTER TABLE dbo.Donemler ADD CONSTRAINT CK_Donemler_SecimTarihAraligi CHECK (SecimBitisTarihi > SecimBaslangicTarihi);
        
        -- ==========================================
        -- 1.3.5 PERFORMANS İNDEKSLERİ (Non-Clustered)
        -- ==========================================
        CREATE NONCLUSTERED INDEX IX_DersSecimleri_OgrenciID ON dbo.DersSecimleri (OgrenciID);
        CREATE NONCLUSTERED INDEX IX_DersSecimleri_DersID ON dbo.DersSecimleri (DersID);
        CREATE NONCLUSTERED INDEX IX_DersSecimleri_DurumID ON dbo.DersSecimleri (DurumID);
        CREATE NONCLUSTERED INDEX IX_Dersler_BolumID ON dbo.Dersler (BolumID);
        CREATE NONCLUSTERED INDEX IX_Dersler_DonemID ON dbo.Dersler (DonemID);
        CREATE NONCLUSTERED INDEX IX_Ogrenciler_DanismanID ON dbo.Ogrenciler (DanismanID);
        CREATE NONCLUSTERED INDEX IX_Ogrenciler_BolumID ON dbo.Ogrenciler (BolumID);
        
        -- ==========================================
        -- 1.3.6 ROWVERSION (Concurrency Kontrolü)
        -- ==========================================
        ALTER TABLE dbo.Dersler ADD [RowVersion] rowversion NOT NULL;
        GO
        ```
        
        ![image.png](image%202.png)
        
        *İşlem özeti: Veritabanına ilişkileri, kuralları ve koruma kalkanlarını (FK, CHECK, UNIQUE, İndeks) tanımlayarak mantıksız değerlerin girilmesini, çift ders seçimini ve zincirleme veri silinmesini veritabanı seviyesinde imkânsız kıldık. Böylece yazılım tarafında (C#) bir hata oluşsa bile veritabanının kendi kendini koruyacağı sağlam bir zırh oluşturduk.*
        

## 1.4 Referans (Lookup) Verilerinin Girilmesi

*Bu aşamada, binanın temel işleyişi için zorunlu olan **"Sabit Verileri" (Seed Data)** içeri aktaracağız.*

- SQL tarafında Roller ve Seçimdurumları tablolara veri olarak temel olarak eklendi.
    
    ![image.png](image%203.png)
    
- VS tarafında enum dosyası oluşturuldu ve altına RolTipi.cs ve SecimDurumu.cs class oluşturuldu içerik düzenlendi.
    - İlk Admin için parolamızı belirlendi: **`Admin123*`**
    - C# Hash Üretici Kodu Sifreleyici class altında yazıldı. Kod detayları ve notları eğitimde:
    [C# Hash Üretici Kodu:](https://app.notion.com/p/C-Hash-retici-Kodu-3bc09e768c5a80b195e0f43c9ad080c7?pvs=21)
        - `Admin123*` Parolasının SHA-256 Hash Çıktısı:
        
        ```sql
        240be518fabd2724ddb6f04eeb1da5967448d7e831c08c8fa822809f74c720a9 
        ```
        
- SSMS üzerinden ilk kök admin hesabımızı ekledik.
    - Sisteme ilk kez giriş yapıp yönetim işlemlerini başlatabilmek için, şifresi güvenli bir şekilde hash'lenmiş ilk kurucu admin kullanıcısını doğrudan veritabanına ekledik.
    - Admin bilgileri:
        - **E-posta:** `admin@obs.edu.tr`
        - **Ham Parola:** `Admin123*`
        - **Parola Hash:** `240be518fabd2724ddb6f04eeb1da5967448d7e831c08c8fa822809f74c720a9`
        - **Parola Salt:** `KOK_ADMIN_SALT_2026`
        - **Rol:** `1 (Admin)`
        - **Ad Soyad:** Sistem Yoneticisi

## 1.5 Diyagram ve Doğrulama

- FK kısmı daha öncesinde ayarlanmıştı. Sadece SSMS üzerinden yeni diyagram oluşturuyoruz. Tüm tablolar eklendi diyagrama:

![image.png](image%204.png)

- 3–5 örnek kayıt girilerek FK’ların çalıştığı test edildi; bilinçli olarak hatalı kayıt girilmeye çalışıldı ve DB’nin reddettiği doğrulandı. Diyagram OBSdiagram olarak kaydedildi.

## 1.6 Entity Framework Modelinin Üretilmesi

- VS database bağlandı. Adımlar proje öncesi eğitimle aynı: 
[**Mvc Ders 10 SSMS-MVP Bağlantısı ve Modelin Oluşturulması**](https://app.notion.com/p/Mvc-Ders-10-SSMS-MVP-Ba-lant-s-ve-Modelin-Olu-turulmas-3b809e768c5a80919a27fb40aba26f31?pvs=21)
- MTFS kuruldu github alternatifi ve repo bağlandı:
    - [REDACTED-INTERNAL-REMOTE](REDACTED-INTERNAL-REMOTE)
- Gerekli kurulumlar (entityfreamwork) yapıldı ve hatalar giderildi.
- `web.config` içindeki connection string doğrulandı ve **`db/connectionstring.txt`** olarak yedeklendi
    
    ```csharp
    <connectionStrings>
      <addname="DersSecimDBEntities"connectionString="metadata=res://*/Models.Entity.Model1.csdl|res://*/Models.Entity.Model1.ssdl|res://*/Models.Entity.Model1.msl;provider=System.Data.SqlClient;provider connection string=&quot;data source=YDCSTAJYER11;initial catalog=DersSecimDB;user id=sa;password=***REDACTED-K07***;trustservercertificate=True;MultipleActiveResultSets=True;App=EntityFramework&quot;"providerName="System.Data.EntityClient" />
    ```
    
    ```csharp
    <add name="DersSecimDBEntities" connectionString="metadata=res://*/Models.Entity.Model1.csdl|res://*/Models.Entity.Model1.ssdl|res://*/Models.Entity.Model1.msl;provider=System.Data.SqlClient;provider connection string=&quot;data source=YDCSTAJYER11;initial catalog=DersSecimDB;user id=sa;password=***REDACTED-K07***;trustservercertificate=True;MultipleActiveResultSets=True;App=EntityFramework&quot;" providerName="System.Data.EntityClient" />
    ```
    
- Basit bir test action’ı ile tablodan veri okunup ekrana yazdırılarak bağlantı uçtan uca doğrulandı.

<aside>
🏁

**DoD FAZ 1:** Tüm tablolar, FK/UNIQUE/CHECK kısıtları ve indeksler kuruldu; EDMX üretildi; uygulamadan veri okundu; diyagram ekran görüntüsü alındı; `.bak` yedeği ve script commit’lendi.

</aside>

# FAZ 2 — Proje İskeleti, Katmanlar ve Layout

## 2.1 Klasör Yapısının ve Yardımcı Sınıfların Kurulması

- Projenin büyümesini düzenli tutmak ve spagetti kod oluşmasını engellemek için **katmanlı mimari klasörlerini** Visual Studio içindeki proje ağacında hazırladık. Klasör yapısı:
    
    ```csharp
    OBSbbs (Proje Ana Dizini)
    ├── Business/            --> Tüm iş kuralları ve servis sınıfları (Örn: DersSecimService, KullaniciService)
    ├── Helpers/             --> Yardımcı araç sınıfları (SessionHelper, SifreHelper, LogHelper)
    ├── Models/
    │   ├── Entity/          --> (Zaten oluşturmuştun) .edmx ve veritabanı sınıfları
    │   ├── ViewModels/      --> Sayfalara özel model sınıfları (GirisViewModel, DersSecimViewModel)
    │   └── Enums/           --> Sabit enum tanımları (RolTipi, SecimDurumu, HaftaninGunu)
    ├── Filters/             --> Yetkilendirme ve rol kontrol filtreleri (AuthFilter, RolFilter)
    └── App_Data/
        └── Logs/            --> log4net'in üreteceği günlük (.log) dosyalarının tutulacağı yer
    ```
    
- ViewModels klasörü altına SonucModel.cs sınıfı ekledik.

<aside>
📢

> **GUNCELLEME: Artık yeni öğrenmediğin geçmiş bilgilerinle kodladığın veya yaptığın kısımları geçmiş bilgilerini referans gösterek belirteceksin kodun altında.**
> 
</aside>

![*Daha önce C# derslerinden bildiğin class veri yapısı ve kapsülleme kullanarak bazı fonksiyonlar yarattık. Bunlar proje ilerledikçe hata alırsak veya spagettiye dönerse işin içinden çıkmak için aldığımız bir önlem gibi düşünebilirsin.*](image%205.png)

*Daha önce C# derslerinden bildiğin class veri yapısı ve kapsülleme kullanarak bazı fonksiyonlar yarattık. Bunlar proje ilerledikçe hata alırsak veya spagettiye dönerse işin içinden çıkmak için aldığımız bir önlem gibi düşünebilirsin.*

- SessionHelper.cs yazıldı helper içine. Geçmiş konulardan referans alındı tekrar edilerek ve yeni kavramlar eğitime not alındı ve geneli bilinmesine rağmen yeni kavramlar da eklenip kod tamamlandı. Bu sınıf boş olmaması gereken yereler boş gelirse sistemin çökmemesi için alınan güvenlik önlemi gibi düşünebilirsin.
 [SessionHelpers if bloklarında yeni ASP .net kavramları kullanmamız gerekti. Detaylar: ](https://app.notion.com/p/SessionHelpers-if-bloklar-nda-yeni-ASP-net-kavramlar-kullanmam-z-gerekti-Detaylar-3bf09e768c5a80658567f93ff8553d8c?pvs=21)  *NEW*
[Sınıflar - Nesneler 2](https://app.notion.com/p/S-n-flar-Nesneler-2-30e09e768c5a808abb87c0e83370169f?pvs=21) *REF*
    - KOD
        
        ```csharp
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Web;
        
        namespace OBSbbs.Helpers
        {
            public static class SessionHelper
            {
                // Anahtarları sabit tanımlıyoruz ki harf hatası yapmayalım. Yapıcı metot const hatırla: 
                private const string KEY_KULLANICI_ID = "KullaniciID";
                private const string KEY_ROL_ID = "RolID";
                private const string KEY_AD_SOYAD = "AdSoyad";
                private const string KEY_OGRENCI_ID = "OgrenciID";
                private const string KEY_OGRETMEN_ID = "OgretmenID";
                private const string KEY_AKTIF_DONEM_ID = "AktifDonemID";
        
                public static int KullaniciID
                {
                    get
                    {   //if parametrleri eğitimde detaylı eklendi.
                        if (HttpContext.Current.Session[KEY_KULLANICI_ID] != null)
                        {
                            return Convert.ToInt32(HttpContext.Current.Session[KEY_KULLANICI_ID]);
                        }
                        return 0; // Oturum açılmamışsa veya boşsa 0 döner
                    }
                    set
                    {
                        HttpContext.Current.Session[KEY_KULLANICI_ID] = value;
                    }
                }
        
                public static int RolID
                {
                    get
                    {
                        if (HttpContext.Current.Session[KEY_ROL_ID] != null)
                        {
                            return Convert.ToInt32(HttpContext.Current.Session[KEY_ROL_ID]);
                        }
                        return 0;
                    }
                    set
                    {
                        HttpContext.Current.Session[KEY_ROL_ID] = value;
                    }
                }
        
                public static string AdSoyad
                {
                    get
                    {
                        if (HttpContext.Current.Session[KEY_AD_SOYAD] != null)
                        {
                            return HttpContext.Current.Session[KEY_AD_SOYAD].ToString();
                        }
                        return string.Empty;
                    }
                    set
                    {
                        HttpContext.Current.Session[KEY_AD_SOYAD] = value;
                    }
                }
        
                public static int OgrenciID
                {
                    get
                    {
                        if (HttpContext.Current.Session[KEY_OGRENCI_ID] != null)
                        {
                            return Convert.ToInt32(HttpContext.Current.Session[KEY_OGRENCI_ID]);
                        }
                        return 0;
                    }
                    set
                    {
                        HttpContext.Current.Session[KEY_OGRENCI_ID] = value;
                    }
                }
        
                public static int OgretmenID
                {
                    get
                    {
                        if (HttpContext.Current.Session[KEY_OGRETMEN_ID] != null)
                        {
                            return Convert.ToInt32(HttpContext.Current.Session[KEY_OGRETMEN_ID]);
                        }
                        return 0;
                    }
                    set
                    {
                        HttpContext.Current.Session[KEY_OGRETMEN_ID] = value;
                    }
                }
        
                public static int AktifDonemID
                {
                    get
                    {
                        if (HttpContext.Current.Session[KEY_AKTIF_DONEM_ID] != null)
                        {
                            return Convert.ToInt32(HttpContext.Current.Session[KEY_AKTIF_DONEM_ID]);
                        }
                        return 0;
                    }
                    set
                    {
                        HttpContext.Current.Session[KEY_AKTIF_DONEM_ID] = value;
                    }
                }
        
                // Çıkış yapıldığında oturumu sıfırlayan yardımcı metot
                public static void OturumuKapat()
                {
                    if (HttpContext.Current.Session != null)
                    {
                        HttpContext.Current.Session.Clear();
                        HttpContext.Current.Session.Abandon();
                    }
                }
            }
        }
        ```
        
- Helpers klasörünün içine SifreHelpers.cs sınıfı ekledik. Temel amaç: 
kullanıcı şifrelerini veritabanında açık metin (plain text) olarak saklamayarak **veri tabanı sızıntılarına karşı tam güvenlik** sağlamaktır. Kazanım ve referanslar eğitime eklendi.
    - KOD
        
        ```csharp
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Web;
        using System.Security.Cryptography; //yeni kütüphaneler eğitim kısmında sebepleriyle yazıyor.
        using System.Text;
        
        namespace OBSbbs.Helpers
        {
            public static class SifreHelper
            {
                // Burada kaç kere şifre denendiğini sayabiliriz diye bir değişken atadım.
                static int kntDeneme = 0;
        
                public static string SaltUret(int byt = 32) // Her kullanıcıya özel rastgele, anlamsız bir metin üretici koyduk
                {
                    byte[] sBytes = new byte[byt];
                    using (var rng = new RNGCryptoServiceProvider())
                    {
                        rng.GetBytes(sBytes);
                    }
                    return Convert.ToBase64String(sBytes);
                }
        
                //Kullanıcının girdiği düz şifreyle (örneğin "***REDACTED-K06***") o rastgele saltı yan yana yapıştırıyor (bMetin).
                //Sonra bunu alıp SHA-256 denen bir çeviriciye atıp geri dönüşü olmayan random bir metne çeviriyor.
                public static string Hashle(string sfr, string slt)  //tum teknik detaylar eğitimde.
                {
                    if (string.IsNullOrEmpty(sfr) || string.IsNullOrEmpty(slt))
                        return string.Empty;
        
                    string bMetin = sfr + slt;
                    byte[] mBytes = Encoding.UTF8.GetBytes(bMetin);
        
                    using (SHA256 sha256 = SHA256.Create())
                    {
                         byte[] hBytes = sha256.ComputeHash(mBytes);
                         return Convert.ToBase64String(hBytes);
                    }
                }
        
                //Kullanıcı giriş yapmaya çalıştığında, girdiği şifreyi alıyoruz, veri tabanındaki kişinin kendi saltıyla
                //tekrar birleştirip aynı çeviriciye atıyoruz. Çıkan sonuç veri tabanındaki çeviriyle aynıysa şifre doğruluğunu teyit etmiş oluyoruz.
                public static bool Dogrula(string gSifre, string kHash, string kSalt)
                {
                     if (string.IsNullOrEmpty(gSifre) || string.IsNullOrEmpty(kHash) || string.IsNullOrEmpty(kSalt))
                         return false;
        
                     string yeniHash = Hashle(gSifre, kSalt);
        
                     return string.Equals(yeniHash, kHash, StringComparison.Ordinal);
                }
            }
        }
        ```
        
- Yine Helpers klasörünün içine LogHelper.cs sınıfı ekledik. Temel amaç: 
sistemdeki tüm hata ve işlem kayıtlarını (logları) **tek bir merkezden yönetmektir**.
    - KOD
        
        ```csharp
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Web;
        using log4net;
        
        namespace OBSbbs.Helpers
        {
            public static class LogHelper
            {
                // log4net motorunu buraya bağladık, tek yerden çalışacak. Genel olarak log4net hazır metotlardır detaylar eğitimde.
                private static readonly ILog loglayici = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        
                // log klasör yolunu buraya alırız belki sonra lazım olur. Şimdilik geçici ekledik asıl yazılacak yer burdan karar verilmeyecek.
                static string kntLogYolu = "C:/loglar";
        
                // standart işlemler için (ders seçti vs) detaylar eğitimde
                public static void Islem(string msg)
                {
                    if (loglayici.IsInfoEnabled)
                    {
                        loglayici.Info(msg);
                    }
                }
        
                // try-catch içine düşen patlamalar için. Detayları nerede biliyorsun.
                public static void Hata(string msg, Exception ex = null)
                {
                    if (loglayici.IsErrorEnabled)
                    {
                        if (ex != null)
                        {
                            // hatanın detayını da (satır numarası vs) basıyoruz
                            loglayici.Error(msg, ex);
                        }
                        else
                        {
                            loglayici.Error(msg);
                        }
                    }
                }
        
                // şüpheli yetkisiz giriş denemeleri falan. Eğitime bak.
                public static void Uyari(string msg)
                {
                    if (loglayici.IsWarnEnabled)
                    {
                        loglayici.Warn(msg);
                    }
                }
            }
        }
        ```
        
    - log4net NuGet üzerinden eklenti kuruldu log4net kütüphanesinin çalışması için. Eğitime detaylı notlar alındı tüm kod parçalarıyla alakalı.

## 2.2 log4net Minimum Kurulumu

- *web.config* içinde *configSections* tanımı ve basit bir *RollingFileAppender* yapılandırıldı.
    - Amaç: log4net'in üreteceği günlük kayıtlarını `App_Data/Logs/` klasörü altına otomatik olarak metin dosyası (`.log` veya `.txt`) şeklinde yazabilmesi için gerekli XML ayarlarını projenin ana yapılandırma dosyasına eklemektir. 
    İÇERİK:
    - `Web.config` Dosyasında ve `<configSections>` Tanımını Ekledik
        - KOD
            
            ```csharp
            <configuration>
              <configSections>
                <!-- log4net ayarlarını Web.config'in okuyabilmesi için gerekli tanım -->
                <section name="log4net" type="log4net.Config.Log4NetConfigurationSectionHandler, log4net" />
              </configSections>
            ```
            
    - `<log4net>` Yapılandırma Bloğunu Ekledik aynı sayfa içine
        - KOD
            
            ```csharp
            <!-- log4net Yapılandırması -->
              <log4net>
                <!-- RollingFileAppender: Dosya doldukça yeni dosyaya geçen yazıcı motoru -->
                <appender name="RollingFileAppender" type="log4net.Appender.RollingFileAppender">
                  <!-- Logların yazılacağı dosya yolu (App_Data/Logs/Uygulama.log) -->
                  <file value="App_Data/Logs/Uygulama.log" />
                  <appendToFile value="true" />
                  <rollingStyle value="Date" />
                  <datePattern value="_yyyy-MM-dd'.log'" />
                  <staticLogFileName value="false" />
                  <layout type="log4net.Layout.PatternLayout">
                    <!-- Log Formatı: Tarih [Thread] Seviye Sınıf - Mesaj + Alt Satır -->
                    <conversionPattern value="%date [%thread] %-5level %logger - %message%newline" />
                  </layout>
                </appender>
            
                <!-- Kök Dinleyici: Tüm logları RollingFileAppender'a yönlendirir -->
                <root>
                  <level value="ALL" />
                  <appender-ref ref="RollingFileAppender" />
                </root>
              </log4net>
            ```
            
- `Global.asax` `Application_Start` içinde log4net yapılandırması okutuldu.
    - KOD
        
        ```csharp
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Web;
        using System.Web.Mvc;
        using System.Web.Optimization;
        using System.Web.Routing;
        using log4net.Config;
        
        namespace OBSbbs
        {
            public class MvcApplication : System.Web.HttpApplication
            {
                protected void Application_Start()
                {
                    AreaRegistration.RegisterAllAreas();
                    FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
                    RouteConfig.RegisterRoutes(RouteTable.Routes);
                    BundleConfig.RegisterBundles(BundleTable.Bundles);
        
                    XmlConfigurator.Configure();
                }
            }
        }
        
        ```
        
- Tek satırlık bir test log’u yazdırılarak dosyanın oluştuğu doğrulandı.

## 2.3 Arayüz Altyapısı

- Bootstrap ve jQuery eklentileri varlığı teyit edildi, `BundleConfig` düzenlendi.
- Layout dosyası düzenlendi. Kod detaylarına aşağıdan erişebilirsin: 
[DUZENLENMIS KOD](https://app.notion.com/p/DUZENLENMIS-KOD-3bf09e768c5a80459dc5d5f18605cce7?pvs=21) 
Temp view:
    
    ![image.png](image%206.png)
    
- _NavbarPartial.cshtml öğesi shared altında oluşturuldu, Navbar **role göre dinamik** hale getirildi.
    - RNGCryptoServiceProvider sınıfı hazır olarak alındı, öğrenilmesi verimli değildi. Gerektiğinde kod detayları eğitim kısmından incelersin sonra
- `_MesajPartial.cshtml` oluşturuldu: TempData üzerinden gelen başarı/hata/uyarı bildirimlerini Bootstrap alert olarak gösterildi. Amaçları ve kod eğitimde.
- `_OnayModal.cshtml` oluşturuldu: silme/onay işlemleri için ortak Bootstrap modal. kod ve detaylar eğitimde
- `site.css` içinde temel kurumsal görünüm ayarlandı temel olarak: renk paleti, kart yapısı, tablo stilleri. **Sade ve tutarlı** olmasına gayret edildi.

## 2.4 Routing ve Hata Sayfaları

- `RouteConfig` içinde varsayılan route `Hesap/Giris` olacak şekilde ayarlandı.
- `web.config` içinde `customErrors` açıldı; 404 ve 500 için özel sayfalar tanımlandı.
- `HataController` ve `Views/Hata/` altında `SayfaBulunamadi.cshtml`, `SunucuHatasi.cshtml`, `YetkisizErisim.cshtml` oluşturuldu.
    
    View değişiklikleri olduğu için satır satır kelime kelime incelenmedi yine de gerekli detayları eğitimde bulabilirsin.
    

## 2.5 Ortak Sabitler ve Enum’lar

- `Ortak` Klasörü oluşturuldu.
- Ortak altına Sabitler.cs eklendi. Sabitler dolduruldu: 
[KOD](https://app.notion.com/p/KOD-3bf09e768c5a80808306cdd4d898c4d5?pvs=21)
- Ortak klasörüne enum.cs sınıfı eklendi. 
[KOD](https://app.notion.com/p/KOD-3bf09e768c5a80f5b6f0cfd6d8f368b9?pvs=21)

<aside>
🏁

Layout responsive çalışıyor; role göre değişen navbar iskeleti hazır; `SonucModel`, `SessionHelper`, `SifreHelper`, `LogHelper` yazıldı; log dosyası oluşuyor; özel hata sayfaları devrede.

</aside>

# FAZ 3 — Kimlik Doğrulama, Session ve Yetkilendirme

## 3.1 Giriş (Login) Ekranı

- `GirisViewModel` yazıldı: Eposta (Required + EmailAddress), Parola (Required + DataType.Password), BeniHatirla (bool).
- `Views/Hesap/Giris.cshtml` oluşturuldu: ortalanmış Bootstrap kart, kurum logosu/başlık, validation summary. Login görünümü temel olarak tamamlandı.
    - Görünüm olarak birkaç üniversiteden referans + kendi yorumum katıldı. Kaynak kod dışarıdan alındı
- HesapController.cs Controller klasörü altında oluşturuldu ve daha önceden öğrenilen yapılar kullanılarak kodlandı.
- Projenin en kritik güvenlik duvarını yaptık. (Authentication & Brute-Force koruması). 
`HesapController.Giris` **POST** action’ı adımları:
    - HesapController.cs içinde güncelleme yaptık. Detaylar eğitimde.
    - `LogHelper.cs` Dosyasına `IslemYaz` Metodunu Ekledik.
    - Gerekli düzenlemeler yapıldı.
- **Anti-forgery token** forma eklendi ve action’da doğrulandı

## 3.2 Çıkış (Logout)

- `HesapController.Cikis` action’ı: `Session.Clear()` → `Session.Abandon()` → `FormsAuthentication.SignOut()` → auth cookie’sinin süresi geçmişe çekilerek tarayıcıdan silinir.
    - Controllers/HesapController.cs içine çıkış kod bloğu eklenerek gerçekleştirildi.
- Çıkış olayı loglandı. Login test edildi ve çıkış sayfasında login ekranına attığı teyit edildi
- Panel sayfalarında tarayıcı önbelleği kapatıldı (`OutputCache` no-store) → geri tuşu tuzağının kesin çözümü.
    - `Filters` Klasörüne `NoCacheAttribute.cs` Ekledik. Kod eğitimde

## 3.3 Oturum Sürekliliği

- Beni hatırla” seçilirse kalıcı (persistent) cookie üretilir; seçilmezse oturumluk cookie. Bunun için:
    - `Web.config` Dosyasında Forms Authentication Ayarı yapıldı.
    - `HesapController.cs` İçinde Güvenli Auth Ticket Üretimi sağlandı.
- **Session yeniden inşa mekanizması:** Cookie geçerli ama Session boşsa (app pool restart), `BaseController` cookie’deki kullanıcı ID’sinden Session’ı DB’den yeniden doldurur. Bu, gereksinimin en sağlam çözümüdür.
    - `Controllers` Klasörüne `BaseController.cs` Ekledik.

## 3.4 Yetkilendirme Duvarı (Authorization)

- **`BaseController`** yazıldı (sıfırdan güncellendi);
    - Tüm panel controller’ları bundan türer. Ajax mantığı ve adımlar eğitimde detaylı anlatılıd.
- **`RolYetkiAttribute`** (özel `AuthorizeAttribute` türevi) yazıldı: `[RolYetki(RolTipi.Admin, RolTipi.Ogretmen)]` şeklinde kullanıldı
    - Filtreler/RolYetkiAttribute.cs oluşturuldu
    - `HataController.cs` İçine `YetkisizErisim` Action'ı eklenmişti daha önce bu adım için eklemiştik.
- **Sınıf (Controller) Düzeyinde Koruma** stratejisi uygulandı:
    - **Yetkilendirme ve Koruma Haritası** Eğitimde tablo olarak eklendi.
    - Hiçbir panel action’ı korumasız kalmamalı. İleride gerekli controller elendiğinde halledilecek.
- **IDOR (Yetkisiz Nesne Erişimi) Koruması** eklendi.
    - `Ortak` klasörü altına yetkisiz veri erişimlerinde fırlatılacak özel bir exception ekledik. (GuvenlikException.cs)
    - İlerleyen fazlarda yazacağımız servislerin içine entegre edeceğimiz kontrol mantıkları zamanı geldiğinde eklenecek.

## 3.5 Doğrulama ve Test

- Yönlendirmede hata çıktı uzun uğraşlar sonucu hatanın kök nedeni tespit edildi. SSMS ile VS içindeki kullanıcı id yetkisi ters eşleşmiş düzeltildi.
- CSRF yanlışlıkla da olsa çalıştı 😃
    - [ASP.NET](http://asp.net/) AntiForgery mekanizmasının varsayılan olarak kullanıcı e-posta/kullanıcı adı alanlarına sıkı sıkıya kilitlenip bu tarz çakışmalarda patlamasını önlemek için ;`Global.asax.cs` Dosyasına AntiForgery Identity Yapılandırması Ekledik
- Testler sonucu danışman kaldırmaya karar verildi ek kullanıcı rolü olarak.
- Yetkisiz giriş test edilemedi rollere özel control henüz olmadığı için fakat bruteforce ile 5 yanlış şifre denemesi test edilid 15 dakika kilit çalışıyor.
- Diğer testler zamanı gelince yapılacak. Commit alındı. Notion yedeklendi.
- Üniversite adı değiştirildi düzenlemeler yapıldı.
- Giriş ekranı tekrar tasarlandı.

## *OPUS CHECKPOINT 1: Fix & Önlem F4.2+*

Faz 4.3’e kadar yapılan değişiklikler doğruluğu, düzeltmeler ve gelecek fazlar için alınacak önlemleri içerir. Amaç hata üzerine sistem geliştirmesi yapmamak, projenin spagettiye dönmesini önlemek ve minimum hata payı için önlemler almak.

[OPUS Checkpint 1 (F4.2+)](https://app.notion.com/p/OPUS-Checkpint-1-F4-2-3c109e768c5a80f4ab5acb4640d0aca4?pvs=21) 

- Klasör Temizliği (Spaghetti'yi Önleme)
    - Projede hem `Business` hem `Services` klasörü var: `Business` klasörünü tamamen silindi. (Biz her şeyi `Services` içine yazıyoruz).
    - Enum'lar hem `Models/Enums/` içinde hem de `Ortak/` içinde var: `Models/Enums` klasörü silindi.
    - `Controllers/db` Klasörü gereksizdi silindi. İçinde sadece .cs olmalı
    - `Views/Base` Klasörü: `BaseController` soyut (kalıtım veren) bir sınıftır ve kendine ait bir View ekranı olmaz. Silindi
    - `Views/Controllers` Klasörü: MVC şablonunda böyle bir view konumu bulunmaz. Silindi
- Tarih Formatı düzeltildi
    - Projenin ana dizinindeki (Views içindeki değil!) `web.config` dosyasında mini update yapıldı
- SifreHelper Güncellendi: Parola Güvenliği Fixlendi
    - `Helpers/SifreHelper.cs` dosyasından`Hashle` metodu güncellendi.
- Eksik Veritabanı İlişkileri kuruldu
- Önlemler tamamı ve özeti eğitime geçirildi. AI eğitildi. Kontrol edebilirsin
- Fixler tamamlandıktan sonra faz devam etmeden önce sistem hızlıca test edildi.
    - Şifreler değişti fix’den sonra. Geçici olarak şifreleri sıfırlayıp tekrar ***REDACTED-K06*** yaptık.

# FAZ 4 — Admin Paneli ve Tanımlama Modülleri (CRUD)

## 4.0 Ortak CRUD Şablonu ve Uygulama

- Models/ViewModels/BolumViewModel.cs oluşturuldu. 
*Veri taşıyıcısı elde etmek için ve görünümü parçalayıp kontrolü kolaylaştırmak*
- Ana dizine Services klasörü oluşturup Services/BolumServisi.cs dosyası oluşturuldu
*logları ve sorguları controller dan ayırıp bağımsız toplamak*
    - Hatalar zinciri oluştu gerekli düzenlemeler yapıldı hatalar giderildi detaylar ve çözümler için eğitime gidebilirsin
        - `SonucModel.cs` Güncellendi
        - `LogHelper.cs` Güncellendi
        - `BolumServisi.cs` kütüphane tanımları güncellendi
- Controllers/AdminBolumController.cs eklendi. 
*Crud yapısını tek bir merkezde (controllerde) toplamak*
- Views/AdminBolum/Index.cshtml & Views/AdminBolum/Ekle.cshtml & Views/AdminBolum/Duzenle.cshtml oluşturuldu.
*Controller ve service içindeki veri akışının kullanıcıya gösterilmesi (UX/front) ve ekleme-düzenleme gibi işlemleri yönetmek*
    - kısmi ve _Layout.cshtml ile köprülü oluşturuldu
    - Admin girişi yapılıp /AdminBolum/Index test edildi
        - Bölüm ekleme, aynı kodla eklemenin verdiği hata, eklenen bölümün düzenlenmesi, pasife ve aktife alma test edildi. Başarılı

## 4.1 Admin Dashboard

- Models/ViewModels/AdminDashboardViewModel.cs & Services/AdminServisi.cs & Controllers/AdminController.cs & Views/Admin/Index.cshtml oluşturduk
*Admine sistem anlık durumunu, onay bekleyen dersleri, aktif dönem durumunu göstermek FRONT+BACKEND*
    - Bazı hatalar giderildi
    - Test edildi:
        - /Admin/Index sayfasında Kartlardaki sayaçların (Öğrenci, Öğretmen, Ders) doğru geldiğini ve dönem durumuna göre üst bandın render edildiği doğrulandı

## **4.2 Bölüm Tanımlamaları**

- **4.0 Ortak CRUD Şablonunu** kurarken pilot modül olarak **Bölüm Tanımlamalarını (`BolumViewModel`, `BolumServisi`, `AdminBolumController` ve `Views/AdminBolum/`)** baştan sona yazmış ve test etmiştik. 4.2 Bölüm Tanımlamaları da %100 tamamlanmış durumda!

## 4.3 Dönem Tanımlamaları

- Models/ViewModels/DonemViewModel.cs oluşturuldu. 
*Dönem modülünün tüm alanlarını ve dönem ve seçim tarihleri tek bir modelde toplandı ayrıca tarih tutarsızlıkları sunucu tarafında garantiye alındı*
- Services/DonemServisi.cs oluşturuldu.
*Eğer başka bir dönem aktifleşitirilirse önceki aktif dönemi pasife geçmesini sağlamak (Akademik takvimde aynı anda yalnızca tek bir dönemin aktif olmasını garanti altına almak)*
    - Dosya içindeki hatalar giderildi.
- Controllers/AdminDonemController.cs & Views/AdminDonem/Index.cshtml & Views/AdminDonem/Ekle.cshtml & Views/AdminDonem/Duzenle.cshtml oluşturuldu. 
*DonemViewModel içine yazdığımız dinamik rozet mantığını canlıya aldık*
- Canlı test yapıldı
    - Dönem başlangıç ve bitiş tarihi girerken tarih uyumsuzluğunda verilen hata doğrulandı
    - Ders seçim tarih aralığında yanlış hesaplama ve uyarı vardı hata giderildi.
    - Tarihler uyumlu girilse de hata veriyordu fixlendi.
    - Eklenen dönem aktifleştirildi ve pasife alındı sorun yok.
    - ikinci bir dönem eklenirken kod hatası alındı. Fixlendi
    - İki dönemden biri aktif biri pasifken diğerini aktifleştirince aktifin otomatik pasif olduğu gözlemlendi.

## 4.4 Öğretmen / Danışman Tanımlamaları

- Models/ViewModels/OgretmenViewModel.cs eklendi. 
*Öğretim görevlisi tanımlama ve düzenleme ekranlarında hem Kullanicilar hem de Ogretmenler tablolarına ait alanları tek bir ViewModel altında birleştirmek.*
- Services/OgretmenServisi.cs oluşturuldu.
*Öğretim görevlisi eklendiğinde hem kimlik/giriş verisinin hem de akademik profil verisinin aynı anda ve atomik olarak veritabanına yazılmasını sağlamak.*
- Controllers/AdminOgretmenController.cs & Views/AdminOgretmen/Duzenle.cshtml oluşturuldu.
*Öğretim görevlisi düzenleme formunda şifre alanının zorunlu tutulmayıp opsiyonel bırakılması; yönetici şifre alanını boş bıraktığında veritabanındaki mevcut `ParolaHash` ve `ParolaSalt` değerlerinin aynen korunması.*
- Views/AdminOgretmen/Index.cshtml & Views/AdminOgretmen/Ekle.cshtml oluşturuldu.
*işlem butonları, aktif danışan/ders sayaçları ve listeleme ekranı (`Index.cshtml` ile `Ekle.cshtml`) sisteme bağlanır.*
- Views/AdminOgretmen/Detay.cshtml oluşturuldu. 
*Bir öğretim görevlisinin akademik sorumluluklarını tek bir merkezden görmek; danışmanlık yaptığı öğrencileri ve sorumlu olduğu dersleri listelemek*
- Canlı test yapıldı
    - Admin panelinden /AdminOgretmen/Index panelden yeni öğretmen eklerken hata verdi fixlendi.
        - SSMS Ogretmen ve kullanici kısmında id ler identitiy 1 yapıldı
        - Services/OgretmenServisi.cs ekle metodu güncellendi
    - Eklenen öğretmen düzenlenince isim değiştirip parola boş bırakıldı başarılı güncelledi
    - Detay ekranı çalışıyor.
    - Eklenen öğretmen pasifleştirilebiliyor fakat pasifken aktifleştirme butonu yok:
        - `OgretmenServisi.cs` & `AdminOgretmenController.cs` & `Views/AdminOgretmen/Index.cshtml` güncellendi. Durum fixlendi.

## 4.5 Öğrenci Tanımlamaları

- Models/ViewModels/OgrenciViewModel.cs  oluşturuldu.
*Öğrencinin sistem giriş bilgilerini ile akademik künye bilgilerini tek bir ViewModel altında toplamak*
- Services/OgrenciServisi.cs oluşturuldu.
*Öğrenci ekleme ve düzenleme operasyonlarını `Kullanicilar` (kimlik) ve `Ogrenciler` (akademik) tabloları üzerinde **Transaction** (ya hep ya hiç) ile güvenli bir şekilde yönetmek.*
- Controllers/AdminOgrenciController.cs & Views/AdminOgrenci/Ekle.cshtml oluşturuldu. 
*Öğrencinin farklı bir bölümün öğretim görevlisine danışman olarak atanmasını doğrudan kullanıcı arayüzü katmanında engelleyerek akademik veri bütünlüğünü garanti altına almak, admin paneli optimizasyonu ile hızlandırma, dropdown aktifleştirme*
- Controllers/AdminOgrenciController.cs Güncellendi & Views/AdminOgrenci/Index.cshtml Oluşutuldu.
Geçmiş verilerin silinmemesi veya yanlışlıkla öğrenci silmek gibi durumlara alınan önlem, pasife çekme
- Services/OgrenciServisi.cs & Controllers/AdminOgrenciController.cs Güncellendi && Views/AdminOgrenci/Detay.cshtml Oluşturuldu. 
*Öğrencinin detay ekranı tek bir çatı altında toplandı, öğrencinin yalnızca aktif dönem üzerinden ders seçmi yapması sağlanır*
- Services/OgrenciServisi.cs & Controllers/AdminOgrenciController.cs & Views/AdminOgrenci/Index.cshtml Güncellendi
*Bulma kolaylığı için listeleme altyapısına filtreleme eklendi. Arama fonksiyonu eklendi.*
- Controllers/AdminOgrenciController.cs & Views/AdminOgrenci/Index.cshtml Güncellendi 
*Tek bir sayıdaki yığılı kayıtları optimize etmek için 20 li listeler ve ek sayfalar eklendi optimizasyon için*
- LIVE TEST
    - /AdminOgrenci/Ekle sayfasında öğrenci ekleme paneli doğrulandı
        - Danışman öğretmen ekleme alanı kilitli tüm senaryolarda - fixlendi
        - mail textbox içine gömülü @ogr.ydcu.edu.tr eklendi. Sonrasında oluşan veritabanı hatası fixlendi.
        - Aynı numaralı veya maile sahip öğrenci eklenmesi denendi hata veriyor sorun yok yani
            - aynı numara eklenince uygun hata çıkıyor fakat mailde veritabanı hatası veriyordu, fixlendi.
        - detay paneli kontrol edildi sorun gözükmüyor.
        - öğrenci pasif alma-aktifleştirilme test edildi sorun yok.
        - Sayfa gösterimi 20 den geçici 2 ye indirilip test edilidi. Ayrıca 20 den azsa bile görünmesi sağlandı.
        - Log girişleri eklemelerin yazıldığı teyit edildi.
- Eksik faz maddesi tespit edildi: Services/OgrenciServisi.cs & Controllers/AdminOgrenciController.cs Güncellendi, Views/AdminOgrenci/Duzenle.cshtml oluşturuldu. 
*Öğrenci düzenleme paneli oluşturduk*

## 4.6 Ders Tanımlamaları

- Models/ViewModels/DersViewModel.cs oluşturuldu. 
*Ders varlığının (entity) kullanıcı arayüzü ve iş katmanıyla güvenli şekilde haberleşmesini sağlayacak `ViewModel` iskeletinin inşa edilmesidir*
- Ortak/Enums.cs  & Models/ViewModels/DersViewModel.cs Güncellendi, Models/ViewModels/DersSaatiViewModel.cs & Services/DersServisi.cs Eklendi, Çakışma Doğrulama Algoritması kontrol edildi. 
*dersin kendi saatlerinin çakışmasını, aynı öğretmenin aynı saatte iki farklı derse atanmasını (BR-12) ve aynı dersliğin aynı anda iki farklı ders tarafından kullanılmasını engeller.*
    - `Models/ViewModels/DersViewModel.cs` dosyandaKredi, Kontenjan, DoluKontenjan değişkenlerinin tiplerini **`int`** olarak değiştirildi.
- Controllers/AdminDersController.cs & Views/AdminDers/Index.cshtml & Views/AdminDers/Ekle.cshtml & Views/AdminDers/Duzenle.cshtml oluşturuldu, Views/Shared/_NavbarPartial.cshtml Güncellendi 
*Yöneticinin tek bakışta hangi dersin dolduğunu veya kontenjan açığı olduğunu görmesini sağlamak ve 4.6 Ders Tanımlamaları modülünün arayüzünü (Controller, Index, Ekle, Duzenle) tamamlamaktır.*
- LIVE TEST
    - Ders ekleme kısmında ders saati eklerken aynı saat ve aynı güne ekleyince çakışma hatası alıyoruz sorun yok
    - henüz öğrenci ders seçemediği için ssms ile deneme dersi kontenjanını doldurduk ve düzenlemeyle doluluktan daha düşük kontenjana çekemeye çalıştık hata verdi sorun yok
    - test amaçlı ssms den dersi onaylanmış öğrenciler ekledik derse ve pasife almayı denedik doğru hatayı verdi sorun yok.
    - Doluluk göstergesi barı fixlendi

## *OPUS CHECKPOINT 2: Kontrol & Full-Check Senaryo ve Önelmeleri F5*

- SSMS üzerinden veritabanı güncellendi.
*Faz 5 ve Faz 6 için gereken tüm eksik kolonları (KapatildiMi, BirakmaTarihi, RowVersion vb.) tek seferde veritabanına ekleyip modeli güncelleyerek, sonraki fazlarda tekrar tekrar EDMX yenileyip derleme turları kaybetmeyi önledik*
    - VS EDMX Senkronizasyonu yapıldı.
- Ortak/Enums.cs dosyasından SecimDurumu enum bloğu & Services/AdminServisi.cs &  Services/DersServisi.cs & Services/OgrenciServisi.cs güncellendi && Ortak/EnumUzantilari.cs oluşturuldu.
*DersSecimleri tablosuna AktifMi = 1 filtreli benzersiz indeks atarak, eşzamanlı isteklerde veya hızlı çift tıklamalarda öğrencinin aynı derse iki kez kaydolmasını (BR-04) doğrudan veritabanı katmanında engelledik. & Enum tanımlarını veritabanındaki gerçek ID'lerle (1=Bekliyor, 2=Onaylandi, 3=Reddedildi) eşitleyerek, Faz 5 ve 6'daki kredi hesaplama, onay durumu ve dashboard sayaçlarının sessizce yanlış veri göstermesini engelledik.*
- Ölümcül Güvenlik Açığı Silindi (HesapController.SifreSifirla)
*Yetkilendirmesiz çalışan ve tek bir GET URL isteğiyle sistemdeki tüm kullanıcıların parolasını ***REDACTED-K06*** yapan arka kapıyı silerek tam sistem ele geçirme riskini ortadan kaldırdık*
- Ortak/OBSbbsRetryStrategy.cs & Ortak/OBSbbsDbConfiguration.cs & Helpers/IslemCalistirici.cs oluşturuldu. 
*Entity Framework 6'nın transaction'lar ile retry stratejisini varsayılan olarak desteklememe hatasını aşarak, yoğun ders seçim anındaki SQL Server kilitlenmelerinde (deadlock) işlemin otomatik olarak 3 kez baştan denenmesini sağladık*
- Helpers/SessionHelper.cs & Ortak/Sabitler.cs & Controllers/HesapController.cs & Controllers/BaseController.cs & Views/Shared/_NavbarPartial.cshtml Güncellendi. 
*Oturum okuma mantığını RolTipi enum'ına bağlayıp giriş ve çerez kurtarma süreçlerine entegre ederek, Faz 5'te öğrenci paneli devreye girdiğinde menülerin eksiksiz ve hatasız render edilmesini sağladık.*
- Ortak/Enums.cs Güncellendi & Helpers/DenetimHelper.cs oluşturuldu. 
*Faz 5 ve 6 kodlanırken yazılacak tüm denetim izi (audit log) çağrıları için merkezi bir metot açtık; böylece Faz 8'e gelindiğinde tüm servisleri baştan gezmeden veritabanı loglamasını tek noktadan aktif edebileceğiz.*

# FAZ 5 — Öğrenci Paneli ve İş Kuralları Motoru

## 5.1 Öğrenci Dashboard

- Models/ViewModels/OgrenciDashboardViewModel.cs & Controllers/OgrenciController.cs & Views/Ogrenci/Index.cshtml oluşturuldu && Services/OgrenciServisi.cs Güncellendi
*Öğrenci rolüne özel yepyeni bir Controller ve View (Arayüz) ile ekrana basmak*
- LIVE TEST
    - Kayıtlı öğrenci bilgileriyle giriş yapıldı. Index sayfasında sorun gözükmüyor.
    - Admin sayfasından ders seçim tarihi aralığına ayarladım bugünü, ders seçim bitim tarihinin ne kadar kaldığı gözüktü öğrenci indexinde
    - Admin panelinde aktif seçimi durdurduğunda öğrenci indexinde geçici olarak durduruldu yazısı çıktı sorun yok
    - Admin panelinden aktif dönemi pasife alınca beklendiği gibi öğrendi indexinde kırmızı dönem yok uyarısı çıktı
    - Henüz öğrenci ders seçme indexi hazır değil ssms üzerinden geçici test dersleri eklendi ve bar renkleri vs test edildi.
    - SSMS üzerinden öğrenci danışmanını null yapınca öğrenci indexinde hata değil “danışman atanmamış” çıkıyor sorun yok
    - Öğrenci panelinde admin paneline url den giriş denendiğinde 403 yetkisiz giriş diyor sorun yok

## 5.2 İş Kuralları Motoru

- Helpers/SaatCakismaHelper.cs & Services/DersSecimServisi.cs oluşturuldu. (5.2.2-5.2.3)
*Kredi Limiti ve Saat Çakışması denetimlerinde kullanılacak saf matematiksel ve veritabanı sorgu araçlarını önceden izole bir şekilde hazırlamak.*
- Services/DersSecimServisi.cs Güncellendi. (5.2.1)
*iş kuralı zincirini (BR-01'den BR-08'e kadar) ve eşzamanlı isteklerde kontenjan taşmasını önleyen atomik veritabanı kayıt mantığını entegre etmek*

## 5.3 Ders Seçim Ekranı

- Models/ViewModels/DersSecimViewModel.cs Oluşturuldu & Services/DersSecimServisi.cs Güncellendi (5.3.1 - 5.3.3)
 *Öğrenciye gösterilecek "Seçilebilir Dersler" tablosunun verilerini taşımak ve iş kurallarını (5.3.1, 5.3.2, 5.3.3 filtreleri) arayüze hazır halde sunmak.*
    - Derleme hatası alındı 4 farklı yerden düzeltildi
- Controllers/OgrenciDersController.cs & Views/OgrenciDers/Sec.cshtml Oluşturuldu (5.3.4 - 5.3)
*Öğrencinin aktif dönem derslerini görebileceği, kurallara uygun şekilde seçip sunucuya gönderebileceği (Toplu Kaydet) ekranı ve bu verileri karşılayacak Controller'ı oluşturmak.*
- LIVE TEST
    - SSMS üzerinden deneme dersleri + saatleri eklendi ve ders seçim ekranında Kullanılan Kredi sayacı ve ders saatleri teyit edildi
    - 30 dan fazla kredi seçince uyarı veriyor sorun yok
    - Ders seçip ekle dedikten sonra yalnızca kendi adınıza ders ekleyebilirsiniz uyarısı veriyordu fixlendi
        - DersSecimServisi.cs güncellendi
    - Aynı ders saatine denk gelen birkaç ders sql ile eklendi, test edildi. Doğru uyarı veriyor ama ilkini ekliyor sadece. Peki amaç?
        - Kullanıcı deneyimi ve kontenjan kaybını önlemek adına 5.3.6.3 Kısmi Başarı modelini uyguladık. Kısıtlı zamanda hız için
    - Dolu kontenjan ve seçilmiş dersler uygun şekilde seçilemez gözüküyor
    - Admin panelinden dönemin ders seçimini durdurduğunda öğrenci panelinde durdurulduğu yazıyor sorun yok

## 5.4 Seçilen Dersler Ekranı

- Models/ViewModels/SecilenDerslerViewModel.cs oluşturuldu & Services/DersSecimServisi.cs Güncellendi. DB-VS mikro fixler yapıldı. (back)
*Öğrencinin aktif dönemde seçtiği dersleri anlık durum rozetleriyle ve danışman red gerekçeleriyle listelemek; seçim penceresi açıkken "Bekliyor" statüsündeki dersleri onay modalı eşliğinde iptal edebilmesini sağlamaktır.*
- Controllers/OgrenciDersController.cs Güncellendi & Views/OgrenciDers/Secilenler.cshtml Oluşturuldu. (front)
- 5.4.6-5.4.7 UX Faz 11 e ertelendi.
- LIVE TEST
    - Seçilen dersler ekranında durum olarak bekliyor yazıyor sorun gözükmedi
    - Dersi bırak seçeneği + çift tıklama önlemi bir kere tıkalyınca işlem hallolana kadar “işleniyor” yazısı çalışıyor
    - Bırakılan derslerin öğrenci indexinde kredi ve ders sayısından düştüğü teyit edildi.
    - Admin panelinden ders seçimini durdurup öğrenci panelinden seçilenler kısmına gelince gerekli uyarı görünüyor.

## 5.5 Öğrenci Modülü Doğrulaması

- LIVE TEST
    - Toplam tam 30 kredi edecek ders seçildi ve sınırdayken başka ders seçemediğimizi teyit ettik (Sınır Testi)
    - Saatleri ucu ucuna gelen dersleri sorunsuz seçebildiğimizi teyit ettik ((Çarşamba 09:00 - 11:50) ile (Çarşamba 11:50 - 14:50) derslerini aynı anda seçip kaydedebildik.)
    - Dolu kontenjanda ssms üzerinden 1 kişilik yer açıp seçilebilir olduğu test edildi.
    - Çift sekme testi yapıldı başarılı. Aynı ders seçim ekranında 2 sekme açıldı ve birinde kredi limitini tamamlayacak şekilde ders eklendi diğer sekmeye hemen geçilip sayfa yenilenmeden (ilk işlem yapılmasaydı onaylanacak) kredide ders seçildi ve kredi aşımı hatası alındı sorun yok.
- Bootstrap Sürüm Düşürüldü
*Faz 6.3.5.1'deki Red Nedeni modalı (BR-15), BS5 ile uyumsuzdur Max stabilite için*

## *OPUS CHECKPOINT 3: Fix & Optimizasyon*

- Ortak/Enums.cs gereksiz kod bloğu silindi
- Ortak/EnumUzantilari.cs Güncellendi
- Filters/RolYetkiAttribute.cs güncellendi
- Controllers/OgrenciDersController.cs güncellendi
- Views/OgrenciDers/Secilenler.cshtml güncellendi
- SSMS üzerinden küçük değişiklikler yapıldı optimize edildi
- VS de edmx tablolarının birinde küçük değişiklik yapıldı
- Services/DersSecimServisi.cs Düzenlendi

# FAZ 6 — Danışman Paneli ve Onay Mekanizması

## 6.1 Danışman Dashboard / Öğrenci Listesi

- Services/OgretmenServisi.cs Güncellendi && ViewModels/OgretmenDashboardViewModel.cs  & Models/ViewModels/OgretmenDashboardViewModel.cs oluşturuldu. (Backend)
*Bir öğretmen hem ders verir hem de rehberlik yapar; bu iki rolü ekranda ayırdım*
- Controllers/OgretmenController.cs & Views/Ogretmen/Index.cshtml oluşturuldu
- LIVE TEST
    - öğrenci panelinde öğretmen indexine url ile gitmeye çalışıldı beklendiği gibi yetkisiz erişim hatası alındı
    - Danışman paneline girildi ve gerekli kontroller yapıldı
        - Yeni danışmanlar oluşturuldu ssms üzerinden ve eskileri güncellendi
    - Danışman ekranında sadece öğretmenlerden farklı olarak “**Sistemdeki İki Farklı Rolünüz”** kısmı olduğu ve link teyit edildi
    - Dersi onay bekleyen veya seçilen öğrenciler tablosu teyit edildi
        - arama ve filtreleme kısmı fixlendi

## 6.2 Danışan Listesi

- Models/ViewModels/DanisanOgrenciViewModel.cs & Views/Ogretmen/Danisanlarim.cshtml oluşturuldu && Services/OgretmenServisi.cs & Controllers/OgretmenController.cs &  Güncellendi 
*Danışmanın yalnızca kendi sorumluluğundaki öğrencileri listeleyen, her öğrencinin aktif dönemdeki ders durumunu özetleyen ve danışmanı doğrudan işlem yapacağı "Onay Paneli"ne yönlendiren ekranı oluşturmak.*
- Short LIVE TEST
    - Danışan listesi paneli yapılan değişiklikler üzerinde sorunsuz gözüküyor

## 6.3 Onay Paneli

- Models/ViewModels/OnayPaneliViewModel.cs & Services/OnayServisi.cs Oluşturuldu (Back)
*Danışmanın (veya yetkili Admin'in) sorumlu olduğu öğrencinin aktif dönemdeki ders seçimlerini detaylı kimlik ve kredi üst bilgisiyle görüntüleyip; tekil onay, gerekçeli ret ve toplu onay işlemlerini yönetebileceği onay altyapısını ve arayüzünü kurmak.*
- Controllers/OgretmenController.cs Güncellendi & Views/Ogretmen/OnayPaneli.cshtml Oluşturuldu (Front)
- Views/Ogretmen/OnayPaneli.cshtml & Controllers/AdminOgrenciController.cs Guncellendi
- LIVE TEST
    - Danışman öğrenci hesabından url kısmına danışanı olmadığımız öğrencinin (/Ogretmen/OnayPaneli?ogrenciId=X) ders onaylama ekranına gittiğimizde çıkmasını beklediğimiz uyarı çıktı
    - Danışman öğrencinin ders onaylama panelinde onaylama işlemleri denendi sorun yok
        - Deneme verileri (dersler ve onay bekleyen öğrenciler) eklendi
    - Öğrencinin bekleyen dersi reddedilme testi yapıldı başarılı
        - Red sebebi 10 karakter uzun olmalı çalışıyor
        - Öğrencinin kredisi düştü reddedince ve ilgili dersin dolu kontenjanı 1 düştü
    - toplu oay test edildi çalışıyor
    

# FAZ 7 — jQuery / AJAX Entegrasyonu

## 7.1 Ortak AJAX Altyapısı

- Filters/AjaxValidateAntiForgeryTokenAttribute.cs & Scripts/site.js Oluşturuldu && Views/Shared/_Layout.cshtml Güncellendi
*Sayfayı yeniden yüklemeye gerek kalmadan veri alışverişini hızlandırmak amacıyla; CSRF açıklarını, oturum düşme hatalarını ve mükerrer tıklamaları tek merkezden önleyen güvenli bir JavaScript/AJAX altyapısı kurduk.*
- LIVE TEST
    - Herhangi bir sayfada console belirli kod yazıldığında beklenilen mesaj alındı
        - **Amaç:** `App.ajaxGonder` fonksiyonu sunucuya AJAX ile veri yollarken (örneğin ders seçerken veya onaylarken), sunucu bu isteğin meşru kullanıcı tarafından yapıldığını doğrulamak için bir güvenlik anahtarı (`__RequestVerificationToken`) arar. Bunu test ettik
    - Console üzerinden bildirimler test edildi notify box lar çalışıyor.
    - Console üzerinden istek atıldı teyit edildi
        - **JavaScript Motoru Tanındı:** `site.js` dosyasının sayfaya hatasız yüklendiğini ve `App.ajaxGonder` fonksiyonunun tarayıcı tarafından başarıyla okunduğunu doğruladık.
        - **Sayfa Yenilenmeden İletişim Kuruldu:** Tarayıcının sayfayı baştan yüklemeye (refresh) gerek kalmadan, arka plandan sunucuya (`/Home/Index`) ulaşıp yanıt alabildiğini gördük.
        - **Güvenlik Mührü Otomatik Eklendi:** İstek sunucuya giderken az önce test ettiğimiz CSRF güvenlik token'ının otomatik olarak başlığa eklendiğini ve sunucunun isteği reddetmeden kabul ettiğini onayladık.
        - **Geri Dönüş Hattı (Callback) Çalıştı:** Sunucudan dönen cevabın JavaScript tarafında başarıyla yakalanıp işlenebildiğini (veri döngüsünün tam kapandığını) kesinleştirdik.

## 7.2 Ders Seçimi Ekranının AJAX’a Yükseltilmesi

- Controllers/OgrenciDersController.cs & Views/OgrenciDers/Sec.cshtml Güncellendi 
*Öğrencinin ders seçtiği ana ekranı sayfa yenilemesiz (SPA) bir yapıya kavuşturmak, "Seç" ve "Toplu Seç" işlemlerini arka planda yönetmek ve ders kontenjanlarını her 25 saniyede bir canlı (Polling) güncellemek.*
- LIVE TEST
    - Test etmek için öğrenci ders durumlarındaki veriler ssms üzerinden sql ile geçici değiştirildi
    - Öğrencinin ders seçimi sayfasında ders seçildiğinde sayfa yenilenmedi aynı ekranda işlem yapıldı seçim sonucunda beklenen sonuçlar alındı
    - Çakışan ders seçildi beklendiği gibi güncel uyarılar alındı
    - 3 ders seçildi toplu 2 si sorunsuz 1 i çakışan ders beklendiği gibi toplu ekleyince sorunsuzlar eklendi çakışan sonuncu eklenmedi
    - SSMS üzerinde sql ile bir dersin dolu kontenjanı denemelik arttırıldı, ders seçim ekranında o dersin kontenjan doluluğu sayfa hiç yenilenmeden 10 saniye içinde kendiliğinden otomatik değişti.

## 7.3 Onay Panelinin AJAX’a Yükseltilmesi

- Controllers/OgretmenController.cs & Controllers/OgretmenController.cs & Views/Ogretmen/OnayPaneli.cshtml Güncellendi 
*Danışman (ve Admin) onay panelindeki Tekil Onay, Gerekçeli Red ve Toplu Onay işlemlerini sayfa yenilenmesi olmadan (SPA) çalışan, anlık DOM güncellemeleri yapan modern bir yapıya geçirmek.*
- LIVE TEST
    - Danışman onayladığı zaman öğrencinin bekleyen dersini sayfa beklendiği gibi yenilenmeden onaylandı reflesh olmadı
    - Reddedildiği zaman bekeleyen ders red nedeni altta beliriyor sayfa reflesh olmadan reddedildikten sonra veriler güncellendi
    - Tüm bekleyenleri onayla fonksiyonu optimizasyonu test edildi sorun yok

## 7.4 Yardımcı AJAX İyileştirmeleri

- Controllers/AdminOgrenciController.cs & Views/AdminOgrenci/Ekle.cshtml & Views/AdminOgrenci/Index.cshtml Güncellendi
*Admin panellerindeki Öğrenci Ekleme formunda (Öğrenci No) form gönderilmeden anlık uygunluk kontrolü yapmak ve listeden öğrenci silme/pasifleştirme işlemini sayfa yenilenmeden tek tıkla halletmek.*
- LIVE TEST
    - admin öğrenci ekleme alanında var olan öğrencinin numarasını girdiğimizde anında post atmadan uyarı vermesi test edildi. Ayrıca numara uygunluğu da gözüküyor
        - önce bölüm seçiniz alanı bölüm seçiliyken de oluyordu fixlendi
        - postsuz uyarı sistemi çalışmıyordu fixlendi
    - Admin panelinden öğrenci pasife aldığımızda sayfa yenilenmeden işlemin gerçekleştiği ve veritabanında değiştiği teyit edildi

### EK

- 1 ders seçilip toplu onaylayınca hata veriyordu fixlendi

## FAZ UX — CHECK-up FIX

- 5 paket halinde front kısmı baştan sona güncellendi
    - **PAKET 1**
        
        1. Content\Site.css 2. Scripts\site.js 3. Views\Shared_Layout.cshtml 4. Views\Shared_NavbarPartial.cshtml 5. Views\Shared_MesajPartial.cshtml 6. Views\Shared_OnayModal.cshtml
        
    - **PAKET 2**
        
        7. Views\Hesap\Giris.cshtml 8. Views\Home\Index.cshtml 9. Views\Home\About.cshtml 10. Views\Home\Contact.cshtml 11. Views\Hata\YetkisizErisim.cshtml 12. Views\Hata\SayfaBulunamadi.cshtml 13. Views\Hata\SunucuHatasi.cshtml
        
    - **PAKET 3**
        
        14. Views\Ogrenci\Index.cshtml 15. Views\OgrenciDers\Sec.cshtml 16. Views\OgrenciDers\Secilenler.cshtml
        
    - **PAKET 4**
        
        17. Views\Ogretmen\Index.cshtml 18. Views\Ogretmen\Danisanlarim.cshtml 19. Views\Ogretmen\OnayPaneli.cshtml
        
    - **PAKET 5**
        
        20. Views\Admin\Index.cshtml 21. Views\AdminDonem\Index.cshtml 22. Views\AdminDonem\Ekle.cshtml 23. Views\AdminDonem\Duzenle.cshtml 24. Views\AdminBolum\Index.cshtml 25. Views\AdminBolum\Ekle.cshtml 26. Views\AdminBolum\Duzenle.cshtml 27. Views\AdminOgretmen\Index.cshtml 28. Views\AdminOgretmen\Ekle.cshtml 29. Views\AdminOgretmen\Duzenle.cshtml 30. Views\AdminOgretmen\Detay.cshtml 31. Views\AdminOgrenci\Index.cshtml 32. Views\AdminOgrenci\Ekle.cshtml 33. Views\AdminOgrenci\Duzenle.cshtml 34. Views\AdminOgrenci\Detay.cshtml 35. Views\AdminDers\Index.cshtml 36. Views\AdminDers\Ekle.cshtml 37. Views\AdminDers\Duzenle.cshtml 38. Views\Ogretmen\OnayPaneli.cshtml *(Paket 5 düzeltmesi — #19 ile aynı dosya, üzerine tekrar yazıldı)*
        
- FIX - UPDATE
    - Login kısmında admin için ayrı bir droplist elemanı vardı silindi
        - Views/Hesap/Giris.cshtml düzenlendi
    - Admin panelinde yeni öğrenci eklerken boş veya hatalı girildiğinde hata fırlatıyordu fixlendi
        - Views/AdminOgrenci/Ekle.cshtml & Controllers/AdminOgrenciController.cs düzenlendi
    - Admin panelinde yeni öğrenci ekleme alanında görüntüde ciddi ve bir çok sorun vardı fixlendi
        - Controllers/AdminOgrenciController.cs & Views/AdminOgrenci/Ekle.cshtml düzenlendi
    - Admin panelinde yeni öğretmen ekleme alanında görüntüde ciddi ve bir çok sorun vardı fixlendi
        - Models/ViewModels/OgretmenViewModel.cs & Services/OgretmenServisi.cs & Views/AdminOgretmen/Ekle.cshtml duzenlendi
    - Admin panelindeki tüm filtreleme sistemleri iyileştirildi
    - Admin panelindeki tüm filtreleme sistemlerine ajax uygulandı
    - Admin panelindeki filtreleme sistemleri backend hataları giderildi
    - Soldaki menü saklanabilir (toggle) hale getirildi. İyileştirildi
    - Admin paneli dönem ekleme düzenleme kısmında ders seçim tarihi dönem başlangıç tarihinden önce olmalı ayarlandı fixlendi
    - global renk düzenlemeleri ve sadeleştirmeler yapıldı
    - Logo ve sidebar düzenlendi
    - Danışman ders onay ekranındaki bekleyen-onaylanan kredi hesabı hatası düzeltildi.
    - Danışman olmayan öğretim görevlilerinde de çıkan 2 farklı rol paneli kaldırıldı. Sadece danışanı olan öğretim görevlilerinde çıkıyor
    - Mini ux düzenlemeleri yapıldı detaylılar en sona ertelendi

# FAZ 8 — log4net ve Global Hata Yönetimi

## 8.1 log4net Yapılandırmasının Tamamlanması

- SSMS’te sql ile log tablosu hazırlandı & ana dizine log4net.config oluşturuldu && Properties/AssemblyInfo.cs & Helpers/LogHelper.cs Güncellendi (adım bitince controller vs geçici değişiklikler geri alındı)
*Sistemdeki kritik hataları ve bilgileri hem veritabanına (tablo) hem de sunucu diskine (dosya) eşzamanlı kaydedecek profesyonel, çift kanallı bir loglama altyapısı kurmak.*
- LIVE TEST
    - GEÇİCİ Controllers/HomeController.cs log metotu oluşturulup /Home/LogTest ile tetiklendi log başarılı

## 8.2 Global Hata Yakalama Zinciri

- Filters/HataYakalaAttribute.cs oluşturuldu && Global.asax.cs & App_Start/FilterConfig.cs & web.config düzenlendi
*Sistemde oluşabilecek hiçbir hatanın kullanıcıya "Sarı Ölüm Ekranı (YSOD)" veya karmaşık kod yığınları (Stack Trace) olarak yansımamasını sağlamak.*
- LIVE TEST
    - Controller kısmında test amaçlı metot ekleyip tetiklendiğinde sistem hatasının ux uyumlu çıktığı ve loglara kaydedildiği teyit edildi
    - Aynı hata herhangi bir ekranda konsol üzerinden mini kodla tetiklenerek test edildi
    - Rasgele url ye giderek 404 hatası ve logu test edildi.

## 8.3 İşlem/Denetim Logu (Audit Log)

- SSSMS’te IslemLoglari tablosu kurluldu. & Services/AiLogDispatcher.cs Oluşturuldu. & Helpers/DenetimHelper.cs Güncellendi 
*Kullanıcıların gerçekleştirdiği kritik iş ve domain olaylarını (giriş, ders seçimi, onay/red, yetkisiz erişim denemeleri) anlamlandırılmış yapılandırılmış veri (Structured Payload) formatında veritabanına ve bellek içi kuyruğa (In-Memory Buffer) kaydetmek.*
- SSMS üzerinden islemloglarına yeni değerler eklendi & Helpers/DenetimHelper.cs güncellendi &
- LIVE TEST
    - (FIX) HesapController.cs & enums.cs güncellendi
    - Yanlış şifre denendiğinde güncellenmiş olan sql tablosu değerleri test edildi

## 8.4 Güncellenmiş Mimari: Gizli Geliştirici Sandbox & AI Konsolu

- Controllers/DevSandboxController & Views/DevSandbox/Index.cshtml & oluşturuldu
*Surpriz okuyucu rolü*
- LIVE TEST
    - url gidildi 2 dosya da temel haliyle çalışıyor

# FAZ 9 — Concurrency, Transaction ve Güvenlik Sertleştirmesi

## 9.1-9.2 Yarış Durumu (Race Condition) Probleminin Uygulanması

- Services/DersSecimServisi.cs Güncellendi 
*İki farklı öğrencinin milisaniyeler içinde kontenjanı sadece "1" kalan bir dersi seçmeye çalışması durumunda oluşabilecek "Kontenjan Aşımı" zafiyetini (Race Condition) tespit etmek ve mimari çözüm planını oluşturmak.:*
- LIVE TEST: 9.3

## 9.3 Doğrulama (Kanıt Üretme)

- LIVE TEST
    - 0 id li ders güncellendi test için.
    - 2 farklı öğrenci 2 farklı tarayıcıdan açıldı
    - Her iksinde de 1 saniyeden az sürede aynı ders seçildi
        - Sonuç: ilkinde ekledi ikincide anında beklenen hatayı verdi (az önce doldu)
    - SQL sorgusu yapıldı dolu kontenjan beklendiği gibi 1 arttı test başarılı.

## 9.4 Genel Güvenlik Sertleştirme Kontrol Listesi

- Web.config & Controllers/HesapController.cs Güncellendi 
*Sistemin HTTP başlıklarını (Headers), oturum yönetimi (Session Fixation) ve önbellek (Cache) mekanizmalarını güvenlik standartlarına (OWASP) uygun hale getirmek; hata sayfalarını gizleyerek (customErrors) saldırganlara sistem mimarisi hakkında bilgi (Stack Trace) sızmasını engellemek.*
- LIVE TEST
    - Kullanıcı giriş yapınca çıkış yaptıktan sonra geri tuşuna basınca panele tekrar atıyordu front olarak da olsa fixlendi (saliselik görünebilir ama login ekranına atıyor artık geri de desen)
        - App_Start/FilterConfig.cs & _Layout.cshtml güncellendi
    - HTTP Güvenlik Başlıkları güvenli gözüktüğü test edildi. Sunucunun tarayıcıya ilettiği görünmez güvenlik zırhını (HTTP Yanıt Başlıklarını) doğrulandı
        - login→f12→network + reflesh page (F5)→localhost→headers:
            - `X-Frame-Options: SAMEORIGIN` göründü OK.
            - `X-Content-Type-Options: nosniff` göründü OK.
            - `X-Powered-By: ASP.NET` gizlenmiş görünmedi OK.
    - URL testi yapıldı sorun yok

## 9.5 FAZ 8, 9 VE 11'E ERTELENENLER (UX, GÜVENLİK VE BELGELEME)

- Controllers/HesapController.cs Güncellendi 
*Giriş anında oturum kimliğinin (Session ID) sadece içeriğini temizlemek yerine ASP.NET seviyesinde tamamen yeni bir ID ile yeniden üretilmesini sağlamak*

## *OPUS CHECKPOINT 4: Geçmiş Check-Up ve Senaryo testleri*

## C4.1 Denetim (Audit) ve Loglama Motorunun Onarımı

- Controllers/HesapController.cs (x2) & Controllers/BaseController.cs & Helpers/DenetimHelper.cs (x2) & SSMS + .edmx VS & Services/DersSecimServisi.cs & Güncellendi 
*loglama altyapısını ayağa kaldırmak; hatalı yönlendirmeleri, tutarsız RAM/DB kayıtlarını ve yutulan güvenlik alarmlarını kalıcı olarak çözmek.*
- LIVE TEST
    - Yanlış kullanıcı adı ve şifreyle girilip işlemlogları sql sorgusu yapıldı kullaniciid ve rol id beklendiği gibi null ve açıklama doğru
    - Doğru kullanıcıyla giriş yapılıp işlemlogları sql sorgusu yapıldı rolid ve kullanici id doğru ayrıca açıklama yeterli
    - Çıkış yapılıp islemlogları sql sorgusu yapıldı sorun yok
    - Öğrenci ders onayı bekleyen dersi bıraktı islemloglari sql sorgusu yapıldı sorun yok

## C4.2 Güvenlik ve Oturum (Session) Sertleştirmesi

- Controllers/DevSandboxController.cs & Controllers/HesapController.cs & Controllers/BaseController.cs Güncellendi && Helpers/GirisHizSiniri.cs Oluşturuldu 
*Sistemi yetkisiz erişimlere, oturum çalma (session fixation) ve kaba kuvvet (brute-force) saldırılarına karşı endüstri standartlarında korumak; kilitlenen veya pasife alınan hesapların oturumlarını anında sonlandırmak.*
- LIVE TEST
    - sandbox testinden sonra tekrar derlenene kadar login olmuyor fixlendi (HesapController.cs Güncellendi)
    - login ekranında ve giriş yaptıktan sonraki console→applications→cookies kısmından [asp.net](http://asp.net) id değişimi kontrol edildi sorun yok
    - Bruteforce denendi en başta ayarlanan 5 girişe 15 dakika yasak net çalışıyor log düştü ayrıca
    - 2 tarayıcı açık biri admin diğeri öğrenci. admin o öğrenciyi pasife aldı ve öğrenci paneli 60 saniye içinde hiçbir işlem yapmadığı için herhangi bir butona basınca logine attı. islemloglari "Pasifleştirilmiş kullanıcının aktif oturumu sonlandırıldı.” yazdı. 
    *AMAÇ: Pasife alınan öğrencinin aktif gibi işlem yapmasını engellemek*
        - pasife alınan öğrenci tekrar giriş yapamıyordu aktif olana kadar yanlış kullanıcı adı şifre hatası veriyordu fixlendi. Artık pasif kullanıcı girmeye çalıştığında hesabınız pasife alınmıştır uyarısı çıkıyor.

## C4.3 İş Kuralları (Business Logic) ve Veri Bütünlüğü

- Services/OgrenciServisi.cs & Services/DersServisi.cs & Services/OnayServisi.cs & Services/DonemServisi.cs & Controllers/AdminDonemController.cs & Services/DersSecimServisi.cs Güncellendi
*Sistemin kalbindeki iş kurallarını (Business Rules) manipülasyonlara ve geçmişe dönük değişikliklere karşı sızdırmaz hale getirmek.*
- LIVE TEST
    - **Aktif bir öğrenci ders seçimi yaptığında o dersin kontenjanı 1 arttı. Admin ise bu ders seçimi yapan öğrenciyi pasife aldığında ders kontenjandan düşmesi gerekti. Pasife alınan öğrencilerin derslerinin kontenjanı pasif öğrenci kadar düşmeli. Fixlendi
        - Controllers/AdminOgrenciController.cs → PasiflestirAjax güncellendi
    - Bir öğrenci dersi seçtiğinde dersi onaylanmayınca admin o dersi onaylanan olmasa bile 1 bekleyen olsa bile iptal ettiğinde bu duruma özel uyarı çıkıyor pasive alamıyor.
    - Aktif onaylanan veya bekleyen öğrencisi olan derslerin bölüm ve döneminin değiştirilemediği duruma özel hata verdiği teyit edildi
    - Öğrenci bekleyen dersi bıraktığında 0 beklemeyle anlık bıraktığı teyit edildi, log kontrol edildi.

## C4.4 Kod Temizliği, Hata Yönetimi ve UX

- Controllers/HesapController.cs & Services/DonemServisi.cs & Services/BolumServisi.cs & Ortak/EnumUzantilari.cs & Controllers/OgrenciDersController.cs & Global.asax.cs & App_Start/FilterConfig.cs & Güncellendi && Controllers/HomeController.cs & Views/Home Silindi
*Projeyi gizli hatalardan, "ölü" (kullanılmayan) kodlardan ve kötü kullanıcı deneyiminden (UX) arındırarak temiz, hatasız ve kurumsal düzeyde bir kod tabanına ulaşmak.*
- LIVE TEST
    - admin panelinde aynı dönem koduyla dönem eklendiğinde hata teyit edildi
    - akademisyen panelinde ders seçimi yapan öğrencilerin duruma göre renkleri olduğu teyit edildi
    - Silinen sayfalara url ile girildi 404 veriyor beklendiği gibi

# FAZ 10 — TEMP Dummy Data Üretimi

- SSMS üzerinden sql ile test verileri dikkatli şekilde temizlendi. TÜM şifreler “ydcu1234” olarak değiştirildi (GLOBAL)
- SSMS üzerinden 10 bölüm 3 dönem eklendi.
- SSMS üzerinden her bölüme 5 er tane olacak şekilde 50 öğretim görevlisi eklendi.
- SSMS üzerinden 3 partta 500 öğrenci eklendi her bölüm 50 öğrenci.
- SSMS üzerinden 2 partta 200 ders eklendi. her bölüm ortalama 20-25 ders
- Sistem doğallaşması için veriler düz sayılardan küsüratlara çekildi.
- Panellerden veriler kontrol edildi.
- VERILER proje sonunda sıfırlanıp planlamayla çok daha iyi gerçekçi verilerle değiştirilecek

# ────୨ৎ────EXTRA ────୨ৎ────

# ⫘⫘⫘⫘ BACKEND ⫘⫘⫘⫘

## BAĞIMSIZ

- Services/OgrenciServisi.cs & Controllers/AdminOgrenciController.cs & Views/AdminOgrenci/Ekle.cshtml Güncellendi && SQL code run.
*Bölüm ve sınıf (1, 2, 3, 4. Sınıf) seviyesine göre sınıf danışmanını (koordinatörünü) belirleyen mantığı veritabanı şemasını değiştirmeden servis ve controller katmanına entegre etmek.*
    - LIVE TEST: SQL sorgusu yapıldı ve öğrenci ekleme panelinde danışmanların hangi sınıfta olduğu admine gösterildi.
- Models/ViewModels/OgrenciViewModel.cs & Controllers/AdminOgrenciController.cs & Views/AdminOgrenci/Ekle.cshtml Güncellendi
*Öğrenci ekleme alanında öğrenci no girişine kurallar getirildi*
    - LIVE TEST: Panel doğruluğu ve özel hata verdiği teyit edildi.
- 

> 
> 

# ༻❁༺ ˎˊ FRONTEND-UX ˊˎ༻❁༺

## Bağımsız

- Views/AdminOgrenci/Duzenle.cshtml düzenlendi
*öğrenci düzenleme panelinde öğrenci no kısmında harf yazınca bu zaten kullanılıyor diyordu fixlendi*