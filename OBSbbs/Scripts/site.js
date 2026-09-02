// =====================================================================
// YDÇÜ OBS (OBSbbs) — ORTAK AJAX, TOAST, MODAL VE TABLO SIRALAMA MOTORU
// =====================================================================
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
            '<button type="button" class="ydcu-toast-kapat" aria-label="Kapat">&times;</button>' +
            '</div>'
        );

        $toast.find('.ydcu-toast-metin').text(mesaj);
        $container.append($toast);

        var kapat = function () {
            $toast.addClass('cikiyor');
            setTimeout(function () { $toast.remove(); }, 220);
        };

        $toast.find('.ydcu-toast-kapat').on('click', kapat);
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
                '<path d="M21 12a9 9 0 1 1-9-9"/></svg> İşleniyor...'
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
                if (xhr.status === 401 || (xhr.responseText && xhr.responseText.indexOf('Login') !== -1)) {
                    App.bildirimGoster("Oturumunuz sona erdi. Giriş sayfasına yönlendiriliyorsunuz...", "warning");
                    setTimeout(function () { window.location.href = '/Hesap/Giris'; }, 2000);
                    return;
                }
                var hataMesaji = "İşlem sırasında sunucu hatası oluştu.";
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

        $('#onayModalBaslik').text(baslik || 'İşlem Onayı');
        $('#onayModalMesaj').text(mesaj || 'Bu işlemi gerçekleştirmek istediğinize emin misiniz?');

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
// Üst üste açılan modalların z-index'lerini otomatik ayarlar ve kapanma kilidini çözer.
$(document).on('show.bs.modal', '.modal', function () {
    var zIndex = 1040 + (10 * $('.modal:visible').length);
    $(this).css('z-index', zIndex);
    setTimeout(function () {
        $('.modal-backdrop').not('.modal-stack').css('z-index', zIndex - 1).addClass('modal-stack');
    }, 0);
});

$(document).on('hidden.bs.modal', '.modal', function () {
    if ($('.modal:visible').length > 0) {
        // Altta hala açık bir modal varsa, sayfa kilidini (modal-open) geri yükle
        setTimeout(function () {
            $('body').addClass('modal-open');
        }, 0);
    }
});