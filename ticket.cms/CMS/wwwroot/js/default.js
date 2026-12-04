// Gửi token cho các thao tác lưu dữ liệu rạp, show và liên hệ.
$.ajaxPrefilter(function (options, originalOptions, xhr) {
    if ((options.type || 'GET').toUpperCase() !== 'POST') return;
    const target = new URL(options.url, document.baseURI);
    const root = new URL(UrlRoot, document.baseURI);
    if (target.origin !== root.origin || !target.pathname.startsWith(root.pathname)) return;
    const route = target.pathname.slice(root.pathname.length);
    if (!/^(SystemManage\/(HallManage_(Insert|Update|Delete|ChangeStatus|UpdateSeatCoordinates)|Contact_Update|ContactSubmission_(UpdateStatus|Delete))|Show\/(InsertShow|UpdateShow|DeleteShow|ChangeStatus)|Schedule\/(SaveDataSchedule|SaveDataScheduleStep2|DeleteSchedule|ChangeStatus|LockSeats)|User\/UserManager_(Insert|SaveUpdate|ChangeStatus|Delete|ResetPassword|BatchUpdateLimit)|Ticket\/RevokeTicketLocal)$/i.test(route)) return;
    const token = document.querySelector('#cmsMutationToken input[name="__RequestVerificationToken"]');
    if (token) xhr.setRequestHeader('X-CSRF-TOKEN', token.value);
});

$(document).ready(function () {

    NProgress.configure({
        showSpinner: false, // Tắt vòng xoay tròn
        trickleSpeed: 200   // Tốc độ tăng trưởng thanh bar
    });

    // 2. Thiết lập Global AJAX Events
    $(document).on({
        ajaxStart: function () {
            NProgress.start();
        },
        ajaxStop: function () {
            NProgress.done();
            setTimeout(function () {
                $('form').each(function () {
                    setupDynamicForm(this);
                });
            }, 200);
        },
        ajaxError: function () {
            NProgress.done();
        }
    });

    // 1. THIẾT LẬP CẤU HÌNH MẶC ĐỊNH TOÀN CỤC (GLOBAL DEFAULTS)
    $.extend(true, $.fn.datetimepicker.Constructor.Default, {
        keepOpen: true,
        icons: {
            time: 'far fa-clock',
            date: 'far fa-calendar-alt',
            up: 'fas fa-chevron-up',
            down: 'fas fa-chevron-down',
            previous: 'fas fa-chevron-left',
            next: 'fas fa-chevron-right',
            today: 'fas fa-crosshairs',
            clear: 'far fa-trash-alt',
            close: 'fas fa-times'
        }
    });



    // 1. Cấu hình mặc định cho tất cả các Form
    if ($.validator) {
        $.validator.setDefaults({
            highlight: function (element) {
                $(element).addClass('is-invalid').removeClass('is-valid');
            },
            unhighlight: function (element) {
                $(element).removeClass('is-invalid').addClass('is-valid');
            },
            errorElement: 'span',
            errorPlacement: function (error, element) {

                error.addClass('invalid-feedback');
                // Tìm .form-group gần nhất để chèn thông báo lỗi vào cuối
                element.closest('.form-group').append(error);
            },
            onfocusout: function (element) {
                if ($(element).attr('name')) {
                    $(element).valid(); // Ép kiểm tra khi click ra ngoài
                }
            },
            onkeyup: function (element) {
                if ($(element).attr('name')) {
                    $(element).valid(); // Ép kiểm tra ngay khi đang gõ
                }
            },
        });
    }

    // 2. Tự động bắt sự kiện keyup/blur cho mọi form hiện có và sẽ có (Event Delegation)
    $(document).on('keyup blur change', 'form input, form select, form textarea', function () {
        var $form = $(this).closest('form');

        // Kiểm tra xem form này có được cấu hình validate không
        if ($form.data('validator')) {
            if ($form.validate().element($(this))) {
                $(this).addClass('is-valid').removeClass('is-invalid');
            } else {
                $(this).addClass('is-invalid').removeClass('is-valid');
            }
        }
    });
    setTimeout(function () {
        $('form').each(function () {
            setupDynamicForm(this);
        });
    }, 200);

    //  summernote default options
    (function ($) {
        if (!$.fn.summernote) return;

        // 1. Lưu lại hàm summernote gốc của thư viện
        var originalSummernote = $.fn.summernote;

        // 2. Định nghĩa lại hàm summernote
        $.fn.summernote = function () {
            var args = arguments;
            var options = args[0];

            // 3. Nếu lệnh là khởi tạo (không có tham số, hoặc tham số là object)
            if (args.length === 0 || typeof options === 'object') {
                options = options || {};

                // => BẮT ĐẦU: TẠO CUSTOM BUTTON MEDIA MANAGER
                options.buttons = options.buttons || {};
                options.buttons.mediaManager = function (context) {
                    var ui = $.summernote.ui;
                    var button = ui.button({
                        contents: '<i class="note-icon-picture"></i>',
                        tooltip: 'Thư viện Media',
                        click: function (e) {
                            e.preventDefault();
                            if (typeof GlobalMediaManager !== 'undefined') {
                                context.invoke('editor.saveRange'); // Lưu vị trí con trỏ
                                GlobalMediaManager.openModal(context);
                            } else {
                                console.error('GlobalMediaManager not found.');
                            }
                        }
                    });
                    return button.render();
                };

                // Thay thế nút 'picture' thành 'mediaManager' trong toolbar hiện tại
                if (options.toolbar) {
                    for (var i = 0; i < options.toolbar.length; i++) {
                        var group = options.toolbar[i];
                        if (group && group.length > 1 && Array.isArray(group[1])) {
                            var picIndex = group[1].indexOf('picture');
                            if (picIndex > -1) {
                                group[1][picIndex] = 'mediaManager';
                            }
                        }
                    }
                } else {
                    // Cấu hình Toolbar mặc định nếu dev không ghi cụ thể
                    options.toolbar = [
                        ['style', ['style']],
                        ['font', ['bold', 'underline', 'clear']],
                        ['fontname', ['fontname']],
                        ['color', ['color']],
                        ['para', ['ul', 'ol', 'paragraph']],
                        ['table', ['table']],
                        ['insert', ['link', 'mediaManager', 'video']],
                        ['view', ['fullscreen', 'codeview', 'help']]
                    ];
                }
                // <= KẾT THÚC: TẠO CUSTOM BUTTON MEDIA MANAGER

                options.callbacks = options.callbacks || {};

                if (this.attr('data-text-only') === 'true') {
                    // Mô tả show chỉ giữ định dạng văn bản, không tải ảnh.
                    options.callbacks.onImageUpload = function () {};
                    options.callbacks.onPaste = function (event) {
                        const clipboard = (event.originalEvent || event).clipboardData;
                        if (!clipboard) { event.preventDefault(); return; }
                        event.preventDefault();
                        const template = document.createElement('template');
                        template.innerHTML = clipboard.getData('text/html');
                        if (template.innerHTML) {
                            template.content.querySelectorAll('img, picture, source, video, audio, iframe, object, embed, svg, canvas, style, link').forEach(node => node.remove());
                            template.content.querySelectorAll('*').forEach(node => {
                                ['background', 'poster', 'src', 'srcset'].forEach(attribute => node.removeAttribute(attribute));
                                Array.from(node.style || []).forEach(property => {
                                    if (/(?:url|image|image-set|gradient|cross-fade)\s*\(/i.test(node.style.getPropertyValue(property))) node.style.removeProperty(property);
                                });
                            });
                            $(this).summernote('pasteHTML', template.innerHTML);
                        } else {
                            $(this).summernote('insertText', clipboard.getData('text/plain'));
                        }
                    };
                    args[0] = options;
                    return originalSummernote.apply(this, args);
                }

                // Lưu lại hàm onImageUpload cũ (nếu có) để không làm mất logic riêng của trang
                var localOnImageUpload = options.callbacks.onImageUpload;
                var localOnPaste = options.callbacks.onPaste;

                // 4. Tiêm logic Upload vào toàn cục (nếu quản trị viên kéo thả ảnh)
                options.callbacks.onImageUpload = function (files) {
                    // Gọi hàm upload dùng chung của bạn
                    if (typeof uploadImageToS3 === 'function' && files && files.length) {
                        for (var i = 0; i < files.length; i++) {
                            uploadImageToS3(files[i], $(this));
                        }
                    }

                    if (typeof localOnImageUpload === 'function') {
                        localOnImageUpload.apply(this, arguments);
                    }
                };

                // 5. Ảnh copy từ Word thường đi qua clipboard/paste, không đi qua onImageUpload.
                // Sau khi Summernote paste nội dung xong, upload các ảnh inline base64/blob và thay bằng URL server.
                options.callbacks.onPaste = function (e) {
                    var editor = $(this);

                    if (typeof localOnPaste === 'function') {
                        localOnPaste.apply(this, arguments);
                    }

                    if (typeof uploadPastedSummernoteImages === 'function') {
                        setTimeout(function () {
                            uploadPastedSummernoteImages(editor, e);
                        }, 100);
                    }
                };

                args[0] = options; // Cập nhật lại args
            }

            // 5. Gọi lại hàm gốc với cấu hình đã được "tiêm"
            return originalSummernote.apply(this, args);
        };
    })(jQuery);

    // === XỬ LÝ MODAL LỒNG (STACKED MODALS) cho Bootstrap 4 ===
    // Giải quyết 4 vấn đề khi mở modal con bên trong modal cha:
    //   1. DOM nesting: modal con nằm trong stacking context của modal cha → appendTo('body')
    //   2. z-index: modal con + backdrop phải nằm trên modal cha
    //   3. enforceFocus: BS4 giữ focus trong modal, chặn tương tác modal con → override
    //   4. body.modal-open: phải giữ khi đóng modal con mà modal cha vẫn mở

    // Lưu lại enforceFocus gốc của Bootstrap 4 để khôi phục sau
    var _origEnforceFocus = $.fn.modal.Constructor.prototype._enforceFocus ||
                            $.fn.modal.Constructor.prototype.enforceFocus;

    $(document).on('show.bs.modal', '.modal', function (e) {
        if (e.target !== this) return;

        var $thisModal = $(this);
        var $parentModal = $thisModal.parent().closest('.modal');

        // Nếu modal này đang nằm trong DOM của 1 modal khác → di chuyển ra <body>
        if ($parentModal.length > 0) {
            // Lưu lại vị trí cũ bằng 1 thẻ placeholder tàng hình để khôi phục sau khi đóng
            var $placeholder = $('<div class="modal-placeholder" style="display:none;"></div>');
            $placeholder.insertAfter($thisModal);
            $thisModal.data('modal-placeholder', $placeholder);

            $thisModal.appendTo('body');
        }

        // Tính z-index dựa trên số modal đang hiển thị
        var zIndex = 1050 + (10 * $('.modal.show').length);
        $thisModal.css('z-index', zIndex);

        setTimeout(function () {
            // Gán z-index cho backdrop mới nhất (chưa được đánh dấu 'modal-stack')
            $('.modal-backdrop').not('.modal-stack')
                .css('z-index', zIndex - 1)
                .addClass('modal-stack');
        }, 0);
    });

    // Override enforceFocus để cho phép modal con nhận focus khi có nhiều modal mở
    $(document).on('shown.bs.modal', '.modal', function (e) {
        if (e.target !== this) return;

        // Khi có nhiều hơn 1 modal mở, vô hiệu hóa enforceFocus
        // để modal trên cùng có thể nhận tương tác
        if ($('.modal.show').length > 1) {
            // Tạm thời vô hiệu hóa enforceFocus cho tất cả modal đang mở
            $.fn.modal.Constructor.prototype._enforceFocus = function () {};
            if ($.fn.modal.Constructor.prototype.enforceFocus) {
                $.fn.modal.Constructor.prototype.enforceFocus = function () {};
            }
        }
    });

    // Khi đóng modal con:
    //   - Giữ body.modal-open nếu còn modal cha
    //   - Khôi phục enforceFocus nếu chỉ còn 1 modal
    $(document).on('hidden.bs.modal', '.modal', function (e) {
        if (e.target !== this) return;

        var $thisModal = $(this);
        
        // Trả modal về lại vị trí cũ trong DOM (nếu trước đó đã bị append ra body)
        var $placeholder = $thisModal.data('modal-placeholder');
        if ($placeholder && $placeholder.length) {
            $thisModal.insertBefore($placeholder);
            $placeholder.remove();
            $thisModal.removeData('modal-placeholder');
        }

        var remainingCount = $('.modal.show').length;

        if (remainingCount > 0) {
            $('body').addClass('modal-open');
            // Khôi phục padding-right cho scrollbar nếu cần
            var scrollbarWidth = window.innerWidth - document.documentElement.clientWidth;
            if (scrollbarWidth > 0) {
                $('body').css('padding-right', scrollbarWidth + 'px');
            }
        }

        // Nếu chỉ còn 1 modal (hoặc 0), khôi phục enforceFocus gốc
        if (remainingCount <= 1 && _origEnforceFocus) {
            $.fn.modal.Constructor.prototype._enforceFocus = _origEnforceFocus;
            if ($.fn.modal.Constructor.prototype.enforceFocus) {
                $.fn.modal.Constructor.prototype.enforceFocus = _origEnforceFocus;
            }
        }
    });
});
function getClipboardImageFiles(e) {
    var originalEvent = e && (e.originalEvent || e);
    var clipboardData = originalEvent && originalEvent.clipboardData;
    var files = [];

    if (!clipboardData || !clipboardData.items) return files;

    for (var i = 0; i < clipboardData.items.length; i++) {
        var item = clipboardData.items[i];
        if (item.kind === 'file' && item.type && item.type.indexOf('image/') === 0) {
            var file = item.getAsFile();
            if (file) files.push(file);
        }
    }

    return files;
}

function imageSrcToFile(src, index) {
    return Promise.resolve().then(function () {
        if (src.indexOf('blob:') === 0) {
            return fetch(src).then(function (res) {
                if (!res.ok) throw new Error('Cannot read pasted image.');
                return res.blob();
            });
        }

        var match = /^data:(image\/(?:png|jpeg|webp));base64,([A-Za-z0-9+/]*={0,2})$/i.exec(src);
        if (!match) throw new Error('Unsupported pasted image format or source.');

        var binary = atob(match[2]);
        var bytes = new Uint8Array(binary.length);
        for (var i = 0; i < binary.length; i++) {
            bytes[i] = binary.charCodeAt(i);
        }
        return new Blob([bytes], { type: match[1].toLowerCase() });
    }).then(function (blob) {
        // Naming follows the source MIME; the CDN still validates the actual bytes.
        var extension;
        switch (blob.type.toLowerCase()) {
            case 'image/png': extension = '.png'; break;
            case 'image/jpeg': extension = '.jpg'; break;
            case 'image/webp': extension = '.webp'; break;
            default: throw new Error('Unsupported pasted image format.');
        }
        if (!blob.size) throw new Error('Empty pasted image.');

        var fileName = 'pasted-image-' + (index + 1) + extension;
        try {
            return new File([blob], fileName, { type: blob.type });
        } catch (e) {
            blob.name = fileName;
            return blob;
        }
    });
}

function uploadPastedSummernoteImages(editor, pasteEvent) {
    var $noteEditor = editor.next('.note-editor');
    var $editable = $noteEditor.find('.note-editable');
    var handledImage = false;

    $editable.find('img').each(function (index) {
        var $image = $(this);
        var src = $image.attr('src') || '';

        if ($image.data('uploading') || (src.indexOf('data:image/') !== 0 && src.indexOf('blob:') !== 0)) {
            return;
        }

        handledImage = true;
        $image.data('uploading', true);

        imageSrcToFile(src, index)
            .then(function (file) {
                uploadImageToS3(file, editor, $image);
            })
            .catch(function (err) {
                $image.removeData('uploading');
                console.error('Không thể xử lý ảnh paste:', err);
            });
    });

    var clipboardFiles = getClipboardImageFiles(pasteEvent);
    for (var i = 0; i < clipboardFiles.length; i++) {
        var $wordImage = $editable.find('img[src^="file:"]').eq(i);

        if ($wordImage.length) {
            handledImage = true;
            uploadImageToS3(clipboardFiles[i], editor, $wordImage);
        } else if (!handledImage) {
            uploadImageToS3(clipboardFiles[i], editor);
        }
    }
}

var summernoteImageUploadCount = 0;
var summernoteImageUploadFailed = false;

function beginSummernoteImageUpload() {
    summernoteImageUploadCount++;

    if (summernoteImageUploadCount === 1) {
        Swal.fire({ title: 'Đang tải lên...', allowOutsideClick: false, didOpen: () => { Swal.showLoading(); } });
    }
}

function endSummernoteImageUpload() {
    summernoteImageUploadCount = Math.max(summernoteImageUploadCount - 1, 0);

    if (summernoteImageUploadCount === 0) {
        Swal.close();

        if (summernoteImageUploadFailed) {
            summernoteImageUploadFailed = false;
            Swal.fire('Lỗi', 'Không thể tải lên một hoặc nhiều ảnh từ bộ nhớ đệm', 'error');
        }
    }
}

function uploadImageToS3(file, editor, imageElement) {
    if (!file || !file.type || file.type.indexOf('image/') !== 0) return;

    let data = new FormData();
    data.append("File", file, file.name || 'pasted-image.png');
    data.append("FilePath", "CMS-Editor"); // Lưu chung thư mục quản lý ảnh

    // Hiển thị loading trong quá trình người dùng paste hình nặng
    beginSummernoteImageUpload();

    $.ajax({
        data: data,
        type: "POST",
        url: UrlRoot + "MediaManager/AjaxUpload",
        cache: false,
        contentType: false,
        processData: false,
        success: function (res) {
            if (res && res.Status && res.Extend) {
                // Sau khi server upload xong và trả về link S3 từ thuộc tính Extend
                if (imageElement && imageElement.length) {
                    imageElement.attr('src', res.Extend);
                    imageElement.removeAttr('data-filename');
                    imageElement.removeData('uploading');
                } else {
                    editor.summernote('insertImage', res.Extend);
                }
            } else {
                if (imageElement && imageElement.length) {
                    imageElement.removeData('uploading');
                }
                summernoteImageUploadFailed = true;
            }
        },
        error: function (data) {
            if (imageElement && imageElement.length) {
                imageElement.removeData('uploading');
            }
            summernoteImageUploadFailed = true;
            console.error("Upload thất bại:", data);
        },
        complete: function () {
            endSummernoteImageUpload();
        }
    });
}

function setupDynamicForm(formSelector) {
    var $currentForm = $(formSelector);
    if (!$currentForm.length) return;

    // 1. Tự động append thẻ span validation nếu chưa có
    $currentForm.find('input[data-val="true"], select[data-val="true"], textarea[data-val="true"]').each(function () {
        var fieldName = $(this).attr('name');
        if ($currentForm.find('span[data-valmsg-for="' + fieldName + '"]').length === 0) {
            var errorSpan = $('<span class="invalid-feedback d-block" data-valmsg-for="' + fieldName + '" data-valmsg-replace="true"></span>');
            $(this).closest('.form-group').append(errorSpan);
        }
    });

    // 2. Kích hoạt Unobtrusive Validation cho form mới
    if ($.validator && $.validator.unobtrusive) {
        $.validator.unobtrusive.parse($currentForm);
    }
}

/* === GLOBAL MEDIA MANAGER CHO SUMMERNOTE === */
var GlobalMediaManager = {
    openModal: function (editorContext) {
        if ($('#mediaManagerModal').length === 0) {
            $.get(UrlRoot + 'MediaManager/GetManagerModal', function (html) {
                $('body').append(html);
                MediaManager.init(editorContext);
            });
        } else {
            MediaManager.init(editorContext);
        }
    }
};
