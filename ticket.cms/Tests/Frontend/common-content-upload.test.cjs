const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

function editor(kind) {
    const uploads = [], deletes = [], notices = [], globalStops = [], fields = new Map();
    const document = {};
    function field() {
        const element = { disabled: false };
        return { 0: element, value: '', content: '',
            val(value) { if (value === undefined) return this.value; this.value = value; return this; },
            text(value) { this.content = value; return this; }, html(value) { if (value === undefined) return this.content; this.content = value; return this; },
            attr(name, value) { this[name] = value; return this; }, show() { return this; }, hide() { return this; },
            prop(name, value) { if (value === undefined) return element[name]; element[name] = value; return this; }
        };
    }
    const modal = { hasClass: () => true };
    const button = field();
    button.html('Upload');
    const locked = field();
    const fileName = field();
    const input = { files: [] };
    const wrappedInput = field();
    wrappedInput[0] = input;
    wrappedInput.closest = selector => selector === '.modal' ? modal : { find: () => locked };
    wrappedInput.siblings = selector => selector.endsWith('file-name') ? fileName : button;
    const $ = selector => {
        if (selector === input) return wrappedInput;
        if (selector === document) return { one(event, callback) { globalStops.push(callback); } };
        if (!fields.has(selector)) fields.set(selector, field());
        return fields.get(selector);
    };
    $.ajax = options => uploads.push(options);
    const context = { $, document, FormData, Date, Utils: {}, UrlRoot: '/',
        Swal: { fire: message => { notices.push(message); return Promise.resolve({}); } },
        AjaxHelper: {
            upload: (url, data, success) => uploads.push({ url, data, success }),
            post: (url, data) => deletes.push({ url, data })
        }
    };
    context.window = context;
    vm.runInNewContext(fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/system-manage/', kind === 'staff' ? 'staff-sponsor-manage.js' : 'capability-manage.js'), 'utf8'), context);
    const manager = kind === 'staff' ? context.StaffSponsorManage : context.CapabilityManage;
    return { uploads, deletes, notices, globalStops, fields, manager, input, locked, button, select(file, folder = kind === 'staff' ? 'Staff' : 'Capability') {
        input.files = [file];
        manager.uploadImage(input, folder, '#hidden', '#preview', '#container', '#empty');
    } };
}

for (const kind of ['staff', 'capability']) {
    test(kind + ': Common upload rejects WebP, empty files and invalid SVG MIME before transport', () => {
        for (const file of [new File(['x'], 'image.webp', { type: 'image/webp' }), new File([], 'empty.png', { type: 'image/png' }), new File(['x'], 'image.svg', { type: 'text/html' })]) {
            const e = editor(kind);
            e.select(file);
            assert.equal(e.uploads.length, 0);
            assert.equal(e.notices.length, 1);
        }
    });

    test(kind + ': supported PNG and safe SVG keep the existing multipart contract', () => {
        for (const [name, type] of [['image.PNG', 'image/png'], ['drawing.svg', 'image/svg+xml']]) {
            const e = editor(kind);
            e.select(new File(['fixture'], name, { type }));
            assert.equal(e.uploads[0].url, '/Common/UploadImage');
            assert.equal(e.uploads[0].data.get('FilePath'), kind === 'staff' ? 'Staff' : 'Capability');
            e.uploads[0].success({ ResponseCode: 1, Status: true, Extend: 'https://media.fixture.invalid/new.png' });
            assert.equal(e.fields.get('#hidden').value, 'https://media.fixture.invalid/new.png');
        }
    });

    test(kind + ': an older upload response cannot replace a more recent image selection', () => {
        const e = editor(kind);
        e.select(new File(['first'], 'first.png', { type: 'image/png' }));
        e.select(new File(['second'], 'second.png', { type: 'image/png' }));
        e.uploads[1].success({ ResponseCode: 1, Status: true, Extend: 'https://media.fixture.invalid/second.png' });
        e.uploads[0].success({ ResponseCode: 1, Status: true, Extend: 'https://media.fixture.invalid/first.png' });
        assert.equal(e.fields.get('#hidden').value, 'https://media.fixture.invalid/second.png');
        assert.equal(e.manager.pendingUploads['#hidden'], 'https://media.fixture.invalid/second.png');
        assert.equal(e.deletes.some(item => item.data.fullPath.endsWith('/second.png')), false);
    });

    test(kind + ': invalid later selection and failed upload preserve the previous valid image', () => {
        const e = editor(kind);
        e.select(new File(['first'], 'first.png', { type: 'image/png' }));
        e.select(new File(['bad'], 'invalid.txt', { type: 'text/plain' }));
        e.uploads[0].success({ ResponseCode: 1, Status: true, Extend: 'https://media.fixture.invalid/first.png' });
        e.select(new File(['second'], 'second.png', { type: 'image/png' }));
        e.uploads[1].success({ Status: false, Description: 'Fixture upload failure.' });
        assert.equal(e.fields.get('#hidden').value, 'https://media.fixture.invalid/first.png');
        assert.equal(e.deletes.length, 0);
    });

    test(kind + ': a response from the previous form cannot modify a newly opened record', () => {
        const e = editor(kind);
        e.select(new File(['old'], 'old.png', { type: 'image/png' }));
        const current = { 0: {}, value: 'current-record.png', val(value) { if (value === undefined) return this.value; this.value = value; return this; } };
        e.fields.set('#hidden', current);
        e.uploads[0].success({ ResponseCode: 1, Status: true, Extend: 'https://media.fixture.invalid/previous-form.png' });
        assert.equal(current.value, 'current-record.png');
        assert.equal(e.manager.pendingUploads['#hidden'], undefined);
        assert.equal(e.deletes.length, 1);
    });

    test(kind + ': malformed or contradictory upload response preserves the current image and pending identity', () => {
        for (const response of [null, {}, { Status: true, Extend: '/new.png' },
            { ResponseCode: -99, Status: true, Extend: '/new.png' },
            { ResponseCode: 1, Status: true, Extend: ' ' },
            { ResponseCode: 1, Status: true, Extend: {} },
            { ResponseCode: 1, Status: false, Extend: '/new.png' }]) {
            const e = editor(kind);
            e.select(new File(['fixture'], 'new.png', { type: 'image/png' }));
            e.fields.get('#hidden').val('current.png');
            e.manager.pendingUploads['#hidden'] = 'current.png';
            assert.doesNotThrow(() => e.uploads[0].success(response));
            assert.equal(e.fields.get('#hidden').value, 'current.png');
            assert.equal(e.manager.pendingUploads['#hidden'], 'current.png');
            assert.equal(e.deletes.length, 0);
            assert.equal(e.notices.at(-1).icon, 'error');
        }
    });

    test(kind + ': transport failure preserves draft and unlocks its controls without waiting for global ajaxStop', () => {
        const e = editor(kind);
        e.select(new File(['fixture'], 'new.png', { type: 'image/png' }));
        e.fields.get('#hidden').val('stored.png');
        assert.equal(e.locked.prop('disabled'), true);
        assert.equal(typeof e.uploads[0].error, 'function');
        e.uploads[0].error({ status: 500 });
        e.uploads[0].complete();
        assert.equal(e.fields.get('#hidden').value, 'stored.png');
        assert.equal(e.locked.prop('disabled'), false);
        assert.equal(e.button.html(), 'Upload');
        assert.equal(e.deletes.length, 0);
        assert.equal(e.notices.at(-1).icon, 'error');
        assert.equal(e.globalStops.length, 0);
    });

    test(kind + ': an older completion cannot unlock the newest upload or leave spinner markup after it finishes', () => {
        const e = editor(kind);
        e.select(new File(['first'], 'first.png', { type: 'image/png' }));
        e.select(new File(['second'], 'second.png', { type: 'image/png' }));
        assert.equal(typeof e.uploads[0].complete, 'function');
        e.uploads[0].complete();
        assert.equal(e.locked.prop('disabled'), true);
        e.uploads[1].success({ ResponseCode: 1, Status: true, Extend: 'https://media.fixture.invalid/second.png' });
        e.uploads[1].complete();
        assert.equal(e.locked.prop('disabled'), false);
        assert.equal(e.button.html(), 'Upload');
        assert.equal(e.fields.get('#hidden').value, 'https://media.fixture.invalid/second.png');
    });

    test(kind + ': an old form transport error does not notify or mutate the newly opened record', () => {
        const e = editor(kind);
        e.select(new File(['first'], 'first.png', { type: 'image/png' }));
        const current = { 0: {}, value: 'other-record.png' };
        e.fields.set('#hidden', current);
        assert.equal(typeof e.uploads[0].error, 'function');
        e.uploads[0].error({ status: 0 });
        e.uploads[0].complete();
        assert.equal(current.value, 'other-record.png');
        assert.equal(e.notices.length, 0);
        assert.equal(e.deletes.length, 0);
    });
}

test('sponsor upload does not accept SVG that its backend folder rejects', () => {
    const e = editor('staff');
    e.select(new File(['svg'], 'logo.svg', { type: 'image/svg+xml' }), 'Sponsor');
    assert.equal(e.uploads.length, 0);
    assert.equal(e.notices.length, 1);
});
