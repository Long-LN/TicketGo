/**
 * Ticket - Login Modal Handler (Vanilla JS)
 */
(function () {
    'use strict';

    var overlay = null;
    var modal = null;
    var closeBtn = null;
    var form = null;
    var usernameInput = null;
    var passwordInput = null;
    var passwordToggle = null;
    var alertBox = null;
    var submitBtn = null;
    var submitText = null;
    var submitSpinner = null;
    var usernameError = null;
    var passwordError = null;
    var previousFocus = null;

    function init() {
        overlay = document.getElementById('sonLoginModalOverlay');
        if (!overlay) return;

        modal = overlay.querySelector('.son-login-modal');
        closeBtn = document.getElementById('sonLoginCloseBtn');
        form = document.getElementById('sonLoginForm');
        usernameInput = document.getElementById('sonLoginUsername');
        passwordInput = document.getElementById('sonLoginPassword');
        passwordToggle = document.getElementById('sonLoginPasswordToggle');
        alertBox = document.getElementById('sonLoginAlert');
        submitBtn = document.getElementById('sonLoginSubmitBtn');
        if (submitBtn) {
            submitText = submitBtn.querySelector('.son-login-submit-text');
            submitSpinner = submitBtn.querySelector('.son-login-spinner');
        }
        usernameError = document.getElementById('sonLoginUsernameError');
        passwordError = document.getElementById('sonLoginPasswordError');

        // Ensure deviceDetail cookie
        ensureDeviceCookie();

        // Event: close button
        if (closeBtn) {
            closeBtn.addEventListener('click', function (e) {
                e.preventDefault();
                closeModal();
            });
        }
        overlay.addEventListener('click', function (e) {
            if (e.target === overlay) {
                closeModal();
            }
        });

        // Event: Escape key
        document.addEventListener('keydown', function (e) {
            if (!isModalOpen()) {
                return;
            }
            if (e.key === 'Escape') {
                closeModal();
                return;
            }
            if (e.key === 'Tab') {
                var focusable = Array.from(modal.querySelectorAll('button:not(:disabled), input:not(:disabled), a[href]'))
                    .filter(function (element) { return element.getClientRects().length > 0; });
                var first = focusable[0];
                var last = focusable[focusable.length - 1];
                if (e.shiftKey && document.activeElement === first) {
                    e.preventDefault();
                    last.focus();
                } else if (!e.shiftKey && document.activeElement === last) {
                    e.preventDefault();
                    first.focus();
                }
            }
        });

        // Event: password toggle
        if (passwordToggle && passwordInput) {
            passwordToggle.addEventListener('click', function (e) {
                e.preventDefault();
                togglePasswordVisibility();
            });
        }

        // Event: form submission
        if (form) {
            form.addEventListener('submit', function (e) {
                e.preventDefault();
                handleSubmit();
            });
        }

        // Clear error on input
        if (usernameInput) {
            usernameInput.addEventListener('input', function () {
                clearFieldError(usernameInput, usernameError);
            });
        }
        if (passwordInput) {
            passwordInput.addEventListener('input', function () {
                clearFieldError(passwordInput, passwordError);
            });
        }

        // Global delegate for opening modal (handles current and dynamically loaded triggers)
        document.addEventListener('click', function (e) {
            var trigger = e.target.closest('[data-login-modal-open], .son-login');
            if (trigger) {
                // If it's the login trigger in header or elsewhere, open modal
                e.preventDefault();
                openModal();
            }
        });

        // Check if URL specifies openLogin=1 or #login
        checkAutoOpen();
    }

    function ensureDeviceCookie() {
        try {
            if (window.utils && typeof window.utils.deviceDetail === 'function') {
                var detail = window.utils.deviceDetail();
                if (detail) {
                    document.cookie = 'deviceDetail=' + encodeURIComponent(detail) + '; path=/; max-age=86400; SameSite=Lax';
                }
            }
        } catch (err) {
            console.warn('Could not set deviceDetail cookie:', err);
        }
    }

    function isModalOpen() {
        return overlay && overlay.classList.contains('is-active');
    }

    function openModal() {
        if (!overlay) return;
        if (window.SonRegisterModal && window.SonRegisterModal.isOpen()) {
            window.SonRegisterModal.close();
        }
        if (!isModalOpen()) previousFocus = document.activeElement;
        overlay.classList.add('is-active');
        overlay.setAttribute('aria-hidden', 'false');

        // Focus first input
        setTimeout(function () {
            if (usernameInput && isModalOpen()) {
                usernameInput.focus({ preventScroll: true });
            }
        }, 150);
    }

    function closeModal() {
        if (!overlay) return;
        overlay.classList.remove('is-active');
        overlay.setAttribute('aria-hidden', 'true');
        hideAlert();
        clearAllErrors();
        if (previousFocus && previousFocus.isConnected) previousFocus.focus({ preventScroll: true });
    }

    function togglePasswordVisibility() {
        if (!passwordInput || !passwordToggle) return;
        var currentType = passwordInput.getAttribute('type');
        var eyeShow = passwordToggle.querySelector('.son-eye-show');
        var eyeHide = passwordToggle.querySelector('.son-eye-hide');

        if (currentType === 'password') {
            passwordInput.setAttribute('type', 'text');
            if (eyeShow) eyeShow.toggleAttribute('hidden', true);
            if (eyeHide) eyeHide.toggleAttribute('hidden', false);
        } else {
            passwordInput.setAttribute('type', 'password');
            if (eyeShow) eyeShow.toggleAttribute('hidden', false);
            if (eyeHide) eyeHide.toggleAttribute('hidden', true);
        }
        passwordToggle.setAttribute('aria-pressed', passwordInput.type === 'text' ? 'true' : 'false');
    }

    function showFieldError(inputEl, errorEl, message) {
        if (inputEl) {
            var wrap = inputEl.closest('.son-login-input-wrap');
            if (wrap) wrap.classList.add('has-error');
        }
        if (errorEl) {
            errorEl.textContent = message;
            errorEl.classList.add('is-visible');
        }
    }

    function clearFieldError(inputEl, errorEl) {
        if (inputEl) {
            var wrap = inputEl.closest('.son-login-input-wrap');
            if (wrap) wrap.classList.remove('has-error');
        }
        if (errorEl) {
            errorEl.textContent = '';
            errorEl.classList.remove('is-visible');
        }
    }

    function clearAllErrors() {
        clearFieldError(usernameInput, usernameError);
        clearFieldError(passwordInput, passwordError);
    }

    function showAlert(message, type) {
        if (!alertBox) return;
        alertBox.textContent = message;
        alertBox.className = 'son-login-alert ' + (type === 'success' ? 'is-success' : 'is-error');
        alertBox.hidden = false;
    }

    function hideAlert() {
        if (!alertBox) return;
        alertBox.hidden = true;
        alertBox.textContent = '';
        alertBox.className = 'son-login-alert';
    }

    function setLoading(isLoading) {
        if (!submitBtn) return;
        submitBtn.disabled = isLoading;
        if (submitText) {
            submitText.textContent = isLoading ? 'ĐANG XỬ LÝ...' : 'ĐĂNG NHẬP';
        }
        if (submitSpinner) {
            submitSpinner.hidden = !isLoading;
        }
    }

    function validate() {
        var isValid = true;
        clearAllErrors();
        hideAlert();

        var username = usernameInput ? usernameInput.value.trim() : '';
        var password = passwordInput ? passwordInput.value : '';

        if (!username) {
            showFieldError(usernameInput, usernameError, 'Vui lòng nhập số điện thoại hoặc email.');
            isValid = false;
        } else {
            var isPhone = /^0\d{9}$/.test(username);
            var isEmail = /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(username);
            if (!isPhone && !isEmail) {
                showFieldError(usernameInput, usernameError, 'Số điện thoại (10 chữ số bắt đầu bằng 0) hoặc email không hợp lệ.');
                isValid = false;
            }
        }

        if (!password) {
            showFieldError(passwordInput, passwordError, 'Vui lòng nhập mật khẩu.');
            isValid = false;
        }

        return isValid;
    }

    function getRecaptchaToken() {
        return new Promise(function (resolve) {
            if (overlay && overlay.getAttribute('data-local-customer') === 'true') {
                resolve('');
                return;
            }
            var siteKey = overlay ? overlay.getAttribute('data-recaptcha-sitekey') : '';
            if (!siteKey || typeof window.grecaptcha === 'undefined') {
                resolve('');
                return;
            }

            try {
                window.grecaptcha.ready(function () {
                    window.grecaptcha.execute(siteKey, { action: 'login' })
                        .then(function (token) {
                            resolve(token || '');
                        })
                        .catch(function () {
                            resolve('');
                        });
                });
            } catch (e) {
                resolve('');
            }
        });
    }

    function handleSubmit() {
        if (!validate()) return;

        ensureDeviceCookie();
        setLoading(true);

        getRecaptchaToken().then(function (token) {
            var root = window.UrlRoot || '/';
            if (!root.endsWith('/')) root += '/';
            var loginUrl = root + 'Home/Login';

            var formData = new URLSearchParams();
            formData.append('username', usernameInput.value.trim());
            formData.append('password', passwordInput.value);
            formData.append('recaptchaToken', token);
            var antiforgery = form.querySelector('input[name="__RequestVerificationToken"]');
            if (antiforgery) formData.append('__RequestVerificationToken', antiforgery.value);

            fetch(loginUrl, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8'
                },
                body: formData.toString()
            })
            .then(function (res) {
                if (!res.ok) {
                    throw new Error('Mã lỗi mạng: ' + res.status);
                }
                return res.json();
            })
            .then(function (data) {
                if (data && (data.ResponseCode > 0 || data.Status === true)) {
                    showAlert('Đăng nhập thành công! Đang chuyển hướng...', 'success');
                    setTimeout(function () {
                        if (data.Extend && data.Extend !== window.location.href) {
                            window.location.href = data.Extend;
                        } else {
                            window.location.reload();
                        }
                    }, 800);
                } else {
                    setLoading(false);
                    if (data && data.RequiresEmailVerification === true && window.SonRegisterModal) {
                        var accountName = usernameInput.value.trim();
                        passwordInput.value = '';
                        window.SonRegisterModal.openEmail(accountName);
                        return;
                    }
                    var msg = (data && data.Description) ? data.Description : 'Đăng nhập không thành công. Vui lòng kiểm tra lại thông tin.';
                    showAlert(msg, 'error');
                }
            })
            .catch(function (err) {
                setLoading(false);
                showAlert('Lỗi kết nối máy chủ. Vui lòng thử lại sau.', 'error');
                console.error('Login error:', err);
            });
        });
    }

    function checkAutoOpen() {
        var params = new URLSearchParams(window.location.search);
        if (params.get('openLogin') === '1' || window.location.hash === '#login') {
            openModal();
            // Clean up url without reload
            try {
                var newUrl = window.location.pathname;
                params.delete('openLogin');
                var search = params.toString();
                if (search) newUrl += '?' + search;
                if (window.location.hash && window.location.hash !== '#login') newUrl += window.location.hash;
                window.history.replaceState({}, document.title, newUrl);
            } catch (e) {
                // ignore
            }
        }
    }

    // Public API
    window.SonLoginModal = {
        open: openModal,
        close: closeModal,
        isOpen: isModalOpen
    };

    // Auto init on DOM ready
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();

