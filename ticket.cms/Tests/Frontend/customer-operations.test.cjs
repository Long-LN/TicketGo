const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const source = fs.readFileSync('CMS/wwwroot/js/customer-operations.js', 'utf8');

function setup() {
    const handlers = new Map(), controls = new Map(), requests = [], reads = [], redirects = [];
    const control = selector => {
        if (!controls.has(selector)) controls.set(selector, { length: 0, value: '', props: {}, val() { return this.value; }, text(value) { this.value = value; return this; }, prop(key, value) { this.props[key] = value; return this; }, html(value) { this.markup = value; return this; }, serialize() { return 'owned=form'; } });
        return controls.get(selector);
    };
    const document = {}, context = { document, UrlRoot: '/', window: { location: { assign: value => redirects.push(value) } }, Swal: {} };
    context.$ = selector => selector === document ? { on: (event, selector, callback) => handlers.set(event + ':' + selector, callback) } : typeof selector === 'object' ? selector : control(selector);
    context.$.post = (url, data) => new Promise((resolve, reject) => requests.push({ url, data, resolve, reject }));
    context.$.get = (url, data) => new Promise((resolve, reject) => reads.push({ url, data, resolve, reject }));
    vm.runInNewContext(source, context);
    return { handlers, control, requests, reads, redirects, context };
}

test('form rejects reentry, reports application error and restores Save for retry', async () => {
    const p = setup(), handler = p.handlers.get('submit:#customerForm');
    p.control('#Password').value = p.control('#ConfirmPassword').value = ' literal password! ';
    const form = { reportValidity: () => true, serialize: () => 'Password=+literal+password!+', dataset: { action: 'UserManager_Insert' } };
    const first = handler.call(form, { preventDefault() {} });
    await handler.call(form, { preventDefault() {} });
    assert.equal(p.requests.length, 1);
    assert.equal(p.control('#customerSave').props.disabled, true);
    p.requests[0].resolve({ ResponseCode: -2, Description: 'Owned duplicate' });
    await first;
    assert.equal(p.control('#customerError').value, 'Owned duplicate');
    assert.equal(p.control('#customerSave').props.disabled, false);
    assert.equal(p.redirects.length, 0);
    assert.equal(p.control('#Password').value, ' literal password! ');
});

test('transport failure keeps form draft and never displays success or redirects', async () => {
    const p = setup(), handler = p.handlers.get('submit:#customerForm');
    const work = handler.call({ reportValidity: () => true, serialize: () => 'Fullname=owned', dataset: { action: 'UserManager_SaveUpdate' } }, { preventDefault() {} });
    p.requests[0].reject(new Error('offline'));
    await work;
    assert.match(p.control('#customerError').value, /thất bại/);
    assert.equal(p.redirects.length, 0);
    assert.equal(p.control('#customerSave').props.disabled, false);
});

test('newest list request wins when older filters finish last', async () => {
    const p = setup(), handler = p.handlers.get('submit:#customerFilters');
    handler({ preventDefault() {} }); handler({ preventDefault() {} });
    p.reads[1].resolve('newer filter');
    await new Promise(setImmediate);
    p.reads[0].resolve('stale filter');
    await new Promise(setImmediate);
    assert.equal(p.control('#customerList').markup, 'newer filter');
});

test('password mismatch prevents any transport and CSRF covers every customer mutation', async () => {
    const p = setup(); p.control('#Password').value = 'password!';
    await p.handlers.get('submit:#customerForm').call({ reportValidity: () => true }, { preventDefault() {} });
    assert.equal(p.requests.length, 0);
    const defaultSource = fs.readFileSync('CMS/wwwroot/js/default.js', 'utf8').split('$(document).ready')[0];
    let prefilter;
    vm.runInNewContext(defaultSource, { $: { ajaxPrefilter: callback => prefilter = callback }, URL, UrlRoot: '/', document: { baseURI: 'http://localhost:5610/', querySelector: () => ({ value: 'owned-token' }) } });
    for (const action of ['Insert', 'SaveUpdate', 'ChangeStatus', 'Delete', 'ResetPassword', 'BatchUpdateLimit']) {
        let sent;
        prefilter({ type: 'POST', url: '/User/UserManager_' + action }, {}, { setRequestHeader: (key, value) => sent = [key, value] });
        assert.deepEqual(sent, ['X-CSRF-TOKEN', 'owned-token']);
    }
});
