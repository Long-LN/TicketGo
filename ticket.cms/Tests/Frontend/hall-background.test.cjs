const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const script = ['hall-manage.js', 'hall-seat-editor.js'].map(file => fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/system-manage', file), 'utf8')).join('\n');

function wizard(mode = 1, persistedUrl = '') {
    const nodes = new Map(), revoked = [], created = [], requests = [];
    function $(selector) {
        if (typeof selector === 'object') return selector.wrapper;
        if (!nodes.has(selector)) {
            const element = { value: '', files: [], complete: false, naturalWidth: 0, focus() { this.focused = true; } };
            const node = {
                0: element, attributes: {}, properties: {}, events: {}, content: '',
                attr(name, value) { if (value === undefined) return this.attributes[name]; this.attributes[name] = String(value); return this; },
                removeAttr(name) { delete this.attributes[name]; return this; },
                prop(name, value) { if (value === undefined) return this.properties[name]; this.properties[name] = value; return this; },
                val(value) { if (value === undefined) return element.value; element.value = value; if (!value) element.files = []; return this; },
                text(value) { if (value === undefined) return this.content; this.content = value; return this; },
                on(event, delegate, handler) { this.events[event] = handler || delegate; return this; },
                one(event, handler) { return this.on(event, handler); },
                trigger(event, ...args) { if (event === 'focus') element.focus(); this.events[event]?.call(element, ...args); return this; },
                first() {
                    if (selector === '#hallCategoryRows [aria-invalid="true"]') {
                        return [...nodes.values()].find(item => item[0].id.startsWith('hallCategory') && item.attr('aria-invalid') === 'true') || this;
                    }
                    return this;
                },
                each(callback) {
                    if (selector === '#hallGeneralInfo [required]') {
                        ['#hallName', '#hallVenue', '#hallScale'].forEach(id => callback.call($(id)[0]));
                    }
                    return this;
                },
                css() { return this; }, toggleClass() { return this; }, empty() { return this; }, append() { return this; }, scrollTop() { return this; }
            };
            element.wrapper = node;
            element.getAttribute = name => node.attributes[name];
            element.id = selector.slice(1);
            nodes.set(selector, node);
        }
        return nodes.get(selector);
    }
    $.ajax = options => { requests.push(options); throw new Error('Unexpected request'); };
    $('#hallForm').attr('data-mode', mode);
    $('#hallName').val('Hall');
    $('#hallVenue').val('7');
    $('#hallScale').val('500 chỗ');
    if (persistedUrl) $('#hallBackgroundPreview').attr('src', persistedUrl);
    $('#hallBackgroundPreview').prop('hidden', !persistedUrl);
    $('#hallBackgroundState').text(persistedUrl ? 'Ảnh nền đã cấu hình.' : 'Chưa chọn ảnh nền rạp.');
    $('#hallBackgroundError').prop('hidden', true);
    $('#hallBackgroundRemove').prop('hidden', true);
    const window = {};
    vm.runInNewContext(script, { window, $, fetch: options => { requests.push(options); throw new Error('Unexpected request'); }, URL: {
        createObjectURL(file) { const url = 'blob:local-' + created.length; created.push({ file, url }); return url; },
        revokeObjectURL(url) { revoked.push(url); }
    } });
    const hall = window.HallManage;
    const seats = [{ SeatId: 9, Row: 'A', Positon: '1', SeatType: 'Thường', HallSeatTypeId: 3, Pos_X: 10, Pos_Y: 20, Width: 17, Height: 17 }];
    const categories = [{ id: 3, name: 'Thường', price: 100, color: '#ff0000', count: 1 }];
    // Cố định bước đọc ghế để chỉ kiểm tra sự kiện ảnh nền và nút Kiểm tra.
    hall.initializeSeatDraft = () => { hall.seats = seats; hall.categories = categories; };
    hall.initializeSeatEditor = () => {};
    hall.initializeWizard();
    return { $, hall, revoked, created, requests, seats, categories,
        select(name = 'background.png', size = 100, type = '') {
            $('#hallBackgroundFile')[0].files = [{ name, size, type }];
            $('#hallBackgroundFile').trigger('change');
        },
        remove() { $('#hallBackgroundRemove').trigger('click'); }
    };
}

test('Create keeps the optional background and seat draft on the same page', () => {
    const p = wizard();
    const seatData = JSON.stringify([p.hall.seats, p.hall.categories]);
    p.select();
    assert.equal(p.$('#hallBackgroundPreview').attr('src'), 'blob:local-0');
    assert.equal(p.$('#hallSeatBackground').attr('href'), 'blob:local-0');
    assert.equal(p.$('#hallBackgroundRemove').prop('hidden'), false);
    assert.equal(p.$('#hallBackgroundState').text(), 'Ảnh mới — chưa lưu.');
    assert.equal(p.$('#hallBackgroundPrompt').text(), 'Đổi ảnh');
    p.remove();
    assert.equal(p.$('#hallBackgroundPreview').attr('src'), undefined);
    assert.equal(p.$('#hallSeatBackground').attr('href'), undefined);
    assert.equal(p.$('#hallBackgroundPreview').prop('hidden'), true);
    assert.equal(p.$('#hallBackgroundRemove').prop('hidden'), true);
    assert.equal(p.$('#hallBackgroundFile').val(), '');
    assert.equal(p.$('#hallBackgroundPrompt').text(), 'Chọn ảnh');
    assert.deepEqual(p.revoked, ['blob:local-0']);
    assert.equal(p.hall.seats, p.seats);
    assert.equal(p.hall.categories, p.categories);
    assert.equal(JSON.stringify([p.hall.seats, p.hall.categories]), seatData);
});

test('merged background component accepts drops and preserves canonical image when cancelled', () => {
    const persisted = 'https://cdn.example/hall.svg';
    const p = wizard(2, persisted);
    let prevented = false;
    const files = [{ name: 'replacement.svg', size: 100, type: 'image/svg+xml' }];
    p.$('#hallBackgroundComponent').trigger('dragover drop', {
        type: 'drop', preventDefault() { prevented = true; }, originalEvent: { dataTransfer: { files } }
    });
    assert.equal(prevented, true);
    assert.equal(p.$('#hallSeatBackground').attr('href'), 'blob:local-0');
    assert.equal(p.$('#hallBackgroundPrompt').text(), 'Đổi ảnh');
    p.remove();
    assert.equal(p.$('#hallSeatBackground').attr('href'), persisted);
    assert.equal(p.$('#hallBackgroundPrompt').text(), 'Đổi ảnh');
    assert.equal(p.hall.seats, p.seats);
});

test('Edit removal restores persisted background; repeated replacement and close release only local URLs', () => {
    const persisted = 'https://cdn.example/hall.png';
    const p = wizard(2, persisted);
    const seatData = JSON.stringify([p.hall.seats, p.hall.categories]);
    assert.equal(p.$('#hallSeatBackground').attr('href'), persisted);
    p.select();
    p.select('replacement.jpg');
    assert.deepEqual(p.revoked, ['blob:local-0']);
    p.remove();
    assert.equal(p.$('#hallBackgroundPreview').attr('src'), persisted);
    assert.equal(p.$('#hallSeatBackground').attr('href'), persisted);
    assert.equal(p.$('#hallBackgroundPreview').prop('hidden'), false);
    assert.equal(p.$('#hallBackgroundState').text(), 'Ảnh nền đã cấu hình.');
    assert.deepEqual(p.revoked, ['blob:local-0', 'blob:local-1']);
    p.select('third.png');
    p.$('#hallModal').trigger('hidden.bs.modal.hallBackground');
    assert.deepEqual(p.revoked, ['blob:local-0', 'blob:local-1', 'blob:local-2']);
    assert.equal(JSON.stringify([p.hall.seats, p.hall.categories]), seatData);
});

test('Edit without a persisted background returns to an empty optional background', () => {
    const p = wizard(2);
    p.select();
    p.remove();
    assert.equal(p.$('#hallBackgroundPreview').attr('src'), undefined);
});

test('invalid, oversized, and undecodable optional images report errors without changing the draft', () => {
    for (const [name, size] of [['file.txt', 100], ['unsupported.gif', 100], ['large.svg', 11 * 1024 * 1024], ['large.png', 11 * 1024 * 1024], ['broken.png', 100]]) {
        const p = wizard();
        p.select(name, size);
        if (name === 'broken.png') p.$('#hallBackgroundPreview').trigger('error');
        assert.equal(p.$('#hallBackgroundError').prop('hidden'), false);
        p.remove();
        assert.equal(p.$('#hallBackgroundError').prop('hidden'), true);
        assert.equal(p.$('#hallBackgroundPreview').attr('src'), undefined);
        assert.equal(p.hall.seats, p.seats);
    }
});

test('SVG and existing raster selections share preview lifecycle; spoofed SVG MIME is rejected', () => {
    for (const [name, type] of [['background.SVG', 'image/svg+xml'], ['background.png', 'image/png'], ['background.jpg', 'image/jpeg'], ['background.jpeg', 'image/jpeg'], ['background.webp', 'image/webp']]) {
        const p = wizard(2, 'https://cdn.example/hall.svg');
        p.select(name, 100, type);
        assert.equal(p.created.length, 1);
        assert.equal(p.$('#hallBackgroundError').prop('hidden'), true);
        p.remove();
        assert.equal(p.$('#hallSeatBackground').attr('href'), 'https://cdn.example/hall.svg');
        assert.deepEqual(p.revoked, ['blob:local-0']);
    }
    const p = wizard();
    p.select('spoofed.svg', 100, 'text/html');
    assert.equal(p.created.length, 0);
    assert.equal(p.$('#hallBackgroundError').prop('hidden'), false);
});

test('View ignores background selection and removal', () => {
    const persisted = 'https://cdn.example/hall.png';
    const p = wizard(3, persisted);
    p.select();
    p.remove();
    assert.equal(p.created.length, 0);
    assert.equal(p.revoked.length, 0);
    assert.equal(p.$('#hallBackgroundPreview').attr('src'), persisted);
});


test('single-page save validation still marks and focuses missing required general fields', () => {
    const p = wizard();
    p.$('#hallName').val(' ');
    assert.equal(p.hall.validateGeneralInfo(), false);
    assert.equal(p.$('#hallName').attr('aria-invalid'), 'true');
    assert.equal(p.$('#hallNameError').prop('hidden'), false);
    assert.equal(p.$('#hallName')[0].focused, true);
    p.$('#hallName').val('Hall');
    assert.equal(p.hall.validateGeneralInfo(), true);
    assert.equal(p.$('#hallNameError').prop('hidden'), true);
});

test('Check rejects missing required metadata and clears stale success with visible error and focus', () => {
    const p = wizard(2);
    p.$('#hallValidateDraft').trigger('click');
    assert.equal(p.$('#hallValidationState').text(), 'Thông tin bản nháp hợp lệ; chưa lưu.');
    p.$('#hallName').val(' ');
    p.$('#hallValidateDraft').trigger('click');
    assert.match(p.$('#hallValidationState').text(), /thông tin chung/);
    assert.equal(p.$('#hallNameError').prop('hidden'), false);
    assert.equal(p.$('#hallName').attr('aria-invalid'), 'true');
    assert.equal(p.$('#hallName')[0].focused, true);
    assert.deepEqual(p.requests, []);
});

test('Check accepts a valid draft without saving or changing its business payload', () => {
    const p = wizard(2);
    const before = JSON.stringify([p.hall.getLoaiGheData(), p.hall.getGheData().data]);
    p.$('#hallValidateDraft').trigger('click');
    assert.equal(p.$('#hallValidationState').text(), 'Thông tin bản nháp hợp lệ; chưa lưu.');
    assert.equal(JSON.stringify([p.hall.getLoaiGheData(), p.hall.getGheData().data]), before);
    assert.equal(p.hall.saving, false);
    assert.equal(p.hall.saveBlocked, false);
    assert.deepEqual(p.requests, []);
});

test('Check retains category error visibility and focus with valid metadata', () => {
    const p = wizard(2);
    p.categories[0].price = 0;
    p.$('#hallValidateDraft').trigger('click');
    assert.match(p.$('#hallValidationState').text(), /loại ghế/);
    assert.equal(p.$('#hallCategoryPrice0Error').prop('hidden'), false);
    assert.equal(p.$('#hallCategoryPrice0').attr('aria-invalid'), 'true');
    assert.equal(p.$('#hallCategoryPrice0')[0].focused, true);
    assert.deepEqual(p.requests, []);
});

test('Check still rejects duplicate seats with valid metadata and categories', () => {
    const p = wizard(2);
    p.seats.push({ ...p.seats[0] });
    p.$('#hallValidateDraft').trigger('click');
    assert.match(p.$('#hallValidationState').text(), /ghế trùng vị trí/);
    assert.equal(p.seats.every(seat => seat.IsDuplicate), true);
    assert.deepEqual(p.requests, []);
});

test('Check succeeds after correcting metadata, category and seat errors', () => {
    const p = wizard(2);
    p.$('#hallName').val('');
    p.categories[0].price = 0;
    p.seats.push({ ...p.seats[0] });
    p.$('#hallValidateDraft').trigger('click');
    p.$('#hallName').val('Hall');
    p.$('#hallValidateDraft').trigger('click');
    assert.equal(p.$('#hallNameError').prop('hidden'), true);
    p.categories[0].price = 100;
    p.$('#hallValidateDraft').trigger('click');
    assert.equal(p.$('#hallCategoryPrice0Error').prop('hidden'), true);
    assert.match(p.$('#hallValidationState').text(), /ghế trùng vị trí/);
    p.seats.pop();
    p.$('#hallValidateDraft').trigger('click');
    assert.equal(p.$('#hallValidationState').text(), 'Thông tin bản nháp hợp lệ; chưa lưu.');
    assert.equal(p.$('#hallName').attr('aria-invalid'), 'false');
    assert.equal(p.seats[0].IsDuplicate, false);
    assert.deepEqual(p.requests, []);
});

test('Save continues to reject missing metadata before any request', async () => {
    const p = wizard(2);
    p.$('#hallName').val('');
    await p.hall.saveHallManage();
    assert.equal(p.$('#hallNameError').prop('hidden'), false);
    assert.equal(p.$('#hallName')[0].focused, true);
    assert.equal(p.hall.saving, false);
    assert.deepEqual(p.requests, []);
});
