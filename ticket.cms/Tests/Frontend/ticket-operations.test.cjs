const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');

test('local QR generator round-trips through the exact gate scanner decoder', () => {
    const generator = {};
    vm.runInNewContext(fs.readFileSync('CMS/wwwroot/lib/qrcode-generator/2.0.4/qrcode.js', 'utf8'), generator);
    const decoder = { module: { exports: {} }, exports: {} };
    vm.runInNewContext(fs.readFileSync('../ticket.source/WEB.CheckIn/wwwroot/lib/jsqr/jsQR.js', 'utf8'), decoder);
    const token = 'LT_unit_fixture_QR_exact_123456789';
    const qr = generator.qrcode(0, 'M'); qr.addData(token, 'Byte'); qr.make();
    const scale = 5, margin = 4, size = (qr.getModuleCount() + margin * 2) * scale;
    const pixels = new Uint8ClampedArray(size * size * 4);
    for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) {
        const row = Math.floor(y / scale) - margin, col = Math.floor(x / scale) - margin;
        const dark = row >= 0 && col >= 0 && row < qr.getModuleCount() && col < qr.getModuleCount() && qr.isDark(row, col);
        const index = (y * size + x) * 4;
        pixels[index] = pixels[index + 1] = pixels[index + 2] = dark ? 0 : 255; pixels[index + 3] = 255;
    }
    const result = decoder.module.exports(pixels, size, size);
    assert.equal(result.data, token);
    assert.match(qr.createSvgTag(3, 4), /<svg/);
});

function setup() {
    let handler, reloads = 0;
    const requests = [], prompts = [], document = { querySelectorAll: () => [] };
    const context = { document, UrlRoot: '/', window: { location: { reload: () => reloads++ } }, $: () => ({ on: (_, __, callback) => handler = callback }), Swal: { fire: options => { prompts.push(options); return Promise.resolve({ isConfirmed: true, value: 'Owned reason' }); } } };
    context.$.post = (url, data) => new Promise((resolve, reject) => requests.push({ url, data, resolve, reject }));
    vm.runInNewContext(fs.readFileSync('CMS/wwwroot/js/ticket-operations.js', 'utf8'), context);
    return { invoke: () => handler.call({ dataset: { ticketId: '7' } }), requests, prompts, reloads: () => reloads };
}

test('revocation rejects reentry and application rejection never reloads as success', async () => {
    const p = setup(), first = p.invoke(); await p.invoke();
    await new Promise(setImmediate);
    assert.equal(p.requests.length, 1);
    p.requests[0].resolve({ ResponseCode: -2, Description: 'Already checked in' }); await first;
    assert.equal(p.reloads(), 0);
    assert.equal(p.prompts.at(-1).text, 'Already checked in');
});

test('unknown transport outcome asks for readback and never retries automatically', async () => {
    const p = setup(), work = p.invoke(); await new Promise(setImmediate);
    p.requests[0].reject(new Error('offline')); await work;
    assert.equal(p.requests.length, 1);
    assert.equal(p.reloads(), 0);
    assert.match(p.prompts.at(-1).text, /tải lại/);
});
