"""Admin transaction/last-admin checks in newly created UUID schemas only."""

import concurrent.futures
import datetime
import hashlib
import json
from pathlib import Path
import uuid

import local_db


def main():
    local_db.verify_instance()
    run = uuid.uuid4().hex
    schemas = {'cms_admin_local': 'cms_auth_test_' + run, 'ticket_local': 'business_auth_test_' + run}
    admin = schemas['cms_admin_local']
    created = []
    checks = []
    report = {'result': 'IN_PROGRESS', 'fixture_run': run, 'user_schemas_mutated': False}

    def require(value, description):
        if not value:
            raise RuntimeError(description)
        checks.append(description)

    def call(procedure, payload, actor=1):
        assert procedure.startswith('CMS_SP_') and procedure.replace('_', '').isalnum()
        value = json.dumps({'context': {'UserID': actor, 'Username': 'isolated-owner', 'request_id': run}, 'payload': payload}).encode('utf-8').hex()
        result = json.loads(local_db.mysql_query('USE ' + admin + '; CALL ' + procedure + '(CONVERT(0x' + value + ' USING utf8mb4),@result); SELECT @result;'))
        if not {'ResponseCode', 'Description', 'Data', 'ErrorCode'}.issubset(result):
            raise RuntimeError('Admin envelope contract mismatch.')
        return result

    def code(procedure, payload, actor=1):
        return call(procedure, payload, actor)['ResponseCode']

    def digest():
        return hashlib.sha256(local_db.mysql_query('CHECKSUM TABLE ' + admin + '.AdminUsers,' + admin + '.AdminUserFunctionRights;').encode('utf-8')).digest()

    def permission(function, read=True, insert=False, update=False, delete=False):
        return {'FunctionID': function, 'IsGrant': read, 'IsRead': read, 'IsInsert': insert, 'IsUpdate': update, 'IsDelete': delete}

    try:
        for schema in schemas.values():
            require(local_db.mysql_query("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='" + schema + "';") == '0', 'Fresh isolated schema name verified')
            local_db.mysql_query('CREATE DATABASE ' + schema + ' CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;')
            created.append(schema)
        for migration in local_db.MIGRATIONS[:7]:
            sql = (Path(__file__).parent / migration).read_text(encoding='utf-8')
            for original, test in schemas.items():
                sql = sql.replace(original, test)
            if migration == '007-seed.sql':
                sql = "SET @local_admin_username='isolated-owner',@local_admin_hash='11111111111111111111111111111111',@local_staff_hash='22222222222222222222222222222222';\n" + sql
            local_db.mysql_query(sql)
        before = digest()
        require(code('CMS_SP_User_Save', {'UserID': 1, 'IsLock': True}) < 0, 'Last active admin cannot be locked')
        require(code('CMS_SP_User_Save', {'UserID': 1, 'Status': False}) < 0, 'Last active admin cannot be deactivated')
        require(code('CMS_SP_User_Delete', {'UserID': 1}) < 0, 'Last active admin cannot be deleted')
        require(code('CMS_SP_UserFunction_SaveMatrix', {'TargetUserID': 1, 'IsAdministrator': False, 'Permissions': []}) < 0, 'Last active admin cannot be demoted via rights matrix')
        require(digest() == before, 'All failed last-admin operations rolled back')

        payload = {'UserID': 0, 'Username': 'owned-' + run, 'FullName': 'Isolated fixture', 'Password': '33333333333333333333333333333333', 'Status': True}
        result = call('CMS_SP_User_Save', payload)
        require(result['ResponseCode'] == 1, 'Admin creates staff fixture through canonical procedure')
        staff = result['Data']['UserID']
        require(code('CMS_SP_User_Save', {'UserID': staff, 'IsAdministrator': True}, staff) == -403, 'Staff cannot elevate itself')
        require(code('CMS_SP_UserFunction_SaveMatrix', {'TargetUserID': staff, 'Permissions': [permission(12)]}, staff) == -403, 'Staff cannot grant its own rights')
        require(code('CMS_SP_User_GetList', {'PageIndex': 1, 'PageSize': 10}, staff) == -403, 'Unprivileged staff cannot enumerate accounts')
        require(code('CMS_SP_UserFunction_SaveMatrix', {'TargetUserID': staff, 'Permissions': [permission(12), permission(2147483647)]}) < 0, 'Mixed valid/missing function matrix rejected')
        require(code('CMS_SP_Auth_CheckPermission', {'ActionName': 'ManagerUserLog'}, staff) == -403, 'Failed matrix commits no earlier grant')
        require(code('CMS_SP_UserFunction_SaveMatrix', {'TargetUserID': staff, 'Permissions': [permission(12, update=True)]}) == 1, 'Canonical rights matrix grants independent operation')
        rights = call('CMS_SP_Auth_CheckPermission', {'ActionName': 'ManagerUserLog'}, staff)['Data']
        require(rights['is_update'] and rights['is_read'] and not rights['is_insert'] and not rights['is_delete'], 'Effective rights retain independent R/I/U/D flags')
        require(code('CMS_SP_UserFunction_SaveMatrix', {'TargetUserID': staff, 'Permissions': [permission(13)]}) == 1 and code('CMS_SP_Auth_CheckPermission', {'ActionName': 'ManagerUserLog'}, staff) == 1, 'Patching another function preserves existing grant')
        require(code('CMS_SP_UserFunction_SaveMatrix', {'TargetUserID': staff, 'Permissions': [permission(12, read=False)]}) == 1 and code('CMS_SP_Auth_CheckPermission', {'ActionName': 'ManagerUserLog'}, staff) == -403, 'Explicit revocation effective immediately')
        require(code('CMS_SP_User_Save', {'UserID': staff, 'PasswordOld': 'wrong', 'Password': '44444444444444444444444444444444'}, staff) < 0, 'Wrong old password cannot change credentials')
        require(code('CMS_SP_User_Save', {'UserID': staff, 'PasswordOld': payload['Password'], 'Password': '44444444444444444444444444444444'}, staff) == 1, 'Staff changes its own password with correct old hash')
        require(code('CMS_SP_User_Authenticate', {'Username': payload['Username'], 'Password': payload['Password']}, 0) < 0 and code('CMS_SP_User_Authenticate', {'Username': payload['Username'], 'Password': '44444444444444444444444444444444'}, 0) == 1, 'Old password denied and new password accepted')
        race_payload = dict(payload, Username='race-' + run)
        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
            codes = list(pool.map(lambda _: code('CMS_SP_User_Save', race_payload), range(2)))
        require(sorted(codes) == [-51, 1], 'Concurrent duplicate usernames have exactly one winner')

        parent = call('CMS_SP_Function_Save', {'FunctionID': 0, 'FunctionName': 'Parent ' + run, 'ActionName': 'Parent' + run, 'ParentID': 0, 'Order': 1})['Data']['FunctionID']
        child = call('CMS_SP_Function_Save', {'FunctionID': 0, 'FunctionName': 'Child ' + run, 'ActionName': 'Child' + run, 'ParentID': parent, 'Order': 2})['Data']['FunctionID']
        require(code('CMS_SP_Function_Delete', {'FunctionID': parent}) < 0, 'Cannot delete function with children')
        require(code('CMS_SP_Function_UpdateOrder', [{'FunctionID': parent, 'ParentID': child, 'OrderNo': 5}, {'FunctionID': child, 'ParentID': parent, 'OrderNo': 6}]) < 0, 'Function reorder cycle rejected')
        detail = call('CMS_SP_Function_GetDetail', {'TargetFunctionID': parent})['Data']
        require(detail['parent_id'] == 0 and detail['order_no'] == 1, 'Invalid function order batch rolls back all changes')
        require(code('CMS_SP_Function_UpdateOrder', [{'FunctionID': child, 'ParentID': parent, 'OrderNo': 9}]) == 1, 'Valid function reorder persists')
        require(code('CMS_SP_Function_Delete', {'FunctionID': child}) == 1 and code('CMS_SP_Function_Delete', {'FunctionID': parent}) == 1, 'Delete inactive child then parent fixtures')
        report['result'] = 'PASS'
    except Exception:
        report['result'] = 'FAIL'
        raise
    finally:
        local_db.verify_instance()
        for schema in reversed(created):
            if schema not in schemas.values() or not schema.endswith(run):
                raise RuntimeError('Isolated schema cleanup ownership mismatch.')
            local_db.mysql_query('DROP DATABASE ' + schema + ';')
        clean = all(local_db.mysql_query("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='" + schema + "';") == '0' for schema in created)
        report.update({'checks': checks, 'cleanup_verified': clean, 'completed_at': datetime.datetime.now().astimezone().isoformat()})
        if not clean:
            report['result'] = 'FAIL'
        (local_db.RUNTIME / 'admin-isolated.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps({'result': report['result'], 'checks': len(checks), 'cleanup_verified': clean, 'user_schemas_mutated': False}))


if __name__ == '__main__':
    main()
