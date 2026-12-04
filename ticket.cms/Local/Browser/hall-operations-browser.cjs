// Called by the shared isolated Chrome runner; edits only the UUID-owned hall.
module.exports = async function ({ send, evaluate, waitFor, check, report, run, hallId, metadataOnly }) {
    if (!Number.isSafeInteger(hallId) || hallId <= 0) throw new Error('Owned hall ID required');
    await send('Emulation.setDeviceMetricsOverride', { width: 1440, height: 1100, deviceScaleFactor: 1, mobile: false });
    await send('Page.navigate', { url: 'http://localhost:5610/SystemManage/HallManage' });
    await waitFor("!!window.HallManage && !!document.querySelector('#show-table-body')", 'Hall list unavailable');
    await evaluate(`(() => { $('#txtSearch').val(${JSON.stringify(run)}); HallManage.loadHallManageData(1); })()`);
    if (metadataOnly) {
        await waitFor(`!!document.querySelector('[data-hall-meta="${hallId}"]')`, 'Used hall metadata button unavailable');
        check(await evaluate(`document.querySelector('tr[data-hall-id="${hallId}"] .hall-name').textContent.trim()===${JSON.stringify(run + '-metadata')}`), 'Exact used hall identity verified');
        await evaluate(`void document.querySelector('[data-hall-meta="${hallId}"]').click()`);
        await waitFor("!!document.querySelector('#opsHallName') && document.querySelector('#opsHallName').value.length>0", 'Metadata form unavailable');
        await evaluate(`(() => { document.querySelector('#opsHallName').value=${JSON.stringify(run + '-browser-meta')}; document.querySelector('#opsHallNote').value='Browser owned note'; document.querySelector('.swal2-confirm').click(); })()`);
        await waitFor(`!document.querySelector('#opsHallName') && document.querySelector('tr[data-hall-id="${hallId}"] .hall-name')?.textContent.trim()===${JSON.stringify(run + '-browser-meta')}`, 'Used hall metadata save failed');
        check(report.writes['/SystemManage/HallManage_UpdateMetadataLocal'] === 1, 'Metadata dialog sends one real authorized save');
        await send('Page.reload', { ignoreCache: true });
        await waitFor("!!window.HallManage && !!document.querySelector('#show-table-body')", 'Metadata page reload unavailable');
        await evaluate(`(() => { $('#txtSearch').val(${JSON.stringify(run)}); HallManage.loadHallManageData(1); })()`);
        await waitFor(`document.querySelector('tr[data-hall-id="${hallId}"] .hall-name')?.textContent.trim()===${JSON.stringify(run + '-browser-meta')}`, 'Saved metadata lost on reload');
        check(true, 'Used hall metadata persists on fresh page');
        return;
    }
    await waitFor(`!!document.querySelector('tr[data-hall-id="${hallId}"] .hall-action-edit[data-mode="2"]')`, 'Owned hall edit action unavailable');
    check(await evaluate(`document.querySelector('tr[data-hall-id="${hallId}"] .hall-name').textContent.trim()===${JSON.stringify(run + '-edited')}`), 'Exact owned hall identity verified before any browser mutation');
    async function open(seatCount = 3) {
        await evaluate(`void document.querySelector('tr[data-hall-id="${hallId}"] .hall-action-edit[data-mode="2"]').click()`);
        await waitFor(`$('#hallModal').hasClass('show') && $('#hallModal').data('bs.modal')?._isTransitioning===false && Number($('#hallForm').attr('data-hall-id'))===${hallId} && HallManage.seats?.length===${seatCount} && document.querySelectorAll('#all-seats .seat-group').length===${seatCount}`, 'Owned hall canvas unavailable');
    }
    await open();
    const before = await evaluate('HallManage._collectSeatCoordinates()');
    await evaluate("(() => { document.querySelector('#hall-map-svg').scrollIntoView({block:'center'}); document.querySelector('#hallMapFit').click(); document.querySelector('#btnHallSeatSelectMode').click(); })()");
    await evaluate('new Promise(resolve=>requestAnimationFrame(()=>requestAnimationFrame(resolve)))');
    const scale = await evaluate("document.querySelector('#all-seats rect').getScreenCTM().a");
    const wheelPoint = await evaluate("(() => { const r=document.querySelector('#hall-map-svg').getBoundingClientRect();return {x:r.x+r.width/2,y:r.y+r.height/2}; })()");
    await send('Input.dispatchMouseEvent', { type: 'mouseWheel', x: wheelPoint.x, y: wheelPoint.y, deltaX: 0, deltaY: 300 });
    await waitFor(`Math.abs(document.querySelector('#all-seats rect').getScreenCTM().a-${scale})>0.001`, 'Mouse wheel did not zoom');
    check(true, 'Real mouse wheel changes canvas scale');
    await evaluate("void document.querySelector('#hallMapFit').click()");
    await evaluate('new Promise(resolve=>requestAnimationFrame(()=>requestAnimationFrame(resolve)))');
    check(Math.abs(await evaluate("document.querySelector('#all-seats rect').getScreenCTM().a") - scale) < 0.001, 'Fit restores canvas scale without changing geometry');
    async function mouseSeat(index, modifiers = 0, dx = 0, dy = 0) {
        await evaluate(`document.querySelector('#all-seats .seat-group[data-index="${index}"]').scrollIntoView({block:'center',inline:'center'})`);
        await evaluate('new Promise(resolve=>requestAnimationFrame(()=>requestAnimationFrame(resolve)))');
        const p = await evaluate(`(() => { const r=document.querySelector('#all-seats .seat-group[data-index="${index}"] rect').getBoundingClientRect();return {x:r.x+r.width/2,y:r.y+r.height/2}; })()`);
        check(Number.isFinite(p.x) && p.y > 0 && p.y < 1100 && p.x > 0 && p.x < 1440, 'Seat ' + index + ' is visible for real mouse input');
        await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: p.x, y: p.y, modifiers });
        await send('Input.dispatchMouseEvent', { type: 'mousePressed', button: 'left', buttons: 1, clickCount: 1, x: p.x, y: p.y, modifiers });
        if (dx || dy) await send('Input.dispatchMouseEvent', { type: 'mouseMoved', button: 'left', buttons: 1, x: p.x + dx, y: p.y + dy, modifiers });
        await send('Input.dispatchMouseEvent', { type: 'mouseReleased', button: 'left', buttons: 0, clickCount: 1, x: p.x + dx, y: p.y + dy, modifiers });
    }
    await mouseSeat(0, 0, 35, 25);
    const dragged = await evaluate('HallManage._collectSeatCoordinates()');
    check(dragged[0].X !== before[0].X && dragged[0].Y !== before[0].Y && JSON.stringify(dragged.slice(1)) === JSON.stringify(before.slice(1)), 'Real mouse drag changes only the selected seat coordinates');
    await mouseSeat(1, 2);
    check(await evaluate('JSON.stringify(HallManage.getSelectedSeatIndexes().sort())') === '[0,1]', 'Ctrl mouse selection selects exactly two seats');
    await evaluate("void document.querySelector('#hallBatchSeatType').click()");
    await waitFor("HallManage.activeSeatDialog==='#hallBatchSeatTypePanel'", 'Batch seat type dialog unavailable');
    await evaluate("(() => { const c=HallManage.categories.find(c=>c.name==='STD'); document.querySelector('#hallBatchSeatTypeTarget').value=c.key; document.querySelector('#hallApplyBatchSeatType').click(); })()");
    check(await evaluate("HallManage.seats[0].SeatType==='STD' && HallManage.seats[1].SeatType==='STD' && HallManage.seats[2].SeatType==='VIP'"), 'Batch type edit updates only selected seats');
    await evaluate("void document.querySelector('#hallMapFit').click()");
    await evaluate('new Promise(resolve=>requestAnimationFrame(()=>requestAnimationFrame(resolve)))');
    await mouseSeat(2);
    await evaluate("void document.querySelector('#hallDeleteSeats').click()");
    await waitFor("HallManage.activeSeatDialog==='#hallDeleteSeatDialog'", 'Seat delete confirmation unavailable');
    await evaluate("void document.querySelector('#hallConfirmDeleteSeat').click()");
    check(await evaluate("HallManage.seats.length===2 && HallManage.removedSeatKeys.includes('A:3')"), 'Confirmed delete records only the selected seat removal');
    const saved = await evaluate('({coordinates:HallManage._collectSeatCoordinates(),types:HallManage.seats.map(s=>s.SeatType)})');
    await evaluate("(() => { $('#hallSaveAll').click(); $('#hallSaveAll').click(); })()");
    await waitFor("!$('#hallModal').hasClass('show') && $('.modal-backdrop').length===0 && !document.body.classList.contains('modal-open')", 'Hall save did not complete');
    check(report.writes['/SystemManage/HallManage_Update'] === 1, 'Repeated Save sends one real atomic update');
    await send('Page.reload', { ignoreCache: true });
    await waitFor("!!window.HallManage && !!document.querySelector('#show-table-body')", 'Hall reload unavailable');
    await evaluate(`(() => { $('#txtSearch').val(${JSON.stringify(run)}); HallManage.loadHallManageData(1); })()`);
    await waitFor(`!!document.querySelector('tr[data-hall-id="${hallId}"] .hall-action-edit[data-mode="2"]')`, 'Reloaded owned hall absent');
    await open(2);
    const reloaded = await evaluate('({coordinates:HallManage._collectSeatCoordinates(),types:HallManage.seats.map(s=>s.SeatType)})');
    check(JSON.stringify(reloaded) === JSON.stringify(saved), 'Fresh page and reopened canvas preserve dragged coordinates and seat types');
    check(await evaluate("HallManage.categories.some(c=>c.name==='STD' && Number(c.price)===0)"), 'Zero-price type remains editable after reload');
    report.saved = saved;
};
