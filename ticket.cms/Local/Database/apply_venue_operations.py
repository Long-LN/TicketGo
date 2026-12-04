"""Apply reviewed migration027 only, with exact preimage/signature/data preservation gates."""
import datetime
import hashlib
import json
import re

from build_venue_operations_sql import ROOT, NAMES, blocks, generate
import local_db


def previous(block):
    for param in ('p_Status', 'p_NewStatus'):
        new = param + "<>'ACTIVE' AND EXISTS(SELECT 1 FROM Halls h JOIN ShowSchedules s ON s.HallId=h.HallId WHERE h.VenueId=p_VenueID AND NOT h.IsDeleted AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.EndTime>NOW())"
        old = param + "='INACTIVE' AND EXISTS(SELECT 1 FROM Halls h JOIN ShowSchedules s ON s.HallId=h.HallId WHERE h.VenueId=p_VenueID AND NOT h.IsDeleted AND NOT s.IsDeleted AND s.Status NOT IN ('ENDED','CANCELED'))"
        block = block.replace(new, old)
    return block.replace('VenueAddr=TRIM(p_VenueAddr),ProvinceId=COALESCE(p_ProvinceId,ProvinceId),Status=p_Status,Note=COALESCE(p_Note,Note),', 'VenueAddr=p_VenueAddr,ProvinceId=p_ProvinceId,Status=p_Status,Note=p_Note,')


def body(block):
    return block[block.index('main: BEGIN'):block.rindex('END$$') + 3]


def main():
    local_db.verify_instance()
    q = local_db.mysql_query
    sql = generate()
    digest = hashlib.sha256(sql.encode()).hexdigest()
    if sql != (ROOT / '027-venue-operations.sql').read_text(encoding='utf-8'):
        raise RuntimeError('Candidate file drift; nothing applied.')
    evidence = json.loads((local_db.RUNTIME / 'venue-operations-isolated.json').read_text(encoding='utf-8'))
    if evidence.get('result') != 'PASS' or evidence.get('candidate_sha256') != digest or not evidence.get('fixture_cleaned') or not evidence.get('working_rows_versions_routines_preserved'):
        raise RuntimeError('Clean isolated evidence for exact candidate required.')
    normalize = lambda value: re.sub(r'\s+', '', value).lower()
    candidates = blocks(sql)
    signatures = {}
    current = {}
    version = q('SELECT Description FROM ticket_local.SchemaVersions WHERE Version=12;')
    description = 'Local venue atomic save and active schedule guards'
    if version and version != description:
        raise RuntimeError('Version12 collision; nothing applied.')
    if q('SELECT COUNT(*) FROM ticket_local.SchemaVersions WHERE Version=11;') != '1':
        raise RuntimeError('Expected preceding migration missing.')
    for name in NAMES:
        current[name] = q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")
        expected = body(candidates[name]) if version else body(previous(candidates[name]))
        if normalize(current[name]) != normalize(expected):
            raise RuntimeError('Unexpected deployed preimage or partial application: ' + name)
        signatures[name] = q("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;")
        header = candidates[name][candidates[name].index('CREATE PROCEDURE'):candidates[name].index('main: BEGIN')]
        if normalize(header) != normalize('CREATE PROCEDURE ' + name + '(' + ','.join(signatures[name].splitlines()) + ')'):
            raise RuntimeError('Parameter signature drift: ' + name)

    def data_hashes():
        result = {}
        for schema in ('ticket_local', 'cms_admin_local'):
            tables = q("SELECT TABLE_NAME FROM information_schema.TABLES WHERE TABLE_SCHEMA='" + schema + "' AND TABLE_TYPE='BASE TABLE' ORDER BY TABLE_NAME;").splitlines()
            for table in tables:
                columns = q("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='" + schema + "' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
                predicate = ' WHERE Version<>12' if schema == 'ticket_local' and table.lower() == 'schemaversions' else ''
                rows = q('SELECT JSON_ARRAY(' + ','.join('`' + c + '`' for c in columns) + ') FROM `' + schema + '`.`' + table + '`' + predicate + ' ORDER BY ' + ','.join('`' + c + '`' for c in columns) + ';')
                result[schema + '.' + table] = hashlib.sha256(rows.encode()).hexdigest()
        return result

    baseline = data_hashes()
    others_sql = "SELECT ROUTINE_NAME,ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA IN ('ticket_local','cms_admin_local') AND ROUTINE_NAME NOT IN ('CMS_SP_Venue_Save','CMS_SP_Venue_ChangeStatus') ORDER BY ROUTINE_SCHEMA,ROUTINE_NAME;"
    others = q(others_sql)
    grants = q("SHOW GRANTS FOR 'ticket_app'@'127.0.0.1';")
    report = {'result': 'IN_PROGRESS', 'decision': 'DEC-A23', 'migration': '027-venue-operations.sql', 'candidate_sha256': digest, 'applied': False}
    try:
        if not version:
            local_db.verify_instance()
            q(sql)
            report['applied'] = True
        report['bodies_match'] = all(normalize(q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + n + "';")) == normalize(body(candidates[n])) for n in NAMES)
        report['signatures_preserved'] = all(signatures[n] == q("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + n + "' ORDER BY ORDINAL_POSITION;") for n in NAMES)
        report['user_data_rights_versions_preserved'] = baseline == data_hashes()
        report['other_routines_preserved'] = others == q(others_sql)
        report['db_grants_preserved'] = grants == q("SHOW GRANTS FOR 'ticket_app'@'127.0.0.1';")
        report['version12_matches'] = q('SELECT Description FROM ticket_local.SchemaVersions WHERE Version=12;') == description
        report['result'] = 'PASS' if all(report.get(k) for k in ('bodies_match', 'signatures_preserved', 'user_data_rights_versions_preserved', 'other_routines_preserved', 'db_grants_preserved', 'version12_matches')) else 'FAIL'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
        # DDL is not atomic. Restore only these two known preimages if apply failed before version publication.
        if not version and q('SELECT COUNT(*) FROM ticket_local.SchemaVersions WHERE Version=12;') == '0':
            q('USE ticket_local;\nDELIMITER $$\n' + '\n\n'.join(previous(candidates[n]) for n in NAMES) + '\nDELIMITER ;')
            report['preimages_restored'] = all(normalize(current[n]) == normalize(q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + n + "';")) for n in NAMES)
    finally:
        report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        (local_db.RUNTIME / 'venue-operations-migration.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps(report))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
