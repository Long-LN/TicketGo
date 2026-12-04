const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const { File, Blob } = require('node:buffer');

const source = fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/default.js'), 'utf8');
const functions = source.slice(source.indexOf('function getClipboardImageFiles('), source.indexOf('function setupDynamicForm('));
// Encoded 1x1 images; conversion must preserve these bytes exactly.
const png = Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jvXcAAAAASUVORK5CYII=', 'base64');
const jpeg = Buffer.from('/9j/4AAQSkZJRgABAQEAYABgAAD/2wBDAAMCAgMCAgMDAwMEAwMEBQgFBQQEBQoHBwYIDAoMDAsKCwsNDhIQDQ4RDgsLEBYQERMUFRUVDA8XGBYUGBIUFRT/2wBDAQMEBAUEBQkFBQkUDQsNFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBT/wAARCAABAAEDASIAAhEBAxEB/8QAHwAAAQUBAQEBAQEAAAAAAAAAAAECAwQFBgcICQoL/8QAtRAAAgEDAwIEAwUFBAQAAAF9AQIDAAQRBRIhMUEGE1FhByJxFDKBkaEII0KxwRVS0fAkM2JyggkKFhcYGRolJicoKSo0NTY3ODk6Q0RFRkdISUpTVFVWV1hZWmNkZWZnaGlqc3R1dnd4eXqDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW19jZ2uHi4+Tl5ufo6erx8vP09fb3+Pn6/8QAHwEAAwEBAQEBAQEBAQAAAAAAAAECAwQFBgcICQoL/8QAtREAAgECBAQDBAcFBAQAAQJ3AAECAxEEBSExBhJBUQdhcRMiMoEIFEKRobHBCSMzUvAVYnLRChYkNOEl8RcYGRomJygpKjU2Nzg5OkNERUZHSElKU1RVVldYWVpjZGVmZ2hpanN0dXZ3eHl6goOEhYaHiImKkpOUlZaXmJmaoqOkpaanqKmqsrO0tba3uLm6wsPExcbHyMnK0tPU1dbX2Nna4uPk5ebn6Onq8vP09fb3+Pn6/9oADAMBAAIRAxEAPwD50ooor8MP9Uz/2Q==', 'base64');
const webp = Buffer.from('UklGRiIAAABXRUJQVlA4IBYAAAAwAQCdASoBAAEADsD+JaQAA3AAAAAA', 'base64');

function environment(options = {}) {
    const requests = [], notices = [], errors = [];
    const $ = value => value;
    $.ajax = options => requests.push(options);
    class FormData {
        constructor() { this.parts = []; }
        append(...args) { this.parts.push(args); }
    }
    const context = vm.createContext({ $, File: options.legacy ? undefined : File, Blob, FormData,
        Uint8Array, Promise, atob, UrlRoot: '/cms/',
        fetch: options.fetch || (async () => ({ ok: true, blob: async () => options.blob })),
        console: { error: (...args) => errors.push(args) },
        Swal: { fire: (...args) => notices.push(args), showLoading() {}, close() {} } });
    vm.runInContext(functions, context);
    return { context, requests, notices, errors };
}

for (const [mime, extension, bytes] of [
    ['image/png', '.png', png],
    ['image/jpeg', '.jpg', jpeg],
    ['image/webp', '.webp', webp]
]) {
    for (const kind of ['data', 'blob']) {
        test(`${mime} ${kind} paste keeps MIME and bytes with the matching extension`, async () => {
            const e = environment({ blob: new Blob([bytes], { type: mime }) });
            const src = kind === 'data' ? `data:${mime};base64,${bytes.toString('base64')}` : 'blob:clipboard';
            const file = await e.context.imageSrcToFile(src, 2);
            assert.equal(file.name, 'pasted-image-3' + extension);
            assert.equal(file.type, mime);
            assert.deepEqual(Buffer.from(await file.arrayBuffer()), bytes);
            assert.equal(e.requests.length, 0);
        });
    }
}

test('legacy Blob fallback keeps the JPEG filename and MIME', async () => {
    const e = environment({ legacy: true, blob: new Blob([jpeg], { type: 'image/jpeg' }) });
    const file = await e.context.imageSrcToFile('blob:clipboard', 0);
    assert.equal(file.name, 'pasted-image-1.jpg');
    assert.equal(file.type, 'image/jpeg');
    assert.deepEqual(Buffer.from(await file.arrayBuffer()), jpeg);
});

for (const mime of ['image/svg+xml', 'image/gif', 'image/jpg', 'application/octet-stream', '']) {
    test(`unsupported blob MIME ${mime || '(missing)'} rejects instead of being relabeled PNG`, async () => {
        const e = environment({ blob: new Blob([png], { type: mime }) });
        await assert.rejects(e.context.imageSrcToFile('blob:clipboard', 0), /Unsupported/);
        assert.equal(e.requests.length, 0);
    });
}

for (const src of ['data:image/svg+xml;base64,PHN2Zy8+', 'data:image/png;base64,!',
    'data:image/png;base64,', 'data:image/png,plain', 'https://external.test/a.png']) {
    test(`invalid or unsupported source rejects: ${src}`, async () => {
        const e = environment();
        await assert.rejects(e.context.imageSrcToFile(src, 0));
        assert.equal(e.requests.length, 0);
    });
}

test('blob read failures and empty blobs reject', async () => {
    const missing = environment({ fetch: async () => ({ ok: false }) });
    await assert.rejects(missing.context.imageSrcToFile('blob:missing', 0), /Cannot read/);
    const empty = environment({ blob: new Blob([], { type: 'image/png' }) });
    await assert.rejects(empty.context.imageSrcToFile('blob:empty', 0), /Empty/);
});

function imageElement() {
    return { length: 1, src: 'blob:original', uploading: true,
        attr(name, value) { if (name === 'src') this.src = value; return this; },
        removeAttr() { return this; },
        removeData(name) { if (name === 'uploading') this.uploading = false; return this; } };
}

for (const failure of ['rejection', 'network']) {
    test(`${failure} upload preserves the original image and clears pending state`, () => {
        const e = environment(), image = imageElement();
        const file = new File([webp], 'pasted-image-1.webp', { type: 'image/webp' });
        e.context.uploadImageToS3(file, { attr() {} }, image);
        const request = e.requests[0];
        assert.equal(request.url, '/cms/MediaManager/AjaxUpload');
        assert.equal(request.data.parts[0][2], 'pasted-image-1.webp');
        assert.deepEqual(request.data.parts[1], ['FilePath', 'CMS-Editor']);
        if (failure === 'rejection') request.success({ Status: false });
        else request.error({ status: 503 });
        request.complete();
        assert.equal(image.src, 'blob:original');
        assert.equal(image.uploading, false);
        assert.equal(e.context.summernoteImageUploadCount, 0);
        assert.equal(e.notices.at(-1)[2], 'error');
    });
}

test('successful upload replaces only the image source with the server URL', () => {
    const e = environment(), image = imageElement();
    e.context.uploadImageToS3(new File([png], 'pasted-image-1.png', { type: 'image/png' }), { attr() {} }, image);
    e.requests[0].success({ Status: true, Extend: 'https://media.test/CMS-Editor/server.png' });
    e.requests[0].complete();
    assert.equal(image.src, 'https://media.test/CMS-Editor/server.png');
    assert.equal(image.uploading, false);
    assert.equal(e.context.summernoteImageUploadCount, 0);
});

test('conversion rejection preserves the pasted image and clears the uploading marker', async () => {
    const e = environment(), image = imageElement();
    image.src = 'data:image/svg+xml;base64,PHN2Zy8+';
    image.uploading = false;
    image.attr = function (name) { return name === 'src' ? this.src : ''; };
    image.data = function (name, value) {
        if (value === undefined) return this.uploading;
        this.uploading = value; return this;
    };
    const images = { each(callback) { callback.call(image, 0); }, eq() { return { length: 0 }; } };
    const editor = { next() { return { find() { return { find() { return images; } }; } }; } };
    e.context.uploadPastedSummernoteImages(editor, {});
    await new Promise(resolve => setImmediate(resolve));
    assert.equal(image.uploading, false);
    assert.equal(image.src, 'data:image/svg+xml;base64,PHN2Zy8+');
    assert.equal(e.requests.length, 0);
    assert.equal(e.errors.length, 1);
});
