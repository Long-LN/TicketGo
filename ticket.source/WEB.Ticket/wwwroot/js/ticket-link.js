(() => {
    const page = document.querySelector('.ticket-link');
    if (!page) {
        return;
    }

    page.querySelectorAll('.ticket-link__qr-image').forEach(image => {
        const code = image.closest('.qr-code');
        const retry = code.querySelector('.ticket-link__qr-retry');
        image.addEventListener('load', () => {
            image.classList.add('is-loaded');
            code.classList.add('is-loaded');
            code.classList.remove('has-error');
            retry.hidden = true;
        });
        image.addEventListener('error', () => {
            image.classList.remove('is-loaded');
            code.classList.remove('is-loaded');
            code.classList.add('has-error');
            retry.hidden = false;
        });
        retry.addEventListener('click', () => {
            code.classList.remove('has-error');
            retry.hidden = true;
            image.src = image.src;
        });
        if (image.complete) {
            image.dispatchEvent(new Event(image.naturalWidth ? 'load' : 'error'));
        }
    });

    const slider = page.querySelector('.ticket-list-container');
    if (!slider || typeof Swiper === 'undefined') {
        return;
    }
    const count = slider.querySelectorAll('.swiper-slide').length;
    const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
    new Swiper(slider, {
        slidesPerView: 'auto',
        spaceBetween: 3,
        centeredSlides: true,
        initialSlide: window.matchMedia('(max-width: 800px)').matches ? Math.min(1, count - 1) : 0,
        watchOverflow: true,
        grabCursor: true,
        speed: reduceMotion.matches ? 0 : 450,
        autoplay: false,
        keyboard: { enabled: true, onlyInViewport: true },
        a11y: {
            enabled: true,
            containerRoleDescriptionMessage: 'Danh sách vé trượt',
            itemRoleDescriptionMessage: 'Vé check-in',
            slideLabelMessage: '{{index}} / {{slidesLength}}'
        },
        pagination: count > 1 ? { el: page.querySelector('.ticket-count'), type: 'fraction' } : false,
        breakpoints: {
            801: {
                slidesPerView: 4,
                spaceBetween: 30,
                centeredSlides: false,
                pagination: count > 1 ? { el: page.querySelector('.ticket-count-pc'), type: 'bullets', clickable: true } : false
            }
        },
        on: {
            init(swiper) {
                slider.classList.toggle('is-centered', swiper.params.slidesPerView === 4 && count <= 4);
            },
            breakpoint(swiper, params) {
                slider.classList.toggle('is-centered', params.slidesPerView === 4 && count <= 4);
            }
        }
    });
})();
