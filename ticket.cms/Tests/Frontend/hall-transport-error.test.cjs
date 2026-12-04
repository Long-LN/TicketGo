const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

// Execute both production scripts. Only the DOM and AJAX transport are fixtures.
function page() {
    const nodes = new Map(), requests = [], alerts = [];
    function $(selector) {
        if (!nodes.has(selector)) {
            nodes.set(selector, {
                value: '', content: '', props: {}, classes: new Set(),
                val(value) { if (value === undefined) return this.value; this.value = value; return this; },
                html(value) {
                    if (value === undefined) return this.content;
                    this.content = value;
                    if (selector === '#show-table-body') {
                        for (const id of ['hdTotalRecords', 'hdPageIndex', 'hdPageSize']) {
                            const input = value.match(new RegExp('id="' + id + '" value="(\\d+)"'));
                            $('#' + id).val(input ? input[1] : '');
                        }
                        $('#show-table-body .hall-error').length = value.includes('class="hall-error"') ? 1 : 0;
                    }
                    return this;
                },
                empty() { return this.html(''); },
                prop(name, value) { if (value === undefined) return this.props[name]; this.props[name] = value; return this; },
                addClass(name) { this.classes.add(name); return this; },
                removeClass(name) { this.classes.delete(name); return this; },
                find() { return { length: (this.content.match(/<tr[ >]/g) || []).length }; },
                length: 0
            });
        }
        return nodes.get(selector);
    }
    $.extend = Object.assign;
    $.ajax = options => {
        const failures = [], completions = [];
        const request = {
            params: { ...options.data }, settled: false, failures, completions,
            fail(callback) { failures.push(callback); return this; },
            always(callback) { completions.push(callback); return this; },
            resolve(total, label = 'Current hall') {
                assert.equal(this.settled, false);
                this.settled = true;
                options.success('<tr data-hall-id="1"><td>' + label +
                    '<input type="hidden" id="hdTotalRecords" value="' + total + '" />' +
                    '<input type="hidden" id="hdPageIndex" value="' + this.params.pageIndex + '" />' +
                    '<input type="hidden" id="hdPageSize" value="20" /></td></tr>');
                completions.forEach(callback => callback());
            },
            reject(status = 'error') {
                if (this.settled) return;
                this.settled = true;
                const xhr = { status: status === 'abort' ? 0 : 500 };
                options.error(xhr, status);
                failures.forEach(callback => callback(xhr, status));
                completions.forEach(callback => callback());
            },
            abort() { this.aborted = true; this.reject('abort'); }
        };
        requests.push(request);
        return request;
    };
    const context = { window: {}, $, jQuery: $, UrlRoot: '/', Swal: { fire: (...args) => alerts.push(args) } };
    vm.createContext(context);
    vm.runInContext(fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/wp1-pagination.js'), 'utf8'), context);
    context.Wp1Pagination = context.window.Wp1Pagination;
    vm.runInContext(fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/table-render.js'), 'utf8'), context);
    context.TableRenderer = context.window.TableRenderer;
    vm.runInContext(fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/system-manage/hall-manage.js'), 'utf8'), context);
    return { $, requests, alerts, hall: context.window.HallManage };
}

test('45 old records, new search HTTP 500: removes old table/pager, cleans loading, then recovers', () => {
    const p = page();
    p.hall.loadHallManageData(1);
    p.requests[0].resolve(45, 'Old hall');
    assert.match(p.$('#pagination-container').content, /data-page="2"/);
    assert.match(p.$('#pagination-container').content, /Hiển thị 1–10 \/ 45 bản ghi/);
    assert.match(p.$('#show-table-body').content, /Old hall/);
    p.$('#txtSearch').val(' New keyword ');
    p.hall.changePage(2);
    assert.equal(p.requests[1].params.keyWord, 'New keyword');
    assert.equal(p.requests[1].params.pageIndex, 1);
    assert.equal(p.$('#btnSearch').props.disabled, true);
    p.requests[1].reject();
    assert.match(p.$('#show-table-body').content, /class="hall-error" role="alert"/);
    assert.doesNotMatch(p.$('#show-table-body').content, /Old hall|data-hall-id|hdTotalRecords/);
    assert.equal(p.$('#pagination-container').content, '');
    assert.equal(p.$('#btnSearch').props.disabled, false);
    assert.equal(p.$('#btnSearch').classes.has('overlay-wrapper'), false);
    assert.equal(p.hall.listRequest, null);
    assert.equal(p.alerts.length, 1, 'existing TableRenderer feedback is shown once');
    p.hall.loadHallManageData(1);
    p.requests[2].resolve(21, 'Recovered hall');
    assert.match(p.$('#show-table-body').content, /Recovered hall/);
    assert.doesNotMatch(p.$('#show-table-body').content, /hall-error/);
    assert.match(p.$('#pagination-container').content, /data-page="2"/);
    p.hall.changePage(2);
    assert.equal(p.requests[3].params.pageIndex, 2);
    assert.equal(p.requests[3].params.keyWord, 'New keyword');
    p.requests[3].resolve(21);
    assert.equal(p.$('#btnSearch').classes.has('overlay-wrapper'), false);
});

test('superseded intentional abort stays silent and cannot clean up or invalidate the current request', () => {
    const p = page();
    p.hall.loadHallManageData(1);
    const old = p.requests[0];
    p.$('#ddlActive').val('CHUA_SD');
    p.hall.changePage(3);
    assert.equal(old.aborted, true);
    assert.equal(p.requests[1].params.pageIndex, 1);
    assert.equal(p.alerts.length, 0);
    assert.equal(p.$('#btnSearch').props.disabled, true);
    assert.equal(p.$('#btnSearch').classes.has('overlay-wrapper'), true);
    assert.equal(p.hall.listRequest, p.requests[1]);
    p.requests[1].resolve(45, 'Latest hall');
    // Even delayed Hall completion handlers for the older version are harmless.
    old.failures.forEach(callback => callback({ status: 500 }, 'error'));
    old.completions.forEach(callback => callback());
    assert.match(p.$('#show-table-body').content, /Latest hall/);
    assert.match(p.$('#pagination-container').content, /data-page="2"/);
    assert.equal(p.alerts.length, 0);
});

test('intentional abort of the current request has no error feedback and releases loading', () => {
    const p = page();
    p.hall.loadHallManageData(1);
    p.hall.listRequest.abort();
    assert.equal(p.alerts.length, 0);
    assert.doesNotMatch(p.$('#show-table-body').content, /hall-error/);
    assert.equal(p.$('#btnSearch').props.disabled, false);
    assert.equal(p.$('#btnSearch').classes.has('overlay-wrapper'), false);
    assert.equal(p.hall.listRequest, null);
});

test('zero-result success clears a previous pager and finishes loading normally', () => {
    const p = page();
    p.hall.loadHallManageData(1);
    p.requests[0].resolve(45);
    p.$('#txtSearch').val('No results');
    p.hall.loadHallManageData(1);
    p.requests[1].resolve(0, 'No matching halls');
    assert.match(p.$('#pagination-container').content, /Tổng: 0 bản ghi/);
    assert.doesNotMatch(p.$('#pagination-container').content, /onclick/);
    assert.equal(p.$('#btnSearch').props.disabled, false);
    assert.equal(p.$('#btnSearch').classes.has('overlay-wrapper'), false);
    assert.equal(p.alerts.length, 0);
});
