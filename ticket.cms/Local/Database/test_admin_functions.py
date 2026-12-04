"""Real CMS function CRUD/tree checks; exact UUID function IDs only."""

import datetime
import json
import uuid

from content_acceptance import CmsSession
import local_db


def main():
    local_db.verify_instance()
    credentials = local_db.load_credentials()
    run = 'func-' + uuid.uuid4().hex
    actions = [run + '-parent', run + '-child']
    owned = []
    checks = []
    session = CmsSession()
    staff = CmsSession()
    report = {'result': 'IN_PROGRESS', 'fixture_run': run}

    def require(value, description):
        if not value:
            raise RuntimeError(description)
        checks.append(description)

    def post(path, data):
        status, final_path, content = session.request(5610, path, data)
        if status != 200 or final_path != '/' + path:
            raise RuntimeError('CMS function request failed: ' + path)
        return json.loads(content)

    try:
        session.login(credentials['admin_username'], credentials['admin_password'])
        session.open_page('Home/ManagerFunction')
        payload = {'FunctionID': 0, 'FunctionName': run + '-parent', 'ActionName': actions[0], 'ParentID': 0,
                   'Order': 1, 'IsActive': 'false', 'IsDisplay': 'false', 'Url': '/fixture/' + run, 'CssIcon': ''}
        require(post('Home/SaveDataFunction', dict(payload, FunctionName='')).get('ResponseCode', 0) < 0, 'CMS empty function name rejected')
        require(post('Home/SaveDataFunction', payload).get('ResponseCode') == 1, 'CMS creates owned root function')
        parent = int(local_db.mysql_query("SELECT FunctionID FROM cms_admin_local.AdminFunctions WHERE ActionName='" + actions[0] + "';"))
        owned.append(parent)
        require(post('Home/SaveDataFunction', payload).get('ResponseCode', 0) < 0, 'CMS duplicate function action rejected')
        child_payload = dict(payload, FunctionName=run + '-child', ActionName=actions[1], ParentID=parent, Order=2, Url='/fixture/' + run + '-child')
        require(post('Home/SaveDataFunction', child_payload).get('ResponseCode') == 1, 'CMS creates owned child function')
        child = int(local_db.mysql_query("SELECT FunctionID FROM cms_admin_local.AdminFunctions WHERE ActionName='" + actions[1] + "';"))
        owned.append(child)
        require(post('Home/SaveDataFunction', dict(payload, FunctionID=parent, ParentID=child)).get('ResponseCode', 0) < 0, 'CMS rejects function tree cycle')
        require(local_db.mysql_query('SELECT IFNULL(ParentID,0) FROM cms_admin_local.AdminFunctions WHERE FunctionID=' + str(parent) + ';') == '0', 'Invalid tree change preserves original parent')
        require(post('Home/DeleteFunction', {'id': parent}).get('ResponseCode', 0) < 0, 'CMS cannot delete root with existing child')
        order = {'listOrder[0].Id': child, 'listOrder[0].FatherID': parent, 'listOrder[0].Order': 9}
        require(post('Home/SaveOrderFunction', order).get('ResponseCode') == 1, 'CMS saves valid owned function order')
        require(local_db.mysql_query('SELECT OrderNo FROM cms_admin_local.AdminFunctions WHERE FunctionID=' + str(child) + ';') == '9', 'Function order persists in DB')
        staff.login('local.staff', credentials['staff_password'])
        _, final_path, _ = staff.request(5610, 'Home/SaveDataFunction', dict(payload, FunctionID=parent, FunctionName='forged-edit'))
        require(final_path == '/forbidden' and local_db.mysql_query('SELECT FunctionName FROM cms_admin_local.AdminFunctions WHERE FunctionID=' + str(parent) + ';') == run + '-parent', 'Read-only staff cannot mutate function through direct CMS route')
        require(post('Home/DeleteFunction', {'id': child}).get('ResponseCode') == 1, 'CMS deletes inactive child fixture')
        require(post('Home/DeleteFunction', {'id': parent}).get('ResponseCode') == 1, 'CMS deletes inactive parent fixture')
        require(local_db.mysql_query("SELECT COUNT(*) FROM cms_admin_local.AdminUserLogs WHERE Description LIKE '%" + run + "%' AND UserID=(SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + credentials['admin_username'] + "');") != '0', 'Function audit records authenticated administrator')
        report['result'] = 'PASS'
    except Exception:
        report['result'] = 'FAIL'
        raise
    finally:
        local_db.verify_instance()
        for identity in reversed(owned):
            local_db.mysql_query('DELETE FROM cms_admin_local.AdminFunctions WHERE FunctionID=' + str(identity) + " AND ActionName IN ('" + actions[0] + "','" + actions[1] + "');")
        clean = local_db.mysql_query("SELECT COUNT(*) FROM cms_admin_local.AdminFunctions WHERE ActionName IN ('" + actions[0] + "','" + actions[1] + "');") == '0'
        report.update({'checks': checks, 'requests': session.requests + staff.requests, 'fixture_cleanup_verified': clean,
                       'completed_at': datetime.datetime.now().astimezone().isoformat()})
        if not clean:
            report['result'] = 'FAIL'
        (local_db.RUNTIME / 'admin-functions.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps({'result': report['result'], 'checks': len(checks), 'fixture_cleanup_verified': clean}))


if __name__ == '__main__':
    main()
