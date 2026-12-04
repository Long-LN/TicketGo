document.addEventListener('DOMContentLoaded', () => {
    if (typeof Swiper === 'undefined') {
        return;
    }

    const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    const fields = document.querySelector('.about-fields__grid');
    const people = document.querySelector('.about-team__people');

    if (fields && fields.children.length > 0) {
        new Swiper('.about-fields__swiper', {
            speed: reduceMotion ? 0 : 500,
            rewind: true,
            slidesPerView: 'auto',
            spaceBetween: 20,
            autoplay: false,
            watchOverflow: true,
            centerInsufficientSlides: true,
            pagination: { el: '.about-fields__pagination', clickable: true },
            breakpoints: {
                801: { slidesPerView: 2, spaceBetween: 12 },
                1001: { slidesPerView: 3, spaceBetween: 20 }
            },
            a11y: { enabled: true }
        });
    }

    if (people && people.children.length > 0) {
        new Swiper('.about-team__swiper', {
            rewind: true,
            autoplay: false,
            watchOverflow: true,
            centerInsufficientSlides: true,
            speed: reduceMotion ? 0 : 500,
            slidesPerView: 1,
            spaceBetween: 12,
            navigation: { prevEl: '[data-team-previous]', nextEl: '[data-team-next]' },
            breakpoints: {
                801: { slidesPerView: 2, spaceBetween: 24 },
                1001: { slidesPerView: 4, spaceBetween: 12 },
                1400: { slidesPerView: 4, spaceBetween: 32 },
                1800: { slidesPerView: 4, spaceBetween: 52 },
                2400: { slidesPerView: 4, spaceBetween: 72 }
            },
            a11y: { enabled: true }
        });
    }
});
