(() => {
    'use strict';
    const form = document.getElementById('webGateGrantForm'); if (!form) return;
    const csrf = document.querySelector('#localWebOrders [name="__RequestVerificationToken"]').value;
    const message = document.getElementById('webGateGrantMessage'), list = document.getElementById('webGateGrantList');
    let pending = null, busy = false;
    async function load() {
        try {
            const response = await fetch('/Ticket/WebGateGrants', { cache: 'no-store', credentials: 'same-origin' });
            const body = await response.json(); if (!response.ok || body.ResponseCode <= 0 || !body.Data) throw new Error();
            list.replaceChildren();
            body.Data.Items.forEach(item => {
                const p = document.createElement('p'); p.textContent = `${item.Username} (ID ${item.StaffId}) · Suất ${item.ScheduleId} · ${item.Active ? 'Cho phép' : 'Đã thu hồi'} · ${new Date(item.ExpiresAtUtc).toLocaleString('vi-VN')}`; list.append(p);
            });
        } catch { message.textContent = 'Chưa đọc được quyền suất.'; }
    }
    form.onsubmit = async event => {
        event.preventDefault(); if (busy || !form.reportValidity()) return;
        pending ||= { StaffId: Number(form.elements.staffId.value), ScheduleId: Number(form.elements.scheduleId.value), Active: form.elements.active.checked, ExpiresAtUtc: new Date(form.elements.expires.value).toISOString(), RequestId: crypto.randomUUID(), Reason: form.elements.reason.value.trim() };
        busy = true; for (const node of form.elements) node.disabled = true;
        try {
            const r = await fetch('/Ticket/SetWebGateGrant', { method: 'POST', credentials: 'same-origin', headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrf }, body: JSON.stringify(pending), signal: AbortSignal.timeout(20000) });
            const body = await r.json(); if (r.status >= 500) throw new Error(); pending = null;
            message.textContent = r.ok && body.ResponseCode > 0 ? 'Đã lưu quyền suất.' : body.Description || 'Không lưu được quyền suất. Kiểm tra quyền và thông tin nhập.';
        } catch { message.textContent = 'Chưa xác định kết quả. Bấm lại để gửi cùng yêu cầu.'; }
        finally {
            busy = false; for (const node of form.elements) node.disabled = !!pending && node.type !== 'submit';
            form.querySelector('button').textContent = pending ? 'Kiểm tra lại yêu cầu vừa gửi' : 'Lưu quyền suất'; await load();
        }
    };
    load();
})();
