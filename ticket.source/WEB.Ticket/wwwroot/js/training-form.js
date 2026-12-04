(() => {
    'use strict';
    const form = document.getElementById('trainingForm');
    if (!form) return;
    const button = form.querySelector('button[type="submit"]');
    const message = document.getElementById('trainingMessage');
    let pending = false, submitted = false;
    form.addEventListener('submit', async event => {
        event.preventDefault();
        if (pending || submitted || !form.reportValidity()) return;
        pending = true; button.disabled = true;
        form.setAttribute('aria-busy', 'true'); message.textContent = 'Đang gửi đăng ký…';
        try {
            const response = await fetch(form.action, { method: 'POST', body: new FormData(form), credentials: 'same-origin', cache: 'no-store', signal: AbortSignal.timeout(20000) });
            const result = await response.json();
            if (response.ok && result.Status && result.ResponseCode === 1 && Number.isSafeInteger(result.Data?.SubmissionId) && result.Data.SubmissionId > 0) {
                submitted = true;
                message.textContent = 'Đã nhận đăng ký của bạn. Mã đăng ký: ' + result.Data.SubmissionId + '.';
            } else {
                message.textContent = typeof result.Description === 'string' && result.Description.trim()
                    ? result.Description : 'Thông tin chưa hợp lệ. Vui lòng kiểm tra lại biểu mẫu.';
            }
        } catch {
            message.textContent = 'Chưa thể xác nhận đăng ký. Thông tin của bạn vẫn được giữ trên trang. Vui lòng liên hệ để được hỗ trợ trước khi gửi lại.';
        } finally {
            pending = false; button.disabled = submitted; form.removeAttribute('aria-busy'); message.focus();
        }
    });
})();
