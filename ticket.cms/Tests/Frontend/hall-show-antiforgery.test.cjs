const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const source = fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/default.js'), 'utf8');

test('Hall and Show mutation callers receive the configured token for encoded and multipart requests', () => {
    let prefilter;
    vm.runInNewContext(source.slice(0, source.indexOf('$(document).ready')), {
        $: { ajaxPrefilter(callback) { prefilter = callback; } }, URL, UrlRoot: '/cms/',
        document: { baseURI: 'https://cms.test/cms/Show/ShowManager', querySelector: () => ({ value: 'owned-token' }) }
    });
    const routes = [
        ...['Insert', 'Update', 'Delete', 'ChangeStatus', 'UpdateSeatCoordinates'].map(action => 'SystemManage/HallManage_' + action),
        ...['InsertShow', 'UpdateShow', 'DeleteShow', 'ChangeStatus'].map(action => 'Show/' + action),
        ...['SaveDataSchedule', 'SaveDataScheduleStep2', 'DeleteSchedule', 'ChangeStatus', 'LockSeats'].map(action => 'Schedule/' + action)
    ];
    for (const route of routes) {
        const headers = {};
        const data = new FormData(); data.set('original', 'preserved');
        prefilter({ type: 'POST', url: '/cms/' + route, data }, {}, { setRequestHeader: (name, value) => { headers[name] = value; } });
        assert.equal(headers['X-CSRF-TOKEN'], 'owned-token', route);
        assert.equal(data.get('original'), 'preserved');
    }
    for (const options of [
        { type: 'GET', url: '/cms/Show/InsertShow' },
        { type: 'POST', url: 'https://external.test/cms/Show/InsertShow' },
        { type: 'POST', url: '/cms/Ticket/Unrelated' },
        ...['Common/UploadImage', 'Common/DeleteObject', 'MediaManager/AjaxUpload', 'MediaManager/AjaxDelete', 'MediaManager/AjaxGetList'].map(route => ({ type: 'POST', url: '/cms/' + route })),
        { type: 'POST', url: '/cms/Show/InsertShowExtra' }
    ]) {
        prefilter(options, {}, { setRequestHeader() { assert.fail('Token sent outside the scoped CMS receivers'); } });
    }
});
