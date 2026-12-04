"""CMS contact operations on three SP-created UUID fixtures; no public form contract changes."""

import datetime
import hashlib
import html.parser
import json
import re
import secrets
import uuid

from content_acceptance import CmsSession
import local_db


def main():
    local_db.verify_instance()
    query, credentials = local_db.mysql_query, local_db.load_credentials()
    run = 'form-' + uuid.uuid4().hex
    admin, staff, anonymous = CmsSession(), CmsSession(), CmsSession()
    checks, fixture_ids, staff_id = [], [], 0
    report = {'result': 'IN_PROGRESS', 'fixture_run': run, 'scope': 'CMS form inbox; public submit and CV not covered'}
    maximum = int(query('SELECT COALESCE(MAX(SubmissionId),0) FROM ticket_local.ContactSubmissions;'))
    maximum_user = int(query('SELECT COALESCE(MAX(UserID),0) FROM cms_admin_local.AdminUsers;'))

    def snapshot(schema, table, predicate):
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='" + schema + "' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
        rows = query('SELECT JSON_ARRAY(' + ','.join('`' + col + '`' for col in columns) + ') FROM ' + schema + '.' + table + ' WHERE ' + predicate + ' ORDER BY ' + ','.join('`' + col + '`' for col in columns[:2]) + ';')
        return hashlib.sha256(rows.encode()).hexdigest()

    targets = [('ticket_local', 'ContactSubmissions', 'SubmissionId<=' + str(maximum)),
               ('ticket_local', 'Contacts', '1=1'),
               ('cms_admin_local', 'AdminUserFunctionRights', 'UserID<=' + str(maximum_user))]
    baseline = {target: snapshot(*target) for target in targets}

    def require(condition, label):
        if not condition:
            raise RuntimeError(label)
        checks.append(label)

    def result(path, fields, session=admin):
        status, route, content = session.request(5610, path, fields)
        require(status == 200 and route == '/' + path, 'CMS request retains authenticated action')
        return json.loads(content)

    def stored(identifier):
        return json.loads(query("SELECT JSON_OBJECT('status',Status,'note',AdminNote,'actor',UpdatedBy,'contacted_by',ContactedBy,'contacted_at',ContactedAt IS NOT NULL,'deleted',IsDeleted) FROM ticket_local.ContactSubmissions WHERE SubmissionId=" + str(identifier) + ';'))

    def listing(form='ALL', status='ALL', session=admin):
        response = result('SystemManage/ContactSubmission_GetList', {'keyword': run, 'formType': form, 'status': status, 'pageIndex': 1, 'pageSize': 100}, session)
        require(response.get('ResponseCode') == 1, 'Inbox returns business success')
        return response.get('Data') or {}

    try:
        for form in ('CONSULTING', 'TRAINING', 'RECRUITMENT'):
            name = run + '-' + form
            sql = "CALL ticket_local.SP_Public_SubmitContactForm('" + name + "','0901234567','" + run + "@example.invalid','" + form + "',NULL,NULL,NULL,NULL,'" + run + "','127.0.0.1',@id,@code,@message); SELECT JSON_OBJECT('id',@id,'code',@code);"
            created = json.loads(query(sql))
            require(created['code'] == 1 and int(created['id']) > maximum, 'SP creates only new UUID-owned ' + form + ' fixture')
            fixture_ids.append(int(created['id']))
        admin.login(credentials['admin_username'], credentials['admin_password'])
        admin.open_page('SystemManage/ContactSubmissionManage')
        for identifier, created_at in zip(fixture_ids, ('2026-11-01 23:59:59', '2026-11-01 23:59:59.999999', '2026-11-02 00:00:00')):
            query("UPDATE ticket_local.ContactSubmissions SET CreatedDate='" + created_at + "' WHERE SubmissionId=" + str(identifier) + " AND Message='" + run + "';")

        def date_page(start, end, page=1, size=100):
            status, route, content = admin.request(5610, 'SystemManage/ContactSubmissionManage_Partial', {'Keyword': run, 'FromDate': start, 'ToDate': end, 'PageIndex': page, 'PageSize': size})
            require(status == 200 and route == '/SystemManage/ContactSubmissionManage_Partial', 'Date-filtered CMS partial retains authenticated action')
            totals = {key: int(value) for key, value in re.findall(r'id="(hdfTotalRecords|hdfTotalPending|hdfTotalContacted)" value="([0-9]+)"', content.decode())}
            return content.decode(), totals

        content, totals = date_page('01/11/2026 00:00:00', '01/11/2026 23:59:59')
        require(totals == {'hdfTotalRecords': 2, 'hdfTotalPending': 2, 'hdfTotalContacted': 0}, 'CMS date filter includes the fractional final second in exact KPI totals')
        require(run + '-CONSULTING' in content and run + '-TRAINING' in content and run + '-RECRUITMENT' not in content, 'CMS date filter includes both end-second fixtures and excludes next midnight')
        content, totals = date_page('01/11/2026', '01/11/2026', page=2, size=1)
        require(totals['hdfTotalRecords'] == 2 and run + '-CONSULTING' in content and run + '-TRAINING' not in content, 'Date-filtered second page retains the same total and deterministic order')
        content, totals = date_page('02/11/2026', '02/11/2026')
        require(totals['hdfTotalRecords'] == 1 and run + '-RECRUITMENT' in content and run + '-TRAINING' not in content, 'Next-day filter starts exactly at midnight without leaking prior fractional second')
        query("UPDATE ticket_local.ContactSubmissions SET CvFileUrl='javascript:alert(1)' WHERE SubmissionId=" + str(fixture_ids[-1]) + " AND Message='" + run + "';")
        page_status, _, partial = admin.request(5610, 'SystemManage/ContactSubmissionManage_Partial?Keyword=' + run + '&PageIndex=1&PageSize=100')
        require(page_status == 200 and b'href="javascript:' not in partial.lower(), 'Unsafe fixture CV URL is never rendered as an actionable link')
        data = listing()
        rows = data.get('Submissions') or []
        require({int(row['SubmissionId']) for row in rows} == set(fixture_ids), 'Inbox list returns exact three form fixtures')
        require(data.get('TotalRecords') == 3, 'Inbox total matches the filtered DB count')
        for form in ('CONSULTING', 'TRAINING', 'RECRUITMENT'):
            rows = listing(form).get('Submissions') or []
            require(len(rows) == 1 and rows[0]['FormType'] == form, 'Type filter isolates ' + form)
        identifier = fixture_ids[0]
        action = 'SystemManage/ContactSubmission_UpdateStatus'
        fields = {'submissionId': identifier, 'status': 'CONTACTED', 'adminNote': run, 'UpdatedBy': 'forged'}
        require(admin.request(5610, action, fields, csrf=False)[0] == 400, 'Status update requires CSRF')
        require(anonymous.request(5610, action, fields)[1] == '/Account/FormLogin', 'Anonymous cannot update inbox')
        before = stored(identifier)
        require(result(action, dict(fields, status='UNKNOWN')).get('ResponseCode', 0) < 0 and stored(identifier) == before, 'Invalid status leaves fixture unchanged')
        require(result(action, fields).get('ResponseCode') == 1, 'Admin contacts only owned fixture')
        state = stored(identifier)
        require(state['status'] == 'CONTACTED' and state['note'] == run and state['actor'] == credentials['admin_username'] and state['contacted_by'] == credentials['admin_username'] and state['contacted_at'], 'Status, note and canonical actor persist in DB')
        note = "');window.__contactNoteExecuted=1;//\n\"<script>"
        require(result(action, dict(fields, adminNote=note)).get('ResponseCode') == 1, 'Owned fixture accepts literal punctuation in admin note')
        _, _, rendered = admin.request(5610, 'SystemManage/ContactSubmissionManage_Partial?Keyword=' + run + '&PageIndex=1&PageSize=100')
        buttons = []
        class Buttons(html.parser.HTMLParser):
            def handle_starttag(self, tag, attrs):
                if tag == 'button':
                    buttons.append(dict(attrs))
        Buttons().feed(rendered.decode())
        updates = [button for button in buttons if 'openUpdateModal(' in button.get('onclick', '') and str(identifier) in button['onclick']]
        require(len(updates) == 1 and updates[0].get('data-admin-note') == note and note not in updates[0]['onclick'], 'Literal admin note round-trips through data attribute without becoming executable JavaScript')
        require(len(listing(status='CONTACTED').get('Submissions') or []) == 1, 'Status filter matches current DB state')
        admin.open_page('Home/ManagerUser')
        password = 'Aa1!' + secrets.token_hex(18)
        require(result('Home/SaveDataUser', {'Username': run, 'FullName': run, 'Email': run + '@example.invalid', 'Password': password, 'ConfirmPassword': password, 'Status': 'true', 'IsAdministrator': 'false'}).get('ResponseCode') == 1, 'Create owned read-only staff fixture')
        staff_id = int(query("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';"))
        require(staff_id > maximum_user, 'Staff fixture ownership matches')
        function_id = int(query("SELECT FunctionID FROM cms_admin_local.AdminFunctions WHERE ActionName='ContactSubmissionManage';"))
        require(result('Home/SaveGrantUser', {'UserId': staff_id, 'ListAddGrant[0].FunctionId': function_id, 'ListAddGrant[0].IsGrant': 'true', 'ListAddGrant[0].IsInsert': 'false', 'ListAddGrant[0].IsUpdate': 'false', 'ListAddGrant[0].IsDelete': 'false'}).get('ResponseCode') == 1, 'Grant only read permission to owned staff')
        staff.login(run, password)
        staff.open_page('SystemManage/ContactSubmissionManage')
        require(len(listing(session=staff).get('Submissions') or []) == 3, 'Read-only staff sees inbox')
        require(staff.request(5610, action, fields)[1] == '/forbidden', 'Read-only staff cannot update status')
        require(staff.request(5610, 'SystemManage/ContactSubmission_Delete', {'id': identifier})[1] == '/forbidden', 'Read-only staff cannot delete')
        admin.open_page('SystemManage/ContactSubmissionManage')
        require(admin.request(5610, 'SystemManage/ContactSubmission_Delete', {'id': identifier}, csrf=False)[0] == 400, 'Inbox delete requires CSRF')
        require(result('SystemManage/ContactSubmission_Delete', {'id': identifier}).get('ResponseCode') == 1 and stored(identifier)['deleted'] == 1, 'Owned fixture is soft deleted')
        require(len(listing().get('Submissions') or []) == 2, 'Deleted fixture is excluded from inbox')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        try:
            local_db.verify_instance()
            # Exact marker reconciles fixtures even when the SP response was lost.
            query("DELETE FROM ticket_local.ContactSubmissions WHERE SubmissionId>" + str(maximum) + " AND FullName IN ('" + run + "-CONSULTING','" + run + "-TRAINING','" + run + "-RECRUITMENT') AND Message='" + run + "';")
            matches = query("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';").splitlines()
            for identifier in matches:
                require(identifier.isdigit() and int(identifier) > maximum_user, 'Cleanup verifies owned staff identity')
                query('DELETE FROM cms_admin_local.AdminUserFunctionRights WHERE UserID=' + identifier + '; DELETE FROM cms_admin_local.AdminUsers WHERE UserID=' + identifier + " AND Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';")
            report['fixtures_cleaned'] = query("SELECT COUNT(*) FROM ticket_local.ContactSubmissions WHERE Message='" + run + "';") == '0' and query("SELECT COUNT(*) FROM cms_admin_local.AdminUsers WHERE Username='" + run + "';") == '0'
            report['existing_forms_contact_rights_preserved'] = all(snapshot(*target) == value for target, value in baseline.items())
            if not report['fixtures_cleaned'] or not report['existing_forms_contact_rights_preserved']:
                report['result'] = 'FAIL'
        except Exception as error:
            report['result'], report['cleanup_error'] = 'FAIL', type(error).__name__
        report.update({'checks': checks, 'requests': admin.requests + staff.requests + anonymous.requests,
                       'completed_at': datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()})
        encoded = json.dumps(report, indent=2) + '\n'
        for filename in ['contact-submissions.json', 'contact-submissions-' + run + '.json']:
            (local_db.RUNTIME / filename).write_text(encoded, encoding='utf-8')
        print(json.dumps({key: value for key, value in report.items() if key != 'checks'} | {'checks': len(checks)}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
