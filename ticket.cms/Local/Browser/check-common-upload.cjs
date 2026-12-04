// Offline DOM checks in installed Chrome. Real jQuery/module scripts; upload callbacks are stubbed.
// No CMS/API/storage calls or credentials; every browser request is blocked before transport.
const fs = require('node:fs');
const path = require('node:path');
const { spawn } = require('node:child_process');
const { randomUUID } = require('node:crypto');
const { setTimeout: delay } = require('node:timers/promises');

async function main() {
    const root = path.resolve(__dirname, '../..');
    const runtime = path.join(root, 'Local/.runtime');
    const id = randomUUID();
    const profile = path.join(runtime, 'common-browser-' + id);
    const report = { result: 'IN_PROGRESS', scope: 'Offline browser DOM; upload callbacks stubbed; no HTTP integration', checks: [], blocked_requests: 0 };
    const browser = spawn('C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe', [
        '--headless=new', '--no-first-run', '--no-default-browser-check', '--no-proxy-server',
        '--disable-background-networking', '--disable-component-update', '--disable-sync', '--disable-default-apps', '--disable-extensions',
        '--disable-features=MediaRouter,OptimizationHints,OptimizationGuideModelDownloading,AutofillServerCommunication',
        '--host-resolver-rules=MAP * ~NOTFOUND', '--remote-debugging-address=127.0.0.1', '--remote-debugging-port=0',
        '--user-data-dir=' + profile, 'about:blank'
    ], { windowsHide: true, stdio: 'ignore' });
    let ws, sequence = 0;
    const pending = new Map();
    function send(method, params = {}) {
        return new Promise((resolve, reject) => {
            const requestId = ++sequence;
            const timer = setTimeout(() => { pending.delete(requestId); reject(new Error('Browser command timed out: ' + method)); }, 15000);
            pending.set(requestId, { resolve, reject, timer });
            ws.send(JSON.stringify({ id: requestId, method, params }));
        });
    }
    async function evaluate(expression) {
        const response = await send('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true });
        if (response.exceptionDetails) throw new Error('Offline browser evaluation failed; expression omitted.');
        return response.result.value;
    }
    function check(condition, label) {
        if (!condition) throw new Error(label);
        report.checks.push(label);
    }
    try {
        let port;
        for (let attempt = 0; attempt < 100; attempt++) {
            if (browser.exitCode !== null) throw new Error('Isolated browser exited before readiness.');
            const portFile = path.join(profile, 'DevToolsActivePort');
            if (fs.existsSync(portFile)) { port = Number(fs.readFileSync(portFile, 'utf8').split('\n')[0]); break; }
            await delay(150);
        }
        check(Number.isInteger(port) && port > 0, 'Installed Chrome starts with an isolated profile');
        const pages = await (await fetch('http://127.0.0.1:' + port + '/json/list')).json();
        const page = pages.find(value => value.type === 'page');
        check(page && /^ws:\/\/127\.0\.0\.1:/.test(page.webSocketDebuggerUrl), 'DevTools connection stays on loopback');
        ws = new WebSocket(page.webSocketDebuggerUrl);
        await new Promise((resolve, reject) => {
            ws.addEventListener('open', resolve, { once: true });
            ws.addEventListener('error', () => reject(new Error('Local DevTools connection failed.')), { once: true });
        });
        ws.addEventListener('message', event => {
            const message = JSON.parse(event.data);
            if (message.id) {
                const request = pending.get(message.id);
                if (!request) return;
                clearTimeout(request.timer); pending.delete(message.id);
                if (message.error) request.reject(new Error('Browser protocol command failed.'));
                else request.resolve(message.result || {});
            } else if (message.method === 'Fetch.requestPaused') {
                report.blocked_requests++;
                send('Fetch.failRequest', { requestId: message.params.requestId, errorReason: 'BlockedByClient' }).catch(() => {});
            }
        });
        await send('Fetch.enable', { patterns: [{ urlPattern: '*', requestStage: 'Request' }] });
        const jquery = fs.readFileSync(path.join(root, 'CMS/wwwroot/lib/admin-lte/plugins/jquery/jquery.min.js'), 'utf8');
        await evaluate(jquery + '\ntrue');
        await evaluate(`window.UrlRoot='/'; window.Utils={}; window.notices=[]; window.deletes=[]; window.requests=[];
            window.Swal={fire: value => { notices.push(value); return Promise.resolve({}); }};
            window.AjaxHelper={post: (url,data) => deletes.push({url,data})};
            $.ajax=options => { requests.push(options); }; true;`);
        for (const name of ['staff-sponsor-manage.js', 'capability-manage.js']) {
            await evaluate(fs.readFileSync(path.join(root, 'CMS/wwwroot/js/system-manage', name), 'utf8') + '\ntrue');
        }
        for (const folder of ['Staff', 'Sponsor', 'SitePartner', 'Capability']) {
            const capability = folder === 'Capability';
            const manager = capability ? 'CapabilityManage' : 'StaffSponsorManage';
            const css = capability ? 'capability' : 'staff-sponsor';
            await evaluate(`window.currentManager=${manager}; window.currentFolder=${JSON.stringify(folder)};
                window.resetFixture=() => {
                    document.body.innerHTML='<div class="modal show"><form><input id="upload" type="file"><button type="button" class="${css}-upload-btn">Upload</button><span class="${css}-file-name"></span><input id="hidden" value="stored.png"><input id="hfImageRootUrl" value="http://localhost:9100/ticket-local/Ticket"><img id="preview"><div id="empty"></div><div id="container"></div><div class="modal-footer"><button type="button" id="save" class="btn-primary">Save</button><button type="button" id="held" class="btn-primary" disabled>Locked</button></div></form></div>';
                    currentManager.pendingUploads={}; requests=[]; notices=[]; deletes=[];
                };
                window.choose=name => { const input=document.querySelector('#upload'); const files=new DataTransfer(); files.items.add(new File(['fixture'], name, {type:'image/png'})); input.files=files.files; currentManager.uploadImage(input,currentFolder,'#hidden','#preview','#container','#empty'); };
                resetFixture(); choose('one.png'); true;`);
            check(await evaluate(`requests.length===1 && document.querySelector('#save').disabled && document.querySelector('.${css}-upload-btn').disabled && document.querySelector('#held').disabled`), folder + ': upload disables Save and upload while preserving pre-disabled controls');
            await evaluate(`requests[0].success({ResponseCode:1,Status:true,Extend:{}}); requests[0].complete(); true;`);
            check(await evaluate(`$('#hidden').val()==='stored.png' && notices.at(-1).icon==='error' && !$('#save').prop('disabled') && $('#held').prop('disabled') && $('.${css}-upload-btn').html()==='Upload'`), folder + ': malformed result keeps image and restores only owned controls');
            await evaluate(`resetFixture(); choose('one.png'); requests[0].error({status:0}); requests[0].complete(); true;`);
            check(await evaluate(`$('#hidden').val()==='stored.png' && notices.at(-1).icon==='error' && !$('#save').prop('disabled') && deletes.length===0`), folder + ': transport loss keeps the draft without deleting or retrying');
            await evaluate(`choose('retry.png'); requests[1].success({ResponseCode:1,Status:true,Extend:'http://localhost:9100/ticket-local/Ticket/${folder}/retry.png'}); requests[1].complete(); true;`);
            check(await evaluate(`$('#hidden').val().endsWith('/retry.png') && !$('#save').prop('disabled') && $('#held').prop('disabled') && $('.${css}-upload-btn').html()==='Upload'`), folder + ': manual retry after failure succeeds and restores the original button');
            await evaluate(`resetFixture(); choose('one.png'); choose('two.png'); requests[0].complete(); true;`);
            check(await evaluate(`$('#save').prop('disabled') && $('.${css}-upload-btn').prop('disabled')`), folder + ': an earlier completion cannot unlock the latest upload');
            await evaluate(`requests[1].success({ResponseCode:1,Status:true,Extend:'http://localhost:9100/ticket-local/Ticket/${folder}/two.png'}); requests[1].complete(); requests[0].success({ResponseCode:1,Status:true,Extend:'http://localhost:9100/ticket-local/Ticket/${folder}/one.png'}); true;`);
            check(await evaluate(`$('#hidden').val().endsWith('/two.png') && currentManager.pendingUploads['#hidden'].endsWith('/two.png') && !$('#save').prop('disabled') && deletes.length===1 && deletes[0].data.fullPath.endsWith('/one.png')`), folder + ': reversed responses retain the latest image and cleanup only the stale identity');
            await evaluate(`resetFixture(); choose('old.png'); window.oldRequest=requests[0]; resetFixture(); $('#hidden').val('another-record.png'); oldRequest.error({status:500}); oldRequest.complete(); true;`);
            check(await evaluate(`$('#hidden').val()==='another-record.png' && notices.length===0 && !$('#save').prop('disabled') && $('#held').prop('disabled')`), folder + ': old form failure cannot notify or unlock the newly opened form');
        }
        report.result = 'PASS';
    } catch (error) {
        report.result = 'FAIL'; report.failed_check = error.message;
    } finally {
        if (ws && ws.readyState === WebSocket.OPEN) {
            try { await send('Browser.close'); } catch {}
            ws.close();
        }
        for (let attempt = 0; browser.exitCode === null && attempt < 50; attempt++) await delay(100);
        if (browser.exitCode === null) browser.kill();
        if (path.dirname(path.resolve(profile)) !== path.resolve(runtime) || path.basename(profile) !== 'common-browser-' + id) {
            throw new Error('Refusing profile cleanup outside the owned UUID directory.');
        }
        try { fs.rmSync(profile, { recursive: true, force: true, maxRetries: 5, retryDelay: 200 }); report.profile_cleaned = true; }
        catch { report.profile_cleaned = false; report.result = 'FAIL'; }
        report.completed_at = new Date().toISOString();
        fs.writeFileSync(path.join(runtime, 'common-browser-' + id + '.json'), JSON.stringify(report, null, 2) + '\n');
        console.log(JSON.stringify({ result: report.result, failed_check: report.failed_check, checks: report.checks.length, profile_cleaned: report.profile_cleaned, blocked_requests: report.blocked_requests }));
    }
    return report.result === 'PASS' ? 0 : 1;
}

main().then(code => { process.exitCode = code; }).catch(() => {
    console.log(JSON.stringify({ result: 'FAIL', failed_check: 'Offline browser preflight failed.' })); process.exitCode = 1;
});
