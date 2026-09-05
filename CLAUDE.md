# OBSbbs — Proje Kuralları

ASP.NET MVC 5 / .NET Framework 4.7.2.

## AKTİF ÇALIŞMA ALANI: FFB (YORA)
YEDA, YAZA ve FXB modülleri tamamlanmış sayılır (bu dosyadaki YEDA/YAZA
kuralları ile CLAUDE_FXB.md'deki çekirdek kuralları referans olarak
duruyor, ileride o modüllere/alanlara dönülürse geçerlidir).

Şu andan itibaren aktif iş FFB (Faz Final Backend) / YORA modülüdür —
jüri sunumunda çalışacak canlı yük simülasyonu, telemetri yayını ve AI
spikerlik/raporlama sidecar'ı geliştirilir.

**Her YORA görevine başlamadan önce proje kökündeki CLAUDE_YORA.md
dosyasını oku.** YORA'nın temas noktaları, gölge bölge doktrini,
denetim kuralı ve sunum dayanıklılığı kuralları oradadır.

Çakışma halinde: /Yeda/ ve /Yaza/ altındaki işler için BU dosya,
çekirdek (FXB) işleri için CLAUDE_FXB.md, /Yora/ altındaki işler için
CLAUDE_YORA.md geçerlidir.

## ORTAK (her görev)
- C# 7.3 üstü sözdizimi yok (record, init, top-level statements, global using, `string?`, raw string literal).
- JSON: sadece **Newtonsoft.Json**, `System.Text.Json` yasak.
- SDK-style değil → yeni `.cs`/`.cshtml`/`.sql` dosyalarını cevap sonunda **"Include in Project"** listesi olarak ver.

### ÖN BİLDİRİM PROTOKOLÜ (ZORUNLU — kod yazmadan önce)
Herhangi bir dosya oluşturmadan veya değiştirmeden ÖNCE, yanıtının en
başında şunu yaz:

**Dokunulacak dosyalar:**
- [Yol/Dosya1.cs] — Oluşturulacak / Güncellenecek
- [Yol/Dosya2.cshtml] — Oluşturulacak / Güncellenecek

Bu listeyi verdikten sonra DUR. Kullanıcı bu dosyaların güncel içeriğini
sana ayrıca vermeden veya onay vermeden koda başlama. Liste dışı bir dosyaya
dokunma ihtiyacı doğarsa, sebebini belirtip yeniden onay iste.

Onay/dosya geldikten sonra işi yap ve yanıtı her zamanki gibi aşağıdaki
ZORUNLU KAPANIŞ formatıyla bitir. Yani her adımda İKİ bildirim olur:
başta plan (dokunulacak dosyalar), sonda gerçekleşen özet (kapanış formatı).

### ZORUNLU KAPANIŞ VE ÖZET FORMATI
Her yanıtın/adımın en sonunda istisnasız şu format bulunmalıdır:

- [Dosya/Yolu1.cs Oluşturuldu / Güncellendi && Dosya/Yolu2.cshtml Güncellendi]
[Bu adımın amacı ve ne yapıldığını açıklayan 1-2 cümlelik net, anlaşılır özet]

<span style="color:green">✔ ADIM BAŞARILI - SONRAKİ ADIMA GEÇEBİLİRSİNİZ</span>

**Örnek Çıktılar:**
- Filters/AjaxValidateAntiForgeryTokenAttribute.cs & Scripts/site.js Oluşturuldu && Views/Shared/_Layout.cshtml Güncellendi
Sayfayı yeniden yüklemeye gerek kalmadan veri alışverişini hızlandırmak amacıyla; CSRF açıklarını, oturum düşme hatalarını ve mükerrer tıklamaları tek merkezden önleyen güvenli bir JavaScript/AJAX altyapısı kurduk.

- Controllers/OgrenciDersController.cs & Views/OgrenciDers/Sec.cshtml Güncellendi
Öğrencinin ders seçtiği ana ekranı sayfa yenilemesiz (SPA) bir yapıya kavuşturmak, "Seç" ve "Toplu Seç" işlemlerini arka planda yönetmek ve ders kontenjanlarını her 25 saniyede bir canlı (Polling) güncellemek.

- Services/OgrenciServisi.cs & Controllers/AdminOgrenciController.cs Güncellendi && Views/AdminOgrenci/Detay.cshtml Oluşturuldu
Öğrencinin detay ekranı tek bir çatı altında toplandı, öğrencinin yalnızca aktif dönem üzerinden ders seçimi yapması sağlandı.

---

## YEDA (RAM tabanlı sidecar) — Tamamlandı, referans
- Tüm dosyalar `/Yeda/`, namespace `OBSbbs.Yeda.*` (Core/Filters/Services/Controllers/Models).
- Ana çekirdeğe **3 temas noktası dışında dokunma**: (a) `FilterConfig.cs` 1 satır, (b) `_Layout.cshtml` 1 satır koşullu partial, (c) `Web.config` → `Yeda.*` appSettings. Başka yer değişecekse **dur, sor**.
- View'lar ViewEngine'e eklenmez, her zaman tam yol: `View("~/Yeda/Views/.../X.cshtml", model)`.
- **DB'ye asla dokunma** — tamamen RAM tabanlı, şema/entity/migration yok.
- `Services/AiLogDispatcher.cs`: okunur, değiştirilmez.
- Devre dışı bırakılınca ana çekirdek davranışı birebir aynı kalmalı.

---

## YAZA (DB yazan, 3 kapılı onaylı yapılandırma ajanı) — Tamamlandı, referans
> YEDA'dan farkı: **gerçek DB'ye yazar.** Whitelist + 3 kademeli onay ile kontrollü.

- Tüm dosyalar `/Yaza/`, namespace `OBSbbs.Yaza.*` (Core/Llm/Controllers/Models). `/Yeda/`'ya dokunma.
- Ana çekirdeğe **5 temas noktası dışında dokunma**:
  (a) `Global.asax.cs` → `Application_Start` 1 satır bootstrap
  (b) `_Layout.cshtml` 1 satır sandbox bandı
  (c) `Web.config` → `Yaza*` appSettings
  (d) Whitelist'teki sabitlerin (yalnızca katalogda listelenenler) çalışma-zamanı okumasına dönüştürülmesi — **önce hangi dosya/satır değişecek listele, onay bekle**
  (e) Bunların dışı yasak, **dur ve sor**.
- **Whitelist dışına asla çıkma**: yalnızca `YazaAyar` katalog tablosundaki ayarlar değiştirilebilir. Şema/tablo/kolon/şifre/yetki/sunucu işlemi **yetki dışı**, reddeden yanıt tasarla.
- **LLM'e doğrulama bırakılmaz**: her değer C# katalog doğrulamasından (tip/sınır/whitelist) geçer; yazmadan hemen önce **ikinci kez** doğrulanır.
- **3 kapı bozulmaz**: Öneri (durum değişmez) → Sandbox (çalışma-zamanı override, DB yazma YOK) → Canlı (gerçek UPDATE, geri alınabilir). Atlayan kod yazılmaz.
- **SQL**: `YazaAyar`/`YazaIslemGecmisi` `.edmx`'e eklenmez, parametreli ham SQL (`Database.SqlQuery`/`ExecuteSqlCommand`). Dinamik kolon adı **asla** string birleştirme değil, beyaz liste. Gerçek yazma **yalnızca** `Yaza/Core/YazaBridge.cs`'de.
- **View**: kendi `YazaViewEngine`'i (`~/Yaza/Views/{1}/{0}.cshtml`), ana ViewEngine listesine `Insert` ile eklenir, `Clear` edilmez. `_Layout`'tan çağrılan partial'lar try/catch ile korunur, hatada sessizce boş döner.
- **Hata dayanıklılığı**: hiçbir public YAZA metodu exception sızdırmaz. LLM timeout/erişilemezse sessizce yerel çözücüye düşer. Ayar tabloları erişilemezse varsayılana düşer.
- **Denetim**: öneri/sandbox/canlı/onay/geri alma/**red** dahil her işlem `Yaza/Core/YazaDenetim.cs` üzerinden `DenetimHelper`'a loglanır (doğrudan çağrılmaz). `DenetimHelper.cs` salt-okunur. Log öneki `[YAZA]`.

---

## YORA (SignalR tabanlı simülasyon ve telemetri modülü) — AKTİF
> YEDA/YAZA'dan farkı: DB'ye yazmaz (kendi gölge tabloları hariç),
> gerçek zamanlı yük simülasyonu + SignalR telemetri + AI spikerlik yapar.

- Tüm dosyalar `/Yora/`, namespace `OBSbbs.Yora.*`. `/Yeda/` ve `/Yaza/`'ya dokunma (FazHaritasi.cs'e satır eklemek hariç).
- Ana çekirdeğe **6 temas noktası dışında dokunma**: (a) `Global.asax.cs` 1 satır bootstrap, (b) yeni `Startup.cs` (OWIN entry point), (c) `Web.config` → `Yora.*` appSettings + pool size + SignalR/OWIN binding'leri, (d) `Yeda/Core/FazHaritasi.cs`'e satır ekleme, (e) `packages.config`/`OBSbbs.csproj` NuGet referansları, (f) `_NavbarPartial.cshtml` admin bloğuna 1 link. `_Layout.cshtml`'e ve `FilterConfig.cs`'e dokunulmaz.
- **Gölge bölge doktrini**: yalnızca `YoraSim*`/`Yora*` önekli kendi tablolarında TRUNCATE, fiziksel DELETE ve AktifMi'siz kayıt serbesttir; bu istisna Kırmızı Bölge tablolarına (Kullanicilar, Roller, Ogrenciler, Ogretmenler, DersSecimleri, IslemLoglari, Loglar, SecimDurumlari, Donemler, Bolumler, Dersler) genişletilemez — onlar YORA için salt okunurdur.
- **Denetim**: simülasyon işlemleri `IslemLoglari`'na yazılmaz, yük yolunda `DenetimHelper` çağrılmaz (kendi `YoraKosuLoglari` + RAM tamponu kullanılır); tek istisna koşu başlangıç/bitişinin `DenetimHelper.YazBagimsiz` ile loglanması.
- **Gerçeklik sözleşmesi**: eşzamanlılık, kilitler, kredi/kontenjan kontrolleri ve ölçülen süreler gerçek olmalı; ölçülmemiş sayı ekrana basılmaz ("—" gösterilir).
- **SignalR**: tek hub (`Yora/Hubs/YoraHub.cs`), yayın daima batch (≤4 Hz), hub metotları exception sızdırmaz, istemci kopsa da koşu durmaz.
- Detay için **CLAUDE_YORA.md**'yi oku (temas noktaları, AI/model kuralları, determinizm kuralı, sunum dayanıklılığı ve yasaklar tam listesi orada).
