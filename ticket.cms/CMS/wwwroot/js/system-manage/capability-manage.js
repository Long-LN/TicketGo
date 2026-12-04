/**
 * CapabilityManage - Xử lý trang Quản lý năng lực và chứng chỉ: tải bảng, mở form Thêm/Sửa, upload ảnh, lưu, xóa
 */
window.CapabilityManage = {
    /**
     * Ảnh đã upload nhưng chưa bấm Lưu, theo từng ô ảnh; đóng form mà chưa lưu thì xóa các ảnh này trên S3
     */
    pendingUploads: {},

    /**
     * Tải lại các dòng của bảng năng lực
     */
    loadCapabilityData: function () {
        $.ajax({
            type: 'GET',
            url: UrlRoot + "SystemManage/CapabilityManage_Partial",
            data: { pageIndex: 1, pageSize: 100 },
            dataType: 'html',
            success: function (html) {
                $('#capability-table-body').html(html);
            },
            error: function () {
                $('#capability-table-body').html('<tr><td colspan="9" class="text-center text-danger p-4">Không thể tải dữ liệu năng lực</td></tr>');
            }
        });
    },

    /**
     * Mở form Thêm (ID = 0) hoặc Sửa năng lực trong modal; hết phiên hoặc bản ghi đã xóa thì báo lỗi
     */
    loadCapabilityInfo: function (capabilityID) {
        $.ajax({
            type: 'GET',
            url: UrlRoot + "SystemManage/CapabilityManage_Info",
            data: { capabilityID: capabilityID },
            dataType: 'html',
            success: function (html) {
                if (/<body[\s>]/i.test(html)) {
                    Swal.fire({
                        icon: 'error',
                        title: "Thông báo",
                        text: 'Không tải được thông tin. Bản ghi có thể đã bị xóa, vui lòng tải lại trang.',
                        confirmButtonText: 'Đóng'
                    });
                    return;
                }

                $('#capabilityModalContent').html(html);
                $('#capabilityModal').off('hidden.bs.modal.upload').on('hidden.bs.modal.upload', function () {
                    $.each(CapabilityManage.pendingUploads, function (key, imageUrl) {
                        CapabilityManage.deleteUploadedImage(imageUrl);
                    });
                    CapabilityManage.pendingUploads = {};
                });
                $('#capabilityModal').modal('show');
            },
            error: function (xhr) {
                if (xhr.status === 401) {
                    Swal.fire({
                        icon: 'error',
                        title: 'Phiên làm việc hết hạn',
                        text: 'Vui lòng đăng nhập lại để tiếp tục.',
                        confirmButtonText: 'Đăng nhập ngay',
                        allowOutsideClick: false
                    }).then(function (result) {
                        if (result.isConfirmed) {
                            window.location.href = UrlRoot + "Account/FormLogin";
                        }
                    });
                    return;
                }

                Swal.fire({
                    icon: 'error',
                    title: "Thông báo",
                    text: 'Không tải được thông tin. Bản ghi có thể đã bị xóa, vui lòng tải lại trang.',
                    confirmButtonText: 'Đóng'
                });
            }
        });
    },

    /**
     * Hiện popup xác nhận xóa, bấm Xác nhận thì chạy hàm onConfirm
     */
    confirmDelete: function (onConfirm) {
        $('#btnConfirmDeleteCapability').off('click').on('click', function () {
            $('#deleteCapabilityModal').modal('hide');
            onConfirm();
        });
        $('#deleteCapabilityModal').modal('show');
    },

    /**
     * Common nhận PNG/JPEG hoặc SVG tĩnh cho năng lực, tối đa 20 MB.
     */
    uploadImage: function (input, folderName, hiddenSelector, previewImageSelector, previewContainerSelector, emptyPreviewSelector) {
        if (!input.files || !input.files[0]) {
            return;
        }

        var file = input.files[0];
        if (!/\.(png|jpe?g|svg)$/i.test(file.name)) {
            $(input).val('');
            Swal.fire({
                icon: 'error',
                title: "Thông báo",
                text: 'Chỉ chấp nhận ảnh PNG, JPG, JPEG hoặc SVG tĩnh.',
                confirmButtonText: 'Đóng'
            });
            return;
        }

        if (/\.svg$/i.test(file.name) && file.type && !/^image\/svg\+xml(?:;|$)/i.test(file.type)) {
            $(input).val('');
            Swal.fire({
                icon: 'error',
                title: "Thông báo",
                text: 'Tệp SVG không hợp lệ.',
                confirmButtonText: 'Đóng'
            });
            return;
        }

        if (file.size <= 0 || file.size > 20 * 1024 * 1024) {
            $(input).val('');
            Swal.fire({
                icon: 'error',
                title: "Thông báo",
                text: 'Ảnh phải có dữ liệu và không quá 20 MB.',
                confirmButtonText: 'Đóng'
            });
            return;
        }

        var extension = file.name.split('.').pop();
        var timestamp = new Date().getTime();
        var fileName = folderName + "_" + timestamp + "." + extension;

        var formData = new FormData();
        formData.append("File", file);
        formData.append("FileName", fileName);
        formData.append("FilePath", folderName);
        var manager = CapabilityManage;
        var hiddenInput = $(hiddenSelector)[0];
        var uploadId = (input.contentUploadId || 0) + 1;
        input.contentUploadId = uploadId;

        var $uploadButton = $(input).siblings('.capability-upload-btn');
        if (!input.contentUploadState) {
            input.contentUploadState = {
                buttonHtml: $uploadButton.html(),
                controls: $(input).closest('form').find('.modal-footer .btn-primary:enabled, .capability-upload-btn:enabled')
            };
            input.contentUploadState.controls.prop('disabled', true);
        }
        var uploadState = input.contentUploadState;
        $uploadButton.html('<i class="fas fa-spinner fa-spin"></i> Đang tải...');

        var onUpload = function (res) {
            var uploaded = res && res.ResponseCode === 1 && res.Status === true && typeof res.Extend === 'string' && res.Extend.trim().length > 0;
            if (CapabilityManage !== manager || input.contentUploadId !== uploadId || $(hiddenSelector)[0] !== hiddenInput) {
                if (uploaded) {
                    manager.deleteUploadedImage(manager.resolveImageUrl(res.Extend, folderName));
                }
                return;
            }
            $(input).val('');
            if (!uploaded) {
                var message = (res && typeof res.Description === 'string' && res.Description) || 'Không nhận được kết quả tải ảnh hợp lệ. Ảnh hiện tại được giữ nguyên.';
                if (message === 'File type is not allowed in this folder.') {
                    message = 'Định dạng ảnh không được hỗ trợ.';
                }
                if (message === 'Invalid upload folder or file size (maximum 20 MB).') {
                    message = 'Ảnh tối đa 20 MB.';
                }
                if (message === 'Invalid or unsafe file content.') {
                    message = 'Ảnh bị lỗi hoặc không đúng định dạng.';
                    if (/\.svg$/i.test(file.name)) {
                        message = 'Tệp SVG chứa nội dung không được hỗ trợ (style, script, ảnh nhúng, liên kết ngoài...). Vui lòng xuất lại dạng Plain SVG hoặc dùng ảnh PNG.';
                    }
                }
                Swal.fire({
                    icon: 'error',
                    title: "Thông báo",
                    text: message,
                    confirmButtonText: 'Đóng'
                });
                return;
            }

            var newPath = CapabilityManage.resolveImageUrl(res.Extend, folderName);
            if (!$(input).closest('.modal').hasClass('show')) {
                CapabilityManage.deleteUploadedImage(newPath);
                return;
            }
            if (CapabilityManage.pendingUploads[hiddenSelector]) {
                CapabilityManage.deleteUploadedImage(CapabilityManage.pendingUploads[hiddenSelector]);
            }
            CapabilityManage.pendingUploads[hiddenSelector] = newPath;
            $(input).siblings('.capability-file-name').text(file.name);
            $(previewImageSelector).attr('src', newPath);
            $(hiddenSelector).val(newPath);
            $(emptyPreviewSelector).hide();
            $(previewContainerSelector).show();

            Swal.fire({
                icon: 'success',
                title: 'Thành công',
                text: 'Tải ảnh lên thành công',
                timer: 2000,
                showConfirmButton: false
            });
        };
        $.ajax({
            type: 'POST',
            url: UrlRoot + "Common/UploadImage",
            data: formData,
            dataType: 'json',
            processData: false,
            contentType: false,
            success: onUpload,
            error: function () {
                if (CapabilityManage !== manager || input.contentUploadId !== uploadId || $(hiddenSelector)[0] !== hiddenInput) {
                    return;
                }
                $(input).val('');
                Swal.fire({
                    icon: 'error',
                    title: 'Không nhận được kết quả tải ảnh',
                    text: 'Ảnh hiện tại được giữ nguyên. Kiểm tra thư viện ảnh trước khi tải lại.',
                    confirmButtonText: 'Đóng'
                });
            },
            complete: function () {
                if (input.contentUploadId !== uploadId) {
                    return;
                }
                uploadState.controls.prop('disabled', false);
                $uploadButton.html(uploadState.buttonHtml);
                input.contentUploadState = null;
            }
        });
    },

    /**
     * Xóa một ảnh tạm trên S3 (ảnh đã upload nhưng không dùng nữa)
     */
    deleteUploadedImage: function (imageUrl) {
        AjaxHelper.post(UrlRoot + "Common/DeleteObject", { fullPath: imageUrl }, function () {
        });
    },

    /**
     * Ghép đường dẫn ảnh CDN trả về thành link đầy đủ để hiển thị
     */
    resolveImageUrl: function (imageUrl, folderName) {
        if (!imageUrl) {
            return '';
        }

        var normalized = imageUrl.trim().replace(/\\/g, '/');
        if (/^https?:\/\//i.test(normalized)) {
            return normalized;
        }

        var folderIndex = normalized.toLowerCase().indexOf(folderName.toLowerCase() + '/');
        if (folderIndex >= 0) {
            normalized = normalized.substring(folderIndex);
        }
        normalized = normalized.replace(/^\/+/, '');

        var imageRootUrl = ($('#hfImageRootUrl').val() || '').trim().replace(/\/+$/, '');
        if (!imageRootUrl) {
            return normalized;
        }

        return imageRootUrl + '/' + normalized;
    },

    /**
     * Bấm Lưu: ID > 0 thì sửa, ngược lại thì thêm mới
     */
    saveCapability: function (capabilityID) {
        if (capabilityID > 0) {
            this.capabilityUpdate(capabilityID);
        } else {
            this.capabilityInsert();
        }
    },

    /**
     * Gửi form Thêm năng lực lên CMS; khóa nút Lưu đến khi có phản hồi để tránh bấm 2 lần
     */
    capabilityInsert: function () {
        var data = {
            Position: $('#ddlCapabilityPosition').val(),
            Title: $('#txtCapabilityTitle').val(),
            Description: $('#txtCapabilityDescription').val(),
            LinkCta: $('#txtCapabilityLinkCta').val(),
            Icon: $('#hfCapabilityIcon').val()
        };

        var $btnSave = $('#capabilityModal .modal-footer .btn-primary').loading("Đang lưu...");
        $(document).one('ajaxStop', function () {
            $btnSave.unloading();
        });

        AjaxHelper.post(UrlRoot + "SystemManage/Capability_Insert", data, function (res) {
            if (typeof Utils !== 'undefined') {
                Utils.UnLoading();
            }

            ResponseHelper.handle(res, function () {
                CapabilityManage.pendingUploads = {};
                Swal.fire({
                    icon: 'success',
                    title: 'Thành công',
                    text: 'Đang lưu dữ liệu...',
                    timer: 1000,
                    showConfirmButton: false
                }).then(function () {
                    window.location.reload();
                });
            }, function (errorMessage) {
                Swal.fire({
                    icon: 'error',
                    title: "Thông báo",
                    text: errorMessage || 'Có lỗi xảy ra khi thêm năng lực.',
                    showConfirmButton: false
                });
            });
        });
    },

    /**
     * Gửi form Sửa năng lực lên CMS; khóa nút Lưu đến khi có phản hồi để tránh bấm 2 lần
     */
    capabilityUpdate: function (capabilityID) {
        var data = {
            CapabilityID: capabilityID,
            Position: $('#ddlCapabilityPosition').val(),
            Title: $('#txtCapabilityTitle').val(),
            Description: $('#txtCapabilityDescription').val(),
            LinkCta: $('#txtCapabilityLinkCta').val(),
            Icon: $('#hfCapabilityIcon').val()
        };

        var $btnSave = $('#capabilityModal .modal-footer .btn-primary').loading("Đang lưu...");
        $(document).one('ajaxStop', function () {
            $btnSave.unloading();
        });

        AjaxHelper.post(UrlRoot + "SystemManage/Capability_Update", data, function (res) {
            if (typeof Utils !== 'undefined') {
                Utils.UnLoading();
            }

            ResponseHelper.handle(res, function () {
                CapabilityManage.pendingUploads = {};
                Swal.fire({
                    icon: 'success',
                    title: 'Thành công',
                    text: 'Đang lưu dữ liệu...',
                    timer: 1000,
                    showConfirmButton: false
                }).then(function () {
                    window.location.reload();
                });
            }, function (errorMessage) {
                Swal.fire({
                    icon: 'error',
                    title: "Thông báo",
                    text: errorMessage || 'Có lỗi xảy ra khi cập nhật năng lực.',
                    showConfirmButton: false
                });
            });
        });
    },

    /**
     * Xóa mềm một năng lực sau khi người dùng xác nhận
     */
    capabilityDelete: function (capabilityID) {
        this.confirmDelete(function () {
            AjaxHelper.post(UrlRoot + "SystemManage/Capability_Delete", { capabilityID: capabilityID }, function (res) {
                if (typeof Utils !== 'undefined') {
                    Utils.UnLoading();
                }

                ResponseHelper.handle(res, function () {
                    Swal.fire({
                        icon: 'success',
                        title: 'Thành công',
                        text: 'Đang lưu dữ liệu...',
                        timer: 1000,
                        showConfirmButton: false
                    }).then(function () {
                        window.location.reload();
                    });
                }, function (errorMessage) {
                    Swal.fire({
                        icon: 'error',
                        title: "Thông báo",
                        text: errorMessage || 'Có lỗi xảy ra khi xóa năng lực.',
                        showConfirmButton: false
                    });
                });
            });
        });
    }
}
