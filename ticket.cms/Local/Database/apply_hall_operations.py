"""Apply migration028 only after matching isolated evidence, with bounded DDL recovery."""
import datetime
import hashlib
import json
import re

from build_hall_operations_sql import ROOT, NAMES, METADATA_NAME, generate, procedure
import local_db
from operations_testing import snapshot


def main():
    local_db.verify_instance()
    q, sql = local_db.mysql_query, generate()
    digest = hashlib.sha256(sql.encode()).hexdigest()
    if sql != (ROOT / '028-hall-operations.sql').read_text(encoding='utf-8'):
        raise RuntimeError('Candidate file drift; no SQL applied.')
    evidence = json.loads((local_db.RUNTIME / 'hall-operations-isolated.json').read_text(encoding='utf-8'))
    if evidence.get('result') != 'PASS' or evidence.get('candidate_sha256') != digest or not evidence.get('fixture_cleaned') or not evidence.get('working_data_rights_routines_preserved'):
        raise RuntimeError('Clean isolated evidence for exact candidate required.')
    version = q('SELECT Description FROM ticket_local.SchemaVersions WHERE Version=13;')
    description = 'Local hall used-map protection metadata and zero base price'
    if version and version != description:
        raise RuntimeError('Version13 collision.')
    if q('SELECT COUNT(*) FROM ticket_local.SchemaVersions WHERE Version=12;') != '1':
        raise RuntimeError('Preceding migration missing.')
    targets = list(NAMES) + [METADATA_NAME]
    candidates = {name: procedure(sql, name) for name in targets}
    bodies, signatures = {}, {}
    normalize = lambda value: ''.join(value.split())
    for name in targets:
        bodies[name] = q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")
        if version:
            block = candidates[name]
            if normalize(bodies[name]) != normalize(block[block.index('main: BEGIN'):block.rindex('END$$') + 3]):
                raise RuntimeError('Deployed routine drift: ' + name)
        elif name == METADATA_NAME:
            if bodies[name]:
                raise RuntimeError('New procedure name collision.')
        elif hashlib.sha256(normalize(bodies[name]).encode()).hexdigest() != evidence.get('preimage_hashes', {}).get(name):
            raise RuntimeError('Routine changed since isolated verification: ' + name)
        signatures[name] = q("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;")
        if name != METADATA_NAME:
            header = candidates[name][candidates[name].index('CREATE PROCEDURE'):candidates[name].index('main: BEGIN')]
            if normalize(header).lower() != normalize('CREATE PROCEDURE ' + name + '(' + ','.join(signatures[name].splitlines()) + ')').lower():
                raise RuntimeError('Signature collision: ' + name)
    view_before = q("SELECT VIEW_DEFINITION FROM information_schema.VIEWS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='LocalHallRows';")
    if not version and hashlib.sha256(view_before.encode()).hexdigest() != evidence.get('view_preimage_sha256'):
        raise RuntimeError('Hall view changed since isolated verification.')
    checks_sql = "SELECT c.CONSTRAINT_NAME,c.CHECK_CLAUSE FROM information_schema.CHECK_CONSTRAINTS c JOIN information_schema.TABLE_CONSTRAINTS t ON t.CONSTRAINT_SCHEMA=c.CONSTRAINT_SCHEMA AND t.CONSTRAINT_NAME=c.CONSTRAINT_NAME WHERE t.TABLE_SCHEMA='ticket_local' AND t.TABLE_NAME='hallseattype';"
    constraints = [line.split('\t') for line in q(checks_sql).splitlines()]
    normalized = lambda clause: re.sub(r'[\s`()]+', '', clause).lower()
    expected = 'defaultprice>=0' if version else 'defaultprice>0'
    price_checks = [row for row in constraints if normalized(row[1]) == expected]
    if len(price_checks) != 1:
        raise RuntimeError('Unexpected price constraint; no SQL applied.')
    original_check = price_checks[0][0]

    def data():
        result = {}
        for schema in ('ticket_local', 'cms_admin_local'):
            tables = q("SELECT TABLE_NAME FROM information_schema.TABLES WHERE TABLE_SCHEMA='" + schema + "' AND TABLE_TYPE='BASE TABLE' ORDER BY TABLE_NAME;").splitlines()
            for table in tables:
                result[schema + '.' + table] = snapshot(schema, table, 'Version<>13' if schema == 'ticket_local' and table.lower() == 'schemaversions' else '1=1')
        return result

    baseline = data()
    excluded = ','.join("'" + name + "'" for name in targets)
    others_sql = "SELECT ROUTINE_SCHEMA,ROUTINE_NAME,ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA IN ('ticket_local','cms_admin_local') AND ROUTINE_NAME NOT IN (" + excluded + ') ORDER BY ROUTINE_SCHEMA,ROUTINE_NAME;'
    views_sql = "SELECT TABLE_SCHEMA,TABLE_NAME,VIEW_DEFINITION FROM information_schema.VIEWS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME<>'LocalHallRows' ORDER BY TABLE_NAME;"
    others, views = q(others_sql), q(views_sql)
    grants = q("SHOW GRANTS FOR 'ticket_app'@'127.0.0.1';")
    report = {'result': 'IN_PROGRESS', 'decision': 'DEC-A23', 'migration': '028-hall-operations.sql', 'candidate_sha256': digest, 'applied': False}
    try:
        if not version:
            local_db.verify_instance()
            q(sql)
            report['applied'] = True
        report['bodies_match'] = all(normalize(q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")) == normalize(block[block.index('main: BEGIN'):block.rindex('END$$') + 3]) for name, block in candidates.items())
        report['existing_signatures_preserved'] = all(signatures[name] == q("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;") for name in NAMES)
        report['user_data_rights_versions_preserved'] = baseline == data()
        report['other_routines_views_preserved'] = others == q(others_sql) and views == q(views_sql)
        report['db_grants_preserved'] = grants == q("SHOW GRANTS FOR 'ticket_app'@'127.0.0.1';")
        report['nonnegative_constraint_present'] = any(normalized(line.split('\t')[1]) == 'defaultprice>=0' for line in q(checks_sql).splitlines())
        report['version13_matches'] = q('SELECT Description FROM ticket_local.SchemaVersions WHERE Version=13;') == description
        report['result'] = 'PASS' if all(report.get(k) for k in ('bodies_match', 'existing_signatures_preserved', 'user_data_rights_versions_preserved', 'other_routines_views_preserved', 'db_grants_preserved', 'nonnegative_constraint_present', 'version13_matches')) else 'FAIL'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
        if not version and q('SELECT COUNT(*) FROM ticket_local.SchemaVersions WHERE Version=13;') == '0':
            old = []
            for name in NAMES:
                old.append('DROP PROCEDURE IF EXISTS ' + name + '$$\nCREATE PROCEDURE ' + name + '(' + ','.join(signatures[name].splitlines()) + ')\n' + bodies[name] + '$$')
            q('USE ticket_local;\nCREATE OR REPLACE VIEW LocalHallRows AS ' + view_before + ';\nDELIMITER $$\n' + '\n'.join(old) + '\nDROP PROCEDURE IF EXISTS ' + METADATA_NAME + '$$\nDELIMITER ;')
            if q('SELECT COUNT(*) FROM ticket_local.HallSeatType WHERE DefaultPrice=0;') == '0':
                current_checks = [line.split('\t') for line in q(checks_sql).splitlines()]
                for name, clause in current_checks:
                    if normalized(clause) == 'defaultprice>=0':
                        q('ALTER TABLE ticket_local.HallSeatType DROP CHECK `' + name.replace('`', '``') + '`, ADD CONSTRAINT `' + original_check.replace('`', '``') + '` CHECK(DefaultPrice>0);')
                report['preimages_restored'] = True
            else:
                report['constraint_rollback_deferred_to_preserve_new_zero_price_data'] = True
    finally:
        report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        (local_db.RUNTIME / 'hall-operations-migration.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps(report))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
