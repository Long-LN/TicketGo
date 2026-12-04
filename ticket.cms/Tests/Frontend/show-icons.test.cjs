const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const root = path.join(__dirname, '../../CMS/wwwroot');
const script = fs.readFileSync(path.join(root, 'js/show/show-content.js'), 'utf8');
const presets = vm.runInNewContext('[' + script.match(/const presets = \[([\s\S]*?)\n    \];/)[1] + ']');
const originalIcons = [
    'heart', 'star', 'lightbulb', 'leaf', 'users', 'theater-masks', 'music', 'crown',
    'shield-alt', 'handshake', 'feather', 'graduation-cap', 'dove', 'smile', 'award',
    'seedling', 'globe', 'book-open', 'gem', 'bullseye', 'user-tie', 'pen-nib', 'magic',
    'palette', 'drum', 'camera', 'microphone', 'film', 'video', 'headphones', 'paint-brush', 'cogs'
].map(name => 'fa-' + name);
const addedIcons = [
    'house-user', 'fire', 'bolt', 'hands-helping', 'balance-scale', 'recycle', 'feather-alt',
    'chair', 'guitar', 'running', 'tshirt', 'drafting-compass', 'tools', 'volume-up', 'hat-wizard', 'ticket-alt',
    'hand-holding-heart', 'fist-raised', 'brain', 'puzzle-piece', 'universal-access', 'user-shield',
    'people-carry', 'rocket', 'user-edit', 'user-cog', 'cut', 'sliders-h', 'shoe-prints', 'record-vinyl',
    'landmark', 'broadcast-tower'
].map(name => 'fa-' + name);

test('the catalog keeps all 32 stored identifiers and offers 32 curated additions plus no icon', () => {
    assert.equal(presets[0][0], '');
    assert.equal(presets[0][1], 'Không chọn');
    assert.deepEqual(Array.from(presets.slice(1, 33), item => item[0]), originalIcons);
    assert.deepEqual(Array.from(presets.slice(33), item => item[0]), addedIcons);
    assert.deepEqual([...new Set(presets.slice(1).map(item => item[2]))].sort(), ['arts', 'roles', 'values']);
    for (const [, label] of presets) {
        assert(!label.includes('?') && !label.includes('\uFFFD'), 'readable Vietnamese labels');
    }
});

test('every offered C03 icon has a glyph in the installed Font Awesome library', () => {
    const icons = Array.from(presets.slice(1), item => item[0]);
    const library = fs.readFileSync(path.join(root, 'lib/admin-lte/plugins/fontawesome-free/css/all.min.css'), 'utf8');
    const font = fs.readFileSync(path.join(root, 'lib/admin-lte/plugins/fontawesome-free/webfonts/fa-solid-900.svg'), 'utf8');
    assert(library.includes('Font Awesome Free 5.15.4'), 'preserve the installed version');
    assert.equal(icons.length, 64);
    assert.equal(new Set(icons).size, icons.length, 'no duplicate choices');
    for (const icon of icons) {
        const glyph = library.match(new RegExp('\\.' + icon + ':before\\{content:"\\\\([a-f0-9]+)"'));
        assert(glyph, icon + ' must exist in the installed CSS');
        assert(new RegExp('<glyph[^>]*unicode="&#x' + glyph[1] + ';"[^>]*\\s+d="[^\"]+"').test(font),
            icon + ' must have a drawn solid font glyph');
    }
    assert(fs.existsSync(path.join(root, 'lib/admin-lte/plugins/fontawesome-free/webfonts/fa-solid-900.woff2')));
});

// Exercise the shared picker with the same hidden fields and bubbling input events as the Razor form.
function picker(coreIcon, roleIcon, readOnly = false) {
    const probes = [];
    function node(tag) {
        return {
            tag, children: [], dataset: {}, value: '', events: {}, attributes: {}, className: '',
            append(...children) { this.children.push(...children); },
            after(child) { this.next = child; },
            remove() {},
            setAttribute(name, value) { this.attributes[name] = value; },
            get options() { return this.children.flatMap(child => child.tag === 'optgroup' ? child.children : [child]); },
            get selectedOptions() { return this.options.filter(child => child.value === this.value); }
        };
    }
    const sections = ['CoreValues', 'Roles'].map((prefix, index) => {
        const changed = { value: 'false' };
        const input = node('input'); input.value = index ? roleIcon : coreIcon;
        const rows = { children: [input], querySelectorAll: () => [input] };
        const row = { remove() { rows.children = []; } };
        const remove = { closest: () => row };
        const section = { dataset: { showContent: prefix }, events: {},
            querySelector: () => rows, addEventListener(name, handler) { this.events[name] = handler; } };
        input.dispatchEvent = event => section.events[event.type]?.(event);
        return { section, input, changed, rows, remove };
    });
    const form = { dataset: { readonly: String(readOnly) },
        querySelectorAll: () => sections.map(item => item.section),
        querySelector: selector => sections.find(item => selector === '#' + item.section.dataset.showContent + 'Changed').changed };
    const context = vm.createContext({ document: { createElement: node, createTextNode: text => ({ text }),
        body: { append: probe => probes.push(probe.className) } },
        getComputedStyle: probe => ({ content: probe.className.includes('fa-unknown') ? 'none' : '"glyph"' }),
        Event: class { constructor(type) { this.type = type; } },
        $: element => Object.assign(element, { on(name, handler) { element.events[name] = handler; }, closest() { return {}; },
            find() { return { select2() {} }; },
            select2(options) { element.select2Options = options; } }) });
    vm.runInContext(script, context);
    context.initShowContent(form);
    return { sections, probes };
}

test('both groups offer every new icon, preserve untouched fields, and propagate selections', () => {
    const { sections } = picker('fa-heart', 'fa-user-tie');
    for (const { input, changed } of sections) {
        assert.equal(changed.value, 'false');
        assert.equal(input.next.children.filter(child => child.tag === 'optgroup').length, 3);
        assert.equal(input.next.select2Options.templateResult({ text: '<group>', children: [] }), '<group>',
            'group headers use Select2 text escaping');
        for (const icon of addedIcons) {
            const select = input.next;
            assert(select.options.some(option => option.value === icon));
            select.value = icon; select.events.change();
            assert.equal(input.value, icon, 'the submitted hidden field preserves the exact identifier');
            assert.equal(changed.value, 'true');
            const preview = select.select2Options.templateSelection({ id: icon, text: '<label>' });
            assert.equal(preview.children[0].className, 'fas ' + icon);
            assert.equal(preview.children[1].text, '<label>', 'labels remain text nodes');
        }
    }
});

test('removing the final row marks each group independently for replacement', () => {
    for (const index of [0, 1]) {
        const { sections } = picker('fa-heart', 'fa-user-tie');
        const target = sections[index];
        target.section.events.click({ target: { closest: () => target.remove } });
        assert.equal(target.rows.children.length, 0);
        assert.equal(target.changed.value, 'true');
        assert.equal(sections[1 - index].changed.value, 'false');
        assert.equal(sections[1 - index].rows.children.length, 1);
    }
});

test('legacy, unknown, empty and unsafe stored values keep their value and safe previews', () => {
    for (const [stored, display] of [
        ['fas fa-feather-alt', 'fas fa-feather-alt'], ['fa fa-heart', 'fa fa-heart'],
        ['fa-unknown', 'far fa-question-circle'], ['', 'fas fa-minus'],
        ['https://example.test/icon.svg', 'far fa-question-circle'],
        ['fa-heart\" onclick="alert(1)', 'far fa-question-circle'],
        ['<img src=x onerror=alert(1)>', 'far fa-question-circle']
    ]) {
        for (const readOnly of [false, true]) {
            const { sections, probes } = picker(stored, stored, readOnly);
            for (const { input, changed } of sections) {
                assert.equal(input.value, stored);
                assert.equal(changed.value, 'false');
                const preview = readOnly ? input.next : input.next.select2Options.templateSelection({ id: stored, text: 'Stored' });
                assert.equal(preview.children[0].className, display);
                assert.equal(preview.children[0].attributes['aria-hidden'], 'true');
            }
            if (!/^(?:(?:fa|fas|far|fab)\s+)?fa-[a-z0-9-]+$/.test(stored)) {
                assert.equal(probes.length, 0, 'untrusted strings never become probe classes');
            }
        }
    }
});
