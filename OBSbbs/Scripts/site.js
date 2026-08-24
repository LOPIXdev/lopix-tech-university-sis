// Ortak AJAX ve Uygulama Altyapısı
var App = {
    // 7.1.5: Dinamik Bootstrap Alert Bildirimi
    bildirimGoster: function (mesaj, tip) {
        // tip: 'success', 'danger', 'warning', 'info'
        var icon = tip === 'success' ? 'ok-sign' : (tip === 'danger' ? 'remove-sign' : 'info-sign');
        var alertHtml = '<div class="alert alert-' + tip + ' alert-dismissible fade show shadow-lg" role="alert" style="min-width: 300px; border-left: 5px solid rgba(0,0,0,0.2);">' +
            '<i class="glyphicon glyphicon-' + icon + ' mr-2"></i> <strong>' + mesaj + '</strong>' +
            '<button type="button" class="close" data-dismiss="alert" aria-label="Close">' +
            '<span aria-hidden="true">&times;</span></button></div>';

        var $alert = $(alertHtml);
        $('#alert-container').append($alert);

        // 4 saniye sonra otomatik kapanma
        setTimeout(function () {
            $alert.fadeOut(500, function () { $(this).remove(); });
        }, 4000);
    },

    // 7.1.1: Merkezi AJAX Gönderme Fonksiyonu
    ajaxGonder: function (url, data, submitButton, basariliCallback) {
        // 7.1.4: Çift tıklama koruması
        var originalBtnHtml = null;
        if (submitButton) {
            var $btn = $(submitButton);
            originalBtnHtml = $btn.html();
            $btn.prop('disabled', true).html('<i class="glyphicon glyphicon-refresh"></i> İşleniyor...');
        }

        // 7.1.2.1: Global CSRF Token'ı DOM'dan okuyup Header'a hazırlıyoruz
        var token = $('#global-csrf-token input[name="__RequestVerificationToken"]').val();

        $.ajax({
            url: url,
            type: 'POST',
            data: data,
            headers: {
                "__RequestVerificationToken": token // Token Header üzerinden gidiyor
            },
            success: function (response) {
                // İşlem bitince butonu eski haline getir
                if (submitButton) {
                    $(submitButton).prop('disabled', false).html(originalBtnHtml);
                }

                if (basariliCallback && typeof basariliCallback === "function") {
                    basariliCallback(response);
                }
            },
            error: function (xhr, status, error) {
                // Hata olsa da butonu aç
                if (submitButton) {
                    $(submitButton).prop('disabled', false).html(originalBtnHtml);
                }

                // 7.1.3.1: Session Timeout veya 401 (Yetkisiz) kontrolü
                if (xhr.status === 401 || (xhr.responseText && xhr.responseText.indexOf('Login') !== -1)) {
                    App.bildirimGoster("Oturumunuz sona erdi. Giriş sayfasına yönlendiriliyorsunuz...", "warning");
                    setTimeout(function () { window.location.href = '/Hesap/Giris'; }, 2000);
                    return;
                }

                // 7.1.3.2: HTTP 500 veya Filter'dan gelen 403 CSRF hataları
                var hataMesaji = "İşlem sırasında sunucu hatası oluştu.";
                if (xhr.responseJSON && xhr.responseJSON.Mesaj) {
                    hataMesaji = xhr.responseJSON.Mesaj; // Sunucudan kontrollü fırlatılan hata
                }

                console.error("AJAX Hatası:", error, xhr.responseText);
                App.bildirimGoster(hataMesaji, "danger");
            }
        });
    }
};