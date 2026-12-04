// Installed Chrome and CDP only. This runner mutates exact UUID-owned operation fixtures.
const fs = require('node:fs');
const path = require('node:path');
const { spawn, spawnSync } = require('node:child_process');
const { randomUUID } = require('node:crypto');
const { setTimeout: delay } = require('node:timers/promises');

async function main() {
    const moduleName = process.argv[2], run = process.argv[3];
    const fixtureModule = moduleName === 'operations' ? 'ticket' : moduleName;
    if (!['venue', 'hall', 'show', 'schedule', 'customer', 'ticket', 'operations'].includes(moduleName) || !(new RegExp('^' + fixtureModule + '-[a-f0-9]{32}$')).test(run || '')) throw new Error('Owned operations run required.');
    const root = path.resolve(__dirname, '../..'), runtime = path.join(root, 'Local/.runtime');
    const credentials = JSON.parse(fs.readFileSync(path.join(root, 'Local/Database/.runtime/credentials.json'), 'utf8'));
    if (credentials.host !== '127.0.0.1' || credentials.port !== 33407) throw new Error('Local identity required.');
    const adminUsername = credentials.admin_username ?? 'local.admin';
    const id = randomUUID(), profile = path.join(runtime, 'operations-browser-' + id);
    const report = { result: 'IN_PROGRESS', fixture_run: run, checks: [], writes: {}, blocked_external: 0 };
    fs.mkdirSync(profile);
    const browser = spawn('C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe', [
        '--headless=new', '--no-first-run', '--no-default-browser-check', '--no-proxy-server',
        '--disable-background-networking', '--disable-component-update', '--disable-sync', '--disable-default-apps', '--disable-extensions',
        '--disable-features=MediaRouter,OptimizationHints,OptimizationGuideModelDownloading,AutofillServerCommunication',
        '--host-resolver-rules=MAP * ~NOTFOUND, EXCLUDE localhost, EXCLUDE 127.0.0.1',
        '--remote-debugging-address=127.0.0.1', '--remote-debugging-port=0', '--user-data-dir=' + profile, 'about:blank'
    ], { windowsHide: true, stdio: 'ignore' });
    let ws, sequence = 0, interceptionError;
    const pending = new Map();
    function send(method, params = {}) {
        return new Promise((resolve, reject) => {
            const requestId = ++sequence;
            const timer = setTimeout(() => { pending.delete(requestId); reject(new Error('CDP timeout: ' + method)); }, 15000);
            pending.set(requestId, { resolve, reject, timer });
            ws.send(JSON.stringify({ id: requestId, method, params }));
        });
    }
    async function evaluate(expression) {
        const result = await send('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true });
        if (result.exceptionDetails) throw new Error('Browser evaluation context unavailable.');
        return result.result.value;
    }
    async function waitFor(expression, label) {
        const deadline = Date.now() + 30000;
        while (Date.now() < deadline) {
            if (interceptionError) throw new Error(interceptionError);
            try { if (await evaluate(expression)) return; } catch (error) {
                if (!error.message.startsWith('Browser evaluation')) throw error;
            }
            await delay(120);
        }
        throw new Error(label);
    }
    function check(condition, label) {
        if (!condition) throw new Error(label);
        report.checks.push(label);
    }
    try {
        let port;
        for (let attempt = 0; attempt < 100; attempt++) {
            const file = path.join(profile, 'DevToolsActivePort');
            try {
                port = Number(fs.readFileSync(file, 'utf8').split('\n')[0]);
                if (Number.isInteger(port) && port > 0) break;
            } catch (error) {
                if (!['ENOENT', 'EBUSY', 'EACCES'].includes(error.code)) throw error;
            }
            if (browser.exitCode !== null) throw new Error('Chrome exited before readiness.');
            await delay(150);
        }
        check(Number.isInteger(port) && port > 0, 'Chrome starts with isolated profile');
        const pages = await (await fetch('http://127.0.0.1:' + port + '/json/list')).json();
        const target = pages.find(p => p.type === 'page');
        check(/^ws:\/\/127\.0\.0\.1:/.test(target?.webSocketDebuggerUrl), 'CDP is loopback-only');
        ws = new WebSocket(target.webSocketDebuggerUrl);
        await new Promise((resolve, reject) => { ws.addEventListener('open', resolve, { once: true }); ws.addEventListener('error', () => reject(new Error('CDP unavailable.')), { once: true }); });
        ws.addEventListener('message', event => {
            const message = JSON.parse(event.data);
            if (message.id) {
                const entry = pending.get(message.id);
                if (!entry) return;
                pending.delete(message.id); clearTimeout(entry.timer);
                if (message.error) entry.reject(new Error('Browser evaluation context unavailable.'));
                else entry.resolve(message.result || {});
            } else if (message.method === 'Fetch.requestPaused') {
                (async () => {
                    const paused = message.params, url = new URL(paused.request.url);
                    if (url.protocol !== 'data:' && !['localhost', '127.0.0.1'].includes(url.hostname)) {
                        report.blocked_external++;
                        await send('Fetch.failRequest', { requestId: paused.requestId, errorReason: 'BlockedByClient' });
                        return;
                    }
                    if (paused.request.method === 'POST' && (/^\/Venue\/(Create|Update|Delete)$/.test(url.pathname) || /^\/SystemManage\/HallManage_(Insert|Update|UpdateMetadataLocal)$/.test(url.pathname) || /^\/Show\/(InsertShow|UpdateShow|ChangeStatus|DeleteShow)$/.test(url.pathname) || /^\/Schedule\/(SaveDataSchedule|SaveDataScheduleStep2|LockSeats|ChangeStatus|DeleteSchedule)$/.test(url.pathname) || /^\/User\/UserManager_(Insert|SaveUpdate|ChangeStatus|Delete|ResetPassword|BatchUpdateLimit)$/.test(url.pathname) || url.pathname === '/Ticket/RevokeTicketLocal')) {
                        report.writes[url.pathname] = (report.writes[url.pathname] || 0) + 1;
                    }
                    await send('Fetch.continueRequest', { requestId: paused.requestId });
                })().catch(() => { interceptionError = 'Local request interception failed.'; });
            }
        });
        await send('Page.enable');
        await send('Fetch.enable', { patterns: [{ urlPattern: '*', requestStage: 'Request' }] });
        await send('Page.navigate', { url: 'http://localhost:5610/Account/FormLogin' });
        await waitFor("!!document.querySelector('#Username') && !!window.jQuery && !!$('#loginForm').data('validator')", 'Login page unavailable');
        await evaluate(`(() => { document.querySelector('#Username').value=${JSON.stringify(adminUsername)}; document.querySelector('#Password').value=${JSON.stringify(credentials.admin_password)}; document.querySelector('#btnLogin').click(); })()`);
        await waitFor("location.pathname !== '/Account/FormLogin' && !!document.querySelector('#cmsMutationToken')", 'Login failed');
        check(true, 'Real login succeeds');
        if (moduleName === 'hall') {
            await require('./hall-operations-browser.cjs')({ send, evaluate, waitFor, check, report, run, hallId: Number(process.argv[4]), metadataOnly: process.argv[5] === 'metadata' });
        } else if (moduleName === 'show') {
            await require('./show-operations-browser.cjs')({ send, evaluate, waitFor, check, report, run, showId: Number(process.argv[4]) });
        } else if (moduleName === 'schedule') {
            await require('./schedule-operations-browser.cjs')({ send, evaluate, waitFor, check, report, run, scheduleId: Number(process.argv[4]), saleMode: process.argv[5] === 'sale' });
        } else if (moduleName === 'customer') {
            await require('./customer-operations-browser.cjs')({ send, evaluate, waitFor, check, report, run, customerId: Number(process.argv[4]), newPhone: process.argv[5] });
        } else if (moduleName === 'ticket') {
            await require('./ticket-operations-browser.cjs')({ send, evaluate, waitFor, check, report, run, orderId: Number(process.argv[4]), ticketId: Number(process.argv[5]) });
        } else if (moduleName === 'operations') {
            await require('./operations-journey-browser.cjs')({ send, evaluate, waitFor, check, report, run, ids: JSON.parse(process.argv[4]) });
        } else {
        await send('Page.navigate', { url: 'http://localhost:5610/Venue/VenueManager' });
        await waitFor("!!document.querySelector('#venueTable') && !!window.jQuery", 'Venue list unavailable');
        await evaluate(`(() => { $('#venueSearchInput').val(${JSON.stringify(run)}).trigger('input'); $('#venueAdd').click(); })()`);
        await waitFor("$('#addVenueModal').hasClass('show') && $('#addVenueModal').data('bs.modal')?._isTransitioning === false", 'Create modal transition did not finish');
        await evaluate(`(() => { $('#venueInputName').val(${JSON.stringify(run + '-browser')}); $('#venueInputAddress').val('Browser local address'); $('#venueInputStatus').val('ACTIVE'); $('#venueForm').trigger('submit'); $('#venueForm').trigger('submit'); })()`);
        await waitFor(`!$('#addVenueModal').hasClass('show') && $('#addVenueModal').data('bs.modal')?._isTransitioning === false && $('.modal-backdrop').length === 0 && !document.body.classList.contains('modal-open') && $('#venueTable').text().includes(${JSON.stringify(run + '-browser')})`, 'Browser create did not reload');
        check(report.writes['/Venue/Create'] === 1, 'Repeated Save sends one real create');
        await evaluate("void $(document).on('ajaxComplete',function(e,x,s){if(new URL(s.url,location.href).pathname==='/Venue/GetById'){const d=x.responseJSON;window.__opsDetail={http:x.status,code:d?.ResponseCode,codeType:typeof d?.ResponseCode,keys:Object.keys(d||{}),dataKeys:Object.keys(d?.Data||{}),venueExists:!!d?.Data?.Venue};}})");
        await evaluate("(()=>{window.__opsModal=[];$('#addVenueModal').on('show.bs.modal shown.bs.modal hide.bs.modal hidden.bs.modal',e=>window.__opsModal.push(e.type));window.addEventListener('error',e=>{window.__opsScriptError=e.message});})()");
        await evaluate(`(() => { const row=Array.from(document.querySelectorAll('#venueTable tbody tr')).find(r=>r.textContent.includes(${JSON.stringify(run + '-browser')})); row.querySelector('[data-edit]').click(); })()`);
        await waitFor(`$('#addVenueModal').hasClass('show') && $('#addVenueModal').data('bs.modal')?._isTransitioning === false && $('#venueInputName').val()===${JSON.stringify(run + '-browser')}`, 'Owned edit form unavailable');
        await evaluate(`(() => { $('#venueInputName').val(${JSON.stringify(run + '-browser-edited')}); $('#venueInputStatus').val('PAUSED'); $('#venueForm').trigger('submit'); })()`);
        await waitFor(`!$('#addVenueModal').hasClass('show') && $('#addVenueModal').data('bs.modal')?._isTransitioning === false && $('.modal-backdrop').length === 0 && !document.body.classList.contains('modal-open') && $('#venueTable').text().includes(${JSON.stringify(run + '-browser-edited')})`, 'Combined browser update failed');
        check(report.writes['/Venue/Update'] === 1, 'Real metadata/status update succeeds');
        await send('Page.navigate', { url: 'http://localhost:5610/Venue/VenueManager' });
        await waitFor("!!document.querySelector('#venueTable')", 'Reload failed');
        await evaluate(`void $('#venueSearchInput').val(${JSON.stringify(run)}).trigger('input')`);
        await waitFor(`Array.from(document.querySelectorAll('#venueTable tr')).some(r=>r.textContent.includes(${JSON.stringify(run + '-browser-edited')}) && r.dataset.status==='PAUSED')`, 'Reload lost saved metadata/status');
        check(true, 'Reload preserves name and paused status');
        await evaluate(`(() => { const row=Array.from(document.querySelectorAll('#venueTable tbody tr')).find(r=>r.textContent.includes(${JSON.stringify(run + '-browser-edited')})); row.querySelector('[data-delete]').click(); })()`);
        await waitFor("$('#deleteVenueModal').hasClass('show') && $('#deleteVenueModal').data('bs.modal')?._isTransitioning === false", 'Delete confirmation unavailable');
        await evaluate("void $('#venueDeleteConfirm').click()");
        await waitFor(`!$('#deleteVenueModal').hasClass('show') && !$('#venueTable').text().includes(${JSON.stringify(run + '-browser-edited')})`, 'Delete did not reload');
        check(report.writes['/Venue/Delete'] === 1, 'Paused venue with no halls is soft-deleted through real UI');
        }
        report.result = 'PASS';
    } catch (error) {
        report.result = 'FAIL'; report.failed_check = error.message;
        if (moduleName === 'hall') {
            try { report.hall_diagnostic = await evaluate("({saveState:document.querySelector('#hallSaveState')?.textContent,readError:document.querySelector('#hallReadError')?.textContent,draft:window.HallManage?.validateSeatDraft(),general:window.HallManage?.validateGeneralInfo(),saving:window.HallManage?.saving,dialog:window.HallManage?.activeSeatDialog})"); } catch {}
        }
        if (moduleName === 'schedule') {
            try { report.schedule_diagnostic = await evaluate("({path:location.pathname,form:!!document.querySelector('#scheduleForm1'),readOnly:window.scheduleReadOnly,configure:window.scheduleCanConfigure,seats:window.scheduleCanManageSeats,map:window.seatMapLoaded,price:window.priceWriteAvailable,busy:window.scheduleSaving,blocked:window.blockedSeats?.length,prices:Array.from(document.querySelectorAll('#price-setting-container .price-input')).map(e=>e.value),statuses:Array.from(document.querySelectorAll('#all-seats .seat-group')).map(e=>e.dataset.seatStatus),message:document.querySelector('.swal2-html-container')?.textContent,validation:Array.from(document.querySelectorAll('.field-validation-error,.error')).slice(0,5).map(e=>e.textContent)})"); } catch {}
        }
        try { report.form_diagnostic = await evaluate("JSON.stringify({error:document.querySelector('#venueFormError')?.textContent,message:document.querySelector('#venueMessage')?.textContent,modal:document.querySelector('#addVenueModal')?.className,invalid:document.querySelectorAll('#venueForm :invalid').length,detail:window.__opsDetail,formName:document.querySelector('#venueInputName')?.value,isShown:window.jQuery&&$('#addVenueModal').data('bs.modal')?._isShown,transition:window.jQuery&&$('#addVenueModal').data('bs.modal')?._isTransitioning,events:window.__opsModal,scriptError:window.__opsScriptError})"); } catch {}
    } finally {
        if (ws && ws.readyState === WebSocket.OPEN) {
            try { await send('Browser.close'); } catch {}
            ws.close();
        }
        for (let i = 0; browser.exitCode === null && i < 50; i++) await delay(100);
        if (browser.exitCode === null) browser.kill();
        if (path.dirname(path.resolve(profile)) !== path.resolve(runtime) || path.basename(profile) !== 'operations-browser-' + id) throw new Error('Cleanup path escaped workspace runtime');
        try { fs.rmSync(profile, { recursive: true, force: true, maxRetries: 15, retryDelay: 250 }); report.profile_cleaned = true; }
        catch (error) {
            // Native Force also removes Chrome's read-only Windows profile files.
            const cleanup = spawnSync('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command',
                "$ErrorActionPreference='Stop'; $opsProfile=[IO.Path]::GetFullPath($env:OPS_BROWSER_PROFILE); $opsRuntime=[IO.Path]::GetFullPath($env:OPS_BROWSER_RUNTIME); if ([IO.Path]::GetDirectoryName($opsProfile) -ne $opsRuntime -or [IO.Path]::GetFileName($opsProfile) -ne $env:OPS_BROWSER_NAME) { throw 'Unexpected browser cleanup path' }; Remove-Item -LiteralPath $opsProfile -Recurse -Force"
            ], { windowsHide: true, stdio: 'ignore', timeout: 20000, env: { ...process.env, OPS_BROWSER_PROFILE: profile, OPS_BROWSER_RUNTIME: runtime, OPS_BROWSER_NAME: 'operations-browser-' + id } });
            report.profile_cleaned = cleanup.status === 0 && !fs.existsSync(profile);
            if (!report.profile_cleaned) { report.result = 'FAIL'; report.cleanup_error = error.code; }
        }
        for (const entry of pending.values()) clearTimeout(entry.timer);
        const phase = ['sale', 'metadata'].includes(process.argv[5]) ? process.argv[5] + '-' : '';
        fs.writeFileSync(path.join(runtime, 'operations-' + moduleName + '-browser-' + phase + run + '.json'), JSON.stringify(report, null, 2) + '\n');
        process.stdout.write(JSON.stringify({ result: report.result, checks: report.checks.length, writes: report.writes, failed_check: report.failed_check, profile_cleaned: report.profile_cleaned, form_diagnostic: report.form_diagnostic, hall_diagnostic: report.hall_diagnostic, schedule_diagnostic: report.schedule_diagnostic }) + '\n');
    }
    if (report.result !== 'PASS') process.exitCode = 1;
}

main().catch(() => { process.stderr.write('Local operations browser failed; sensitive context omitted.\n'); process.exitCode = 1; });
