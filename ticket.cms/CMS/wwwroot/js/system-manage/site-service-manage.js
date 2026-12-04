(function ($) {
    'use strict';
    $(function () {
        const root = $('#site-service-page');
        if (!root.length) { return; }
        const api = root.data('api');
        const successCode = Number(root.attr('data-success-code'));
        const token = root.find('[name="__RequestVerificationToken"]').val();
        const canUpdate = root.attr('data-update') === 'true';
        const canDelete = root.attr('data-delete') === 'true';
        const form = document.getElementById('service-form');
        const pageSize = 100;
        let total = 0, rows = [], loading = false, saving = false, uploading = false, reordering = false, requestId = 0;
        let sortable = null;
        let uploads = null, editVersion = 0;
        let originalItem = null;
        let initialDetailHtml = null;
        const escape = value => $('<span>').text(value == null ? '' : String(value)).html();
        // Preserve paragraph boundaries before converting legacy HTML to an escaped text preview.
        const plain = value => new DOMParser().parseFromString((value || '')
            .replace(/<br\b[^>]*>/gi, '\n')
            .replace(/<\/(?:p|div|li|h[1-6]|blockquote|pre|tr)\s*>/gi, '\n'), 'text/html').body.textContent || '';
        const imageUrl = value => {
            if (!value || /[\\\x00-\x1f\x7f]/.test(value) || /%5c/i.test(value)) { return ''; }
            if (value.startsWith('/') && !value.startsWith('//') && !/^\/%2f/i.test(value)) { return value; }
            try {
                const url = new URL(value);
                const localMedia = window.TicketLocal === true && url.protocol === 'http:' && url.origin === window.TicketLocalMediaOrigin;
                return (url.protocol === 'https:' || localMedia) && !url.username && !url.password ? value : '';
            } catch (_) { return ''; }
        };
        function errorText(error) { return error?.responseJSON?.Description || error?.message || 'Không thể kết nối. Vui lòng thử lại.'; }
        function notice(message, failed) { $('#service-notice').empty().append($('<div>').addClass('alert ' + (failed ? 'alert-danger' : 'alert-success')).text(message)); }
        function modalError(selector, error) {
            const alert = $(selector).removeClass('d-none').text(errorText(error));
            alert.closest('.modal-body').scrollTop(0);
        }
        async function request(action, data, method) {
            let response;
            try {
                response = await $.ajax({ url: api + action, type: method || 'GET', data: method === 'POST' ? JSON.stringify(data) : data,
                    contentType: method === 'POST' ? 'application/json' : undefined, headers: { 'X-CSRF-TOKEN': token }, dataType: 'json' });
            } catch (xhr) {
                throw new Error(xhr.responseJSON?.Description || (xhr.status === 403 ? 'Bạn không có quyền thực hiện thao tác này.' : 'Không thể tải dữ liệu. Vui lòng kiểm tra kết nối và thử lại.'));
            }
            if (!response || response.ResponseCode !== successCode) { throw new Error(response?.Description || 'Thao tác chưa thành công.'); }
            return response.Data;
        }
        function date(value) { const parsed = new Date(value); return value && !isNaN(parsed) ? parsed.toLocaleDateString('vi-VN') : '—'; }
        function buttons(item) {
            const id = Number(item.ServiceId);
            return '<div class="service-actions">' +
                (canUpdate ? '<button class="btn cms-table-action cms-action-edit" data-edit="' + id + '"><i class="fas fa-pen" aria-hidden="true"></i>Sửa</button>' : '') +
                (canDelete ? '<button class="btn cms-table-action cms-action-delete" data-delete="' + id + '"><i class="fas fa-trash" aria-hidden="true"></i>Xóa</button>' : '') + '</div>';
        }
        function render() {
            const activeIds = rows.filter(item => item.Status === 'ACTIVE').map(item => item.ServiceId);
            const canReorder = canUpdate && activeIds.length <= 10;
            $('#service-rows').html(rows.length ? rows.map(item => {
                const icon = imageUrl(item.Icon);
                const activeIndex = activeIds.indexOf(item.ServiceId);
                const reorderTitle = escape(item.Title).replace(/"/g, '&quot;');
                const reorderControls = canUpdate && activeIndex >= 0
                    ? '<div class="service-order-controls">' +
                        (canReorder ? '<span class="service-drag" title="Kéo để sắp xếp" aria-hidden="true"><i class="fas fa-grip-vertical"></i></span>' : '') +
                        '<button type="button" class="service-order-button" data-service-move="up" aria-label="Đưa ' + reorderTitle + ' lên"' +
                        (!canReorder || activeIndex === 0 ? ' disabled' : '') + '><i class="fas fa-arrow-up" aria-hidden="true"></i></button>' +
                        '<button type="button" class="service-order-button" data-service-move="down" aria-label="Đưa ' + reorderTitle + ' xuống"' +
                        (!canReorder || activeIndex === activeIds.length - 1 ? ' disabled' : '') + '><i class="fas fa-arrow-down" aria-hidden="true"></i></button></div>'
                    : '';
                return '<tr data-id="' + Number(item.ServiceId) + '"><td class="service-position">' +
                    escape(item.Position || '—') + reorderControls + '</td>' +
                    '<td class="text-center">' + (icon ? '<img class="service-thumbnail" src="' + escape(icon) + '" alt="Ảnh đại diện" loading="lazy" />' : '<i class="far fa-image text-muted" aria-label="Chưa có ảnh"></i>') + '</td>' +
                    '<td class="service-name"><button type="button" class="service-title-view" data-view="' + Number(item.ServiceId) + '" title="Xem chi tiết dịch vụ">' + escape(item.Title) + '</button>' + (item.Status === 'HIDDEN' ? '<small class="d-block text-muted">Đang ẩn</small>' : '') + '</td>' +
                    '<td><div class="service-summary">' + escape(plain(item.Description)) + '</div></td><td><div class="service-summary">' + escape(plain(item.Content)) + '</div></td><td><div class="service-summary service-detail-text">' + escape(plain(item.DetailContent)) + '</div></td>' +
                    '<td class="service-hotline">' + escape(item.Hotline || '—') + '</td><td class="service-zalo">' + escape(item.Zalo || '—') + '</td><td class="service-created-date">' + escape(date(item.CreatedDate)) + '</td><td>' + escape(item.CreatedBy || '—') + '</td><td>' + buttons(item) + '</td></tr>';
            }).join('') : '<tr><td colspan="11" class="service-empty"><i class="far fa-folder-open fa-2x mb-3 d-block"></i>Chưa có dịch vụ để hiển thị.</td></tr>');
            $('#service-count').text(total + ' dịch vụ');
        }
        async function load() {
            const version = ++requestId;
            loading = true;
            $('#service-count').text('Đang tải danh sách dịch vụ…');
            $('#service-rows').html('<tr><td colspan="11" class="service-empty" role="status">Đang tải danh sách dịch vụ…</td></tr>');
            try {
                const services = [];
                const ids = new Set();
                let expectedTotal = null;
                let pageIndex = 1;
                do {
                    const data = await request('GetList', { Keyword: '', ActionType: 'ALL', Status: 'ALL', PageIndex: pageIndex, PageSize: pageSize });
                    if (version !== requestId) { return; }
                    if (!data || !Array.isArray(data.Services) || !Number.isInteger(data.TotalRecords) || data.TotalRecords < 0 ||
                        (expectedTotal !== null && data.TotalRecords !== expectedTotal)) {
                        throw new Error('Danh sách dịch vụ đã thay đổi trong lúc tải. Vui lòng thử lại.');
                    }
                    expectedTotal = data.TotalRecords;
                    if (!data.Services.length && services.length < expectedTotal) {
                        throw new Error('Không tải đủ danh sách dịch vụ. Vui lòng thử lại.');
                    }
                    for (const item of data.Services) {
                        if (!item.ServiceId || ids.has(item.ServiceId)) {
                            throw new Error('Danh sách dịch vụ đã thay đổi trong lúc tải. Vui lòng thử lại.');
                        }
                        ids.add(item.ServiceId);
                        services.push(item);
                    }
                    pageIndex++;
                } while (services.length < expectedTotal);
                if (services.length !== expectedTotal) {
                    throw new Error('Không tải đủ danh sách dịch vụ. Vui lòng thử lại.');
                }
                rows = services;
                total = expectedTotal;
                loading = false; render();
            } catch (error) {
                if (version !== requestId) { return; }
                rows = []; total = 0; loading = false; render();
                $('#service-rows').html('<tr><td colspan="11" class="service-empty">' + escape(errorText(error)) + ' <button id="service-retry" class="btn btn-default btn-sm">Thử lại</button></td></tr>');
            }
        }
        async function open(id, readOnly) {
            if (reordering || loading || saving || uploading) {
                return;
            }
            const version = ++editVersion;
            try {
                const item = id ? (await request('GetDetail', { ServiceId: id })).ServiceInfo : { ServiceId: 0, ActionType: 'CONSULT_FORM', HasRegister: true };
                if (version !== editVersion) { return; }
                if (uploads) { uploads.discardAll(); uploads = null; }
                if (!item) { throw new Error('Dịch vụ không còn tồn tại. Vui lòng tải lại danh sách.'); }
                originalItem = item;
                form.reset();
                for (const field of form.elements) {
                    if (!field.name) { continue; }
                    if (field.type === 'checkbox') { field.checked = !!item[field.name]; } else { field.value = item[field.name] ?? ''; }
                }
                const detailEditor = $('#service-detail');
                if (typeof detailEditor.summernote === 'function') {
                    detailEditor.summernote({
                        lang: 'vi-VN', height: 240, minHeight: 160, dialogsInBody: true,
                        placeholder: 'Nhập nội dung chi tiết dịch vụ...',
                        fontNames: ['Times New Roman', 'Arial', 'Arial Black', 'Comic Sans MS', 'Courier New', 'Georgia', 'Impact', 'Tahoma', 'Verdana'],
                        fontNamesIgnoreCheck: ['Times New Roman'],
                        fontSizes: ['8', '9', '10', '11', '12', '14', '16', '18', '20', '24', '28', '32', '36', '48', '64', '72'],
                        toolbar: [
                            ['style', ['style']], ['font', ['bold', 'underline', 'clear']],
                            ['fontname', ['fontname']], ['fontsize', ['fontsize']], ['height', ['height']],
                            ['color', ['color']], ['para', ['ul', 'ol', 'paragraph']], ['table', ['table']],
                            ['insert', ['link', 'picture', 'video']], ['view', ['fullscreen', 'codeview', 'help']]
                        ]
                    });
                    const detail = item.DetailContent ?? '';
                    // The service sanitizes this HTML; retain line breaks in older text-only records.
                    detailEditor.summernote('code', /<[a-z][^>]*>/i.test(detail) ? detail : detail.replace(/\r\n|\r|\n/g, '<br>'));
                    initialDetailHtml = detailEditor.summernote('code');
                    detailEditor.summernote(readOnly ? 'disable' : 'enable');
                }
                $('#service-fields').prop('disabled', readOnly);
                $('#service-save').toggle(!readOnly).prop('disabled', false);
                $('#service-form-error').addClass('d-none');
                $('#service-file').val(''); $('#service-file-name').text('Chưa chọn file nào');
                preview(item.Icon);
                ['hotline', 'zalo'].forEach(name => {
                    const enabled = !!$('#service-' + name).val();
                    $('#service-enable-' + name).prop('checked', enabled);
                    $('#service-' + name).toggle(enabled);
                });
                $('#service-modal-title-text').text(readOnly ? 'Chi tiết dịch vụ hệ thống' : id ? 'Chỉnh sửa dịch vụ hệ thống' : 'Thêm mới dịch vụ hệ thống');
                $('#service-modal').modal('show');
            } catch (error) { notice(errorText(error), true); }
        }
        function preview(url) { const safe = imageUrl(url); $('#service-image-preview').attr('src', safe || '').toggleClass('d-none', !safe); }
        $('#service-enable-hotline, #service-enable-zalo').on('change', function () {
            const input = $('#' + this.id.replace('enable-', ''));
            input.toggle(this.checked);
            if (this.checked) { input.trigger('focus'); }
        });
        $('#service-icon').on('change', function () { preview(this.value); if (uploads) { uploads.discardExcept([this.value]); } });
        $('#service-upload').on('click', () => $('#service-file').trigger('click'));
        $('#service-file').on('change', async function () {
            const file = this.files[0]; if (!file) { return; }
            if (!/\.(png|jpe?g)$/i.test(file.name) || file.size > 5 * 1024 * 1024) { modalError('#service-form-error', new Error('Chọn ảnh JPG, JPEG hoặc PNG không quá 5 MB.')); this.value = ''; return; }
            uploading = true; $('#service-save, #service-upload').prop('disabled', true);
            $('#service-file-name').text('Đang tải ảnh…');
            try {
                if (!uploads) {
                    uploads = new window.ContentMediaUploads(api.replace(/SiteService\/$/, 'ContentMedia/Discard'), 'SiteService', token, successCode);
                }
                const activeUploads = uploads, version = editVersion;
                const data = new FormData(); data.append('File', file); data.append('FilePath', 'SiteService');
                const result = await $.ajax({ url: api.replace(/SiteService\/$/, 'ContentMedia/Upload'), type: 'POST', data, processData: false, contentType: false, headers: { 'X-CSRF-TOKEN': token } });
                activeUploads.recover(result);
                if (!result || result.ResponseCode !== successCode || !result.Extend) { throw new Error(result?.Description || 'Không thể tải ảnh.'); }
                activeUploads.track(result.Extend);
                if (version !== editVersion) { activeUploads.discard(result.Extend); return; }
                activeUploads.discardExcept([result.Extend]);

                $('#service-icon').val(result.Extend); preview(result.Extend); $('#service-file-name').text(file.name); $('#service-form-error').addClass('d-none');
            } catch (error) { if (uploads) { uploads.recover(error?.responseJSON); } $('#service-file-name').text('Tải ảnh chưa thành công'); modalError('#service-form-error', error); }
            finally { uploading = false; $('#service-save, #service-upload').prop('disabled', false); }
        });
        $('#service-form').on('submit', async function (event) {
            event.preventDefault(); if (saving || uploading || !form.reportValidity()) { return; }
            if (typeof summernoteImageUploadCount !== 'undefined' && summernoteImageUploadCount > 0) {
                modalError('#service-form-error', new Error('Vui lòng đợi ảnh trong nội dung chi tiết tải lên xong trước khi lưu.'));
                return;
            }
            const data = {};
            for (const field of form.elements) {
                if (!field.name) { continue; }
                data[field.name] = field.type === 'checkbox' ? field.checked : field.value;
                if (field.type !== 'checkbox' && field.value === '' && originalItem?.[field.name] === null) {
                    data[field.name] = null;
                }
            }
            const detailEditor = $('#service-detail');
            if (typeof detailEditor.summernote === 'function' && detailEditor.data('summernote')) {
                if (detailEditor.summernote('codeview.isActivated')) { detailEditor.summernote('codeview.deactivate'); }
                const html = detailEditor.summernote('code');
                if (html === initialDetailHtml) {
                    if (originalItem && Object.prototype.hasOwnProperty.call(originalItem, 'DetailContent')) { data.DetailContent = originalItem.DetailContent; }
                } else {
                    data.DetailContent = detailEditor.summernote('isEmpty') ? '' : html;
                }
            }
            data.ServiceId = Number(data.ServiceId);
            // Preserve legacy navigation data while the API/SP contract still includes these fields.
            data.ActionType = originalItem ? originalItem.ActionType : 'CONSULT_FORM';
            data.LinkCta = originalItem?.LinkCta ?? null;
            if (!$('#service-enable-hotline').prop('checked')) { data.Hotline = ''; }
            if (!$('#service-enable-zalo').prop('checked')) { data.Zalo = ''; }
            if (!data.Title.trim()) { modalError('#service-form-error', new Error('Vui lòng nhập tên dịch vụ.')); return; }
            saving = true; $('#service-save').prop('disabled', true);
            try { await request(data.ServiceId ? 'Update' : 'Insert', data, 'POST'); saving = false; if (uploads) { uploads.keep([data.Icon]); } $('#service-modal').modal('hide'); notice('Đã lưu dịch vụ.'); await load(); }
            catch (error) { modalError('#service-form-error', error); }
            finally { saving = false; $('#service-save').prop('disabled', false); }
        });
        $('#service-modal').on('hide.bs.modal', event => {
            if (saving || uploading || (typeof summernoteImageUploadCount !== 'undefined' && summernoteImageUploadCount > 0)) { event.preventDefault(); }
        }).on('shown.bs.modal', () => $('#service-title').trigger('focus'))
            .on('hidden.bs.modal', () => {
                const detailEditor = $('#service-detail');
                if (typeof detailEditor.summernote === 'function' && detailEditor.data('summernote')) {
                    if (detailEditor.summernote('fullscreen.isFullscreen')) { detailEditor.summernote('fullscreen.toggle'); }
                    detailEditor.summernote('destroy');
                }
                initialDetailHtml = null;
                editVersion++;
                if (uploads) { uploads.discardAll(); uploads = null; }
            });
        $('#service-add').on('click', () => open(0, false));
        root.on('click', '#service-retry', load).on('click', '[data-view]', function () { open(Number(this.dataset.view), true); }).on('click', '[data-edit]', function () { open(Number(this.dataset.edit), false); });
        root.on('click', '[data-delete]', async function () {
            if (reordering || loading) {
                return;
            }
            const button = $(this), id = Number(this.dataset.delete), item = rows.find(row => row.ServiceId === id);
            if (!item) { return; }
            const answer = await Swal.fire({ title: 'Xóa dịch vụ?', text: 'Bạn có chắc muốn xóa “' + item.Title + '”?', icon: 'warning', showCancelButton: true, confirmButtonText: 'Xóa dịch vụ', cancelButtonText: 'Hủy', confirmButtonColor: '#dc2626' });
            if (!answer.isConfirmed) { return; }
            button.prop('disabled', true);
            try { await request('Delete', { ServiceId: id }, 'POST'); notice('Đã xóa dịch vụ.'); await load(); }
            catch (error) { notice(errorText(error), true); button.prop('disabled', false); }
        });
        async function saveOrder(serviceId, direction) {
            if (reordering || loading || saving || uploading) {
                return;
            }
            reordering = true;
            $('#service-add, #service-rows button').prop('disabled', true);
            $('#service-rows').attr('aria-busy', 'true');
            if (sortable) {
                sortable.option('disabled', true);
            }
            try {
                const ids = $('#service-rows tr').map(function () { return Number(this.dataset.id); }).get();
                const active = ids.map(id => rows.find(item => item.ServiceId === id)).filter(item => item && item.Status === 'ACTIVE');
                if (!active.length || active.length > 10) {
                    throw new Error('Chỉ có thể sắp xếp tối đa 10 dịch vụ đang hiển thị.');
                }
                await request('BatchReorder', {
                    Items: active.map((item, index) => ({ ServiceId: item.ServiceId, Position: index + 1 }))
                }, 'POST');
                notice('Đã cập nhật thứ tự hiển thị.');
            } catch (error) {
                notice(errorText(error), true);
            } finally {
                await load();
                reordering = false;
                $('#service-add').prop('disabled', false);
                $('#service-rows').attr('aria-busy', 'false');
                if (sortable) {
                    sortable.option('disabled', false);
                }
                if (serviceId) {
                    const row = $('#service-rows tr[data-id="' + serviceId + '"]');
                    const button = row.find('[data-service-move="' + direction + '"]:not(:disabled)')[0];
                    const focusTarget = button || row.find('.service-title-view')[0] || $('#service-retry')[0];
                    if (focusTarget) {
                        focusTarget.focus();
                    }
                }
            }
        }
        root.on('click', '[data-service-move]', async function () {
            if (!canUpdate || reordering || loading || saving || uploading || this.disabled) {
                return;
            }
            const direction = this.dataset.serviceMove;
            if (direction !== 'up' && direction !== 'down') {
                return;
            }
            const row = $(this).closest('tr');
            const serviceId = Number(row.attr('data-id'));
            const activeRows = $('#service-rows tr').filter(function () {
                return rows.some(item => item.ServiceId === Number(this.dataset.id) && item.Status === 'ACTIVE');
            });
            const index = activeRows.index(row);
            const targetIndex = index + (direction === 'up' ? -1 : 1);
            if (index < 0 || targetIndex < 0 || targetIndex >= activeRows.length || activeRows.length > 10) {
                return;
            }
            const target = activeRows.eq(targetIndex);
            if (direction === 'up') {
                row.insertBefore(target);
            }
            else {
                row.insertAfter(target);
            }
            await saveOrder(serviceId, direction);
        });
        if (canUpdate && window.Sortable) {
            sortable = Sortable.create(document.getElementById('service-rows'), {
                handle: '.service-drag', animation: 150,
                onEnd: async function (event) {
                    if (event.oldIndex === event.newIndex) {
                        return;
                    }
                    await saveOrder();
                }
            });
        }
        load();
    });
})(jQuery);
