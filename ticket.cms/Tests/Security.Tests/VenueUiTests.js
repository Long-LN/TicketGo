// Focused interaction checks against the actual Venue script; no server or DB fixture.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const path = require('node:path');
assert.doesNotMatch(fs.readFileSync(path.join(__dirname, '../../CMS/Views/Venue/VenueManager.cshtml'), 'utf8'), /province/i);
const elements = new Map(), requests = [];
function $(key) {
    if (typeof key !== 'string') return key;
    if (!elements.has(key)) elements.set(key, {
        length: 1, value: '', textValue: '', properties: {}, handlers: {}, dataValues: {},
        find(selector) { return $(selector); }, each() { return this; },
        val(value) { if (value === undefined) return this.value; this.value = value; return this; },
        text(value) { if (value === undefined) return this.textValue; this.textValue = value; return this; },
        data(name) { return this.dataValues[name]; },
        prop(name, value) { if (value === undefined) return this.properties[name]; this.properties[name] = value; return this; },
        attributes: {},
        attr(name, value) { if (value === undefined) return this.attributes[name]; this.attributes[name] = value; return this; },
        toggleClass() { return this; }, empty() { return this; }, html() { return this; },
        modal() { return this; }, trigger() { return this; },
        on(event, selector, callback) { this.handlers[event + (typeof selector === 'string' ? ':' + selector : '')] = callback || selector; return this; },
        daterangepicker() { this.dataValues.daterangepicker = { setStartDate() {}, setEndDate() {} }; return this; }
    });
    return elements.get(key);
}
$.ajax = options => {
    const request = { options, doneCallback: null, done(fn) { this.doneCallback = fn; return this; }, fail(fn) { this.failCallback = fn; return this; }, always(fn) { this.alwaysCallback = fn; return this; }, abort() { this.aborted = true; } };
    requests.push(request); return request;
};
$.getJSON = (url, data) => $.ajax({ url, data });
$('#venuePage').dataValues = { 'list-url': '/list', 'detail-url': '/detail', 'update-url': '/update', 'create-url': '/create', 'delete-url': '/delete' };
const pagerWindow = {};
const venueDocument = { getElementById() { return null; } };
vm.runInNewContext(fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/wp1-pagination.js'), 'utf8'), { window: pagerWindow });
vm.runInNewContext(fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/venue/venue-manager.js'), 'utf8'), { window: { on() { return this; } }, document: venueDocument, Wp1Pagination: pagerWindow.Wp1Pagination, jQuery: $, moment: () => ({}), setTimeout, clearTimeout });
const last = () => requests.at(-1);
assert.equal(last().options.data.PageIndex, 1);
assert.equal(last().options.data.PageSize, 10);
assert.equal(last().options.data.FromDate, '');
assert.equal(last().options.data.ToDate, '');
$('#venueSearchInput').val('keyword'); $('#venueStatusFilter').val('PAUSED');
$('#venueDateRange').handlers['apply.daterangepicker']({}, { startDate: { format: () => '01/09/2026' }, endDate: { format: () => '30/09/2026' } });
assert.equal(last().options.data.FromDate, '01/09/2026');
assert.equal(last().options.data.ToDate, '30/09/2026');
$('#venueList').handlers['click:[data-page]'].call({ data: () => 3 });
const picker = $('#venueDateRange').data('daterangepicker');
let startReset = 0, endReset = 0;
picker.setStartDate = () => { startReset++; };
picker.setEndDate = () => { endReset++; };
$('#venueDateRange').handlers['cancel.daterangepicker']({}, picker);
assert.equal(startReset, 1);
assert.equal(endReset, 1);
assert.equal(last().options.data.FromDate, '');
assert.equal(last().options.data.ToDate, '');
assert.equal($('#venueRangeText').text(), 'Tất cả thời gian');
assert.equal(last().options.data.Keyword, 'keyword');
assert.equal(last().options.data.Status, 'PAUSED');
assert.equal(last().options.data.PageIndex, 1);
const afterClear = requests.length;
$('#venueDateRange').handlers['cancel.daterangepicker']({}, picker);
assert.equal(requests.length, afterClear);
assert.equal(startReset, 1);
assert.equal(endReset, 1);
$('#venueList').handlers['click:[data-edit]'].call({ data: () => 7 });
last().doneCallback({ ResponseCode: 1, Data: { Venue: { VenueID: 7, VenueName: 'Name', VenueAddr: 'Address', Status: 'PAUSED' } } });
assert.equal($('#venueInputStatus').val(), 'PAUSED');
assert.notEqual($('#venueInputStatus').prop('disabled'), true);
$('#venueInputStatus').val('INACTIVE');
$('#venueForm').handlers.submit.call({ reportValidity: () => true }, { preventDefault() {} });
assert.equal(last().options.data.Status, 'INACTIVE');
const beforeFailure = requests.length;
const description = 'Metadata saved; status business failure';
last().doneCallback({ ResponseCode: -5, Description: description, Extend: 'VENUE_METADATA_SAVED' });
assert.equal($('#venueFormError').text(), description);
assert.equal($('#venueFormError').prop('hidden'), false);
assert.equal(requests.length, beforeFailure + 1);
assert.equal(last().options.url, '/list');
const oldRequest = last();
$('#venueList').handlers['click:[data-page]'].call({ data: () => 4 });
assert.equal(oldRequest.aborted, true);
$('#venueTable').attr('data-pages', '2');
last().doneCallback('<table id="venueTable"></table>');
assert.equal(last().options.data.PageIndex, 2);
assert.equal($('#venueList').attr('aria-busy'), 'true');
oldRequest.alwaysCallback();
assert.equal($('#venueList').attr('aria-busy'), 'true');
last().alwaysCallback();
assert.equal($('#venueList').attr('aria-busy'), 'false');
const countBeforeStale = requests.length;
oldRequest.doneCallback('<table id="venueTable"></table>');
assert.equal(requests.length, countBeforeStale);
$('#venueSearchInput').val('New keyword');
$('#venueList').handlers['click:[data-page]'].call({ data: () => 3 });
assert.equal(last().options.data.PageIndex, 1);
assert.equal(last().options.data.Keyword, 'New keyword');
const beforeDisabledPage = requests.length;
$('#venueList').handlers['click:[data-page]'].call({ disabled: true, data: () => 2 });
assert.equal(requests.length, beforeDisabledPage);
const fullHallValue = Array.from({ length: 30 }, (_, i) => 'Rạp ' + i).join(', ');
const hallPreview = { textContent: fullHallValue, expanded: false, classList: { toggle(name, expanded) { assert.equal(name, 'is-expanded'); hallPreview.expanded = expanded; } } };
venueDocument.getElementById = id => { assert.equal(id, 'venueHalls-4'); return hallPreview; };
const hallToggle = { attributes: { 'aria-expanded': 'false', 'aria-controls': 'venueHalls-4' },
    getAttribute(name) { return this.attributes[name]; }, setAttribute(name, value) { this.attributes[name] = value; }, textContent: 'Xem thêm' };
$('#venueList').handlers['click:.venue-hall-toggle'].call(hallToggle);
assert.equal(hallPreview.expanded, true);
assert.equal(hallToggle.textContent, 'Thu gọn');
assert.equal(hallToggle.attributes['aria-expanded'], 'true');
assert.equal(hallPreview.textContent, fullHallValue);
$('#venueList').handlers['click:.venue-hall-toggle'].call(hallToggle);
assert.equal(hallPreview.expanded, false);
assert.equal(hallToggle.textContent, 'Xem thêm');
assert.equal(hallToggle.attributes['aria-expanded'], 'false');
assert.equal(hallPreview.textContent, fullHallValue);
assert.equal(requests.length, beforeDisabledPage);
console.log('PASS: Venue filters/forms, paging/request guards and complete Hall expand/collapse without requests or data changes.');
