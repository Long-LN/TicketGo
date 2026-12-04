"""About CMS/API rights and read checks; never submit a valid About mutation."""

import datetime
import hashlib
import html
import json
import secrets
import urllib.error
import urllib.request
import uuid

from content_acceptance import CmsSession
import local_admin_auth
import local_db


def main():
    local_db.verify_instance()
    query, credentials = local_db.mysql_query, local_db.load_credentials()
    run = 'about-' + uuid.uuid4().hex
    admin, staff, anonymous = CmsSession(), CmsSession(), CmsSession()
    checks, staff_id, api_calls = [], 0, 0
    report = {'result': 'IN_PROGRESS', 'fixture_run': run, 'scope': 'CMS/API reads and authorization; successful writes only in mock/isolated tests'}
    opener = urllib.request.build_opener(urllib.request.ProxyHandler({}))

    def require(condition, label):
        if not condition:
            raise RuntimeError(label)
        checks.append(label)

    def snapshot(schema, table, predicate='1=1'):
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='" + schema + "' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
        rows = query('SELECT JSON_ARRAY(' + ','.join('`' + col + '`' for col in columns) + ') FROM ' + schema + '.' + table + ' WHERE ' + predicate + ' ORDER BY ' + ','.join('`' + col + '`' for col in columns[:2]) + ';')
        return hashlib.sha256(rows.encode()).hexdigest()

    maximum_user = int(query('SELECT COALESCE(MAX(UserID),0) FROM cms_admin_local.AdminUsers;'))
    targets = [('ticket_local', 'AboutContent', '1=1'), ('cms_admin_local', 'AdminFunctions', '1=1'),
               ('cms_admin_local', 'AdminUserFunctionRights', 'UserID<=' + str(maximum_user))]
    baseline = {target: snapshot(*target) for target in targets}
    function_id = int(query("SELECT FunctionID FROM cms_admin_local.AdminFunctions WHERE ActionName='AboutManage';"))
    contact_id = int(query("SELECT FunctionID FROM cms_admin_local.AdminFunctions WHERE ActionName='ContactSubmissionManage';"))

    def api(action, data=None, signed=True):
        nonlocal api_calls
        headers = local_admin_auth.headers(staff_id, run, '/v1.0/' + action) if signed else {}
        headers['Content-Type'] = 'application/json'
        request = urllib.request.Request('http://localhost:5611/v1.0/' + action, data=json.dumps(data or {}).encode(), headers=headers)
        try:
            response = opener.open(request, timeout=15)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            api_calls += 1
            body = response.read()
            return response.status, json.loads(body) if body else None

    def grant(function=None, update=False):
        fields = {'UserId': staff_id}
        if function:
            fields.update({'ListAddGrant[0].FunctionId': function, 'ListAddGrant[0].IsGrant': 'true',
                           'ListAddGrant[0].IsInsert': 'false', 'ListAddGrant[0].IsUpdate': str(update).lower(), 'ListAddGrant[0].IsDelete': 'false'})
        status, route, content = admin.request(5610, 'Home/SaveGrantUser', fields)
        require(status == 200 and route == '/Home/SaveGrantUser' and json.loads(content).get('ResponseCode') == 1, 'Set rights only for owned staff fixture')

    try:
        admin.login(credentials['admin_username'], credentials['admin_password'])
        admin.open_page('About/AboutManage')
        status, route, body = admin.request(5610, 'About/AboutManage')
        text = body.decode()
        require(status == 200 and route == '/About/AboutManage', 'Admin opens the new About menu route')
        require('id="about-content"' in text and 'id="about-save"' in text and 'data-can-update="true"' in text, 'Admin receives editor and save action')
        require('/About/AboutManage' in text, 'Sidebar contains About menu')
        require('name="__RequestVerificationToken"' in text, 'Editor contains antiforgery token')
        require(anonymous.request(5610, 'About/AboutManage')[1] == '/Account/FormLogin', 'Anonymous About page requires login')
        require(anonymous.request(5610, 'About/Update', {})[1] == '/Account/FormLogin', 'Anonymous About update is denied')
        require(admin.request(5610, 'About/Update', {}, csrf=False)[0] == 400, 'CMS update requires antiforgery')
        status, route, content = admin.request(5610, 'About/Update', {})
        require(status == 200 and json.loads(content).get('ResponseCode') == -600, 'Omitted content is rejected before client mutation')
        status, route, content = admin.request(5610, 'About/Update', {'OtherField': run})
        require(status == 200 and json.loads(content).get('ResponseCode') == -600, 'Unrelated form fields cannot clear About')
        require(api('GetAbout', signed=False)[0] == 401, 'Anonymous API read is denied')
        password = 'Aa1!' + secrets.token_hex(24)
        admin.open_page('Home/ManagerUser')
        status, route, content = admin.request(5610, 'Home/SaveDataUser', {'Username': run, 'FullName': run, 'Email': run + '@example.invalid', 'Password': password, 'ConfirmPassword': password, 'Status': 'true', 'IsAdministrator': 'false'})
        require(status == 200 and json.loads(content).get('ResponseCode') == 1, 'Create UUID-owned staff through CMS')
        staff_id = int(query("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';"))
        require(staff_id > maximum_user, 'Staff fixture is new and has exact ownership')
        staff.login(run, password)
        staff.open_page('')
        require(staff.request(5610, 'About/AboutManage')[1] == '/forbidden', 'Staff without About permission cannot open editor')
        require(api('GetAbout')[0] == 403, 'API also rejects missing About permission')
        grant(contact_id, update=True)
        require(api('GetAbout')[0] == 403 and api('UpdateAbout', {'ContentHTML': None})[0] == 403, 'Contact rights no longer authorize About read or update')
        grant(function_id)
        staff.open_page('About/AboutManage')
        status, route, content = staff.request(5610, 'About/AboutManage')
        require(status == 200 and 'data-can-update="false"' in content.decode() and 'id="about-save"' not in content.decode(), 'Read-only About staff has no save control')
        require(staff.request(5610, 'About/Update', {})[1] == '/forbidden', 'Read-only staff cannot invoke CMS update directly')
        status, payload = api('GetAbout')
        require(status == 200 and payload.get('ResponseCode') == 1, 'About read grant works at API')
        require(api('UpdateAbout', {'ContentHTML': None})[0] == 403, 'Read-only API update is denied before service')
        require(staff.request(5610, 'MediaManager/GetManagerModal')[0] == 200, 'About reader can open shared editor media library')
        grant(function_id, update=True)
        status, route, content = staff.request(5610, 'About/AboutManage')
        require(status == 200 and 'id="about-save"' in content.decode(), 'New update grant is visible without login again')
        status, route, content = staff.request(5610, 'About/Update', {})
        require(status == 200 and json.loads(content).get('ResponseCode') == -600, 'Update-enabled CMS staff reaches input guard without writing About')
        status, payload = api('UpdateAbout', {'ContentHTML': None, 'UpdatedBy': 'forged'})
        require(status in (200, 400) and (status == 400 or payload.get('ResponseCode', 0) < 0), 'Update API grant reaches validation with null content and writes nothing')
        grant()
        require(staff.request(5610, 'About/AboutManage')[1] == '/forbidden' and api('GetAbout')[0] == 403, 'Revoked rights take effect in existing session and API')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        try:
            local_db.verify_instance()
            matches = query("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';").splitlines()
            for identifier in matches:
                require(identifier.isdigit() and int(identifier) > maximum_user, 'Cleanup targets exact owned staff identity')
                query('DELETE FROM cms_admin_local.AdminUserFunctionRights WHERE UserID=' + identifier + '; DELETE FROM cms_admin_local.AdminUsers WHERE UserID=' + identifier + " AND Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';")
            report['fixture_cleaned'] = query("SELECT COUNT(*) FROM cms_admin_local.AdminUsers WHERE Username='" + run + "';") == '0'
            report['existing_content_menu_rights_preserved'] = all(snapshot(*target) == value for target, value in baseline.items())
            if not report['fixture_cleaned'] or not report['existing_content_menu_rights_preserved']:
                report['result'] = 'FAIL'
        except Exception as error:
            report['result'], report['cleanup_error'] = 'FAIL', type(error).__name__
        report.update({'checks': checks, 'requests': admin.requests + staff.requests + anonymous.requests + api_calls,
                       'completed_at': datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()})
        encoded = json.dumps(report, indent=2) + '\n'
        for filename in ['about-ui.json', 'about-ui-' + run + '.json']:
            (local_db.RUNTIME / filename).write_text(encoded, encoding='utf-8')
        print(json.dumps({key: value for key, value in report.items() if key != 'checks'} | {'checks': len(checks)}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
