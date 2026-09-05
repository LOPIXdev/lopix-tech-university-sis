// =====================================================================
// YORA Komuta Merkezi - istemci iskelet modulu
// ES5 / jQuery uslubu (projedeki site.js ile tutarli). ES6 sinifi YOK.
// Ham $.ajax YASAK -> butonlar App.ajaxGonder uzerinden gider (site.js).
//
// Bu dosya ISKELETTIR: paket isleme, grafik cizimi ve log akisi
// Parca 4.2 / 4.3'te doldurulacak. Simdilik gelen her sey console'a yazilir.
// =====================================================================
var Yora = (function ($) {
    "use strict";

    var _hub = null;
    var _proxy = null;
    var _kronometreZamanlayici = null;
    var _kosuBaslangicMs = null;

    // -----------------------------------------------------------------
    // Ic yardimcilar
    // -----------------------------------------------------------------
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

    // -----------------------------------------------------------------
    // Kronometre
    // -----------------------------------------------------------------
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

    // -----------------------------------------------------------------
    // Ust bar rozetleri
    // -----------------------------------------------------------------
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

    // -----------------------------------------------------------------
    // Alarm katmani (0 sakin, 1 sari, 2 turuncu, 3 kirmizi)
    // -----------------------------------------------------------------
    function alarmAyarla(seviye) {
        var s = parseInt(seviye, 10);
        if (isNaN(s) || s < 0) { s = 0; }
        if (s > 3) { s = 3; }
        $("#yoraAlarmKatman").attr("class", "yora-alarm-katman yora-alarm-" + s);
    }

    // -----------------------------------------------------------------
    // Gelen paket dagitimi (ISKELET - 4.2'de doldurulacak)
    // -----------------------------------------------------------------
    function paketIsle(paket) {
        if (!paket || !paket.length) { return; }
        for (var i = 0; i < paket.length; i++) {
            var eleman = paket[i] || {};
            switch (eleman.tip) {
                case "log":
                case "log-ozet":
                    _log("log", eleman.veri);
                    break;
                case "metrik":
                    _log("metrik", eleman.veri);
                    break;
                case "durum":
                    durumGoster(eleman.veri);
                    break;
                default:
                    _log("bilinmeyen paket ogesi", eleman);
                    break;
            }
        }
    }

    // -----------------------------------------------------------------
    // SignalR baglantisi + otomatik yeniden baglanma
    // -----------------------------------------------------------------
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
            try { durumGoster(durum); } catch (e) { _log("durumGuncellendi hatasi", e); }
        };

        _hub.reconnecting(function () { baglantiGoster("yeniden", "Yeniden bağlanıyor…"); });
        _hub.reconnected(function () { baglantiGoster("bagli", "Bağlı"); _durumuGetir(); });
        _hub.disconnected(function () {
            baglantiGoster("koptu", "Koptu");
            // Sunucu kosuyu bagimsiz surdurur; istemci 3 sn sonra yeniden dener.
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

    // -----------------------------------------------------------------
    // Kontrol butonlari (App.ajaxGonder - ham $.ajax YOK)
    // -----------------------------------------------------------------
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

    // -----------------------------------------------------------------
    // Baslat
    // -----------------------------------------------------------------
    $(function () {
        _butonlariBagla();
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
