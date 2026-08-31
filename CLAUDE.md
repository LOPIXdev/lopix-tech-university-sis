# OBSbbs — YEDA & YAZA Kuralları

ASP.NET MVC 5 / .NET Framework 4.7.2. Kurallar bağlayıcıdır. YEDA ve YAZA birbirine dokunmaz, birbirini referans almaz.

## HANGİ KURAL SETİ GEÇERLİ?
Bu dosya YEDA ve YAZA modüllerinin kural setidir.
Bir görev FXB (Faz Extra Backend) kapsamındaysa — yani ana OBS çekirdeğinde
not sistemi, GNO, müfredat, ders seçim kuralları veya yeni admin ekranları
geliştiriliyorsa — bu dosya YETERLİ DEĞİLDİR.
O durumda önce proje kökündeki CLAUDE_FXB.md dosyasını oku; çekirdek
geliştirmenin kırmızı çizgileri, veritabanı protokolü ve güncel kod
gerçekleri oradadır.
Çakışma halinde: /Yeda/ ve /Yaza/ altındaki işler için BU dosya,
çekirdek (FXB) işleri için CLAUDE_FXB.md geçerlidir.

## ORTAK (her iki modül)
- C# 7.3 üstü sözdizimi yok (record, init, top-level statements, global using, `string?`, raw string literal).
- JSON: sadece **Newtonsoft.Json**, `System.Text.Json` yasak.
- SDK-style değil → yeni `.cs`/`.cshtml`/`.sql` dosyalarını cevap sonunda **"Include in Project"** listesi olarak ver.
- Kapanış: her başarılı adımın sonuna tek satır ekle:
  `\x1b[32m✔ ADIM BAŞARILI - SONRAKİ ADIMA GEÇEBİLİRSİNİZ\x1b[0m`
  (Markdown/ANSI desteklemiyorsa: `<span style="color:green">✔ ADIM BAŞARILI - SONRAKİ ADIMA GEÇEBİLİRSİNİZ</span>`)

---

## YEDA (RAM tabanlı sidecar)
- Tüm dosyalar `/Yeda/`, namespace `OBSbbs.Yeda.*` (Core/Filters/Services/Controllers/Models).
- Ana çekirdeğe **3 temas noktası dışında dokunma**: (a) `FilterConfig.cs` 1 satır, (b) `_Layout.cshtml` 1 satır koşullu partial, (c) `Web.config` → `Yeda.*` appSettings. Başka yer değişecekse **dur, sor**.
- View'lar ViewEngine'e eklenmez, her zaman tam yol: `View("~/Yeda/Views/.../X.cshtml", model)`.
- **DB'ye asla dokunma** — tamamen RAM tabanlı, şema/entity/migration yok.
- `Services/AiLogDispatcher.cs`: okunur, değiştirilmez.
- Devre dışı bırakılınca ana çekirdek davranışı birebir aynı kalmalı.

---

## YAZA (DB yazan, 3 kapılı onaylı yapılandırma ajanı)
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