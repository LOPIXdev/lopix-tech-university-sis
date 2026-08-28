// =====================================================================
// YDÇÜ OBS (OBSbbs) — ORTAK AJAX, TOAST VE MODAL ALTYAPISI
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
    // -------------------------------------------------------------
    onayModal: function (baslik, mesaj, onayCallback) {
        var $modal = $('#ortakOnayModal');
        if ($modal.length === 0) { return; }

        $('#onayModalBaslik').text(baslik || 'İşlem Onayı');
        $('#onayModalMesaj').text(mesaj || 'Bu işlemi gerçekleştirmek istediğinize emin misiniz?');

        $('#btnOnayIslemi').off('click').on('click', function (e) {
            e.preventDefault();
            $modal.modal('hide');
            if (onayCallback && typeof onayCallback === 'function') {
                onayCallback();
            }
        });

        $modal.modal('show');
    },

    // -------------------------------------------------------------
    // Mini Sidebar & Mobil Çekmece Motoru
    // -------------------------------------------------------------
    _sidebarBaslat: function () {
        // 1. Masaüstünde kayıtlı mini durumunu uygula
        if (window.innerWidth >= 992 && localStorage.getItem('ydcu_sidebar_mini') === 'true') {
            $('body').addClass('sidebar-mini');
        }

        // 2. Masaüstü Mini Buton (<) Tıklaması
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

        // 3. Topbar Üç Çizgili Mobil Buton (#sidebarMobilToggle) Tıklaması
        $(document).on('click', '#sidebarMobilToggle, .topbar-mobil-btn', function (e) {
            e.preventDefault();
            e.stopPropagation();
            $('body').toggleClass('sidebar-mobil-ac');
        });

        // 4. Karartma Katmanı (Overlay) veya Menü Linkine Tıklanınca Kapat
        $(document).on('click', '#sidebarOverlay, .sidebar-overlay, #sidebarKapatBtn, .sidebar-nav a', function () {
            if (window.innerWidth < 992) {
                $('body').removeClass('sidebar-mobil-ac');
            }
        });

        // 5. ESC Tuşuna Basılınca Kapat
        $(document).on('keydown', function (e) {
            if (e.key === 'Escape' && $('body').hasClass('sidebar-mobil-ac')) {
                $('body').removeClass('sidebar-mobil-ac');
            }
        });

        // 6. Ekran Masaüstüne Büyütülürse Mobil Kilidi Sıfırla
        $(window).on('resize', function () {
            if (window.innerWidth >= 992) {
                $('body').removeClass('sidebar-mobil-ac');
            }
        });
    }
};

$(function () {
    App._sidebarBaslat();
});