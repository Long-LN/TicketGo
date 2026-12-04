"""Apply only approved DEC-A12 migration 022 after drift and user-row checks."""

import datetime
import hashlib
import json

import local_db


def routine_body(source):
    start = source.index('\nmain: BEGIN', source.index('CREATE PROCEDURE CMS_SP_Banner_BatchSave('))
    end = source.index('\nEND$$', start) + len('\nEND')
    return source[start:end].strip()


def main():
    local_db.verify_instance()
    query = local_db.mysql_query
    migration = (local_db.ROOT / '022-banner-batch-complete.sql').read_text(encoding='utf-8')
    candidate = routine_body(migration)
    original = routine_body((local_db.ROOT / '009-content-procedures.sql').read_text(encoding='utf-8'))
    deployed = query("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='CMS_SP_Banner_BatchSave';")
    version = query("SELECT COUNT(*) FROM ticket_local.SchemaVersions WHERE Version=8;")
    if deployed not in (original, candidate):
        raise RuntimeError('Banner routine has unreviewed drift; migration was not applied.')
    if version != '0' and deployed != candidate:
        raise RuntimeError('Schema version 8 is already used by another definition; migration was not applied.')

    def snapshot(table):
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
        content = query('SELECT JSON_ARRAY(' + ','.join('`' + value + '`' for value in columns) + ') FROM ticket_local.' + table + ' ORDER BY ' + columns[0] + ';')
        return hashlib.sha256(content.encode()).hexdigest()

    before = {table: snapshot(table) for table in ('Banners', 'BannerCategories')}
    report = {'migration': '022-banner-batch-complete.sql', 'decision': 'DEC-A12', 'result': 'IN_PROGRESS'}
    try:
        if deployed != candidate or version == '0':
            query(migration)
            report['applied'] = True
        else:
            report['applied'] = False
        local_db.verify_instance()
        matches = query("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='CMS_SP_Banner_BatchSave';") == candidate
        preserved = all(snapshot(table) == digest for table, digest in before.items())
        version_exists = query("SELECT COUNT(*) FROM ticket_local.SchemaVersions WHERE Version=8;") == '1'
        report.update({'routine_matches_candidate': matches, 'existing_content_preserved': preserved, 'schema_version_8_present': version_exists})
        report['result'] = 'PASS' if matches and preserved and version_exists else 'FAIL'
    finally:
        report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        (local_db.RUNTIME / 'banner-batch-migration.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps(report))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
