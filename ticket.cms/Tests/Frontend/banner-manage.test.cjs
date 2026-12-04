// Run with: node --test Tests/Frontend/banner-manage.test.cjs
// Controller regression tests with deferred uploads and minimal DOM adapters.
const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const source = fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/system-manage/banner-manage.js'), 'utf8');

function setup() {
    const appended = [], messages = [], handlers = {};
    const opener = { isConnected: true, focus() { document.activeElement = this; } };
    const first = { focus() { document.activeElement = this; } };
    const last = { focus() { document.activeElement = this; } };
    const modal = { hidden: false, contains(el) { return el === first || el === last; } };
    const document = { activeElement: opener, body: { style: { overflow: 'auto' } },
        getElementById(id) { return id === 'btnAddNew' ? opener : modal; } };
    const window = { confirm: () => true, location: { search: '' } };
    function $(selector) {
        const chain = {
            length: selector === '.banner-modal-overlay:not([hidden])' ? Number(!modal.hidden) : 0,
            on(events, ...args) { if (selector === document) handlers[events] = args.at(-1); return chain; },
            prop() { return chain; }, attr() { return chain; }, text() { return chain; },
            val() { return ''; }, remove() { return chain; },
            append(card) { appended.push(card); return chain; },
            last() { return { 0: modal.hidden ? undefined : modal }; }
        };
        return chain;
    }
    const Swal = { visible: false, isVisible() { return this.visible; } };
    vm.runInNewContext(source, { window, document, $, Swal, URL, URLSearchParams, setTimeout, clearTimeout });
    const manager = window.BannerManage;
    manager.message = text => messages.push(text);
    manager.createCard = data => data;
    manager.updateCardIndices = () => {};
    manager.loadCategories = async () => [];
    manager.loadTable = () => {};
    manager.focusableControls = () => [first, last];
    manager.selectedCategoryCode = 'HOME';
    return { manager, window, document, modal, opener, first, last, Swal, appended, messages, handlers };
}
function deferred() { let resolve, reject; const promise = new Promise((a, b) => { resolve = a; reject = b; }); return { promise, resolve, reject }; }
const fileInput = () => ({ files: [{ name: 'banner.jpg', type: 'image/jpeg', size: 100 }], value: 'banner.jpg' });

test('pending upload blocks closing/switching and keeps its category', async () => {
    const x = setup(), upload = deferred();
    x.manager.uploadImage = () => upload.promise;
    const pending = x.manager.uploadFiles(fileInput());
    assert.equal(x.manager.uploadCount, 1);
    x.manager.closeModal('addBannerModal');
    await x.manager.openCategoryModal('ABOUT');
    assert.equal(x.modal.hidden, false);
    assert.equal(x.manager.selectedCategoryCode, 'HOME');
    upload.resolve('https://cdn.example/banner.jpg');
    await pending;
    assert.equal(x.appended.length, 1);
    assert.equal(x.manager.dirty, true);
    assert.equal(x.manager.uploadCount, 0);
});

test('late upload result cannot append into a different modal session', async () => {
    const x = setup(), upload = deferred();
    x.manager.uploadImage = () => upload.promise;
    const pending = x.manager.uploadFiles(fileInput());
    x.manager.modalLoadSequence++;
    x.manager.selectedCategoryCode = 'ABOUT';
    upload.resolve('https://cdn.example/banner.jpg');
    await pending;
    assert.equal(x.appended.length, 0);
    assert.equal(x.manager.dirty, false);
    assert.equal(x.manager.uploadCount, 0);
});

test('failed upload releases busy state and preserves existing changes', async () => {
    const x = setup();
    x.manager.dirty = true;
    x.manager.uploadImage = async () => { throw new Error('Upload failed'); };
    await x.manager.uploadFiles(fileInput());
    assert.equal(x.manager.uploadCount, 0);
    assert.equal(x.manager.dirty, true);
    assert.equal(x.appended.length, 0);
    assert.ok(x.messages.includes('Upload failed'));
});

test('cancel discard preserves edits on both close and category change', async () => {
    const x = setup();
    let prompts = 0, loads = 0;
    x.window.confirm = () => { prompts++; return false; };
    x.manager.loadCategories = async () => { loads++; return []; };
    x.manager.dirty = true;
    x.manager.closeModal('addBannerModal');
    await x.manager.openCategoryModal('ABOUT');
    assert.equal(prompts, 2);
    assert.equal(loads, 0);
    assert.equal(x.modal.hidden, false);
    assert.equal(x.manager.dirty, true);
    assert.equal(x.manager.selectedCategoryCode, 'HOME');
});

test('accepted discard closes, invalidates pending loads and restores focus', () => {
    const x = setup();
    x.modal.hidden = true;
    x.manager.showModal('addBannerModal', x.opener);
    assert.equal(x.document.activeElement, x.first);
    x.manager.dirty = true;
    x.manager.closeModal('addBannerModal');
    assert.equal(x.modal.hidden, true);
    assert.equal(x.manager.dirty, false);
    assert.equal(x.manager.modalLoadSequence, 1);
    assert.equal(x.document.activeElement, x.opener);
    assert.equal(x.document.body.style.overflow, 'auto');
});

test('saving blocks close and category changes without discard prompt', async () => {
    const x = setup();
    x.manager.saving = true;
    x.manager.dirty = true;
    x.window.confirm = () => { throw new Error('Must not discard while saving'); };
    x.manager.closeModal('addBannerModal');
    await x.manager.openCategoryModal('ABOUT');
    assert.equal(x.modal.hidden, false);
    assert.equal(x.manager.selectedCategoryCode, 'HOME');
});

test('Tab cycles inside dialog; Escape is left to a visible alert', () => {
    const x = setup();
    x.manager.init();
    let prevented = false;
    const event = { key: 'Tab', preventDefault() { prevented = true; } };
    x.document.activeElement = x.last;
    x.handlers.keydown(event);
    assert.equal(prevented, true);
    assert.equal(x.document.activeElement, x.first);
    x.handlers.keydown({ ...event, shiftKey: true });
    assert.equal(x.document.activeElement, x.last);
    x.Swal.visible = true;
    x.handlers.keydown({ key: 'Escape', preventDefault() {} });
    assert.equal(x.modal.hidden, false);
});
