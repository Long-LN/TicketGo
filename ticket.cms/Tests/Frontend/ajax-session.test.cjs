const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const source = fs.readFileSync(path.join(__dirname, '../../CMS/wwwroot/js/common-helper.js'), 'utf8');

for (const [status, responseJSON, expected] of [
    [401, undefined, 'Vui lòng đăng nhập lại'], [401, { Description: 'Expired' }, 'Expired'],
    [403, undefined, 'Bạn không có quyền'], [503, { message: 'Unavailable' }, 'Unavailable']
]) {
    test(`effective AjaxHelper handles HTTP${status} and releases loading`, async () => {
        let request, notice, completed = false;
        const window = { location: {} };
        const context = vm.createContext({ window, UrlRoot: '/cms/',
            $: { ajax: options => { request = options; } },
            Utils: { Loading() {}, UnLoading() { completed = true; } },
            Swal: { fire: options => { notice = options; return Promise.resolve({ isConfirmed: status === 401 }); } }
        });
        vm.runInContext(source.slice(source.lastIndexOf('var AjaxHelper = (function () {')), context);
        context.AjaxHelper.post('/cms/SystemManage/HallManage_Delete', { hallId: 0 }, () => assert.fail('Failure cannot invoke success'));
        request.error({ status, responseJSON }); request.complete();
        await Promise.resolve();
        assert.ok(notice.text.includes(expected));
        assert.equal(completed, true);
        assert.equal(window.location.href, status === 401 ? '/cms/Account/FormLogin' : undefined);
    });
}
