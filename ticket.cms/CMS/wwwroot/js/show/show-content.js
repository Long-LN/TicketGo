function initShowContent(form) {
    const readOnly = form.dataset.readonly === 'true';
    const presets = [
        ['', 'Không chọn'], ['fa-heart', 'Trái tim', 'values'], ['fa-star', 'Ngôi sao', 'values'],
        ['fa-lightbulb', 'Ý tưởng / Ánh sáng', 'values'], ['fa-leaf', 'Thiên nhiên', 'values'], ['fa-users', 'Cộng đồng', 'values'],
        ['fa-theater-masks', 'Sân khấu', 'arts'], ['fa-music', 'Âm nhạc', 'arts'], ['fa-crown', 'Vương miện', 'values'],
        ['fa-shield-alt', 'Can đảm', 'values'], ['fa-handshake', 'Hợp tác', 'values'], ['fa-feather', 'Sáng tạo', 'values'],
        ['fa-graduation-cap', 'Giáo dục', 'values'], ['fa-dove', 'Hòa bình', 'values'], ['fa-smile', 'Niềm vui', 'values'],
        ['fa-award', 'Thành tựu', 'values'], ['fa-seedling', 'Phát triển', 'values'], ['fa-globe', 'Thế giới', 'arts'],
        ['fa-book-open', 'Tri thức', 'values'], ['fa-gem', 'Giá trị', 'values'], ['fa-bullseye', 'Mục tiêu', 'values'],
        ['fa-user-tie', 'Đạo diễn', 'roles'], ['fa-pen-nib', 'Biên kịch', 'roles'], ['fa-magic', 'Hiệu ứng', 'roles'],
        ['fa-palette', 'Mỹ thuật', 'arts'], ['fa-drum', 'Nhạc công', 'roles'], ['fa-camera', 'Nhiếp ảnh', 'roles'],
        ['fa-microphone', 'Ca sĩ', 'roles'], ['fa-film', 'Điện ảnh', 'arts'], ['fa-video', 'Quay phim', 'roles'],
        ['fa-headphones', 'Âm thanh', 'roles'], ['fa-paint-brush', 'Thiết kế', 'roles'], ['fa-cogs', 'Kỹ thuật', 'roles'],
        ['fa-house-user', 'Gia đình', 'values'], ['fa-fire', 'Ngọn lửa / Dũng cảm', 'values'],
        ['fa-bolt', 'Tia chớp / Trí tưởng tượng', 'values'], ['fa-hands-helping', 'Tương trợ', 'values'],
        ['fa-balance-scale', 'Trách nhiệm / Công bằng', 'values'], ['fa-recycle', 'Bền vững / Tái chế', 'values'],
        ['fa-feather-alt', 'Lông vũ / Tác giả', 'roles'], ['fa-chair', 'Ghế (xấp xỉ ghế đạo diễn)', 'roles'],
        ['fa-guitar', 'Nhạc công guitar', 'roles'], ['fa-running', 'Chuyển động / Biên đạo', 'roles'],
        ['fa-tshirt', 'Trang phục', 'roles'], ['fa-drafting-compass', 'Thiết kế sân khấu', 'roles'],
        ['fa-tools', 'Chế tác / Hậu đài', 'roles'], ['fa-volume-up', 'Loa / Âm thanh', 'roles'],
        ['fa-hat-wizard', 'Ảo thuật / Xiếc', 'arts'], ['fa-ticket-alt', 'Sự kiện văn hóa', 'arts'],
        ['fa-hand-holding-heart', 'Quan tâm / Sẻ chia', 'values'], ['fa-fist-raised', 'Nghị lực', 'values'],
        ['fa-brain', 'Tư duy', 'values'], ['fa-puzzle-piece', 'Giải quyết vấn đề', 'values'],
        ['fa-universal-access', 'Hòa nhập', 'values'], ['fa-user-shield', 'Bảo vệ / An toàn', 'values'],
        ['fa-people-carry', 'Đồng đội', 'values'], ['fa-rocket', 'Khát vọng', 'values'],
        ['fa-user-edit', 'Biên tập', 'roles'], ['fa-user-cog', 'Quản lý sản xuất', 'roles'],
        ['fa-cut', 'May / Đạo cụ', 'roles'], ['fa-sliders-h', 'Hòa âm / Điều khiển âm thanh', 'roles'],
        ['fa-shoe-prints', 'Bước chân / Múa', 'arts'], ['fa-record-vinyl', 'Thu âm', 'arts'],
        ['fa-landmark', 'Di sản văn hóa', 'arts'], ['fa-broadcast-tower', 'Phát sóng', 'arts']
    ];
    function iconDisplay(value, label) {
        const display = document.createElement('span');
        display.className = 'show-icon-display';
        display.title = label;
        const icon = document.createElement('i');
        icon.className = 'far fa-question-circle';
        icon.setAttribute('aria-hidden', 'true');
        // Only use safe Font Awesome classes for display; never rewrite the stored value.
        if (/^(?:(?:fa|fas|far|fab)\s+)?fa-[a-z0-9-]+$/.test(value)) {
            const probe = document.createElement('i');
            probe.className = value.startsWith('fa-') ? 'fas ' + value : value;
            probe.hidden = true;
            document.body.append(probe);
            const glyph = getComputedStyle(probe, '::before').content;
            if (glyph && !['none', 'normal', '""', "''"].includes(glyph)) icon.className = probe.className;
            probe.remove();
        }
        if (!value) icon.className = 'fas fa-minus';
        display.append(icon, document.createTextNode(label));
        return display;
    }
    function initIcons(row) {
        row.querySelectorAll('[data-icon]').forEach(input => {
            const choices = presets.slice();
            if (!choices.some(([value]) => value === input.value)) {
                const storedName = input.value.replace(/^(?:fa|fas|far|fab)\s+/, '');
                const preset = presets.find(([value]) => value === storedName);
                choices.push([input.value, preset ? preset[1] : 'Biểu tượng đã lưu']);
            }
            const select = document.createElement('select');
            select.className = 'form-control show-icon-select';
            select.setAttribute('aria-label', 'Chọn biểu tượng');
            // Groups organize the shared catalog; both sections offer every group.
            const groups = new Map();
            const groupLabels = { values: 'Giá trị cốt lõi', roles: 'Vai trò / Chế tác', arts: 'Nghệ thuật / Văn hóa' };
            choices.forEach(([value, label, group]) => {
                const option = document.createElement('option');
                option.value = value; option.textContent = label;
                if (group) {
                    if (!groups.has(group)) {
                        const optgroup = document.createElement('optgroup');
                        optgroup.label = groupLabels[group];
                        groups.set(group, optgroup);
                        select.append(optgroup);
                    }
                    groups.get(group).append(option);
                } else {
                    select.append(option);
                }
            });
            select.value = input.value;
            if (readOnly) {
                input.after(iconDisplay(input.value, select.selectedOptions[0].textContent));
                return;
            }
            $(select).on('change', () => {
                input.value = select.value;
                input.dispatchEvent(new Event('input', { bubbles: true }));
            });
            input.after(select);
            $(select).select2({
                minimumResultsForSearch: 10,
                width: '100%',
                dropdownParent: $(input).closest('.show-icon-field'),
                dropdownCssClass: 'show-icon-dropdown',
                templateResult: option => option.children ? option.text : $(iconDisplay(option.id || '', option.text)),
                templateSelection: option => $(iconDisplay(option.id || '', option.text))
            });
        });
    }
    form.querySelectorAll('[data-show-content]').forEach(section => {
        const prefix = section.dataset.showContent;
        const rows = section.querySelector('.content-rows');
        const changed = form.querySelector('#' + prefix + 'Changed');
        let nextIndex = rows.children.length;
        initIcons(rows);
        if (readOnly) return;

        section.addEventListener('input', () => { changed.value = 'true'; });
        section.addEventListener('click', event => {
            const remove = event.target.closest('.remove-content-row');
            if (remove) {
                const row = remove.closest('.content-row');
                $(row).find('.show-icon-select').select2('destroy');
                row.remove();
                changed.value = 'true';
                return;
            }
            if (!event.target.closest('.add-content-row')) return;

            const row = section.querySelector('template').content.firstElementChild.cloneNode(true);
            const index = nextIndex++;
            const key = row.querySelector('[data-index]');
            key.name = prefix + '.Index';
            key.value = index;
            row.querySelectorAll('[data-field]').forEach(input => {
                input.name = prefix + '[' + index + '].' + input.dataset.field;
            });
            rows.append(row);
            initIcons(row);
            changed.value = 'true';
        });
    });
}
