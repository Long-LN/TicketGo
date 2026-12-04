(() => {
    'use strict';
    const form = document.getElementById('localProfileForm');
    if (!form) return;

    const fields = form.querySelector('fieldset');
    const status = form.querySelector('[role=status]');
    const csrf = form.querySelector('[name="__RequestVerificationToken"]').value;
    const { Fullname: name, Email: email, Phone: phone, DoB: dob, Gender: gender } = form.elements;
    const dateDisplay = form.querySelector('.account-profile__date-display');

    function updateDateDisplay() {
        dateDisplay.textContent = dob.value ? dob.value.split('-').reverse().join('/') : 'Ngày/tháng/năm';
        dateDisplay.classList.toggle('is-empty', !dob.value);
    }

    function setStatus(message, state) {
        status.textContent = message;
        status.dataset.state = state;
        status.hidden = false;
    }

    form.addEventListener('input', () => {
        updateDateDisplay();
        status.hidden = true;
    });
    form.addEventListener('reset', () => {
        status.hidden = true;
        queueMicrotask(updateDateDisplay);
    });
    updateDateDisplay();

    form.addEventListener('submit', async event => {
        event.preventDefault();
        if (fields.disabled || !form.reportValidity()) return;
        const genderValue = gender.value;
        const data = {
            Fullname: name.value.trim(),
            Email: email.value.trim().toLowerCase(),
            Phone: phone.value,
            DoB: dob.value || null,
            Gender: genderValue === '' ? null : Number(genderValue)
        };
        fields.disabled = true;
        form.setAttribute('aria-busy', 'true');
        setStatus('Đang lưu…', 'pending');
        try {
            const response = await fetch(form.action, {
                method: 'POST',
                credentials: 'same-origin',
                cache: 'no-store',
                signal: AbortSignal.timeout(20000),
                headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrf },
                body: JSON.stringify(data)
            });
            if (response.status === 401 || response.redirected) {
                setStatus('Phiên đăng nhập đã kết thúc. ', 'error');
                const link = document.createElement('a');
                link.href = '/dang-nhap?returnUrl=%2Fthong-tin-tai-khoan';
                link.textContent = 'Đăng nhập lại';
                status.append(link);
                return;
            }
            const body = await response.json();
            if (!response.ok || !body.Status || body.ResponseCode !== 1) {
                setStatus(body.Description || 'Chưa lưu được. Vui lòng kiểm tra lại thông tin.', 'error');
                return;
            }

            name.defaultValue = name.value = data.Fullname;
            email.defaultValue = email.value = data.Email;
            dob.defaultValue = data.DoB || '';
            for (const option of gender.options) option.defaultSelected = option.value === genderValue;
            gender.value = genderValue;
            document.querySelectorAll('.son-account__name, .son-account__mobile-heading > span:last-child')
                .forEach(label => { label.textContent = data.Fullname; });
            const account = document.querySelector('.son-account > summary');
            if (account) {
                account.title = data.Fullname;
                account.setAttribute('aria-label', 'Tài khoản của ' + data.Fullname);
            }
            setStatus('Đã cập nhật hồ sơ.', 'saved');
        } catch {
            setStatus('Chưa xác nhận được kết quả. Vui lòng tải lại để kiểm tra trước khi gửi tiếp.', 'error');
        } finally {
            fields.disabled = false;
            form.removeAttribute('aria-busy');
            status.focus();
        }
    });
})();
