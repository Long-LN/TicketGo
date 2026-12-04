window.HallManage = {
    currentParams: {},
    isView: false,
    modalRequest: null,
    listRequest: null,
    listVersion: 0,
    opener: null,

    initializeList: function () {
        var self = this;
        $('#pagination-container').on('click', '[data-page]', function () {
            if (!this.disabled) self.changePage(Number(this.dataset.page));
        });
        $('#hallFilters').on('submit', function (event) {
            event.preventDefault();
            self.loadHallManageData(1);
        });
        $('#ddlActive').on('change', function () { self.loadHallManageData(1); });
        $('#hallDateRange').daterangepicker({
            autoUpdateInput: false, opens: 'left', linkedCalendars: true,
            locale: {
                format: 'DD/MM/YYYY', applyLabel: 'ÁP DỤNG', cancelLabel: 'XÓA LỌC', firstDay: 1,
                daysOfWeek: ['CN', 'T2', 'T3', 'T4', 'T5', 'T6', 'T7'],
                monthNames: ['Tháng 1', 'Tháng 2', 'Tháng 3', 'Tháng 4', 'Tháng 5', 'Tháng 6',
                    'Tháng 7', 'Tháng 8', 'Tháng 9', 'Tháng 10', 'Tháng 11', 'Tháng 12']
            }
        }).on('apply.daterangepicker', function (event, picker) {
            if (picker.startDate.isAfter(picker.endDate, 'day')) {
                Swal.fire('Thông báo', 'Từ ngày không được sau đến ngày.', 'warning');
                return;
            }
            $('#seatmapFromDate').val(picker.startDate.format('YYYY-MM-DD'));
            $('#seatmapToDate').val(picker.endDate.format('YYYY-MM-DD'));
            $('#hallRangeText').text(picker.startDate.format('DD/MM/YYYY') + ' - ' + picker.endDate.format('DD/MM/YYYY'));
            self.loadHallManageData(1);
        }).on('cancel.daterangepicker', function () {
            $('#seatmapFromDate, #seatmapToDate').val('');
            $('#hallRangeText').text('Tất cả thời gian');
            self.loadHallManageData(1);
        });
        $('#btnAddNew').on('click', function () { self.loadHallManageInfo(0, 1, this); });
        $('#show-table-body').on('click', '[data-mode]', function () {
            self.loadHallManageInfo(Number(this.dataset.id), Number(this.dataset.mode), this);
        }).on('click', '[data-action]', function () {
            self.changeHallStatus(Number(this.dataset.id), this.dataset.action);
        }).on('click', '[data-hall-meta]', function () {
            self.editHallMetadata(Number(this.dataset.hallMeta));
        });
        $('#hallModal').on('hidden.bs.modal', function () {
            $('#hallInfoPartial').empty();
            self.isView = false;
            if (self.opener && document.contains(self.opener)) {
                self.opener.focus();
            }
        });
        this.loadHallManageData(1);
    },

    editHallMetadata: async function (hallId) {
        try {
            var response = await $.getJSON(UrlRoot + 'SystemManage/HallManage_MetadataLocal', { hallId: hallId });
            if (response.ResponseCode !== 1 || response.Data?.HallId !== hallId) {
                Swal.fire('Thông báo', response.Description || 'Không tải được thông tin rạp.', 'warning');
                return;
            }
            var result = await Swal.fire({
                title: 'Sửa tên và ghi chú rạp',
                html: '<label for="opsHallName">Tên rạp</label><input id="opsHallName" class="swal2-input" maxlength="200">' +
                    '<label for="opsHallNote">Ghi chú</label><textarea id="opsHallNote" class="swal2-textarea" maxlength="500"></textarea>',
                showCancelButton: true, confirmButtonText: 'Lưu', cancelButtonText: 'Hủy', showLoaderOnConfirm: true,
                allowOutsideClick: function () { return !Swal.isLoading(); },
                didOpen: function () {
                    document.querySelector('#opsHallName').value = response.Data.HallName;
                    document.querySelector('#opsHallNote').value = response.Data.Note || '';
                },
                preConfirm: async function () {
                    var name = document.querySelector('#opsHallName').value.trim();
                    if (!name) { Swal.showValidationMessage('Tên rạp không được để trống.'); return false; }
                    try {
                        var saved = await $.ajax({ url: UrlRoot + 'SystemManage/HallManage_UpdateMetadataLocal', method: 'POST',
                            headers: { 'X-CSRF-TOKEN': $('#cmsMutationToken input[name="__RequestVerificationToken"]').val() },
                            data: { HallId: hallId, HallName: name, Note: document.querySelector('#opsHallNote').value } });
                        if (saved.ResponseCode !== 1) { Swal.showValidationMessage(saved.Description || 'Chưa lưu được thông tin rạp.'); return false; }
                        return saved;
                    } catch (_) { Swal.showValidationMessage('Không lưu được thông tin. Vui lòng kiểm tra quyền và thử lại.'); return false; }
                }
            });
            if (result.isConfirmed) this.loadHallManageData(this.currentParams.pageIndex || 1);
        } catch (_) { Swal.fire('Thông báo', 'Không tải được thông tin rạp.', 'warning'); }
    },

    loadHallManageData: function (pageIndex) {
        var fromDate = $('#seatmapFromDate').val() || null;
        var toDate = $('#seatmapToDate').val() || null;
        if (fromDate && toDate && fromDate > toDate) {
            Swal.fire('Thông báo', 'Từ ngày không được sau đến ngày.', 'warning');
            return;
        }
        var params = {
            keyWord: $('#txtSearch').val().trim(), status: $('#ddlActive').val(),
            venueId: 0,
            // Native ISO values keep chronological validation; MVC expects day/month/year.
            fromDate: fromDate ? moment(fromDate, 'YYYY-MM-DD', true).format('DD/MM/YYYY') : null,
            toDate: toDate ? moment(toDate, 'YYYY-MM-DD', true).format('DD/MM/YYYY') : null,
            pageIndex: Math.max(1, pageIndex || 1), pageSize: 10
        };
        // A newly entered keyword must start at page one, even via a pager click.
        if (['keyWord', 'status', 'fromDate', 'toDate'].some(key => params[key] !== this.currentParams[key])) {
            params.pageIndex = 1;
        }
        this.currentParams = params;
        var version = ++this.listVersion;
        if (this.listRequest) {
            this.listRequest.abort();
        }
        var self = this;
        this.listRequest = TableRenderer.load({
            url: UrlRoot + 'SystemManage/HallManage_Partial', container: '#show-table-body',
            paginationContainer: '#pagination-container', params: this.currentParams,
            funcName: 'HallManage.changePage', showToast: false,
            onSuccess: function () {
                if (version !== self.listVersion) {
                    return;
                }
                if ($('#show-table-body .hall-error').length) {
                    $('#pagination-container').empty();
                    return;
                }
                var total = Number($('#hdTotalRecords').val());
                var lastPage = Math.max(1, Math.ceil(total / params.pageSize));
                if (params.pageIndex > lastPage) {
                    self.loadHallManageData(lastPage);
                    return;
                }
                $('#pagination-container').html(Wp1Pagination.render(total, params.pageIndex, params.pageSize));
            }
        }).fail(function (xhr, status) {
            if (status === 'abort' || version !== self.listVersion) {
                return;
            }
            $('#show-table-body').html('<tr><td colspan="10" class="hall-error" role="alert">Không thể kết nối với máy chủ</td></tr>');
            $('#pagination-container').empty();
        }).always(function () {
            if (version === self.listVersion) {
                $('#btnSearch').prop('disabled', false).removeClass('overlay-wrapper');
                self.listRequest = null;
            }
        });
    },

    changePage: function (pageIndex) {
        this.loadHallManageData(pageIndex);
    },

    loadHallManageInfo: function (hallId, mode, opener) {
        var self = this;
        if (this.modalRequest) {
            this.modalRequest.abort();
        }
        this.opener = opener || document.activeElement;
        this.modalRequest = $.ajax({
            url: UrlRoot + 'SystemManage/HallManage_Info', type: 'GET', data: { hallID: hallId, type: mode },
            success: function (html) {
                // A denied/failed response must never open a stale editor.
                if (typeof html !== 'string' || !html.includes('id="hallForm"')) {
                    Swal.fire('Thông báo', 'Không thể tải thông tin rạp.', 'error');
                    return;
                }
                $('#hallInfoPartial').html(html);
                try {
                    self.initializeWizard();
                } catch (error) {
                    console.error('C02 wizard initialization failed.', error);
                    $('#hallInfoPartial').empty();
                    Swal.fire('Thông báo', 'Không thể khởi tạo sơ đồ rạp. Vui lòng kiểm tra dữ liệu và thử lại.', 'error');
                    return;
                }
                $('#hallModal').one('shown.bs.modal', function () {
                    $('#hallGeneralTitle').trigger('focus');
                    self.renderSeatMap();
                }).modal({ backdrop: 'static', keyboard: true, show: true });
            },
            error: function (xhr, status) {
                if (status !== 'abort') {
                    Swal.fire('Thông báo', xhr.responseJSON && xhr.responseJSON.Description || 'Không thể mở sơ đồ rạp. Vui lòng kiểm tra quyền và trạng thái rạp rồi thử lại.', 'error');
                }
            },
            complete: function () { self.modalRequest = null; }
        });
    },

    initializeWizard: function () {
        var self = this;
        this.isView = Number($('#hallForm').attr('data-mode')) === 3;
        this.saving = false;
        this.saveBlocked = false;
        this.localSaveKey = null;
        if (this.initializeSeatEditor) {
            this.initializeSeatEditor();
        }
        this.initializeSeatDraft();
        $('#hallForm').on('submit', function (event) { event.preventDefault(); });
        var backgroundPreviewUrl = null;
        var persistedBackgroundUrl = $('#hallBackgroundPreview').attr('src');
        var initialBackgroundState = $('#hallBackgroundState').text();
        $('#hallModal').one('hidden.bs.modal.hallBackground', function () {
            if (backgroundPreviewUrl) {
                URL.revokeObjectURL(backgroundPreviewUrl);
            }
        });
        $('#hallBackgroundPreview').on('error', function () {
            $(this).prop('hidden', true);
            $('#hallBackgroundError').text('Không thể hiển thị ảnh nền này.').prop('hidden', false);
            self.refreshBackground();
        }).on('load', function () {
            $(this).prop('hidden', !$(this).attr('src'));
            self.refreshBackground();
        });
        $('#hallBackgroundUpload').on('click', function () {
            if (!self.isView) {
                $('#hallBackgroundFile').trigger('click');
            }
        });
        $('#hallBackgroundComponent').on('dragover drop', function (event) {
            event.preventDefault();
            if (!self.isView && event.type === 'drop') {
                var files = event.originalEvent.dataTransfer.files;
                if (files.length === 1) {
                    $('#hallBackgroundFile')[0].files = files;
                    $('#hallBackgroundFile').trigger('change');
                }
            }
        });
        $('#hallBackgroundFile').on('change', function () {
            if (self.isView || !this.files.length) {
                return;
            }
            var file = this.files[0];
            $('#hallBackgroundRemove').prop('hidden', false);
            if (!/\.(png|jpe?g|webp|svg)$/i.test(file.name) || file.size <= 0 || file.size > 10 * 1024 * 1024
                || /\.svg$/i.test(file.name) && file.type && !/^image\/svg\+xml(?:;|$)/i.test(file.type)) {
                $('#hallBackgroundRemove').trigger('click');
                $('#hallBackgroundError').text('Vui lòng chọn ảnh PNG, JPG, JPEG, WebP tĩnh hoặc SVG không quá 10MB.').prop('hidden', false);
                this.value = '';
                self.refreshBackground();
                return;
            }
            if (backgroundPreviewUrl) {
                URL.revokeObjectURL(backgroundPreviewUrl);
            }
            backgroundPreviewUrl = URL.createObjectURL(file);
            $('#hallBackgroundError').prop('hidden', true).text('');
            $('#hallBackgroundPreview').attr('src', backgroundPreviewUrl).prop('hidden', false);
            $('#hallBackgroundState').text('Ảnh mới — chưa lưu.');
            self.refreshBackground();
        });
        $('#hallBackgroundRemove').on('click', function () {
            if (self.isView) {
                return;
            }
            if (backgroundPreviewUrl) {
                URL.revokeObjectURL(backgroundPreviewUrl);
                backgroundPreviewUrl = null;
            }
            $('#hallBackgroundFile').val('');
            if (persistedBackgroundUrl) {
                $('#hallBackgroundPreview').attr('src', persistedBackgroundUrl).prop('hidden', false);
            } else {
                $('#hallBackgroundPreview').removeAttr('src').prop('hidden', true);
            }
            $('#hallBackgroundState').text(initialBackgroundState);
            $('#hallBackgroundError').text('').prop('hidden', true);
            $(this).prop('hidden', true);
            self.refreshBackground();
        });
        $('#hallGeneralInfo [required]').on('input change', function () {
            if (self.isView) {
                return;
            }
            if (this.value.trim()) {
                $(this).removeAttr('aria-invalid');
                $('#' + this.id + 'Error').prop('hidden', true);
            }
        });
        var originalVenueAddress = $('#hallVenue').attr('title') || '';
        $('#hallVenue').on('change', function () {
            $(this).attr('title', this.value === this.dataset.originalVenue ? originalVenueAddress : '');
        });
        $('[data-add-category]').on('click', function () {
            if (self.isView) {
                return;
            }
            self.categories.push({ id: 0, key: 'draft:' + self.nextCategoryKey++, name: '', price: '', color: '#ca8a04', count: 0 });
            self.renderCategories();
            self.refreshSeatTypeOptions();
            $('#hallCategoryName' + (self.categories.length - 1)).trigger('focus');
        });
        $('#hallCategoryRows').on('click', '[data-remove-category]', function () {
            self.removeCategory(Number(this.dataset.removeCategory));
        }).on('input change', '[data-category-field]', function () {
            if (self.isView) {
                return;
            }
            var category = self.categories[Number(this.dataset.categoryIndex)];
            if (this.dataset.categoryField === 'name') {
                self.seats.forEach(function (seat) {
                    if (seat.CategoryKey === category.key) seat.SeatType = this.value;
                }, this);
            }
            category[this.dataset.categoryField] = this.value;
            if (this.dataset.categoryField === 'color') {
                $(this).siblings('.hall-color-value').text(this.value);
            }
            $('#hallValidationState').text('');
            self.renderSeats();
        }).on('focusout', '[data-category-field]', function () {
            if (!self.isView) {
                self.validateCategory(Number(this.dataset.categoryIndex));
            }
        });
        $('[data-seat-view]').on('click', function () {
            var visual = this.dataset.seatView === 'visual';
            $('[data-seat-view]').attr('aria-pressed', 'false');
            $(this).attr('aria-pressed', 'true');
            $('#hallSeatVisual').prop('hidden', !visual);
            $('#hallSeatList').prop('hidden', visual);
        });
        $('#hallValidateDraft').on('click', function () {
            if (self.isView) {
                return;
            }
            if (!self.validateGeneralInfo()) {
                $('#hallValidationState').text('Vui lòng kiểm tra các trường thông tin chung được đánh dấu. Bản nháp chưa được lưu.');
                return;
            }
            var valid = true;
            self.categories.forEach(function (category, index) {
                if (!self.validateCategory(index)) {
                    valid = false;
                }
            });
            $('#hallValidationState').text(valid
                ? self.validateSeatDraft() || 'Thông tin bản nháp hợp lệ; chưa lưu.'
                : 'Vui lòng kiểm tra các trường loại ghế được đánh dấu. Bản nháp chưa được lưu.');
            if (!valid) {
                $('#hallCategoryRows [aria-invalid="true"]').first().trigger('focus');
            }
        });
        $('#hallGeneralInfo :input').on('input change', function () { $('#hallValidationState').text(''); });
        this.refreshBackground();
        var background = $('#hallBackgroundPreview')[0];
        if (background.getAttribute('src') && background.complete && !background.naturalWidth) {
            $(background).trigger('error');
        }
    },

    initializeSeatDraft: function () {
        var self = this;
        var payload = $('#hallForm #hallReadData').text().trim();
        var data = payload ? JSON.parse(payload) : null;
        if (data !== null && (typeof data !== 'object' || Array.isArray(data))) {
            throw new Error('Invalid Hall read payload');
        }
        data = data || {};
        var readErrors = [];
        if (!payload && Number($('#hallForm').attr('data-mode')) !== 1) {
            readErrors.push('dữ liệu khởi tạo sơ đồ rạp');
        }
        // Dữ liệu đọc lỗi phải chặn lưu, không thay bằng ghế mẫu.
        function readArray(value, label) {
            if (value == null || (typeof value === 'string' && !value.trim())) {
                if (Number($('#hallForm').attr('data-mode')) !== 1 && label === 'danh sách ghế') readErrors.push(label);
                return [];
            }
            try {
                var rows = typeof value === 'string' ? JSON.parse(value) : value;
                if (rows === null) {
                    if (Number($('#hallForm').attr('data-mode')) !== 1 && label === 'danh sách ghế') readErrors.push(label);
                    return [];
                }
                if (!Array.isArray(rows) || rows.some(function (row) { return !row || typeof row !== 'object' || Array.isArray(row); })) {
                    throw new Error('Invalid read data');
                }
                return rows;
            } catch (error) {
                readErrors.push(label);
                return [];
            }
        }
        this.seats = readArray(data.SeatMapJson, 'danh sách ghế').map(function (seat) {
            return {
                SeatId: seat.SeatId ?? seat.seatId ?? 0,
                Row: seat.RowName ?? seat.rowName ?? '',
                Positon: String(seat.SeatNumber ?? seat.seatNumber ?? ''),
                HallSeatTypeId: seat.HallSeatTypeId ?? seat.hallSeatTypeId ?? 0,
                SeatType: seat.SeatTypeName ?? seat.seatTypeName ?? seat.SeatType ?? seat.seatType ?? '',
                Pos_X: Number(seat.Pos_X ?? seat.pos_X ?? seat.posX ?? 0),
                Pos_Y: Number(seat.Pos_Y ?? seat.pos_Y ?? seat.posY ?? 0),
                Width: Number(seat.Width ?? seat.width ?? 17),
                Height: Number(seat.Height ?? seat.height ?? 17)
            };
        });
        var counts = readArray(data.SeatTypeCountJson, 'số lượng ghế theo loại');
        this.categories = readArray(data.SeatTypeConfigJson, 'cấu hình loại ghế').map(function (category, index) {
            var id = category.HallSeatTypeId ?? category.hallSeatTypeId ?? 0;
            var name = category.SeatTypeName ?? category.seatTypeName ?? '';
            var count = counts.find(function (item) { return (item.SeatTypeName ?? item.seatTypeName) === name; });
            var actualSeats = self.seats.filter(function (seat) {
                return id > 0 && seat.HallSeatTypeId > 0 ? seat.HallSeatTypeId === id : name && seat.SeatType === name;
            }).length;
            return {
                id: id, key: id > 0 ? 'id:' + id : 'draft:' + index, name: name, originalName: name,
                price: category.DefaultPrice ?? category.defaultPrice ?? '',
                color: category.Color ?? category.color ?? '',
                sortOrder: category.SortOrder ?? category.sortOrder ?? 0,
                count: Math.max(actualSeats, Number(count ? count.SeatCount ?? count.seatCount : category.SeatCount ?? category.seatCount) || 0)
            };
        });
        if (!this.isView && !this.categories.length) {
            this.categories.push({ id: 0, key: 'draft:0', name: '', price: '', color: '#ca8a04', count: 0 });
        }
        this.nextCategoryKey = this.categories.length;
        if (Number($('#hallForm').attr('data-mode')) !== 1 && counts.reduce(function (sum, item) { return sum + Number(item.SeatCount ?? item.seatCount ?? 0); }, 0) !== this.seats.length) {
            readErrors.push('số ghế không khớp thống kê đã lưu');
        }
        this.originalSeatKeys = this.seats.map(function (seat) { return String(seat.Row).trim().toUpperCase() + ':' + Number(seat.Positon); });
        this.replacementSeatKeys = null;
        this.removedSeatKeys = [];
        this.draftSource = Number($('#hallForm').attr('data-mode')) === 1 ? 'manual' : 'persisted';
        this.declaredCapacity = Number(data.Capacity) || 0;
        $('#hallReadError').text(readErrors.length ? 'Không thể đọc ' + readErrors.join(', ') + '. Các trường trống không đại diện cho dữ liệu đã lưu.' : '').prop('hidden', !readErrors.length);
        this.seatReadFailed = readErrors.length > 0;
        this.seats.forEach(function (seat) {
            var category = self.categories.find(function (item) {
                return item.id > 0 && item.id === seat.HallSeatTypeId || String(item.name).trim().toLowerCase() === String(seat.SeatType).trim().toLowerCase();
            });
            if (category) seat.CategoryKey = category.key;
            if (!seat.SeatType && category) {
                seat.SeatType = category.name;
            }
        });
        // Giữ số ghế đã lưu để kiểm tra loại ghế trước khi sửa bản nháp.
        this.persistedUsedCategoryKeys = new Set(this.seats.map(function (seat) { return seat.CategoryKey; }).filter(Boolean));
        this.renderCategories();
        this.renderSeats();
    },

    renderCategories: function () {
        var self = this;
        var body = $('#hallCategoryRows').empty();
        this.categories.forEach(function (category, index) {
            var row = $('<tr>');
            [
                { field: 'name', suffix: 'Name', type: 'text', label: 'Tên loại ghế', placeholder: 'Nhập tên loại ghế' },
                { field: 'price', suffix: 'Price', type: 'number', label: 'Giá vé (VNĐ)', placeholder: 'Nhập giá vé' },
                { field: 'color', suffix: 'Color', type: 'color', label: 'Màu ghế' }
            ].forEach(function (field) {
                var id = 'hallCategory' + field.suffix + index;
                var input = $('<input>', {
                    id: id, type: field.type, class: 'hall-control', required: true,
                    'data-category-index': index, 'data-category-field': field.field,
                    'aria-label': field.label + ' ' + (index + 1), 'aria-describedby': id + 'Error',
                    placeholder: field.placeholder
                }).val(category[field.field]).prop('disabled', self.isView);
                if (field.field === 'price') {
                    input.attr({ min: '0', step: 'any' });
                }
                var cell = $('<td>').append(input);
                if (field.field === 'color') {
                    cell.append($('<span>', { class: 'hall-color-value' }).text(category.color || 'Chưa có màu'));
                }
                cell.append($('<span>', { id: id + 'Error', class: 'hall-error', hidden: true }));
                row.append(cell);
            });
            row.append($('<td>', { class: 'hall-category-seat-count' }).text(category.count));
            var remove = $('<button>', {
                type: 'button', class: 'hall-button hall-button-outline', 'data-remove-category': index,
                'aria-label': 'Xóa loại ghế ' + (index + 1),
                title: self.categories.length === 1 ? 'Giữ ít nhất một loại ghế.' : 'Xóa loại ghế khỏi bản nháp; cần chọn lại loại cho ghế liên quan.'
            }).text('Xóa').prop('disabled', self.isView || self.categories.length === 1);
            row.append($('<td>').append(remove));
            body.append(row);
        });
        $('#hallCategoriesEmpty').prop('hidden', this.categories.length > 0);
        $('#hallValidationState').text('');
    },

    removeCategory: async function (index) {
        var category = this.categories[index];
        if (this.isView || this.saving || this.saveBlocked || !category || this.categories.length <= 1) {
            return;
        }
        if (category.id > 0 && this.persistedUsedCategoryKeys?.has(category.key)) {
            $('#hallSaveState').text('Loại ghế này còn được dùng trong dữ liệu đã lưu. Hãy giữ loại ghế, chuyển hoặc xóa các ghế liên quan rồi Lưu. Sau khi mở lại rạp, xóa loại ghế không còn được dùng và Lưu lần nữa. Bản nháp hiện tại được giữ nguyên.');
            return;
        }
        // Removing populated draft fields requires an explicit choice; never discard silently.
        if (String(category.name).trim() || String(category.price).trim()) {
            var result = await Swal.fire({
                title: 'Xác nhận', text: 'Xóa loại ghế này khỏi bản nháp cục bộ?', icon: 'warning',
                showCancelButton: true, confirmButtonText: 'XÓA', cancelButtonText: 'HỦY'
            });
            if (!result.isConfirmed || this.isView || this.saving || this.saveBlocked || this.categories[index] !== category || this.categories.length <= 1) {
                return;
            }
        }
        this.categories.splice(index, 1);
        this.renderCategories();
        this.renderSeats();
        $('[data-add-category]').trigger('focus');
    },

    validateCategory: function (index) {
        var category = this.categories[index];
        var errors = {
            Name: String(category.name).trim() ? '' : 'Vui lòng nhập tên loại ghế.',
            Price: String(category.price).trim() && (window.TicketLocal ? Number.isSafeInteger(Number(category.price)) && Number(category.price) >= 0 : Number.isFinite(Number(category.price)) && Number(category.price) > 0) ? '' : (window.TicketLocal ? 'Vui lòng nhập giá vé nguyên không âm.' : 'Vui lòng nhập giá vé lớn hơn 0.'),
            Color: /^#[0-9a-f]{6}$/i.test(category.color) ? '' : 'Vui lòng chọn màu ghế.'
        };
        Object.keys(errors).forEach(function (field) {
            var id = '#hallCategory' + field + index;
            $(id).attr('aria-invalid', errors[field] ? 'true' : 'false');
            $(id + 'Error').text(errors[field]).prop('hidden', !errors[field]);
        });
        return !errors.Name && !errors.Price && !errors.Color;
    },

    renderSeats: function () {
        this.refreshSeatValidation();
        this.refreshSeatTypeOptions();
        this.renderTableExel(this.seats);
    },

    renderPreparedState: function () {
        $('#hallPreparedCount').text(this.seats.length);
        $('#hallPreparedState').text(this.seatReadFailed ? 'Không thể xác minh dữ liệu ghế đã lưu. Vui lòng mở lại rạp.' :
            !this.seats.length ? 'Chưa cấu hình ghế. Import Excel hoặc thêm ghế để bắt đầu.' :
            this.draftSource === 'persisted' ? 'Đã tải đầy đủ dữ liệu ghế đã lưu.' :
            this.draftSource === 'import' ? 'Đã chuẩn bị ghế từ Excel; bản nháp chưa lưu.' : 'Ghế đã được chuẩn bị trong bản nháp; chưa lưu.');
        $('#hallCapacityNote').text(this.declaredCapacity && this.declaredCapacity !== this.seats.length ? 'Sức chứa khai báo: ' + this.declaredCapacity + '. Số ghế cấu hình thực tế: ' + this.seats.length + '.' : '');
    },

    refreshBackground: function () {
        var hasBackground = !!$('#hallBackgroundPreview').attr('src') && !$('#hallBackgroundPreview').prop('hidden');
        $('#hallBackgroundComponent').toggleClass('has-background', hasBackground);
        $('#hallBackgroundPrompt').text(hasBackground ? 'Đổi ảnh' : 'Chọn ảnh');
        if (this.syncSeatBackground) {
            this.syncSeatBackground();
        }
    },

    validateGeneralInfo: function () {
        if (this.isView) {
            return true;
        }
        var firstInvalid = null;
        $('#hallGeneralInfo [required]').each(function () {
            var invalid = !this.value.trim();
            $(this).attr('aria-invalid', invalid ? 'true' : 'false');
            $('#' + this.id + 'Error').prop('hidden', !invalid);
            if (invalid && !firstInvalid) {
                firstInvalid = this;
            }
        });
        if (firstInvalid) {
            firstInvalid.focus();
        }
        return !firstInvalid;
    },

    changeHallStatus: function (hallId, action) {
        // Không đổi trạng thái từ danh sách khi form rạp đang mở.
        if ($('#hallModal').hasClass('show') || this.modalRequest) {
            return;
        }
        if (!['DELETE', 'CLOSE', 'OPEN'].includes(action)) {
            return;
        }
        var self = this;
        var verb = action === 'DELETE' ? 'xóa' : action === 'OPEN' ? 'mở' : 'đóng';
        Swal.fire({
            title: 'Xác nhận', text: 'Bạn có chắc chắn muốn ' + verb + ' rạp này không?',
            icon: 'warning', showCancelButton: true, confirmButtonText: 'XÁC NHẬN', cancelButtonText: 'HỦY'
        }).then(function (result) {
            if (!result.isConfirmed) {
                return;
            }
            AjaxHelper.post(UrlRoot + 'SystemManage/' + (action === 'DELETE' ? 'HallManage_Delete' : 'HallManage_ChangeStatus'),
                { hallId: hallId, action: action }, function (response) {
                    if (!response || response.ResponseCode !== 1) {
                        Swal.fire('Thông báo', response && response.Description || 'Không thể thực hiện thao tác.', 'error');
                        return;
                    }
                    self.loadHallManageData(self.currentParams.pageIndex);
                });
        });
    }
};
