"""CMS account/grant lifecycle using only a newly created UUID staff fixture."""

import datetime
import hashlib
import json
import secrets
import uuid

from content_acceptance import CmsSession
import local_db


def main():
    local_db.verify_instance()
    credentials = local_db.load_credentials()
    run = 'adm-' + uuid.uuid4().hex
    password = 'Aa1!' + secrets.token_hex(18)
    created_id = 0
    checks = []
    report = {'result': 'IN_PROGRESS', 'fixture_run': run}
    admin = CmsSession()
    staff = CmsSession()

    def require(value, description):
        if not value:
            raise RuntimeError(description)
        checks.append(description)

    def post(path, data):
        status, final_path, content = admin.request(5610, path, data)
        if status != 200 or final_path != '/' + path:
            raise RuntimeError('Admin CMS request failed: ' + path)
        return json.loads(content)

    def user():
        value = local_db.mysql_query('SELECT JSON_OBJECT(\'UserID\',UserID,\'FullName\',FullName,\'PasswordHash\',PasswordHash,\'IsAdministrator\',IsAdministrator,\'Status\',Status,\'IsDeleted\',IsDeleted,\'CreatedUser\',CreatedUser) FROM cms_admin_local.AdminUsers WHERE UserID=' + str(created_id) + ';')
        return json.loads(value)

    try:
        admin.login(credentials['admin_username'], credentials['admin_password'])
        admin.open_page('Home/ManagerUser')
        payload = {'Username': run, 'FullName': run, 'Email': run + '@example.invalid', 'Password': password,
                   'ConfirmPassword': password, 'Status': 'true', 'IsAdministrator': 'false', 'CreatedUser': 'forged-admin'}
        require(post('Home/SaveDataUser', dict(payload, ConfirmPassword='mismatch')).get('ResponseCode', 0) < 0, 'CMS rejects mismatched password confirmation')
        require(local_db.mysql_query("SELECT COUNT(*) FROM cms_admin_local.AdminUsers WHERE Username='" + run + "';") == '0', 'Invalid account create writes no user')
        require(post('Home/SaveDataUser', payload).get('ResponseCode') == 1, 'CMS creates run-owned staff')
        created_id = int(local_db.mysql_query("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + run + "';"))
        require(user()['CreatedUser'] == credentials['admin_username'] and not user()['IsAdministrator'], 'CMS account actor comes from session; staff stays non-admin')
        require(post('Home/SaveDataUser', payload).get('ResponseCode', 0) < 0, 'CMS duplicate username rejected')
        edit = dict(payload, UserID=created_id, FullName=run + '-edited', Password='', ConfirmPassword='')
        require(post('Home/SaveDataUser', edit).get('ResponseCode') == 1 and user()['FullName'] == run + '-edited', 'CMS edits own staff fixture')
        require(user()['PasswordHash'] == hashlib.md5(password.encode('utf-8')).hexdigest(), 'Blank edit password preserves saved hash')
        staff.login(run, password)
        _, final_path, _ = staff.request(5610, 'Home/ManagerUser')
        require(final_path == '/forbidden', 'New staff cannot access employee administration')
        _, final_path, _ = staff.request(5610, 'Home/SaveDataUser', dict(edit, IsAdministrator='true'))
        require(final_path == '/forbidden' and not user()['IsAdministrator'], 'Direct CMS self-elevation denied without DB write')
        venue_function = int(local_db.mysql_query("SELECT FunctionID FROM cms_admin_local.AdminFunctions WHERE ActionName='VenueManager';"))
        grant = {'UserId': created_id, 'ListAddGrant[0].FunctionId': venue_function,
                 'ListAddGrant[0].IsGrant': 'true', 'ListAddGrant[0].IsInsert': 'false',
                 'ListAddGrant[0].IsUpdate': 'false', 'ListAddGrant[0].IsDelete': 'false'}
        require(post('Home/SaveGrantUser', grant).get('ResponseCode') == 1, 'CMS grants venue read to owned staff')
        require(not user()['IsAdministrator'], 'Granting module rights never promotes target to administrator')
        staff.open_page('Venue/VenueManager')
        status, final_path, _ = staff.request(5610, 'Venue/GetList?PageIndex=1&PageSize=10')
        require(status == 200 and final_path == '/Venue/GetList', 'Existing staff session receives new read grant')
        capability_function = int(local_db.mysql_query("SELECT FunctionID FROM cms_admin_local.AdminFunctions WHERE ActionName='CapabilityManage';"))
        mixed = dict(grant, **{'ListAddGrant[0].FunctionId': 2147483647, 'ListDelGrant[0].FunctionId': venue_function})
        require(post('Home/SaveGrantUser', mixed).get('ResponseCode', 0) < 0, 'Mixed matrix containing missing function rejected through CMS')
        status, final_path, _ = staff.request(5610, 'Venue/GetList?PageIndex=1&PageSize=10')
        require(status == 200 and final_path == '/Venue/GetList', 'Rejected mixed matrix preserves previous venue grant')
        mixed['ListAddGrant[0].FunctionId'] = capability_function
        require(post('Home/SaveGrantUser', mixed).get('ResponseCode') == 1 and not user()['IsAdministrator'], 'CMS grants one module and revokes another in one matrix without promotion')
        _, final_path, _ = staff.request(5610, 'Venue/GetList?PageIndex=1&PageSize=10')
        require(final_path == '/forbidden', 'Mixed matrix revokes old module immediately')
        staff.open_page('SystemManage/CapabilityManage')
        require(post('Home/SaveGrantUser', {'UserId': created_id}).get('ResponseCode') == 1, 'CMS revokes owned staff rights')
        _, final_path, _ = staff.request(5610, 'SystemManage/CapabilityManage')
        require(final_path == '/forbidden', 'Existing staff session loses revoked access')
        require(post('Home/UpdateActiveUser', {'id': created_id}).get('ResponseCode') == 1 and not user()['Status'], 'CMS deactivates owned staff')
        _, final_path, _ = staff.request(5610, 'Home/ManagerUser')
        require(final_path == '/forbidden', 'Inactive staff session denied')
        require(post('Home/UpdateActiveUser', {'id': created_id}).get('ResponseCode') == 1 and user()['Status'], 'CMS reactivates owned staff')
        result = post('Home/DeleteUser', {'id': created_id})
        require(result.get('ResponseCode') == 1 and user()['IsDeleted'], 'CMS delete returns DB success and soft-deletes owned staff')
        _, final_path, _ = staff.request(5610, 'Home/ManagerUser')
        require(final_path in ('/Account/FormLogin', '/forbidden'), 'Deleted staff session cannot access protected route')
        require(local_db.mysql_query('SELECT COUNT(*) FROM cms_admin_local.AdminUserLogs WHERE Description LIKE \'%' + run + '%\' AND FunctionID=(SELECT FunctionID FROM cms_admin_local.AdminFunctions WHERE ActionName=\'ManagerUser\');') != '0', 'CMS account management writes an audit trail')
        require(local_db.mysql_query('SELECT COUNT(*) FROM cms_admin_local.AdminUserLogs WHERE Description LIKE \'%' + run + '%\' AND FunctionID=(SELECT FunctionID FROM cms_admin_local.AdminFunctions WHERE ActionName=\'ManagerUser\') AND UserID<>(SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username=\'' + credentials['admin_username'] + '\');') == '0', 'CMS management audit records authenticated administrator')
        admin.request(5610, 'Account/LogOutTask')
        _, final_path, _ = admin.request(5610, 'Home/ManagerUser')
        require(final_path == '/Account/FormLogin', 'Logged-out CMS session cannot access protected route')
        report['result'] = 'PASS'
    except Exception:
        report['result'] = 'FAIL'
        raise
    finally:
        local_db.verify_instance()
        if created_id:
            owned = local_db.mysql_query('SELECT COUNT(*) FROM cms_admin_local.AdminUsers WHERE UserID=' + str(created_id) + " AND Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';") == '1'
            if owned:
                local_db.mysql_query('DELETE FROM cms_admin_local.AdminUserFunctionRights WHERE UserID=' + str(created_id) + '; DELETE FROM cms_admin_local.AdminUsers WHERE UserID=' + str(created_id) + " AND Username='" + run + "';")
        clean = local_db.mysql_query("SELECT COUNT(*) FROM cms_admin_local.AdminUsers WHERE Username='" + run + "';") == '0'
        report.update({'checks': checks, 'requests': admin.requests + staff.requests, 'fixture_cleanup_verified': clean,
                       'completed_at': datetime.datetime.now().astimezone().isoformat()})
        if not clean:
            report['result'] = 'FAIL'
        (local_db.RUNTIME / 'admin-management.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps({'result': report['result'], 'checks': len(checks), 'fixture_cleanup_verified': clean}))


if __name__ == '__main__':
    main()
