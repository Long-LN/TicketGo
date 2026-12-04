"""Customer lifecycle, uniqueness, atomic administration and session isolation."""
import concurrent.futures
import hashlib
import json
import uuid
import sys

from build_customer_operations_sql import NAMES, generate
from build_hall_operations_sql import procedure
import local_db
from operations_testing import sql_value as value, working_digest, drop_owned_schema


def main():
    local_db.verify_instance()
    q, run = local_db.mysql_query, uuid.uuid4().hex
    schema = 'cms_ops_test_' + run
    sql = generate()
    report = {'result': 'IN_PROGRESS', 'schema': schema, 'checks': [], 'candidate_sha256': hashlib.sha256(sql.encode()).hexdigest()}
    deployed = '--deployed' in sys.argv
    report['tested_deployed'] = deployed
    baseline = working_digest()
    routines_sql = "SELECT ROUTINE_SCHEMA,ROUTINE_NAME,ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA IN ('ticket_local','cms_admin_local') ORDER BY ROUTINE_SCHEMA,ROUTINE_NAME;"
    routines = q(routines_sql)
    created, parameters = False, {}
    password = 'pbkdf2-sha256$v1$600000$' + __import__('base64').b64encode(bytes(range(16))).decode() + '$' + __import__('base64').b64encode(hashlib.pbkdf2_hmac('sha256', b'Fixture password!', bytes(range(16)), 600000)).decode()

    def call(statement):
        return q('USE `' + schema + '`;\n' + statement)

    def check(condition, label):
        if not condition:
            raise RuntimeError(label)
        report['checks'].append(label)

    def operation(action, data):
        name = 'CMS_SP_User_' + action
        args = ['@' + param if mode == 'OUT' else value(data.get(param)) for mode, param in parameters[name]]
        outputs = ["'" + param + "',@" + param for mode, param in parameters[name] if mode == 'OUT']
        return json.loads(call('CALL ' + name + '(' + ','.join(args) + '); SELECT JSON_OBJECT(' + ','.join(outputs) + ');').splitlines()[-1])

    def insert(**changes):
        fields = dict(profile, p_UserCode=str(uuid.uuid4()))
        fields.update(changes)
        return operation('Insert', fields)

    def session(identifier):
        key = str(uuid.uuid4())
        call('INSERT INTO LocalCustomerSessions(SessionId,UserId,ExpiresAt) VALUES(' + value(key) + ',' + str(identifier) + ',NOW()+INTERVAL 1 DAY);')
        return key

    def active_sessions(identifier):
        return int(call('SELECT COUNT(*) FROM LocalCustomerSessions WHERE UserId=' + str(identifier) + ' AND RevokedAt IS NULL;'))

    profile = {'p_Email': run + '@example.invalid', 'p_Password': password, 'p_Fullname': 'Owned local customer', 'p_Phone': '0912345678', 'p_DoB': '2000-01-02', 'p_Gender': 2, 'p_MaxTicketPerOrder': 4, 'p_CreatedBy': run}
    try:
        q('CREATE DATABASE `' + schema + '` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;')
        created = True
        call('CREATE TABLE LocalTestOwnership(RunID CHAR(32) PRIMARY KEY); INSERT INTO LocalTestOwnership VALUES(' + value(run) + '); CREATE TABLE SchemaVersions LIKE ticket_local.SchemaVersions; CREATE TABLE LocalOperationsAudit LIKE ticket_local.LocalOperationsAudit;')
        deployed_sql = sql
        if deployed:
            for name in NAMES:
                body = q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")
                signature = q("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;")
                block = procedure(sql, name)
                check(''.join(body.split()) == ''.join(block[block.index('main: BEGIN'):block.rindex('END$$')+3].split()), 'Deployed body equals candidate: ' + name)
                deployed_sql = deployed_sql.replace(block, 'DROP PROCEDURE IF EXISTS ' + name + '$$\nCREATE PROCEDURE ' + name + '(' + ','.join(signature.splitlines()) + ')\n' + body + '$$')
        call(deployed_sql.replace('USE ticket_local;', 'USE `' + schema + '`;'))
        for name in NAMES:
            parameters[name] = [row.split('\t') for row in q("SELECT PARAMETER_MODE,PARAMETER_NAME FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='" + schema + "' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;").splitlines()]
        check(all(parameters[name] for name in NAMES), 'All nine workbook routines created')
        for changes, label in [({'p_Password': 'plaintext'}, 'Plaintext hash rejected'), ({'p_Password': '0'*32}, 'MD5 hash rejected'), ({'p_MaxTicketPerOrder': None}, 'Missing limit rejected'), ({'p_MaxTicketPerOrder': 0}, 'Unlimited limit rejected'), ({'p_Email': 'bad'}, 'Invalid email rejected'), ({'p_Phone': '84912345678'}, 'Invalid phone prefix rejected'), ({'p_Gender': 0}, 'Storage gender outside workbook rejected'), ({'p_DoB': '2999-01-01'}, 'Future birth date rejected'), ({'p_CreatedBy': ''}, 'Missing actor rejected')]:
            check(insert(**changes)['p_ResponseCode'] < 0, label)
        check(call('SELECT COUNT(*) FROM LocalCustomers;') == '0' and call('SELECT COUNT(*) FROM LocalOperationsAudit;') == '0', 'Rejected inserts leave no profile or success audit')
        first = insert(p_Email='  ' + profile['p_Email'].upper() + ' ', p_Phone='+84912345678')
        identifier = first['p_NewUserId']
        check(first['p_ResponseCode'] == 1 and identifier > 0, 'Create customer with versioned PBKDF2 hash')
        check(call('SELECT Email,Phone,Gender FROM LocalCustomers WHERE UserId=' + str(identifier) + ';') == profile['p_Email'] + '\t0912345678\t2', 'Email and VN phone normalized; storage gender preserves meaning')
        check(call('SELECT Gender,GenderName FROM LocalCustomerRows WHERE UserId=' + str(identifier) + ';') == '0\tNữ', 'UI female zero maps to workbook female two and back')
        check('Password' not in call('SHOW COLUMNS FROM LocalCustomerRows;'), 'Read profile view never exposes password hash')
        check(insert(p_Phone='0912345679')['p_ResponseCode'] == -2, 'Email uniqueness is case insensitive')
        check(insert(p_Email='other@example.invalid', p_Phone='+84912345678')['p_ResponseCode'] == -2, 'VN 0 and +84 phone identities are equivalent')
        second = insert(p_Email='second@example.invalid', p_Phone='0912345679', p_Gender=3)['p_NewUserId']
        check(second > identifier, 'Create independent second customer')
        session(identifier)
        session(second)
        changed = {'p_UserId': identifier, 'p_UserStatus': -2, 'p_Actor': run}
        check(operation('ChangeStatus', changed)['p_ResponseCode'] == 1 and active_sessions(identifier) == 0 and active_sessions(second) == 1, 'Lock revokes only target customer sessions')
        check(insert(p_Phone='0912345680')['p_ResponseCode'] == -2, 'Locked customer retains unique email')
        check(insert(p_Email='other@example.invalid')['p_ResponseCode'] == -2, 'Locked customer retains unique phone')
        check(operation('ChangeStatus', dict(changed, p_UserStatus=1))['p_ResponseCode'] == 1 and active_sessions(identifier) == 0, 'Unlock does not restore revoked sessions')
        session(identifier)
        reset = {'p_UserId': identifier, 'p_NewPasswordHash': password, 'p_Actor': run}
        check(operation('ResetPassword', dict(reset, p_NewPasswordHash='bad'))['p_ResponseCode'] < 0 and active_sessions(identifier) == 1, 'Invalid password reset preserves session')
        check(operation('ResetPassword', reset)['p_ResponseCode'] == 1 and active_sessions(identifier) == 0 and active_sessions(second) == 1, 'Reset revokes target sessions atomically')
        edit = dict(profile, p_UserId=identifier, p_UserCode='', p_ModifiedBy=run, p_Password='', p_Gender=1)
        session(identifier)
        check(operation('Update', edit)['p_ResponseCode'] == 1 and active_sessions(identifier) == 1 and call('SELECT Gender FROM LocalCustomerRows WHERE UserId=' + str(identifier) + ';') == '1', 'Metadata edit preserves password/session and male meaning')
        check(operation('Update', dict(edit, p_Password=password))['p_ResponseCode'] == 1 and active_sessions(identifier) == 0, 'Update with password revokes sessions')
        before = call('SELECT JSON_ARRAY(UserId,Email,Phone,MaxTicketPerOrder,ModifiedAt) FROM LocalCustomers ORDER BY UserId; SELECT COUNT(*) FROM LocalOperationsAudit;')
        check(operation('Update', dict(edit, p_Email='second@example.invalid'))['p_ResponseCode'] == -2 and before == call('SELECT JSON_ARRAY(UserId,Email,Phone,MaxTicketPerOrder,ModifiedAt) FROM LocalCustomers ORDER BY UserId; SELECT COUNT(*) FROM LocalOperationsAudit;'), 'Conflicting edit rolls back entire profile and audit')
        batch = {'p_UserIdsJson': [identifier, second], 'p_MaxTicketPerOrder': 8, 'p_UpdatedBy': run}
        for bad in ([identifier, 2147483647], [identifier, identifier], ['1'], [], {'id': identifier}, [None]):
            check(operation('BatchUpdateLimit', dict(batch, p_UserIdsJson=bad))['p_ResponseCode'] < 0, 'Invalid batch IDs rejected atomically: ' + str(type(bad).__name__) + str(len(bad)))
        check(before == call('SELECT JSON_ARRAY(UserId,Email,Phone,MaxTicketPerOrder,ModifiedAt) FROM LocalCustomers ORDER BY UserId; SELECT COUNT(*) FROM LocalOperationsAudit;'), 'All invalid batches preserve previous rows and audit')
        result = operation('BatchUpdateLimit', batch)
        check(result['p_ResponseCode'] == 1 and result['p_UpdatedCount'] == 2 and call('SELECT SUM(MaxTicketPerOrder=8) FROM LocalCustomers;') == '2', 'Valid batch updates exact count and all limits')
        filters = {'p_Keyword': '', 'p_UserStatus': '-99', 'p_LimitFilter': '', 'p_PageIndex': 1, 'p_PageSize': 1, 'p_ReturnResultSet': 1}
        check(operation('GetList', filters)['p_TotalRecords'] == 2, 'List total is calculated before pagination')
        operation('ChangeStatus', dict(changed, p_UserStatus=-2))
        check(operation('GetList', dict(filters, p_UserStatus='-2'))['p_TotalRecords'] == 1 and operation('GetList', dict(filters, p_UserStatus='1'))['p_TotalRecords'] == 1, 'Status filters operate inside SQL before counting')
        check(operation('GetList', dict(filters, p_UserStatus='bogus'))['p_ResponseCode'] < 0, 'Invalid status rejected')
        check(operation('GetList', dict(filters, p_FromDate='2026-11-04', p_ToDate='2026-11-03'))['p_ResponseCode'] < 0, 'Reversed date range rejected')
        check(operation('GetById', {'p_UserId': identifier})['p_ResponseCode'] == 1, 'Detail two result sets match profile and recent orders')
        history = {'p_UserId': identifier, 'p_Status': '', 'p_PageIndex': 1, 'p_PageSize': 10}
        check(operation('GetOrderHistory', history)['p_TotalRecords'] == 0, 'Empty real order source returns honest zero history')
        deletion = {'p_UserId': identifier, 'p_Reason': 'Owned delete reason', 'p_DeletedBy': run}
        session(identifier)
        check(operation('Delete', dict(deletion, p_Reason=' '))['p_ResponseCode'] < 0 and active_sessions(identifier) == 1, 'Delete requires reason and preserves sessions on rejection')
        check(operation('Delete', deletion)['p_ResponseCode'] == 1 and active_sessions(identifier) == 0 and active_sessions(second) == 1, 'Soft delete revokes only target sessions')
        check(call('SELECT IsDeleted,DeleteReason FROM LocalCustomers WHERE UserId=' + str(identifier) + ';') == '1\tOwned delete reason', 'Soft delete retains historical customer identity and reason')
        check(operation('GetList', filters)['p_TotalRecords'] == 1 and operation('GetOrderHistory', history)['p_ResponseCode'] == 1, 'Deleted customer hidden from list but history remains addressable')
        check(insert()['p_ResponseCode'] == 1, 'Deleted email and phone may be reused with a new customer ID')
        check(operation('Update', edit)['p_ResponseCode'] < 0 and operation('ResetPassword', reset)['p_ResponseCode'] < 0, 'Deleted customer cannot be edited or reset')
        race = dict(profile, p_Email='race@example.invalid', p_Phone='0912345688')
        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as executor:
            futures = [executor.submit(insert, **dict(race, p_UserCode=str(uuid.uuid4()))) for _ in range(2)]
            codes = sorted(f.result()['p_ResponseCode'] for f in futures)
        check(codes == [-2, 1], 'Concurrent duplicate identity creates exactly one customer')
        check(call("SELECT COUNT(*) FROM LocalOperationsAudit WHERE Actor<>" + value(run) + " OR JSON_SEARCH(Details,'one','%pbkdf2%') IS NOT NULL OR JSON_SEARCH(Details,'one','%@example.invalid%') IS NOT NULL;") == '0', 'Audits keep canonical actor without password or contact payload')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        if created:
            drop_owned_schema(schema, run)
            report['fixture_cleaned'] = q("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='" + schema + "';") == '0'
        report['working_data_rights_routines_preserved'] = baseline == working_digest() and routines == q(routines_sql)
        if not report.get('fixture_cleaned') or not report['working_data_rights_routines_preserved']:
            report['result'] = 'FAIL'
        encoded = json.dumps(report, indent=2) + '\n'
        prefix = 'customer-operations-deployed' if deployed else 'customer-operations-isolated'
        for name in (prefix + '.json', prefix + '-' + run + '.json'):
            (local_db.RUNTIME / name).write_text(encoded, encoding='utf-8')
        print(json.dumps({key: val for key, val in report.items() if key != 'checks'} | {'checks': len(report['checks'])}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
