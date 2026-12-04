// Shared list presentation for Venue, Hall and Show; request flow stays with each page.
window.Wp1Pagination = {
    render: function (total, page, size) {
        total = Number(total); page = Number(page); size = Number(size);
        if (!Number.isInteger(total) || total < 0 || !Number.isInteger(page) || page < 1 || !Number.isInteger(size) || size < 1) return '';
        if (total === 0) return '<span class="wp1-pager-summary">Tổng: 0 bản ghi</span>';
        const pages = Math.ceil(total / size);
        page = Math.min(page, pages);
        const first = (page - 1) * size + 1, last = Math.min(page * size, total);
        const button = function (target, text, disabled, current) {
            return '<button type="button" class="wp1-pager-button' + (current ? ' is-current' : '') + '" data-page="' + target + '"' +
                (disabled ? ' disabled' : '') + (current ? ' aria-current="page"' : '') +
                ' aria-label="' + (text === 'Trước' ? 'Trang trước' : text === 'Sau' ? 'Trang sau' : 'Trang ' + target) + '">' + text + '</button>';
        };
        const numbers = [...new Set([1, ...Array.from({ length: 5 }, (_, i) => page - 2 + i), pages])].filter(n => n >= 1 && n <= pages).sort((a, b) => a - b);
        let controls = button(Math.max(1, page - 1), 'Trước', page === 1, false);
        numbers.forEach(function (number, index) {
            if (index > 0 && number - numbers[index - 1] > 1) controls += '<span class="wp1-pager-ellipsis" aria-hidden="true">…</span>';
            controls += button(number, String(number), number === page, number === page);
        });
        controls += button(Math.min(pages, page + 1), 'Sau', page === pages, false);
        return '<span class="wp1-pager-summary">Hiển thị ' + first + '–' + last + ' / ' + total + ' bản ghi</span>' +
            '<nav aria-label="Phân trang danh sách">' + controls + '<span class="wp1-pager-position">Trang ' + page + ' / ' + pages + '</span></nav>';
    }
};
