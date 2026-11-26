// =====================================================================
// YORA Komuta Merkezi - istemci modulu
// ES5 / jQuery uslubu (projedeki site.js ile tutarli). ES6 sinifi YOK.
// Ham $.ajax YASAK -> butonlar App.ajaxGonder uzerinden gider (site.js).
//   (Istisna: salt-okuma GET listeleri - SenaryoListesi - $.get ile alinir;
//    mutasyon degildir, CSRF/oturum riski yoktur.)
//
// PARCA 4.2: metrik kartlari + 2 grafik canli veriye baglandi.
//   Kayan pencere PENCERE_NOKTA (120) = ~30 sn @ 4 Hz. Render kisitlama:
//   veri modeli her pakette guncellenir, cizim requestAnimationFrame'de.
//
// PARCA 4.3: 3 kanalli log konsolu + cok kaynakli alarm + dogrulama paneli.
//   - Kanal A (Ana Akis): tum loglar, DOM siniri 150, otomatik kaydirma
//     kullanici yukari kaydirinca durur + "yeni N kayit" rozeti.
//   - Kanal B (Senaryo Seridi): yalniz "senaryo" paketleri, kod ile
//     anahtarlanan kartlar, birikir, calisan kart nabiz animasyonu.
//   - Kanal C (Guvenlik Seridi): seviye 4 + guvenlik senaryolari, birikir.
//   - Alarm: uc sinyalin (CPU / kapi doluluğu / P95) EN KOTUSU; esikler JS
//     sabiti; histerezis x0.90; banda tetikleyen sinyal + gercek deger.
//   - Faz etiketi DAIMA sunucudan gelir (veri.fazKodu), istemcide URETILMEZ
//     (CLAUDE_YORA.md Bolum 9).
//
// PARCA 5.4: canli spiker paneli + juri kumanda yansimasi + sabit QR kosesi.
//   - "spiker" paketi: buyuk punto cumle, yumusak gecis (fade/slide), altta
//     son 3 cumle soluk, kaynak etiketi (ai/yerel) HER ZAMAN gorunur
//     (CLAUDE_YORA.md Bolum 8). Yeni cumle gelmezse eskisi KALIR, "bekleniyor"
//     YAZILMAZ.
//   - "kumanda" paketi: ust ortada gecici serit (3-4 sn) + ilgili metrik
//     kartinda abartisiz vurgu — jurinin dokunusunun buyuk ekran karsiligi.
//   - "sahne" paketi (server zaten yayinliyordu, istemci simdiye kadar hic
//     islemiyordu): yalnizca sabit QR kosesinin vurgusunu (Serbest asamasi
//     HARIC calisirken acik) surmek icin okunur; adim KODDAN gelir, istemci
//     yorum URETMEZ (Bolum 9).
// Render kisitlamasi (4.2) burada da GECERLIDIR: paket verisi ANINDA
// modele yazilir, gorsel guncelleme rAF donugusundeki _cizimDongusu'nda olur.
// Kapanis raporu Parca 7'de. Burada YOK.
// =====================================================================
var Yora = (function ($) {
    "use strict";

    // ---- Sabitler ----
    var PENCERE_NOKTA = 120;   // grafik kayan penceresi (~30 sn @ 4 Hz)
    var SPARK_NOKTA = 60;      // sparkline'da gosterilen son ornek sayisi
    var ANA_DOM_SINIR = 150;   // Kanal A azami DOM satiri
    var SENARYO_KART_SINIR = 30;
    var GUVENLIK_DOM_SINIR = 150;

    // Alarm esikleri (oneri, ayarlanabilir sabit). Seviye 1 / 2 / 3.
    var ALARM_YUZDE_ESIK = [60, 80, 92];    // kapi doluluğu VE CPU (%)
    var ALARM_P95_ESIK = [500, 1500, 3000]; // P95 gecikme (ms)
    // Histerezis: seviye DUSERKEN, ilgili esigin %10 altina (x0.90) inilmeden
    // dusurulmez. Gerekce: sinirda gidip gelen alarm ucuz ve rahatsiz edici
    // gorunur; jüri gozunde "kararsiz sistem" izlenimi yaratir.
    var ALARM_HISTEREZIS = 0.90;

    var GUVENLIK_SENARYOLARI = ["SQL_ENJEKSIYON", "IDOR_DENEMESI", "BRUTEFORCE", "YETKISIZ_ERISIM"];

    // Sunucunun tum "log/metrik/durum/senaryo/sahne/gerisayim" paketlerini
    // yayinladigi SignalR grubu (bkz. Yora/Core/YoraYayinci.cs -> TickCalistir,
    // Clients.Group(...).topluPaket(...)). BU DEGER YoraSabitler.GRUP_OPERATOR
    // ILE AYNI OLMAK ZORUNDADIR; biri degisirse digeri de degismelidir.
    var GRUP_OPERATOR = "YoraOperatorGrubu";

    var _raf = window.requestAnimationFrame ||
        window.webkitRequestAnimationFrame ||
        function (cb) { return window.setTimeout(cb, 16); };

    // ---- Baglanti / kronometre durumu ----
    var _hub = null;
    var _proxy = null;
    var _kronometreZamanlayici = null;
    var _kosuBaslangicMs = null;

    // ---- Grafik / kart veri modeli (kayan pencere dizileri) ----
    var _g = {
        zaman: [], eszamanli: [], islemSn: [], ortGecikme: [],
        p95: [], kapi: [], cpu: [], kuyruk: []
    };

    var _sonMetrik = null;
    // PERF: tek paylasilan "_kirli" yerine 4 bagimsiz bayrak. Her alt-render
    // _cizimDongusu icinde SADECE kendi bayragina bakar; boylece bir spiker
    // veya kumanda paketi artik gereksiz yere tam grafik + 6 sparkline
    // yeniden cizimini tetiklemez.
    var _metrikKirli = false;
    var _spikerKirli = false;
    var _kumandaKirli = false;
    var _alarmKirli = false;
    var _grafik1 = null;
    var _grafik2 = null;
    var _grafiklerHazir = false;
    var _rafBasladi = false;

    // ---- Kanal A durumu ----
    var _anaKilitli = false;     // kullanici yukari kaydirdi mi?
    var _anaBekleyen = 0;
    // PERF: batch icindeki tum satirlar once bu fragmana toplanir, paketIsle
    // sonunda TEK appendChild + TEK budama + TEK scrollTop ile akitilir.
    var _anaFragman = null;
    var _anaFragmanSayi = 0;

    // ---- Kanal B durumu ----
    var _senaryoKartlari = {};   // kod -> DOM
    var _senaryoSira = [];       // eklenme sirasi (sinir icin)
    var _bannerSenaryo = null;   // secim onay banner'inda bekleyen senaryo {kod,ad,aciklama,etiket}

    // ---- Kanal C durumu ----
    var _guvenlikSayac = 0;
    // PERF: Kanal A ile ayni toplulastirma deseni.
    var _guvenlikFragman = null;
    var _guvenlikYeniSayac = 0;

    // ---- Alarm durumu ----
    var _alarmSeviye = 0;
    var _alarmMetin = "";

    // ---- Spiker durumu (Parca 5.4) ----
    // Paket gelince ANINDA yalniz burada saklanir (_spikerKirli=true); gercek
    // DOM guncellemesi _cizimDongusu icinde yapilir (render kisitlamasi 4.2).
    var _spikerBekleyen = null;

    // ---- Kumanda seridi durumu (Parca 5.4) ----
    var _kumandaBekleyen = null;
    var _kumandaSeritZamanlayici = null;
    var _kumandaSeritGizlemeZamanlayici = null;
    // PERF: ust uste binen setTimeout zincirlerini onlemek icin referanslar.
    var _spikerZ1 = null;   // cikis -> metin degistirme zamanlayicisi
    var _spikerZ2 = null;   // giris sinifini kaldiran zamanlayici
    var _kartVurguZ = null; // metrik kart vurgu temizleme zamanlayicisi

    // ---- QR kose vurgusu (Parca 5.4) ----
    // "sahne" paketindeki adim KODDAN gelir; istemci burada yalniz OKUR,
    // "serbest mod" yorumunu URETMEZ (CLAUDE_YORA.md Bolum 9).
    var _serbestModAktif = false;
    var _AKTIF_SAHNE_ADIMLARI = ["Hazirlik", "GeriSayim", "YukBaslangici", "Isinma", "SenaryoZinciri"];

    // ---- Ilk DurumuGetir loglari yalnizca bir kez oynatilir (F5 sonrasi geri getirir) ----
    var _ilkLoglarAlindi = false;
    var _senaryoYuklendi = false;

    // =================================================================
    // Ic yardimcilar
    // =================================================================
    function _log() {
        try {
            if (window.console && console.log) {
                console.log.apply(console, ["[YORA]"].concat([].slice.call(arguments)));
            }
        } catch (e) { /* konsol yoksa sessizce yut */ }
    }

    function _ikiHane(n) { return (n < 10 ? "0" : "") + n; }
    function _ucHane(n) { return (n < 10 ? "00" : (n < 100 ? "0" : "")) + n; }

    function _sureBicimle(ms) {
        var toplamSn = Math.floor(ms / 1000);
        var s = toplamSn % 60;
        var d = Math.floor(toplamSn / 60) % 60;
        var sa = Math.floor(toplamSn / 3600);
        return _ikiHane(sa) + ":" + _ikiHane(d) + ":" + _ikiHane(s);
    }

    function _saatMs(iso) {
        var d = iso ? new Date(iso) : new Date();
        if (isNaN(d.getTime())) { d = new Date(); }
        return _ikiHane(d.getHours()) + ":" + _ikiHane(d.getMinutes()) + ":" +
            _ikiHane(d.getSeconds()) + "." + _ucHane(d.getMilliseconds());
    }

    // camelCase / PascalCase iki casing'i de tolere eden okuyucu (senaryo sonuc
    // paketi YoraSenaryoSonucu tipini dogrudan tasir).
    function _al(o, camel, pascal) {
        if (!o) { return undefined; }
        if (o[camel] !== undefined && o[camel] !== null) { return o[camel]; }
        return o[pascal];
    }

    // Senaryo kodu -> "(Faz X Live Test)" etiketi. Kaynak: Merkez.cshtml'in
    // render aninda YoraFazKatalogu'ndan gomdugu window.YoraFazEtiketleri
    // (CLAUDE_YORA.md Bolum 9 — istemci etiketi URETMEZ, yalniz okur).
    function _fazEtiket(kod) {
        try {
            var m = window.YoraFazEtiketleri;
            if (m && kod && m[kod]) { return m[kod]; }
        } catch (e) { /* yut */ }
        return "";
    }

    function _grafikDeger(x) {
        if (x === null || x === undefined || x === "") { return null; }
        var n = Number(x);
        return isNaN(n) ? null : n;
    }

    function _kartMetin(x) {
        if (x === null || x === undefined || x === "") { return "—"; }
        var n = Number(x);
        if (isNaN(n) || n === 0) { return "—"; }
        return (Math.round(n) === n) ? String(n) : n.toFixed(1);
    }

    function _sayi(x) {
        var n = Number(x);
        return isNaN(n) ? 0 : n;
    }

    function _bosalt(el) {
        if (!el) { return; }
        while (el.firstChild) { el.removeChild(el.firstChild); }
    }

    function _bosMesajTemizle(kap) {
        if (!kap) { return; }
        var bos = kap.querySelector(".yora-log-bos");
        if (bos) { kap.removeChild(bos); }
    }

    // =================================================================
    // Kronometre (misyon saati)
    // -----------------------------------------------------------------
    // UI FIX (v=4): eskiden kronometreBaslat() HICBIR YERDEN cagrilmiyordu,
    // sayac hep "00:00:00" kaliyordu. Artik durumGoster() kosu asamasina
    // gore surer: "Calisiyor" -> sunucunun baslangicUtc'sinden (varsa)
    // canli tik; diger asamalar -> durdurulur/sifirlanir. Format DAIMA
    // "SS:DD:SS"; NaN/eksik degerde bile ekran BOS KALMAZ.
    // NOT: bu blok SignalR/rAF/kirli-bayrak cekirdek yolundan BAGIMSIZDIR
    //      (yalniz kendi setInterval'i + tek DOM dugumu).
    // =================================================================
    function _kronometreYaz(ms) {
        var el = document.getElementById("yoraKronometre");
        if (!el) { return; }
        var metin = (ms === null || ms === undefined || isNaN(ms) || ms < 0)
            ? "00:00:00"
            : _sureBicimle(ms);
        if (el.textContent !== metin) { el.textContent = metin; }
    }

    // baslangicMs: kosu baslangicinin epoch-ms degeri (sunucudan) veya bos.
    function kronometreBaslat(baslangicMs) {
        var b = Number(baslangicMs);
        _kosuBaslangicMs = (isNaN(b) || b <= 0) ? Date.now() : b;
        kronometreDurdur();
        _kronometreYaz(Date.now() - _kosuBaslangicMs);   // ANINDA yaz (1 sn'lik bosluk olmasin)
        _kronometreZamanlayici = window.setInterval(function () {
            _kronometreYaz(Date.now() - _kosuBaslangicMs);
        }, 1000);
    }

    function kronometreDurdur() {
        if (_kronometreZamanlayici) {
            window.clearInterval(_kronometreZamanlayici);
            _kronometreZamanlayici = null;
        }
    }

    // Bosta/Hazir: sayaci durdur ve tutarli "00:00:00"a cek.
    function kronometreSifirla() {
        kronometreDurdur();
        _kosuBaslangicMs = null;
        _kronometreYaz(null);
    }

    // durum objesindeki baslangicUtc (yalniz durumGuncellendi payload'inda
    // bulunur; akan "durum" paketinde YOKTUR) -> epoch ms veya NaN.
    function _kosuBaslangicCoz(durum) {
        if (!durum || !durum.baslangicUtc) { return NaN; }
        var t = Date.parse(durum.baslangicUtc);
        return isNaN(t) ? NaN : t;
    }

    // =================================================================
    // Ust bar rozetleri
    // =================================================================
    function durumGoster(durum) {
        durum = durum || {};

        var $rozet = $("#yoraDurumRozet");
        var metin = durum.kosuDurumu || durum.durum || "Bosta";
        var norm = String(metin).trim().toLowerCase();
        var labels = window.YoraMessages;
        var states = {
            bosta: labels.RunReady,
            hazir: labels.RunReady,
            "hazır": labels.RunReady,
            hazirlaniyor: labels.RunPreparing,
            "hazırlanıyor": labels.RunPreparing,
            calisiyor: labels.RunRunning,
            "çalışıyor": labels.RunRunning,
            durduruluyor: labels.RunStopping,
            durduruldu: labels.RunStopped,
            tamamlandi: labels.RunComplete,
            "tamamlandı": labels.RunComplete,
            hata: labels.RunError
        };
        $("#yoraDurumMetin").attr("data-run-state", norm).text(states[norm] || metin);
        var sinif = "durum-hazir";
        switch (norm) {
            case "calisiyor":
            case "çalışıyor":   sinif = "durum-calisiyor"; break;
            case "durduruldu":  sinif = "durum-durduruldu"; break;
            case "tamamlandi":
            case "tamamlandı":  sinif = "durum-tamamlandi"; break;
            case "hata":        sinif = "durum-hata"; break;
        }
        $rozet.attr("class", "yora-durum-rozet " + sinif);

        // --- Kronometre (UI fix v=4) ---
        var calisiyor = (norm === "calisiyor" || norm === "çalışıyor");
        if (calisiyor) {
            var bms = _kosuBaslangicCoz(durum);
            if (!_kronometreZamanlayici) {
                // Yeni koşu: sunucu baslangici varsa ondan, yoksa "şimdi"den.
                kronometreBaslat(isNaN(bms) ? Date.now() : bms);
            } else if (!isNaN(bms) && (_kosuBaslangicMs === null ||
                       Math.abs(bms - _kosuBaslangicMs) > 1500)) {
                // Zaten sayiyor ama F5/yeniden-bağlanmada sunucu gerçeğiyle
                // hizala (kayma > 1.5 sn ise düzelt).
                _kosuBaslangicMs = bms;
                _kronometreYaz(Date.now() - _kosuBaslangicMs);
            }
        } else if (norm === "bosta" || norm === "hazir" || norm === "hazır" ||
                   norm === "hazirlaniyor" || norm === "hazırlanıyor") {
            kronometreSifirla();
        } else {
            // Durduruldu / Tamamlandi / Hata: son değeri DONDUR (silme/sıfırlama yok).
            kronometreDurdur();
        }
    }

    function baglantiGoster(seviye, metin) {
        $("#yoraBaglanti").attr("class", "yora-baglanti " + seviye);
        $("#yoraBaglantiMetin").text(metin);
    }

    // =================================================================
    // Alarm katmani (glow) + alarm bandi (okunur gosterge)
    // =================================================================
    function alarmAyarla(seviye) {
        var s = parseInt(seviye, 10);
        if (isNaN(s) || s < 0) { s = 0; }
        if (s > 3) { s = 3; }
        $("#yoraAlarmKatman").attr("class", "yora-alarm-katman yora-alarm-" + s);
    }

    function _alarmSifirla() {
        _alarmSeviye = 0;
        _alarmMetin = "";
        alarmAyarla(0);
        var bant = document.getElementById("yoraAlarmBant");
        if (bant) { bant.hidden = true; }
    }

    // Bir sinyalin seviyesi: deger null ise -1 (sinyal DEVRE DISI, alarmi dusurmez).
    function _sinyalSeviyesi(deger, esikler, carpan) {
        if (deger === null || deger === undefined) { return -1; }
        var s = 0;
        for (var i = 0; i < esikler.length; i++) {
            if (deger >= esikler[i] * carpan) { s = i + 1; }
        }
        return s;
    }

    function _alarmDegerlendir(veri) {
        var sinyaller = [
            { ad: "CPU", deger: _grafikDeger(veri.cpuYuzde), birim: "%", esik: ALARM_YUZDE_ESIK },
            { ad: window.YoraMessages.OperationGateUtilization, deger: _grafikDeger(veri.havuzKullanimYuzde), birim: "%", esik: ALARM_YUZDE_ESIK },
            { ad: window.YoraMessages.PeakP95, deger: _grafikDeger(veri.p95GecikmeMs), birim: " ms", esik: ALARM_P95_ESIK }
        ];

        var ham = 0, tutma = 0;
        for (var i = 0; i < sinyaller.length; i++) {
            var sv = _sinyalSeviyesi(sinyaller[i].deger, sinyaller[i].esik, 1);
            var tv = _sinyalSeviyesi(sinyaller[i].deger, sinyaller[i].esik, ALARM_HISTEREZIS);
            if (sv > ham) { ham = sv; }
            if (tv > tutma) { tutma = tv; }
        }

        var yeni = _alarmSeviye;
        if (ham > _alarmSeviye) { yeni = ham; }                 // yukselirken: normal esik
        else if (tutma < _alarmSeviye) { yeni = tutma; }        // duserken: x0.90 esik

        if (yeni <= 0) {
            _alarmSeviye = 0;
            _alarmMetin = "";
            return;
        }

        // Tetikleyen = en yuksek normalize baski (deger / seviye-1 esigi).
        var enStresli = null, enOran = -1;
        for (var j = 0; j < sinyaller.length; j++) {
            var s = sinyaller[j];
            if (s.deger === null || s.deger === undefined) { continue; }
            var oran = s.deger / s.esik[0];
            if (oran > enOran) { enOran = oran; enStresli = s; }
        }

        var baslik = yeni === 1 ? window.YoraMessages.LOADRISING : (yeni === 2 ? window.YoraMessages.SYSTEMUNDERPRESSURE : window.YoraMessages.CRITICALPRESSURE);
        if (enStresli) {
            _alarmMetin = baslik + " — " + enStresli.ad + " " + Math.round(enStresli.deger) + enStresli.birim;
        } else {
            _alarmMetin = baslik;
        }
        _alarmSeviye = yeni;
    }

    function _alarmCiz() {
        alarmAyarla(_alarmSeviye);
        var bant = document.getElementById("yoraAlarmBant");
        var metin = document.getElementById("yoraAlarmBantMetin");
        if (!bant) { return; }
        if (_alarmSeviye <= 0) { bant.hidden = true; return; }
        bant.hidden = false;
        bant.className = "yora-alarm-bant yora-alarm-bant--" + _alarmSeviye;
        if (metin) { metin.textContent = _alarmMetin; }
    }

    // =================================================================
    // Geri sayim katmani
    // =================================================================
    function _geriSayimIsle(veri) {
        veri = veri || {};
        var katman = document.getElementById("yoraGeriSayim");
        if (!katman) { return; }

        var rakam = document.getElementById("yoraGeriSayimRakam");
        var not = document.getElementById("yoraGeriSayimNot");
        var kalan = veri.kalan;

        if (kalan === null || kalan === undefined) {
            katman.hidden = false;
            if (rakam) { rakam.textContent = "—"; }
            if (not) { not.textContent = window.YoraMessages.PreparingSystem; }
            return;
        }

        if (Number(kalan) <= 0) { katman.hidden = true; return; }

        katman.hidden = false;
        if (rakam) { rakam.textContent = String(kalan); }
        if (not) { not.textContent = veri.mesaj ? String(veri.mesaj) : window.YoraMessages.StartingScene; }
    }

    // =================================================================
    // Paket isleme
    // =================================================================
    function paketIsle(paket) {
        if (!paket || !paket.length) { return; }

        for (var i = 0; i < paket.length; i++) {
            var eleman = paket[i] || {};
            switch (eleman.tip) {
                case "metrik":    _metrikIsle(eleman.veri); break;
                case "durum":     durumGoster(eleman.veri); break;
                case "gerisayim": _geriSayimIsle(eleman.veri); break;
                case "log":       _logDagit(eleman.veri, eleman.zamanUtc); break;
                case "log-ozet":  _ozetEkle(eleman.veri, eleman.zamanUtc); break;
                case "senaryo":   _senaryoIsle(eleman.veri); break;
                case "kumandaBaglandi": _kumandaBaglandiIsle(eleman.veri); break;
                case "spiker":    _spikerAlindi(eleman.veri); break;
                case "kumanda":   _kumandaAlindi(eleman.veri); break;
                case "sahne":     _sahneIsle(eleman.veri); break;
                default:          _log("bilinmeyen paket ogesi", eleman); break;
            }
        }

        // PERF: batch boyunca biriken log satirlari tek seferde DOM'a yazilir.
        _logKanallariniAkit();
    }

    function _ekle(dizi, deger) {
        dizi.push(deger);
        if (dizi.length > PENCERE_NOKTA) { dizi.shift(); }
    }

    function _metrikIsle(veri) {
        if (!veri) { return; }

        var d = new Date();
        _ekle(_g.zaman, _ikiHane(d.getHours()) + ":" + _ikiHane(d.getMinutes()) + ":" + _ikiHane(d.getSeconds()));

        var islemSn = _grafikDeger(veri.islemSaniyede);
        var sifirPencere = !(islemSn > 0);

        _ekle(_g.eszamanli, _grafikDeger(veri.eszamanliKullanici));
        _ekle(_g.islemSn, islemSn);
        _ekle(_g.ortGecikme, sifirPencere ? null : _grafikDeger(veri.ortalamaGecikmeMs));
        _ekle(_g.p95, _grafikDeger(veri.p95GecikmeMs));
        _ekle(_g.kapi, _grafikDeger(veri.havuzKullanimYuzde));
        _ekle(_g.cpu, _grafikDeger(veri.cpuYuzde));
        _ekle(_g.kuyruk, _grafikDeger(veri.kuyrukDerinligi));

        _sonMetrik = veri;

        // PERF: alarm katmani/bandi yalnizca seviye ya da metin FIILEN
        // degistiginde yeniden cizilsin (eskiden her kirli frame'de calisirdi).
        var _oncekiAlarmSeviye = _alarmSeviye;
        var _oncekiAlarmMetin = _alarmMetin;
        _alarmDegerlendir(veri);
        if (_alarmSeviye !== _oncekiAlarmSeviye || _alarmMetin !== _oncekiAlarmMetin) {
            _alarmKirli = true;
        }

        _metrikKirli = true;
    }

    // =================================================================
    // PARCA 5.4 — Canli spiker (veri kabulu; cizim _cizimDongusu'nda)
    // =================================================================
    function _spikerAlindi(veri) {
        if (!veri || !veri.cumle) { return; }
        _spikerBekleyen = veri;
        _spikerKirli = true;
    }

    function _spikerCiz(veri) {
        var cumleEl = document.getElementById("yoraSpikerCumle");
        var kaynakEl = document.getElementById("yoraSpikerKaynak");
        if (!cumleEl) { return; }

        var yeniCumle = String(veri.cumle);
        var oncekiBos = cumleEl.classList.contains("yora-spiker-cumle--bos");
        var oncekiCumle = cumleEl.textContent;

        if (kaynakEl) {
            if (veri.kaynak === "ai" || veri.kaynak === "yerel") {
                kaynakEl.textContent = veri.kaynak === "ai" ? "AI" : window.YoraMessages.SourceLocal;
                kaynakEl.className = "yora-spiker-kaynak yora-spiker-kaynak--" + veri.kaynak;
                kaynakEl.hidden = false;
            } else {
                kaynakEl.hidden = true;
            }
        }

        // Ayni cumle tekrar gelirse (yerel uretici tek sablonu tekrarlayabilir)
        // yeniden animasyon yapma; kaynak etiketi yine de yukarida guncellendi.
        if (!oncekiBos && oncekiCumle === yeniCumle) { return; }

        // Gecmise yalnizca GERCEK bir onceki cumle eklenir, yer tutucu degil.
        if (!oncekiBos && oncekiCumle) {
            _spikerGecmiseEkle(oncekiCumle);
        }

        // PERF/yaris: onceki gecis zinciri hala calisiyor olabilir. Iptal edip
        // gorsel siniflari temiz baslangica cek, sonra yeniden basla — boylece
        // ust uste binen zincir ve "yarim kalmis" gorsel durum olusmaz.
        if (_spikerZ1) { window.clearTimeout(_spikerZ1); _spikerZ1 = null; }
        if (_spikerZ2) { window.clearTimeout(_spikerZ2); _spikerZ2 = null; }
        cumleEl.classList.remove("yora-spiker-cumle--giris");

        // Yumusak gecis: once soluklastir/kaydir, sonra metni degistirip
        // yumusakca geri getir. Ani degisim jurinin cumleyi kacirmasina yol acar.
        cumleEl.classList.add("yora-spiker-cumle--cikis");
        _spikerZ1 = window.setTimeout(function () {
            _spikerZ1 = null;
            cumleEl.textContent = yeniCumle;
            cumleEl.classList.remove("yora-spiker-cumle--bos");
            cumleEl.classList.remove("yora-spiker-cumle--cikis");
            cumleEl.classList.add("yora-spiker-cumle--giris");
            _spikerZ2 = window.setTimeout(function () {
                _spikerZ2 = null;
                cumleEl.classList.remove("yora-spiker-cumle--giris");
            }, 320);
        }, 200);
    }

    function _spikerGecmiseEkle(cumle) {
        var liste = document.getElementById("yoraSpikerGecmis");
        if (!liste) { return; }

        // Hizli ardisik spiker paketlerinde (gecis daha bitmeden yeni cumle)
        // ayni cumle iki kez arsivlenebiliyordu; ayni metni ust uste ekleme.
        if (liste.firstChild && liste.firstChild.textContent === cumle) { return; }

        var satir = document.createElement("div");
        satir.className = "yora-spiker-gecmis-satir";
        satir.textContent = cumle;
        liste.insertBefore(satir, liste.firstChild);

        while (liste.children.length > 3) {
            liste.removeChild(liste.lastChild);
        }
    }

    function _spikerPaneliSifirla() {
        var cumleEl = document.getElementById("yoraSpikerCumle");
        if (cumleEl) {
            cumleEl.textContent = window.YoraMessages.LiveCommentaryAppearsWhenARunStarts;
            cumleEl.className = "yora-spiker-cumle yora-spiker-cumle--bos";
        }

        var kaynakEl = document.getElementById("yoraSpikerKaynak");
        if (kaynakEl) { kaynakEl.hidden = true; }

        var gecmisEl = document.getElementById("yoraSpikerGecmis");
        if (gecmisEl) { _bosalt(gecmisEl); }

        if (_spikerZ1) { window.clearTimeout(_spikerZ1); _spikerZ1 = null; }
        if (_spikerZ2) { window.clearTimeout(_spikerZ2); _spikerZ2 = null; }
        _spikerBekleyen = null;
        _spikerKirli = false;
    }

    // =================================================================
    // PARCA 5.4 — Juri kumanda yansimasi (veri kabulu; cizim _cizimDongusu'nda)
    // =================================================================
    function _kumandaAlindi(veri) {
        if (!veri) { return; }
        _kumandaBekleyen = veri;
        _kumandaKirli = true;
    }

    function _kumandaCiz(veri) {
        var serit = document.getElementById("yoraKumandaSerit");
        var metin = document.getElementById("yoraKumandaSeritMetin");
        if (!serit || !metin) { return; }

        var yuzde = _grafikDeger(veri.yuzde);
        var hedef = _grafikDeger(veri.hedef);

        var parcalar = [];
        parcalar.push(yuzde === null ? "—" : ("%" + Math.round(yuzde)));
        parcalar.push(hedef === null ? window.YoraMessages.Users : ("~" + Math.round(hedef) + window.YoraMessages.Users2));
        metin.textContent = parcalar.join(" → ");

        if (_kumandaSeritZamanlayici) { window.clearTimeout(_kumandaSeritZamanlayici); _kumandaSeritZamanlayici = null; }
        if (_kumandaSeritGizlemeZamanlayici) { window.clearTimeout(_kumandaSeritGizlemeZamanlayici); _kumandaSeritGizlemeZamanlayici = null; }

        serit.hidden = false;
        // Onceki gosterim hala solmakta olabilir; sinifi kaldirip bir sonraki
        // frame'de tekrar eklemek gecisin HER SEFERINDE calismasini saglar
        // (ust uste hizli vites degisimlerinde serit "takilmaz").
        serit.classList.remove("yora-kumanda-serit--gorunur");
        _raf(function () {
            _raf(function () { serit.classList.add("yora-kumanda-serit--gorunur"); });
        });

        _kumandaSeritZamanlayici = window.setTimeout(function () {
            serit.classList.remove("yora-kumanda-serit--gorunur");
            _kumandaSeritGizlemeZamanlayici = window.setTimeout(function () {
                serit.hidden = true;
            }, 320); // .yora-kumanda-serit CSS transition suresiyle AYNI
        }, 3500);

        _kartVurgula("yoraKartEszamanli");
    }

    /// Bir metrik kartina kisa, abartisiz bir vurgu animasyonu uygular.
    function _kartVurgula(kartId) {
        var kart = document.getElementById(kartId);
        if (!kart) { return; }

        // PERF/yaris: onceki temizleme zamanlayicisini iptal et; yoksa 900 ms
        // icinde iki kumanda paketi gelirse iki timeout sinifi cakisir.
        if (_kartVurguZ) { window.clearTimeout(_kartVurguZ); _kartVurguZ = null; }

        kart.classList.remove("yora-metrik-kart--vurgu");
        // Reflow zorlanir ki sinif ust uste eklenirse animasyon HER SEFERINDE
        // yeniden baslasin (CSS animation ayni sinifin tekrarinda tetiklenmez).
        void kart.offsetWidth;
        kart.classList.add("yora-metrik-kart--vurgu");

        _kartVurguZ = window.setTimeout(function () {
            _kartVurguZ = null;
            kart.classList.remove("yora-metrik-kart--vurgu");
        }, 900);
    }

    function _kumandaSeridiSifirla() {
        if (_kumandaSeritZamanlayici) { window.clearTimeout(_kumandaSeritZamanlayici); _kumandaSeritZamanlayici = null; }
        if (_kumandaSeritGizlemeZamanlayici) { window.clearTimeout(_kumandaSeritGizlemeZamanlayici); _kumandaSeritGizlemeZamanlayici = null; }
        if (_kartVurguZ) { window.clearTimeout(_kartVurguZ); _kartVurguZ = null; }

        var serit = document.getElementById("yoraKumandaSerit");
        if (serit) {
            serit.hidden = true;
            serit.classList.remove("yora-kumanda-serit--gorunur");
        }

        var vurguluKart = document.getElementById("yoraKartEszamanli");
        if (vurguluKart) { vurguluKart.classList.remove("yora-metrik-kart--vurgu"); }

        _kumandaBekleyen = null;
        _kumandaKirli = false;
    }

    // =================================================================
    // PARCA 5.4 — QR kose vurgusu (sahne adiminin YALNIZCA OKUNMASI)
    // =================================================================
    function _qrVurguAyarla(aktif) {
        var el = document.getElementById("yoraQrKoseli");
        if (!el) { return; }
        if (aktif) { el.classList.add("yora-qr-koseli--vurgu"); }
        else { el.classList.remove("yora-qr-koseli--vurgu"); }
    }

    // "sahne" paketi: { adim, bilgi }. Adim KODDAN gelir (YoraSahneAdimi
    // enum adi); istemci burada yalniz eslemeyi okur, faz/durum URETMEZ.
    function _sahneIsle(veri) {
        if (!veri) { return; }
        var adim = veri.adim || "";

        if (adim === window.YoraMessages.Free) {
            _serbestModAktif = true;
            _qrVurguAyarla(false);
            return;
        }

        _serbestModAktif = false;

        var aktifMi = false;
        for (var i = 0; i < _AKTIF_SAHNE_ADIMLARI.length; i++) {
            if (_AKTIF_SAHNE_ADIMLARI[i] === adim) { aktifMi = true; break; }
        }
        _qrVurguAyarla(aktifMi);
    }

    function _qrKoseliniHazirla() {
        var img = document.getElementById("yoraQrKoseliImg");
        var yok = document.getElementById("yoraQrKoseliYok");
        if (!img) { return; }

        // Gorsel yuklenemezse (Berk henuz koymadiysa) widget BOZULMAZ:
        // img gizlenir, yerine sessiz bir yer tutucu gelir.
        img.addEventListener("error", function () {
            img.hidden = true;
            if (yok) { yok.hidden = false; }
        });
    }

    // =================================================================
    // KANAL A — Ana Akis
    // =================================================================
    function _seviyeBilgi(seviye) {
        switch (Number(seviye)) {
            case 1: return { no: 1, kisa: window.YoraMessages.INFO };
            case 2: return { no: 2, kisa: window.YoraMessages.RULE };
            case 3: return { no: 3, kisa: window.YoraMessages.ERROR };
            case 4: return { no: 4, kisa: window.YoraMessages.CRITICAL };
            default: return { no: 0, kisa: "—" };
        }
    }

    function _anaSatirDom(veri, zamanUtc) {
        var sev = _seviyeBilgi(veri.seviye);
        var satir = document.createElement("div");
        satir.className = "yora-log-satir yora-log-seviye-" + sev.no;

        var saat = document.createElement("span");
        saat.className = "yora-log-saat";
        saat.textContent = _saatMs(zamanUtc || veri.zamanUtc);
        satir.appendChild(saat);

        var rozet = document.createElement("span");
        rozet.className = "yora-log-rozet";
        rozet.textContent = sev.kisa;
        satir.appendChild(rozet);

        // Faz etiketi: DAIMA sunucudan (veri.fazKodu). Bos ise alan yok.
        if (veri.fazKodu) {
            var faz = document.createElement("span");
            faz.className = "yora-log-faz";
            faz.textContent = "[" + veri.fazKodu + "]";
            satir.appendChild(faz);
        }

        var govde = document.createElement("span");
        govde.className = "yora-log-metin";
        var parca = [];
        if (veri.ogrenciNo) { parca.push(veri.ogrenciNo); }
        if (veri.dersKodu) { parca.push(veri.dersKodu); }
        if (veri.mesaj) { parca.push(veri.mesaj); }
        if (veri.sureMs !== null && veri.sureMs !== undefined) { parca.push(veri.sureMs + " ms"); }
        govde.textContent = parca.join(" · ");
        satir.appendChild(govde);

        return satir;
    }

    // PERF: satir DOM'a HEMEN yazilmaz; batch fragmanina birikir.
    function _anaAkisEkle(satirDom) {
        if (!_anaFragman) { _anaFragman = document.createDocumentFragment(); }
        _anaFragman.appendChild(satirDom);
        _anaFragmanSayi++;
    }

    // PERF: batch sonunda TEK appendChild + TEK budama + TEK scrollTop.
    function _anaAkisAkit() {
        if (!_anaFragman) { return; }
        var frag = _anaFragman;
        var eklenen = _anaFragmanSayi;
        _anaFragman = null;
        _anaFragmanSayi = 0;

        var liste = document.getElementById("logAna");
        if (!liste) { return; }
        _bosMesajTemizle(liste);

        liste.appendChild(frag);

        var fazla = liste.children.length - ANA_DOM_SINIR;
        for (var i = 0; i < fazla; i++) { liste.removeChild(liste.firstChild); }

        if (_anaKilitli) {
            _anaBekleyen += eklenen;
            _anaRozetGuncelle();
        } else {
            liste.scrollTop = liste.scrollHeight;
        }
    }

    // Kanal A + Kanal C fragmanlarini birlikte akitir (paketIsle sonunda ve
    // ilk DurumuGetir log tekrar oynatiminin sonunda cagrilir).
    function _logKanallariniAkit() {
        _anaAkisAkit();
        _guvenlikAkit();
    }

    function _anaRozetGuncelle() {
        var rozet = document.getElementById("logAnaYeniRozet");
        var sayi = document.getElementById("logAnaYeniSayi");
        if (!rozet) { return; }
        if (_anaKilitli && _anaBekleyen > 0) {
            if (sayi) { sayi.textContent = _anaBekleyen; }
            rozet.hidden = false;
        } else {
            rozet.hidden = true;
        }
    }

    function _ozetEkle(veri, zamanUtc) {
        var satir = document.createElement("div");
        satir.className = "yora-log-satir yora-log-ozet-satir";

        var saat = document.createElement("span");
        saat.className = "yora-log-saat";
        saat.textContent = _saatMs(zamanUtc);
        satir.appendChild(saat);

        var m = document.createElement("span");
        m.className = "yora-log-metin";
        m.textContent = (veri && veri.mesaj) ? veri.mesaj : window.YoraMessages.Summary;
        satir.appendChild(m);

        _anaAkisEkle(satir);
    }

    // =================================================================
    // KUMANDA BAGLANTI BILDIRIMI (FFB 5.1-ek6)
    // -----------------------------------------------------------------
    // Sunucu (YoraKumandaController.PinDogrula basarili donunce) bu olayi
    // YoraYayinci uzerinden (normal batching kuyrugu, seansSifirlandi'nin
    // AKSINE dogrudan Clients.All DEGIL) operator grubuna yollar. Kart'in
    // kendi DOM/animasyon mantigi Merkez.cshtml'in yerel IIFE'sinde kalir
    // (bkz. o dosyanin "KUMANDA KODU KARTI DAVRANISI" bolumu); burada
    // yalnizca dar bir kancaya YONLENDIRME yapilir.
    // =================================================================
    function _kumandaBaglandiIsle(veri) {
        try {
            if (window.YoraKumandaKart && typeof window.YoraKumandaKart.kumandaBaglandiIsle === "function") {
                window.YoraKumandaKart.kumandaBaglandiIsle(veri);
            }
        } catch (e) {
            _log("kumandaBaglandi isleme hatasi", e);
        }
    }

    // =================================================================
    // KANAL B — Senaryo Seridi
    // =================================================================
    function _senaryoIsle(veri) {
        if (!veri) { return; }

        var kod = _al(veri, "kod", "Kod");
        if (!kod) { return; }

        var basliyor = (_al(veri, "durum", "Durum") === "basliyor");

        var liste = document.getElementById("logSenaryo");
        if (!liste) { return; }
        _bosMesajTemizle(liste);

        var kart = _senaryoKartlari[kod];
        if (!kart) {
            kart = document.createElement("div");
            kart.className = "yora-senaryo-kart yora-senaryo-kart--girus";
            // Kanal B: en yeni kart EN USTTE (birikir, akmaz) — appendChild degil.
            liste.insertBefore(kart, liste.firstChild);
            _senaryoKartlari[kod] = kart;
            _senaryoSira.push(kod);

            while (_senaryoSira.length > SENARYO_KART_SINIR) {
                var enEski = _senaryoSira.shift();
                var eskiDom = _senaryoKartlari[enEski];
                if (eskiDom && eskiDom.parentNode) { eskiDom.parentNode.removeChild(eskiDom); }
                delete _senaryoKartlari[enEski];
            }
        }

        if (basliyor) {
            _senaryoKartDoldur(kart, {
                kod: kod,
                ad: _al(veri, "ad", "Ad") || kod,
                faz: _fazEtiket(kod) || null,
                durum: "calisiyor",
                aciklama: _al(veri, "aciklama", "Aciklama") || "",
                bulgular: [],
                sureMs: null,
                hata: null
            });
        } else {
            var basarili = _al(veri, "basarili", "Basarili");
            _senaryoKartDoldur(kart, {
                kod: kod,
                ad: _al(veri, "ad", "Ad") || kod,
                faz: _fazEtiket(kod) || _al(veri, "fazKodu", "FazKodu") || null,
                durum: basarili ? "basarili" : "basarisiz",
                aciklama: "",
                bulgular: _al(veri, "bulgular", "Bulgular") || [],
                sureMs: _al(veri, "sureMs", "SureMs"),
                hata: _al(veri, "hataMesaji", "HataMesaji") || null
            });
        }

        // En yeni kart ustte ve SABIT kalir; liste yukari kaydirilmaz.
        liste.scrollTop = 0;
    }

    function _senaryoKartDoldur(kart, m) {
        // PERF: ayni icerik tekrar gelirse (ayni batch icinde birden fazla
        // "sonuc" repaint'i, ya da "basliyor" sonrasi ayni durum) karti
        // sifirdan yikip yeniden kurma — DOM'a hic dokunma. Frekans dusuk
        // oldugu icin tam alan-bazli diff yerine imza karsilastirmasi yeter
        // (bir sonraki adimda bu DOM zaten kokten degisecek).
        var bulguImza = (m.bulgular && m.bulgular.length) ? m.bulgular.join("\x1e") : "";
        var imza = m.durum + "\x1f" + (m.ad || "") + "\x1f" + (m.faz || "") + "\x1f" +
            (m.hata || "") + "\x1f" + (m.sureMs == null ? "" : m.sureMs) + "\x1f" +
            (m.aciklama || "") + "\x1f" + bulguImza;
        if (kart._yoraImza === imza) { return; }
        kart._yoraImza = imza;

        // Giris animasyonu sinifini (varsa) koru — yeniden doldurma onu iptal etmesin.
        var girus = (kart.className.indexOf("yora-senaryo-kart--girus") !== -1)
            ? " yora-senaryo-kart--girus" : "";
        kart.className = "yora-senaryo-kart yora-senaryo-kart--" + m.durum + girus;
        _bosalt(kart);

        var ust = document.createElement("div");
        ust.className = "yora-senaryo-ust";

        var ad = document.createElement("span");
        ad.className = "yora-senaryo-ad";
        ad.textContent = window.YoraScenarioTitles[m.kod] || m.ad;
        ust.appendChild(ad);

        if (m.faz) {
            var faz = document.createElement("span");
            faz.className = "yora-senaryo-faz";
            faz.textContent = m.faz;
            ust.appendChild(faz);
        }

        var rozet = document.createElement("span");
        rozet.className = "yora-senaryo-rozet yora-senaryo-rozet--" + m.durum;
        rozet.textContent = m.durum === "calisiyor" ? window.YoraMessages.Running :
            (m.durum === "basarili" ? window.YoraMessages.Passed : window.YoraMessages.Failed);
        ust.appendChild(rozet);

        kart.appendChild(ust);

        if (m.bulgular && m.bulgular.length) {
            var ul = document.createElement("ul");
            ul.className = "yora-senaryo-bulgular";
            for (var i = 0; i < m.bulgular.length; i++) {
                var li = document.createElement("li");
                li.textContent = m.bulgular[i];
                ul.appendChild(li);
            }
            kart.appendChild(ul);
        } else if (m.durum === "calisiyor" && m.aciklama) {
            var ac = document.createElement("div");
            ac.className = "yora-senaryo-aciklama";
            ac.textContent = document.documentElement.lang === "en"
                ? window.YoraScenarioDescriptions[m.kod] || m.aciklama : m.aciklama;
            kart.appendChild(ac);
        }

        if (m.hata) {
            var h = document.createElement("div");
            h.className = "yora-senaryo-hata";
            h.textContent = m.hata;
            kart.appendChild(h);
        }

        if (m.sureMs !== null && m.sureMs !== undefined) {
            var sr = document.createElement("div");
            sr.className = "yora-senaryo-sure";
            sr.textContent = m.sureMs + " ms";
            kart.appendChild(sr);
        }
    }

    // =================================================================
    // KANAL C — Guvenlik Seridi
    // =================================================================
    function _guvenlikMi(veri) {
        if (!veri) { return false; }
        if (Number(veri.seviye) === 4) { return true; }
        var k = String(veri.senaryoKodu || "").toUpperCase();
        for (var i = 0; i < GUVENLIK_SENARYOLARI.length; i++) {
            if (GUVENLIK_SENARYOLARI[i] === k) { return true; }
        }
        return false;
    }

    // PERF: satiri kurar ama DOM'a HEMEN yazmaz; batch fragmanina birikir.
    function _guvenlikEkle(veri, zamanUtc, sayaciArtir) {
        var satir = document.createElement("div");
        satir.className = "yora-log-satir yora-guvenlik-satir";

        var saat = document.createElement("span");
        saat.className = "yora-log-saat";
        saat.textContent = _saatMs(zamanUtc || veri.zamanUtc);
        satir.appendChild(saat);

        var m = document.createElement("span");
        m.className = "yora-log-metin";
        m.textContent = veri.mesaj || window.YoraMessages.AttemptFallback;
        satir.appendChild(m);

        var kim = veri.brKodu || veri.senaryoKodu || veri.fazKodu;
        if (kim) {
            var k = document.createElement("span");
            k.className = "yora-guvenlik-kural";
            k.textContent = kim;
            satir.appendChild(k);
        }

        if (!_guvenlikFragman) { _guvenlikFragman = document.createDocumentFragment(); }
        _guvenlikFragman.appendChild(satir);
        if (sayaciArtir) { _guvenlikYeniSayac++; }
    }

    // PERF: batch sonunda TEK appendChild + TEK budama + TEK scrollTop + tek
    // sayac guncellemesi.
    function _guvenlikAkit() {
        if (!_guvenlikFragman) { return; }
        var frag = _guvenlikFragman;
        var yeniSayac = _guvenlikYeniSayac;
        _guvenlikFragman = null;
        _guvenlikYeniSayac = 0;

        var liste = document.getElementById("logGuvenlik");
        if (!liste) { return; }
        _bosMesajTemizle(liste);

        liste.appendChild(frag);

        var fazla = liste.children.length - GUVENLIK_DOM_SINIR;
        for (var i = 0; i < fazla; i++) { liste.removeChild(liste.firstChild); }
        liste.scrollTop = liste.scrollHeight;

        if (yeniSayac > 0) {
            _guvenlikSayac += yeniSayac;
            var s = document.getElementById("logGuvenlikSayac");
            if (s) { s.textContent = _guvenlikSayac; }
        }
    }

    function _logDagit(veri, zamanUtc) {
        if (!veri) { return; }
        _anaAkisEkle(_anaSatirDom(veri, zamanUtc));
        if (_guvenlikMi(veri)) {
            _guvenlikEkle(veri, zamanUtc, Number(veri.seviye) === 4);
        }
    }

    // =================================================================
    // Chart.js kurulumu (v4.4.1 - Transkript.cshtml deseni)
    // =================================================================
    function _eksen(ekstra) {
        // YORA "War Room" tema (yora.css v=4 ile esli): cok soluk siber-mavi
        // izgara, soluk eksen yazilari. Renkler statiktir — her _cizimDongusu
        // frame'inde yeniden hesaplanmaz, kurulus config'inde bir kez set edilir.
        return $.extend(true, {
            beginAtZero: true,
            ticks: { color: "#61769c", maxTicksLimit: 5, font: { family: "ui-monospace, Consolas, monospace", size: 10 } },
            grid: { color: "rgba(255, 170, 0, 0.07)", drawBorder: false },
            border: { color: "rgba(120, 165, 220, 0.20)" },
            title: { color: "#61769c", display: true, font: { size: 10 } }
        }, ekstra || {});
    }

    function _secenekler(eksenTanim) {
        var scales = {
            x: {
                ticks: { color: "#61769c", maxTicksLimit: 6, autoSkip: true, font: { family: "ui-monospace, Consolas, monospace", size: 10 } },
                grid: { display: false },
                border: { color: "rgba(120, 165, 220, 0.20)" }
            }
        };
        for (var k in eksenTanim) {
            if (eksenTanim.hasOwnProperty(k)) { scales[k] = _eksen(eksenTanim[k]); }
        }
        return {
            responsive: true,
            maintainAspectRatio: false,
            animation: false,
            interaction: { mode: "index", intersect: false },
            plugins: {
                legend: {
                    labels: {
                        color: "#e8f1ff",
                        boxWidth: 10,
                        boxHeight: 10,
                        usePointStyle: true,
                        font: { family: "ui-monospace, Consolas, monospace", size: 10 }
                    }
                },
                tooltip: {
                    enabled: true,
                    backgroundColor: "rgba(6, 11, 22, 0.95)",
                    borderColor: "rgba(255, 170, 0, 0.45)",
                    borderWidth: 1,
                    titleColor: "#ffaa00",
                    bodyColor: "#e8f1ff",
                    titleFont: { family: "ui-monospace, Consolas, monospace", size: 11 },
                    bodyFont: { family: "ui-monospace, Consolas, monospace", size: 11 },
                    padding: 10,
                    displayColors: true,
                    cornerRadius: 6
                }
            },
            scales: scales
        };
    }

    function _grafikleriKur() {
        if (typeof Chart === "undefined") {
            _log("Chart.js yuklenemedi - grafikler cizilmeyecek, 'bekleniyor' katmani kalir");
            return;
        }

        var c1 = document.getElementById("grafikYuk");
        var c2 = document.getElementById("grafikGecikme");
        if (!c1 || !c2) { return; }

        // Dataset renkleri yora.css v=5 renk hiyerarsisiyle ESLI:
        //   Eszamanli Kullanici -> taktiksel kehribar (#ffaa00, birincil vurgu)
        //   Islem / sn          -> fosforlu zumru yesil (#00ff9d)
        //   Ort. Gecikme        -> amber/kehribar (#ffb703)
        //   P95 Gecikme         -> turuncu (#ff7a1f, kesik cizgi)
        //   Kuyruk Derinligi    -> mor (#b98cff, bar)
        _grafik1 = new Chart(c1.getContext("2d"), {
            type: "line",
            data: {
                labels: _g.zaman,
                datasets: [
                    {
                        label: window.YoraMessages.ConcurrentUsers, data: _g.eszamanli, yAxisID: "y",
                        borderColor: "#ffaa00", backgroundColor: "rgba(255, 170, 0, 0.14)",
                        borderWidth: 2, fill: true, tension: 0.25, pointRadius: 0, spanGaps: false
                    },
                    {
                        label: window.YoraMessages.OperationsSec, data: _g.islemSn, yAxisID: "y1",
                        borderColor: "#00ff9d", backgroundColor: "#00ff9d",
                        borderWidth: 2, fill: false, tension: 0.25, pointRadius: 0, spanGaps: false
                    }
                ]
            },
            options: _secenekler({
                y:  { position: "left",  title: { text: window.YoraMessages.ConcurrentUsers } },
                y1: { position: "right", title: { text: window.YoraMessages.OperationsSec }, grid: { drawOnChartArea: false } }
            })
        });

        _grafik2 = new Chart(c2.getContext("2d"), {
            type: "line",
            data: {
                labels: _g.zaman,
                datasets: [
                    {
                        label: window.YoraMessages.AverageLatency, data: _g.ortGecikme, yAxisID: "y",
                        borderColor: "#ffb703", backgroundColor: "#ffb703",
                        borderWidth: 2, fill: false, tension: 0.25, pointRadius: 0, spanGaps: false
                    },
                    {
                        label: window.YoraMessages.P95Latency, data: _g.p95, yAxisID: "y",
                        borderColor: "#ff7a1f", backgroundColor: "#ff7a1f",
                        borderWidth: 2, borderDash: [4, 3], fill: false, tension: 0.25, pointRadius: 0, spanGaps: false
                    },
                    {
                        type: "bar", label: window.YoraMessages.QueueDepth, data: _g.kuyruk, yAxisID: "y1",
                        backgroundColor: "rgba(185, 140, 255, 0.32)", borderColor: "rgba(185, 140, 255, 0.75)", borderWidth: 1
                    }
                ]
            },
            options: _secenekler({
                y:  { position: "left",  title: { text: window.YoraMessages.Latency } },
                y1: { position: "right", title: { text: window.YoraMessages.Queue }, grid: { drawOnChartArea: false } }
            })
        });

        _grafiklerHazir = true;
    }

    // =================================================================
    // Render dongusu (cizim ritmi paket ritminden AYRI)
    // =================================================================
    function _cizimDongusu() {
        _raf(_cizimDongusu);

        if (!_metrikKirli && !_spikerKirli && !_kumandaKirli && !_alarmKirli) { return; }

        try {
            // --- Metrik: kartlar + sparkline + iki grafik ---
            // Yalnizca YENI metrik verisi geldiginde. Bir spiker/kumanda paketi
            // artik grafik/sparkline yeniden cizimini TETIKLEMEZ.
            if (_metrikKirli) {
                _metrikKirli = false;
                _kartlariCiz();
                if (_grafiklerHazir) {
                    _suggestedMaxAyarla(_grafik1, ["y"], [_g.eszamanli]);
                    _suggestedMaxAyarla(_grafik1, ["y1"], [_g.islemSn]);
                    _suggestedMaxAyarla(_grafik2, ["y"], [_g.ortGecikme, _g.p95]);
                    _suggestedMaxAyarla(_grafik2, ["y1"], [_g.kuyruk]);
                    _grafik1.update("none");
                    _grafik2.update("none");
                    _bosKatmaniGizle();
                }
            }

            // --- Alarm katmani/bandi: yalnizca seviye/metin fiilen degistiyse ---
            if (_alarmKirli) {
                _alarmKirli = false;
                _alarmCiz();
            }

            // PARCA 5.4: veri paketIsle'de ANINDA modele yazildi (_spikerBekleyen /
            // _kumandaBekleyen), asil DOM/animasyon guncellemesi burada, rAF
            // ritminde yapilir (render kisitlamasi 4.2 spiker/kumanda icin de gecerli).
            if (_spikerKirli) {
                _spikerKirli = false;
                if (_spikerBekleyen) {
                    var _sb = _spikerBekleyen;
                    _spikerBekleyen = null;
                    _spikerCiz(_sb);
                }
            }
            if (_kumandaKirli) {
                _kumandaKirli = false;
                if (_kumandaBekleyen) {
                    var _kb = _kumandaBekleyen;
                    _kumandaBekleyen = null;
                    _kumandaCiz(_kb);
                }
            }
        } catch (e) {
            _log("cizim dongusu hatasi", e);
        }
    }

    function _rollingMax(diziler) {
        var m = 0, bulundu = false;
        for (var i = 0; i < diziler.length; i++) {
            var a = diziler[i];
            for (var j = 0; j < a.length; j++) {
                if (a[j] === null || a[j] === undefined) { continue; }
                bulundu = true;
                if (a[j] > m) { m = a[j]; }
            }
        }
        return bulundu ? m : null;
    }

    function _suggestedMaxAyarla(chart, eksenAdlar, diziler) {
        var mx = _rollingMax(diziler);
        for (var i = 0; i < eksenAdlar.length; i++) {
            var eksen = chart.options.scales[eksenAdlar[i]];
            if (!eksen) { continue; }
            eksen.suggestedMax = (mx === null || mx <= 0) ? undefined : Math.ceil(mx * 1.15);
        }
    }

    function _bosKatmaniGizle() {
        if (_g.zaman.length < 2) { return; }
        var a = document.getElementById("grafikYukBos");
        var b = document.getElementById("grafikGecikmeBos");
        if (a) { a.hidden = true; }
        if (b) { b.hidden = true; }
    }

    // =================================================================
    // Metrik kartlari + sparkline
    // =================================================================
    function _kartYaz(id, deger) {
        var el = document.getElementById(id);
        if (!el) { return; }

        var metin = _kartMetin(deger);
        el.textContent = metin;
        el.className = (metin === "—") ? "yora-metrik-deger bos" : "yora-metrik-deger";

        var birim = el.parentNode ? el.parentNode.querySelector(".yora-metrik-birim") : null;
        if (birim) { birim.hidden = (metin === "—"); }
    }

    function _kartlariCiz() {
        var v = _sonMetrik || {};

        _kartYaz("mEszamanli", v.eszamanliKullanici);
        _kartYaz("mIslemSn", v.islemSaniyede);

        var sifirPencere = !(Number(v.islemSaniyede) > 0);
        _kartYaz("mOrtGecikme", sifirPencere ? null : v.ortalamaGecikmeMs);
        _kartYaz("mP95", v.p95GecikmeMs);
        _kartYaz("mKapi", v.havuzKullanimYuzde);
        _kartYaz("mCpu", v.cpuYuzde);

        _sparklineCiz(document.getElementById("sparkEszamanli"), _g.eszamanli);
        _sparklineCiz(document.getElementById("sparkIslemSn"), _g.islemSn);
        _sparklineCiz(document.getElementById("sparkOrtGecikme"), _g.ortGecikme);
        _sparklineCiz(document.getElementById("sparkP95"), _g.p95);
        _sparklineCiz(document.getElementById("sparkKapi"), _g.kapi);
        _sparklineCiz(document.getElementById("sparkCpu"), _g.cpu);
    }

    function _sparklineCiz(el, dizi) {
        if (!el) { return; }

        var pencere = dizi.slice(-SPARK_NOKTA);
        var gecerli = [];
        for (var i = 0; i < pencere.length; i++) {
            if (pencere[i] !== null && pencere[i] !== undefined) { gecerli.push(pencere[i]); }
        }
        if (gecerli.length < 2) { el.innerHTML = ""; return; }

        var enAz = Math.min.apply(null, gecerli);
        var enCok = Math.max.apply(null, gecerli);
        var aralik = (enCok - enAz) || 1;

        var w = el.clientWidth || 120;
        var h = el.clientHeight || 22;
        var n = pencere.length;
        var noktalar = [];

        for (var k = 0; k < n; k++) {
            if (pencere[k] === null || pencere[k] === undefined) { continue; }
            var px = (n === 1) ? 0 : (k / (n - 1)) * w;
            var py = h - ((pencere[k] - enAz) / aralik) * (h - 2) - 1;
            noktalar.push(px.toFixed(1) + "," + py.toFixed(1));
        }

        el.innerHTML =
            '<svg viewBox="0 0 ' + w + ' ' + h + '" preserveAspectRatio="none" width="100%" height="100%">' +
            '<polyline fill="none" stroke="currentColor" stroke-width="1.5" points="' + noktalar.join(" ") + '"/>' +
            '</svg>';
    }

    // =================================================================
    // SEANS SIFIRLAMA (FFB 5.1-ek5) — sayfa YENIDEN YUKLENMEDEN calisir.
    // Tetikleyiciler: (a) [SEANSI SIFIRLA] butonunun basarili AJAX yaniti,
    // (b) sunucudan gelen "seansSifirlandi" SignalR olayi (baglan() icinde
    // _proxy.client.seansSifirlandi olarak baglanir) — boylece operator
    // haricinde acik olan baska bir operator sekmesi de senkronize kalir.
    // Bu olay YoraYayinci kuyrugunu KULLANMAZ (bkz. YoraKosuServisi.cs
    // SeansSifirlandiYayinla XML doc), dolayisiyla paketIsle/topluPaket
    // uzerinden DEGIL, ayri bir hub client metoduyla gelir.
    // =================================================================
    function arayuzuSifirla() {
        try {
            // --- Bekleyen render/log tamponlari: sifirlamadan onceki batch
            //     artiklari taze ekrana sizmasin ---
            _anaFragman = null;
            _anaFragmanSayi = 0;
            _guvenlikFragman = null;
            _guvenlikYeniSayac = 0;
            _metrikKirli = false;
            _spikerKirli = false;
            _kumandaKirli = false;
            _alarmKirli = false;

            // --- Grafik dizileri (kayan pencere) + sparkline'lar ---
            _g.zaman.length = 0;
            _g.eszamanli.length = 0;
            _g.islemSn.length = 0;
            _g.ortGecikme.length = 0;
            _g.p95.length = 0;
            _g.kapi.length = 0;
            _g.cpu.length = 0;
            _g.kuyruk.length = 0;
            _sonMetrik = null;

            if (_grafiklerHazir) {
                if (_grafik1) { _grafik1.update("none"); }
                if (_grafik2) { _grafik2.update("none"); }
            }

            var grafikYukBos = document.getElementById("grafikYukBos");
            var grafikGecikmeBos = document.getElementById("grafikGecikmeBos");
            if (grafikYukBos) { grafikYukBos.hidden = false; }
            if (grafikGecikmeBos) { grafikGecikmeBos.hidden = false; }

            // --- Metrik kartlari "—" durumuna ---
            _kartlariCiz();

            // --- Uc log kanali ---
            _logKanaliSifirla("logAna", window.YoraMessages.EventsAppearWhenARunStarts);
            _logKanaliSifirla("logSenaryo", window.YoraMessages.CardsAppearAsScenariosRun);
            _logKanaliSifirla("logGuvenlik", window.YoraMessages.RejectedAttemptsFromSecurityScenariosAppearHere);

            _anaKilitli = false;
            _anaBekleyen = 0;
            _anaRozetGuncelle();

            _senaryoKartlari = {};
            _senaryoSira = [];
            _bannerKaldir();
            _bannerSenaryo = null;

            _guvenlikSayac = 0;
            var guvenlikSayacEl = document.getElementById("logGuvenlikSayac");
            if (guvenlikSayacEl) { guvenlikSayacEl.textContent = "0"; }

            // --- Alarm seviyesi ---
            _alarmSifirla();

            // --- Spiker paneli, kumanda seridi, QR vurgusu (Parca 5.4) ---
            _spikerPaneliSifirla();
            _kumandaSeridiSifirla();
            _serbestModAktif = false;
            _qrVurguAyarla(false);

            // --- Ust bar: durum rozeti + kronometre ---
            kronometreSifirla();
            durumGoster({ kosuDurumu: "Bosta" });

            // --- QR/PIN kartı acıksa kapat (Merkez.cshtml'in kendi bilesenidir,
            //     yora.js sadece DOM id'siyle sessizce kapatir). ---
            var kumandaKoduKart = document.getElementById("yoraKumandaKoduKart");
            if (kumandaKoduKart) { kumandaKoduKart.hidden = true; }

            // --- Dogrulama paneli acıksa kapat: gosterdigi kiyaslama artik gecersiz. ---
            _dogrulamaKapat();

            // --- Kapanis raporu (FFB 6.3): loader/modal kapat, durumu sifirla. ---
            _raporLoaderKapat();
            _raporModalKapat();
            _raporUretiliyor = false;
            _notionGonderiliyor = false;
            _sonRaporMd = null;
            _sonRaporKosuId = null;
            _notionRozetAyarla(null, "");

            // --- Ilk baglanmadaki "son loglar" tekrar oynatilabilsin diye sifirla. ---
            _ilkLoglarAlindi = false;

            _log("arayuz sifirlandi (seans sifirlama)");
        } catch (e) {
            _log("arayuzuSifirla hatasi", e);
        }
    }

    function _logKanaliSifirla(elemanId, bosMesaj) {
        var liste = document.getElementById(elemanId);
        if (!liste) { return; }

        _bosalt(liste);

        var bos = document.createElement("div");
        bos.className = "yora-log-bos";
        bos.textContent = bosMesaj;
        liste.appendChild(bos);
    }

    // =================================================================
    // DOGRULAMA PANELI
    // =================================================================
    function _dogrulamaAc() {
        var k = document.getElementById("yoraDogrulamaPanel");
        if (k) { k.hidden = false; }
    }

    function _dogrulamaKapat() {
        var k = document.getElementById("yoraDogrulamaPanel");
        if (k) { k.hidden = true; }
    }

    function _dogrulamaGetir(btn) {
        var durum = document.getElementById("yoraDogrulamaDurum");
        var govde = document.getElementById("yoraDogrulamaGovde");
        if (durum) { durum.hidden = false; durum.textContent = window.YoraMessages.QueryingLiveTables; }
        if (govde) { govde.hidden = true; }

        App.ajaxGonder("/Yora/Dogrulama", {}, btn || null, function (yanit) {
            if (!yanit || !yanit.Basarili || !yanit.Veri) {
                if (durum) { durum.textContent = (yanit && yanit.Mesaj) ? yanit.Mesaj : window.YoraMessages.CouldNotRetrieveVerificationResults; }
                return;
            }
            _dogrulamaDoldur(yanit.Veri);
        });
    }

    function _dgHucre(tr, metin, sinif) {
        var td = document.createElement("td");
        td.textContent = metin;
        if (sinif) { td.className = sinif; }
        tr.appendChild(td);
        return td;
    }

    function _dgRozet(td, tip, metin) {
        var s = document.createElement("span");
        s.className = "yora-dg-rozet yora-dg-rozet--" + tip;
        s.textContent = metin;
        td.appendChild(s);
    }

    function _dgFarkMetni(fark) {
        if (fark === null) { return "—"; }
        return (fark > 0 ? "+" : "") + fark;
    }

    function _dogrulamaDoldur(v) {
        var durum = document.getElementById("yoraDogrulamaDurum");
        var govde = document.getElementById("yoraDogrulamaGovde");

        var suAn = v.suAn || {};
        var taban = v.taban || null;
        var tabanVar = !!v.tabanVarMi && taban !== null;

        // --- GERCEK TABLOLAR ---
        var gTbody = document.getElementById("yoraDogrulamaGercek");
        _bosalt(gTbody);

        var gercekSatirlar = [
            { ad: window.YoraMessages.DersSecimleriRowCount, anahtar: "DersSecimleriSatirSayisi", beklenen: false },
            { ad: window.YoraMessages.DerslerDoluKontenjanTotal, anahtar: "DerslerDoluKontenjanToplami", beklenen: false },
            { ad: window.YoraMessages.IslemLoglariRowCount, anahtar: "IslemLoglariSatirSayisi", beklenen: true }
        ];

        var gercekTemiz = true;
        for (var i = 0; i < gercekSatirlar.length; i++) {
            var s = gercekSatirlar[i];
            var simdi = _sayi(suAn[s.anahtar]);
            var once = tabanVar ? _sayi(taban[s.anahtar]) : null;
            var fark = (once === null) ? null : (simdi - once);

            var tr = document.createElement("tr");
            _dgHucre(tr, s.ad, "yora-dg-ad");
            _dgHucre(tr, once === null ? "—" : String(once));
            _dgHucre(tr, String(simdi));
            _dgHucre(tr, _dgFarkMetni(fark));

            var rozetTd = document.createElement("td");
            if (fark === null) {
                rozetTd.textContent = "—";
            } else if (s.beklenen) {
                _dgRozet(rozetTd, "beklenen", window.YoraMessages.EXPECTEDDIFFERENCE);
            } else if (fark === 0) {
                _dgRozet(rozetTd, "temiz", window.YoraMessages.UNCHANGED);
            } else {
                _dgRozet(rozetTd, "uyari", window.YoraMessages.CHANGED);
                gercekTemiz = false;
            }
            tr.appendChild(rozetTd);
            gTbody.appendChild(tr);
        }

        var gercekNot = document.getElementById("yoraDogrulamaGercekNot");
        if (gercekNot) {
            var notlar = [window.YoraMessages.ExpectedChangeInIslemLoglariComesFromTheTwoRun];
            if (!tabanVar) {
                notlar.unshift(window.YoraMessages.NoRunBaselineIsAvailableOnlyCurrentCountsAre);
            }
            if (!gercekTemiz) {
                notlar.unshift(window.YoraMessages.WARNINGDersSecimleriOrDoluKontenjanChangedUnexpectedlyDuringYORAActivity);
            }
            gercekNot.textContent = notlar.join(" ");
            gercekNot.className = "yora-dogrulama-not" + (gercekTemiz ? "" : " yora-dogrulama-not--uyari");
        }

        // --- GOLGE TABLOLAR ---
        var glTbody = document.getElementById("yoraDogrulamaGolge");
        _bosalt(glTbody);

        var glSimdi = suAn.GolgeTabloSatirSayilari || {};
        var glTaban = (tabanVar && taban.GolgeTabloSatirSayilari) ? taban.GolgeTabloSatirSayilari : {};

        for (var ad in glSimdi) {
            if (!glSimdi.hasOwnProperty(ad)) { continue; }
            var gs = _sayi(glSimdi[ad]);
            var go = (tabanVar && glTaban.hasOwnProperty(ad)) ? _sayi(glTaban[ad]) : null;
            var gf = (go === null) ? null : (gs - go);

            var gtr = document.createElement("tr");
            _dgHucre(gtr, ad, "yora-dg-ad");
            _dgHucre(gtr, go === null ? "—" : String(go));
            _dgHucre(gtr, String(gs));
            _dgHucre(gtr, _dgFarkMetni(gf));
            glTbody.appendChild(gtr);
        }

        if (durum) { durum.hidden = true; }
        if (govde) { govde.hidden = false; }

        var zaman = document.getElementById("yoraDogrulamaZaman");
        if (zaman) { zaman.textContent = window.YoraMessages.LastChecked + _saatMs(new Date().toISOString()); }
    }

    // =================================================================
    // SENARYO DROPDOWN
    // =================================================================
    function _senaryoMenuKur() {
        var btn = document.getElementById("yoraBtnSenaryo");
        var menu = document.getElementById("yoraSenaryoMenu");
        var drop = document.getElementById("yoraSenaryoDrop");
        if (!btn || !menu) { return; }

        btn.addEventListener("click", function (e) {
            e.stopPropagation();
            if (!menu.hidden) { menu.hidden = true; return; }
            menu.hidden = false;
            if (!_senaryoYuklendi) { _senaryoListesiGetir(); }
        });

        document.addEventListener("click", function (e) {
            if (menu.hidden) { return; }
            if (drop && !drop.contains(e.target)) { menu.hidden = true; }
        });
    }

    function _senaryoListesiGetir() {
        var menu = document.getElementById("yoraSenaryoMenu");
        if (!menu) { return; }

        // Salt-okuma GET listesi: mutasyon degil, App.ajaxGonder (POST) uygun degil.
        $.get("/Yora/SenaryoListesi").done(function (liste) {
            _bosalt(menu);
            if (!liste || !liste.length) {
                var bos = document.createElement("div");
                bos.className = "yora-drop-bos";
                bos.textContent = window.YoraMessages.NoScenarios;
                menu.appendChild(bos);
                return;
            }
            _senaryoYuklendi = true;
            for (var i = 0; i < liste.length; i++) {
                menu.appendChild(_senaryoOge(liste[i]));
            }
        }).fail(function () {
            _bosalt(menu);
            var e = document.createElement("div");
            e.className = "yora-drop-bos";
            e.textContent = window.YoraMessages.CouldNotLoadTheList;
            menu.appendChild(e);
        });
    }

    function _senaryoOge(s) {
        var o = document.createElement("button");
        o.type = "button";
        o.className = "yora-drop-oge";
        o.textContent = s.ad || s.kod;
        if (s.aciklama) { o.title = s.aciklama; }
        o.addEventListener("click", function () {
            var menu = document.getElementById("yoraSenaryoMenu");
            if (menu) { menu.hidden = true; }
            // CALISTIR'a basmadan ONCE: secim onay banner'i.
            _senaryoBannerGoster({ kod: s.kod, ad: s.ad || s.kod, aciklama: s.aciklama || "" });
        });
        return o;
    }

    // =================================================================
    // SENARYO SECIM ONAY BANNER'I  (dropdown secimi -> [Calistir]/[Vazgec])
    // [Calistir]'da banner KAYBOLMAZ: ayni DOM elemani Kanal B'nin en ust
    // kartina TASINIR (insertBefore) ve senaryo kart kaydina baglanir; boylece
    // gelen "basliyor"/"sonuc" SignalR paketleri ayni elemani gunceller.
    // =================================================================
    function _bannerKaldir() {
        var b = document.getElementById("yoraSenaryoBanner");
        if (b && b.parentNode) { b.parentNode.removeChild(b); }
    }

    function _senaryoBannerGizle() {
        var b = document.getElementById("yoraSenaryoBanner");
        _bannerSenaryo = null;
        if (!b) { return; }
        b.classList.remove("yora-senaryo-banner--acik");
        window.setTimeout(function () {
            if (b && b.parentNode && b.id === "yoraSenaryoBanner") { b.parentNode.removeChild(b); }
        }, 280);
    }

    function _senaryoBannerGoster(s) {
        if (!s || !s.kod) { return; }
        _bannerKaldir();

        var govde = document.querySelector(".yora-govde");
        if (!govde) {
            // Govde yoksa (beklenmez) sessizce dogrudan calistir.
            App.ajaxGonder("/Yora/SenaryoCalistir", { kod: s.kod }, null, function (y) { _senaryoSonucIsle(y); });
            return;
        }

        s.etiket = _fazEtiket(s.kod);
        _bannerSenaryo = s;

        var b = document.createElement("div");
        b.id = "yoraSenaryoBanner";
        b.className = "yora-senaryo-banner";

        var ust = document.createElement("div");
        ust.className = "yora-senaryo-banner-ust";

        var ad = document.createElement("span");
        ad.className = "yora-senaryo-banner-ad";
        ad.textContent = s.ad;
        ust.appendChild(ad);

        if (s.etiket) {
            var faz = document.createElement("span");
            faz.className = "yora-senaryo-banner-faz";
            faz.textContent = s.etiket;
            ust.appendChild(faz);
        }
        b.appendChild(ust);

        if (s.aciklama) {
            var ac = document.createElement("div");
            ac.className = "yora-senaryo-banner-aciklama";
            ac.textContent = s.aciklama;
            b.appendChild(ac);
        }

        var btnKap = document.createElement("div");
        btnKap.className = "yora-senaryo-banner-butonlar";

        var bCalistir = document.createElement("button");
        bCalistir.type = "button";
        bCalistir.className = "yora-btn yora-btn-basla";
        bCalistir.textContent = window.YoraMessages.Run;
        bCalistir.addEventListener("click", _senaryoBannerCalistir);
        btnKap.appendChild(bCalistir);

        var bVazgec = document.createElement("button");
        bVazgec.type = "button";
        bVazgec.className = "yora-btn";
        bVazgec.textContent = window.YoraMessages.Cancel;
        bVazgec.addEventListener("click", _senaryoBannerGizle);
        btnKap.appendChild(bVazgec);

        b.appendChild(btnKap);

        govde.insertBefore(b, govde.firstChild);
        // Iki raf: eleman once opacity:0/translateY ile yerlesir, sonra
        // "--acik" ile yumusak gecise girer (ani sicrama olmasin).
        _raf(function () { _raf(function () { b.classList.add("yora-senaryo-banner--acik"); }); });
    }

    function _senaryoBannerCalistir() {
        var s = _bannerSenaryo;
        var banner = document.getElementById("yoraSenaryoBanner");
        if (!s || !banner) { return; }
        _bannerSenaryo = null;

        var liste = document.getElementById("logSenaryo");
        if (!liste) {
            _senaryoBannerGizle();
            App.ajaxGonder("/Yora/SenaryoCalistir", { kod: s.kod }, null, function (y) { _senaryoSonucIsle(y); });
            return;
        }
        _bosMesajTemizle(liste);

        // Ayni koddan onceki kart varsa kaldir (banner onun yerine gecer).
        var eski = _senaryoKartlari[s.kod];
        if (eski && eski.parentNode) { eski.parentNode.removeChild(eski); }
        var eskiIx = _senaryoSira.indexOf(s.kod);
        if (eskiIx !== -1) { _senaryoSira.splice(eskiIx, 1); }

        // Banner -> kart: ayni DOM elemani, Kanal B'nin en ustune tasinir.
        banner.removeAttribute("id");
        banner.className = "yora-senaryo-kart yora-senaryo-kart--girus";
        liste.insertBefore(banner, liste.firstChild);
        liste.scrollTop = 0;

        _senaryoKartlari[s.kod] = banner;
        _senaryoSira.push(s.kod);
        while (_senaryoSira.length > SENARYO_KART_SINIR) {
            var enEski = _senaryoSira.shift();
            var enEskiDom = _senaryoKartlari[enEski];
            if (enEskiDom && enEskiDom.parentNode) { enEskiDom.parentNode.removeChild(enEskiDom); }
            delete _senaryoKartlari[enEski];
        }

        _senaryoKartDoldur(banner, {
            kod: s.kod,
            ad: s.ad,
            faz: s.etiket || null,
            durum: "calisiyor",
            aciklama: s.aciklama || "",
            bulgular: [],
            sureMs: null,
            hata: null
        });

        // Motor reddederse (aktif kosu yok / baska senaryo calisiyor) SignalR
        // paketi GELMEZ; sonucu dogrudan yanittan isleriz.
        App.ajaxGonder("/Yora/SenaryoCalistir", { kod: s.kod }, null, function (y) {
            _log("SenaryoCalistir ->", y);
            _senaryoSonucIsle(y);
        });
    }

    // SenaryoCalistir POST yaniti (YoraSenaryoSonucu) -> ilgili karti guncelle.
    function _senaryoSonucIsle(y) {
        if (!y) { return; }
        var kod = _al(y, "kod", "Kod");
        if (!kod) { return; }
        var kart = _senaryoKartlari[kod];
        if (!kart) { return; }
        var basarili = _al(y, "basarili", "Basarili");
        _senaryoKartDoldur(kart, {
            kod: kod,
            ad: _al(y, "ad", "Ad") || kod,
            faz: _fazEtiket(kod) || _al(y, "fazKodu", "FazKodu") || null,
            durum: basarili ? "basarili" : "basarisiz",
            aciklama: "",
            bulgular: _al(y, "bulgular", "Bulgular") || [],
            sureMs: _al(y, "sureMs", "SureMs"),
            hata: _al(y, "hataMesaji", "HataMesaji") || null
        });
    }

    // =================================================================
    // KAPANIS RAPORU (FFB 6.3) — sonlandir -> rapor uret -> modal -> Notion
    // -----------------------------------------------------------------
    // App.ajaxGonder (site.js) TIMEOUT ayari KABUL ETMEZ; kapanis raporu
    // uretimi AI cagrisi nedeniyle 30-90 sn surebilir (Yora.RaporZamanAsimiSn).
    // Bu yuzden SADECE bu iki uzun mutasyon icin App.ajaxGonder'in birebir
    // esdegeri ama acik timeout'lu yerel bir yardimci (_uzunAjax) kullanilir:
    // CSRF token'i site.js ile AYNI dugumden okunur, buton kilidi aynen
    // uygulanir. Diger TUM YORA mutasyonlari App.ajaxGonder'den gecmeye
    // devam eder. Markdown -> HTML cevirici KUTUPHANESIZDIR ve her satiri
    // once HTML-escape eder (XSS korumasi).
    // =================================================================
    var RAPOR_TIMEOUT_MS = 120000;   // AI 30-90 sn surebilir
    var NOTION_TIMEOUT_MS = 60000;   // 2 retry * (1+2) sn + istek sureleri

    var _raporUretiliyor = false;
    var _notionGonderiliyor = false;
    var _sonRaporMd = null;
    var _sonRaporKosuId = null;
    var _raporLoaderZamanlayici = null;
    var _raporLoaderBaslangic = 0;

    function _uzunAjax(url, data, btn, sureMs, tamamCb) {
        var $btn = btn ? $(btn) : null;
        var eskiHtml = null;
        if ($btn && $btn.length) { eskiHtml = $btn.html(); $btn.prop("disabled", true); }

        var token = $('#global-csrf-token input[name="__RequestVerificationToken"]').val();

        $.ajax({
            url: url, type: "POST", data: data || {}, timeout: sureMs,
            headers: { "__RequestVerificationToken": token }
        }).always(function () {
            if ($btn && $btn.length) { $btn.prop("disabled", false).html(eskiHtml); }
        }).done(function (yanit) {
            if (tamamCb) { tamamCb(yanit, null); }
        }).fail(function (xhr, durum) {
            if (xhr && xhr.status === 401 && window.App) {
                App.bildirimGoster(window.YoraMessages.YourSessionHasEndedReloadThePage, "warning");
            }
            if (tamamCb) { tamamCb(null, durum || "hata"); }
        });
    }

    // ---- Tam ekran siber-loader (geçen süre sayaçlı) ----
    function _raporLoaderSureYaz() {
        var s = document.getElementById("yoraRaporLoaderSure");
        if (s) { s.textContent = String(Math.floor((Date.now() - _raporLoaderBaslangic) / 1000)); }
    }
    function _raporLoaderAc(notMetni) {
        var el = document.getElementById("yoraRaporLoader");
        if (!el) { return; }
        var not = document.getElementById("yoraRaporLoaderNot");
        if (not && notMetni) { not.textContent = notMetni; }
        el.hidden = false;
        _raporLoaderBaslangic = Date.now();
        _raporLoaderSureYaz();
        if (_raporLoaderZamanlayici) { window.clearInterval(_raporLoaderZamanlayici); }
        _raporLoaderZamanlayici = window.setInterval(_raporLoaderSureYaz, 1000);
    }
    function _raporLoaderKapat() {
        var el = document.getElementById("yoraRaporLoader");
        if (el) { el.hidden = true; }
        if (_raporLoaderZamanlayici) { window.clearInterval(_raporLoaderZamanlayici); _raporLoaderZamanlayici = null; }
    }

    function _raporModalAc() { var el = document.getElementById("yoraRaporModal"); if (el) { el.hidden = false; } }
    function _raporModalKapat() { var el = document.getElementById("yoraRaporModal"); if (el) { el.hidden = true; } }

    // "spiker" paketi gibi davranir ama arsivlemez / kaynak etiketi koymaz.
    function _spikerDurumBas(metin) {
        _spikerAlindi({ cumle: metin, kaynak: null });
    }

    function _notionRozetAyarla(tip, metin) {
        var rozet = document.getElementById("yoraRaporNotionRozet");
        var m = document.getElementById("yoraRaporNotionRozetMetin");
        if (!rozet) { return; }
        if (!tip) {
            rozet.hidden = true;
            rozet.className = "yora-rapor-notion-rozet";
            return;
        }
        rozet.hidden = false;
        rozet.className = "yora-rapor-notion-rozet yora-rapor-notion-rozet--" + tip;
        if (m) { m.textContent = metin || ""; }
    }

    // ---- raporUret(): koşuyu sonlandir + raporu üret + modalı doldur ----
    function raporUret() {
        if (_raporUretiliyor) { return; }           // çift tıklama kilidi
        _raporUretiliyor = true;

        var btn = document.getElementById("yoraBtnKapanisRapor");
        if (btn) { btn.disabled = true; }

        _raporLoaderAc(window.YoraMessages.EndingTheRunAndCollectingTelemetry);
        _spikerDurumBas(window.YoraMessages.GeneratingClosingReport);
        kronometreDurdur();

        // 1) Sonlandir: durdur + paket dondur (TEMIZLEMEZ). Hata olsa bile
        //    devam edilir — SonPaket zaten varsa RaporUret ona duser.
        _uzunAjax("/Yora/Sonlandir", {}, null, 30000, function () {
            var not = document.getElementById("yoraRaporLoaderNot");
            if (not) { not.textContent = window.YoraMessages.TheAIAnalystIsWritingTheReportThisCan; }

            // 2) Raporu uret (AI -> yerel analist). kosuId verilmez -> SonPaket.
            _uzunAjax("/Yora/RaporUret", {}, null, RAPOR_TIMEOUT_MS, function (yanit, hata) {
                _raporLoaderKapat();
                if (btn) { btn.disabled = false; }
                _raporUretiliyor = false;

                // Controller artik DOGRUDAN anonim nesne donuyor (cift "Veri"
                // serilestirme bug'i icin). Yine de HEM res.Veri HEM de duz model
                // kontrolu korunur: eski/yeni yanit sekli, Pascal/camel casing
                // ve "Veri" zarfi olsun olmasin calisir.
                var model = _raporModelCoz(yanit);

                if (hata || !yanit || !yanit.Basarili || !model) {
                    var msg = (yanit && yanit.Mesaj) ? yanit.Mesaj :
                        (hata === "timeout" ? window.YoraMessages.ReportGenerationTimedOut : window.YoraMessages.CouldNotGenerateTheClosingReport);
                    if (window.App) { App.bildirimGoster(msg, "danger"); }
                    _spikerDurumBas(window.YoraMessages.CouldNotGenerateTheClosingReport);
                    return;
                }

                _sonRaporMd = model.md;
                _sonRaporKosuId = model.kosuId;
                _raporModalDoldur(model);
                _raporModalAc();
                _spikerDurumBas(window.YoraMessages.ClosingReportReady);
            });
        });
    }

    // Rapor yanitini normalize eder: res.Veri (zarf) VEYA dogrudan model,
    // PascalCase VEYA camelCase kabul edilir. md yoksa null doner.
    function _raporModelCoz(yanit) {
        if (!yanit) { return null; }
        var v = yanit.Veri || yanit.veri || yanit;
        var md = _al(v, "markdown", "Markdown");
        if (md === undefined || md === null || md === "") { return null; }
        return {
            md: String(md),
            kaynak: _al(v, "kaynak", "Kaynak") || null,
            modelAdi: _al(v, "modelAdi", "ModelAdi") || null,
            kosuId: _al(v, "kosuID", "KosuID") || _al(v, "kosuId", "KosuId") || null
        };
    }

    function _raporModalDoldur(model) {
        model = model || {};

        var govde = document.getElementById("yoraRaporGovde");
        if (govde) { govde.innerHTML = _mdToHtml(_sonRaporMd); }

        var kaynakEl = document.getElementById("yoraRaporKaynak");
        if (kaynakEl) {
            var k = model.kaynak;
            if (k === "ai" || k === "yerel") {
                kaynakEl.textContent = (k === "ai")
                    ? (window.YoraMessages.YORACommentaryAI + (model.modelAdi ? " (" + model.modelAdi + ")" : ""))
                    : window.YoraMessages.LOCALANALYST;
                kaynakEl.className = "yora-rapor-kaynak yora-rapor-kaynak--" + k;
                kaynakEl.hidden = false;
            } else {
                kaynakEl.hidden = true;
            }
        }

        // [NOTION'A GÖNDER] butonuna bu raporun kosuId'sini BAGLA (tıklamada
        // data-kosu-id birincil kaynak; _sonRaporKosuId yedek).
        var ngBtn = document.getElementById("yoraBtnNotionGonder");
        if (ngBtn) {
            if (_sonRaporKosuId) { ngBtn.setAttribute("data-kosu-id", _sonRaporKosuId); }
            else { ngBtn.removeAttribute("data-kosu-id"); }
            ngBtn.disabled = false;
        }

        _notionRozetAyarla(null, "");
    }

    // ---- notionaGonder(): modal içindeki [NOTION'A GÖNDER] butonuyla ----
    function notionaGonder(kosuId) {
        if (_notionGonderiliyor) { return; }
        if (!_sonRaporMd) { _notionRozetAyarla("hata", window.YoraMessages.GenerateAClosingReportFirst); return; }

        var btn = document.getElementById("yoraBtnNotionGonder");
        _notionGonderiliyor = true;
        _notionRozetAyarla("gonderiliyor", window.YoraMessages.SendingToNotion);

        // kosuId onceligi: cagriya gelen deger -> butonun data-kosu-id'si ->
        // _sonRaporKosuId. Hicbiri yoksa controller SonPaket()'e duser.
        var data = {};
        var btnId = btn ? btn.getAttribute("data-kosu-id") : null;
        var hedef = kosuId || btnId || _sonRaporKosuId;
        if (hedef) { data.kosuId = hedef; }

        _uzunAjax("/Yora/NotionaGonder", data, btn, NOTION_TIMEOUT_MS, function (yanit, hata) {
            _notionGonderiliyor = false;
            if (hata || !yanit || !yanit.Basarili) {
                var msg = (yanit && yanit.Mesaj) ? yanit.Mesaj :
                    (hata === "timeout" ? window.YoraMessages.TheNotionRequestTimedOut : window.YoraMessages.CouldNotSendToNotion);
                _notionRozetAyarla("hata", msg);
                return;
            }
            // res.Veri (zarf) VEYA duz string — ikisi de URL olabilir.
            var url = (yanit.Veri || yanit.veri || null);
            _notionRozetAyarla("basari", window.YoraMessages.NotionReportSaved);
            if (url && typeof url === "string") { _log("Notion blok URL:", url); }
        });
    }

    // ---- Panoya kopyala: HAM markdown ----
    function _panoKopyalaBasari() {
        var btn = document.getElementById("yoraBtnRaporKopyala");
        if (!btn) { return; }
        var eski = btn.textContent;
        btn.textContent = window.YoraMessages.COPIED;
        window.setTimeout(function () { btn.textContent = eski; }, 1800);
    }
    function _panoKopyalaYedek() {
        try {
            var ta = document.createElement("textarea");
            ta.value = _sonRaporMd || "";
            ta.style.position = "fixed";
            ta.style.left = "-9999px";
            ta.style.opacity = "0";
            document.body.appendChild(ta);
            ta.select();
            document.execCommand("copy");
            document.body.removeChild(ta);
            _panoKopyalaBasari();
        } catch (e) { _log("pano kopyalama basarisiz", e); }
    }
    function _panoyaKopyala() {
        if (!_sonRaporMd) { return; }
        try {
            if (navigator.clipboard && navigator.clipboard.writeText) {
                navigator.clipboard.writeText(_sonRaporMd).then(_panoKopyalaBasari, _panoKopyalaYedek);
                return;
            }
        } catch (e) { /* alta dus */ }
        _panoKopyalaYedek();
    }

    // =================================================================
    // KUTUPHANESIZ Markdown -> HTML (XSS: her satir once HTML-escape edilir)
    // =================================================================
    function _htmlKac(s) {
        return String(s == null ? "" : s)
            .replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;").replace(/'/g, "&#39;");
    }

    // s ZATEN HTML-escape edilmis olmalidir. **kalin**, `kod`, [t](u).
    function _satirIci(s) {
        s = s.replace(/`([^`]+)`/g, "<code>$1</code>");
        s = s.replace(/\*\*([^*]+)\*\*/g, "<strong>$1</strong>");
        s = s.replace(/\[([^\]]+)\]\(([^)\s]+)\)/g, "$1 ($2)");
        return s;
    }

    function _mdToHtml(md) {
        try {
            var satirlar = String(md == null ? "" : md).split(/\r\n|\r|\n/);
            var html = [];
            var liste = null;          // "ul" | "ol" | null
            var kodIcinde = false;
            var kodTampon = [];
            var paragraf = [];
            var tabloTampon = [];

            var paragrafiKapat = function () {
                if (paragraf.length) { html.push("<p>" + _satirIci(paragraf.join(" ")) + "</p>"); paragraf = []; }
            };
            var listeyiKapat = function () {
                if (liste) { html.push("</" + liste + ">"); liste = null; }
            };
            var tabloyuKapat = function () {
                if (!tabloTampon.length) { return; }
                var rows = tabloTampon; tabloTampon = [];
                var out = ["<table>"];
                for (var r = 0; r < rows.length; r++) {
                    var hucreler = rows[r].replace(/^\s*\|/, "").replace(/\|\s*$/, "").split("|");
                    var etiket = (r === 0) ? "th" : "td";
                    out.push("<tr>");
                    for (var c = 0; c < hucreler.length; c++) {
                        out.push("<" + etiket + ">" + _satirIci(_htmlKac(hucreler[c].replace(/^\s+|\s+$/g, ""))) + "</" + etiket + ">");
                    }
                    out.push("</tr>");
                }
                out.push("</table>");
                html.push(out.join(""));
            };
            var hepsiniKapat = function () { paragrafiKapat(); listeyiKapat(); tabloyuKapat(); };

            for (var i = 0; i < satirlar.length; i++) {
                var ham = satirlar[i];
                var satir = ham.replace(/\s+$/, "");
                var solsuz = satir.replace(/^\s+/, "");

                // Fenced kod blogu
                if (solsuz.indexOf("```") === 0) {
                    if (kodIcinde) {
                        html.push("<pre><code>" + _htmlKac(kodTampon.join("\n")) + "</code></pre>");
                        kodTampon = []; kodIcinde = false;
                    } else {
                        hepsiniKapat(); kodIcinde = true;
                    }
                    continue;
                }
                if (kodIcinde) { kodTampon.push(ham); continue; }

                // HTML yorum satiri (rapor kunye isaretcisi) -> atla
                if (/^\s*<!--[\s\S]*-->\s*$/.test(satir)) { continue; }

                // Tablo satirlari
                if (solsuz.indexOf("|") === 0) {
                    if (!/^\s*\|?[\s:|\-]+\|?\s*$/.test(satir)) {
                        paragrafiKapat(); listeyiKapat();
                        tabloTampon.push(satir);
                    }
                    continue;
                } else {
                    tabloyuKapat();
                }

                if (satir.replace(/^\s+|\s+$/g, "") === "") { paragrafiKapat(); listeyiKapat(); continue; }

                if (/^\s{0,3}([-*_])\1{2,}\s*$/.test(satir)) { hepsiniKapat(); html.push("<hr>"); continue; }

                var bh = /^(#{1,6})\s+(.+?)\s*#*\s*$/.exec(satir);
                if (bh) {
                    hepsiniKapat();
                    var sev = bh[1].length; if (sev > 3) { sev = 3; }
                    html.push("<h" + sev + ">" + _satirIci(_htmlKac(bh[2])) + "</h" + sev + ">");
                    continue;
                }

                var mm = /^\s{0,3}[-*+]\s+(.+)$/.exec(satir);
                if (mm) {
                    paragrafiKapat();
                    if (liste !== "ul") { listeyiKapat(); html.push("<ul>"); liste = "ul"; }
                    html.push("<li>" + _satirIci(_htmlKac(mm[1])) + "</li>");
                    continue;
                }
                var nm = /^\s{0,3}\d+[.)]\s+(.+)$/.exec(satir);
                if (nm) {
                    paragrafiKapat();
                    if (liste !== "ol") { listeyiKapat(); html.push("<ol>"); liste = "ol"; }
                    html.push("<li>" + _satirIci(_htmlKac(nm[1])) + "</li>");
                    continue;
                }

                var q = /^\s{0,3}>\s?(.*)$/.exec(satir);
                if (q) { listeyiKapat(); paragraf.push(_htmlKac(q[1])); continue; }

                listeyiKapat();
                paragraf.push(_htmlKac(satir.replace(/^\s+|\s+$/g, "")));
            }

            if (kodIcinde && kodTampon.length) {
                html.push("<pre><code>" + _htmlKac(kodTampon.join("\n")) + "</code></pre>");
            }
            hepsiniKapat();

            return html.join("") || "<p class=\"yora-rapor-bos\">" + _htmlKac(window.YoraMessages.EmptyReport) + "</p>";
        } catch (e) {
            _log("md->html hatasi", e);
            return "<pre><code>" + _htmlKac(String(md || "")) + "</code></pre>";
        }
    }

    // =================================================================
    // SignalR baglantisi + otomatik yeniden baglanma
    // =================================================================
    function baglan() {
        if (!$.connection || !$.connection.yoraHub) {
            baglantiGoster("koptu", window.YoraMessages.SignalRCouldNotBeLoaded);
            _log("$.connection.yoraHub bulunamadi - hub map edilmemis olabilir (Yora.Enabled?)");
            return;
        }

        _proxy = $.connection.yoraHub;
        _hub = $.connection.hub;

        _proxy.client.topluPaket = function (paket) {
            try { paketIsle(paket); } catch (e) { _log("paketIsle hatasi", e); }
        };

        // FFB 5.1-ek5: YoraYayinci kuyrugunu ATLAYARAK dogrudan gonderilen
        // olay (bkz. YoraKosuServisi.SeansSifirlandiYayinla). Grup ayrimi
        // yoktur (Clients.All), bu yuzden bu istemci de her zaman alir.
        _proxy.client.seansSifirlandi = function (veri) {
            try {
                _log("seansSifirlandi ->", veri);
                arayuzuSifirla();
            } catch (e) { _log("seansSifirlandi isleme hatasi", e); }
        };

        _proxy.client.durumGuncellendi = function (durum) {
            try {
                durumGoster(durum);
                if (durum && durum.sonMetrik) { _metrikIsle(durum.sonMetrik); }
                // Ilk DurumuGetir'de son loglari bir kez oynat (F5 sonrasi ekrani geri getirir).
                if (!_ilkLoglarAlindi && durum && durum.sonLoglar && durum.sonLoglar.length) {
                    _ilkLoglarAlindi = true;
                    for (var i = 0; i < durum.sonLoglar.length; i++) {
                        _logDagit(durum.sonLoglar[i], durum.sonLoglar[i].zamanUtc);
                    }
                    // PERF: paketIsle disindaki tek log yolu — burada da tek seferde akit.
                    _logKanallariniAkit();
                }
            } catch (e) { _log("durumGuncellendi hatasi", e); }
        };

        _hub.reconnecting(function () { baglantiGoster("yeniden", window.YoraMessages.Reconnecting); });
        _hub.reconnected(function () {
            baglantiGoster("bagli", window.YoraMessages.Connected);
            // Yeniden baglanma YENI bir SignalR baglantisi (ConnectionId
            // degisir) demektir; onceki gruba uyelik de onunla birlikte
            // GIDER. Katilmadan durumuGetir cagrilirsa tek seferlik durum
            // dogru gelir ama SONRAKI hicbir "topluPaket" bu istemciye
            // ULASMAZ (grup uyeligi yoktur) — grafikler sessizce donar.
            _gruplaraKatil();
            _durumuGetir(); // grafikler DONMUS haldeydi; son duruma oturtulur
        });
        _hub.disconnected(function () {
            // Grafikler DONAR (dizi sifirlanmaz). Ust bar "Koptu" gosterir.
            baglantiGoster("koptu", window.YoraMessages.Disconnected);
            window.setTimeout(function () {
                try { _hub.start(); } catch (e) { _log("yeniden start hatasi", e); }
            }, 3000);
        });

        _hub.start()
            .done(function () {
                baglantiGoster("bagli", window.YoraMessages.Connected);
                _log("hub baglandi, tasima:", _hub.transport ? _hub.transport.name : "—");
                // KRITIK: gruba katilmadan sunucunun toplu yayinlari
                // (Yora/Core/YoraYayinci.cs -> Clients.Group(...).topluPaket)
                // bu baglantiya HIC ULASMAZ. Katil() cagrisi durumuGetir'den
                // ONCE yapilir ki katilim ile ilk anlik goruntu arasindaki
                // dar pencerede kacan bir paket olsa bile durumuGetir zaten
                // son hali tazeler.
                _gruplaraKatil();
                _durumuGetir();
            })
            .fail(function () {
                baglantiGoster("koptu", window.YoraMessages.CouldNotConnect);
            });
    }

    function _gruplaraKatil() {
        try {
            if (_proxy && _proxy.server && _proxy.server.katil) {
                _proxy.server.katil(GRUP_OPERATOR);
            }
        } catch (e) { _log("katil hatasi", e); }
    }

    function _durumuGetir() {
        try {
            if (_proxy && _proxy.server && _proxy.server.durumuGetir) {
                _proxy.server.durumuGetir();
            }
        } catch (e) { _log("durumuGetir hatasi", e); }
    }

    // =================================================================
    // Kontrol butonlari (App.ajaxGonder - ham $.ajax YOK)
    // =================================================================
    function _butonlariBagla() {
        if (window.App && typeof App.ajaxGonder === "function") {
            $("#yoraBtnSahneBaslat").on("click", function () {
                var atlaKutu = document.getElementById("yoraGeriSayimAtla");
                var geriSayimAtla = !!(atlaKutu && atlaKutu.checked);
                App.ajaxGonder("/Yora/SahneBaslat", { geriSayimAtla: geriSayimAtla }, this, function (yanit) {
                    _log("SahneBaslat ->", yanit);
                });
            });

            $("#yoraBtnDurdur").on("click", function () {
                App.ajaxGonder("/Yora/SahneDurdur", {}, this, function (yanit) {
                    _log("SahneDurdur ->", yanit);
                    kronometreDurdur();
                    _alarmSifirla();
                    // Yedek guvence: sunucunun "sahne" olayi bu koşuda hic
                    // gelmemis olsa bile (orn. /yora/teshis uzerinden elle
                    // baslatilmis bir yuk) QR vurgusu durunca kapansin.
                    _serbestModAktif = false;
                    _qrVurguAyarla(false);
                });
            });

            $("#yoraBtnGeriAl").on("click", function () {
                var btn = this;
                var onayCagir = function () {
                    App.ajaxGonder("/Yora/GeriAl", {}, btn, function (yanit) {
                        _log("GeriAl ->", yanit);
                        kronometreDurdur();
                        _alarmSifirla();
                        _serbestModAktif = false;
                        _qrVurguAyarla(false);
                    });
                };
                if (window.App && typeof App.onayModal === "function") {
                    App.onayModal(
                        window.YoraMessages.ConfirmRollback,
                        window.YoraMessages.TheCurrentRunWillStopAClosingSummaryWill,
                        onayCagir);
                } else {
                    onayCagir();
                }
            });

            $("#yoraBtnDogrula, #yoraBtnDbDogrula").on("click", function () {
                _dogrulamaAc();
                _dogrulamaGetir(this);
            });

            $("#yoraBtnSeansiSifirla").on("click", function () {
                var btn = this;
                var onayCagir = function () {
                    App.ajaxGonder("/Yora/SeansiSifirla", {}, btn, function (yanit) {
                        _log("SeansiSifirla ->", yanit);
                        arayuzuSifirla();
                    });
                };
                if (window.App && typeof App.onayModal === "function") {
                    App.onayModal(
                        window.YoraMessages.ConfirmSessionReset,
                        window.YoraMessages.ThisStopsTheCurrentRunDeletesAllSimulationData,
                        onayCagir);
                } else {
                    onayCagir();
                }
            });

            $("#yoraDogrulamaYenile").on("click", function () { _dogrulamaGetir(this); });
        } else {
            _log("site.js / App.ajaxGonder yuklu degil - butonlar devre disi");
        }

        // Dogrulama paneli kapatma (App'den bagimsiz)
        $("#yoraDogrulamaKapat").on("click", _dogrulamaKapat);
        $("#yoraDogrulamaPanel").on("click", function (e) {
            if (e.target === this) { _dogrulamaKapat(); }
        });

        // --- Kapanis raporu (FFB 6.3) — _uzunAjax kendi CSRF/timeout'unu yonetir,
        //     App.ajaxGonder'e bagli degildir ---
        $("#yoraBtnKapanisRapor").on("click", function () { raporUret(); });
        $("#yoraBtnNotionGonder").on("click", function () {
            var id = this.getAttribute("data-kosu-id") || _sonRaporKosuId || null;
            notionaGonder(id);
        });
        $("#yoraBtnRaporKopyala").on("click", _panoyaKopyala);
        $("#yoraRaporKapat, #yoraBtnRaporModalKapat").on("click", _raporModalKapat);
        $("#yoraRaporModal").on("click", function (e) {
            if (e.target === this) { _raporModalKapat(); }
        });

        // Kanal A: otomatik kaydirma / "yeni N kayit" rozeti
        var anaListe = document.getElementById("logAna");
        if (anaListe) {
            anaListe.addEventListener("scroll", function () {
                var dipte = (anaListe.scrollHeight - anaListe.scrollTop - anaListe.clientHeight) < 24;
                _anaKilitli = !dipte;
                if (dipte) { _anaBekleyen = 0; }
                _anaRozetGuncelle();
            });
        }
        $("#logAnaYeniRozet").on("click", function () {
            var l = document.getElementById("logAna");
            if (l) { l.scrollTop = l.scrollHeight; }
            _anaKilitli = false;
            _anaBekleyen = 0;
            _anaRozetGuncelle();
        });

        _senaryoMenuKur();
    }

    // =================================================================
    // Baslat
    // =================================================================
    $(function () {
        _butonlariBagla();
        _grafikleriKur();
        _qrKoseliniHazirla();
        // Alarm katmani/bandi baslangic durumuna normalize edilir. Eskiden bunu
        // ilk kirli frame'deki kosulsuz _alarmCiz() yapardi; artik _alarmCiz
        // yalniz seviye degisince calistigi icin acilista bir kez elle cagrilir.
        _alarmCiz();
        if (!_rafBasladi) { _rafBasladi = true; _raf(_cizimDongusu); }
        baglan();
    });

    return {
        baglan: baglan,
        paketIsle: paketIsle,
        alarmAyarla: alarmAyarla,
        durumGoster: durumGoster,
        kronometreBaslat: kronometreBaslat,
        kronometreDurdur: kronometreDurdur,
        kronometreSifirla: kronometreSifirla,
        arayuzuSifirla: arayuzuSifirla,
        raporUret: raporUret
    };
})(jQuery);
