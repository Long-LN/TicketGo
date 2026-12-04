(() => {
    if (typeof Swiper === 'undefined') return;

    const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
    document.querySelectorAll('.home-events__group').forEach(group => {
        const carousel = group.querySelector('.home-show-list--carousel');
        const controls = group.querySelector('[data-home-carousel-controls]');
        if (!carousel || !controls) return;

        new Swiper(carousel, {
            slidesPerView: 1.24,
            spaceBetween: 14,
            watchOverflow: true,
            speed: reducedMotion.matches ? 0 : 360,
            navigation: {
                prevEl: controls.querySelector('[data-home-prev]'),
                nextEl: controls.querySelector('[data-home-next]')
            },
            a11y: {
                enabled: true,
                containerRoleDescriptionMessage: 'Danh sách thẻ trượt',
                prevSlideMessage: 'Xem thẻ trước',
                nextSlideMessage: 'Xem thẻ tiếp theo',
                slideLabelMessage: '{{index}} / {{slidesLength}}'
            },
            breakpoints: {
                540: { slidesPerView: 2, spaceBetween: 16 },
                760: { slidesPerView: 3, spaceBetween: 18 },
                1050: { slidesPerView: 4, spaceBetween: 20 }
            }
        });

        controls.hidden = false;
    });
})();
