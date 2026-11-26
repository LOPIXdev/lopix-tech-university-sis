// =====================================================================
// LTU SIS — ORTAK AJAX, TOAST, MODAL VE TABLO SIRALAMA MOTORU
// =====================================================================
var ltuUiMessages = document.getElementById("ltu-ui-messages");
var ltuUiText = ltuUiMessages ? JSON.parse(ltuUiMessages.textContent) : {};

function ltuText(key, fallback) {
    return ltuUiText[key] || fallback;
}

if (ltuUiMessages) {
    $('input[data-val-number]').attr('data-val-number', ltuText("EnterAValidNumber", "Geçerli bir sayı giriniz."));
    $('input[data-val-date]').attr('data-val-date', ltuText("EnterAValidDate", "Geçerli bir tarih giriniz."));
}

var App = {

    // -------------------------------------------------------------
    // Toast tipine göre inline SVG ikon üretir
    // -------------------------------------------------------------
    _toastIkon: function (tip) {
        switch (tip) {
            case 'success':
                return '<svg class="svg-ikon" viewBox="0 0 24 24"><path d="M20 6 9 17l-5-5"/></svg>';
            case 'danger':
                return '<svg class="svg-ikon" viewBox="0 0 24 24"><circle cx="12" cy="12" r="9"/><path d="M15 9l-6 6M9 9l6 6"/></svg>';
            case 'warning':
                return '<svg class="svg-ikon" viewBox="0 0 24 24"><path d="M12 3 2 20h20L12 3z"/><path d="M12 10v4"/><path d="M12 17.5v.01"/></svg>';
            default:
                return '<svg class="svg-ikon" viewBox="0 0 24 24"><circle cx="12" cy="12" r="9"/><path d="M12 8v.01"/><path d="M11 11h1v5h1"/></svg>';
        }
    },

    // -------------------------------------------------------------
    // Toast bildirimi
    // -------------------------------------------------------------
    bildirimGoster: function (mesaj, tip) {
        var $container = $('#alert-container');
        if ($container.length === 0) { return; }

        tip = tip || 'info';

        var $toast = $(
            '<div class="ydcu-toast ' + tip + '" role="alert">' +
            this._toastIkon(tip) +
            '<div class="ydcu-toast-metin"></div>' +
            '<button type="button" class="ydcu-toast-kapat" >&times;</button>' +
            '</div>'
        );

        $toast.find('.ydcu-toast-metin').text(mesaj);
        $container.append($toast);

        var kapat = function () {
            $toast.addClass('cikiyor');
            setTimeout(function () { $toast.remove(); }, 220);
        };

        $toast.find('.ydcu-toast-kapat').attr('aria-label', ltuText("Close", "Kapat")).on('click', kapat);
        setTimeout(kapat, 4000);
    },

    // -------------------------------------------------------------
    // Merkezi AJAX Gönderme Fonksiyonu
    // -------------------------------------------------------------
    ajaxGonder: function (url, data, submitButton, basariliCallback) {
        var originalBtnHtml = null;
        var $btn = null;

        if (submitButton) {
            $btn = $(submitButton);
            originalBtnHtml = $btn.html();
            $btn.prop('disabled', true).html(
                '<svg class="svg-ikon" viewBox="0 0 24 24" style="animation:spin .7s linear infinite;width:14px;height:14px;">' +
                '<path d="M21 12a9 9 0 1 1-9-9"/></svg> ' + ltuText("Processing", "İşleniyor...")
            );
        }

        var token = $('#global-csrf-token input[name="__RequestVerificationToken"]').val();

        $.ajax({
            url: url,
            type: 'POST',
            data: data,
            headers: {
                "__RequestVerificationToken": token
            },
            success: function (response) {
                if ($btn) {
                    $btn.prop('disabled', false).html(originalBtnHtml);
                }
                if (basariliCallback && typeof basariliCallback === "function") {
                    basariliCallback(response);
                }
            },
            error: function (xhr, status, error) {
                if ($btn) {
                    $btn.prop('disabled', false).html(originalBtnHtml);
                }
                if (xhr.status === 401 || (xhr.responseText && xhr.responseText.indexOf('id="girisFormu"') !== -1)) {
                    App.bildirimGoster(ltuText("YourSessionHasEndedRedirectingToSignIn", "Oturumunuz sona erdi. Giriş sayfasına yönlendiriliyorsunuz..."), "warning");
                    setTimeout(function () { window.location.href = '/Hesap/Giris'; }, 2000);
                    return;
                }
                var hataMesaji = ltuText("AServerErrorOccurredDuringTheOperation", "İşlem sırasında sunucu hatası oluştu.");
                if (xhr.responseJSON && xhr.responseJSON.Mesaj) {
                    hataMesaji = xhr.responseJSON.Mesaj;
                } else if (xhr.responseJSON && xhr.responseJSON.hata) {
                    hataMesaji = xhr.responseJSON.hata;
                }
                App.bildirimGoster(hataMesaji, "danger");
            }
        });
    },

    // -------------------------------------------------------------
    // Ortak Onay Modalı
    //
    // KÖK NEDEN (Bootstrap 4.6.2 modal.js): bir modal kapanırken _hideModal()
    // her koşulda $(document.body).removeClass('modal-open') çalıştırır ve
    // kendi backdrop'ını kaldırır — ALTTA başka bir modal açık kalmış olsa
    // bile bunu bilmez/umursamaz. Yani iki modal GERÇEKTEN aynı anda (iç içe)
    // açıkken üsttekini kapatmak, alttakinin modal-open/backdrop durumunu
    // koşulsuz bozar ve tıklamalar kilitlenir (yalnız sayfa yenilemesi/geri
    // tuşu DOM+JS state'ini sıfırladığı için "düzeltir"). Bootstrap 4 bu
    // senaryoyu resmen desteklemiyor; z-index/backdrop'ı elle senkronize
    // etmeye çalışmak (önceki deneme) yanlış katmana müdahaleydi.
    //
    // ÇÖZÜM: gerçek nesting'den TAMAMEN kaçın. Çağrıldığında zaten açık bir
    // modal varsa önce onu kapat (hidden.bs.modal tamamlanmasını bekle),
    // ancak ondan SONRA onay modalını aç. Onay modalı onaysız kapanırsa
    // (Hayır / X / ESC / backdrop tıklama) alttaki modalı otomatik geri aç;
    // onaylanırsa geri açma — onayCallback'in kendi akışı (genelde sayfa
    // yeniden yüklemesi) devreye girer.
    // -------------------------------------------------------------
    onayModal: function (baslik, mesaj, onayCallback) {
        var $modal = $('#ortakOnayModal');
        if ($modal.length === 0) { return; }

        $('#onayModalBaslik').text(baslik || ltuText("ConfirmAction", 'İşlem Onayı'));
        $('#onayModalMesaj').text(mesaj || ltuText("AreYouSureYouWantToProceed", 'Bu işlemi gerçekleştirmek istediğinize emin misiniz?'));

        var $altModal = $('.modal.show').not($modal);
        var altModalVarMi = $altModal.length > 0;

        var acOnayModali = function () {
            $('#btnOnayIslemi').off('click').on('click', function (e) {
                e.preventDefault();
                // Asıl işlem burada ÇALIŞTIRILMAZ — sadece "onaylandı" işaretlenip
                // modal kapatılır; gerçek callback hidden.bs.modal'da tetiklenir.
                // Böylece Bootstrap'ın kendi kapanış/backdrop temizliği bitmeden
                // (ör. AJAX + sayfa yenileme) bir sonraki adıma geçilmez.
                $modal.data('ydcuOnaylandi', true);
                $modal.modal('hide');
            });

            $modal.off('hidden.bs.modal.ydcuOnay').on('hidden.bs.modal.ydcuOnay', function () {
                var onaylandiMi = $modal.data('ydcuOnaylandi') === true;
                $modal.removeData('ydcuOnaylandi');

                if (onaylandiMi) {
                    if (onayCallback && typeof onayCallback === 'function') {
                        onayCallback();
                    }
                } else if (altModalVarMi) {
                    // Vazgeçildi (Hayır/X/ESC/backdrop): altta bekleyen modalı geri göster.
                    $altModal.modal('show');
                }
            });

            $modal.modal('show');
        };

        if (altModalVarMi) {
            // Gerçek nesting yerine sıralı geçiş: alttaki modal tam kapanmadan
            // (backdrop/modal-open temizliği bitmeden) onay modalını açma.
            $altModal.one('hidden.bs.modal', acOnayModali);
            $altModal.modal('hide');
        } else {
            acOnayModali();
        }
    },

    // -------------------------------------------------------------
    // Evrensel Tablo Sıralama Motoru
    // -------------------------------------------------------------
    tabloSiralayiciBaslat: function (tabloSecici, guncellemeFonksiyonu, satirListesiRef) {
        var $tablo = $(tabloSecici);
        if ($tablo.length === 0) { return; }

        $tablo.find('th.ydcu-siralanabilir').off('click').on('click', function () {
            var $th = $(this);
            var sutunIndex = $th.index();
            var tip = $th.data('sort-tip') || 'metin';
            var yeniYon = $th.hasClass('asc') ? 'desc' : 'asc';

            $tablo.find('th.ydcu-siralanabilir').removeClass('asc desc');
            $th.addClass(yeniYon);

            var satirlar = satirListesiRef || $tablo.find('tbody tr.ders-satir, tbody tr.ogretmen-satir, tbody tr.ogrenci-satir, tbody tr').toArray();

            satirlar.sort(function (a, b) {
                var $tdA = $(a).find('td').eq(sutunIndex);
                var $tdB = $(b).find('td').eq(sutunIndex);

                // Öncelik: data-sort-val -> Yoksa hücre metni
                var rawA = $tdA.attr('data-sort-val');
                var rawB = $tdB.attr('data-sort-val');

                var valA = rawA !== undefined ? rawA : $tdA.text().trim();
                var valB = rawB !== undefined ? rawB : $tdB.text().trim();

                if (tip === 'sayi' || tip === 'number') {
                    var numA = parseFloat(valA);
                    if (isNaN(numA)) {
                        var mA = String(valA).match(/-?\d+(\.\d+)?/);
                        numA = mA ? parseFloat(mA[0]) : 0;
                    }

                    var numB = parseFloat(valB);
                    if (isNaN(numB)) {
                        var mB = String(valB).match(/-?\d+(\.\d+)?/);
                        numB = mB ? parseFloat(mB[0]) : 0;
                    }

                    return yeniYon === 'asc' ? numA - numB : numB - numA;
                } else {
                    return yeniYon === 'asc'
                        ? String(valA).localeCompare(String(valB), 'tr-TR', { numeric: true, sensitivity: 'base' })
                        : String(valB).localeCompare(String(valA), 'tr-TR', { numeric: true, sensitivity: 'base' });
                }
            });

            // 1. ADIM: DOM içindeki <tr> elemanlarının sırasını doğrudan güncelle
            var $tbody = $tablo.find('tbody');
            $.each(satirlar, function (index, satir) {
                $tbody.append(satir);
            });

            // 2. ADIM: Sayfalama/Filtre fonksiyonunu tetikle
            if (typeof guncellemeFonksiyonu === 'function') {
                guncellemeFonksiyonu();
            }
        });
    },

    // -------------------------------------------------------------
    // Mini Sidebar & Mobil Çekmece Motoru
    // -------------------------------------------------------------
    _sidebarBaslat: function () {
        if (window.innerWidth >= 992 && localStorage.getItem('ydcu_sidebar_mini') === 'true') {
            $('body').addClass('sidebar-mini');
        }

        $(document).on('click', '#sidebarToggleBtn, .sidebar-toggle-mini-btn', function (e) {
            e.preventDefault();
            e.stopPropagation();

            if (window.innerWidth >= 992) {
                var miniMi = $('body').toggleClass('sidebar-mini').hasClass('sidebar-mini');
                localStorage.setItem('ydcu_sidebar_mini', miniMi ? 'true' : 'false');
            } else {
                $('body').removeClass('sidebar-mobil-ac');
            }
        });

        $(document).on('click', '#sidebarMobilToggle, .topbar-mobil-btn', function (e) {
            e.preventDefault();
            e.stopPropagation();
            $('body').toggleClass('sidebar-mobil-ac');
        });

        $(document).on('click', '#sidebarOverlay, .sidebar-overlay, #sidebarKapatBtn, .sidebar-nav a', function () {
            if (window.innerWidth < 992) {
                $('body').removeClass('sidebar-mobil-ac');
            }
        });

        $(document).on('keydown', function (e) {
            if (e.key === 'Escape' && $('body').hasClass('sidebar-mobil-ac')) {
                $('body').removeClass('sidebar-mobil-ac');
            }
        });

        $(window).on('resize', function () {
            if (window.innerWidth >= 992) {
                $('body').removeClass('sidebar-mobil-ac');
            }
        });

        this._menuTasmaGostergesi();
    },

    // -------------------------------------------------------------
    // Menü taşma göstergesi: liste sayfaya sığmıyorsa alt kenarda
    // chevron göster; en alta inilince veya taşma yoksa gizle.
    // -------------------------------------------------------------
    _menuTasmaGostergesi: function () {
        var nav = document.querySelector('.sidebar-nav');
        var cue = document.querySelector('.sidebar-scroll-cue');
        if (!nav || !cue) { return; }

        var guncelle = function () {
            var tasma = nav.scrollHeight - nav.clientHeight;
            var altaYakin = nav.scrollTop >= tasma - 8;
            cue.hidden = (tasma <= 8) || altaYakin;
        };

        nav.addEventListener('scroll', guncelle, { passive: true });
        $(window).on('resize', guncelle);
        if (window.ResizeObserver) {
            new ResizeObserver(guncelle).observe(nav);
        }
        // Mini/geniş geçişte genişlik → yükseklik değişebilir (0.3s transition).
        $(document).on('click', '#sidebarToggleBtn, .sidebar-toggle-mini-btn', function () {
            setTimeout(guncelle, 320);
        });

        var btn = cue.querySelector('button');
        if (btn) {
            btn.addEventListener('click', function () {
                nav.scrollBy({ top: Math.round(nav.clientHeight * 0.7), behavior: 'smooth' });
            });
        }

        guncelle();
    }
};

// Global Kısayol
var TabloSiralayiciBaslat = function (tabloSecici, guncellemeFonksiyonu, satirListesiRef) {
    App.tabloSiralayiciBaslat(tabloSecici, guncellemeFonksiyonu, satirListesiRef);
};

$(function () {
    App._sidebarBaslat();
});


// BOOTSTRAP 4 NESTED MODAL GLOBAL FIX
// Yalnızca GERÇEKTEN üst üste açılan modallarda z-index'i artırır.
// Tek modal açılışında (uygulamadaki %99 senaryo) Bootstrap'ın kendi
// varsayılanlarına (modal 1050 / backdrop 1040) hiç dokunmaz — aksi hâlde
// show.bs.modal olayı modal daha display:none iken tetiklendiğinden modal
// yanlışlıkla 1040'a düşürülüp backdrop'ın altında kalıyor ve kararıyordu.
$(document).on('show.bs.modal', '.modal', function () {
    // Bu modalın ALTINDA hâlihazırda açık kaç modal var?
    var altKatman = $('.modal.show').not(this).length;
    if (altKatman === 0) { return; } // tek modal: Bootstrap varsayılanları geçerli

    var zIndex = 1050 + (altKatman * 20);
    $(this).css('z-index', zIndex);
    setTimeout(function () {
        $('.modal-backdrop').not('.modal-stack').css('z-index', zIndex - 10).addClass('modal-stack');
    }, 0);
});

$(document).on('hidden.bs.modal', '.modal', function () {
    if ($('.modal.show').length > 0) {
        // Altta hala açık bir modal varsa, sayfa kilidini (modal-open) geri yükle
        setTimeout(function () {
            $('body').addClass('modal-open');
        }, 0);
    }
});

// =====================================================================
// FXB-V1 — AKICI STICKY TABLO BAŞLIĞI: TOPBAR YÜKSEKLİĞİ SENKRONU
//   CSS `--ydcu-topbar-h` değişkenini gerçek .topbar yüksekliğiyle besler.
//   Sabitleme davranışının tamamı Content/Site.css içindedir; buradaki
//   yalnızca offset'i responsive kırılımlarda doğru tutar.
// =====================================================================
App._stickyBaslikOffsetGuncelle = function () {
    var tb = document.querySelector('.topbar');
    var h = (tb && tb.getBoundingClientRect) ? Math.round(tb.getBoundingClientRect().height) : 56;
    if (!h || h < 0) { h = 56; }
    document.documentElement.style.setProperty('--ydcu-topbar-h', h + 'px');
};


// =====================================================================
// FXB-V1 — BAĞLAMA DUYARLI CLIENT-SIDE FORM DOĞRULAMA MOTORU
// ---------------------------------------------------------------------
//   Amaç: her form alanını gerçek dünya karşılığına göre (uzunluk, veri
//   tipi, format, enum, boşluk, ilişkisel koşul) anlık doğrulamak; geçersiz
//   submit'i engelleyip ilk hatalı alana odaklanmak.
//
//   ÖNEMLİ: Sunucuya giden POST payload'ı, alan adları ve route'lar
//   DEĞİŞMEZ. Motor yalnızca istemci tarafında çalışır; geçerli formu
//   olduğu gibi bırakır. jQuery Unobtrusive Validation ile çakışmaz —
//   kendi ipucu elemanını (.ydcu-alan-ipucu) ve kendi sınıflarını
//   (.ydcu-gecerli / .ydcu-gecersiz) kullanır.
//
//   Kullanım:
//     <form data-ydcu-dogrula> ... </form>
//     <input data-ydcu-kural="ad" ... >
//
//   KURAL SÖZLÜĞÜ (data-ydcu-kural):
//     ad | soyad | adsoyad   → 2-50 harf, rakam/simge yok (Türkçe harf tam)
//     tckimlik               → 11 hane + algoritma
//     eposta                 → tam e-posta formatı
//     eposta-yerel           → yalnızca kullanıcı adı kısmı (@ öncesi)
//     telefon                → TR cep telefonu
//     ogrencino              → sadece rakam, hane aralığı (min/max)
//     sifre                  → min uzunluk + en az 1 harf + 1 rakam
//                              (data-ydcu-buyuk-harf ile büyük harf zorunlu)
//     sayi | kredi | akts | kontenjan | not | oran
//                            → sayısal + aralık + tam sayı kontrolü
//     harfnot                → izinli harf notu kümesi (data-ydcu-kume)
//     secim                  → dropdown zorunlu seçim
//   Yardımcı attribute'lar:
//     data-ydcu-zorunlu, data-ydcu-min, data-ydcu-max, data-ydcu-tamsayi
//     data-ydcu-etiket, data-ydcu-basari-metin, data-ydcu-kume
//     data-ydcu-eslesir="#Id"  (+ data-ydcu-eslesir-mesaj)
//     data-ydcu-sonra="#Id"    (+ data-ydcu-sonra-mesaj)  tarih sırası
//     data-ydcu-en-az-alan="#Id"                          sayısal alt sınır
//     data-ydcu-atla           bu alanı/alt ağacı doğrulama dışı bırak
// =====================================================================
App.Dogrulama = (function () {

    // Türkçe harf sınıfı (Unicode) — Ad/Soyad'da rakam ve özel karakter yasak
    var TRH = "A-Za-zÇĞİıÖŞÜçğıöşü";
    var AD_RE = new RegExp("^[" + TRH + "]{2,}([ ’'\\-][" + TRH + "]{1,})*$");
    var RAKAM_RE = /[0-9]/;
    var EPOSTA_RE = /^[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}$/;
    var EPOSTA_YEREL_RE = /^[A-Za-z0-9]+([._\-][A-Za-z0-9]+)*$/;
    var TELEFON_RE = /^(05\d{9}|5\d{9}|0\d{10})$/;

    function trimx(v) { return (v == null ? "" : String(v)).replace(/^\s+|\s+$/g, ""); }

    function tcKimlikGecerli(tc) {
        if (!/^\d{11}$/.test(tc)) { return false; }
        if (tc.charAt(0) === "0") { return false; }
        var d = [], i;
        for (i = 0; i < 11; i++) { d.push(parseInt(tc.charAt(i), 10)); }
        var tek = d[0] + d[2] + d[4] + d[6] + d[8];
        var cift = d[1] + d[3] + d[5] + d[7];
        var h10 = ((tek * 7) - cift) % 10;
        if (h10 < 0) { h10 += 10; }
        if (h10 !== d[9]) { return false; }
        var t = 0;
        for (i = 0; i < 10; i++) { t += d[i]; }
        return (t % 10) === d[10];
    }

    function tarihParse(s) {
        s = trimx(s);
        if (!s) { return null; }
        var m = s.match(/^(\d{4})-(\d{2})-(\d{2})$/);
        if (m) { return new Date(+m[1], +m[2] - 1, +m[3]); }
        m = s.match(/^(\d{1,2})[.\/](\d{1,2})[.\/](\d{4})$/);
        if (m) { return new Date(+m[3], +m[2] - 1, +m[1]); }
        var d = new Date(s);
        return isNaN(d.getTime()) ? null : d;
    }

    function kuralVarsayilanMin(kural) {
        if (kural === "kredi" || kural === "akts") { return 1; }
        if (kural === "kontenjan" || kural === "not" || kural === "oran") { return 0; }
        return undefined;
    }
    function kuralVarsayilanMax(kural) {
        if (kural === "kredi") { return 30; }
        if (kural === "akts") { return 60; }
        if (kural === "not" || kural === "oran") { return 100; }
        return undefined;
    }

    function alanEtiketi($alan) {
        var ozel = $alan.data("ydcuEtiket");
        if (ozel) { return ozel; }
        var id = $alan.attr("id");
        var $lbl = id ? $("label[for='" + id + "']") : $();
        if ($lbl.length === 0) { $lbl = $alan.closest(".form-group").find("label").first(); }
        var t = trimx($lbl.text()).replace(/[:*]\s*$/, "");
        return t || "Bu alan";
    }

    // -----------------------------------------------------------------
    // Bir alanın kural zincirini üretir. Her kural (deger, $alan) alır;
    // hata varsa string mesaj, yoksa null döner.
    // -----------------------------------------------------------------
    function kurallariTopla($alan) {
        var el = $alan[0];
        var kurallar = [];
        var etiket = alanEtiketi($alan);
        var d = function (isim, varsayilan) {
            var v = $alan.data(isim);
            return (v === undefined || v === null || v === "") ? varsayilan : v;
        };

        var kural = ($alan.data("ydcuKural") || "").toString().toLowerCase();
        var zorunlu = el.hasAttribute("required") || $alan.data("ydcuZorunlu") === true || $alan.data("ydcuZorunlu") === "true" || kural === "secim";
        var min = d("ydcuMin", el.getAttribute("minlength"));
        var max = d("ydcuMax", el.getAttribute("maxlength"));

        // 1) BOŞ ELEMAN / ZORUNLULUK (yalnızca boşluk tuşuyla geçilemez)
        if (zorunlu) {
            kurallar.push(function (v) {
                if (trimx(v).length === 0) {
                    return $alan.is("select")
                        ? ltuText("PleaseSelectAnOptionFromTheList", "Lütfen listeden bir seçim yapın.")
                        : etiket + ltuText("IsRequired", " alanı boş bırakılamaz.");
                }
                return null;
            });
        }

        // 2) ENUM / QUALIFIER (dropdown varsayılan boş seçenek engellenir)
        if ($alan.is("select") && (kural === "secim" || zorunlu)) {
            kurallar.push(function (v) {
                var tt = trimx(v);
                if (tt === "" || tt === "0" || tt === "-1") { return ltuText("PleaseSelectAValidOptionFromTheList", "Lütfen listeden geçerli bir seçenek seçin."); }
                return null;
            });
        }

        // 3) KURALA ÖZGÜ
        switch (kural) {
            case "ad":
            case "soyad":
            case "adsoyad":
                kurallar.push(function (v) {
                    var t = trimx(v);
                    if (!t) { return null; }
                    if (RAKAM_RE.test(t)) { return etiket + ltuText("MustNotContainDigits", " alanında rakam kullanılamaz."); }
                    if (t.length < 2) { return etiket + ltuText("MustContainAtLeast2Characters", " en az 2 karakter olmalıdır."); }
                    if (t.length > 50) { return etiket + ltuText("CannotExceed50Characters", " en fazla 50 karakter olabilir."); }
                    if (!AD_RE.test(t)) { return etiket + ltuText("MayContainOnlyLettersSpacesAndHyphens", " yalnızca harf, boşluk ve kısa çizgi içerebilir (özel karakter/simge olamaz)."); }
                    return null;
                });
                break;

            case "tckimlik":
                kurallar.push(function (v) {
                    var t = trimx(v);
                    if (!t) { return null; }
                    if (!/^\d+$/.test(t)) { return ltuText("TheTurkishNationalIdNumberMustContainOnly", "TC Kimlik No yalnızca rakamlardan oluşur."); }
                    if (t.length !== 11) { return ltuText("TheTurkishNationalIdNumberMustBeExactly", "TC Kimlik No tam 11 hane olmalıdır (girilen: ") + t.length + ")."; }
                    if (!tcKimlikGecerli(t)) { return ltuText("TheTurkishNationalIdNumberEnteredDidNot", "Girilen TC Kimlik No doğrulama algoritmasından geçmedi."); }
                    return null;
                });
                break;

            case "eposta":
                kurallar.push(function (v) {
                    var t = trimx(v);
                    if (!t) { return null; }
                    if (t.indexOf(" ") !== -1) { return ltuText("TheEmailAddressMustNotContainSpaces", "E-posta adresi boşluk içeremez."); }
                    if (!EPOSTA_RE.test(t)) { return ltuText("EnterAValidEmailAddressEGAd", "Geçerli bir e-posta adresi girin (örn. ad.soyad@kurum.edu.tr)."); }
                    return null;
                });
                break;

            case "eposta-yerel":
            case "epostakullanici":
                kurallar.push(function (v) {
                    var t = trimx(v);
                    if (!t) { return null; }
                    if (t.indexOf("@") !== -1) { return ltuText("EnterOnlyTheUsernameTheDomainWillBe", "Yalnızca kullanıcı adını girin; alan adı (@...) otomatik eklenir."); }
                    if (!EPOSTA_YEREL_RE.test(t)) { return ltuText("TheUsernameMayContainOnlyLettersDigitsPeriods", "Kullanıcı adı yalnızca harf, rakam, nokta, alt çizgi ve tire içerebilir."); }
                    return null;
                });
                break;

            case "telefon":
                kurallar.push(function (v) {
                    var t = trimx(v).replace(/[ ()\-]/g, "");
                    if (!t) { return null; }
                    if (!/^\d+$/.test(t)) { return ltuText("ThePhoneNumberMustContainOnlyDigits", "Telefon numarası yalnızca rakam içermelidir."); }
                    if (!TELEFON_RE.test(t)) { return ltuText("EnterAValidMobileNumberEG05", "Geçerli bir cep telefonu girin (örn. 05XX XXX XX XX)."); }
                    return null;
                });
                break;

            case "ogrencino":
                kurallar.push(function (v) {
                    var t = trimx(v);
                    if (!t) { return null; }
                    if (!/^\d+$/.test(t)) { return ltuText("TheStudentNumberMustContainOnlyDigits", "Öğrenci numarası yalnızca rakamlardan oluşur."); }
                    var lo = parseInt(d("ydcuMin", 4), 10), hi = parseInt(d("ydcuMax", 15), 10);
                    if (t.length < lo) { return ltuText("TheStudentNumberMustBeAtLeast", "Öğrenci numarası en az ") + lo + ltuText("DigitsLong", " hane olmalıdır."); }
                    if (t.length > hi) { return ltuText("TheStudentNumberMustBeAtMost", "Öğrenci numarası en fazla ") + hi + ltuText("DigitsLong2", " hane olabilir."); }
                    return null;
                });
                break;

            case "sifre":
                kurallar.push(function (v) {
                    var t = String(v == null ? "" : v);
                    if (!t) { return null; }
                    var lo = parseInt(d("ydcuMin", 6), 10);
                    if (t.length < lo) { return ltuText("ThePasswordMustBeAtLeast", "Şifre en az ") + lo + ltuText("CharactersLong", " karakter olmalıdır."); }
                    if (t.length > 64) { return ltuText("ThePasswordCanContainUpTo64Characters", "Şifre en fazla 64 karakter olabilir."); }
                    if (/\s/.test(t)) { return ltuText("ThePasswordMustNotContainSpaces", "Şifre boşluk karakteri içeremez."); }
                    if (!/[A-Za-zÇĞİÖŞÜçğıöşü]/.test(t)) { return ltuText("ThePasswordMustContainAtLeastOneLetter", "Şifre en az 1 harf içermelidir."); }
                    if (!/[0-9]/.test(t)) { return ltuText("ThePasswordMustContainAtLeastOneDigit", "Şifre en az 1 rakam içermelidir."); }
                    if ((d("ydcuBuyukHarf", false) === true || d("ydcuBuyukHarf", "") === "true") && !/[A-ZÇĞİÖŞÜ]/.test(t)) { return ltuText("ThePasswordMustContainAtLeastOneUppercase", "Şifre en az 1 büyük harf içermelidir."); }
                    return null;
                });
                break;

            case "sayi":
            case "kredi":
            case "akts":
            case "kontenjan":
            case "not":
            case "oran":
                kurallar.push(function (v) {
                    var t = trimx(v);
                    if (!t) { return null; }
                    if (!/^-?\d+([.,]\d+)?$/.test(t)) { return etiket + ltuText("MustBeNumericAndCannotContainLettersOr", " sayısal bir değer olmalıdır (harf/simge içeremez)."); }
                    var n = parseFloat(t.replace(",", "."));
                    var tamsayi = (d("ydcuTamsayi", (kural === "kredi" || kural === "akts" || kural === "kontenjan")) === true)
                        || (d("ydcuTamsayi", "") === "true");
                    var lo = d("ydcuMin", kuralVarsayilanMin(kural));
                    var hi = d("ydcuMax", kuralVarsayilanMax(kural));
                    if (lo !== undefined && lo !== null && lo !== "" && n < parseFloat(lo)) {
                        return etiket + ltuText("MustBeAtLeast", " en az ") + lo + ltuText("Text", " olmalıdır.");
                    }
                    if (hi !== undefined && hi !== null && hi !== "" && n > parseFloat(hi)) {
                        return etiket + ltuText("MustBeAtMost", " en fazla ") + hi + ltuText("Text2", " olabilir.");
                    }
                    if (tamsayi && !/^-?\d+$/.test(t)) { return etiket + ltuText("MustBeAWholeNumber", " tam sayı olmalıdır (ondalık kabul edilmez)."); }
                    return null;
                });
                break;

            case "harfnot":
                kurallar.push(function (v) {
                    var t = trimx(v).toUpperCase();
                    if (!t) { return null; }
                    var izin = (d("ydcuKume", "AA,BA,BB,CB,CC,DC,DD,FD,FF,DZ,YT,YZ,MU,GR") + "").toUpperCase().split(",");
                    for (var i = 0; i < izin.length; i++) { if (trimx(izin[i]) === t) { return null; } }
                    return ltuText("InvalidLetterGradeAllowedValues", "Geçersiz harf notu. İzin verilenler: ") + izin.join(", ") + ".";
                });
                break;
        }

        // 4) NATİF type=number / email (kural verilmediyse)
        if (!kural && (el.type === "number")) {
            kurallar.push(function (v) {
                var t = trimx(v);
                if (!t) { return null; }
                if (isNaN(parseFloat(t))) { return etiket + ltuText("MustBeAValidNumber", " geçerli bir sayı olmalıdır."); }
                var n = parseFloat(t);
                if (el.min !== "" && n < parseFloat(el.min)) { return etiket + ltuText("MustBeAtLeast", " en az ") + el.min + ltuText("Text", " olmalıdır."); }
                if (el.max !== "" && n > parseFloat(el.max)) { return etiket + ltuText("MustBeAtMost", " en fazla ") + el.max + ltuText("Text2", " olabilir."); }
                return null;
            });
        }
        if (!kural && el.type === "email") {
            kurallar.push(function (v) {
                var t = trimx(v);
                if (!t) { return null; }
                if (!EPOSTA_RE.test(t)) { return ltuText("EnterAValidEmailAddress", "Geçerli bir e-posta adresi girin."); }
                return null;
            });
        }

        // 5) GENEL UZUNLUK (kural kendi mesajını vermediyse)
        if (!kural) {
            kurallar.push(function (v) {
                var t = trimx(v);
                if (!t) { return null; }
                if (min && t.length < parseInt(min, 10)) { return etiket + ltuText("MustBeAtLeast", " en az ") + min + ltuText("CharactersLong", " karakter olmalıdır."); }
                if (max && t.length > parseInt(max, 10)) { return etiket + ltuText("MustBeAtMost", " en fazla ") + max + ltuText("CharactersLong2", " karakter olabilir."); }
                return null;
            });
        }

        // 6) İLİŞKİSEL: eşleşme (ör. Yeni Şifre / Yeni Şifre Tekrar)
        var eslesir = $alan.data("ydcuEslesir");
        if (eslesir) {
            kurallar.push(function (v) {
                var $hedef = $(eslesir);
                if ($hedef.length === 0) { return null; }
                if (String(v) !== String($hedef.val())) { return $alan.data("ydcuEslesirMesaj") || ltuText("TheFieldsDoNotMatch", "Alanlar birbiriyle eşleşmiyor."); }
                return null;
            });
        }

        // 7) İLİŞKİSEL: tarih sırası (bitiş >= başlangıç)
        var sonra = $alan.data("ydcuSonra");
        if (sonra) {
            kurallar.push(function (v) {
                var t = tarihParse(v);
                var b = tarihParse($(sonra).val());
                if (!t || !b) { return null; }
                if (t.getTime() < b.getTime()) {
                    return $alan.data("ydcuSonraMesaj") || (etiket + ltuText("CannotBeBeforeTheStartDate", ", başlangıç tarihinden önce olamaz."));
                }
                return null;
            });
        }

        // 8) İLİŞKİSEL: sayısal alt sınır başka alandan
        var enAz = $alan.data("ydcuEnAzAlan");
        if (enAz) {
            kurallar.push(function (v) {
                var n = parseFloat(trimx(v).replace(",", "."));
                var r = parseFloat($(enAz).val());
                if (isNaN(n) || isNaN(r)) { return null; }
                if (n < r) { return $alan.data("ydcuEnAzAlanMesaj") || (etiket + ltuText("CannotBeLessThanThisField", " bu alandan küçük olamaz.")); }
                return null;
            });
        }

        return kurallar;
    }

    // -----------------------------------------------------------------
    // İpucu (canlı gerekçe) elemanını bul/oluştur
    // -----------------------------------------------------------------
    function ipucuEleman($alan) {
        var $grup = $alan.closest(".form-group");
        var kapsam = $grup.length ? $grup : $alan.parent();
        var $ip = kapsam.children(".ydcu-alan-ipucu").first();
        if ($ip.length === 0) {
            $ip = $('<div class="ydcu-alan-ipucu" aria-live="polite"></div>');
            kapsam.append($ip);
        }
        return $ip;
    }

    function durumUygula($alan, hata, sessiz) {
        var $ip = ipucuEleman($alan);
        var dokunuldu = $alan.data("ydcuKirli") === true;
        var doluMu = trimx($alan.val()).length > 0;

        if (hata) {
            $alan.removeClass("ydcu-gecerli").addClass("ydcu-gecersiz").attr("aria-invalid", "true");
            if (!sessiz || dokunuldu) {
                $ip.removeClass("basari").addClass("hata").text(hata);
            } else {
                // Henüz dokunulmadıysa sessizce; eski bir hata izi varsa temizle
                $ip.removeClass("hata basari").text("");
            }
            return false;
        }

        // GEÇERLİ DEĞER: tüm hata izlerini (rozet + metin + CSS) anında kaldır.
        $alan.removeClass("ydcu-gecersiz").attr("aria-invalid", "false");

        var basariMetin = $alan.data("ydcuBasariMetin");
        if (doluMu && dokunuldu) {
            $alan.addClass("ydcu-gecerli");
            if (basariMetin) {
                $ip.removeClass("hata").addClass("basari").text(basariMetin);
            } else {
                $ip.removeClass("hata basari").text("");
            }
        } else {
            // Alan boş ya da henüz dokunulmamış: nötr durum, hiçbir işaret gösterme
            $alan.removeClass("ydcu-gecerli");
            $ip.removeClass("hata basari").text("");
        }
        return true;
    }

    function alanDogrula($alan, sessiz) {
        if ($alan.prop("disabled")) { return true; }
        var kurallar = kurallariTopla($alan);
        var v = $alan.val();
        var hata = null;
        for (var i = 0; i < kurallar.length; i++) {
            hata = kurallar[i](v, $alan);
            if (hata) { break; }
        }
        return durumUygula($alan, hata, sessiz);
    }

    function alanlar($form) {
        return $form.find("input, select, textarea").filter(function () {
            var el = this;
            if (el.type === "hidden" || el.type === "submit" || el.type === "button" || el.type === "reset" || el.type === "file") { return false; }
            if ($(el).closest("[data-ydcu-atla]").length) { return false; }
            return true;
        });
    }

    function formGecerliMi($form, odakla) {
        var ilkHatali = null;
        alanlar($form).each(function () {
            var $a = $(this);
            $a.data("ydcuKirli", true);
            if (!alanDogrula($a, false) && !ilkHatali) { ilkHatali = $a; }
        });
        if (ilkHatali && odakla !== false) {
            try {
                ilkHatali[0].scrollIntoView({ behavior: "smooth", block: "center" });
            } catch (e) {
                ilkHatali[0].scrollIntoView();
            }
            setTimeout(function () { try { ilkHatali.trigger("focus"); } catch (e2) { } }, 60);
        }
        return ilkHatali === null;
    }

    function formBagla(form) {
        var $form = $(form);
        if ($form.data("ydcuBagli")) { return; }
        $form.data("ydcuBagli", true);

        var $alanlar = alanlar($form);

        $alanlar.on("blur.ydcu", function () {
            $(this).data("ydcuKirli", true);
            alanDogrula($(this), false);
        });

        $alanlar.on("input.ydcu change.ydcu", function () {
            var $a = $(this);

            // MERKEZİ: Sunucudan gelen (MVC) hata mesajını da kullanıcı yazmaya
            // başlayınca temizle — böylece her view'da ayrı yama gerekmez.
            var isim = $a.attr("name");
            if (isim) {
                $form.find('span[data-valmsg-for="' + isim + '"]')
                    .text("")
                    .removeClass("field-validation-error")
                    .addClass("field-validation-valid");
                $a.removeClass("input-validation-error");
            }

            // İlk temastan (blur) önce sessiz: yalnızca zaten hata gösteriliyorsa canlı düzelt
            var sessiz = $a.data("ydcuKirli") !== true;
            alanDogrula($a, sessiz);
            // İlişkili alanları da tazele (şifre tekrarı, tarih ikilisi, alt sınır)
            var id = $a.attr("id");
            if (id) {
                $form.find("[data-ydcu-eslesir='#" + id + "'], [data-ydcu-sonra='#" + id + "'], [data-ydcu-en-az-alan='#" + id + "']").each(function () {
                    if ($(this).data("ydcuKirli") === true) { alanDogrula($(this), false); }
                });
            }
        });

        $form.on("submit.ydcu", function (e) {
            if (!formGecerliMi($form, true)) {
                e.preventDefault();
                e.stopImmediatePropagation();
                if (App && App.bildirimGoster) {
                    App.bildirimGoster(ltuText("TheFormCouldNotBeSubmittedCorrectThe", "Form gönderilemedi: lütfen işaretli alanları düzeltin."), "warning");
                }
                return false;
            }
        });
    }

    function baslat(kapsam) {
        var $k = kapsam ? $(kapsam) : $(document);
        $k.find("form[data-ydcu-dogrula]").each(function () { formBagla(this); });
    }

    return {
        baslat: baslat,
        formBagla: formBagla,
        alanDogrula: alanDogrula,
        formGecerliMi: formGecerliMi,
        tcKimlikGecerli: tcKimlikGecerli
    };
})();


$(function () {
    App._stickyBaslikOffsetGuncelle();
    App.Dogrulama.baslat();
});
$(window).on("resize", function () { App._stickyBaslikOffsetGuncelle(); });

// Modal stacking context fix (backdrop altında kalma sorununu çözer)
$(document).on('show.bs.modal', '.modal', function () {
    $(this).appendTo('body');
});