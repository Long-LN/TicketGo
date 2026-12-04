(() => {
    const home = document.querySelector('[data-home-media-fallback]');
    if (!home) {
        return;
    }

    const mediaSelector = '.banner__photo, .home-show-card__poster > img, .home-video__image, .home-partner img, .home-news-card__image img, .news-design__image-link > img, .news-design__article img, .show-card__poster > img, .show-details__poster > img, .show-details__gallery img, .show-details__content img, .service-card__image, .service-hero__image, .service-detail-summary img, .service-rich-content img';
    const applyFallback = (image) => {
        if (!(image instanceof HTMLImageElement) || !image.matches(mediaSelector) || image.dataset.fallbackApplied) {
            return;
        }

        image.dataset.fallbackApplied = 'true';
        image.src = home.dataset.homeMediaFallback;
    };

    home.addEventListener('error', (event) => applyFallback(event.target), true);
    home.querySelectorAll(mediaSelector).forEach((image) => {
        if (image.complete && image.naturalWidth === 0) {
            applyFallback(image);
        }
    });
})();
