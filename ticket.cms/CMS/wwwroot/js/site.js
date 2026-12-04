(function ($) {
    if (!$) {
        console.error("jQuery chưa được load. Vui lòng kiểm tra lại thứ tự các script.");
        return;
    }
    /**
     * Hàm loading()
     * Hiệu ứng: Disable button, đổi icon spinner và lưu lại text cũ
     */
    $.fn.loading = function (message) {
        return this.each(function () {
            const btn = $(this);
            const originalText = btn.html();
            if (message === undefined || message === null || message === '') {
                message = "Đang xử lý...";
            }
            btn.data('original-text', originalText);
            btn.prop('disabled', true).addClass("disabled")
                .html(`<i class="fas fa-spinner fa-spin mr-2"></i>${message}`);
        });
    };

    /**
     * Hàm unloading()
     * Hiệu ứng: Enable button và khôi phục lại text cũ từ data
     */
    $.fn.unloading = function () {
        return this.each(function () {
            const btn = $(this);
            const originalText = btn.data('original-text');
            if (originalText !== undefined) {
                btn.prop('disabled', false).removeClass("disabled").html(originalText);
            } else {
                btn.prop('disabled', false).removeClass("disabled");
            }
        });
    };

    /**
     * Tự động gán Custom Placeholder cho các ô Search của Select2 toàn hệ thống
     */
    $(document).on('select2:open', '.select2', function () {
        var labelText = $(this).closest('div').find('label').text().trim().toLowerCase();
        if(labelText) {
            setTimeout(function() {
                $('.select2-container--open .select2-search__field').attr('placeholder', 'Tìm kiếm nhanh ' + labelText + '...');
            }, 10);
        }
    });

})(typeof jQuery !== 'undefined' ? jQuery : null);