const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const root = path.join(__dirname, '../../CMS/wwwroot/js/system-manage');
const scripts = ['hall-manage.js', 'hall-seat-editor.js'].map(file => fs.readFileSync(path.join(root, file), 'utf8'));
const plain = value => JSON.parse(JSON.stringify(value));

test('used type removal is staged against persistence, preserves the draft and permits the second save', async () => {
    const p = editor();
    let persistedTypes = [
        { HallSeatTypeId: 8, SeatTypeName: 'Standard', DefaultPrice: 100, Color: '#ff0000' },
        { HallSeatTypeId: 10, SeatTypeName: 'VIP', DefaultPrice: 200, Color: '#00ff00' }
    ];
    let persistedSeats = [{ SeatId: 9, RowName: 'A', SeatNumber: 1, HallSeatTypeId: 8, SeatTypeName: 'Standard', Pos_X: 10, Pos_Y: 20 }];
    const reload = () => {
        p.$('#hallForm').attr('data-mode', 2).attr('data-hall-id', 42);
        p.$('#hallForm #hallReadData').text(JSON.stringify({ SeatTypeConfigJson: persistedTypes, SeatMapJson: persistedSeats,
            SeatTypeCountJson: [{ SeatTypeName: persistedSeats[0].SeatTypeName, SeatCount: 1 }] }));
        p.hall.initializeSeatDraft();
    };
    reload();
    const old = p.hall.categories[0], vip = p.hall.categories[1];
    Object.assign(p.hall.seats[0], { CategoryKey: vip.key, HallSeatTypeId: vip.id, SeatType: vip.name });
    const draft = JSON.stringify(p.hall.seats);
    await p.hall.removeCategory(0);
    assert.equal(p.hall.categories[0], old);
    assert.equal(JSON.stringify(p.hall.seats), draft);
    assert.match(p.$('#hallSaveState').text(), /Lưu lần nữa/);
    assert.equal(p.calls.length, 0);
    // Chặn lưu cả khi bỏ qua nút xóa để tránh ghi dở bản nháp không hợp lệ.
    p.hall.categories.shift();
    await p.hall.saveHallManage();
    assert.equal(p.calls.length, 0);
    p.hall.categories.unshift(old);
    let metadataWrites = 0;
    p.$.ajax = async request => {
        if (request.url.endsWith('HallManage_Update')) {
            const types = JSON.parse(request.data.SeatTypesJson);
            // Thủ tục kiểm tra loại ghế đang dùng trước bước nhập ghế.
            if (persistedSeats.some(seat => !types.some(type => type.HallSeatTypeId === seat.HallSeatTypeId))) return { ResponseCode: -6 };
            persistedTypes = types;
            persistedSeats = JSON.parse(request.data.SeatsJson);
            metadataWrites++;
        }
        return { ResponseCode: 1 };
    };
    await p.hall.saveHallManage();
    assert.equal(metadataWrites, 1);
    assert.equal(persistedTypes.length, 2);
    reload();
    await p.hall.removeCategory(0);
    assert.deepEqual(plain(p.hall.categories.map(type => type.id)), [10]);
    await p.hall.saveHallManage();
    assert.equal(metadataWrites, 2);
    assert.equal(persistedTypes.length, 1);
    assert.equal(p.hall.saveBlocked, false);
});

test('persisted usage guard permits independent metadata edits and adding a new type', async () => {
    const p = editor();
    p.$('#hallForm').attr('data-hall-id', 42);
    p.hall.persistedUsedCategoryKeys = new Set(['id:8']);
    p.hall.seats[0].CategoryKey = 'id:8';
    p.hall.categories.push({ id: 0, key: 'draft:new', name: 'VIP', price: 200, color: '#00ff00' });
    p.$('#hallNote').val('Independent edit');
    await p.hall.saveHallManage();
    assert.equal(p.hall.saveBlocked, false);
    assert.equal(p.calls[0].data.Note, 'Independent edit');
    assert.equal(JSON.parse(p.calls[0].data.SeatTypesJson).length, 2);
    assert.ok(p.calls[1].url.endsWith('HallManage_UpdateSeatCoordinates'));
});

function editor() {
    const nodes = new Map(), calls = [], alerts = [];
    function element() {
        return { attributes: {}, children: [], focus() {}, classList: { add() {}, remove() {}, contains() { return false; } },
            setAttribute(name, value) { this.attributes[name] = String(value); },
            getAttribute(name) { return this.attributes[name]; },
            appendChild(child) { this.children.push(child); } };
    }
    function $(key) {
        if (key && key.wrapper) return key.wrapper;
        if (!nodes.has(key)) {
            const el = typeof key === 'object' ? key : element();
            const node = { 0: el, length: 1, properties: {}, content: '', value: '',
                attr(name, value) { if (value === undefined) return el.getAttribute(name); el.setAttribute(name, value); return this; },
                removeAttr(name) { delete el.attributes[name]; return this; },
                prop(name, value) { if (value === undefined) return this.properties[name]; this.properties[name] = value; return this; },
                val(value) { if (value === undefined) return this.value; this.value = value; return this; },
                text(value) { if (value === undefined) return this.content; this.content = value; return this; },
                html(value) { return this.text(value); },
                empty() { this.content = ''; el.children = []; return this; },
                append(value) { this.content += value; return this; },
                events: {}, on(event, delegate, handler) { this.events[event] = handler || delegate; return this; },
                one(event, handler) { return this.on(event, handler); },
                trigger(event) { this.events[event]?.call(el); return this; },
                each() { return this; }, eq() { return this; }, find() { return this; }, not() { return this; },
                css() { return this; }, hide() { this.properties.hidden = true; return this; }, toggleClass() { return this; }, removeClass() { return this; }, addClass() { return this; },
                is() { return false; }, modal(action) { this.modalAction = action; return this; }
            };
            el.wrapper = node;
            nodes.set(key, node);
        }
        return nodes.get(key);
    }
    const document = { contains: () => true, createDocumentFragment: element, createElementNS: element };
    const window = { confirm: () => true };
    const context = vm.createContext({ window, document, $, UrlRoot: '/',
        FormData: class { constructor() { this.fields = new Map(); } append(key, value) { this.fields.set(key, value); } }, Swal: { fire: (...args) => { alerts.push(args); return Promise.resolve({ isConfirmed: true }); } },
        setTimeout: () => {}, console });
    scripts.forEach(script => vm.runInContext(script, context));
    const hall = window.HallManage;
    context.HallManage = hall;
    hall.isView = false;
    hall.saving = false;
    hall.saveBlocked = false;
    hall.currentPage = 1;
    hall.pageSize = 10;
    hall.currentParams = { pageIndex: 2 };
    hall.categories = [{ id: 8, key: 'id:8', name: 'Standard', price: 100, color: '#ff0000', sortOrder: 2 }];
    hall.originalSeatKeys = ['A:1'];
    hall.replacementSeatKeys = null;
    hall.removedSeatKeys = [];
    hall.seats = [{ SeatId: 9, Row: 'A', Positon: '1', SeatType: 'Standard', HallSeatTypeId: 8, Pos_X: 10, Pos_Y: 20, Width: 17, Height: 17 }];
    hall.renderCategories = () => {};
    hall.validateGeneralInfo = () => true;
    hall.loadHallManageData = page => calls.push({ reload: page });
    $('#hallForm').attr('data-hall-id', 0).attr('data-mode', 1);
    $('#hallName').val('Hall');
    $('#hallVenue').val('7');
    $('#hallNote').val('Note');
    $('#hallScale').val('350 cho');
    $.ajax = async options => { calls.push(options); return { ResponseCode: 1, Extend: '42' }; };
    return { $, hall, calls, alerts, element, context };
}

test('loads real category IDs, sorting and seat coordinates; malformed reads block save', () => {
    const p = editor();
    const data = { SeatTypeConfigJson: JSON.stringify([{ HallSeatTypeId: 8, SeatTypeName: 'Standard', DefaultPrice: 100, Color: '#ff0000', SortOrder: 3 }]),
        SeatMapJson: JSON.stringify([{ SeatId: 9, RowName: 'B', SeatNumber: 2, HallSeatTypeId: 8, Pos_X: 75, Pos_Y: 99, Width: 20, Height: 21 }]),
        SeatTypeCountJson: JSON.stringify([{ SeatTypeName: 'Standard', SeatCount: 1 }]) };
    p.$('#hallForm').attr('data-mode', 2);
    p.$('#hallForm #hallReadData').text(JSON.stringify(data));
    p.hall.initializeSeatDraft();
    assert.equal(p.hall.seats[0].SeatType, 'Standard');
    assert.equal(p.hall.seats[0].Pos_Y, 99);
    assert.equal(p.hall.getLoaiGheData()[0].SortOrder, 3);
    assert.equal(p.hall.validateSeatDraft(), '');
    p.$('#hallForm #hallReadData').text(JSON.stringify({ ...data, SeatMapJson: '{broken' }));
    p.hall.initializeSeatDraft();
    assert.equal(p.hall.seatReadFailed, true);
    assert.notEqual(p.hall.validateSeatDraft(), '');
});

test('manual add/edit/delete retain coordinates and reject duplicates and fractional numbers', () => {
    const p = editor();
    const set = (index, row, number) => {
        p.hall.openSeatEditor(index);
        p.$('#seatEditorIndex').val(index); p.$('#seatEditorRow').val(row);
        p.$('#seatEditorNumber').val(number); p.$('#seatEditorType').val('Standard');
        p.hall.saveSeatEditor();
        if (p.hall.activeSeatDialog) p.hall.closeSeatDialog();
    };
    set(-1, ' b ', 2);
    assert.equal(p.hall.seats.length, 2);
    assert.equal(p.hall.seats[1].Row, 'B');
    set(-1, 'a', '01');
    set(-1, 'C', 1.5);
    assert.equal(p.hall.seats.length, 2);
    set(0, 'C', 3);
    assert.equal(p.hall.seats[0].Pos_X, 10);
    assert.equal(p.hall.seats[0].Positon, '3');
    p.hall.deleteSeat(1);
    p.hall.confirmDeleteSeats();
    assert.equal(p.hall.seats.length, 1);
    assert.equal(p.hall.validateSeatDraft(), '');
});

test('category and seat validation rejects invalid drafts', () => {
    for (const mutate of [
        h => { h.categories[0].price = 0; },
        h => { h.categories.push({ ...h.categories[0], name: ' standard ' }); },
        h => { h.seats.push({ ...h.seats[0], Row: ' a ', Positon: '01' }); },
        h => { h.seats[0].Positon = '1.5'; },
        h => { h.seats[0].SeatType = 'Missing'; },
        h => { h.seats = []; }
    ]) {
        const p = editor(); mutate(p.hall);
        assert.notEqual(p.hall.validateSeatDraft(), '');
    }
});

test('Create sends wizard metadata and unchanged seat payload without TempHallId, then coordinates with returned HallId', async () => {
    const p = editor();
    await p.hall.saveHallManage();
    assert.match(p.calls[0].url, /HallManage_Insert$/);
    assert.equal('TempHallId' in p.calls[0].data, false);
    assert.equal(p.calls[0].data.VenueId, 7);
    assert.equal(p.calls[0].data.BackgroundImageUrl, null);
    assert.equal(p.calls[0].data.Scale, '350 cho');
    assert.equal(p.calls[0].data.Capacity, 1);
    assert.deepEqual(JSON.parse(p.calls[0].data.SeatsJson), [{ RowName: 'A', SeatNumber: 1, SeatType: 'Standard', Pos_X: 10, Pos_Y: 20, Width: 17, Height: 17, HallSeatTypeId: 8 }]);
    assert.match(p.calls[1].url, /HallManage_UpdateSeatCoordinates$/);
    assert.equal(p.calls[1].data.hallId, 42);
    assert.deepEqual(JSON.parse(p.calls[1].data.coordinatesJson), [{ Name: 'A1', X: 10, Y: 20, Width: 17, Height: 17 }]);
    assert.deepEqual(p.calls[2], { reload: 2 });
});

test('Edit preserves its existing HallId and TempHallId mapping', async () => {
    const p = editor(); p.$('#hallForm').attr('data-hall-id', 19);
    await p.hall.saveHallManage();
    assert.match(p.calls[0].url, /HallManage_Update$/);
    assert.equal(p.calls[0].data.HallId, 19);
    assert.equal(p.calls[0].data.VenueId, 7);
    assert.equal(p.calls[0].data.Scale, '350 cho');
    assert.equal(p.calls[0].data.TempHallId, 19);
    assert.equal(p.calls[1].data.hallId, 19);
});

test('first application or transport failure stops Create/Edit; no compensation or automatic retry', async () => {
    for (const hallId of [0, 19]) for (const failAt of [0, 1]) for (const transport of [false, true]) {
        const p = editor(); p.$('#hallForm').attr('data-hall-id', hallId);
        p.$.ajax = async options => {
            p.calls.push(options);
            if (p.calls.length - 1 === failAt) {
                if (transport) throw { responseJSON: { Description: 'actual transport failure' } };
                return { ResponseCode: -7, Description: 'actual application failure' };
            }
            return { ResponseCode: 1, Extend: '42' };
        };
        await p.hall.saveHallManage();
        assert.equal(p.calls.length, failAt + 1);
        assert.match(p.$('#hallSaveState').text(), /actual (transport|application) failure/);
        assert.equal(p.hall.saving, false);
        assert.equal(p.hall.saveBlocked, true);
        await p.hall.saveHallManage();
        assert.equal(p.calls.length, failAt + 1);
    }
});

test('missing Create ID stops before coordinates and overlapping saves are ignored', async () => {
    const p = editor(); let finish;
    p.$.ajax = options => { p.calls.push(options); return new Promise(resolve => { finish = resolve; }); };
    const saving = p.hall.saveHallManage();
    await p.hall.saveHallManage();
    assert.equal(p.calls.length, 1);
    finish({ ResponseCode: 1 }); await saving;
    assert.equal(p.calls.length, 1);
    assert.equal(p.hall.saveBlocked, true);
});

test('Excel replaces draft seats only on success, blocks saving while importing, and retains draft on failure', async () => {
    const p = editor(); let request;
    p.$.ajax = options => { request = options; p.calls.push(options); };
    const before = plain(p.hall.seats);
    p.hall.importSeatFile({ name: 'seats.xlsx' });
    assert.match(request.url, /HallManage_ImportExcel$/);
    await p.hall.saveHallManage();
    assert.equal(p.calls.length, 1);
    request.success({ success: false, message: 'invalid workbook' }); request.complete();
    assert.deepEqual(plain(p.hall.seats), before);
    p.hall.importSeatFile({ name: 'seats.xlsx' });
    request.success({ success: true, data: [{ Row: 'D', Positon: 4, SeatType: 'Standard', Pos_X: 34, Pos_Y: 56 }] }); request.complete();
    assert.equal(p.hall.seats.length, 1);
    assert.equal(p.hall.seats[0].Row, 'D');
    assert.equal(p.hall.seats[0].Pos_X, 34);
    assert.equal(p.hall.importing, false);
});

test('SVG renders existing seats only; View cannot mutate seats or call write/import endpoints', async () => {
    const p = editor(); p.hall.isView = true;
    p.hall.seats[0].Pos_X = 0; p.hall.seats[0].Pos_Y = 0;
    const before = plain(p.hall.seats);
    p.hall.renderSeatMap();
    assert.equal(p.$('#all-seats')[0].children[0].children.length, 1);
    p.hall.saveSeatEditor(); p.hall.deleteSeat(0); p.hall.deleteSelectedSeats();
    p.hall.importSeatFile({ name: 'seats.xlsx' }); await p.hall.saveHallManage();
    assert.deepEqual(plain(p.hall.seats), before);
    assert.equal(p.calls.length, 0);
    p.hall.seats = []; p.hall.renderSeatMap();
    assert.equal(p.$('#all-seats')[0].children.length, 0);
});

test('Excel export uses the persisted Hall ID and reports failures without downloading login/error HTML', async () => {
    for (const json of [true, false]) {
        const p = editor(); let unloaded = false;
        p.context.Utils = { Loading() {}, UnLoading() { unloaded = true; } };
        p.context.fetch = async url => {
            assert.equal(url, '/SystemManage/ExportToExcel?hallId=19');
            return { ok: true, status: 200, headers: { get: () => json ? 'application/json' : 'text/html' },
                json: async () => ({ message: 'export failure' }),
                blob: () => { assert.fail('Error responses must not be downloaded'); } };
        };
        await p.hall.exportExcel(19);
        assert.equal(unloaded, true);
        assert.equal(p.alerts.length, 1);
        if (json) assert.equal(p.alerts[0][1], 'export failure');
    }
});

test('group movement preserves spacing and collects bounded coordinates', () => {
    const p = editor();
    const seats = [10, 40].map((x, index) => {
        const el = p.element(), rect = p.element(), text = p.element();
        el.setAttribute('data-index', index); rect.setAttribute('width', 17); rect.setAttribute('height', 17);
        return { el, rect, text, startX: x, startY: 20, w: 17, h: 17 };
    });
    p.hall.seats.push({ ...p.hall.seats[0], Positon: '2', Pos_X: 40 });
    p.hall.dragInfo = { startX: 0, startY: 0, seats };
    p.hall.movePickedSeats({ clientX: 9999, clientY: 9999 }, (x, y) => ({ x, y }));
    p.hall.endMovePickedSeats();
    const coords = plain(p.hall._collectSeatCoordinates());
    assert.equal(coords[1].X, 1153);
    assert.equal(coords[0].Y, 973);
    assert.equal(coords[1].X - coords[0].X, 30);
});

test('optional background updates only the SVG image and preserves seat coordinates', () => {
    const p = editor(); const before = plain(p.hall.seats);
    p.$('#hallBackgroundPreview').attr('src', 'blob:replacement').prop('hidden', false);
    p.hall.syncSeatBackground();
    assert.equal(p.$('#hallSeatBackground').attr('href'), 'blob:replacement');
    p.$('#hallBackgroundPreview').removeAttr('src').prop('hidden', true);
    p.hall.syncSeatBackground();
    assert.equal(p.$('#hallSeatBackground').attr('href'), undefined);
    assert.deepEqual(plain(p.hall.seats), before);
});


test('Create rejects invalid VenueId before any write', async () => {
    for (const value of ['', '0', '-1', '1.5', 'NaN', '2147483648']) {
        const p = editor();
        p.$('#hallVenue').val(value);
        await p.hall.saveHallManage();
        assert.equal(p.calls.length, 0);
        assert.notEqual(p.$('#hallSaveState').text(), '');
    }
});


test('Edit sends canonical persisted background even while a local preview is displayed', async () => {
    const p = editor();
    p.$('#hallForm').attr('data-hall-id', 19).attr('data-background-image-url', '/persisted.png');
    p.$('#hallBackgroundPreview').attr('src', 'blob:local-preview');
    await p.hall.saveHallManage();
    assert.equal(p.calls[0].data.BackgroundImageUrl, '/persisted.png');
    assert.equal(p.calls[0].data.VenueId, 7);
    assert.equal(p.calls[1].data.hallId, 19);
});

test('selected background is submitted as a file alongside unchanged wizard payload', async () => {
    for (const hallId of [0, 19]) {
        const p = editor();
        const image = { name: 'background.png', size: 123 };
        p.$('#hallForm').attr('data-hall-id', hallId);
        p.$('#hallBackgroundFile')[0].files = [image];
        p.$('#hallBackgroundPreview').attr('src', 'blob:local-preview');
        await p.hall.saveHallManage();
        const request = p.calls[0];
        assert.equal(request.processData, false);
        assert.equal(request.contentType, false);
        assert.equal(request.data.fields.get('BackgroundImage'), image);
        assert.equal(request.data.fields.get('VenueId'), 7);
        assert.equal(request.data.fields.get('Scale'), '350 cho');
        assert.deepEqual(JSON.parse(request.data.fields.get('SeatTypesJson')), plain(p.hall.getLoaiGheData()));
        assert.deepEqual(JSON.parse(request.data.fields.get('SeatsJson')), plain(p.hall.getGheData().data));
        assert.equal(request.data.fields.get('BackgroundImageUrl'), '');
        assert.equal(request.data.fields.has('TempHallId'), hallId > 0);
        assert.equal(p.calls[1].data.hallId, hallId || 42);
    }
});

test('coordinate failure after background save stops without media cleanup or retry', async () => {
    const p = editor();
    const image = { name: 'background.png', size: 123 };
    p.$('#hallBackgroundFile')[0].files = [image];
    p.$.ajax = async options => {
        p.calls.push(options);
        return p.calls.length === 1 ? { ResponseCode: 1, Extend: '42' } : { ResponseCode: -7, Description: 'coordinate failure' };
    };
    await p.hall.saveHallManage();
    assert.equal(p.calls.length, 2);
    assert.match(p.calls[0].url, /HallManage_Insert$/);
    assert.match(p.calls[1].url, /HallManage_UpdateSeatCoordinates$/);
    assert.equal(p.calls[0].data.fields.get('BackgroundImage'), image);
    assert.equal(p.hall.saveBlocked, true);
    await p.hall.saveHallManage();
    assert.equal(p.calls.length, 2);
});

test('cleared local selection submits no file and retains persisted background', async () => {
    const p = editor();
    p.$('#hallForm').attr('data-hall-id', 19).attr('data-background-image-url', '/persisted.png');
    p.$('#hallBackgroundFile')[0].files = [];
    p.$('#hallBackgroundPreview').attr('src', '/persisted.png');
    await p.hall.saveHallManage();
    assert.equal(p.calls[0].processData, true);
    assert.equal('BackgroundImage' in p.calls[0].data, false);
    assert.equal(p.calls[0].data.BackgroundImageUrl, '/persisted.png');
});

test('prepared state reports actual rows and Capacity-only state without generating seats', () => {
    const p = editor();
    p.$('#hallForm').attr('data-mode', 2);
    p.$('#hallForm #hallReadData').text(JSON.stringify({ Capacity: 400, SeatMapJson: '[]', SeatTypeConfigJson: '[]', SeatTypeCountJson: '[]' }));
    p.hall.initializeSeatDraft();
    assert.equal(p.hall.seats.length, 0);
    assert.equal(p.$('#hallPreparedCount').text(), 0);
    assert.match(p.$('#hallPreparedState').text(), /Chưa cấu hình ghế/);
    assert.match(p.$('#hallCapacityNote').text(), /400.*0/);
    assert.equal(p.hall.seatReadFailed, false);
});

test('inconsistent persisted counts and null map are unreadable, not empty verified maps', async () => {
    for (const map of ['[]', null]) {
        const p = editor(); p.$('#hallForm').attr('data-mode', 2).attr('data-hall-id', 19);
        p.$('#hallForm #hallReadData').text(JSON.stringify({ SeatMapJson: map, SeatTypeConfigJson: '[]', SeatTypeCountJson: '[{"SeatCount":330}]' }));
        p.hall.initializeSeatDraft(); await p.hall.saveHallManage();
        assert.equal(p.hall.seatReadFailed, true); assert.equal(p.calls.length, 0);
    }
});

test('category rename preserves persisted and new-type identity, assignments, counts and payload', () => {
    for (const id of [8, 0]) {
        const p = editor(); p.hall.categories[0].id = id; p.hall.categories[0].key = id ? 'id:8' : 'draft:0';
        p.hall.seats[0].CategoryKey = p.hall.categories[0].key; p.hall.seats[0].HallSeatTypeId = id;
        p.hall.initializeSeatEditor = () => {}; p.hall.initializeSeatDraft = () => {};
        p.hall.initializeWizard();
        p.$('#hallCategoryRows').events['input change'].call({ dataset: { categoryIndex: 0, categoryField: 'name' }, value: 'Renamed' });
        assert.equal(p.hall.seats[0].SeatType, 'Renamed');
        assert.equal(p.hall.categories[0].count, 1);
        assert.equal(p.hall.getGheData().data[0].SeatType, 'Renamed');
        assert.equal(p.hall.validateSeatDraft(), '');
    }
});

test('batch assignment updates selected actual seats, counts, IDs and serialization', () => {
    const p = editor();
    p.hall.categories.push({ id: 10, key: 'id:10', name: 'VIP', price: 200, color: '#00ff00' });
    p.hall.seats.push({ ...p.hall.seats[0], Positon: '2' }, { ...p.hall.seats[0], Positon: '3' });
    p.hall.getSelectedSeatIndexes = () => [0, 2];
    p.hall.openBatchSeatType(); p.$('#hallBatchSeatTypeTarget').val('id:10');
    p.hall.applyBatchSeatType();
    assert.deepEqual(plain(p.hall.seats.map(s => s.SeatType)), ['VIP', 'Standard', 'VIP']);
    assert.deepEqual(plain(p.hall.categories.map(c => c.count)), [1, 2]);
    assert.equal(p.hall.getGheData().data[2].HallSeatTypeId, 10);
    assert.equal(p.hall.validateSeatDraft(), '');
});

test('unintended subsets block Edit while explicit deletion and import remain saveable', async () => {
    const p = editor(); p.$('#hallForm').attr('data-hall-id', 19);
    p.hall.originalSeatKeys = ['A:1', 'A:2'];
    await p.hall.saveHallManage(); assert.equal(p.calls.length, 0);
    p.hall.removedSeatKeys = ['A:2']; await p.hall.saveHallManage();
    assert.equal(p.calls.length, 3);
    assert.deepEqual(JSON.parse(p.calls[0].data.SeatMapEditIntentJson).RemovedSeatKeys, ['A:2']);
    const q = editor(); q.$('#hallForm').attr('data-hall-id', 19); q.hall.originalSeatKeys = ['B:1', 'B:2'];
    q.hall.replacementSeatKeys = ['A:1', 'A:2'];
    await q.hall.saveHallManage(); assert.equal(q.calls.length, 0);
    q.hall.replacementSeatKeys = ['A:1']; await q.hall.saveHallManage();
    assert.equal(q.calls[0].data.Capacity, 1);
    assert.deepEqual(JSON.parse(q.calls[0].data.SeatMapEditIntentJson).ReplacementSeatKeys, ['A:1']);
});


test('seat label contrast follows type fill while full identity and persisted geometry remain unchanged', () => {
    for (const [color, expected] of [['#000000', '#ffffff'], ['#ffffff', '#000000'], ['#000080', '#ffffff'], ['#ffff00', '#000000'], ['#ff0000', '#000000']]) {
        const p = editor();
        p.hall.categories[0].color = color;
        const before = plain(p.hall.seats);
        p.hall.renderSeatMap();
        const group = p.$('#all-seats')[0].children[0].children[0];
        assert.equal(group.children[0].getAttribute('fill'), color);
        assert.equal(group.children[1].getAttribute('fill'), expected);
        assert.equal(group.children[1].textContent, '1');
        assert.equal(group.getAttribute('data-name'), 'A1');
        assert.equal(group.getAttribute('data-row-name'), 'A');
        assert.match(group.children[2].textContent, /^A1 — Standard$/);
        assert.equal(p.hall.getGheData().data[0].RowName, 'A');
        assert.equal(p.hall._collectSeatCoordinates()[0].Name, 'A1');
        assert.deepEqual(plain(p.hall.seats), before);
    }
});

test('open type controls follow category rename by stable key without changing unsaved seat fields', () => {
    const p = editor();
    p.hall.categories.push({ id: 10, key: 'id:10', name: 'VIP', price: 200, color: '#00ff00' });
    p.$('#seatEditorType option:selected').attr('data-category-key', 'id:10');
    p.$('#seatEditorType').val('VIP');
    p.$('#hallBatchSeatTypeTarget').val('id:10');
    p.$('#seatEditorRow').val('Unsaved row');
    p.$('#seatEditorNumber').val('12');
    p.hall.categories[1].name = 'Premium balcony';
    p.hall.renderSeats();
    assert.equal(p.$('#seatEditorType').val(), 'Premium balcony');
    assert.equal(p.$('#hallBatchSeatTypeTarget').val(), 'id:10');
    assert.match(p.$('#seatEditorType').html(), /Premium balcony/);
    assert.match(p.$('#hallBatchSeatTypeTarget').html(), /Premium balcony/);
    assert.doesNotMatch(p.$('#seatEditorType').html(), />VIP</);
    assert.equal(p.$('#seatEditorRow').val(), 'Unsaved row');
    assert.equal(p.$('#seatEditorNumber').val(), '12');
    p.hall.categories[1].name = '';
    p.hall.renderSeats();
    assert.equal(p.$('#seatEditorType').val(), '');
    assert.equal(p.$('#hallBatchSeatTypeTarget').val(), 'id:10');
    assert.match(p.$('#hallBatchSeatTypeTarget').html(), /value="id:10" disabled/);
    p.hall.categories[1].name = 'Restored name';
    p.hall.renderSeats();
    assert.equal(p.$('#seatEditorType').val(), 'Restored name');
    assert.equal(p.$('#hallBatchSeatTypeTarget').val(), 'id:10');
    p.hall.categories.splice(1, 1);
    p.hall.renderSeats();
    assert.doesNotMatch(p.$('#hallBatchSeatTypeTarget').html(), /Premium/);
    assert.equal(p.$('#hallBatchSeatTypeTarget').val(), 'id:8');
});

test('same seat number in different rows stays distinct in map identity and saved data', () => {
    const p = editor();
    p.hall.seats.push({ ...p.hall.seats[0], Row: 'B', Positon: '12' });
    p.hall.seats[0].Positon = '12';
    p.hall.renderSeatMap();
    const groups = p.$('#all-seats')[0].children[0].children;
    assert.deepEqual(groups.map(g => g.children[1].textContent), ['12', '12']);
    assert.deepEqual(groups.map(g => g.getAttribute('data-name')), ['A12', 'B12']);
    assert.deepEqual(plain(p.hall.getGheData().data.map(s => [s.RowName, s.SeatNumber])), [['A', 12], ['B', 12]]);
});

test('short numeric labels retain natural proportions; longer numbers stay within seat width', () => {
    for (const number of ['1', '12', '123']) {
        const p = editor();
        p.hall.seats[0].Positon = number;
        p.hall.renderSeatMap();
        const label = p.$('#all-seats')[0].children[0].children[0].children[1];
        assert.equal(label.textContent, number);
        assert.equal(label.getAttribute('textLength'), number.length > 2 ? '13' : undefined);
        assert.equal(Number(label.getAttribute('font-size')), 17 * .6);
    }
});

test('Select and Move expose mutually exclusive pressed states and retain pan semantics', () => {
    const p = editor(), calls = [];
    p.hall.hallPanZoom = { disablePan: () => calls.push('disable'), enablePan: () => calls.push('enable'), enableZoom() {} };
    p.hall.setSeatToolMode('select');
    assert.equal(p.$('#btnHallSeatSelectMode').attr('aria-pressed'), 'true');
    assert.equal(p.$('#btnHallSeatMoveMode').attr('aria-pressed'), 'false');
    assert.equal(calls.at(-1), 'disable');
    p.hall.setSeatToolMode('move');
    assert.equal(p.$('#btnHallSeatSelectMode').attr('aria-pressed'), 'false');
    assert.equal(p.$('#btnHallSeatMoveMode').attr('aria-pressed'), 'true');
    assert.equal(calls.at(-1), 'enable');
});

test('toolbar edit requires one selected seat; batch and delete require a selection and respect View', () => {
    const p = editor();
    for (const count of [0, 1, 2]) {
        p.hall.getSelectedSeatIndexes = () => Array.from({ length: count }, (_, i) => i);
        p.hall.syncSeatSelectionToTable();
        assert.equal(p.$('#hallEditSeat').prop('disabled'), count !== 1);
        assert.equal(p.$('#hallBatchSeatType, #hallDeleteSeats').prop('disabled'), count === 0);
    }
    p.hall.isView = true;
    p.hall.syncSeatSelectionToTable();
    assert.equal(p.$('#hallEditSeat').prop('disabled'), true);
    assert.equal(p.$('#hallBatchSeatType, #hallDeleteSeats').prop('disabled'), true);
});

test('table row actions edit the correct paged seat and delete through the existing intent path', () => {
    const p = editor();
    p.hall.seats = Array.from({ length: 12 }, (_, index) => ({ ...p.hall.seats[0], Positon: String(index + 1) }));
    p.hall.originalSeatKeys = p.hall.seats.map(seat => 'A:' + seat.Positon);
    p.hall.currentPage = 2;
    p.hall.renderTableExel(p.hall.seats);
    const html = p.$('#tblGhe tbody').html();
    const editAction = html.match(/class="hall-seat-action hall-seat-action-edit"[^>]*onclick="([^"]+)"/)[1];
    const deleteAction = html.match(/class="hall-seat-action hall-seat-action-delete"[^>]*onclick="([^"]+)"/)[1];
    assert.match(html, /aria-label="Sửa loại ghế A11"/);
    assert.match(html, /aria-label="Xóa ghế A11"/);
    p.context.actionButton = p.element();
    vm.runInContext('(function(){' + editAction + '}).call(actionButton)', p.context);
    assert.equal(p.hall.singleSeatTypeTarget, p.hall.seats[10]);
    assert.equal(p.$('#hallSingleSeatIdentity').text(), 'A · 11');
    p.$('#hallSingleSeatTypeTarget').val('id:8');
    p.hall.confirmSingleSeatType();
    assert.equal(p.hall.seats[10].Positon, '11');
    assert.equal(p.hall.seats[10].Pos_X, 10);
    assert.equal(p.hall.seats, p.hall.listGheData);
    assert.match(p.$('#tblGhe tbody').html(), /Sửa loại ghế A11/);
    vm.runInContext(deleteAction, p.context);
    assert.equal(p.hall.seats.length, 12);
    assert.equal(p.$('#hallDeleteSeatDialog').prop('hidden'), false);
    p.hall.confirmDeleteSeats();
    assert.equal(p.hall.seats.length, 11);
    assert.equal(p.hall.seats[10].Positon, '12');
    assert.deepEqual(plain(p.hall.removedSeatKeys).sort(), ['A:11']);
    assert.equal(p.hall.seats, p.hall.listGheData);
    assert.equal(p.hall.validateSeatDraft(), '');
});

test('table actions and checkboxes reflect View, saving and blocked-save states', () => {
    const p = editor();
    const controls = '#tblGhe .hall-seat-action, #tblGhe .seat-row-check, #checkAllSeats';
    for (const state of ['isView', 'saving', 'saveBlocked']) {
        p.hall[state] = true;
        p.hall.renderTableExel(p.hall.seats);
        assert.equal(p.$(controls).prop('disabled'), true);
        const html = p.$('#tblGhe tbody').html();
        if (state === 'isView') assert.doesNotMatch(html, /hall-seat-action-group/);
        else assert.match(html, /hall-seat-action-edit[^>]* disabled/);
        const before = plain(p.hall.seats);
        p.hall.openSeatEditor(0); p.hall.deleteSeat(0);
        assert.deepEqual(plain(p.hall.seats), before);
        p.hall[state] = false;
        p.hall.syncSeatSelectionToTable();
        assert.equal(p.$(controls).prop('disabled'), false);
    }
});

test('failed save keeps table mutations visibly disabled after general controls are restored', async () => {
    const p = editor();
    p.$.ajax = async () => ({ ResponseCode: -1, Description: 'save failed' });
    await p.hall.saveHallManage();
    assert.equal(p.hall.saveBlocked, true);
    assert.equal(p.$('#tblGhe .hall-seat-action, #tblGhe .seat-row-check, #checkAllSeats').prop('disabled'), true);
});


test('label size follows seat geometry and stays centered without changing coordinates', () => {
    for (const [width, height, size] of [[20, 30, 12], [40, 20, 12], [30, 30, 18]]) {
        const p = editor();
        p.hall.seats[0].Width = width;
        p.hall.seats[0].Height = height;
        const before = plain(p.hall.seats);
        p.hall.renderSeatMap();
        const label = p.$('#all-seats')[0].children[0].children[0].children[1];
        assert.equal(Number(label.getAttribute('font-size')), size);
        assert.equal(Number(label.getAttribute('x')), 10 + width / 2);
        assert.equal(Number(label.getAttribute('y')), 20 + height / 2);
        assert.equal(label.getAttribute('text-anchor'), 'middle');
        assert.equal(label.getAttribute('dominant-baseline'), 'central');
        assert.deepEqual(plain(p.hall.seats), before);
    }
});

test('single-seat type modal opens and cancels without changing draft, page or selection', () => {
    const p = editor();
    p.hall.seats.push({ ...p.hall.seats[0], Positon: '2' });
    p.hall.getSelectedSeatIndexes = () => [1];
    p.hall.currentPage = 2;
    const before = plain(p.hall.seats);
    p.hall.openSingleSeatTypeEditor(0, p.element());
    assert.equal(p.$('#hallSingleSeatTypeDialog').prop('hidden'), false);
    assert.equal(p.$('#hallSingleSeatCurrentType').text(), 'Standard');
    assert.equal(p.$('#hallSingleSeatTypeTarget').val(), 'id:8');
    assert.deepEqual(plain(p.hall.seats), before);
    p.$('#hallSingleSeatTypeTarget').val('unused-choice');
    p.hall.closeSingleSeatTypeEditor();
    assert.deepEqual(plain(p.hall.seats), before);
    assert.equal(p.hall.currentPage, 2);
    assert.deepEqual(p.hall.getSelectedSeatIndexes(), [1]);
    assert.equal(p.$('#hallSingleSeatTypeDialog').prop('hidden'), true);
    assert.equal(p.hall.singleSeatTypeTarget, null);
    assert.equal(p.calls.length, 0);
});

test('single-seat type confirm targets absolute first/middle/last paged rows and preserves payload/Map/selection', () => {
    for (const [page, index] of [[1, 0], [16, 150], [32, 310]]) {
        const p = editor();
        p.hall.categories.push({ id: 9, key: 'id:9', name: 'Premium', price: 200, color: '#00ff00', sortOrder: 3 });
        p.hall.seats = Array.from({ length: 317 }, (_, i) => ({ ...p.hall.seats[0], SeatId: i + 1, Positon: String(i + 1), CategoryKey: 'id:8', customPayload: 'keep-' + i }));
        p.hall.currentPage = page;
        p.hall.getSelectedSeatIndexes = () => [2, 3];
        p.hall.renderTableExel();
        const before = plain(p.hall.seats);
        const html = p.$('#tblGhe tbody').html();
        const action = html.match(/class="hall-seat-action hall-seat-action-edit"[^>]*onclick="([^"]+)"/)[1];
        p.context.actionButton = p.element();
        vm.runInContext('(function(){' + action + '}).call(actionButton)', p.context);
        assert.equal(p.hall.singleSeatTypeTarget, p.hall.seats[index]);
        assert.equal(p.$('#hallSingleSeatTypeTarget').val(), 'id:8');
        p.$('#hallSingleSeatTypeTarget').val('id:9');
        p.hall.confirmSingleSeatType();
        const after = plain(p.hall.seats);
        before[index].CategoryKey = 'id:9'; before[index].HallSeatTypeId = 9; before[index].SeatType = 'Premium';
        assert.deepEqual(after, before);
        assert.equal(p.hall.currentPage, page);
        assert.equal(p.hall.seats, p.hall.listGheData);
        assert.match(p.$('#tblGhe tbody').html(), /Premium/);
        const groups = p.$('#all-seats')[0].children[0].children;
        assert.equal(groups[index].children[0].getAttribute('fill'), '#00ff00');
        assert.equal(groups[index].children[0].getAttribute('x'), String(after[index].Pos_X));
        assert.deepEqual(groups.map((g, i) => g.getAttribute('class').includes('picked') ? i : -1).filter(i => i >= 0), [2, 3]);
        assert.equal(p.$('#hallSingleSeatTypeDialog').prop('hidden'), true);
        assert.equal(p.calls.length, 0);
    }
});

test('single-seat modal options use category keys and reject unknown choices or a replaced draft target', () => {
    const p = editor();
    p.hall.categories[0].name = 'Renamed type';
    p.hall.categories[0].color = '#00ff00';
    p.hall.seats[0].CategoryKey = 'id:8';
    p.hall.seats[0].SeatType = 'Renamed type';
    p.hall.openSingleSeatTypeEditor(0, p.element());
    assert.match(p.$('#hallSingleSeatTypeTarget').html(), /value="id:8">Renamed type/);
    const before = plain(p.hall.seats);
    p.$('#hallSingleSeatTypeTarget').val('unknown');
    p.hall.confirmSingleSeatType();
    assert.deepEqual(plain(p.hall.seats), before);
    assert.equal(p.alerts.length, 1);
    p.hall.seats = plain(p.hall.seats);
    p.$('#hallSingleSeatTypeTarget').val('id:8');
    p.hall.confirmSingleSeatType();
    assert.deepEqual(plain(p.hall.seats), before);
    assert.equal(p.hall.singleSeatTypeTarget, null);
    assert.equal(p.calls.length, 0);
});

test('View/saving/blocked state cannot open or confirm a single-seat type action', () => {
    for (const state of ['isView', 'saving', 'saveBlocked']) {
        const p = editor();
        p.hall[state] = true;
        const before = plain(p.hall.seats);
        p.hall.openSingleSeatTypeEditor(0, p.element());
        assert.equal(p.hall.singleSeatTypeTarget, undefined);
        p.hall.singleSeatTypeTarget = p.hall.seats[0];
        p.$('#hallSingleSeatTypeTarget').val('id:8');
        p.hall.confirmSingleSeatType();
        assert.deepEqual(plain(p.hall.seats), before);
        p.hall.renderTableExel();
        if (state === 'isView') assert.doesNotMatch(p.$('#tblGhe tbody').html(), /hall-seat-action|seat-row-check/);
        assert.equal(p.calls.length, 0);
    }
});

test('Add/Edit overlays cancel safely and confirm an absolute target without replacing draft payload', () => {
    for (const [page, index] of [[1, 0], [16, 150], [32, 310]]) {
        const p = editor();
        p.hall.seats = Array.from({ length: 317 }, (_, i) => ({ ...p.hall.seats[0], Positon: String(i + 1), customPayload: { keep: i } }));
        p.hall.currentPage = page;
        p.hall.getSelectedSeatIndexes = () => [2, 3];
        const target = p.hall.seats[index], before = plain(p.hall.seats);
        p.hall.openSeatEditor(index);
        assert.equal(p.hall.seatEditorTarget, target);
        assert.deepEqual(plain(p.hall.seats), before);
        p.$('#seatEditorRow').val('NOT SAVED');
        p.hall.closeSeatDialog();
        assert.deepEqual(plain(p.hall.seats), before);
        assert.equal(p.hall.currentPage, page);
        p.hall.openSeatEditor(index);
        p.$('#seatEditorRow').val('B');
        p.hall.saveSeatEditor();
        before[index].Row = 'B'; before[index].CategoryKey = 'id:8';
        // Vẽ lại không được làm mất trường dữ liệu bổ sung của ghế.
        const after = plain(p.hall.seats);
        for (let i = 0; i < after.length; i++) {
            delete after[i].STT; delete after[i].IsInvalid; delete after[i].IsDuplicate; delete after[i].ErrorMessage;
            delete before[i].STT; delete before[i].IsInvalid; delete before[i].IsDuplicate; delete before[i].ErrorMessage;
        }
        assert.deepEqual(after, before);
        assert.equal(p.hall.seats[index], target);
        assert.equal(p.hall.currentPage, page);
        assert.deepEqual(p.hall.getSelectedSeatIndexes(), [2, 3]);
        assert.equal(p.hall.seats, p.hall.listGheData);
        assert.equal(p.$('#all-seats')[0].children[0].children.length, 317);
        const snapshot = plain(p.hall.seats);
        p.hall.openSeatEditor(-1); p.hall.closeSeatDialog();
        assert.deepEqual(plain(p.hall.seats), snapshot);
        p.hall.openSeatEditor(-1);
        p.$('#seatEditorRow').val('NEW'); p.$('#seatEditorNumber').val('1');
        p.hall.saveSeatEditor();
        assert.equal(p.hall.seats.length, 318);
        assert.equal(p.hall.seats[317].Row, 'NEW');
        assert.equal(p.hall.seats[317].Positon, '1');
        assert.equal(p.calls.length, 0);
    }
});

test('Delete overlay cancel has no intent/mutation; confirm removes captured absolute seat only', () => {
    for (const index of [0, 150, 310]) {
        const p = editor();
        p.hall.seats = Array.from({ length: 317 }, (_, i) => ({ ...p.hall.seats[0], Positon: String(i + 1), customPayload: i }));
        p.hall.originalSeatKeys = p.hall.seats.map(s => 'A:' + s.Positon);
        const before = plain(p.hall.seats), target = p.hall.seats[index];
        p.hall.deleteSeat(index);
        assert.deepEqual(plain(p.hall.seats), before);
        assert.deepEqual(plain(p.hall.removedSeatKeys), []);
        p.hall.closeSeatDialog();
        assert.deepEqual(plain(p.hall.seats), before);
        p.hall.deleteSeat(index);
        // Chỉ số cũ không được chuyển thao tác sang một ghế khác.
        p.$('#seatEditorIndex').val(1);
        p.hall.confirmDeleteSeats();
        assert.equal(p.hall.seats.length, 316);
        assert.equal(p.hall.seats.includes(target), false);
        assert.deepEqual(plain(p.hall.seats.map(s => s.customPayload)), before.filter((_, i) => i !== index).map(s => s.customPayload));
        assert.deepEqual(plain(p.hall.removedSeatKeys), ['A:' + (index + 1)]);
        assert.equal(p.$('#all-seats')[0].children[0].children.length, 316);
        assert.equal(p.calls.length, 0);
    }
});

test('View cannot open/confirm any seat overlay, and an obsolete Edit target cannot turn into Add', () => {
    const p = editor(), before = plain(p.hall.seats);
    p.hall.isView = true;
    p.hall.openSeatEditor(-1); p.hall.openSeatEditor(0); p.hall.openBatchSeatType(); p.hall.deleteSeat(0);
    p.hall.saveSeatEditor(); p.hall.confirmDeleteSeats();
    assert.deepEqual(plain(p.hall.seats), before);
    assert.equal(p.hall.activeSeatDialog, undefined);
    p.hall.isView = false;
    p.hall.openSeatEditor(0);
    p.hall.seats = plain(p.hall.seats);
    p.hall.saveSeatEditor();
    assert.deepEqual(plain(p.hall.seats), before);
    assert.equal(p.hall.activeSeatDialog, null);
});
