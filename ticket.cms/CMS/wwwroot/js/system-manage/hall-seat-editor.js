Object.assign(window.HallManage, {
    initializeSeatEditor: function () {
        var self = this;
        this.currentPage = 1;
        this.pageSize = 10;
        this.seatToolMode = this.isView ? 'move' : 'select';
        this.isTemporaryPan = false;
        this.isSeatAreaSelecting = false;
        this.seatSelectionStart = null;
        this.seatSelectionDragThreshold = 5;
        this.dragInfo = null;
        this.lastPickedSeat = null;
        this.importing = false;
        $('#hallImportSeats').on('click', function () { self.triggerImport(); });
        $('#fileImport').on('change', function () { self.handleFile(this); });
        $('#hallExportSeats').on('click', function () { self.exportExcel(Number($('#hallForm').attr('data-hall-id'))); });
        $('#btnHallSeatSelectMode').on('click', function () { self.setSeatToolMode('select'); });
        $('#btnHallSeatMoveMode').on('click', function () { self.setSeatToolMode('move'); });
        $('#hallMapFit').on('click', function () { if (self.hallPanZoom) { self.hallPanZoom.fit(); self.hallPanZoom.center(); } });
        $('#hallMapReadable').on('click', function () {
            if (!self.hallPanZoom || !self.seats.length) return;
            var rect = document.querySelector('#all-seats .seat-group rect');
            var scale = rect && rect.getScreenCTM().a;
            if (scale > 0) self.hallPanZoom.zoomBy(Math.max(1, 32 / (Number(rect.getAttribute('width')) * scale)));
        });
        $('#hallAddSeat').on('click', function () { self.openSeatEditor(-1); });
        $('#hallEditSeat').on('click', function () { self.openSeatEditor(); });
        $('#hallBatchSeatType').on('click', function () { self.openBatchSeatType(); });
        $('#hallApplyBatchSeatType').on('click', function () { self.applyBatchSeatType(); });
        $('#hallCancelBatchSeatType').on('click', function () { self.closeSeatDialog(); });
        $('#hallDeleteSeats').on('click', function () { self.deleteSelectedSeats(); });
        $('#hallSaveSeat').on('click', function () { self.saveSeatEditor(); });
        $('#hallCancelSeat, [data-cancel-seat-dialog]').on('click', function () { self.closeSeatDialog(); });
        $('#hallConfirmDeleteSeat').on('click', function () { self.confirmDeleteSeats(); });
        this.activeSeatDialog = null;
        this.seatEditorTarget = null;
        this.deleteSeatTargets = null;
        this.singleSeatTypeTarget = null;
        $('#hallConfirmSingleSeatType').on('click', function () { self.confirmSingleSeatType(); });
        $('[data-cancel-single-seat-type]').on('click', function () { self.closeSingleSeatTypeEditor(); });
        $('#hallForm .hall-seat-type-overlay').on('click', function (event) {
            if (event.target === this) self.closeSeatDialog();
        }).on('keydown', function (event) {
            if (event.key === 'Escape') {
                event.preventDefault();
                event.stopPropagation();
                self.closeSeatDialog();
            } else if (event.key === 'Tab') {
                var controls = [...this.querySelectorAll('button:not(:disabled), select:not(:disabled), input:not(:disabled):not([type="hidden"])')];
                var first = controls[0], last = controls[controls.length - 1];
                if (event.shiftKey && document.activeElement === first || !event.shiftKey && document.activeElement === last) {
                    event.preventDefault();
                    (event.shiftKey ? last : first).focus();
                }
            }
        });
        $('#checkAllSeats').on('change', function () { self.toggleAllSeats(this); });
        $('#hallSaveAll').on('click', function () { self.saveHallManage(); });
        $('[data-seat-view="visual"]').on('click.hallEditor', function () {
            setTimeout(function () { if ($('#hallForm').length) self.renderSeatMap(); }, 0);
        });
        // Phím cách tạm kéo khung nhìn, không đổi công cụ ghế đang chọn.
        $(document).off('.hallEditor').on('keydown.hallEditor', function (event) {
            if (event.code !== 'Space' || event.repeat || self.isView || self.saving || self.saveBlocked ||
                self.seatToolMode !== 'select' || !$('#hallSeatVisual').is(':visible') ||
                $(event.target).is('input, textarea, select, button') || self.dragInfo) return;
            event.preventDefault();
            self.setTemporaryPan(true);
        }).on('keyup.hallEditor', function (event) {
            if (event.code === 'Space') self.setTemporaryPan(false);
        });
        $(window).off('blur.hallEditor').on('blur.hallEditor', function () { self.setTemporaryPan(false); });
        $('#hallModal').off('hide.bs.modal.hallEditor').on('hide.bs.modal.hallEditor', function (event) {
            if (self.saving || self.activeSeatDialog) event.preventDefault();
        }).one('hidden.bs.modal.hallEditor', function () {
            self.singleSeatTypeTarget = null;
            self.singleSeatTypeOpener = null;
            $(document).off('.hallEditor');
            $(window).off('.hallEditor');
            if (self.hallPanZoom) self.hallPanZoom.destroy();
            self.hallPanZoom = null;
            self.dragInfo = null;
        });
        this.bindSeatDropZone();
    },

    getLoaiGheData: function () {
        return this.categories.map(function (category) {
            var item = {
                SeatTypeName: String(category.name).trim(), DefaultPrice: Number(category.price),
                Color: category.color, SortOrder: Number(category.sortOrder) || 0
            };
            if (category.id > 0) item.HallSeatTypeId = category.id;
            return item;
        });
    },

    getSeatTextColor: function (color) {

        var rgb = /^#([0-9a-f]{6})$/i.exec(color);
        var channels = rgb ? [0, 2, 4].map(function (offset) {
            var channel = parseInt(rgb[1].slice(offset, offset + 2), 16) / 255;
            return channel <= 0.04045 ? channel / 12.92 : Math.pow((channel + 0.055) / 1.055, 2.4);
        }) : [1, 1, 1];
        var luminance = channels[0] * 0.2126 + channels[1] * 0.7152 + channels[2] * 0.0722;
        return luminance > 0.179 ? '#000000' : '#ffffff';
    },

    syncCategoryCounts: function () {
        var self = this;
        this.categories.forEach(function (category, index) {
            category.count = self.seats.filter(function (seat) {
                return seat.CategoryKey ? seat.CategoryKey === category.key : String(seat.SeatType).trim().toLowerCase() === String(category.name).trim().toLowerCase();
            }).length;
            $('#hallCategoryRows tr').eq(index).find('.hall-category-seat-count').text(category.count);
        });
    },

    syncSeatBackground: function () {
        var source = $('#hallBackgroundPreview').attr('src');
        var image = $('#hallSeatBackground');
        if (source && !$('#hallBackgroundPreview').prop('hidden')) {
            image.attr('href', source).css('display', '');
        } else {
            image.removeAttr('href').css('display', 'none');
        }
    },

    validateSeatDraft: function () {
        if (this.seatReadFailed) return 'Không thể lưu khi dữ liệu ghế hiện có chưa đọc đầy đủ. Vui lòng mở lại rạp.';
        if (Number($('#hallForm').attr('data-hall-id')) > 0 && !Array.isArray(this.originalSeatKeys)) return 'Chưa xác minh danh sách ghế đã lưu. Vui lòng mở lại rạp.';
        if (this.persistedUsedCategoryKeys && [...this.persistedUsedCategoryKeys].some(key => !this.categories.some(category => category.key === key)))
            return 'Hãy giữ loại ghế đang được dùng trong dữ liệu đã lưu, Lưu thay đổi ghế rồi mở lại rạp trước khi xóa loại ghế đó và Lưu lần nữa.';
        var current = new Set(this.seats.map(function (seat) { return String(seat.Row).trim().toUpperCase() + ':' + Number(seat.Positon); }));
        var base = this.replacementSeatKeys || this.originalSeatKeys || [];
        var removed = this.removedSeatKeys || [];
        if (base.some(function (key) { return !current.has(key) && !removed.includes(key); })) return 'Có ghế bị thiếu ngoài thao tác xóa hoặc Import. Đã chặn lưu; vui lòng mở lại rạp.';
        if (!this.categories.length) return 'Vui lòng khai báo ít nhất một loại ghế.';
        var names = new Set();
        var invalid = this.categories.some(function (category) {
            var name = String(category.name).trim().toLowerCase();
            var validPrice = String(category.price).trim() && (window.TicketLocal
                ? Number.isSafeInteger(Number(category.price)) && Number(category.price) >= 0
                : Number.isFinite(Number(category.price)) && Number(category.price) > 0);
            if (!name || names.has(name) || !validPrice ||
                !/^#[0-9a-f]{6}$/i.test(category.color)) return true;
            names.add(name);
            return false;
        });
        if (invalid) return window.TicketLocal ? 'Mỗi loại ghế cần có tên duy nhất, giá vé nguyên không âm và màu hợp lệ.' : 'Mỗi loại ghế cần có tên duy nhất, giá vé lớn hơn 0 và màu hợp lệ.';
        if (!this.seats.length) return 'Vui lòng thêm ghế hoặc Import file Excel trước khi lưu.';
        this.refreshSeatValidation();
        if (!this.getGheData().isValid) return 'Vui lòng xử lý ghế trùng vị trí, số ghế không hợp lệ hoặc loại ghế không khớp.';
        return '';
    },

    // Lưu thông tin, ghế rồi tọa độ là các bước riêng; lỗi mạng phải mở lại điều khiển.
    saveHallManage: async function () {
        if (this.isView || this.saving || this.saveBlocked || this.importing) return;
        if (!this.validateGeneralInfo()) return;
        var error = this.validateSeatDraft();
        if (error) { $('#hallSaveState').text(error); return; }
        var self = this;
        var hallId = Number($('#hallForm').attr('data-hall-id')) || 0;
        var data = {
            HallName: $('#hallName').val().trim(), Note: $('#hallNote').val(),
            VenueId: Number($('#hallVenue').val()), Scale: $('#hallScale').val().trim(),
            Capacity: this.seats.length,
            BackgroundImageUrl: $('#hallForm').attr('data-background-image-url') || null,
            SeatTypesJson: JSON.stringify(this.getLoaiGheData()),
            SeatsJson: JSON.stringify(this.getGheData().data)
        };
        if (hallId > 0) {
            data.HallId = hallId;
            data.TempHallId = hallId;
            var currentKeys = new Set(this.seats.map(function (seat) { return String(seat.Row).trim().toUpperCase() + ':' + Number(seat.Positon); }));
            data.SeatMapEditIntentJson = JSON.stringify({
                OriginalSeatKeys: this.originalSeatKeys,
                ReplacementSeatKeys: this.replacementSeatKeys,
                RemovedSeatKeys: this.removedSeatKeys.filter(function (key) { return !currentKeys.has(key); })
            });
        }
        if (!Number.isInteger(data.VenueId) || data.VenueId <= 0 || data.VenueId > 2147483647) {
            $('#hallSaveState').text('Vui lòng chọn địa điểm hợp lệ.');
            return;
        }
        var coordinatesJson = JSON.stringify(this._collectSeatCoordinates());
        if (window.TicketLocal) {
            this.localSaveKey = this.localSaveKey || window.crypto.randomUUID();
            data.SaveKey = this.localSaveKey;
            data.CoordinatesJson = coordinatesJson;
        }
        var backgroundFile = $('#hallBackgroundFile')[0].files && $('#hallBackgroundFile')[0].files[0];
        var saveData = data;
        if (backgroundFile) {
            saveData = new FormData();
            Object.keys(data).forEach(function (key) { saveData.append(key, data[key] == null ? '' : data[key]); });
            saveData.append('BackgroundImage', backgroundFile);
        }
        var controls = [];
        $('#hallForm :input').each(function () { controls.push({ element: this, disabled: this.disabled }); this.disabled = true; });
        this.saving = true;
        $('#hallSaveState').text('Đang lưu...');
        try {
            var result = await $.ajax({ url: UrlRoot + 'SystemManage/' + (hallId > 0 ? 'HallManage_Update' : 'HallManage_Insert'), type: 'POST', data: saveData,
                processData: !backgroundFile, contentType: backgroundFile ? false : 'application/x-www-form-urlencoded; charset=UTF-8' });
            if (!result || !(result.ResponseCode > 0)) {
                if (window.TicketLocal && result && (result.Extend === 'HALL_METADATA_NOT_PERSISTED' || result.Extend === 'HALL_METADATA_INPUT_REJECTED')) {
                    this.localSaveKey = null;
                }
                if (window.TicketLocal && result && result.Extend === 'HALL_ATOMIC_REQUEST_CONFLICT') {
                    this.saveBlocked = true;
                }
                throw new Error(result && result.Description || 'Không thể lưu rạp.');
            }
            if (!hallId) {
                hallId = Number(result.Extend);
                if (!Number.isInteger(hallId) || hallId <= 0) throw new Error('Rạp đã được tạo nhưng không nhận được mã rạp để lưu tọa độ.');
                $('#hallForm').attr('data-hall-id', hallId);
            }
            if (!window.TicketLocal) {
                result = await $.ajax({ url: UrlRoot + 'SystemManage/HallManage_UpdateSeatCoordinates', type: 'POST',
                    data: { hallId: hallId, coordinatesJson: coordinatesJson } });
                if (!result || !(result.ResponseCode > 0)) {
                    throw new Error(result && result.Description || 'Không thể lưu tọa độ ghế.');
                }
            }
            this.saving = false;
            $('#hallModal').modal('hide');
            this.loadHallManageData(this.currentParams.pageIndex || 1);
        } catch (failure) {
            // Bước trước có thể đã lưu; không tự hoàn tác hoặc gửi lại yêu cầu tạo rạp.
            this.saveBlocked = this.saveBlocked || !window.TicketLocal;
            var message = failure.responseJSON && (failure.responseJSON.Description || failure.responseJSON.message) || failure.message || 'Không thể kết nối máy chủ.';
            $('#hallSaveState').text(message + (window.TicketLocal && !this.saveBlocked
                ? ' Có thể bấm Lưu lại để kiểm tra và hoàn tất cùng lần lưu. Giữ nguyên nội dung nếu lần trước mất kết nối.'
                : ' Đã dừng lưu. Thao tác trước đó có thể đã thành công; hãy đóng và tải lại danh sách để kiểm tra trước khi thử lại.'));
        } finally {
            this.saving = false;
            controls.forEach(function (control) { control.element.disabled = control.disabled; });
            $('#hallSaveAll').prop('disabled', self.saveBlocked);
            this.syncSeatSelectionToTable();
        }
    },

    escapeHtml: function (value) {
        return $('<div>').text(value == null ? '' : String(value)).html();
    },

    triggerImport: function () {
        if (this.isView || this.saving || this.saveBlocked) return;
        $('#fileImport').click();
    },

    handleFile: function (input) {
        if (this.isView || this.saving || this.saveBlocked) return;
        if (input.files && input.files[0]) this.importSeatFile(input.files[0]);
    },

    importSeatFile: function (file) {
        if (this.isView || this.saving || this.saveBlocked || this.importing) return;
        var _this = this;
        if (!file) return;

        var extension = file.name.split('.').pop().toLowerCase();
        if (window.TicketLocal && (extension !== 'xlsx' || file.size > 10 * 1024 * 1024)) {
            Swal.fire('File không hợp lệ', 'Vui lòng dùng file XLSX không quá 10MB; chuyển XLS sang XLSX trước khi nhập.', 'warning');
            $('#fileImport').val('');
            return;
        }
        if (extension !== 'xlsx' && extension !== 'xls') {
            Swal.fire('File không hợp lệ', 'Vui lòng chọn file Excel định dạng .xlsx hoặc .xls.', 'warning');
            $('#fileImport').val('');
            return;
        }

        if (this.listGheData.length > 0 && !window.confirm('Import sẽ thay thế danh sách ghế hiện tại. Bạn có muốn tiếp tục?')) {
            $('#fileImport').val('');
            return;
        }

        var editorForm = $('#hallForm')[0];
        var formData = new FormData();
        formData.append('fileImport', file);

        this.importing = true;
        if (typeof Utils !== 'undefined' && Utils.Loading) Utils.Loading();
        $.ajax({
            url: UrlRoot + 'SystemManage/HallManage_ImportExcel',
            type: 'POST',
            data: formData,
            processData: false,
            contentType: false,
            success: function (res) {
                if (!document.contains(editorForm)) return;
                if (!res || !res.success) {
                    Swal.fire('Import thất bại', res && res.message ? res.message : 'Không thể đọc dữ liệu file Excel.', 'error');
                    $('#fileImport').val('');
                    return;
                }

                _this.currentPage = 1;
                _this.clearPickedSeats();
                _this.renderTableExel(res.data || []);
                _this.replacementSeatKeys = _this.seats.map(function (seat) { return String(seat.Row).trim().toUpperCase() + ':' + Number(seat.Positon); });
                _this.removedSeatKeys = [];
                _this.draftSource = 'import';
                _this.renderPreparedState();
                Swal.fire({
                    icon: 'success',
                    title: 'Import thành công',
                    text: 'Đã đọc ' + _this.listGheData.length + ' ghế từ file Excel.',
                    timer: 1800,
                    showConfirmButton: false
                });
            },
            error: function () {
                Swal.fire('Import thất bại', 'Đã có lỗi xảy ra trong quá trình tải file.', 'error');
            },
            complete: function () {
                if (document.contains(editorForm)) {
                    _this.importing = false;
                    $('#fileImport').val('');
                }
                if (typeof Utils !== 'undefined' && Utils.UnLoading) Utils.UnLoading();
            }
        });
    },

    bindSeatDropZone: function () {
        var _this = this;
        var map = document.getElementById('hall-map-container');
        if (!map || this.isView) return;

        map.ondragenter = map.ondragover = function (event) {
            event.preventDefault();
            event.stopPropagation();
            $('#seatMapDropHint').prop('hidden', false);
        };

        map.ondragleave = function (event) {
            if (!map.contains(event.relatedTarget)) $('#seatMapDropHint').prop('hidden', true);
        };

        map.ondrop = function (event) {
            event.preventDefault();
            event.stopPropagation();
            $('#seatMapDropHint').prop('hidden', true);
            var files = event.dataTransfer && event.dataTransfer.files;
            if (files && files[0]) _this.importSeatFile(files[0]);
        };
    },

    renderTableExel: function (data) {
        var _this = this;
        var shouldRenderMap = Array.isArray(data);
        if (shouldRenderMap) {
            this.listGheData = data.map(function (item, index) {
                var category = _this.categories.find(function (c) {
                    return item.CategoryKey ? c.key === item.CategoryKey :
                        String(c.name).trim().toLowerCase() === String(item.SeatType || item.SeatTypeName || item.seatTypeName || '').trim().toLowerCase();
                });
                return {
                    SeatId: item.SeatId || item.seatId || 0,
                    STT: index + 1,
                    Row: item.Row || item.RowName || item.rowName || '',
                    Positon: String(item.Positon || item.SeatNumber || item.seatNumber || ''),
                    SeatType: item.SeatType || item.SeatTypeName || item.seatTypeName || '',
                    HallSeatTypeId: item.HallSeatTypeId || item.hallSeatTypeId || 0,
                    CategoryKey: item.CategoryKey || (category && category.key),
                    Pos_X: Number(item.Pos_X || item.pos_X || item.posX || 0),
                    Pos_Y: Number(item.Pos_Y || item.pos_Y || item.posY || 0),
                    Width: Number(item.Width || item.width || 0),
                    Height: Number(item.Height || item.height || 0),
                    IsDuplicate: Boolean(item.IsDuplicate),
                    ErrorMessage: item.ErrorMessage || ''
                };
            });
            this.refreshSeatValidation();
        }
        this.refreshSeatValidation();
        this.syncCategoryCounts();
        this.renderPreparedState();
        $('#hallSeatsEmpty').prop('hidden', this.listGheData.length > 0);

        this.listGheData.forEach(function (item, index) { item.STT = index + 1; });
        $('#seatMapEmptyState').prop('hidden', this.listGheData.length > 0);
        $('#tableEmptyState').prop('hidden', this.listGheData.length > 0);
        $('#tblGhe').prop('hidden', this.listGheData.length === 0);

        if (this.listGheData.length === 0) {
            $('#tblGhe tbody').empty();
            $('#paginationContainer').empty();
            $('#hall-legend-container').empty();
            $('#all-seats').empty();
            if (this.hallPanZoom) {
                this.hallPanZoom.destroy();
                this.hallPanZoom = null;
            }
            this.syncSeatSelectionToTable();
            return;
        }

        var totalPages = Math.ceil(this.listGheData.length / this.pageSize);
        if (this.currentPage > totalPages) this.currentPage = totalPages;
        var listLoaiGheStep1 = this.getLoaiGheData();
        var startIndex = (this.currentPage - 1) * this.pageSize;
        var pagedData = this.listGheData.slice(startIndex, startIndex + this.pageSize);
        var isView = this.isView;
        var html = '';
        pagedData.forEach(function (item, pageIndex) {
            var dataIndex = startIndex + pageIndex;
            var match = listLoaiGheStep1.find(function (seatType) {
                return seatType.SeatTypeName && item.SeatType &&
                    seatType.SeatTypeName.trim().toLowerCase() === item.SeatType.trim().toLowerCase();
            });
            var rowClass = '';
            var statusHtml = '';

            if (item.IsInvalid) {
                rowClass = 'table-danger';
                statusHtml = '<span class="text-danger font-weight-bold">Thiếu thông tin</span>';
            } else if (item.IsDuplicate) {
                rowClass = 'table-warning';
                statusHtml = '<span class="text-danger font-weight-bold">Trùng vị trí</span>';
            } else if (!match) {
                rowClass = 'table-danger';
                statusHtml = '<span class="text-danger font-weight-bold">Loại không khớp</span>';
            } else {
                statusHtml = '<span class="text-success small">Hợp lệ</span>';
            }

            var seatTypeColor = match && match.Color ? match.Color : '#6c757d';
            html += '<tr class="' + rowClass + '" data-seat-index="' + dataIndex + '">';
            if (!isView) {
                html += '<td class="hall-seat-select"><input type="checkbox" class="seat-row-check" aria-label="Chọn ghế ' +
                    _this.escapeHtml((item.Row || '') + (item.Positon || '')) + '" onchange="HallManage.selectSeatFromTable(' + dataIndex + ', this)" /></td>';
            }
            html += '<td class="hall-seat-index">' + (dataIndex + 1) + '</td>' +
                '<td class="hall-seat-row-name font-weight-bold text-primary">' + _this.escapeHtml(item.Row) + '</td>' +
                '<td class="hall-seat-number">' + _this.escapeHtml(item.Positon) + '</td>' +
                '<td class="hall-seat-type"><span class="seat-type-badge" title="' + _this.escapeHtml(item.SeatType) + '" style="background-color:' + _this.escapeHtml(seatTypeColor) + ';color:' + _this.getSeatTextColor(seatTypeColor) + '">' +
                _this.escapeHtml(item.SeatType) + '</span></td>' +
                '<td class="hall-seat-validation">' + statusHtml + '</td>';
            if (!isView) {
                var seatLabel = _this.escapeHtml((item.Row || '') + (item.Positon || ''));
                var disabled = _this.saving || _this.saveBlocked ? ' disabled' : '';
                html += '<td class="hall-seat-actions text-nowrap">' +
                    '<div class="hall-seat-action-group"><button type="button" class="hall-seat-action hall-seat-action-edit" title="Sửa loại ghế ' + seatLabel + '" aria-label="Sửa loại ghế ' + seatLabel + '"' + disabled + ' onclick="HallManage.openSingleSeatTypeEditor(' + dataIndex + ', this)"><i class="fas fa-pen" aria-hidden="true"></i> Sửa loại</button>' +
                    '<button type="button" class="hall-seat-action hall-seat-action-delete" title="Xóa ghế ' + seatLabel + '" aria-label="Xóa ghế ' + seatLabel + '"' + disabled + ' onclick="HallManage.deleteSeat(' + dataIndex + ')"><i class="fas fa-trash" aria-hidden="true"></i> Xóa</button>' +
                    '</div></td>';
            }
            html += '</tr>';
        });

        $('#tblGhe tbody').html(html);
        $('#checkAllSeats').prop('checked', false);
        this.syncSeatSelectionToTable();
        this.renderPaginationImport();

        if (shouldRenderMap) this.renderSeatMap();
    },

    refreshSeatValidation: function () {
        var counts = Object.create(null);
        this.listGheData.forEach(function (item) {
            var key = String(item.Row || '').trim().toUpperCase() + '|' + String(Number(item.Positon));
            counts[key] = (counts[key] || 0) + 1;
        });

        this.listGheData.forEach(function (item) {
            var key = String(item.Row || '').trim().toUpperCase() + '|' + String(Number(item.Positon));
            item.IsInvalid = !String(item.Row || '').trim() || !Number.isInteger(Number(item.Positon)) || Number(item.Positon) <= 0 || !String(item.SeatType || '').trim();
            item.IsDuplicate = counts[key] > 1;
            item.ErrorMessage = item.IsInvalid ? 'Thiếu thông tin ghế' : item.IsDuplicate ? 'Trùng vị trí ghế' : '';
        });
    },

    getSelectedSeatIndexes: function () {
        var indexes = {};
        $('#all-seats .seat-group.picked').each(function () {
            indexes[parseInt($(this).attr('data-index'), 10)] = true;
        });
        $('#tblGhe .seat-row-check:checked').each(function () {
            indexes[parseInt($(this).closest('tr').attr('data-seat-index'), 10)] = true;
        });
        return Object.keys(indexes).map(Number).filter(function (index) { return !isNaN(index); });
    },

    refreshSeatTypeOptions: function () {
        var self = this;
        var selectedKey = $('#seatEditorType option:selected').attr('data-category-key');
        var batchKey = $('#hallBatchSeatTypeTarget').val();
        var singleKey = $('#hallSingleSeatTypeTarget').val();
        var categories = this.categories;
        var batchCategories = categories.filter(function (category) { return String(category.name).trim() || category.key === batchKey; });
        var selectedCategory = categories.find(function (category) { return category.key === selectedKey; }) || categories[0];
        $('#seatEditorType').html(categories.map(function (category) {
            return '<option data-category-key="' + self.escapeHtml(category.key) + '" value="' + self.escapeHtml(category.name) + '">' + self.escapeHtml(category.name) + '</option>';
        }).join('')).val(selectedCategory ? selectedCategory.name : '');
        $('#hallBatchSeatTypeTarget').html(batchCategories.map(function (category) {
            return '<option value="' + self.escapeHtml(category.key) + '"' + (String(category.name).trim() ? '' : ' disabled') + '>' + self.escapeHtml(category.name) + '</option>';
        }).join('')).val(batchCategories.some(function (category) { return category.key === batchKey; }) ? batchKey : batchCategories.length ? batchCategories[0].key : '');
        $('#hallSingleSeatTypeTarget').html(categories.filter(function (category) { return String(category.name).trim(); }).map(function (category) {
            return '<option value="' + self.escapeHtml(category.key) + '">' + self.escapeHtml(category.name) + '</option>';
        }).join('')).val(singleKey);
    },

    openSeatDialog: function (selector, focusSelector, opener) {
        if (this.isView || this.saving || this.saveBlocked || this.activeSeatDialog) return false;
        this.activeSeatDialog = selector;
        this.seatDialogOpener = opener || document.activeElement;
        // Khóa phần nền của form, giữ hộp thoại đang mở thao tác được.
        this.seatDialogBackground = [...$('#hallForm')[0].children].filter(function (node) {
            return !node.classList.contains('hall-seat-type-overlay') && !node.inert;
        });
        this.seatDialogBackground.forEach(function (node) { node.inert = true; });
        $(selector).prop('hidden', false);
        $(focusSelector)[0]?.focus();
        return true;
    },

    closeSeatDialog: function () {
        if (!this.activeSeatDialog) return;
        var selector = this.activeSeatDialog;
        var opener = this.seatDialogOpener;
        var target = this.seatEditorTarget || this.singleSeatTypeTarget || this.deleteSeatTargets?.[0];
        var index = this.seats.indexOf(target);
        $(selector).prop('hidden', true);
        (this.seatDialogBackground || []).forEach(function (node) { node.inert = false; });
        this.activeSeatDialog = null;
        this.seatDialogBackground = null;
        this.seatDialogOpener = null;
        this.seatEditorTarget = null;
        this.singleSeatTypeTarget = null;
        this.singleSeatTypeOpener = null;
        this.deleteSeatTargets = null;
        var fallback = index >= 0 ? $('#tblGhe tr[data-seat-index="' + index + '"] .hall-seat-action-edit')[0] : $('#hallAddSeat')[0];
        (opener && document.contains(opener) ? opener : fallback)?.focus();
    },

    openSingleSeatTypeEditor: function (index, opener) {
        if (this.isView || this.saving || this.saveBlocked || this.activeSeatDialog || !this.seats[index]) return;
        var seat = this.seats[index];
        var category = this.categories.find(function (item) {
            return seat.CategoryKey ? item.key === seat.CategoryKey : seat.HallSeatTypeId > 0 ? item.id === seat.HallSeatTypeId : item.name === seat.SeatType;
        });
        if (!this.categories.some(function (item) { return String(item.name).trim(); })) {
            Swal.fire('Chưa có loại ghế', 'Vui lòng khai báo ít nhất một loại ghế trước.', 'warning');
            return;
        }
        // Giữ đúng đối tượng ghế dù trang hoặc vùng chọn thay đổi.
        this.singleSeatTypeTarget = seat;
        this.singleSeatTypeOpener = opener;
        this.refreshSeatTypeOptions();
        $('#hallSingleSeatIdentity').text(seat.Row + ' · ' + seat.Positon);
        $('#hallSingleSeatCurrentType').text(seat.SeatType).css({ backgroundColor: category ? category.color : '#e2e8f0', color: category ? this.getSeatTextColor(category.color) : '#111827' });
        $('#hallSingleSeatTypeTarget').val(category ? category.key : '');
        this.openSeatDialog('#hallSingleSeatTypeDialog', '#hallSingleSeatTypeTarget', opener);
    },

    closeSingleSeatTypeEditor: function () {
        this.closeSeatDialog();
    },

    confirmSingleSeatType: function () {
        if (this.isView || this.saving || this.saveBlocked || this.activeSeatDialog !== '#hallSingleSeatTypeDialog') return;
        var seat = this.singleSeatTypeTarget;
        if (!seat || !this.seats.includes(seat)) {
            this.closeSingleSeatTypeEditor();
            return;
        }
        var key = $('#hallSingleSeatTypeTarget').val();
        var category = this.categories.find(function (item) { return item.key === key && String(item.name).trim(); });
        if (!category) {
            Swal.fire('Chọn loại ghế', 'Vui lòng chọn một loại ghế hiện có.', 'warning');
            return;
        }
        seat.CategoryKey = category.key;
        seat.HallSeatTypeId = category.id;
        seat.SeatType = category.name;
        this.draftSource = this.draftSource === 'import' ? 'import' : 'manual';
        // Vẽ lại không được làm mất trường dữ liệu hoặc vùng chọn trong bản nháp.
        this.renderTableExel();
        this.renderSeatMap();
        this.closeSingleSeatTypeEditor();
    },

    openSeatEditor: function (index) {
        if (this.isView || this.saving || this.saveBlocked || this.activeSeatDialog) return;

        if (index === undefined) {
            var selectedIndexes = this.getSelectedSeatIndexes();
            if (selectedIndexes.length !== 1) {
                Swal.fire('Chọn một ghế', 'Vui lòng chọn đúng một ghế để sửa thông tin.', 'info');
                return;
            }
            index = selectedIndexes[0];
        }

        var seatTypes = this.getLoaiGheData();
        if (seatTypes.length === 0) {
            Swal.fire('Chưa có loại ghế', 'Vui lòng khai báo ít nhất một loại ghế trước.', 'warning');
            return;
        }

        this.refreshSeatTypeOptions();
        if (index !== -1 && !this.seats[index]) return;
        this.seatEditorTarget = index >= 0 ? this.seats[index] : null;
        $('#seatEditorIndex').val(index);

        if (index >= 0 && this.listGheData[index]) {
            var seat = this.listGheData[index];
            $('#seatEditorTitle').text('Sửa thông tin ghế');
            $('#seatEditorRow').val(seat.Row);
            $('#seatEditorNumber').val(seat.Positon);
            $('#seatEditorType').val(seat.SeatType);
        } else {
            $('#seatEditorTitle').text('Thêm ghế');
            $('#seatEditorIndex').val(-1);
            $('#seatEditorRow').val('');
            $('#seatEditorNumber').val('');
            $('#seatEditorType').val(seatTypes[0].SeatTypeName);
        }

        this.openSeatDialog('#seatEditorPanel', '#seatEditorRow');
    },

    openBatchSeatType: function () {
        if (this.isView || this.saving || this.saveBlocked || this.activeSeatDialog) return;
        if (!this.getSelectedSeatIndexes().length) {
            Swal.fire('Chưa chọn ghế', 'Vui lòng chọn ghế trên sơ đồ hoặc trong bảng.', 'info');
            return;
        }
        this.refreshSeatTypeOptions();
        this.openSeatDialog('#hallBatchSeatTypePanel', '#hallBatchSeatTypeTarget');
    },

    applyBatchSeatType: function () {
        if (this.isView || this.saving || this.saveBlocked || this.activeSeatDialog !== '#hallBatchSeatTypePanel') return;
        var key = $('#hallBatchSeatTypeTarget').val();
        var category = this.categories.find(function (item) { return item.key === key && String(item.name).trim(); });
        var indexes = this.getSelectedSeatIndexes();
        if (!category || !indexes.length) return;
        var self = this;
        indexes.forEach(function (index) {
            self.seats[index].CategoryKey = category.key;
            self.seats[index].HallSeatTypeId = category.id;
            self.seats[index].SeatType = category.name;
        });
        this.closeSeatDialog();
        this.renderSeats();
    },

    saveSeatEditor: function () {
        if (this.isView || this.saving || this.saveBlocked || this.activeSeatDialog !== '#seatEditorPanel') return;
        var index = this.seatEditorTarget ? this.seats.indexOf(this.seatEditorTarget) : -1;
        if (this.seatEditorTarget && index < 0) { this.closeSeatDialog(); return; }
        var rowName = String($('#seatEditorRow').val() || '').trim().toUpperCase();
        var seatNumber = Number($('#seatEditorNumber').val());
        var seatType = String($('#seatEditorType').val() || '').trim();
        var category = this.categories.find(function (item) { return String(item.name).trim() === seatType; });

        if (!rowName || !Number.isInteger(seatNumber) || seatNumber <= 0 || !seatType) {
            Swal.fire('Dữ liệu chưa hợp lệ', 'Vui lòng nhập hàng ghế, số ghế nguyên dương và loại ghế.', 'warning');
            return;
        }

        var duplicateIndex = this.listGheData.findIndex(function (item, itemIndex) {
            return itemIndex !== index && String(item.Row || '').trim().toUpperCase() === rowName &&
                parseInt(item.Positon, 10) === seatNumber;
        });
        if (duplicateIndex >= 0) {
            Swal.fire('Trùng vị trí ghế', 'Ghế ' + rowName + seatNumber + ' đã tồn tại.', 'warning');
            return;
        }

        if (index >= 0 && this.listGheData[index]) {
            var oldKey = String(this.seats[index].Row).trim().toUpperCase() + ':' + Number(this.seats[index].Positon);
            if (oldKey !== rowName + ':' + seatNumber) this.recordSeatRemoval(this.seats[index]);
            this.listGheData[index].Row = rowName;
            this.listGheData[index].Positon = String(seatNumber);
            this.listGheData[index].SeatType = seatType;
            this.listGheData[index].CategoryKey = category && category.key;
            this.listGheData[index].HallSeatTypeId = category ? category.id : 0;
        } else {
            this.listGheData.push({
                SeatId: 0,
                STT: this.listGheData.length + 1,
                Row: rowName,
                Positon: String(seatNumber),
                SeatType: seatType,
                HallSeatTypeId: category ? category.id : 0,
                CategoryKey: category && category.key,
                Pos_X: 0,
                Pos_Y: 0,
                Width: 17,
                Height: 17,
                IsDuplicate: false,
                ErrorMessage: ''
            });
            this.currentPage = Math.ceil(this.listGheData.length / this.pageSize);
        }

        this.draftSource = this.draftSource === 'import' ? 'import' : 'manual';
        this.refreshSeatValidation();
        this.renderTableExel();
        this.renderSeatMap();
        this.closeSeatDialog();
    },

    deleteSeat: function (index) {
        if (this.isView || this.saving || this.saveBlocked || this.activeSeatDialog) return;
        if (!this.listGheData[index]) return;
        var seatName = (this.listGheData[index].Row || '') + (this.listGheData[index].Positon || '');
        this.deleteSeatTargets = [this.seats[index]];
        $('#hallDeleteSeatDescription').text('Bạn có chắc chắn muốn xóa ghế ' + seatName + '?');
        this.openSeatDialog('#hallDeleteSeatDialog', '#hallCancelDeleteSeat');
    },

    deleteSelectedSeats: function () {
        if (this.isView || this.saving || this.saveBlocked || this.activeSeatDialog) return;
        var indexes = this.getSelectedSeatIndexes();
        if (indexes.length === 0) {
            Swal.fire('Chưa chọn ghế', 'Vui lòng chọn ít nhất một ghế trên sơ đồ hoặc trong bảng.', 'info');
            return;
        }
        this.deleteSeatTargets = indexes.map(index => this.seats[index]);
        $('#hallDeleteSeatDescription').text('Bạn có chắc chắn muốn xóa ' + indexes.length + ' ghế đã chọn?');
        this.openSeatDialog('#hallDeleteSeatDialog', '#hallCancelDeleteSeat');
    },

    confirmDeleteSeats: function () {
        if (this.isView || this.saving || this.saveBlocked || this.activeSeatDialog !== '#hallDeleteSeatDialog') return;
        var targets = this.deleteSeatTargets;
        if (!targets?.length || targets.some(seat => !this.seats.includes(seat))) { this.closeSeatDialog(); return; }
        var selected = this.getSelectedSeatIndexes().map(index => this.seats[index]);
        var self = this;
        targets.map(seat => this.seats.indexOf(seat)).sort((a, b) => b - a).forEach(function (index) {
            self.recordSeatRemoval(self.seats[index]);
            self.seats.splice(index, 1);
        });
        this.clearPickedSeats();
        this.draftSource = this.draftSource === 'import' ? 'import' : 'manual';
        this.refreshSeatValidation();
        this.renderTableExel();
        this.renderSeatMap();
        selected.forEach(function (seat) {
            var index = self.seats.indexOf(seat);
            if (index >= 0) $('#all-seats .seat-group[data-index="' + index + '"]').addClass('picked');
        });
        this.syncSeatSelectionToTable();
        this.closeSeatDialog();
    },

    recordSeatRemoval: function (seat) {
        var key = String(seat.Row).trim().toUpperCase() + ':' + Number(seat.Positon);
        var base = this.replacementSeatKeys || this.originalSeatKeys || [];
        if (base.includes(key) && !this.removedSeatKeys.includes(key)) this.removedSeatKeys.push(key);
    },

    selectSeatFromTable: function (index, checkbox) {
        if (this.isView || this.saving || this.saveBlocked) return;
        $('#all-seats .seat-group[data-index="' + index + '"]').toggleClass('picked', checkbox.checked);
        this.syncSeatSelectionToTable();
    },

    toggleAllSeats: function (checkbox) {
        if (this.isView || this.saving || this.saveBlocked) return;
        $('#tblGhe .seat-row-check').prop('checked', checkbox.checked).each(function () {
            var index = $(this).closest('tr').attr('data-seat-index');
            $('#all-seats .seat-group[data-index="' + index + '"]').toggleClass('picked', checkbox.checked);
        });
        this.syncSeatSelectionToTable();
    },

    renderPaginationImport: function () {
        var totalPages = Math.ceil(this.listGheData.length / this.pageSize);
        var paginationHtml = '';

        if (totalPages > 1) {
            paginationHtml += `<ul class="pagination pagination-sm justify-content-center mb-0">`;

            paginationHtml += `<li class="page-item ${this.currentPage === 1 ? 'disabled' : ''}">
            <a class="page-link" href="javascript:void(0)" onclick="HallManage.changePageImport(${this.currentPage - 1})">Trước</a>
        </li>`;

            var delta = 2;
            var left = this.currentPage - delta;
            var right = this.currentPage + delta + 1;
            var range = [];
            var rangeWithDots = [];
            var l;

            for (var i = 1; i <= totalPages; i++) {
                if (i == 1 || i == totalPages || (i >= left && i < right)) {
                    range.push(i);
                }
            }

            for (var i of range) {
                if (l) {
                    if (i - l === 2) {
                        rangeWithDots.push(l + 1);
                    } else if (i - l !== 1) {
                        rangeWithDots.push('...');
                    }
                }
                rangeWithDots.push(i);
                l = i;
            }

            rangeWithDots.forEach(function (page) {
                if (page === '...') {
                    paginationHtml += `<li class="page-item disabled"><span class="page-link">...</span></li>`;
                } else {
                    paginationHtml += `<li class="page-item ${this.currentPage === page ? 'active' : ''}">
                    <a class="page-link" href="javascript:void(0)" onclick="HallManage.changePageImport(${page})">${page}</a>
                </li>`;
                }
            }.bind(this));

            paginationHtml += `<li class="page-item ${this.currentPage === totalPages ? 'disabled' : ''}">
            <a class="page-link" href="javascript:void(0)" onclick="HallManage.changePageImport(${this.currentPage + 1})">Sau</a>
        </li>`;

            paginationHtml += `</ul>`;
        }
        $('#paginationContainer').html(paginationHtml);
    },

    changePageImport: function (page) {
        var totalPages = Math.max(1, Math.ceil(this.listGheData.length / this.pageSize));
        if (page < 1 || page > totalPages) return;
        this.currentPage = page;
        this.renderTableExel();
    },

    exportExcel: function (hallId) {

        if (typeof Utils !== 'undefined' && Utils.Loading) {
            Utils.Loading();
        }

        // Kiểm tra kiểu phản hồi để không tải thông báo lỗi hoặc trang đăng nhập thành Excel.
        return fetch(UrlRoot + "SystemManage/ExportToExcel?hallId=" + hallId, {
            method: 'GET'
        })
            .then(async response => {
                if (typeof Utils !== 'undefined' && Utils.UnLoading) {
                    Utils.UnLoading();
                }

                const contentType = response.headers.get('content-type');

                if (contentType && contentType.includes('application/json')) {
                    const errorRes = await response.json();
                    Swal.fire('Lỗi', errorRes.message || errorRes.Description || 'Không thể xuất file', 'error');
                }

                else if (response.ok && contentType && contentType.includes('spreadsheetml')) {
                    const blob = await response.blob();
                    const url = window.URL.createObjectURL(blob);
                    const a = document.createElement('a');
                    a.href = url;

                    a.download = "Danh_Sach_Ghe_" + new Date().getTime() + ".xlsx";
                    document.body.appendChild(a);
                    a.click();
                    a.remove();
                    window.URL.revokeObjectURL(url);
                } else {
                    Swal.fire('Lỗi', 'Lỗi hệ thống (Status: ' + response.status + ')', 'error');
                }
            })
            .catch(error => {
                if (typeof Utils !== 'undefined' && Utils.UnLoading) {
                    Utils.UnLoading();
                }
                Swal.fire('Lỗi', 'Không thể kết nối đến server', 'error');
            });
    },

    getGheData: function () {
        var _this = this;
        var listLoaiGheStep1 = this.getLoaiGheData();

        var hasError = this.listGheData.some(function (item) {
            var match = listLoaiGheStep1.find(x =>
                x.SeatTypeName && item.SeatType &&
                x.SeatTypeName.trim().toLowerCase() === item.SeatType.trim().toLowerCase()
            );
            return item.IsInvalid || item.IsDuplicate || !match;
        });

        var formattedData = this.listGheData.map(function (item) {

            var match = listLoaiGheStep1.find(x =>
                x.SeatTypeName && item.SeatType &&
                x.SeatTypeName.trim().toLowerCase() === item.SeatType.trim().toLowerCase()
            );

            if (item.IsInvalid || item.IsDuplicate || !match) {
                hasError = true;
            }

            var row = {
                "RowName": item.Row,
                "SeatNumber": parseInt(item.Positon, 10),
                "SeatType": item.SeatType,
                "Pos_X": Math.round(Number(item.Pos_X) || 0),
                "Pos_Y": Math.round(Number(item.Pos_Y) || 0),
                "Width": Math.round(Number(item.Width) || 17),
                "Height": Math.round(Number(item.Height) || 17)
            };

            // Giữ ID loại ghế đã lưu để máy chủ không tạo loại mới.
            if (match && match.HallSeatTypeId) {
                row.HallSeatTypeId = match.HallSeatTypeId;
            }

            return row;
        });

        return {
            isValid: !hasError,
            data: formattedData
        };
    },

    renderSeatMap: function () {
        var _this = this;
        var picked = this.getSelectedSeatIndexes();
        var data = this.listGheData;
        if (!data || data.length === 0) {
            $('#all-seats').empty();
            $('#seatMapEmptyState').prop('hidden', false);
            this.syncSeatSelectionToTable();
            return;
        }
        $('#seatMapEmptyState').prop('hidden', true);

        var svgNS = 'http://www.w3.org/2000/svg';
        var $container = $('#all-seats');
        $container.empty();
        var fragment = document.createDocumentFragment();

        var listLoaiGhe = this.getLoaiGheData();

        var defaultW = 17;
        var defaultH = 17;
        var gapX = 4;
        var gapY = 4;
        var cols = 30;
        var startX = 50;
        var startY = 50;

        data.forEach(function (item, index) {
            var seatName = (item.Row || '') + (item.Positon || '');
            var posX = item.Pos_X || 0;
            var posY = item.Pos_Y || 0;
            var seatW = item.Width || defaultW;
            var seatH = item.Height || defaultH;

            // Cặp tọa độ (0,0) hiện được coi là chưa bố trí và xếp vào lưới.
            if (posX === 0 && posY === 0) {
                var col = index % cols;
                var row = Math.floor(index / cols);
                posX = startX + col * (defaultW + gapX);
                posY = startY + row * (defaultH + gapY);

                if (!_this.isView) {
                    item.Pos_X = posX;
                    item.Pos_Y = posY;
                    item.Width = seatW;
                    item.Height = seatH;
                }
            }

            var match = listLoaiGhe.find(function (x) {
                return x.SeatTypeName && item.SeatType &&
                    x.SeatTypeName.trim().toLowerCase() === item.SeatType.trim().toLowerCase();
            });
            var fillColor = (match && match.Color) ? match.Color : '#ded5b3';

            var group = document.createElementNS(svgNS, 'g');
            group.setAttribute('class', 'seat-group' + (picked.includes(index) ? ' picked' : ''));
            group.setAttribute('data-name', seatName);
            group.setAttribute('data-index', index);
            group.setAttribute('data-color', fillColor);
            group.setAttribute('data-row-name', item.Row || '');
            group.setAttribute('data-seat-number', item.Positon || '');
            group.setAttribute('data-pos-x', posX);

            var rect = document.createElementNS(svgNS, 'rect');
            rect.setAttribute('width', seatW);
            rect.setAttribute('height', seatH);
            rect.setAttribute('x', posX);
            rect.setAttribute('y', posY);
            rect.setAttribute('fill', fillColor);
            rect.setAttribute('rx', 20);
            group.appendChild(rect);

            var text = document.createElementNS(svgNS, 'text');
            text.textContent = String(item.Positon || '');
            text.setAttribute('fill', _this.getSeatTextColor(fillColor));
            text.setAttribute('font-size', Math.min(seatW, seatH) * 0.6);
            if (text.textContent.length > 2) {
                text.setAttribute('textLength', Math.max(1, seatW - 4));
                text.setAttribute('lengthAdjust', 'spacingAndGlyphs');
            }
            text.setAttribute('x', posX + seatW / 2);
            text.setAttribute('y', posY + seatH / 2);
            text.setAttribute('text-anchor', 'middle');
            text.setAttribute('dominant-baseline', 'central');
            text.setAttribute('class', 'seat-text');
            group.appendChild(text);
            var title = document.createElementNS(svgNS, 'title');
            title.textContent = seatName + ' — ' + (item.SeatType || '');
            group.appendChild(title);

            fragment.appendChild(group);
        });

        $container[0].appendChild(fragment);

        this.renderSeatLegend();

        // Chờ khung hiển thị để svgPanZoom tính được kích thước thực.
        if ($('#hall-map-container').is(':visible')) {
            this.initSeatMapDrag();
        }
        this.syncSeatSelectionToTable();
    },

    renderSeatLegend: function () {
        var listLoaiGhe = this.getLoaiGheData();
        var legendHtml = '';
        var _this = this;
        listLoaiGhe.forEach(function (item) {
            var color = item.Color || '#ded5b3';
            legendHtml += '<div class="legend-item"><span class="dot" style="background-color:' + _this.escapeHtml(color) + '"></span> ' +
                _this.escapeHtml(item.SeatTypeName) + '</div>';
        });
        $('#hall-legend-container').html(legendHtml);
    },

    setSeatToolMode: function (mode) {
        this.setTemporaryPan(false);
        this.seatToolMode = mode === 'select' ? 'select' : 'move';
        $('#btnHallSeatSelectMode').toggleClass('active', this.seatToolMode === 'select').attr('aria-pressed', this.seatToolMode === 'select' ? 'true' : 'false');
        $('#btnHallSeatMoveMode').toggleClass('active', this.seatToolMode === 'move').attr('aria-pressed', this.seatToolMode === 'move' ? 'true' : 'false');
        $('.pick-seat-container').toggleClass('select-mode', this.seatToolMode === 'select');
        $('.pick-seat-container').toggleClass('move-mode', this.seatToolMode === 'move');

        if (!this.hallPanZoom) return;
        if (this.seatToolMode === 'select') {
            if (typeof this.hallPanZoom.disablePan === 'function') this.hallPanZoom.disablePan();
            if (typeof this.hallPanZoom.enableZoom === 'function') this.hallPanZoom.enableZoom();
        } else {
            if (typeof this.hallPanZoom.enablePan === 'function') this.hallPanZoom.enablePan();
            if (typeof this.hallPanZoom.enableZoom === 'function') this.hallPanZoom.enableZoom();
            this.hideSeatSelectionBox();
        }
    },

    setTemporaryPan: function (active) {
        active = Boolean(active) && !this.isView && this.seatToolMode === 'select';
        this.isTemporaryPan = active;
        $('.pick-seat-container').toggleClass('temporary-pan', active);
        if (!active) $('.pick-seat-container').removeClass('temporary-pan-dragging');

        if (!this.hallPanZoom) return;
        if (active) {
            if (typeof this.hallPanZoom.enablePan === 'function') this.hallPanZoom.enablePan();
            this.hideSeatSelectionBox();
        } else if (this.seatToolMode === 'select') {
            if (typeof this.hallPanZoom.disablePan === 'function') this.hallPanZoom.disablePan();
        }
    },

    initSeatMapDrag: function () {
        var _this = this;
        var svg = document.getElementById('hall-map-svg');
        if (!svg) return;

        var previousZoom = _this.hallPanZoom && _this.hallPanZoom.getZoom();
        var previousPan = _this.hallPanZoom && _this.hallPanZoom.getPan();
        if (_this.hallPanZoom) {
            _this.hallPanZoom.destroy();
            _this.hallPanZoom = null;
        }

        _this.dragInfo = null;
        _this.lastPickedSeat = null;
        _this.hideSeatSelectionBox();

        if (typeof svgPanZoom === 'function') {
            _this.hallPanZoom = svgPanZoom(svg, {
                zoomEnabled: true,
                controlIconsEnabled: true,
                fit: true,
                center: true,
                zoomScaleSensitivity: 0.5,
                minZoom: 0.3,
                maxZoom: 10
            });
            if (previousZoom && previousPan) {
                _this.hallPanZoom.zoom(previousZoom);
                _this.hallPanZoom.pan(previousPan);
            }
        }

        _this.setSeatToolMode(_this.isView ? 'move' : _this.seatToolMode);

        function screenToSVG(clientX, clientY) {
            var pt = svg.createSVGPoint();
            pt.x = clientX;
            pt.y = clientY;
            var ctm = document.getElementById('all-seats').getScreenCTM();
            return ctm ? pt.matrixTransform(ctm.inverse()) : pt;
        }

        svg.onmousedown = function (e) {
            if (_this.isView || _this.saving || _this.saveBlocked) return;
            if (_this.isTemporaryPan || _this.seatToolMode !== 'select' || e.button !== 0) return;
            if ($(e.target).closest('.svg-pan-zoom-control').length) return;

            var seatGroup = e.target.closest('.seat-group');
            if (seatGroup) {
                _this.prepareSeatSelection(seatGroup, e);
                _this.beginMovePickedSeats(seatGroup, e, screenToSVG);
                e.preventDefault();
                e.stopPropagation();
                return;
            }

            _this.beginSeatAreaSelection(e);
            e.preventDefault();
        };

        svg.onmousemove = function (e) {
            if (_this.dragInfo) {
                _this.movePickedSeats(e, screenToSVG);
                e.preventDefault();
                return;
            }

            if (_this.isSeatAreaSelecting) {
                _this.moveSeatAreaSelection(e);
                e.preventDefault();
            }
        };

        svg.onmouseup = function (e) {
            if (_this.dragInfo) {
                _this.endMovePickedSeats();
            }

            if (_this.isSeatAreaSelecting) {
                _this.endSeatAreaSelection(e);
            }
        };

        svg.ondblclick = function (e) {
            if (_this.isView || _this.saving || _this.saveBlocked || _this.isTemporaryPan || _this.seatToolMode !== 'select') return;

            var seatGroup = e.target.closest('.seat-group');
            if (!seatGroup) return;

            _this.clearPickedSeats();
            _this.pickSeatRow($(seatGroup));
            _this.lastPickedSeat = $(seatGroup);
            _this.syncSeatSelectionToTable();
            e.preventDefault();
            e.stopPropagation();
        };

        svg.onmouseleave = function () {
            if (_this.dragInfo) {
                _this.endMovePickedSeats();
            }
            if (_this.isSeatAreaSelecting) {
                _this.isSeatAreaSelecting = false;
                _this.seatSelectionStart = null;
                _this.hideSeatSelectionBox();
            }
        };
    },

    prepareSeatSelection: function (seatGroup, e) {
        var $seat = $(seatGroup);
        var append = e.ctrlKey || e.metaKey;

        if (e.shiftKey) {
            this.pickSeatRange($seat, append);
            this.syncSeatSelectionToTable();
            return;
        }

        if (append) {
            $seat.toggleClass('picked');
        } else if (!$seat.hasClass('picked')) {
            this.clearPickedSeats($seat);
            $seat.addClass('picked');
        }

        this.lastPickedSeat = $seat;
        this.syncSeatSelectionToTable();
    },

    beginMovePickedSeats: function (seatGroup, e, screenToSVG) {
        var $picked = $('#all-seats .seat-group.picked');
        if ($picked.length === 0) return;

        var svgPt = screenToSVG(e.clientX, e.clientY);
        var seats = [];
        $picked.each(function () {
            var rect = this.querySelector('rect');
            var text = this.querySelector('text');
            seats.push({
                el: this,
                rect: rect,
                text: text,
                startX: parseFloat(rect.getAttribute('x')) || 0,
                startY: parseFloat(rect.getAttribute('y')) || 0,
                w: parseFloat(rect.getAttribute('width')) || 17,
                h: parseFloat(rect.getAttribute('height')) || 17
            });
            this.classList.add('dragging');
        });

        this.dragInfo = {
            startX: svgPt.x,
            startY: svgPt.y,
            seats: seats
        };

        if (this.hallPanZoom) {
            this.hallPanZoom.disablePan();
        }
    },

    movePickedSeats: function (e, screenToSVG) {
        if (!this.dragInfo) return;

        var svgPt = screenToSVG(e.clientX, e.clientY);
        var dx = svgPt.x - this.dragInfo.startX;
        var dy = svgPt.y - this.dragInfo.startY;
        var minDx = -Infinity;
        var maxDx = Infinity;
        var minDy = -Infinity;
        var maxDy = Infinity;

        this.dragInfo.seats.forEach(function (seat) {
            minDx = Math.max(minDx, -seat.startX);
            maxDx = Math.min(maxDx, 1170 - seat.w - seat.startX);
            minDy = Math.max(minDy, -seat.startY);
            maxDy = Math.min(maxDy, 990 - seat.h - seat.startY);
        });

        dx = Math.max(minDx, Math.min(maxDx, dx));
        dy = Math.max(minDy, Math.min(maxDy, dy));

        this.dragInfo.seats.forEach(function (seat) {
            var newX = seat.startX + dx;
            var newY = seat.startY + dy;
            seat.rect.setAttribute('x', newX);
            seat.rect.setAttribute('y', newY);
            if (seat.text) {
                seat.text.setAttribute('x', newX + seat.w / 2);
                seat.text.setAttribute('y', newY + seat.h / 2);
            }
        });
    },

    endMovePickedSeats: function () {
        var _this = this;
        if (!_this.dragInfo) return;

        _this.dragInfo.seats.forEach(function (seat) {
            var idx = parseInt(seat.el.getAttribute('data-index'), 10);
            if (!isNaN(idx) && _this.listGheData[idx]) {
                _this.listGheData[idx].Pos_X = Math.round(parseFloat(seat.rect.getAttribute('x')) || 0);
                _this.listGheData[idx].Pos_Y = Math.round(parseFloat(seat.rect.getAttribute('y')) || 0);
                _this.listGheData[idx].Width = Math.round(parseFloat(seat.rect.getAttribute('width')) || 17);
                _this.listGheData[idx].Height = Math.round(parseFloat(seat.rect.getAttribute('height')) || 17);
            }
            seat.el.classList.remove('dragging');
        });

        _this.dragInfo = null;
        _this.setSeatToolMode(_this.seatToolMode);
    },

    beginSeatAreaSelection: function (e) {
        this.seatSelectionStart = {
            x: e.clientX,
            y: e.clientY,
            append: e.ctrlKey || e.metaKey
        };
        this.seatSelectionWasDragged = false;
        this.isSeatAreaSelecting = true;

        if (!this.seatSelectionStart.append) {
            this.clearPickedSeats();
        }

        this.updateSeatSelectionBox(e.clientX, e.clientY);
    },

    moveSeatAreaSelection: function (e) {
        if (!this.isSeatAreaSelecting || !this.seatSelectionStart) return;

        var dx = Math.abs(e.clientX - this.seatSelectionStart.x);
        var dy = Math.abs(e.clientY - this.seatSelectionStart.y);
        this.seatSelectionWasDragged = dx > this.seatSelectionDragThreshold || dy > this.seatSelectionDragThreshold;

        if (this.seatSelectionWasDragged) {
            this.updateSeatSelectionBox(e.clientX, e.clientY);
        }
    },

    endSeatAreaSelection: function (e) {
        if (!this.isSeatAreaSelecting || !this.seatSelectionStart) return;

        if (this.seatSelectionWasDragged) {
            this.pickSeatsInArea(this.seatSelectionStart.x, this.seatSelectionStart.y, e.clientX, e.clientY);
        }

        this.isSeatAreaSelecting = false;
        this.seatSelectionStart = null;
        this.hideSeatSelectionBox();
        this.seatSelectionWasDragged = false;
        this.syncSeatSelectionToTable();
    },

    updateSeatSelectionBox: function (currentX, currentY) {
        if (!this.seatSelectionStart) return;

        var map = document.getElementById('hall-map-container');
        if (!map) return;

        var mapRect = map.getBoundingClientRect();
        var left = Math.min(this.seatSelectionStart.x, currentX) - mapRect.left;
        var top = Math.min(this.seatSelectionStart.y, currentY) - mapRect.top;
        var width = Math.abs(currentX - this.seatSelectionStart.x);
        var height = Math.abs(currentY - this.seatSelectionStart.y);

        $('#hall-seat-selection-box').css({
            display: 'block',
            left: left + 'px',
            top: top + 'px',
            width: width + 'px',
            height: height + 'px'
        });
    },

    hideSeatSelectionBox: function () {
        $('#hall-seat-selection-box').hide();
    },

    clearPickedSeats: function ($except) {
        $('#all-seats .seat-group.picked').not($except || $()).removeClass('picked');
        this.syncSeatSelectionToTable();
    },

    syncSeatSelectionToTable: function () {
        $('#tblGhe .seat-row-check').each(function () {
            var index = $(this).closest('tr').attr('data-seat-index');
            $(this).prop('checked', $('#all-seats .seat-group[data-index="' + index + '"]').hasClass('picked'));
        });
        var count = this.getSelectedSeatIndexes().length;
        var readOnly = this.isView || this.saving || this.saveBlocked;
        $('#hallEditSeat').prop('disabled', readOnly || count !== 1);
        $('#hallBatchSeatType, #hallDeleteSeats').prop('disabled', readOnly || count === 0);
        $('#tblGhe .hall-seat-action, #tblGhe .seat-row-check, #checkAllSeats').prop('disabled', readOnly);
    },

    pickSeatsInArea: function (startX, startY, endX, endY) {
        var area = {
            left: Math.min(startX, endX),
            right: Math.max(startX, endX),
            top: Math.min(startY, endY),
            bottom: Math.max(startY, endY)
        };

        $('#all-seats .seat-group').each(function () {
            var rect = this.getBoundingClientRect();
            var intersects = rect.left <= area.right &&
                rect.right >= area.left &&
                rect.top <= area.bottom &&
                rect.bottom >= area.top;

            if (intersects) {
                $(this).addClass('picked');
            }
        });
    },

    pickSeatRow: function ($seat) {
        var rowName = $seat.attr('data-row-name');
        if (!rowName) return;

        this.getSelectableSeatsInRow(rowName).addClass('picked');
    },

    pickSeatRange: function ($targetSeat, append) {
        if (!this.lastPickedSeat || this.lastPickedSeat.length === 0) {
            if (!append) this.clearPickedSeats($targetSeat);
            $targetSeat.addClass('picked');
            this.lastPickedSeat = $targetSeat;
            return;
        }

        var targetRow = $targetSeat.attr('data-row-name');
        var anchorRow = this.lastPickedSeat.attr('data-row-name');
        if (!targetRow || targetRow !== anchorRow) {
            if (!append) this.clearPickedSeats($targetSeat);
            $targetSeat.addClass('picked');
            this.lastPickedSeat = $targetSeat;
            return;
        }

        if (!append) this.clearPickedSeats();

        var $rowSeats = this.getSelectableSeatsInRow(targetRow);
        var anchorIndex = -1;
        var targetIndex = -1;
        var anchorEl = this.lastPickedSeat[0];
        var targetEl = $targetSeat[0];

        $rowSeats.each(function (i) {
            if (this === anchorEl) anchorIndex = i;
            if (this === targetEl) targetIndex = i;
        });

        if (anchorIndex < 0 || targetIndex < 0) {
            $targetSeat.addClass('picked');
            this.lastPickedSeat = $targetSeat;
            return;
        }

        var start = Math.min(anchorIndex, targetIndex);
        var end = Math.max(anchorIndex, targetIndex);
        $rowSeats.slice(start, end + 1).addClass('picked');
        this.lastPickedSeat = $targetSeat;
    },

    getSelectableSeatsInRow: function (rowName) {
        var _this = this;
        var seats = $('#all-seats .seat-group').filter(function () {
            return $(this).attr('data-row-name') === rowName;
        }).get();

        seats.sort(function (a, b) {
            return _this.getSeatSortValue($(a)) - _this.getSeatSortValue($(b));
        });

        return $(seats);
    },

    getSeatSortValue: function ($seat) {
        var seatNumber = parseFloat($seat.attr('data-seat-number'));
        if (!isNaN(seatNumber)) return seatNumber;

        var posX = parseFloat($seat.attr('data-pos-x'));
        if (!isNaN(posX)) return posX;

        return parseInt($seat.attr('data-index'), 10) || 0;
    },

    _collectSeatCoordinates: function () {
        return this.listGheData.map(function (item) {
            return {
                Name: String(item.Row || '') + String(item.Positon || ''),
                X: Math.round(Number(item.Pos_X) || 0),
                Y: Math.round(Number(item.Pos_Y) || 0),
                Width: Math.round(Number(item.Width) || 17),
                Height: Math.round(Number(item.Height) || 17)
            };
        });
    },
});

// Các thao tác bảng và sơ đồ phải dùng chung một danh sách ghế.
Object.defineProperty(window.HallManage, 'listGheData', {
    get: function () { return this.seats; },
    set: function (value) { this.seats = value; }
});
