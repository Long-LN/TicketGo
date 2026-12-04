"""Apply only DEC-A17/A19 migration025 after candidate tests and exact collision checks."""

import datetime
import hashlib
import json
import re

from build_content_reads_sql import generate
import local_db


def main():
    local_db.verify_instance()
    query = local_db.mysql_query
    sql, manifest = generate()
    if sql != (local_db.ROOT / '025-content-read-contracts.sql').read_text(encoding='utf-8'):
        raise RuntimeError('Candidate file drift; no SQL applied.')
    evidence = json.loads((local_db.RUNTIME / 'content-reads-isolated.json').read_text(encoding='utf-8'))
    if evidence.get('result') != 'PASS' or not evidence.get('fixture_cleaned') or not evidence.get('existing_content_versions_preserved'):
        raise RuntimeError('Candidate isolated evidence must pass before apply.')
    if evidence.get('candidate_sha256') != hashlib.sha256(sql.encode()).hexdigest():
        raise RuntimeError('Candidate changed after isolated verification; no SQL applied.')
    normalize = lambda value: re.sub(r'\s+', '', value)
    bodies = {}
    for contract in manifest:
        name = contract['sp']
        start = sql.index('main: BEGIN', sql.index('CREATE PROCEDURE ' + name + '('))
        end = sql.index('\nEND$$', start) + len('\nEND')
        bodies[name] = sql[start:end]
        deployed = query("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")
        if deployed and normalize(deployed) != normalize(bodies[name]):
            raise RuntimeError('Unexpected routine collision: ' + name)
    present = query("SELECT COUNT(*) FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME IN (" + ','.join("'" + name + "'" for name in bodies) + ');')
    version = query('SELECT Description FROM ticket_local.SchemaVersions WHERE Version=10;')
    description = 'Canonical local content reads and global search'
    if (version and version != description) or (version and present != '4') or (not version and present != '0'):
        raise RuntimeError('Version/routine partial state or collision; no SQL applied.')

    def digest(schema, table, predicate='1=1'):
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='" + schema + "' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
        rows = query('SELECT JSON_ARRAY(' + ','.join('`' + col + '`' for col in columns) + ') FROM ' + schema + '.' + table + ' WHERE ' + predicate + ' ORDER BY ' + ','.join('`' + col + '`' for col in columns[:2]) + ';')
        return hashlib.sha256(rows.encode()).hexdigest()

    targets = [('ticket_local', table, '1=1') for table in ('NewsCategories', 'NewsArticles', 'Contacts', 'Banners', 'BannerCategories', 'SiteServices', 'Shows', 'ShowSchedules')]
    targets += [('ticket_local', 'SchemaVersions', 'Version<>10'), ('cms_admin_local', 'SchemaVersions', '1=1'), ('cms_admin_local', 'AdminUserFunctionRights', '1=1')]
    baseline = {target: digest(*target) for target in targets}
    report = {'result': 'IN_PROGRESS', 'migration': '025-content-read-contracts.sql', 'decision': 'DEC-A17/A19', 'applied': False}
    try:
        if not version:
            local_db.verify_instance()
            query(sql)
            report['applied'] = True
        report['routines_match_candidate'] = all(normalize(query("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")) == normalize(body) for name, body in bodies.items())
        report['signatures_match_workbook'] = True
        for contract in manifest:
            actual = query("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',UPPER(DTD_IDENTIFIER)) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + contract['sp'] + "' ORDER BY ORDINAL_POSITION;").splitlines()
            expected = [p['direction'] + ' ' + p['name'] + ' ' + p['sql_type'] for p in contract['parameters']]
            report['signatures_match_workbook'] &= actual == expected
        report['existing_content_versions_rights_preserved'] = all(digest(*target) == value for target, value in baseline.items())
        report['version10_matches'] = query('SELECT Description FROM ticket_local.SchemaVersions WHERE Version=10;') == description
        report['result'] = 'PASS' if all(report[key] for key in ('routines_match_candidate', 'signatures_match_workbook', 'existing_content_versions_rights_preserved', 'version10_matches')) else 'FAIL'
    finally:
        report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        (local_db.RUNTIME / 'content-read-contracts-migration.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps(report))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
