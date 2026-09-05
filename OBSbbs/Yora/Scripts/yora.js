// =====================================================================
// YORA Komuta Merkezi - istemci modulu
// ES5 / jQuery uslubu (projedeki site.js ile tutarli). ES6 sinifi YOK.
// Ham $.ajax YASAK -> butonlar App.ajaxGonder uzerinden gider (site.js).
//
// PARCA 4.2: metrik kartlari + 2 grafik canli veriye baglandi.
//   - Kayan pencere: PENCERE_NOKTA (120) = ~30 sn @ 4 Hz. JS sabiti,
//     YoraAyar'dan GELMEZ. Dizi dolunca shift()+push(); Chart'a her
//     seferinde YENI dizi verilmez, mevcut dizi mutate edilip
//     chart.update("none") cagrilir.
//   - Render kisitlama: gelen HER pakette cizim YAPILMAZ. Veri modeli
//     her pakette guncellenir, cizim ayri ritimde (requestAnimationFrame,
//     en fazla ekran tazeleme hizinda) "kirli" bayragiyla yapilir.
//   - NULL deger -> grafikte bosluk (null), kartta "—". 0 GOSTERILMEZ,
//     animasyonlu sayac YOKTUR (CLAUDE_YORA.md Bolum 6 + gorev kurali).
// Log konsolu / alarm esik mantigi Parca 4.3'te.
// =====================================================================
var Yora = (function ($) {
    "use strict";

    // ---- Sabitler ----
    var PENCERE_NOKTA = 120;  // kayan pencere uzunlugu (~30 sn @ 4 Hz)
    var SPARK_NOKTA = 60;     // sparkline'da gosterilen son ornek sayisi

    var _raf = window.requestAnimationFrame ||
        window.webkitRequestAnimationFrame ||
        function (cb) { return window.setTimeout(cb, 16); };

    // ---- Baglanti / kronometre durumu ----
    var _hub = null;
    var _proxy = null;
    var _kronometreZamanlayici = null;
    var _kosuBaslangicMs = null;

    // ---- Grafik / kart veri modeli (kayan pencere dizileri) ----
    // Bu dizilerin REFERANSI Chart dataset.data ve chart.data.labels'a
    // dogrudan verilir; asagida yalnizca IN-PLACE mutate edilirler.
    var _g = {
        zaman: [],
        eszamanli: [],
        islemSn: [],
        ortGecikme: [],
        p95: [],
        kapi: [],
        cpu: [],
        kuyruk: []
    };

    var _sonMetrik = null;   // en son gelen ham metrik veri nesnesi (kart metni icin)
    var _kirli = false;      // yeni veri geldi mi? (rAF dongusu bunu okur)
    var _grafik1 = null;
    var _grafik2 = null;
    var _grafiklerHazir = false;
    var _rafBasladi = false;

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

    function _sureBicimle(ms) {
        var toplamSn = Math.floor(ms / 1000);
        var s = toplamSn % 60;
        var d = Math.floor(toplamSn / 60) % 60;
        var sa = Math.floor(toplamSn / 3600);
        return _ikiHane(sa) + ":" + _ikiHane(d) + ":" + _ikiHane(s);
    }

    // JSON'dan gelen degeri grafik icin normalize eder: null/undefined/NaN -> null,
    // gecerli sayi -> Number (GERCEK 0 korunur; kuyruk=0 anlamli bir olcumdur).
    function _grafikDeger(x) {
        if (x === null || x === undefined || x === "") { return null; }
        var n = Number(x);
        return isNaN(n) ? null : n;
    }

    // Kart METNI icin: null -> "—", GERCEK 0 -> "—" (gorev kurali: "0 GOSTERME"),
    // tam sayi -> oldugu gibi, ondalik -> 1 hane.
    function _kartMetin(x) {
        if (x === null || x === undefined || x === "") { return "—"; }
        var n = Number(x);
        if (isNaN(n) || n === 0) { return "—"; }
        return (Math.round(n) === n) ? String(n) : n.toFixed(1);
    }

    // =================================================================
    // Kronometre
    // =================================================================
    function kronometreBaslat() {
        _kosuBaslangicMs = Date.now();
        kronometreDurdur();
        _kronometreZamanlayici = window.setInterval(function () {
            $("#yoraKronometre").text(_sureBicimle(Date.now() - _kosuBaslangicMs));
        }, 1000);
    }

    function kronometreDurdur() {
        if (_kronometreZamanlayici) {
            window.clearInterval(_kronometreZamanlayici);
            _kronometreZamanlayici = null;
        }
    }

    // =================================================================
    // Ust bar rozetleri
    // =================================================================
    function durumGoster(durum) {
        durum = durum || {};

        var $rozet = $("#yoraDurumRozet");
        var metin = durum.kosuDurumu || durum.durum || "Hazır";
        $("#yoraDurumMetin").text(metin);

        var sinif = "durum-hazir";
        switch (String(metin).toLowerCase()) {
            case "calisiyor":
            case "çalışıyor":   sinif = "durum-calisiyor"; break;
            case "durduruldu":  sinif = "durum-durduruldu"; break;
            case "tamamlandi":
            case "tamamlandı":  sinif = "durum-tamamlandi"; break;
            case "hata":        sinif = "durum-hata"; break;
        }
        $rozet.attr("class", "yora-durum-rozet " + sinif);
    }

    function baglantiGoster(seviye, metin) {
        // seviye: "bagli" | "koptu" | "yeniden"
        $("#yoraBaglanti").attr("class", "yora-baglanti " + seviye);
        $("#yoraBaglantiMetin").text(metin);
    }

    // =================================================================
    // Alarm katmani (0 sakin, 1 sari, 2 turuncu, 3 kirmizi) - esik mantigi 4.3
    // =================================================================
    function alarmAyarla(seviye) {
        var s = parseInt(seviye, 10);
        if (isNaN(s) || s < 0) { s = 0; }
        if (s > 3) { s = 3; }
        $("#yoraAlarmKatman").attr("class", "yora-alarm-katman yora-alarm-" + s);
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

        // kalan bildirilmemis -> hazirlik suruyor (FFB 3.4 "Sistem hazirlaniyor")
        if (kalan === null || kalan === undefined) {
            katman.hidden = false;
            if (rakam) { rakam.textContent = "—"; }
            if (not) { not.textContent = "Sistem hazırlanıyor…"; }
            return;
        }

        if (Number(kalan) <= 0) {
            katman.hidden = true;   // sifira indi -> merkez ekrani gorunur
            return;
        }

        katman.hidden = false;
        if (rakam) { rakam.textContent = String(kalan); }
        if (not) { not.textContent = veri.mesaj ? String(veri.mesaj) : "Sahne başlıyor"; }
    }

    // =================================================================
    // Paket isleme
    //   tip "metrik"    -> veri modeli guncelle (kartlar + grafikler)
    //   tip "durum"     -> ust bar rozeti
    //   tip "gerisayim" -> tam ekran katman
    //   tip "log"/"log-ozet"/"senaryo" -> 4.3 (simdilik console)
    // =================================================================
    function paketIsle(paket) {
        if (!paket || !paket.length) { return; }

        for (var i = 0; i < paket.length; i++) {
            var eleman = paket[i] || {};
            switch (eleman.tip) {
                case "metrik":
                    _metrikIsle(eleman.veri);
                    break;
                case "durum":
                    durumGoster(eleman.veri);
                    break;
                case "gerisayim":
                    _geriSayimIsle(eleman.veri);
                    break;
                case "log":
                case "log-ozet":
                case "senaryo":
                    _log(eleman.tip, eleman.veri); // 4.3
                    break;
                default:
                    _log("bilinmeyen paket ogesi", eleman);
                    break;
            }
        }
    }

    // Bir dizinin sonuna deger ekler; pencere dolduysa en eskiyi atar.
    function _ekle(dizi, deger) {
        dizi.push(deger);
        if (dizi.length > PENCERE_NOKTA) { dizi.shift(); }
    }

    // Gelen metrik nesnesini kayan pencere modeline yazar. CIZIM YAPMAZ,
    // yalnizca _kirli bayragini kaldirir (rAF dongusu cizer).
    function _metrikIsle(veri) {
        if (!veri) { return; }

        var d = new Date();
        _ekle(_g.zaman, _ikiHane(d.getHours()) + ":" + _ikiHane(d.getMinutes()) + ":" + _ikiHane(d.getSeconds()));

        var islemSn = _grafikDeger(veri.islemSaniyede);
        // Sifir islemli pencerede ortalama gecikme anlamsizdir (0/0). Sunucu
        // semada NOT NULL oldugu icin 0 yollar; ekranda "—" gostermek Bolum 6'ya
        // uygun. P95 zaten sunucudan null gelir.
        var sifirPencere = !(islemSn > 0);

        _ekle(_g.eszamanli, _grafikDeger(veri.eszamanliKullanici));
        _ekle(_g.islemSn, islemSn);
        _ekle(_g.ortGecikme, sifirPencere ? null : _grafikDeger(veri.ortalamaGecikmeMs));
        _ekle(_g.p95, _grafikDeger(veri.p95GecikmeMs));
        _ekle(_g.kapi, _grafikDeger(veri.havuzKullanimYuzde));
        _ekle(_g.cpu, _grafikDeger(veri.cpuYuzde));
        _ekle(_g.kuyruk, _grafikDeger(veri.kuyrukDerinligi));

        _sonMetrik = veri;
        _kirli = true;
    }

    // =================================================================
    // Chart.js kurulumu (v4.4.1 - projede Transkript.cshtml deseni)
    // =================================================================
    function _eksen(ekstra) {
        return $.extend(true, {
            beginAtZero: true,
            ticks: { color: "#8b949e", maxTicksLimit: 5 },
            grid: { color: "rgba(139,148,158,0.14)" },
            title: { color: "#8b949e", display: true }
        }, ekstra || {});
    }

    function _secenekler(eksenTanim) {
        var scales = { x: { ticks: { color: "#8b949e", maxTicksLimit: 6, autoSkip: true }, grid: { display: false } } };
        for (var k in eksenTanim) {
            if (eksenTanim.hasOwnProperty(k)) { scales[k] = _eksen(eksenTanim[k]); }
        }
        return {
            responsive: true,
            maintainAspectRatio: false,
            animation: false,               // 4 Hz'de animasyon tarayiciyi yer
            interaction: { mode: "index", intersect: false },
            plugins: {
                legend: { labels: { color: "#c9d1d9", boxWidth: 12, font: { size: 10 } } },
                tooltip: { enabled: true }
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

        // --- GRAFIK 1: Yuk ve Verim (cift eksen) ---
        _grafik1 = new Chart(c1.getContext("2d"), {
            type: "line",
            data: {
                labels: _g.zaman,
                datasets: [
                    {
                        label: "Eşzamanlı Kullanıcı",
                        data: _g.eszamanli,
                        yAxisID: "y",
                        borderColor: "#58a6ff",
                        backgroundColor: "rgba(88,166,255,0.16)",
                        borderWidth: 2,
                        fill: true,
                        tension: 0.25,
                        pointRadius: 0,
                        spanGaps: false
                    },
                    {
                        label: "İşlem / sn",
                        data: _g.islemSn,
                        yAxisID: "y1",
                        borderColor: "#3fb950",
                        backgroundColor: "#3fb950",
                        borderWidth: 2,
                        fill: false,
                        tension: 0.25,
                        pointRadius: 0,
                        spanGaps: false
                    }
                ]
            },
            options: _secenekler({
                y:  { position: "left",  title: { text: "Eşzamanlı Kullanıcı" } },
                y1: { position: "right", title: { text: "İşlem / sn" }, grid: { drawOnChartArea: false } }
            })
        });

        // --- GRAFIK 2: Gecikme ve Baski ---
        _grafik2 = new Chart(c2.getContext("2d"), {
            type: "line",
            data: {
                labels: _g.zaman,
                datasets: [
                    {
                        label: "Ort. Gecikme (ms)",
                        data: _g.ortGecikme,
                        yAxisID: "y",
                        borderColor: "#d29922",
                        backgroundColor: "#d29922",
                        borderWidth: 2,
                        fill: false,
                        tension: 0.25,
                        pointRadius: 0,
                        spanGaps: false
                    },
                    {
                        label: "P95 Gecikme (ms)",
                        data: _g.p95,
                        yAxisID: "y",
                        borderColor: "#db6d28",
                        backgroundColor: "#db6d28",
                        borderWidth: 2,
                        borderDash: [4, 3],
                        fill: false,
                        tension: 0.25,
                        pointRadius: 0,
                        spanGaps: false
                    },
                    {
                        type: "bar",
                        label: "Kuyruk Derinliği",
                        data: _g.kuyruk,
                        yAxisID: "y1",
                        backgroundColor: "rgba(163,113,247,0.32)",
                        borderColor: "rgba(163,113,247,0.7)",
                        borderWidth: 1
                    }
                ]
            },
            options: _secenekler({
                y:  { position: "left",  title: { text: "Gecikme (ms)" } },
                y1: { position: "right", title: { text: "Kuyruk" }, grid: { drawOnChartArea: false } }
            })
        });

        _grafiklerHazir = true;
    }

    // =================================================================
    // Render dongusu (cizim ritmi paket ritminden AYRI)
    // =================================================================
    function _cizimDongusu() {
        _raf(_cizimDongusu);

        if (!_kirli) { return; }
        _kirli = false;

        try {
            _kartlariCiz();

            if (_grafiklerHazir) {
                _suggestedMaxAyarla(_grafik1, ["y"], [_g.eszamanli]);
                _suggestedMaxAyarla(_grafik1, ["y1"], [_g.islemSn]);
                _suggestedMaxAyarla(_grafik2, ["y"], [_g.ortGecikme, _g.p95]);
                _suggestedMaxAyarla(_grafik2, ["y1"], [_g.kuyruk]);
                _grafik1.update("none");   // animasyon modu yok
                _grafik2.update("none");
                _bosKatmaniGizle();
            }
        } catch (e) {
            _log("cizim dongusu hatasi", e);
        }
    }

    function _rollingMax(diziler) {
        var m = 0;
        var bulundu = false;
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

    // Ani Y-ekseni ziplamasini onlemek icin suggestedMax'i kayan maksimumdan
    // hesaplar (beginAtZero zaten acik).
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
        if (metin === "—") { el.className = "yora-metrik-deger bos"; }
        else { el.className = "yora-metrik-deger"; }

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

    // Son SPARK_NOKTA ornekten basit inline-SVG polyline. AYRI Chart ORNEGI YOK.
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
    // SignalR baglantisi + otomatik yeniden baglanma
    // =================================================================
    function baglan() {
        if (!$.connection || !$.connection.yoraHub) {
            baglantiGoster("koptu", "SignalR yüklenemedi");
            _log("$.connection.yoraHub bulunamadi - hub map edilmemis olabilir (Yora.Enabled?)");
            return;
        }

        _proxy = $.connection.yoraHub;
        _hub = $.connection.hub;

        _proxy.client.topluPaket = function (paket) {
            try { paketIsle(paket); } catch (e) { _log("paketIsle hatasi", e); }
        };

        _proxy.client.durumGuncellendi = function (durum) {
            try {
                durumGoster(durum);
                // Yeniden baglanmada grafikleri son duruma oturt: DurumuGetir'in
                // dondurdugu sonMetrik, "metrik" olayiyla AYNI camelCase semadadir.
                if (durum && durum.sonMetrik) { _metrikIsle(durum.sonMetrik); }
            } catch (e) { _log("durumGuncellendi hatasi", e); }
        };

        _hub.reconnecting(function () { baglantiGoster("yeniden", "Yeniden bağlanıyor…"); });
        _hub.reconnected(function () {
            baglantiGoster("bagli", "Bağlı");
            _durumuGetir(); // grafikler DONMUS haldeydi; son duruma oturtulur
        });
        _hub.disconnected(function () {
            // Grafikler DONAR (dizi sifirlanmaz - donmus veri, sifirlanmis veriden iyidir).
            baglantiGoster("koptu", "Koptu");
            window.setTimeout(function () {
                try { _hub.start(); } catch (e) { _log("yeniden start hatasi", e); }
            }, 3000);
        });

        _hub.start()
            .done(function () {
                baglantiGoster("bagli", "Bağlı");
                _log("hub baglandi, tasima:", _hub.transport ? _hub.transport.name : "—");
                _durumuGetir();
            })
            .fail(function () {
                baglantiGoster("koptu", "Bağlantı kurulamadı");
            });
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
        if (!window.App || typeof App.ajaxGonder !== "function") {
            _log("site.js / App.ajaxGonder yuklu degil - butonlar devre disi");
            return;
        }

        $("#yoraBtnSahneBaslat").on("click", function () {
            App.ajaxGonder("/Yora/SahneBaslat", {}, this, function (yanit) {
                _log("SahneBaslat ->", yanit);
            });
        });

        $("#yoraBtnDurdur").on("click", function () {
            App.ajaxGonder("/Yora/SahneDurdur", {}, this, function (yanit) {
                _log("SahneDurdur ->", yanit);
                kronometreDurdur();
                alarmAyarla(0);
            });
        });

        $("#yoraBtnGeriAl").on("click", function () {
            App.ajaxGonder("/Yora/GeriAl", {}, this, function (yanit) {
                _log("GeriAl ->", yanit);
                kronometreDurdur();
                alarmAyarla(0);
            });
        });

        // NOT: Dogrulama action'i [HttpGet]; 4.2'de ayri bir salt-okuma
        // gostergesine baglanacak. Simdilik App.ajaxGonder ile tetiklenir.
        $("#yoraBtnDogrula").on("click", function () {
            App.ajaxGonder("/Yora/Dogrulama", {}, this, function (yanit) {
                _log("Dogrulama ->", yanit);
            });
        });
    }

    // =================================================================
    // Baslat
    // =================================================================
    $(function () {
        _butonlariBagla();
        _grafikleriKur();
        if (!_rafBasladi) { _rafBasladi = true; _raf(_cizimDongusu); }
        baglan();
    });

    return {
        baglan: baglan,
        paketIsle: paketIsle,
        alarmAyarla: alarmAyarla,
        durumGoster: durumGoster,
        kronometreBaslat: kronometreBaslat,
        kronometreDurdur: kronometreDurdur
    };
})(jQuery);
