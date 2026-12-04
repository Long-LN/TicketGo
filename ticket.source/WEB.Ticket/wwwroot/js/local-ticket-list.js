(() => {
    'use strict';
    const root = document.querySelector('[data-local-ticket-list]');
    if (!root) return;

    const endpoint = '/dat-ve/local/orders';
    const assets = '/images/my-ticket/';
    const table = root.querySelector('[data-ticket-table]');
    const status = root.querySelector('[data-list-status]');
    const filters = [...root.querySelectorAll('[data-filter]')];
    const pager = root.querySelector('[data-pagination]');
    const retry = root.querySelector('[data-retry]');
    const login = root.querySelector('[data-login]');
    const dialog = root.querySelector('[data-order-dialog]');
    const content = root.querySelector('[data-dialog-content]');
    const csrf = root.querySelector('[name="__RequestVerificationToken"]').value;
    const vietnam = { timeZone: 'Asia/Ho_Chi_Minh' };
    const date = new Intl.DateTimeFormat('vi-VN', { ...vietnam, day: '2-digit', month: '2-digit', year: 'numeric' });
    const clock = new Intl.DateTimeFormat('vi-VN', { ...vietnam, hour: '2-digit', minute: '2-digit', hourCycle: 'h23' });
    const dateTime = value => value ? date.format(new Date(value)) + ' ' + clock.format(new Date(value)) : '—';
    const currency = new Intl.NumberFormat('vi-VN');
    const money = amount => currency.format(amount) + ' đ';
    const statusLabels = {
        CONFIRMED_LOCAL: ['Thành công', 'success', 'status-success.svg'],
        PENDING_LOCAL: ['Chờ thanh toán', 'other', 'status-wait.svg'],
        CANCELED: ['Đã hủy đơn', 'other', 'status-wait.svg'],
        EXPIRED: ['Đã hết hạn', 'other', 'status-wait.svg'],
        REQUESTED: ['Chờ hoàn tiền', 'pending', 'status-wait.svg'],
        APPROVED: ['Chờ hoàn tiền', 'pending', 'status-wait.svg'],
        REFUNDED: ['Đã hoàn tiền', 'refunded', 'status-refund.svg']
    };
    const paymentMethods = {
        SEPAY_LIVE: 'Chuyển khoản VietQR qua SePay',
        VNPAY_OFFLINE_AUTO: 'VNPAY thử nghiệm',
        VIETQR_FIXTURE_AUTO: 'VietQR thử nghiệm',
        LOCAL_MANUAL: 'Xác nhận thủ công'
    };
    const cancellationMessages = {
        USED: 'Vé đã được sử dụng.',
        INACTIVE: 'Đơn có vé không còn hiệu lực.',
        DEADLINE: 'Yêu cầu phải được gửi trước giờ diễn ít nhất 7 ngày.',
        NOT_CONFIRMED: 'Đơn chưa phát hành vé.'
    };
    let page = 1;
    let filter = 'all';
    let listRequest;
    let detailRequest;
    let submitting = false;
    let opener;
    const submissions = new Map();

    function element(tag, text = '', className = '') {
        const node = document.createElement(tag);
        node.textContent = text;
        node.className = className;
        return node;
    }

    function icon(file) {
        const node = element('img');
        node.src = assets + file;
        node.alt = '';
        return node;
    }

    async function request(path, options = {}) {
        const response = await fetch(endpoint + path, { credentials: 'same-origin', cache: 'no-store', ...options });
        const body = await response.json().catch(() => null);
        if (!response.ok || !(body?.ResponseCode > 0) || !body.Data) {
            const error = new Error(body?.Description || 'Tạm thời chưa xử lý được. Vui lòng thử lại.');
            error.status = response.status;
            throw error;
        }
        return body.Data;
    }

    function detailsButton(order, type, label, image) {
        const button = element('button', '', 'my-ticket__row-button');
        button.type = 'button';
        button.dataset.orderId = order.OrderId;
        button.dataset.action = type;
        button.setAttribute('aria-label', label + ' đơn vé ' + order.OrderId);
        button.append(icon(image), element('span', label));
        return button;
    }

    function orderRow(order, index) {
        const row = element('tr');
        const [label, color, image] = statusLabels[order.CancellationState] || statusLabels[order.Status] || ['Chưa xác định', 'other', 'status-wait.svg'];
        for (const [heading, value] of [
            ['STT', String(index)], ['Mã đơn vé', order.OrderId], ['Show diễn', order.ShowName],
            ['Địa điểm', order.VenueName || order.HallName], ['Lịch diễn', ''],
            ['Số lượng ghế', order.Seats.length + ' ghế'], ['Giá trị đơn hàng', money(order.TotalAmount)]
        ]) {
            const cell = element('td', value);
            cell.dataset.label = heading;
            row.append(cell);
        }
        const showDate = new Date(order.ScheduleTime);
        const when = element('time');
        when.dateTime = order.ScheduleTime;
        when.append(date.format(showDate), element('br'), ' ' + clock.format(showDate));
        row.cells[4].append(when);
        const badge = element('span', '', 'my-ticket__status my-ticket__status--' + color);
        badge.append(icon(image), label);
        const state = row.insertCell();
        state.dataset.label = 'Trạng thái';
        state.append(badge);
        const actions = element('div', '', 'my-ticket__row-actions');
        actions.append(detailsButton(order, 'detail', 'Chi tiết', 'eye.svg'));
        if (order.Status === 'CONFIRMED_LOCAL' && !order.CancellationState) {
            actions.append(detailsButton(order, 'cancel', 'Hủy vé', 'delete.svg'));
        }
        row.insertCell().append(actions);
        return row;
    }

    async function loadList() {
        listRequest?.abort();
        const current = new AbortController();
        listRequest = current;
        const signal = AbortSignal.any([current.signal, AbortSignal.timeout(15000)]);
        retry.hidden = login.hidden = true;
        table.setAttribute('aria-busy', 'true');
        for (const button of pager.querySelectorAll('button')) button.disabled = true;
        try {
            const data = await request('/tickets?' + new URLSearchParams({ page, filter }), { signal });
            if (current.signal.aborted) return;
            const lastPage = Math.max(1, Math.ceil(data.Total / 20));
            if (page > lastPage) {
                page = lastPage;
                return loadList();
            }
            const rows = data.Items.map((order, index) => orderRow(order, (page - 1) * 20 + index + 1));
            table.querySelector('tbody').replaceChildren(...rows);
            table.hidden = rows.length === 0;
            status.hidden = rows.length !== 0;
            status.textContent = data.AllCount ? 'Không có đơn vé trong trạng thái này.' : 'Bạn chưa có đơn đặt vé nào.';
            const counts = [data.AllCount, data.SuccessCount, data.PendingCount];
            const labels = ['Tất cả đơn vé', 'Thành công', 'Chờ hoàn tiền'];
            filters.forEach((button, index) => { button.textContent = labels[index] + ' (' + counts[index] + ')'; });
            pager.hidden = lastPage <= 1;
            pager.querySelector('[data-page-number]').textContent = page + ' / ' + lastPage;
            pager.querySelector('[data-page="-1"]').disabled = page <= 1;
            pager.querySelector('[data-page="1"]').disabled = page >= lastPage;
        } catch (error) {
            if (current.signal.aborted) return;
            table.hidden = pager.hidden = true;
            status.hidden = false;
            status.textContent = error.status === 401 ? 'Phiên đăng nhập đã hết hạn.' : 'Chưa tải được danh sách đơn vé.';
            login.hidden = error.status !== 401;
            retry.hidden = error.status === 401;
        } finally {
            if (!current.signal.aborted) table.removeAttribute('aria-busy');
        }
    }

    function facts(rows) {
        const list = element('dl', '', 'my-ticket__definition-list');
        for (const [name, value, style] of rows) {
            const row = element('div');
            row.append(element('dt', name), element('dd', value || '—', style));
            list.append(row);
        }
        return list;
    }

    function heading(text, image) {
        const node = element('h3', '', 'my-ticket__panel-heading');
        node.append(icon(image), text);
        return node;
    }

    function modalTitle(text) {
        const title = element('h2', text, 'my-ticket__modal-title');
        title.id = 'local-ticket-dialog-title';
        return title;
    }

    function venue(order) {
        return [order.VenueName || order.HallName, order.VenueAddress].filter(Boolean).join('\n');
    }

    function seatNames(order) {
        return order.Seats.map(seat => [seat.SeatTypeName, seat.SeatName].filter(Boolean).join(' ')).join(', ');
    }

    function electronicTickets(order, seats) {
        const panel = element('section', '', 'my-ticket__detail-panel my-ticket__qr-panel');
        const context = element('header', '', 'local-ticket-qr-context');
        context.append(element('p', 'Vé xem biểu diễn'), element('h3', order.ShowName));
        const showFacts = facts([['Thời gian', dateTime(order.ScheduleTime)], ['Địa điểm', venue(order)]]);
        showFacts.classList.add('local-ticket-qr-facts');
        const instruction = element('p', 'Vui lòng trình mã QR tại cửa soát vé.', 'local-ticket-qr-instruction');
        const tickets = element('div', '', 'my-ticket__qr-list');
        for (const seat of seats) {
            const card = element('article', '', 'my-ticket__qr-ticket');
            const brand = element('div', '', 'my-ticket__qr-ticket-top');
            brand.append(element('strong', 'Ticket', 'local-ticket-qr-brand'));
            const image = element('div', '', 'my-ticket__qr-image-wrap');
            const active = seat.TicketStatus === 'ACTIVE' && !seat.CheckInAtUtc;
            if (active && /^LW1-[A-F0-9]{40}$/.test(seat.QRCode || '') && typeof qrcode === 'function') {
                const qr = qrcode(0, 'M');
                qr.addData(seat.QRCode);
                qr.make();
                image.setAttribute('role', 'img');
                image.setAttribute('aria-label', 'Mã QR vé ghế ' + seat.SeatName);
                image.innerHTML = qr.createSvgTag({ cellSize: 5, margin: 20, scalable: true });
            } else {
                const state = seat.CheckInAtUtc ? 'Đã sử dụng' : seat.TicketStatus === 'REVOKED' ? 'Vé đã hủy' : 'Mã QR chưa sẵn sàng';
                image.append(element('span', state, 'my-ticket__qr-missing'));
            }
            const seatLabel = element('div', '', 'my-ticket__qr-seat');
            seatLabel.append(element('span', seat.SeatTypeName || 'Ghế'), element('strong', seat.SeatName));
            card.append(brand, image, seatLabel);
            tickets.append(card);
        }
        panel.append(context, showFacts, instruction, tickets,
            element('p', 'Giữ mã QR riêng tư để bảo vệ quyền sử dụng vé.', 'local-ticket-qr-note'));
        return panel;
    }

    function showDetails(order) {
        const confirmed = order.Status === 'CONFIRMED_LOCAL';
        const detail = element('div', '', 'my-ticket__detail');
        detail.append(modalTitle('Chi tiết vé của tôi'));
        const cancellationCopy = {
            REQUESTED: 'Đã gửi yêu cầu hủy vé. Nhân viên sẽ xem xét.',
            APPROVED: 'Yêu cầu đã được duyệt. Vé đã hủy và đang chờ hoàn tiền.',
            REJECTED: 'Yêu cầu hủy vé đã bị từ chối.',
            REFUNDED: 'Vé đã hủy và đơn đã được hoàn tiền.'
        };
        if (order.CancellationState) {
            const note = cancellationCopy[order.CancellationState] || '';
            const reason = order.CancellationState === 'REJECTED' && order.CancellationDecisionNote ? ' ' + order.CancellationDecisionNote : '';
            detail.append(element('p', note + reason, 'my-ticket__detail-note'));
        }
        const panel = element('section', '', 'my-ticket__detail-panel');
        panel.append(heading(confirmed ? 'Chi tiết vé đã mua' : 'Chi tiết đơn vé', 'panel-ticket.svg'));
        const columns = element('div', '', 'my-ticket__detail-columns');
        const payment = element('div', '', 'my-ticket__detail-column');
        payment.append(element('h4', 'Thông tin đơn hàng'), facts([
            [order.ReferenceCode ? 'Mã giao dịch' : 'Mã đơn vé', order.ReferenceCode || order.OrderId],
            ['Thanh toán', paymentMethods[order.Source]], ['Số tiền', money(order.TotalAmount)],
            [confirmed ? 'Thời gian giao dịch' : 'Thời gian đặt đơn', dateTime(order.ConfirmedAtUtc || order.CreatedAtUtc)]
        ]));
        if (order.CancellationEligibility === 'ELIGIBLE' && order.CancellationDeadline) {
            const deadline = element('p', '', 'my-ticket__cancel-deadline');
            const copy = element('span', 'Bạn có thể gửi yêu cầu đến ');
            copy.append(element('strong', dateTime(order.CancellationDeadline)));
            deadline.append(icon('alert.svg'), copy);
            payment.append(deadline);
        }
        const ticket = element('div', '', 'my-ticket__detail-column');
        ticket.append(element('h4', 'Thông tin vé'), facts([
            ['Show diễn', order.ShowName], ['Địa điểm', venue(order)], ['Lịch diễn', dateTime(order.ScheduleTime)],
            ['Vị trí ghế', seatNames(order)], ['Người mua', order.CustomerName], ['Số điện thoại', order.CustomerPhone], ['Email', order.CustomerEmail]
        ]));
        columns.append(payment, ticket);
        panel.append(columns);
        detail.append(panel);
        const issued = order.Seats.filter(seat => seat.TicketId);
        if (issued.length) detail.append(electronicTickets(order, issued));
        if (order.Status === 'PENDING_LOCAL' || issued.some(seat => seat.TicketStatus === 'ACTIVE' && !seat.CheckInAtUtc)) {
            const actions = element('div', '', 'my-ticket__detail-actions');
            const link = element('a', order.Status === 'PENDING_LOCAL' ? 'Mở đơn thanh toán' : 'Mở đơn để tải PDF', 'my-ticket__row-button');
            link.href = '/ve-cua-toi/local/' + encodeURIComponent(order.OrderId);
            actions.append(link);
            detail.append(actions);
        }
        content.replaceChildren(detail);
    }

    function showCancellation(order) {
        if (order.CancellationEligibility !== 'ELIGIBLE') {
            const warning = root.querySelector('[data-ineligible-template]').content.cloneNode(true);
            warning.querySelector('[data-warning-message]').textContent = order.CancellationState
                ? 'Đơn vé đã có yêu cầu hủy.' : cancellationMessages[order.CancellationEligibility] || 'Chưa xác định được điều kiện hủy vé.';
            dialog.classList.add('local-ticket-list__dialog--warning');
            content.replaceChildren(warning);
            return;
        }
        const template = root.querySelector('[data-cancel-template]').content.cloneNode(true);
        const form = template.querySelector('form');
        const reason = form.elements.reason;
        const feedback = form.querySelector('[role="status"]');
        const submit = form.querySelector('[type="submit"]');
        const columns = form.querySelector('[data-cancel-facts]');
        columns.append(facts([
            ['Mã đơn vé', order.OrderId], ['Show diễn', order.ShowName], ['Địa điểm', venue(order)]
        ]), facts([
            ['Lịch diễn', dateTime(order.ScheduleTime)], ['Số lượng ghế', order.Seats.length + ' ghế (' + seatNames(order) + ')'],
            ['Số tiền dự kiến hoàn', money(order.TotalAmount), 'my-ticket__refund-amount']
        ]));
        dialog.classList.add('local-ticket-list__dialog--cancel');
        content.replaceChildren(template);
        form.addEventListener('submit', async event => {
            event.preventDefault();
            if (submitting) return;
            const note = reason.value.trim();
            if (!note) {
                feedback.textContent = 'Vui lòng nhập lý do hủy vé.';
                feedback.hidden = false;
                reason.focus();
                return;
            }
            const previous = submissions.get(order.OrderId);
            const payload = previous?.Reason === note ? previous : { OrderId: order.OrderId, RequestId: crypto.randomUUID(), Reason: note };
            submissions.set(order.OrderId, payload);
            submitting = submit.disabled = reason.readOnly = true;
            feedback.hidden = true;
            try {
                await request('/request-cancellation', {
                    method: 'POST', headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrf },
                    body: JSON.stringify(payload), signal: AbortSignal.timeout(20000)
                });
                submissions.delete(order.OrderId);
                content.replaceChildren(modalTitle('Đã gửi yêu cầu hủy vé'),
                    element('p', 'Nhân viên sẽ xem xét yêu cầu. Bạn có thể theo dõi trạng thái trong Vé của tôi.', 'local-ticket-list__request-note'));
                dialog.querySelector('[data-dialog-close]').focus();
                await loadList();
            } catch (error) {
                if (error.status < 500) submissions.delete(order.OrderId);
                if (error.status === 409) await loadList();
                feedback.textContent = error.status === 401 ? 'Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.'
                    : error.status < 500 ? error.message : 'Chưa xác định được kết quả. Gửi lại cùng lý do để kiểm tra.';
                feedback.hidden = false;
            } finally {
                submitting = submit.disabled = reason.readOnly = false;
            }
        });
    }

    async function openDetails(button) {
        detailRequest?.abort();
        opener = button;
        dialog.classList.remove('local-ticket-list__dialog--warning', 'local-ticket-list__dialog--cancel');
        content.replaceChildren(modalTitle(button.dataset.action === 'cancel' ? 'Yêu cầu hủy vé hoàn tiền' : 'Chi tiết vé của tôi'),
            element('p', 'Đang tải đơn vé…', 'my-ticket__modal-message'));
        dialog.showModal();
        const current = new AbortController();
        detailRequest = current;
        try {
            const order = await request('/' + encodeURIComponent(button.dataset.orderId), {
                signal: AbortSignal.any([current.signal, AbortSignal.timeout(15000)])
            });
            if (current.signal.aborted) return;
            if (button.dataset.action === 'cancel') showCancellation(order);
            else showDetails(order);
        } catch (error) {
            if (current.signal.aborted) return;
            content.replaceChildren(modalTitle('Thông tin đơn vé'),
                element('p', error.status === 401 ? 'Phiên đăng nhập đã hết hạn.' : 'Chưa tải được đơn vé.', 'my-ticket__modal-message'));
        }
    }

    root.addEventListener('click', event => {
        const filtered = event.target.closest('[data-filter]');
        const pagination = event.target.closest('[data-page]');
        const action = event.target.closest('[data-action]');
        if (filtered && filter !== filtered.dataset.filter) {
            filter = filtered.dataset.filter;
            page = 1;
            filters.forEach(button => {
                button.classList.toggle('is-active', button === filtered);
                button.setAttribute('aria-pressed', String(button === filtered));
            });
            loadList();
        } else if (pagination) {
            page += Number(pagination.dataset.page);
            loadList();
        } else if (action && !dialog.open) {
            openDetails(action);
        } else if (event.target.closest('[data-dialog-close]') && !submitting) {
            dialog.close();
        } else if (event.target === retry) {
            loadList();
        }
    });
    dialog.addEventListener('cancel', event => {
        if (submitting) event.preventDefault();
    });
    dialog.addEventListener('close', () => {
        if (dialog.open) return;
        detailRequest?.abort();
        detailRequest = null;
        content.replaceChildren();
        (opener?.isConnected ? opener : filters.find(button => button.dataset.filter === filter))?.focus();
    });
    loadList();
})();
