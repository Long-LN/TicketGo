(function ($) {
    'use strict';
    $(function () {
        const root = $('#business-sector-page');
        if (!root.length) { return; }
        const api = root.attr('data-api');
        const successCode = Number(root.attr('data-success-code'));
        const canUpdate = root.attr('data-update') === 'true';
        const canDelete = root.attr('data-delete') === 'true';
        const token = root.find('[name="__RequestVerificationToken"]').val();
        const form = document.getElementById('sector-form');
        let previewUrl = null;
        let originalItem = null;
        let uploads = null;
        let previewVersion = 0;
        let saving = false, validating = false, loading = false, deleting = false;
        let page = 1, total = 0, requestVersion = 0, editVersion = 0, rows = [];
        const pageSize = 20;
        const escape = value => $('<span>').text(value == null ? '' : String(value)).html().replace(/"/g, '&quot;').replace(/'/g, '&#39;');
        function safeUrl(value) {
            if (!value || /[\\\x00-\x1f\x7f]/.test(value) || /%5c/i.test(value)) { return ''; }
            if (value.startsWith('/') && !value.startsWith('//') && !/^\/%2f/i.test(value)) { return value; }
            try {
                const url = new URL(value);
                const localMedia = window.TicketLocal === true && url.protocol === 'http:' && url.origin === window.TicketLocalMediaOrigin;
                return (url.protocol === 'https:' || localMedia) && !url.username && !url.password ? value : '';
            }
            catch (_) { return ''; }
        }
        function errorText(xhr) {
            return xhr?.responseJSON?.Description || xhr?.message ||
                (xhr?.status === 403 ? 'Bạn không có quyền thực hiện thao tác này.' :
                    xhr?.status === 401 ? 'Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.' : 'Không thể kết nối máy chủ. Vui lòng thử lại.');
        }
        async function request(action, data, method) {
            const response = await $.ajax({ url: api + action, type: method || 'GET',
                data: method === 'POST' ? JSON.stringify(data) : data,
                contentType: method === 'POST' ? 'application/json' : undefined,
                headers: { 'X-CSRF-TOKEN': token }, dataType: 'json' });
            if (!response || response.ResponseCode !== successCode) { throw new Error(response?.Description || 'Thao tác chưa thành công.'); }
            return response.Data;
        }
        function pagination() {
            $('#sector-count').text(total + ' lĩnh vực');
            $('#sector-page-number').text('Trang ' + page + ' / ' + Math.max(1, Math.ceil(total / pageSize)));
            $('#sector-prev').prop('disabled', loading || page <= 1);
            $('#sector-next').prop('disabled', loading || page * pageSize >= total);
        }
        function notice(message, failed) {
            $('#sector-notice').empty().append($('<div>').addClass('alert ' + (failed ? 'alert-danger' : 'alert-success')).text(message));
        }
        async function load() {
            const version = ++requestVersion;
            loading = true;
            pagination();
            $('#sector-rows').html('<tr><td colspan="9" class="sector-empty" role="status">Đang tải lĩnh vực hoạt động…</td></tr>');
            try {
                const data = await request('GetList', { Status: 'ALL', PageIndex: page, PageSize: pageSize });
                if (version !== requestVersion) { return; }
                rows = data.Sectors || [];
                total = data.TotalRecords || 0;
                if (!rows.length && page > 1) { page--; return load(); }
                $('#sector-rows').html(rows.length ? rows.map((item, index) => {
                    const icon = safeUrl(item.Icon), link = safeUrl((item.LinkCta || '').trim());
                    const date = new Date(item.CreatedDate);
                    const id = Number(item.SectorId);
                    const actions = '<div class="sector-actions">' +
                        (canUpdate ? '<button type="button" class="btn cms-table-action cms-action-edit" data-edit="' + id + '" aria-label="Sửa ' + escape(item.Title) + '"><i class="fas fa-pen" aria-hidden="true"></i> Sửa</button>' : '') +
                        (canDelete ? '<button type="button" class="btn cms-table-action cms-action-delete" data-delete="' + id + '" aria-label="Xóa ' + escape(item.Title) + '"><i class="fas fa-trash" aria-hidden="true"></i> Xóa</button>' : '') + '</div>';
                    return '<tr><td>' + ((page - 1) * pageSize + index + 1) + '</td><td>' + escape(item.Position ?? '—') + '</td>' +
                        '<td>' + (icon ? '<img class="sector-thumb" src="' + escape(icon) + '" alt="Ảnh đại diện" loading="lazy" />' : '—') + '</td>' +
                        '<td class="sector-title">' + escape(item.Title) + '</td><td><div class="sector-summary">' + escape(item.Description) + '</div></td>' +
                        '<td>' + (link ? '<a class="sector-link" href="' + escape(link) + '" target="_blank" rel="noopener noreferrer">Xem chi tiết</a>' : '—') + '</td>' +
                        '<td>' + (item.CreatedDate && !isNaN(date) ? escape(date.toLocaleDateString('vi-VN')) : '—') + '</td>' +
                        '<td>' + escape(item.CreatedBy || '—') + '</td><td>' + (canUpdate || canDelete ? actions : '—') + '</td></tr>';
                }).join('') : '<tr><td colspan="9" class="sector-empty">Chưa có dữ liệu lĩnh vực hoạt động.</td></tr>');
            } catch (ex) {
                if (version !== requestVersion) { return; }
                $('#sector-rows').html('<tr><td colspan="9" class="sector-empty">' + escape(errorText(ex)) +
                    ' <button type="button" id="sector-retry" class="btn btn-default btn-sm">Thử lại</button></td></tr>');
            } finally { if (version === requestVersion) { loading = false; pagination(); } }
        }

        function clearPreview() {
            if (previewUrl) { URL.revokeObjectURL(previewUrl); }
            previewUrl = null;
            $('#sector-preview').removeAttr('src').addClass('d-none');
        }
        function error(message) {
            $('#sector-form-error').text(message).removeClass('d-none');
            $('#sector-modal .modal-body').scrollTop(0);
        }
        function openNew() {
            if (saving || validating) { return; }
            editVersion++;
            previewVersion++;
            if (uploads) { uploads.discardAll(); uploads = null; }
            originalItem = null;
            form.reset();
            clearPreview();
            $('#sector-form [name="SectorId"]').val('0');
            $('#sector-icon, #sector-file').val('');
            $('#sector-modal-title-text').text('Thêm mới lĩnh vực hoạt động');
            $('#sector-form-error').empty().addClass('d-none');
            $('#sector-file-name').text('Chưa chọn file nào');
            $('#sector-modal').modal('show');
        }
        async function openEdit(id) {
            if (saving || validating || !Number.isInteger(id) || id <= 0) { return; }
            const version = ++editVersion;
            try {
                const data = await request('GetDetail', { SectorId: id });
                if (version !== editVersion) { return; }
                const item = data?.SectorInfo;
                if (!item) { throw new Error('Lĩnh vực không còn tồn tại. Vui lòng tải lại danh sách.'); }
                previewVersion++;
                if (uploads) { uploads.discardAll(); uploads = null; }
                originalItem = item;
                form.reset();
                clearPreview();
                $('#sector-form [name="SectorId"]').val(String(item.SectorId));
                $('#sector-position').val(item.Position ?? '');
                $('#sector-title').val(item.Title || '');
                $('#sector-description').val(item.Description || '');
                $('#sector-link').val(item.LinkCta || '');
                $('#sector-icon').val(item.Icon || '');
                $('#sector-file').val('');
                const image = safeUrl(item.Icon);
                $('#sector-preview').attr('src', image || '').toggleClass('d-none', !image);
                $('#sector-file-name').text(image ? 'Ảnh hiện tại' : 'Chưa có ảnh');
                $('#sector-modal-title-text').text('Sửa lĩnh vực hoạt động');
                $('#sector-form-error').empty().addClass('d-none');
                $('#sector-modal').modal('show');
            } catch (ex) { if (version === editVersion) { notice(errorText(ex), true); } }
        }
        $('#sector-add').on('click', openNew);
        $('#sector-modal').on('shown.bs.modal', function () { $('#sector-title').trigger('focus'); });
        $('#sector-modal').on('hide.bs.modal', function (event) { if (saving || validating) { event.preventDefault(); } });
        $('#sector-modal').on('hidden.bs.modal', function () {
            previewVersion++;
            if (uploads) { uploads.discardAll(); uploads = null; }
            clearPreview();
        });
        $('#sector-upload').on('click', function () { $('#sector-file').trigger('click'); });
        $('#sector-file').on('change', async function () {
            const version = ++previewVersion;
            const file = this.files[0];
            if (!file) { return; }
            clearPreview();
            if (uploads) { uploads.discardAll(); }
            $('#sector-icon').val('');
            $('#sector-form-error').empty().addClass('d-none');
            validating = true;
            $('#sector-save, #sector-upload').prop('disabled', true);
            try {
                if (!/\.(jpe?g|png)$/i.test(file.name) || !file.size || file.size > 5 * 1024 * 1024)
                    { throw new Error('Chọn ảnh JPG, JPEG hoặc PNG không quá 5 MB.'); }
                const bytes = new Uint8Array(await file.slice(0, 8).arrayBuffer());
                if (version !== previewVersion) { return; }
                const jpeg = bytes[0] === 255 && bytes[1] === 216 && bytes[2] === 255;
                const png = [137, 80, 78, 71, 13, 10, 26, 10].every((value, index) => bytes[index] === value);
                if (!jpeg && !png) { throw new Error('Nội dung tệp không phải ảnh JPG hoặc PNG hợp lệ.'); }
                previewUrl = URL.createObjectURL(file);
                $('#sector-preview').attr('src', previewUrl).removeClass('d-none');
                $('#sector-file-name').text(file.name);
            } catch (ex) {
                if (version !== previewVersion) { return; }
                this.value = '';
                $('#sector-file-name').text('Chưa chọn ảnh hợp lệ.');
                error(ex.message || 'Không thể đọc tệp ảnh.');
            } finally {
                if (version === previewVersion) {
                    validating = false;
                    $('#sector-save, #sector-upload').prop('disabled', false);
                }
            }
        });
        $('#sector-preview').on('error', function () {
            if (!previewUrl) {
                $('#sector-preview').addClass('d-none');
                $('#sector-file-name').text('Không thể hiển thị ảnh hiện tại.');
                return;
            }
            clearPreview();
            $('#sector-file').val('');
            $('#sector-icon').val('');
            $('#sector-file-name').text('Chưa chọn ảnh hợp lệ.');
            error('Không thể hiển thị ảnh này. Vui lòng chọn ảnh khác.');
        });
        $(form).on('submit', async function (event) {
            event.preventDefault();
            if (saving || validating || !form.reportValidity()) { return; }
            const title = $('#sector-title').val();
            const link = $('#sector-link').val();
            const position = Number($('#sector-position').val());
            const sectorId = Number($('#sector-form [name="SectorId"]').val());
            const file = document.getElementById('sector-file').files[0];
            if (!Number.isInteger(sectorId) || sectorId < 0) { error('Mã lĩnh vực hoạt động không hợp lệ.'); return; }
            if (!title.trim() || title.length > 100) { error('Tiêu đề phải có từ 1 đến 100 ký tự.'); return; }
            if (!Number.isInteger(position) || position < 1 || position > 10) { error('Vị trí phải từ 1 đến 10.'); return; }
            if (link.trim() && !safeUrl(link.trim())) { error('Link CTA phải là đường dẫn nội bộ hoặc URL HTTPS.'); return; }
            if (!file && !$('#sector-icon').val()) { error('Vui lòng chọn ảnh đại diện.'); return; }
            saving = true;
            let saved = false;
            $(form).find('input, textarea, button').prop('disabled', true);
            $('#sector-save').text('Đang lưu…');
            $('#sector-form-error').addClass('d-none');
            try {
                // Keep the uploaded URL when saving fails, so a retry does not upload again.
                if (!$('#sector-icon').val()) {
                    const upload = new FormData();
                    upload.append('File', file);
                    upload.append('FilePath', 'BusinessSector');
                    if (!uploads) {
                        uploads = new window.ContentMediaUploads(api.replace(/BusinessSector\/$/, 'ContentMedia/Discard'), 'BusinessSector', token, successCode);
                    }
                    const result = await $.ajax({ url: root.attr('data-upload'), type: 'POST', data: upload,
                        processData: false, contentType: false, dataType: 'json', headers: { 'X-CSRF-TOKEN': token } });
                    uploads.recover(result);
                    if (!result || result.ResponseCode !== successCode || !safeUrl(result.Extend))
                        { throw new Error(result?.Description || 'Không thể tải ảnh đại diện.'); }
                    uploads.track(result.Extend);
                    $('#sector-icon').val(result.Extend);
                }
                const description = $('#sector-description').val();
                const payload = { Title: title, Position: position,
                    Description: description === '' && originalItem?.Description === null ? null : description,
                    LinkCta: link === '' && originalItem?.LinkCta === null ? null : link, Icon: $('#sector-icon').val() };
                if (sectorId) { payload.SectorId = sectorId; }
                await request(sectorId ? 'Update' : 'Insert', payload, 'POST');
                saving = false;
                if (uploads) { uploads.keep([payload.Icon]); }
                $('#sector-modal').modal('hide');
                notice(sectorId ? 'Đã cập nhật lĩnh vực hoạt động.' : 'Đã thêm lĩnh vực hoạt động.');
                if (!sectorId) { page = 1; }
                saved = true;
            } catch (ex) { error(errorText(ex)); }
            finally {
                saving = false;
                $(form).find('input, textarea, button').prop('disabled', false);
                $('#sector-save').text('Lưu lĩnh vực');
            }
            if (saved) { await load(); }
        });
        root.on('click', '#sector-retry', function () { if (!loading) { load(); } });
        root.on('click', '[data-edit]', function () { if (canUpdate) { return openEdit(Number(this.dataset.edit)); } });
        root.on('click', '[data-delete]', async function () {
            if (!canDelete || saving || deleting) { return; }
            const button = $(this), id = Number(this.dataset.delete);
            if (!Number.isInteger(id) || id <= 0) { return; }
            const item = rows.find(row => row.SectorId === id);
            if (!item) { return; }
            deleting = true;
            try {
                const confirmed = window.Swal
                    ? (await window.Swal.fire({ title: 'Xóa lĩnh vực hoạt động?', text: 'Bạn có chắc muốn xóa “' + item.Title + '”?',
                        icon: 'warning', showCancelButton: true, confirmButtonText: 'Xóa', cancelButtonText: 'Hủy', confirmButtonColor: '#dc2626' })).isConfirmed
                    : window.confirm('Xóa lĩnh vực hoạt động “' + item.Title + '”?');
                if (!confirmed) { return; }
                button.prop('disabled', true);
                await request('Delete', { SectorId: id }, 'POST');
                notice('Đã xóa lĩnh vực hoạt động.');
                await load();
            } catch (ex) { notice(errorText(ex), true); }
            finally { deleting = false; button.prop('disabled', false); }
        });
        $('#sector-prev').on('click', function () { if (!loading && page > 1) { page--; load(); } });
        $('#sector-next').on('click', function () { if (!loading && page * pageSize < total) { page++; load(); } });
        load();
    });
})(jQuery);
