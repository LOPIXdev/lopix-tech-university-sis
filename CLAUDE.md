$claudeMd = @'
# OBSbbs — Proje Kuralları

ASP.NET MVC 5 / .NET Framework 4.7.2.

## AKTİF ÇALIŞMA ALANI: FXB
YEDA ve YAZA modülleri tamamlanmış sayılır (bu dosyadaki YEDA/YAZA kuralları
sadece ileride o modüllere dönülürse geçerlidir, referans olarak duruyor).

Şu andan itibaren tüm görevler FXB (Faz Extra Backend) kapsamındadır —
ana OBS çekirdeğinde not sistemi, GNO, müfredat, ders seçim kuralları veya
yeni admin ekranları geliştirilir.

**Her FXB görevine başlamadan önce proje kökündeki CLAUDE_FXB.md dosyasını
oku.** Çekirdek geliştirmenin kırmızı çizgileri, veritabanı protokolü ve
güncel kod gerçekleri oradadır. DersSecimServisi.cs'e dokunan adımlarda
ayrıca CLAUDE_FXB_REFERANS.md Bölüm R2'yi de oku.

Çakışma halinde: /Yeda/ ve /Yaza/ altındaki işler için BU dosya,
çekirdek (FXB) işleri için CLAUDE_FXB.md geçerlidir.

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
'@

Set-Content -Path "C:\BERK\staj.projefux\OBSbbs\CLAUDE.md" -Value $claudeMd -Encoding UTF8