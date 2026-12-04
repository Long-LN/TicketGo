"""SitePartner CMS/API acceptance using UUID-owned rows, staff and returned local logo identities."""

import datetime
import hashlib
import html
import json
import re
import secrets
import subprocess
import sys
import urllib.error
import urllib.parse
import urllib.request
import uuid
import xml.etree.ElementTree as ET

from content_acceptance import CmsSession
import local_admin_auth
import local_db

sys.path.insert(0, str(local_db.ROOT.parent))
from local_services import LocalS3

MEDIA_ROOT = 'http://localhost:9100/ticket-local/Ticket/'


def main():
    local_db.verify_instance()
    query, credentials, storage = local_db.mysql_query, local_db.load_credentials(), LocalS3()
    run = 'partner-' + uuid.uuid4().hex
    admin, staff, anonymous = CmsSession(), CmsSession(), CmsSession()
    checks, failures, uploads, names = [], [], {}, []
    staff_id, api_requests = 0, 0
    maximum = int(query('SELECT COALESCE(MAX(PartnerID),0) FROM ticket_local.SitePartners;'))
    maximum_user = int(query('SELECT COALESCE(MAX(UserID),0) FROM cms_admin_local.AdminUsers;'))
    report = {'result': 'IN_PROGRESS', 'fixture_run': run, 'checks': checks, 'failures': failures, 'uploads': uploads, 'names': names}

    def require(condition, label):
        if not condition:
            raise RuntimeError(label)
        checks.append(label)

    def check(condition, label):
        (checks if condition else failures).append(label)

    def save():
        report['updated_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        text = json.dumps(report, indent=2) + '\n'
        for filename in ['site-partner.json', 'site-partner-' + run + '.json']:
            (local_db.RUNTIME / filename).write_text(text, encoding='utf-8')

    def snapshot(schema, table, predicate, order):
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='" + schema + "' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
        rows = query('SELECT JSON_ARRAY(' + ','.join('`' + c + '`' for c in columns) + ') FROM ' + schema + '.' + table + ' WHERE ' + predicate + ' ORDER BY ' + order + ';')
        return hashlib.sha256(rows.encode()).hexdigest()

    def existing_rows():
        return snapshot('ticket_local', 'SitePartners', 'PartnerID<=' + str(maximum), 'PartnerID')

    def existing_rights():
        return snapshot('cms_admin_local', 'AdminUserFunctionRights', 'UserID<=' + str(maximum_user), 'UserID,FunctionID')

    def inventory():
        result, marker = {}, ''
        while True:
            status, body = storage.request('GET', query='list-type=2' + ('&continuation-token=' + urllib.parse.quote(marker, safe='') if marker else ''))
            require(status == 200, 'Read local S3 inventory')
            root = ET.fromstring(body)
            for item in root.findall('{*}Contents'):
                result[item.findtext('{*}Key')] = [item.findtext('{*}ETag'), item.findtext('{*}Size')]
            if root.findtext('{*}IsTruncated') != 'true':
                return result
            next_marker = root.findtext('{*}NextContinuationToken')
            require(next_marker and next_marker != marker, 'Inventory pagination advances')
            marker = next_marker

    baseline_objects, baseline_rows, baseline_rights = inventory(), existing_rows(), existing_rights()
    slots = set(map(int, query('SELECT DisplayOrder FROM ticket_local.SitePartners WHERE NOT IsDeleted;').splitlines()))
    free = [value for value in range(1, 101) if value not in slots]
    require(len(free) >= 4, 'Four empty partner positions exist without changing user data')

    def post(path, fields, session=admin, csrf=True):
        return session.request(5610, path, fields, csrf=csrf)

    def result(path, fields, session=admin):
        status, route, body = post(path, fields, session)
        require(status == 200 and route == '/' + path, path + ' retains authenticated route')
        return json.loads(body)

    def api(action, fields, actor=None):
        nonlocal api_requests
        path = '/v1.0/' + action
        headers = {'Content-Type': 'application/json'}
        if actor:
            headers.update(local_admin_auth.headers(*actor, path))
        opener = urllib.request.build_opener(urllib.request.ProxyHandler({}))
        request = urllib.request.Request('http://localhost:5611' + path, data=json.dumps(fields).encode(), headers=headers)
        try:
            response = opener.open(request, timeout=15)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            api_requests += 1
            body = response.read()
            return response.status, json.loads(body) if body else None

    def row(identifier):
        return json.loads(query("SELECT JSON_OBJECT('PartnerName',PartnerName,'LogoUrl',LogoUrl,'DisplayOrder',DisplayOrder,'CreatedBy',CreatedBy,'UpdatedBy',UpdatedBy,'IsDeleted',IsDeleted) FROM ticket_local.SitePartners WHERE PartnerID=" + str(identifier) + ';'))

    def owned_ids():
        return query("SELECT PartnerID FROM ticket_local.SitePartners WHERE CreatedBy='" + credentials['admin_username'] + "' AND PartnerName IN (" + ','.join("'" + name + "'" for name in names) + ');').splitlines() if names else []

    def upload():
        image = (local_db.ROOT / 'Assets/local-placeholder.png').read_bytes()
        boundary = 'boundary' + uuid.uuid4().hex
        body = ('--' + boundary + '\r\nContent-Disposition: form-data; name="FilePath"\r\n\r\nSitePartner\r\n--' + boundary + '\r\nContent-Disposition: form-data; name="File"; filename="fixture.png"\r\nContent-Type: image/png\r\n\r\n').encode() + image + ('\r\n--' + boundary + '--\r\n').encode()
        request = urllib.request.Request('http://localhost:5610/Common/UploadImage', data=body, headers={'Content-Type': 'multipart/form-data; boundary=' + boundary})
        with admin.opener.open(request, timeout=25) as response:
            admin.requests += 1
            payload = json.load(response)
        require(payload.get('ResponseCode') == 1, 'Upload own logo through Common/CDN')
        url = payload.get('Extend') or ''
        require(re.fullmatch(re.escape(MEDIA_ROOT + 'SitePartner/') + r'[0-9a-f]{32}\.png', url), 'Logo has a server-returned UUID in the correct folder')
        key = 'Ticket/' + url.removeprefix(MEDIA_ROOT)
        require(key not in baseline_objects, 'Logo did not exist before this run')
        uploads[key] = url
        save()
        require(storage.request('GET', key)[0] == 200, 'New logo bytes exist')
        return url

    def create(suffix, position, logo, csrf=True):
        name = run + suffix
        names.append(name)
        save()
        fields = {'PartnerName': name, 'DisplayOrder': position, 'LogoUrl': logo, 'CreatedBy': 'forged-actor'}
        status, route, body = post('SystemManage/SitePartner_Insert', fields, csrf=csrf)
        matches = query("SELECT PartnerID FROM ticket_local.SitePartners WHERE PartnerName='" + name + "' AND CreatedBy='" + credentials['admin_username'] + "';").splitlines()
        if not csrf:
            check(status == 400 and not matches, 'Partner insert requires antiforgery before mutation')
            return int(matches[0]) if matches else None
        require(status == 200 and route == '/SystemManage/SitePartner_Insert', 'Partner create retains authenticated route')
        payload = json.loads(body)
        if payload.get('ResponseCode') != 1:
            return None
        require(len(matches) == 1 and int(matches[0]) > maximum, 'New partner has exact name, identity and canonical creator')
        return int(matches[0])

    def update(identifier, logo=None, position=None, session=admin, **extra):
        state = row(identifier)
        fields = {'PartnerID': identifier, 'PartnerName': state['PartnerName'], 'LogoUrl': logo or state['LogoUrl'],
                  'DisplayOrder': position or state['DisplayOrder'], 'UpdatedBy': 'forged-actor'}
        fields.update(extra)
        return result('SystemManage/SitePartner_Update', fields, session)

    def grant(read=True, insert=False, update=False, delete=False):
        fields = {'UserId': staff_id}
        if read:
            fields.update({'ListAddGrant[0].FunctionId': function_id, 'ListAddGrant[0].IsGrant': 'true',
                           'ListAddGrant[0].IsInsert': str(insert).lower(), 'ListAddGrant[0].IsUpdate': str(update).lower(), 'ListAddGrant[0].IsDelete': str(delete).lower()})
        require(result('Home/SaveGrantUser', fields).get('ResponseCode') == 1, 'Grant/revoke only the run-owned staff')

    save()
    try:
        admin.login(credentials['admin_username'], credentials['admin_password'])
        admin.open_page('SystemManage/StaffSponsorManage')
        logo, replacement = upload(), upload()
        require(post('SystemManage/SitePartner_Insert', {}, anonymous)[1] == '/Account/FormLogin', 'Anonymous CMS mutation is denied')
        require(api('InsertSitePartner', {'PartnerName': run, 'DisplayOrder': free[0], 'LogoUrl': logo})[0] == 401, 'Anonymous direct API mutation is denied')
        invalid = {'PartnerName': run, 'DisplayOrder': free[0], 'LogoUrl': logo}
        for changes in [{'PartnerName': ''}, {'PartnerName': 'x' * 201}, {'DisplayOrder': 0}, {'DisplayOrder': 101}, {'LogoUrl': ''}, {'LogoUrl': 'https://external.invalid/logo.png'}, {'LogoUrl': MEDIA_ROOT + 'Staff/not-partner.png'}]:
            require(result('SystemManage/SitePartner_Insert', invalid | changes).get('ResponseCode', 0) < 0, 'Invalid name/position/logo is rejected by server')
        require(query("SELECT COUNT(*) FROM ticket_local.SitePartners WHERE PartnerName='" + run + "';") == '0', 'Invalid inputs create no partner')
        first, second = create('-A', free[0], logo), create('-B', free[1], logo)
        require(first and second, 'Create two run-owned partners at empty positions')
        report['partner_ids'] = [first, second]
        require(row(first)['LogoUrl'] == logo and row(second)['LogoUrl'] == logo, 'DB stores the intended shared logo')
        status, route, content = admin.request(5610, 'SystemManage/SitePartnerManage_Info?partnerID=' + str(first))
        require(status == 200 and route == '/SystemManage/SitePartnerManage_Info' and logo in content.decode(), 'Edit form reloads the run-owned partner logo')
        require(update(first).get('ResponseCode') == 1 and storage.request('GET', next(key for key, value in uploads.items() if value == logo))[0] == 200, 'Unchanged update retains logo and own position')
        new_name = run + '<b>edited</b>'
        names.append(new_name)
        save()
        require(update(first, PartnerName=new_name).get('ResponseCode') == 1, 'Update fixture partner name')
        status, route, content = admin.request(5610, 'SystemManage/SitePartnerManage_Partial?pageIndex=1&pageSize=100')
        require(status == 200 and html.escape(new_name) in content.decode() and new_name not in content.decode(), 'List HTML escapes the saved partner name')
        for page in [1, 2]:
            status, route, content = admin.request(5610, 'SystemManage/SitePartnerManage_Partial?pageIndex=' + str(page) + '&pageSize=1')
            actual = list(map(int, re.findall(r'loadSitePartnerInfo\((\d+)\)', content.decode())))
            expected = list(map(int, query('SELECT PartnerID FROM ticket_local.SitePartners WHERE NOT IsDeleted ORDER BY DisplayOrder,PartnerID LIMIT 1 OFFSET ' + str(page - 1) + ';').splitlines()))
            require(status == 200 and actual == expected, 'Rendered pagination/order agrees with local DB')
        duplicate = create('-duplicate', free[0], replacement)
        check(duplicate is None, 'Duplicate partner position is rejected on insert')
        response = update(second, position=free[0])
        check(response.get('ResponseCode', 0) < 0 and row(second)['DisplayOrder'] == free[1], 'Duplicate partner position is rejected on update without changing DB')
        require(update(second, position=free[1]).get('ResponseCode') == 1, 'Restore only the fixture position after duplicate probe')
        missing_csrf = create('-csrf', free[2], replacement, csrf=False)
        fields = {'PartnerID': second, 'PartnerName': row(second)['PartnerName'], 'DisplayOrder': free[1], 'LogoUrl': logo}
        check(post('SystemManage/SitePartner_Update', fields, csrf=False)[0] == 400, 'Partner update requires antiforgery')
        delete_target = missing_csrf or create('-csrf-delete', free[3], replacement)
        require(delete_target, 'Delete antiforgery probe has an exact run-owned target')
        check(post('SystemManage/SitePartner_Delete', {'partnerID': delete_target}, csrf=False)[0] == 400, 'Partner delete requires antiforgery')
        password = 'Aa1!' + secrets.token_hex(18)
        admin.open_page('Home/ManagerUser')
        require(result('Home/SaveDataUser', {'Username': run, 'FullName': run, 'Email': run + '@example.invalid', 'Password': password, 'ConfirmPassword': password, 'Status': 'true', 'IsAdministrator': 'false'}).get('ResponseCode') == 1, 'Create run-owned staff through CMS')
        staff_id = int(query("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';"))
        function_id = int(query("SELECT FunctionID FROM cms_admin_local.AdminFunctions WHERE ActionName='StaffSponsorManage';"))
        staff.login(run, password)
        staff.open_page('')
        require(post('SystemManage/SitePartner_Update', fields, staff)[1] == '/forbidden', 'Staff without grants cannot update partner')
        require(api('GetListSitePartner', {'PageIndex': 1, 'PageSize': 100}, (staff_id, run))[0] == 403, 'Direct API denies staff without partner grant')
        grant()
        staff.open_page('SystemManage/StaffSponsorManage')
        require(staff.request(5610, 'SystemManage/SitePartnerManage_Info?partnerID=' + str(second))[0] == 200, 'Read grant permits loading partner form')
        require(post('SystemManage/SitePartner_Update', fields, staff)[1] == '/forbidden', 'Read-only grant cannot update partner')
        require(api('UpdateSitePartner', fields, (staff_id, run))[0] == 403, 'Read-only direct API update is denied')
        grant(update=True, delete=True)
        require(update(second, session=staff).get('ResponseCode') == 1 and row(second)['UpdatedBy'] == run, 'Update grant uses canonical fixture staff actor')
        grant(read=False)
        require(post('SystemManage/SitePartner_Update', fields, staff)[1] == '/forbidden', 'Revoked CMS session immediately loses update rights')
        require(api('UpdateSitePartner', fields, (staff_id, run))[0] == 403, 'Revoked actor immediately loses direct API update rights')
        if '--browser' in sys.argv:
            browser_script = local_db.ROOT.parent / 'Browser/check-site-partner.cjs'
            browser = subprocess.run(['node', str(browser_script), str(second), run], capture_output=True, text=True,
                                     timeout=240, creationflags=subprocess.CREATE_NO_WINDOW)
            try:
                browser_report = json.loads(browser.stdout.strip().splitlines()[-1])
            except (ValueError, IndexError):
                browser_report = {'result': 'FAIL', 'failed_check': 'Browser runner did not return a safe report.'}
            report['browser'] = browser_report
            save()
            require(browser.returncode == 0 and browser_report.get('result') == 'PASS', 'Real browser partner save/fault/retry: ' + browser_report.get('failed_check', 'PASS'))
            require(row(second)['LogoUrl'] == logo, 'Browser retry preserves the exact fixture logo in DB')
        # Only owned images are deletion targets; user media are never used for this safety probe.
        require(update(first, logo=replacement).get('ResponseCode') == 1, 'Replace first fixture logo successfully')
        old_key = next(key for key, value in uploads.items() if value == logo)
        check(row(second)['LogoUrl'] == logo and storage.request('GET', old_key)[0] == 200, 'Replacing one partner logo preserves bytes used by another partner')
        require(result('SystemManage/SitePartner_Delete', {'partnerID': first}).get('ResponseCode') == 1 and row(first)['IsDeleted'] == 1, 'CMS delete soft-deletes the exact owned partner')
        replacement_key = next(key for key, value in uploads.items() if value == replacement)
        require(not row(delete_target)['IsDeleted'] and row(delete_target)['LogoUrl'] == replacement and storage.request('GET', replacement_key)[0] == 200, 'Soft-delete preserves logo bytes still used by another owned partner')
        status, route, content = admin.request(5610, 'SystemManage/SitePartnerManage_Info?partnerID=' + str(first))
        require((status == 404 or (status == 200 and route == '/not-found')) and b'id="formSitePartner"' not in content, 'Deleted partner resolves to NotFound without an edit form')
        require(int(query("SELECT COUNT(*) FROM cms_admin_local.AdminUserLogs WHERE FunctionID=" + str(function_id) + " AND Description LIKE '%" + run + "%' AND UserID>0;")) >= 4, 'Partner mutations create audit records under the partner function')
        report['result'] = 'FAIL' if failures else 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        try:
            local_db.verify_instance()
            for identifier in owned_ids():
                require(identifier.isdigit() and int(identifier) > maximum, 'Cleanup verifies exact new partner ID and creator')
                query('DELETE FROM ticket_local.SitePartners WHERE PartnerID=' + identifier + " AND CreatedBy='" + credentials['admin_username'] + "' AND PartnerName IN (" + ','.join("'" + name + "'" for name in names) + ');')
            require(not owned_ids(), 'Run-owned partners are absent after cleanup')
            for identifier in query("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';").splitlines():
                require(identifier.isdigit() and int(identifier) > maximum_user, 'Cleanup verifies exact new staff ID and creator')
                query('DELETE FROM cms_admin_local.AdminUserFunctionRights WHERE UserID=' + identifier + '; DELETE FROM cms_admin_local.AdminUsers WHERE UserID=' + identifier + " AND Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';")
            require(query("SELECT COUNT(*) FROM cms_admin_local.AdminUsers WHERE Username='" + run + "';") == '0', 'Run-owned staff is absent after cleanup')
            columns = [line.split('\t') for line in query("SELECT TABLE_NAME,COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND DATA_TYPE IN ('char','varchar','text','mediumtext','longtext','json');").splitlines()]
            for key, url in uploads.items():
                references = int(query('SELECT ' + '+'.join('(SELECT COUNT(*) FROM ticket_local.`' + table + '` WHERE CAST(`' + column + "` AS CHAR) LIKE '%" + url + "%')" for table, column in columns) + ';'))
                require(key not in baseline_objects and references == 0, 'Owned new logo has no business references before cleanup')
                status, _ = storage.request('DELETE', key)
                require(status in (200, 204, 404) and storage.request('GET', key)[0] == 404, 'Exact logo cleanup has verified 404 readback')
            final_objects = inventory()
            report['existing_data_media_and_rights_preserved'] = existing_rows() == baseline_rows and existing_rights() == baseline_rights and final_objects == baseline_objects
            report['fixtures_cleaned'] = not (set(final_objects) - set(baseline_objects))
            if not report['existing_data_media_and_rights_preserved'] or not report['fixtures_cleaned']:
                report['result'] = 'FAIL'
        except Exception as error:
            report['result'] = 'FAIL'
            report['cleanup_error'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
        report['requests'] = admin.requests + staff.requests + anonymous.requests + api_requests
        save()
        print(json.dumps({key: report.get(key) for key in ['result', 'failed_check', 'cleanup_error', 'requests', 'fixtures_cleaned', 'existing_data_media_and_rights_preserved', 'failures']} | {'checks': len(checks)}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
