const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const read = name => fs.readFileSync(path.join(__dirname, '../../CMS/Views/Show', name), 'utf8');
const details = read('ShowGetDetails.cshtml');

test('category intent changes only on selector changes; legacy-only edits can save untouched', () => {
    let changed = 'false', legacy = false, handler;
    const $ = selector => {
        if (selector === '#CategoryIdsJson') return { on(event, callback) { assert.equal(event, 'change'); handler = callback; } };
        if (selector === '#CategoriesChanged') return { val(value) { if (value !== undefined) changed = value; return changed; } };
        throw new Error(selector);
    };
    const context = vm.createContext({ $, document: { getElementById: () => legacy ? {} : null } });
    const start = details.indexOf("        $('#CategoryIdsJson').on('change'");
    vm.runInContext(details.slice(start, details.indexOf('        initShowStatusControl', start)), context);
    const required = details.match(/CategoryIdsJson: \{ required: (function \(\) \{[\s\S]*?\n\s*\}) \}/)[1];
    vm.runInContext('var required = ' + required, context);
    assert.equal(changed, 'false');
    assert.equal(context.required(), true);
    legacy = true;
    assert.equal(context.required(), false);
    handler();
    assert.equal(changed, 'true');
    assert.equal(context.required(), true);
});

test('filter and pagination retain the chosen category ID and reset only on search', () => {
    const manager = read('ShowManager.cshtml');
    const requests = [], values = { '#txtSearch': 'Show', '#ddlCategory': '6', '#ddlStatus': 'READY' };
    const context = vm.createContext({
        $: selector => ({ val: () => values[selector], attr() {} }),
        UrlRoot: '/', showFromDate: '2026-10-01', showToDate: '2026-10-31',
        showPage: 1, showListKeyword: 'Show', showSearchTimer: null, clearTimeout() {},
        showListVersion: 0, showListRequest: null
    });
    context.$.ajax = options => {
        requests.push(options);
        return { abort() {}, done() { return this; }, fail() { return this; }, always() { return this; } };
    };
    const start = manager.indexOf('        function GetList(');
    const end = manager.indexOf('        function editShow(', start);
    vm.runInContext(manager.slice(start, end), context);
    context.GetList(3);
    assert.equal(requests.at(-1).data.CategoryId, '6');
    assert.equal(requests.at(-1).data.PageIndex, 3);
    assert.equal(requests.at(-1).data.Keyword, 'Show');
    assert.equal(requests.at(-1).data.Status, 'READY');
    assert.equal(requests.at(-1).data.FromDate, '2026-10-01');
    context.GetList();
    assert.equal(requests.at(-1).data.PageIndex, 3);
    context.GetList(1);
    assert.equal(requests.at(-1).data.PageIndex, 1);
    values['#ddlCategory'] = '';
    context.GetList(1);
    assert.equal(requests.at(-1).data.CategoryId, '');
});

test('shared form posts category intent and exposes only the approved editable fields', () => {
    assert.match(details, /id="CategoriesChanged" name="CategoriesChanged" value="false"/);
    assert.doesNotMatch(details, /asp-for="(?:Director|Performers)"|name="(?:Director|Performers)"/);
    for (const label of ['Đơn vị sản xuất', 'Không gian phù hợp', 'Chọn thể loại']) assert(details.includes(label));
    assert.match(details, /@if \(readOnlyMode\)[\s\S]*?@Model.Director[\s\S]*?@Model.Performers/);
    assert.match(details, /Thể loại đã lưu ngoài danh mục hiện tại: ID/);
    assert.match(read('ShowManager.cshtml'), /<option value="">Tất cả<\/option>/);
    assert.match(read('ShowGetList.cshtml'), /<th>Thể loại<\/th>/);
});
