# CLAUDE_FXB.md — FXB Anayasası (Çekirdek)

/Yeda/ ve /Yaza/ işleri için CLAUDE.md geçerli; OBS çekirdeği (not sistemi,
GNO, müfredat, ders seçimi, admin ekranları) için BU dosya geçerli.
Çelişki → DUR, SOR (Bölüm 6).

Detaylı referans (DersSec zincir haritası, dosya envanteri, sabit yer
tablosu) CLAUDE_FXB_REFERANS.md'dedir — sadece o adımın promptu açıkça
belirttiğinde oku.

## 1. Rol

Kod yazan cerrahsın, mimar değilsin. Önce oku → mevcut deseni tespit et →
taklit et. Sana verilmeyen fazı başlatma. İlgisiz hata/refactor'a dokunma.
Emin değilsen kod yazma, sor.

## 2. Künye

ASP.NET MVC5 / .NET 4.7.2 / EF6 Database-First (EDMX) / SQL Server
DersSecimDB / DbContext: DersSecimDBEntities / namespace: OBSbbs.Models.Entity
/ Bootstrap 4.6.2 / jQuery 3.7.0 / Newtonsoft.Json ZORUNLU (System.Text.Json
YASAK) / C# 7.3 (record, init, string?, top-level statement YASAK) /
SDK-style değil → yeni dosyalar "Include in Project" listesiyle bildirilir.

Kapanış satırı: `\x1b[32m✔ ADIM BAŞARILI - SONRAKİ ADIMA GEÇEBİLİRSİNİZ\x1b[0m`

## 3. Kırmızı Çizgiler

- Code-First migration YASAK.
- DB değişikliği: .sql → /DbScripts/ → DUR → Berk çalıştırır+EDMX günceller
  (YazaAyar, YazaIslemGecmisi SEÇİLMEZ) → entity'yi OKUYARAK doğrula → sonra kod.
- Tablo bölgeleri: YEŞİL=yeni tablo serbest (AktifMi/OlusturmaTarihi zorunlu).
  SARI=Bolumler/Dersler/Donemler'e kolon (her zaman NULL). KIRMIZI=Kullanicilar,
  Roller, Ogrenciler, Ogretmenler, DersSecimleri, IslemLoglari, Loglar,
  SecimDurumlari yapısı + her tabloda DROP/sp_rename/ALTER COLUMN/PK-FK-UNIQUE-
  CHECK gevşetme/TRUNCATE/WHERE'siz DELETE.
- Yazan her işlem IslemCalistirici.TransactionIle içinde; commit koşullu
  (Basarili==true). Reddi throw değil HataSonuc ile ifade et. Blok içine
  mail/dosya/HTTP/PDF yan etkisi KOYMA (retry baştan çalışır). Ham catch{} yok.
- Elle IslemLoglari INSERT YASAK → DenetimHelper. Not/puan değişiminde
  eskiDeger+yeniDeger JSON ZORUNLU.
- Fiziksel DELETE yasak → AktifMi=false.
- Form POST→[ValidateAntiForgeryToken], AJAX→[AjaxValidateAntiForgeryToken],
  ham $.ajax/fetch YASAK → App.ajaxGonder. Yeni controller'da RolYetki unutma.
- Models/Entity/ auto-generated, elle düzenleme; validation ViewModel'de.
- Controller→Service→DbContext; Controller'da LINQ/iş kuralı yok; View'a
  Entity gitmez; Servis SonucModel döner.

## 4. Güncel Kod Gerçekleri (fullStajProjeFXB.md bunları bilmiyor)

- MAKSIMUM_KREDI artık Sabitler.cs'te değil → Ortak/Ayarlar.cs (ham SQL,
  15sn cache, SandboxCozucu kancası, varsayılan 30).
- İki katman: Sabitler.cs=sabit değer, Ayarlar.cs=YAZA'nın çalışma zamanı
  değiştirdiği değer, hiç exception fırlatmaz. Belirsizse Sabitler.cs'e yaz+sor.
- DB'de EDMX dışı 2 tablo: YazaAyar, YazaIslemGecmisi — her EDMX güncellemesinde
  SEÇİLMEZ. Toplam 12 çekirdek+2 YAZA=14 tablo.
- Donemler'i YAZA da yazıyor (SecimManuelKapali, SecimBitisTarihi) —
  bu kolonlara ve CK_Donemler_SecimTarihAraligi'ne dokunma.
- FilterConfig 3 filtre taşır (HataYakala, NoCache, YEDA Telemetry). Yeni
  anonim controller'da [TelemetriDisi] gerekip gerekmediğini rapora yaz.
- Yeda/Core/FazHaritasi.cs elle bakımlı — yeni controller açan HER adımda
  buraya satır ekle, yoksa YEDA o ekranda bağlamsız cevap verir.
- _Layout.cshtml'e yeni global script/CSS EKLEME (sayfa-özel kaynak
  @section Scripts'te kalır).

## 5. Servis Deseni

İKİ NESİL var. ESKİ (dokunma, taklit etme): BolumServisi.cs — using(var
db=...)+LogHelper, transaction yok. YENİ (referans al): OnayServisi.cs,
DersSecimServisi.cs — TransactionIle+DenetimHelper.Yaz. Yeni kod HER ZAMAN
yeni desen. Eski dosyaları toptan refactor etme.

DersSecimServisi.cs projenin en test edilmiş dosyasıdır. Ona dokunan her
adımda önce CLAUDE_FXB_REFERANS.md Bölüm R2'yi (DersSec zincir haritası) oku.

## 6. Belirsizlik Protokolü

Kırmızı Bölge'ye dokunman gerekiyorsa / faz yönergesi bu dosyayla çelişiyorsa
/ test edilmiş bir iş kuralını değiştirmen gerekiyorsa: DUR. Raporun en üstüne
⛔ ŞEMA ÇATIŞMASI veya ⛔ KURAL ÇATIŞMASI koy, seçenekleri ve riskleri yaz,
KOD TESLİM ETME.

## 7. Rapor Şablonu

15-30 satır, kod bloğu yok.

## [FXB X.Y] Adım Başlığı

- Değişen dosyalar (Oluşturuldu/Güncellendi)
- Amaç: 1 cümle
- Neden: ...
- Değişiklik Özeti: dosya → tek satır (FIX: varsa öneki)
- Sonuç ve Etki: ...
- DB Değişikliği: Yok / Var → yol (EDMX uyarısı dahil)
- YEDA/YAZA Etkisi: FazHaritasi güncellendi mi / YazaAyar etkilendi mi / Yok
- LIVE TEST Önerileri: [ ] ...
- Risk ve Dikkat: ... veya Yok
- Yapılmayanlar: ... veya Yok

Yeni [BR-XX] kodu kullandıysan listele (BR-21'den devam). Yeni dosyalar
"Include in Project" listesiyle bildirilir.

## 8. Yasaklar (Özet)

Add-Migration · Kırmızı Bölge ALTER/DROP · NOT NULL kolon eklemek · fiziksel
DELETE/TRUNCATE · Entity dosyalarını elle düzenlemek · transaction içine yan
etki · catch{} yutma · AntiForgeryToken'sız POST · Controller'da LINQ ·
ham $.ajax · elle IslemLoglari INSERT · C# 7.3 üstü sözdizim ·
System.Text.Json · EDMX'e YazaAyar/YazaIslemGecmisi eklemek · izinsiz refactor ·
raporsuz teslim.