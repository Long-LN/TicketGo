const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const vm = require('node:vm');

const view = fs.readFileSync(path.join(__dirname, '../../CMS/Views/Shared/_MediaManagerModal.cshtml'), 'utf8');
const script = view.match(/<script>([\s\S]*?)<\/script>/)[1];

function harness(canDelete) {
    const elements = new Map();
    const calls = { confirm: 0, post: 0, insert: [], ajax: [], notices: [], bindings: new Map() };
    const $ = selector => {
        if (typeof selector !== 'string') {
            return { val(value) { selector.value = value; return this; } };
        }
        if (!elements.has(selector)) {
            const element = { length: 0, content: '', visible: false, properties: {},
                show() { this.visible = true; return this; }, hide() { this.visible = false; return this; }, empty() { this.content = ''; return this; },
                val(value) { this.value = value; return this; }, text(value) { this.content = value; return this; },
                prop(name, value) {
                    this.properties[name] = value;
                    for (const part of selector.split(',').map(value => value.trim())) {
                        if (part !== selector) { $(part).prop(name, value); }
                    }
                    return this;
                },
                css(name, value) { this.properties[name] = value; this.visible = value !== 'none'; return this; },
                on(event, delegate, callback) { calls.bindings.set(selector + ':' + event + ':' + (callback ? delegate : ''), callback || delegate); return this; }, modal() { return this; },
                html(value) { this.content = value; return this; }
            };
            elements.set(selector, element);
        }
        return elements.get(selector);
    };
    $.each = (items, visit) => items.forEach((item, index) => visit(index, item));
    $.post = () => { calls.post++; };
    $.ajax = request => { calls.ajax.push(request); };
    const context = { $, UrlRoot: '/', FormData, Swal: {
        fire(...args) { calls.confirm++; calls.notices.push(args); return Promise.resolve({ isConfirmed: true }); },
        close() {}, showLoading() {}
    } };
    vm.runInNewContext(script.replace('@Json.Serialize(canDeleteMedia)', JSON.stringify(canDelete)), context);
    const manager = context.MediaManager;
    manager.images = [{ Url: 'https://media.fixture.invalid/owned.png' }];
    manager.totalCount = manager.totalPages = 1;
    return { manager, elements, calls };
}

test('local library renders selectable images without a manual delete button', () => {
    const h = harness(false);
    h.manager.renderPage();
    const html = h.elements.get('#mmGrid').content;
    assert.match(html, /owned\.png/);
    assert.match(html, /mm-overlay/);
    assert.doesNotMatch(html, /btn-delete/);
    h.manager.editorRef = { invoke: (...args) => h.calls.insert.push(args) };
    h.manager.selectImage('https://media.fixture.invalid/owned.png');
    assert.deepEqual(h.calls.insert.at(-1), ['editor.insertImage', 'https://media.fixture.invalid/owned.png']);
});

test('list preserves the paged route and recovers when the requested last page disappears', () => {
    const h = harness(false);
    h.manager.loadImages(3);
    assert.equal(h.calls.ajax[0].url, '/MediaManager/AjaxGetList');
    assert.equal(h.calls.ajax[0].data.Prefix, 'Ticket/CMS-Editor/');
    assert.equal(h.calls.ajax[0].data.PageIndex, 3);
    h.calls.ajax[0].success({ Status: true, Data: { Items: [], TotalCount: 21, TotalPages: 2, PageIndex: 3 } });
    assert.equal(h.calls.ajax[1].data.PageIndex, 2);
    h.calls.ajax[1].success({ Status: true, Data: { Items: [{ Url: 'last.png' }], TotalCount: 21, TotalPages: 2, PageIndex: 2 } });
    assert.match(h.elements.get('#mmGrid').content, /last\.png/);
    assert.equal(h.manager.pageIndex, 2);
});

test('business failure clears old data and reports an error instead of showing an empty library', () => {
    const h = harness(false);
    h.manager.loadImages(1);
    h.calls.ajax[0].success({ Status: false, ResponseCode: -99 });
    assert.equal(h.manager.images.length, 0);
    assert.equal(h.manager.totalCount, 0);
    assert.equal(h.elements.get('#mmEmpty').visible, false);
    assert.equal(h.elements.get('#mmLoader').visible, false);
    assert.equal(h.calls.notices.length, 1);
});

test('out-of-order list responses cannot overwrite the newest page or hide its loader', () => {
    const h = harness(false);
    h.manager.loadImages(1);
    h.manager.loadImages(2);
    h.calls.ajax[0].success({ Status: true, Data: { Items: [{ Url: 'old.png' }], TotalCount: 21, TotalPages: 2, PageIndex: 1 } });
    assert.equal(h.elements.get('#mmGrid').content, '');
    assert.equal(h.elements.get('#mmLoader').visible, true);
    h.calls.ajax[1].success({ Status: true, Data: { Items: [{ Url: 'new.png' }], TotalCount: 21, TotalPages: 2, PageIndex: 2 } });
    assert.match(h.elements.get('#mmGrid').content, /new\.png/);
    h.calls.ajax[0].error();
    assert.equal(h.calls.notices.length, 0);
    assert.equal(h.manager.pageIndex, 2);
});

test('an empty successful library has no pager and a transport failure offers retry feedback', () => {
    const h = harness(false);
    h.manager.loadImages(1);
    h.calls.ajax[0].success({ Status: true, Data: { Items: [], TotalCount: 0, TotalPages: 0, PageIndex: 1 } });
    assert.equal(h.elements.get('#mmEmpty').visible, true);
    assert.equal(h.elements.get('#mmFooter').visible, false);
    h.manager.loadImages(1);
    h.calls.ajax[1].error();
    assert.equal(h.elements.get('#mmLoader').visible, false);
    assert.equal(h.elements.get('#mmEmpty').visible, false);
    assert.equal(h.calls.notices.length, 1);
});

test('upload rejects unsupported, empty and oversized images before sending them', () => {
    for (const file of [{ name: 'image.svg', size: 50 }, { name: 'empty.png', size: 0 }, { name: 'large.jpg', size: 20 * 1024 * 1024 + 1 }]) {
        const h = harness(false);
        const input = { files: [file] };
        h.calls.bindings.get('#mmUploadFile:change:').call(input);
        assert.equal(h.calls.ajax.length, 0);
        assert.equal(h.calls.notices.length, 1);
        assert.equal(input.value, '');
    }
});

test('upload keeps multipart contract, prevents double submit and permits retry after failure', () => {
    const h = harness(false);
    const input = { files: [new File(['image'], 'image.PNG', { type: 'image/png' })] };
    const change = h.calls.bindings.get('#mmUploadFile:change:');
    change.call(input);
    const upload = h.calls.ajax[0];
    assert.equal(upload.url, '/MediaManager/AjaxUpload');
    assert.equal(upload.data.get('FilePath'), 'CMS-Editor');
    assert.equal(upload.data.get('File').name, 'image.PNG');
    assert.equal(upload.contentType, false);
    assert.equal(upload.processData, false);
    change.call(input);
    assert.equal(h.calls.ajax.length, 1);
    upload.error();
    upload.complete();
    assert.equal(h.elements.get('#mmUploadButton').properties.disabled, false);
    change.call(input);
    assert.equal(h.calls.ajax.length, 2);
    h.calls.ajax[1].success({ Status: true });
    h.calls.ajax[1].complete();
    assert.equal(h.calls.ajax[2].url, '/MediaManager/AjaxGetList');
    assert.equal(h.calls.ajax[2].data.PageIndex, 1);
});

test('direct local delete handler returns before confirmation or transport', () => {
    const h = harness(false);
    let stopped = false;
    h.manager.deleteImage({ stopPropagation() { stopped = true; } }, 'owned');
    assert.equal(stopped, true);
    assert.equal(h.calls.confirm, 0);
    assert.equal(h.calls.post, 0);
});

test('non-local view retains the existing delete interaction using mock transport', async () => {
    const h = harness(true);
    h.manager.renderPage();
    assert.match(h.elements.get('#mmGrid').content, /btn-delete/);
    h.manager.deleteImage({ stopPropagation() {} }, 'owned');
    await new Promise(resolve => setImmediate(resolve));
    assert.equal(h.calls.confirm, 1);
    assert.equal(h.calls.post, 1);
});
