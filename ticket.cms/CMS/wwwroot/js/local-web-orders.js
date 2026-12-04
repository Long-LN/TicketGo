(() => {
    'use strict';
    const root = document.getElementById('localWebOrders'); if (!root) return;
    const list = document.getElementById('webOrderList'), message = document.getElementById('webOrderMessage');
    const csrf = root.querySelector('[name="__RequestVerificationToken"]').value;
    let page = 1, reading = false, writing = false;
    const pending = new Map();
    const pendingRevokes = new Map();
    const vietnamDate = new Intl.DateTimeFormat('en-GB', {
        timeZone: 'Asia/Ho_Chi_Minh', day: '2-digit', month: '2-digit', year: 'numeric'
    });
    const vietnamClock = new Intl.DateTimeFormat('en-GB', {
        timeZone: 'Asia/Ho_Chi_Minh', hour: '2-digit', minute: '2-digit', hourCycle: 'h23'
    });
    const paymentSources = {
        VNPAY_OFFLINE_AUTO: 'VNPAY tự động thử nghiệm · Không thu tiền',
        SEPAY_LIVE: 'Chuyển khoản VietQR qua SePay',
        VIETQR_FIXTURE_AUTO: 'VietQR tự động thử nghiệm · Không thu tiền'
    };
    const vietQrStates = { WAITING: 'Chờ giao dịch mẫu', VERIFIED: 'Đã xác nhận giao dịch mẫu', REVIEW: 'Cần đối chiếu', CLOSED: 'Đơn đã đóng hoặc hết hạn' };
    const receiptStates = { VERIFIED: 'Đã phát vé', AMOUNT_MISMATCH: 'Sai số tiền', PAYMENT_WINDOW: 'Ngoài thời hạn', ORDER_INELIGIBLE: 'Đơn không đủ điều kiện' };
    function el(tag, text, parent) { const node = document.createElement(tag); node.textContent = text; parent.append(node); return node; }
    async function load() {
        if (reading || writing || list.contains(document.activeElement)) return;
        reading = true;
        try {
            const response = await fetch('/Ticket/WebOrderList?page=' + page, { cache: 'no-store', credentials: 'same-origin', signal: AbortSignal.timeout(15000) });
            const body = await response.json();
            if (!response.ok || body.ResponseCode <= 0 || !Array.isArray(body.Data?.Items)) throw new Error();
            list.replaceChildren();
            body.Data.Items.forEach(order => {
                const section = el('section', '', list); section.dataset.orderId = order.OrderId;
                el('h2', order.ShowName + ' · ' + order.CustomerName, section);
                el('p', order.OrderId + ' · ' + order.Status + ' · ' + order.TotalAmount.toLocaleString('vi-VN') + ' đ', section);
                el('p', 'Nguồn xác nhận: ' + (paymentSources[order.Source] || 'nhân viên vận hành local'), section);
                const expiresAt = new Date(order.ExpiresAtUtc);
                el('p', order.Seats.map(s => s.SeatName).join(', ') + ' · Hạn: ' + vietnamClock.format(expiresAt) + ' ' + vietnamDate.format(expiresAt), section);
                if (['SEPAY_FIXTURE', 'SEPAY_LIVE'].includes(order.VietQr?.Mode)) {
                    const attempt = order.VietQr;
                    const live = attempt.Mode === 'SEPAY_LIVE';
                    const unit = live ? ' đ' : ' đ mẫu';
                    const panel = el('details', '', section);
                    const status = live && attempt.State === 'VERIFIED' ? 'Đã xác nhận chuyển khoản'
                        : live && attempt.State === 'WAITING' ? 'Chờ chuyển khoản' : vietQrStates[attempt.State];
                    el('summary', (live ? 'VietQR qua SePay · ' : 'VietQR thử nghiệm · ') + (status || 'Cần đối chiếu'), panel);
                    el('p', attempt.TransferCode + ' · ' + attempt.AmountVnd.toLocaleString('vi-VN') + unit, panel);
                    for (const receipt of attempt.Receipts || []) {
                        el('p', receipt.TransactionId + ' · ' + receipt.AmountVnd.toLocaleString('vi-VN') + unit + ' · '
                            + (receiptStates[receipt.Disposition] || 'Cần đối chiếu'), panel);
                    }
                }
                if (root.dataset.vnpayEnabled === 'true') {
                    const panel = el('div', '', section);
                    const readVnpay = el('button', 'Xem VNPAY thử nghiệm', panel); readVnpay.type = 'button';
                    const detail = el('div', '', panel); detail.setAttribute('role', 'status');
                    readVnpay.onclick = async () => {
                        readVnpay.disabled = true;
                        try {
                            const response = await fetch('/Ticket/WebOrderVnpayAttempt?orderId=' + encodeURIComponent(order.OrderId), { credentials: 'same-origin', cache: 'no-store', signal: AbortSignal.timeout(15000) });
                            const body = await response.json(); detail.replaceChildren();
                            if (response.status === 404) { el('p', 'Chưa có lần thử VNPAY cho đơn này.', detail); return; }
                            if (!response.ok || body.ResponseCode <= 0 || body.Data?.Mode !== 'VNPAY_OFFLINE') throw new Error();
                            const attempt = body.Data;
                            el('p', attempt.AutoIssueEnabled ? 'VNPAY tự động local: callback hợp lệ phát hành vé thử; không thu tiền.' : 'VNPAY thử nghiệm local, chỉ lưu biên nhận; không thu tiền.', detail);
                            el('p', attempt.TxnRef + ' · ' + attempt.State + ' · ' + attempt.AmountVnd.toLocaleString('vi-VN') + ' đ · Biên nhận: ' + attempt.ReceiptCount, detail);
                            for (const receipt of attempt.Receipts || []) el('p', receipt.TransactionNo + ' · ' + receipt.ResponseCode + '/' + receipt.TransactionStatus + ' · ' + receipt.Disposition, detail);
                        } catch { detail.textContent = 'Chưa tải được lần thử. Kiểm tra phiên, quyền hoặc kết nối.'; }
                        finally { readVnpay.disabled = false; }
                    };
                }
                if (order.Status !== 'PENDING_LOCAL') {
                    pending.delete(order.OrderId);
                    if (order.Status === 'CONFIRMED_LOCAL') order.Seats.forEach(seat => {
                        const row = el('div', '', section);
                        el('p', seat.SeatName + ' · ' + seat.TicketCode + ' · ' + (seat.CheckInAtUtc ? 'Đã check-in' : seat.TicketStatus), row);
                        if (seat.TicketStatus !== 'ACTIVE' || seat.CheckInAtUtc) { pendingRevokes.delete(seat.TicketId); return; }
                        const revokeForm = el('form', '', row); revokeForm.dataset.ticketId = seat.TicketId;
                        const label = el('label', 'Lý do vô hiệu vé', revokeForm), reason = el('input', '', label); reason.required = true; reason.maxLength = 255;
                        reason.value = pendingRevokes.get(seat.TicketId)?.Reason || '';
                        const revoke = el('button', pendingRevokes.has(seat.TicketId) ? 'Kiểm tra lại yêu cầu vô hiệu' : 'Vô hiệu vé', revokeForm); revoke.type = 'submit';
                        revokeForm.onsubmit = async event => {
                            event.preventDefault(); if (writing || !revokeForm.reportValidity()) return;
                            const request = pendingRevokes.get(seat.TicketId) || { TicketId: seat.TicketId, RequestId: crypto.randomUUID(), Reason: reason.value.trim() };
                            pendingRevokes.set(seat.TicketId, request); writing = true; reason.disabled = true; revoke.disabled = true;
                            try {
                                const response = await fetch('/Ticket/RevokeWebTicket', { method: 'POST', credentials: 'same-origin', headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrf }, body: JSON.stringify(request), signal: AbortSignal.timeout(20000) });
                                const body = await response.json(); if (response.status >= 500) throw new Error(); pendingRevokes.delete(seat.TicketId);
                                message.textContent = response.ok && body.ResponseCode > 0 ? 'Đã vô hiệu vé. Ghế không được trả lại và không phát sinh hoàn tiền.' : body.Description || 'Không vô hiệu được vé.';
                            } catch { message.textContent = 'Chưa xác định kết quả vô hiệu. Gửi lại cùng yêu cầu để kiểm tra.'; }
                            finally { writing = false; reason.disabled = false; revoke.disabled = false; document.activeElement?.blur(); await load(); }
                        };
                    });
                    return;
                }
                if (order.VietQr?.Mode === 'SEPAY_LIVE') return;
                const form = el('form', '', section);
                const input = (name, label, type, max) => {
                    const field = el('label', label, form), node = el('input', '', field);
                    node.name = name; node.type = type; node.required = true;
                    if (max) node.maxLength = max;
                    return node;
                };
                const amount = input('amount', 'Số tiền xác nhận', 'number'); amount.min = '0'; amount.step = '1';
                const reference = input('reference', 'Mã tham chiếu local', 'text', 100);
                const reason = input('reason', 'Lý do', 'text', 255);
                const button = el('button', pending.has(order.OrderId) ? 'Kiểm tra lại xác nhận vừa gửi' : 'Xác nhận local và phát hành vé', form); button.type = 'submit';
                if (pending.has(order.OrderId)) { const p = pending.get(order.OrderId); amount.value = p.Amount; reference.value = p.Reference; reason.value = p.Reason; }
                form.onsubmit = async event => {
                    event.preventDefault(); if (writing || !form.reportValidity()) return;
                    const request = pending.get(order.OrderId) || { OrderId: order.OrderId, RequestId: crypto.randomUUID(), Revision: order.Revision, Amount: Number(amount.value), Reference: reference.value.trim(), Reason: reason.value.trim() };
                    pending.set(order.OrderId, request); writing = true;
                    for (const node of form.elements) node.disabled = true;
                    try {
                        const r = await fetch('/Ticket/ConfirmWebOrder', { method: 'POST', credentials: 'same-origin', headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrf }, body: JSON.stringify(request), signal: AbortSignal.timeout(20000) });
                        const result = await r.json();
                        if (r.status >= 500) throw new Error();
                        pending.delete(order.OrderId);
                        message.textContent = r.ok && result.ResponseCode > 0 ? 'Đã xác nhận local và phát hành vé.' : 'Không xác nhận được: ' + (result.Description || 'Kiểm tra quyền, số tiền và hạn đơn.');
                    } catch { message.textContent = 'Chưa xác định kết quả. Gửi lại cùng yêu cầu để kiểm tra an toàn.'; }
                    finally {
                        writing = false; for (const node of form.elements) node.disabled = false;
                        button.textContent = pending.has(order.OrderId) ? 'Kiểm tra lại xác nhận vừa gửi' : 'Xác nhận local và phát hành vé';
                        document.activeElement?.blur(); await load();
                    }
                };
            });
            if (!body.Data.Items.length) el('p', 'Chưa có đơn web.', list);
            document.getElementById('webOrderPrevious').disabled = page <= 1;
            document.getElementById('webOrderNext').disabled = page * 20 >= body.Data.Total;
        } catch { message.textContent = 'Chưa tải được đơn. Kiểm tra phiên, quyền hoặc kết nối local.'; }
        finally { reading = false; }
    }
    document.getElementById('webOrderPrevious').onclick = () => { if (!reading && page > 1) { --page; load(); } };
    document.getElementById('webOrderNext').onclick = () => { if (!reading) { ++page; load(); } };
    setInterval(load, 5000); load();
})();
