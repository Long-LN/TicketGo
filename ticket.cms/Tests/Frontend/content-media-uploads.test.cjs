const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const vm = require('node:vm');

const source = fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/system-manage/content-media-uploads.js'), 'utf8');
const endpoint = '/ContentMedia/Discard';
const key = 'Ticket.ContentMediaCleanup.v1:' + endpoint + ':SiteService';
const tick = () => new Promise(resolve => setImmediate(resolve));

function harness(initial = []) {
    const values = new Map([[key, JSON.stringify(initial)]]);
    const calls = [];
    let respond = () => Promise.resolve({ ResponseCode: 1 });
    const window = { localStorage: {
        getItem: name => values.get(name) || null,
        setItem: (name, value) => values.set(name, value)
    } };
    const jquery = { ajax(request) {
        calls.push(request);
        return respond(request);
    } };
    vm.runInNewContext(source, { window, jQuery: jquery, console: { warn() {} } });
    return {
        calls, values,
        tracker: () => new window.ContentMediaUploads(endpoint, 'SiteService', 'fixture-token', 1),
        respond: fn => { respond = fn; },
        queue: () => JSON.parse(values.get(key))
    };
}

test('discard removes only newly tracked images; retained and unknown images are untouched', async () => {
    const h = harness();
    const tracker = h.tracker();
    await tick();
    tracker.track('new');
    tracker.track('saved');
    tracker.keep(['saved']);
    await tracker.discard('unknown');
    await tracker.discardAll();
    assert.equal(h.calls.length, 1);
    assert.deepEqual(JSON.parse(h.calls[0].data), { FullPath: 'new', FilePath: 'SiteService' });
    assert.equal(h.calls[0].headers['X-CSRF-TOKEN'], 'fixture-token');
    assert.deepEqual(h.queue(), []);
    await tracker.discardAll();
    assert.equal(h.calls.length, 1);
});

test('discardExcept keeps selected uploads while cleaning replacements', async () => {
    const h = harness();
    const tracker = h.tracker();
    await tick();
    tracker.track('selected');
    tracker.track('replaced');
    await tracker.discardExcept(['selected']);
    assert.equal(h.calls.length, 1);
    assert.equal(JSON.parse(h.calls[0].data).FullPath, 'replaced');
});

test('failed cleanup persists across tracker instances and is removed only after confirmed success', async () => {
    const h = harness();
    h.respond(() => Promise.resolve({ ResponseCode: -99 }));
    const first = h.tracker();
    await tick();
    first.track('pending');
    await first.discardAll();
    assert.deepEqual(h.queue(), [{ kind: 'discard', value: 'pending' }]);
    h.respond(() => Promise.resolve({ ResponseCode: 1 }));
    h.tracker();
    await tick();
    assert.equal(h.calls.length, 2);
    assert.deepEqual(h.queue(), []);
});

test('lost HTTP response retains cleanup for explicit retry without a polling loop', async () => {
    const h = harness();
    h.respond(() => Promise.reject(new Error('fixture transport loss')));
    const tracker = h.tracker();
    await tick();
    tracker.track('pending');
    await tracker.discardAll();
    await tick();
    assert.equal(h.calls.length, 1);
    assert.deepEqual(h.queue(), [{ kind: 'discard', value: 'pending' }]);
});

test('overlapping cleanup requests for one upload share the same transport', async () => {
    const h = harness();
    let finish;
    h.respond(() => new Promise(resolve => { finish = resolve; }));
    const tracker = h.tracker();
    await tick();
    tracker.track('pending');
    const first = tracker.discard('pending');
    const second = tracker.discard('pending');
    await tick();
    assert.equal(h.calls.length, 1);
    finish({ ResponseCode: 1 });
    await Promise.all([first, second]);
    assert.deepEqual(h.queue(), []);
});

test('recovery sends only the protected receipt to Recover with folder and CSRF', async () => {
    const h = harness();
    const tracker = h.tracker();
    await tick();
    await tracker.recover({ ResponseCode: -99, Extend: 'recovery:protected-fixture' });
    assert.equal(h.calls[0].url, '/ContentMedia/Recover');
    assert.deepEqual(JSON.parse(h.calls[0].data), { Receipt: 'protected-fixture', FilePath: 'SiteService' });
    assert.deepEqual(h.queue(), []);
    await tracker.recover({ ResponseCode: 1, Extend: 'recovery:ignored' });
    await tracker.recover({ ResponseCode: -99, Extend: 'untrusted-url' });
    assert.equal(h.calls.length, 1);
});

test('startup retries valid queue entries once and ignores malformed storage items', async () => {
    const h = harness([null, { kind: 'invalid', value: 'x' }, { kind: 'discard', value: 5 },
        { kind: 'discard', value: 'upload' }, { kind: 'recover', value: 'receipt' }]);
    h.tracker();
    await tick();
    assert.equal(h.calls.length, 2);
    assert.deepEqual(h.queue(), []);
    await tick();
    assert.equal(h.calls.length, 2);
});

test('malformed stored JSON does not prevent an owned cleanup request', async () => {
    const h = harness();
    h.values.set(key, '{invalid-json');
    const tracker = h.tracker();
    await tick();
    tracker.track('pending');
    await tracker.discardAll();
    assert.equal(h.calls.length, 1);
    assert.deepEqual(h.queue(), []);
});
