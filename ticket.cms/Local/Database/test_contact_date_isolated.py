"""Reproduce the inbox fractional-second gap and test candidate only in an owned schema."""

import datetime
import argparse
import hashlib
import json
import re
import uuid

from build_contact_date_sql import generate
import local_db


def main(deployed=False):
    local_db.verify_instance()
    query = local_db.mysql_query
    run = uuid.uuid4().hex
    schema = 'cms_inbox_date_' + run
    if not re.fullmatch(r'cms_inbox_date_[a-f0-9]{32}', schema):
        raise RuntimeError('Invalid owned schema.')
    checks, created = [], False
    sql = generate()
    report = {'result': 'IN_PROGRESS', 'schema': schema, 'deployed_mode': deployed, 'candidate_sha256': hashlib.sha256(sql.encode()).hexdigest(), 'checks': checks}
    name = 'CMS_SP_ContactSubmission_GetList'
    body = query("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")
    parameters = query("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;").splitlines()
    if not body.startswith('main: BEGIN') or len(parameters) != 11:
        raise RuntimeError('Unexpected deployed routine; no fixture created.')

    def digest(table):
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
        rows = query('SELECT JSON_ARRAY(' + ','.join('`' + col + '`' for col in columns) + ') FROM ticket_local.' + table + ' ORDER BY ' + columns[0] + ';')
        return hashlib.sha256(rows.encode()).hexdigest()

    baseline = {table: digest(table) for table in ('ContactSubmissions', 'SchemaVersions')}

    def require(condition, label):
        if not condition:
            raise RuntimeError(label)
        checks.append(label)

    def listing(start="'2026-11-01 00:00:00'", end="'2026-11-01 23:59:59'", page=1, size=100):
        lines = query('CALL `' + schema + '`.`' + name + "`(NULL,'ALL','ALL'," + start + ',' + end + ',' + str(page) + ',' + str(size) + ",@total,@pages,@pending,@contacted); SELECT JSON_OBJECT('total',@total,'pages',@pages,'pending',@pending,'contacted',@contacted);").splitlines()
        return [int(line.split('\t')[0]) for line in lines[:-1]], json.loads(lines[-1])

    try:
        query('CREATE DATABASE `' + schema + '` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;')
        created = True
        query('CREATE TABLE `' + schema + "`.LocalTestOwnership(RunID CHAR(32) PRIMARY KEY); INSERT INTO `" + schema + "`.LocalTestOwnership VALUES('" + run + "'); CREATE TABLE `" + schema + '`.ContactSubmissions LIKE ticket_local.ContactSubmissions;')
        view = query("SELECT VIEW_DEFINITION FROM information_schema.VIEWS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='LocalSubmissionRows';")
        view = view.replace('`ticket_local`.', '`' + schema + '`.')
        require('ticket_local' not in view, 'Fixture view has no working-schema dependency')
        query('CREATE VIEW `' + schema + '`.LocalSubmissionRows AS ' + view + ';')
        query('USE `' + schema + '`;\nDELIMITER $$\nCREATE PROCEDURE ' + name + '(' + ','.join(parameters) + ')\n' + body + '$$\nDELIMITER ;')
        for identifier, timestamp, deleted in [(1, '2026-10-31 23:59:59.999999', 0), (2, '2026-11-01 00:00:00', 0), (3, '2026-11-01 23:59:59', 0), (4, '2026-11-01 23:59:59.999999', 0), (5, '2026-11-02 00:00:00', 0), (6, '2026-11-01 12:00:00', 1), (7, '9999-12-31 23:59:59.999999', 0)]:
            query('INSERT INTO `' + schema + "`.ContactSubmissions(SubmissionId,FullName,PhoneNumber,Email,FormType,CreatedDate,IsDeleted) VALUES(" + str(identifier) + ",'" + run + "','0901234567','fixture@example.invalid','TRAINING','" + timestamp + "'," + str(deleted) + ');')
        old_rows, old_totals = listing()
        if deployed:
            require(old_rows == [4, 3, 2] and old_totals['total'] == 3, 'Deployed routine includes the complete final second after migration')
        else:
            report['deployed_end_day_gap_reproduced'] = old_rows == [3, 2] and old_totals['total'] == 2
            require(report['deployed_end_day_gap_reproduced'], 'Deployed day-end filter omits fractional final-second fixture')
        candidate = sql[:sql.index('INSERT IGNORE INTO SchemaVersions')].replace('USE ticket_local;', 'USE `' + schema + '`;', 1)
        query(candidate)
        rows, totals = listing()
        require(rows == [4, 3, 2] and totals == {'total': 3, 'pages': 1, 'pending': 3, 'contacted': 0}, 'Candidate includes complete end day and exact KPI totals')
        require(listing(page=2, size=1) == ([3], {'total': 3, 'pages': 3, 'pending': 3, 'contacted': 0}), 'Paging and totals use the same inclusive date filter')
        require(listing(end="'2026-11-01 12:00:00'")[0] == [2], 'A non-day-end exact timestamp retains its original meaning')
        require(listing(end='NULL')[0] == [7, 5, 4, 3, 2], 'NULL upper bound remains unbounded')
        require(listing(start='NULL')[0] == [4, 3, 2, 1], 'NULL lower bound remains unbounded')
        require(listing(start='NULL', end="'9999-12-31 23:59:59'")[0] == [7, 5, 4, 3, 2, 1], 'Maximum date includes fractional seconds without overflowing next day')
        require(listing(start="'2026-11-02'", end="'2026-11-01 23:59:59'")[0] == [], 'An inverted range retains empty-result behavior')
        actual = query("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='" + schema + "' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;").splitlines()
        require(actual == parameters, 'Candidate preserves all eleven parameter contracts')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        if created:
            local_db.verify_instance()
            require(query('SELECT RunID FROM `' + schema + '`.LocalTestOwnership;') == run, 'Cleanup verifies owned schema marker')
            query('DROP DATABASE `' + schema + '`;')
        report['fixture_cleaned'] = query("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='" + schema + "';") == '0'
        report['working_data_versions_routine_preserved'] = all(digest(table) == value for table, value in baseline.items()) and body == query("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")
        if not report['fixture_cleaned'] or not report['working_data_versions_routine_preserved']:
            report['result'] = 'FAIL'
        report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        encoded = json.dumps(report, indent=2) + '\n'
        for filename in ('contact-date-isolated.json', 'contact-date-isolated-' + run + '.json'):
            (local_db.RUNTIME / filename).write_text(encoded, encoding='utf-8')
        print(json.dumps({key: value for key, value in report.items() if key != 'checks'} | {'checks': len(checks)}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--deployed', action='store_true', help='Verify the corrected deployed routine after migration026.')
    raise SystemExit(main(parser.parse_args().deployed))
