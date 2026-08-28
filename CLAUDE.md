# OBSbbs — YEDA Sidecar Modülü Kuralları

Bu proje ASP.NET MVC 5 / .NET Framework 4.8 tabanlı bir OBS sistemidir.
Aşağıdaki kurallar **YEDA** modülü için bağlayıcıdır ve istisnasız uygulanır.

## 1. YEDA bir SIDECAR'dır
- YEDA modülü ana OBS çekirdeğine **sıkı bağlanamaz** (loose coupling zorunludur).
- Ana çekirdek YEDA olmadan da sorunsuz çalışabilmelidir; YEDA devre dışı
  kaldığında ana çekirdekte hiçbir davranış değişmemelidir.

## 2. Dosya yerleşimi
- YEDA ile ilgili **ÜRETİLEN HER DOSYA** `/Yeda/` klasörü altında olmalıdır.
- Ana projedeki `Controllers/`, `Services/`, `Models/`, `Views/`, `Filters/`,
  `Helpers/` klasörlerine **YEDA dosyası YAZILMAZ**.

## 3. Namespace
- Tüm YEDA sınıfları `OBSbbs.Yeda.*` namespace'ini kullanır.
- Alt namespace'ler:
  - `OBSbbs.Yeda.Core`
  - `OBSbbs.Yeda.Filters`
  - `OBSbbs.Yeda.Services`
  - `OBSbbs.Yeda.Controllers`
  - `OBSbbs.Yeda.Models`

## 4. Ana çekirdeğe izin verilen temas noktaları (TOPLAM 3)
Ana çekirdeğe dokunmak yalnızca aşağıdaki 3 noktada serbesttir:

- **(a)** `App_Start/FilterConfig.cs` içine **1 satır** filtre kaydı.
- **(b)** `Views/Shared/_Layout.cshtml` içine **1 satır** koşullu partial çağrısı.
- **(c)** `Web.config` `<appSettings>` içine `Yeda.*` anahtarları.

Bunların dışında ana çekirdek dosyası **DEĞİŞTİRİLEMEZ**.
Değiştirmen gerekiyorsa **önce dur ve gerekçesini sor**.

## 5. View çözümleme
- YEDA view'ları **asla** ViewEngine konfigürasyonuna eklenmez.
- Controller'dan **her zaman tam sanal yolla** çağrılır:

  ```csharp
  return View("~/Yeda/Views/Klasor/Dosya.cshtml", model);
  ```

## 6. Dil / framework seviyesi
- Hedef framework **.NET Framework 4.8**'dir.
- **C# 7.3 seviyesini aşan sözdizimi KULLANMA.**
- Yasak: `record`, `init`, top-level statements, `global using`,
  file-scoped namespace, nullable reference types (`string?`),
  raw string literal.

## 7. JSON
- **`System.Text.Json` KULLANMA.**
- JSON için **`Newtonsoft.Json`** kullan.

## 8. Proje dosyasına dahil etme (SDK-style DEĞİL)
- Bu proje SDK-style değildir; dosyalar `.csproj`'a elle eklenir.
- Yeni oluşturduğun **her `.cs` / `.cshtml` dosyası** için cevabının sonunda
  **"VS'te Include in Project yapılacak dosyalar"** başlığı altında listesini ver.

## 9. Veritabanı ve şema
- Veritabanı şemasına, Entity sınıflarına veya mevcut migration'lara
  **ASLA dokunma**.
- YEDA **tamamen RAM tabanlıdır**.

## 10. Salt-okunur dosyalar
- Mevcut `Services/AiLogDispatcher.cs` sınıfını **OKUYABİLİRSİN** ama
  **DEĞİŞTİREMEZSİN**.

## 11. Yanıt Kapanış Formatı
- Bir adımdaki tüm işlemler başarıyla tamamlandığında, kod/konfigürasyon hatası kalmadığında ve sistem bir sonraki adıma geçmeye hazır olduğunda cevabının EN SONUNA kesinlikle şu yeşil metni tek satır olarak ekle:
  `\x1b[32m✔ ADIM BAŞARILI - SONRAKİ ADIMA GEÇEBİLİRSİNİZ\x1b[0m`
- Yanıt Markdown olarak işleniyorsa veya terminal ANSI rengini desteklemiyorsa şunu koy:
  **<span style="color:green">✔ ADIM BAŞARILI - SONRAKİ ADIMA GEÇEBİLİRSİNİZ</span>**