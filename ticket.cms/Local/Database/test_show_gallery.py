"""Local show/gallery acceptance. Only UUID-owned shows and returned image identities are cleaned."""

import datetime
import hashlib
import html
import json
import re
import subprocess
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

MEDIA_ROOT = 'http://localhost:9100/ticket-local/Ticket/'


def main():
    local_db.verify_instance()
    credentials = local_db.load_credentials()
    query, storage = local_db.mysql_query, LocalS3()
    run = 'gal' + uuid.uuid4().hex
    admin, anonymous = CmsSession(), CmsSession()
    checks, objects, codes = [], {}, []
    maximum = int(query('SELECT COALESCE(MAX(ShowID),0) FROM ticket_local.Shows;'))
    report = {'result': 'IN_PROGRESS', 'fixture_run': run, 'checks': checks, 'objects': objects, 'codes': codes}

    def require(condition, label):
        if not condition:
            raise RuntimeError(label)
        checks.append(label)

    def save():
        report['updated_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        encoded = json.dumps(report, indent=2) + '\n'
        for name in ['show-gallery.json', 'show-gallery-' + run + '.json']:
            (local_db.RUNTIME / name).write_text(encoded, encoding='utf-8')

    def inventory():
        result, marker = {}, ''
        while True:
            status, content = storage.request('GET', query='list-type=2' + ('&continuation-token=' + urllib.parse.quote(marker, safe='') if marker else ''))
            require(status == 200, 'Read local object inventory')
            root = ET.fromstring(content)
            for item in root.findall('{*}Contents'):
                result[item.findtext('{*}Key')] = [item.findtext('{*}ETag'), item.findtext('{*}Size')]
            if root.findtext('{*}IsTruncated') != 'true':
                return result
            marker = root.findtext('{*}NextContinuationToken')
            require(bool(marker), 'Inventory pagination has a continuation token')

    def snapshot():
        rows = []
        for table, predicate in [('Shows', 'ShowID<=' + str(maximum)),
                                 ('ShowGallery', 'ShowID<=' + str(maximum)),
                                 ('ShowCategoryMapping', 'ShowID<=' + str(maximum))]:
            columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
            rows.append(query('SELECT JSON_ARRAY(' + ','.join('`' + c + '`' for c in columns) + ') FROM ticket_local.' + table + ' WHERE ' + predicate + ' ORDER BY ' + ','.join('`' + c + '`' for c in columns) + ';'))
        return hashlib.sha256('\n'.join(rows).encode()).hexdigest()

    baseline_objects, baseline_rows = inventory(), snapshot()

    def row(identifier):
        return json.loads(query("SELECT JSON_OBJECT('ShowCode',ShowCode,'ShowName',ShowName,'AvatarUrl',AvatarUrl,'PosterUrl',PosterUrl,'IsDeleted',IsDeleted,'CreatedBy',CreatedBy) FROM ticket_local.Shows WHERE ShowID=" + str(identifier) + ';'))

    def gallery(identifier):
        return [json.loads(line) for line in query("SELECT JSON_OBJECT('ImageUrl',ImageUrl,'SortOrder',SortOrder) FROM ticket_local.ShowGallery WHERE ShowID=" + str(identifier) + ' ORDER BY SortOrder,GalleryID;').splitlines()]

    def register(identifier):
        state = row(identifier)
        require(identifier > maximum and state['ShowCode'] in codes and state['CreatedBy'] == credentials['admin_username'], 'Fixture identity and creator match this run')
        for url in [state['AvatarUrl'], state['PosterUrl']] + [item['ImageUrl'] for item in gallery(identifier)]:
            if not url:
                continue
            key = 'Ticket/' + url.removeprefix(MEDIA_ROOT)
            if key in objects:
                continue
            require(any(re.fullmatch(re.escape(MEDIA_ROOT + 'Shows/' + code + '/') + r'[0-9a-f]{32}\.png', url) for code in codes), 'Only server-returned UUID PNGs in owned folders are tracked')
            require(key not in baseline_objects, 'Tracked object did not exist before this run')
            objects[key] = url
        save()

    def post(path, fields, files=(), session=admin, csrf=True):
        boundary = 'boundary' + uuid.uuid4().hex
        parts = []
        for name, value in fields.items():
            for item in value if isinstance(value, list) else [value]:
                parts.append(('--' + boundary + '\r\nContent-Disposition: form-data; name="' + name + '"\r\n\r\n' + str(item) + '\r\n').encode())
        for name, filename, content in files:
            parts.append(('--' + boundary + '\r\nContent-Disposition: form-data; name="' + name + '"; filename="' + filename + '"\r\nContent-Type: image/png\r\n\r\n').encode() + content + b'\r\n')
        parts.append(('--' + boundary + '--\r\n').encode())
        headers = {'Content-Type': 'multipart/form-data; boundary=' + boundary}
        if csrf and session.csrf:
            headers['X-CSRF-TOKEN'] = session.csrf
        request = urllib.request.Request('http://localhost:5610/' + path, data=b''.join(parts), headers=headers)
        try:
            response = session.opener.open(request, timeout=40)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            session.requests += 1
            body = response.read()
            return response.status, urllib.parse.urlsplit(response.url).path, json.loads(body) if response.status == 200 and response.headers.get('Content-Type', '').startswith('application/json') else None

    def successful(path, fields, files=()):
        status, route, response = post(path, fields, files)
        require(status == 200 and route == '/' + path and response and response.get('ResponseCode') == 1, path + ' succeeds with authenticated route and business code')
        return response

    def create(suffix, files=(), urls=None):
        code = run + suffix
        codes.append(code)
        save()
        fields = {'ShowCode': code, 'ShowName': code, 'CategoryIdsJson': [1], 'Status': 'DRAFT'}
        if urls is not None:
            fields['GalleryUrlsJson'] = urls
        successful('Show/InsertShow', fields, files)
        identifier = int(query("SELECT ShowID FROM ticket_local.Shows WHERE ShowCode='" + code + "' AND CreatedBy='" + credentials['admin_username'] + "';"))
        register(identifier)
        return identifier

    def update(identifier, changed=False, urls=None, files=(), **extra):
        state = row(identifier)
        fields = {'ShowID': identifier, 'ShowCode': state['ShowCode'], 'ShowName': state['ShowName'], 'Status': 'DRAFT',
                  'AvatarUrl': state['AvatarUrl'] or '', 'CategoriesChanged': 'false', 'GalleryChanged': str(changed).lower()}
        if urls is not None:
            fields['GalleryUrlsJson'] = urls
        fields.update(extra)
        successful('Show/UpdateShow', fields, files)
        register(identifier)

    def rendered(identifier):
        status, route, content = admin.request(5610, 'Show/ShowEdit?ShowID=' + str(identifier))
        require(status == 200 and route == '/Show/ShowEdit', 'Reload fixture edit form')
        return [html.unescape(url) for url in re.findall(r'data-gallery-url="([^"]*)"', content.decode())]

    save()
    try:
        status, image = storage.request('GET', 'Ticket/Banner/local-placeholder.png')
        require(status == 200 and image.startswith(b'\x89PNG'), 'Read local source image without changing it')
        admin.login(credentials['admin_username'], credentials['admin_password'])
        admin.open_page('Show/ShowManager')
        fields = {'ShowCode': run, 'ShowName': run, 'CategoryIdsJson': [1]}
        require(post('Show/InsertShow', fields, csrf=False)[0] == 400, 'Show save requires antiforgery token')
        require(post('Show/InsertShow', fields, session=anonymous)[1] == '/Account/FormLogin', 'Anonymous cannot create a show')
        first = create('a', [('AvatarImage', 'avatar.png', image), ('PosterImage', 'poster.png', image),
                              ('PostersImage', 'one.png', image), ('PostersImage', 'two.png', image)])
        initial, state = gallery(first), row(first)
        urls = [item['ImageUrl'] for item in initial]
        require([item['SortOrder'] for item in initial] == [1, 2] and len(set(urls + [state['AvatarUrl'], state['PosterUrl']])) == 4, 'Avatar/poster/gallery have distinct identities and contiguous gallery order')
        require(rendered(first) == urls, 'Gallery order survives rendered edit reload')
        if '--browser' in sys.argv:
            browser = subprocess.run(['node', str(local_db.ROOT.parent / 'Browser' / 'check-content-editors.cjs'), str(first), row(first)['ShowCode']], capture_output=True, text=True, timeout=150)
            summary = json.loads(browser.stdout.strip().splitlines()[-1]) if browser.stdout.strip() else {}
            require(browser.returncode == 0 and summary.get('result') == 'PASS', 'Browser content/gallery checks pass on exact run-owned show')
            require([item['ImageUrl'] for item in gallery(first)] == urls[1:], 'Browser save removed only the intended fixture gallery link in DB')
            report['browser'] = summary
            update(first, changed=True, urls=urls)
        for key in objects:
            status, content = storage.request('GET', key)
            require(status == 200 and content.startswith(b'\x89PNG'), 'Saved image bytes exist in local storage')
        update(first)
        require(gallery(first) == initial and row(first)['PosterUrl'] == state['PosterUrl'], 'Omitted gallery preserves rows/order/identities and unchanged poster')
        update(first, changed=True, urls=urls[::-1])
        require([item['ImageUrl'] for item in gallery(first)] == urls[::-1] and rendered(first) == urls[::-1], 'Explicit gallery reorder persists through DB and form reload')
        before = gallery(first)
        status, route, response = post('Show/UpdateShow', dict(fields, ShowID=first, ShowCode=row(first)['ShowCode'], GalleryChanged='true', GalleryUrlsJson=['javascript:alert(1)']))
        require(status == 200 and response and response.get('ResponseCode', 0) < 0 and gallery(first) == before, 'Invalid gallery URL is rejected without changing persisted gallery')
        before_objects = inventory()
        status, route, response = post('Show/InsertShow', dict(fields, ShowCode=row(first)['ShowCode']), [('AvatarImage', 'rollback.png', image)])
        require(status == 200 and response and response.get('ResponseCode', 0) < 0, 'Duplicate show code fails after uploading a new image')
        require(inventory() == before_objects and gallery(first) == before, 'Confirmed failed save reclaims only the new upload and preserves saved gallery')
        update(first, changed=True, urls=urls[::-1], files=[('PostersImage', 'three.png', image)])
        expanded = [item['ImageUrl'] for item in gallery(first)]
        require(len(expanded) == 3 and expanded[:2] == urls[::-1] and rendered(first) == expanded, 'New upload appends after retained ordered gallery URLs')
        second = create('b', urls=[expanded[0]])
        require(rendered(second) == [expanded[0]], 'Second run-owned show reuses the first show image')
        update(first, changed=True, urls=[])
        require(gallery(first) == [] and rendered(first) == [], 'Explicit empty gallery clears DB and rendered gallery')
        require([item['ImageUrl'] for item in gallery(second)] == [expanded[0]], 'Clearing first gallery preserves second show reference')
        shared_key = 'Ticket/' + expanded[0].removeprefix(MEDIA_ROOT)
        require(storage.request('GET', shared_key)[0] == 200, 'Clearing first gallery preserves image bytes used by the second show')
        third = create('c', urls=[state['AvatarUrl']])
        require(rendered(third) == [state['AvatarUrl']], 'Third run-owned show reuses the first show avatar')
        successful('Show/DeleteShow', {'ShowID': first})
        require(row(first)['IsDeleted'] == 1 and storage.request('GET', shared_key)[0] == 200, 'Soft-delete preserves shared image bytes')
        avatar_key = 'Ticket/' + state['AvatarUrl'].removeprefix(MEDIA_ROOT)
        require(storage.request('GET', avatar_key)[0] == 200 and [item['ImageUrl'] for item in gallery(third)] == [state['AvatarUrl']], 'Deleting first show preserves its avatar bytes referenced by third show gallery')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        try:
            local_db.verify_instance()
            for code in codes:
                matches = query("SELECT ShowID FROM ticket_local.Shows WHERE ShowCode='" + code + "' AND CreatedBy='" + credentials['admin_username'] + "';").splitlines()
                for identifier in matches:
                    require(identifier.isdigit() and int(identifier) > maximum, 'Cleanup verifies exact new show identity')
                    require(query('SELECT COUNT(*) FROM ticket_local.ShowSchedules WHERE ShowID=' + identifier + ';') == '0', 'Run-owned show has no schedules before cleanup')
                    query('START TRANSACTION; DELETE FROM ticket_local.ShowGallery WHERE ShowID=' + identifier + '; DELETE FROM ticket_local.ShowCategoryMapping WHERE ShowID=' + identifier + '; DELETE FROM ticket_local.Shows WHERE ShowID=' + identifier + " AND ShowCode='" + code + "' AND CreatedBy='" + credentials['admin_username'] + "'; COMMIT;")
                require(query("SELECT COUNT(*) FROM ticket_local.Shows WHERE ShowCode='" + code + "';") == '0', 'Run-owned show is absent after cleanup')
            columns = [line.split('\t') for line in query("SELECT TABLE_NAME,COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND DATA_TYPE IN ('char','varchar','text','mediumtext','longtext','json');").splitlines()]
            for key, url in objects.items():
                references = int(query('SELECT ' + '+'.join('(SELECT COUNT(*) FROM ticket_local.`' + table + '` WHERE CAST(`' + column + "` AS CHAR) LIKE '%" + url + "%')" for table, column in columns) + ';'))
                require(key not in baseline_objects and references == 0, 'Exact new object has no business references before fixture cleanup')
                status, _ = storage.request('DELETE', key)
                require(status in (200, 204, 404) and storage.request('GET', key)[0] == 404, 'Owned object cleanup has verified 404 readback')
            final_objects = inventory()
            report['existing_data_and_media_preserved'] = snapshot() == baseline_rows and final_objects == baseline_objects
            report['fixtures_cleaned'] = not (set(final_objects) - set(baseline_objects))
            if not report['existing_data_and_media_preserved'] or not report['fixtures_cleaned']:
                report['result'] = 'FAIL'
        except Exception as error:
            report['result'] = 'FAIL'
            report['cleanup_error'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
        report['requests'] = admin.requests + anonymous.requests
        save()
        print(json.dumps({key: report.get(key) for key in ['result', 'failed_check', 'cleanup_error', 'requests', 'fixtures_cleaned', 'existing_data_and_media_preserved']} | {'checks': len(checks)}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
