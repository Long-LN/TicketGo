"""Apply only DEC-A14 migration023 after exact baseline/candidate drift and row/version checks."""

import datetime
import hashlib
import json
import re

import local_db


def main():
    local_db.verify_instance()
    query = local_db.mysql_query
    migration = (local_db.ROOT / '023-site-partner-display-order.sql').read_text(encoding='utf-8')
    candidates, originals = {}, {}
    normalize = lambda text: re.sub(r'\s+', '', text)
    for operation in ['Insert', 'Update']:
        name = 'CMS_SP_SitePartner_' + operation
        start = migration.index('\nmain: BEGIN', migration.index('CREATE PROCEDURE ' + name + '('))
        end = migration.index('\nEND$$', start) + len('\nEND')
        candidates[name] = migration[start:end].strip()
        exclude = ' AND PartnerID<>p_PartnerID' if operation == 'Update' else ''
        guard = "IF EXISTS(SELECT 1 FROM SitePartners WHERE NOT IsDeleted AND DisplayOrder=p_DisplayOrder" + exclude + ") THEN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Vị trí hiển thị bị trùng'; LEAVE main; END IF;"
        if candidates[name].count(guard) != 1:
            raise RuntimeError('Unexpected candidate position guard; no SQL applied.')
        originals[name] = candidates[name].replace(guard, '', 1)
        deployed = query("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")
        if normalize(deployed) not in [normalize(originals[name]), normalize(candidates[name])]:
            raise RuntimeError('Unreviewed SitePartner routine drift; no SQL applied.')
        header_start = migration.index('CREATE PROCEDURE ' + name + '(')
        parameters = query("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;").splitlines()
        if normalize(migration[header_start:start]).lower() != normalize('CREATE PROCEDURE ' + name + '(' + ','.join(parameters) + ')').lower():
            raise RuntimeError('Candidate parameter signature drift; no SQL applied.')
    description = 'Local unique SitePartner display positions in existing transactions'
    version = query('SELECT Description FROM ticket_local.SchemaVersions WHERE Version=9;')
    if version and version != description:
        raise RuntimeError('Version9 belongs to another migration; no SQL applied.')

    def snapshot(table, predicate='1=1'):
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
        text = query('SELECT JSON_ARRAY(' + ','.join('`' + c + '`' for c in columns) + ') FROM ticket_local.' + table + ' WHERE ' + predicate + ' ORDER BY `' + columns[0] + '`;')
        return hashlib.sha256(text.encode()).hexdigest()

    before_rows, before_versions = snapshot('SitePartners'), snapshot('SchemaVersions', 'Version<>9')
    report = {'migration': '023-site-partner-display-order.sql', 'decision': 'DEC-A14', 'result': 'IN_PROGRESS', 'applied': False}
    try:
        already_matches = all(normalize(query("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")) == normalize(candidate) for name, candidate in candidates.items())
        if not already_matches or not version:
            local_db.verify_instance()
            query(migration)
            report['applied'] = True
        local_db.verify_instance()
        report['routines_match_candidate'] = all(normalize(query("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")) == normalize(candidate) for name, candidate in candidates.items())
        report['existing_partner_rows_preserved'] = snapshot('SitePartners') == before_rows
        report['previous_versions_preserved'] = snapshot('SchemaVersions', 'Version<>9') == before_versions
        report['schema_version_9_present'] = query('SELECT Description FROM ticket_local.SchemaVersions WHERE Version=9;') == description
        report['result'] = 'PASS' if all(report[key] for key in ['routines_match_candidate', 'existing_partner_rows_preserved', 'previous_versions_preserved', 'schema_version_9_present']) else 'FAIL'
    finally:
        report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        (local_db.RUNTIME / 'site-partner-position-migration.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps(report))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
