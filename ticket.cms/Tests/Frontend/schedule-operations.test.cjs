const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const view = fs.readFileSync(path.join(__dirname, '../../CMS/Views/Schedule/ScheduleGetDetail.cshtml'), 'utf8');
const source = view.slice(view.indexOf('    async function saveLocalScheduleOperations()'), view.indexOf('    async function unlockAllSeats()'));

function setup(options = {}) {
    const controls = [{disabled:false},{disabled:true}], calls = [], messages = [];
    const state = { hidden:0, reloads:0, reason:'Owned reason', rows:[{id:3,price:'100.000'}] };
    const context = {
        scheduleReadOnly:false,scheduleSaving:false,scheduleCanConfigure:true,scheduleCanManageSeats:true,
        blockedSeats:[{id:4}],originalBlockedSeatIds:[],originalLockReason:'Owned reason',seatMapLoaded:true,priceWriteAvailable:true,
        UrlRoot:'/',Swal:{fire:message=>messages.push(message)},loadList:()=>state.reloads++, ...options
    };
    context.$ = selector => {
        if (selector==='#ScheduleId') return {val:()=>7};
        if (selector==='#ReasonBlockSeats') return {val:()=>state.reason};
        if (selector==='#modalSchedule') return {modal:()=>state.hidden++};
        if (selector==='#scheduleForm2 :input') return {each:callback=>controls.forEach(item=>callback.call(item))};
        if (selector==='#price-setting-container .item-container') return {each:callback=>state.rows.forEach(item=>callback.call(item))};
        if (typeof selector==='object') return {data:()=>selector.id,find:()=>({val:()=>selector.price})};
        throw new Error('Unexpected selector');
    };
    context.$.ajax = request => { calls.push(request); return Promise.resolve({ResponseCode:1}); };
    vm.createContext(context);
    vm.runInContext(source, context);
    return {context,state,controls,calls,messages};
}

test('open-sale lock-only Save skips price, rejects reentry while pending and restores control states', async () => {
    const p = setup({scheduleCanConfigure:false});
    let finish;
    p.context.$.ajax = request => { p.calls.push(request); return new Promise(resolve=>{finish=resolve;}); };
    const pending = p.context.saveLocalScheduleOperations();
    await p.context.saveLocalScheduleOperations();
    assert.equal(p.calls.length,1);
    assert.equal(p.calls[0].url,'/Schedule/LockSeats');
    assert.equal(p.context.scheduleSaving,true);
    assert.deepEqual(p.controls.map(c=>c.disabled),[true,true]);
    finish({ResponseCode:1}); await pending;
    assert.equal(p.state.hidden,1);
    assert.equal(p.context.scheduleSaving,false);
    assert.deepEqual(p.controls.map(c=>c.disabled),[false,true]);
});

test('lock failure after saved price keeps the editor, reports partial result and permits recovery', async () => {
    const p = setup();
    p.context.$.ajax = request => { p.calls.push(request); return Promise.resolve({ResponseCode:request.url.endsWith('/LockSeats')?-2:1,Description:'Seat policy rejected'}); };
    await p.context.saveLocalScheduleOperations();
    assert.equal(p.calls.length,2);
    assert.equal(p.state.hidden,0);
    assert.equal(p.context.scheduleSaving,false);
    assert.match(p.messages[0].text,/Giá đã được lưu/);
    assert.match(p.messages[0].text,/Seat policy rejected/);
    assert.equal(JSON.stringify(p.context.originalBlockedSeatIds),'[]');
    p.context.$.ajax = request => { p.calls.push(request); return Promise.resolve({ResponseCode:1}); };
    await p.context.saveLocalScheduleOperations();
    assert.equal(p.state.hidden,1);
    assert.equal(JSON.stringify(p.context.originalBlockedSeatIds),'["4"]');
});

test('invalid price, missing map, read-only and reason-only edit never send a write', async () => {
    for (const kind of ['price','map','readonly','reason']) {
        const p = setup();
        if (kind==='price') p.state.rows[0].price='-1';
        if (kind==='map') p.context.seatMapLoaded=false;
        if (kind==='readonly') p.context.scheduleReadOnly=true;
        if (kind==='reason') {p.context.originalBlockedSeatIds=['4'];p.state.reason='Changed reason';}
        await p.context.saveLocalScheduleOperations();
        assert.equal(p.calls.length,0,kind);
        assert.equal(p.state.hidden,0,kind);
    }
});

test('failed price sends no lock request and restores the form for a retry', async () => {
    const p = setup();
    p.context.$.ajax = request => {p.calls.push(request);return Promise.reject({responseJSON:{Description:'Price rights revoked'}});};
    await p.context.saveLocalScheduleOperations();
    assert.equal(p.calls.length,1);
    assert.equal(p.state.hidden,0);
    assert.equal(p.context.scheduleSaving,false);
    assert.equal(p.messages[0].text,'Price rights revoked');
    assert.deepEqual(p.controls.map(c=>c.disabled),[false,true]);
});
