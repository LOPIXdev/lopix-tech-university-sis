// =====================================================================
// YEDA Sidecar — Canli Telemetri Istemcisi
// -----------------------------------------------------------------------
// Global namespace'i tek bir obje ile kirletir: window.yedaTelemetry.
// jQuery'ye BAGIMLI DEGILDIR (saf fetch + vanilla DOM). Route/parametre
// gibi kullanici kaynakli metinler DOM'a HER ZAMAN textContent ile
// yazilir; innerHTML hicbir yerde kullanilmaz (XSS).
//
// URL'ler #yeda-root uzerindeki data-akis-url / data-detay-url
// ozniteliklerinden okunur; JS icinde URL HARDCODE EDILMEZ.
// =====================================================================
(function () {
    "use strict";

    // --- Sabitler -------------------------------------------------------
    var ARALIK_ON_PLANDA = 2000;      // sekme aktifken (ms)
    var ARALIK_ARKA_PLANDA = 8000;    // sekme gizliyken (ms)
    var ARALIK_HATA_BACKOFF = 10000;  // ardisik hata esigi asilinca (ms)
    var HATA_ESIGI = 3;               // backoff'a gecmek icin gereken ardisik hata sayisi
    var MAKS_SATIR = 20;              // istemcide tutulan/gosterilen ust sinir
    var DEPO_ANAHTARI = "YEDA_PANEL_ACIK";
    var DURAKLAT_ANAHTARI = "yeda_telemetri_duraklatildi";

    // --- Durum (kapali degisken; disariya API objesi disinda hicbir sey sizmaz) ---
    var kokEl = null;
    var panelEl = null;
    var tutamakEl = null;
    var tutamakRozetEl = null;
    var listeEl = null;
    var seansEl = null;
    var sayacEl = null;
    var duraklatBtn = null;
    var bekleyenRozetEl = null;
    var temizleBtn = null;
    var kapatBtn = null;
    var oturumBittiEl = null;

    var state = {
        akisUrl: "",
        detayUrl: "",
        aktif: false,          // baslat()/durdur() ile kontrol edilen polling anahtari
        kapandi: false,        // 401/kapiKapali sonrasi KALICI durdurma
        duraklatildi: false,   // DOM guncellemesi dondurulmus mu
        panelAcik: false,
        ardisikHata: 0,
        sonHata: null,
        kayitDizisi: [],       // en son sunucu yanitindaki kayitlar (kayitlar() API'si icin)
        zamanlayiciId: null
    };

    // ---------------------------------------------------------------
    // Kucuk yardimcilar
    // ---------------------------------------------------------------

    /// <summary>
    /// TelemetryEntry, ASP.NET MVC'nin varsayilan JsonResult'i (JavaScriptSerializer)
    /// ile serilestirilir ve C# property adlarini (PascalCase) OLDUGU GIBI korur.
    /// Bu yardimci, olasi bir serilestirici degisikligine karsi hem PascalCase
    /// hem de camelCase anahtari kabul eder.
    /// </summary>
    function alan(nesne, isim) {
        if (!nesne) {
            return undefined;
        }
        if (nesne[isim] !== undefined) {
            return nesne[isim];
        }
        var kucukBasli = isim.charAt(0).toLowerCase() + isim.slice(1);
        return nesne[kucukBasli];
    }

    function elemanlariTemizle(el) {
        if (!el) {
            return;
        }
        while (el.firstChild) {
            el.removeChild(el.firstChild);
        }
    }

    function metodSinifi(metod) {
        var m = (metod || "").toUpperCase();
        if (m === "GET") { return "yeda-metod--get"; }
        if (m === "POST") { return "yeda-metod--post"; }
        return "yeda-metod--diger";
    }

    // ---------------------------------------------------------------
    // sessionStorage — panel acik/kapali tercihini hatirlar (ephemeral).
    // localStorage KULLANILMAZ: sekme/tarayici kapaninca tercih de silinsin.
    // ---------------------------------------------------------------
    function depoyaYaz() {
        try {
            window.sessionStorage.setItem(DEPO_ANAHTARI, state.panelAcik ? "1" : "0");
        } catch (hata) {
            // Ozel gezinme / depolama kapali: sessizce yoksay.
        }
    }

    function depodanOku() {
        try {
            return window.sessionStorage.getItem(DEPO_ANAHTARI) === "1";
        } catch (hata) {
            return false;
        }
    }

    function duraklatDepoyaYaz() {
        try {
            window.sessionStorage.setItem(DURAKLAT_ANAHTARI, state.duraklatildi ? "1" : "0");
        } catch (hata) {
            // Ozel gezinme / depolama kapali: sessizce yoksay.
        }
    }

    function duraklatDepodanOku() {
        try {
            return window.sessionStorage.getItem(DURAKLAT_ANAHTARI) === "1";
        } catch (hata) {
            return false;
        }
    }

    // ---------------------------------------------------------------
    // Panel ac/kapa
    // ---------------------------------------------------------------

    // Asistan yuzeyi (yeda-assistant.js) telemetri paneli acilinca kendini
    // sola kaydirir. Modüller birbirine dogrudan referans vermez; haberlesme
    // document uzerindeki custom event ile yapilir (gevsek baglama).
    function telemetriToggleYayinla(acik) {
        try {
            document.dispatchEvent(new CustomEvent("yeda:telemetri-toggle", {
                detail: { acik: !!acik }
            }));
        } catch (hata) {
            // CustomEvent kurucusu yoksa (cok eski tarayici) sessizce yoksay.
        }
    }

    function panelAc() {
        if (!panelEl) { return; }
        panelEl.classList.add("yeda-panel-acik");
        if (document.body) { document.body.classList.toggle("yeda-panel-acik", true); }
        if (tutamakEl) { tutamakEl.setAttribute("aria-expanded", "true"); }
        state.panelAcik = true;
        depoyaYaz();
        telemetriToggleYayinla(true);
    }

    function panelKapat() {
        if (!panelEl) { return; }
        panelEl.classList.remove("yeda-panel-acik");
        if (document.body) { document.body.classList.toggle("yeda-panel-acik", false); }
        if (tutamakEl) { tutamakEl.setAttribute("aria-expanded", "false"); }
        state.panelAcik = false;
        depoyaYaz();
        telemetriToggleYayinla(false);
    }

    function panelToggle() {
        if (state.panelAcik) {
            panelKapat();
        } else {
            panelAc();
        }
    }

    // ---------------------------------------------------------------
    // Duraklat / devam
    // GEREKCE: sunum sirasinda bir satir incelenirken liste kaymasin diye
    // DOM guncellemesi dondurulur; polling'in kendisi devam eder.
    // ---------------------------------------------------------------
    // Duraklat butonunun gorsel durumunu state.duraklatildi ile eslestirir.
    function duraklatBtnGuncelle() {
        if (!duraklatBtn) { return; }
        duraklatBtn.setAttribute("aria-pressed", state.duraklatildi ? "true" : "false");
        duraklatBtn.title = state.duraklatildi ? window.YedaMessages.ResumeStream : window.YedaMessages.PauseStream;
        duraklatBtn.setAttribute("aria-label", duraklatBtn.title);
    }

    function duraklatToggle() {
        state.duraklatildi = !state.duraklatildi;
        duraklatBtnGuncelle();
        duraklatDepoyaYaz();

        if (!state.duraklatildi) {
            // Devam: birikmis fark simdi DOM'a akitilir.
            satirlariGuncelle(state.kayitDizisi);
            bekleyenRozetGuncelle(0);
            bosDurumuGuncelle();
        }
    }

    function bekleyenRozetGuncelle(adet) {
        if (!bekleyenRozetEl) { return; }
        if (adet > 0) {
            bekleyenRozetEl.hidden = false;
            bekleyenRozetEl.textContent = String(adet);
        } else {
            bekleyenRozetEl.hidden = true;
            bekleyenRozetEl.textContent = "0";
        }
    }

    // ---------------------------------------------------------------
    // Liste render'i — yalnizca YENI kayitlar eklenir, tum liste yeniden
    // cizilmez. Yeni satirlar en usten girer.
    // ---------------------------------------------------------------
    function mevcutRenderliIdler() {
        if (!listeEl) { return []; }
        return Array.prototype.map.call(listeEl.children, function (li) {
            return li.getAttribute("data-id");
        });
    }

    function yeniKayitlariBul(kayitlar) {
        var mevcut = mevcutRenderliIdler();
        return kayitlar.filter(function (kayit) {
            var id = alan(kayit, "Id");
            return !!id && mevcut.indexOf(id) === -1;
        });
    }

    function satirOlustur(kayit) {
        var id = alan(kayit, "Id") || "";
        var durumSinifi = alan(kayit, "DurumSinifi") || "bilinmiyor";
        var hizSinifi = alan(kayit, "HizSinifi") || "normal";
        var httpMetodu = alan(kayit, "HttpMetodu") || "";
        var route = alan(kayit, "Route") || "";
        var durumKodu = alan(kayit, "DurumKodu");
        var sureMs = alan(kayit, "SureMs");

        var li = document.createElement("li");
        li.className = "yeda-satir yeda-satir--" + durumSinifi + " yeda-satir--yeni";
        li.setAttribute("data-id", id);
        li.setAttribute("role", "button");
        li.setAttribute("tabindex", "0");

        var metodEl = document.createElement("span");
        metodEl.className = "yeda-metod " + metodSinifi(httpMetodu);
        metodEl.textContent = httpMetodu;
        li.appendChild(metodEl);

        var routeEl = document.createElement("span");
        routeEl.className = "yeda-route";
        routeEl.textContent = route;
        routeEl.title = route;
        li.appendChild(routeEl);

        var durumEl = document.createElement("span");
        durumEl.className = "yeda-durum";
        durumEl.textContent = (durumKodu === undefined || durumKodu === null) ? "—" : String(durumKodu);
        li.appendChild(durumEl);

        var sureEl = document.createElement("span");
        sureEl.className = "yeda-sure yeda-sure--" + hizSinifi;
        sureEl.textContent = (sureMs === undefined || sureMs === null) ? "—" : (String(sureMs) + "ms");
        li.appendChild(sureEl);

        li.addEventListener("click", function () {
            window.yedaTelemetry.satirSecildi(id);
        });
        li.addEventListener("keydown", function (olay) {
            if (olay.key === "Enter" || olay.key === " " || olay.key === "Spacebar") {
                olay.preventDefault();
                window.yedaTelemetry.satirSecildi(id);
            }
        });

        return li;
    }

    function satirlariGuncelle(kayitlar) {
        if (!listeEl) { return 0; }

        var yeniler = yeniKayitlariBul(kayitlar);
        if (!yeniler.length) { return 0; }

        var parca = document.createDocumentFragment();
        for (var i = 0; i < yeniler.length; i++) {
            parca.appendChild(satirOlustur(yeniler[i]));
        }
        listeEl.insertBefore(parca, listeEl.firstChild);

        // Istemci tarafinda da 20 satir sinirini koru.
        while (listeEl.children.length > MAKS_SATIR) {
            listeEl.removeChild(listeEl.lastChild);
        }

        return yeniler.length;
    }

    function bosDurumuGuncelle() {
        if (!listeEl) { return; }

        var veriSatiriVarMi = !!listeEl.querySelector(".yeda-satir");
        var bosEl = listeEl.querySelector(".yeda-panel-bos");

        if (!veriSatiriVarMi) {
            if (!bosEl) {
                var li = document.createElement("li");
                li.className = "yeda-panel-bos";
                li.textContent = window.YedaMessages.NoTelemetryEventsYet;
                listeEl.appendChild(li);
            }
        } else if (bosEl) {
            listeEl.removeChild(bosEl);
        }
    }

    // ---------------------------------------------------------------
    // Sunucu yanitinin islenmesi
    // ---------------------------------------------------------------
    function verileriIsle(veri) {
        if (!veri) { return; }

        var kayitlar = Array.isArray(veri.kayitlar) ? veri.kayitlar.slice(0, MAKS_SATIR) : [];
        state.kayitDizisi = kayitlar;

        if (seansEl && veri.seansId) {
            seansEl.textContent = veri.seansId;
        }
        if (sayacEl) {
            sayacEl.textContent = String(kayitlar.length);
        }
        if (tutamakRozetEl) {
            tutamakRozetEl.textContent = String(kayitlar.length);
        }

        if (state.duraklatildi) {
            bekleyenRozetGuncelle(yeniKayitlariBul(kayitlar).length);
        } else {
            satirlariGuncelle(kayitlar);
            bekleyenRozetGuncelle(0);
            bosDurumuGuncelle();
        }
    }

    // ---------------------------------------------------------------
    // Kapi kapaninca (401 / kapiKapali:true): polling'i TAMAMEN durdur.
    // ---------------------------------------------------------------
    function oturumSonaErdi() {
        state.kapandi = true;
        state.aktif = false;
        if (state.zamanlayiciId !== null) {
            window.clearTimeout(state.zamanlayiciId);
            state.zamanlayiciId = null;
        }
        if (oturumBittiEl) {
            oturumBittiEl.hidden = false;
        }
        if (duraklatBtn) { duraklatBtn.disabled = true; }
        if (temizleBtn) { temizleBtn.disabled = true; }
    }

    // ---------------------------------------------------------------
    // Polling zinciri (setInterval DEGIL — setTimeout zinciri).
    // GEREKCE: setInterval yavas yanitlarda istekleri ust uste bindirir;
    // setTimeout her zaman bir onceki istek TAMAMLANDIKTAN sonra planlanir.
    // ---------------------------------------------------------------
    function sonrakiAralikMs() {
        if (state.ardisikHata >= HATA_ESIGI) {
            return ARALIK_HATA_BACKOFF;
        }
        return document.hidden ? ARALIK_ARKA_PLANDA : ARALIK_ON_PLANDA;
    }

    function programlaSonraki(gecikmeMs) {
        if (state.zamanlayiciId !== null) {
            window.clearTimeout(state.zamanlayiciId);
        }
        state.zamanlayiciId = window.setTimeout(cekVeUygula, gecikmeMs);
    }

    function cekVeUygula() {
        if (state.kapandi || !state.aktif) { return; }

        if (!state.akisUrl) {
            state.sonHata = "data-akis-url bulunamadi";
            return;
        }

        try {
            fetch(state.akisUrl, {
                method: "GET",
                credentials: "same-origin",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            }).then(function (yanit) {
                return yanit.json()
                    .catch(function () { return null; })
                    .then(function (veri) {
                        return { durum: yanit.status, veri: veri };
                    });
            }).then(function (sonuc) {
                if (sonuc.durum === 401 || (sonuc.veri && sonuc.veri.kapiKapali === true)) {
                    oturumSonaErdi();
                    return;
                }

                state.ardisikHata = 0;
                verileriIsle(sonuc.veri);

                if (state.aktif && !state.kapandi) {
                    programlaSonraki(sonrakiAralikMs());
                }
            }).catch(function (hata) {
                state.sonHata = (hata && hata.message) ? hata.message : String(hata);
                if (window.console && window.console.error) {
                    window.console.error("[YEDA] telemetri sorgu hatasi:", hata);
                }
                state.ardisikHata += 1;

                if (state.aktif && !state.kapandi) {
                    programlaSonraki(sonrakiAralikMs());
                }
            });
        } catch (hata) {
            // fetch'in kendisi senkron firlarsa (ornegin URL gecersiz) sayfa kirilmasin.
            state.sonHata = (hata && hata.message) ? hata.message : String(hata);
            if (window.console && window.console.error) {
                window.console.error("[YEDA] telemetri istek hatasi:", hata);
            }
            state.ardisikHata += 1;
            if (state.aktif && !state.kapandi) {
                programlaSonraki(sonrakiAralikMs());
            }
        }
    }

    function gorunurlukDegisti() {
        if (!state.aktif || state.kapandi) { return; }
        if (!document.hidden) {
            // Sekme one geldi: bekletmeden hemen bir istek at, sonra hizli araliga don.
            if (state.zamanlayiciId !== null) {
                window.clearTimeout(state.zamanlayiciId);
                state.zamanlayiciId = null;
            }
            cekVeUygula();
        }
    }

    // ---------------------------------------------------------------
    // Genel API
    // ---------------------------------------------------------------
    function baslat() {
        if (!kokEl || state.kapandi || state.aktif) { return; }
        state.aktif = true;
        cekVeUygula();
    }

    function durdur() {
        state.aktif = false;
        if (state.zamanlayiciId !== null) {
            window.clearTimeout(state.zamanlayiciId);
            state.zamanlayiciId = null;
        }
    }

    function kayitlarDondur() {
        return state.kayitDizisi.slice();
    }

    function temizle() {
        elemanlariTemizle(listeEl);
        state.kayitDizisi = [];
        if (sayacEl) { sayacEl.textContent = "0"; }
        if (tutamakRozetEl) { tutamakRozetEl.textContent = "0"; }
        bekleyenRozetGuncelle(0);
        bosDurumuGuncelle();
    }

    function sonHataDondur() {
        return state.sonHata;
    }

    function satirSecildi(id) {
        // Detay modali AYRI bir dosyada (yeda-json-view.js) yasar ve bu dosyadan
        // SONRA yuklenir. yedaJsonView henuz hazir degilse (dosya yok / yuklenmedi)
        // sessizce hicbir sey yapma — telemetri paneli tek basina calismaya devam eder.
        if (window.yedaJsonView && typeof window.yedaJsonView.ac === "function") {
            window.yedaJsonView.ac(id);
        }
    }

    // ---------------------------------------------------------------
    // Baslatma
    // ---------------------------------------------------------------
    function init() {
        kokEl = document.getElementById("yeda-root");
        if (!kokEl) { return; }

        panelEl = document.getElementById("yeda-telemetri-panel");
        tutamakEl = document.getElementById("yeda-tutamak");
        tutamakRozetEl = document.getElementById("yeda-tutamak-rozet");
        listeEl = document.getElementById("yeda-panel-liste");
        seansEl = document.getElementById("yeda-panel-seans");
        sayacEl = document.getElementById("yeda-panel-sayac");
        duraklatBtn = document.getElementById("yeda-btn-duraklat");
        bekleyenRozetEl = document.getElementById("yeda-bekleyen-rozet");
        temizleBtn = document.getElementById("yeda-btn-temizle");
        kapatBtn = document.getElementById("yeda-btn-kapat");
        oturumBittiEl = document.getElementById("yeda-oturum-bitti");

        state.akisUrl = kokEl.getAttribute("data-akis-url") || "";
        state.detayUrl = kokEl.getAttribute("data-detay-url") || "";

        if (tutamakEl) { tutamakEl.addEventListener("click", panelToggle); }
        if (kapatBtn) { kapatBtn.addEventListener("click", panelKapat); }
        if (duraklatBtn) { duraklatBtn.addEventListener("click", duraklatToggle); }
        if (temizleBtn) { temizleBtn.addEventListener("click", temizle); }

        document.addEventListener("visibilitychange", gorunurlukDegisti);

        if (depodanOku()) {
            panelAc();
        } else {
            panelKapat();
        }

        // Duraklatma tercihini geri yukle: kullanici bir satiri incelerken
        // sayfa degistirse bile akis dondurulmus kalir.
        state.duraklatildi = duraklatDepodanOku();
        duraklatBtnGuncelle();

        bosDurumuGuncelle();
        baslat();
    }

    window.yedaTelemetry = {
        baslat: baslat,
        durdur: durdur,
        kayitlar: kayitlarDondur,
        temizle: temizle,
        panelAc: panelAc,
        panelKapat: panelKapat,
        panelToggle: panelToggle,
        sonHata: sonHataDondur,
        satirSecildi: satirSecildi
    };

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", init);
    } else {
        init();
    }
}());
