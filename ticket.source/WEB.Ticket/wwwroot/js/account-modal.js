(() => {
    'use strict';

    const host = document.getElementById('sonAccountModalHost');
    if (!host) return;
    const local = host.dataset.localAccount === 'true';
    const passwordLoginUrl = '/dang-nhap?returnUrl=%2Fdoi-mat-khau';
    const accountMenu = local ? document.querySelector('.son-account') : null;
    const passwordMenuLink = accountMenu?.querySelector('[data-account-modal-redirect="change-password"]');
    let previousMenuLink;

    const modalStates = new Set(['forgot', 'forgot-otp', 'forgot-email', 'reset-password', 'password-success', 'change-password']);

    function closeModal() {
        const closingPassword = local && host.querySelector('[data-account-modal="change-password"]');
        clearInterval(window.sonForgotTimer);
        host.replaceChildren();
        const url = new URL(window.location.href);
        url.searchParams.delete('accountModal');
        history.replaceState({}, '', url.pathname + url.search + url.hash);
        if (closingPassword) {
            passwordMenuLink?.removeAttribute('aria-current');
            previousMenuLink?.setAttribute('aria-current', 'page');
            const control = accountMenu?.open ? passwordMenuLink : accountMenu?.querySelector('summary');
            control?.focus({ preventScroll: true });
        }
    }

    document.addEventListener('click', event => {
        if (event.target.matches('.son-account-overlay')) {
            closeModal();
            return;
        }
        const redirect = event.target.closest('[data-account-modal-redirect]');
        if (redirect) {
            event.preventDefault();
            const state = redirect.dataset.accountModalRedirect;
            if (!modalStates.has(state)) return;
            const url = new URL(window.location.href);
            url.searchParams.set('accountModal', state);
            url.searchParams.delete('openLogin');
            url.hash = '';
            window.location.assign(url.toString());
            return;
        }

        if (event.target.closest('[data-account-modal-close]')) {
            closeModal();
            return;
        }

        const login = event.target.closest('[data-account-modal-login]');
        if (login) {
            closeModal();
            window.SonLoginModal?.open();
            return;
        }

        const eye = event.target.closest('[data-account-password-toggle]');
        if (eye) {
            const input = eye.parentElement.querySelector('input');
            input.type = input.type === 'password' ? 'text' : 'password';
            eye.setAttribute('aria-pressed', input.type === 'text' ? 'true' : 'false');
            return;
        }

        const btnForgotSubmit = event.target.closest('#btnForgotSubmit');
        if (btnForgotSubmit) {
            const identifier = document.getElementById('sonForgotIdentifier')?.value;
            if (!identifier) {
                alert('Vui lòng nhập số điện thoại hoặc email.');
                return;
            }
            btnForgotSubmit.disabled = true;
            fetch('/quen-mat-khau', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({ Identifier: identifier })
            })
                .then(res => res.json())
                .then(data => {
                    if (data.success) {
                        sessionStorage.setItem('sonAccountForgotId', identifier);
                        const url = new URL(window.location.href);
                        if (data.method === 'EMAIL') {
                            url.searchParams.set('accountModal', 'forgot-email');
                        } else {
                            url.searchParams.set('accountModal', 'forgot-otp');
                        }
                        window.location.assign(url.toString());
                    } else {
                        alert(data.message || 'Có lỗi xảy ra, vui lòng thử lại.');
                        btnForgotSubmit.disabled = false;
                    }
                })
                .catch(err => {
                    console.error(err);
                    alert('Có lỗi xảy ra, vui lòng thử lại.');
                    btnForgotSubmit.disabled = false;
                });
            return;
        }

        const btnForgotOtpSubmit = event.target.closest('#btnForgotOtpSubmit');
        if (btnForgotOtpSubmit) {
            const inputs = Array.from(document.querySelectorAll('.son-account-modal__otp input'));
            const code = inputs.map(i => i.value).join('');
            if (code.length < 6) {
                alert('Vui lòng nhập đủ 6 số OTP.');
                return;
            }
            btnForgotOtpSubmit.disabled = true;
            fetch('/xac-thuc-otp', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ OTPCode: code })
            })
                .then(res => res.json())
                .then(data => {
                    if (data.success && data.redirectUrl) {
                        window.location.assign(data.redirectUrl);
                    } else {
                        alert(data.message || 'Mã OTP không hợp lệ hoặc đã hết hạn.');
                        btnForgotOtpSubmit.disabled = false;
                    }
                })
                .catch(err => {
                    console.error(err);
                    alert('Có lỗi xảy ra, vui lòng thử lại.');
                    btnForgotOtpSubmit.disabled = false;
                });
            return;
        }

        const btnResetPasswordSubmit = event.target.closest('#btnResetPasswordSubmit');
        if (btnResetPasswordSubmit) {
            const newPassword = document.getElementById('sonResetPassword')?.value;
            const confirmPassword = document.getElementById('sonResetPasswordRepeat')?.value;
            if (!newPassword || newPassword.length < 6) {
                alert('Mật khẩu mới phải có ít nhất 6 ký tự.');
                return;
            }
            if (newPassword !== confirmPassword) {
                alert('Mật khẩu xác nhận không khớp.');
                return;
            }
            const urlParams = new URLSearchParams(window.location.search);
            const u = urlParams.get('u');
            const t = urlParams.get('t');
            if (!u || !t) {
                alert('Thiếu thông tin xác thực để đặt lại mật khẩu.');
                return;
            }
            btnResetPasswordSubmit.disabled = true;
            fetch('/dat-lai-mat-khau', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ ResetToken: t, NewPassword: newPassword, ConfirmPassword: confirmPassword, Username: u })
            })
                .then(res => res.json())
                .then(data => {
                    if (data.success) {
                        const url = new URL(window.location.href);
                        url.searchParams.set('accountModal', 'password-success');
                        url.searchParams.delete('u');
                        url.searchParams.delete('t');
                        url.searchParams.delete('s');
                        window.location.assign(url.toString());
                    } else {
                        alert(data.message || 'Có lỗi xảy ra, vui lòng thử lại.');
                        btnResetPasswordSubmit.disabled = false;
                    }
                })
                .catch(err => {
                    console.error(err);
                    alert('Có lỗi xảy ra, vui lòng thử lại.');
                    btnResetPasswordSubmit.disabled = false;
                });
            return;
        }

    });

    host.addEventListener('submit', async event => {
        const form = event.target;
        if (form.id !== 'sonChangePasswordForm') return;
        event.preventDefault();

        const current = form.querySelector('#sonCurrentPassword');
        const password = form.querySelector('#sonNewPassword');
        const confirm = form.querySelector('#sonNewPasswordRepeat');
        const button = form.querySelector('#btnChangePasswordSubmit');
        if (button.disabled) return;

        const status = form.querySelector('.son-account-modal__error');
        const showError = (message, field) => {
            status.textContent = message;
            status.hidden = false;
            field?.focus();
        };
        status.hidden = true;
        if (!current.value) return showError('Vui lòng nhập mật khẩu hiện tại.', current);
        if (password.value.length < password.minLength) {
            return showError('Mật khẩu mới cần ít nhất ' + password.minLength + ' ký tự.', password);
        }
        if (password.value !== confirm.value) return showError('Mật khẩu xác nhận không khớp.', confirm);

        const headers = { 'Content-Type': 'application/json' };
        if (local) headers['X-CSRF-TOKEN'] = form.querySelector('[name=__RequestVerificationToken]').value;
        button.disabled = true;
        try {
            const response = await fetch(form.action, {
                method: 'POST',
                headers,
                body: JSON.stringify({ CurrentPassword: current.value, NewPassword: password.value, ConfirmPassword: confirm.value })
            });
            if (local && (response.status === 401 || response.redirected)) {
                window.location.assign(passwordLoginUrl);
                return;
            }
            const data = await response.json().catch(() => null);
            const succeeded = response.ok && (local ? data?.Status === true && data.ResponseCode === 1 : data?.success === true);
            if (!succeeded) {
                showError(data?.Description || data?.message || 'Chưa đổi được mật khẩu. Vui lòng thử lại.');
                return;
            }
            form.reset();
            const url = new URL(local ? '/' : window.location.href, window.location.origin);
            url.searchParams.set('accountModal', 'password-success');
            window.location.assign(url.toString());
        } catch {
            showError('Chưa đổi được mật khẩu. Vui lòng thử lại.');
        } finally {
            button.disabled = false;
        }
    });

    document.addEventListener('keydown', event => {
        const overlay = host.querySelector('.son-account-overlay.is-active');
        if (!overlay) return;
        if (event.key === 'Escape') {
            closeModal();
        } else if (event.key === 'Tab') {
            const controls = Array.from(overlay.querySelectorAll('input, button:not(:disabled), a[href], [tabindex="0"]')).filter(element => element.getClientRects().length);
            const first = controls[0];
            const last = controls[controls.length - 1];
            if (first && event.shiftKey && (document.activeElement === first || !overlay.contains(document.activeElement))) {
                event.preventDefault();
                last.focus();
            } else if (last && !event.shiftKey && (document.activeElement === last || !overlay.contains(document.activeElement))) {
                event.preventDefault();
                first.focus();
            }
        }
    });

    document.addEventListener('input', event => {
        const target = event.target;
        if (target.id === 'sonCurrentPassword' || target.id === 'sonNewPassword' || target.id === 'sonNewPasswordRepeat' || target.id === 'sonResetPassword' || target.id === 'sonResetPasswordRepeat') {
            const hint = target.parentElement.nextElementSibling;
            if (hint && hint.classList.contains('son-account-modal__hint')) {
                const em = hint.querySelector('em');
                const minimum = target.minLength > 0 ? target.minLength : 6;
                if (em) em.textContent = '(' + Math.min(target.value.length, minimum) + '/' + minimum + ')';
                hint.classList.toggle('is-valid', target.value.length >= minimum);
            }
            if (target.id === 'sonNewPassword' || target.id === 'sonNewPasswordRepeat' || target.id === 'sonResetPassword' || target.id === 'sonResetPasswordRepeat') {
                const isReset = target.id.includes('Reset');
                const newPass = document.getElementById(isReset ? 'sonResetPassword' : 'sonNewPassword');
                const confirmPass = document.getElementById(isReset ? 'sonResetPasswordRepeat' : 'sonNewPasswordRepeat');
                if (newPass && confirmPass) {
                    const warning = confirmPass.parentElement.nextElementSibling;
                    if (warning && warning.classList.contains('son-account-modal__warning')) {
                        const mismatched = !!confirmPass.value && newPass.value !== confirmPass.value;
                        warning.classList.toggle('is-hidden', !mismatched);
                        confirmPass.setAttribute('aria-invalid', String(mismatched));
                    }
                }
            }
        }
    });
    const state = new URLSearchParams(window.location.search).get('accountModal');
    if (!modalStates.has(state) || (local && state !== 'change-password' && state !== 'password-success')) return;

    const partialUrl = new URL(host.dataset.modalEndpoint + encodeURIComponent(state), window.location.origin);
    fetch(partialUrl, { headers: { Accept: 'text/html' } })
        .then(response => {
            if (local && state === 'change-password' && response.status === 401) {
                window.location.assign(passwordLoginUrl);
                return null;
            }
            if (local && state === 'password-success' && response.status === 404) {
                closeModal();
                return null;
            }
            if (!response.ok) throw new Error('Không tải được giao diện modal');
            return response.text();
        })
        .then(html => {
            if (html === null) return;
            host.innerHTML = html;
            const overlay = host.querySelector('.son-account-overlay');
            if (!overlay) throw new Error('Giao diện modal không hợp lệ');

            if (state === 'forgot-email' || state === 'forgot-otp') {
                const isEmail = state === 'forgot-email';
                const secondsEl = document.getElementById(isEmail ? 'sonForgotEmailSeconds' : 'sonForgotOtpSeconds');
                const btnEl = document.getElementById(isEmail ? 'sonForgotEmailResend' : 'sonForgotOtpResend');
                const introEl = overlay.querySelector('.son-account-modal__intro');

                if (introEl && sessionStorage.getItem('sonAccountForgotId')) {
                    const id = sessionStorage.getItem('sonAccountForgotId');
                    const account = document.createElement('strong');
                    account.textContent = id;
                    if (isEmail) {
                        introEl.querySelector('[data-account-email-recipient]')?.replaceChildren(' ', account);
                    } else {
                        introEl.replaceChildren('Vui lòng nhập mã xác thực OTP đã gửi về số ', account, ' của bạn');
                    }
                }

                if (secondsEl && btnEl) {
                    let r = 59;
                    btnEl.disabled = true;
                    const timerFn = () => {
                        r--;
                        if (secondsEl) secondsEl.textContent = Math.max(r, 0);
                        if (r <= 0) {
                            clearInterval(window.sonForgotTimer);
                            if (btnEl) btnEl.disabled = false;
                        }
                    };
                    if (window.sonForgotTimer) clearInterval(window.sonForgotTimer);
                    window.sonForgotTimer = setInterval(timerFn, 1000);

                    btnEl.addEventListener('click', () => {
                        const id = sessionStorage.getItem('sonAccountForgotId');
                        if (!id) {
                            alert('Vui lòng thực hiện lại yêu cầu từ đầu.');
                            return;
                        }
                        btnEl.disabled = true;

                        if (isEmail) {
                            fetch('/gui-lai-email-xac-thuc', {
                                method: 'POST',
                                headers: { 'Content-Type': 'application/json' },
                                body: JSON.stringify({ AccountName: id })
                            }).then(res => res.json()).then(resData => {
                                alert(resData.message || 'Đã gửi lại email xác thực.');
                                r = 59;
                                secondsEl.textContent = r;
                                clearInterval(window.sonForgotTimer);
                                window.sonForgotTimer = setInterval(timerFn, 1000);
                            }).catch(() => {
                                alert('Lỗi kết nối máy chủ.');
                                btnEl.disabled = false;
                            });
                        } else {
                            fetch('/quen-mat-khau', {
                                method: 'POST',
                                headers: { 'Content-Type': 'application/json' },
                                body: JSON.stringify({ Identifier: id })
                            }).then(res => res.json()).then(resData => {
                                alert(resData.message || 'Đã gửi lại mã OTP.');
                                r = 59;
                                secondsEl.textContent = r;
                                clearInterval(window.sonForgotTimer);
                                window.sonForgotTimer = setInterval(timerFn, 1000);
                            }).catch(() => {
                                alert('Lỗi kết nối máy chủ.');
                                btnEl.disabled = false;
                            });
                        }
                    });
                }
            }

            if (state === 'reset-password') {
                const u = new URLSearchParams(window.location.search).get('u');
                if (u) {
                    const intro = overlay.querySelector('.son-account-modal__intro');
                    if (intro) {
                        const isEmail = u.includes('@');
                        const account = document.createElement('strong');
                        account.textContent = u;
                        intro.replaceChildren((isEmail ? 'Email' : 'Số điện thoại') + ' ', account);
                    }
                }
            }

            requestAnimationFrame(() => {
                window.SonLoginModal?.close();
                window.SonRegisterModal?.close();
                if (local && state === 'change-password' && passwordMenuLink) {
                    previousMenuLink = accountMenu.querySelector('[aria-current="page"]');
                    previousMenuLink?.removeAttribute('aria-current');
                    passwordMenuLink.setAttribute('aria-current', 'page');
                    accountMenu.open = true;
                }
                overlay.classList.add('is-active');
                requestAnimationFrame(() => {
                    const control = overlay.querySelector('input:not([type=hidden])') || overlay.querySelector('.son-account-modal__primary');
                    control?.focus({ preventScroll: true });
                });
            });
        })
        .catch(error => {
            console.error(error);
            closeModal();
        });
})();
