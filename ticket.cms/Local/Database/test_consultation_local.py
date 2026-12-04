"""Required-email consultation checks through public API and real local website; UUID-owned rows only."""

import datetime
import hashlib
import html
import http.cookiejar
import json
import re
import urllib.error
import urllib.parse
import urllib.request
import uuid

import local_db
from test_about_read import NoRedirect


def main():
    local_db.verify_instance()
    query = local_db.mysql_query
    run = 'consult-' + uuid.uuid4().hex
    maximum = int(query('SELECT COALESCE(MAX(SubmissionId),0) FROM ticket_local.ContactSubmissions;'))
    checks, names, requests = [], [], 0
    report = {'result': 'IN_PROGRESS', 'fixture_run': run}
    opener = urllib.request.build_opener(urllib.request.ProxyHandler({}), urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()), NoRedirect())
    columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='ContactSubmissions' ORDER BY ORDINAL_POSITION;").splitlines()

    def snapshot():
        rows = query('SELECT JSON_ARRAY(' + ','.join('`' + col + '`' for col in columns) + ') FROM ticket_local.ContactSubmissions WHERE SubmissionId<=' + str(maximum) + ' ORDER BY SubmissionId;')
        return hashlib.sha256(rows.encode()).hexdigest()

    baseline = snapshot()

    def require(condition, label):
        if not condition:
            raise RuntimeError(label)
        checks.append(label)

    def request(port, path, fields=None, json_body=False):
        nonlocal requests
        if port not in (5613, 5614) or not path.startswith('/') or path.startswith('//'):
            raise ValueError('Fixed local target required.')
        body, headers = None, {}
        if fields is not None:
            body = (json.dumps(fields) if json_body else urllib.parse.urlencode(fields)).encode()
            headers['Content-Type'] = 'application/json' if json_body else 'application/x-www-form-urlencoded'
        try:
            response = opener.open(urllib.request.Request('http://localhost:' + str(port) + path, data=body, headers=headers), timeout=20)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            requests += 1
            return response.status, response.read()

    def submit(port, path, suffix, token=None):
        name = run + suffix
        names.append(name)
        payload = {'FullName': name, 'PhoneNumber': '0901234567', 'Email': run + '@example.invalid', 'InterestedProject': run, 'IpAddress': '127.0.0.1'}
        if token:
            payload['__RequestVerificationToken'] = token
        status, content = request(port, path, payload, port == 5614)
        body = json.loads(content)
        require(status == 200 and body.get('ResponseCode') == 1 and (body.get('Data') or {}).get('SubmissionId', 0) > 0, 'Valid required-email submission succeeds through ' + suffix)
        identifier = int(body['Data']['SubmissionId'])
        row = query("SELECT JSON_OBJECT('name',FullName,'type',FormType,'email',Email,'project',InterestedProject,'status',Status) FROM ticket_local.ContactSubmissions WHERE SubmissionId=" + str(identifier) + ';')
        require(identifier > maximum and row and json.loads(row) == {'name': name, 'type': 'CONSULTING', 'email': run + '@example.invalid', 'project': run, 'status': 'PENDING'}, 'DB stores exact owned input and canonical CONSULTING enum')

    try:
        api_path = '/apis-home/v1.0/SubmitConsultation'
        for email in (None, '', 'invalid-email'):
            status, content = request(5614, api_path, {'FullName': run, 'PhoneNumber': '0901234567', 'Email': email}, True)
            body = json.loads(content)
            require(status in (200, 400) and (status == 400 or body.get('ResponseCode', 0) < 0), 'Local API rejects missing/invalid email')
        require(query("SELECT COUNT(*) FROM ticket_local.ContactSubmissions WHERE FullName='" + run + "';") == '0', 'Invalid email creates no submission')
        submit(5614, api_path, '-api')
        status, content = request(5613, '/')
        text = content.decode()
        require(status == 200, 'Local website home renders with content APIs enabled')
        require(re.search(r'<input[^>]*id="consultation-email"[^>]*required', text) is not None, 'Local footer visibly requires Email')
        token_match = re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', text)
        require(token_match is not None, 'Website provides CSRF token')
        token = html.unescape(token_match[1])
        status, content = request(5613, '/Home/SubmitConsultation', {'FullName': run, 'PhoneNumber': '0901234567', '__RequestVerificationToken': token})
        invalid = json.loads(content)
        require(status == 200 and invalid.get('ResponseCode', 0) < 0, 'Website rejects missing Email using existing HTTP200 validation envelope')
        status, _ = request(5613, '/Home/SubmitConsultation', {'FullName': run, 'PhoneNumber': '0901234567', 'Email': run + '@example.invalid'})
        require(status == 400, 'Website consultation requires CSRF')
        submit(5613, '/Home/SubmitConsultation', '-web', token)
        submit(5613, '/he-thong-dich-vu/dang-ky', '-service', token)
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        local_db.verify_instance()
        expected_names = [run] + names
        query('DELETE FROM ticket_local.ContactSubmissions WHERE SubmissionId>' + str(maximum) + ' AND FullName IN (' + ','.join("'" + name + "'" for name in expected_names) + ") AND (Email='" + run + "@example.invalid' OR FullName='" + run + "');")
        report['fixtures_cleaned'] = query('SELECT COUNT(*) FROM ticket_local.ContactSubmissions WHERE FullName IN (' + ','.join("'" + name + "'" for name in expected_names) + ');') == '0'
        report['existing_submissions_preserved'] = snapshot() == baseline
        if not report['fixtures_cleaned'] or not report['existing_submissions_preserved']:
            report['result'] = 'FAIL'
        report.update({'checks': checks, 'requests': requests, 'completed_at': datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()})
        encoded = json.dumps(report, indent=2) + '\n'
        for filename in ['consultation-local.json', 'consultation-local-' + run + '.json']:
            (local_db.RUNTIME / filename).write_text(encoded, encoding='utf-8')
        print(json.dumps({key: value for key, value in report.items() if key != 'checks'} | {'checks': len(checks)}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
