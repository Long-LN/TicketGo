"""Read-only live checks for DEC-A17 content contracts; compare local API output with current DB."""

import datetime
import hashlib
import json
import urllib.error
import urllib.request
import uuid

from content_acceptance import CmsSession
import local_admin_auth
import local_db
from test_about_read import NoRedirect


def main():
    local_db.verify_instance()
    query, credentials = local_db.mysql_query, local_db.load_credentials()
    run = uuid.uuid4().hex
    checks, requests, cms = [], 0, None
    report = {'result': 'IN_PROGRESS', 'checks': checks}
    opener = urllib.request.build_opener(urllib.request.ProxyHandler({}), NoRedirect())

    def require(condition, label):
        if not condition:
            raise RuntimeError(label)
        checks.append(label)

    def snapshot(table):
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
        rows = query('SELECT JSON_ARRAY(' + ','.join('`' + col + '`' for col in columns) + ') FROM ticket_local.' + table + ' ORDER BY ' + ','.join('`' + col + '`' for col in columns[:2]) + ';')
        return hashlib.sha256(rows.encode()).hexdigest()

    targets = ('NewsCategories', 'NewsArticles', 'Contacts', 'Banners', 'BannerCategories', 'SiteServices', 'Shows', 'ShowSchedules', 'SchemaVersions')
    baseline = {table: snapshot(table) for table in targets}

    def request(port, path, data=None, headers=None, return_raw=False):
        nonlocal requests
        if port not in (5611, 5613, 5614) or not path.startswith('/') or path.startswith('//'):
            raise ValueError('Fixed loopback API target required.')
        supplied = {'Content-Type': 'application/json', **(headers or {})}
        body = json.dumps(data).encode() if data is not None else None
        try:
            response = opener.open(urllib.request.Request('http://localhost:' + str(port) + path, data=body, headers=supplied), timeout=15)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            requests += 1
            raw = response.read()
            return response.status, raw if return_raw else (json.loads(raw) if raw else None)

    def public(action, data=None):
        status, body = request(5614, '/apis-home/v1.0/' + action, data)
        require(status == 200 and body.get('ResponseCode') == 1, action + ' returns business success after gate removal')
        return body.get('Data')

    try:
        tree_path = '/v1.0/News_GetTree'
        payload = {'Status': 'ALL', 'PageIndex': 1, 'PageSize': 1000}
        require(request(5611, tree_path, payload)[0] == 401, 'Newly enabled Admin tree still denies anonymous calls')
        username = credentials['admin_username']
        user_id = int(query("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + username + "' AND IsAdministrator AND NOT IsDeleted;"))
        headers = local_admin_auth.headers(user_id, username, tree_path)
        status, body = request(5611, tree_path, payload, headers)
        require(status == 200 and body.get('ResponseCode') == 1, 'Signed Admin tree works through real DAO after flat-result adaptation')
        data = body.get('Data') or {}
        expected_total = int(query('SELECT (SELECT COUNT(*) FROM ticket_local.NewsCategories WHERE NOT IsDeleted)+(SELECT COUNT(*) FROM ticket_local.NewsArticles a JOIN ticket_local.NewsCategories c ON c.CategoryID=a.CategoryID WHERE NOT a.IsDeleted AND NOT c.IsDeleted);'))
        rows = data.get('NewsManages') or []
        require(data.get('TotalRecords') == expected_total and len(rows) == min(expected_total, 1000), 'Tree count and page size match current DB')
        require(all(row['UniqueKey'] == ('CAT_' + str(row['CategoryID']) if row['IsParent'] else 'ART_' + str(row['ArticleID'])) for row in rows), 'Flat tree retains UI parent and unique-key metadata')
        require(len({row['UniqueKey'] for row in rows}) == len(rows), 'Flat page has no duplicate row identity')
        contact = public('GetContact') or {}
        expected_contact = query("SELECT JSON_OBJECT('Representative',Representative,'Phone',Phone,'Fax',Fax,'Email',Email,'Address',Address,'LinkGMap',LinkGMap) FROM ticket_local.Contacts WHERE ContactType='CUSTOMER' ORDER BY ContactID LIMIT 1;")
        if expected_contact:
            require(all(contact.get(key) == value for key, value in json.loads(expected_contact).items()), 'Public contact matches CUSTOMER fields without exposing other type')
        source = [json.loads(line) for line in query('SELECT JSON_OBJECT(\'id\',ArticleID,\'category\',CategoryID,\'title\',Title) FROM ticket_local.LocalPublicNews ORDER BY PublishedAt DESC,ArticleID DESC;').splitlines()]
        for cap in (None, 1):
            eligible, seen = [], set()
            for item in source:
                if cap and item['category'] in seen:
                    continue
                seen.add(item['category'])
                eligible.append(item)
            data = public('GetNewsList', {'PageIndex': 1, 'PageSize': 100, 'LimitPerCategory': cap}) or {}
            actual = [{'id': item['ArticleID'], 'category': item['CategoryID'], 'title': item['Title']} for item in data.get('Items') or []]
            require(data.get('TotalRecords') == len(eligible) and actual == eligible[:100], 'News list cap=' + str(cap) + ' matches current public IDs/content/order and total')
        for kind in ('ALL', 'SHOW', 'VIDEO', 'NEWS', 'SERVICE'):
            data = public('GlobalSearch', {'Keyword': '%', 'LimitPerType': 1, 'Type': kind}) or {}
            items = data.get('Items') or []
            require(all(item['EntityType'] in ('SHOW', 'VIDEO', 'NEWS', 'SERVICE') and isinstance(item['EntityId'], int) and isinstance(item['OrderWeight'], int) for item in items), 'Global ' + kind + ' preserves canonical typed items')
            require(kind == 'ALL' or all(item['EntityType'] == kind for item in items), 'Global ' + kind + ' respects type filter')
            require(len({item['EntityType'] for item in items}) == len(items), 'Global ' + kind + ' enforces one result per type')
            sql_rows = query("CALL ticket_local.SP_B2C_GlobalSearch('%',1,'" + kind + "',@total,@code,@message); SELECT JSON_OBJECT('total',@total,'code',@code);").splitlines()
            require(data.get('TotalMatches') == json.loads(sql_rows[-1])['total'] and len(items) == len(sql_rows) - 1, 'Global ' + kind + ' API count matches deployed SP OUT/count')
        status, body = request(5614, '/apis-home/v1.0/GlobalSearch', {'Keyword': '', 'LimitPerType': 1, 'Type': 'ALL'})
        require(status in (200, 400) and (status == 400 or body.get('ResponseCode', 0) < 0), 'Global API rejects empty keyword rather than fake success')
        status, body = request(5613, '/search-global?keyword=%25')
        require(status == 200 and body.get('ResponseCode') == 1, 'Website global search succeeds through the enabled public API')
        data = body.get('Data') or {}
        items = data.get('Items') or []
        require(data.get('TotalMatches', -1) >= len(items), 'Website search retains total matches before display limits')
        require(all(item['EntityType'] in ('SHOW', 'VIDEO', 'NEWS', 'SERVICE') and item['EntityId'] > 0 for item in items), 'Website search maps canonical entity identities')
        require(all((item['DetailUrl'].startswith('/') and not item['DetailUrl'].startswith('//')) or item['DetailUrl'].startswith(('https://', 'http://localhost:', 'http://127.0.0.1:')) for item in items), 'Website search only returns safe navigation URLs')
        cms = CmsSession()
        cms.login(credentials['admin_username'], credentials['admin_password'])
        for route in ('SystemManage/NewsManage', 'SystemManage/ContactSubmissionManage'):
            status, returned, page = cms.request(5610, route)
            require(status == 200 and returned == '/' + route and len(page) > 100, 'CMS content page renders through current local read adapters: ' + route)
        status, page = request(5613, '/tin-tuc', return_raw=True)
        require(status == 200 and len(page) > 100, 'Website news list renders after read gate removal')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        if cms is not None:
            requests += cms.requests
        report['existing_content_versions_preserved'] = all(snapshot(table) == value for table, value in baseline.items())
        if not report['existing_content_versions_preserved']:
            report['result'] = 'FAIL'
        report.update({'requests': requests, 'completed_at': datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()})
        encoded = json.dumps(report, indent=2) + '\n'
        for name in ['content-reads-http.json', 'content-reads-http-' + run + '.json']:
            (local_db.RUNTIME / name).write_text(encoded, encoding='utf-8')
        print(json.dumps({key: value for key, value in report.items() if key != 'checks'} | {'checks': len(checks)}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
