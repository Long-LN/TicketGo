"""Apply033 only with tested preimages and bounded empty-object DDL recovery."""
import datetime
import hashlib
import json
import re

import local_db
from operations_testing import snapshot
from build_hall_operations_sql import procedure
from build_ticket_operations_sql import ROOT, VERSION, DESCRIPTION, NAMES, NEW_NAMES, CHANGED_NAMES, TABLES, VIEWS, CHANGED_VIEWS, FUNCTIONS, RELATION_KEY, generate


def main():
    local_db.verify_instance()
    q, sql = local_db.mysql_query, generate()
    digest = hashlib.sha256(sql.encode()).hexdigest()
    evidence = json.loads((local_db.RUNTIME / 'ticket-operations-isolated.json').read_text(encoding='utf-8'))
    if sql != (ROOT / '033-ticket-operations.sql').read_text(encoding='utf-8') or evidence.get('result') != 'PASS' or evidence.get('candidate_sha256') != digest or not evidence.get('fixture_cleaned') or not evidence.get('working_data_rights_routines_preserved') or len(evidence.get('checks', [])) < 40:
        raise RuntimeError('Exact expanded isolated ticket evidence required.')
    if q('SELECT MAX(Version) FROM ticket_local.SchemaVersions;') != '16' or q('SELECT MAX(Version) FROM cms_admin_local.SchemaVersions;') != '7':
        raise RuntimeError('Expected business16/admin7; do not replay033.')
    normalize = lambda text: ''.join(text.split()).lower()
    bodies, signatures, old_views = {}, {}, {}
    for name in CHANGED_NAMES:
        body = q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")
        if hashlib.sha256(''.join(body.split()).encode()).hexdigest() != evidence['preimage_hashes'].get(name):
            raise RuntimeError('Routine drift: ' + name)
        signature = q("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;")
        block = procedure(sql, name)
        if normalize(block[block.index('CREATE PROCEDURE'):block.index('main: BEGIN')]) != normalize('CREATE PROCEDURE ' + name + '(' + ','.join(signature.splitlines()) + ')'):
            raise RuntimeError('Signature drift: ' + name)
        bodies[name], signatures[name] = body, signature
    for name in CHANGED_VIEWS:
        old_views[name] = q("SELECT VIEW_DEFINITION FROM information_schema.VIEWS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='" + name + "';")
        if hashlib.sha256(old_views[name].encode()).hexdigest() != evidence['view_preimage_hashes'].get(name):
            raise RuntimeError('View drift: ' + name)
    object_list = ','.join("'" + name + "'" for name in TABLES + VIEWS)
    new_routines = ','.join("'" + name + "'" for name in NEW_NAMES + FUNCTIONS)
    if q("SELECT COUNT(*) FROM information_schema.TABLES WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME IN (" + object_list + ');') != '0' or q("SELECT COUNT(*) FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME IN (" + new_routines + ');') != '0':
        raise RuntimeError('New ticket object collision.')
    if q("SELECT COUNT(*) FROM information_schema.STATISTICS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='LocalScheduleTransactions' AND INDEX_NAME='" + RELATION_KEY + "';") != '0':
        raise RuntimeError('Relation index collision.')
    if q("SELECT COUNT(*) FROM ticket_local.LocalScheduleTransactions;") != '0' or q("SELECT COUNT(*) FROM ticket_local.ShowSeats WHERE Status NOT IN ('AVAILABLE','BLOCKED');") != '0':
        raise RuntimeError('Existing transaction/occupied stock needs separate provenance review; nothing applied.')
    old_tables = [(schema, table) for schema in ('ticket_local', 'cms_admin_local') for table in q("SELECT TABLE_NAME FROM information_schema.TABLES WHERE TABLE_SCHEMA='" + schema + "' AND TABLE_TYPE='BASE TABLE' ORDER BY TABLE_NAME;").splitlines()]

    def data():
        return {schema + '.' + table: snapshot(schema, table, 'Version<>17' if schema == 'ticket_local' and table.lower() == 'schemaversions' else '1=1') for schema, table in old_tables}

    target_routines = ','.join("'" + name + "'" for name in tuple(set(NAMES + CHANGED_NAMES + FUNCTIONS)))
    target_views = ','.join("'" + name + "'" for name in VIEWS + CHANGED_VIEWS)
    other_routines_sql = "SELECT ROUTINE_SCHEMA,ROUTINE_NAME,ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA IN ('ticket_local','cms_admin_local') AND ROUTINE_NAME NOT IN (" + target_routines + ') ORDER BY ROUTINE_SCHEMA,ROUTINE_NAME;'
    other_views_sql = "SELECT TABLE_SCHEMA,TABLE_NAME,VIEW_DEFINITION FROM information_schema.VIEWS WHERE TABLE_SCHEMA IN ('ticket_local','cms_admin_local') AND TABLE_NAME NOT IN (" + target_views + ') ORDER BY TABLE_SCHEMA,TABLE_NAME;'
    before, routines, views = data(), q(other_routines_sql), q(other_views_sql)
    grants = q("SHOW GRANTS FOR 'ticket_app'@'127.0.0.1';")
    report = {'result': 'IN_PROGRESS', 'migration': '033-ticket-operations.sql', 'candidate_sha256': digest, 'applied': False, 'preimage_data_hashes': before}
    try:
        local_db.verify_instance()
        q(sql)
        report['applied'] = True
        target_names = tuple(dict.fromkeys(NAMES + CHANGED_NAMES))
        report['bodies_match'] = all(normalize((lambda block: block[block.index('main: BEGIN'):block.rindex('END$$')+3])(procedure(sql, name))) == normalize(q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")) for name in target_names)
        function_body = re.search(r'CREATE FUNCTION LocalScheduleOperationalStatus\(.*?RETURNS.*?(BEGIN[\s\S]+?END)\$\$', sql, re.S).group(1)
        report['function_matches'] = normalize(function_body) == normalize(q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='LocalScheduleOperationalStatus';"))
        report['signatures_preserved'] = all(signature == q("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;") for name, signature in signatures.items())
        after = data()
        report['changed_tables'] = [name for name in before if before[name] != after[name]]
        report['old_data_rights_versions_preserved'] = before == after
        report['other_routines_preserved'] = routines == q(other_routines_sql)
        report['other_views_preserved'] = views == q(other_views_sql)
        report['db_grants_preserved'] = grants == q("SHOW GRANTS FOR 'ticket_app'@'127.0.0.1';")
        report['new_ticket_storage_empty'] = all(q('SELECT COUNT(*) FROM ticket_local.' + table + ';') == '0' for table in TABLES)
        report['version17_matches'] = q('SELECT Description FROM ticket_local.SchemaVersions WHERE Version=17;') == DESCRIPTION
        gates = ('bodies_match', 'function_matches', 'signatures_preserved', 'old_data_rights_versions_preserved', 'other_routines_preserved', 'other_views_preserved', 'db_grants_preserved', 'new_ticket_storage_empty', 'version17_matches')
        report['result'] = 'PASS' if all(report[gate] for gate in gates) else 'FAIL'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
        if q('SELECT COUNT(*) FROM ticket_local.SchemaVersions WHERE Version=17;') == '0':
            present = q("SELECT TABLE_NAME FROM information_schema.TABLES WHERE TABLE_SCHEMA='ticket_local' AND TABLE_TYPE='BASE TABLE' AND TABLE_NAME IN (" + object_list + ');').splitlines()
            if all(q('SELECT COUNT(*) FROM ticket_local.' + table + ';') == '0' for table in present):
                restore = ['USE ticket_local;', 'DELIMITER $$']
                restore += ['DROP PROCEDURE IF EXISTS ' + name + '$$\nCREATE PROCEDURE ' + name + '(' + ','.join(signatures[name].splitlines()) + ')\n' + bodies[name] + '$$' for name in CHANGED_NAMES]
                restore += ['DROP PROCEDURE IF EXISTS ' + name + '$$' for name in NEW_NAMES] + ['DELIMITER ;']
                restore += ['CREATE OR REPLACE VIEW ' + name + ' AS ' + old_views[name] + ';' for name in CHANGED_VIEWS]
                restore += ['DROP VIEW IF EXISTS ' + name + ';' for name in reversed(VIEWS)]
                restore += ['DROP FUNCTION IF EXISTS ' + name + ';' for name in FUNCTIONS]
                restore += ['DROP TABLE IF EXISTS ' + name + ';' for name in reversed(TABLES)]
                if q("SELECT COUNT(*) FROM information_schema.STATISTICS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='LocalScheduleTransactions' AND INDEX_NAME='" + RELATION_KEY + "';") != '0':
                    restore += ['ALTER TABLE LocalScheduleTransactions DROP INDEX ' + RELATION_KEY + ';']
                q('\n'.join(restore))
                report['affected_ddl_restored'] = all(normalize(bodies[name]) == normalize(q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")) for name in CHANGED_NAMES)
    finally:
        report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        (local_db.RUNTIME / 'ticket-operations-migration.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps({key: val for key, val in report.items() if key != 'preimage_data_hashes'}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
