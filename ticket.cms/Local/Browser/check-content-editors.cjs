// Installed Chrome against real local pages. All About/banner writes are intercepted before transport.
const fs = require('node:fs');
const path = require('node:path');
const { spawn } = require('node:child_process');
const { randomUUID } = require('node:crypto');
const { setTimeout: delay } = require('node:timers/promises');

async function main() {
    const root = path.resolve(__dirname, '../..'), runtime = path.join(root, 'Local/.runtime');
    const id = randomUUID(), profile = path.join(runtime, 'content-browser-' + id);
    const showId = Number(process.argv[2] || 0), showCode = process.argv[3] || '';
    if (showId && (!Number.isSafeInteger(showId) || showId <= 0 || !/^gal[0-9a-f]{32}a$/.test(showCode))) throw new Error('Owned gallery fixture required.');
    const credentials = JSON.parse(fs.readFileSync(path.join(root, 'Local/Database/.runtime/credentials.json'), 'utf8'));
    if (credentials.host !== '127.0.0.1' || credentials.port !== 33407) throw new Error('Local credentials required.');
    const report = { result: 'IN_PROGRESS', scope: 'Real local CMS pages; About/banner writes and banner snapshot intercepted; no business writes', checks: [], blocked_external: 0, intercepted_writes: 0 };
    const browser = spawn('C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe', [
        '--headless=new', '--no-first-run', '--no-default-browser-check', '--no-proxy-server',
        '--disable-background-networking', '--disable-component-update', '--disable-sync', '--disable-default-apps', '--disable-extensions',
        '--disable-features=MediaRouter,OptimizationHints,OptimizationGuideModelDownloading,AutofillServerCommunication',
        '--host-resolver-rules=MAP * ~NOTFOUND, EXCLUDE localhost, EXCLUDE 127.0.0.1',
        '--remote-debugging-address=127.0.0.1', '--remote-debugging-port=0', '--user-data-dir=' + profile, 'about:blank'
    ], { windowsHide: true, stdio: 'ignore' });
    let ws, counter = 0, mode = 'error', held, lastBatch, interceptionError, galleryWrites = 0;
    const pending = new Map();
    const check = (condition, label) => { if (!condition) throw new Error(label); report.checks.push(label); };
    function send(method, params = {}) {
        return new Promise((resolve, reject) => {
            const requestId = ++counter;
            const timer = setTimeout(() => { pending.delete(requestId); reject(new Error('Browser command timeout: ' + method)); }, 15000);
            pending.set(requestId, { resolve, reject, timer });
            ws.send(JSON.stringify({ id: requestId, method, params }));
        });
    }
    async function evaluate(expression) {
        const result = await send('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true });
        if (result.exceptionDetails) throw new Error('Browser evaluation failed; expression omitted.');
        return result.result.value;
    }
    async function waitFor(expression, label) {
        for (let attempt = 0; attempt < 150; attempt++) {
            if (interceptionError) throw new Error(interceptionError);
            try { if (await evaluate(expression)) return; } catch (error) { if (!error.message.startsWith('Browser evaluation')) throw error; }
            await delay(150);
        }
        throw new Error(label);
    }
    function fulfill(requestId, status, object) {
        return send('Fetch.fulfillRequest', { requestId, responseCode: status, responseHeaders: [{ name: 'Content-Type', value: 'application/json' }], body: Buffer.from(JSON.stringify(object)).toString('base64') });
    }
    try {
        let port;
        for (let attempt = 0; attempt < 100; attempt++) {
            const activePort = path.join(profile, 'DevToolsActivePort');
            if (fs.existsSync(activePort)) { port = Number(fs.readFileSync(activePort, 'utf8').split('\n')[0]); break; }
            if (browser.exitCode !== null) throw new Error('Chrome exited before readiness.');
            await delay(150);
        }
        check(Number.isInteger(port) && port > 0, 'Installed Chrome starts with isolated profile');
        const pages = await (await fetch('http://127.0.0.1:' + port + '/json/list')).json();
        const page = pages.find(value => value.type === 'page');
        check(/^ws:\/\/127\.0\.0\.1:/.test(page.webSocketDebuggerUrl), 'DevTools is loopback only');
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
                    const request = message.params, url = new URL(request.request.url);
                    if (!['localhost', '127.0.0.1', '[::1]'].includes(url.hostname)) {
                        report.blocked_external++; await send('Fetch.failRequest', { requestId: request.requestId, errorReason: 'BlockedByClient' }); return;
                    }
                    if (url.pathname === '/SystemManage/BannerManage_Snapshot') {
                        const image = 'http://localhost:9100/ticket-local/Ticket/Banner/local-placeholder.png';
                        await fulfill(request.requestId, 200, { ResponseCode: 1, Data: { Revision: 'F'.repeat(64), CategoryStatus: 'ACTIVE', TotalRecords: 2,
                            Banners: [1, 2].map(value => ({ BannerID: 910000 + value, Position: value, BannerName: 'fixture-' + value, BannerType: 'IMAGE', ImageUrl: image, Status: 'ACTIVE' })) } }); return;
                    }
                    if (request.request.method !== 'GET' && (url.pathname.startsWith('/ContentMedia/') || url.pathname.startsWith('/SystemManage/BannerCategory_'))) {
                        report.intercepted_writes++; await fulfill(request.requestId, 200, { ResponseCode: -99, Description: 'Browser fixture write blocked.' }); return;
                    }
                    if (url.pathname === '/Show/UpdateShow') {
                        const body = request.request.postData || '';
                        const postedId = /name="ShowID"\r\n\r\n(\d+)\r\n/.exec(body);
                        const postedCode = /name="ShowCode"\r\n\r\n([^\r\n]+)\r\n/.exec(body);
                        if (!showId || Number(postedId?.[1]) !== showId || postedCode?.[1] !== showCode) {
                            await fulfill(request.requestId, 403, { ResponseCode: -99 }); return;
                        }
                        galleryWrites++;
                        if (mode === 'galleryhold') { held = request.requestId; return; }
                        await fulfill(request.requestId, 500, { ResponseCode: -99 }); return;
                    }
                    if (url.pathname === '/About/Update' || url.pathname === '/SystemManage/Banner_BatchSave') {
                        report.intercepted_writes++;
                        if (url.pathname.endsWith('Banner_BatchSave')) lastBatch = new URLSearchParams(request.request.postData || '');
                        if (mode === 'hold') { held = request.requestId; return; }
                        if (mode === 'transport') { await send('Fetch.failRequest', { requestId: request.requestId, errorReason: 'ConnectionReset' }); return; }
                        await fulfill(request.requestId, 200, { ResponseCode: mode === 'success' ? 1 : -99, Description: 'Owned browser business error.' }); return;
                    }
                    await send('Fetch.continueRequest', { requestId: request.requestId });
                })().catch(() => { interceptionError = 'Browser interception failed.'; });
            }
        });
        await send('Page.enable');
        await send('Fetch.enable', { patterns: [{ urlPattern: '*', requestStage: 'Request' }] });
        await send('Page.navigate', { url: 'http://localhost:5610/Account/FormLogin' });
        await waitFor("!!document.querySelector('#Username') && !!window.jQuery && !!$('#loginForm').data('validator')", 'Login form unavailable.');
        await evaluate(`(() => { $('#Username').val(${JSON.stringify(credentials.admin_username)}); $('#Password').val(${JSON.stringify(credentials.admin_password)}); $('#btnLogin').click(); })()`);
        await waitFor("location.pathname !== '/Account/FormLogin' && !!document.querySelector('#cmsMutationToken')", 'Browser local login failed.');
        check(true, 'Real browser login succeeds');
        await send('Page.navigate', { url: 'http://localhost:5610/About/AboutManage' });
        await waitFor("!!document.querySelector('#about-content') && !!$('#about-content').data('summernote')", 'About editor unavailable.');
        check(await evaluate("!!document.querySelector('.note-editable') && !!document.querySelector('#about-save')"), 'About uses real Summernote and save button');
        await evaluate("$('#about-content').summernote('code','<p>Owned browser draft</p>'); void 0");
        for (const failure of ['error', 'transport']) {
            mode = failure; await evaluate("$('#about-form').trigger('submit'); void 0");
            await waitFor("!document.querySelector('#about-save').disabled && document.querySelector('#about-notice').classList.contains('text-danger')", 'About failure did not release controls.');
            check(await evaluate("$('#about-content').summernote('code').includes('Owned browser draft')"), 'About ' + failure + ' preserves draft');
        }
        mode = 'hold'; held = null; const beforeAbout = report.intercepted_writes;
        await evaluate("$('#about-form').trigger('submit'); $('#about-form').trigger('submit'); void 0");
        for (let attempt = 0; !held && attempt < 50; attempt++) await delay(100);
        check(!!held && report.intercepted_writes === beforeAbout + 1, 'About duplicate save sends one request');
        check(await evaluate("document.querySelector('#about-save').disabled && document.querySelector('.note-editable').getAttribute('contenteditable') === 'false'"), 'About locks editor during save');
        await fulfill(held, 200, { ResponseCode: 1 }); held = null;
        await waitFor("!document.querySelector('#about-save').disabled && document.querySelector('#about-notice').classList.contains('text-success')", 'About success UI failed.');
        check(true, 'About success unlocks editor without losing content');
        await send('Page.navigate', { url: 'http://localhost:5610/SystemManage/BannerManage' });
        await waitFor("!!window.BannerManage && !BannerManage.tableLoading", 'Banner page unavailable.');
        await evaluate("BannerManage.openCategoryModal('HOME')");
        await waitFor("!BannerManage.modalLoading && !BannerManage.modalLoadFailed && document.querySelectorAll('.banner-drag-card').length === 2", 'Banner snapshot unavailable.');
        check(true, 'Real banner UI renders two intercepted fixture cards');
        await evaluate("document.querySelector('.banner-drag-card [data-card-action=down]').click(); $('#bEditName').val('Owned edited banner').trigger('input'); void 0");
        mode = 'error'; await evaluate('BannerManage.saveBatch()');
        await waitFor('!BannerManage.saving', 'Banner error did not release controls.');
        check(await evaluate("BannerManage.dirty && document.querySelectorAll('.banner-drag-card').length === 2"), 'Banner business error preserves draft cards');
        check(lastBatch && lastBatch.get('Banners[0].BannerID') === '910002' && lastBatch.get('ExpectedRevision') === 'F'.repeat(64), 'Banner posts reordered IDs with expected revision');
        mode = 'hold'; held = null; const beforeBanner = report.intercepted_writes;
        await evaluate('BannerManage.saveBatch(); BannerManage.saveBatch()');
        for (let attempt = 0; !held && attempt < 50; attempt++) await delay(100);
        check(!!held && report.intercepted_writes === beforeBanner + 1, 'Banner duplicate save sends one request');
        await fulfill(held, 200, { ResponseCode: 1 }); held = null;
        await waitFor("document.querySelector('#addBannerModal').hidden && !BannerManage.saving", 'Banner success did not close modal.');
        check(true, 'Banner success closes modal and reloads list');
        if (showId) {
            await send('Page.navigate', { url: 'http://localhost:5610/Show/ShowManager' });
            await waitFor("typeof editShow === 'function' && !!window.jQuery", 'Show manager unavailable.');
            await evaluate('editShow(' + showId + ',false)');
            await waitFor("!!document.querySelector('#showForm')?.showMedia && !showEditorRequest", 'Fixture gallery form unavailable.');
            check(await evaluate("document.querySelector('#showForm #ShowCode').value === " + JSON.stringify(showCode) + " && document.querySelectorAll('#preview [data-media-kind=persisted]').length === 2"), 'Browser gallery identity and two stored images match owned fixture');
            await evaluate("document.querySelector('#preview .icon-del-image').click()");
            check(await evaluate("document.querySelectorAll('#preview [data-media-kind=persisted]').length === 1 && document.querySelector('#GalleryChanged').value === 'true'"), 'Gallery removal updates draft and explicit change flag');
            mode = 'galleryerror'; await evaluate('handleSave()');
            await waitFor("document.querySelector('#showForm').dataset.saving === 'false' && Swal.isVisible()", 'Gallery error did not release form.');
            check(await evaluate("document.querySelectorAll('#preview [data-media-kind=persisted]').length === 1"), 'Gallery failed save preserves draft selection');
            await evaluate('Swal.close()');
            mode = 'galleryhold'; held = null; const beforeGallery = galleryWrites;
            await evaluate('handleSave(); handleSave()');
            for (let attempt = 0; !held && attempt < 50; attempt++) await delay(100);
            check(!!held && galleryWrites === beforeGallery + 1, 'Gallery duplicate save sends one request for exact owned show');
            await evaluate("document.querySelector('#preview .icon-del-image').click()");
            check(await evaluate("document.querySelectorAll('#preview [data-media-kind=persisted]').length === 1"), 'Gallery cannot change while save is pending');
            await send('Fetch.continueRequest', { requestId: held }); held = null;
            await waitFor("!$('#showModal').hasClass('show') && !showModalClosing", 'Real gallery save did not close editor.');
            await evaluate('Swal.close(); editShow(' + showId + ',false)');
            await waitFor("!!document.querySelector('#showForm')?.showMedia && !showEditorRequest && $('#showModal').hasClass('show')", 'Gallery reload failed.');
            check(await evaluate("document.querySelectorAll('#preview [data-media-kind=persisted]').length === 1 && document.querySelector('#GalleryChanged').value === 'false'"), 'Real CMS/API/DB gallery save survives browser reload');
            report.real_gallery_fixture_save = true;
        }
        report.result = 'PASS';
    } catch (error) {
        report.result = 'FAIL'; report.failed_check = error.message;
    } finally {
        if (ws && ws.readyState === WebSocket.OPEN) { try { await send('Browser.close'); } catch {} ws.close(); }
        for (let attempt = 0; browser.exitCode === null && attempt < 50; attempt++) await delay(100);
        if (browser.exitCode === null) browser.kill();
        if (path.dirname(path.resolve(profile)) !== runtime || path.basename(profile) !== 'content-browser-' + id) throw new Error('Unsafe profile cleanup path.');
        fs.rmSync(profile, { recursive: true, force: true, maxRetries: 10, retryDelay: 100 });
        report.profile_cleaned = !fs.existsSync(profile);
        fs.writeFileSync(path.join(runtime, 'content-browser-' + id + '.json'), JSON.stringify(report, null, 2) + '\n');
        process.stdout.write(JSON.stringify({ result: report.result, checks: report.checks.length, intercepted_writes: report.intercepted_writes, profile_cleaned: report.profile_cleaned, failed_check: report.failed_check }) + '\n');
    }
    return report.result === 'PASS' ? 0 : 1;
}
main().then(code => { process.exitCode = code; }).catch(() => { process.stderr.write('Browser harness failed; no credentials emitted.\n'); process.exitCode = 1; });
