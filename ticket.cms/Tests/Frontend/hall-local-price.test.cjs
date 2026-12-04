const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const path = require('node:path');

function hall(local) {
    const element = { attr() { return undefined; }, text() { return this; }, prop() { return this; } };
    const context = { window: { TicketLocal: local }, $: () => element };
    context.$.extend = Object.assign;
    vm.createContext(context);
    vm.runInContext(fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/system-manage/hall-manage.js'), 'utf8'), context);
    vm.runInContext(fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/system-manage/hall-seat-editor.js'), 'utf8'), context);
    return context.window.HallManage;
}

test('local prices accept zero and integer VND; reject negative, fractions and unsafe integers', () => {
    const h = hall(true);
    const validate = price => { h.categories = [{ name: 'VIP', price: price, color: '#0080ff' }]; return h.validateCategory(0); };
    assert.equal(validate('0'), true);
    assert.equal(validate('100'), true);
    for (const price of ['-1', '0.5', '', '9007199254740992']) assert.equal(validate(price), false, price);
});

test('final draft validation accepts local zero-price type and keeps remote positive-only rule', () => {
    for (const local of [true, false]) {
        const h = hall(local);
        h.categories = [{ name: 'VIP', price: 0, color: '#0080ff' }];
        h.seats = [{ Row: 'A', Positon: '1' }];
        h.refreshSeatValidation = () => {};
        h.getGheData = () => ({ isValid: true });
        assert.equal(h.validateSeatDraft() === '', local);
        h.categories[0].price = 0.5;
        assert.equal(h.validateSeatDraft() === '', !local);
    }
});

test('non-local zero-price validation keeps the previous positive-only behavior', () => {
    const h = hall(false);
    h.categories = [{ name: 'VIP', price: '0', color: '#0080ff' }];
    assert.equal(h.validateCategory(0), false);
    h.categories[0].price = '0.5';
    assert.equal(h.validateCategory(0), true);
});
