// =====================================================================
// YEDA Sidecar — Telemetri Detay Modali + JSON Renklendirici
// -----------------------------------------------------------------------
// Global namespace'i tek bir obje ile kirletir: window.yedaJsonView.
// jQuery'ye BAGIMLI DEGILDIR (saf fetch + vanilla DOM).
//
// Bootstrap modal KULLANILMAZ: ana OBS kurulumu Bootstrap 4 ya da 5
// olabilir; data-bs-* (v5) ve data-* (v4) oznitelikleri uyumsuz oldugu
// icin tasimada kirilma yaratir. Bu yuzden hafif, kendi overlay'imiz.
//
// GUVENLIK: JSON agacini renklendirmek icin innerHTML KULLANMAK
// ZORUNLU. Bu yuzden agaca giren HER anahtar ve HER deger, DOM'a
// yazilmadan once kacis() yardimcisindan gecirilir (< > & " ' -> entity).
// Ozet tablosu ve hata kutusu ise tamamen textContent ile yazilir.
//
// Detay URL'i #yeda-root[data-detay-url] ozniteliginden okunur; JS
// icinde URL HARDCODE EDILMEZ.
// =====================================================================
(function () {
    "use strict";

    // --- Modul durumu (disariya API objesi disinda hicbir sey sizmaz) ---
    var kokEl = null;
    var modalKapsayici = null;   // #yeda-json-modal
    var detayUrl = "";

    var overlayEl = null;
    var modalEl = null;
    var govdeEl = null;
    var kopyalaBtn = null;

    var durum = {
        acik: false,
        tetikleyenId: null,      // modali acan telemetri satirinin data-id'si
        oncekiOverflow: "",      // acilmadan onceki body.style.overflow
        sonKayit: null           // "Kopyala" butonunun bastigi ham kayit
    };

    // ---------------------------------------------------------------
    // Kucuk yardimcilar
    // ---------------------------------------------------------------

    /// <summary>
    /// innerHTML'e giren metni zararsiz hale getirir. Bu adim ATLANAMAZ.
    /// </summary>
    function kacis(deger) {
        return String(deger)
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#39;");
    }

    /// <summary>
    /// TelemetryEntry, MVC'nin varsayilan JsonResult'i (JavaScriptSerializer)
    /// ile PascalCase serilestirilir. Olasi bir serilestirici degisikligine
    /// karsi hem PascalCase hem camelCase anahtari kabul edilir.
    /// </summary>
    function alan(nesne, isim) {
        if (!nesne) { return undefined; }
        if (nesne[isim] !== undefined) { return nesne[isim]; }
        var kucuk = isim.charAt(0).toLowerCase() + isim.slice(1);
        return nesne[kucuk];
    }

    function yinele(metin, adet) {
        var s = "";
        for (var i = 0; i < adet; i++) { s += metin; }
        return s;
    }

    function sar(sinif, guvenliIcerik) {
        return "<span class=\"" + sinif + "\">" + guvenliIcerik + "</span>";
    }

    // ---------------------------------------------------------------
    // JSON renklendirici — bir JS objesini renklendirilmis HTML'e cevirir.
    //   anahtar        -> --yeda-accent      (.yeda-jv-key)
    //   string         -> success tonu       (.yeda-jv-str)
    //   sayi           -> warn tonu          (.yeda-jv-num)
    //   boolean / null -> muted, italik      (.yeda-jv-bos)
    //   ***MASKELENDI*** -> kirmizi + kalin  (.yeda-jv-maske)
    // Girinti 2 bosluk; cikti <pre class="yeda-jv"> icine konur.
    // ---------------------------------------------------------------
    function renklendir(deger, seviye) {
        seviye = seviye || 0;
        var buGirinti = yinele("  ", seviye);
        var icGirinti = yinele("  ", seviye + 1);

        if (deger === null || deger === undefined) {
            return sar("yeda-jv-bos", "null");
        }

        var tip = typeof deger;

        if (tip === "string") {
            if (deger === "***MASKELENDI***") {
                return sar("yeda-jv-maske", kacis(deger));
            }
            return sar("yeda-jv-str", "\"" + kacis(deger) + "\"");
        }

        if (tip === "number") {
            return sar("yeda-jv-num", kacis(deger));
        }

        if (tip === "boolean") {
            return sar("yeda-jv-bos", kacis(deger));
        }

        if (Object.prototype.toString.call(deger) === "[object Array]") {
            if (!deger.length) { return "[]"; }
            var ogeler = [];
            for (var i = 0; i < deger.length; i++) {
                ogeler.push(icGirinti + renklendir(deger[i], seviye + 1));
            }
            return "[\n" + ogeler.join(",\n") + "\n" + buGirinti + "]";
        }

        if (tip === "object") {
            var anahtarlar = Object.keys(deger);
            if (!anahtarlar.length) { return "{}"; }
            var satirlar = [];
            for (var j = 0; j < anahtarlar.length; j++) {
                var a = anahtarlar[j];
                satirlar.push(
                    icGirinti +
                    sar("yeda-jv-key", "\"" + kacis(a) + "\"") +
                    ": " +
                    renklendir(deger[a], seviye + 1)
                );
            }
            return "{\n" + satirlar.join(",\n") + "\n" + buGirinti + "}";
        }

        // function / symbol vb. beklenmeyen tipler
        return sar("yeda-jv-bos", kacis(String(deger)));
    }

    // ---------------------------------------------------------------
    // Pano
    // ---------------------------------------------------------------
    function yedekKopyala(metin, geriBildir) {
        try {
            var ta = document.createElement("textarea");
            ta.value = metin;
            ta.setAttribute("readonly", "");
            ta.style.position = "fixed";
            ta.style.top = "-1000px";
            ta.style.left = "-1000px";
            document.body.appendChild(ta);
            ta.select();
            var ok = document.execCommand("copy");
            document.body.removeChild(ta);
            geriBildir(ok);
        } catch (hata) {
            geriBildir(false);
        }
    }

    function panoyaKopyala(metin, btn) {
        function geriBildir(basarili) {
            btn.textContent = basarili ? window.YedaMessages.Copied : window.YedaMessages.CouldNotCopy;
            window.setTimeout(function () { btn.textContent = window.YedaMessages.Copy; }, 1500);
        }

        if (navigator.clipboard && navigator.clipboard.writeText) {
            navigator.clipboard.writeText(metin).then(
                function () { geriBildir(true); },
                function () { yedekKopyala(metin, geriBildir); }
            );
        } else {
            yedekKopyala(metin, geriBildir);
        }
    }

    // ---------------------------------------------------------------
    // Modal iskeleti — ilk acilista bir kez kurulur, sonra yeniden kullanilir.
    // ---------------------------------------------------------------
    function modalKur() {
        if (modalEl) { return; }
        if (!modalKapsayici) { return; }

        overlayEl = document.createElement("div");
        overlayEl.className = "yeda-modal-overlay";

        modalEl = document.createElement("div");
        modalEl.className = "yeda-modal";
        modalEl.setAttribute("role", "dialog");
        modalEl.setAttribute("aria-modal", "true");
        modalEl.setAttribute("aria-label", window.YedaMessages.TelemetryEventDetails);
        modalEl.setAttribute("tabindex", "-1");

        var baslikCubugu = document.createElement("div");
        baslikCubugu.className = "yeda-modal-baslik-cubugu";

        var baslik = document.createElement("span");
        baslik.className = "yeda-modal-baslik";
        baslik.textContent = window.YedaMessages.TelemetryEventDetails2;
        baslikCubugu.appendChild(baslik);

        var eylemler = document.createElement("div");
        eylemler.className = "yeda-modal-eylemler";

        kopyalaBtn = document.createElement("button");
        kopyalaBtn.type = "button";
        kopyalaBtn.className = "yeda-modal-kopyala";
        kopyalaBtn.textContent = window.YedaMessages.Copy;
        kopyalaBtn.addEventListener("click", function () {
            if (!durum.sonKayit) { return; }
            panoyaKopyala(JSON.stringify(durum.sonKayit, null, 2), kopyalaBtn);
        });
        eylemler.appendChild(kopyalaBtn);

        var kapatBtnEl = document.createElement("button");
        kapatBtnEl.type = "button";
        kapatBtnEl.className = "yeda-modal-kapat";
        kapatBtnEl.setAttribute("aria-label", window.YedaMessages.Close);
        kapatBtnEl.textContent = "×";
        kapatBtnEl.addEventListener("click", kapat);
        eylemler.appendChild(kapatBtnEl);

        baslikCubugu.appendChild(eylemler);
        modalEl.appendChild(baslikCubugu);

        govdeEl = document.createElement("div");
        govdeEl.className = "yeda-modal-govde";
        modalEl.appendChild(govdeEl);

        overlayEl.appendChild(modalEl);
        modalKapsayici.appendChild(overlayEl);

        // Overlay'in KENDISINE tiklaninca kapat (modal govdesine degil).
        overlayEl.addEventListener("click", function (olay) {
            if (olay.target === overlayEl) { kapat(); }
        });
    }

    function klavye(olay) {
        if (olay.key === "Escape" || olay.key === "Esc") {
            olay.preventDefault();
            kapat();
        }
    }

    // ---------------------------------------------------------------
    // Icerik render'i
    // ---------------------------------------------------------------
    function govdeyiBosalt() {
        while (govdeEl.firstChild) {
            govdeEl.removeChild(govdeEl.firstChild);
        }
    }

    function bolumBasligi(metin) {
        var h = document.createElement("h3");
        h.className = "yeda-modal-bolum-baslik";
        h.textContent = metin;
        return h;
    }

    function ozetSatiri(tablo, etiket, deger) {
        var tr = document.createElement("tr");

        var th = document.createElement("th");
        th.textContent = etiket;

        var td = document.createElement("td");
        var bos = (deger === undefined || deger === null || deger === "");
        td.textContent = bos ? "—" : String(deger);

        tr.appendChild(th);
        tr.appendChild(td);
        tablo.appendChild(tr);
    }

    /// <summary>
    /// .NET DateTime, JavaScriptSerializer ile "/Date(1700000000000)/" olarak
    /// serilestirilir. ISO metin de gelebilir; ikisini de dene, olmazsa hami bas.
    /// </summary>
    function zamanBicimle(ham) {
        if (ham === undefined || ham === null || ham === "") { return "—"; }
        var eslesme = /\/Date\((-?\d+)\)\//.exec(String(ham));
        var tarih = eslesme ? new Date(parseInt(eslesme[1], 10)) : new Date(ham);
        if (isNaN(tarih.getTime())) { return String(ham); }
        return tarih.toLocaleString();
    }

    function mesajGoster(metin) {
        modalKur();
        govdeyiBosalt();
        var kutu = document.createElement("div");
        kutu.className = "yeda-modal-hata";
        kutu.textContent = metin;
        govdeEl.appendChild(kutu);
    }

    function icerikBas(kayit) {
        modalKur();
        govdeyiBosalt();

        // --- a) OZET ---
        govdeEl.appendChild(bolumBasligi(window.YedaMessages.Summary));

        var tablo = document.createElement("table");
        tablo.className = "yeda-modal-ozet";

        ozetSatiri(tablo, "Route", alan(kayit, "Route"));
        ozetSatiri(tablo, window.YedaMessages.Method, alan(kayit, "HttpMetodu"));
        ozetSatiri(tablo, window.YedaMessages.StatusCode, alan(kayit, "DurumKodu"));

        var sure = alan(kayit, "SureMs");
        ozetSatiri(tablo, window.YedaMessages.Duration, (sure === undefined || sure === null) ? null : (sure + " ms"));

        ozetSatiri(tablo, window.YedaMessages.Time, zamanBicimle(alan(kayit, "Zaman")));
        ozetSatiri(tablo, "IP", alan(kayit, "Ip"));
        ozetSatiri(tablo, window.YedaMessages.SimulatedRole, alan(kayit, "SimuleRol"));
        ozetSatiri(tablo, window.YedaMessages.AJAXRequest, alan(kayit, "AjaxMi") ? window.YedaMessages.Yes : window.YedaMessages.No);
        ozetSatiri(tablo, window.YedaMessages.SessionID, alan(kayit, "SeansId"));

        govdeEl.appendChild(tablo);

        // Hata varsa kirmizi kutu
        var hata = alan(kayit, "HataMesaji");
        if (hata) {
            var hataKutu = document.createElement("div");
            hataKutu.className = "yeda-modal-hata";
            hataKutu.textContent = String(hata);
            govdeEl.appendChild(hataKutu);
        }

        // --- b) PARAMETRELER ---
        govdeEl.appendChild(bolumBasligi(window.YedaMessages.Parameters));

        var pre = document.createElement("pre");
        pre.className = "yeda-jv";

        var ham = alan(kayit, "ParametrelerJson");
        if (ham === undefined || ham === null || String(ham).trim() === "") {
            pre.textContent = window.YedaMessages.NoParameters;
            govdeEl.appendChild(pre);
            return;
        }

        var ayristirildi;
        var ayristirmaBasarili = true;
        try {
            ayristirildi = JSON.parse(ham);
        } catch (e) {
            ayristirmaBasarili = false;
        }

        if (ayristirmaBasarili) {
            // renklendir() ciktisindaki tum anahtar/degerler kacis()'ten gecti.
            pre.innerHTML = renklendir(ayristirildi, 0);
        } else {
            // Parse edilemiyorsa ham metni oldugu gibi (textContent -> guvenli).
            pre.textContent = String(ham);
        }
        govdeEl.appendChild(pre);
    }

    // ---------------------------------------------------------------
    // Ac / kapat
    // ---------------------------------------------------------------
    function goster() {
        if (durum.acik) {
            modalEl.focus();
            return;
        }
        durum.acik = true;

        // Arka plan kaydirmasini engelle (acilmadan onceki degeri sakla).
        durum.oncekiOverflow = document.body.style.overflow;
        document.body.style.overflow = "hidden";

        overlayEl.classList.add("yeda-modal-overlay--acik");
        document.addEventListener("keydown", klavye, true);

        // Odagi modala al (klavye erisilebilirligi).
        window.setTimeout(function () {
            if (modalEl) { modalEl.focus(); }
        }, 0);
    }

    function ac(kayitId) {
        if (!modalKapsayici || !kayitId) { return; }
        if (!detayUrl) {
            if (window.console && window.console.warn) {
                window.console.warn("[YEDA] data-detay-url bulunamadi; detay modali acilamiyor.");
            }
            return;
        }

        modalKur();

        // Odagi geri verebilmek icin tetikleyen satirin id'sini sakla.
        durum.tetikleyenId = kayitId;
        durum.sonKayit = null;

        mesajGoster(window.YedaMessages.Loading);
        goster();

        var url = detayUrl +
            (detayUrl.indexOf("?") === -1 ? "?" : "&") +
            "id=" + encodeURIComponent(kayitId);

        fetch(url, {
            method: "GET",
            credentials: "same-origin",
            headers: { "X-Requested-With": "XMLHttpRequest" }
        }).then(function (yanit) {
            return yanit.json().catch(function () { return null; });
        }).then(function (veri) {
            var kayit = veri ? (veri.kayit || veri.Kayit) : null;

            if (!kayit) {
                if (veri && veri.kapiKapali === true) {
                    mesajGoster(window.YedaMessages.YourSessionHasEndedReloadThePage2);
                } else {
                    mesajGoster(window.YedaMessages.EventUnavailableItMayHaveAgedOutOfThe);
                }
                return;
            }

            durum.sonKayit = kayit;
            icerikBas(kayit);
        }).catch(function (hata) {
            mesajGoster(window.YedaMessages.CouldNotLoadEventDetails);
            if (window.console && window.console.error) {
                window.console.error("[YEDA] detay yukleme hatasi:", hata);
            }
        });
    }

    function kapat() {
        if (!durum.acik) { return; }
        durum.acik = false;

        overlayEl.classList.remove("yeda-modal-overlay--acik");
        document.removeEventListener("keydown", klavye, true);

        // Arka plan kaydirmasini geri ac.
        document.body.style.overflow = durum.oncekiOverflow || "";

        // Odagi, modali acan telemetri satirina geri ver.
        if (durum.tetikleyenId) {
            var liste = document.getElementById("yeda-panel-liste");
            if (liste) {
                var secici = (window.CSS && CSS.escape)
                    ? CSS.escape(durum.tetikleyenId)
                    : durum.tetikleyenId;
                var satir = liste.querySelector("[data-id=\"" + secici + "\"]");
                if (satir && typeof satir.focus === "function") {
                    satir.focus();
                }
            }
        }
        durum.tetikleyenId = null;
    }

    // ---------------------------------------------------------------
    // Baslatma
    // ---------------------------------------------------------------
    function init() {
        kokEl = document.getElementById("yeda-root");
        modalKapsayici = document.getElementById("yeda-json-modal");
        if (kokEl) {
            detayUrl = kokEl.getAttribute("data-detay-url") || "";
        }
    }

    window.yedaJsonView = {
        ac: ac,
        kapat: kapat,
        renklendir: renklendir
    };

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", init);
    } else {
        init();
    }
}());
