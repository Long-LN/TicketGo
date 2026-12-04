(function ($) {
    'use strict';
    $(function () {
        var form = $('#about-form');
        if (!form.length) { return; }
        var editor = $('#about-content');
        var button = $('#about-save');
        var notice = $('#about-notice');
        var canUpdate = form.attr('data-can-update') === 'true';
        var saving = false;
        var dirty = false;
        editor.summernote({ height: 400, lang: 'vi-VN', callbacks: {
            onChange: function () { dirty = true; }
        } });
        if (!canUpdate) { editor.summernote('disable'); }
        form.on('submit', function (event) {
            event.preventDefault();
            if (!canUpdate || saving) { return; }
            if (typeof summernoteImageUploadCount !== 'undefined' && summernoteImageUploadCount > 0) {
                notice.removeClass('text-success').addClass('text-danger').text('Vui lòng chờ tải ảnh hoàn tất.');
                return;
            }
            if (editor.summernote('codeview.isActivated')) { editor.summernote('codeview.deactivate'); }
            var content = editor.summernote('isEmpty') ? '' : editor.summernote('code');
            saving = true;
            button.prop('disabled', true);
            editor.summernote('disable');
            notice.removeClass('text-danger text-success').text('Đang lưu…');
            $.ajax({ url: form.attr('action'), type: 'POST', dataType: 'json', data: {
                ContentHTML: content,
                __RequestVerificationToken: form.find('[name="__RequestVerificationToken"]').val()
            }, success: function (response) {
                if (response && response.ResponseCode === 1) {
                    dirty = false;
                    notice.addClass('text-success').text('Đã lưu nội dung giới thiệu.');
                } else {
                    notice.addClass('text-danger').text(response && response.Description || 'Không lưu được nội dung. Bản đang soạn vẫn được giữ.');
                }
            }, error: function () {
                notice.addClass('text-danger').text('Chưa xác nhận được kết quả lưu. Bản đang soạn vẫn được giữ; hãy kiểm tra trước khi thử lại.');
            }, complete: function () {
                saving = false;
                button.prop('disabled', false);
                editor.summernote('enable');
            } });
        });
        $(window).on('beforeunload', function (event) {
            if (canUpdate && (dirty || saving)) { event.preventDefault(); event.originalEvent.returnValue = ''; }
        });
    });
})(jQuery);
