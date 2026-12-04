(() => {
    'use strict';

    const root = document.querySelector('.my-ticket');
    if (!root) {
        return;
    }

    const filterButtons = [...root.querySelectorAll('[data-ticket-filter]')];
    const rows = [...root.querySelectorAll('[data-ticket-row]')];
    const emptyFilter = root.querySelector('[data-ticket-empty-filter]');
    const modal = root.querySelector('[data-ticket-modal]');
    const dialog = root.querySelector('[data-ticket-dialog]');
    const content = root.querySelector('[data-ticket-modal-content]');
    const errorModal = root.querySelector('[data-ticket-error-modal]');
    const errorDialog = root.querySelector('[data-ticket-error-dialog]');
    const errorMessage = root.querySelector('[data-ticket-error-message]');
    const mobile = window.matchMedia('(max-width: 800px)');
    const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
    let previousFocus = null;
    let detailRequest = null;
    let qrSwiper = null;
    let qrActiveIndex = 0;

    filterButtons.forEach((button) => {
        button.addEventListener('click', () => {
            const selected = button.dataset.ticketFilter;
            filterButtons.forEach((item) => {
                const active = item === button;
                item.classList.toggle('is-active', active);
                item.setAttribute('aria-selected', String(active));
                item.tabIndex = active ? 0 : -1;
            });

            let visibleCount = 0;
            rows.forEach((row) => {
                row.hidden = selected !== 'all' && row.dataset.status !== selected;
                if (!row.hidden) {
                    visibleCount++;
                }
            });
            if (emptyFilter) {
                emptyFilter.hidden = visibleCount > 0;
            }
        });
        button.tabIndex = button.classList.contains('is-active') ? 0 : -1;
        button.addEventListener('keydown', (event) => {
            const index = filterButtons.indexOf(button);
            let nextIndex;
            if (event.key === 'ArrowRight') {
                nextIndex = (index + 1) % filterButtons.length;
            } else if (event.key === 'ArrowLeft') {
                nextIndex = (index + filterButtons.length - 1) % filterButtons.length;
            } else if (event.key === 'Home') {
                nextIndex = 0;
            } else if (event.key === 'End') {
                nextIndex = filterButtons.length - 1;
            } else {
                return;
            }
            event.preventDefault();
            filterButtons[nextIndex].click();
            filterButtons[nextIndex].focus();
            filterButtons[nextIndex].scrollIntoView({ block: 'nearest', inline: 'nearest' });
        });
    });

    const destroyQrSlider = () => {
        if (qrSwiper) {
            qrActiveIndex = qrSwiper.activeIndex;
            qrSwiper.destroy(true, true);
            qrSwiper = null;
        }
        const slider = content.querySelector('[data-ticket-qr-slider]');
        slider?.classList.remove('swiper');
        slider?.querySelector('.my-ticket__qr-list')?.classList.remove('swiper-wrapper');
        slider?.querySelectorAll('.my-ticket__qr-slide').forEach((slide) => {
            slide.classList.remove('swiper-slide');
            slide.removeAttribute('role');
            slide.removeAttribute('aria-label');
            slide.removeAttribute('aria-roledescription');
        });
    };

    const syncQrSlider = () => {
        if (!mobile.matches || modal.hidden) {
            destroyQrSlider();
            return;
        }
        const slider = content.querySelector('[data-ticket-qr-slider]');
        if (!slider || qrSwiper || typeof Swiper === 'undefined') {
            return;
        }
        const slides = slider.querySelectorAll('.my-ticket__qr-slide');
        const counter = content.querySelector('[data-ticket-qr-count]');
        slider.classList.add('swiper');
        slider.querySelector('.my-ticket__qr-list').classList.add('swiper-wrapper');
        slides.forEach((slide) => slide.classList.add('swiper-slide'));
        const updateCounter = (swiper) => {
            qrActiveIndex = swiper.activeIndex;
            counter.textContent = `${qrActiveIndex + 1}/${slides.length}`;
            counter.setAttribute('aria-label', `Vé ${qrActiveIndex + 1} trên ${slides.length}`);
        };
        qrSwiper = new Swiper(slider, {
            slidesPerView: 'auto',
            spaceBetween: 24,
            centeredSlides: false,
            initialSlide: Math.min(qrActiveIndex, slides.length - 1),
            watchOverflow: true,
            grabCursor: slides.length > 1,
            speed: reduceMotion.matches ? 0 : 450,
            autoplay: false,
            keyboard: { enabled: true, onlyInViewport: true },
            a11y: {
                enabled: true,
                containerRoleDescriptionMessage: 'Danh sách vé trượt',
                itemRoleDescriptionMessage: 'Vé điện tử',
                slideLabelMessage: 'Vé {{index}} trên {{slidesLength}}'
            },
            on: { init: updateCounter, slideChange: updateCounter }
        });
    };

    mobile.addEventListener('change', syncQrSlider);
    reduceMotion.addEventListener('change', () => {
        if (qrSwiper) {
            qrSwiper.params.speed = reduceMotion.matches ? 0 : 450;
        }
    });

    const resetContent = () => {
        detailRequest?.abort();
        detailRequest = null;
        destroyQrSlider();
        content.replaceChildren();
        qrActiveIndex = 0;
    };

    const initializeQrImages = () => {
        content.querySelectorAll('.my-ticket__qr-image').forEach((image) => {
            const wrap = image.closest('.my-ticket__qr-image-wrap');
            const retry = wrap.querySelector('[data-ticket-qr-retry]');
            const loaded = () => {
                wrap.classList.remove('has-error');
                retry.hidden = true;
            };
            const failed = () => {
                wrap.classList.add('has-error');
                retry.hidden = false;
            };
            image.addEventListener('load', loaded);
            image.addEventListener('error', failed);
            retry.addEventListener('click', () => {
                wrap.classList.remove('has-error');
                retry.hidden = true;
                image.src = image.src;
            });
            if (image.complete) {
                (image.naturalWidth ? loaded : failed)();
            }
        });
    };

    const closeModal = () => {
        modal.hidden = true;
        resetContent();
        document.body.classList.remove('my-ticket-modal-open');
        previousFocus?.focus();
    };

    const closeError = () => {
        errorModal.hidden = true;
        document.body.classList.remove('my-ticket-modal-open');
        previousFocus?.focus();
    };

    const showError = (message) => {
        modal.hidden = true;
        resetContent();
        errorMessage.textContent = message || 'Không thể hủy vé. Vui lòng thử lại sau.';
        errorModal.hidden = false;
        document.body.classList.add('my-ticket-modal-open');
        errorDialog.focus();
    };

    const openModal = async (type, orderId) => {
        if (!orderId) {
            return;
        }

        if (modal.hidden && errorModal.hidden) {
            previousFocus = document.activeElement;
        }
        resetContent();
        errorModal.hidden = true;
        modal.classList.toggle('my-ticket__modal--cancel', type === 'cancel');
        dialog.setAttribute('aria-label', type === 'cancel' ? 'Yêu cầu hủy vé hoàn tiền' : 'Thông tin vé');
        content.textContent = 'Đang tải thông tin vé...';
        modal.hidden = false;
        modal.scrollTop = 0;
        dialog.scrollTop = 0;
        document.body.classList.add('my-ticket-modal-open');
        dialog.focus();

        const url = new URL(type === 'cancel' ? root.dataset.ticketCancelUrl : root.dataset.ticketDetailUrl, window.location.href);
        url.searchParams.set('orderId', orderId);
        const request = new AbortController();
        detailRequest = request;
        try {
            const response = await fetch(url, { signal: request.signal, credentials: 'same-origin', headers: { 'X-Requested-With': 'XMLHttpRequest' } });
            if (request !== detailRequest || modal.hidden) {
                return;
            }
            if (response.redirected) {
                window.location.assign(response.url);
                return;
            }
            if (!response.ok) {
                throw new Error('Không thể tải thông tin vé. Vui lòng thử lại sau.');
            }
            const html = await response.text();
            if (request !== detailRequest || modal.hidden) {
                return;
            }
            content.innerHTML = html;
            qrActiveIndex = 0;
            initializeQrImages();
            syncQrSlider();
        } catch (reason) {
            if (!request.signal.aborted && request === detailRequest && !modal.hidden) {
                content.textContent = reason.message || 'Không thể tải thông tin vé. Vui lòng thử lại sau.';
            }
        } finally {
            if (request === detailRequest) {
                detailRequest = null;
            }
        }
    };

    root.addEventListener('click', (event) => {
        const opener = event.target.closest('[data-ticket-open]');
        if (opener) {
            openModal(opener.dataset.ticketOpen, opener.dataset.orderId);
            return;
        }
        if (event.target.closest('[data-ticket-error-close]')) {
            closeError();
            return;
        }
        if (event.target.closest('[data-ticket-close]')) {
            closeModal();
        }
    });

    document.addEventListener('keydown', (event) => {
        const activeDialog = !errorModal.hidden ? errorDialog : !modal.hidden ? dialog : null;
        if (!activeDialog) {
            return;
        }
        if (event.key === 'Tab') {
            const focusable = [...activeDialog.querySelectorAll('a[href], button, input, textarea, select, [tabindex]')]
                .filter((element) => !element.disabled && element.tabIndex >= 0 && element.getClientRects().length > 0);
            const first = focusable[0];
            const last = focusable[focusable.length - 1];
            if (!first) {
                event.preventDefault();
                activeDialog.focus();
            } else if (event.shiftKey && (document.activeElement === first || document.activeElement === activeDialog)) {
                event.preventDefault();
                last.focus();
            } else if (!event.shiftKey && (document.activeElement === last || document.activeElement === activeDialog)) {
                event.preventDefault();
                first.focus();
            }
        } else if (event.key === 'Escape' && !errorModal.hidden) {
            closeError();
        } else if (event.key === 'Escape' && !modal.hidden) {
            closeModal();
        }
    });

    root.addEventListener('input', (event) => {
        const field = event.target.closest('[data-ticket-cancel-form] textarea[name="reason"]');
        if (field?.value.trim()) {
            field.removeAttribute('aria-invalid');
            field.closest('form').querySelector('[data-ticket-cancel-error]').hidden = true;
        }
    });

    root.addEventListener('submit', async (event) => {
        const form = event.target.closest('[data-ticket-cancel-form]');
        if (!form) {
            return;
        }
        event.preventDefault();

        const reason = form.elements.namedItem('reason').value.trim();
        const inlineError = form.querySelector('[data-ticket-cancel-error]');
        if (!reason) {
            inlineError.textContent = 'Vui lòng nhập lý do hủy vé.';
            inlineError.hidden = false;
            form.elements.namedItem('reason').setAttribute('aria-invalid', 'true');
            form.elements.namedItem('reason').focus();
            return;
        }

        inlineError.hidden = true;
        form.elements.namedItem('reason').removeAttribute('aria-invalid');
        const submitButton = form.querySelector('[type="submit"]');
        if (submitButton.disabled) {
            return;
        }
        submitButton.disabled = true;
        const submitLabel = submitButton.textContent;
        submitButton.textContent = 'ĐANG XỬ LÝ...';

        try {
            const response = await fetch(root.dataset.ticketCancelUrl, {
                method: 'POST',
                credentials: 'same-origin',
                headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8', Accept: 'application/json' },
                body: new URLSearchParams({ orderId: form.dataset.orderId, reason })
            });
            if (!form.isConnected || modal.hidden) {
                return;
            }
            if (response.redirected) {
                window.location.assign(response.url);
                return;
            }
            if (!response.ok) {
                throw new Error('Không thể hủy vé. Vui lòng thử lại sau.');
            }
            const result = await response.json();
            if (!form.isConnected || modal.hidden) {
                return;
            }
            if (!result.success) {
                showError(result.message);
                return;
            }

            const indexUrl = new URL(root.dataset.ticketIndexUrl, window.location.href);
            indexUrl.searchParams.set('detail', form.dataset.orderId);
            window.location.assign(indexUrl);
        } catch (reasonError) {
            if (form.isConnected && !modal.hidden) {
                showError(reasonError.message);
            }
        } finally {
            submitButton.disabled = false;
            submitButton.textContent = submitLabel;
        }
    });

    const search = new URLSearchParams(window.location.search);
    const initialDetail = search.get('detail');
    const initialCancel = search.get('cancel');
    if (initialDetail && /^\d+$/.test(initialDetail)) {
        openModal('detail', initialDetail);
    } else if (initialCancel && /^\d+$/.test(initialCancel)) {
        openModal('cancel', initialCancel);
    }
})();
