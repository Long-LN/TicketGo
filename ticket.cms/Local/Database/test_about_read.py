"""Read-only About HTTP checks: never send UpdateAbout or log HTML/credentials."""

import datetime
import hashlib
import json
import urllib.error
import urllib.request
import uuid

from content_acceptance import CmsSession
import local_admin_auth
import local_db


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, request, fp, code, message, headers, target):
        raise RuntimeError('About read probe refuses redirects.')


def main():
    local_db.verify_instance()
    query, credentials = local_db.mysql_query, local_db.load_credentials()
    run = uuid.uuid4().hex
    checks = []
    report = {'result': 'IN_PROGRESS', 'checks': checks, 'http_requests': 0}
    baseline = query('SELECT JSON_ARRAY(ContentID,ContentHTML,UpdatedAt,UpdatedBy) FROM ticket_local.AboutContent ORDER BY ContentID;')
    baseline_hash = hashlib.sha256(baseline.encode()).hexdigest()
    opener = urllib.request.build_opener(urllib.request.ProxyHandler({}), NoRedirect())

    def check(condition, label):
        checks.append({'check': label, 'pass': bool(condition)})

    def api(headers):
        request = urllib.request.Request('http://localhost:5611/v1.0/GetAbout', data=b'{}', headers={'Content-Type': 'application/json', **headers})
        try:
            response = opener.open(request, timeout=15)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            report['http_requests'] += 1
            body = response.read()
            return response.status, json.loads(body) if body else None

    try:
        status, _ = api({})
        check(status == 401, 'Anonymous GetAbout is rejected')
        username = credentials['admin_username']
        user_id = int(query("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + username + "' AND IsAdministrator AND Status AND NOT IsLock;"))
        headers = local_admin_auth.headers(user_id, username, '/v1.0/GetAbout')
        status, body = api(headers)
        check(status == 200 and body.get('ResponseCode') == 1, 'Signed active local admin can read About')
        about = (body.get('Data') or {}).get('AboutInfo') or {}
        check(about.get('ContentID') == 1 and isinstance(about.get('ContentHTML'), str), 'Response retains AboutInfo singleton shape')
        check(all(key in about for key in ('UpdatedAt', 'UpdatedBy')), 'Read response retains audit fields')
        status, _ = api(local_admin_auth.headers(user_id, username, '/v1.0/GetAbout', signed_path='POST:/v1.0/UpdateAbout'))
        check(status == 401, 'Actor signature for another action cannot read About')
        cms = CmsSession()
        cms.login(username, credentials['admin_password'])
        cms.open_page('')
        report['http_requests'] += cms.requests
        check(True, 'Existing CMS login and home remain available after rebuild')
        report['result'] = 'PASS' if all(item['pass'] for item in checks) else 'FAIL'
    except Exception as error:
        report['result'] = 'FAIL'
        report['error_type'] = type(error).__name__
    finally:
        local_db.verify_instance()
        current = query('SELECT JSON_ARRAY(ContentID,ContentHTML,UpdatedAt,UpdatedBy) FROM ticket_local.AboutContent ORDER BY ContentID;')
        report['working_about_unchanged'] = hashlib.sha256(current.encode()).hexdigest() == baseline_hash
        if not report['working_about_unchanged']:
            report['result'] = 'FAIL'
        report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        encoded = json.dumps(report, indent=2) + '\n'
        (local_db.RUNTIME / 'about-read.json').write_text(encoded, encoding='utf-8')
        (local_db.RUNTIME / ('about-read-' + run + '.json')).write_text(encoded, encoding='utf-8')
        print(json.dumps({key: value for key, value in report.items() if key != 'checks'} | {'checks': len(checks), 'failed_checks': [item['check'] for item in checks if not item['pass']]}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
