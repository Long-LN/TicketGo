"""Apply only029 with exact isolated evidence and bounded affected-DDL recovery."""
import datetime
import hashlib
import json

from build_hall_operations_sql import procedure
from build_show_operations_sql import ROOT, NAMES, VERSION, DESCRIPTION, generate
import local_db
from operations_testing import snapshot


def main():
    local_db.verify_instance()
    q, sql = local_db.mysql_query, generate()
    digest = hashlib.sha256(sql.encode()).hexdigest()
    evidence = json.loads((local_db.RUNTIME / 'show-operations-isolated.json').read_text(encoding='utf-8'))
    if sql != (ROOT / '029-show-operations.sql').read_text(encoding='utf-8') or evidence.get('result') != 'PASS' or evidence.get('candidate_sha256') != digest or not evidence.get('fixture_cleaned') or not evidence.get('working_data_rights_routines_preserved'):
        raise RuntimeError('Clean isolated evidence for exact candidate required.')
    version = q('SELECT Description FROM ticket_local.SchemaVersions WHERE Version=14;')
    if version and version != DESCRIPTION:
        raise RuntimeError('Version14 collision.')
    if q('SELECT COUNT(*) FROM ticket_local.SchemaVersions WHERE Version=13;') != '1':
        raise RuntimeError('Preceding migration missing.')
    normalize = lambda body: ''.join(body.split())
    bodies, signatures, candidates = {}, {}, {}
    for name in NAMES:
        block = procedure(sql, name)
        candidates[name] = block[block.index('main: BEGIN'):block.rindex('END$$')+3]
        bodies[name] = q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")
        signatures[name] = q("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;")
        if normalize(block[block.index('CREATE PROCEDURE'):block.index('main: BEGIN')]).lower() != normalize('CREATE PROCEDURE ' + name + '(' + ','.join(signatures[name].splitlines()) + ')').lower():
            raise RuntimeError('Signature drift: ' + name)
        if version:
            valid = normalize(bodies[name]) == normalize(candidates[name])
        else:
            valid = hashlib.sha256(normalize(bodies[name]).encode()).hexdigest() == evidence['preimage_hashes'].get(name)
        if not valid:
            raise RuntimeError('Working routine drift: ' + name)
    view = q("SELECT VIEW_DEFINITION FROM information_schema.VIEWS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='LocalShowRows';")
    if not version and hashlib.sha256(view.encode()).hexdigest() != evidence.get('view_preimage_sha256'):
        raise RuntimeError('Working view drift.')
    audit_existed = q("SELECT COUNT(*) FROM information_schema.TABLES WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='LocalOperationsAudit';") == '1'
    if not version and audit_existed:
        raise RuntimeError('New audit table collision; nothing applied.')

    def data():
        result = {}
        for schema in ('ticket_local', 'cms_admin_local'):
            tables = q("SELECT TABLE_NAME FROM information_schema.TABLES WHERE TABLE_SCHEMA='" + schema + "' AND TABLE_TYPE='BASE TABLE' ORDER BY TABLE_NAME;").splitlines()
            for table in tables:
                if table.lower() == 'localoperationsaudit' and not audit_existed:
                    continue
                result[schema + '.' + table] = snapshot(schema, table, 'Version<>14' if schema == 'ticket_local' and table.lower() == 'schemaversions' else '1=1')
        return result

    baseline = data()
    others_sql = "SELECT ROUTINE_SCHEMA,ROUTINE_NAME,ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA IN ('ticket_local','cms_admin_local') AND ROUTINE_NAME NOT IN (" + ','.join("'"+name+"'" for name in NAMES) + ') ORDER BY ROUTINE_SCHEMA,ROUTINE_NAME;'
    views_sql = "SELECT TABLE_SCHEMA,TABLE_NAME,VIEW_DEFINITION FROM information_schema.VIEWS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME<>'LocalShowRows' ORDER BY TABLE_NAME;"
    others, views = q(others_sql), q(views_sql)
    grants = q("SHOW GRANTS FOR 'ticket_app'@'127.0.0.1';")
    report = {'result': 'IN_PROGRESS', 'decision': 'DEC-A23', 'migration': '029-show-operations.sql', 'candidate_sha256': digest, 'applied': False}
    try:
        if not version:
            local_db.verify_instance()
            q(sql)
            report['applied'] = True
        report['bodies_match'] = all(normalize(candidates[name]) == normalize(q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")) for name in NAMES)
        report['signatures_preserved'] = all(signatures[name] == q("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;") for name in NAMES)
        report['user_data_rights_versions_preserved'] = baseline == data()
        report['other_routines_preserved'] = others == q(others_sql)
        report['other_views_preserved'] = views == q(views_sql)
        report['db_grants_preserved'] = grants == q("SHOW GRANTS FOR 'ticket_app'@'127.0.0.1';")
        report['version14_matches'] = q('SELECT Description FROM ticket_local.SchemaVersions WHERE Version=14;') == DESCRIPTION
        report['audit_table_ready'] = q('SELECT COUNT(*) FROM ticket_local.LocalOperationsAudit;') == '0' if not audit_existed else True
        report['result'] = 'PASS' if all(v for k, v in report.items() if k.endswith(('_preserved', '_matches', '_match', '_ready'))) else 'FAIL'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
        if not version and q('SELECT COUNT(*) FROM ticket_local.SchemaVersions WHERE Version=14;') == '0':
            restore = ['DROP PROCEDURE IF EXISTS ' + name + '$$\nCREATE PROCEDURE ' + name + '(' + ','.join(signatures[name].splitlines()) + ')\n' + bodies[name] + '$$' for name in NAMES]
            q('USE ticket_local;\nDELIMITER $$\n' + '\n'.join(restore) + '\nDELIMITER ;\nCREATE OR REPLACE VIEW LocalShowRows AS ' + view + ';')
            if not audit_existed and q("SELECT COUNT(*) FROM information_schema.TABLES WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='LocalOperationsAudit';") == '1' and q('SELECT COUNT(*) FROM ticket_local.LocalOperationsAudit;') == '0':
                q('DROP TABLE ticket_local.LocalOperationsAudit;')
            report['affected_ddl_restored'] = all(normalize(bodies[name]) == normalize(q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")) for name in NAMES)
    finally:
        report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        (local_db.RUNTIME / 'show-operations-migration.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps(report))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
