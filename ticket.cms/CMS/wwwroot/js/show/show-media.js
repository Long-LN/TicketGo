// Ảnh chờ tải thuộc từng form; chọn file lỗi không được làm mất ảnh hợp lệ đã chọn.
function disposeShowEditor(form) {
    if (!form) return;
    form.showMedia?.dispose();
    const description = $(form).find('#Description');
    if (description.data('summernote')) {
        if (description.summernote('fullscreen.isFullscreen')) description.summernote('fullscreen.toggle');
        description.summernote('destroy');
    }
    $(form).find('.select2-hidden-accessible').select2('destroy');
}

function initShowMedia(form) {
    if (form.dataset.readonly === 'true') return;
    const existing = Array.from(form.querySelectorAll('[data-gallery-url]'), item => item.dataset.galleryUrl);
    const removed = new Set();
    let pending = [], rejected = [], nextId = 0, disposed = false;
    const singles = {
        AvatarImage: { preview: '#avatarPreview', error: '#avatarError', label: 'Ảnh đại diện', candidate: null },
        PosterImage: { preview: '#posterPreview', error: '#posterError', label: 'Poster', candidate: null }
    };
    function rejectReason(file) {
        const extension = /\.(jpe?g|png|webp)$/i;
        if (!extension.test(file.name) || (file.type && !file.type.startsWith('image/')))
            return file.name + ': chỉ chấp nhận ảnh JPG, JPEG, PNG hoặc WebP tĩnh.';
        if (!file.size || file.size > 20 * 1024 * 1024)
            return file.name + ': ảnh phải có dữ liệu và không quá 20 MiB.';
        return '';
    }
    function image(src, alt) {
        const img = document.createElement('img');
        img.src = src; img.alt = alt;
        return img;
    }
    Object.entries(singles).forEach(([name, state]) => {
        form.querySelector('#' + name).addEventListener('change', function () {
            if (disposed) return;
            const file = this.files[0];
            this.value = '';
            if (form.dataset.saving === 'true') return;
            if (!file) return;
            const error = rejectReason(file);
            form.querySelector(state.error).textContent = error;
            if (error) return;
            if (state.candidate) URL.revokeObjectURL(state.candidate.url);
            state.candidate = { file, url: URL.createObjectURL(file) };
            const img = image(state.candidate.url, state.label + ' mới: ' + file.name);
            img.className = 'media-preview-img';
            form.querySelector(state.preview).replaceChildren(img);
        });
    });
    function renderGallery() {
        const preview = form.querySelector('#preview');
        preview.replaceChildren();
        function append(src, label, onRemove, kind) {
            const wrapper = document.createElement('div');
            wrapper.className = 'img-wrapper'; wrapper.dataset.mediaKind = kind;
            const img = image(src, label); img.className = 'img-preview';
            const button = document.createElement('button');
            button.type = 'button'; button.className = 'icon-del-image btn btn-sm btn-danger';
            button.textContent = '×'; button.title = button.ariaLabel = 'Xóa ' + label;
            button.addEventListener('click', function () {
                if (!disposed && form.dataset.saving !== 'true') onRemove();
            });
            wrapper.append(img, button); preview.append(wrapper);
        }
        existing.forEach((url, index) => {
            if (!removed.has(index)) append(url, 'ảnh đã lưu ' + (index + 1), () => {
                removed.add(index); renderGallery();
            }, 'persisted');
        });
        pending.forEach(item => append(item.url, 'ảnh mới ' + item.file.name, () => {
            URL.revokeObjectURL(item.url);
            pending = pending.filter(candidate => candidate.id !== item.id);
            renderGallery();
        }, 'pending'));
        form.querySelector('#GalleryChanged').value = String(removed.size > 0 || pending.length > 0);
    }
    form.querySelector('#PostersImage').addEventListener('change', function () {
        if (disposed) return;
        if (form.dataset.saving === 'true') {
            this.value = '';
            return;
        }
        rejected = [];
        Array.from(this.files).forEach(file => {
            const reason = rejectReason(file);
            if (reason) rejected.push({ file, reason });
            else pending.push({ id: nextId++, file, url: URL.createObjectURL(file) });
        });
        this.value = '';
        form.querySelector('#galleryError').textContent = rejected.map(item => item.reason).join(' ');
        renderGallery();
    });
    form.showMedia = {
        write(data) {
            if (disposed) return;
            Object.entries(singles).forEach(([name, state]) => {
                data.delete(name);
                if (state.candidate) data.append(name, state.candidate.file);
            });
            data.delete('PostersImage');
            data.delete('GalleryUrlsJson');
            const changed = removed.size > 0 || pending.length > 0;
            data.set('GalleryChanged', String(changed));
            // Không gửi URL và không sửa thì giữ nguyên; khi sửa, ảnh tải mới vẫn có thể tạo bộ sưu tập mới.
            if (changed) existing.forEach((url, index) => {
                if (!removed.has(index)) data.append('GalleryUrlsJson', url);
            });
            pending.forEach(item => data.append('PostersImage', item.file));
        },
        dispose() {
            if (disposed) return;
            disposed = true;
            Object.values(singles).forEach(state => {
                if (state.candidate) URL.revokeObjectURL(state.candidate.url);
            });
            pending.forEach(item => URL.revokeObjectURL(item.url));
            pending = []; rejected = [];
        }
    };
    renderGallery();
}
