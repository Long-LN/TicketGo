module.exports = async function ({ send, evaluate, waitFor, check, report, run, scheduleId, saleMode }) {
    if (!Number.isSafeInteger(scheduleId) || scheduleId<=0) throw new Error('Owned schedule ID required');
    await send('Emulation.setDeviceMetricsOverride',{width:1440,height:1100,deviceScaleFactor:1,mobile:false});
    async function list() {
        await send('Page.navigate',{url:'http://localhost:5610/Schedule/ScheduleManager'});
        await waitFor("typeof loadList==='function' && !!$('#dateFiltersPicker').data('daterangepicker')",'Schedule list unavailable');
        await evaluate(`(() => { const d=$('#dateFiltersPicker').data('daterangepicker');d.setStartDate(moment().startOf('day'));d.setEndDate(moment().add(10,'days').endOf('day'));$('#txtSearch').val(${JSON.stringify(run)});loadList(); })()`);
        await waitFor(`!!document.querySelector('tr[data-schedule-id="${scheduleId}"] .cms-action-edit')`,'Owned schedule edit action unavailable');
    }
    async function open() {
        await evaluate(`void document.querySelector('tr[data-schedule-id="${scheduleId}"] .cms-action-edit').click()`);
        await waitFor(`$('#modalSchedule').hasClass('show') && $('#modalSchedule').data('bs.modal')?._isTransitioning===false && Number($('#scheduleForm1 #ScheduleId').val())===${scheduleId} && !!window.stepper && !scheduleReadOnly`,'Schedule editor unavailable');
        check(await evaluate(`$('#scheduleForm1 #Notes').val().startsWith(${JSON.stringify(run)})`),'Owned schedule note identity verified before mutation');
    }
    await list(); await open();
    if (saleMode) {
        check(await evaluate("!scheduleCanConfigure && scheduleCanManageSeats && ['#HallId','#StartDate','#StartTime','#Duration','#OpenSaleTime','#CloseSaleTime','#CheckInTime','#CheckInEndTime'].every(s=>$(s).prop('disabled'))"),'Sale editor locks every configuration/time field and permits metadata/seat operations');
    }
    const note = run+(saleMode?'-sale-browser':'-browser');
    await evaluate(`(() => { $('#Notes').val(${JSON.stringify(note)});$('#scheduleForm1').trigger('submit');$('#scheduleForm1').trigger('submit'); })()`);
    await waitFor("!scheduleSaving && seatMapLoaded && document.querySelectorAll('#all-seats .seat-group').length===3 && document.querySelectorAll('#price-setting-container .item-container').length===2",'Saved schedule did not reach loaded price/seat step');
    check(report.writes['/Schedule/SaveDataSchedule']===1,'Repeated metadata/configuration Save sends one real write');
    if (saleMode) {
        check(await evaluate("Array.from(document.querySelectorAll('#price-setting-container .price-input')).every(e=>e.disabled)"),'Sale step keeps all price controls read-only');
        await evaluate("void document.querySelector('button[onclick=\"unlockAllSeats()\"]').click()");
        await waitFor('blockedSeats.length===0','Unlock-all draft did not clear blocked selection');
    } else {
        await evaluate("(() => { $('#price-setting-container .price-input').first().val('150.000');document.querySelector('#btnSeatSelectMode').click();document.querySelector('#all-seats .seat-group').dispatchEvent(new MouseEvent('click',{bubbles:true})); })()");
        await waitFor("document.querySelectorAll('#all-seats .seat-group.picked').length===1",'Available seat selection unavailable');
        await evaluate("(() => { document.querySelector('button[onclick=\"lockPickedSeats()\"]').click();$('#ReasonBlockSeats').val('Browser owned reason'); })()");
        await waitFor('blockedSeats.length===1','Selected available seat did not enter blocked draft');
    }
    await evaluate("(() => { $('#scheduleForm2').trigger('submit');$('#scheduleForm2').trigger('submit'); })()");
    await waitFor("!$('#modalSchedule').hasClass('show') && $('.modal-backdrop').length===0 && !document.body.classList.contains('modal-open')",'Schedule price/seat save did not finish');
    check((report.writes['/Schedule/SaveDataScheduleStep2']||0)===(saleMode?0:1),'Price write count respects state and double-Save guard');
    check(report.writes['/Schedule/LockSeats']===1,'One real atomic desired-seat snapshot is sent');
    await list(); await open();
    check(await evaluate(`$('#Notes').val()===${JSON.stringify(note)}`),'Fresh page preserves saved notes');
    await evaluate('stepper.next()');
    await waitFor('seatMapLoaded && priceWriteAvailable','Reopened snapshot unavailable');
    check(await evaluate(`blockedSeats.length===${saleMode?0:1} && Number($('#price-setting-container .price-input').first().val().replaceAll('.',''))===150000`),'Reopened schedule preserves override price and blocked-seat snapshot');
};
