/* =====================================================================
   YAZA Konsol - istemci mantigi
   Bagimlilik: jQuery (ana projede zaten var).
   Global: window.YazaKonsol
   ===================================================================== */
(function (w, $) {
    "use strict";

    if (!$) {
        return;
    }

    var YazaKonsol = {
        cfg: null,
        gonderiyor: false,
        durumTimer: null,

        /* Aktif islemin istemci-tarafi durumu. Sayfa yenilenince kaybolur;
           FAZ 5'te /Yaza/Agent/Durum'dan geri yuklenecek.
           Sekil: { islemKodu, kapi: 1|2|3, oneri, iptal? } */
        aktifIslem: null,

        /* Acik test (sandbox) oturumunun istemci durumu.
           Sekil: { kod, kalan, timer, $kart, $sayac } */
        sandbox: null,

        /* Acik Kapi 3 (canli, kalici onay bekleyen) kartinin istemci durumu.
           Kart FAZ 5'te olusturulur; olusturuldugunda kapi3KartiBagla() ile
           buraya baglanir. Sekil: { kod, kalan, timer, $kart, $sayac, $uyari } */
        kapi3: null,

        /* cfg: { sorUrl, durumUrl, vazgecUrl, sandboxBaslatUrl, sandboxDurdurUrl,
                  sandboxVeriTemizleUrl } */
        init: function (cfg) {
            var self = this;
            self.cfg = cfg || {};

            self.$akis = $("#yaza-akis");
            self.$giris = $("#yaza-giris");
            self.$btn = $("#yaza-gonder");
            self.$baglanti = $("#yaza-baglanti");
            self.$sandboxRozet = $("#yaza-sandbox-rozet");
            self.$sagListe = $("#yaza-sag-liste");
            self.$aktifIslem = $("#yaza-aktif-islem");
            self.$kapilar = $("#yaza-kapilar");
            self.$sonIslemler = $("#yaza-son-islemler-liste");

            self.$btn.on("click", function () { self.mesajGonder(); });

            self.$giris.on("keydown", function (e) {
                if (e.key === "Enter" && !e.shiftKey) {
                    e.preventDefault();
                    self.mesajGonder();
                }
            });

            $(".yaza-cip").on("click", function () {
                self.$giris.val(this.getAttribute("data-command"));
                self.$giris.focus();
            });

            self.aktifIslem = null;
            self.sandbox = null;
            self.kapi3 = null;
            self._ilkDurum = false;   // ilk Durum yanitinda oturum kurtarma tetiklenir
            self._sonIstek = null;
            self.kapilariGuncelle();

            self.durumYenile();
            self.durumTimer = w.setInterval(function () { self.durumYenile(); }, 10000);
        },

        // ------------------------------------------------------------- yardimci
        token: function () {
            return $("#yaza-antiforgery input[name='__RequestVerificationToken']").val() || "";
        },

        /* cfg'de tanimliysa onu kullanir; degilse sorUrl'den ayni controller
           altindaki action'i turetir. Turetilemezse "" doner. */
        _url: function (cfgAnahtar, action) {
            if (this.cfg && this.cfg[cfgAnahtar]) {
                return this.cfg[cfgAnahtar];
            }
            var s = String((this.cfg && this.cfg.sorUrl) || "");
            var u = s.replace(/\/Sor(\?.*)?$/i, "/" + action);
            return (u && u !== s) ? u : "";
        },

        vazgecUrl: function () {
            return this._url("vazgecUrl", "Vazgec");
        },

        sandboxBaslatUrl: function () {
            return this._url("sandboxBaslatUrl", "SandboxBaslat");
        },

        sandboxDurdurUrl: function () {
            return this._url("sandboxDurdurUrl", "SandboxDurdur");
        },

        sandboxVeriTemizleUrl: function () {
            return this._url("sandboxVeriTemizleUrl", "SandboxVeriTemizle");
        },

        canliyaAlUrl: function () {
            return this._url("canliyaAlUrl", "CanliyaAl");
        },

        geriAlUrl: function () {
            return this._url("geriAlUrl", "GeriAl");
        },

        onaylaUrl: function () {
            return this._url("onaylaUrl", "Onayla");
        },

        kilitle: function (kilit) {
            this.gonderiyor = kilit;
            this.$btn.prop("disabled", kilit);
            this.$giris.prop("disabled", kilit);
            if (!kilit) {
                this.$giris.focus();
            }
        },

        akisAsagiKaydir: function () {
            var el = this.$akis.get(0);
            if (el) {
                el.scrollTop = el.scrollHeight;
            }
        },

        // ------------------------------------------------------------- sohbet
        balonEkle: function (kim, metin) {
            var sinif = (kim === "kul") ? "yaza-balon-kul" : "yaza-balon-ajan";
            var etiket = (kim === "kul") ? window.YazaMessages.YOU : "YAZA";
            var $b = $("<div>").addClass(sinif);
            $("<span>").addClass("yaza-balon-etiket").text(etiket).appendTo($b);
            $("<span>").text(metin == null ? "" : String(metin)).appendTo($b);
            this.$akis.append($b);
            this.akisAsagiKaydir();
            return $b;
        },

        dusunuyorEkle: function () {
            var $d = $("<div>").addClass("yaza-dusunuyor").attr("id", "yaza-dusunuyor");
            $d.append($("<span>"), $("<span>"), $("<span>"));
            this.$akis.append($d);
            this.akisAsagiKaydir();
            return $d;
        },

        redEkle: function (mesaj, hataKodu) {
            var $r = $("<div>").addClass("yaza-red");
            $("<div>").addClass("yaza-red-baslik").text(window.YazaMessages.REQUESTREJECTED).appendTo($r);
            $("<div>").text(mesaj == null ? "" : String(mesaj)).appendTo($r);
            if (hataKodu) {
                $("<span>").addClass("yaza-red-kod").text(window.YazaMessages.CodePrefix + hataKodu).appendTo($r);
            }
            this.$akis.append($r);
            this.akisAsagiKaydir();
        },

        mesajGonder: function () {
            var self = this;
            if (self.gonderiyor) {
                return;
            }

            var metin = $.trim(self.$giris.val() || "");
            if (!metin) {
                return;
            }

            self.balonEkle("kul", metin);
            self._sonIstek = metin;          // kapi gostergesi altinda gosterilir
            self.$giris.val("");
            self.kilitle(true);
            var $dus = self.dusunuyorEkle();

            $.ajax({
                url: self.cfg.sorUrl,
                type: "POST",
                dataType: "json",
                data: {
                    mesaj: metin,
                    __RequestVerificationToken: self.token()
                }
            }).done(function (veri) {
                $dus.remove();
                self.yanitIsle(veri);
            }).fail(function (xhr) {
                $dus.remove();
                if (xhr && xhr.status === 403) {
                    self.balonEkle("ajan",
                        window.YazaMessages.YourSessionHasEndedReloadThePageAndSign);
                } else {
                    self.balonEkle("ajan",
                        window.YazaMessages.TheServerIsUnavailableTryAgainShortly);
                }
            }).always(function () {
                self.kilitle(false);
                self.akisAsagiKaydir();
            });
        },

        yanitIsle: function (veri) {
            if (!veri || !veri.tip) {
                this.balonEkle("ajan", window.YazaMessages.TheServerReturnedAnEmptyResponse);
                return;
            }

            switch (veri.tip) {
                case "bilgi":
                case "anlasilmadi":
                case "hata":
                    // Bos/yarim balon olusmasin diye metin garantiye alinir.
                    this.balonEkle("ajan",
                        (veri.mesaj != null && String(veri.mesaj).trim() !== "")
                            ? veri.mesaj
                            : window.YazaMessages.TheResponseContainsNoTextToDisplay);
                    break;
                case "red":
                    this.redEkle(veri.mesaj, veri.hataKodu);
                    break;
                case "oneri":
                    this.oneriKartiOlustur(veri.oneri);
                    break;
                default:
                    this.balonEkle("ajan", window.YazaMessages.UnknownResponseType + veri.tip);
            }
            this.akisAsagiKaydir();
        },

        // ------------------------------------------------------------- DIFF KARTI
        oneriKartiOlustur: function (oneri) {
            var self = this;
            if (!oneri) {
                oneri = {};
            }

            var kod = (oneri.IslemKodu != null) ? String(oneri.IslemKodu) : "";
            var $kart = $("<div>").addClass("yaza-diff");

            try {
                // 1. UST SERIT
                var $ust = $("<div>").addClass("yaza-diff-ust").appendTo($kart);
                var $ustSol = $("<div>").addClass("yaza-diff-ust-sol").appendTo($ust);
                $("<span>").addClass("yaza-diff-baslik")
                    .attr("data-cancelled-label", window.YazaMessages.Discarded)
                    .text(window.YazaMessages.PROPOSEDCHANGE).appendTo($ustSol);
                $("<span>").addClass("yaza-diff-kod")
                    .text(kod ? kod.substring(0, 8) : "").appendTo($ustSol);
                $("<span>").addClass("yaza-rozet " + (oneri.RiskRengi || "secondary"))
                    .text(oneri.RiskEtiketi || "?").appendTo($ust);

                // 2. SADE OZET
                $("<div>").addClass("yaza-diff-ozet")
                    .text(oneri.KullaniciOzeti || "").appendTo($kart);

                // 3. DIFF TABLOSU
                var $diff = $("<div>").addClass("yaza-diff-tablo").appendTo($kart);
                $("<div>").addClass("yaza-diff-etiket")
                    .text(oneri.Baslik || oneri.Anahtar || "").appendTo($diff);

                var $satir = $("<div>").addClass("yaza-diff-satir").appendTo($diff);
                $("<span>").addClass("yaza-diff-eski")
                    .text(oneri.EskiDegerGosterim != null ? oneri.EskiDegerGosterim : "")
                    .appendTo($satir);
                $("<span>").addClass("yaza-diff-ok").text("→").appendTo($satir);
                $("<span>").addClass("yaza-diff-yeni")
                    .text(oneri.YeniDegerGosterim != null ? oneri.YeniDegerGosterim : "")
                    .appendTo($satir);

                if (oneri.IzinVerilenAralik) {
                    $("<div>").addClass("yaza-diff-aralik")
                        .text(window.YazaMessages.AllowedRange + oneri.IzinVerilenAralik).appendTo($diff);
                }

                // 4. ETKI ANALIZI
                var $etki = $("<div>").addClass("yaza-diff-etki").appendTo($kart);
                $etki.append(self._etkiSutun(window.YazaMessages.AFFECTEDSCREENS, oneri.EtkilenenEkranlar, false));
                $etki.append(self._etkiSutun(window.YazaMessages.AFFECTEDSOURCEFILES, oneri.EtkilenenDosyalar, true));

                // 5. TEKNIK DETAY (varsayilan kapali)
                var $det = $("<details>").addClass("yaza-diff-teknik").appendTo($kart);
                $("<summary>").text(window.YazaMessages.TechnicalDetails).appendTo($det);
                var tek = (oneri.TeknikOzet ? oneri.TeknikOzet + "\n\n" : "") +
                    "Hedef: YazaAyar." + (oneri.Anahtar || "") + "\n" +
                    window.YazaMessages.OperationUPDATEOneRowN +
                    window.YazaMessages.ReversibleYesN +
                    window.YazaMessages.ProposalSource + (oneri.Kaynak || "yerel");
                $("<pre>").text(tek).appendTo($det);

                // 6. GUVENLIK SERIDI
                $("<div>").addClass("yaza-diff-guvenlik")
                    .text(window.YazaMessages.ThisOperationIsWithinMyPermissions +
                          window.YazaMessages.TheDatabaseStructureWillRemainIntact)
                    .appendTo($kart);

                // 7. AKSIYON BUTONLARI
                var $aks = $("<div>").addClass("yaza-diff-aksiyon").appendTo($kart);
                var $uygula = $("<button>").attr("type", "button")
                    .addClass("yaza-btn-birincil")
                    .attr("data-islem-kodu", kod)
                    .text(window.YazaMessages.ApplyInTestEnvironment).appendTo($aks);
                var $vazgec = $("<button>").attr("type", "button")
                    .addClass("yaza-btn-ikincil")
                    .attr("data-islem-kodu", kod)
                    .text(window.YazaMessages.Cancel).appendTo($aks);

                $uygula.on("click", function () {
                    self.sandboxBaslat(kod, $kart);
                });

                $vazgec.on("click", function () {
                    self.vazgec(kod, $kart);
                });
            } catch (hata) {
                // Kart yine de gorunur kalsin; asla bos/yarim kart birakma.
                if (!$kart.children().length) {
                    $("<div>").addClass("yaza-diff-ozet")
                        .text(window.YazaMessages.TheProposalWasReceivedButThePreviewCouldNot +
                              "Ozet: " + (oneri.KullaniciOzeti || "(yok)"))
                        .appendTo($kart);
                }
            }

            self.$akis.append($kart);
            w.setTimeout(function () { $kart.addClass("yaza-diff--gir"); }, 10);

            // istemci durumu: Kapi 1 aktif
            self.aktifIslem = {
                islemKodu: kod, kapi: 1, oneri: oneri, iptal: false,
                dogalDil: (oneri && oneri.DogalDilIstek) || self._sonIstek || null
            };
            self.kapilariGuncelle();
            self.akisAsagiKaydir();
            return $kart;
        },

        _etkiSutun: function (baslik, liste, monospace) {
            var $s = $("<div>").addClass("yaza-diff-etki-sutun");
            $("<div>").addClass("yaza-diff-etki-baslik").text(baslik).appendTo($s);
            var $l = $("<div>").addClass("yaza-diff-etki-liste").appendTo($s);

            var dizi = $.isArray(liste) ? liste : [];
            if (!dizi.length) {
                $("<span>").addClass("yaza-diff-etki-bos").text("—").appendTo($l);
                return $s;
            }

            $.each(dizi, function (i, m) {
                var $c = $("<span>").addClass("yaza-cip-etki");
                if (monospace) {
                    $c.addClass("mono").text("📄 " + String(m));
                } else {
                    $c.text(String(m));
                }
                $c.appendTo($l);
            });
            return $s;
        },

        kartKilitle: function ($kart, mesaj) {
            if (!$kart || !$kart.length) {
                return;
            }
            $kart.addClass("yaza-diff--kilit");
            $kart.find("button").prop("disabled", true);
            if (mesaj && !$kart.find(".yaza-diff-kilit-not").length) {
                $("<div>").addClass("yaza-diff-kilit-not").text(mesaj).appendTo($kart);
            }
        },

        // Vazgecme: mevcut endpoint'e POST atar. Endpoint yoksa / cagri patlarsa
        // SESSIZCE yutulur; kullaniciya sari/kirmizi hata gosterilmez, yalnizca
        // kart gorsel olarak "iptal edildi" durumuna gecer.
        vazgec: function (kod, $kart) {
            var self = this;
            if (!kod) {
                return;
            }
            if ($kart) {
                $kart.find("button").prop("disabled", true);
            }

            var url = self.vazgecUrl();
            var bitti = false;

            var kapat = function (notMetin) {
                if (bitti) {
                    return;
                }
                bitti = true;
                self._iptalGorseli($kart, notMetin);
            };

            if (!url) {
                // Endpoint bilinmiyor: sadece gorsel iptal.
                kapat(window.YazaMessages.TheProposalWasDiscarded);
                return;
            }

            try {
                $.ajax({
                    url: url,
                    type: "POST",
                    dataType: "json",
                    data: {
                        islemKodu: kod,
                        __RequestVerificationToken: self.token()
                    }
                }).done(function (veri) {
                    if (veri && veri.basarili) {
                        kapat(window.YazaMessages.TheProposalWasDiscarded);
                    } else {
                        // Sunucu reddetti (or. zaten islenmis): bilgi amacli, sessiz.
                        kapat((veri && veri.mesaj) || window.YazaMessages.ThisProposalIsNoLongerValid);
                    }
                    self.durumYenile();
                }).fail(function () {
                    // 404 / ag hatasi: sessizce gorsel iptal. Sohbet balonu YOK.
                    kapat(window.YazaMessages.TheProposalWasDiscarded);
                });
            } catch (e) {
                kapat(window.YazaMessages.TheProposalWasDiscarded);
            }
        },

        _iptalGorseli: function ($kart, notMetin) {
            var self = this;
            self.kartKilitle($kart, notMetin || window.YazaMessages.TheProposalWasDiscarded);
            if ($kart && $kart.length) {
                $kart.addClass("yaza-diff--iptal");
            }
            if (self.aktifIslem) {
                self.aktifIslem.iptal = true;
                self.kapilariGuncelle();
                w.setTimeout(function () {
                    self.aktifIslem = null;
                    self.kapilariGuncelle();
                }, 1200);
            }
        },

        // ================================================ KAPI 2: TEST ORTAMI
        // "Test Ortaminda Uygula" -> /Yaza/Agent/SandboxBaslat.
        // Sunucu DB'ye YAZMAZ; yalnizca calisma-zamani override acar.
        sandboxBaslat: function (kod, $kart) {
            var self = this;
            if (!kod) {
                return;
            }

            var url = self.sandboxBaslatUrl();
            if (!url) {
                self.kartKilitle($kart, window.YazaMessages.TheTestEnvironmentURLIsUnavailable);
                return;
            }

            if ($kart) {
                $kart.find("button").prop("disabled", true);
            }

            $.ajax({
                url: url,
                type: "POST",
                dataType: "json",
                data: {
                    islemKodu: kod,
                    __RequestVerificationToken: self.token()
                }
            }).done(function (veri) {
                if (!veri || !veri.basarili) {
                    // Nazik red: kart tekrar denenebilir kalsin.
                    if ($kart) {
                        $kart.find("button").prop("disabled", false);
                    }
                    self.balonEkle("ajan",
                        (veri && veri.mesaj)
                            ? veri.mesaj
                            : window.YazaMessages.TheTestEnvironmentCouldNotStartTryAgain);
                    self.durumYenile();
                    return;
                }

                self.kartKilitle($kart, window.YazaMessages.TheProposalWasAppliedInTheTestEnvironment);

                // Kapi 2 aktif
                if (self.aktifIslem && self.aktifIslem.islemKodu === kod) {
                    self.aktifIslem.kapi = 2;
                } else {
                    self.aktifIslem = { islemKodu: kod, kapi: 2, oneri: null, iptal: false };
                }
                self.kapilariGuncelle();
                self.sandboxGoster(true);

                // Once terminal akisi, sonra sandbox karti.
                self.adimlariOynat(veri.adimlar, function () {
                    self.sandboxKartiOlustur(kod, veri, $kart);
                    self.durumYenile();
                });
            }).fail(function (xhr) {
                if ($kart) {
                    $kart.find("button").prop("disabled", false);
                }
                if (xhr && xhr.status === 403) {
                    self.balonEkle("ajan",
                        window.YazaMessages.YourSessionHasEndedReloadThePageAndSign);
                } else {
                    self.balonEkle("ajan",
                        window.YazaMessages.TheTestEnvironmentCouldNotStartTryAgainShortly);
                }
            });
        },

        // Sunucudan gelen adimlari SIRAYLA, 400 ms araliklarla terminal
        // satiri gorunumunde yazar. Bittiginde bitince() cagrilir.
        adimlariOynat: function (adimlar, bitince) {
            var self = this;
            var dizi = $.isArray(adimlar) ? adimlar : [];

            if (!dizi.length) {
                if (bitince) {
                    bitince();
                }
                return;
            }

            var $blok = $("<div>").addClass("yaza-terminal");
            self.$akis.append($blok);
            self.akisAsagiKaydir();

            var i = 0;
            var sonraki = function () {
                if (i >= dizi.length) {
                    if (bitince) {
                        bitince();
                    }
                    return;
                }

                var $s = $("<div>").addClass("yaza-terminal-satir");
                $("<span>").addClass("yaza-terminal-im").text("✓").appendTo($s);
                $("<span>").text(String(dizi[i])).appendTo($s);
                $blok.append($s);
                w.setTimeout(function () { $s.addClass("yaza-terminal-satir--gir"); }, 10);
                self.akisAsagiKaydir();

                i++;
                w.setTimeout(sonraki, 400);
            };

            sonraki();
        },

        /* $diffKart: testi baslatan oneri karti. Test iptal edilince oneri
           Kapi 1'e geri dondugu icin bu kartin kilidi yeniden acilir. */
        sandboxKartiOlustur: function (kod, veri, $diffKart) {
            var self = this;
            veri = veri || {};

            // Ayni anda tek kart: onceki varsa kapat.
            self.sandboxKartiKapat();

            var $kart = $("<div>").addClass("yaza-sandbox-kart");

            try {
                var $ust = $("<div>").addClass("yaza-sandbox-ust").appendTo($kart);
                $("<span>").addClass("yaza-sandbox-baslik").text(window.YazaMessages.TESTENVIRONMENTACTIVE).appendTo($ust);
                var $sayac = $("<span>").addClass("yaza-sandbox-sayac").text("--:--").appendTo($ust);

                $("<div>").addClass("yaza-sandbox-metin")
                    .text(window.YazaMessages.TheChangeWasAppliedInTheTestEnvironment +
                          window.YazaMessages.ItHasNotBeenWrittenToTheDatabaseUse)
                    .appendTo($kart);

                if (veri.eskiDegerGosterim != null && veri.yeniDegerGosterim != null) {
                    var $ozet = $("<div>").addClass("yaza-sandbox-ozet").appendTo($kart);
                    $("<span>").text(String(veri.anahtar || "")).appendTo($ozet);
                    $("<span>").addClass("yaza-sandbox-ok").text("→").appendTo($ozet);
                    $("<span>").addClass("yaza-sandbox-yeni")
                        .text(String(veri.yeniDegerGosterim)).appendTo($ozet);
                }

                var $aks = $("<div>").addClass("yaza-sandbox-aksiyon").appendTo($kart);

                var hedef = veri.sandboxUrl || "/yaza-sandbox";
                $("<button>").attr("type", "button")
                    .addClass("yaza-btn-birincil")
                    .text(window.YazaMessages.OpenTestEnvironment)
                    .on("click", function () { w.open(hedef, "_blank"); })
                    .appendTo($aks);

                // KAPI 3: gercek veritabanina yazar (10 dk icinde geri alinabilir).
                $("<button>").attr("type", "button")
                    .addClass("yaza-btn-birincil")
                    .text(window.YazaMessages.PromoteToLive)
                    .on("click", function () { self.canliyaAl(kod, $kart); })
                    .appendTo($aks);

                $("<button>").attr("type", "button")
                    .addClass("yaza-btn-ikincil")
                    .text(window.YazaMessages.CancelTest)
                    .on("click", function () { self.sandboxDurdur(kod); })
                    .appendTo($aks);

                $("<button>").attr("type", "button")
                    .addClass("yaza-btn-ikincil yaza-btn-sonek")
                    .text(window.YazaMessages.ClearTestData)
                    .on("click", function (e) { self.sandboxVeriTemizle($(e.currentTarget)); })
                    .appendTo($aks);

                self.$akis.append($kart);
                w.setTimeout(function () { $kart.addClass("yaza-sandbox-kart--gir"); }, 10);
                self.akisAsagiKaydir();

                var kalan = parseInt(veri.kalanSaniye, 10);
                if (isNaN(kalan) || kalan < 0) {
                    kalan = 0;
                }

                self.sandbox = {
                    kod: kod,
                    kalan: kalan,
                    timer: null,
                    $kart: $kart,
                    $sayac: $sayac,
                    $diffKart: $diffKart || null
                };
                self.sayacYaz();
                self.sandbox.timer = w.setInterval(function () { self.sayacTik(); }, 1000);
            } catch (hata) {
                // Kart cizilemezse bile akis kirilmasin.
                if (!$kart.children().length) {
                    $("<div>").addClass("yaza-sandbox-metin")
                        .text(window.YazaMessages.TheTestEnvironmentIsActiveTheChangeWasNot)
                        .appendTo($kart);
                    self.$akis.append($kart);
                }
            }

            return $kart;
        },

        sayacBicim: function (saniye) {
            var s = (saniye > 0) ? saniye : 0;
            var dk = Math.floor(s / 60);
            var sn = s % 60;
            return (dk < 10 ? "0" : "") + dk + ":" + (sn < 10 ? "0" : "") + sn;
        },

        sayacYaz: function () {
            var sb = this.sandbox;
            if (!sb || !sb.$sayac || !sb.$sayac.length) {
                return;
            }
            sb.$sayac.text(this.sayacBicim(sb.kalan));
            sb.$sayac.toggleClass("yaza-sandbox-sayac--az", sb.kalan <= 60);
        },

        sayacTik: function () {
            var self = this;
            var sb = self.sandbox;
            if (!sb) {
                return;
            }

            sb.kalan = sb.kalan - 1;
            if (sb.kalan <= 0) {
                sb.kalan = 0;
                self.sayacYaz();
                self.sandboxSuresiDoldu();
                return;
            }
            self.sayacYaz();
        },

        // Sayac sifirlandi ya da sunucu "aktif degil" dedi: karti kapat,
        // kapilari sifirla, akisa bilgi mesaji birak.
        sandboxSuresiDoldu: function () {
            var self = this;
            if (!self.sandbox) {
                return;
            }

            var kod = self.sandbox.kod;

            self.sandboxKartiKapat();
            self.sandboxGoster(false);
            self.aktifIslem = null;
            self.kapilariGuncelle();
            self.balonEkle("ajan",
                window.YazaMessages.TheTestSessionExpiredAndThePreviousSettingWas);

            // Sunucudaki override zaman asimiyla zaten dustu; islem satirini da
            // 'Onerildi'ye geri cek. Sessizdir: hata kullaniciya gosterilmez.
            self.sunucuyaDurdurBildir(kod);
            self.durumYenile();
        },

        // Fire-and-forget: yanit beklenmez, hata yutulur.
        sunucuyaDurdurBildir: function (kod) {
            var self = this;
            var url = self.sandboxDurdurUrl();
            if (!kod || !url) {
                return;
            }

            try {
                $.ajax({
                    url: url,
                    type: "POST",
                    dataType: "json",
                    data: {
                        islemKodu: kod,
                        __RequestVerificationToken: self.token()
                    }
                });
            } catch (e) {
                // yutulur
            }
        },

        // Kilitlenmis bir oneri kartini yeniden kullanilabilir hale getirir.
        kartKilidiAc: function ($kart) {
            if (!$kart || !$kart.length) {
                return;
            }
            $kart.removeClass("yaza-diff--kilit");
            $kart.find(".yaza-diff-kilit-not").remove();
            $kart.find("button").prop("disabled", false);
        },

        sandboxKartiKapat: function () {
            var sb = this.sandbox;
            this.sandbox = null;

            if (!sb) {
                return;
            }
            if (sb.timer) {
                w.clearInterval(sb.timer);
            }
            if (sb.$kart && sb.$kart.length) {
                sb.$kart.remove();
            }
        },

        sandboxDurdur: function (kod) {
            var self = this;
            if (!kod) {
                return;
            }

            var url = self.sandboxDurdurUrl();

            var kapat = function (mesaj) {
                var $diff = self.sandbox ? self.sandbox.$diffKart : null;

                self.sandboxKartiKapat();
                self.sandboxGoster(false);

                // Iptal edilen test Kapi 1'e (Onerildi) geri doner: oneri karti
                // yeniden kullanilabilir olur.
                if (self.aktifIslem && self.aktifIslem.islemKodu === kod) {
                    self.aktifIslem.kapi = 1;
                }
                self.kapilariGuncelle();
                self.kartKilidiAc($diff);

                self.balonEkle("ajan", mesaj);
                self.durumYenile();
            };

            if (!url) {
                kapat(window.YazaMessages.TheTestSessionClosedAndThePreviousSettingWas);
                return;
            }

            if (self.sandbox && self.sandbox.$kart) {
                self.sandbox.$kart.find("button").prop("disabled", true);
            }

            $.ajax({
                url: url,
                type: "POST",
                dataType: "json",
                data: {
                    islemKodu: kod,
                    __RequestVerificationToken: self.token()
                }
            }).done(function (veri) {
                if (veri && veri.basarili) {
                    kapat(window.YazaMessages.TheTestSessionEndedAndThePreviousSettingWas +
                          window.YazaMessages.NoDatabaseChangesWereMade);
                } else {
                    kapat((veri && veri.mesaj) || window.YazaMessages.ThisTestSessionIsNoLongerValid);
                }
            }).fail(function () {
                // Ag hatasi: sunucu tarafi zaman asimiyla kendiliginden kapanacak.
                kapat(window.YazaMessages.TheTestSessionClosedAndThePreviousSettingWas);
            });
        },

        // "Test Verilerini Temizle" -> /Yaza/Agent/SandboxVeriTemizle.
        // Yalnizca test amacli "Bekliyor" durumundaki ders secimlerini siler.
        sandboxVeriTemizle: function ($btn) {
            var self = this;
            var url = self.sandboxVeriTemizleUrl();

            if (!url) {
                self.balonEkle("ajan", window.YazaMessages.TheTestDataCleanupURLIsUnavailable);
                return;
            }

            if ($btn && $btn.length) {
                $btn.prop("disabled", true);
            }

            $.ajax({
                url: url,
                type: "POST",
                dataType: "json",
                data: {
                    __RequestVerificationToken: self.token()
                }
            }).done(function (veri) {
                if (veri && veri.basarili) {
                    self.balonEkle("ajan",
                        (veri.mesaj != null && String(veri.mesaj).trim() !== "")
                            ? veri.mesaj
                            : window.YazaMessages.TestRecordsCleared);
                } else {
                    self.balonEkle("ajan",
                        (veri && veri.mesaj) || window.YazaMessages.TestDataCouldNotBeCleared);
                }
            }).fail(function () {
                self.balonEkle("ajan", window.YazaMessages.TestDataCouldNotBeClearedTryAgain);
            }).always(function () {
                if ($btn && $btn.length) {
                    $btn.prop("disabled", false);
                }
            });
        },

        // Sunucu gercegi ile istemci sayacini esitler. Sandbox uygulama
        // seviyesinde oldugu icin baska bir pencerede kapanmis olabilir.
        sandboxEsitle: function (ozet) {
            var self = this;
            var aktif = !!(ozet && ozet.aktif);

            if (!self.sandbox) {
                return;
            }

            if (!aktif) {
                self.sandboxSuresiDoldu();
                return;
            }

            var kalan = parseInt(ozet.kalanSaniye, 10);
            if (!isNaN(kalan) && kalan >= 0) {
                self.sandbox.kalan = kalan;
                self.sayacYaz();
            }
        },

        // ================================================ KAPI 3: CANLIYA ALMA
        // "Canliya Al" -> /Yaza/Agent/CanliyaAl. Sunucu GERCEK veritabanina yazar
        // (transaction); basariliysa 10 dk'lik otomatik geri alma penceresi acilir.
        canliyaAl: function (kod, $sandboxKart) {
            var self = this;
            if (!kod) {
                return;
            }

            var url = self.canliyaAlUrl();
            if (!url) {
                self.balonEkle("ajan", window.YazaMessages.TheLivePromotionURLIsUnavailable);
                return;
            }

            if ($sandboxKart) {
                $sandboxKart.find("button").prop("disabled", true);
            }

            $.ajax({
                url: url,
                type: "POST",
                dataType: "json",
                data: {
                    islemKodu: kod,
                    __RequestVerificationToken: self.token()
                }
            }).done(function (veri) {
                if (!veri || !veri.basarili) {
                    // Nazik red: sandbox karti tekrar denenebilir kalsin.
                    if ($sandboxKart) {
                        $sandboxKart.find("button").prop("disabled", false);
                    }
                    self.hataKarti(window.YazaMessages.CouldNotPromoteToLive,
                        (veri && veri.mesaj)
                            ? veri.mesaj
                            : window.YazaMessages.TheChangeCouldNotBePromotedToLive +
                              window.YazaMessages.TheDatabaseIsUnchangedResolveTheIssueAndTry);
                    self.kapilariGuncelle();
                    self.durumYenile();
                    return;
                }

                // Test bitti: artik RAM override'i degil gercek deger gecerli.
                self.sandboxKartiKapat();
                self.sandboxGoster(false);

                if (self.aktifIslem && self.aktifIslem.islemKodu === kod) {
                    self.aktifIslem.kapi = 3;
                    self.aktifIslem.otoGeriAlindi = false;
                } else {
                    self.aktifIslem = { islemKodu: kod, kapi: 3, oneri: null, iptal: false };
                }
                self.kapilariGuncelle();

                // Once terminal akisi, sonra Kapi 3 karti.
                self.adimlariOynat(veri.adimlar, function () {
                    self.kapi3KartiOlustur(kod, veri);
                    self.durumYenile();
                });
            }).fail(function (xhr) {
                if ($sandboxKart) {
                    $sandboxKart.find("button").prop("disabled", false);
                }
                if (xhr && xhr.status === 403) {
                    self.hataKarti(window.YazaMessages.SessionEnded,
                        window.YazaMessages.YourSessionHasEndedReloadThePageAndSign);
                } else {
                    self.hataKarti(window.YazaMessages.CouldNotPromoteToLive,
                        window.YazaMessages.TheServerIsUnavailableTheChangeWasNotApplied +
                        window.YazaMessages.TryAgainShortly);
                }
                self.kapilariGuncelle();
            });
        },

        // Kirmizi hata karti (sohbet akisinda). .yaza-red gorsel dilini kullanir.
        hataKarti: function (baslik, mesaj) {
            var self = this;
            var $k = $("<div>").addClass("yaza-red yaza-hata-karti");
            $("<div>").addClass("yaza-red-baslik")
                .text(baslik ? String(baslik).toUpperCase() : window.YazaMessages.ERROR).appendTo($k);
            $("<div>").text(mesaj == null ? "" : String(mesaj)).appendTo($k);
            self.$akis.append($k);
            self.akisAsagiKaydir();
            return $k;
        },

        // D2 - EN KRITIK HATA: otomatik/elle geri alma sunucuda tamamlanamadi.
        // Kullaniciya manuel cikis yolunu (SQL) VER.
        kapi3GeriAlmaHatasi: function (kod, mesaj) {
            var self = this;
            var k = self.kapi3;
            var anahtar = (k && k.anahtar) ||
                (self.aktifIslem && self.aktifIslem.oneri && self.aktifIslem.oneri.Anahtar) || "";
            var eskiDeger = (k && k.eskiDeger != null) ? k.eskiDeger :
                ((self.aktifIslem && self.aktifIslem.oneri && self.aktifIslem.oneri.EskiDeger) || "");

            var $k = $("<div>").addClass("yaza-red yaza-hata-karti yaza-hata-karti--kritik");
            $("<div>").addClass("yaza-red-baslik").text(window.YazaMessages.ROLLBACKINCOMPLETE).appendTo($k);
            $("<div>").text(
                (mesaj ? mesaj + " " : "") +
                window.YazaMessages.TheChangeMayStillBeACTIVEInTheDatabase +
                window.YazaMessages.ContactTheSystemAdministratorForManualRollback +
                window.YazaMessages.PassTheCommandBelowToAnAuthorizedPerson).appendTo($k);

            self.sqlKutusu(
                "UPDATE YazaAyar SET Deger='" + String(eskiDeger).replace(/'/g, "''") +
                "' WHERE Anahtar='" + String(anahtar).replace(/'/g, "''") + "';"
            ).appendTo($k);

            self.$akis.append($k);
            self.akisAsagiKaydir();
            return $k;
        },

        // Monospace SQL kutusu + (destekleniyorsa) Kopyala butonu.
        sqlKutusu: function (sql) {
            var self = this;
            var $kap = $("<div>").addClass("yaza-kapi3-sql-kap");
            $("<pre>").addClass("yaza-kapi3-sql").text(String(sql)).appendTo($kap);

            var pano = w.navigator && w.navigator.clipboard &&
                typeof w.navigator.clipboard.writeText === "function";
            if (pano) {
                var $btn = $("<button>").attr("type", "button")
                    .addClass("yaza-btn-ikincil yaza-kapi3-kopyala")
                    .text(window.YazaMessages.Copy)
                    .on("click", function () {
                        try {
                            w.navigator.clipboard.writeText(String(sql)).then(function () {
                                $btn.text(window.YazaMessages.Copied);
                                w.setTimeout(function () { $btn.text(window.YazaMessages.Copy); }, 1500);
                            }, function () { /* sessiz */ });
                        } catch (e) { /* sessiz */ }
                    });
                $btn.appendTo($kap);
            }
            return $kap;
        },

        // --- Kapi 3 karti: A4/A5 yardimcilari (kapi3KartiOlustur icinden cagrilir) ---
        _kapi3Anahtar: function (veri) {
            if (veri && veri.anahtar) {
                return String(veri.anahtar);
            }
            if (this.aktifIslem && this.aktifIslem.oneri && this.aktifIslem.oneri.Anahtar) {
                return String(this.aktifIslem.oneri.Anahtar);
            }
            return "";
        },

        _kapi3YeniDeger: function (veri) {
            if (veri && veri.yeniDeger != null) {
                return String(veri.yeniDeger);
            }
            if (this.aktifIslem && this.aktifIslem.oneri &&
                this.aktifIslem.oneri.YeniDeger != null) {
                return String(this.aktifIslem.oneri.YeniDeger);
            }
            return "";
        },

        _kapi3YonergeEkle: function ($kart) {
            var $y = $("<div>").addClass("yaza-kapi3-yonerge").appendTo($kart);
            var $ol = $("<ol>").appendTo($y);
            $("<li>").text(window.YazaMessages.KeepThisTabOpen).appendTo($ol);
            $("<li>").text(window.YazaMessages.OpenTheSystemInANewTabAndCheck)
                .appendTo($ol);
            $("<li>").text(window.YazaMessages.ConfirmBelowIfTheChangeWorksAsExpectedOtherwise)
                .appendTo($ol);

            $("<button>").attr("type", "button")
                .addClass("yaza-btn-ikincil yaza-kapi3-sistem-ac")
                .text(window.YazaMessages.OpenSystemInANewTab)
                .on("click", function () { w.open("/OgrenciDers/Sec", "_blank"); })
                .appendTo($y);
        },

        _kapi3TeknikEkle: function ($kart, anahtar, yeniDeger) {
            var self = this;
            var $det = $("<details>").addClass("yaza-kapi3-teknik").appendTo($kart);
            $("<summary>").text(window.YazaMessages.DatabaseVerification).appendTo($det);

            var sql = "SELECT Deger FROM YazaAyar WHERE Anahtar = '" +
                String(anahtar || "").replace(/'/g, "''") + "';\n" +
                window.YazaMessages.ExpectedResult + String(yeniDeger == null ? "" : yeniDeger);

            self.sqlKutusu(sql).appendTo($det);
        },

        // Canliya alinan degisiklik icin onay/geri-al karti. Geri sayim
        // kapi3KartiBagla() uzerinden yurutulur.
        kapi3KartiOlustur: function (kod, veri) {
            var self = this;
            veri = veri || {};

            var $kart = $("<div>").addClass("yaza-kapi3-kart");

            try {
                var $ust = $("<div>").addClass("yaza-kapi3-ust").appendTo($kart);
                $("<span>").addClass("yaza-kapi3-baslik")
                    .text(window.YazaMessages.LIVEAWAITINGCONFIRMATION).appendTo($ust);
                var $sayac = $("<span>").addClass("yaza-kapi3-sayac")
                    .text(window.YazaMessages.AutomaticRollback).appendTo($ust);

                $("<div>").addClass("yaza-kapi3-metin")
                    .text(window.YazaMessages.TheChangeWasWrittenToTheLiveDatabaseAnd +
                          window.YazaMessages.ConfirmToKeepItPermanently +
                          window.YazaMessages.WhenTheTimerExpiresThePreviousValueIsRestored)
                    .appendTo($kart);

                if (veri.eskiDegerGosterim != null && veri.yeniDegerGosterim != null) {
                    var $ozet = $("<div>").addClass("yaza-kapi3-ozet").appendTo($kart);
                    $("<span>").addClass("yaza-kapi3-eski")
                        .text(String(veri.eskiDegerGosterim)).appendTo($ozet);
                    $("<span>").addClass("yaza-kapi3-ok").text("→").appendTo($ozet);
                    $("<span>").addClass("yaza-kapi3-yeni")
                        .text(String(veri.yeniDegerGosterim)).appendTo($ozet);
                }

                var $uyari = $("<div>").addClass("yaza-kapi3-uyari").appendTo($kart);

                var anahtar = self._kapi3Anahtar(veri);
                var yeniHam = self._kapi3YeniDeger(veri);

                // A4: DOGRULAMA YONERGESI + "Yeni Sekmede Sistemi Ac"
                self._kapi3YonergeEkle($kart);
                // A5: TEKNIK DOGRULAMA (katlanabilir, SQL kutusu + kopyala)
                self._kapi3TeknikEkle($kart, anahtar, yeniHam);

                var $aks = $("<div>").addClass("yaza-kapi3-aksiyon").appendTo($kart);
                $("<button>").attr("type", "button")
                    .addClass("yaza-btn-birincil")
                    .text(window.YazaMessages.ConfirmPermanently)
                    .on("click", function () { self.kapi3Onayla(kod); })
                    .appendTo($aks);
                $("<button>").attr("type", "button")
                    .addClass("yaza-btn-ikincil")
                    .text(window.YazaMessages.RollBack)
                    .on("click", function () { self.kapi3GeriAl(kod); })
                    .appendTo($aks);

                self.$akis.append($kart);
                w.setTimeout(function () { $kart.addClass("yaza-kapi3-kart--gir"); }, 10);
                self.akisAsagiKaydir();

                self.kapi3KartiBagla(kod, $kart, $sayac, $uyari,
                    parseInt(veri.otomatikGeriAlmaSaniye, 10));

                // D2 (geri alma hatasi) icin gerekli ham degerleri sakla.
                if (self.kapi3) {
                    self.kapi3.anahtar = anahtar;
                    self.kapi3.eskiDeger = (veri.eskiDeger != null) ? veri.eskiDeger : null;
                }
            } catch (hata) {
                if (!$kart.children().length) {
                    $("<div>").addClass("yaza-kapi3-metin")
                        .text(window.YazaMessages.TheChangeIsNowLive +
                              window.YazaMessages.UseTheSidePanelToConfirmOrRollIt)
                        .appendTo($kart);
                    self.$akis.append($kart);
                }
            }

            return $kart;
        },

        // Kapi 3 kartinin butonlarindan ortak kapanis: timer birak, karti sil,
        // kapi gostergesini guncelle, akisa mesaj, durum yenile.
        _kapi3Kapat: function (kod, mesaj, tumuTamam) {
            var self = this;
            var k = self.kapi3;

            self.kapi3Birak();
            if (k && k.$kart && k.$kart.length) {
                k.$kart.remove();
            }

            if (self.aktifIslem && self.aktifIslem.islemKodu === kod) {
                if (tumuTamam) {
                    self.aktifIslem.kapi = 4;          // 3 kapi da tamam
                    self.aktifIslem.otoGeriAlindi = false;
                } else {
                    self.aktifIslem.otoGeriAlindi = true; // ucuncu kapi ✕
                }
            }
            self.kapilariGuncelle();
            self.balonEkle("ajan", mesaj);

            w.setTimeout(function () {
                if (self.aktifIslem && self.aktifIslem.islemKodu === kod) {
                    self.aktifIslem = null;
                    self.kapilariGuncelle();
                }
            }, 4000);

            self.durumYenile();
        },

        kapi3Onayla: function (kod) {
            var self = this;
            if (!kod) {
                return;
            }

            var k = self.kapi3;
            if (k && k.$kart) {
                k.$kart.find("button").prop("disabled", true);
            }

            var url = self.onaylaUrl();
            if (!url) {
                self._kapi3Kapat(kod, window.YazaMessages.TheChangeWasConfirmedPermanently, true);
                return;
            }

            $.ajax({
                url: url,
                type: "POST",
                dataType: "json",
                data: {
                    islemKodu: kod,
                    __RequestVerificationToken: self.token()
                }
            }).done(function (veri) {
                if (veri && veri.basarili) {
                    self._kapi3Kapat(kod,
                        (veri.mesaj) || window.YazaMessages.TheChangeWasConfirmedPermanently, true);
                } else {
                    if (k && k.$kart) {
                        k.$kart.find("button").prop("disabled", false);
                    }
                    self.balonEkle("ajan",
                        (veri && veri.mesaj) || window.YazaMessages.ConfirmationCouldNotBeCompleted);
                    self.durumYenile();
                }
            }).fail(function () {
                if (k && k.$kart) {
                    k.$kart.find("button").prop("disabled", false);
                }
                self.balonEkle("ajan", window.YazaMessages.ConfirmationCouldNotBeCompletedTryAgain);
            });
        },

        kapi3GeriAl: function (kod) {
            var self = this;
            if (!kod) {
                return;
            }

            var k = self.kapi3;
            if (k && k.$kart) {
                k.$kart.find("button").prop("disabled", true);
            }

            var url = self.geriAlUrl();
            if (!url) {
                self._kapi3Kapat(kod,
                    window.YazaMessages.TheChangeWasRolledBackAndThePreviousValue, false);
                return;
            }

            $.ajax({
                url: url,
                type: "POST",
                dataType: "json",
                data: {
                    islemKodu: kod,
                    __RequestVerificationToken: self.token()
                }
            }).done(function (veri) {
                if (veri && veri.basarili) {
                    self._kapi3Kapat(kod,
                        (veri.mesaj) ||
                        window.YazaMessages.TheChangeWasRolledBackAndThePreviousValue, false);
                } else {
                    if (k && k.$kart) {
                        k.$kart.find("button").prop("disabled", false);
                    }
                    self.kapi3GeriAlmaHatasi(kod, (veri && veri.mesaj) || null);
                    self.durumYenile();
                }
            }).fail(function () {
                if (k && k.$kart) {
                    k.$kart.find("button").prop("disabled", false);
                }
                self.kapi3GeriAlmaHatasi(kod, null);
            });
        },

        // ============================================ KAPI 3: OTOMATIK GERI ALMA
        // FAZ 5'te olusturulan "Canliya Al" kartini otomatik geri alma geri
        // sayimina baglar. $sayac ve $uyari kart icindeki hazir dugumlerdir.
        // kalanSaniye sunucudan (otomatikGeriAlmaSaniye) gelir.
        kapi3KartiBagla: function (kod, $kart, $sayac, $uyari, kalanSaniye) {
            var self = this;
            if (!kod || !$kart || !$kart.length) {
                return;
            }

            self.kapi3Birak();

            var kalan = parseInt(kalanSaniye, 10);
            if (isNaN(kalan) || kalan < 0) {
                kalan = 0;
            }

            self.kapi3 = {
                kod: kod,
                kalan: kalan,
                timer: null,
                $kart: $kart,
                $sayac: ($sayac && $sayac.length) ? $sayac : null,
                $uyari: ($uyari && $uyari.length) ? $uyari : null
            };

            if (self.aktifIslem && self.aktifIslem.islemKodu === kod) {
                self.aktifIslem.kapi = 3;
                self.aktifIslem.otoGeriAlindi = false;
            } else {
                self.aktifIslem = { islemKodu: kod, kapi: 3, oneri: null, iptal: false };
            }
            self.kapilariGuncelle();

            self.kapi3SayacYaz();
            self.kapi3.timer = w.setInterval(function () { self.kapi3SayacTik(); }, 1000);
        },

        // Timer'i durdurur, kart referansini birakir. Karti DOM'dan SILMEZ.
        kapi3Birak: function () {
            var k = this.kapi3;
            this.kapi3 = null;
            if (k && k.timer) {
                w.clearInterval(k.timer);
            }
        },

        kapi3SayacYaz: function () {
            var k = this.kapi3;
            if (!k) {
                return;
            }

            var az = k.kalan <= 60;

            if (k.$sayac && k.$sayac.length) {
                k.$sayac.text(window.YazaMessages.AutomaticRollback2 + this.sayacBicim(k.kalan));
                k.$sayac.toggleClass("yaza-kapi3-sayac--az", az);
                k.$sayac.toggleClass("yaza-kapi3-sayac--nabiz", az);
            }

            if (k.$uyari && k.$uyari.length) {
                k.$uyari
                    .text(window.YazaMessages.TheChangeRollsBackAutomaticallyIfYouDoNot)
                    .toggleClass("yaza-kapi3-uyari--gorunur", az);
            }
        },

        kapi3SayacTik: function () {
            var self = this;
            var k = self.kapi3;
            if (!k) {
                return;
            }

            k.kalan = k.kalan - 1;
            if (k.kalan <= 0) {
                k.kalan = 0;
                self.kapi3SayacYaz();
                self.kapi3SuresiDoldu();
                return;
            }
            self.kapi3SayacYaz();
        },

        // Sure doldu (istemci sayaci ya da sunucu "artik aktif canli islem yok"
        // dedi): karti kapat, akisa bilgi mesaji birak, ucuncu kapi gostergesini
        // kirmizi ✕ yap.
        kapi3SuresiDoldu: function () {
            var self = this;
            var k = self.kapi3;
            if (!k) {
                return;
            }

            self.kapi3Birak();

            if (k.$kart && k.$kart.length) {
                k.$kart.addClass("yaza-kapi3-kart--kapali");
                k.$kart.find("button").prop("disabled", true);
                k.$kart.remove();
            }

            if (self.aktifIslem && self.aktifIslem.islemKodu === k.kod) {
                self.aktifIslem.otoGeriAlindi = true;
                self.kapilariGuncelle();
                w.setTimeout(function () {
                    if (self.aktifIslem && self.aktifIslem.islemKodu === k.kod) {
                        self.aktifIslem = null;
                        self.kapilariGuncelle();
                    }
                }, 4000);
            }

            self.balonEkle("ajan",
                window.YazaMessages.TheConfirmationPeriodExpiredTheSystemAutomatically +
                window.YazaMessages.RolledBackTheChangeAndRestoredThePreviousValue);
        },

        // durumYenile() yanitindaki otomatikGeriAlma ozeti ile istemci sayacini
        // esitler. Sunucu 30 sn'de bir (ve her Durum cagrisinda) suresi dolmus
        // islemleri kendiliginden geri aldigi icin, kart aciksa ama sunucuda
        // eslesen aktif canli islem yoksa kart kapatilir.
        otomatikGeriAlmaEsitle: function (ozet) {
            var self = this;
            var k = self.kapi3;
            if (!k) {
                return;
            }

            var islemler = (ozet && $.isArray(ozet.islemler)) ? ozet.islemler : [];
            var eslesen = null;
            $.each(islemler, function (i, it) {
                if (it && String(it.islemKodu) === String(k.kod)) {
                    eslesen = it;
                    return false;
                }
            });

            if (!eslesen) {
                // Sunucuda artik geri alma penceresi acik degil: onaylanmis,
                // elle geri alinmis ya da sure asimindan otomatik geri alinmis.
                self.kapi3SuresiDoldu();
                return;
            }

            var kalan = parseInt(eslesen.kalanSaniye, 10);
            if (!isNaN(kalan) && kalan >= 0) {
                k.kalan = kalan;
                self.kapi3SayacYaz();
            }
        },

        // ---------------------------------------------- 3 KAPILI ILERLEME
        kapilariGuncelle: function () {
            var self = this;
            if (!self.$kapilar || !self.$kapilar.length) {
                return;
            }

            var aktif = self.aktifIslem;
            var kapi = aktif ? (aktif.kapi || 1) : 0;
            var iptal = !!(aktif && aktif.iptal);
            var otoGeriAlindi = !!(aktif && aktif.otoGeriAlindi);

            var adimlar = [
                { no: "1", ad: window.YazaMessages.WRITTENAPPROVAL },
                { no: "2", ad: window.YazaMessages.TESTENVIRONMENT },
                { no: "3", ad: window.YazaMessages.LIVEVERIFICATION }
            ];

            self.$kapilar.empty();

            $.each(adimlar, function (i, a) {
                var idx = i + 1;
                var durum = "bekliyor";

                if (otoGeriAlindi) {
                    // Kapi 1 & 2 tamamlandi; Kapi 3 sure asimindan geri alindi.
                    durum = (idx < 3) ? "tamam" : "iptal";
                } else if (iptal) {
                    durum = "iptal";
                } else if (kapi > 0) {
                    if (idx < kapi) {
                        durum = "tamam";
                    } else if (idx === kapi) {
                        durum = "aktif";
                    }
                }

                var $adim = $("<div>").addClass("yaza-kapi yaza-kapi--" + durum);
                var im = (durum === "tamam") ? "✓"
                    : (durum === "iptal") ? "✕"
                    : a.no;
                $("<span>").addClass("yaza-kapi-daire").text(im).appendTo($adim);
                $("<span>").addClass("yaza-kapi-ad").text(a.ad).appendTo($adim);
                $adim.appendTo(self.$kapilar);

                if (idx < adimlar.length) {
                    $("<span>").addClass("yaza-kapi-cizgi").appendTo(self.$kapilar);
                }
            });

            // Kapi gostergesinin altinda: aktif islemin dogal dil istegi (tirnak, italik).
            var istek = aktif && (aktif.dogalDil ||
                (aktif.oneri && (aktif.oneri.DogalDilIstek || aktif.oneri.KullaniciOzeti)));
            if (istek) {
                $("<div>").addClass("yaza-kapi-istek")
                    .text("“" + String(istek) + "”")
                    .appendTo(self.$kapilar);
            }
        },

        // ------------------------------------------------------------- sag panel
        baglantiGoster: function (acikMi) {
            this.$baglanti
                .toggleClass("acik", !!acikMi)
                .toggleClass("kapali", !acikMi)
                .find(".yaza-baglanti-metin")
                .text(acikMi ? window.YazaMessages.Connected : window.YazaMessages.Disconnected);
        },

        sandboxGoster: function (aktifMi) {
            this.$sandboxRozet.toggleClass("aktif", !!aktifMi);
        },

        durumKartlari: function (ayarlar) {
            var self = this;
            self.$sagListe.empty();

            if (!ayarlar || !ayarlar.length) {
                $("<div>").addClass("yaza-durum-karti")
                    .text(window.YazaMessages.CouldNotLoadTheCatalog)
                    .appendTo(self.$sagListe);
                return;
            }

            $.each(ayarlar, function (i, a) {
                var $k = $("<div>").addClass("yaza-durum-karti");
                $("<h4>").text(a.baslik || a.anahtar).appendTo($k);
                $("<div>").addClass("yaza-durum-deger").text(a.gosterim || a.deger || "-").appendTo($k);

                if (a.sandboxGosterim) {
                    $("<span>").addClass("yaza-durum-sandbox")
                        .text(window.YazaMessages.SandboxValuePrefix + a.sandboxGosterim).appendTo($k);
                }

                var $alt = $("<div>").addClass("yaza-durum-alt").appendTo($k);
                $("<span>").text(a.aralik ? (window.YazaMessages.RangePrefix + a.aralik) : window.YazaMessages.NoBounds).appendTo($alt);
                $("<span>").addClass("yaza-rozet " + (a.riskRengi || "secondary"))
                    .text(a.riskEtiketi || "?").appendTo($alt);
                $k.appendTo(self.$sagListe);
            });
        },

        aktifIslemGoster: function (islem) {
            if (!islem) {
                this.$aktifIslem.removeClass("aktif").empty();
                return;
            }
            var metin = window.YazaMessages.ActiveOperation + (islem.anahtar || "?") +
                "  " + (islem.eskiDeger || "?") + " -> " + (islem.yeniDeger || "?") +
                "  [" + (islem.durum || "?") + "]";
            this.$aktifIslem.addClass("aktif").text(metin);
        },

        // Sag panelin en altindaki "SON ISLEMLER" blogu. Durum() yanitindaki
        // sonIslemler dizisini (en fazla 3) kompakt satirlar halinde cizer.
        sonIslemlerGoster: function (islemler) {
            var self = this;
            if (!self.$sonIslemler || !self.$sonIslemler.length) {
                return;
            }

            var dizi = $.isArray(islemler) ? islemler : [];
            self.$sonIslemler.empty();

            if (!dizi.length) {
                $("<div>").addClass("yaza-son-islem-bos").text("—").appendTo(self.$sonIslemler);
                return;
            }

            $.each(dizi, function (i, it) {
                if (!it) {
                    return;
                }
                var $s = $("<div>").addClass("yaza-son-islem");
                $("<span>").addClass("yaza-son-islem-saat").text(String(it.saat || "")).appendTo($s);
                $("<span>").addClass("yaza-son-islem-ozet").text(String(it.ozet || "")).appendTo($s);
                $("<span>").addClass("yaza-son-islem-durum yaza-rozet " + (it.durumRengi || "secondary"))
                    .text(String(it.durum || "")).appendTo($s);
                $s.appendTo(self.$sonIslemler);
            });
        },

        durumYenile: function () {
            var self = this;
            $.ajax({
                url: self.cfg.durumUrl,
                type: "GET",
                dataType: "json"
            }).done(function (veri) {
                self.baglantiGoster(true);
                if (!veri || veri.tip === "hata") {
                    return;
                }
                // Sadece ILK durum yanitinda: devam eden bir islem varsa arayuzu geri yukle.
                if (!self._ilkDurum) {
                    self._ilkDurum = true;
                    self.oturumGeriYukle(veri.aktifIslem);
                }
                self.sandboxGoster(!!veri.sandboxAktif);
                self.sonIslemlerGoster(veri.sonIslemler || []);
                self.durumKartlari(veri.ayarlar || []);
                self.aktifIslemGoster(veri.aktifIslem);
                self.sandboxEsitle(veri.sandbox);
                self.otomatikGeriAlmaEsitle(veri.otomatikGeriAlma);
            }).fail(function () {
                self.baglantiGoster(false);
            });
        },

        // Sayfa yenilendiginde / oturum dustugunde: /YazaAgent/Durum'un dondurdugu
        // aktif islemi mevcut kart fonksiyonlarini KULLANARAK yeniden cizer.
        oturumGeriYukle: function (aktif) {
            var self = this;
            if (!aktif || !aktif.islemKodu || !aktif.durum) {
                return;
            }
            // Bu oturumda zaten bir akis basladiysa dokunma.
            if (self.aktifIslem || self.sandbox || self.kapi3) {
                return;
            }

            var kod = String(aktif.islemKodu);
            var durum = String(aktif.durum);

            // oneriKartiOlustur ve kart CSS'i PascalCase bekler.
            var oneri = {
                IslemKodu: kod,
                Anahtar: aktif.anahtar,
                Baslik: aktif.baslik,
                EskiDeger: aktif.eskiDeger,
                YeniDeger: aktif.yeniDeger,
                EskiDegerGosterim: aktif.eskiDegerGosterim,
                YeniDegerGosterim: aktif.yeniDegerGosterim,
                RiskSeviyesi: aktif.riskSeviyesi,
                RiskEtiketi: aktif.riskEtiketi,
                RiskRengi: aktif.riskRengi,
                EtkilenenEkranlar: aktif.etkilenenEkranlar || [],
                EtkilenenDosyalar: aktif.etkilenenDosyalar || [],
                KullaniciOzeti: aktif.kullaniciOzeti || aktif.dogalDilIstek || "",
                TeknikOzet: aktif.teknikOzet || "",
                IzinVerilenAralik: aktif.izinVerilenAralik || "",
                Kaynak: aktif.kaynak || "yerel",
                DogalDilIstek: aktif.dogalDilIstek || ""
            };

            self.balonEkle("ajan", window.YazaMessages.AnOperationInProgressWasFoundAndRestored);

            if (durum === "Onerildi") {
                self.oneriKartiOlustur(oneri);
                if (self.aktifIslem) {
                    self.aktifIslem.dogalDil = oneri.DogalDilIstek || null;
                }
                self.kapilariGuncelle();
            } else if (durum === "SandboxAktif") {
                self.aktifIslem = {
                    islemKodu: kod, kapi: 2, oneri: oneri, iptal: false,
                    dogalDil: oneri.DogalDilIstek || null
                };
                self.sandboxGoster(true);
                self.kapilariGuncelle();
                self.sandboxKartiOlustur(kod, {
                    anahtar: aktif.anahtar,
                    eskiDegerGosterim: aktif.eskiDegerGosterim,
                    yeniDegerGosterim: aktif.yeniDegerGosterim,
                    kalanSaniye: aktif.sandboxKalanSaniye,
                    sandboxUrl: "/yaza-sandbox"
                }, null);
            } else if (durum === "Canli") {
                self.aktifIslem = {
                    islemKodu: kod, kapi: 3, oneri: oneri, iptal: false,
                    dogalDil: oneri.DogalDilIstek || null
                };
                self.kapilariGuncelle();
                self.kapi3KartiOlustur(kod, {
                    anahtar: aktif.anahtar,
                    eskiDeger: aktif.eskiDeger,
                    yeniDeger: aktif.yeniDeger,
                    eskiDegerGosterim: aktif.eskiDegerGosterim,
                    yeniDegerGosterim: aktif.yeniDegerGosterim,
                    otomatikGeriAlmaSaniye: aktif.otomatikGeriAlmaKalanSaniye
                });
            }
        }
    };

    w.YazaKonsol = YazaKonsol;

})(window, window.jQuery);
