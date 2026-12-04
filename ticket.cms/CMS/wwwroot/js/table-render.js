/**
 * TableRenderer - Bộ công cụ dùng chung cho việc nạp bảng, phân trang và gộp ô
 * Hỗ trợ: Server-side paging, Client-side paging, Rowspan, Colspan
 */
window.TableRenderer = (function ($) {
    return {
        // Hàm nạp dữ liệu chính
        load: function (options) {
            var settings = $.extend({
                url: "",
                container: "#show-table-body",
                paginationContainer: "#pagination-container",
                btnSearch: "#btnSearch",
                params: { pageIndex: 1, pageSize: 20 },
                mergeRows: [],
                autoColspan: false,
                isTree: false, // <-- Thuộc tính mới để xác định bảng Tree
                showToast: true,
                funcName: "changePage", // Thêm mặc định ở đây
                onSuccess: null
            }, options);

            if (!settings.url) return;

            var $btn = $(settings.btnSearch);
            $btn.prop('disabled', true).addClass('overlay-wrapper');

            return $.ajax({
                type: 'GET',
                url: settings.url,
                data: settings.params,
                cache: false,
                success: function (data) {
                    var $container = $(settings.container);
                    $container.html(data);
                    $btn.prop('disabled', false).removeClass('overlay-wrapper');

                    // --- XỬ LÝ PHÂN TRANG ---
                    var totalRecords = parseInt($("#hdTotalRecords").val());
                    var pageIndex = parseInt($("#hdPageIndex").val()) || 1;
                    var pageSize = parseInt($("#hdPageSize").val()) || 10;

                    if (!isNaN(totalRecords) && totalRecords > 0) {
                        TableRenderer.renderPagination(totalRecords, pageIndex, pageSize, settings.paginationContainer, settings.funcName);
                    } else if (!settings.isTree) {
                        // Chỉ chạy phân trang Client nếu KHÔNG PHẢI bảng Tree
                        TableRenderer.applyClientPagination(settings.container, settings.paginationContainer, pageSize);
                    }

                    // --- XỬ LÝ TREE TABLE ---
                    if (settings.isTree) {
                        TableRenderer.initTreeTable(settings.container);
                    }

                    // --- CÁC LOGIC CŨ (Rowspan/Colspan) ---
                    if (settings.mergeRows.length > 0 && !settings.isTree) {
                        settings.mergeRows.forEach(function (colIndex) {
                            TableRenderer.applyRowspan(settings.container, colIndex);
                        });
                    }

                    if (settings.showToast) TableRenderer.showSuccessToast();
                    if (typeof settings.onSuccess === "function") settings.onSuccess(data);
                },
                error: function (xhr, status) {
                    if (status === 'abort') return;
                    $btn.prop('disabled', false);
                    if (typeof Swal !== 'undefined') Swal.fire('Lỗi', 'Không thể kết nối với máy chủ', 'error');
                }
            });
        },

        // --- HÀM CHO TREE TABLE ---
        initTreeTable: function (containerSelector) {
            var $container = $(containerSelector);

            // Xóa sự kiện cũ trước khi gán mới (tránh click 1 lần chạy 2 lần)
            $container.off('click', '.toggle-tree').on('click', '.toggle-tree', function (e) {
                e.preventDefault();
                var $icon = $(this);
                var $currentRow = $icon.closest('tr');
                var id = $currentRow.data('id');

                if (id === undefined) return;

                var isExpanding = $icon.hasClass('fa-chevron-right');

                // Đổi icon
                if (isExpanding) {
                    $icon.removeClass('fa-chevron-right').addClass('fa-chevron-down');
                } else {
                    $icon.removeClass('fa-chevron-down').addClass('fa-chevron-right');
                }

                TableRenderer.toggleChildren($container, id, isExpanding);
            });
        },

        toggleChildren: function ($container, parentId, show) {
            var $children = $container.find('tr[data-parent="' + parentId + '"]');

            $children.each(function () {
                var $child = $(this);
                if (show) {
                    $child.fadeIn(100);
                    // Nếu con cũng là cha và đang mở, thì mới hiện cháu
                    var $childIcon = $child.find('.toggle-tree');
                    if ($childIcon.length > 0 && $childIcon.hasClass('fa-chevron-down')) {
                        var childId = $child.data('id');
                        TableRenderer.toggleChildren($container, childId, true);
                    }
                } else {
                    $child.hide();
                    // Nếu đóng cha thì đóng luôn cả cháu chắt
                    var childId = $child.data('id');
                    TableRenderer.toggleChildren($container, childId, false);
                }
            });
        },

        // Logic Phân trang Client-side
        // Trong file TableRenderer.js, tìm hàm applyClientPagination
        applyClientPagination: function (tableBody, pagerContainer, pageSize) {
            var $rows = $(tableBody).find('tr');
            var totalRows = $rows.length;
            if (totalRows <= pageSize) { $(pagerContainer).html(""); return; }

            var showPage = function (page) {
                var start = (page - 1) * pageSize;
                var end = start + pageSize;
                $rows.hide().slice(start, end).show();

                // Cần đảm bảo tham số cuối cùng là "changeClientPage"
                TableRenderer.renderPagination(totalRows, page, pageSize, pagerContainer, "changeClientPage");
            };

            // Đăng ký hàm vào window để onclick có thể gọi tới
            window.changeClientPage = function (page) { showPage(page); };
            showPage(1);
        },

        // Render UI Phân trang — Hỗ trợ 1000+ trang
        // Bố cục: [Thông tin] [Trang đầu «] [Lùi 10 ‹] [Trước] [1] ... [n-2][n-1][n][n+1][n+2] ... [cuối] [Sau] [Tiến 10 ›] [Trang cuối »] [Nhập trang]
        renderPagination: function (total, index, size, container, funcName) {
            var totalPages = Math.ceil(total / size);
            var $pager = $(container);
            if (totalPages <= 1) { $pager.html('<div class="text-muted small py-2">Tổng: ' + total + ' bản ghi</div>'); return; }

            var cb = (typeof funcName === "string" && funcName !== "") ? funcName : "changePage";

            // --- Tính toán cửa sổ trang hiển thị ---
            var windowSize = 2; // Hiện ±2 trang quanh trang hiện tại
            var startPage = Math.max(2, index - windowSize);
            var endPage = Math.min(totalPages - 1, index + windowSize);

            var html = '<div class="d-flex align-items-center justify-content-between flex-wrap">';

            // Phần 1: Thông tin tổng
            var fromRecord = (index - 1) * size + 1;
            var toRecord = Math.min(index * size, total);
            html += '<div class="text-muted small mr-3 mb-1">';
            html += 'Hiển thị <b>' + fromRecord + '-' + toRecord + '</b> / <b>' + total.toLocaleString('vi-VN') + '</b> bản ghi';
            html += ' &nbsp;|&nbsp; Trang <b>' + index + '</b> / <b>' + totalPages.toLocaleString('vi-VN') + '</b>';
            html += '</div>';

            // Phần 2: Pagination buttons
            html += '<div class="d-flex align-items-center mb-1">';
            html += '<ul class="pagination pagination-sm m-0">';

            // [Trang đầu «]
            html += '<li class="page-item ' + (index <= 1 ? 'disabled' : '') + '">';
            html += '<a class="page-link" href="javascript:void(0)" onclick="' + (index > 1 ? cb + '(1)' : '') + '" title="Trang đầu">&laquo;</a>';
            html += '</li>';

            // [Lùi 10 ‹] — Chỉ hiện khi totalPages > 10
            if (totalPages > 10) {
                var back10 = Math.max(1, index - 10);
                html += '<li class="page-item ' + (index <= 1 ? 'disabled' : '') + '">';
                html += '<a class="page-link" href="javascript:void(0)" onclick="' + (index > 1 ? cb + '(' + back10 + ')' : '') + '" title="Lùi 10 trang">&lsaquo;&lsaquo;</a>';
                html += '</li>';
            }

            // [Trước]
            html += '<li class="page-item ' + (index <= 1 ? 'disabled' : '') + '">';
            html += '<a class="page-link" href="javascript:void(0)" onclick="' + (index > 1 ? cb + '(' + (index - 1) + ')' : '') + '" title="Trang trước">&lsaquo;</a>';
            html += '</li>';

            // [Trang 1] — Luôn hiện
            html += '<li class="page-item ' + (index === 1 ? 'active' : '') + '">';
            html += '<a class="page-link" href="javascript:void(0)" onclick="' + cb + '(1)">1</a>';
            html += '</li>';

            // [...] đầu (nếu cửa sổ bắt đầu từ trang > 2)
            if (startPage > 2) {
                html += '<li class="page-item disabled"><span class="page-link">&hellip;</span></li>';
            }

            // Các trang trong cửa sổ
            for (var i = startPage; i <= endPage; i++) {
                html += '<li class="page-item ' + (i === index ? 'active' : '') + '">';
                html += '<a class="page-link" href="javascript:void(0)" onclick="' + cb + '(' + i + ')">' + i + '</a>';
                html += '</li>';
            }

            // [...] cuối (nếu cửa sổ kết thúc trước trang cuối - 1)
            if (endPage < totalPages - 1) {
                html += '<li class="page-item disabled"><span class="page-link">&hellip;</span></li>';
            }

            // [Trang cuối] — Luôn hiện (nếu > 1 trang)
            if (totalPages > 1) {
                html += '<li class="page-item ' + (index === totalPages ? 'active' : '') + '">';
                html += '<a class="page-link" href="javascript:void(0)" onclick="' + cb + '(' + totalPages + ')">' + totalPages.toLocaleString('vi-VN') + '</a>';
                html += '</li>';
            }

            // [Sau]
            html += '<li class="page-item ' + (index >= totalPages ? 'disabled' : '') + '">';
            html += '<a class="page-link" href="javascript:void(0)" onclick="' + (index < totalPages ? cb + '(' + (index + 1) + ')' : '') + '" title="Trang sau">&rsaquo;</a>';
            html += '</li>';

            // [Tiến 10 ›] — Chỉ hiện khi totalPages > 10
            if (totalPages > 10) {
                var fwd10 = Math.min(totalPages, index + 10);
                html += '<li class="page-item ' + (index >= totalPages ? 'disabled' : '') + '">';
                html += '<a class="page-link" href="javascript:void(0)" onclick="' + (index < totalPages ? cb + '(' + fwd10 + ')' : '') + '" title="Tiến 10 trang">&rsaquo;&rsaquo;</a>';
                html += '</li>';
            }

            // [Trang cuối »]
            html += '<li class="page-item ' + (index >= totalPages ? 'disabled' : '') + '">';
            html += '<a class="page-link" href="javascript:void(0)" onclick="' + (index < totalPages ? cb + '(' + totalPages + ')' : '') + '" title="Trang cuối">&raquo;</a>';
            html += '</li>';

            html += '</ul>';

            // Phần 3: Input nhảy trang trực tiếp (khi > 10 trang)
            if (totalPages > 10) {
                var jumpId = 'paginationJumpInput_' + container.replace(/[^a-zA-Z0-9]/g, '');
                html += '&nbsp;<div class="input-group input-group-sm" style="width: 130px;">';
                html += '<input type="number" id="' + jumpId + '" class="form-control form-control-sm text-center" placeholder="Trang..." min="1" max="' + totalPages + '" style="height:30px;">';
                html += '<div class="input-group-append">';
                html += '<button class="btn btn-outline-secondary btn-sm" type="button" onclick="TableRenderer._jumpToPage(\'' + jumpId + '\', ' + totalPages + ', \'' + cb + '\')" style="height:30px;">Đi</button>';
                html += '</div></div>';
            }

            html += '</div></div>';

            $pager.html(html);

            // Bind Enter key cho input nhảy trang
            if (totalPages > 10) {
                var jumpId = 'paginationJumpInput_' + container.replace(/[^a-zA-Z0-9]/g, '');
                $('#' + jumpId).off('keypress').on('keypress', function (e) {
                    if (e.which === 13) {
                        e.preventDefault();
                        TableRenderer._jumpToPage(jumpId, totalPages, cb);
                    }
                });
            }
        },

        // Hàm helper nhảy trang
        _jumpToPage: function (inputId, totalPages, callbackName) {
            var val = parseInt($('#' + inputId).val());
            if (isNaN(val) || val < 1 || val > totalPages) {
                if (typeof Swal !== 'undefined') {
                    Swal.fire({ icon: 'warning', title: 'Số trang không hợp lệ', text: 'Vui lòng nhập từ 1 đến ' + totalPages.toLocaleString('vi-VN'), timer: 2000, showConfirmButton: false });
                }
                return;
            }
            // Gọi hàm callback (hỗ trợ dạng "NewsManage.changePage")
            var parts = callbackName.split('.');
            var fn = window;
            for (var i = 0; i < parts.length; i++) {
                fn = fn[parts[i]];
                if (!fn) return;
            }
            fn(val);
        },

        // Hàm gộp hàng (Rowspan)
        applyRowspan: function (containerSelector, colIndex) {
            var firstInstance = null;
            var rowCount = 1;
            $(containerSelector).find('tr').each(function () {
                var dimensionCell = $(this).find('td').eq(colIndex);
                if (firstInstance == null) {
                    firstInstance = dimensionCell;
                } else if (dimensionCell.text().trim() === firstInstance.text().trim() && dimensionCell.text().trim() !== "") {
                    dimensionCell.hide();
                    rowCount++;
                    firstInstance.attr('rowspan', rowCount).addClass('align-middle text-center bg-white');
                } else {
                    firstInstance = dimensionCell;
                    rowCount = 1;
                }
            });
        },

        // Hàm gộp cột (Colspan)
        applyColspan: function (containerSelector) {
            $(containerSelector).find('tr').each(function () {
                var firstInstance = null;
                var colCount = 1;
                $(this).find('td:not(.no-merge)').each(function () {
                    var currentCell = $(this);
                    if (firstInstance == null) {
                        firstInstance = currentCell;
                    } else if (currentCell.text().trim() === firstInstance.text().trim() && currentCell.text() !== "") {
                        currentCell.hide();
                        colCount++;
                        firstInstance.attr('colspan', colCount).addClass('align-middle text-center');
                    } else {
                        firstInstance = currentCell;
                        colCount = 1;
                    }
                });
            });
        },

        // Toast Notification
        showSuccessToast: function () {
            if (typeof Swal !== 'undefined') {
                const Toast = Swal.mixin({
                    toast: true,
                    position: 'top-end',
                    showConfirmButton: false,
                    timer: 2000,
                    timerProgressBar: true
                });
                Toast.fire({ icon: 'success', title: 'Cập nhật dữ liệu thành công' });
            }
        },

    };
})(jQuery);
