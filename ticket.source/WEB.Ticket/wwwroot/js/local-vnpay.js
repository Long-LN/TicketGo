(() => {
    'use strict';
    const root = document.getElementById('localOrders');
    const panel = document.getElementById('localVnpay');
    if (!root || !panel || root.dataset.vnpayEnabled !== 'true' || !root.dataset.orderId) return;
    const details = document.getElementById('localVnpayDetails');
    const status = document.getElementById('localVnpayStatus');
    const prepare = document.getElementById('localVnpayPrepare');
    const csrf = root.querySelector('[name="__RequestVerificationToken"]').value;
    const path = '/dat-ve/local/orders/' + encodeURIComponent(root.dataset.orderId) + '/vnpay';
    const states = { CREATED_OFFLINE: 'Đã chuẩn bị lần thử', VERIFIED_OFFLINE: 'Đã kiểm tra biên nhận thử thành công', NOT_SUCCESSFUL_OFFLINE: 'Lần thử không thành công', REVIEW_OFFLINE: 'Biên nhận thử cần đối chiếu' };
    let order = null, attempt = null, pending = null, reading = false, writing = false;
    function render() {
        details.replaceChildren();
        const add = text => { const node = document.createElement('p'); node.textContent = text; details.append(node); };
        if (attempt) {
            add(attempt.AutoIssueEnabled ? 'Tự động phát hành vé thử khi callback hợp lệ, không thu tiền.' : 'Lần thử chỉ ghi biên nhận, không phát hành vé tự động.');
            if (attempt.OrderStatus === 'CONFIRMED_LOCAL' && attempt.ConfirmationSource === 'VNPAY_OFFLINE_AUTO') add('Đã tự động phát hành vé thử. Xem QR/PDF tại đơn này.');
            add('Mã lần thử: ' + attempt.TxnRef);
            add((states[attempt.State] || 'Chưa xác định trạng thái thử') + (attempt.IsExpired ? ' · Đã hết hạn thử' : ''));
            add('Số tiền thử: ' + attempt.AmountVnd.toLocaleString('vi-VN') + ' đ · Biên nhận: ' + attempt.ReceiptCount);
            for (const receipt of attempt.Receipts || []) add('Biên nhận ' + receipt.TransactionNo + ' · ' + (states[receipt.Disposition] || 'Cần đối chiếu') + ' · ' + window.utils.formatVietnamDateTime(receipt.ReceivedAtUtc));
        }
        prepare.hidden = !!attempt || !order || order.Status !== 'PENDING_LOCAL' || order.TotalAmount <= 0;
        prepare.disabled = reading || writing;
        prepare.textContent = pending ? 'Kiểm tra lại lần thử vừa gửi' : 'Chuẩn bị thanh toán VNPAY thử nghiệm';
    }
    async function load() {
        if (!order || reading || writing) return;
        reading = true; prepare.disabled = true;
        let loaded = false;
        try {
            const response = await fetch(path, { credentials: 'same-origin', cache: 'no-store', signal: AbortSignal.timeout(15000) });
            const body = await response.json();
            if (response.status === 404) { attempt = null; status.textContent = pending ? 'Chưa xác định kết quả lần gửi trước; dùng lại cùng yêu cầu.' : 'Chưa có lần thử VNPAY cho đơn này.'; }
            else if (response.ok && body.ResponseCode > 0 && body.Data?.Mode === 'VNPAY_OFFLINE') { attempt = body.Data; pending = null; status.textContent = ''; }
            else throw new Error();
            loaded = true; render();
        } catch {
            status.textContent = 'Chưa tải được lần thử VNPAY. Kiểm tra lại phiên hoặc kết nối.';
            prepare.disabled = true;
        } finally { reading = false; if (loaded) render(); }
    }
    prepare.onclick = async () => {
        if (!order || writing || reading || attempt) return;
        pending ||= { RequestId: crypto.randomUUID(), Revision: order.Revision };
        writing = true; prepare.disabled = true;
        try {
            const response = await fetch(path + '/prepare', { method: 'POST', credentials: 'same-origin', headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrf }, body: JSON.stringify(pending), signal: AbortSignal.timeout(20000) });
            if (response.status >= 500) throw new Error();
            const body = await response.json();
            if (response.ok && body.ResponseCode > 0 && body.Data?.Mode === 'VNPAY_OFFLINE') {
                attempt = body.Data;
                // The signed query belongs to the protocol client, not browser storage or a redirect.
                delete attempt.SignedQuery;
                pending = null; status.textContent = attempt.AutoIssueEnabled ? 'Đã chuẩn bị. Đang chờ callback thử hợp lệ; không thu tiền.' : 'Đã lưu lần thử. Chưa thu tiền hoặc xác nhận đơn.';
            } else { pending = null; status.textContent = 'Đơn đã thay đổi, hết hạn hoặc phiên không hợp lệ. Đang đối chiếu lại.'; }
        } catch { status.textContent = 'Chưa xác định kết quả. Bấm lại để kiểm tra cùng yêu cầu.'; }
        finally { writing = false; render(); if (!pending) await load(); }
    };
    document.addEventListener('local-order-loaded', event => { order = event.detail; panel.hidden = false; load(); });
    document.addEventListener('local-order-unavailable', () => { order = null; attempt = null; panel.hidden = true; details.replaceChildren(); });
})();
