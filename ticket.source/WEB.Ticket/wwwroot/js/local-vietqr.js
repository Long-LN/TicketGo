(() => {
    'use strict';
    const panel = document.getElementById('localVietQr');
    if (!panel) return;
    const root = document.getElementById('localOrders');
    const status = document.getElementById('localVietQrStatus');
    const details = document.getElementById('localVietQrDetails');
    const timer = panel.querySelector('[data-vietqr-deadline]');
    const path = '/dat-ve/local/orders/' + encodeURIComponent(root.dataset.orderId) + '/vietqr';
    const states = {
        VERIFIED: 'Đã nhận giao dịch. Đang cập nhật vé.',
        REVIEW: 'SePay đã ghi nhận giao dịch cần đối chiếu.',
        CLOSED: 'Đã đóng mã chuyển khoản.'
    };
    let order = null, attempt = null, busy = false, loadFailed = false, signature = '';
    let deadline = {payable: false, seconds: 0, serverNow: 0};
    const money = new Intl.NumberFormat('vi-VN', {style: 'currency', currency: 'VND'});

    function append(tag, text, parent, className = '') {
        const node = document.createElement(tag);
        node.className = className;
        node.textContent = text;
        parent.append(node);
        return node;
    }

    function fact(parent, label, value, copyValue) {
        append('dt', label, parent);
        const cell = append('dd', '', parent);
        append('span', value, cell);
        if (!copyValue) return;
        const copy = append('button', 'Sao chép', cell, 'checkout-copy');
        copy.type = 'button';
        copy.setAttribute('aria-label', 'Sao chép ' + label.toLowerCase());
        copy.onclick = async () => {
            try {
                await navigator.clipboard.writeText(copyValue);
                status.textContent = 'Đã sao chép ' + label.toLowerCase() + '.';
            } catch {
                status.textContent = 'Hãy chọn và sao chép ' + label.toLowerCase() + ' trên màn hình.';
            }
        };
    }

    function render() {
        const review = order && attempt?.State === 'REVIEW' && order.Status !== 'CONFIRMED_LOCAL';
        const pending = order?.Status === 'PENDING_LOCAL';
        const attemptEnd = Date.parse(attempt?.ExpiresAtUtc);
        const seconds = Number.isFinite(attemptEnd)
            ? Math.min(deadline.seconds, Math.max(0, Math.ceil((attemptEnd - deadline.serverNow) / 1000)))
            : deadline.seconds;
        const payable = deadline.payable && seconds > 0;
        panel.hidden = !pending || review || !deadline.payable;
        panel.dataset.attention = String(!!review);
        document.dispatchEvent(new CustomEvent('local-vietqr-review', {detail: !!review}));

        const key = JSON.stringify([order?.Status, attempt, loadFailed, payable]);
        if (key === signature) {
            updateTimer(seconds);
            return;
        }
        signature = key;
        timer.hidden = true;
        details.replaceChildren();
        if (panel.hidden || !attempt) return;
        if (attempt.State === 'WAITING') {
            if (!payable) append('p', 'Đã kết thúc thời gian quét mã.', details, 'checkout-payment-status');
        } else {
            append('p', states[attempt.State] || 'Đang đối chiếu trạng thái.', details, 'checkout-payment-status');
        }
        const canPay = pending && payable && !loadFailed && attempt.CanPay && attempt.State === 'WAITING';
        if (canPay && !attempt.PaymentPayload)
            append('p', 'Đang chờ kết nối tra cứu SePay.', details, 'checkout-muted');
        if (!canPay || !attempt.PaymentPayload) return;

        const transfer = append('div', '', details, 'checkout-transfer');
        const list = append('dl', '', transfer, 'checkout-facts checkout-transfer-facts');
        fact(list, 'Tài khoản định danh', attempt.Payee, false);
        fact(list, 'Nội dung chuyển khoản', attempt.TransferCode, attempt.TransferCode);
        fact(list, 'Số tiền', money.format(attempt.AmountVnd), String(attempt.AmountVnd));
        if (typeof qrcode !== 'function') {
            status.textContent = 'Chưa hiển thị được QR. Hãy kiểm tra lại trạng thái thanh toán.';
            return;
        }
        const code = qrcode(0, 'M');
        code.addData(attempt.PaymentPayload);
        code.make();
        const slip = append('div', '', transfer, 'checkout-payment-slip');
        append('p', 'VietQR', slip, 'checkout-ticket-brand');
        timer.hidden = false;
        updateTimer(seconds);
        const box = append('div', '', slip, 'checkout-qr checkout-qr-payment');
        box.setAttribute('role', 'img');
        box.setAttribute('aria-label', 'Mã VietQR thanh toán');
        box.innerHTML = code.createSvgTag({cellSize: 5, margin: 20, scalable: true});
        append('p', 'Kiểm tra số tiền và nội dung chuyển khoản trong ứng dụng ngân hàng trước khi xác nhận.', details, 'checkout-muted');
    }

    function updateTimer(seconds) {
        if (timer.hidden) return;
        const text = window.utils.formatCountdown(seconds);
        if (timer.textContent !== text) timer.textContent = text;
    }

    async function load() {
        if (!order || busy) return;
        busy = true;
        try {
            const options = { cache: 'no-store', credentials: 'same-origin', signal: AbortSignal.timeout(15000) };
            const response = await fetch(path, options);
            if (!order) return;
            if (response.status === 410) {
                attempt = null;
                status.textContent = 'Phương thức thanh toán của đơn này đã ngừng. Hãy hủy đơn và đặt lại để nhận mã VietQR.';
            } else if (response.status === 404) {
                attempt = null;
                status.textContent = 'Mã VietQR chưa sẵn sàng. Bạn có thể kiểm tra lại trạng thái đơn.';
            } else {
                const body = await response.json();
                if (!response.ok || body.ResponseCode <= 0 || body.Data?.Mode !== 'SEPAY_LIVE'
                    || body.Data.OrderId !== root.dataset.orderId) throw new Error();
                attempt = body.Data;
                if (!status.textContent.startsWith('Đã sao chép')) status.textContent = '';
            }
            loadFailed = false;
        } catch {
            loadFailed = true;
            status.textContent = 'Chưa tải được trạng thái chuyển khoản.';
        } finally {
            busy = false;
            render();
        }
    }

    document.addEventListener('local-order-deadline', event => {
        deadline = event.detail;
        if (!deadline.payable) status.textContent = '';
        render();
    });
    document.addEventListener('local-order-loaded', event => {
        order = event.detail;
        if (!attempt && deadline.payable && !loadFailed && !status.textContent) status.textContent = 'Đang chuẩn bị mã VietQR…';
        render();
        if (order.Status === 'PENDING_LOCAL') load();
    });
    document.addEventListener('local-order-unavailable', () => {
        order = null;
        attempt = null;
        deadline = {payable: false, seconds: 0, serverNow: 0};
        status.textContent = '';
        render();
    });
})();
