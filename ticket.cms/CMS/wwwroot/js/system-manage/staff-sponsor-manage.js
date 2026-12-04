window.StaffSponsorManage = {
    /**
     * Ảnh đã upload nhưng chưa bấm Lưu, theo từng ô ảnh; đóng form mà chưa lưu thì xóa các ảnh này trên S3
     */
    pendingUploads: {},

    loadStaffData: function () {
        $.ajax({
            type: 'GET',
            url: UrlRoot + "SystemManage/StaffManage_Partial",
            data: { pageIndex: 1, pageSize: 100 },
            dataType: 'html',
            success: function (html) {
                $('#staff-table-body').html(html);
            },
            error: function () {
                $('#staff-table-body').html('<tr><td colspan="9" class="text-center text-danger p-4">Không thể tải dữ liệu nhân sự</td></tr>');
            }
        });
    },

    loadSponsorData: function () {
        $.ajax({
            type: 'GET',
            url: UrlRoot + "SystemManage/SponsorManage_Partial",
            data: { pageIndex: 1, pageSize: 100 },
            dataType: 'html',
            success: function (html) {
                $('#sponsor-table-body').html(html);
            },
            error: function () {
                $('#sponsor-table-body').html('<tr><td colspan="7" class="text-center text-danger p-4">Không thể tải dữ liệu đối tác</td></tr>');
            }
        });
    },

    loadStaffInfo: function (staffID) {
        this.openInfoModal(UrlRoot + "SystemManage/StaffManage_Info", { staffID: staffID }, '#staffModal', '#staffModalContent');
    },

    loadSponsorInfo: function (sponsorID) {
        this.openInfoModal(UrlRoot + "SystemManage/SponsorManage_Info", { sponsorID: sponsorID }, '#sponsorModal', '#sponsorModalContent');
    },

    /**
     * Mở form Thêm/Sửa trong modal; đóng modal thì dọn ảnh tạm; hết phiên hoặc bản ghi đã xóa thì báo lỗi
     */
    openInfoModal: function (url, data, modalSelector, contentSelector) {
        $.ajax({
            type: 'GET',
            url: url,
            data: data,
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

                $(contentSelector).html(html);
                $(modalSelector).off('hidden.bs.modal.upload').on('hidden.bs.modal.upload', function () {
                    $.each(StaffSponsorManage.pendingUploads, function (key, imageUrl) {
                        StaffSponsorManage.deleteUploadedImage(imageUrl);
                    });
                    StaffSponsorManage.pendingUploads = {};
                });
                $(modalSelector).modal('show');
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

    confirmDelete: function (onConfirm) {
        $('#btnConfirmDeleteStaffSponsor').off('click').on('click', function () {
            $('#deleteStaffSponsorModal').modal('hide');
            onConfirm();
        });
        $('#deleteStaffSponsorModal').modal('show');
    },

    /**
     * Common nhận PNG/JPEG; SVG chỉ bật cho các thư mục được backend cho phép, tối đa 20 MB.
     */
    uploadImage: function (input, folderName, hiddenSelector, previewImageSelector, previewContainerSelector, emptyPreviewSelector) {
        if (input.files && input.files[0]) {
            var file = input.files[0];

            var allowSvg = ['Staff', 'SitePartner', 'Capability'].includes(folderName);
            if (!/\.(png|jpe?g)$/i.test(file.name) && !(allowSvg && /\.svg$/i.test(file.name))) {
                $(input).val('');
                Swal.fire({
                    icon: 'error',
                    title: "Thông báo",
                    text: allowSvg ? 'Chỉ chấp nhận ảnh PNG, JPG, JPEG hoặc SVG tĩnh.' : 'Chỉ chấp nhận ảnh PNG, JPG hoặc JPEG.',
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

            var proceedUpload = function () {
                var extension = file.name.split('.').pop();
                var timestamp = new Date().getTime();
                var fileName = folderName + "_" + timestamp + "." + extension;

                var formData = new FormData();
                formData.append("File", file);
                formData.append("FileName", fileName);
                formData.append("FilePath", folderName);
                var manager = StaffSponsorManage;
                var hiddenInput = $(hiddenSelector)[0];
                var uploadId = (input.contentUploadId || 0) + 1;
                input.contentUploadId = uploadId;

                var $uploadButton = $(input).siblings('.staff-sponsor-upload-btn');
                if (!input.contentUploadState) {
                    input.contentUploadState = {
                        buttonHtml: $uploadButton.html(),
                        controls: $(input).closest('form').find('.modal-footer .btn-primary:enabled, .staff-sponsor-upload-btn:enabled')
                    };
                    input.contentUploadState.controls.prop('disabled', true);
                }
                var uploadState = input.contentUploadState;
                $uploadButton.html('<i class="fas fa-spinner fa-spin"></i> Đang tải...');

                var onUpload = function (res) {
                    var uploaded = res && res.ResponseCode === 1 && res.Status === true && typeof res.Extend === 'string' && res.Extend.trim().length > 0;
                    if (StaffSponsorManage !== manager || input.contentUploadId !== uploadId || $(hiddenSelector)[0] !== hiddenInput) {
                        if (uploaded) {
                            manager.deleteUploadedImage(manager.resolveImageUrl(res.Extend, folderName));
                        }
                        return;
                    }
                    $(input).val('');
                    if (uploaded) {
                        var newPath = StaffSponsorManage.resolveImageUrl(res.Extend, folderName);
                        if (!$(input).closest('.modal').hasClass('show')) {
                            StaffSponsorManage.deleteUploadedImage(newPath);
                            return;
                        }
                        if (StaffSponsorManage.pendingUploads[hiddenSelector]) {
                            StaffSponsorManage.deleteUploadedImage(StaffSponsorManage.pendingUploads[hiddenSelector]);
                        }
                        StaffSponsorManage.pendingUploads[hiddenSelector] = newPath;
                        $(input).siblings('.staff-sponsor-file-name').text(file.name);
                        $(previewImageSelector).attr('src', newPath);
                        $(hiddenSelector).val(newPath);
                        $(emptyPreviewSelector).hide();
                        $(previewContainerSelector).show();

                        if (typeof Utils !== 'undefined') {
                            if (typeof Utils !== 'undefined')
                                Swal.fire({
                                    icon: 'success',
                                    title: 'Thành công',
                                    text: 'Tải ảnh lên thành công',
                                    timer: 2000, // Để timer ngắn để người dùng kịp thấy icon xanh
                                    showConfirmButton: false,
                                });
                        }
                    } else {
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
                    }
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
                        if (StaffSponsorManage !== manager || input.contentUploadId !== uploadId || $(hiddenSelector)[0] !== hiddenInput) {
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
            };

            proceedUpload();
        }
    },

    /**
     * Xóa một ảnh tạm trên S3 (ảnh đã upload nhưng không dùng nữa)
     */
    deleteUploadedImage: function (imageUrl) {
        AjaxHelper.post(UrlRoot + "Common/DeleteObject", { fullPath: imageUrl }, function () {
        });
    },

    getImageRootUrl: function () {
        return ($('#hfImageRootUrl').val() || '').trim();
    },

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
            normalized = normalized.substring(folderIndex).replace(/^\/+/, '');
        } else {
            normalized = normalized.replace(/^\/+/, '');
        }

        var imageRootUrl = this.getImageRootUrl().replace(/\/+$/, '');
        if (!imageRootUrl) {
            return normalized;
        }

        return imageRootUrl + '/' + normalized;
    },

    saveStaff: function (staffID) {
        if (staffID > 0) {
            this.staffUpdate(staffID);
        } else {
            this.staffInsert();
        }
    },

    saveSponsor: function (sponsorID) {
        if (sponsorID > 0) {
            this.sponsorUpdate(sponsorID);
        } else {
            this.sponsorInsert();
        }
    },

    staffInsert: function () {
        var data = {
            FullName: $('#txtStaffFullName').val(),
            Title: $('#txtStaffTitle').val(),
            DisplayOrder: $('#ddlStaffPosition').val(),
            AvatarUrl: $('#hfStaffAvatarUrl').val(),
            Description: $('#txtStaffDescription').val()
        };

        var $btnSave = $('#staffModal .modal-footer .btn-primary').loading("Đang lưu...");
        $(document).one('ajaxStop', function () {
            $btnSave.unloading();
        });

        AjaxHelper.post(UrlRoot + "SystemManage/Staff_Insert", data, function (res) {
            if (typeof Utils !== 'undefined') Utils.UnLoading();

            ResponseHelper.handle(res, function () {
                StaffSponsorManage.pendingUploads = {};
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
                    text: errorMessage || 'Có lỗi xảy ra khi thêm nhân sự.',
                    showConfirmButton: false
                });
            });
        });
    },

    staffUpdate: function (staffID) {
        var data = {
            StaffID: staffID,
            FullName: $('#txtStaffFullName').val(),
            Title: $('#txtStaffTitle').val(),
            DisplayOrder: $('#ddlStaffPosition').val(),
            AvatarUrl: $('#hfStaffAvatarUrl').val(),
            Description: $('#txtStaffDescription').val()
        };

        var $btnSave = $('#staffModal .modal-footer .btn-primary').loading("Đang lưu...");
        $(document).one('ajaxStop', function () {
            $btnSave.unloading();
        });

        AjaxHelper.post(UrlRoot + "SystemManage/Staff_Update", data, function (res) {
            if (typeof Utils !== 'undefined') Utils.UnLoading();

            ResponseHelper.handle(res, function () {
                StaffSponsorManage.pendingUploads = {};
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
                    text: errorMessage || 'Có lỗi xảy ra khi cập nhật nhân sự.',
                    showConfirmButton: false
                });
            });
        });
    },

    staffDelete: function (staffID) {
        this.confirmDelete(function () {
            AjaxHelper.post(UrlRoot + "SystemManage/Staff_Delete", { staffID: staffID }, function (res) {
                if (typeof Utils !== 'undefined') Utils.UnLoading();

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
                        text: errorMessage || 'Có lỗi xảy ra khi xóa nhân sự.',
                        showConfirmButton: false
                    });
                });
            });
        });
    },

    sponsorInsert: function () {
        var data = {
            SponsorName: $('#txtSponsorName').val(),
            DisplayOrder: $('#ddlSponsorPosition').val(),
            LogoUrl: $('#hfSponsorLogoUrl').val()
        };

        AjaxHelper.post(UrlRoot + "SystemManage/Sponsor_Insert", data, function (res) {
            if (typeof Utils !== 'undefined') Utils.UnLoading();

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
                    text: errorMessage || 'Có lỗi xảy ra khi thêm đối tác.',
                    showConfirmButton: false
                });
            });
        });
    },

    sponsorUpdate: function (sponsorID) {
        var data = {
            SponsorID: sponsorID,
            SponsorName: $('#txtSponsorName').val(),
            DisplayOrder: $('#ddlSponsorPosition').val(),
            LogoUrl: $('#hfSponsorLogoUrl').val()
        };

        AjaxHelper.post(UrlRoot + "SystemManage/Sponsor_Update", data, function (res) {
            if (typeof Utils !== 'undefined') Utils.UnLoading();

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
                    text: errorMessage || 'Có lỗi xảy ra khi cập nhật đối tác.',
                    showConfirmButton: false
                });
            });
        });
    },

    sponsorDelete: function (sponsorID) {
        this.confirmDelete(function () {
            AjaxHelper.post(UrlRoot + "SystemManage/Sponsor_Delete", { sponsorID: sponsorID }, function (res) {
                if (typeof Utils !== 'undefined') Utils.UnLoading();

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
                        text: errorMessage || 'Có lỗi xảy ra khi xóa đối tác.',
                        showConfirmButton: false
                    });
                });
            });
        });
    },

    /**
     * Tải lại các dòng của bảng đối tác tiêu biểu
     */
    loadSitePartnerData: function () {
        $.ajax({
            type: 'GET',
            url: UrlRoot + "SystemManage/SitePartnerManage_Partial",
            data: { pageIndex: 1, pageSize: 100 },
            dataType: 'html',
            success: function (html) {
                $('#sponsor-table-body').html(html);
            },
            error: function () {
                $('#sponsor-table-body').html('<tr><td colspan="7" class="text-center text-danger p-4">Không thể tải dữ liệu đối tác</td></tr>');
            }
        });
    },

    /**
     * Mở form Thêm (ID = 0) hoặc Sửa đối tác tiêu biểu
     */
    loadSitePartnerInfo: function (partnerID) {
        this.openInfoModal(UrlRoot + "SystemManage/SitePartnerManage_Info", { partnerID: partnerID }, '#sponsorModal', '#sponsorModalContent');
    },

    /**
     * Bấm Lưu đối tác: ID > 0 thì sửa, ngược lại thì thêm mới
     */
    saveSitePartner: function (partnerID) {
        var $form = $('#formSitePartner');
        var form = $form[0];
        if (!form || !form.isConnected || form.dataset.saving === 'true') {
            return;
        }
        var $btnSave = $form.find('.modal-footer .btn-primary');
        if ($btnSave.prop('disabled')) {
            return;
        }
        var manager = this;
        var ownsEditor = function () {
            return form.isConnected && document.getElementById('formSitePartner') === form;
        };
        var data = {
            PartnerName: $form.find('#txtPartnerName').val(),
            DisplayOrder: $form.find('#ddlPartnerPosition').val(),
            LogoUrl: $form.find('#hfPartnerLogoUrl').val()
        };
        if (partnerID > 0) {
            data.PartnerID = partnerID;
        }
        var controls = Array.from(form.querySelectorAll('input, select, button'), function (control) {
            return { control: control, disabled: control.disabled };
        });
        var saved = false;
        form.dataset.saving = 'true';
        $btnSave.loading('Đang lưu...');
        controls.forEach(function (item) { item.control.disabled = true; });
        // AjaxHelper.post không cung cấp error/complete; trạng thái này thuộc đúng request/form.
        $.ajax({
            url: UrlRoot + 'SystemManage/SitePartner_' + (partnerID > 0 ? 'Update' : 'Insert'),
            type: 'POST',
            data: data,
            dataType: 'json',
            headers: { 'X-CSRF-TOKEN': $form.find('input[name="__RequestVerificationToken"]').val() },
            success: function (res) {
                if (!ownsEditor()) {
                    return;
                }
                if (!res || typeof res.ResponseCode !== 'number') {
                    Swal.fire({ icon: 'error', title: 'Thông báo', text: 'Chưa xác nhận được kết quả lưu. Vui lòng kiểm tra lại danh sách trước khi thử lại.', confirmButtonText: 'Đóng' });
                    return;
                }
                ResponseHelper.handle(res, function () {
                    saved = true;
                    if (manager.pendingUploads['#hfPartnerLogoUrl'] === data.LogoUrl) {
                        delete manager.pendingUploads['#hfPartnerLogoUrl'];
                    }
                    Swal.fire({
                        icon: 'success', title: 'Thành công', text: 'Đã lưu đối tác.', timer: 1000, showConfirmButton: false
                    }).then(function () {
                        if (ownsEditor()) {
                            window.location.reload();
                        }
                    });
                });
            },
            error: function (xhr) {
                if (!ownsEditor()) {
                    return;
                }
                var message = xhr.status === 403 ? 'Bạn không có quyền lưu đối tác.'
                    : xhr.status === 401 ? 'Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.'
                    : 'Chưa xác nhận được kết quả lưu. Vui lòng kiểm tra lại danh sách trước khi thử lại.';
                Swal.fire({ icon: 'error', title: 'Thông báo', text: message, confirmButtonText: 'Đóng' });
            },
            complete: function () {
                if (saved) {
                    return;
                }
                form.dataset.saving = 'false';
                $btnSave.unloading();
                controls.forEach(function (item) { item.control.disabled = item.disabled; });
            }
        });
    },

    sitePartnerInsert: function () {
        this.saveSitePartner(0);
    },

    sitePartnerUpdate: function (partnerID) {
        this.saveSitePartner(partnerID);
    },

    /**
     * Xóa mềm một đối tác sau khi người dùng xác nhận
     */
    sitePartnerDelete: function (partnerID) {
        this.confirmDelete(function () {
            AjaxHelper.post(UrlRoot + "SystemManage/SitePartner_Delete", {
                partnerID: partnerID,
                __RequestVerificationToken: $('#cmsMutationToken input[name="__RequestVerificationToken"]').val()
            }, function (res) {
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
                        text: errorMessage || 'Có lỗi xảy ra khi xóa đối tác.',
                        showConfirmButton: false
                    });
                });
            });
        });
    }
}
