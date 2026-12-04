const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const read = file => fs.readFileSync(path.join(__dirname, '../../CMS/Views/Show', file), 'utf8');
const manager = read('ShowManager.cshtml'), partial = read('ShowGetDetails.cshtml');

function page() {
    let current = null;
    const requests = [], notices = [], events = new Map(), busy = {}, hides = [];
    const document = { getElementById: () => current };
    const modal = {
        on(name, handler) { events.set(name, handler); return this; },
        modal(action) {
            if (action === 'hide') { hides.push(current); close(); }
            return this;
        }
    };
    const content = {
        attr(name, value) { busy[name] = value; return this; },
        html(data) { if (current) current.isConnected = false; current = data.form; current.isConnected = true; return this; },
        empty() { if (current) current.isConnected = false; current = null; }
    };
    const $ = value => {
        if (value === '#showModal') return modal;
        if (value === '#showInfoPartial') return content;
        if (value === '#showForm') return { 0: current };
        if (value === '#modalTitle') return { text() {} };
        if (value === '<div>') return { append(data) { this.data = data; return this; }, find() { return { length: this.data?.form ? 1 : 0 }; } };
        if (typeof value === 'object') return { find: name => {
            if (name === '#Description') return { data() {} };
            if (name === '.select2-hidden-accessible') return { select2() {} };
            return name === '#Status' ? value.status : value.button;
        } };
        throw new Error('Unexpected selector ' + value);
    };
    $.parseHTML = data => data;
    $.ajax = options => {
        const request = { options, abort() { this.aborted = true; options.error?.({}, 'abort'); options.complete?.(); } };
        requests.push(request); return request;
    };
    class FormData { constructor(form) { this.form = form; } get(name) { return name === 'ShowID' ? this.form.id : null; } }
    const context = vm.createContext({ $, document, FormData, UrlRoot: '/', GetList() {}, console: { error() {} },
        Swal: { fire: message => notices.push(message) }, showEditorVersion: 0, showModalClosing: false, showEditorRequest: null });
    vm.runInContext(fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/show/show-media.js'), 'utf8'), context);
    vm.runInContext(manager.slice(manager.indexOf('        function editShow('), manager.indexOf('        function initShowStatusControl(')), context);
    const lifecycle = manager.indexOf("            $('#showModal').on('hide.bs.modal'");
    vm.runInContext(manager.slice(lifecycle, manager.indexOf('            GetList(1);', lifecycle)), context);
    vm.runInContext(partial.slice(partial.indexOf('    function handleSave()'), partial.lastIndexOf('</script>')), context);
    function close(hidden = true) {
        events.get('hide.bs.modal').call(modal, { target: modal });
        if (hidden) events.get('hidden.bs.modal').call(modal, { target: modal });
    }
    function form(id) {
        return { id, dataset: {}, isConnected: false, disposed: 0,
            status: { disabled: false, prop(name, value) { if (value === undefined) return this.disabled; this.disabled = value; return this; } },
            button: { disabled: false, loading() { this.disabled = true; }, unloading() { this.disabled = false; } },
            showMedia: { write() {}, dispose() { this.owner.disposed++; } }
        };
    }
    function open(id) { context.editShow(id, false); return requests.at(-1); }
    function render(request, id) {
        const candidate = form(id); candidate.showMedia.owner = candidate;
        request.options.success({ form: candidate }); request.options.complete?.(); return candidate;
    }
    return { context, requests, notices, busy, hides, close, open, render, current: () => current,
        hidden() { events.get('hidden.bs.modal').call(modal, { target: modal }); } };
}

test('reordered and even uncancellable older partial responses cannot replace or dispose the latest draft', () => {
    const p = page(), first = p.open(11), second = p.open(22);
    assert.equal(first.aborted, true);
    const latest = p.render(second, 22);
    p.render(first, 11);
    assert.equal(p.current(), latest);
    assert.equal(latest.disposed, 0);
    assert.equal(p.busy['aria-busy'], 'false');
});

test('closing invalidates pending openers and late errors; reopening owns a fresh draft', () => {
    const p = page(), first = p.open(11);
    p.close(false);
    const count = p.requests.length;
    p.open(22);
    assert.equal(p.requests.length, count); // Chờ Bootstrap đóng modal xong mới mở lại.
    p.hidden();
    const latest = p.render(p.open(22), 22);
    p.render(first, 11);
    first.options.error({ status: 503 }, 'error');
    assert.equal(p.current(), latest);
    assert.equal(p.notices.length, 0);
});

for (const outcome of ['success', 'rejection', 'network']) {
    test(`old Save ${outcome} after close/reopen cannot hide, unlock or alert over the newer draft`, () => {
        const p = page(), old = p.render(p.open(11), 11);
        p.context.handleSave();
        const save = p.requests.at(-1);
        const count = p.requests.length;
        p.context.handleSave(); p.open(22);
        assert.equal(p.requests.length, count); // Không lưu lặp hoặc thay bản nháp khi đang lưu.
        p.close();
        assert.equal(old.disposed, 1);
        const latest = p.render(p.open(22), 22);
        latest.button.disabled = true;
        if (outcome === 'network') save.options.error({ status: 503 }, 'error', 'network');
        else save.options.success({ ResponseCode: outcome === 'success' ? 1 : -1 });
        save.options.complete();
        assert.equal(p.current(), latest);
        assert.equal(latest.button.disabled, true);
        assert.equal(latest.disposed, 0);
        assert.equal(p.hides.length, 0);
        assert.equal(p.notices.length, 0);
    });
}

test('current request and Save failures release busy state and allow retry without losing the draft', () => {
    const p = page(), failed = p.open(11);
    failed.options.error({ status: 503 }, 'error'); failed.options.complete();
    assert.equal(p.busy['aria-busy'], 'false');
    const current = p.render(p.open(22), 22);
    p.context.handleSave();
    const first = p.requests.at(-1);
    first.options.error({ status: 503 }, 'error', 'network'); first.options.complete();
    assert.equal(current.dataset.saving, 'false');
    assert.equal(current.button.disabled, false);
    assert.equal(current.status.disabled, false);
    assert.equal(p.current(), current);
    p.context.handleSave();
    assert.notEqual(p.requests.at(-1), first);
});
