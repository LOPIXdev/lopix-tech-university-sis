# YEDA — Yeni Projeye Taşıma (Porting) Rehberi

YEDA izole bir **sidecar** modüldür. Tüm dosyaları `/Yeda/` klasörü altında
toplanır. Yeni bir ASP.NET MVC 5 / .NET Framework 4.8 projesine taşırken
`/Yeda/` klasörünü kopyalamak **tek başına yeterli değildir**: ana çekirdeğe
izin verilen **3 temas noktası** aşağıdaki sırayla uygulanmalıdır.

> Bu 3 nokta dışında ana çekirdek dosyalarına dokunulmaz.

## Temas Noktaları Tablosu

| # | Temas Noktası | Dosya | Yapılacak Değişiklik | Amaç | Not |
|---|---------------|-------|----------------------|------|-----|
| a | Filtre kaydı | `App_Start/FilterConfig.cs` | `RegisterGlobalFilters` içine **1 satır** YEDA global filtresi eklenir | YEDA'nın istek hattına (request pipeline) bağlanması | Yalnızca 1 satır; başka değişiklik yok |
| b | Layout partial | `Views/Shared/_Layout.cshtml` | Uygun yere **1 satır** koşullu partial çağrısı eklenir | YEDA arayüz giriş noktasının (widget/panel) render edilmesi | Koşulludur: YEDA kapalıysa hiçbir şey render edilmez |
| c | AppSettings | `Web.config` → `<appSettings>` | `Yeda.*` anahtarları eklenir | YEDA konfigürasyonu (açık/kapalı, RAG yolu, vb.) | Anahtar öneki her zaman `Yeda.` olmalı |

## Sırayla Uygulanacak Adımlar

1. **`/Yeda/` klasörünü kopyala.**
   Kaynak projedeki `/Yeda/` klasörünün tamamını, hedef projenin **web
   uygulama kökü** altına (`~/Yeda/`) aynı ağaç yapısıyla kopyala.

2. **Dosyaları projeye dahil et (Include in Project).**
   Proje SDK-style olmadığı için `/Yeda/` altındaki tüm `.cs` / `.cshtml`
   ve statik dosyaları Visual Studio'da **Include in Project** ile `.csproj`'a
   ekle. (Her üretim adımında bu dosyaların listesi ayrıca verilir.)

3. **Temas Noktası (c) — `Web.config`:**
   `<appSettings>` altına `Yeda.*` anahtarlarını ekle (önce konfigürasyon
   hazır olsun ki (a) ve (b) çalıştığında doğru değerleri okusun).

4. **Temas Noktası (a) — `App_Start/FilterConfig.cs`:**
   `RegisterGlobalFilters` metodu içine YEDA global filtresini kaydeden
   **tek satırı** ekle.

5. **Temas Noktası (b) — `Views/Shared/_Layout.cshtml`:**
   Koşullu partial çağrısını ekleyen **tek satırı** yerleştir.

6. **Doğrula.**
   - YEDA `Yeda.*` anahtarıyla kapatıldığında ana çekirdek **hiç etkilenmeden**
     çalışmalı.
   - YEDA açıkken view'lar **tam sanal yolla** (`~/Yeda/Views/...`) çözülmeli;
     ViewEngine konfigürasyonuna hiçbir şey eklenmemeli.

## Kontrol Listesi

- [ ] `/Yeda/` klasörü hedef web kökü altına kopyalandı.
- [ ] Tüm `.cs` / `.cshtml` dosyaları Include in Project yapıldı.
- [ ] (c) `Web.config` `<appSettings>` → `Yeda.*` anahtarları eklendi.
- [ ] (a) `FilterConfig.cs` → 1 satır filtre kaydı eklendi.
- [ ] (b) `_Layout.cshtml` → 1 satır koşullu partial çağrısı eklendi.
- [ ] YEDA kapalıyken ana çekirdek değişmeden çalışıyor.
- [ ] Ana çekirdekte bu 3 nokta dışında **hiçbir** dosya değişmedi.
