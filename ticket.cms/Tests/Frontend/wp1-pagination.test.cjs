const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs'), path = require('node:path'), vm = require('node:vm');
const window = {};
vm.runInNewContext(fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/wp1-pagination.js'), 'utf8'), { window });
const render = window.Wp1Pagination.render;

test('empty, single page and invalid metadata expose no misleading navigation', () => {
    assert.equal(render(0, 1, 20), '<span class="wp1-pager-summary">Tổng: 0 bản ghi</span>');
    const html = render(8, 1, 20);
    assert.match(html, /Hiển thị 1–8 \/ 8 bản ghi/);
    assert.match(html, /Trang 1 \/ 1/);
    assert.equal((html.match(/<button/g) || []).length, 3);
    assert.equal((html.match(/ disabled/g) || []).length, 3);
    assert.match(html, /aria-current="page"/);
    for (const args of [[undefined,1,20],[-1,1,20],[4,0,20],[4,1,0],['<script>',1,20]]) assert.equal(render(...args), '');
});

test('first, middle and last pages retain exact ranges and valid navigation targets', () => {
    for (const [page, first, last] of [[1,1,20],[50,981,1000],[101,2001,2001]]) {
        const html = render(2001, page, 20);
        assert.match(html, new RegExp('Hiển thị ' + first + '–' + last + ' / 2001 bản ghi'));
        assert.match(html, new RegExp('Trang ' + page + ' / 101'));
        const targets = [...html.matchAll(/data-page="(\d+)"/g)].map(m=>Number(m[1]));
        assert(targets.every(n=>n >= 1 && n <= 101));
        assert(targets.includes(1) && targets.includes(101));
        assert(targets.length <= 9, 'navigation stays bounded for large lists');
        assert.match(html, /aria-hidden="true">…/);
        assert.equal((html.match(/aria-current="page"/g) || []).length, 1);
        const previous = html.match(/<button[^>]*aria-label="Trang trước"[^>]*>/)[0];
        const next = html.match(/<button[^>]*aria-label="Trang sau"[^>]*>/)[0];
        assert.equal(previous.includes('disabled'), page === 1);
        assert.equal(next.includes('disabled'), page === 101);
    }
});

test('all three list pages load the shared renderer before their page script', () => {
    for (const [file, script] of [['Venue/VenueManager.cshtml','venue/venue-manager.js'],['Show/ShowManager.cshtml','show/show-content.js'],['SystemManage/HallManage.cshtml','system-manage/hall-manage.js']]) {
        const html = fs.readFileSync(path.join(__dirname,'../../CMS/Views',file),'utf8');
        assert(html.indexOf('js/wp1-pagination.js') < html.indexOf('js/' + script));
        assert.match(html, /css\/wp1-pagination.css/);
    }
});

test('Show delegated pager handler sends the selected page and rejects disabled actions', () => {
    const html = fs.readFileSync(path.join(__dirname,'../../CMS/Views/Show/ShowManager.cshtml'),'utf8');
    const body = html.match(/\$\('#ShowsPartial'\)\.on\('click', '\[data-page\]', function \(\) \{([^}]*)\}\);/)[1];
    const calls = [], context = { GetList: p => calls.push(p) };
    vm.runInNewContext('function click() {' + body + '}', context);
    context.click.call({ disabled: true, dataset: { page: '2' } });
    assert.deepEqual(calls, []);
    context.click.call({ disabled: false, dataset: { page: '2' } });
    assert.deepEqual(calls, [2]);
});

test('ten-row page boundaries and explicit twenty-row ranges stay accurate', () => {
    for (const total of [0, 10, 11, 20, 21]) {
        for (const size of [10, 20]) {
            const pages = Math.max(1, Math.ceil(total / size));
            for (let page = 1; page <= pages; page++) {
                const html = render(total, page, size);
                if (total === 0) {
                    assert.doesNotMatch(html, /data-page=/);
                    continue;
                }
                assert.match(html, new RegExp('Hiển thị ' + ((page - 1) * size + 1) + '–' + Math.min(page * size, total) + ' / ' + total));
                assert.match(html, new RegExp('Trang ' + page + ' / ' + pages));
            }
            assert.equal(render(total, pages + 3, size), render(total, pages, size));
        }
    }
});
