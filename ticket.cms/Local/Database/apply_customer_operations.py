"""Apply only031 after exact isolated proof; reject all object/version collisions."""
import datetime
import hashlib
import json
import sys

from build_customer_operations_sql import ROOT, VERSION, DESCRIPTION, NAMES, TABLES, VIEWS, generate
from build_hall_operations_sql import procedure
import local_db
from operations_testing import snapshot


def main():
    local_db.verify_instance()
    q, sql = local_db.mysql_query, generate()
    digest = hashlib.sha256(sql.encode()).hexdigest()
    evidence = json.loads((local_db.RUNTIME / 'customer-operations-isolated.json').read_text(encoding='utf-8'))
    if sql != (ROOT / '031-customer-operations.sql').read_text(encoding='utf-8') or evidence.get('result') != 'PASS' or evidence.get('candidate_sha256') != digest or not evidence.get('fixture_cleaned') or not evidence.get('working_data_rights_routines_preserved'):
        raise RuntimeError('Exact clean isolated customer proof required.')
    verify_only = '--verify-deployed' in sys.argv
    if q('SELECT MAX(Version) FROM ticket_local.SchemaVersions;') != ('16' if verify_only else '15'):
        raise RuntimeError('Expected version15; inspect runtime rather than replaying migration.')
    names = ','.join("'" + name + "'" for name in NAMES)
    objects = ','.join("'" + name + "'" for name in TABLES + VIEWS)
    if not verify_only and (q("SELECT COUNT(*) FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME IN (" + names + ');') != '0' or q("SELECT COUNT(*) FROM information_schema.TABLES WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME IN (" + objects + ');') != '0'):
        raise RuntimeError('Customer object collision; nothing applied.')
    old_tables = [(schema, table) for schema in ('ticket_local', 'cms_admin_local') for table in q("SELECT TABLE_NAME FROM information_schema.TABLES WHERE TABLE_SCHEMA='" + schema + "' AND TABLE_TYPE='BASE TABLE' ORDER BY TABLE_NAME;").splitlines()]

    def data():
        return {schema + '.' + table: snapshot(schema, table, 'Version<>16' if schema == 'ticket_local' and table.lower() == 'schemaversions' else '1=1') for schema, table in old_tables}

    old_routines_sql = "SELECT ROUTINE_SCHEMA,ROUTINE_NAME,ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA IN ('ticket_local','cms_admin_local') AND ROUTINE_NAME NOT IN (" + names + ') ORDER BY ROUTINE_SCHEMA,ROUTINE_NAME;'
    old_views_sql = "SELECT TABLE_SCHEMA,TABLE_NAME,VIEW_DEFINITION FROM information_schema.VIEWS WHERE TABLE_SCHEMA IN ('ticket_local','cms_admin_local') AND TABLE_NAME NOT IN (" + objects + ') ORDER BY TABLE_SCHEMA,TABLE_NAME;'
    baseline, routines, views = data(), q(old_routines_sql), q(old_views_sql)
    grants = q("SHOW GRANTS FOR 'ticket_app'@'127.0.0.1';")
    report = {'result': 'IN_PROGRESS', 'decision': 'DEC-A23', 'migration': '031-customer-operations.sql', 'candidate_sha256': digest, 'applied': False, 'verification_only': verify_only}
    normalize = lambda text: ''.join(text.split()).lower()
    try:
        local_db.verify_instance()
        if not verify_only:
            q(sql)
            report['applied'] = True
        report['bodies_match'] = all(normalize((lambda block: block[block.index('main: BEGIN'):block.rindex('END$$')+3])(procedure(sql, name))) == normalize(q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")) for name in NAMES)
        after = data()
        report['changed_tables'] = [name for name in baseline if baseline[name] != after[name]]
        report['old_data_rights_versions_preserved'] = baseline == after
        report['other_routines_preserved'] = routines == q(old_routines_sql)
        report['other_views_preserved'] = views == q(old_views_sql)
        report['db_grants_preserved'] = grants == q("SHOW GRANTS FOR 'ticket_app'@'127.0.0.1';")
        report['new_customer_storage_empty'] = all(q('SELECT COUNT(*) FROM ticket_local.' + table + ';') == '0' for table in TABLES)
        report['version16_matches'] = q('SELECT Description FROM ticket_local.SchemaVersions WHERE Version=16;') == DESCRIPTION
        report['result'] = 'PASS' if all(report[key] for key in ('bodies_match', 'old_data_rights_versions_preserved', 'other_routines_preserved', 'other_views_preserved', 'db_grants_preserved', 'new_customer_storage_empty', 'version16_matches')) else 'FAIL'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
        # DDL auto-commits. Remove only known new empty objects if version was never recorded.
        if q('SELECT COUNT(*) FROM ticket_local.SchemaVersions WHERE Version=16;') == '0':
            present = q("SELECT TABLE_NAME FROM information_schema.TABLES WHERE TABLE_SCHEMA='ticket_local' AND TABLE_TYPE='BASE TABLE' AND TABLE_NAME IN (" + objects + ');').splitlines()
            if all(q('SELECT COUNT(*) FROM ticket_local.' + table + ';') == '0' for table in present):
                cleanup = ['USE ticket_local;'] + ['DROP PROCEDURE IF EXISTS ' + name + ';' for name in NAMES] + ['DROP VIEW IF EXISTS ' + name + ';' for name in reversed(VIEWS)] + ['DROP TABLE IF EXISTS ' + name + ';' for name in reversed(TABLES)]
                q('\n'.join(cleanup))
                report['partial_empty_objects_removed'] = True
    finally:
        report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        (local_db.RUNTIME / ('customer-operations-deployed-verification.json' if verify_only else 'customer-operations-migration.json')).write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps(report))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
