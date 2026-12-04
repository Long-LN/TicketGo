"""M5 owned customer CMS/API/browser acceptance, without customer auth or checkout."""
import base64
import hashlib
import hmac
import json
import secrets
import subprocess
import urllib.parse

from content_acceptance import CmsSession
from operations_http import OperationsFixture
from operations_testing import sql_value as value
import local_db


def main():
    fixture = OperationsFixture('customer')
    q, admin, run = fixture.q, fixture.admin, fixture.run
    report = {'result': 'IN_PROGRESS', 'fixture_run': run, 'checks': []}
    staff = CmsSession()
    emails = [run + suffix + '@example.invalid' for suffix in ('', '-second', '-browser', '-reuse')]
    phones = []
    while len(phones) < 4:
        phone = '09' + str(secrets.randbelow(100000000)).zfill(8)
        if phone not in phones and q('SELECT COUNT(*) FROM ticket_local.LocalCustomers WHERE Phone=' + value(phone) + ';') == '0':
            phones.append(phone)
    password = ' Literal fixture password! '
    profile = {'Fullname': run, 'Email': emails[0], 'Phone': phones[0], 'DoB': '02/01/2000', 'Gender': 0, 'MaxTicketPerOrder': 4, 'Password': password, 'ConfirmPassword': password}
    owned_ids = []

    def check(condition, label):
        if not condition:
            raise RuntimeError(label)
        report['checks'].append(label)

    def ids():
        return [int(row) for row in q('SELECT UserId FROM ticket_local.LocalCustomers WHERE Email COLLATE utf8mb4_0900_as_ci IN (' + ','.join(value(email) for email in emails) + ') AND CreatedBy=' + value(fixture.actor) + ';').splitlines()]

    def lookup(email):
        return int(q('SELECT UserId FROM ticket_local.LocalCustomers WHERE Email COLLATE utf8mb4_0900_as_ci=' + value(email) + ' AND NOT IsDeleted AND CreatedBy=' + value(fixture.actor) + ';'))

    def verifies(identifier, expected):
        encoded = q('SELECT PasswordHash FROM ticket_local.LocalCustomers WHERE UserId=' + str(identifier) + ';')
        parts = encoded.split('$')
        return len(parts) == 5 and parts[:3] == ['pbkdf2-sha256', 'v1', '600000'] and hmac.compare_digest(hashlib.pbkdf2_hmac('sha256', expected.encode(), base64.b64decode(parts[3]), int(parts[2])), base64.b64decode(parts[4]))

    def list_total(**changes):
        request = {'Keyword': run, 'UserStatus': -99, 'PageIndex': 1, 'PageSize': 1}
        request.update(changes)
        result = fixture.api('GetListUser', request)[1]
        check(result.get('ResponseCode') == 1, 'Authenticated customer list API succeeds')
        return result['Data']

    def grant(read=True, update=False):
        data = {'UserId': fixture.staff_id}
        if read:
            data.update({'ListAddGrant[0].FunctionId': 53, 'ListAddGrant[0].IsGrant': 'true', 'ListAddGrant[0].IsUpdate': str(update).lower()})
        check(fixture.post('Home/SaveGrantUser', data).get('ResponseCode') == 1, 'Change only owned staff customer grants')

    try:
        admin.open_page('User/UserManager')
        check(fixture.api('GetListUser', {}, actor=False)[0] == 401, 'Anonymous API denied')
        check(CmsSession().request(5610, 'User/UserManager')[1] == '/Account/FormLogin', 'Anonymous CMS denied')
        check(admin.request(5610, 'User/UserManager_Insert', profile, csrf=False)[0] == 400, 'Create requires CSRF')
        for changes, label in [({'MaxTicketPerOrder': ''}, 'Missing limit'), ({'MaxTicketPerOrder': 0}, 'Zero limit'), ({'Phone': '84912345678'}, 'Bad phone'), ({'Email': 'bad'}, 'Bad email'), ({'Gender': 8}, 'Bad gender'), ({'Password': 'short', 'ConfirmPassword': 'short'}, 'Short password'), ({'DoB': 'invalid'}, 'Bad birth date')]:
            check(fixture.post('User/UserManager_Insert', dict(profile, **changes)).get('ResponseCode', 0) < 0, label + ' rejected before insert')
        check(not ids(), 'Invalid creates leave no customer')
        check(fixture.post('User/UserManager_Insert', dict(profile, Email=' ' + emails[0].upper() + ' ', Phone='+84' + phones[0][1:], CreatedBy='forged')).get('ResponseCode') == 1, 'CMS create normalizes email and +84 phone')
        first = lookup(emails[0]); owned_ids.append(first)
        check(verifies(first, password) and not verifies(first, password.strip()), 'Stored PBKDF2 verifies literal password and rejects trimmed variant')
        check(q('SELECT Phone,Gender FROM ticket_local.LocalCustomers WHERE UserId=' + str(first) + ';') == phones[0] + '\t2', 'Canonical phone and workbook gender stored')
        detail = fixture.api('GetUserById', {'UserId': first})[1]
        check(detail.get('ResponseCode') == 1 and detail['Data']['UserInfo']['Gender'] == 0 and not any(key in json.dumps(detail) for key in ('PasswordHash', 'pbkdf2-', 'SessionId')), 'API profile maps female meaning without exposing credentials/session')
        check(fixture.post('User/UserManager_Insert', dict(profile, Phone=phones[1])).get('ResponseCode', 0) < 0, 'Duplicate case-insensitive email rejected')
        check(fixture.post('User/UserManager_Insert', dict(profile, Email=emails[1], Phone='+84' + phones[0][1:])).get('ResponseCode', 0) < 0, 'Duplicate canonical phone rejected')
        check(fixture.post('User/UserManager_Insert', dict(profile, Email=emails[1], Phone=phones[1], Gender=2)).get('ResponseCode') == 1, 'Second independent customer created')
        second = lookup(emails[1]); owned_ids.append(second)
        check(list_total()['TotalRecords'] == 2 and len(list_total()['Users']) == 1, 'List total and server pagination agree')
        for route, data in [('SaveUpdate', dict(profile, UserId=first)), ('ChangeStatus', {'UserId': first, 'UserStatus': -2}), ('Delete', {'UserId': second, 'Reason': run}), ('ResetPassword', {'UserId': first, 'NewPassword': password, 'ConfirmPassword': password})]:
            check(admin.request(5610, 'User/UserManager_' + route, data, csrf=False)[0] == 400, 'CSRF enforced: ' + route)
        check(admin.request(5610, 'User/UserManager_BatchUpdateLimit', {'UserIds': [first], 'MaxTicketPerOrder': 7}, csrf=False, json_body=True)[0] == 400, 'JSON batch requires CSRF')
        check(admin.request(5610, 'User/UserManager_Partial?fromDate=bad')[0] == 400, 'Invalid list date rejected')
        check(admin.request(5610, 'User/UserManager_Partial?fromDate=2026-11-04&toDate=2026-11-03')[0] == 400, 'Reversed list dates rejected')
        check(fixture.post('User/UserManager_ChangeStatus', {'UserId': first, 'UserStatus': -2, 'UpdatedBy': 'forged'}).get('ResponseCode') == 1, 'Lock succeeds using canonical actor')
        check(list_total(UserStatus=-2)['TotalRecords'] == 1 and list_total(UserStatus=1)['TotalRecords'] == 1, 'Locked and active filters have independent SQL totals')
        check(fixture.post('User/UserManager_Insert', dict(profile, Phone=phones[3])).get('ResponseCode', 0) < 0, 'Locked email remains reserved')
        check(fixture.post('User/UserManager_ChangeStatus', {'UserId': first, 'UserStatus': 1}).get('ResponseCode') == 1, 'Unlock succeeds')
        edit = dict(profile, UserId=first, Fullname=run + '-edited', Password='', ConfirmPassword='', Gender=1, MaxTicketPerOrder=5)
        check(fixture.post('User/UserManager_SaveUpdate', edit).get('ResponseCode') == 1 and verifies(first, password), 'Metadata update preserves password')
        check(fixture.post('User/UserManager_SaveUpdate', dict(edit, Phone='+84' + phones[0][1:], Gender='')).get('ResponseCode') == 1, 'Edit accepts +84 phone and omitted optional gender')
        check(fixture.post('User/UserManager_ResetPassword', {'UserId': first, 'NewPassword': ' Reset password! ', 'ConfirmPassword': ' Reset password! ', 'UpdatedBy': 'forged'}).get('ResponseCode') == 1 and verifies(first, ' Reset password! '), 'Reset uses local provider and preserves exact characters')
        invalid = admin.request(5610, 'User/UserManager_BatchUpdateLimit', {'UserIds': [first, 2147483647], 'MaxTicketPerOrder': 8}, json_body=True)
        check(json.loads(invalid[2]).get('ResponseCode', 0) < 0 and q('SELECT MaxTicketPerOrder FROM ticket_local.LocalCustomers WHERE UserId=' + str(first) + ';') == '5', 'Invalid batch rolls back every target')
        check(fixture.post('User/UserManager_Delete', {'UserId': second, 'Reason': ' '}).get('ResponseCode', 0) < 0, 'Delete requires reason')
        child = subprocess.run(['node', str(local_db.ROOT.parent / 'Browser/operations-browser.cjs'), 'customer', run, str(first), phones[2]], capture_output=True, text=True, encoding='utf-8', timeout=300, creationflags=subprocess.CREATE_NO_WINDOW)
        report['browser'] = json.loads(child.stdout.strip().splitlines()[-1]) if child.stdout.strip() else {'result': 'FAIL', 'failed_check': 'No browser summary'}
        check(child.returncode == 0 and report['browser'].get('result') == 'PASS', 'Real Chrome customer lifecycle and fresh reload pass')
        check(verifies(first, ' Browser reset password! ') and q('SELECT MaxTicketPerOrder FROM ticket_local.LocalCustomers WHERE UserId=' + str(first) + ';') == '9', 'Browser reset and batch limit persist exactly')
        check(admin.request(5610, 'User/UserManager_Info?userId=2147483647')[1] == '/User/UserManager', 'Missing customer never returns fake profile')
        history = fixture.api('GetUserOrderHistory', {'UserId': first, 'PageIndex': 1, 'PageSize': 10})[1]
        check(history.get('ResponseCode') == 1 and history['Data']['TotalRecords'] == 0, 'Customer history reports honest empty order source before M6')
        admin.open_page('Home/ManagerUser')
        staff_password = secrets.token_urlsafe(12)
        check(fixture.post('Home/SaveDataUser', {'Username': run, 'FullName': run, 'Email': run + '@example.invalid', 'Password': staff_password, 'ConfirmPassword': staff_password, 'Status': 'true', 'IsAdministrator': 'false'}).get('ResponseCode') == 1, 'Create owned staff for customer rights matrix')
        fixture.staff_id = int(q('SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username=' + value(run) + ' AND CreatedUser=' + value(fixture.actor) + ';'))
        grant()
        staff.login(run, staff_password); staff.open_page('User/UserManager')
        check(staff.request(5610, 'User/UserManager_Insert', profile)[1] == '/forbidden' and fixture.api('InsertUser', {}, actor=(fixture.staff_id, run))[0] == 403, 'Read-only staff cannot create through CMS or API')
        check(staff.request(5610, 'User/UserManager_SaveUpdate', edit)[1] == '/forbidden', 'Read-only staff cannot update')
        grant(update=True)
        check(fixture.post('User/UserManager_ChangeStatus', {'UserId': second, 'UserStatus': -2, 'UpdatedBy': 'forged'}, staff).get('ResponseCode') == 1 and q('SELECT ModifiedBy FROM ticket_local.LocalCustomers WHERE UserId=' + str(second) + ';') == run, 'Update-only staff writes canonical actor')
        check(staff.request(5610, 'User/UserManager_Delete', {'UserId': second, 'Reason': run})[1] == '/forbidden', 'Update-only staff cannot delete')
        grant(read=False)
        check(staff.request(5610, 'User/UserManager_Partial')[1] == '/forbidden' and fixture.api('ChangeUserStatus', {'UserId': second, 'UserStatus': 1}, actor=(fixture.staff_id, run))[0] == 403, 'Revoked grant immediately denies existing CMS session and API')
        admin.open_page('User/UserManager')
        check(fixture.post('User/UserManager_Delete', {'UserId': second, 'Reason': run + '-delete'}).get('ResponseCode') == 1, 'Soft delete preserves customer row with reason')
        check(fixture.post('User/UserManager_Insert', dict(profile, Fullname=run + '-reuse', Email=emails[1], Phone=phones[1])).get('ResponseCode') == 1 and lookup(emails[1]) != second, 'Deleted identifiers can be reused with a new customer ID')
        check(q("SELECT COUNT(*) FROM ticket_local.LocalOperationsAudit WHERE EntityType='CUSTOMER' AND EntityId IN (" + ','.join(str(identifier) for identifier in ids()) + ') AND Actor NOT IN (' + value(fixture.actor) + ',' + value(run) + ');') == '0', 'All customer operation audits use authenticated actors')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        try:
            local_db.verify_instance()
            targets = ids()
            if targets:
                identifier_list = ','.join(str(identifier) for identifier in targets)
                if q('SELECT COUNT(*) FROM ticket_local.LocalCustomers WHERE UserId IN (' + identifier_list + ') AND (CreatedBy<>' + value(fixture.actor) + ' OR LEFT(Fullname,' + str(len(run)) + ')<>' + value(run) + ');') != '0' or q('SELECT COUNT(*) FROM ticket_local.LocalCustomerOrderReadRows WHERE UserId IN (' + identifier_list + ');') != '0':
                    raise RuntimeError('Customer ownership/history changed; retain fixture rather than delete.')
                q('USE ticket_local; START TRANSACTION; DELETE FROM LocalCustomerSessions WHERE UserId IN (' + identifier_list + '); DELETE FROM LocalCustomers WHERE UserId IN (' + identifier_list + '); COMMIT;')
            report.update(fixture.cleanup())
            report['customer_fixtures_cleaned'] = not ids()
            if not all(report.get(key) for key in ('existing_data_and_rights_preserved', 'existing_audit_preserved', 'fixtures_cleaned', 'customer_fixtures_cleaned')):
                report['result'] = 'FAIL'
        except Exception as error:
            report['result'] = 'FAIL'
            report['cleanup_error'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
        report['requests'] = admin.requests + staff.requests + fixture.extra_requests
        encoded = json.dumps(report, indent=2) + '\n'
        for name in ('customer-operations-http.json', 'customer-operations-http-' + run + '.json'):
            (local_db.RUNTIME / name).write_text(encoded, encoding='utf-8')
        print(json.dumps({key: val for key, val in report.items() if key != 'checks'} | {'checks': len(report['checks'])}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
