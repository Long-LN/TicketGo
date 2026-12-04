"""Read banner CMS/public state and reject unsafe batches without changing user rows."""

import datetime
import hashlib
import json
import re
import uuid

from content_acceptance import CmsSession
import local_db


def main():
    local_db.verify_instance()
    query = local_db.mysql_query
    credentials = local_db.load_credentials()
    admin, public, anonymous = CmsSession(), CmsSession(), CmsSession()
    run = uuid.uuid4().hex
    checks = []
    report = {'result': 'IN_PROGRESS', 'checks': checks}

    def require(condition, label):
        if not condition:
            raise RuntimeError(label)
        checks.append(label)

    def snapshot(table):
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
        output = query('SELECT JSON_ARRAY(' + ','.join('`' + column + '`' for column in columns) + ') FROM ticket_local.' + table + ' ORDER BY ' + columns[0] + ';')
        return hashlib.sha256(output.encode()).hexdigest()

    before = {table: snapshot(table) for table in ('Banners', 'BannerCategories')}

    def get_json(action):
        status, path, content = admin.request(5610, 'SystemManage/' + action)
        require(status == 200 and path == '/SystemManage/' + action.split('?')[0], 'Read ' + action.split('?')[0] + ' retains authenticated route')
        result = json.loads(content)
        require(result.get('ResponseCode') == 1, 'Read ' + action.split('?')[0] + ' returns business success')
        return result.get('Data') or {}

    try:
        admin.login(credentials['admin_username'], credentials['admin_password'])
        admin.open_page('SystemManage/BannerManage')
        categories = get_json('BannerManage_Categories').get('Categories') or []
        expected_categories = query("SELECT CategoryCode FROM ticket_local.BannerCategories WHERE NOT IsDeleted AND CategoryCode IN ('HOME','ABOUT','ART_PRODUCTS','SERVICES','NEWS') ORDER BY DisplayOrder,CategoryID;").splitlines()
        require([item['CategoryCode'] for item in categories] == expected_categories, 'CMS categories match current DB identity and order')
        for code in expected_categories:
            require(re.fullmatch(r'[A-Z_]+', code) is not None, 'Category code is bounded before query')
            data = get_json('BannerManage_Snapshot?categoryCode=' + code)
            expected = query("SELECT JSON_ARRAY(BannerID,BannerName,Position) FROM ticket_local.Banners WHERE NOT IsDeleted AND BannerType='IMAGE' AND CategoryID=(SELECT CategoryID FROM ticket_local.BannerCategories WHERE CategoryCode='" + code + "') ORDER BY Position,BannerID;")
            expected = [json.loads(line) for line in expected.splitlines() if line]
            actual = [[item['BannerID'], item['BannerName'], item['Position']] for item in data.get('Banners') or []]
            require(actual == expected and data.get('TotalRecords') == len(expected), code + ' snapshot matches image identity, content, count and position')
            require(re.fullmatch(r'[A-F0-9]{64}', data.get('Revision') or '') is not None, code + ' supplies a bounded revision')
            require(get_json('BannerManage_Snapshot?categoryCode=' + code).get('Revision') == data['Revision'], code + ' unchanged snapshot retains revision')
            payload = {'CategoryCode': code, 'CategoryStatus': data['CategoryStatus'], 'ExpectedRevision': '0' * 64}
            # Empty list with stale revision must fail before any deletion or category status change.
            status, path, content = admin.request(5610, 'SystemManage/Banner_BatchSave', payload)
            require(status == 200 and path == '/SystemManage/Banner_BatchSave' and json.loads(content).get('ResponseCode', 0) < 0, code + ' rejects stale complete-category save')
        status, _, _ = admin.request(5610, 'SystemManage/BannerManage_Snapshot?categoryCode=INVALID')
        require(status == 400, 'Snapshot rejects unrecognized category')
        payload = {'CategoryCode': 'HOME', 'CategoryStatus': 'ACTIVE', 'ExpectedRevision': '0' * 64}
        require(admin.request(5610, 'SystemManage/Banner_BatchSave', payload, csrf=False)[0] == 400, 'Batch save without antiforgery token is rejected')
        require(anonymous.request(5610, 'SystemManage/BannerManage_Snapshot?categoryCode=HOME')[1] in ('/Account/FormLogin', '/forbidden'), 'Anonymous cannot read banner management snapshot')
        status, _, content = public.request(5614, 'apis-home/v1.0/GetActiveBanners?acceptance=' + run)
        result = json.loads(content)
        expected = query("SELECT JSON_ARRAY(b.BannerID,b.BannerName,b.Position) FROM ticket_local.Banners b JOIN ticket_local.BannerCategories c ON c.CategoryID=b.CategoryID WHERE NOT b.IsDeleted AND b.Status='ACTIVE' AND NOT c.IsDeleted AND c.Status='ACTIVE' AND c.CategoryCode='HOME' ORDER BY b.Position,b.BannerID;")
        expected = [json.loads(line) for line in expected.splitlines() if line]
        actual = [[item['BannerID'], item['BannerName'], item['Position']] for item in result.get('Data') or []]
        require(status == 200 and result.get('ResponseCode') == 1 and actual == expected, 'Public home banners match current DB visibility, content and order')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        preserved = all(snapshot(table) == digest for table, digest in before.items())
        report.update({'existing_content_preserved': preserved, 'requests': admin.requests + public.requests + anonymous.requests,
                       'completed_at': datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()})
        if not preserved:
            report['result'] = 'FAIL'
        (local_db.RUNTIME / 'banner-reads.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps({'result': report['result'], 'checks': len(checks), 'requests': report['requests'], 'existing_content_preserved': preserved, 'failed_check': report.get('failed_check')}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
