"""Recruitment/CV acceptance on one UUID article and applicant; all transport stays local."""

import datetime
import hashlib
import io
import json
import re
import sys
import urllib.error
import urllib.parse
import urllib.request
import uuid
import xml.etree.ElementTree as ET
import zipfile

from content_acceptance import CmsSession
from test_about_read import NoRedirect
import local_db

sys.path.insert(0, str(local_db.ROOT.parent))
from local_services import LocalS3


def main():
    local_db.verify_instance()
    query, credentials, storage = local_db.mysql_query, local_db.load_credentials(), LocalS3()
    run = 'career-' + uuid.uuid4().hex
    maximum_article = int(query('SELECT COALESCE(MAX(ArticleID),0) FROM ticket_local.NewsArticles;'))
    maximum_form = int(query('SELECT COALESCE(MAX(SubmissionId),0) FROM ticket_local.ContactSubmissions;'))
    maximum_category = int(query('SELECT COALESCE(MAX(CategoryID),0) FROM ticket_local.NewsCategories;'))
    checks, objects = [], {}
    report = {'result': 'IN_PROGRESS', 'fixture_run': run, 'checks': checks}
    admin = CmsSession()
    opener = urllib.request.build_opener(urllib.request.ProxyHandler({}), NoRedirect())
    calls, article_id = 0, 0

    def require(condition, label):
        if not condition:
            raise RuntimeError(label)
        checks.append(label)

    def inventory():
        result, marker = {}, ''
        while True:
            status, body = storage.request('GET', query='list-type=2' + ('&continuation-token=' + urllib.parse.quote(marker, safe='') if marker else ''))
            require(status == 200, 'Read local object inventory')
            root = ET.fromstring(body)
            for item in root.findall('{*}Contents'):
                result[item.findtext('{*}Key')] = [item.findtext('{*}ETag'), item.findtext('{*}Size')]
            if root.findtext('{*}IsTruncated') != 'true':
                return result
            next_marker = root.findtext('{*}NextContinuationToken')
            require(next_marker and next_marker != marker, 'Inventory pagination advances')
            marker = next_marker

    def digest(table, predicate):
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
        rows = query('SELECT JSON_ARRAY(' + ','.join('`' + col + '`' for col in columns) + ') FROM ticket_local.' + table + ' WHERE ' + predicate + ' ORDER BY ' + columns[0] + ';')
        return hashlib.sha256(rows.encode()).hexdigest()

    targets = [('NewsArticles', 'ArticleID<=' + str(maximum_article)), ('NewsCategories', 'CategoryID<=' + str(maximum_category)), ('ContactSubmissions', 'SubmissionId<=' + str(maximum_form))]
    before = {target: digest(*target) for target in targets}
    before_objects = inventory()

    def word(macro=False):
        content = io.BytesIO()
        with zipfile.ZipFile(content, 'w', zipfile.ZIP_DEFLATED) as archive:
            archive.writestr('[Content_Types].xml', '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/></Types>')
            archive.writestr('word/document.xml', '<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body><w:p><w:r><w:t>Local UUID fixture</w:t></w:r></w:p></w:body></w:document>')
            if macro:
                archive.writestr('word/vbaProject.bin', b'blocked fixture')
        return content.getvalue()

    def submit(data, filename='fixture.docx'):
        nonlocal calls
        boundary = 'cv' + uuid.uuid4().hex
        fields = {'ArticleID': str(article_id), 'FullName': run, 'PhoneNumber': '0901234567', 'Email': run + '@example.invalid'}
        chunks = [('--' + boundary + '\r\nContent-Disposition: form-data; name="' + key + '"\r\n\r\n' + value + '\r\n').encode() for key, value in fields.items()]
        chunks.append(('--' + boundary + '\r\nContent-Disposition: form-data; name="CvFile"; filename="' + filename + '"\r\nContent-Type: application/vnd.openxmlformats-officedocument.wordprocessingml.document\r\n\r\n').encode() + data + b'\r\n')
        chunks.append(('--' + boundary + '--\r\n').encode())
        request = urllib.request.Request('http://localhost:5614/apis-home/v1.0/SubmitCareerApplication', data=b''.join(chunks), headers={'Content-Type': 'multipart/form-data; boundary=' + boundary})
        try:
            response = opener.open(request, timeout=30)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            calls += 1
            raw = response.read()
            try:
                body = json.loads(raw)
            except ValueError:
                body = {}
            return response.status, body

    try:
        category = query("SELECT CategoryID FROM ticket_local.NewsCategories WHERE NOT IsDeleted AND Status='ACTIVE' AND TRIM(CategoryName)=CONVERT(X'547579e1bb836e2064e1bba56e67' USING utf8mb4) ORDER BY CategoryID LIMIT 1;")
        if not category:
            # The exact visible recruitment category is needed by the existing service; never alter one owned by a user.
            query("INSERT INTO ticket_local.NewsCategories(CategoryName,Slug,Status,CreatedBy) VALUES(CONVERT(X'547579e1bb836e2064e1bba56e67' USING utf8mb4),'" + run + "','ACTIVE','" + run + "');")
            category = query("SELECT CategoryID FROM ticket_local.NewsCategories WHERE Slug='" + run + "' AND CreatedBy='" + run + "';")
        require(category.isdigit(), 'Visible recruitment category is existing or exactly owned fixture')
        query("INSERT INTO ticket_local.NewsArticles(CategoryID,Title,Description,ContentHTML,PublishedAt,Slug,Status,CreatedBy) VALUES(" + category + ",'" + run + "','Local fixture','<p>Local fixture</p>',NOW()-INTERVAL 1 DAY,'" + run + "','ACTIVE','" + run + "');")
        article_id = int(query("SELECT ArticleID FROM ticket_local.NewsArticles WHERE Slug='" + run + "' AND CreatedBy='" + run + "';"))
        require(article_id > maximum_article, 'Recruitment article identity is exactly owned by this run')
        for data, name in [(b'', 'empty.docx'), (b'not a word document', 'fake.docx'), (word(), 'blocked.exe'), (word(macro=True), 'macro.docx'), (b'x' * (10 * 1024 * 1024 + 1), 'oversize.docx')]:
            status, body = submit(data, name)
            require(status in (200, 400, 413) and (status != 200 or body.get('ResponseCode', 0) < 0), 'Reject empty/fake/unsupported/macro/oversize CV')
        require(query("SELECT COUNT(*) FROM ticket_local.ContactSubmissions WHERE FullName='" + run + "';") == '0', 'Rejected CVs create no applicant')
        require(inventory() == before_objects, 'Rejected CVs create no object')
        content = word()
        status, body = submit(content)
        require(status == 200 and body.get('ResponseCode') == 1, 'Valid DOCX application succeeds through public API/CDN/DB')
        identifier = int((body.get('Data') or {}).get('SubmissionId', 0))
        row = query("SELECT JSON_OBJECT('name',FullName,'type',FormType,'position',AppliedPosition,'url',CvFileUrl) FROM ticket_local.ContactSubmissions WHERE SubmissionId=" + str(identifier) + ';')
        require(identifier > maximum_form and bool(row), 'New applicant returns a real owned DB identity')
        row = json.loads(row)
        require(row['name'] == run and row['type'] == 'RECRUITMENT' and row['position'] == run, 'DB stores exact applicant type and canonical article position')
        url = row['url']
        require(re.fullmatch(r'http://localhost:9100/ticket-local/Ticket/Recruitment/[a-f0-9]{32}\.docx', url) is not None, 'CV URL is server-generated UUID under local Recruitment folder')
        key = 'Ticket/' + url.split('/Ticket/', 1)[1]
        objects[key] = url
        require(key not in before_objects, 'CV object is new to this run')
        status, stored_bytes = storage.request('GET', key)
        require(status == 200 and stored_bytes == content, 'Stored CV bytes match submitted safe DOCX')
        admin.login(credentials['admin_username'], credentials['admin_password'])
        admin.open_page('SystemManage/ContactSubmissionManage')
        status, _, partial = admin.request(5610, 'SystemManage/ContactSubmissionManage_Partial?Keyword=' + run + '&PageIndex=1&PageSize=100')
        require(status == 200 and url in partial.decode(), 'CMS inbox renders owned CV attachment after API/DB read')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        try:
            local_db.verify_instance()
            # Reconcile a committed row even if its HTTP response was lost.
            urls = query("SELECT CvFileUrl FROM ticket_local.ContactSubmissions WHERE SubmissionId>" + str(maximum_form) + " AND FullName='" + run + "' AND Email='" + run + "@example.invalid';").splitlines()
            for url in urls:
                if re.fullmatch(r'http://localhost:9100/ticket-local/Ticket/Recruitment/[a-f0-9]{32}\.docx', url):
                    objects['Ticket/' + url.split('/Ticket/', 1)[1]] = url
            query("DELETE FROM ticket_local.ContactSubmissions WHERE SubmissionId>" + str(maximum_form) + " AND FullName='" + run + "' AND Email='" + run + "@example.invalid';")
            query("DELETE FROM ticket_local.NewsArticles WHERE ArticleID>" + str(maximum_article) + " AND Slug='" + run + "' AND CreatedBy='" + run + "'; DELETE FROM ticket_local.NewsCategories WHERE CategoryID>" + str(maximum_category) + " AND Slug='" + run + "' AND CreatedBy='" + run + "';")
            columns = [line.split('\t') for line in query("SELECT TABLE_NAME,COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND DATA_TYPE IN ('char','varchar','text','mediumtext','longtext','json');").splitlines()]
            for key, url in objects.items():
                references = int(query('SELECT ' + '+'.join('(SELECT COUNT(*) FROM ticket_local.`' + table + '` WHERE CAST(`' + column + "` AS CHAR) LIKE '%" + url + "%')" for table, column in columns) + ';'))
                require(key not in before_objects and references == 0, 'Cleanup verifies new CV object has no remaining business references')
                require(storage.request('DELETE', key)[0] in (200, 204), 'Cleanup removes exact owned CV object')
            report['fixtures_cleaned'] = inventory() == before_objects and query("SELECT (SELECT COUNT(*) FROM ticket_local.ContactSubmissions WHERE FullName='" + run + "')+(SELECT COUNT(*) FROM ticket_local.NewsArticles WHERE CreatedBy='" + run + "')+(SELECT COUNT(*) FROM ticket_local.NewsCategories WHERE CreatedBy='" + run + "');") == '0'
            report['existing_data_media_preserved'] = all(digest(*target) == value for target, value in before.items())
            if not report['fixtures_cleaned'] or not report['existing_data_media_preserved']:
                report['result'] = 'FAIL'
        except Exception as error:
            report['result'], report['cleanup_error'] = 'FAIL', type(error).__name__
        report.update({'requests': calls + admin.requests, 'completed_at': datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()})
        encoded = json.dumps(report, indent=2) + '\n'
        for filename in ['career-cv-local.json', 'career-cv-local-' + run + '.json']:
            (local_db.RUNTIME / filename).write_text(encoded, encoding='utf-8')
        print(json.dumps({key: value for key, value in report.items() if key != 'checks'} | {'checks': len(checks)}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
