const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const source = fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/show/show-media.js'), 'utf8');
function editor(existing = []) {
    const nodes = new Map(), revoked = [];
    function node() {
        return { dataset: {}, children: [], files: [], events: {}, value: '',
            addEventListener(name, handler) { this.events[name] = handler; },
            replaceChildren(...children) { this.children = children; },
            append(...children) { this.children.push(...children); } };
    }
    const form = { dataset: {}, querySelector(selector) {
        if (!nodes.has(selector)) nodes.set(selector, node());
        return nodes.get(selector);
    }, querySelectorAll() { return existing.map(galleryUrl => ({ dataset: { galleryUrl } })); } };
    let id = 0;
    const context = vm.createContext({ document: { createElement: node }, URL: {
        createObjectURL: () => 'blob:' + id++, revokeObjectURL: url => revoked.push(url)
    } });
    vm.runInContext(source, context);
    context.initShowMedia(form);
    return { form, revoked, select(name, ...files) {
        const input = form.querySelector('#' + name);
        input.files = files; input.events.change.call(input);
    }, write() {
        const data = new FormData(); form.showMedia.write(data); return data;
    } };
}
function file(name, type = 'image/webp') { return new File(['encoded elsewhere'], name, { type }); }

test('WebP avatar and poster remain distinct while mixed gallery retains existing media', () => {
    const e = editor(['https://media.test/Shows/old.webp']);
    e.select('AvatarImage', file('avatar.webp'));
    e.select('PosterImage', file('poster.webp'));
    e.select('PostersImage', file('gallery.webp'), file('gallery.png', 'image/png'), file('gallery.jpg', 'image/jpeg'));
    const data = e.write();
    assert.equal(data.get('AvatarImage').name, 'avatar.webp');
    assert.equal(data.get('PosterImage').name, 'poster.webp');
    assert.deepEqual(data.getAll('PostersImage').map(item => item.name), ['gallery.webp', 'gallery.png', 'gallery.jpg']);
    assert.deepEqual(data.getAll('GalleryUrlsJson'), ['https://media.test/Shows/old.webp']);
    assert.equal(data.get('GalleryChanged'), 'true');
    assert.equal(e.form.querySelector('#avatarPreview').children[0].src, 'blob:0');
    assert.equal(e.form.querySelector('#posterPreview').children[0].src, 'blob:1');
    e.form.showMedia.dispose();
    assert.deepEqual(e.revoked, ['blob:0', 'blob:1', 'blob:2', 'blob:3', 'blob:4']);
});

test('rejected SVG selection preserves valid WebP candidates and persisted media', () => {
    const e = editor(['https://media.test/Shows/old.png']);
    e.select('AvatarImage', file('avatar.webp'));
    e.select('AvatarImage', file('unsafe.svg', 'image/svg+xml'));
    e.select('PostersImage', file('valid.webp'), file('unsafe.svg', 'image/svg+xml'));
    assert.equal(e.write().get('AvatarImage').name, 'avatar.webp');
    assert.deepEqual(e.write().getAll('PostersImage').map(item => item.name), ['valid.webp']);
    assert.ok(e.form.querySelector('#avatarError').textContent);
    assert.ok(e.form.querySelector('#galleryError').textContent);
    assert.deepEqual(e.write().getAll('GalleryUrlsJson'), ['https://media.test/Shows/old.png']);
});

test('unchanged gallery omits references; explicit removal serializes an empty gallery', () => {
    const e = editor(['https://media.test/Shows/old.webp']);
    assert.equal(e.write().get('GalleryChanged'), 'false');
    assert.equal(e.write().has('GalleryUrlsJson'), false);
    assert.equal(e.write().has('AvatarImage'), false);
    assert.equal(e.write().has('PosterImage'), false);
    e.form.querySelector('#preview').children[0].children[1].events.click();
    assert.equal(e.write().get('GalleryChanged'), 'true');
    assert.deepEqual(e.write().getAll('GalleryUrlsJson'), []);
    assert.deepEqual(e.write().getAll('PostersImage'), []);
    assert.deepEqual(e.revoked, []);
});

test('replacement releases only local previews and size rejection retains valid selections', () => {
    const e = editor();
    e.select('PosterImage', file('first.webp'));
    e.select('PosterImage', file('second.webp'));
    e.select('PosterImage', { name: 'too-large.webp', type: 'image/webp', size: 20 * 1024 * 1024 + 1 });
    assert.equal(e.write().get('PosterImage').name, 'second.webp');
    assert.deepEqual(e.revoked, ['blob:0']);
    assert.ok(e.form.querySelector('#posterError').textContent);
});

test('disposed media state ignores delayed input callbacks and disposal is idempotent', () => {
    const old = editor(), current = editor();
    old.select('AvatarImage', file('old.webp'));
    old.form.showMedia.dispose();
    old.select('AvatarImage', file('late.webp'));
    old.select('PostersImage', file('late-gallery.webp'));
    old.form.showMedia.dispose();
    current.select('PosterImage', file('current.webp'));
    assert.deepEqual(old.revoked, ['blob:0']);
    assert.equal(current.write().get('PosterImage').name, 'current.webp');
    assert.deepEqual(current.revoked, []);
});

test('editor disposal exits fullscreen before destroying widgets and releases its own media only', () => {
    const calls = [], form = { showMedia: { dispose() { calls.push('media'); } } };
    const context = vm.createContext({ $: value => {
        assert.equal(value, form);
        return { find: selector => selector === '#Description' ? {
            data: () => true,
            summernote(command) { calls.push(command); return command === 'fullscreen.isFullscreen'; }
        } : { select2(command) { calls.push('select2.' + command); } } };
    } });
    vm.runInContext(source, context);
    context.disposeShowEditor(form);
    assert.deepEqual(calls, ['media', 'fullscreen.isFullscreen', 'fullscreen.toggle', 'destroy', 'select2.destroy']);
});

test('saving freezes selected files and gallery removals until the request completes', () => {
    const e = editor(['https://media.test/Shows/old.png']);
    e.select('AvatarImage', file('avatar.webp'));
    e.select('PosterImage', file('poster.webp'));
    e.select('PostersImage', file('gallery.webp'));
    e.form.dataset.saving = 'true';
    e.select('AvatarImage', file('late-avatar.webp'));
    e.select('PosterImage', file('late-poster.webp'));
    e.select('PostersImage', file('late-gallery.webp'));
    e.form.querySelector('#preview').children[0].children[1].events.click();
    e.form.querySelector('#preview').children.at(-1).children[1].events.click();
    const data = e.write();
    assert.equal(data.get('AvatarImage').name, 'avatar.webp');
    assert.equal(data.get('PosterImage').name, 'poster.webp');
    assert.deepEqual(data.getAll('PostersImage').map(item => item.name), ['gallery.webp']);
    assert.deepEqual(data.getAll('GalleryUrlsJson'), ['https://media.test/Shows/old.png']);
    assert.deepEqual(e.revoked, []);
    e.form.dataset.saving = 'false';
    e.select('AvatarImage', file('retry-avatar.webp'));
    e.form.querySelector('#preview').children[1].children[1].events.click();
    assert.equal(e.write().get('AvatarImage').name, 'retry-avatar.webp');
    assert.deepEqual(e.write().getAll('PostersImage'), []);
    assert.deepEqual(e.revoked, ['blob:0', 'blob:2']);
});
