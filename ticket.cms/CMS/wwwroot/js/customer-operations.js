'use strict';
(function () {
    let saving = false, page = 1, readVersion = 0, historyVersion = 0;
    const base = UrlRoot + 'User/';
    function showError(message) {
        $('#customerError').text(message || 'Không thể xử lý yêu cầu.').prop('hidden', false);
    }
    async function loadCustomers(nextPage) {
        page = nextPage || 1;
        const version = ++readVersion;
        $('#customerError').prop('hidden', true);
        try {
            const html = await $.get(base + 'UserManager_Partial', $('#customerFilters').serialize() + '&pageIndex=' + page);
            if (version === readVersion) $('#customerList').html(html);
        } catch (_) {
            if (version === readVersion) showError('Không tải được danh sách khách hàng. Hãy thử lại.');
        }
    }
    async function loadHistory(nextPage) {
        const version = ++historyVersion;
        try {
            const html = await $.get(base + 'UserManager_OrderHistoryPartial', { userId: $('#customerInfo').data('user-id'), status: $('#historyStatus').val(), pageIndex: nextPage || 1 });
            if (version === historyVersion) $('#customerHistory').html(html);
        } catch (_) {
            if (version === historyVersion) showError('Không tải được lịch sử đơn hàng.');
        }
    }
    // The existing history partial uses this pagination callback.
    window.loadOrderHistoryPage = loadHistory;
    $(document).on('submit', '#customerFilters', function (event) { event.preventDefault(); loadCustomers(1); });
    $(document).on('submit', '#customerHistoryFilters', function (event) { event.preventDefault(); loadHistory(1); });
    $(document).on('click', 'button[data-customer-page]', function () { loadCustomers(Number(this.dataset.customerPage)); });
    $(document).on('submit', '#customerForm', async function (event) {
        event.preventDefault();
        if (saving || !this.reportValidity()) return;
        const password = $('#Password').val() || '';
        if (password !== ($('#ConfirmPassword').val() || '')) { showError('Mật khẩu nhập lại không khớp.'); return; }
        const data = $(this).serialize(), action = this.dataset.action;
        saving = true;
        $('#customerSave').prop('disabled', true);
        $('#customerError').prop('hidden', true);
        try {
            const result = await $.post(base + action, data);
            if (!result || result.ResponseCode !== 1) { showError(result?.Description); return; }
            window.location.assign(base + 'UserManager');
        } catch (_) { showError('Lưu thất bại. Dữ liệu nhập được giữ lại để kiểm tra và thử lại.'); }
        finally { saving = false; $('#customerSave').prop('disabled', false); }
    });
    $(document).on('click', '[data-customer-action]', async function () {
        if (saving) return;
        saving = true;
        const action = this.dataset.customerAction, id = Number(this.dataset.id);
        let route, data, json = false;
        $('#customerError').prop('hidden', true);
        try {
            if (action === 'status') {
                const status = Number(this.dataset.status);
                const answer = await Swal.fire({ title: status === 1 ? 'Mở khóa khách hàng?' : 'Khóa khách hàng?', icon: 'question', showCancelButton: true, confirmButtonText: 'Xác nhận', cancelButtonText: 'Hủy' });
                if (!answer.isConfirmed) return;
                route = 'ChangeStatus'; data = { UserId: id, UserStatus: status };
            } else if (action === 'delete') {
                const answer = await Swal.fire({ title: 'Xóa khách hàng', text: 'Nhập lý do xóa. Lịch sử đơn và vé được giữ lại.', input: 'text', inputAttributes: { maxlength: 255 }, showCancelButton: true, confirmButtonText: 'Xóa', cancelButtonText: 'Hủy', inputValidator: value => value.trim() ? undefined : 'Cần nhập lý do xóa.' });
                if (!answer.isConfirmed) return;
                route = 'Delete'; data = { UserId: id, Reason: answer.value.trim() };
            } else if (action === 'reset') {
                const answer = await Swal.fire({ title: 'Đổi mật khẩu khách hàng', html: '<input id="customerNewPassword" class="swal2-input" type="password" minlength="6" maxlength="128" autocomplete="new-password" placeholder="Mật khẩu mới"><input id="customerConfirmPassword" class="swal2-input" type="password" maxlength="128" autocomplete="new-password" placeholder="Nhập lại mật khẩu">', showCancelButton: true, confirmButtonText: 'Lưu', cancelButtonText: 'Hủy', preConfirm: () => {
                    const password = document.getElementById('customerNewPassword').value, confirm = document.getElementById('customerConfirmPassword').value;
                    if (password.length < 6 || password.length > 128 || password !== confirm) { Swal.showValidationMessage('Mật khẩu cần từ 6 đến 128 ký tự và nhập lại trùng khớp.'); return false; }
                    return password;
                } });
                if (!answer.isConfirmed) return;
                route = 'ResetPassword'; data = { UserId: id, NewPassword: answer.value, ConfirmPassword: answer.value };
            } else if (action === 'batch') {
                const ids = $('.customer-select:checked').map(function () { return Number(this.value); }).get();
                if (!ids.length) { showError('Chọn ít nhất một khách hàng.'); return; }
                const answer = await Swal.fire({ title: 'Hạn mức vé mỗi đơn', input: 'number', inputAttributes: { min: 1, max: 2147483647, step: 1 }, showCancelButton: true, confirmButtonText: 'Lưu', cancelButtonText: 'Hủy', inputValidator: value => Number.isInteger(Number(value)) && Number(value) > 0 && Number(value) <= 2147483647 ? undefined : 'Nhập số nguyên dương.' });
                if (!answer.isConfirmed) return;
                route = 'BatchUpdateLimit'; data = { UserIds: ids, MaxTicketPerOrder: Number(answer.value) }; json = true;
            } else { return; }
            const result = await $.ajax({ url: base + 'UserManager_' + route, type: 'POST', data: json ? JSON.stringify(data) : data, contentType: json ? 'application/json; charset=utf-8' : 'application/x-www-form-urlencoded; charset=UTF-8' });
            if (!result || result.ResponseCode !== 1) { showError(result?.Description); return; }
            await loadCustomers(page);
        } catch (_) { showError('Thao tác thất bại. Hãy kiểm tra lại dữ liệu trước khi thử lại.'); }
        finally { saving = false; }
    });
    if ($('#localCustomerManager').length) loadCustomers(1);
    if ($('#customerInfo').length) loadHistory(1);
}());
