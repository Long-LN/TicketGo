const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const path = require('node:path');

const script = fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/system-manage/business-sector-manage.js'), 'utf8');
const settle = () => new Promise(resolve => setImmediate(resolve));

// Exercise the page's request flow without a server, database, or CDN mutation.
function page(ajax) {
    const nodes = new Map(), events = new Map(), calls = [];
    const form = { reportValidity: () => true, reset() {} };
    const file = { files: [new Blob(['image'], { type: 'image/png' })] };
    function $(selector) {
        if (typeof selector === 'function') { selector(); return; }
        if (selector === form) selector = '#sector-form';
        if (!nodes.has(selector)) {
            const node = {
                length: 1, value: '', content: '', attributes: {}, properties: {}, classes: new Set(),
                on(event, delegate, handler) {
                    events.set(selector + ':' + event + (handler ? ':' + delegate : ''), handler || delegate);
                    return this;
                },
                find(value) { return $(value.includes('__RequestVerificationToken') ? '#token' : '#controls'); },
                val(value) { if (value === undefined) return this.value; this.value = value; return this; },
                attr(name, value) { if (value === undefined) return this.attributes[name]; this.attributes[name] = value; return this; },
                prop(name, value) { if (value === undefined) return this.properties[name]; this.properties[name] = value; return this; },
                text(value) { this.content = String(value ?? ''); return this; },
                html(value) { if (value === undefined) return this.content.replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c])); this.content = value; return this; },
                empty() { this.content = ''; return this; },
                append(value) { this.content += value.content; return this; },
                addClass(name) { this.classes.add(name); return this; },
                removeClass(name) { this.classes.delete(name); return this; },
                toggleClass(name, enabled) { if (enabled) this.classes.add(name); else this.classes.delete(name); return this; },
                removeAttr(name) { delete this.attributes[name]; return this; },
                scrollTop() { return this; },
                trigger() { return this; },
                modal(value) { this.modalState = value; return this; }
            };
            nodes.set(selector, node);
        }
        return nodes.get(selector);
    }
    $('#business-sector-page').attributes = { 'data-api': '/BusinessSector/', 'data-upload': '/MediaManager/AjaxUpload',
        'data-update': 'true', 'data-delete': 'true' };
    $('#token').val('csrf-token');
    $('#sector-title').val(' Lĩnh vực mới ');
    $('#sector-position').val('2');
    $('#sector-description').val('Mô tả');
    $('#sector-link').val('/chi-tiet');
    $.ajax = async options => { calls.push(options); return ajax(options); };
    const browser = { confirm: () => true };
    vm.runInNewContext(script, { jQuery: $, URL, FormData, console, window: browser,
        document: { getElementById: id => id === 'sector-form' ? form : file } });
    return { $, calls, browser,
        submit: () => events.get('#sector-form:submit')({ preventDefault() {} }),
        edit: id => events.get('#business-sector-page:click:[data-edit]').call({ dataset: { edit: id } }),
        delete: id => events.get('#business-sector-page:click:[data-delete]').call({ dataset: { delete: id } }) };
}
const list = { ResponseCode: 1, Data: { Sectors: [], TotalRecords: 0 } };
const image = 'https://storage.example/bucket/Ticket/BusinessSector/a.png';

test('uploads the image before insertion, sends CSRF and refreshes the list', async () => {
    const p = page(async options => options.url.endsWith('GetList') ? list :
        options.url.endsWith('AjaxUpload') ? { ResponseCode: 1, Extend: image } : { ResponseCode: 1, Data: { NewSectorId: 3 } });
    await settle();
    await p.submit();
    assert.deepEqual(p.calls.map(x => x.url), ['/BusinessSector/GetList', '/MediaManager/AjaxUpload', '/BusinessSector/Insert', '/BusinessSector/GetList']);
    const upload = p.calls[1], insert = p.calls[2];
    assert.equal(upload.data.get('FilePath'), 'BusinessSector');
    assert.equal(upload.headers['X-CSRF-TOKEN'], 'csrf-token');
    assert.equal(insert.headers['X-CSRF-TOKEN'], 'csrf-token');
    assert.deepEqual(JSON.parse(insert.data), { Title: 'Lĩnh vực mới', Position: 2, Description: 'Mô tả', LinkCta: '/chi-tiet', Icon: image });
    assert.equal(p.$('#sector-modal').modalState, 'hide');
    assert.equal(p.$('#controls').prop('disabled'), false);
});

test('upload failure prevents inserting and preserves the form', async () => {
    const p = page(async options => options.url.endsWith('GetList') ? list : { ResponseCode: -1, Description: 'Ảnh không hợp lệ' });
    await settle();
    await p.submit();
    assert.equal(p.calls.some(x => x.url.endsWith('Insert')), false);
    assert.equal(p.$('#sector-form-error').content, 'Ảnh không hợp lệ');
    assert.equal(p.$('#sector-title').val(), ' Lĩnh vực mới ');
    assert.equal(p.$('#sector-modal').modalState, undefined);
});

test('failed insertion retains uploaded URL for retry and prevents double submission', async () => {
    let completeUpload;
    const p = page(options => {
        if (options.url.endsWith('GetList')) return list;
        if (options.url.endsWith('AjaxUpload')) return new Promise(resolve => { completeUpload = resolve; });
        return { ResponseCode: -3, Description: 'Vị trí bị trùng' };
    });
    await settle();
    const saving = p.submit();
    await p.submit();
    assert.equal(p.calls.filter(x => x.url.endsWith('AjaxUpload')).length, 1);
    completeUpload({ ResponseCode: 1, Extend: image });
    await saving;
    assert.equal(p.$('#sector-form-error').content, 'Vị trí bị trùng');
    assert.equal(p.$('#sector-icon').val(), image);
    await p.submit();
    assert.equal(p.calls.filter(x => x.url.endsWith('AjaxUpload')).length, 1);
    assert.equal(p.calls.filter(x => x.url.endsWith('Insert')).length, 2);
    assert.equal(p.$('#sector-modal').modalState, undefined);
});

const oneSector = { ResponseCode: 1, Data: { Sectors: [{ SectorId: 6, Position: 2, Title: 'Lĩnh vực cũ',
    Description: 'Mô tả cũ', LinkCta: '/cu', Icon: image, CreatedDate: '2026-09-28', CreatedBy: 'editor' }], TotalRecords: 1 } };

test('edit loads detail and updates without uploading unchanged image', async () => {
    const p = page(options => options.url.endsWith('GetList') ? oneSector :
        options.url.endsWith('GetDetail') ? { ResponseCode: 1, Data: { SectorInfo: oneSector.Data.Sectors[0] } } :
            { ResponseCode: 1 });
    await settle();
    await p.edit('6');
    assert.equal(p.$('#sector-notice').content, '');
    assert.equal(p.$('#sector-modal').modalState, 'show');
    assert.equal(p.$('#sector-title').val(), 'Lĩnh vực cũ');
    assert.equal(p.$('#sector-icon').val(), image);
    p.$('#sector-title').val('Lĩnh vực mới');
    await p.submit();
    assert.equal(p.calls.some(x => x.url.endsWith('AjaxUpload')), false);
    const update = p.calls.find(x => x.url.endsWith('Update'));
    assert.deepEqual(JSON.parse(update.data), { SectorId: 6, Title: 'Lĩnh vực mới', Position: 2,
        Description: 'Mô tả cũ', LinkCta: '/cu', Icon: image });
    assert.equal(update.headers['X-CSRF-TOKEN'], 'csrf-token');
    assert.equal(p.$('#sector-modal').modalState, 'hide');
});

test('delete posts the selected ID and refreshes list only after success', async () => {
    let deleted = false;
    const p = page(options => {
        if (options.url.endsWith('GetList')) return deleted ? list : oneSector;
        if (options.url.endsWith('Delete')) { deleted = true; return { ResponseCode: 1 }; }
        throw new Error('Unexpected request');
    });
    await settle();
    await p.delete('6');
    const deletion = p.calls.find(x => x.url.endsWith('Delete'));
    assert.deepEqual(JSON.parse(deletion.data), { SectorId: 6 });
    assert.equal(deletion.headers['X-CSRF-TOKEN'], 'csrf-token');
    assert.equal(p.calls.filter(x => x.url.endsWith('GetList')).length, 2);
});

test('delete failure leaves the row visible and reports the procedure message', async () => {
    const p = page(options => options.url.endsWith('GetList') ? oneSector :
        { ResponseCode: -2, Description: 'Không thể xóa lĩnh vực này' });
    await settle();
    await p.delete('6');
    assert.match(p.$('#sector-rows').content, /Lĩnh vực cũ/);
    assert.match(p.$('#sector-notice').content, /Không thể xóa lĩnh vực này/);
    assert.equal(p.calls.filter(x => x.url.endsWith('GetList')).length, 1);
});

test('repeated delete click opens one confirmation and sends one request', async () => {
    let approve;
    const p = page(options => options.url.endsWith('GetList') ? oneSector : { ResponseCode: 1 });
    p.browser.Swal = { fire: () => new Promise(resolve => { approve = resolve; }) };
    await settle();
    const first = p.delete('6');
    await p.delete('6');
    assert.equal(p.calls.filter(x => x.url.endsWith('Delete')).length, 0);
    approve({ isConfirmed: true });
    await first;
    assert.equal(p.calls.filter(x => x.url.endsWith('Delete')).length, 1);
});
