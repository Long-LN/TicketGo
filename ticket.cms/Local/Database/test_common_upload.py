"""Common single/multi upload contract on loopback with exact new-object cleanup."""

import datetime
import hashlib
import json
import re
import secrets
import sys
import urllib.error
import urllib.parse
import urllib.request
import uuid
import xml.etree.ElementTree as ET

from content_acceptance import CmsSession
from test_media_library import JPEG
import local_db

sys.path.insert(0, str(local_db.ROOT.parent))
from local_services import LocalS3

SVG = b'<svg xmlns="http://www.w3.org/2000/svg" width="2" height="2"><rect width="2" height="2" fill="blue"/></svg>'


def main():
    local_db.verify_instance()
    query, credentials, storage = local_db.mysql_query, local_db.load_credentials(), LocalS3()
    admin, staff, anonymous = CmsSession(), CmsSession(), CmsSession()
    run = 'common-' + uuid.uuid4().hex
    checks, uploads = [], []
    report = {'result': 'IN_PROGRESS', 'fixture_run': run, 'checks': checks, 'uploads': uploads}
    maximum_user = int(query('SELECT COALESCE(MAX(UserID),0) FROM cms_admin_local.AdminUsers;'))

    def require(condition, label):
        if not condition:
            raise RuntimeError(label)
        checks.append(label)

    def save():
        report['updated_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        encoded = json.dumps(report, indent=2) + '\n'
        (local_db.RUNTIME / 'common-upload.json').write_text(encoded, encoding='utf-8')
        (local_db.RUNTIME / ('common-upload-' + run + '.json')).write_text(encoded, encoding='utf-8')

    def inventory():
        result, marker = {}, None
        while True:
            args = {'list-type': '2'}
            if marker:
                args['continuation-token'] = marker
            status, content = storage.request('GET', query=urllib.parse.urlencode(sorted(args.items()), quote_via=urllib.parse.quote))
            require(status == 200, 'Read complete local object inventory')
            root = ET.fromstring(content)
            for item in root.findall('{*}Contents'):
                result[item.findtext('{*}Key')] = [item.findtext('{*}ETag'), item.findtext('{*}Size')]
            if root.findtext('{*}IsTruncated') != 'true':
                return result
            next_marker = root.findtext('{*}NextContinuationToken')
            require(next_marker and marker != next_marker, 'Inventory pagination advances')
            marker = next_marker

    def rights_snapshot():
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='cms_admin_local' AND TABLE_NAME='AdminUserFunctionRights' ORDER BY ORDINAL_POSITION;").splitlines()
        rows = query('SELECT JSON_ARRAY(' + ','.join('`' + col + '`' for col in columns) + ') FROM cms_admin_local.AdminUserFunctionRights WHERE UserID<=' + str(maximum_user) + ' ORDER BY UserID,FunctionID;')
        return hashlib.sha256(rows.encode()).hexdigest()

    baseline_objects, baseline_rights = inventory(), rights_snapshot()

    def post(path, data):
        status, final, content = admin.request(5610, path, data)
        require(status == 200 and final == '/' + path, path + ' retains admin route')
        return json.loads(content)

    def multipart(folder, files, session=admin, batch=False):
        route = 'Common/UploadMultiImage' if batch else 'Common/UploadImage'
        boundary = 'boundary' + uuid.uuid4().hex
        parts = [('--' + boundary + '\r\nContent-Disposition: form-data; name="FilePath"\r\n\r\n' + folder + '\r\n').encode(),
                 ('--' + boundary + '\r\nContent-Disposition: form-data; name="FileName"\r\n\r\n../../client-supplied.png\r\n').encode()]
        for filename, content, mime in files:
            parts.append(('--' + boundary + '\r\nContent-Disposition: form-data; name="' + ('Files' if batch else 'File')
                + '"; filename="' + filename + '"\r\nContent-Type: ' + mime + '\r\n\r\n').encode() + content + b'\r\n')
        parts.append(('--' + boundary + '--\r\n').encode())
        request = urllib.request.Request('http://localhost:5610/' + route, data=b''.join(parts),
            headers={'Content-Type': 'multipart/form-data; boundary=' + boundary})
        try:
            response = session.opener.open(request, timeout=20)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            session.requests += 1
            return response.status, urllib.parse.urlsplit(response.url).path, response.read()

    def result(folder, files, session=admin, batch=False):
        status, final, body = multipart(folder, files, session, batch)
        expected = '/Common/UploadMultiImage' if batch else '/Common/UploadImage'
        require(status == 200 and final == expected, 'Common upload retains authenticated route')
        data = json.loads(body)
        items = data if batch else [data]
        require(len(items) == len(files), 'Batch preserves one result per submitted file')
        # Register every success before checking mixed outcomes so failed assertions remain cleanable.
        for item in items:
            if item.get('ResponseCode') != 1:
                continue
            url = item.get('Extend') or ''
            prefix = 'http://localhost:9100/ticket-local/'
            require(re.fullmatch(re.escape(prefix + 'Ticket/' + folder + '/') + r'[0-9a-f]{32}\.(png|jpg|jpeg|svg)', url) is not None, 'Server ignores supplied filename and returns generated local identity')
            key = url[len(prefix):]
            require(key not in baseline_objects and key not in uploads, 'Object is new and belongs to current run')
            uploads.append(key)
            save()
            require(storage.request('GET', key)[0] == 200, 'Successful Common upload exists in local storage')
        return items

    save()
    try:
        status, png = storage.request('GET', 'Ticket/Banner/local-placeholder.png')
        require(status == 200 and png.startswith(b'\x89PNG'), 'Source fixture PNG exists without seeding')
        admin.login(credentials['admin_username'], credentials['admin_password'])
        admin.open_page('SystemManage/StaffSponsorManage')
        before_empty = inventory()
        status, final, body = multipart('Staff', [], batch=True)
        empty_result = json.loads(body)
        require(status == 200 and final == '/Common/UploadMultiImage' and isinstance(empty_result, list)
                and len(empty_result) == 1 and empty_result[0].get('ResponseCode') == -600
                and empty_result[0].get('Status') is False, 'Missing batch Files returns the existing invalid-input array envelope')
        require(inventory() == before_empty, 'Missing batch Files writes no object')
        for action, parameter in [('StaffManage_Info', 'staffID'), ('SitePartnerManage_Info', 'sitePartnerID'), ('CapabilityManage_Info', 'capabilityID')]:
            status, final, html = admin.request(5610, 'SystemManage/' + action + '?' + parameter + '=0')
            require(status == 200 and final == '/SystemManage/' + action and b'accept=".png,.jpg,.jpeg,.svg"' in html, 'Rendered content picker follows Common format policy')
        png_file, svg_file = ('same.png', png, 'image/png'), ('same.svg', SVG, 'image/svg+xml')
        for folder in ['Staff', 'Sponsor', 'SitePartner', 'Capability']:
            require(result(folder, [png_file])[0].get('ResponseCode') == 1, folder + ' PNG upload succeeds')
        for folder in ['Staff', 'SitePartner', 'Capability']:
            items = result(folder, [svg_file])
            require(items[0].get('ResponseCode') == 1 and storage.request('GET', uploads[-1])[1] == SVG, folder + ' restricted SVG upload round trips')
        require(result('Sponsor', [('same.jpg', JPEG, 'image/jpeg')])[0].get('ResponseCode') == 1, 'Sponsor real JPEG upload succeeds')
        current = inventory()
        for folder, file in [('Sponsor', svg_file), ('Staff', ('file.webp', b'RIFF-fixture', 'image/webp')),
                             ('Staff', ('unsafe.svg', b'<svg xmlns="http://www.w3.org/2000/svg"><script>alert(1)</script></svg>', 'image/svg+xml')),
                             ('Capability', ('wrong.svg', SVG, 'text/html')), ('Staff', ('mismatch.jpg', png, 'image/jpeg')),
                             ('Staff', ('empty.png', b'', 'image/png')), ('Staff', ('large.png', b'x' * (20 * 1024 * 1024 + 1), 'image/png'))]:
            require(result(folder, [file])[0].get('ResponseCode', 0) < 0, 'Common rejects unsupported, active, mismatched, empty or oversized content')
        require(inventory() == current, 'Invalid single uploads write no object')
        require(multipart('../Staff', [png_file])[0] == 400, 'Folder traversal is rejected before CDN')
        mixed = result('Staff', [png_file, ('broken.png', b'broken', 'image/png')], batch=True)
        require([item.get('ResponseCode') == 1 for item in mixed] == [True, False], 'Mixed batch preserves success identity and failure in input order')
        require(all(item.get('ResponseCode') == 1 for item in result('Sponsor', [png_file, ('same.jpeg', JPEG, 'image/jpeg')], batch=True)), 'Valid PNG/JPEG batch preserves all result identities')
        mixed = result('Capability', [svg_file, png_file], batch=True)
        require([item.get('ResponseCode') == 1 for item in mixed] == [False, True], 'Batch does not enable SVG and keeps later valid PNG outcome')
        current = inventory()
        blocked = result('Staff', [png_file, ('blocked.webp', b'fixture', 'image/webp')], batch=True)
        require(all(item.get('ResponseCode', 0) < 0 for item in blocked) and inventory() == current, 'Common WebP preflight rejects complete batch without storage writes')
        for batch in [False, True]:
            require(multipart('Staff', [png_file], anonymous, batch)[1] == '/Account/FormLogin', 'Anonymous Common upload requires login')
        admin.open_page('Home/ManagerUser')
        password = 'Aa1!' + secrets.token_hex(18)
        require(post('Home/SaveDataUser', {'Username': run, 'FullName': run, 'Email': run + '@example.invalid', 'Password': password,
            'ConfirmPassword': password, 'Status': 'true', 'IsAdministrator': 'false'}).get('ResponseCode') == 1, 'Create run-owned staff')
        staff_id = int(query("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';"))
        staff.login(run, password)
        for batch in [False, True]:
            require(multipart('Staff', [png_file], staff, batch)[1] == '/forbidden', 'Staff without grants cannot single or batch upload')
        function_id = int(query("SELECT FunctionID FROM cms_admin_local.AdminFunctions WHERE ActionName='StaffSponsorManage';"))
        grant = {'UserId': staff_id, 'ListAddGrant[0].FunctionId': function_id, 'ListAddGrant[0].IsGrant': 'true',
                 'ListAddGrant[0].IsInsert': 'false', 'ListAddGrant[0].IsUpdate': 'false', 'ListAddGrant[0].IsDelete': 'false'}
        require(post('Home/SaveGrantUser', grant).get('ResponseCode') == 1, 'Grant read-only rights to owned staff')
        require(multipart('Staff', [png_file], staff)[1] == '/forbidden', 'Read-only rights do not permit Common upload')
        grant['ListAddGrant[0].IsInsert'] = 'true'
        require(post('Home/SaveGrantUser', grant).get('ResponseCode') == 1, 'Grant insert to owned staff only')
        require(result('Staff', [png_file], staff)[0].get('ResponseCode') == 1, 'Insert grant permits Staff upload')
        require(result('Sponsor', [png_file, ('broken.png', b'bad', 'image/png')], staff, True)[0].get('ResponseCode') == 1, 'Owned insert grant permits mixed batch with retained successful identity')
        require(multipart('Capability', [png_file], staff)[1] == '/forbidden', 'StaffSponsor grant does not grant Capability upload')
        require(post('Home/SaveGrantUser', {'UserId': staff_id}).get('ResponseCode') == 1, 'Revoke owned staff rights')
        require(multipart('Staff', [png_file], staff)[1] == '/forbidden', 'Revoked session immediately loses upload access')
        for key in uploads[:2]:
            url = 'http://localhost:9100/ticket-local/' + key
            require(post('Common/DeleteObject', {'fullPath': url}).get('ResponseCode', 0) < 0 and storage.request('GET', key)[0] == 200, 'DEC-A13 retains local file when form requests physical removal')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        local_db.verify_instance()
        for identifier in query("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';").splitlines():
            require(identifier.isdigit() and int(identifier) > maximum_user, 'Cleanup verifies new staff identity')
            query('DELETE FROM cms_admin_local.AdminUserFunctionRights WHERE UserID=' + identifier + '; DELETE FROM cms_admin_local.AdminUsers WHERE UserID=' + identifier + " AND Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';")
        require(query("SELECT COUNT(*) FROM cms_admin_local.AdminUsers WHERE Username='" + run + "';") == '0', 'Run-owned staff is absent after cleanup')
        columns = [line.split('\t') for line in query("SELECT TABLE_NAME,COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND DATA_TYPE IN ('char','varchar','text','mediumtext','longtext','json');").splitlines()]
        for key in uploads:
            url = 'http://localhost:9100/ticket-local/' + key
            references = int(query('SELECT ' + '+'.join('(SELECT COUNT(*) FROM ticket_local.`' + table + '` WHERE CAST(`' + column + "` AS CHAR) LIKE '%" + url + "%')" for table, column in columns) + ';'))
            require(key not in baseline_objects and references == 0, 'Only new unreferenced objects are eligible for test cleanup')
            status, _ = storage.request('DELETE', key)
            require(status in (200, 204) and storage.request('GET', key)[0] == 404, 'Exact object cleanup and readback are verified')
        final_objects = inventory()
        preserved = final_objects == baseline_objects and rights_snapshot() == baseline_rights
        report.update({'existing_objects_and_rights_preserved': preserved, 'fixtures_cleaned': not (set(final_objects) - set(baseline_objects)),
                       'requests': admin.requests + staff.requests + anonymous.requests})
        if not preserved:
            report['result'] = 'FAIL'
        save()
        print(json.dumps({key: report.get(key) for key in ('result', 'failed_check', 'requests', 'fixtures_cleaned', 'existing_objects_and_rights_preserved')} | {'checks': len(checks)}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
