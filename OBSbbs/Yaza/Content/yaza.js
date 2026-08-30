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

        /* cfg: { sorUrl, durumUrl } */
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

            self.$btn.on("click", function () { self.mesajGonder(); });

            self.$giris.on("keydown", function (e) {
                if (e.key === "Enter" && !e.shiftKey) {
                    e.preventDefault();
                    self.mesajGonder();
                }
            });

            $(".yaza-cip").on("click", function () {
                self.$giris.val($(this).text().trim());
                self.$giris.focus();
            });

            self.durumYenile();
            self.durumTimer = w.setInterval(function () { self.durumYenile(); }, 10000);
        },

        // ------------------------------------------------------------- yardimci
        token: function () {
            return $("#yaza-antiforgery input[name='__RequestVerificationToken']").val() || "";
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
            var etiket = (kim === "kul") ? "SIZ" : "YAZA";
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
            $("<div>").addClass("yaza-red-baslik").text("TALEP REDDEDILDI").appendTo($r);
            $("<div>").text(mesaj == null ? "" : String(mesaj)).appendTo($r);
            if (hataKodu) {
                $("<span>").addClass("yaza-red-kod").text("kod: " + hataKodu).appendTo($r);
            }
            this.$akis.append($r);
            this.akisAsagiKaydir();
        },

        oneriEkle: function (oneri) {
            // FAZ 3.1: oneriyi ham JSON olarak goster. FAZ 3.2'de Diff kartina donusecek.
            var $o = $("<div>").addClass("yaza-oneri");
            $("<div>").addClass("yaza-oneri-baslik").text("ONERI (KAPI 1 - durum degismedi)").appendTo($o);
            var json;
            try {
                json = JSON.stringify(oneri, null, 2);
            } catch (e) {
                json = String(oneri);
            }
            $("<pre>").text(json).appendTo($o);
            this.$akis.append($o);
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
                        "Oturumunuz sonlanmis gorunuyor. Sayfayi yenileyip yeniden giris yapin.");
                } else {
                    self.balonEkle("ajan",
                        "Sunucuya su an ulasilamadi. Lutfen birazdan tekrar deneyin.");
                }
            }).always(function () {
                self.kilitle(false);
                self.akisAsagiKaydir();
            });
        },

        yanitIsle: function (veri) {
            if (!veri || !veri.tip) {
                this.balonEkle("ajan", "Sunucudan bos yanit alindi.");
                return;
            }

            switch (veri.tip) {
                case "bilgi":
                case "anlasilmadi":
                case "hata":
                    this.balonEkle("ajan", veri.mesaj);
                    break;
                case "red":
                    this.redEkle(veri.mesaj, veri.hataKodu);
                    break;
                case "oneri":
                    this.oneriEkle(veri.oneri);
                    this.durumYenile();
                    break;
                default:
                    this.balonEkle("ajan", "Bilinmeyen yanit turu: " + veri.tip);
            }
            this.akisAsagiKaydir();
        },

        // ------------------------------------------------------------- sag panel
        baglantiGoster: function (acikMi) {
            this.$baglanti
                .toggleClass("acik", !!acikMi)
                .toggleClass("kapali", !acikMi)
                .find(".yaza-baglanti-metin")
                .text(acikMi ? "Sistem Bagli" : "Baglanti yok");
        },

        sandboxGoster: function (aktifMi) {
            this.$sandboxRozet.toggleClass("aktif", !!aktifMi);
        },

        durumKartlari: function (ayarlar) {
            var self = this;
            self.$sagListe.empty();

            if (!ayarlar || !ayarlar.length) {
                $("<div>").addClass("yaza-durum-karti")
                    .text("Katalog su an yuklenemedi.")
                    .appendTo(self.$sagListe);
                return;
            }

            $.each(ayarlar, function (i, a) {
                var $k = $("<div>").addClass("yaza-durum-karti");
                $("<h4>").text(a.baslik || a.anahtar).appendTo($k);
                $("<div>").addClass("yaza-durum-deger").text(a.gosterim || a.deger || "-").appendTo($k);

                if (a.sandboxGosterim) {
                    $("<span>").addClass("yaza-durum-sandbox")
                        .text("test ortami: " + a.sandboxGosterim).appendTo($k);
                }

                var $alt = $("<div>").addClass("yaza-durum-alt").appendTo($k);
                $("<span>").text(a.aralik ? ("aralik: " + a.aralik) : "sinir yok").appendTo($alt);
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
            var metin = "Aktif islem: " + (islem.anahtar || "?") +
                "  " + (islem.eskiDeger || "?") + " -> " + (islem.yeniDeger || "?") +
                "  [" + (islem.durum || "?") + "]";
            this.$aktifIslem.addClass("aktif").text(metin);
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
                self.sandboxGoster(!!veri.sandboxAktif);
                self.durumKartlari(veri.ayarlar || []);
                self.aktifIslemGoster(veri.aktifIslem);
            }).fail(function () {
                self.baglantiGoster(false);
            });
        }
    };

    w.YazaKonsol = YazaKonsol;

})(window, window.jQuery);
