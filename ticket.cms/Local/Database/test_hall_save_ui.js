// Exercise save orchestration against the actual UI script without a network/browser.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

async function scenario(local, replies) {
    const fields = { '#hallName': 'Owned hall', '#hallNote': '', '#hallVenue': '1', '#hallScale': '1 seat' };
    const attrs = { 'data-hall-id': '0' };
    const calls = [];
    const elements = [{ disabled: false }, { disabled: true }];
    const hall = { isView: false, saving: false, saveBlocked: false, importing: false, seats: [{}], localSaveKey: null,
        validateGeneralInfo: () => true, validateSeatDraft: () => '', getLoaiGheData: () => [],
        syncSeatSelectionToTable: () => {}, loadHallManageData: () => {}, currentParams: {},
        originalSeatKeys: [], removedSeatKeys: [], replacementSeatKeys: null };
    function $(selector) {
        return { 0: { files: [] }, val: () => fields[selector],
            attr: (name, value) => value === undefined ? attrs[name] : (attrs[name] = String(value)),
            each: callback => elements.forEach(element => callback.call(element)), text: () => {}, prop: () => {}, modal: () => {} };
    }
    $.ajax = async request => {
        calls.push(request);
        const reply = replies.shift();
        if (reply instanceof Error) throw reply;
        return reply;
    };
    const context = { window: { HallManage: hall, TicketLocal: local, crypto: { randomUUID: () => '11111111-1111-4111-8111-111111111111' } }, $, UrlRoot: '/', console };
    vm.createContext(context);
    vm.runInContext(fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/system-manage/hall-seat-editor.js'), 'utf8'), context);
    hall.validateGeneralInfo = () => true;
    hall.validateSeatDraft = () => '';
    hall.getLoaiGheData = () => [];
    hall.syncSeatSelectionToTable = () => {};
    hall.getGheData = () => ({ data: [{ RowName: 'A', SeatNumber: 1 }] });
    hall._collectSeatCoordinates = () => [{ Name: 'A1', X: 10, Y: 20, Width: 17, Height: 17 }];
    await hall.saveHallManage();
    return { hall, calls, elements, retry: () => hall.saveHallManage() };
}

(async () => {
    const created = await scenario(true, [{ ResponseCode: 1, Extend: '42' }]);
    assert.equal(created.calls.length, 1);
    assert.equal(JSON.parse(created.calls[0].data.CoordinatesJson)[0].Name, 'A1');
    assert.ok(created.calls[0].data.SaveKey);
    assert.deepEqual(created.elements.map(element => element.disabled), [false, true]);
    const retry = await scenario(true, [new Error('lost response'), { ResponseCode: 1, Extend: '42' }]);
    assert.equal(retry.hall.saveBlocked, false);
    await retry.retry();
    assert.equal(retry.calls.length, 2);
    assert.equal(retry.calls[0].data.SaveKey, retry.calls[1].data.SaveKey);
    const rejected = await scenario(true, [{ ResponseCode: -1, Extend: 'HALL_METADATA_NOT_PERSISTED' }]);
    assert.equal(rejected.hall.localSaveKey, null);
    assert.equal(rejected.hall.saveBlocked, false);
    const conflict = await scenario(true, [{ ResponseCode: -3, Extend: 'HALL_ATOMIC_REQUEST_CONFLICT' }]);
    assert.equal(conflict.hall.saveBlocked, true);
    const remote = await scenario(false, [{ ResponseCode: 1, Extend: '42' }, { ResponseCode: 1 }]);
    assert.equal(remote.calls.length, 2);
    assert.ok(remote.calls[1].url.endsWith('HallManage_UpdateSeatCoordinates'));
    assert.equal(remote.calls[0].data.SaveKey, undefined);
    console.log(JSON.stringify({ result: 'PASS', scenarios: 5, scope: 'actual save JS orchestration; not browser canvas acceptance' }));
})().catch(error => { console.error(error); process.exitCode = 1; });
