"""035: inclusive final second for DATETIME(6), with isolated proof and drift gates."""
import datetime
import hashlib
import json
import sys
import uuid

import local_db
from build_hall_operations_sql import procedure
from operations_testing import snapshot, working_digest, drop_owned_schema, sql_value as value

ROOT = local_db.ROOT
TARGETS = {'CMS_SP_User_GetList': ('031-customer-operations.sql', 'CreateAt'), 'CMS_SP_Ticket_GetList': ('033-ticket-operations.sql', 'CreatedAt')}
DESCRIPTION = 'Include fractional timestamps in final operation filter second'


def normalized(text):
    return ''.join(text.split()).lower()


def blocks():
    result = {}
    for name, (source, column) in TARGETS.items():
        old = procedure((ROOT / source).read_text(encoding='utf-8'), name)
        needle = column + '<=p_ToDate'
        if old.count(needle) != 2:
            raise RuntimeError('Expected count and page predicates.')
        result[name] = (old, old.replace(needle, column + '<=TIMESTAMPADD(MICROSECOND,999999,CAST(p_ToDate AS DATETIME(6)))'))
    return result


def body(block):
    return block[block.index('main: BEGIN'):block.rindex('END$$') + 3]


def generate():
    return 'USE ticket_local;\nDELIMITER $$\n' + '\n\n'.join(new for old, new in blocks().values()) + "\nDELIMITER ;\nINSERT INTO SchemaVersions(Version,Description) VALUES(18,'" + DESCRIPTION + "');\n"


def main():
    local_db.verify_instance()
    q, sql = local_db.mysql_query, generate()
    path = ROOT / '035-operations-date-precision.sql'
    mode = 'apply' if '--apply' in sys.argv else 'verify' if '--verify' in sys.argv else 'rehearse'
    if mode == 'rehearse':
        path.write_text(sql, encoding='utf-8')
    elif not path.exists() or path.read_text(encoding='utf-8') != sql:
        raise RuntimeError('Exact reviewed migration file required.')
    digest = hashlib.sha256(sql.encode()).hexdigest()
    report = {'result': 'IN_PROGRESS', 'mode': mode, 'candidate_sha256': digest, 'checks': []}
    baseline = working_digest(('SchemaVersions',))
    signatures, originals = {}, {}
    ddl_query = "SELECT ROUTINE_SCHEMA,ROUTINE_NAME,ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA IN ('ticket_local','cms_admin_local') AND ROUTINE_NAME NOT IN ('CMS_SP_User_GetList','CMS_SP_Ticket_GetList') ORDER BY ROUTINE_SCHEMA,ROUTINE_NAME;"
    other_ddl = q(ddl_query)
    grants = q("SHOW GRANTS FOR 'ticket_app'@'127.0.0.1';")
    old_versions = snapshot('ticket_local', 'SchemaVersions', 'Version<>18')

    def check(condition, label):
        if not condition:
            raise RuntimeError(label)
        report['checks'].append(label)

    def routine(schema, name):
        return q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='" + schema + "' AND ROUTINE_NAME='" + name + "';")

    def signature(schema, name):
        return q("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='" + schema + "' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;")

    created, schema, run = False, None, uuid.uuid4().hex
    try:
        check(q('SELECT MAX(Version) FROM ticket_local.SchemaVersions;') == ('18' if mode == 'verify' else '17'), 'Expected business version; no replay')
        for name, (old, new) in blocks().items():
            originals[name], signatures[name] = routine('ticket_local', name), signature('ticket_local', name)
            check(normalized(originals[name]) == normalized(body(new if mode == 'verify' else old)), 'Exact routine preimage: ' + name)
            expected_header = old[old.index('CREATE PROCEDURE'):old.index('main: BEGIN')]
            actual_header = 'CREATE PROCEDURE ' + name + '(' + ','.join(signatures[name].splitlines()) + ')'
            check(normalized(expected_header) == normalized(actual_header), 'Signature matches reviewed preimage: ' + name)
        if mode == 'apply':
            evidence = json.loads((local_db.RUNTIME / 'operations-date-rehearse.json').read_text(encoding='utf-8'))
            check(evidence.get('result') == 'PASS' and evidence.get('candidate_sha256') == digest and evidence.get('fixture_cleaned') and evidence.get('working_data_rights_preserved'), 'Exact isolated evidence required')
            report['preimage_data_hashes'] = baseline
            report['old_versions_preimage'] = old_versions
            report['routine_preimage_hashes'] = {name: hashlib.sha256(original.encode()).hexdigest() for name, original in originals.items()}
            (local_db.RUNTIME / 'operations-date-apply.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
            q(sql)
            report['applied'] = True
            (local_db.RUNTIME / 'operations-date-apply.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        elif mode == 'rehearse':
            schema = 'cms_ops_test_' + run
            q('CREATE DATABASE `' + schema + '` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;')
            created = True
            q('CREATE TABLE `' + schema + '`.LocalTestOwnership(RunID CHAR(32) PRIMARY KEY); INSERT INTO `' + schema + '`.LocalTestOwnership VALUES(' + value(run) + ');')
            for view in ('LocalCustomerRows', 'LocalTicketOrderRows'):
                metadata = q("SELECT COLUMN_NAME,COLUMN_TYPE FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='" + view + "' ORDER BY ORDINAL_POSITION;").splitlines()
                definitions = ['`' + column + '` ' + kind + ' NULL' for column, kind in (line.split('\t') for line in metadata)]
                q('CREATE TABLE `' + schema + '`.' + view + '(' + ','.join(definitions) + ');')
            for name, (old, new) in blocks().items():
                q('USE `' + schema + '`;\nDELIMITER $$\n' + old + '\nDELIMITER ;')
                check(signatures[name] == signature(schema, name), 'Rehearsal preserves signature: ' + name)
            columns = {'LocalCustomerRows': ('UserId,IsDeleted,UserCode,Fullname,Email,Phone,UserStatus,CreateAt', "1,0,'precision','precision','precision@example.invalid','0900000000',1,"), 'LocalTicketOrderRows': ('OrderID,PaymentCode,ShowName,CustomerName,CustomerEmail,CustomerPhone,SeatNames,ShowID,ScheduleId,CustomerType,OrderStatus,TransactionStatus,CreatedAt', "1,'precision','precision','precision','precision@example.invalid','0900000000','A1',1,1,'B2C','PAID','SUCCESS',")}
            for table, (names, prefix) in columns.items():
                q('INSERT INTO `' + schema + '`.' + table + '(' + names + ') VALUES(' + prefix + "'2026-11-03 23:59:59.999999');")

            def total(name, upper, lower=None, page=1):
                fields = {'p_Keyword': 'precision', 'p_FromDate': lower, 'p_ToDate': upper, 'p_PageIndex': page, 'p_PageSize': 1, 'p_ReturnResultSet': 1}
                params = [line.split('\t') for line in q("SELECT PARAMETER_MODE,PARAMETER_NAME FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='" + schema + "' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;").splitlines()]
                args = ['@' + param if direction == 'OUT' else value(fields.get(param)) for direction, param in params]
                lines = q('USE `' + schema + '`; CALL ' + name + '(' + ','.join(args) + '); SELECT CONCAT(@p_ResponseCode,\',\',@p_TotalRecords);').splitlines()
                return lines[-1], len(lines) - 1

            for name in TARGETS:
                check(total(name, '2026-11-03 23:59:59') == ('1,0', 0), 'Reproduce excluded final fractional second: ' + name)
                q('USE `' + schema + '`;\nDELIMITER $$\n' + blocks()[name][1] + '\nDELIMITER ;')
                check(total(name, '2026-11-03 23:59:59') == ('1,1', 1), 'Include full final second: ' + name)
                check(total(name, '2026-11-03 23:59:58') == ('1,0', 0), 'Exclude following second: ' + name)
                check(total(name, '2026-11-03 23:59:59', page=2) == ('1,1', 0), 'Count agrees beyond last page: ' + name)
                check(total(name, None) == ('1,1', 1), 'Null upper date stays unbounded: ' + name)
                check(total(name, '2026-11-03 23:59:59', '2026-11-04 00:00:00') == ('-2,0', 0), 'Reversed dates remain rejected: ' + name)
                table, time_column = ('LocalCustomerRows', 'CreateAt') if name == 'CMS_SP_User_GetList' else ('LocalTicketOrderRows', 'CreatedAt')
                q('UPDATE `' + schema + '`.' + table + ' SET ' + time_column + "='2026-11-04 00:00:00.000000';")
                check(total(name, '2026-11-03 23:59:59') == ('1,0', 0), 'Exclude midnight next day: ' + name)
                q('UPDATE `' + schema + '`.' + table + ' SET ' + time_column + "='9999-12-31 23:59:59.999999';")
                check(total(name, '9999-12-31 23:59:59') == ('1,1', 1), 'Maximum date has no overflow: ' + name)
        if mode in ('apply', 'verify'):
            for name, (old, new) in blocks().items():
                check(normalized(routine('ticket_local', name)) == normalized(body(new)), 'Deployed routine matches candidate: ' + name)
                check(signature('ticket_local', name) == signatures[name], 'Deployed signature preserved: ' + name)
            check(q('SELECT Description FROM ticket_local.SchemaVersions WHERE Version=18;') == DESCRIPTION, 'Version18 recorded once')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
        if mode == 'apply' and originals and q('SELECT COUNT(*) FROM ticket_local.SchemaVersions WHERE Version=18;') == '0':
            q('USE ticket_local;\nDELIMITER $$\n' + '\n'.join('DROP PROCEDURE IF EXISTS ' + name + '$$\nCREATE PROCEDURE ' + name + '(' + ','.join(signatures[name].splitlines()) + ')\n' + originals[name] + '$$' for name in originals) + '\nDELIMITER ;')
            report['affected_routines_restored'] = all(normalized(routine('ticket_local', name)) == normalized(originals[name]) for name in originals)
    finally:
        if created:
            drop_owned_schema(schema, run)
            report['fixture_cleaned'] = q("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='" + schema + "';") == '0'
        after = working_digest(('SchemaVersions',))
        report['changed_tables'] = [name for name in baseline if baseline[name] != after.get(name)]
        report['working_data_rights_preserved'] = baseline == after
        report['other_routines_preserved'] = other_ddl == q(ddl_query)
        report['grants_preserved'] = grants == q("SHOW GRANTS FOR 'ticket_app'@'127.0.0.1';")
        report['old_versions_preserved'] = old_versions == snapshot('ticket_local', 'SchemaVersions', 'Version<>18')
        if not all(report[key] for key in ('working_data_rights_preserved', 'other_routines_preserved', 'grants_preserved', 'old_versions_preserved')):
            report['result'] = 'FAIL'
        report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        (local_db.RUNTIME / ('operations-date-' + mode + '.json')).write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps({key: val for key, val in report.items() if key != 'preimage_data_hashes'}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
