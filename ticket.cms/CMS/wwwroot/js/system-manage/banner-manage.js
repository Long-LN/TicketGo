window.BannerManage = {
    categories: [],
    selectedCategoryId: 0,
    selectedCard: null,
    overlaySettings: null,
    uploadCount: 0,
    uploads: null,
    draggedCard: null,
    modalLoadSequence: 0,
    modalLoadFailed: false,
    modalLoading: false,
    saving: false,
    dirty: false,
    expectedRevision: null,
    returnFocus: {},
    pageIndex: 1,
    pageSize: 20,
    totalRecords: 0,
    tableLoading: false,
    tableLoadFailed: false,
    tableLoadSequence: 0,
    categoryLabels: {
        HOME: 'Trang chủ', ABOUT: 'Về chúng tôi', ART_PRODUCTS: 'Sản phẩm nghệ thuật',
        SERVICES: 'Hệ thống dịch vụ', NEWS: 'Tin tức & Sự kiện'
    },

    init: function () {
        var self = this;
        this.loadCategories().catch(function (error) {
            self.message(error.responseJSON && error.responseJSON.Description || error.message || 'Không tải được danh mục banner.', 'error');
        });
        this.loadTable();
        $('#btnSearch').on('click', function () { self.loadTable(true); });
        $('#bannerSearchKeyword').on('input', function () {
            clearTimeout(self.searchTimer);
            self.searchTimer = setTimeout(function () { self.loadTable(true); }, 250);
        });
        $('#bannerTypeFilter, #bannerStatusFilter').on('change', function () { self.loadTable(true); });
        $('#bannerPrevPage').on('click', function () {
            if (!self.tableLoading && !self.tableLoadFailed && self.pageIndex > 1) {
                self.pageIndex--;
                self.loadTable();
            }
        });
        $('#bannerNextPage').on('click', function () {
            if (!self.tableLoading && !self.tableLoadFailed && self.pageIndex * self.pageSize < self.totalRecords) {
                self.pageIndex++;
                self.loadTable();
            }
        });
        $('#btnAddNew').on('click', function () { self.openAddModal(); });
        $('#bannerTableBody').on('click', '[data-banner-action]', function () {
            var row = $(this).closest('tr');
            var action = $(this).data('banner-action');
            if (action === 'manage') { self.openCategoryModal(row.data('category-code')); }
            if (action === 'toggle') { self.toggleCategory(row.data('category-id'), row.data('category-name'), row.data('status')); }
            if (action === 'delete') { self.openDeleteModal(row.data('category-id'), row.data('category-name')); }
        });
        $('#bInputType').on('change', function () {
            var code = $(this).val();
            $(this).val(self.selectedCategoryCode);
            self.openCategoryModal(code);
        });
        $('#bCategoryStatus').on('change', function () { self.dirty = true; self.renderPreview(); });
        $('#bEditorFields').on('input change', '[data-banner-field]', function () {
            if (!self.selectedCard) { return; }
            self.selectedCard.find($(this).data('banner-field')).val($(this).val());
            self.selectedCard.find('.banner-card-title').text(self.selectedCard.find('.banner-card-name').val() || 'Banner chưa có tiêu đề');
            self.dirty = true;
            self.renderPreview();
        });
        $('#bEditorFields').on('input change', '[data-overlay-control]', function () {
            self.updateOverlay(this.id);
        });
        $('#bClearOverlay').on('click', function () {
            if (!self.selectedCard || self.saving || self.uploadCount || self.modalLoading || self.modalLoadFailed) { return; }
            self.selectedCard.find('.banner-card-shape').val('');
            self.syncOverlayControls('');
            self.dirty = true;
            self.renderPreview();
        });
        $('#formBannerBatch').on('input change', '.banner-card-fields input, #bCategoryStatus', function () { self.dirty = true; });
        $('#btnBannerUpload').on('click', function () { $('#bBatchFileInput').trigger('click'); });
        $('#bBatchFileInput').on('change', function () { self.uploadFiles(this); });
        $('#bReplaceImage').on('click', function () { $('#bReplaceFileInput').trigger('click'); });
        $('#bReplaceFileInput').on('change', function () { self.replaceSelectedImage(this); });
        $('#bReplaceDecoration').on('click', function () { $('#bDecorationFileInput').trigger('click'); });
        $('#bDecorationFileInput').on('change', function () { self.replaceSelectedDecoration(this); });
        $('#bRemoveDecoration').on('click', function () {
            if (!self.selectedCard || self.saving || self.uploadCount || self.modalLoading) { return; }
            self.selectedCard.data('decoration-image-url', '');
            self.discardUnusedUploads();
            $('#bEditorDecorationUrl').val('');
            self.dirty = true;
            self.renderPreview();
        });
        $('#formBannerBatch').on('submit', function (event) { event.preventDefault(); self.saveBatch(); });
        $('#bDraggableList').on('click', '[data-card-action]', function () { self.cardAction(this); });
        $('#bDraggableList').on('dragstart', '.banner-drag-card', function (event) {
            if (self.saving || self.uploadCount || self.modalLoading) { event.preventDefault(); return; }
            self.draggedCard = this;
            this.classList.add('dragging');
            event.originalEvent.dataTransfer.effectAllowed = 'move';
        });
        $('#bDraggableList').on('dragover', '.banner-drag-card', function (event) {
            event.preventDefault();
            var target = this;
            if (!self.draggedCard || target === self.draggedCard) { return; }
            var bounds = target.getBoundingClientRect();
            var horizontal = window.getComputedStyle(document.getElementById('bDraggableList')).flexDirection === 'row';
            var after = horizontal ? event.originalEvent.clientX > bounds.left + bounds.width / 2 :
                event.originalEvent.clientY > bounds.top + bounds.height / 2;
            target.parentNode.insertBefore(self.draggedCard, after ? target.nextSibling : target);
            self.dirty = true;
            self.updateCardIndices();
        });
        $('#bDraggableList').on('dragend', '.banner-drag-card', function () {
            this.classList.remove('dragging');
            self.draggedCard = null;
        });
        $('[data-banner-close]').on('click', function () { self.closeModal($(this).data('banner-close')); });
        $('.banner-modal-overlay').on('click', function (event) {
            if (event.target === this) { self.closeModal(this.id); }
        });
        $('#btnConfirmDeleteBanner').on('click', function () { self.deleteCategory(); });
        $(document).on('keydown', function (event) {
            if (Swal.isVisible()) { return; }
            var modal = $('.banner-modal-overlay:not([hidden])').last()[0];
            if (!modal) { return; }
            if (event.key === 'Escape') { event.preventDefault(); self.closeModal(modal.id); }
            if (event.key === 'Tab') {
                var controls = self.focusableControls(modal);
                var first = controls[0], last = controls[controls.length - 1];
                if (!first) { event.preventDefault(); modal.focus(); return; }
                if (!modal.contains(document.activeElement) || (event.shiftKey && document.activeElement === first)) {
                    event.preventDefault(); (event.shiftKey ? last : first).focus();
                } else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first.focus(); }
            }
        });
        $(window).on('beforeunload', function (event) {
            if (!self.dirty && !self.uploadCount && !self.saving) { return; }
            event.preventDefault(); event.originalEvent.returnValue = '';
        });
        var requestedCategory = new URLSearchParams(window.location.search).get('categoryCode');
        if (requestedCategory) { this.openCategoryModal(requestedCategory); }
    },

    loadCategories: function () {
        var self = this;
        return $.getJSON(UrlRoot + 'SystemManage/BannerManage_Categories').then(function (response) {
            if (!response || response.ResponseCode !== Number($('#formBannerBatch').attr('data-success-code'))) {
                throw new Error(response && response.Description || 'Không tải được danh mục banner.');
            }
            var categories = response.Data && response.Data.Categories;
            if (!Array.isArray(categories)) { throw new Error('Dữ liệu danh mục banner không hợp lệ.'); }
            self.categories = categories;
            self.renderCategoryOptions();
            return categories;
        });
    },

    renderCategoryOptions: function () {
        var self = this;
        var select = $('#bInputType').empty();
        Object.keys(this.categoryLabels).forEach(function (code) {
            if (self.categories.some(function (item) { return item.CategoryCode === code && item.CategoryID > 0; })) {
                $('<option></option>').val(code).text(self.categoryLabels[code]).appendTo(select);
            }
        });
        if (this.selectedCategoryCode && select.find('option[value="' + this.selectedCategoryCode + '"]').length) {
            select.val(this.selectedCategoryCode);
        }
    },

    openAddModal: async function () {
        var opener = document.activeElement;
        var button = $('#btnAddNew');
        var originalLabel = button.html();
        button.prop('disabled', true).attr('aria-busy', 'true')
            .html('<i class="fas fa-spinner fa-spin" aria-hidden="true"></i> ĐANG TẢI DANH MỤC');
        try {
            var categories = await this.loadCategories();
            var available = $('#bInputType option').map(function () { return this.value; }).get();
            if (!available.length) {
                return this.message('Chưa có danh mục banner được cấu hình. Vui lòng liên hệ quản trị hệ thống.', 'warning');
            }
            var filterCode = $('#bannerTypeFilter').val();
            var categoryCode = available.indexOf(filterCode) >= 0 ? filterCode :
                (available.indexOf('HOME') >= 0 ? 'HOME' : available[0]);
            await this.openCategoryModal(categoryCode, categories, opener);
        } catch (error) {
            this.message(error.responseJSON && error.responseJSON.Description || error.message || 'Không tải được danh mục banner.', 'error');
        } finally {
            button.prop('disabled', false).removeAttr('aria-busy').html(originalLabel);
        }
    },

    updatePagination: function () {
        $('#bannerPageCount').text(this.totalRecords + ' danh mục');
        $('#bannerPageNumber').text('Trang ' + this.pageIndex + ' / ' + Math.max(1, Math.ceil(this.totalRecords / this.pageSize)));
        $('#bannerPrevPage').prop('disabled', this.tableLoading || this.tableLoadFailed || this.pageIndex <= 1);
        $('#bannerNextPage').prop('disabled', this.tableLoading || this.tableLoadFailed || this.pageIndex * this.pageSize >= this.totalRecords);
    },

    loadTable: function (resetPage) {
        var self = this;
        if (resetPage) { this.pageIndex = 1; }
        var loadSequence = ++this.tableLoadSequence;
        this.tableLoading = true;
        this.tableLoadFailed = false;
        this.updatePagination();
        $('#bannerTableBody').html('<tr><td colspan="7" class="banner-table-message">Đang tải danh mục banner...</td></tr>');
        $.get(UrlRoot + 'SystemManage/BannerManage_Partial', {
            keyWord: $('#bannerSearchKeyword').val(),
            categoryCode: $('#bannerTypeFilter').val(),
            status: $('#bannerStatusFilter').val(),
            pageIndex: this.pageIndex
        }).done(function (html, _, xhr) {
            if (loadSequence !== self.tableLoadSequence) { return; }
            var total = xhr.getResponseHeader('X-Total-Records');
            var page = xhr.getResponseHeader('X-Page-Index');
            self.tableLoadFailed = total === null || page === null;
            if (!self.tableLoadFailed) {
                self.totalRecords = Number(total) || 0;
                self.pageIndex = Number(page) || 1;
            } else {
                self.totalRecords = 0;
                self.pageIndex = 1;
            }
            $('#bannerTableBody').html(html);
        }).fail(function () {
            if (loadSequence !== self.tableLoadSequence) { return; }
            self.tableLoadFailed = true;
            self.totalRecords = 0;
            self.pageIndex = 1;
            $('#bannerTableBody').html('<tr><td colspan="7" class="banner-table-message text-danger">Không tải được danh mục banner. Vui lòng thử lại.</td></tr>');
        }).always(function () {
            if (loadSequence !== self.tableLoadSequence) { return; }
            self.tableLoading = false;
            self.updatePagination();
        });
    },

    openCategoryModal: async function (categoryCode, loadedCategories, opener) {
        categoryCode = (categoryCode || '').toString().toUpperCase();
        if (!this.categoryLabels[categoryCode]) {
            return this.message('Danh mục banner không hợp lệ.', 'warning');
        }
        if (this.uploadCount || this.saving) { return this.message('Vui lòng đợi tải ảnh hoặc lưu banner hoàn tất.', 'warning'); }
        if (!this.confirmDiscard()) { return; }
        opener = opener || document.activeElement;
        this.dirty = false;
        if (this.uploads) { this.uploads.discardAll(); this.uploads = null; }
        var loadSequence = ++this.modalLoadSequence;
        this.modalLoadFailed = true;
        this.expectedRevision = null;
        this.selectedCard = null;
        this.renderPreview();
        this.modalLoading = true;
        this.updateBusyControls();
        try {
            var categories = loadedCategories || await this.loadCategories();
            if (loadSequence !== this.modalLoadSequence) { return; }
            var category = categories.find(function (item) { return item.CategoryCode === categoryCode && item.CategoryID > 0; });
            if (!category) {
                $('#bInputType').val(this.selectedCategoryCode);
                return this.message('Danh mục banner này chưa được cấu hình.', 'warning');
            }
            this.selectedCategoryId = category.CategoryID;
            this.selectedCategoryCode = categoryCode;
            $('#bInputType').val(categoryCode);
            $('#bCategoryStatus').val(category.Status === 'HIDDEN' ? 'HIDDEN' : 'ACTIVE');
            $('#bDraggableList').html('<div class="banner-list-empty">Đang tải danh sách banner...</div>');
            this.showModal('addBannerModal', opener);
            var response = await $.getJSON(UrlRoot + 'SystemManage/BannerManage_Snapshot', { categoryCode: categoryCode });
            if (loadSequence !== this.modalLoadSequence) { return; }
            if (!response || response.ResponseCode !== Number($('#formBannerBatch').attr('data-success-code'))) {
                throw new Error(response && response.Description || 'Không tải được danh sách banner.');
            }
            var snapshot = response.Data;
            if (!snapshot || !Array.isArray(snapshot.Banners) || !snapshot.Revision) { throw new Error('Không tải được danh sách banner.'); }
            var banners = snapshot.Banners;
            this.expectedRevision = snapshot.Revision;
            $('#bCategoryStatus').val(snapshot.CategoryStatus);
            var list = $('#bDraggableList').empty();
            banners.forEach(function (banner) { list.append(BannerManage.createCard(banner)); });
            this.updateCardIndices();
            this.selectCard(list.find('.banner-drag-card').first());
            this.modalLoadFailed = false;
        } catch (error) {
            if (loadSequence !== this.modalLoadSequence) { return; }
            if (document.getElementById('addBannerModal').hidden) {
                return this.message(error.responseJSON && error.responseJSON.Description || error.message || 'Không tải được danh mục banner.', 'error');
            }
            $('#bDraggableList').html('<div class="banner-list-empty text-danger">Không tải được danh sách banner.</div>');
            this.selectCard(null);
            this.message(error.responseJSON && error.responseJSON.Description || error.message || 'Không tải được danh sách banner.', 'error');
        } finally {
            if (loadSequence === this.modalLoadSequence) {
                this.modalLoading = false;
                this.updateBusyControls();
            }
        }
    },

    createCard: function (banner) {
        var card = $('<div class="banner-drag-card" draggable="true"></div>');
        card.data('banner-id', banner.BannerID || 0);
        card.data('image-url', banner.ImageUrl || '');
        card.data('decoration-image-url', banner.PatternImageUrl || '');
        card.data('status', banner.Status || 'ACTIVE');
        card.data('original-banner', banner);
        card.append('<div class="banner-drag-handle" title="Kéo để đổi vị trí"><i class="fas fa-grip-vertical"></i></div>');
        card.append('<div class="banner-index-badge"></div>');
        var select = $('<button type="button" class="banner-card-select" data-card-action="select" aria-pressed="false"></button>');
        var preview = $('<span class="banner-card-image"></span>');
        $('<img alt="Ảnh banner" />').attr('src', banner.ImageUrl || '').appendTo(preview);
        preview.append('<span>IMAGE</span>');
        select.append(preview);
        $('<span class="banner-card-title"></span>').text(banner.BannerName || 'Banner chưa có tiêu đề').appendTo(select);
        card.append(select);
        var fields = $('<div class="banner-card-fields" hidden></div>');
        $('<input type="text" class="banner-filter-control banner-card-name" maxlength="200" aria-label="Tên banner" placeholder="Tên quản lý banner..." />')
            .val(banner.BannerName || '').appendTo(fields);
        $('<input type="text" class="banner-filter-control banner-card-heading" maxlength="255" aria-label="Tiêu đề hiển thị" />')
            .val(banner.Title || '').appendTo(fields);
        $('<input type="text" class="banner-filter-control banner-card-slogan" maxlength="255" aria-label="Slogan" placeholder="Slogan..." />')
            .val(banner.Slogan || '').appendTo(fields);
        $('<textarea class="banner-filter-control banner-card-description" maxlength="2000" rows="2" aria-label="Mô tả banner" placeholder="Mô tả dưới tiêu đề..."></textarea>')
            .val(banner.Description || '').appendTo(fields);
        $('<input type="text" class="banner-filter-control banner-card-button-text" maxlength="100" aria-label="Nhãn nút" placeholder="Nhãn nút, ví dụ: Đặt vé ngay..." />')
            .val(banner.ButtonText || '').appendTo(fields);
        $('<input type="text" class="banner-filter-control banner-card-redirect" maxlength="2000" aria-label="Link khi bấm banner" placeholder="Link khi bấm banner..." />')
            .val(banner.RedirectUrl || '').appendTo(fields);
        $('<input type="text" class="banner-filter-control banner-card-button-url" maxlength="1000" aria-label="Đường dẫn nút" />')
            .val(banner.ButtonUrl || '').appendTo(fields);
        $('<input type="hidden" class="banner-card-shape" />')
            .val(banner.BannerShape || '').appendTo(fields);
        card.append(fields);
        card.append('<div class="banner-card-actions">' +
            '<button type="button" class="banner-btn-table banner-btn-edit" data-card-action="up" title="Di chuyển lên" aria-label="Di chuyển lên"><i class="fas fa-arrow-up"></i></button>' +
            '<button type="button" class="banner-btn-table banner-btn-edit" data-card-action="down" title="Di chuyển xuống" aria-label="Di chuyển xuống"><i class="fas fa-arrow-down"></i></button>' +
            '<button type="button" class="banner-btn-table banner-btn-delete" data-card-action="remove" title="Xóa" aria-label="Xóa"><i class="fas fa-trash"></i></button>' +
            '</div>');
        return card;
    },

    selectCard: function (card) {
        this.selectedCard = card && card.length ? card : null;
        $('#bDraggableList .banner-card-select').attr('aria-pressed', 'false');
        $('#bDraggableList .banner-drag-card').removeClass('selected');
        if (this.selectedCard) {
            this.selectedCard.addClass('selected').find('.banner-card-select').attr('aria-pressed', 'true');
            $('#bEditName').val(this.selectedCard.find('.banner-card-name').val());
            $('#bEditTitle').val(this.selectedCard.find('.banner-card-heading').val());
            $('#bEditSlogan').val(this.selectedCard.find('.banner-card-slogan').val());
            $('#bEditDescription').val(this.selectedCard.find('.banner-card-description').val());
            $('#bEditButtonText').val(this.selectedCard.find('.banner-card-button-text').val());
            $('#bEditRedirect').val(this.selectedCard.find('.banner-card-redirect').val());
            $('#bEditButtonUrl').val(this.selectedCard.find('.banner-card-button-url').val());
            $('#bEditorImageUrl').val(this.selectedCard.data('image-url'));
            $('#bEditorDecorationUrl').val(this.selectedCard.data('decoration-image-url'));
        }
        this.syncOverlayControls(this.selectedCard ? this.selectedCard.find('.banner-card-shape').val() : '');
        $('#bEditorFields').prop('hidden', !this.selectedCard);
        $('#bEditorEmpty').prop('hidden', !!this.selectedCard);
        this.updateBusyControls();
        this.renderPreview();
    },

    splitCssList: function (value) {
        var parts = [], depth = 0, start = 0;
        for (var i = 0; i < value.length; i++) {
            if (value[i] === '(') { depth++; }
            else if (value[i] === ')') { depth--; }
            else if (value[i] === ',' && depth === 0) { parts.push(value.slice(start, i).trim()); start = i + 1; }
        }
        parts.push(value.slice(start).trim());
        return parts;
    },

    readOverlayColor: function (value) {
        if (!window.CSS || !window.CSS.supports('color', value) ||
            /(?:var\s*\(|currentcolor|^(?:inherit|initial|unset|revert(?:-layer)?)$)/i.test(value)) { return null; }
        // Resolve named, HEX, RGB and HSL colors without changing the stored CSS.
        if (!this.overlayColorContext) {
            var canvas = document.createElement('canvas');
            canvas.width = canvas.height = 1;
            this.overlayColorContext = canvas.getContext('2d', { willReadFrequently: true });
        }
        var context = this.overlayColorContext;
        if (!context) { return null; }
        context.clearRect(0, 0, 1, 1);
        context.fillStyle = value;
        context.fillRect(0, 0, 1, 1);
        var rgba = context.getImageData(0, 0, 1, 1).data;
        return { color: '#' + Array.from(rgba).slice(0, 3).map(function (n) { return n.toString(16).padStart(2, '0'); }).join(''), alpha: rgba[3] / 255 };
    },

    readOverlayStop: function (value) {
        var prefix = value.match(/^(?:#[\da-f]+|[a-z][a-z\d-]*)/i);
        if (!prefix) { return null; }
        var end = prefix[0].length;
        if (value[end] === '(') {
            var depth = 0;
            for (var i = end; i < value.length; i++) {
                if (value[i] === '(') { depth++; }
                if (value[i] === ')' && --depth === 0) { end = i + 1; break; }
            }
        }
        var color = this.readOverlayColor(value.slice(0, end));
        return color ? { color: color.color, alpha: color.alpha, position: value.slice(end).trim() } : null;
    },

    parseOverlay: function (shape) {
        var settings = { colors: ['#1f132d', '#7b364b'], opacity: shape ? 60 : 0,
            direction: 'to right', positions: ['0%', '100%'], alphaRatios: [1, 1], custom: !!shape };
        if (!shape) { return settings; }
        var solid = this.readOverlayColor(shape);
        var stops;
        if (solid) {
            stops = [solid, solid];
        } else if (window.CSS && !/(?:url|image-set)\s*\(/i.test(shape) && window.CSS.supports('background-image', shape)) {
            var gradient = shape.trim().match(/^linear-gradient\(([\s\S]*)\)$/i);
            if (!gradient) { return settings; }
            var parts = this.splitCssList(gradient[1]);
            settings.direction = 'to bottom'; // CSS default for an existing gradient with no direction.
            if (/^(?:to\s|[+-]?[\d.]+(?:deg|grad|rad|turn)$)/i.test(parts[0])) { settings.direction = parts.shift(); }
            if (parts.length !== 2) { return settings; }
            stops = parts.map(this.readOverlayStop.bind(this));
        }
        if (!stops || stops.some(function (stop) { return !stop; })) { return settings; }
        var alpha = Math.max(stops[0].alpha, stops[1].alpha);
        settings.colors = stops.map(function (stop) { return stop.color; });
        settings.opacity = Math.round(alpha * 100);
        settings.positions = stops.map(function (stop) { return stop.position || ''; });
        settings.alphaRatios = stops.map(function (stop) { return alpha ? stop.alpha / alpha : 1; });
        settings.custom = false;
        return settings;
    },

    syncOverlayControls: function (shape) {
        this.overlaySettings = this.parseOverlay(shape || '');
        $('#bOverlayStart').val(this.overlaySettings.colors[0]);
        $('#bOverlayEnd').val(this.overlaySettings.colors[1]);
        $('#bOverlayOpacity').val(this.overlaySettings.opacity);
        $('#bOverlayOpacityValue').text(this.overlaySettings.opacity + '%');
        $('#bOverlayHint').text(this.overlaySettings.custom ?
            'Lớp phủ hiện tại giữ nguyên đến khi bạn chỉnh màu hoặc độ phủ.' :
            'Chọn hai màu và độ phủ; xem trước ngay.');
    },

    buildOverlay: function (settings) {
        var opacity = Math.max(0, Math.min(100, Number(settings.opacity) || 0)) / 100;
        if (!opacity) { return ''; }
        var stops = settings.colors.map(function (color, index) {
            var rgb = [1, 3, 5].map(function (offset) { return parseInt(color.slice(offset, offset + 2), 16); });
            var alpha = Number((opacity * settings.alphaRatios[index]).toFixed(3));
            return 'rgba(' + rgb.join(', ') + ', ' + alpha + ')' + (settings.positions[index] ? ' ' + settings.positions[index] : '');
        });
        return 'linear-gradient(' + settings.direction + ', ' + stops.join(', ') + ')';
    },

    updateOverlay: function (controlId) {
        if (!this.selectedCard || this.saving || this.uploadCount || this.modalLoading || this.modalLoadFailed) { return; }
        var settings = this.overlaySettings;
        if (settings.custom) {
            settings.direction = 'to right';
            settings.positions = ['0%', '100%'];
            settings.alphaRatios = [1, 1];
            settings.custom = false;
        }
        settings.colors = [$('#bOverlayStart').val(), $('#bOverlayEnd').val()];
        settings.opacity = Number($('#bOverlayOpacity').val());
        if (controlId !== 'bOverlayOpacity' && settings.opacity === 0) {
            settings.opacity = 60;
            $('#bOverlayOpacity').val(settings.opacity);
        }
        $('#bOverlayOpacityValue').text(settings.opacity + '%');
        $('#bOverlayHint').text('Chọn hai màu và độ phủ; xem trước ngay.');
        this.selectedCard.find('.banner-card-shape').val(this.buildOverlay(settings));
        this.dirty = true;
        this.renderPreview();
    },

    renderPreview: function () {
        var card = this.selectedCard;
        var image = card ? card.data('image-url') : '';
        var decoration = card ? card.data('decoration-image-url') : '';
        var shape = card ? card.find('.banner-card-shape').val() || '' : '';
        var buttonText = card ? (card.find('.banner-card-button-text').val() || '').trim() : '';
        var redirect = card ? (card.find('.banner-card-button-url').val() || '').trim() ||
            (card.find('.banner-card-redirect').val() || '').trim() : '';
        var overlay = document.getElementById('bPreviewOverlay');
        overlay.style.backgroundImage = '';
        overlay.style.backgroundColor = '';
        if (shape && !/(?:url|image-set)\s*\(/i.test(shape) && window.CSS &&
            typeof window.CSS.supports === 'function' && window.CSS.supports('background-image', shape)) {
            overlay.style.backgroundImage = shape;
        } else if (shape && window.CSS && typeof window.CSS.supports === 'function' &&
            window.CSS.supports('background-color', shape)) {
            overlay.style.backgroundColor = shape;
        }
        $('#bPreviewHint').text(shape && !overlay.style.backgroundImage && !overlay.style.backgroundColor ?
            'Không thể xem trước lớp phủ hiện tại.' :
            'Xem trước ảnh và nội dung đang chỉnh; nút không mở liên kết.');
        var previewImage = $('#bPreviewImage');
        previewImage.prop('hidden', !image);
        if (image && previewImage.attr('src') !== image) { previewImage.attr('src', image); }
        else if (!image) { previewImage.removeAttr('src'); }
        var previewDecoration = $('#bPreviewDecoration');
        previewDecoration.prop('hidden', !decoration);
        if (decoration && previewDecoration.attr('src') !== decoration) { previewDecoration.attr('src', decoration); }
        else if (!decoration) { previewDecoration.removeAttr('src'); }
        $('#bPreviewContent').prop('hidden', !card);
        $('#bPreviewEmpty').prop('hidden', !!card);
        $('#bPreviewSlogan').text(card ? card.find('.banner-card-slogan').val() || '' : '')
            .prop('hidden', !card || !card.find('.banner-card-slogan').val());
        var title = card ? (card.find('.banner-card-heading').val() || '').trim() || card.find('.banner-card-name').val() || '' : '';
        var separator = title.indexOf('|');
        var titleMain = separator < 0 ? title : title.slice(0, separator).trim();
        var titleAccent = separator < 0 ? '' : title.slice(separator + 1).trim();
        $('#bPreviewTitleMain').text(titleMain);
        $('#bPreviewTitleAccent').text(titleAccent).prop('hidden', !titleAccent);
        $('#bPreviewDescription').text(card ? card.find('.banner-card-description').val() || '' : '')
            .prop('hidden', !card || !card.find('.banner-card-description').val());
        $('#bPreviewButton').text(buttonText).prop('hidden', !buttonText || !this.isSafeRedirectUrl(redirect));
        var visible = card && card.data('status') === 'ACTIVE' && $('#bCategoryStatus').val() === 'ACTIVE';
        $('#bPreviewPosition').text(card ?
            'Banner #' + ($('#bDraggableList .banner-drag-card').index(card) + 1) +
            (visible ? ' · Đang hiển thị' : ' · Đang ẩn') : '');
    },

    updateCardIndices: function () {
        var cards = $('#bDraggableList .banner-drag-card');
        cards.each(function (index) { $(this).find('.banner-index-badge').text('#' + (index + 1)); });
        if (!cards.length) {
            $('#bDraggableList').html('<div class="banner-list-empty">Chưa có banner. Hãy tải ảnh lên để thêm mới.</div>');
            this.selectCard(null);
        } else if (this.selectedCard) {
            this.renderPreview();
        }
    },

    cardAction: function (button) {
        if (this.saving || this.uploadCount || this.modalLoading) { return; }
        var card = $(button).closest('.banner-drag-card');
        var action = $(button).data('card-action');
        if (action === 'select') { this.selectCard(card); return; }
        if (action === 'remove') {
            var wasSelected = this.selectedCard && this.selectedCard[0] === card[0];
            var nextCard = card.next('.banner-drag-card').length ? card.next('.banner-drag-card') : card.prev('.banner-drag-card');
            card.remove();
            if (wasSelected) { this.selectCard(nextCard); }
        }
        if (action === 'up') { card.insertBefore(card.prev('.banner-drag-card')); }
        if (action === 'down') { card.insertAfter(card.next('.banner-drag-card')); }
        this.dirty = true;
        this.updateCardIndices();
        this.discardUnusedUploads();
        var focusTarget = button.isConnected ? button : $('#bDraggableList button').first()[0];
        (focusTarget || document.getElementById('btnBannerUpload')).focus();
    },

    uploadFiles: async function (input) {
        if (this.uploadCount || this.saving || this.modalLoading || this.modalLoadFailed || document.getElementById('addBannerModal').hidden) { return; }
        var files = Array.from(input.files || []);
        input.value = '';
        var sequence = this.modalLoadSequence;
        var categoryCode = this.selectedCategoryCode;
        this.uploadCount++;
        this.updateBusyControls();
        try {
        for (var i = 0; i < files.length; i++) {
            var file = files[i];
            var extension = (file.name.split('.').pop() || '').toLowerCase();
            if (['jpg', 'jpeg', 'png'].indexOf(extension) < 0 ||
                ['image/jpeg', 'image/png'].indexOf(file.type) < 0 || file.size > 20 * 1024 * 1024) {
                this.message('Chỉ chấp nhận ảnh JPG/PNG tối đa 20 MB.', 'warning');
                continue;
            }
            try {
                var imageUrl = await this.uploadImage(file, extension);
                if (sequence !== this.modalLoadSequence || categoryCode !== this.selectedCategoryCode || document.getElementById('addBannerModal').hidden) { return; }
                $('#bDraggableList .banner-list-empty').remove();
                var newCard = this.createCard({
                    BannerID: 0, BannerName: file.name.replace(/\.[^.]+$/, ''), ImageUrl: imageUrl
                });
                $('#bDraggableList').append(newCard);
                this.updateCardIndices();
                this.dirty = true;
                this.selectCard(newCard);
            } catch (error) {
                this.message(error.message || 'Tải ảnh thất bại.', 'error');
            }
        }
        } finally {
            this.uploadCount--;
            this.updateBusyControls();
        }
    },

    replaceSelectedImage: async function (input) {
        var file = input.files && input.files[0];
        input.value = '';
        if (!file || !this.selectedCard || this.uploadCount || this.saving || this.modalLoading || this.modalLoadFailed) { return; }
        var extension = (file.name.split('.').pop() || '').toLowerCase();
        if (['jpg', 'jpeg', 'png'].indexOf(extension) < 0 ||
            ['image/jpeg', 'image/png'].indexOf(file.type) < 0 || file.size > 20 * 1024 * 1024) {
            return this.message('Chỉ chấp nhận ảnh JPG/PNG tối đa 20 MB.', 'warning');
        }
        var card = this.selectedCard;
        var sequence = this.modalLoadSequence;
        var categoryCode = this.selectedCategoryCode;
        this.uploadCount++;
        this.updateBusyControls();
        try {
            var imageUrl = await this.uploadImage(file, extension);
            if (sequence !== this.modalLoadSequence || categoryCode !== this.selectedCategoryCode ||
                document.getElementById('addBannerModal').hidden || !card[0].isConnected) { return; }
            card.data('image-url', imageUrl);
            this.discardUnusedUploads();
            card.find('.banner-card-image img').attr('src', imageUrl);
            if (this.selectedCard[0] === card[0]) {
                $('#bEditorImageUrl').val(imageUrl);
                this.renderPreview();
            }
            this.dirty = true;
        } catch (error) {
            this.message(error.message || 'Tải ảnh thất bại.', 'error');
        } finally {
            this.uploadCount--;
            this.updateBusyControls();
        }
    },

    replaceSelectedDecoration: async function (input) {
        var file = input.files && input.files[0];
        input.value = '';
        if (!file || !this.selectedCard || this.uploadCount || this.saving || this.modalLoading || this.modalLoadFailed) { return; }
        if (!/\.png$/i.test(file.name) || file.type !== 'image/png' || file.size > 20 * 1024 * 1024) {
            return this.message('Ảnh họa tiết phải là PNG tối đa 20 MB.', 'warning');
        }
        var card = this.selectedCard;
        var sequence = this.modalLoadSequence;
        var categoryCode = this.selectedCategoryCode;
        this.uploadCount++;
        this.updateBusyControls();
        try {
            var imageUrl = await this.uploadImage(file, 'png');
            if (sequence !== this.modalLoadSequence || categoryCode !== this.selectedCategoryCode ||
                document.getElementById('addBannerModal').hidden || !card[0].isConnected) { return; }
            card.data('decoration-image-url', imageUrl);
            this.discardUnusedUploads();
            if (this.selectedCard[0] === card[0]) {
                $('#bEditorDecorationUrl').val(imageUrl);
                this.renderPreview();
            }
            this.dirty = true;
        } catch (error) {
            this.message(error.message || 'Tải ảnh họa tiết thất bại.', 'error');
        } finally {
            this.uploadCount--;
            this.updateBusyControls();
        }
    },

    discardUnusedUploads: function () {
        if (!this.uploads) { return; }
        var used = [];
        $('#bDraggableList .banner-drag-card').each(function () {
            used.push($(this).data('image-url'), $(this).data('decoration-image-url'));
        });
        this.uploads.discardExcept(used);
    },

    uploadImage: function (file, extension) {
        var self = this;
        var token = this.withAntiForgery({}).__RequestVerificationToken;
        if (!this.uploads) {
            this.uploads = new window.ContentMediaUploads(UrlRoot + 'ContentMedia/Discard', 'Banner', token,
                Number($('#formBannerBatch').attr('data-success-code')));
        }
        var uploads = this.uploads;
        var sequence = this.modalLoadSequence;
        return new Promise(function (resolve, reject) {
            var formData = new FormData();
            formData.append('File', file);
            formData.append('FileName', 'Banner_' + Date.now() + '.' + extension);
            formData.append('FilePath', 'Banner');
            $.ajax({
                url: UrlRoot + 'ContentMedia/Upload', type: 'POST', data: formData,
                headers: { 'X-CSRF-TOKEN': token },
                processData: false, contentType: false
            }).done(function (response) {
                uploads.recover(response);
                if (response && response.ResponseCode === Number($('#formBannerBatch').attr('data-success-code')) && response.Status && response.Extend) {
                    var url = self.resolveImageUrl(response.Extend);
                    uploads.track(url);
                    if (sequence !== self.modalLoadSequence || document.getElementById('addBannerModal').hidden) {
                        uploads.discard(url);
                        reject(new Error('Phiên chỉnh sửa banner đã đóng.'));
                        return;
                    }
                    resolve(url);
                }
                else {
                    reject(new Error((response && (response.Message || response.Description)) || 'Tải ảnh thất bại.'));
                }
            }).fail(function (xhr) { uploads.recover(xhr?.responseJSON); reject(new Error('Tải ảnh thất bại. Vui lòng thử lại.')); });
        });
    },

    resolveImageUrl: function (value) {
        var path = (value || '').toString().trim().replace(/\\/g, '/');
        if (/^https?:\/\//i.test(path)) { return path; }
        var folderIndex = path.toLowerCase().indexOf('banner/');
        if (folderIndex >= 0) { path = path.substring(folderIndex); }
        var root = ($('#hfBannerImageRootUrl').val() || '').replace(/\/+$/, '');
        return root ? root + '/' + path.replace(/^\/+/, '') : path;
    },

    saveBatch: function () {
        if (this.saving || this.modalLoading) { return; }
        if (this.modalLoadFailed || !this.expectedRevision) { return this.message('Chưa tải được danh sách banner. Vui lòng mở lại danh mục.', 'warning'); }
        if (this.uploadCount) { return this.message('Vui lòng đợi tải ảnh hoàn tất.', 'warning'); }
        var banners = [];
        var error = '';
        $('#bDraggableList .banner-drag-card').each(function () {
            var card = $(this);
            var name = card.find('.banner-card-name').val() || '';
            var title = card.find('.banner-card-heading').val() || '';
            var buttonUrl = card.find('.banner-card-button-url').val() || '';
            var slogan = card.find('.banner-card-slogan').val() || '';
            var description = card.find('.banner-card-description').val() || '';
            var buttonText = card.find('.banner-card-button-text').val() || '';
            var redirect = card.find('.banner-card-redirect').val() || '';
            var bannerShape = card.find('.banner-card-shape').val() || '';
            if (!name.trim()) { error = 'Tên banner không được để trống.'; }
            if (buttonUrl.trim() && !BannerManage.isSafeRedirectUrl(buttonUrl.trim())) { error = 'Đường dẫn nút phải là đường dẫn nội bộ hoặc URL HTTPS.'; }
            if (redirect.trim() && !BannerManage.isSafeRedirectUrl(redirect.trim())) { error = 'Link điều hướng phải là đường dẫn nội bộ hoặc URL HTTPS.'; }
            var banner = { BannerID: card.data('banner-id'), BannerName: name, Title: title, ButtonUrl: buttonUrl,
                ImageUrl: card.data('image-url'), Slogan: slogan, Description: description,
                ButtonText: buttonText, RedirectUrl: redirect, BannerShape: bannerShape,
                PatternImageUrl: card.data('decoration-image-url') || '' };
            var original = card.data('original-banner');
            if (banner.BannerID > 0 && original) {
                // A blank input must not turn an unchanged null into an explicit empty string.
                ['Title', 'ButtonUrl', 'Slogan', 'Description', 'ButtonText', 'RedirectUrl', 'BannerShape', 'PatternImageUrl'].forEach(function (field) {
                    if (original[field] == null && banner[field] === '') { banner[field] = null; }
                });
            }
            banners.push(banner);
        });
        if (error) { return this.message(error, 'warning'); }
        if (banners.length > 100) { return this.message('Tối đa 100 banner trong một lần lưu.', 'warning'); }
        var self = this;
        this.saving = true;
        this.updateBusyControls();
        var postData = this.withAntiForgery({ CategoryCode: $('#bInputType').val(), CategoryStatus: $('#bCategoryStatus').val(),
            ExpectedRevision: this.expectedRevision, Banners: [] });
        banners.forEach(function (banner, index) {
            Object.keys(banner).forEach(function (field) {
                // Omit null values so form binding preserves null; send explicit empty strings.
                if (banner[field] != null) {
                    postData['Banners[' + index + '].' + field] = banner[field];
                }
            });
        });
        $.post(UrlRoot + 'SystemManage/Banner_BatchSave', postData).done(function (response) {
            if (response && response.ResponseCode === Number($('#formBannerBatch').attr('data-revision-conflict-code'))) {
                self.modalLoadFailed = true;
                return self.message(response.Description, 'warning');
            }
            if (!response || response.ResponseCode !== Number($('#formBannerBatch').attr('data-success-code'))) {
                return self.message(response && response.Description || 'Chưa xác nhận được kết quả lưu banner. Vui lòng tải lại danh mục trước khi thử lại.', 'error');
            }
            self.saving = false;
            self.dirty = false;
            if (self.uploads) {
                self.uploads.keep(banners.flatMap(function (banner) { return [banner.ImageUrl, banner.PatternImageUrl]; }));
            }
            self.closeModal('addBannerModal');
            self.loadCategories().catch(function (error) {
                self.message(error.responseJSON && error.responseJSON.Description || error.message || 'Không tải được danh mục banner.', 'error');
            });
            self.loadTable();
            self.message('Đã lưu thứ tự và danh sách banner.', 'success');
        }).fail(function () {
            self.message('Lưu banner thất bại. Vui lòng thử lại.', 'error');
        }).always(function () { self.saving = false; self.updateBusyControls(); });
    },

    toggleCategory: function (id, name, status) {
        var self = this;
        if (!confirm('Bạn có chắc muốn ' + (status === 'ACTIVE' ? 'ẩn' : 'hiển thị') + ' danh mục "' + name + '"?')) { return; }
        AjaxHelper.post(UrlRoot + 'SystemManage/BannerCategory_ToggleStatus', this.withAntiForgery({ categoryID: id }), function (response) {
            if (typeof Utils !== 'undefined') { Utils.UnLoading(); }
            if (!response || response.ResponseCode !== Number($('#formBannerBatch').attr('data-success-code'))) {
                return self.message(response && response.Description || 'Chưa xác nhận được kết quả đổi trạng thái danh mục.', 'error');
            }
            self.loadCategories().catch(function (error) {
                self.message(error.responseJSON && error.responseJSON.Description || error.message || 'Không tải được danh mục banner.', 'error');
            });
            self.loadTable();
        });
    },

    openDeleteModal: function (id, name) {
        this.selectedCategoryId = id;
        $('#deleteBannerModalText').text('Bạn có chắc muốn xóa tất cả banner thuộc danh mục "' + name + '" không?');
        this.showModal('deleteBannerModal');
    },

    deleteCategory: function () {
        var self = this;
        $('#btnConfirmDeleteBanner').prop('disabled', true);
        AjaxHelper.post(UrlRoot + 'SystemManage/BannerCategory_Delete', this.withAntiForgery({ categoryID: this.selectedCategoryId }), function (response) {
            $('#btnConfirmDeleteBanner').prop('disabled', false);
            if (typeof Utils !== 'undefined') { Utils.UnLoading(); }
            if (!response || response.ResponseCode !== Number($('#formBannerBatch').attr('data-success-code'))) {
                return self.message(response && response.Description || 'Chưa xác nhận được kết quả xóa danh mục.', 'error');
            }
            self.closeModal('deleteBannerModal');
            self.loadCategories().catch(function (error) {
                self.message(error.responseJSON && error.responseJSON.Description || error.message || 'Không tải được danh mục banner.', 'error');
            });
            self.loadTable();
        });
    },

    withAntiForgery: function (data) {
        data.__RequestVerificationToken = $('#formBannerBatch input[name="__RequestVerificationToken"]').val();
        return data;
    },

    focusableControls: function (modal) {
        return $(modal).find('button, input, select, textarea, a[href], [tabindex]')
            .filter(':visible:not(:disabled)').filter(function () { return this.tabIndex >= 0; }).get();
    },

    updateBusyControls: function () {
        var busy = this.modalLoading || this.saving || this.uploadCount > 0;
        $('#bEditorFields').prop('disabled', busy || this.modalLoadFailed || !this.selectedCard);
        $('#formBannerBatch input, #formBannerBatch select, #formBannerBatch textarea, #formBannerBatch button:not([data-banner-close])').prop('disabled', busy);
        $('#btnBannerUpload, #formBannerBatch button[type="submit"]').prop('disabled', busy || this.modalLoadFailed);
        $('#bDraggableList .banner-drag-card').attr('draggable', !busy);
        $('#formBannerBatch').attr('aria-busy', busy ? 'true' : 'false');
        $('#bannerOperationStatus').text(this.saving ? 'Đang lưu banner…' : this.uploadCount ? 'Đang tải ảnh, vui lòng đợi…' : this.modalLoading ? 'Đang tải danh mục…' : '');
    },

    confirmDiscard: function () {
        return !this.dirty || window.confirm('Bạn có thay đổi chưa lưu. Bỏ các thay đổi này và tiếp tục?');
    },

    showModal: function (id, opener) {
        var modal = document.getElementById(id);
        if (!modal.hidden) { return; }
        this.returnFocus[id] = opener || document.activeElement;
        this.previousOverflow = document.body.style.overflow;
        modal.hidden = false;
        modal.tabIndex = -1;
        document.body.style.overflow = 'hidden';
        (this.focusableControls(modal)[0] || modal).focus();
    },

    closeModal: function (id) {
        if (id === 'addBannerModal') {
            if (this.uploadCount || this.saving) { return this.message('Vui lòng đợi tải ảnh hoặc lưu banner hoàn tất.', 'warning'); }
            if (!this.confirmDiscard()) { return; }
            if (this.uploads) { this.uploads.discardAll(); this.uploads = null; }
            this.dirty = false;
            this.modalLoading = false;
            this.modalLoadSequence++;
        }
        document.getElementById(id).hidden = true;
        if (!$('.banner-modal-overlay:not([hidden])').length) { document.body.style.overflow = this.previousOverflow || ''; }
        var opener = this.returnFocus[id];
        if (opener && opener.isConnected && !opener.disabled) { opener.focus(); }
        else { document.getElementById('btnAddNew').focus(); }
    },

    isSafeRedirectUrl: function (value) {
        if (/[\\\u0000-\u001f\u007f]/.test(value) || /%5c/i.test(value)) { return false; }
        if (value.charAt(0) === '/' && value.substring(0, 2) !== '//' && !/^\/%2f/i.test(value)) { return true; }
        try { var url = new URL(value); return url.protocol === 'https:' && !url.username && !url.password; } catch (error) { return false; }
    },

    message: function (message, icon) {
        Swal.fire({ icon: icon || 'info', title: 'Thông báo', text: message, confirmButtonText: 'Đóng' });
    }
};
