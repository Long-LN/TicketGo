const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const source = fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/system-manage/staff-sponsor-manage.js'), 'utf8');
function editor() {
    const requests = [], notices = [], globalStops = [];
    let reloads = 0, current;
    const document = { getElementById: () => current.node };
    function field(value = '', disabled = false) {
        const node = { disabled };
        return { 0: node, val: () => value,
            prop(name, next) { if (next === undefined) return node[name]; node[name] = next; return this; },
            loading() { node.disabled = true; return this; }, unloading() { node.disabled = false; return this; } };
    }
    function form() {
        const button = field(), name = field('Fixture'), order = field('80'), logo = field('/SitePartner/fixture.png'), token = field('fixture-token');
        const controls = [name[0], order[0], logo[0], token[0], button[0], { disabled: true }];
        const node = { dataset: {}, isConnected: true, querySelectorAll: () => controls };
        const fields = { '#txtPartnerName': name, '#ddlPartnerPosition': order, '#hfPartnerLogoUrl': logo,
            'input[name="__RequestVerificationToken"]': token, '.modal-footer .btn-primary': button };
        return { node, button, controls, wrapped: { 0: node, find: selector => fields[selector] } , fields };
    }
    current = form();
    const $ = selector => {
        if (selector === document) return { one: (event, callback) => globalStops.push(callback) };
        if (selector === '#cmsMutationToken input[name="__RequestVerificationToken"]') return field('page-token');
        if (selector === '#formSitePartner') return current.wrapped;
        if (selector === '#sponsorModal .modal-footer .btn-primary') return current.button;
        return current.fields[selector];
    };
    $.ajax = options => { requests.push(options); return {}; };
    const context = { $, document, UrlRoot: '/', Utils: { UnLoading() {} },
        AjaxHelper: { post(url, data, success) { requests.push({ url, data, success }); } },
        ResponseHelper: { handle(response, success) {
            if (!response || response.ResponseCode === undefined || response.ResponseCode > 0) success();
            else notices.push(response);
        } },
        Swal: { fire(message) { notices.push(message); return Promise.resolve({}); } },
        location: { reload() { reloads++; } }
    };
    context.window = context;
    vm.runInNewContext(source, context);
    const manager = context.StaffSponsorManage;
    manager.pendingUploads = { '#hfPartnerLogoUrl': '/SitePartner/fixture.png', '#hfStaffAvatarUrl': '/Staff/other.png' };
    return { manager, requests, notices, globalStops, get reloads() { return reloads; }, get current() { return current; },
        replace() { current.node.isConnected = false; current = form(); return current; } };
}

for (const action of ['insert', 'update']) {
    const save = e => action === 'insert' ? e.manager.sitePartnerInsert() : e.manager.sitePartnerUpdate(7);
    test(action + ': repeated save sends one request and captures form token and identity', () => {
        const e = editor();
        save(e); save(e);
        assert.equal(e.requests.length, 1);
        const request = e.requests[0];
        assert.equal(request.url, '/SystemManage/SitePartner_' + (action === 'insert' ? 'Insert' : 'Update'));
        assert.equal(request.data.PartnerName, 'Fixture');
        assert.equal(request.data.LogoUrl, '/SitePartner/fixture.png');
        assert.equal(request.data.PartnerID, action === 'insert' ? undefined : 7);
        assert.equal(request.headers['X-CSRF-TOKEN'], 'fixture-token');
        assert.equal(e.current.node.dataset.saving, 'true');
    });

    test(action + ': transport failure restores only this form and allows retry with its draft', () => {
        const e = editor();
        save(e);
        const request = e.requests[0];
        assert.equal(typeof request.error, 'function');
        request.error({ status: 500 }); request.complete();
        assert.equal(e.current.node.dataset.saving, 'false');
        assert.equal(e.current.button[0].disabled, false);
        assert.equal(e.current.controls.at(-1).disabled, true);
        assert.equal(e.manager.pendingUploads['#hfPartnerLogoUrl'], '/SitePartner/fixture.png');
        assert.ok(e.notices.length > 0);
        save(e);
        assert.equal(e.requests.length, 2);
        assert.equal(e.requests[1].data.LogoUrl, '/SitePartner/fixture.png');
    });

    test(action + ': malformed success cannot discard uploads or reload the page', async () => {
        const e = editor();
        save(e); e.requests[0].success({});
        await Promise.resolve();
        assert.equal(e.reloads, 0);
        assert.equal(e.manager.pendingUploads['#hfPartnerLogoUrl'], '/SitePartner/fixture.png');
        assert.ok(e.notices.some(message => message.icon === 'error'));
    });

    test(action + ': old response cannot clear a new form or another staff upload', async () => {
        const e = editor();
        save(e);
        const old = e.current;
        e.replace();
        e.manager.pendingUploads['#hfPartnerLogoUrl'] = '/SitePartner/new-draft.png';
        e.requests[0].success({ ResponseCode: 1 });
        if (e.requests[0].complete) e.requests[0].complete();
        await Promise.resolve();
        assert.equal(e.reloads, 0);
        assert.equal(e.manager.pendingUploads['#hfPartnerLogoUrl'], '/SitePartner/new-draft.png');
        assert.equal(e.manager.pendingUploads['#hfStaffAvatarUrl'], '/Staff/other.png');
        assert.equal(e.current.button[0].disabled, false);
        assert.equal(old.node.dataset.saving, 'false');
    });

    test(action + ': successful save clears its own upload and keeps unrelated pending media', async () => {
        const e = editor();
        save(e); e.requests[0].success({ ResponseCode: 1 });
        await Promise.resolve();
        assert.equal(e.reloads, 1);
        assert.equal(e.manager.pendingUploads['#hfPartnerLogoUrl'], undefined);
        assert.equal(e.manager.pendingUploads['#hfStaffAvatarUrl'], '/Staff/other.png');
        e.requests[0].complete(); save(e);
        assert.equal(e.requests.length, 1);
    });

    test(action + ': business rejection preserves pending media and allows retry', () => {
        const e = editor();
        save(e); e.requests[0].success({ ResponseCode: -60, Description: 'Invalid input' }); e.requests[0].complete();
        assert.equal(e.manager.pendingUploads['#hfPartnerLogoUrl'], '/SitePartner/fixture.png');
        assert.equal(e.reloads, 0);
        save(e);
        assert.equal(e.requests.length, 2);
    });

    test(action + ': upload-disabled Save is not submitted programmatically', () => {
        const e = editor();
        e.current.button[0].disabled = true;
        save(e);
        assert.equal(e.requests.length, 0);
    });
}

test('partner delete sends the existing page antiforgery token', () => {
    const e = editor();
    e.manager.confirmDelete = callback => callback();
    e.manager.sitePartnerDelete(7);
    assert.equal(e.requests.length, 1);
    assert.equal(e.requests[0].data.partnerID, 7);
    assert.equal(e.requests[0].data.__RequestVerificationToken, 'page-token');
});
