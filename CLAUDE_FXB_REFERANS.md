# CLAUDE_FXB_REFERANS.md — Nadiren Gereken Detaylar

## R1. Proje Envanteri

Controllers/14 · Services/9 · Helpers/7 · Filters/4 · Ortak/7 ·
Models/Entity/12 entity (auto-gen) · ViewModels/16 · Views/39.

Yeni servis→Services/, yardımcı→Helpers/, ViewModel→Models/ViewModels/,
SQL→/DbScripts/. Yeni klasör yapısı icat etme.

### Kritik İmzalar

IslemCalistirici.TransactionIle(Func<DersSecimDBEntities, SonucModel>)

IslemCalistirici.TransactionIle<T>(
    Func<DersSecimDBEntities, SonucModel<T>>
)

DenetimHelper.Yaz(
    db,
    kullaniciId,
    IslemTipi,
    tabloAdi,
    kayitId,
    aciklama,
    eskiDeger=null,
    yeniDeger=null
)

DenetimHelper.YazBagimsiz(...)
Aynı imza, kendi context'ini açar.

SonucModel → Models/ViewModels/SonucModel.cs
namespace: OBSbbs.Helpers

DersSecimServisi.KrediHesapla(ogrenciId, donemId, db)
"db dışarıdan" örneği.

SaatCakismaHelper.CakisiyorMu(mevcut, yeni)

App.ajaxGonder(url, data, submitButton, callback)
site.js:54

App.onayModal(baslik, mesaj, onayCallback)
site.js:107

Views/Shared/_OnayModal.cshtml
Views/Shared/_NavbarPartial.cshtml
Admin blok ~74. satır.

---

## R2. DersSec Kural Zinciri

DersSecimServisi.cs'e dokunan adımlarda oku.

Adım 0  UPDLOCK/HOLDLOCK: Ogrenciler kilidi

Adım 1  [BR-13] IDOR

Adım 2  [BR-01] Aktif dönem

Adım 3  [BR-02] Seçim penceresi + manuel kilit

Adım 4  [BR-03] Öğrenci aktif/danışman var mı

Adım 5  [BR-05] Ders geçerli mi

Adım 6  [BR-04] Mükerrer seçim

Adım 7  [BR-06] Kredi limiti (Ayarlar.MaksimumKredi)

Adım 8  [BR-07] Saat çakışması

═ ATOMİK SINIR ═

Ham SQL UPDATE DoluKontenjan+1 WHERE < Kontenjan

[BR-08] etkilenen==0 → doldu

→ seçim kaydı / Bekliyor'a sıfırlama
→ DenetimHelper.Yaz

### Kritik Kural

Yeni kontrol → Adım 8'den SONRA, atomik sınırın ÜSTÜNE.

Adım 0-8'e dokunma.

UPDLOCK/HOLDLOCK'a dokunma.

Atomik UPDATE'e dokunma.

Bu dosyaya dokunan her adımdan sonra aşağıdaki testler zorunludur:

- ÇİFT SEKME testi
- KONTENJAN YARIŞI testi

### DersSecimleri Unique Index

DersSecimleri'nde 3 aynı filtered unique index var:

(OgrenciID, DersID, DonemID) WHERE AktifMi=1

Bir öğrenci/ders/dönem için tek aktif satır.

---

## R3. Hata Kodları

Kullanılmış:

BR-01…09
BR-13
BR-20

Yeni kodlar BR-21'den devam eder.

---

## R4. Diğer Notlar

- Dersler'de 3 çift mükerrer CHECK var.
- DersSaatleri'nde 1 çift mükerrer CHECK var.
- Bunlar bilinen ve zararsız durumlardır.
- Temizleme yapılmaz.

### _Layout.cshtml Sidecar Satırları

~43 → YAZA bandı

~166 → YEDA host

---

## Kullanım

Her yeni prompt'un başına:

ÖNCE OKU: CLAUDE_FXB.md (tamamı).

DersSecimServisi'ne dokunan adımlarda ek olarak:

AYRICA OKU: CLAUDE_FXB_REFERANS.md Bölüm R2.

Envanter veya imza gerektiğinde:

AYRICA OKU: CLAUDE_FXB_REFERANS.md Bölüm R1.