// Real banner writes only to the explicitly owned secondary CMS on port5520.
const fs = require('node:fs');
const path = require('node:path');
const { spawn } = require('node:child_process');
const { setTimeout: delay } = require('node:timers/promises');

async function main() {
    const run = process.argv[2];
    if (!/^[a-f0-9]{32}$/.test(run || '')) throw new Error('Owned acceptance run required.');
    const root = path.resolve(__dirname, '../..'), runtime = path.join(root, 'Local/.runtime');
    const state = JSON.parse(fs.readFileSync(path.join(runtime, 'banner-e2e-' + run + '-processes.json'), 'utf8'));
    if (state.Schema !== 'cms_banner_test_' + run || state.Status !== 'RUNNING') throw new Error('Owned runtime not ready.');
    const credentials = JSON.parse(fs.readFileSync(path.join(root, 'Local/Database/.runtime/credentials.json'), 'utf8'));
    const profile = path.join(runtime, 'banner-browser-' + run);
    if (fs.existsSync(profile)) throw new Error('Browser profile collision.');
    const report = { result: 'IN_PROGRESS', run, checks: [], real_writes: 0, blocked_external: 0 };
    const browser = spawn('C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe', [
        '--headless=new', '--no-first-run', '--no-default-browser-check', '--no-proxy-server',
        '--disable-background-networking', '--disable-component-update', '--disable-sync', '--disable-default-apps', '--disable-extensions',
        '--disable-features=MediaRouter,OptimizationHints,OptimizationGuideModelDownloading,AutofillServerCommunication',
        '--host-resolver-rules=MAP * ~NOTFOUND, EXCLUDE localhost, EXCLUDE 127.0.0.1',
        '--remote-debugging-address=127.0.0.1', '--remote-debugging-port=0', '--user-data-dir=' + profile, 'about:blank'
    ], { windowsHide: true, stdio: 'ignore' });
    let ws, counter = 0, interceptionError;
    const pending = new Map();
    const check = (condition, label) => { if (!condition) throw new Error(label); report.checks.push(label); };
    function send(method, params = {}) {
        return new Promise((resolve, reject) => {
            const id = ++counter, timer = setTimeout(() => { pending.delete(id); reject(new Error('Browser command timeout: ' + method)); }, 15000);
            pending.set(id, { resolve, reject, timer });
            ws.send(JSON.stringify({ id, method, params }));
        });
    }
    async function evaluate(expression) {
        const result = await send('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true });
        if (result.exceptionDetails) throw new Error('Browser evaluation failed; expression omitted.');
        return result.result.value;
    }
    async function waitFor(expression, label) {
        for (let attempt = 0; attempt < 160; attempt++) {
            if (interceptionError) throw new Error(interceptionError);
            try { if (await evaluate(expression)) return; } catch (error) { if (!error.message.startsWith('Browser evaluation')) throw error; }
            await delay(150);
        }
        throw new Error(label);
    }
    async function open() {
        await evaluate("$(document).off('ajaxComplete.bannerAcceptance').on('ajaxComplete.bannerAcceptance',(e,x,s)=>{if(s.url.includes('Banner_BatchSave'))window.__bannerAcceptanceResult={status:x.status,code:x.responseJSON?.ResponseCode,description:x.responseJSON?.Description?.slice(0,250)};}); void 0");
        await evaluate("Swal.close(); BannerManage.openCategoryModal('HOME'); void 0");
        await waitFor("!BannerManage.modalLoading && !BannerManage.modalLoadFailed && !document.querySelector('#addBannerModal').hidden", 'Owned banner snapshot unavailable.');
    }
    async function save() {
        const before = report.real_writes;
        await evaluate('BannerManage.saveBatch(); BannerManage.saveBatch(); void 0');
        await waitFor("!BannerManage.saving && document.querySelector('#addBannerModal').hidden", 'Real banner save did not confirm success.');
        check(report.real_writes === before + 1, 'Duplicate save sends one real request');
        await evaluate('Swal.close(); void 0');
    }
    try {
        let port;
        for (let attempt = 0; attempt < 100; attempt++) {
            const active = path.join(profile, 'DevToolsActivePort');
            if (fs.existsSync(active)) { port = Number(fs.readFileSync(active, 'utf8').split('\n')[0]); break; }
            if (browser.exitCode !== null) throw new Error('Chrome exited before readiness.');
            await delay(150);
        }
        check(Number.isInteger(port) && port > 0, 'Installed Chrome starts with a new owned profile');
        const pages = await (await fetch('http://127.0.0.1:' + port + '/json/list')).json();
        const page = pages.find(item => item.type === 'page');
        check(/^ws:\/\/127\.0\.0\.1:/.test(page.webSocketDebuggerUrl), 'DevTools uses loopback');
        ws = new WebSocket(page.webSocketDebuggerUrl);
        await new Promise((resolve, reject) => { ws.addEventListener('open', resolve, { once: true }); ws.addEventListener('error', reject, { once: true }); });
        ws.addEventListener('message', event => {
            const message = JSON.parse(event.data);
            if (message.id) {
                const task = pending.get(message.id); if (!task) return;
                clearTimeout(task.timer); pending.delete(message.id);
                if (message.error) task.reject(new Error('Browser protocol command failed.')); else task.resolve(message.result || {});
            } else if (message.method === 'Fetch.requestPaused') {
                (async () => {
                    const item = message.params, url = new URL(item.request.url);
                    const local = ['localhost', '127.0.0.1', '[::1]'].includes(url.hostname);
                    if (!local) {
                        report.blocked_external++; await send('Fetch.failRequest', { requestId: item.requestId, errorReason: 'BlockedByClient' }); return;
                    }
                    if (item.request.method !== 'GET') {
                        const allowed = url.port === '5520' && ['/Account/Login', '/SystemManage/Banner_BatchSave'].includes(url.pathname);
                        if (!allowed) { await send('Fetch.failRequest', { requestId: item.requestId, errorReason: 'BlockedByClient' }); return; }
                        if (url.pathname.endsWith('Banner_BatchSave')) {
                            const fields = new URLSearchParams(item.request.postData || '');
                            if (fields.get('CategoryCode') !== 'HOME') throw new Error('Unexpected banner category.');
                            report.real_writes++;
                        }
                    }
                    await send('Fetch.continueRequest', { requestId: item.requestId });
                })().catch(() => { interceptionError = 'Acceptance browser request guard failed.'; });
            }
        });
        await send('Page.enable');
        await send('Fetch.enable', { patterns: [{ urlPattern: '*', requestStage: 'Request' }] });
        await send('Page.navigate', { url: 'http://localhost:5520/Account/FormLogin' });
        await waitFor("!!document.querySelector('#Username') && !!window.jQuery && !!$('#loginForm').data('validator')", 'Secondary CMS login unavailable.');
        await evaluate(`$('#Username').val(${JSON.stringify(credentials.admin_username)}); $('#Password').val(${JSON.stringify(credentials.admin_password)}); $('#btnLogin').click(); void 0`);
        await waitFor("location.pathname !== '/Account/FormLogin' && !!document.querySelector('#cmsMutationToken')", 'Secondary CMS login failed.');
        check(true, 'Real browser login uses the secondary CMS');
        await send('Page.navigate', { url: 'http://localhost:5520/SystemManage/BannerManage' });
        await waitFor('!!window.BannerManage && !BannerManage.tableLoading', 'Banner manager unavailable.');
        await open();
        check(await evaluate("JSON.stringify($('#bDraggableList .banner-drag-card').map((i,e)=>$(e).data('banner-id')).get()) === '[1,3]'"), 'Snapshot reads exact owned fixture IDs through the real API');
        const firstRevision = await evaluate('BannerManage.expectedRevision');
        await evaluate(`document.querySelector('.banner-drag-card [data-card-action=down]').click(); $('#bEditName').val(${JSON.stringify(run + '-edited-a')}).trigger('input'); void 0`);
        await save(); await open();
        check(await evaluate("JSON.stringify($('#bDraggableList .banner-drag-card').map((i,e)=>$(e).data('banner-id')).get()) === '[3,1]'"), 'Real reorder survives API/DB reload');
        check(await evaluate(`$('.banner-drag-card').filter((i,e)=>$(e).data('banner-id')===1).find('.banner-card-name').val() === ${JSON.stringify(run + '-edited-a')}`), 'Edited text survives real save and reload');
        await evaluate(`$('#bDraggableList').append(BannerManage.createCard({BannerID:0,BannerName:${JSON.stringify(run + '-new')},ImageUrl:${JSON.stringify(state.ImageUrl)}})); BannerManage.updateCardIndices(); BannerManage.dirty=true; void 0`);
        await save(); await open();
        report.new_banner_id = await evaluate("Number($('.banner-drag-card').last().data('banner-id'))");
        check(report.new_banner_id > 10 && await evaluate("document.querySelectorAll('.banner-drag-card').length === 3"), 'New card receives a real server ID and reloads');
        await evaluate("document.querySelector('.banner-drag-card [data-card-action=remove]').click(); void 0");
        await save(); await open();
        check(await evaluate("document.querySelectorAll('.banner-drag-card').length === 2 && !$('.banner-drag-card').filter((i,e)=>$(e).data('banner-id')===3).length"), 'Removing a persisted card survives real save and reload');
        await evaluate(`BannerManage.expectedRevision=${JSON.stringify(firstRevision)}; $('#bEditName').val('Uncommitted stale draft').trigger('input'); BannerManage.saveBatch(); void 0`);
        await waitFor('!BannerManage.saving && BannerManage.modalLoadFailed', 'Stale revision was not rejected by the server.');
        check(await evaluate("BannerManage.dirty && !document.querySelector('#addBannerModal').hidden"), 'Stale response retains the unsaved editor draft');
        check(await evaluate(`(async()=>{const r=await $.getJSON('/SystemManage/BannerManage_Snapshot?categoryCode=HOME'); return r.ResponseCode===1 && r.Data.Banners.find(b=>b.BannerID===1).BannerName===${JSON.stringify(run + '-edited-a')};})()`), 'Rejected stale request leaves stored text unchanged');
        await evaluate('BannerManage.dirty=false; Swal.close(); void 0');
        await send('Page.navigate', { url: 'http://localhost:5520/SystemManage/BannerManage' });
        await waitFor('!!window.BannerManage && !BannerManage.tableLoading', 'Banner manager reload unavailable.');
        await open();
        await evaluate("Array.from(document.querySelectorAll('.banner-drag-card [data-card-action=remove]')).forEach(e=>e.click()); void 0");
        await save(); await open();
        check(await evaluate("document.querySelectorAll('.banner-drag-card').length === 0"), 'Empty image list remains empty after real save and reload');
        check(report.real_writes === 5, 'Five guarded requests reach the real CMS; no fake write responses');
        report.result = 'PASS';
    } catch (error) {
        report.result = 'FAIL'; report.failed_check = error.message;
        try { report.last_write_result = await evaluate('window.__bannerAcceptanceResult || null'); } catch {}
    } finally {
        if (ws && ws.readyState === WebSocket.OPEN) { try { await send('Browser.close'); } catch {} ws.close(); }
        for (let attempt = 0; browser.exitCode === null && attempt < 50; attempt++) await delay(100);
        if (browser.exitCode === null) browser.kill();
        if (path.dirname(path.resolve(profile)) !== runtime || path.basename(profile) !== 'banner-browser-' + run) throw new Error('Unsafe profile cleanup path.');
        fs.rmSync(profile, { recursive: true, force: true, maxRetries: 10, retryDelay: 100 });
        report.profile_cleaned = !fs.existsSync(profile);
        fs.writeFileSync(path.join(runtime, 'banner-browser-' + run + '.json'), JSON.stringify(report, null, 2) + '\n');
        process.stdout.write(JSON.stringify({ result: report.result, checks: report.checks.length, real_writes: report.real_writes, profile_cleaned: report.profile_cleaned, failed_check: report.failed_check }) + '\n');
    }
    return report.result === 'PASS' ? 0 : 1;
}
main().then(code => { process.exitCode = code; }).catch(() => { process.stderr.write('Isolated banner browser failed; secrets omitted.\n'); process.exitCode = 1; });
