"""M1 HTTP/Chrome acceptance using exact UUID-owned venues, schedules and staff."""
import concurrent.futures
import datetime
import hashlib
import json
import re
import secrets
import subprocess
import sys
import urllib.error
import urllib.parse
import urllib.request
import uuid

from content_acceptance import CmsSession
import local_admin_auth
import local_db


def main():
    local_db.verify_instance()
    q, credentials = local_db.mysql_query, local_db.load_credentials()
    run = 'venue-' + uuid.uuid4().hex
    admin, staff, anonymous = CmsSession(), CmsSession(), CmsSession()
    report = {'result': 'IN_PROGRESS', 'fixture_run': run, 'checks': []}
    names = [run + suffix for suffix in ('-first', '-edited', '-used', '-denied', '-duplicate', '-browser', '-browser-edited')]
    maxima = {table: int(q('SELECT COALESCE(MAX(' + key + '),0) FROM ticket_local.' + table + ';'))
              for table, key in [('Venues', 'VenueID'), ('Halls', 'HallId'), ('Shows', 'ShowID'), ('ShowSchedules', 'ScheduleId')]}
    max_user = int(q('SELECT COALESCE(MAX(UserID),0) FROM cms_admin_local.AdminUsers;'))
    staff_id = 0
    api_count = 0
    names_sql = ','.join("'" + n + "'" for n in names)

    def check(condition, label):
        if not condition:
            raise RuntimeError(label)
        report['checks'].append(label)

    def snapshot():
        result = {}
        for schema, table, predicate in [('ticket_local', t, k + '<=' + str(maxima[t])) for t, k in [('Venues', 'VenueID'), ('Halls', 'HallId'), ('Shows', 'ShowID'), ('ShowSchedules', 'ScheduleId')]] + [('cms_admin_local', 'AdminUserFunctionRights', 'UserID<=' + str(max_user))]:
            columns = q("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='" + schema + "' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
            rows = q('SELECT JSON_ARRAY(' + ','.join('`' + c + '`' for c in columns) + ') FROM ' + schema + '.' + table + ' WHERE ' + predicate + ' ORDER BY ' + ','.join('`' + c + '`' for c in columns) + ';')
            result[schema + '.' + table] = hashlib.sha256(rows.encode()).hexdigest()
        return result

    baseline = snapshot()

    def save_report():
        report['updated_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        text = json.dumps(report, indent=2) + '\n'
        for name in ('venue-operations-http.json', 'venue-operations-http-' + run + '.json'):
            (local_db.RUNTIME / name).write_text(text, encoding='utf-8')

    def post(route, fields, session=admin, csrf=True):
        status, path, content = session.request(5610, route, fields, csrf=csrf)
        check(status == 200 and path == '/' + route, 'CMS authenticated response: ' + route)
        return json.loads(content)

    def api(action, fields, actor=None):
        nonlocal api_count
        path = '/v1.0/' + action
        headers = {'Content-Type': 'application/json'}
        if actor:
            headers.update(local_admin_auth.headers(*actor, path))
        opener = urllib.request.build_opener(urllib.request.ProxyHandler({}), NoRedirect())
        request = urllib.request.Request('http://localhost:5611' + path, data=json.dumps(fields).encode(), headers=headers)
        try:
            response = opener.open(request, timeout=15)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            api_count += 1
            body = response.read()
            return response.status, json.loads(body) if body else {}

    def fields(identifier, name, status='ACTIVE'):
        return {'VenueID': identifier, 'VenueName': name, 'VenueAddr': 'Local acceptance address', 'Status': status, 'UpdatedBy': 'forged-actor'}

    def row(identifier):
        return json.loads(q("SELECT JSON_OBJECT('id',VenueID,'name',VenueName,'status',Status,'province',ProvinceId,'note',Note,'creator',CreatedBy,'actor',UpdatedBy,'deleted',IsDeleted) FROM ticket_local.Venues WHERE VenueID=" + str(identifier) + ';'))

    def grant(read=True, update=False):
        data = {'UserId': staff_id}
        if read:
            data.update({'ListAddGrant[0].FunctionId': function_id, 'ListAddGrant[0].IsGrant': 'true', 'ListAddGrant[0].IsUpdate': str(update).lower()})
        check(post('Home/SaveGrantUser', data).get('ResponseCode') == 1, 'Grant/revoke only the run-owned staff')

    save_report()
    try:
        admin.login(credentials['admin_username'], credentials['admin_password'])
        admin.open_page('Venue/VenueManager')
        check(anonymous.request(5610, 'Venue/GetList')[1] in ('/Account/FormLogin', '/forbidden'), 'Anonymous CMS venue read is denied')
        check(api('GetVenueList', {'PageIndex': 1, 'PageSize': 20})[0] == 401, 'Anonymous direct API read is denied')
        check(admin.request(5610, 'Venue/Create', fields(0, names[0]), csrf=False)[0] == 400, 'Create requires CSRF before any write')
        invalid = fields(0, '')
        check(admin.request(5610, 'Venue/Create', invalid)[0] == 400, 'Empty venue name is rejected by server validation')
        first = post('Venue/Create', fields(0, names[0])).get('Data', {}).get('NewVenueID', 0)
        check(first > maxima['Venues'] and row(first)['creator'] == credentials['admin_username'], 'Create writes a new owned venue with canonical actor')
        check(post('Venue/Create', fields(0, names[0])).get('ResponseCode') == -3, 'Duplicate venue name is rejected')
        check(admin.request(5610, 'Venue/Update', fields(first, names[1]), csrf=False)[0] == 400, 'Update requires CSRF')
        province = int(q('SELECT MIN(ProvinceID) FROM ticket_local.Provinces;'))
        q("UPDATE ticket_local.Venues SET ProvinceId=" + str(province) + ",Note='fixture-hidden-note' WHERE VenueID=" + str(first) + " AND VenueName='" + names[0] + "' AND CreatedBy='" + credentials['admin_username'] + "';")
        check(post('Venue/Update', fields(first, names[1], 'PAUSED')).get('ResponseCode') == 1, 'Combined metadata/status update succeeds atomically')
        state = row(first)
        check(state['name'] == names[1] and state['status'] == 'PAUSED' and state['province'] == province and state['note'] == 'fixture-hidden-note', 'DB readback preserves hidden province/note and saved metadata/status')
        query = urllib.parse.urlencode({'Keyword': names[1], 'Status': 'PAUSED', 'PageIndex': 1, 'PageSize': 1})
        status, route, content = admin.request(5610, 'Venue/GetList?' + query)
        check(status == 200 and route == '/Venue/GetList' and names[1].encode() in content and b'data-total="1"' in content, 'Filtered/paged list and total match the exact owned venue')
        check(admin.request(5610, 'Venue/Delete', {'VenueID': first}, csrf=False)[0] == 400, 'Delete requires CSRF')
        admin_actor = (int(q("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + credentials['admin_username'] + "';")), credentials['admin_username'])
        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
            results = list(pool.map(lambda _: api('SaveVenue', fields(0, names[4]), admin_actor), range(2)))
        check(all(r[0] == 200 for r in results) and sorted(r[1].get('ResponseCode') for r in results) == [-3, 1], 'Concurrent real API creates produce one success and one duplicate')
        used = post('Venue/Create', fields(0, names[2])).get('Data', {}).get('NewVenueID', 0)
        check(used > maxima['Venues'], 'Owned venue for live-schedule guard exists')
        q("INSERT INTO ticket_local.Halls(VenueId,HallName,CreatedBy) VALUES(" + str(used) + ",'" + run + "','" + run + "'); INSERT INTO ticket_local.Shows(ShowCode,ShowName,Status,CreatedBy) VALUES('" + run + "','" + run + "','READY','" + run + "'); INSERT INTO ticket_local.ShowSchedules(ShowID,HallId,StartTime,EndTime,OpenSaleTime,CloseSaleTime,Duration,Status,CreatedBy) SELECT sh.ShowID,h.HallId,DATE_ADD(NOW(),INTERVAL 1 DAY),DATE_ADD(NOW(),INTERVAL 25 HOUR),NOW(),DATE_ADD(NOW(),INTERVAL 23 HOUR),60,'OPEN_SALE','" + run + "' FROM ticket_local.Shows sh JOIN ticket_local.Halls h ON h.VenueId=" + str(used) + " AND h.CreatedBy='" + run + "' WHERE sh.ShowCode='" + run + "' AND sh.CreatedBy='" + run + "';")
        before = row(used)
        for target in ('PAUSED', 'INACTIVE'):
            check(post('Venue/Update', fields(used, names[3], target)).get('ResponseCode') == -5, 'CMS rejects venue stop with live schedule: ' + target)
            check(row(used) == before, 'Rejected combined edit leaves every venue field unchanged: ' + target)
        check(post('Venue/Delete', {'VenueID': used}).get('ResponseCode', 0) < 0, 'Venue with a hall cannot be deleted')
        password = 'Aa1!' + secrets.token_hex(18)
        admin.open_page('Home/ManagerUser')
        check(post('Home/SaveDataUser', {'Username': run, 'FullName': run, 'Email': run + '@example.invalid', 'Password': password, 'ConfirmPassword': password, 'Status': 'true', 'IsAdministrator': 'false'}).get('ResponseCode') == 1, 'Run-owned staff created through CMS')
        staff_id = int(q("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';"))
        function_id = int(q("SELECT FunctionID FROM cms_admin_local.AdminFunctions WHERE ActionName='VenueManager';"))
        staff.login(run, password)
        staff.open_page('')
        check(staff.request(5610, 'Venue/GetList')[1] == '/forbidden', 'Staff without venue grant is denied')
        grant()
        staff.open_page('Venue/VenueManager')
        check(staff.request(5610, 'Venue/GetById?VenueID=' + str(first))[0] == 200, 'Read-only staff can read venue detail')
        check(staff.request(5610, 'Venue/Update', fields(first, names[1]))[1] == '/forbidden', 'Read-only staff cannot update in CMS')
        check(api('SaveVenue', fields(first, names[1]), (staff_id, run))[0] == 403, 'Read-only actor cannot update through direct API')
        grant(update=True)
        check(post('Venue/Update', fields(first, names[1]), staff).get('ResponseCode') == 1 and row(first)['actor'] == run, 'Staff update records canonical actor instead of forged body field')
        grant(read=False)
        check(staff.request(5610, 'Venue/Update', fields(first, names[1]))[1] == '/forbidden', 'Revoked CMS session immediately loses mutation rights')
        check(api('SaveVenue', fields(first, names[1]), (staff_id, run))[0] == 403, 'Revoked actor immediately loses API rights')
        admin.open_page('Venue/VenueManager')
        check(post('Venue/Delete', {'VenueID': first}).get('ResponseCode') == 1 and row(first)['deleted'] == 1, 'Active venue without halls is soft-deleted under approved local policy')
        browser = subprocess.run(['node', str(local_db.ROOT.parent / 'Browser/operations-browser.cjs'), 'venue', run], capture_output=True, text=True, timeout=240, creationflags=subprocess.CREATE_NO_WINDOW)
        browser_result = json.loads(browser.stdout.strip().splitlines()[-1]) if browser.stdout.strip() else {}
        report['browser'] = browser_result
        check(browser.returncode == 0 and browser_result.get('result') == 'PASS', 'Chrome real create/update/reload/delete passes')
        check(q("SELECT COUNT(*) FROM ticket_local.Venues WHERE VenueName='" + names[6] + "' AND CreatedBy='" + credentials['admin_username'] + "' AND IsDeleted;") == '1', 'Browser mutations are verified against DB soft-delete state')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        try:
            local_db.verify_instance()
            for table, key, predicate in [('ShowSchedules', 'ScheduleId', "CreatedBy='" + run + "'"), ('Halls', 'HallId', "CreatedBy='" + run + "' AND HallName='" + run + "'"), ('Shows', 'ShowID', "CreatedBy='" + run + "' AND ShowCode='" + run + "'")]:
                identifiers = q('SELECT ' + key + ' FROM ticket_local.' + table + ' WHERE ' + predicate + ';').splitlines()
                check(all(i.isdigit() and int(i) > maxima[table] for i in identifiers), 'Cleanup verifies new owned identities: ' + table)
                if identifiers:
                    q('DELETE FROM ticket_local.' + table + ' WHERE ' + key + ' IN (' + ','.join(identifiers) + ') AND ' + predicate + ';')
            q("DELETE FROM ticket_local.Venues WHERE VenueID>" + str(maxima['Venues']) + " AND CreatedBy='" + credentials['admin_username'] + "' AND VenueName IN (" + names_sql + ');')
            ids = q("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';").splitlines()
            check(all(i.isdigit() and int(i) > max_user for i in ids), 'Cleanup verifies owned staff identity/creator')
            for identifier in ids:
                q('DELETE FROM cms_admin_local.AdminUserFunctionRights WHERE UserID=' + identifier + '; DELETE FROM cms_admin_local.AdminUsers WHERE UserID=' + identifier + " AND Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';")
            report['fixtures_cleaned'] = q("SELECT (SELECT COUNT(*) FROM ticket_local.Venues WHERE VenueName IN (" + names_sql + "))+(SELECT COUNT(*) FROM cms_admin_local.AdminUsers WHERE Username='" + run + "');") == '0'
            report['existing_rows_and_rights_preserved'] = snapshot() == baseline
            if not report['fixtures_cleaned'] or not report['existing_rows_and_rights_preserved']:
                report['result'] = 'FAIL'
        except Exception as error:
            report['result'] = 'FAIL'
            report['cleanup_error'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
        report['requests'] = admin.requests + staff.requests + anonymous.requests + api_count
        save_report()
        print(json.dumps({k: v for k, v in report.items() if k != 'checks'} | {'checks': len(report['checks'])}))
    return 0 if report['result'] == 'PASS' else 1


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, request, response, code, message, headers, new_url):
        raise ValueError('Redirect blocked on fixed local Admin API.')


def browser_only():
    local_db.verify_instance()
    q, credentials = local_db.mysql_query, local_db.load_credentials()
    run = 'venue-' + uuid.uuid4().hex
    maximum = int(q('SELECT COALESCE(MAX(VenueID),0) FROM ticket_local.Venues;'))
    select = 'SELECT JSON_ARRAY(VenueID,VenueName,VenueAddr,ProvinceId,Status,Note,IsDeleted,CreatedDate,CreatedBy,UpdatedDate,UpdatedBy) FROM ticket_local.Venues WHERE VenueID<=' + str(maximum) + ' ORDER BY VenueID;'
    before = hashlib.sha256(q(select).encode()).hexdigest()
    result = {}
    try:
        child = subprocess.run(['node', str(local_db.ROOT.parent / 'Browser/operations-browser.cjs'), 'venue', run], capture_output=True, text=True, timeout=240, creationflags=subprocess.CREATE_NO_WINDOW)
        result = json.loads(child.stdout.strip().splitlines()[-1]) if child.stdout.strip() else {'result': 'FAIL', 'failed_check': 'No browser summary'}
        if child.returncode:
            result['result'] = 'FAIL'
    finally:
        q("DELETE FROM ticket_local.Venues WHERE VenueID>" + str(maximum) + " AND CreatedBy='" + credentials['admin_username'] + "' AND VenueName IN ('" + run + "-browser','" + run + "-browser-edited');")
        result['user_rows_preserved'] = before == hashlib.sha256(q(select).encode()).hexdigest()
        result['fixtures_cleaned'] = q("SELECT COUNT(*) FROM ticket_local.Venues WHERE VenueName IN ('" + run + "-browser','" + run + "-browser-edited');") == '0'
        if not result['user_rows_preserved'] or not result['fixtures_cleaned']:
            result['result'] = 'FAIL'
        print(json.dumps(result))
    return 0 if result.get('result') == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(browser_only() if '--browser-only' in sys.argv else main())
