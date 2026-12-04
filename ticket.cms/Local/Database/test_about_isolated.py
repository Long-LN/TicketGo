"""Exercise deployed About procedures only in an owned UUID schema; working singleton is read-only."""

import concurrent.futures
import datetime
import hashlib
import json
import re
import uuid

import local_db


def main():
    local_db.verify_instance()
    query = local_db.mysql_query
    run = uuid.uuid4().hex
    schema = 'cms_about_test_' + run
    if not re.fullmatch(r'cms_about_test_[a-f0-9]{32}', schema):
        raise ValueError('Invalid owned test namespace.')
    report = {'result': 'IN_PROGRESS', 'fixture_run': run, 'checks': []}
    created = False

    def snapshot(namespace, table):
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='" + namespace + "' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
        if not columns:
            raise RuntimeError('Snapshot table metadata missing.')
        rows = query('SELECT JSON_ARRAY(' + ','.join('`' + col + '`' for col in columns) + ') FROM `' + namespace + '`.`' + table + '` ORDER BY ' + ','.join('`' + col + '`' for col in columns[:2]) + ';')
        return hashlib.sha256(rows.encode()).hexdigest()

    targets = [('ticket_local', 'AboutContent'), ('ticket_local', 'SchemaVersions'),
               ('cms_admin_local', 'AdminFunctions'), ('cms_admin_local', 'AdminUserFunctionRights'),
               ('cms_admin_local', 'SchemaVersions')]
    baseline = {target: snapshot(*target) for target in targets}
    names = ('CMS_SP_About_Get', 'CMS_SP_About_Update')
    bodies = {name: query("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';") for name in names}

    def check(condition, label):
        report['checks'].append({'check': label, 'pass': bool(condition)})

    def literal(value):
        return 'NULL' if value is None else "CONVERT(X'" + value.encode('utf-8').hex() + "' USING utf8mb4)"

    def update(html, actor):
        result = query('CALL `' + schema + '`.CMS_SP_About_Update(' + literal(html) + ',' + literal(actor) + ',@code,@message); SELECT JSON_OBJECT(\'code\',@code,\'has_message\',LENGTH(@message)>0);')
        return json.loads(result)

    def stored():
        return json.loads(query('SELECT JSON_OBJECT(\'id\',ContentID,\'html\',ContentHTML,\'actor\',UpdatedBy,\'has_time\',UpdatedAt IS NOT NULL) FROM `' + schema + '`.AboutContent WHERE ContentID=1;'))

    try:
        parameters = {name: query("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;").splitlines() for name in names}
        expected = ['IN p_ContentHTML mediumtext', 'IN p_UpdatedBy varchar(50)', 'OUT p_ResponseCode int', 'OUT p_ResponseMessage varchar(255)']
        if parameters[names[0]] or parameters[names[1]] != expected or not all(body.startswith('main: BEGIN') for body in bodies.values()):
            raise RuntimeError('Unexpected deployed About metadata; test stopped before creation.')
        check(True, 'Deployed parameter order, modes and types match About DAO/workbook')
        query('CREATE DATABASE `' + schema + '` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;')
        created = True
        query('CREATE TABLE `' + schema + "`.LocalTestOwnership(RunID CHAR(32) PRIMARY KEY); INSERT INTO `" + schema + "`.LocalTestOwnership VALUES('" + run + "');")
        for table in ('AboutContent', 'LocalContentMutex'):
            query('CREATE TABLE `' + schema + '`.' + table + ' LIKE ticket_local.' + table + ';')
        query('INSERT INTO `' + schema + '`.LocalContentMutex(ID) VALUES(1);')
        for name in names:
            if re.search(r'(?i)(ticket_local|cms_admin_local)\s*\.', bodies[name]):
                raise RuntimeError('Procedure contains a working-schema reference.')
            query('USE `' + schema + '`;\nDELIMITER $$\nCREATE PROCEDURE ' + name + '(' + ','.join(parameters[name]) + ')\n' + bodies[name] + '$$\nDELIMITER ;')
        check(query('CALL `' + schema + '`.CMS_SP_About_Get();') == '', 'Empty About returns no result row')
        html = '<h2>Gi\u1edbi thi\u1ec7u</h2><p>Quote \' & \\ newline\n' + run + '</p>'
        result = update(html, 'about-' + run)
        check(result == {'code': 1, 'has_message': 1}, 'First save returns success OUT values')
        row = stored()
        check(row == {'id': 1, 'html': html, 'actor': 'about-' + run, 'has_time': 1}, 'Singleton insert preserves Unicode, HTML, actor and update time')
        check(run in query('CALL `' + schema + '`.CMS_SP_About_Get();'), 'Get reads the saved singleton')
        check(update('<p>replacement</p>', 'editor')['code'] == 1 and stored()['html'] == '<p>replacement</p>' and stored()['actor'] == 'editor', 'Second save updates the same singleton and actor')
        check(query('SELECT COUNT(*) FROM `' + schema + '`.AboutContent;') == '1', 'Upsert does not create a second row')
        before = snapshot(schema, 'AboutContent')
        check(update(None, 'invalid')['code'] == -1 and snapshot(schema, 'AboutContent') == before, 'NULL HTML is rejected without changing saved content')
        check(update('', 'clear')['code'] == 1 and stored()['html'] == '', 'Explicit empty HTML clears the owned singleton')
        check(update('<p>optional actor</p>', None)['code'] == 1 and stored()['actor'] is None, 'Stored-procedure optional actor matches workbook; API required actor remains separate')
        payloads = ['<p>writer-' + str(index) + '-' + run + '</p>' for index in range(2)]
        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as executor:
            results = list(executor.map(lambda html: update(html, 'parallel'), payloads))
        check(all(result['code'] == 1 for result in results) and stored()['html'] in payloads and query('SELECT COUNT(*) FROM `' + schema + '`.AboutContent;') == '1', 'Concurrent saves serialize and retain one complete document')
        report['result'] = 'PASS' if all(item['pass'] for item in report['checks']) else 'FAIL'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        local_db.verify_instance()
        if created:
            if query('SELECT RunID FROM `' + schema + '`.LocalTestOwnership;') != run:
                raise RuntimeError('Owned schema cleanup marker mismatch.')
            query('DROP DATABASE `' + schema + '`;')
        clean = query("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='" + schema + "';") == '0'
        preserved = all(snapshot(*target) == baseline[target] for target in targets)
        routines_unchanged = all(query("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';") == body for name, body in bodies.items())
        report.update({'fixture_cleanup_verified': clean, 'existing_content_menu_grants_versions_preserved': preserved,
                       'working_procedures_unchanged': routines_unchanged,
                       'completed_at': datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()})
        if not clean or not preserved or not routines_unchanged:
            report['result'] = 'FAIL'
        encoded = json.dumps(report, indent=2) + '\n'
        (local_db.RUNTIME / 'about-isolated.json').write_text(encoded, encoding='utf-8')
        (local_db.RUNTIME / ('about-isolated-' + run + '.json')).write_text(encoded, encoding='utf-8')
        print(json.dumps({key: value for key, value in report.items() if key != 'checks'} | {'checks': len(report['checks']), 'failed_checks': [item['check'] for item in report['checks'] if not item['pass']]}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
