"""Verify only candidate partner routines in a UUID-owned schema; never apply to working schemas."""

import concurrent.futures
import datetime
import hashlib
import json
import re
import sys
import uuid

import local_db


def main():
    local_db.verify_instance()
    query = local_db.mysql_query
    run = uuid.uuid4().hex
    schema = 'cms_partner_test_' + run
    if not re.fullmatch(r'cms_partner_test_[0-9a-f]{32}', schema):
        raise ValueError('Invalid isolated namespace.')
    use_deployed = '--deployed' in sys.argv
    report = {'result': 'IN_PROGRESS', 'schema': schema, 'checks': [], 'tested_deployed_body': use_deployed, 'candidate_applied_to_working_schema': False}
    created = False

    def require(condition, label):
        if not condition:
            raise RuntimeError(label)
        report['checks'].append(label)

    def snapshot(namespace, table):
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='" + namespace + "' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
        rows = query('SELECT JSON_ARRAY(' + ','.join('`' + c + '`' for c in columns) + ') FROM `' + namespace + '`.' + table + ' ORDER BY `' + columns[0] + '`;')
        return hashlib.sha256(rows.encode()).hexdigest()

    def deployed():
        return query("SELECT CONCAT(ROUTINE_NAME,ROUTINE_DEFINITION) FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME IN ('CMS_SP_SitePartner_Insert','CMS_SP_SitePartner_Update') ORDER BY ROUTINE_NAME;")

    before = {'rows': snapshot('ticket_local', 'SitePartners'), 'versions': snapshot('ticket_local', 'SchemaVersions'), 'routines': deployed()}

    def insert(suffix, position):
        return json.loads(query('CALL `' + schema + "`.CMS_SP_SitePartner_Insert('" + run + suffix + "','SitePartner/fixture.png',NULL," + str(position) + ",'" + run + "',@id,@code,@message); SELECT JSON_OBJECT('id',@id,'code',@code);"))

    def update(identifier, position):
        return json.loads(query('CALL `' + schema + '`.CMS_SP_SitePartner_Update(' + str(identifier) + ",'" + run + "','SitePartner/fixture.png',NULL," + str(position) + ",'" + run + "',@code,@message); SELECT JSON_OBJECT('code',@code);"))

    try:
        source = (local_db.ROOT / '009-content-procedures.sql').read_text(encoding='utf-8')
        candidate = (local_db.ROOT / '023-site-partner-display-order.sql').read_text(encoding='utf-8')
        routines = []
        for operation in ['Insert', 'Update']:
            name = 'CMS_SP_SitePartner_' + operation
            parameters = query("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;").splitlines()
            runtime_body = query("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")
            original_start = source.index('\nmain: BEGIN', source.index('CREATE PROCEDURE ' + name + '('))
            original_end = source.index('\nEND$$', original_start) + len('\nEND')
            require(re.sub(r'\s+', '', source[original_start:original_end]) == re.sub(r'\s+', '', runtime_body), 'Working routine matches reviewed P1 baseline: ' + operation)
            start = candidate.index('CREATE PROCEDURE ' + name + '(')
            body_start = candidate.index('\nmain: BEGIN', start)
            end = candidate.index('\nEND$$', body_start) + len('\nEND')
            expected = 'CREATE PROCEDURE ' + name + '(' + ','.join(parameters) + ')'
            require(re.sub(r'\s+', '', candidate[start:body_start]).lower() == re.sub(r'\s+', '', expected).lower(), 'Candidate preserves exact deployed parameter signature: ' + operation)
            body = runtime_body if use_deployed else candidate[body_start:end].lstrip()
            routines.append('CREATE PROCEDURE ' + name + '(' + ','.join(parameters) + ')\n' + body)
        query('CREATE DATABASE `' + schema + '` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;')
        created = True
        query('CREATE TABLE `' + schema + "`.LocalTestOwnership(RunID CHAR(32) PRIMARY KEY); INSERT INTO `" + schema + "`.LocalTestOwnership VALUES('" + run + "');")
        for table in ['SitePartners', 'LocalContentMutex']:
            query('CREATE TABLE `' + schema + '`.' + table + ' LIKE ticket_local.' + table + ';')
        query('INSERT INTO `' + schema + '`.LocalContentMutex(ID) VALUES(1);')
        query('USE `' + schema + '`;\nDELIMITER $$\n' + '$$\n'.join(routines) + '$$\nDELIMITER ;')
        first, second = insert('-A', 1), insert('-B', 2)
        require(first['code'] == 1 and second['code'] == 1 and first['id'] != second['id'], 'Insert at distinct positions succeeds')
        original = snapshot(schema, 'SitePartners')
        require(insert('-duplicate', 1)['code'] == -3 and snapshot(schema, 'SitePartners') == original, 'Duplicate insert is rejected without a row change')
        require(update(first['id'], 2)['code'] == -3 and snapshot(schema, 'SitePartners') == original, 'Duplicate update rolls back all fields')
        require(update(first['id'], 1)['code'] == 1, 'Self-update retains its own position')
        query('UPDATE `' + schema + "`.SitePartners SET Status='HIDDEN' WHERE PartnerID=" + str(first['id']) + ';')
        require(insert('-hidden', 1)['code'] == -3, 'Hidden non-deleted partner keeps its position')
        query('UPDATE `' + schema + '`.SitePartners SET IsDeleted=1 WHERE PartnerID=' + str(first['id']) + ';')
        require(insert('-reused', 1)['code'] == 1, 'Soft-deleted position can be reused')
        original = snapshot(schema, 'SitePartners')
        require(insert('-zero', 0)['code'] == -1 and insert('-over', 101)['code'] == -1 and snapshot(schema, 'SitePartners') == original, 'Out-of-range positions leave rows unchanged')
        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as executor:
            futures = [executor.submit(insert, '-race' + str(index), 3) for index in range(2)]
            codes = sorted(future.result()['code'] for future in futures)
        require(codes == [-3, 1], 'Concurrent insert has exactly one winner')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        try:
            local_db.verify_instance()
            if created:
                require(query('SELECT RunID FROM `' + schema + '`.LocalTestOwnership;') == run, 'Schema ownership is checked immediately before cleanup')
                query('DROP DATABASE `' + schema + '`;')
                require(query("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='" + schema + "';") == '0', 'Owned schema is absent after cleanup')
            require(snapshot('ticket_local', 'SitePartners') == before['rows'] and snapshot('ticket_local', 'SchemaVersions') == before['versions'] and deployed() == before['routines'], 'Working partner rows, versions and routines are unchanged')
        except Exception as error:
            report['result'] = 'FAIL'
            report['cleanup_error'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
        report['updated_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        text = json.dumps(report, indent=2) + '\n'
        for filename in ['site-partner-position-isolated.json', 'site-partner-position-isolated-' + run + '.json']:
            (local_db.RUNTIME / filename).write_text(text, encoding='utf-8')
        print(json.dumps({key: report.get(key) for key in ['result', 'failed_check', 'cleanup_error', 'candidate_applied_to_working_schema']} | {'checks': len(report['checks'])}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
