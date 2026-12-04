(() => {
    'use strict';
    const queue = document.getElementById('webCancellationRequests');
    if (!queue) return;

    const csrf = queue.closest('main').querySelector('[name="__RequestVerificationToken"]').value;
    const list = queue.querySelector('[data-request-list]');
    const message = queue.querySelector('[data-message]');
    const pager = queue.querySelector('[data-pagination]');
    const refresh = queue.querySelector('[data-refresh]');
    const money = new Intl.NumberFormat('vi-VN');
    const time = new Intl.DateTimeFormat('vi-VN', { dateStyle: 'short', timeStyle: 'short', timeZone: 'Asia/Ho_Chi_Minh' });
    const states = {
        REQUESTED: 'Chờ duyệt',
        APPROVED: 'Đã hủy vé · Chờ hoàn tiền',
        REJECTED: 'Đã từ chối',
        REFUNDED: 'Đã ghi nhận hoàn tiền'
    };
    const pending = new Map();
    let page = 1;
    let reading = false;
    let writing = false;

    function add(parent, tag, text = '') {
        const node = document.createElement(tag);
        node.textContent = text;
        parent.append(node);
        return node;
    }

    function renderRequest(item) {
        const article = add(list, 'article');
        article.dataset.cancellationOrder = item.OrderId;
        add(article, 'h3', item.ShowName + ' · ' + item.CustomerName);
        add(article, 'p', item.OrderId + ' · ' + states[item.State] + ' · ' + time.format(new Date(item.RequestedAtUtc)));
        add(article, 'p', 'Lý do khách gửi: ' + item.Reason);
        add(article, 'p', 'Số tiền dự kiến hoàn: ' + money.format(item.Amount) + ' đ' + (item.Source === 'SEPAY_LIVE' ? '' : ' · Đơn local'));
        if (item.DecisionNote) add(article, 'p', 'Ghi chú xử lý: ' + item.DecisionNote);
        if (item.RefundReference) add(article, 'p', 'Tham chiếu hoàn tiền: ' + item.RefundReference);
        if (item.State !== 'REQUESTED' && item.State !== 'APPROVED') return;

        const recording = item.State === 'APPROVED';
        const form = add(article, 'form');
        const label = add(form, 'label', recording ? 'Mã tham chiếu hoàn tiền ' : 'Lý do xử lý ');
        const input = add(label, 'input');
        input.required = true;
        input.maxLength = recording ? 100 : 255;
        const actions = recording
            ? [['REFUNDED', 'Ghi nhận đã hoàn tiền']]
            : [['APPROVED', 'Duyệt và hủy vé'], ['REJECTED', 'Từ chối yêu cầu']];
        const previous = pending.get(item.OrderId);
        input.value = (recording ? previous?.Reference : previous?.Note) || '';
        for (const [state, text] of actions) {
            const button = add(form, 'button', text);
            button.value = state;
            button.type = 'submit';
        }
        form.addEventListener('submit', async event => {
            event.preventDefault();
            const value = input.value.trim();
            if (writing || !value || !event.submitter) return;
            const state = event.submitter.value;
            const note = recording ? null : value;
            const reference = recording ? value : null;
            const previous = pending.get(item.OrderId);
            const payload = previous?.State === state && previous.Note === note && previous.Reference === reference
                ? previous : { OrderId: item.OrderId, RequestId: crypto.randomUUID(), State: state, Note: note, Reference: reference };
            pending.set(item.OrderId, payload);
            writing = true;
            for (const field of form.elements) field.disabled = true;
            try {
                const response = await fetch('/Ticket/DecideWebCancellation', {
                    method: 'POST', credentials: 'same-origin',
                    headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrf },
                    body: JSON.stringify(payload), signal: AbortSignal.timeout(20000)
                });
                if (response.status >= 500) throw new Error();
                const body = await response.json().catch(() => null);
                pending.delete(item.OrderId);
                if (response.ok && body?.ResponseCode > 0) {
                    message.textContent = 'Đã lưu: ' + states[body.Data.State] + '.';
                } else {
                    message.textContent = body?.Description || 'Chưa lưu được. Kiểm tra phiên và quyền xử lý yêu cầu.';
                }
            } catch {
                message.textContent = 'Chưa xác định được kết quả. Gửi lại cùng nội dung để kiểm tra.';
            } finally {
                writing = false;
                for (const field of form.elements) field.disabled = false;
                await load();
            }
        });
    }

    async function load() {
        if (reading || writing) return;
        reading = refresh.disabled = true;
        for (const button of pager.querySelectorAll('button')) button.disabled = true;
        try {
            const response = await fetch('/Ticket/WebCancellationRequests?page=' + page, {
                cache: 'no-store', credentials: 'same-origin', signal: AbortSignal.timeout(15000)
            });
            const body = await response.json();
            if (!response.ok || !(body.ResponseCode > 0) || !Array.isArray(body.Data?.Items)) throw new Error();
            list.replaceChildren();
            body.Data.Items.forEach(renderRequest);
            if (!body.Data.Items.length) add(list, 'p', 'Chưa có yêu cầu hủy vé.');
            const lastPage = Math.max(1, Math.ceil(body.Data.Total / 20));
            pager.hidden = lastPage <= 1;
            pager.querySelector('[data-page="-1"]').disabled = page <= 1;
            pager.querySelector('[data-page="1"]').disabled = page >= lastPage;
        } catch {
            message.textContent = 'Chưa tải được yêu cầu hủy vé.';
        } finally {
            reading = refresh.disabled = false;
        }
    }

    refresh.addEventListener('click', () => {
        message.textContent = '';
        load();
    });
    pager.addEventListener('click', event => {
        const button = event.target.closest('[data-page]');
        if (!button || reading || writing) return;
        page += Number(button.dataset.page);
        load();
    });
    load();
})();
