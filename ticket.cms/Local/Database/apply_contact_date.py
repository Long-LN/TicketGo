"""Apply only approved DEC-A20 migration026 after isolated evidence and drift checks."""

import datetime
import hashlib
import json
import re
import uuid

from build_contact_date_sql import generate
import local_db


def main():
    local_db.verify_instance()
    query = local_db.mysql_query
    sql = generate()
    if sql != (local_db.ROOT / '026-contact-inbox-date.sql').read_text(encoding='utf-8'):
        raise RuntimeError('Candidate file drift; no SQL applied.')
    evidence = json.loads((local_db.RUNTIME / 'contact-date-isolated.json').read_text(encoding='utf-8'))
    if evidence.get('result') != 'PASS' or not evidence.get('fixture_cleaned') or not evidence.get('working_data_versions_routine_preserved'):
        raise RuntimeError('Clean isolated PASS evidence required before apply.')
    if evidence.get('candidate_sha256') != hashlib.sha256(sql.encode()).hexdigest():
        raise RuntimeError('Candidate changed since isolated verification; no SQL applied.')
    name = 'CMS_SP_ContactSubmission_GetList'
    start = sql.index('main: BEGIN')
    end = sql.index('\nEND$$', start) + len('\nEND')
    candidate = sql[start:end]
    # Exact preimage of this migration, used only to reject unrelated runtime drift.
    previous = candidate.replace(' DECLARE endDate DATETIME(6);', '', 1)
    previous = re.sub(r"SET endDate=p_ToDate;\s*IF TIME\(p_ToDate\)='23:59:59' THEN\s*SET endDate=TIMESTAMPADD\(MICROSECOND,999999,CAST\(p_ToDate AS DATETIME\(6\)\)\);\s*END IF;\s*", '', previous, count=1)
    previous = previous.replace('CreatedDate<=endDate', 'CreatedDate<=p_ToDate')
    normalize = lambda value: re.sub(r'\s+', '', value)
    current = query("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")
    version = query('SELECT Description FROM ticket_local.SchemaVersions WHERE Version=11;')
    description = 'Inclusive local contact inbox end date'
    if version and (version != description or normalize(current) != normalize(candidate)):
        raise RuntimeError('Version11/routine collision; no SQL applied.')
    if not version and normalize(current) != normalize(previous):
        raise RuntimeError('Unexpected deployed routine drift or partial application; no SQL applied.')
    if query('SELECT COUNT(*) FROM ticket_local.SchemaVersions WHERE Version=10;') != '1':
        raise RuntimeError('Expected preceding content migration; no SQL applied.')
    parameters = query("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',UPPER(DTD_IDENTIFIER)) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;")
    manifest = json.loads((local_db.ROOT / 'p1-contracts.json').read_text(encoding='utf-8'))['implemented']
    spec = next(row for row in manifest if row['sp'] == name)['parameters']
    expected = '\n'.join(p['direction'] + ' ' + p['name'] + ' ' + p['sql_type'] for p in spec)
    if parameters != expected:
        raise RuntimeError('Unexpected parameter contract; no SQL applied.')
    # Verify the generator in memory; do not regenerate unrelated SQL/source files.
    import build_p1_sql
    from p1_special_contracts import add_special_contracts
    add_special_contracts(build_p1_sql.emit, build_p1_sql.reject, build_p1_sql.paging, build_p1_sql.page_declarations)
    generated = next(item for item in build_p1_sql.PROCEDURES if item.startswith('DROP PROCEDURE IF EXISTS ' + name + '$$'))
    generated_body = generated[generated.index('main: BEGIN'):generated.rindex('END$$') + 3]
    if normalize(generated_body) != normalize(candidate):
        raise RuntimeError('Generator drift; no SQL applied.')

    def digest(schema, table, predicate='1=1'):
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='" + schema + "' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
        rows = query('SELECT JSON_ARRAY(' + ','.join('`' + col + '`' for col in columns) + ') FROM ' + schema + '.' + table + ' WHERE ' + predicate + ' ORDER BY ' + ','.join('`' + col + '`' for col in columns[:2]) + ';')
        return hashlib.sha256(rows.encode()).hexdigest()

    targets = [('ticket_local', 'ContactSubmissions', '1=1'), ('ticket_local', 'SchemaVersions', 'Version<>11'),
               ('cms_admin_local', 'SchemaVersions', '1=1'), ('cms_admin_local', 'AdminUserFunctionRights', '1=1')]
    baseline = {target: digest(*target) for target in targets}
    other_routines = query("SELECT ROUTINE_NAME,ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME<>'" + name + "' ORDER BY ROUTINE_NAME;")
    report = {'result': 'IN_PROGRESS', 'migration': '026-contact-inbox-date.sql', 'decision': 'DEC-A20', 'applied': False,
              'candidate_sha256': hashlib.sha256(sql.encode()).hexdigest(), 'generator_matches': True}
    try:
        if not version:
            local_db.verify_instance()
            query(sql)
            report['applied'] = True
        deployed = query("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")
        report['routine_matches'] = normalize(deployed) == normalize(candidate)
        report['parameters_preserved'] = parameters == query("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',UPPER(DTD_IDENTIFIER)) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;")
        report['existing_data_versions_rights_preserved'] = all(digest(*target) == value for target, value in baseline.items())
        report['other_routines_preserved'] = other_routines == query("SELECT ROUTINE_NAME,ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME<>'" + name + "' ORDER BY ROUTINE_NAME;")
        report['version11_matches'] = query('SELECT Description FROM ticket_local.SchemaVersions WHERE Version=11;') == description
        report['result'] = 'PASS' if all(report[key] for key in ('routine_matches', 'parameters_preserved', 'existing_data_versions_rights_preserved', 'other_routines_preserved', 'version11_matches')) else 'FAIL'
    finally:
        report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        encoded = json.dumps(report, indent=2) + '\n'
        for filename in ('contact-date-migration.json', 'contact-date-migration-' + uuid.uuid4().hex + '.json'):
            (local_db.RUNTIME / filename).write_text(encoded, encoding='utf-8')
        print(json.dumps(report))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
