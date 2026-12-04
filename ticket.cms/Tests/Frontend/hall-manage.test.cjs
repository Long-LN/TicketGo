const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const moment = require('../../CMS/wwwroot/lib/admin-lte/plugins/moment/moment.min.js');

const script = fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/system-manage/hall-manage.js'), 'utf8');

function page() {
    const nodes = new Map(), events = new Map(), requests = [], warnings = [];
    function $(selector) {
        if (selector.includes(', ')) {
            return { val(value) { selector.split(', ').forEach(id => $(id).val(value)); } };
        }
        if (!nodes.has(selector)) {
            nodes.set(selector, {
                value: '', content: '',
                val(value) { if (value === undefined) return this.value; this.value = value; return this; },
                text(value) { this.content = value; return this; },
                html(value) { this.content = value; return this; },
                empty() { this.content = ''; return this; },
                length: 0,
                on(event, delegate, handler) { events.set(selector + ':' + event, handler || delegate); return this; },
                daterangepicker(options) { this.pickerOptions = options; return this; }
            });
        }
        return nodes.get(selector);
    }
    const window = {};
    vm.runInNewContext(fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/wp1-pagination.js'), 'utf8'), { window });
    vm.runInNewContext(script, { window, Wp1Pagination: window.Wp1Pagination, $, moment, UrlRoot: '/',
        TableRenderer: { load: options => {
            const request = JSON.parse(JSON.stringify(options));
            request.onSuccess = options.onSuccess;
            request.abort = () => { request.aborted = true; };
            request.fail = () => request;
            request.always = () => request;
            requests.push(request);
            return request;
        } },
        Swal: { fire: (...args) => warnings.push(args) } });
    window.HallManage.initializeList();
    return { $, requests, warnings, hall: window.HallManage,
        clickPage: (page, disabled = false) => events.get('#pagination-container:click').call({ dataset: { page: String(page) }, disabled }),
        event: (selector, event, ...args) => events.get(selector + ':' + event)(...args) };
}

test('shared pager click preserves Hall filters and disabled controls send no request', () => {
    const p = page();
    p.$('#txtSearch').val('Rạp');
    p.$('#ddlActive').val('UNUSED');
    p.event('#hallFilters', 'submit', { preventDefault() {} });
    const count = p.requests.length;
    p.clickPage(2);
    assert.equal(p.requests.length, count + 1);
    assert.equal(p.requests.at(-1).params.pageIndex, 2);
    assert.equal(p.requests.at(-1).params.pageSize, 10);
    assert.equal(p.requests.at(-1).params.keyWord, 'Rạp');
    assert.equal(p.requests.at(-1).params.status, 'UNUSED');
    p.clickPage(1, true);
    assert.equal(p.requests.length, count + 1);
});

test('initial list has no venue constraint and null dates; pagination retains other filters', () => {
    const p = page();
    assert.deepEqual(p.requests[0].params, {
        keyWord: '', status: '', venueId: 0, fromDate: null, toDate: null, pageIndex: 1, pageSize: 10
    });
    p.$('#txtSearch').val(' Hall ');
    p.$('#ddlActive').val('CHUA_SD');
    p.event('#hallDateRange', 'apply.daterangepicker', {}, {
        startDate: moment('2026-09-01'), endDate: moment('2026-09-30')
    });
    assert.equal(p.requests.at(-1).params.pageIndex, 1);
    assert.equal(p.$('#hallRangeText').content, '01/09/2026 - 30/09/2026');
    p.hall.changePage(3);
    assert.deepEqual(p.requests.at(-1).params, {
        keyWord: 'Hall', status: 'CHUA_SD', venueId: 0,
        fromDate: '01/09/2026', toDate: '30/09/2026', pageIndex: 3, pageSize: 10
    });
    p.event('#hallDateRange', 'cancel.daterangepicker');
    assert.deepEqual(p.requests.at(-1).params, {
        keyWord: 'Hall', status: 'CHUA_SD', venueId: 0,
        fromDate: null, toDate: null, pageIndex: 1, pageSize: 10
    });
    assert.equal(p.$('#hallRangeText').content, 'Tất cả thời gian');
    p.hall.changePage(2);
    assert.equal(p.requests.at(-1).params.fromDate, null);
    assert.equal(p.requests.at(-1).params.toDate, null);
});

test('list cancels superseded requests and new unsubmitted search resets a pager click', () => {
    const p = page();
    p.hall.changePage(3);
    assert.equal(p.requests[0].aborted, true);
    p.$('#txtSearch').val('New search');
    p.hall.changePage(2);
    assert.equal(p.requests.at(-1).params.pageIndex, 1);
    assert.equal(p.requests.at(-1).params.keyWord, 'New search');
});

test('empty pages retain server total for last-page recovery; errors keep pager empty', () => {
    const p = page();
    p.hall.changePage(6);
    p.$('#hdTotalRecords').val('45');
    p.requests.at(-1).onSuccess();
    assert.equal(p.requests.at(-1).params.pageIndex, 5);
    p.$('#hdTotalRecords').val('0');
    p.requests.at(-1).onSuccess();
    assert.equal(p.requests.at(-1).params.pageIndex, 1);
    p.requests.at(-1).onSuccess();
    assert.match(p.$('#pagination-container').content, /Tổng: 0/);
    p.$('#show-table-body .hall-error').length = 1;
    const before = p.requests.length;
    p.requests.at(-1).onSuccess();
    assert.equal(p.$('#pagination-container').content, '');
    assert.equal(p.requests.length, before);
});

test('reversed ranges cannot load; equal dates and one-sided nullable ranges can load', () => {
    const p = page();
    p.event('#hallDateRange', 'apply.daterangepicker', {}, {
        startDate: moment('2026-09-30'), endDate: moment('2026-09-01')
    });
    assert.equal(p.requests.length, 1);
    assert.equal(p.warnings.length, 1);
    p.$('#seatmapFromDate').val('2026-09-30');
    p.$('#seatmapToDate').val('2026-09-01');
    p.event('#hallFilters', 'submit', { preventDefault() {} });
    assert.equal(p.requests.length, 1);
    assert.equal(p.warnings.length, 2);
    p.$('#seatmapToDate').val('2026-09-30');
    p.hall.loadHallManageData(1);
    assert.equal(p.requests.length, 2);
    assert.equal(p.$('#seatmapFromDate').val(), '2026-09-30');
    assert.equal(p.requests.at(-1).params.fromDate, '30/09/2026');
    assert.equal(p.requests.at(-1).params.toDate, '30/09/2026');
    p.$('#seatmapToDate').val('');
    p.hall.loadHallManageData(1);
    assert.equal(p.requests.at(-1).params.toDate, null);
    assert.equal(p.requests.at(-1).params.fromDate, '30/09/2026');
    p.$('#seatmapFromDate').val('');
    p.$('#seatmapToDate').val('2026-09-30');
    p.hall.loadHallManageData(1);
    assert.equal(p.requests.at(-1).params.fromDate, null);
    assert.equal(p.requests.at(-1).params.toDate, '30/09/2026');
});
