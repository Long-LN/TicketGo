// Run with: node --test Tests/Frontend/site-service-manage.test.cjs
const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const source = fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/system-manage/site-service-manage.js'), 'utf8');

async function loadWithPages(pages) {
    const requests = [];
    const content = new Map();
    function $(selector) {
        if (typeof selector === 'function') {
            selector();
            return;
        }
        let value = '';
        const element = {
            length: 1,
            data() { return '/SiteService/'; },
            find() { return $('[name="__RequestVerificationToken"]'); },
            val() { return ''; },
            attr() { return 'false'; },
            on() { return element; },
            html(next) {
                if (next === undefined) return value;
                value = next;
                content.set(selector, next);
                return element;
            },
            text(next) {
                value = next;
                content.set(selector, next);
                return element;
            }
        };
        return element;
    }
    $.ajax = async options => {
        requests.push(options.data);
        return { ResponseCode: 1, Data: pages[options.data.PageIndex - 1] };
    };
    class DOMParser {
        parseFromString(value) { return { body: { textContent: value } }; }
    }
    vm.runInNewContext(source, {
        jQuery: $,
        document: { getElementById: () => ({}) },
        window: {},
        DOMParser,
        URL
    });
    await new Promise(resolve => setImmediate(resolve));
    return { requests, content };
}

test('C12 shows all services from multiple API pages', async () => {
    const services = Array.from({ length: 101 }, (_, index) => ({ ServiceId: index + 1, Position: index + 1, Status: 'ACTIVE' }));
    const { requests, content } = await loadWithPages([
        { Services: services.slice(0, 100), TotalRecords: 101 },
        { Services: services.slice(100), TotalRecords: 101 }
    ]);

    assert.deepEqual(requests.map(item => [item.PageIndex, item.PageSize]), [[1, 100], [2, 100]]);
    assert.equal((content.get('#service-rows').match(/<tr data-id=/g) || []).length, 101);
    assert.equal(content.get('#service-count'), '101 dịch vụ');
});

test('C12 does not show a partial list when a later page is missing', async () => {
    const services = Array.from({ length: 100 }, (_, index) => ({ ServiceId: index + 1 }));
    const { content } = await loadWithPages([
        { Services: services, TotalRecords: 101 },
        { Services: [], TotalRecords: 101 }
    ]);

    assert.match(content.get('#service-rows'), /Không tải đủ danh sách dịch vụ/);
    assert.doesNotMatch(content.get('#service-rows'), /<tr data-id=/);
    assert.equal(content.get('#service-count'), '0 dịch vụ');
});
