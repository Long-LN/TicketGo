// Real installed Chrome, isolated profile and loopback-only request interception. No packages/downloads.
const fs = require('node:fs');
const path = require('node:path');
const { spawn } = require('node:child_process');
const { randomUUID } = require('node:crypto');
const { setTimeout: delay } = require('node:timers/promises');

async function main() {
    const root = path.resolve(__dirname, '../..');
    const runtime = path.join(root, 'Local/.runtime');
    const fixtureId = Number(process.argv[2]), fixtureRun = process.argv[3];
    if (!Number.isSafeInteger(fixtureId) || fixtureId <= 0 || !/^partner-[0-9a-f]{32}$/.test(fixtureRun || '')) {
        throw new Error('Exact run-owned partner identity is required.');
    }
    const credentials = JSON.parse(fs.readFileSync(path.join(root, 'Local/Database/.runtime/credentials.json'), 'utf8'));
    if (credentials.host !== '127.0.0.1' || credentials.port !== 33407) {
        throw new Error('Verified local credentials required.');
    }
    const chrome = 'C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe';
    const id = randomUUID();
    const profile = path.join(runtime, 'partner-browser-' + id);
    const reportPath = path.join(runtime, 'partner-browser-' + id + '.json');
    const report = { result: 'IN_PROGRESS', fixture_run: fixtureRun, checks: [], blocked_external_requests: 0 };
    fs.mkdirSync(profile);
    const browser = spawn(chrome, [
        '--headless=new', '--no-first-run', '--no-default-browser-check', '--no-proxy-server',
        '--disable-background-networking', '--disable-component-update', '--disable-sync', '--disable-default-apps', '--disable-extensions',
        '--disable-features=MediaRouter,OptimizationHints,OptimizationGuideModelDownloading,AutofillServerCommunication',
        '--host-resolver-rules=MAP * ~NOTFOUND, EXCLUDE localhost, EXCLUDE 127.0.0.1',
        '--remote-debugging-address=127.0.0.1', '--remote-debugging-port=0', '--user-data-dir=' + profile, 'about:blank'
    ], { windowsHide: true, stdio: 'ignore' });
    report.browser_pid = browser.pid;
    let ws, sequence = 0, mode = '', updates = 0, held = [], interceptionError;
    const pending = new Map();
    const requireCheck = (condition, label) => {
        if (!condition) throw new Error(label);
        report.checks.push(label);
    };
    function send(method, params = {}) {
        return new Promise((resolve, reject) => {
            const requestId = ++sequence;
            const timer = setTimeout(() => { pending.delete(requestId); reject(new Error('Browser command timed out: ' + method)); }, 15000);
            pending.set(requestId, { resolve, reject, timer, method });
            ws.send(JSON.stringify({ id: requestId, method, params }));
        });
    }
    async function evaluate(expression) {
        const result = await send('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true });
        if (result.exceptionDetails) throw new Error('Browser evaluation failed; expression omitted.');
        return result.result.value;
    }
    async function waitFor(expression, label) {
        const deadline = Date.now() + 30000;
        while (Date.now() < deadline) {
            if (interceptionError) throw new Error(interceptionError);
            try { if (await evaluate(expression)) return; } catch (error) {
                if (!error.message.startsWith('Browser evaluation')) throw error;
            }
            await delay(150);
        }
        throw new Error(label);
    }
    try {
        let port;
        for (let attempt = 0; attempt < 100; attempt++) {
            if (browser.exitCode !== null) throw new Error('Isolated Chrome exited before readiness.');
            const portFile = path.join(profile, 'DevToolsActivePort');
            if (fs.existsSync(portFile)) { port = Number(fs.readFileSync(portFile, 'utf8').split('\n')[0]); break; }
            await delay(150);
        }
        requireCheck(Number.isInteger(port) && port > 0, 'Installed Chrome starts with isolated local profile');
        const pages = await (await fetch('http://127.0.0.1:' + port + '/json/list')).json();
        const page = pages.find(item => item.type === 'page');
        requireCheck(page && /^ws:\/\/127\.0\.0\.1:/.test(page.webSocketDebuggerUrl), 'DevTools websocket is loopback-only');
        ws = new WebSocket(page.webSocketDebuggerUrl);
        await new Promise((resolve, reject) => { ws.addEventListener('open', resolve, { once: true }); ws.addEventListener('error', () => reject(new Error('Local browser connection failed.')), { once: true }); });
        ws.addEventListener('message', event => {
            const message = JSON.parse(event.data);
            if (message.id) {
                const request = pending.get(message.id);
                if (!request) return;
                clearTimeout(request.timer); pending.delete(message.id);
                if (message.error) request.reject(new Error(request.method === 'Runtime.evaluate' ? 'Browser evaluation context changed.' : 'Browser protocol command failed.'));
                else request.resolve(message.result || {});
                return;
            }
            if (message.method !== 'Fetch.requestPaused') return;
            const paused = message.params;
            (async () => {
                const url = new URL(paused.request.url);
                if (url.protocol !== 'http:' || !['localhost', '127.0.0.1'].includes(url.hostname) || !['5610', '5611', '5612', '9000'].includes(url.port)) {
                    report.blocked_external_requests++;
                    await send('Fetch.failRequest', { requestId: paused.requestId, errorReason: 'BlockedByClient' });
                    return;
                }
                if (paused.request.method === 'POST' && url.pathname !== '/Account/Login') {
                    const body = new URLSearchParams(paused.request.postData || '');
                    if (url.pathname !== '/SystemManage/SitePartner_Update' || Number(body.get('PartnerID')) !== fixtureId) {
                        interceptionError = 'Refused non-fixture browser mutation: ' + url.pathname;
                        await send('Fetch.failRequest', { requestId: paused.requestId, errorReason: 'BlockedByClient' });
                        return;
                    }
                    updates++;
                    if (mode === 'hold') { held.push(paused.requestId); return; }
                    if (mode === 'transport' || mode === 'business') {
                        await send('Fetch.fulfillRequest', { requestId: paused.requestId, responseCode: mode === 'transport' ? 500 : 200,
                            responseHeaders: [{ name: 'Content-Type', value: 'application/json' }],
                            body: Buffer.from(JSON.stringify({ ResponseCode: -60, Description: 'Run-owned browser fault injection.' })).toString('base64') });
                        return;
                    }
                }
                await send('Fetch.continueRequest', { requestId: paused.requestId });
            })().catch(() => { interceptionError = 'Browser request interception failed.'; });
        });
        await send('Page.enable');
        await send('Fetch.enable', { patterns: [{ urlPattern: '*', requestStage: 'Request' }] });
        await send('Page.navigate', { url: 'http://localhost:5610/Account/FormLogin' });
        await waitFor("!!document.querySelector('#Username') && !!window.jQuery && !!$('#loginForm').data('validator')", 'Login form did not load.');
        await evaluate(`(() => { document.querySelector('#Username').value=${JSON.stringify(credentials.admin_username)}; document.querySelector('#Password').value=${JSON.stringify(credentials.admin_password)}; document.querySelector('#btnLogin').click(); })()`);
        await waitFor("location.pathname !== '/Account/FormLogin' && !!document.querySelector('#cmsMutationToken')", 'Local browser login failed.');
        requireCheck(true, 'Real browser logs in through local CMS');
        await send('Page.navigate', { url: 'http://localhost:5610/SystemManage/StaffSponsorManage' });
        await waitFor("!!window.StaffSponsorManage && !!document.querySelector('#sponsor-table-body tr')", 'Partner page did not load.');
        await evaluate('StaffSponsorManage.loadSitePartnerInfo(' + fixtureId + ')');
        await waitFor("!!document.querySelector('#formSitePartner') && document.querySelector('#hfPartnerID').value === '" + fixtureId + "'", 'Fixture partner form did not load.');
        requireCheck(await evaluate("document.querySelector('#txtPartnerName').value.startsWith(" + JSON.stringify(fixtureRun) + ')'), 'Browser editor identity matches the run-owned partner');
        const originalLogo = await evaluate("document.querySelector('#hfPartnerLogoUrl').value");
        for (const failure of ['transport', 'business']) {
            mode = failure;
            const before = updates;
            await evaluate("document.querySelector('#formSitePartner .btn-primary').click()");
            await waitFor("document.querySelector('#formSitePartner').dataset.saving === 'false' && !!document.querySelector('.swal2-popup')", 'Failed save did not recover.');
            requireCheck(updates === before + 1 && await evaluate("!document.querySelector('#formSitePartner .btn-primary').disabled && document.querySelector('#hfPartnerLogoUrl').value === " + JSON.stringify(originalLogo)), failure + ' injection keeps draft and restores Save in real browser');
            await evaluate('Swal.close()');
        }
        mode = 'hold';
        const before = updates;
        await evaluate('StaffSponsorManage.saveSitePartner(' + fixtureId + '); StaffSponsorManage.saveSitePartner(' + fixtureId + ');');
        for (let attempt = 0; held.length === 0 && attempt < 100; attempt++) await delay(100);
        requireCheck(held.length === 1 && updates === before + 1, 'Repeated Save sends one browser request');
        requireCheck(await evaluate("Array.from(document.querySelectorAll('#formSitePartner input, #formSitePartner select, #formSitePartner button')).every(control => control.disabled)"), 'Pending request disables editor controls');
        mode = '';
        await send('Fetch.continueRequest', { requestId: held.shift() });
        await waitFor("!document.querySelector('#formSitePartner') && !!document.querySelector('#sponsor-table-body tr')", 'Successful browser save did not reload partner list.');
        requireCheck(true, 'Real CMS/DB update succeeds after retry and reloads partner list');
        report.result = 'PASS';
    } catch (error) {
        report.result = 'FAIL';
        report.failed_check = error.message;
    } finally {
        if (ws && ws.readyState === WebSocket.OPEN) {
            try { await send('Browser.close'); } catch {}
            ws.close();
        }
        for (let attempt = 0; browser.exitCode === null && attempt < 50; attempt++) await delay(100);
        if (browser.exitCode === null) browser.kill();
        if (path.dirname(path.resolve(profile)) !== path.resolve(runtime) || path.basename(profile) !== 'partner-browser-' + id) {
            throw new Error('Profile cleanup path escaped the intended directory.');
        }
        try { fs.rmSync(profile, { recursive: true, force: true, maxRetries: 5, retryDelay: 200 }); report.profile_cleaned = true; }
        catch { report.profile_cleaned = false; report.result = 'FAIL'; }
        report.updated_at = new Date().toISOString();
        fs.writeFileSync(reportPath, JSON.stringify(report, null, 2) + '\n');
        console.log(JSON.stringify({ result: report.result, failed_check: report.failed_check, checks: report.checks.length,
            profile_cleaned: report.profile_cleaned, blocked_external_requests: report.blocked_external_requests, report_file: path.basename(reportPath) }));
    }
    return report.result === 'PASS' ? 0 : 1;
}

main().then(code => { process.exitCode = code; }).catch(() => { console.log(JSON.stringify({ result: 'FAIL', failed_check: 'Browser preflight failed; no credentials logged.' })); process.exitCode = 1; });
