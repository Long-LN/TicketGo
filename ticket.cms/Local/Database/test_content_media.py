"""MED-01 managed media through local CMS/CDN/Redis with exact run-owned cleanup.

No successful write targets existing user content. Existing storage and SiteServices
are hashed before/after. Recovery fault injection belongs to MediaLifecycleChecks.
"""

import datetime
import hashlib
import json
import re
import socket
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


def redis(*args):
    with socket.create_connection(('127.0.0.1', 6480), timeout=5) as connection:
        encoded = [str(arg).encode() for arg in args]
        connection.sendall(b'*' + str(len(encoded)).encode() + b'\r\n' + b''.join(
            b'$' + str(len(arg)).encode() + b'\r\n' + arg + b'\r\n' for arg in encoded))
        with connection.makefile('rb') as response:
            line = response.readline()
            if line.startswith(b'$'):
                size = int(line[1:])
                return None if size == -1 else response.read(size).decode()
            if line.startswith(b':'):
                return int(line[1:])
            raise RuntimeError('Unexpected local Redis response.')


def main():
    local_db.verify_instance()
    credentials = local_db.load_credentials()
    query = local_db.mysql_query
    storage = LocalS3()
    run = 'media-' + uuid.uuid4().hex
    admin, anonymous = CmsSession(), CmsSession()
    uploads, names, checks = {}, [], []
    report = {'result': 'IN_PROGRESS', 'fixture_run': run, 'checks': checks, 'uploads': uploads}

    def require(condition, label):
        if not condition:
            raise RuntimeError(label)
        checks.append(label)

    def save():
        report['updated_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        encoded = json.dumps(report, indent=2) + '\n'
        (local_db.RUNTIME / 'content-media.json').write_text(encoded, encoding='utf-8')
        (local_db.RUNTIME / ('content-media-' + run + '.json')).write_text(encoded, encoding='utf-8')

    def inventory():
        objects, marker = {}, ''
        while True:
            status, content = storage.request('GET', query='list-type=2' + ('&continuation-token=' + urllib.parse.quote(marker, safe='') if marker else ''))
            require(status == 200, 'Read local object inventory')
            root = ET.fromstring(content)
            for item in root.findall('{*}Contents'):
                objects[item.findtext('{*}Key')] = [item.findtext('{*}ETag'), item.findtext('{*}Size')]
            if root.findtext('{*}IsTruncated') != 'true':
                return objects
            marker = root.findtext('{*}NextContinuationToken')
            require(bool(marker), 'Object inventory pagination is bounded')

    maximum = int(query('SELECT COALESCE(MAX(ServiceId),0) FROM ticket_local.SiteServices;'))

    def rows_snapshot():
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='SiteServices' ORDER BY ORDINAL_POSITION;").splitlines()
        result = query('SELECT JSON_ARRAY(' + ','.join('`' + col + '`' for col in columns) + ') FROM ticket_local.SiteServices WHERE ServiceId<=' + str(maximum) + ' ORDER BY ServiceId;')
        return hashlib.sha256(result.encode()).hexdigest()

    baseline_objects = inventory()
    baseline_rows = rows_snapshot()

    def post(path, data, session=admin, csrf=True):
        status, final, content = session.request(5610, path, data, json_body=True, csrf=csrf)
        require(status == 200 and final == '/' + path, path + ' retains authenticated route')
        return json.loads(content)

    def multipart(folder, data, filename='fixture.png', csrf=True):
        boundary = 'boundary' + uuid.uuid4().hex
        body = ('--' + boundary + '\r\nContent-Disposition: form-data; name="FilePath"\r\n\r\n' + folder + '\r\n--' + boundary
                + '\r\nContent-Disposition: form-data; name="File"; filename="' + filename + '"\r\nContent-Type: image/png\r\n\r\n').encode() + data + ('\r\n--' + boundary + '--\r\n').encode()
        headers = {'Content-Type': 'multipart/form-data; boundary=' + boundary}
        if csrf:
            headers['X-CSRF-TOKEN'] = admin.csrf
        request = urllib.request.Request('http://localhost:5610/ContentMedia/Upload', data=body, headers=headers)
        try:
            response = admin.opener.open(request, timeout=15)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            admin.requests += 1
            content = response.read()
            return response.status, json.loads(content) if response.status == 200 else None

    def upload(folder):
        status, result = multipart(folder, image)
        require(status == 200 and result.get('ResponseCode') == 1, folder + ' uploads real image through CMS/CDN')
        url = result.get('Extend') or ''
        require(re.fullmatch(re.escape(MEDIA_ROOT + folder + '/') + r'[0-9a-f]{32}\.png', url) is not None, 'Upload returns server-generated object identity')
        key = 'Ticket/' + url[len(MEDIA_ROOT):]
        require(key not in baseline_objects and url not in uploads, 'Uploaded object is new and belongs to this run')
        uploads[url] = {'key': key, 'folder': folder}
        save()
        status, body = storage.request('GET', key)
        require(status == 200 and body.startswith(b'\x89PNG'), 'New object exists in local storage')
        return url

    def discard(url, folder=None):
        return post('ContentMedia/Discard', {'FullPath': url, 'FilePath': folder or uploads[url]['folder']})

    def media_state(url):
        key = 'Ticket:ContentMedia:v1:' + hashlib.sha256(url.encode()).hexdigest().upper()
        value = redis('GET', key)
        return json.loads(value) if value else None

    def service_row(identifier):
        return json.loads(query("SELECT JSON_OBJECT('Icon',Icon,'Title',Title,'IsDeleted',IsDeleted,'CreatedBy',CreatedBy) FROM ticket_local.SiteServices WHERE ServiceId=" + str(identifier) + ';'))

    def insert_service(url, suffix):
        name = run + suffix
        names.append(name)
        save()
        data = {'Title': name, 'Description': run, 'Content': run, 'DetailContent': '<p>' + run + '</p>',
                'Icon': url, 'ActionType': 'LINK_URL', 'LinkCta': '/about', 'HasRegister': False}
        result = post('SiteService/Insert', data)
        require(result.get('ResponseCode') == 1, 'Create run-owned service using uploaded image')
        identifier = int(query("SELECT ServiceId FROM ticket_local.SiteServices WHERE Title='" + name + "' AND CreatedBy='" + credentials['admin_username'] + "';"))
        require(service_row(identifier)['Icon'] == url, 'Saved service points at the correct uploaded image')
        return identifier, data

    save()
    try:
        status, image = storage.request('GET', 'Ticket/Banner/local-placeholder.png')
        require(status == 200 and image.startswith(b'\x89PNG'), 'Read source fixture image without modifying it')
        admin.login(credentials['admin_username'], credentials['admin_password'])
        admin.open_page('SiteService/SiteServiceManage')
        require(multipart('SiteService', image, csrf=False)[0] == 400, 'Upload requires antiforgery token')
        for folder, data, filename in [('Invalid', image, 'fixture.png'), ('SiteService', b'not-an-image', 'fixture.png'), ('SiteService', image, 'fixture.exe'), ('SiteService', b'', 'fixture.png')]:
            status, result = multipart(folder, data, filename)
            require(status in (200, 400) and (status != 200 or result.get('ResponseCode', 0) < 0), 'Invalid folder/content/extension/empty upload is rejected')
        require(inventory() == baseline_objects, 'Rejected uploads create no objects')

        for folder in ('Banner', 'BusinessSector', 'SiteService'):
            url = upload(folder)
            require(media_state(url) == {'Owner': credentials['admin_username'], 'State': 'Pending'}, 'Registration records session owner and Pending state')
            require(discard(url, 'Banner' if folder != 'Banner' else 'SiteService').get('ResponseCode', 0) < 0, 'Wrong-folder discard is rejected')
            require(storage.request('GET', uploads[url]['key'])[0] == 200, 'Rejected discard preserves object')
            require(discard(url).get('ResponseCode') == 1 and storage.request('GET', uploads[url]['key'])[0] == 404, 'Owned pending discard physically deletes only new object')
            require(discard(url).get('ResponseCode') == 1 and media_state(url)['State'] == 'Deleted', 'Discard retry is idempotent')

        original, replacement = upload('SiteService'), upload('SiteService')
        first, first_data = insert_service(original, '-first')
        second, _ = insert_service(original, '-second')
        require(media_state(original)['State'] == 'Protected', 'Save protects a shared image before DB mutation')
        require(discard(original).get('ResponseCode', 0) < 0 and storage.request('GET', uploads[original]['key'])[0] == 200, 'Discard cannot delete saved shared image')
        update = dict(first_data, ServiceId=first, Icon=replacement)
        require(post('SiteService/Update', update).get('ResponseCode') == 1 and service_row(first)['Icon'] == replacement, 'Replace image and read back DB')
        require(service_row(second)['Icon'] == original and storage.request('GET', uploads[original]['key'])[0] == 200, 'Replacement preserves old image still used by another service')
        require(discard(replacement).get('ResponseCode', 0) < 0 and media_state(replacement)['State'] == 'Protected', 'Replacement image is permanently protected')
        require(post('SiteService/Delete', {'ServiceId': first}).get('ResponseCode') == 1 and service_row(first)['IsDeleted'], 'Soft-delete run-owned service')
        require(storage.request('GET', uploads[replacement]['key'])[0] == 200, 'Content deletion retains media for references and uncertain saves')
        require(discard(original).get('ResponseCode', 0) < 0 and service_row(second)['Icon'] == original, 'Deleting one service preserves another service reference')
        status, _, content = admin.request(5610, 'MediaManager/AjaxDelete', {'FullPath': original})
        require(status == 200 and json.loads(content).get('ResponseCode', 0) < 0, 'Generic media manager cannot bypass managed-folder protection')
        require(post('ContentMedia/Recover', {'FilePath': 'SiteService', 'Receipt': 'forged'}).get('ResponseCode', 0) < 0, 'Forged recovery receipt is rejected')
        require(admin.request(5610, 'ContentMedia/Discard', {'FullPath': original, 'FilePath': 'SiteService'}, json_body=True, csrf=False)[0] == 400, 'Discard requires antiforgery token')
        require(anonymous.request(5610, 'ContentMedia/Discard', {'FullPath': original, 'FilePath': 'SiteService'}, json_body=True)[1] == '/Account/FormLogin', 'Anonymous discard requires login')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        local_db.verify_instance()
        # Reconcile by exact generated title/creator even if a create response was lost.
        for name in names:
            require(name.startswith(run), 'Fixture title belongs to current run')
            query("DELETE FROM ticket_local.SiteServices WHERE Title='" + name + "' AND CreatedBy='" + credentials['admin_username'] + "';")
            require(query("SELECT COUNT(*) FROM ticket_local.SiteServices WHERE Title='" + name + "';") == '0', 'Run-owned service row is absent after cleanup')
        # Check every text column before physical cleanup in case another row now references an owned URL.
        columns = [line.split('\t') for line in query("SELECT TABLE_NAME,COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND DATA_TYPE IN ('char','varchar','text','mediumtext','longtext','json');").splitlines()]
        for url, item in uploads.items():
            references = int(query('SELECT ' + '+'.join('(SELECT COUNT(*) FROM ticket_local.`' + table + '` WHERE CAST(`' + column + "` AS CHAR) LIKE '%" + url + "%')" for table, column in columns) + ';'))
            require(references == 0, 'Owned object has no remaining business references before cleanup')
            status, _ = storage.request('DELETE', item['key'])
            require(status in (200, 204) and storage.request('GET', item['key'])[0] == 404, 'Cleanup verifies absence of exact newly uploaded object')
            key = 'Ticket:ContentMedia:v1:' + hashlib.sha256(url.encode()).hexdigest().upper()
            current = redis('GET', key)
            if current:
                require(json.loads(current).get('Owner') == credentials['admin_username'], 'Owned Redis key retains expected actor before cleanup')
                require(redis('EVAL', "if redis.call('GET',KEYS[1])==ARGV[1] then return redis.call('DEL',KEYS[1]) else return 0 end", 1, key, current) == 1, 'Cleanup removes only unchanged run-owned Redis key')
            require(redis('GET', key) is None, 'Run-owned Redis state is absent after cleanup')
        preserved = rows_snapshot() == baseline_rows and inventory() == baseline_objects
        report.update({'existing_data_and_media_preserved': preserved, 'fixtures_cleaned': True, 'requests': admin.requests + anonymous.requests})
        if not preserved:
            report['result'] = 'FAIL'
        save()
        print(json.dumps({key: report.get(key) for key in ('result', 'failed_check', 'requests', 'fixtures_cleaned', 'existing_data_and_media_preserved')} | {'checks': len(checks)}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
