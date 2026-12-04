(() => {
    'use strict';
    const byId = id => document.getElementById(id);
    const root = byId('localOrders');
    if (!root) return;

    const id = root.dataset.orderId;
    const content = byId('localOrderContent');
    const message = byId('localOrderMessage');
    const cancel = byId('localOrderCancel');
    const refresh = byId('localOrderRefresh');
    const login = byId('localOrderLogin');
    const pdf = byId('downloadTicketPdf');
    const csrf = root.querySelector('[name="__RequestVerificationToken"]').value;
    const sepayLive = root.dataset.sepayLive === 'true';
    const states = { PENDING_LOCAL: sepayLive ? 'Chờ chuyển khoản' : 'Chờ xác nhận local', CONFIRMED_LOCAL: 'Đã phát hành vé', CANCELED: 'Đã hủy', EXPIRED: 'Đã hết hạn' };
    const paymentSources = {
        VNPAY_OFFLINE_AUTO: 'VNPAY tự động thử nghiệm',
        VIETQR_FIXTURE_AUTO: 'VietQR tự động thử nghiệm'
    };
    const resultCopy = {
        pending: ['', sepayLive ? 'Thanh toán đơn hàng' : 'Đơn đang chờ xác nhận', sepayLive ? 'Quét mã VietQR bằng ứng dụng ngân hàng.' : 'Vé sẽ xuất hiện ở đây sau khi đơn được xác nhận.'],
        confirmed: ['✓', 'Đặt vé thành công', 'Xem vé theo từng ghế bên dưới.'],
        expired: ['!', 'Phiên đặt vé đã hết thời gian', 'Thời gian giữ ghế đã kết thúc. Ghế của đơn đã được trả lại.'],
        checking: ['!', 'Đang đối chiếu trạng thái', 'Đã hết thời gian giữ ghế. Nếu đã chuyển khoản, hãy chờ hệ thống đối chiếu giao dịch.'],
        canceled: ['×', 'Đơn hàng đã hủy', 'Bạn có thể chọn vé mới.'],
        review: ['×', 'Thanh toán chưa thành công', 'Giao dịch đang được đối chiếu. Vui lòng giữ lại biên nhận và chờ kết quả.'],
        unavailable: ['!', 'Tạm thời chưa tải được đơn', 'Bạn có thể kiểm tra lại trạng thái tại đây.'],
        anonymous: ['!', 'Phiên đăng nhập đã hết hạn', 'Đăng nhập lại để tiếp tục xem đơn này.'],
        missing: ['!', 'Không tìm thấy đơn hàng', 'Kiểm tra lại mã đơn hoặc mở danh sách đơn của bạn.']
    };
    let order = null, page = 1, reading = false, writing = false, pending = null;
    let serverAt = 0, clockAt = 0, review = false, loadFailed = false, rendered = '';
    const money = new Intl.NumberFormat('vi-VN', {style: 'currency', currency: 'VND'});
    const time = window.utils.formatVietnamDateTime;
    const showTime = value => time(/[Zz]|[+-]\d\d:\d\d$/.test(value) ? value : value + '+07:00');

    function element(tag, text, className = '') {
        const node = document.createElement(tag);
        node.textContent = text;
        node.className = className;
        return node;
    }

    function notify(text, error = false) {
        if (message.textContent !== text) message.textContent = text;
        message.hidden = !text;
        message.dataset.error = String(error);
    }

    function result(state) {
        if (!id) return;
        const panel = byId('localOrderResult');
        const previous = panel.dataset.state;
        if (previous === state) return false;
        const [symbol, title, description] = resultCopy[state];
        root.dataset.orderState = state;
        panel.dataset.state = state;
        byId('localOrderSymbol').textContent = symbol;
        byId('localOrderSymbol').hidden = !symbol;
        const heading = byId('localOrderHeading');
        heading.textContent = title;
        const resultScreen = ['confirmed', 'review', 'checking', 'expired', 'canceled'].includes(state);
        heading.setAttribute('aria-level', '1');
        byId('localOrderDescription').textContent = state === 'confirmed' && order?.ConfirmedAtUtc
            ? 'Đã xác nhận lúc ' + time(order.ConfirmedAtUtc) : description;
        if (resultScreen && previous === 'pending') {
            heading.tabIndex = -1;
            heading.focus();
        }
        return true;
    }

    function remaining() {
        return order ? Math.max(0, Math.ceil((Date.parse(order.ExpiresAtUtc) - serverAt - performance.now() + clockAt) / 1000)) : 0;
    }

    function updateStatus(orderChanged = false) {
        if (!id || !order || loadFailed) return;
        const seconds = order.Status === 'PENDING_LOCAL' ? remaining() : 0;
        const terminalState = { CONFIRMED_LOCAL: 'confirmed', CANCELED: 'canceled', EXPIRED: 'expired' }[order.Status];
        const state = terminalState ?? (order.Status === 'PENDING_LOCAL' ? (review ? 'review' : seconds > 0 ? 'pending' : 'checking') : 'unavailable');
        const changed = result(state);
        if (changed || orderChanged) renderOrder(order, state);
        const canCancel = state === 'pending';
        cancel.hidden = !canCancel;
        cancel.disabled = writing;
        refresh.hidden = ['confirmed', 'canceled'].includes(state);
        const canRebook = state === 'expired' || state === 'canceled';
        byId('localOrderRestart').hidden = !canRebook;
        byId('localOrderHome').hidden = !canRebook && state !== 'confirmed';
        byId('localOrderListLink').hidden = canRebook;
        byId('localOrderListLink').textContent = state === 'confirmed' ? 'Xem vé trong tài khoản' : 'Đơn và vé của tôi';
        document.dispatchEvent(new CustomEvent('local-order-deadline', {detail: {
            payable: canCancel, seconds, serverNow: serverAt + performance.now() - clockAt
        }}));
    }

    function facts(rows) {
        const list = element('dl', '', 'checkout-facts');
        for (const [label, value, className] of rows) {
            if (value) list.append(element('dt', label), element('dd', value, className));
        }
        return list;
    }

    function renderList(data) {
        const articles = data.Items.map(item => {
            const article = element('article', '', 'checkout-card checkout-order-list-item');
            const title = element('h2', '', 'checkout-subheading');
            const link = element('a', item.ShowName);
            link.href = '/ve-cua-toi/local/' + encodeURIComponent(item.OrderId);
            title.append(link);
            article.append(title, element('p', showTime(item.ScheduleTime)), element('p', (states[item.Status] || item.Status) + ' · ' + money.format(item.TotalAmount)));
            return article;
        });
        content.replaceChildren(...(articles.length ? articles : [element('p', 'Bạn chưa có đơn.', 'checkout-card')]));
        byId('localOrderPrevious').hidden = page <= 1;
        byId('localOrderNext').hidden = page * 20 >= data.Total;
    }

    function renderOrder(data, state) {
        const confirmed = state === 'confirmed';
        const awaitingPayment = state === 'pending';
        const showSplit = confirmed || awaitingPayment;
        const paymentMethod = data.Source === 'SEPAY_LIVE' || (awaitingPayment && sepayLive)
            ? 'Chuyển khoản VietQR qua SePay' : confirmed ? paymentSources[data.Source] || 'Xác nhận thủ công' : '';
        const orderRows = [
            [confirmed && data.ReferenceCode ? 'Mã giao dịch' : 'Mã đơn', confirmed && data.ReferenceCode ? data.ReferenceCode : data.OrderId],
            ['Thanh toán', paymentMethod]
        ];
        if (data.VoucherCode) orderRows.push(['Tạm tính', money.format(data.SubtotalAmount ?? data.TotalAmount)],
            ['Mã ưu đãi', data.VoucherCode], ['Giảm giá', '−' + money.format(data.DiscountAmount)]);
        orderRows.push(['Số tiền', money.format(data.TotalAmount), 'checkout-result-amount']);
        if (awaitingPayment) orderRows.push(['Hạn giữ ghế', time(data.ExpiresAtUtc)]);
        if (confirmed && data.ConfirmedAtUtc) orderRows.push(['Thời gian xác nhận', time(data.ConfirmedAtUtc)]);
        const ticketRows = [
            ['Show diễn', data.ShowName], ['Địa điểm', data.HallName], ['Lịch diễn', showTime(data.ScheduleTime)],
            ['Vị trí ghế', data.Seats.map(seat => seat.SeatName).join(', ')], ['Số ghế', data.Seats.length + ' vé'],
            ['Người mua', data.CustomerName]
        ];
        const article = element('article', '', 'checkout-card checkout-order-card');
        article.append(element('h3', confirmed ? 'Chi tiết vé đã mua' : 'Chi tiết giao dịch', 'checkout-result-section-title'));
        if (showSplit) {
            const columns = element('div', '', 'checkout-result-columns');
            for (const [title, rows] of [['Thông tin đơn hàng', orderRows], ['Thông tin vé', ticketRows]]) {
                const column = element('section', '', 'checkout-result-column');
                column.append(element('h4', title), facts(rows));
                columns.append(column);
            }
            article.append(columns);
        } else {
            const [identifier, ...details] = orderRows;
            article.append(facts([identifier, ...ticketRows, ...details]));
        }
        content.replaceChildren(article);
        if (state === 'canceled' || state === 'review') {
            content.append(element('p', state === 'canceled' ? 'Ghế của đơn đã được trả lại.' : 'Hãy kiểm tra lại trạng thái đơn sau khi giao dịch được đối chiếu.', 'checkout-result-notice'));
        }
        pdf.hidden = true;
        const pdfData = byId('transactionTicketPdfData');
        pdfData.textContent = '{}';
        if (!confirmed) return;

        const ticketGrid = element('div', '', 'checkout-ticket-grid');
        ticketGrid.tabIndex = 0;
        ticketGrid.setAttribute('role', 'region');
        ticketGrid.setAttribute('aria-label', 'Danh sách vé điện tử');
        const tickets = [];
        for (const seat of data.Seats) {
            if (!seat.TicketId) continue;
            const card = element('section', '', 'local-ticket');
            card.setAttribute('aria-label', 'Vé ghế ' + seat.SeatName);
            card.append(element('p', 'TicketGO', 'checkout-ticket-brand'));
            if (seat.TicketStatus === 'ACTIVE' && !seat.CheckInAtUtc && /^LW1-[A-F0-9]{40}$/.test(seat.QRCode || '') && typeof qrcode === 'function') {
                const code = qrcode(0, 'M');
                code.addData(seat.QRCode);
                code.make();
                const box = element('div', '', 'checkout-qr');
                box.setAttribute('role', 'img');
                box.setAttribute('aria-label', 'Mã QR vé ghế ' + seat.SeatName);
                box.innerHTML = code.createSvgTag({cellSize: 5, margin: 20, scalable: true});
                card.append(box);
                tickets.push({qrCodeHash: seat.QRCode, seatLabel: seat.SeatName, seatTypeName: paymentSources[data.Source] ? 'Vé thử nghiệm local · Không thu tiền' : 'Vé xem biểu diễn'});
            } else {
                card.append(element('p', seat.TicketStatus === 'REVOKED' ? 'Vé đã vô hiệu'
                    : seat.CheckInAtUtc ? 'Đã soát vé lúc ' + time(seat.CheckInAtUtc) : 'Mã QR vé chưa sẵn sàng', 'checkout-ticket-note'));
            }
            card.append(element('p', seat.TicketCode, 'checkout-ticket-note'));
            card.append(element('h4', 'Ghế ' + seat.SeatName, 'checkout-ticket-seat'));
            ticketGrid.append(card);
        }
        if (ticketGrid.childElementCount) {
            const ticketsCard = element('section', '', 'checkout-card checkout-ticket-panel');
            const heading = element('div', '', 'checkout-ticket-heading');
            heading.append(element('h3', 'Vé điện tử', 'checkout-result-section-title'),
                element('p', 'Đưa mã QR cho nhân viên để soát vé.'));
            ticketsCard.append(heading, ticketGrid);
            content.append(ticketsCard);
            content.append(element('p', 'Vé điện tử được lưu trong tài khoản của bạn.', 'checkout-result-notice'));
        }
        pdfData.textContent = JSON.stringify({orderId: data.OrderId, showName: data.ShowName, hallName: data.HallName, scheduleTime: showTime(data.ScheduleTime), tickets, localTrial: data.Source !== 'SEPAY_LIVE', voucherCode: data.VoucherCode, subtotalAmount: data.SubtotalAmount, discountAmount: data.DiscountAmount, totalAmount: data.TotalAmount});
        pdf.hidden = !tickets.length;
    }

    async function load() {
        if (reading || writing) return;
        reading = true;
        refresh.disabled = true;
        let failure = 'unavailable';
        try {
            const response = await fetch('/dat-ve/local/orders' + (id ? '/' + encodeURIComponent(id) : '?page=' + page), {cache: 'no-store', credentials: 'same-origin', signal: AbortSignal.timeout(15000)});
            if (!response.ok) {
                failure = response.status === 401 ? 'anonymous' : response.status === 404 ? 'missing' : 'unavailable';
                throw new Error();
            }
            const body = await response.json();
            if (body.ResponseCode <= 0 || !body.Data) throw new Error();
            const data = body.Data;
            const now = performance.now();
            serverAt = Math.max(serverAt ? serverAt + now - clockAt : 0, Date.parse(data.ServerUtc || response.headers.get('Date')) || Date.now());
            clockAt = now;
            loadFailed = false;
            login.hidden = true;
            order = id ? data : null;
            const signature = JSON.stringify([page, {...data, ServerUtc: null}]);
            const orderChanged = rendered !== signature;
            rendered = signature;
            if (id) {
                if (data.Status !== 'PENDING_LOCAL') review = false;
                updateStatus(orderChanged);
                document.dispatchEvent(new CustomEvent('local-order-loaded', {detail: data}));
            } else {
                if (orderChanged) renderList(data);
                refresh.hidden = true;
            }
            if (pending && order?.Status !== 'PENDING_LOCAL') pending = null;
            if (!pending) notify('');
        } catch {
            loadFailed = true;
            order = null;
            review = false;
            rendered = '';
            content.replaceChildren();
            byId('transactionTicketPdfData').textContent = '{}';
            document.dispatchEvent(new Event('local-order-unavailable'));
            pdf.hidden = cancel.hidden = true;
            login.hidden = failure !== 'anonymous';
            refresh.hidden = failure !== 'unavailable';
            if (id) {
                byId('localOrderRestart').hidden = true;
                byId('localOrderHome').hidden = true;
                byId('localOrderListLink').hidden = false;
                byId('localOrderListLink').textContent = 'Đơn và vé của tôi';
                result(failure);
            } else notify(resultCopy[failure][1] + '. ' + resultCopy[failure][2], true);
        } finally {
            reading = false;
            refresh.disabled = false;
        }
    }

    cancel.addEventListener('click', async () => {
        if (writing || !order || order.Status !== 'PENDING_LOCAL' || review || !remaining()) return;
        pending ||= {OrderId: order.OrderId, RequestId: crypto.randomUUID(), Revision: order.Revision};
        writing = true;
        cancel.disabled = true;
        let rejected = false;
        try {
            const response = await fetch('/dat-ve/local/orders/cancel', {method: 'POST', credentials: 'same-origin', headers: {'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrf}, body: JSON.stringify(pending), signal: AbortSignal.timeout(20000)});
            if (response.status >= 500) throw new Error();
            rejected = !response.ok;
            pending = null;
        } catch {
            notify('Chưa xác định kết quả hủy. Bấm hủy lại để kiểm tra cùng yêu cầu.', true);
        } finally {
            writing = false;
            cancel.disabled = false;
            await load();
            if (rejected && order?.Status === 'PENDING_LOCAL')
                notify('Chưa hủy được đơn. Hãy kiểm tra lại trạng thái trước khi thử tiếp.', true);
        }
    });
    login.href = '/dang-nhap?returnUrl=' + encodeURIComponent(location.pathname + location.search);
    refresh.onclick = load;
    byId('localOrderPrevious').onclick = () => { if (!reading && page > 1) { --page; load(); } };
    byId('localOrderNext').onclick = () => { if (!reading) { ++page; load(); } };
    document.addEventListener('local-vietqr-review', event => {
        if (review !== event.detail) {
            review = event.detail;
            updateStatus();
        }
    });
    setInterval(updateStatus, 500);
    setInterval(load, 5000);
    load();
})();
