(function () {
    'use strict';

    const overlay = document.getElementById('sonRegisterOverlay');
    if (!overlay) return;

    const alertBox = document.getElementById('sonRegisterAlert');
    const steps = Array.from(overlay.querySelectorAll('[data-register-step]'));
    const fields = {
        phone: document.getElementById('sonRegisterPhone'),
        password: document.getElementById('sonRegisterPassword'),
        confirmPassword: document.getElementById('sonRegisterConfirmPassword'),
        name: document.getElementById('sonRegisterName'),
        email: document.getElementById('sonRegisterEmail'),
        dob: document.getElementById('sonRegisterDob'),
        gender: document.getElementById('sonRegisterGender'),
        terms: document.getElementById('sonRegisterTerms')
    };
    const otpInputs = Array.from(overlay.querySelectorAll('.son-register-otp-inputs input'));
    const state = { phone: '', otp: '', requestID: '', signStep2: '', signStep3: '', emailAccountName: '' };
    let otpTimer;
    let emailTimer;
    let previousFocus;

    function clearFeedback() {
        alertBox.hidden = true;
        alertBox.textContent = '';
        alertBox.classList.remove('is-success');
        overlay.querySelectorAll('.son-register-error').forEach(el => { el.textContent = ''; });
        overlay.querySelectorAll('.is-invalid').forEach(el => el.classList.remove('is-invalid'));
    }

    function showError(key, message) {
        const error = overlay.querySelector(`[data-error-for="${key}"]`);
        if (error) error.textContent = message;
        if (fields[key]) fields[key].classList.toggle('is-invalid', Boolean(message));
        if (key === 'otp') otpInputs.forEach(input => input.classList.toggle('is-invalid', Boolean(message)));
    }

    function showAlert(message, success = false) {
        alertBox.textContent = message;
        alertBox.classList.toggle('is-success', success);
        alertBox.hidden = false;
    }

    function showStep(name) {
        clearFeedback();
        steps.forEach(step => { step.hidden = step.dataset.registerStep !== name; });
        overlay.dataset.activeRegisterStep = name;
        overlay.querySelector('.son-register-content').scrollTop = 0;
        overlay.scrollTop = 0;
        overlay.setAttribute('aria-label', overlay.querySelector(`[data-register-step="${name}"] h2`)?.textContent.replace(/\s+/g, ' ').trim() || 'Đăng ký tài khoản');
        const first = overlay.querySelector(`[data-register-step="${name}"] input:not([type="checkbox"]), [data-register-step="${name}"] button.son-register-primary`);
        if (first) requestAnimationFrame(() => first.focus({ preventScroll: true }));
    }

    function open(step = 'phone') {
        if (window.SonLoginModal && window.SonLoginModal.isOpen()) window.SonLoginModal.close();
        if (!overlay.classList.contains('is-active')) previousFocus = document.activeElement;
        overlay.classList.add('is-active');
        overlay.setAttribute('aria-hidden', 'false');
        showStep(step);
    }

    function openEmail(accountName) {
        state.emailAccountName = accountName;
        open('email');
        countdown('sonRegisterEmailSeconds', 'sonRegisterResendEmail', 'email');
    }

    function close() {
        overlay.classList.remove('is-active');
        overlay.setAttribute('aria-hidden', 'true');
        clearFeedback();
        if (previousFocus && previousFocus.isConnected) previousFocus.focus({ preventScroll: true });
    }

    function countdown(secondsId, buttonId, kind) {
        const seconds = document.getElementById(secondsId);
        const button = document.getElementById(buttonId);
        if (kind === 'otp') clearInterval(otpTimer); else clearInterval(emailTimer);
        let remaining = 59;
        seconds.textContent = remaining;
        button.hidden = kind === 'otp';
        button.disabled = true;
        const timer = setInterval(() => {
            remaining -= 1;
            seconds.textContent = Math.max(remaining, 0);
            if (remaining <= 0) {
                clearInterval(timer);
                if (kind === 'otp') button.hidden = false;
                button.disabled = false;
            }
        }, 1000);
        if (kind === 'otp') otpTimer = timer; else emailTimer = timer;
    }

    async function postForm(values) {
        const root = (window.UrlRoot || '/').replace(/\/?$/, '/');
        const response = await fetch(root + 'Home/Register', {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
            body: new URLSearchParams(values)
        });
        if (!response.ok) throw new Error('HTTP ' + response.status);
        return response.json();
    }

    function responseCode(data) { return Number(data?.ResponseCode ?? data?.responseCode ?? 0); }
    function responseMessage(data) { return data?.Description ?? data?.description ?? 'Có lỗi xảy ra. Vui lòng thử lại.'; }
    function responseData(data) { return data?.Data ?? data?.data ?? {}; }

    async function sendPhone(button) {
        clearFeedback();
        const phone = fields.phone.value.trim();
        if (!/^0\d{9}$/.test(phone)) {
            showError('phone', 'Vui lòng nhập số điện thoại gồm 10 chữ số, bắt đầu bằng số 0.');
            fields.phone.focus();
            return;
        }
        button.disabled = true;
        try {
            const data = await postForm({ phone, step: '1' });
            if (responseCode(data) !== -8004) { showAlert(responseMessage(data)); return; }
            const payload = responseData(data);
            state.phone = phone;
            state.requestID = payload.RequestID ?? payload.requestID ?? '';
            state.signStep2 = payload.SignNextStep ?? payload.signNextStep ?? '';
            document.getElementById('sonRegisterPhoneDisplay').textContent = phone;
            otpInputs.forEach(input => { input.value = ''; });
            showStep('otp');
            countdown('sonRegisterOtpSeconds', 'sonRegisterResendOtp', 'otp');
        } catch { showAlert('Lỗi kết nối máy chủ. Vui lòng thử lại.'); }
        finally { button.disabled = false; }
    }

    steps.forEach(step => {
        if (step.tagName !== 'FORM') return;
        step.addEventListener('submit', async event => {
            event.preventDefault();
            const name = step.dataset.registerStep;
            const button = step.querySelector('button[type="submit"]');
            clearFeedback();
            if (name === 'phone') { await sendPhone(button); return; }
            if (name === 'otp') {
                const otp = otpInputs.map(input => input.value).join('');
                if (!/^\d{6}$/.test(otp)) { showError('otp', 'Vui lòng nhập đủ 6 chữ số OTP.'); otpInputs.find(input => !input.value)?.focus(); return; }
                button.disabled = true;
                try {
                    const data = await postForm({ phone: state.phone, otp, step: '2', sign: state.signStep2, requestID: state.requestID });
                    if (responseCode(data) <= 0) { showAlert(responseMessage(data)); return; }
                    const payload = responseData(data);
                    state.otp = otp;
                    state.requestID = payload.RequestID ?? payload.requestID ?? state.requestID;
                    state.signStep3 = payload.SignNextStep ?? payload.signNextStep ?? '';
                    clearInterval(otpTimer);
                    showStep('password');
                } catch { showAlert('Lỗi kết nối máy chủ. Vui lòng thử lại.'); }
                finally { button.disabled = false; }
                return;
            }
            if (name === 'password') {
                const password = fields.password.value;
                if (password.length < 6) { showError('password', 'Mật khẩu cần có tối thiểu 6 ký tự.'); fields.password.focus(); return; }
                if (fields.confirmPassword.value !== password) { showError('confirmPassword', 'Mật khẩu chưa khớp'); fields.confirmPassword.focus(); return; }
                showStep('details');
                return;
            }
            const nameValue = fields.name.value.trim();
            const email = fields.email.value.trim();
            let invalid = false;
            if (!nameValue) { showError('name', 'Vui lòng nhập họ và tên.'); invalid = true; }
            if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) { showError('email', 'Vui lòng nhập email hợp lệ.'); invalid = true; }
            if (!fields.dob.value || fields.dob.value > new Date().toISOString().slice(0, 10)) { showError('dob', 'Vui lòng chọn ngày sinh hợp lệ.'); invalid = true; }
            if (!fields.gender.value) { showError('gender', 'Vui lòng chọn giới tính.'); invalid = true; }
            if (!fields.terms.checked) { showError('terms', 'Vui lòng đồng ý với Chính sách & Điều khoản.'); invalid = true; }
            if (invalid) { step.querySelector('.son-register-error:not(:empty)')?.previousElementSibling?.focus?.(); return; }
            button.disabled = true;
            try {
                const data = await postForm({ name: nameValue, phone: state.phone, email, password: fields.password.value,
                    dob: fields.dob.value, gender: fields.gender.value, otp: state.otp, step: '3',
                    sign: state.signStep3, requestID: state.requestID });
                if (responseCode(data) <= 0) { showAlert(responseMessage(data)); return; }
                openEmail(email);
            } catch { showAlert('Lỗi kết nối máy chủ. Vui lòng thử lại.'); }
            finally { button.disabled = false; }
        });
    });

    otpInputs.forEach(input => {
        input.addEventListener('input', () => {
            showError('otp', '');
        });
    });

    fields.phone.addEventListener('input', () => { fields.phone.value = fields.phone.value.replace(/\D/g, '').slice(0, 10); });
    [fields.password, fields.confirmPassword].forEach(input => input.addEventListener('input', () => {
        document.getElementById('sonRegisterPasswordHint').classList.toggle('is-valid', fields.password.value.length >= 6);
        document.getElementById('sonRegisterPasswordLength').textContent = `(${Math.min(fields.password.value.length, 6)}/6)`;
        if (fields.confirmPassword.value && fields.confirmPassword.value !== fields.password.value)
            showError('confirmPassword', 'Mật khẩu chưa khớp');
        else showError('confirmPassword', '');
    }));
    fields.dob.addEventListener('input', () => {
        fields.dob.closest('.son-register-date-field').classList.toggle('has-value', Boolean(fields.dob.value));
    });
    overlay.querySelectorAll('[data-register-toggle-password]').forEach(button => button.addEventListener('click', () => {
        const input = button.parentElement.querySelector('input');
        input.type = input.type === 'password' ? 'text' : 'password';
        button.setAttribute('aria-pressed', input.type === 'text' ? 'true' : 'false');
    }));
    overlay.querySelectorAll('[data-register-back]').forEach(button => button.addEventListener('click', () => {
        showStep(button.dataset.registerBack);
        if (button.dataset.registerBack === 'otp') countdown('sonRegisterOtpSeconds', 'sonRegisterResendOtp', 'otp');
    }));
    document.getElementById('sonRegisterResendOtp').addEventListener('click', async event => {
        const button = event.currentTarget;
        button.disabled = true;
        try {
            const data = await postForm({ phone: state.phone, step: '1' });
            if (responseCode(data) !== -8004) { showAlert(responseMessage(data)); return; }
            const payload = responseData(data);
            state.requestID = payload.RequestID ?? payload.requestID ?? state.requestID;
            state.signStep2 = payload.SignNextStep ?? payload.signNextStep ?? state.signStep2;
            otpInputs.forEach(input => { input.value = ''; });
            countdown('sonRegisterOtpSeconds', 'sonRegisterResendOtp', 'otp');
            showAlert('Mã OTP mới đã được gửi qua Zalo.', true);
        } catch { showAlert('Lỗi kết nối máy chủ. Vui lòng thử lại.'); }
        finally { if (!button.hidden) button.disabled = false; }
    });
    document.getElementById('sonRegisterResendEmail').addEventListener('click', async event => {
        const button = event.currentTarget;
        button.disabled = true;
        try {
            const root = (window.UrlRoot || '/').replace(/\/?$/, '/');
            const response = await fetch(root + 'gui-lai-email-xac-thuc', {
                method: 'POST', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ AccountName: state.emailAccountName })
            });
            if (!response.ok) throw new Error('HTTP ' + response.status);
            const data = await response.json();
            if (!data.success) { showAlert(data.message || 'Không thể gửi lại email xác thực.'); return; }
            countdown('sonRegisterEmailSeconds', 'sonRegisterResendEmail', 'email');
            showAlert(data.message || 'Đã gửi lại email xác thực.', true);
        } catch { showAlert('Lỗi kết nối máy chủ. Vui lòng thử lại.'); }
        finally { if (document.getElementById('sonRegisterEmailSeconds').textContent === '0') button.disabled = false; }
    });

    overlay.querySelector('[data-register-close]').addEventListener('click', close);
    overlay.addEventListener('click', event => {
        if (event.target === overlay) close();
    });
    document.addEventListener('keydown', event => {
        if (!overlay.classList.contains('is-active')) return;
        if (event.key === 'Escape') { close(); return; }
        if (event.key !== 'Tab') return;
        const focusable = Array.from(overlay.querySelectorAll('button:not(:disabled), input:not(:disabled), select:not(:disabled), a[href]'))
            .filter(element => element.getClientRects().length > 0);
        const first = focusable[0];
        const last = focusable[focusable.length - 1];
        if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last?.focus(); }
        else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first?.focus(); }
    });
    document.addEventListener('click', event => {
        if (event.target.closest('[data-register-modal-open]')) { event.preventDefault(); open(); }
        if (event.target.closest('[data-register-to-login]')) {
            event.preventDefault(); close();
            if (window.SonLoginModal) window.SonLoginModal.open();
            else window.location.href = (window.UrlRoot || '/') + 'dang-nhap';
        }
    });

    const params = new URLSearchParams(window.location.search);
    if (overlay.dataset.verificationResult === 'success' || overlay.dataset.verificationResult === 'error') {
        const success = overlay.dataset.verificationResult === 'success';
        const section = overlay.querySelector('[data-register-step="verify-email"]');
        const icon = section.querySelector('[data-verification-icon]');
        const message = section.querySelector('[data-verification-message]');
        icon.src = success ? icon.dataset.successIcon : icon.dataset.errorIcon;
        section.querySelector('[data-verification-title]').textContent = success ? 'THÀNH CÔNG' : 'CHƯA THÀNH CÔNG';
        message.textContent = success ? '' : overlay.dataset.verificationMessage || 'Link xác thực không hợp lệ hoặc đã hết hạn.';
        message.hidden = success;
        open('verify-email');
    } else if (params.get('registerSuccess') === '1' || params.get('openRegister') === '1' || window.location.hash === '#register') {
        open(params.get('registerSuccess') === '1' ? 'success' : 'phone');
        params.delete('registerSuccess');
        params.delete('openRegister');
        const search = params.toString();
        history.replaceState({}, document.title, window.location.pathname + (search ? '?' + search : ''));
    }

    window.SonRegisterModal = { open, openEmail, close, isOpen: () => overlay.classList.contains('is-active') };
})();
