// =====================================================================
// YEDA Sidecar — AI Asistan Yuzeyi (UI ISKELETI)
// -----------------------------------------------------------------------
// AI MOTORU YOKTUR. Bu dosya yalnizca sohbet arayuzunu kurar. Faz 4'te
// motor .gonderHandler(fn) uzerinden baglanacak; API imzalari SABIT.
//
// Global namespace'i tek obje ile kirletir: window.yedaAsistan.
// jQuery KULLANILMAZ. Tum govdeler try/catch korumalidir.
// Kullanici metni DOM'a HER ZAMAN textContent ile yazilir (XSS).
// =====================================================================
(function () {
    "use strict";

    // --- Sabitler -----------------------------------------------------
    var BALON_BOYUT = 56;                 // px
    var SURUKLE_ESIK = 5;                 // px — altinda tiklama, ustunde surukleme
    var KENAR_BOSLUK = 24;                // varsayilan konum icin viewport payi
    var YAZIYOR_GECIKME = 600;            // ms — motorsuz test cevabi
    var TEXTAREA_MAKS = 120;              // px
    var DIP_TOLERANS = 24;               // px — "dipte sayilir" esigi
    var KONUM_ANAHTARI = "yeda_asistan_balon_konum";
    var GECMIS_ANAHTARI = "yeda_sohbet_gecmisi";
    var GECMIS_MAKS_MESAJ = 50;   // sessionStorage'a yazilan gecmis bu adedi asmaz (5MB sinirina karsi)

    var HIZLI_KOMUTLAR = [
        "Az önce ne yaptım?",
        "Son isteği açıkla",
        "Bu ekran hangi fazda?",
        "Seansı özetle"
    ];

    // --- Durum (disariya API objesi disinda hicbir sey sizmaz) -------
    var kokEl = null;
    var balonKapEl = null;    // #yeda-balon
    var panelKapEl = null;    // #yeda-sohbet-panel

    var balonEl = null;
    var balonRozetEl = null;
    var panelEl = null;
    var rolRozetEl = null;
    var mesajlarEl = null;
    var yaziyorEl = null;
    var yeniMesajOkEl = null;
    var textareaEl = null;
    var gonderBtnEl = null;

    // Sayfa yenilenirse sohbet gecmisi sessionStorage'dan geri yuklenir.
    // gecmisYukleHam bir "function" bildirimidir (hoisting sayesinde asagida
    // tanimlanmis olsa da burada guvenle cagrilabilir); okunamazsa (ozel
    // gezinme, depolama kapali, bozuk JSON) bos dizi doner — bellek-ici mod.
    var mesajlar = gecmisYukleHam();  // { kimden, metin, meta, zaman }
    var gonderHandlerFn = null;
    var panelAcik = false;
    var telemetriAcik = false;
    var okunmamis = 0;
    var kullaniciYukariKaydirdi = false;
    var sonPointerZamani = 0;

    var konum = { x: 0, y: 0 };
    var surukle = { aktif: false, suruklendi: false, pid: null, bx: 0, by: 0, px: 0, py: 0 };

    // ---------------------------------------------------------------
    // Kucuk yardimcilar
    // ---------------------------------------------------------------
    function hataLog(e) {
        if (window.console && window.console.error) {
            window.console.error("[YEDA asistan]", e);
        }
    }

    function kis(deger, alt, ust) {
        return Math.max(alt, Math.min(ust, deger));
    }

    function ikiHane(n) {
        return n < 10 ? "0" + n : String(n);
    }

    function saatBicim(tarih) {
        try {
            return ikiHane(tarih.getHours()) + ":" + ikiHane(tarih.getMinutes());
        } catch (e) {
            return "";
        }
    }

    function bosalt(el) {
        if (!el) { return; }
        while (el.firstChild) { el.removeChild(el.firstChild); }
    }

    function ikonBtn(sinif, etiket, svgIci) {
        var b = document.createElement("button");
        b.type = "button";
        b.className = "yeda-icon-btn " + sinif;
        b.title = etiket;
        b.setAttribute("aria-label", etiket);
        // svgIci bizim sabit isaretlememizdir, kullanici verisi degildir.
        b.innerHTML = "<svg viewBox=\"0 0 24 24\">" + svgIci + "</svg>";
        return b;
    }

    // ---------------------------------------------------------------
    // sessionStorage — balon konumu (ephemeral)
    // ---------------------------------------------------------------
    function konumKaydet() {
        try {
            window.sessionStorage.setItem(
                KONUM_ANAHTARI,
                JSON.stringify({ x: konum.x, y: konum.y })
            );
        } catch (e) {
            // ozel gezinme / depolama kapali: yoksay
        }
    }

    function konumYukle() {
        try {
            var ham = window.sessionStorage.getItem(KONUM_ANAHTARI);
            if (!ham) { return null; }
            var o = JSON.parse(ham);
            if (o && typeof o.x === "number" && typeof o.y === "number") {
                return o;
            }
        } catch (e) {
            // yoksay
        }
        return null;
    }

    // ---------------------------------------------------------------
    // sessionStorage — sohbet gecmisi
    // Tum okuma/yazma try/catch korumalidir: sessionStorage kullanilamiyorsa
    // (ozel gezinme, tarayici ayari) hicbir yerde exception firlamaz,
    // sessizce bellek-ici moda dusulur (mesajlar dizisi yine calisir,
    // yalnizca sayfa yenilendiginde gecmis geri gelmez).
    // ---------------------------------------------------------------
    function gecmisYukleHam() {
        try {
            var ham = window.sessionStorage.getItem(GECMIS_ANAHTARI);
            if (!ham) { return []; }

            var liste = JSON.parse(ham);
            if (!Array.isArray(liste)) { return []; }

            var sonuc = [];
            for (var i = 0; i < liste.length; i++) {
                var m = liste[i];
                if (!m || typeof m !== "object") { continue; }

                var tur = (m.kimden === "kullanici" || m.kimden === "yeda" || m.kimden === "sistem")
                    ? m.kimden
                    : "sistem";

                // zaman JSON'da ISO string olarak durur (Date.toJSON); geri Date'e cevrilir.
                var zamanDeger = new Date(m.zaman);
                if (isNaN(zamanDeger.getTime())) {
                    zamanDeger = new Date();
                }

                sonuc.push({
                    kimden: tur,
                    metin: String(m.metin == null ? "" : m.metin),
                    meta: m.meta || null,
                    zaman: zamanDeger
                });
            }

            return sonuc;
        } catch (e) {
            // ozel gezinme / depolama kapali / bozuk JSON: bellek-ici moda sessizce dus.
            return [];
        }
    }

    function gecmisKaydet() {
        try {
            // Yalnizca YAZILAN kopya kirpilir; canli 'mesajlar' dizisi ve
            // ekrandaki baloncuklar etkilenmez — sinir sadece sessionStorage
            // boyutu icindir (5MB limitine yaklasmayi onlemek).
            var kayitlanacak = mesajlar.length > GECMIS_MAKS_MESAJ
                ? mesajlar.slice(mesajlar.length - GECMIS_MAKS_MESAJ)
                : mesajlar;

            window.sessionStorage.setItem(GECMIS_ANAHTARI, JSON.stringify(kayitlanacak));
        } catch (e) {
            // ozel gezinme / depolama kapali / kota asimi: sessizce yoksay.
        }
    }

    function gecmisSil() {
        try {
            window.sessionStorage.removeItem(GECMIS_ANAHTARI);
        } catch (e) {
            // yoksay
        }
    }

    /// <summary>
    /// Geri yuklenen gecmisi DOM'a ciz. init() icinde, paneliKur()'dan SONRA
    /// cagrilir (mesajlarEl o ana kadar mevcut degildir). Eski mesajlar icin
    /// okunmamis sayaci ARTIRILMAZ — bunlar yeni gelen degil, sayfa
    /// yenilenmeden once zaten gorulmus mesajlardir.
    /// </summary>
    function gecmisiRenderEt() {
        try {
            if (mesajlar.length === 0) {
                return;
            }

            for (var i = 0; i < mesajlar.length; i++) {
                baloncukCiz(mesajlar[i]);
            }

            dibeKay();
        } catch (e) {
            hataLog(e);
        }
    }

    // ---------------------------------------------------------------
    // Balon konumu (fixed; left/top JS ile). Viewport disina cikamaz.
    // ---------------------------------------------------------------
    function konumUygula(x, y) {
        if (!balonEl) { return; }
        var maxX = Math.max(0, window.innerWidth - BALON_BOYUT);
        var maxY = Math.max(0, window.innerHeight - BALON_BOYUT);
        konum.x = kis(x, 0, maxX);
        konum.y = kis(y, 0, maxY);
        balonEl.style.left = konum.x + "px";
        balonEl.style.top = konum.y + "px";
        balonEl.style.right = "auto";
        balonEl.style.bottom = "auto";
    }

    function pencereYenidenBoyutlandi() {
        try {
            konumUygula(konum.x, konum.y);
        } catch (e) {
            hataLog(e);
        }
    }

    // ---------------------------------------------------------------
    // Surukleme (pointer events — mouse + dokunmatik tek kod yolu)
    // ---------------------------------------------------------------
    function pointerBasladi(olay) {
        try {
            surukle.aktif = true;
            surukle.suruklendi = false;
            surukle.pid = olay.pointerId;
            surukle.bx = konum.x;
            surukle.by = konum.y;
            surukle.px = olay.clientX;
            surukle.py = olay.clientY;
            if (balonEl.setPointerCapture) {
                balonEl.setPointerCapture(olay.pointerId);
            }
        } catch (e) {
            hataLog(e);
        }
    }

    function pointerHareket(olay) {
        if (!surukle.aktif || olay.pointerId !== surukle.pid) { return; }
        try {
            var dx = olay.clientX - surukle.px;
            var dy = olay.clientY - surukle.py;
            var mesafe = Math.sqrt(dx * dx + dy * dy);

            if (!surukle.suruklendi && mesafe >= SURUKLE_ESIK) {
                surukle.suruklendi = true;
                if (kokEl) { kokEl.classList.add("yeda-suruklaniyor"); }
            }

            if (surukle.suruklendi) {
                olay.preventDefault();
                konumUygula(surukle.bx + dx, surukle.by + dy);
            }
        } catch (e) {
            hataLog(e);
        }
    }

    function pointerBitti(olay) {
        if (!surukle.aktif || (olay && surukle.pid !== null && olay.pointerId !== surukle.pid)) {
            return;
        }
        var suruklendi = surukle.suruklendi;
        try {
            if (balonEl.releasePointerCapture && surukle.pid !== null) {
                balonEl.releasePointerCapture(surukle.pid);
            }
        } catch (e) {
            // yoksay
        }

        surukle.aktif = false;
        surukle.suruklendi = false;
        surukle.pid = null;
        if (kokEl) { kokEl.classList.remove("yeda-suruklaniyor"); }

        sonPointerZamani = Date.now();

        if (suruklendi) {
            // Surukleme bitti: konumu sakla, tiklama SAYILMAZ.
            konumKaydet();
        } else {
            // 5px altinda hareket = tiklama: paneli ac.
            ac();
        }
    }

    // ---------------------------------------------------------------
    // Okunmamis rozeti
    // ---------------------------------------------------------------
    function rozetGuncelle() {
        if (!balonRozetEl) { return; }
        if (okunmamis > 0) {
            balonRozetEl.hidden = false;
            balonRozetEl.textContent = okunmamis > 99 ? "99+" : String(okunmamis);
        } else {
            balonRozetEl.hidden = true;
            balonRozetEl.textContent = "0";
        }
    }

    // ---------------------------------------------------------------
    // Kaydirma yonetimi
    // ---------------------------------------------------------------
    function dipteMi() {
        if (!mesajlarEl) { return true; }
        return (mesajlarEl.scrollHeight - mesajlarEl.scrollTop - mesajlarEl.clientHeight) < DIP_TOLERANS;
    }

    function dibeKay() {
        if (!mesajlarEl) { return; }
        mesajlarEl.scrollTop = mesajlarEl.scrollHeight;
        kullaniciYukariKaydirdi = false;
        yeniMesajOkGoster(false);
    }

    function yeniMesajOkGoster(goster) {
        if (!yeniMesajOkEl) { return; }
        yeniMesajOkEl.hidden = !goster;
    }

    function kaydirmaOlayi() {
        var dipte = dipteMi();
        kullaniciYukariKaydirdi = !dipte;
        if (dipte) { yeniMesajOkGoster(false); }
    }

    // Yeni icerik geldiginde: kullanici yukaridaysa ZORLAMA, ok goster.
    function icerikGeldi() {
        if (kullaniciYukariKaydirdi) {
            yeniMesajOkGoster(true);
        } else {
            dibeKay();
        }
    }

    // ---------------------------------------------------------------
    // Mesaj baloncugu cizimi
    // ---------------------------------------------------------------
    // Gercek meta sekli (yeda-engine.js -> YedaController.Sor JSON'undan):
    // { kaynaklar: string[], sure: number }. Eski meta.metin/baslik/kaynak
    // (tekil) sozlesmesi hicbir cagiran tarafindan kullanilmiyor; JSON.stringify
    // fallback'i ise ham JSON'u ekrana basardi (bkz. eski surum) — kaldirildi.
    function metaMetni(meta) {
        try {
            if (typeof meta === "string") { return meta; }

            if (meta && typeof meta === "object") {
                var parcalar = [];

                if (Array.isArray(meta.kaynaklar) && meta.kaynaklar.length > 0) {
                    parcalar.push("Kaynaklar: " + meta.kaynaklar.join(", "));
                }

                if (typeof meta.sure === "number") {
                    parcalar.push(meta.sure + " ms");
                }

                if (parcalar.length > 0) {
                    return parcalar.join(" · ");
                }

                // Taninmayan bir meta sekli: ham JSON basmak yerine sessizce atla.
                return "";
            }

            return String(meta);
        } catch (e) {
            return "";
        }
    }

    function baloncukCiz(kayit) {
        if (!mesajlarEl) { return; }

        var sar = document.createElement("div");
        sar.className = "yeda-msj yeda-msj--" + kayit.kimden;

        var govde = document.createElement("div");
        govde.className = "yeda-msj-govde";
        govde.textContent = kayit.metin;          // ZORUNLU: textContent
        sar.appendChild(govde);

        if (kayit.meta) {
            var kaynakMetni = metaMetni(kayit.meta);
            if (kaynakMetni) {
                var kaynak = document.createElement("div");
                kaynak.className = "yeda-msj-kaynak";
                kaynak.textContent = kaynakMetni;
                sar.appendChild(kaynak);
            }
        }

        var zmn = document.createElement("div");
        zmn.className = "yeda-msj-zaman";
        zmn.textContent = saatBicim(kayit.zaman);
        sar.appendChild(zmn);

        mesajlarEl.appendChild(sar);
    }

    // ---------------------------------------------------------------
    // Yaziyor gostergesi
    // ---------------------------------------------------------------
    function yaziyorGoster() {
        try {
            if (yaziyorEl) { yaziyorEl.hidden = false; }
            icerikGeldi();
        } catch (e) {
            hataLog(e);
        }
    }

    function yaziyorGizle() {
        try {
            if (yaziyorEl) { yaziyorEl.hidden = true; }
        } catch (e) {
            hataLog(e);
        }
    }

    // ---------------------------------------------------------------
    // Genel API — mesaj
    // ---------------------------------------------------------------
    function mesajEkle(kimden, metin, meta) {
        try {
            var tur = (kimden === "kullanici" || kimden === "yeda" || kimden === "sistem")
                ? kimden
                : "sistem";

            var kayit = {
                kimden: tur,
                metin: String(metin == null ? "" : metin),
                meta: meta || null,
                zaman: new Date()
            };

            mesajlar.push(kayit);
            baloncukCiz(kayit);
            gecmisKaydet();

            if (tur === "yeda" && !panelAcik) {
                okunmamis += 1;
                rozetGuncelle();
            }

            icerikGeldi();
            return kayit;
        } catch (e) {
            hataLog(e);
            return null;
        }
    }

    function temizle() {
        try {
            mesajlar = [];
            bosalt(mesajlarEl);
            okunmamis = 0;
            rozetGuncelle();
            kullaniciYukariKaydirdi = false;
            yeniMesajOkGoster(false);
            yaziyorGizle();
            gecmisSil();
        } catch (e) {
            hataLog(e);
        }
    }

    function gecmis() {
        try {
            return mesajlar.map(function (m) {
                return { kimden: m.kimden, metin: m.metin, meta: m.meta, zaman: m.zaman };
            });
        } catch (e) {
            hataLog(e);
            return [];
        }
    }

    function gonderHandler(fn) {
        gonderHandlerFn = (typeof fn === "function") ? fn : null;
    }

    // ---------------------------------------------------------------
    // Gonderim
    // ---------------------------------------------------------------
    function gonder() {
        try {
            if (!textareaEl) { return; }
            var metin = (textareaEl.value || "").trim();
            if (!metin) { return; }

            textareaEl.value = "";
            textareaBoyutla();

            if (typeof gonderHandlerFn === "function") {
                // Motor bagli: kullanici mesajini da, cevabi da handler yonetir.
                try {
                    gonderHandlerFn(metin);
                } catch (e) {
                    hataLog(e);
                    mesajEkle("sistem", "Gönderim işleyicisi hata verdi.");
                }
                return;
            }

            // Motorsuz iskelet davranisi (Faz 4 oncesi test).
            mesajEkle("kullanici", metin);
            yaziyorGoster();
            window.setTimeout(function () {
                yaziyorGizle();
                mesajEkle("sistem", "AI motoru henüz bağlı değil (Faz 12.3'te etkinleşecek).");
            }, YAZIYOR_GECIKME);
        } catch (e) {
            hataLog(e);
        }
    }

    // ---------------------------------------------------------------
    // textarea otomatik buyume (maks 120px)
    // ---------------------------------------------------------------
    function textareaBoyutla() {
        if (!textareaEl) { return; }
        try {
            textareaEl.style.height = "auto";
            var h = Math.min(textareaEl.scrollHeight, TEXTAREA_MAKS);
            textareaEl.style.height = h + "px";
            textareaEl.style.overflowY =
                (textareaEl.scrollHeight > TEXTAREA_MAKS) ? "auto" : "hidden";
        } catch (e) {
            hataLog(e);
        }
    }

    // ---------------------------------------------------------------
    // Ac / kapat / toggle
    // ---------------------------------------------------------------
    function ac() {
        try {
            if (!panelEl || !balonEl) { return; }
            panelEl.hidden = false;
            balonEl.hidden = true;
            panelAcik = true;
            okunmamis = 0;
            rozetGuncelle();
            telemetriDurumUygula();
            window.setTimeout(function () {
                try { if (textareaEl) { textareaEl.focus(); } } catch (e) { /* yoksay */ }
            }, 0);
            dibeKay();
        } catch (e) {
            hataLog(e);
        }
    }

    function kapat() {
        try {
            if (!panelEl || !balonEl) { return; }
            panelEl.hidden = true;
            balonEl.hidden = false;
            panelAcik = false;
        } catch (e) {
            hataLog(e);
        }
    }

    function toggle() {
        if (panelAcik) { kapat(); } else { ac(); }
    }

    // ---------------------------------------------------------------
    // Telemetri paneliyle cakismayi onle
    // ---------------------------------------------------------------
    function telemetriDurumUygula() {
        if (!panelEl) { return; }
        panelEl.classList.toggle("yeda-asistan-panel--telemetri-acik", telemetriAcik);
    }

    function telemetriToggleDinle(olay) {
        try {
            telemetriAcik = !!(olay && olay.detail && olay.detail.acik);
            telemetriDurumUygula();
        } catch (e) {
            hataLog(e);
        }
    }

    // ---------------------------------------------------------------
    // DOM kurulumu
    // ---------------------------------------------------------------
    function balonuKur(hedef) {
        balonEl = document.createElement("button");
        balonEl.type = "button";
        balonEl.className = "yeda-balon";
        balonEl.setAttribute("role", "button");
        balonEl.setAttribute("aria-label", "YEDA asistanını aç");
        balonEl.innerHTML =
            "<svg viewBox=\"0 0 24 24\" aria-hidden=\"true\">" +
            "<path d=\"M21 11.5a8.38 8.38 0 0 1-8.5 8.5 8.5 8.5 0 0 1-3.8-.9L3 21l1.9-5.7A8.38 8.38 0 0 1 4 11.5 8.5 8.5 0 0 1 12.5 3 8.38 8.38 0 0 1 21 11.5z\"></path>" +
            "</svg>";

        balonRozetEl = document.createElement("span");
        balonRozetEl.className = "yeda-balon-rozet";
        balonRozetEl.hidden = true;
        balonRozetEl.textContent = "0";
        balonEl.appendChild(balonRozetEl);

        balonEl.addEventListener("pointerdown", pointerBasladi);
        balonEl.addEventListener("pointermove", pointerHareket);
        balonEl.addEventListener("pointerup", pointerBitti);
        balonEl.addEventListener("pointercancel", pointerBitti);

        // Pointer etkilesiminden sonra tarayicinin urettigi sentetik click'i
        // yut; ama klavye (Enter/Space) click'ine izin ver.
        balonEl.addEventListener("click", function (olay) {
            if (Date.now() - sonPointerZamani < 500) {
                olay.preventDefault();
                return;
            }
            ac();
        });

        hedef.appendChild(balonEl);
    }

    function ciplerKur() {
        var kutu = document.createElement("div");
        kutu.className = "yeda-asistan-cipler";
        for (var i = 0; i < HIZLI_KOMUTLAR.length; i++) {
            (function (metin) {
                var cip = document.createElement("button");
                cip.type = "button";
                cip.className = "yeda-cip";
                cip.textContent = metin;
                cip.addEventListener("click", function () {
                    try {
                        if (!textareaEl) { return; }
                        textareaEl.value = metin;
                        textareaEl.focus();
                        textareaBoyutla();
                    } catch (e) {
                        hataLog(e);
                    }
                });
                kutu.appendChild(cip);
            }(HIZLI_KOMUTLAR[i]));
        }
        return kutu;
    }

    function paneliKur(hedef) {
        panelEl = document.createElement("div");
        panelEl.className = "yeda-asistan-panel";
        panelEl.setAttribute("role", "dialog");
        panelEl.setAttribute("aria-label", "YEDA asistan sohbeti");
        panelEl.hidden = true;

        // --- Baslik cubugu ---
        var baslik = document.createElement("div");
        baslik.className = "yeda-asistan-baslik";

        var ad = document.createElement("span");
        ad.className = "yeda-asistan-ad";
        ad.textContent = "YEDA";
        baslik.appendChild(ad);

        rolRozetEl = document.createElement("span");
        rolRozetEl.className = "yeda-asistan-rol-rozet";
        var rol = kokEl ? (kokEl.getAttribute("data-rol") || "") : "";
        if (rol) {
            rolRozetEl.textContent = rol;
        } else {
            rolRozetEl.hidden = true;
        }
        baslik.appendChild(rolRozetEl);

        var esnek = document.createElement("span");
        esnek.className = "yeda-asistan-baslik-esnek";
        baslik.appendChild(esnek);

        var temizleBtn = ikonBtn(
            "yeda-asistan-temizle", "Sohbeti temizle",
            "<polyline points=\"3 6 5 6 21 6\"></polyline>" +
            "<path d=\"M8 6V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2\"></path>" +
            "<path d=\"M19 6l-1 14a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2L5 6\"></path>"
        );
        temizleBtn.addEventListener("click", temizle);
        baslik.appendChild(temizleBtn);

        var kucultBtn = ikonBtn(
            "yeda-asistan-kucult", "Küçült",
            "<line x1=\"5\" y1=\"12\" x2=\"19\" y2=\"12\"></line>"
        );
        kucultBtn.addEventListener("click", kapat);
        baslik.appendChild(kucultBtn);

        panelEl.appendChild(baslik);

        // --- Hizli komut cipleri ---
        panelEl.appendChild(ciplerKur());

        // --- Mesaj alani ---
        mesajlarEl = document.createElement("div");
        mesajlarEl.className = "yeda-asistan-mesajlar";
        mesajlarEl.addEventListener("scroll", kaydirmaOlayi);

        yeniMesajOkEl = document.createElement("button");
        yeniMesajOkEl.type = "button";
        yeniMesajOkEl.className = "yeda-asistan-yeni-mesaj";
        yeniMesajOkEl.textContent = "Yeni mesaj ↓";
        yeniMesajOkEl.hidden = true;
        yeniMesajOkEl.addEventListener("click", dibeKay);
        mesajlarEl.appendChild(yeniMesajOkEl);

        panelEl.appendChild(mesajlarEl);

        // --- Yaziyor gostergesi ---
        yaziyorEl = document.createElement("div");
        yaziyorEl.className = "yeda-asistan-yaziyor";
        yaziyorEl.textContent = "YEDA yazıyor…";
        yaziyorEl.hidden = true;
        panelEl.appendChild(yaziyorEl);

        // --- Girdi alani ---
        var girdi = document.createElement("div");
        girdi.className = "yeda-asistan-girdi";

        textareaEl = document.createElement("textarea");
        textareaEl.className = "yeda-asistan-textarea";
        textareaEl.rows = 1;
        textareaEl.setAttribute("placeholder", "Bir şey sor…");
        textareaEl.setAttribute("aria-label", "Asistana mesaj");
        textareaEl.addEventListener("input", textareaBoyutla);
        textareaEl.addEventListener("keydown", function (olay) {
            if (olay.key === "Enter" && !olay.shiftKey) {
                olay.preventDefault();
                gonder();
            }
        });
        girdi.appendChild(textareaEl);

        gonderBtnEl = document.createElement("button");
        gonderBtnEl.type = "button";
        gonderBtnEl.className = "yeda-asistan-gonder";
        gonderBtnEl.setAttribute("aria-label", "Gönder");
        gonderBtnEl.title = "Gönder";
        gonderBtnEl.innerHTML =
            "<svg viewBox=\"0 0 24 24\" aria-hidden=\"true\">" +
            "<line x1=\"22\" y1=\"2\" x2=\"11\" y2=\"13\"></line>" +
            "<polygon points=\"22 2 15 22 11 13 2 9 22 2\"></polygon>" +
            "</svg>";
        gonderBtnEl.addEventListener("click", gonder);
        girdi.appendChild(gonderBtnEl);

        panelEl.appendChild(girdi);

        hedef.appendChild(panelEl);
    }

    // ---------------------------------------------------------------
    // Baslatma
    // ---------------------------------------------------------------
    function init() {
        try {
            kokEl = document.getElementById("yeda-root");
            if (!kokEl) { return; }

            balonKapEl = document.getElementById("yeda-balon") || kokEl;
            panelKapEl = document.getElementById("yeda-sohbet-panel") || kokEl;

            balonuKur(balonKapEl);
            paneliKur(panelKapEl);

            // Sayfa yenilenmeden once birikmis sohbet gecmisini DOM'a ciz.
            gecmisiRenderEt();

            // Ilk konum: kayitliysa oradan, degilse sag-alt.
            var kayitli = konumYukle();
            if (kayitli) {
                konumUygula(kayitli.x, kayitli.y);
            } else {
                konumUygula(
                    window.innerWidth - BALON_BOYUT - KENAR_BOSLUK,
                    window.innerHeight - BALON_BOYUT - KENAR_BOSLUK
                );
            }

            window.addEventListener("resize", pencereYenidenBoyutlandi);
            document.addEventListener("yeda:telemetri-toggle", telemetriToggleDinle);

            document.addEventListener("keydown", function (olay) {
                if ((olay.key === "Escape" || olay.key === "Esc") && panelAcik) {
                    kapat();
                }
            });
        } catch (e) {
            hataLog(e);
        }
    }

    window.yedaAsistan = {
        ac: ac,
        kapat: kapat,
        toggle: toggle,
        mesajEkle: mesajEkle,
        yaziyorGoster: yaziyorGoster,
        yaziyorGizle: yaziyorGizle,
        gonderHandler: gonderHandler,
        temizle: temizle,
        gecmis: gecmis
    };

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", init);
    } else {
        init();
    }
}());
