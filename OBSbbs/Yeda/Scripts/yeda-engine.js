// =====================================================================
// YEDA Sidecar — Sohbet Motoru Koprusu
// -----------------------------------------------------------------------
// window.yedaAsistan (yeda-assistant.js) ile YedaController.Sor arasindaki
// koprudur. Kendi global nesnesini yaratmaz: yalnizca yedaAsistan'a bir
// gonderHandler kaydeder.
//
// jQuery KULLANILMAZ (saf fetch + vanilla DOM). Tum govde try/catch
// korumalidir. URL'ler #yeda-root uzerindeki data-sor-url ozniteliginden
// okunur; JS icinde URL HARDCODE EDILMEZ.
// =====================================================================
(function () {
    "use strict";

    function hataLog(e) {
        if (window.console && window.console.error) {
            window.console.error("[YEDA engine]", e);
        }
    }

    /// <summary>
    /// #yeda-token icindeki Html.AntiForgeryToken() ciktisinin gizli
    /// input'undan __RequestVerificationToken degerini okur.
    /// </summary>
    function antiForgeryTokenOku() {
        var kap = document.getElementById("yeda-token");
        if (!kap) {
            return "";
        }

        var girdi = kap.querySelector("input[name='__RequestVerificationToken']");
        return girdi ? (girdi.value || "") : "";
    }

    /// <summary>
    /// Sunucudan kapi kapali sinyali geldi mi (401 veya { kapiKapali: true }).
    /// </summary>
    function kapiKapaliMi(durumKodu, veri) {
        return durumKodu === 401 || !!(veri && veri.kapiKapali === true);
    }

    /// <summary>
    /// Sunucuya soruyu gonderir ve yaniti { durum, veri } olarak dondurur.
    /// veri ayristirilamazsa null olur (durum yine de dolu doner).
    /// </summary>
    function soruyuGonder(sorUrl, soru) {
        var govde =
            "soru=" + encodeURIComponent(soru) +
            "&__RequestVerificationToken=" + encodeURIComponent(antiForgeryTokenOku());

        return fetch(sorUrl, {
            method: "POST",
            credentials: "same-origin", // GEREKCE: session cookie gitmezse sunucu kapiyi kapali gorur.
            headers: {
                "Content-Type": "application/x-www-form-urlencoded",
                "X-Requested-With": "XMLHttpRequest" // YedaKapiAttribute AJAX tespiti icin gerekli.
            },
            body: govde
        }).then(function (yanit) {
            return yanit.json()
                .catch(function () { return null; })
                .then(function (veri) {
                    return { durum: yanit.status, veri: veri };
                });
        });
    }

    /// <summary>
    /// yedaAsistan.gonderHandler'a kaydedilen ana islev.
    /// </summary>
    function handler(soru) {
        try {
            var kokEl = document.getElementById("yeda-root");
            var sorUrl = kokEl ? (kokEl.getAttribute("data-sor-url") || "") : "";

            // Motor bagliyken kullanici mesajini da BIZ basariz — yedaAsistan.gonder()
            // handler kayitliyken kendi kullanici baloncugunu basmaz (bkz. gonder() yorumu).
            window.yedaAsistan.mesajEkle("kullanici", soru);

            if (!sorUrl) {
                window.yedaAsistan.mesajEkle("sistem", "Bağlantı kurulamadı.");
                return;
            }

            window.yedaAsistan.yaziyorGoster();

            soruyuGonder(sorUrl, soru)
                .then(function (sonuc) {
                    if (kapiKapaliMi(sonuc.durum, sonuc.veri)) {
                        window.yedaAsistan.mesajEkle("sistem", "Oturum sona erdi, sayfayı yenile.");
                        if (window.yedaTelemetry && typeof window.yedaTelemetry.durdur === "function") {
                            window.yedaTelemetry.durdur();
                        }
                        return;
                    }

                    var veri = sonuc.veri;

                    if (!veri) {
                        window.yedaAsistan.mesajEkle("sistem", "Bağlantı kurulamadı.");
                        return;
                    }

                    if (veri.basarili) {
                        window.yedaAsistan.mesajEkle("yeda", veri.mesaj, {
                            kaynaklar: veri.kaynaklar,
                            sure: veri.sureMs
                        });
                    } else {
                        // Hata YEDA'nin cevabi degildir; "sistem" tipiyle basilir
                        // ki kullanici hatayi YEDA'nin yanitiyla karistirmasin.
                        window.yedaAsistan.mesajEkle("sistem", veri.mesaj || "Bir hata oluştu.");
                    }
                })
                .catch(function (hata) {
                    hataLog(hata);
                    window.yedaAsistan.mesajEkle("sistem", "Bağlantı kurulamadı.");
                })
                .then(function () {
                    window.yedaAsistan.yaziyorGizle();
                });
        } catch (e) {
            hataLog(e);
            try {
                window.yedaAsistan.yaziyorGizle();
                window.yedaAsistan.mesajEkle("sistem", "Bağlantı kurulamadı.");
            } catch (icE) {
                hataLog(icE);
            }
        }
    }

    /// <summary>
    /// Sayfa yuklendiginde tek satirlik karsilama mesaji basar — AMA SADECE
    /// sessionStorage'dan geri yuklenmis bir sohbet gecmisi YOKSA. Gecmis
    /// varsa (kullanici onceki sayfalarda zaten sohbet etmisse) karsilama
    /// tekrar basilmaz, yalnizca geri yuklenen mesajlar gorunur kalir.
    ///
    /// SIRALAMA: yeda-assistant.js script etiketi bu dosyadan ONCE gelir
    /// (bkz. _YedaHost.cshtml) ve "defer" ile yuklenir; tarayici defer'li
    /// scriptleri DOKUMAN SIRASINA gore, DOMContentLoaded'dan once calistirir.
    /// yeda-assistant.js kendi IIFE'sinin EN USTUNDE (init() beklemeden)
    /// gecmisi sessionStorage'dan okuyup 'mesajlar' dizisine yukler; bu yuzden
    /// bu script calismaya basladiginda gecmis SORGULANABILIR durumdadir.
    ///
    /// sessionStorage anahtarini ("yeda_sohbet_gecmisi") BURADA DOGRUDAN
    /// OKUMAYIZ: anahtar adi ve JSON formati yeda-assistant.js'in ic detayidir,
    /// iki dosyada tekrarlanirsa biri degisince digeri sessizce bozulur.
    /// Bunun yerine yedaAsistan.gecmis() ile ZATEN GERI YUKLENMIS veriyi
    /// SORUYORUZ — tek doğruluk kaynagi (single source of truth) budur.
    /// </summary>
    function karsilamaBas() {
        try {
            var mevcutGecmis = (window.yedaAsistan && typeof window.yedaAsistan.gecmis === "function")
                ? window.yedaAsistan.gecmis()
                : [];

            if (mevcutGecmis && mevcutGecmis.length > 0) {
                return;
            }

            var adet = 0;
            if (window.yedaTelemetry && typeof window.yedaTelemetry.kayitlar === "function") {
                adet = window.yedaTelemetry.kayitlar().length;
            }

            window.yedaAsistan.mesajEkle(
                "sistem",
                "YEDA hazır. Bu seansta " + adet + " istek izleniyor."
            );
        } catch (e) {
            hataLog(e);
        }
    }

    function init() {
        try {
            // Guard: her iki modul de yuklenmemisse sessizce cik.
            if (!window.yedaAsistan || !window.yedaTelemetry) {
                return;
            }

            window.yedaAsistan.gonderHandler(handler);
            karsilamaBas();
        } catch (e) {
            hataLog(e);
        }
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", init);
    } else {
        init();
    }
}());
