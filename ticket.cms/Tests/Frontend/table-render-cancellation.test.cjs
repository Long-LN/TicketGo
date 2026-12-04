const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

test('a superseded Hall list request can be cancelled without a false connection alert', () => {
    let settings;
    const alerts = [];
    const button = { prop() { return this; }, addClass() { return this; } };
    const $ = () => button;
    $.extend = Object.assign;
    const request = { abort() { settings.error({}, 'abort'); } };
    $.ajax = options => { settings = options; return request; };
    const window = {};
    vm.runInNewContext(fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/table-render.js'), 'utf8'),
        { window, jQuery: $, Swal: { fire: (...args) => alerts.push(args) } });
    assert.equal(window.TableRenderer.load({ url: '/SystemManage/HallManage_Partial' }), request);
    request.abort();
    assert.equal(alerts.length, 0);
    settings.error({}, 'error');
    assert.equal(alerts.length, 1, 'real transport failures still display an alert');
});
