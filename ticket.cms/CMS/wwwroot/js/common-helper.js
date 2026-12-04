var RESPONSE_CODE = {
    UNAUTHORIZED: -404
};

// =============================
// Response HELPER
// =============================
var ResponseHelper = {
    handle: function (res, onSuccess) {
        if (!res || res.ResponseCode === undefined) {
            onSuccess && onSuccess(res);
            return;
        }

        if (res.ResponseCode === RESPONSE_CODE.UNAUTHORIZED) {
            Swal.fire({
                icon: 'error',
                title: 'Phiên làm việc hết hạn',
                text: res.Description || 'Vui lòng đăng nhập lại để tiếp tục.',
                confirmButtonText: 'Đăng nhập ngay',
                allowOutsideClick: false // Buộc người dùng phải bấm nút
            }).then((result) => {
                if (result.isConfirmed) {
                    window.location.href = UrlRoot + "Account/FormLogin";
                }
            });
            return;
        }

        if (res.ResponseCode <= 0) {
            Swal.fire({
                icon: 'error',
                title: "Thông báo",
                text: res.Description || "Có lỗi xảy ra",
                showConfirmButton: false
            });
            return;
        }

        onSuccess && onSuccess(res);
    }
};

// =============================
// AJAX HELPER
// =============================
var AjaxHelper = (function () {

    function handleError(xhr) {

        if (xhr.status === 401) {
            Swal.fire({
                icon: 'error',
                title: 'Phiên làm việc hết hạn',
                text: res.Description || 'Vui lòng đăng nhập lại để tiếp tục.',
                confirmButtonText: 'Đăng nhập ngay',
                allowOutsideClick: false // Buộc người dùng phải bấm nút
            }).then((result) => {
                if (result.isConfirmed) {
                    window.location.href = UrlRoot + "Account/FormLogin";
                }
            });
            return;
        }

        if (xhr.status === 403) {
            Swal.fire({
                icon: 'error',
                title: 'Thông báo',
                text: 'Bạn không có quyền thực hiện chức năng này!',
                confirmButtonText: 'Đóng',
                allowOutsideClick: false // Buộc người dùng phải bấm nút
            })
            return;
        }

        Swal.fire({
            icon: 'error',
            title: 'Thông báo',
            text: xhr.responseJSON?.message || "Có lỗi hệ thống, vui lòng liên hệ quản trị viên!",
            confirmButtonText: 'Đóng',
            allowOutsideClick: false // Buộc người dùng phải bấm nút
        });
    }

    function request(options) {
        Utils.Loading();

        $.ajax({
            type: options.type || 'GET',
            url: options.url,
            data: options.data || {},
            dataType: options.dataType || 'json',
            success: options.success,
            error: options.error || handleError,
            processData: options.processData !== undefined ? options.processData : true,
            contentType: options.contentType !== undefined ? options.contentType : 'application/x-www-form-urlencoded; charset=UTF-8',
            complete: function () {
                Utils.UnLoading();
            }
        });
    }

    return {
        get: function (url, data, success) {
            request({ url, data, success });
        },
        post: function (url, data, success) {
            request({ type: 'POST', url, data, success });
        },
        loadPartial: function (url, data, targetId, onSuccess) { // Thêm onSuccess vào đây
            if (typeof Utils.Loading === "function") Utils.Loading();
            debugger;
            $.ajax({
                url: url,
                data: data,
                type: 'GET',
                dataType: 'html',
                success: function (html) {
                    if (typeof Utils.UnLoading === "function") Utils.UnLoading();
                    debugger;
                    // 1. Đẩy HTML vào container
                    $("#" + targetId).html(html);

                    // 2. Kiểm tra và thực thi hàm callback nếu có
                    if (typeof onSuccess === "function") {
                        onSuccess(html);
                    }
                },
                error: function (xhr) {
                    if (typeof Utils.UnLoading === "function") Utils.UnLoading();
                    console.error("Lỗi nạp Partial:", xhr.responseText);
                }
            });
        },
        // Thêm hàm chuyên dụng cho Upload
        upload: function (url, formData, success) {
            request({
                type: 'POST',
                url: url,
                data: formData,
                processData: false, // Bắt buộc false
                contentType: false, // Bắt buộc false để trình duyệt tự nhận diện boundary
                success: success
            });
        },
    };

})();

// =============================
// DOM HELPER
// =============================
var DomHelper = {
    setVal: function (selector, value) {
        if (value !== null && value !== undefined) {
            $(selector).val(value);
        }
    },

    setText: function (selector, value) {
        if (value !== null && value !== undefined) {
            $(selector).text(value);
        }
    }
};

// =============================
// ROW HELPER
// =============================
var RowHelper = {
    // Lấy value (input, select)
    val(row, className) {
        return row.querySelector(`.${className}`)?.value ?? '';
    },

    // Lấy text option đang chọn (select)
    text(row, className) {
        const select = row.querySelector(`.${className}`);
        if (!select || !select.options) return '';
        return select.options[select.selectedIndex]?.text ?? '';
    },

    // Lấy số (dùng chung với ctx = Invoice)
    num(ctx, el) {
        return ctx.getNumberFromInput(el) || 0;
    },

    // Lấy element
    input(row, className) {
        return row.querySelector(`.${className}`);
    }
};
var RESPONSE_CODE = {
    UNAUTHORIZED: -401
};

// =============================
// Response HELPER
// =============================
var ResponseHelper = {
    handle: function (res, onSuccess) {
        if (!res || res.ResponseCode === undefined) {
            onSuccess && onSuccess(res);
            return;
        }

        if (res.ResponseCode === RESPONSE_CODE.UNAUTHORIZED) {
            Swal.fire({
                icon: 'error',
                title: 'Phiên làm việc hết hạn',
                text: res.Description || 'Vui lòng đăng nhập lại để tiếp tục.',
                confirmButtonText: 'Đăng nhập ngay',
                allowOutsideClick: false // Buộc người dùng phải bấm nút
            }).then((result) => {
                if (result.isConfirmed) {
                    window.location.href = UrlRoot + "Account/FormLogin";
                }
            });
            return;
        }

        if (res.ResponseCode <= 0) {
            Swal.fire({
                icon: 'error',
                title: "Thông báo",
                text: res.Description || "Có lỗi xảy ra",
                showConfirmButton: false
            });
            return;
        }

        onSuccess && onSuccess(res);
    }
};

// =============================
// AJAX HELPER
// =============================
var AjaxHelper = (function () {

    function handleError(xhr) {

        if (xhr.status === 401) {
            Swal.fire({
                icon: 'error',
                title: 'Phiên làm việc hết hạn',
                text: xhr.responseJSON?.Description || 'Vui lòng đăng nhập lại để tiếp tục.',
                confirmButtonText: 'Đăng nhập ngay',
                allowOutsideClick: false // Buộc người dùng phải bấm nút
            }).then((result) => {
                if (result.isConfirmed) {
                    window.location.href = UrlRoot + "Account/FormLogin";
                }
            });
            return;
        }

        if (xhr.status === 403) {
            Swal.fire({
                icon: 'error',
                title: 'Thông báo',
                text: 'Bạn không có quyền thực hiện chức năng này!',
                confirmButtonText: 'Đóng',
                allowOutsideClick: false // Buộc người dùng phải bấm nút
            })
            return;
        }

        Swal.fire({
            icon: 'error',
            title: 'Thông báo',
            text: xhr.responseJSON?.message || "Có lỗi hệ thống, vui lòng liên hệ quản trị viên!",
            confirmButtonText: 'Đóng',
            allowOutsideClick: false // Buộc người dùng phải bấm nút
        });
    }

    function request(options) {
        Utils.Loading();

        $.ajax({
            type: options.type || 'GET',
            url: options.url,
            data: options.data || {},
            dataType: options.dataType || 'json',
            success: options.success,
            error: options.error || handleError,
            processData: options.processData !== undefined ? options.processData : true,
            contentType: options.contentType !== undefined ? options.contentType : 'application/x-www-form-urlencoded; charset=UTF-8',
            complete: function () {
                Utils.UnLoading();
            }
        });
    }

    return {
        get: function (url, data, success) {
            request({ url, data, success });
        },
        post: function (url, data, success) {
            request({ type: 'POST', url, data, success });
        },
        loadPartial: function (url, data, targetId, onSuccess) {
            if (typeof Utils.Loading === "function") Utils.Loading(); // Hiển thị loading

            $.ajax({
                url: url,
                data: data,
                type: 'GET', // Hoặc 'POST' tùy API
                dataType: 'html',
                success: function (html) {
                    if (typeof Utils.UnLoading === "function") Utils.UnLoading();
                    $("#" + targetId).html(html);
                    
                    if (typeof onSuccess === "function") {
                        onSuccess(html);
                    }
                },
                error: function (xhr) {
                    if (typeof Utils.UnLoading === "function") Utils.UnLoading();
                    console.error("Lỗi nạp Partial:", xhr.responseText);
                }
            });
        },
        // Thêm hàm chuyên dụng cho Upload
        upload: function (url, formData, success) {
            request({
                type: 'POST',
                url: url,
                data: formData,
                processData: false, // Bắt buộc false
                contentType: false, // Bắt buộc false để trình duyệt tự nhận diện boundary
                success: success
            });
        },
    };

})();

// =============================
// DOM HELPER
// =============================
var DomHelper = {
    setVal: function (selector, value) {
        if (value !== null && value !== undefined) {
            $(selector).val(value);
        }
    },

    setText: function (selector, value) {
        if (value !== null && value !== undefined) {
            $(selector).text(value);
        }
    }
};

// =============================
// ROW HELPER
// =============================
var RowHelper = {
    // Lấy value (input, select)
    val(row, className) {
        return row.querySelector(`.${className}`)?.value ?? '';
    },

    // Lấy text option đang chọn (select)
    text(row, className) {
        const select = row.querySelector(`.${className}`);
        if (!select || !select.options) return '';
        return select.options[select.selectedIndex]?.text ?? '';
    },

    // Lấy số (dùng chung với ctx = Invoice)
    num(ctx, el) {
        return ctx.getNumberFromInput(el) || 0;
    },

    // Lấy element
    input(row, className) {
        return row.querySelector(`.${className}`);
    }
};

// =============================
// COMMON HELPER
// =============================
var CommonHelper = {
    InitDateRangePicker: function (inputId, fromDateId, toDateId, containerId) {
        var fromDate = $('#' + fromDateId).val();
        var toDate = $('#' + toDateId).val();

        $('#' + inputId).daterangepicker({
            timePicker: false,
            startDate: moment(fromDate, 'DD/MM/YYYY'),
            endDate: moment(toDate, 'DD/MM/YYYY'),
            locale: {
                format: 'DD/MM/YYYY',
                separator: ' - ',
                applyLabel: 'Áp dụng',
                cancelLabel: 'Hủy',
                customRangeLabel: 'Tùy chọn',
                daysOfWeek: ['CN', 'T2', 'T3', 'T4', 'T5', 'T6', 'T7'],
                monthNames: ['Tháng 1', 'Tháng 2', 'Tháng 3', 'Tháng 4', 'Tháng 5', 'Tháng 6', 'Tháng 7', 'Tháng 8', 'Tháng 9', 'Tháng 10', 'Tháng 11', 'Tháng 12'],
                firstDay: 1
            }
        });

        $('#' + inputId).on('apply.daterangepicker', function(ev, picker) {
            $('#' + fromDateId).val(picker.startDate.format('DD/MM/YYYY 00:00:00'));
            $('#' + toDateId).val(picker.endDate.format('DD/MM/YYYY 23:59:59'));
        });

        if (containerId) {
            $('#' + containerId).click(function () {
                $('#' + inputId).focus().click();
            });
        }
    }
};
