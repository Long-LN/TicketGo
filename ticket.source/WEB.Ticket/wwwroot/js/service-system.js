(() => {
    document.querySelectorAll('a[href="#service-registration"]').forEach(link => {
        link.addEventListener('click', event => {
            const registration = document.getElementById('service-registration');
            if (!registration || event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) {
                return;
            }

            event.preventDefault();
            registration.scrollIntoView({
                behavior: window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth',
                block: 'start'
            });
            if (window.location.hash !== '#service-registration') {
                window.history.pushState(null, '', '#service-registration');
            }
        });
    });

    const form = document.querySelector('[data-service-form]');
    if (!form) {
        return;
    }

    document.querySelectorAll('[data-service-interest]').forEach(link => {
        link.addEventListener('click', () => {
            const interest = form.elements.namedItem('InterestedProject');
            if (interest instanceof HTMLInputElement) {
                interest.value = link.dataset.serviceInterest.slice(0, interest.maxLength);
            }
        });
    });
})();
