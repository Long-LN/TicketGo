"""M3 CMS/API/Chrome/public acceptance using new UUID-owned shows and staff."""
import datetime
import json
import secrets
import subprocess
import urllib.error
import urllib.parse
import urllib.request
import uuid

from content_acceptance import CmsSession
import local_admin_auth
import local_db
from operations_testing import sql_value as value, working_digest, snapshot


def main():
    local_db.verify_instance()
    q, credentials = local_db.mysql_query, local_db.load_credentials()
    run = 'show-' + uuid.uuid4().hex
    actor = credentials['admin_username']
    report = {'result': 'IN_PROGRESS', 'fixture_run': run, 'checks': []}
    baseline = working_digest(('LocalOperationsAudit',))
    audit_max = int(q('SELECT COALESCE(MAX(AuditId),0) FROM ticket_local.LocalOperationsAudit;'))
    audit_baseline = snapshot('ticket_local', 'LocalOperationsAudit', 'AuditId<=' + str(audit_max))
    admin, staff, anonymous = CmsSession(), CmsSession(), CmsSession()
    staff_id, venue, hall, identifier = 0, 0, 0, 0
    shows = []
    extra_requests = 0

    def check(condition, label):
        if not condition:
            raise RuntimeError(label)
        report['checks'].append(label)

    def post(action, data, session=admin):
        status, path, content = session.request(5610, 'Show/' + action, data)
        check(status == 200 and path == '/Show/' + action, 'Authenticated CMS response: ' + action)
        return json.loads(content)

    def api(action, data, user=None):
        nonlocal extra_requests
        path = '/v1.0/' + action
        headers = {'Content-Type': 'application/json'}
        if user:
            headers.update(local_admin_auth.headers(*user, path))
        request = urllib.request.Request('http://localhost:5611' + path, data=json.dumps(data).encode(), headers=headers)
        opener = urllib.request.build_opener(urllib.request.ProxyHandler({}))
        try:
            response = opener.open(request, timeout=15)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            extra_requests += 1
            return response.status, json.loads(response.read() or b'{}')

    def public_ids():
        nonlocal extra_requests
        opener = urllib.request.build_opener(urllib.request.ProxyHandler({}))
        path = 'http://localhost:5614/apis-home/v1.0/GetHomeShows?operations=' + uuid.uuid4().hex
        request = urllib.request.Request(path, data=b'{"Limit":50,"CategoryID":1}', headers={'Content-Type': 'application/json'})
        with opener.open(request, timeout=15) as response:
            extra_requests += 1
            body = json.load(response)
        check(body.get('ResponseCode') == 1, 'Public home reads successfully')
        return [show['ShowID'] for show in body.get('Data') or []]

    def create(code):
        fields = {'ShowCode': code, 'ShowName': code, 'Status': 'DRAFT', 'CategoryIdsJson[0]': 1, 'Audience': 'Local acceptance'}
        result = post('InsertShow', fields)
        check(result.get('ResponseCode') == 1, 'Create own DRAFT show')
        created = int(q('SELECT ShowID FROM ticket_local.Shows WHERE ShowCode=' + value(code) + ' AND CreatedBy=' + value(actor) + ';'))
        shows.append(created)
        return created

    def grant(read=True, update=False):
        data = {'UserId': staff_id}
        if read:
            data.update({'ListAddGrant[0].FunctionId': function_id, 'ListAddGrant[0].IsGrant': 'true', 'ListAddGrant[0].IsUpdate': str(update).lower()})
        status, _, content = admin.request(5610, 'Home/SaveGrantUser', data)
        check(status == 200 and json.loads(content).get('ResponseCode') == 1, 'Grant/revoke only owned staff')

    def list_body():
        status, _, content = admin.request(5610, 'Show/ShowGetList?' + urllib.parse.urlencode({'Keyword': run, 'PageIndex': 1, 'PageSize': 10}))
        check(status == 200, 'Filtered show list reads')
        return content

    try:
        admin.login(actor, credentials['admin_password'])
        admin.open_page('Show/ShowManager')
        check(anonymous.request(5610, 'Show/ShowGetList')[1] == '/Account/FormLogin', 'Anonymous CMS show read denied')
        check(api('GetListShow', {'PageIndex': 1, 'PageSize': 10})[0] == 401, 'Anonymous direct API show read denied')
        check(admin.request(5610, 'Show/InsertShow', {'ShowCode': run, 'ShowName': run}, csrf=False)[0] == 400, 'Show create requires CSRF')
        identifier = create(run)
        second = create(run + '-unused')
        child = subprocess.run(['node', str(local_db.ROOT.parent / 'Browser/operations-browser.cjs'), 'show', run, str(identifier)], capture_output=True, text=True, timeout=240, creationflags=subprocess.CREATE_NO_WINDOW)
        browser = json.loads(child.stdout.strip().splitlines()[-1]) if child.stdout.strip() else {'result': 'FAIL'}
        report['browser'] = browser
        check(child.returncode == 0 and browser.get('result') == 'PASS', 'Chrome edit/status/reload pass with real writes')
        check(q('SELECT CONCAT(ShowName,\'|\',Status) FROM ticket_local.Shows WHERE ShowID=' + str(identifier) + ';') == run + '-browser|READY', 'Browser writes confirmed in DB')
        check(b'data-performance-status="UNSCHEDULED"' in list_body(), 'Unscheduled label rendered by CMS')
        venue = int(q('INSERT INTO ticket_local.Venues(VenueName,VenueAddr,CreatedBy) VALUES(' + value(run) + ",'local fixture'," + value(run) + '); SELECT LAST_INSERT_ID();'))
        hall = int(q('INSERT INTO ticket_local.Halls(VenueId,HallName,CreatedBy) VALUES(' + str(venue) + ',' + value(run) + ',' + value(run) + '); SELECT LAST_INSERT_ID();'))
        q('INSERT INTO ticket_local.ShowSchedules(ShowID,HallId,StartTime,EndTime,OpenSaleTime,CloseSaleTime,Duration,Status,CreatedBy) VALUES(' + str(identifier) + ',' + str(hall) + ",NOW()+INTERVAL 1 DAY,NOW()+INTERVAL 25 HOUR,NOW()-INTERVAL 4 DAY,NOW()-INTERVAL 3 DAY,60,'READY'," + value(run) + ');')
        check(b'data-performance-status="UPCOMING"' in list_body(), 'Upcoming label rendered from future schedule')
        check(identifier in public_ids() and second not in public_ids(), 'READY scheduled show public, DRAFT show hidden')
        check(post('ChangeStatus', {'ShowID': identifier, 'Status': 'CLOSED'}).get('ResponseCode') < 0, 'CMS cannot close show with future schedule')
        check(post('DeleteShow', {'ShowID': identifier}).get('ResponseCode') < 0, 'CMS cannot delete used show')
        q('UPDATE ticket_local.ShowSchedules SET StartTime=NOW()-INTERVAL 1 HOUR,EndTime=NOW()+INTERVAL 1 HOUR WHERE ShowID=' + str(identifier) + ' AND CreatedBy=' + value(run) + ';')
        check(b'data-performance-status="RUNNING"' in list_body() and identifier in public_ids(), 'Running label and public visibility continue until EndTime')
        q('UPDATE ticket_local.ShowSchedules SET StartTime=NOW()-INTERVAL 2 DAY,EndTime=NOW()-INTERVAL 47 HOUR WHERE ShowID=' + str(identifier) + ' AND CreatedBy=' + value(run) + ';')
        check(b'data-performance-status="ENDED"' in list_body() and identifier not in public_ids(), 'Elapsed show hidden public with ended performance label')
        check(post('ChangeStatus', {'ShowID': identifier, 'Status': 'CLOSED'}).get('ResponseCode') == 1, 'CMS closes elapsed show despite stale schedule status')
        check(post('ChangeStatus', {'ShowID': identifier, 'Status': 'READY'}).get('ResponseCode') < 0, 'CLOSED cannot reopen through CMS')
        q("UPDATE ticket_local.ShowSchedules SET Status='CANCELED' WHERE ShowID=" + str(identifier) + ' AND CreatedBy=' + value(run) + ';')
        content = list_body()
        check(b'data-performance-status="UNSCHEDULED"' in content and b'disabled="disabled"' in content, 'Canceled schedules removed from performance label while historical usage keeps delete disabled')
        check(post('DeleteShow', {'ShowID': identifier}).get('ResponseCode') < 0, 'Canceled historical usage still blocks delete through CMS')
        check(admin.request(5610, 'Show/ChangeStatus', {'ShowID': second, 'Status': 'READY'}, csrf=False)[0] == 400 and admin.request(5610, 'Show/DeleteShow', {'ShowID': second}, csrf=False)[0] == 400, 'Status/delete require CSRF')
        password = 'Aa1!' + secrets.token_hex(18)
        admin.open_page('Home/ManagerUser')
        status, _, content = admin.request(5610, 'Home/SaveDataUser', {'Username': run, 'FullName': run, 'Email': run+'@example.invalid', 'Password': password, 'ConfirmPassword': password, 'Status': 'true', 'IsAdministrator': 'false'})
        check(status == 200 and json.loads(content).get('ResponseCode') == 1, 'Create own staff for authorization')
        staff_id = int(q('SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username=' + value(run) + ' AND CreatedUser=' + value(actor) + ';'))
        function_id = int(q("SELECT FunctionID FROM cms_admin_local.AdminFunctions WHERE ActionName='ShowManager';"))
        grant()
        staff.login(run, password)
        staff.open_page('Show/ShowManager')
        check(staff.request(5610, 'Show/ShowGetDetails?ShowID='+str(second))[0] == 200, 'Read-only staff can read show detail')
        fields = {'ShowID': second, 'Status': 'READY', 'ModifiedBy': 'forged'}
        check(staff.request(5610, 'Show/ChangeStatus', fields)[1] == '/forbidden' and api('ChangeStatus', fields, (staff_id, run))[0] == 403, 'Read-only staff cannot change CMS or API show state')
        grant(update=True)
        check(post('ChangeStatus', fields, staff).get('ResponseCode') == 1, 'Granted staff can transition unused show')
        check(q('SELECT ModifiedBy FROM ticket_local.Shows WHERE ShowID=' + str(second) + ';') == run, 'State change stores canonical actor')
        grant(read=False)
        fields['Status'] = 'CLOSED'
        check(staff.request(5610, 'Show/ChangeStatus', fields)[1] == '/forbidden' and api('ChangeStatus', fields, (staff_id, run))[0] == 403, 'Revoke applies immediately at CMS and direct API')
        check(post('DeleteShow', {'ShowID': second}).get('ResponseCode') == 1, 'Unused show soft-deletes through CMS')
        audit = [json.loads(line) for line in q("SELECT JSON_OBJECT('entity',EntityId,'action',ActionName,'actor',Actor,'created',CreatedAt) FROM ticket_local.LocalOperationsAudit WHERE AuditId>" + str(audit_max) + ' AND EntityType=\'SHOW\' AND EntityId IN (' + ','.join(str(i) for i in shows) + ') ORDER BY AuditId;').splitlines()]
        check(len(audit) >= 7 and any(row['actor'] == run and row['action'] == 'CHANGESTATUS' for row in audit) and all(row['actor'] in (actor, run) and row['created'] for row in audit), 'Success audit history has real actor/time and retained actions')
        report['retained_fixture_audit_events'] = len(audit)
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        try:
            local_db.verify_instance()
            # Reconcile exact names even if a successful create response was lost.
            ids = q('SELECT ShowID FROM ticket_local.Shows WHERE ShowCode IN (' + value(run) + ',' + value(run+'-unused') + ') AND CreatedBy=' + value(actor) + ';').splitlines()
            if ids:
                joined = ','.join(str(int(i)) for i in ids)
                check(q('SELECT COUNT(*) FROM ticket_local.ShowSchedules WHERE ShowID IN (' + joined + ') AND (CreatedBy IS NULL OR CreatedBy<>' + value(run) + ');') == '0', 'Cleanup verifies schedule ownership')
                q('DELETE FROM ticket_local.ShowSchedules WHERE ShowID IN (' + joined + ') AND CreatedBy=' + value(run) + '; DELETE FROM ticket_local.ShowGallery WHERE ShowID IN (' + joined + '); DELETE FROM ticket_local.ShowCategoryMapping WHERE ShowID IN (' + joined + '); DELETE FROM ticket_local.Shows WHERE ShowID IN (' + joined + ') AND CreatedBy=' + value(actor) + ';')
            if hall:
                q('DELETE FROM ticket_local.Halls WHERE HallId=' + str(hall) + ' AND CreatedBy=' + value(run) + ';')
            if venue:
                q('DELETE FROM ticket_local.Venues WHERE VenueID=' + str(venue) + ' AND CreatedBy=' + value(run) + ';')
            users = q('SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username=' + value(run) + ' AND CreatedUser=' + value(actor) + ';').splitlines()
            for user in users:
                user = str(int(user))
                q('DELETE FROM cms_admin_local.AdminUserFunctionRights WHERE UserID=' + user + '; DELETE FROM cms_admin_local.AdminUsers WHERE UserID=' + user + ' AND Username=' + value(run) + ';')
            after = working_digest(('LocalOperationsAudit',))
            report['changed_tables'] = [table for table in baseline if baseline[table] != after.get(table)]
            report['existing_audit_preserved'] = audit_baseline == snapshot('ticket_local', 'LocalOperationsAudit', 'AuditId<=' + str(audit_max))
            report['fixtures_cleaned'] = q('SELECT COUNT(*) FROM ticket_local.Shows WHERE ShowCode IN (' + value(run) + ',' + value(run+'-unused') + ');') == '0'
            report['existing_data_and_rights_preserved'] = not report['changed_tables']
            if report['changed_tables'] or not report['existing_audit_preserved'] or not report['fixtures_cleaned']:
                report['result'] = 'FAIL'
        except Exception as error:
            report['result'] = 'FAIL'
            report['cleanup_error'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
        report['requests'] = admin.requests + staff.requests + anonymous.requests + extra_requests
        report['updated_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        encoded = json.dumps(report, indent=2) + '\n'
        for name in ('show-operations-http.json', 'show-operations-http-'+run+'.json'):
            (local_db.RUNTIME / name).write_text(encoded, encoding='utf-8')
        print(json.dumps({k: v for k, v in report.items() if k != 'checks'} | {'checks': len(report['checks'])}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
