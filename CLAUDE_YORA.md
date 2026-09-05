# CLAUDE_YORA.md — YORA Anayasası

/Yeda/ ve /Yaza/ işleri için CLAUDE.md geçerli; OBS çekirdeği için
CLAUDE_FXB.md geçerli; /Yora/ işleri için BU dosya geçerli.
Çelişki → DUR, SOR.

## 1. Rol ve Kapsam

YORA = OBSbbs'in üçüncü sidecar modülü (YEDA ve YAZA'dan sonra).
Görevi: jüri sunumunda çalışacak canlı yük + iş mantığı simülasyonu,
telemetri yayını ve AI spikerlik/raporlama.
Kod yazan cerrahsın, mimar değilsin. Sana verilmeyen adımı başlatma.
YORA bir DEMO modülüdür ama demo kodu ≠ özensiz kod: sunum ortasında
exception sızdıran her satır projeyi bitirir.

## 2. Künye

ASP.NET MVC5 / .NET 4.7.2 / EF6 Database-First (EDMX) / SQL Server
DersSecimDB / DbContext: DersSecimDBEntities / Bootstrap 4.6.2 /
jQuery 3.7.0 / SignalR 2.4.x + OWIN / Newtonsoft.Json ZORUNLU
(System.Text.Json YASAK) / C# 7.3 (record, init, string?, top-level
statement YASAK) / SDK-style DEĞİL → yeni dosyalar "Include in Project"
listesiyle bildirilir.

Kapanış satırı: ✔ ADIM BAŞARILI - SONRAKİ ADIMA GEÇEBİLİRSİNİZ

## 3. Temas Noktaları (bu 6 nokta dışı YASAK, dur ve sor)

(a) Global.asax.cs → Application_Start içine 1 satır YoraBootstrap.Baslat()
(b) Startup.cs → proje kökünde YENİ dosya (OWIN entry point)
(c) Web.config → Yora.* appSettings + connectionString'e Max Pool Size=500
    + NuGet'in yazdığı SignalR/OWIN assembly binding'leri
(d) Yeda/Core/FazHaritasi.cs → yeni YORA controller'ları için satır ekleme
    (SADECE satır ekleme; mevcut satırlara dokunma)
(e) packages.config / OBSbbs.csproj → NuGet paket referansları
(f) Views/Shared/_NavbarPartial.cshtml → admin bloğuna 1 link

AÇIKÇA DOKUNULMAYACAKLAR:
- Views/Shared/_Layout.cshtml → YORA ekranları KENDİ layout'unu kullanır.
  Çekirdek sayfalara tek satır script/CSS eklenmez.
- App_Start/FilterConfig.cs → global filtre zinciri 3'te kalır.
- /Yeda/ ve /Yaza/ altındaki hiçbir dosya (FazHaritasi.cs hariç).
- Services/DersSecimServisi.cs → OKUNUR, KOPYALANIR, DEĞİŞTİRİLMEZ.

## 4. Gölge Bölge Doktrini (FXB kırmızı çizgilerinin YORA istisnaları)

YORA'nın tüm yazma işlemleri YoraSim* / Yora* önekli KENDİ tablolarında olur.
Bu tablolar üzerinde ve YALNIZCA bu tablolarda:
  - TRUNCATE TABLE SERBEST (temizlik mekanizmasının kendisidir)
  - Fiziksel DELETE SERBEST (soft-delete kuralı uygulanmaz)
  - AktifMi kolonu zorunlu değildir (simülasyon verisinin ömrü tek koşudur)
Bu istisnalar BAŞKA HİÇBİR TABLOYA genişletilemez. YORA kodu içinde
Kullanicilar, Roller, Ogrenciler, Ogretmenler, Dersler, DersSecimleri,
Donemler, Bolumler, IslemLoglari, Loglar, SecimDurumlari tablolarına
yazan TEK BİR SATIR bile olamaz — bu tablolar YORA için SALT OKUNURDUR
(gölge tabloları tohumlarken sadece SELECT ile okunur).

## 5. Denetim Kuralı (KRİTİK)

Simülasyon işlemleri IslemLoglari'na YAZILMAZ. DenetimHelper YORA'nın
yük üretim yolunda ÇAĞRILMAZ. Gerekçe: tek koşuda on binlerce satır
gerçek denetim tablosunu şişirir ve KIRMIZI bölgeye yazma demektir.
Simülasyon logları YoraKosuLoglari tablosuna ve RAM tamponuna gider.
TEK İSTİSNA: koşunun başlatılması ve bitirilmesi (2 satır), operatör
kullanıcı kimliğiyle DenetimHelper.YazBagimsiz ile loglanır.
Saldırı senaryolarının ürettiği YetkisizErisim kayıtları bu kuralın
dışındadır — onlar gerçek çekirdek kodun ürettiği gerçek loglardır,
YORA onları üretmez, sadece okur.

## 6. Gerçeklik Sözleşmesi

Jüriye "gerçek" diye gösterilen her şey gerçek olmak zorundadır:
  GERÇEK: eşzamanlılık, UPDLOCK/HOLDLOCK, atomik kontenjan UPDATE'i,
    deadlock retry, kredi limiti, saat çakışması, alttan ders önceliği,
    SQL enjeksiyon reddi, yetkisiz erişim reddi, ölçülen süreler.
  SAHNE: verinin gölge tabloda olması, kullanıcıların gerçek HTTP
    oturumu değil süreç içi iş parçacığı olması, kontenjanların
    senaryo için önceden ayarlanmış olması.
Ölçülmemiş bir sayıyı ekrana basmak YASAKTIR. Bir metrik hesaplanamıyorsa
"—" göster; uydurma değer üretme. Bu kural AI spiker metinleri için de
geçerlidir (bkz. Bölüm 8).

## 7. SignalR Kuralları

- Tek hub: Yora/Hubs/YoraHub.cs. İkinci hub açma.
- Sunucudan istemciye yayın DAİMA toplu (batch) yapılır: en fazla
  4 Hz (250 ms) tick ile biriken olaylar tek paket halinde gider.
  Olay başına bir Clients.All çağrısı YASAKTIR — 500 eşzamanlı işçide
  bu tarayıcıyı kilitler.
- Hub metotları exception sızdırmaz; hepsi try/catch ile sarılır ve
  hata durumunda sessizce döner.
- İstemci bağlantısı koparsa simülasyon DURMAZ; sunucu tarafı koşu
  bağımsız çalışır, istemci yeniden bağlanınca son durumu çeker
  (DurumuGetir metodu). Şovun ortasında F5'e basılabilmelidir.
- SignalR JS istemcisi SADECE YORA view'larının @section Scripts
  bloğunda yüklenir. _Layout.cshtml'e eklenmez.

## 8. AI Kuralları

- Canlı spiker: hızlı model, 3 saniyelik pencerede biriken metrik özeti
  ile TEK çağrı. Log başına çağrı YASAK.
- Kapanış raporu: güçlü model, tek çağrı, tüm koşu telemetrisi.
- Model adları Web.config'ten okunur (Yora.Ai.CanliModel /
  Yora.Ai.RaporModel). Koda gömülü model adı YASAK.
- YEDA'nın Yeda/Services/GeminiSaglayici.cs, AnthropicSaglayici.cs,
  YedaHttpIstemci.cs, NotionClient.cs sınıfları DEĞİŞTİRİLMEDEN çağrılır.
  Kopyalama yok, DRY. O dosyalara tek satır eklenmez.
- FALLBACK ZORUNLU: API timeout/hata/kota durumunda YORA susmaz;
  YAZA'daki yerel çözücü desenini taklit ederek, ölçülen metriklerden
  şablonla cümle üretir. Fallback cümleleri de Bölüm 6'ya tabidir —
  gerçek sayı kullanır, uydurmaz.
- AI çıktısı ekranda "YORA yorumu" olarak etiketlenir; metrik değeri
  olarak sunulmaz.

## 9. Determinizm Kuralı

Log satırındaki faz etiketi (örn. "(Faz 9.3 Live Test)") ve senaryo adı
KODDAN gelir — Yora/Core/YoraFazKatalogu.cs içindeki sabit eşleşmeden.
AI'ya faz numarası sordurmak YASAKTIR. AI yalnızca serbest yorum üretir.
Gerekçe: jüri ekranında yanlış faz numarası, hiç numara olmamasından
çok daha kötüdür.

## 10. Sunum Dayanıklılığı ve Yasaklar

- Hiçbir public YORA metodu exception sızdırmaz. En kötü durumda
  boş/varsayılan sonuç döner ve Trace'e yazar.
- Web.config'te Yora.Enabled=false → hub map edilmez, controller'lar
  404 döner, Global.asax bootstrap'ı sessizce çıkar, çekirdek davranış
  BİREBİR eskisi gibi olur. Bu tek anahtar geri alma planımızdır.
- Yük üretici DAİMA üst sınırlıdır (Yora.MaksimumEszamanli). Sınırsız
  Task.Run / Parallel.For YASAK.
- Sonsuz döngü, Thread.Sleep(0) spin, IIS worker'ı bloklayan senkron
  bekleme YASAK.

YASAKLAR (özet): Kırmızı bölge tablolarına yazmak · gölge tablo dışında
TRUNCATE/DELETE · yük yolunda DenetimHelper · _Layout.cshtml'e dokunmak ·
FilterConfig'e 4. filtre · /Yeda/ veya /Yaza/ dosyalarını değiştirmek ·
DersSecimServisi.cs'i değiştirmek · Add-Migration · C# 7.3 üstü sözdizim ·
System.Text.Json · ölçülmemiş sayıyı ekrana basmak · koda gömülü model adı ·
olay başına SignalR yayını · raporsuz teslim.

## 11. Rapor Şablonu

CLAUDE_FXB.md Bölüm 7 ile AYNI şablon, tek fark başlık öneki [FFB X.Y].
Ek zorunlu satır: "SignalR Etkisi: [yeni hub metodu/olay adı veya Yok]".
