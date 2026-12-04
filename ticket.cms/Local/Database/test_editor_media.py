"""Probe reference safety of generic editor deletes using only new UUID fixtures."""

import datetime
import hashlib
import json
import re
import sys
import urllib.error
import urllib.request
import uuid
import xml.etree.ElementTree as ET

from content_acceptance import CmsSession
import local_db

sys.path.insert(0, str(local_db.ROOT.parent))
from local_services import LocalS3


def main():
    local_db.verify_instance()
    credentials, storage, cms = local_db.load_credentials(), LocalS3(), CmsSession()
    query, run = local_db.mysql_query, 'editor-' + uuid.uuid4().hex
    checks, urls = [], []
    report = {'result': 'IN_PROGRESS', 'fixture_run': run, 'checks': checks, 'probes': []}
    owned_category = 0

    def require(condition, label):
        if not condition:
            raise RuntimeError(label)
        checks.append(label)

    def save():
        report['updated_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        encoded = json.dumps(report, indent=2) + '\n'
        (local_db.RUNTIME / 'editor-media.json').write_text(encoded, encoding='utf-8')
        (local_db.RUNTIME / ('editor-media-' + run + '.json')).write_text(encoded, encoding='utf-8')

    def post(path, data):
        status, final, body = cms.request(5610, path, data)
        require(status == 200 and final == '/' + path, path + ' retains session route')
        return json.loads(body)

    def snapshot(table, identifier, maximum):
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
        value = query('SELECT JSON_ARRAY(' + ','.join('`' + col + '`' for col in columns) + ') FROM ticket_local.' + table + ' WHERE ' + identifier + '<=' + str(maximum) + ' ORDER BY ' + identifier + ';')
        return hashlib.sha256(value.encode()).hexdigest()

    maxima = {table: int(query('SELECT COALESCE(MAX(' + identifier + '),0) FROM ticket_local.' + table + ';')) for table, identifier in [('NewsArticles', 'ArticleID'), ('NewsCategories', 'CategoryID')]}
    baselines = {table: snapshot(table, identifier, maxima[table]) for table, identifier in [('NewsArticles', 'ArticleID'), ('NewsCategories', 'CategoryID')]}
    status, body = storage.request('GET', query='list-type=2')
    require(status == 200, 'Read object identities before new upload')
    inventory = ET.fromstring(body)
    require(inventory.findtext('{*}IsTruncated') != 'true', 'Probe requires complete bounded baseline inventory')
    existing = {item.findtext('{*}Key'): item.findtext('{*}ETag') for item in inventory.findall('{*}Contents')}
    save()
    try:
        status, image = storage.request('GET', 'Ticket/Banner/local-placeholder.png')
        require(status == 200 and image.startswith(b'\x89PNG'), 'Read existing fixture image without writing')
        cms.login(credentials['admin_username'], credentials['admin_password'])
        cms.open_page('SystemManage/NewsCategoryManage')
        require(post('SystemManage/NewsCategory_Insert', {'CategoryName': run, 'IsActive': 'true'}).get('ResponseCode') == 1, 'Create owned category')
        owned_category = int(query("SELECT CategoryID FROM ticket_local.NewsCategories WHERE CategoryName='" + run + "' AND CreatedBy='" + credentials['admin_username'] + "';"))
        cms.open_page('SystemManage/NewsManage')
        status, _, modal = cms.request(5610, 'MediaManager/GetManagerModal')
        require(status == 200 and b'canDelete: false' in modal, 'Rendered local library disables manual deletion')
        require('bảo toàn nội dung'.encode() in modal, 'Library explains why saved images are retained')
        for index, route in enumerate(['MediaManager/AjaxDelete', 'Common/DeleteObject']):
            boundary = 'boundary' + uuid.uuid4().hex
            data = ('--' + boundary + '\r\nContent-Disposition: form-data; name="FilePath"\r\n\r\nCMS-Editor\r\n--' + boundary + '\r\nContent-Disposition: form-data; name="File"; filename="fixture.png"\r\nContent-Type: image/png\r\n\r\n').encode() + image + ('\r\n--' + boundary + '--\r\n').encode()
            request = urllib.request.Request('http://localhost:5610/MediaManager/AjaxUpload', data=data,
                headers={'Content-Type': 'multipart/form-data; boundary=' + boundary, 'X-CSRF-TOKEN': cms.csrf})
            with cms.opener.open(request, timeout=15) as response:
                cms.requests += 1
                result = json.loads(response.read())
            require(result.get('ResponseCode') == 1, 'Upload new editor image through CMS')
            url = result.get('Extend') or ''
            prefix = 'http://localhost:9100/ticket-local/'
            require(re.fullmatch(re.escape(prefix) + r'Ticket/CMS-Editor/[0-9a-f]{32}\.png', url) is not None, 'New upload has generated local editor identity')
            key = url[len(prefix):]
            require(key not in existing, 'Delete probe targets only new object from this run')
            urls.append((url, key))
            save()
            slug = run + '-' + str(index)
            require(post('SystemManage/NewsArticle_Insert', {'Title': slug, 'Description': run, 'Slug': slug, 'CategoryID': owned_category,
                'ThumbnailUrl': url, 'SeoImage': url, 'ContentHTML': '<p>' + run + '</p><img src="' + url + '">',
                'PublishAt': '01/10/2026 10:00:00', 'Status': 'HIDDEN'}).get('ResponseCode') == 1, 'Save owned article referencing editor image')
            before = query("SELECT JSON_ARRAY(ThumbnailUrl,SeoImage,ContentHTML) FROM ticket_local.NewsArticles WHERE Slug='" + slug + "' AND CreatedBy='" + credentials['admin_username'] + "';")
            require(url in before and storage.request('GET', key)[0] == 200, 'DB reference and physical object both exist before delete')
            result = post(route, {'FullPath': url, 'fullPath': url})
            after = query("SELECT JSON_ARRAY(ThumbnailUrl,SeoImage,ContentHTML) FROM ticket_local.NewsArticles WHERE Slug='" + slug + "' AND CreatedBy='" + credentials['admin_username'] + "';")
            preserved = storage.request('GET', key)[0] == 200
            require(after == before, 'Generic delete does not change article reference')
            report['probes'].append({'route': route, 'response_code': result.get('ResponseCode'), 'referenced_object_preserved': preserved, 'article_reference_unchanged': True})
            save()
        report['result'] = 'PASS' if all(item['referenced_object_preserved'] and item['response_code'] < 0 for item in report['probes']) else 'FAIL'
        if report['result'] == 'FAIL':
            report['failed_check'] = 'Generic delete removed a file still referenced by an owned article.'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        local_db.verify_instance()
        # Reconcile exact run slugs/category even when an HTTP response was lost.
        for index in range(2):
            query("DELETE FROM ticket_local.NewsArticles WHERE Slug='" + run + '-' + str(index) + "' AND CreatedBy='" + credentials['admin_username'] + "';")
        query("DELETE FROM ticket_local.NewsCategories WHERE CategoryName='" + run + "' AND CreatedBy='" + credentials['admin_username'] + "';")
        columns = [line.split('\t') for line in query("SELECT TABLE_NAME,COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND DATA_TYPE IN ('char','varchar','text','mediumtext','longtext','json');").splitlines()]
        for url, key in urls:
            count = int(query('SELECT ' + '+'.join('(SELECT COUNT(*) FROM ticket_local.`' + table + '` WHERE CAST(`' + column + "` AS CHAR) LIKE '%" + url + "%')" for table, column in columns) + ';'))
            require(count == 0 and key not in existing, 'Probe cleanup verifies no remaining reference and new identity')
            status, _ = storage.request('DELETE', key)
            require(status in (200, 204) and storage.request('GET', key)[0] == 404, 'Probe object cleanup is verified')
        status, body = storage.request('GET', query='list-type=2')
        after = {item.findtext('{*}Key'): item.findtext('{*}ETag') for item in ET.fromstring(body).findall('{*}Contents')}
        preserved = status == 200 and after == existing and all(snapshot(table, identifier, maxima[table]) == baselines[table] for table, identifier in [('NewsArticles', 'ArticleID'), ('NewsCategories', 'CategoryID')])
        clean = query("SELECT (SELECT COUNT(*) FROM ticket_local.NewsArticles WHERE Slug IN ('" + run + "-0','" + run + "-1'))+(SELECT COUNT(*) FROM ticket_local.NewsCategories WHERE CategoryName='" + run + "');") == '0'
        report.update({'existing_data_and_media_preserved': preserved, 'fixtures_cleaned': clean, 'requests': cms.requests})
        if not preserved or not clean:
            report['result'] = 'FAIL'
        save()
        print(json.dumps({key: report.get(key) for key in ['result', 'failed_check', 'probes', 'requests', 'fixtures_cleaned', 'existing_data_and_media_preserved']} | {'checks': len(checks)}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
