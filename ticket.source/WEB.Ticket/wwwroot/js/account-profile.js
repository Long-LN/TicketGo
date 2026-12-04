(() => {
    'use strict';

    const card = document.querySelector('[data-profile-card]');
    if (!card) {
        return;
    }

    const view = card.querySelector('[data-profile-view]');
    const form = card.querySelector('[data-profile-form]');
    const editButton = card.querySelector('[data-profile-edit]');
    const cancelButton = card.querySelector('[data-profile-cancel]');
    const saveButton = card.querySelector('[data-profile-save]');
    const error = card.querySelector('[data-profile-error]');
    const fullnameInput = form.elements.namedItem('fullname');
    const emailInput = form.elements.namedItem('email');
    const dobInput = form.elements.namedItem('dob');
    const genderInput = form.elements.namedItem('gender');
    const dobDisplay = card.querySelector('[data-profile-date-display]');
    const saveLabel = saveButton.textContent;
    let saved = {
        fullname: fullnameInput.value,
        email: emailInput.value,
        dob: dobInput.value,
        gender: genderInput.value
    };

    const showError = (message) => {
        error.textContent = message;
        error.hidden = !message;
    };

    const updateDobDisplay = () => {
        dobDisplay.textContent = dobInput.value ? dobInput.value.split('-').reverse().join('/') : 'Ngày/tháng/năm';
        dobDisplay.classList.toggle('is-empty', !dobInput.value);
    };
    dobInput.addEventListener('input', updateDobDisplay);
    updateDobDisplay();

    const setEditing = (editing) => {
        card.dataset.mode = editing ? 'edit' : 'view';
        view.hidden = editing;
        form.hidden = !editing;
        editButton.setAttribute('aria-expanded', String(editing));
        showError('');
        updateDobDisplay();
        if (editing) {
            fullnameInput.focus();
        } else {
            editButton.focus({ preventScroll: true });
        }
    };

    editButton.addEventListener('click', () => {
        setEditing(true);
    });

    cancelButton.addEventListener('click', () => {
        fullnameInput.value = saved.fullname;
        emailInput.value = saved.email;
        dobInput.value = saved.dob;
        genderInput.value = saved.gender;
        setEditing(false);
    });

    form.addEventListener('submit', async (event) => {
        event.preventDefault();
        if (saveButton.disabled) {
            return;
        }
        showError('');

        const fullname = fullnameInput.value.trim();
        const email = emailInput.value.trim();
        const dob = dobInput.value;
        const gender = genderInput.value;

        if (!fullname) {
            showError('Vui lòng nhập họ và tên.');
            fullnameInput.focus();
            return;
        }
        if (!email) {
            showError('Vui lòng nhập Email.');
            emailInput.focus();
            return;
        }
        if (emailInput.validity.typeMismatch) {
            showError('Email không hợp lệ.');
            emailInput.focus();
            return;
        }
        if (dobInput.validity.rangeOverflow) {
            showError('Ngày sinh không được lớn hơn ngày hiện tại.');
            dobInput.focus();
            return;
        }

        saveButton.disabled = true;
        cancelButton.disabled = true;
        form.setAttribute('aria-busy', 'true');
        saveButton.textContent = 'Đang lưu...';

        try {
            const response = await fetch(card.dataset.updateUrl, {
                method: 'POST',
                credentials: 'same-origin',
                headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
                body: JSON.stringify({
                    fullname,
                    email,
                    dob: dob || null,
                    gender: gender ? Number(gender) : null
                })
            });
            if (!response.ok) {
                throw new Error('Không thể lưu thông tin. Vui lòng thử lại sau.');
            }

            const result = await response.json();
            if (!result.success) {
                showError(result.message || 'Không thể lưu thông tin. Vui lòng thử lại sau.');
                return;
            }

            saved = { fullname, email, dob, gender };
            fullnameInput.value = fullname;
            emailInput.value = email;
            card.querySelector('[data-profile-fullname]').textContent = fullname;
            card.querySelector('[data-profile-email]').textContent = email;
            card.querySelector('[data-profile-dob]').textContent = dob
                ? dob.split('-').reverse().join('/')
                : 'Chưa cập nhật';
            card.querySelector('[data-profile-gender]').textContent =
                { '1': 'Nam', '2': 'Nữ', '3': 'Khác' }[gender] || 'Chưa cập nhật';
            document.querySelectorAll('.son-account__name, .son-account__mobile-heading > span:last-child').forEach((headerName) => {
                headerName.textContent = fullname;
            });
            const accountSummary = document.querySelector('.son-account > summary');
            if (accountSummary) {
                accountSummary.title = fullname;
                accountSummary.setAttribute('aria-label', `Tài khoản của ${fullname}`);
            }
            setEditing(false);
        } catch (reason) {
            showError(reason.message || 'Có lỗi xảy ra. Vui lòng thử lại sau.');
        } finally {
            saveButton.disabled = false;
            cancelButton.disabled = false;
            form.removeAttribute('aria-busy');
            saveButton.textContent = saveLabel;
        }
    });
})();
