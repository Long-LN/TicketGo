"""Venue invariants in a run-owned schema, including deployed pre-fix regression evidence."""
import concurrent.futures
import datetime
import hashlib
import json
import re
import sys
import uuid

from build_venue_operations_sql import ROOT, NAMES, generate
import local_db


def main():
    local_db.verify_instance()
    q = local_db.mysql_query
    run = uuid.uuid4().hex
    schema = 'cms_ops_test_' + run
    deployed = '--deployed' in sys.argv
    report = {'result': 'IN_PROGRESS', 'checks': [], 'schema': schema, 'tested_deployed': deployed,
              'decision': 'DEC-A23', 'candidate_sha256': hashlib.sha256(generate().encode()).hexdigest()}
    created = False
    baseline = q("SELECT ROUTINE_NAME,ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' ORDER BY ROUTINE_NAME;")
    versions = q('SELECT Version,Description FROM ticket_local.SchemaVersions ORDER BY Version;')
    user_rows = q('SELECT JSON_ARRAY(VenueID,VenueName,VenueAddr,ProvinceId,Status,Note,IsDeleted,CreatedDate,CreatedBy,UpdatedDate,UpdatedBy) FROM ticket_local.Venues ORDER BY VenueID;')

    def check(condition, label):
        if not condition:
            raise RuntimeError(label)
        report['checks'].append(label)

    def call(sql):
        return q('USE `' + schema + '`;\n' + sql)

    def save(identifier, name, status, province='NULL', note='NULL'):
        return json.loads(call("CALL CMS_SP_Venue_Save(" + str(identifier) + ",'" + name + "','Address'," + province + ",'" + status + "'," + note + ",'" + run + "',@id,@code,@message); SELECT JSON_OBJECT('id',@id,'code',@code);"))

    try:
        q('CREATE DATABASE `' + schema + '` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;')
        created = True
        q('CREATE TABLE `' + schema + "`.LocalTestOwnership(RunID CHAR(32) PRIMARY KEY); INSERT INTO `" + schema + "`.LocalTestOwnership VALUES('" + run + "');")
        source = (ROOT / '013-performance-schema.sql').read_text(encoding='utf-8')
        q(source.replace('USE ticket_local;', 'USE `' + schema + '`;'))
        q('CREATE TABLE `' + schema + '`.SchemaVersions LIKE ticket_local.SchemaVersions;')
        routines = []
        for name in NAMES:
            parameters = q("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;").splitlines()
            body = q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")
            routines.append('CREATE PROCEDURE ' + name + '(' + ','.join(parameters) + ')\n' + body + '$$')
        call('DELIMITER $$\n' + '\n'.join(routines) + '\nDELIMITER ;')
        call("INSERT INTO Countries VALUES(1,'Test','TT'); INSERT INTO Provinces VALUES(1,1,'Test');")
        venue = save(0, run + '-initial', 'ACTIVE', '1', "'keep-note'")['id']
        check(venue > 0, 'Owned venue created through real procedure')
        call("INSERT INTO Halls(VenueId,HallName,CreatedBy) VALUES(" + str(venue) + ",'fixture','" + run + "'); INSERT INTO Shows(ShowCode,ShowName,Status,CreatedBy) VALUES('" + run + "','fixture','READY','" + run + "'); INSERT INTO ShowSchedules(ShowID,HallId,StartTime,EndTime,OpenSaleTime,CloseSaleTime,Duration,Status,CreatedBy) SELECT sh.ShowID,h.HallId,DATE_ADD(NOW(),INTERVAL 1 DAY),DATE_ADD(NOW(),INTERVAL 25 HOUR),NOW(),DATE_ADD(NOW(),INTERVAL 23 HOUR),60,'OPEN_SALE','" + run + "' FROM Shows sh JOIN Halls h ON h.VenueId=" + str(venue) + ';')
        if not deployed:
            report['pre_fix_paused_code'] = save(venue, run + '-before', 'PAUSED')['code']
            check(report['pre_fix_paused_code'] == 1, 'Deployed pre-fix procedure reproduces unsafe PAUSED with a live schedule')
            save(venue, run + '-initial', 'ACTIVE', '1', "'keep-note'")
            call(generate().replace('USE ticket_local;', 'USE `' + schema + '`;'))
        for name in NAMES:
            expected = q("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;")
            actual = q("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='" + schema + "' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;")
            check(expected == actual, 'Exact parameter signature preserved: ' + name)
        for status in ('PAUSED', 'INACTIVE'):
            result = save(venue, run + '-denied', status)
            check(result['code'] == -5, 'Atomic save rejects stopping a venue with a live schedule: ' + status)
            check(call('SELECT VenueName,Status,ProvinceId,Note FROM Venues WHERE VenueID=' + str(venue) + ';') == run + '-initial\tACTIVE\t1\tkeep-note', 'Denied save preserves all metadata/status/hidden fields: ' + status)
            code = call("CALL CMS_SP_Venue_ChangeStatus(" + str(venue) + ",'" + status + "','" + run + "',@code,@message); SELECT @code;")
            check(code == '-5', 'Direct status procedure enforces the same live schedule guard: ' + status)
        check(save(venue, run + '-edited', 'ACTIVE')['code'] == 1, 'Metadata-only edits on a used active venue remain permitted')
        check(call('SELECT ProvinceId,Note FROM Venues WHERE VenueID=' + str(venue) + ';') == '1\tkeep-note', 'Omitted province and note preserve their stored values')
        call("UPDATE ShowSchedules SET Status='CANCELED';")
        check(save(venue, run + '-edited', 'PAUSED')['code'] == 1, 'Canceled future schedules do not prevent venue stop')
        call("UPDATE ShowSchedules SET Status='READY',OpenSaleTime=DATE_SUB(NOW(),INTERVAL 4 HOUR),CloseSaleTime=DATE_SUB(NOW(),INTERVAL 3 HOUR),StartTime=DATE_SUB(NOW(),INTERVAL 2 HOUR),EndTime=DATE_SUB(NOW(),INTERVAL 1 HOUR);")
        check(save(venue, run + '-edited', 'INACTIVE')['code'] == 1, 'Past schedules with stale status do not block venue stop')
        for invalid in ('INVALID', ''):
            check(save(venue, run + '-bad', invalid)['code'] < 0, 'Invalid status rejected: ' + repr(invalid))
        check(save(2147483647, run + '-missing', 'ACTIVE')['code'] < 0, 'Unknown venue does not become a new venue')
        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
            results = list(pool.map(lambda _: save(0, run + '-concurrent', 'ACTIVE'), range(2)))
        check(sorted(r['code'] for r in results) == [-3, 1], 'Concurrent same-name creates have exactly one success')
        check(call("SELECT COUNT(*) FROM Venues WHERE VenueName='" + run + "-concurrent' AND NOT IsDeleted;") == '1', 'No duplicate venue survives concurrency')
        if not deployed:
            before_replay = call('SELECT JSON_ARRAY(VenueID,VenueName,Status,ProvinceId,Note) FROM Venues ORDER BY VenueID;')
            call(generate().replace('USE ticket_local;', 'USE `' + schema + '`;'))
            check(before_replay == call('SELECT JSON_ARRAY(VenueID,VenueName,Status,ProvinceId,Note) FROM Venues ORDER BY VenueID;'), 'Candidate replay preserves existing venue data')
        report['result'] = 'PASS'
    except Exception as error:
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
        report['result'] = 'FAIL'
    finally:
        if created:
            if not re.fullmatch(r'cms_ops_test_[0-9a-f]{32}', schema) or q('SELECT RunID FROM `' + schema + '`.LocalTestOwnership;') != run:
                raise RuntimeError('Ownership mismatch; isolated schema retained.')
            q('DROP DATABASE `' + schema + '`;')
        report['fixture_cleaned'] = q("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='" + schema + "';") == '0'
        report['working_rows_versions_routines_preserved'] = (baseline == q("SELECT ROUTINE_NAME,ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' ORDER BY ROUTINE_NAME;") and versions == q('SELECT Version,Description FROM ticket_local.SchemaVersions ORDER BY Version;') and user_rows == q('SELECT JSON_ARRAY(VenueID,VenueName,VenueAddr,ProvinceId,Status,Note,IsDeleted,CreatedDate,CreatedBy,UpdatedDate,UpdatedBy) FROM ticket_local.Venues ORDER BY VenueID;'))
        if not report['fixture_cleaned'] or not report['working_rows_versions_routines_preserved']:
            report['result'] = 'FAIL'
        report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        prefix = 'venue-operations-deployed' if deployed else 'venue-operations-isolated'
        for name in (prefix + '.json', prefix + '-' + run + '.json'):
            (local_db.RUNTIME / name).write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps({k: v for k, v in report.items() if k != 'checks'} | {'checks': len(report['checks'])}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
