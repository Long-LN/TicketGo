"""CMS media library acceptance: real local uploads/listing and owned staff rights.

Only generated upload URLs absent from the initial inventory may be cleaned up.
No existing media or user rights are mutated; regular login/audit rows are retained.
"""

import base64
import datetime
import hashlib
import json
import math
import re
import secrets
import sys
import urllib.error
import urllib.parse
import urllib.request
import uuid
import xml.etree.ElementTree as ET

from content_acceptance import CmsSession
import local_db

sys.path.insert(0, str(local_db.ROOT.parent))
from local_services import LocalS3

# 2x2 test JPEG encoded once with the installed Windows image encoder.
JPEG = base64.b64decode('/9j/4AAQSkZJRgABAQEAYABgAAD/2wBDAAMCAgMCAgMDAwMEAwMEBQgFBQQEBQoHBwYIDAoMDAsKCwsNDhIQDQ4RDgsLEBYQERMUFRUVDA8XGBYUGBIUFRT/2wBDAQMEBAUEBQkFBQkUDQsNFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBT/wAARCAACAAIDASIAAhEBAxEB/8QAHwAAAQUBAQEBAQEAAAAAAAAAAAECAwQFBgcICQoL/8QAtRAAAgEDAwIEAwUFBAQAAAF9AQIDAAQRBRIhMUEGE1FhByJxFDKBkaEII0KxwRVS0fAkM2JyggkKFhcYGRolJicoKSo0NTY3ODk6Q0RFRkdISUpTVFVWV1hZWmNkZWZnaGlqc3R1dnd4eXqDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW19jZ2uHi4+Tl5ufo6erx8vP09fb3+Pn6/8QAHwEAAwEBAQEBAQEBAQAAAAAAAAECAwQFBgcICQoL/8QAtREAAgECBAQDBAcFBAQAAQJ3AAECAxEEBSExBhJBUQdhcRMiMoEIFEKRobHBCSMzUvAVYnLRChYkNOEl8RcYGRomJygpKjU2Nzg5OkNERUZHSElKU1RVVldYWVpjZGVmZ2hpanN0dXZ3eHl6goOEhYaHiImKkpOUlZaXmJmaoqOkpaanqKmqsrO0tba3uLm6wsPExcbHyMnK0tPU1dbX2Nna4uPk5ebn6Onq8vP09fb3+Pn6/9oADAMBAAIRAxEAPwD8sL29uNRvJ7u7nlurqeRpZp5nLvI7HLMzHkkkkknrRRRWlX45erIh8KP/2Q==')


def main():
    local_db.verify_instance()
    credentials, query = local_db.load_credentials(), local_db.mysql_query
    storage = LocalS3()
    admin, staff, anonymous = CmsSession(), CmsSession(), CmsSession()
    run = 'library-' + uuid.uuid4().hex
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
        (local_db.RUNTIME / 'media-library.json').write_text(encoded, encoding='utf-8')
        (local_db.RUNTIME / ('media-library-' + run + '.json')).write_text(encoded, encoding='utf-8')

    def inventory():
        result, marker = {}, None
        while True:
            params = {'list-type': '2'}
            if marker:
                params['continuation-token'] = marker
            status, content = storage.request('GET', query=urllib.parse.urlencode(sorted(params.items()), quote_via=urllib.parse.quote))
            require(status == 200, 'Read complete local object inventory')
            root = ET.fromstring(content)
            for item in root.findall('{*}Contents'):
                result[item.findtext('{*}Key')] = [item.findtext('{*}ETag'), item.findtext('{*}Size')]
            if root.findtext('{*}IsTruncated') != 'true':
                return result
            next_marker = root.findtext('{*}NextContinuationToken')
            require(next_marker and next_marker != marker, 'Inventory pagination advances')
            marker = next_marker

    def rights_snapshot():
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='cms_admin_local' AND TABLE_NAME='AdminUserFunctionRights' ORDER BY ORDINAL_POSITION;").splitlines()
        rows = query('SELECT JSON_ARRAY(' + ','.join('`' + column + '`' for column in columns) + ') FROM cms_admin_local.AdminUserFunctionRights WHERE UserID<=' + str(maximum_user) + ' ORDER BY UserID,FunctionID;')
        return hashlib.sha256(rows.encode()).hexdigest()

    baseline_objects, baseline_rights = inventory(), rights_snapshot()

    def post(path, data, session=admin):
        status, final, content = session.request(5610, path, data)
        require(status == 200 and final == '/' + path, path + ' retains authenticated route')
        return json.loads(content)

    def multipart(filename, content, session=admin, folder='CMS-Editor'):
        boundary = 'boundary' + uuid.uuid4().hex
        body = ('--' + boundary + '\r\nContent-Disposition: form-data; name="FilePath"\r\n\r\n' + folder
                + '\r\n--' + boundary + '\r\nContent-Disposition: form-data; name="File"; filename="' + filename
                + '"\r\nContent-Type: application/octet-stream\r\n\r\n').encode() + content + ('\r\n--' + boundary + '--\r\n').encode()
        request = urllib.request.Request('http://localhost:5610/MediaManager/AjaxUpload', data=body,
            headers={'Content-Type': 'multipart/form-data; boundary=' + boundary})
        try:
            response = session.opener.open(request, timeout=20)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            session.requests += 1
            return response.status, urllib.parse.urlsplit(response.url).path, response.read()

    def upload(filename, content):
        status, final, body = multipart(filename, content)
        result = json.loads(body)
        require(status == 200 and final == '/MediaManager/AjaxUpload' and result.get('ResponseCode') == 1, filename + ' real upload succeeds')
        url = result.get('Extend') or ''
        prefix = 'http://localhost:9100/ticket-local/'
        require(re.fullmatch(re.escape(prefix) + r'Ticket/CMS-Editor/[0-9a-f]{32}\.(png|jpg|jpeg)', url) is not None, 'CDN supplies a generated local object identity')
        key = url[len(prefix):]
        require(key not in baseline_objects and key not in uploads, 'Object cleanup ownership is new to this run')
        uploads.append(key)
        save()
        status, normalized = storage.request('GET', key)
        signature = b'\x89PNG' if filename.lower().endswith('.png') else b'\xff\xd8'
        require(status == 200 and normalized.startswith(signature), 'Normalized uploaded bytes exist in local storage')
        return key

    list_data = {'Prefix': 'Ticket/CMS-Editor/', 'MaxKeys': 0, 'Recursive': 'true', 'PageIndex': 1, 'PageSize': 2}
    save()
    try:
        status, png = storage.request('GET', 'Ticket/Banner/local-placeholder.png')
        require(status == 200 and png.startswith(b'\x89PNG'), 'Source PNG fixture exists without seeding')
        admin.login(credentials['admin_username'], credentials['admin_password'])
        admin.open_page('SystemManage/NewsManage')
        status, final, body = admin.request(5610, 'MediaManager/GetManagerModal')
        require(status == 200 and final == '/MediaManager/GetManagerModal' and b'canDelete: false' in body, 'Actual modal retains DEC-A13 protection')
        require(b'.jpg,.jpeg,.png,image/jpeg,image/png' in body and b'20 MB' in body, 'Actual modal advertises supported formats and limit')
        # DOM behavior is verified separately in the JS harness; this checks rendered Razor syntax.
        script = re.search(rb'<script>([\s\S]*?)</script>', body)
        require(script is not None, 'Actual modal includes its library script')
        (local_db.ROOT.parent / '.runtime' / 'med02-rendered-library.js').write_bytes(script[1])

        for filename, content, folder in [('bad.png', b'not-an-image', 'CMS-Editor'), ('wrong.jpg', png, 'CMS-Editor'),
                                          ('script.svg', b'<svg/>', 'CMS-Editor'), ('empty.png', b'', 'CMS-Editor'),
                                          ('large.png', b'x' * (20 * 1024 * 1024 + 1), 'CMS-Editor'), ('valid.png', png, '../CMS-Editor')]:
            status, _, body = multipart(filename, content, folder=folder)
            require(status in (200, 400, 413) and (status != 200 or json.loads(body).get('ResponseCode', 0) < 0), 'Server rejects invalid content, extension, size or folder before storage')
        require(inventory() == baseline_objects, 'Rejected uploads create no object')
        for filename, content in [('same-name.PNG', png), ('same-name.jpg', JPEG), ('same-name.jpeg', JPEG), ('same-name.PNG', png)]:
            upload(filename, content)
        current = inventory()
        expected_keys = {key for key in current if key.startswith('Ticket/CMS-Editor/')}
        first = post('MediaManager/AjaxGetList', list_data)
        require(first.get('Status') is True and first.get('ResponseCode') == 1, 'Library returns the existing success envelope')
        first_data = first.get('Data') or {}
        total, pages = first_data['TotalCount'], first_data['TotalPages']
        require(total == len(expected_keys) and pages == math.ceil(total / 2) and pages <= 500, 'Library count/pages match current storage with bounded page walk')
        seen, timestamps = [], []
        for page in range(1, pages + 1):
            data = first_data if page == 1 else post('MediaManager/AjaxGetList', dict(list_data, PageIndex=page))['Data']
            require(data['PageIndex'] == page and data['PageSize'] == 2 and data['TotalCount'] == total, 'Page metadata remains consistent')
            for item in data['Items']:
                seen.append(item['ObjectName'])
                require(not item['IsDir'] and item['Url'] == 'http://localhost:9100/ticket-local/' + item['ObjectName'], 'Library URL maps to the correct storage object')
                if item.get('LastModified'):
                    timestamps.append(datetime.datetime.fromisoformat(item['LastModified'].replace('Z', '+00:00')))
        require(len(seen) == len(set(seen)) == total and set(seen) == expected_keys, 'Page walk has no duplicates, omissions or extra objects')
        require(timestamps == sorted(timestamps, reverse=True), 'Newest images appear first')
        require(set(uploads).issubset(seen), 'Reloaded library includes all new uploads with duplicate filenames')
        for page_index, size, expected_page, expected_size in [(0, 0, 1, 20), (1, 999, 1, 100), (pages + 1, 2, pages + 1, 2)]:
            data = post('MediaManager/AjaxGetList', dict(list_data, PageIndex=page_index, PageSize=size))['Data']
            require(data['PageIndex'] == expected_page and data['PageSize'] == expected_size and data['TotalCount'] == total, 'Page defaults, size cap and beyond-last metadata follow backend contract')
            if page_index == pages + 1:
                require(data['Items'] == [], 'Beyond-last page has no items')
        require(admin.request(5610, 'MediaManager/AjaxGetList', dict(list_data, Prefix='Ticket/Banner/'))[0] == 400, 'Library cannot list another media folder')
        require(anonymous.request(5610, 'MediaManager/AjaxGetList', list_data)[1] == '/Account/FormLogin', 'Anonymous listing requires authentication')
        require(multipart('anonymous.png', png, anonymous)[1] == '/Account/FormLogin', 'Anonymous upload requires authentication')

        admin.open_page('Home/ManagerUser')
        password = 'Aa1!' + secrets.token_hex(18)
        require(post('Home/SaveDataUser', {'Username': run, 'FullName': run, 'Email': run + '@example.invalid',
            'Password': password, 'ConfirmPassword': password, 'Status': 'true', 'IsAdministrator': 'false'}).get('ResponseCode') == 1, 'Create owned staff without content grants')
        staff_id = int(query("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';"))
        staff.login(run, password)
        require(staff.request(5610, 'MediaManager/AjaxGetList', list_data)[1] == '/forbidden', 'Staff without read grant cannot list images')
        require(multipart('denied.png', png, staff)[1] == '/forbidden', 'Staff without write grant cannot upload')
        function_id = int(query("SELECT FunctionID FROM cms_admin_local.AdminFunctions WHERE ActionName='NewsManage';"))
        grant = {'UserId': staff_id, 'ListAddGrant[0].FunctionId': function_id, 'ListAddGrant[0].IsGrant': 'true',
                 'ListAddGrant[0].IsInsert': 'false', 'ListAddGrant[0].IsUpdate': 'false', 'ListAddGrant[0].IsDelete': 'false'}
        require(post('Home/SaveGrantUser', grant).get('ResponseCode') == 1, 'Grant read only to run-owned staff')
        require(post('MediaManager/AjaxGetList', list_data, staff).get('ResponseCode') == 1, 'Read-only staff can browse library')
        require(multipart('read-only.png', png, staff)[1] == '/forbidden', 'Read-only grant does not permit upload')
        require(post('Home/SaveGrantUser', {'UserId': staff_id}).get('ResponseCode') == 1, 'Revoke run-owned staff grant')
        require(staff.request(5610, 'MediaManager/AjaxGetList', list_data)[1] == '/forbidden', 'Revoked session immediately loses library access')
        require(inventory() == current, 'Permission denials and read requests do not mutate storage')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        local_db.verify_instance()
        owned_users = query("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';").splitlines()
        for identifier in owned_users:
            require(identifier.isdigit() and int(identifier) > maximum_user, 'Staff cleanup verifies new run identity')
            query('DELETE FROM cms_admin_local.AdminUserFunctionRights WHERE UserID=' + identifier + '; DELETE FROM cms_admin_local.AdminUsers WHERE UserID=' + identifier + " AND Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';")
        require(query("SELECT COUNT(*) FROM cms_admin_local.AdminUsers WHERE Username='" + run + "';") == '0', 'Run-owned staff and rights are absent after cleanup')
        columns = [line.split('\t') for line in query("SELECT TABLE_NAME,COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND DATA_TYPE IN ('char','varchar','text','mediumtext','longtext','json');").splitlines()]
        for key in uploads:
            url = 'http://localhost:9100/ticket-local/' + key
            references = int(query('SELECT ' + '+'.join('(SELECT COUNT(*) FROM ticket_local.`' + table + '` WHERE CAST(`' + column + "` AS CHAR) LIKE '%" + url + "%')" for table, column in columns) + ';'))
            require(key not in baseline_objects and references == 0, 'Physical cleanup requires new object identity and no business reference')
            status, _ = storage.request('DELETE', key)
            require(status in (200, 204) and storage.request('GET', key)[0] == 404, 'Exact run-owned object cleanup is verified')
        final_objects = inventory()
        preserved = final_objects == baseline_objects and rights_snapshot() == baseline_rights
        clean = not (set(final_objects) - set(baseline_objects))
        report.update({'existing_objects_and_rights_preserved': preserved, 'fixtures_cleaned': clean,
                       'requests': admin.requests + staff.requests + anonymous.requests})
        if not preserved:
            report['result'] = 'FAIL'
        save()
        print(json.dumps({key: report.get(key) for key in ('result', 'failed_check', 'requests', 'fixtures_cleaned', 'existing_objects_and_rights_preserved')} | {'checks': len(checks)}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
