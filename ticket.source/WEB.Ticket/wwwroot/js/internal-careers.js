(() => {
    document.querySelectorAll('[data-career-form]').forEach(form => {
        const fileInput = form.querySelector('input[type="file"]');
        const fileName = form.querySelector('[data-career-file-name]');
        const submitButton = form.querySelector('[type="submit"]');
        let submitting = false;
        form.addEventListener('submit', event => {
            if (submitting || !form.checkValidity()) {
                event.preventDefault();
                return;
            }
            submitting = true;
            submitButton.disabled = true;
            form.setAttribute('aria-busy', 'true');
        });
        window.addEventListener('pageshow', event => {
            if (event.persisted) {
                submitting = false;
                submitButton.disabled = false;
                form.removeAttribute('aria-busy');
            }
        });
        fileInput.addEventListener('change', () => {
            const file = fileInput.files[0];
            fileName.textContent = file?.name || 'hoặc kéo thả file vào đây';
            fileInput.setCustomValidity('');
            if (file && (file.size > 10 * 1024 * 1024 || !/\.(pdf|doc|docx)$/i.test(file.name))) {
                fileInput.setCustomValidity('CV phải là PDF, DOC hoặc DOCX và không quá 10 MB.');
            }
        });
    });
})();
