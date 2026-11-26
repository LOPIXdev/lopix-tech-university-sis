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
    /// Sunucuya form-encoded POST atar ve yaniti { durum, veri } olarak
    /// dondurur. veri ayristirilamazsa null olur (durum yine de dolu doner).
    /// Antiforgery token'i her cagrida kendisi ekler.
    /// </summary>
    function postGonder(url, alanAdi, deger) {
        var govde =
            alanAdi + "=" + encodeURIComponent(deger) +
            "&__RequestVerificationToken=" + encodeURIComponent(antiForgeryTokenOku());

        return fetch(url, {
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

    function soruyuGonder(sorUrl, soru) {
        return postGonder(sorUrl, "soru", soru);
    }

    // =================================================================
    // Seans notu akisi
    // =================================================================

    /// <summary>Notion durumu icin yoklama araligi ve en fazla deneme.</summary>
    var NOTION_YOKLAMA_MS = 3000;
    var NOTION_MAKS_YOKLAMA = 5;

    /// <summary>
    /// Kullanici mesajini not talebi olarak tanimlayan ifadeler.
    /// "Seansı özetle" cipi de textarea'yi doldurup normal gonderim
    /// yaptigi icin ayri bir yola gerek yoktur — cip metni de bu
    /// listeye takilir.
    /// </summary>
    var NOT_IFADELERI = [
        "ozetle", "özetle", "ozet cikar", "özet çıkar",
        "not al", "not cikar", "not çıkar", "not uret", "not üret",
        "seans ozeti", "seans özeti", "seansi ozetle", "seansı özetle"
    ];

    /// <summary>
    /// Turkce buyuk/kucuk harf tuzagina takilmadan kucuk harfe cevirir.
    /// ("I" -> "ı" donusumu icin locale verilir; desteklenmezse duz
    /// toLowerCase'e duser.)
    /// </summary>
    function kucukHarf(metin) {
        var s = String(metin == null ? "" : metin);
        try {
            return s.toLocaleLowerCase("tr");
        } catch (e) {
            return s.toLowerCase();
        }
    }

    function notTalebiMi(soru) {
        try {
            var kucuk = kucukHarf(soru);
            for (var i = 0; i < NOT_IFADELERI.length; i++) {
                if (soru === window.YedaMessages.SummarizeTheSession || kucuk.indexOf(NOT_IFADELERI[i]) !== -1) {
                    return true;
                }
            }
            return false;
        } catch (e) {
            hataLog(e);
            return false;
        }
    }

    /// <summary>
    /// yedaAsistan.gecmis() ciktisini sunucuya gidecek duz metne cevirir:
    /// her satir "kimden: metin" bicimindedir.
    /// </summary>
    function gecmisMetniKur() {
        try {
            if (!window.yedaAsistan || typeof window.yedaAsistan.gecmis !== "function") {
                return "";
            }

            var kayitlar = window.yedaAsistan.gecmis() || [];
            var satirlar = [];

            for (var i = 0; i < kayitlar.length; i++) {
                var k = kayitlar[i];
                if (k && k.metin) {
                    satirlar.push((k.kimden || "?") + ": " + k.metin);
                }
            }

            return satirlar.join("\n");
        } catch (e) {
            hataLog(e);
            return "";
        }
    }

    /// <summary>
    /// Notu sohbet paneline basar: baslik + "•" ile madde madde aciklamalar.
    /// Teknik detay ve kaynak BURAYA YAZILMAZ; onlar sadece Notion'a gider.
    /// </summary>
    function notuBas(veri) {
        var satirlar = [];

        if (veri.baslik) {
            satirlar.push(veri.baslik);
        }

        var islemler = veri.islemler || [];
        for (var i = 0; i < islemler.length; i++) {
            if (islemler[i]) {
                satirlar.push("• " + islemler[i]);
            }
        }

        // .yeda-msj-govde'de white-space: pre-wrap oldugu icin \n satir sonu olur.
        window.yedaAsistan.mesajEkle("yeda", satirlar.join("\n"));
    }

    /// <summary>
    /// Notion yazim durumunu 3 sn araliklarla en fazla 5 kez yoklar.
    /// Sonuc gelirse yoklama DURUR. 5 denemede sonuc yoksa kullaniciya
    /// yazimin surdugu soylenir ve yoklama yine DURUR (sonsuz dongu yok).
    /// </summary>
    function notionDurumYokla(durumUrl, kalanDeneme) {
        if (!durumUrl) {
            return;
        }

        if (kalanDeneme <= 0) {
            window.yedaAsistan.mesajEkle("sistem", window.YedaMessages.TheNotionWriteIsStillInProgressCheckThe);
            return;
        }

        window.setTimeout(function () {
            fetch(durumUrl, {
                credentials: "same-origin",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            })
                .then(function (yanit) {
                    return yanit.json().catch(function () { return null; });
                })
                .then(function (veri) {
                    if (veri && veri.tamamlandi) {
                        if (veri.basarili) {
                            window.yedaAsistan.mesajEkle("sistem", window.YedaMessages.SavedToNotion);
                        } else {
                            window.yedaAsistan.mesajEkle(
                                "sistem",
                                window.YedaMessages.CouldNotWriteToNotion + (veri.mesaj || window.YedaMessages.UnknownError)
                            );
                        }
                        return;
                    }

                    notionDurumYokla(durumUrl, kalanDeneme - 1);
                })
                .catch(function (hata) {
                    hataLog(hata);
                    notionDurumYokla(durumUrl, kalanDeneme - 1);
                });
        }, NOTION_YOKLAMA_MS);
    }

    /// <summary>
    /// Not talebi yolu: /Yeda/Ozetle'ye POST atar, notu basar ve gerekiyorsa
    /// Notion durumunu yoklamaya baslar. Notion sonucu BEKLENMEZ.
    /// </summary>
    function ozetiIste(kokEl, soru) {
        var ozetleUrl = kokEl ? (kokEl.getAttribute("data-ozetle-url") || "") : "";
        var durumUrl = kokEl ? (kokEl.getAttribute("data-notion-durum-url") || "") : "";

        if (!ozetleUrl) {
            window.yedaAsistan.mesajEkle("sistem", window.YedaMessages.CouldNotConnect);
            return;
        }

        window.yedaAsistan.yaziyorGoster();

        // DIKKAT: gecmis, kullanici mesaji EKLENDIKTEN sonra okunur; boylece
        // "seansı özetle" talebi de gecmisin bir parcasi olarak modele gider.
        postGonder(ozetleUrl, "gecmis", gecmisMetniKur())
            .then(function (sonuc) {
                if (kapiKapaliMi(sonuc.durum, sonuc.veri)) {
                    window.yedaAsistan.mesajEkle("sistem", window.YedaMessages.YourSessionHasEndedReloadThePage);
                    if (window.yedaTelemetry && typeof window.yedaTelemetry.durdur === "function") {
                        window.yedaTelemetry.durdur();
                    }
                    return;
                }

                var veri = sonuc.veri;

                if (!veri) {
                    window.yedaAsistan.mesajEkle("sistem", window.YedaMessages.CouldNotConnect);
                    return;
                }

                if (!veri.basarili) {
                    window.yedaAsistan.mesajEkle("sistem", veri.mesaj || window.YedaMessages.CouldNotGenerateANote);
                    return;
                }

                notuBas(veri);

                if (veri.notionKuyrukta) {
                    window.yedaAsistan.mesajEkle("sistem", window.YedaMessages.WritingToNotion);
                    notionDurumYokla(durumUrl, NOTION_MAKS_YOKLAMA);
                }
            })
            .catch(function (hata) {
                hataLog(hata);
                window.yedaAsistan.mesajEkle("sistem", window.YedaMessages.CouldNotConnect);
            })
            .then(function () {
                window.yedaAsistan.yaziyorGizle();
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

            // Not talebi ("özetle", "not al", "Seansı özetle" cipi...) farkli
            // bir uc noktaya gider: /Yeda/Sor degil /Yeda/Ozetle.
            if (notTalebiMi(soru)) {
                ozetiIste(kokEl, soru);
                return;
            }

            if (!sorUrl) {
                window.yedaAsistan.mesajEkle("sistem", window.YedaMessages.CouldNotConnect);
                return;
            }

            window.yedaAsistan.yaziyorGoster();

            soruyuGonder(sorUrl, soru)
                .then(function (sonuc) {
                    if (kapiKapaliMi(sonuc.durum, sonuc.veri)) {
                        window.yedaAsistan.mesajEkle("sistem", window.YedaMessages.YourSessionHasEndedReloadThePage);
                        if (window.yedaTelemetry && typeof window.yedaTelemetry.durdur === "function") {
                            window.yedaTelemetry.durdur();
                        }
                        return;
                    }

                    var veri = sonuc.veri;

                    if (!veri) {
                        window.yedaAsistan.mesajEkle("sistem", window.YedaMessages.CouldNotConnect);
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
                        window.yedaAsistan.mesajEkle("sistem", veri.mesaj || window.YedaMessages.AnErrorOccurred);
                    }
                })
                .catch(function (hata) {
                    hataLog(hata);
                    window.yedaAsistan.mesajEkle("sistem", window.YedaMessages.CouldNotConnect);
                })
                .then(function () {
                    window.yedaAsistan.yaziyorGizle();
                });
        } catch (e) {
            hataLog(e);
            try {
                window.yedaAsistan.yaziyorGizle();
                window.yedaAsistan.mesajEkle("sistem", window.YedaMessages.CouldNotConnect);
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

            // Yeni yuzey: karsilama ayri bir "bos durum" hero'su olarak cizilir
            // (sohbet gecmisine mesaj olarak EKLENMEZ). Eski surumle uyum icin
            // karsilama() yoksa onceki davranisa (sistem mesaji) duselir.
            if (typeof window.yedaAsistan.karsilama === "function") {
                window.yedaAsistan.karsilama(adet);
            } else {
                window.yedaAsistan.mesajEkle(
                    "sistem",
                    window.YedaMessages.SessionRequestReady.replace("{0}", adet)
                );
            }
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
