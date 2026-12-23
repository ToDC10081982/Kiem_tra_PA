/*
 * site-shared.js
 * Ham dung chung cho toan he thong KiemTraPA:
 *   - showToast(message, type, timeoutMs)
 *   - showLoading() / hideLoading()  (toggle class .show tren #loadingOverlay)
 *   - ajaxPostCoToken(url, data)     (POST kem AntiForgeryToken, tu dong hien/an loading)
 *
 * CAC AGENT KHAC GOI LAI CAC HAM NAY, KHONG duoc dinh nghia lai showToast/
 * loadingOverlay rieng trong view/module cua minh.
 */
(function (window, $) {
    'use strict';

    var TOAST_TIMEOUT = {
        success: 5000,
        error: 180000,
        warning: 180000,
        info: 5000
    };

    var TOAST_ICON = {
        success: 'bi-check-circle-fill',
        error: 'bi-x-circle-fill',
        warning: 'bi-exclamation-triangle-fill',
        info: 'bi-info-circle-fill'
    };

    /** Thoat ky tu HTML dac biet (chong XSS khi noi chuoi vao HTML). */
    function escapeHtml(s) {
        if (s === null || s === undefined) return '';
        return String(s).replace(/[&<>"'`]/g, function (c) {
            return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;', '`': '&#96;' }[c];
        });
    }

    /** Render DataTables: thoat HTML khi hien thi, giu nguyen du lieu goc cho sap xep/tim kiem. */
    function dtText(data, type) {
        return type === 'display' ? escapeHtml(data) : data;
    }

    /**
     * Hien thi toast thong bao.
     * @param {string} message Noi dung thong bao (co the chua HTML don gian).
     * @param {string} type 'success' | 'error' | 'warning' | 'info'
     * @param {number} [timeoutMs] Thoi gian tu dong an (ms). Neu khong truyen, dung
     *                 mac dinh: success/info = 5000ms, error/warning = 180000ms.
     */
    function showToast(message, type, timeoutMs) {
        type = (type && TOAST_TIMEOUT.hasOwnProperty(type)) ? type : 'info';
        var timeout = (typeof timeoutMs === 'number' && timeoutMs > 0) ? timeoutMs : TOAST_TIMEOUT[type];

        var $container = $('#toastContainer');
        if ($container.length === 0) {
            // Khong co container (view quen nhung khong nen xay ra vi _Layout da co san)
            $container = $('<div id="toastContainer" class="toast-container position-fixed top-0 end-0 p-3" style="z-index: 1080;"></div>').appendTo('body');
        }

        var toastClass = 'text-bg-' + (type === 'error' ? 'danger' : type);
        var icon = TOAST_ICON[type] || TOAST_ICON.info;

        var $toast = $(
            '<div class="toast align-items-center ' + toastClass + ' border-0" role="alert" aria-live="assertive" aria-atomic="true">' +
            '  <div class="d-flex">' +
            '    <div class="toast-body"><i class="bi ' + escapeHtml(icon) + ' me-2"></i><span class="toast-msg"></span></div>' +
            '    <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Đóng"></button>' +
            '  </div>' +
            '</div>'
        );

        $toast.find('.toast-msg').text(message == null ? '' : String(message));
        $container.append($toast);

        var toastEl = $toast.get(0);
        if (window.bootstrap && window.bootstrap.Toast) {
            var bsToast = new window.bootstrap.Toast(toastEl, { delay: timeout, autohide: true });
            bsToast.show();
            toastEl.addEventListener('hidden.bs.toast', function () {
                $toast.remove();
            });
        } else {
            // Fallback khi chua load Bootstrap JS (khong nen xay ra, _Layout da nhung CDN)
            $toast.show();
            window.setTimeout(function () { $toast.remove(); }, timeout);
        }
    }

    /** Hien overlay loading toan trang (dung class .show, KHONG dung .active). */
    function showLoading() {
        $('#loadingOverlay').addClass('show');
    }

    /** An overlay loading toan trang. */
    function hideLoading() {
        $('#loadingOverlay').removeClass('show');
    }

    /** Lay gia tri AntiForgeryToken hien co tren trang (tu form dau tien chua no). */
    function getAntiForgeryToken() {
        var $token = $('input[name="__RequestVerificationToken"]').first();
        return $token.length ? $token.val() : '';
    }

    /**
     * Goi $.ajax POST kem AntiForgeryToken (ca trong body va header), tu dong hien/an
     * #loadingOverlay. Tra ve jqXHR de goi .done()/.fail() nhu binh thuong.
     * @param {string} url
     * @param {object} [data] Du lieu gui len (object thuong, se duoc gui dang form data).
     * @param {object} [options] Override cac option $.ajax khac neu can.
     */
    function ajaxPostCoToken(url, data, options) {
        data = data || {};
        data.__RequestVerificationToken = getAntiForgeryToken();

        var settings = $.extend({
            url: url,
            type: 'POST',
            data: data,
            dataType: 'json',
            headers: { 'RequestVerificationToken': getAntiForgeryToken() },
            beforeSend: function () { showLoading(); },
            complete: function () { hideLoading(); }
        }, options || {});

        return $.ajax(settings);
    }

    // Gan AntiForgeryToken tu dong vao header cho MOI $.ajax POST trong he thong
    // (phong truong hop mot so module goi $.ajax truc tiep thay vi qua ajaxPostCoToken).
    $(document).ajaxSend(function (event, jqxhr, settings) {
        if (settings && settings.type && settings.type.toUpperCase() === 'POST') {
            var token = getAntiForgeryToken();
            if (token) {
                jqxhr.setRequestHeader('RequestVerificationToken', token);
            }
        }
    });

    // Export ra global scope de cac view/module khac goi duoc.
    window.escapeHtml = escapeHtml;
    window.dtText = dtText;
    window.showToast = showToast;
    window.showLoading = showLoading;
    window.hideLoading = hideLoading;
    window.ajaxPostCoToken = ajaxPostCoToken;
    window.getAntiForgeryToken = getAntiForgeryToken;

})(window, jQuery);
