(() => {
    const initializeBanners = () => {
        const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

        document.querySelectorAll('.banner').forEach(banner => {
            const swiperElement = banner.querySelector('.banner__swiper');
            const paginationElement = banner.querySelector('.banner__pagination');
            const isHome = banner.classList.contains('banner--home');

            if (isHome) {
                banner.querySelectorAll('[data-banner-shape]').forEach(overlay => {
                    const shape = (overlay.dataset.bannerShape || '').trim();
                    overlay.style.backgroundImage = '';
                    overlay.style.backgroundColor = '';
                    if (!shape || shape.length > 500 || !/^[a-z0-9#.,()%+\s-]+$/i.test(shape)) {
                        return;
                    }
                    const functions = shape.match(/[a-z-]+(?=\()/gi) || [];
                    if (functions.some(name => !/^(?:(?:repeating-)?(?:linear|radial|conic)-gradient|rgba?|hsla?|hwb|lab|lch|oklab|oklch|color)$/i.test(name))) {
                        return;
                    }
                    if (!window.CSS || typeof window.CSS.supports !== 'function') {
                        return;
                    }
                    if (window.CSS.supports('background-image', shape)) {
                        overlay.style.backgroundImage = shape;
                    } else if (window.CSS.supports('background-color', shape)) {
                        overlay.style.backgroundColor = shape;
                    }
                });
                banner.querySelectorAll('.banner__home-pattern').forEach(pattern => {
                    pattern.addEventListener('error', () => { pattern.hidden = true; }, { once: true });
                    if (pattern.complete && pattern.naturalWidth === 0) {
                        pattern.hidden = true;
                    }
                });
            }

            if (typeof Swiper === 'undefined' || !swiperElement || swiperElement.swiper) {
                return;
            }

            const updateHomeSlides = swiper => {
                if (!isHome) {
                    return;
                }
                swiper.slides.forEach((slide, index) => {
                    const active = index === swiper.activeIndex;
                    slide.inert = !active;
                    slide.setAttribute('aria-hidden', String(!active));
                });
            };

            new Swiper(swiperElement, {
                loop: Boolean(paginationElement),
                effect: 'fade',
                fadeEffect: { crossFade: true },
                speed: reduceMotion ? 0 : 650,
                autoplay: reduceMotion || !paginationElement ? false : {
                    delay: 5000,
                    disableOnInteraction: false,
                    pauseOnMouseEnter: true
                },
                pagination: paginationElement ? { el: paginationElement, clickable: true } : false,
                a11y: { enabled: true },
                on: { init: updateHomeSlides, slideChange: updateHomeSlides }
            });
        });
    };

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initializeBanners, { once: true });
    } else {
        initializeBanners();
    }
})();
