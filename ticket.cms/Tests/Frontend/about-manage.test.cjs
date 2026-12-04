const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const source = fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/about-manage.js'), 'utf8');

function setup(canUpdate = true) {
    const calls = [], state = { disabled: false, content: '<p>draft</p>', notice: '', codeview: false, empty: false }, handlers = {};
    const window = {};
    const notice = { removeClass() { return this; }, addClass() { return this; }, text(value) { state.notice = value; return this; } };
    const button = { prop(name, value) { state.buttonDisabled = value; return this; } };
    const editor = { summernote(command) {
        if (typeof command === 'object') { state.changed = command.callbacks.onChange; return this; }
        if (command === 'disable') state.disabled = true;
        if (command === 'enable') state.disabled = false;
        if (command === 'codeview.isActivated') return state.codeview;
        if (command === 'codeview.deactivate') { state.codeview = false; state.content = '<p>codeview draft</p>'; }
        if (command === 'isEmpty') return state.empty;
        if (command === 'code') return state.content;
        return this;
    } };
    const form = { length: 1, attr(name) { return name === 'action' ? '/About/Update' : String(canUpdate); },
        find() { return { val: () => 'fixture-csrf' }; }, on(name, handler) { handlers[name] = handler; } };
    const $ = value => {
        if (typeof value === 'function') { value(); return; }
        if (value === window) return { on(name, handler) { handlers[name] = handler; } };
        return { '#about-form': form, '#about-content': editor, '#about-save': button, '#about-notice': notice }[value];
    };
    $.ajax = options => calls.push(options);
    const context = { jQuery: $, window, summernoteImageUploadCount: 0 };
    vm.runInNewContext(source, context);
    return { state, calls, context, submit: () => handlers.submit({ preventDefault() {} }),
        unload() { const event = { originalEvent: {}, preventDefault() { this.prevented = true; } }; handlers.beforeunload(event); return event.prevented === true; } };
}

test('save sends codeview draft and token once, locking the editor until complete', () => {
    const x = setup(); x.state.codeview = true;
    x.submit(); x.submit();
    assert.equal(x.calls.length, 1);
    assert.equal(x.calls[0].data.ContentHTML, '<p>codeview draft</p>');
    assert.equal(x.calls[0].data.__RequestVerificationToken, 'fixture-csrf');
    assert.equal(x.state.disabled, true);
    assert.equal(x.unload(), true);
    x.calls[0].success({ ResponseCode: 1 }); x.calls[0].complete();
    assert.equal(x.state.disabled, false);
    assert.equal(x.unload(), false);
});

test('business error keeps draft and warns on leaving', () => {
    const x = setup(); x.state.changed(); x.submit();
    x.calls[0].success({ ResponseCode: -99, Description: '<b>error</b>' }); x.calls[0].complete();
    assert.equal(x.state.content, '<p>draft</p>');
    assert.equal(x.state.notice, '<b>error</b>');
    assert.equal(x.unload(), true);
    assert.equal(x.state.buttonDisabled, false);
});

test('lost response keeps draft, unlocks controls and does not automatically retry', () => {
    const x = setup(); x.state.changed(); x.submit();
    x.calls[0].error(); x.calls[0].complete();
    assert.equal(x.state.content, '<p>draft</p>');
    assert.equal(x.state.disabled, false);
    assert.equal(x.calls.length, 1);
    assert.equal(x.unload(), true);
});

test('read-only editor rejects submit and never enables itself', () => {
    const x = setup(false); x.submit();
    assert.equal(x.calls.length, 0);
    assert.equal(x.state.disabled, true);
    assert.equal(x.unload(), false);
});

test('empty editor is an explicit clear rather than an omitted field', () => {
    const x = setup(); x.state.empty = true; x.submit();
    assert.equal(x.calls[0].data.ContentHTML, '');
});

test('pending media upload blocks save until finished', () => {
    const x = setup(); x.context.summernoteImageUploadCount = 1; x.submit();
    assert.equal(x.calls.length, 0);
    x.context.summernoteImageUploadCount = 0; x.submit();
    assert.equal(x.calls.length, 1);
});
