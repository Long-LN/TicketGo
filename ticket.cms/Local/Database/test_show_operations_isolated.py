"""Show state, display, rollback, history and audit checks in an owned empty schema."""
import concurrent.futures
import datetime
import hashlib
import json
import sys
import uuid

from build_hall_operations_sql import procedure
from build_show_operations_sql import ROOT, NAMES, generate
import local_db
from operations_testing import sql_value as value, working_digest, drop_owned_schema


def main():
    local_db.verify_instance()
    q, run = local_db.mysql_query, uuid.uuid4().hex
    schema = 'cms_ops_test_' + run
    deployed = '--deployed' in sys.argv
    report = {'result': 'IN_PROGRESS', 'checks': [], 'schema': schema, 'tested_deployed': deployed,
        'candidate_sha256': hashlib.sha256(generate().encode()).hexdigest(), 'preimage_hashes': {}}
    baseline = working_digest()
    all_routines = q("SELECT ROUTINE_NAME,ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' ORDER BY ROUTINE_NAME;")
    created, parameters = False, {}

    def call(sql):
        return q('USE `' + schema + '`;\n' + sql)

    def check(condition, label):
        if not condition:
            raise RuntimeError(label)
        report['checks'].append(label)

    def operation(action, data):
        name = 'CMS_SP_Show_' + action
        args = []
        for mode, param, _ in parameters[name]:
            args.append('@' + param if mode == 'OUT' else value(data.get(param)))
        return json.loads(call('CALL ' + name + '(' + ','.join(args) + "); SELECT JSON_OBJECT('id'," + ('@p_NewShowId' if action == 'Insert' else 'NULL') + ",'code',@p_ResponseCode,'message',@p_ResponseMessage);"))

    def status(identifier, target):
        return operation('ChangeStatus', {'p_ShowId': identifier, 'p_Status': target, 'p_ModifiedBy': run})['code']

    def schedule(identifier, start='NOW()+INTERVAL 1 DAY', end='NOW()+INTERVAL 25 HOUR', state='READY'):
        call('INSERT INTO ShowSchedules(ShowID,HallId,StartTime,EndTime,OpenSaleTime,CloseSaleTime,Duration,Status,CreatedBy) VALUES(' + str(identifier) + ',1,' + start + ',' + end + ',NOW()-INTERVAL 4 DAY,NOW()-INTERVAL 3 DAY,60,' + value(state) + ',' + value(run) + ');')

    try:
        q('CREATE DATABASE `' + schema + '` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;')
        created = True
        call('CREATE TABLE LocalTestOwnership(RunID CHAR(32) PRIMARY KEY); INSERT INTO LocalTestOwnership VALUES(' + value(run) + ');')
        q((ROOT / '013-performance-schema.sql').read_text(encoding='utf-8').replace('USE ticket_local;', 'USE `' + schema + '`;'))
        call('CREATE TABLE SchemaVersions LIKE ticket_local.SchemaVersions;')
        bodies = []
        for name in NAMES:
            parameters[name] = [line.split('\t') for line in q("SELECT PARAMETER_MODE,PARAMETER_NAME,DTD_IDENTIFIER FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;").splitlines()]
            body = q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")
            report['preimage_hashes'][name] = hashlib.sha256(''.join(body.split()).encode()).hexdigest()
            source = generate() if deployed else (ROOT / '014-performance-procedures.sql').read_text(encoding='utf-8')
            block = procedure(source, name)
            check(''.join(body.split()) == ''.join(block[block.index('main: BEGIN'):block.rindex('END$$')+3].split()), 'Working routine matches ' + ('candidate' if deployed else 'known preimage') + ': ' + name)
            bodies.append('CREATE PROCEDURE ' + name + '(' + ','.join(' '.join(p) for p in parameters[name]) + ')\n' + body + '$$')
        call('DELIMITER $$\n' + '\n'.join(bodies) + '\nDELIMITER ;')
        report['view_preimage_sha256'] = hashlib.sha256(q("SELECT VIEW_DEFINITION FROM information_schema.VIEWS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='LocalShowRows';").encode()).hexdigest()
        call("INSERT INTO Venues(VenueID,VenueName,VenueAddr) VALUES(1,'fixture','local'); INSERT INTO Halls(HallId,VenueId,HallName) VALUES(1,1,'fixture'); INSERT INTO ShowCategories(CategoryID,CategoryName) VALUES(1,'fixture');")
        fixture = {'p_ShowCode': run, 'p_ShowName': run, 'p_Status': 'DRAFT', 'p_CategoryIdsJson': '[1]', 'p_GalleryUrlsJson': '["/owned.png"]', 'p_CreatedBy': run}
        if not deployed:
            identifier = operation('Insert', fixture)['id']
            status(identifier, 'READY')
            schedule(identifier, 'NOW()-INTERVAL 2 DAY', 'NOW()-INTERVAL 47 HOUR')
            check(status(identifier, 'CLOSED') == -2, 'Pre-fix close wrongly blocks an elapsed schedule with stale READY status')
            call('DELETE FROM ShowSchedules; DELETE FROM ShowCategoryMapping; DELETE FROM ShowGallery; DELETE FROM Shows;')
        call(generate().replace('USE ticket_local;', 'USE `' + schema + '`;'))
        for name in NAMES:
            actual = q("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='" + schema + "' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;")
            check(actual == '\n'.join(' '.join(p) for p in parameters[name]), 'Signature preserved: ' + name)
        check(operation('Insert', dict(fixture, p_Status='READY'))['code'] < 0, 'New show must start DRAFT even via direct procedure')
        identifier = operation('Insert', fixture)['id']
        check(identifier > 0, 'Create DRAFT with category and gallery atomically')
        check(call('SELECT PerformanceStatus,LifetimeScheduleCount FROM LocalShowRows WHERE ShowID=' + str(identifier) + ';') == 'UNSCHEDULED\t0', 'Unscheduled display label and zero historical usage')
        check(status(identifier, 'CLOSED') < 0, 'DRAFT cannot skip READY')
        check(status(identifier, 'READY') == 1, 'DRAFT transitions to READY')
        schedule(identifier)
        check(call('SELECT PerformanceStatus,LifetimeScheduleCount FROM LocalShowRows WHERE ShowID=' + str(identifier) + ';') == 'UPCOMING\t1', 'Future schedule yields upcoming label')
        check(status(identifier, 'CLOSED') == -2, 'Future schedule prevents closing')
        check(operation('Delete', {'p_ShowId': identifier, 'p_ModifiedBy': run})['code'] == -2, 'Any scheduled show refuses soft delete')
        call('UPDATE ShowSchedules SET StartTime=NOW()-INTERVAL 1 HOUR,EndTime=NOW()+INTERVAL 1 HOUR;')
        check(call('SELECT PerformanceStatus FROM LocalShowRows WHERE ShowID=' + str(identifier) + ';') == 'RUNNING', 'Current schedule yields running label')
        check(status(identifier, 'CLOSED') == -2, 'Current schedule prevents closing')
        call('UPDATE ShowSchedules SET StartTime=NOW()-INTERVAL 2 DAY,EndTime=NOW()-INTERVAL 47 HOUR;')
        check(call('SELECT PerformanceStatus FROM LocalShowRows WHERE ShowID=' + str(identifier) + ';') == 'ENDED', 'Elapsed schedule yields ended label without waiting for a worker')
        edited = dict(fixture, p_ShowId=identifier, p_ShowName=run + '-edited', p_ModifiedBy=run)
        check(operation('Update', edited)['code'] == 1, 'Metadata on used show remains editable')
        before = call('SELECT JSON_ARRAY(ShowName,Status) FROM Shows WHERE ShowID=' + str(identifier) + '; SELECT ImageUrl FROM ShowGallery WHERE ShowID=' + str(identifier) + '; SELECT CategoryID FROM ShowCategoryMapping WHERE ShowID=' + str(identifier) + ';')
        audit_count = call('SELECT COUNT(*) FROM LocalOperationsAudit;')
        check(operation('Update', dict(edited, p_ShowName='bad', p_CategoryIdsJson='[999]'))['code'] < 0, 'Invalid category edit rejected')
        check(before == call('SELECT JSON_ARRAY(ShowName,Status) FROM Shows WHERE ShowID=' + str(identifier) + '; SELECT ImageUrl FROM ShowGallery WHERE ShowID=' + str(identifier) + '; SELECT CategoryID FROM ShowCategoryMapping WHERE ShowID=' + str(identifier) + ';') and call('SELECT COUNT(*) FROM LocalOperationsAudit;') == audit_count, 'Failed save preserves metadata/category/gallery and adds no success audit')
        check(status(identifier, 'CLOSED') == 1, 'Elapsed stale READY schedule no longer prevents closing')
        check(status(identifier, 'READY') < 0, 'CLOSED cannot reopen')
        canceled = operation('Insert', dict(fixture, p_ShowCode=run+'-cancel'))['id']
        status(canceled, 'READY')
        schedule(canceled, state='CANCELED')
        check(status(canceled, 'CLOSED') == 1, 'Canceled future schedule does not prevent closing')
        check(operation('Delete', {'p_ShowId': canceled, 'p_ModifiedBy': run})['code'] == -2, 'Canceled historical usage still prevents deleting show')
        call('UPDATE ShowSchedules SET IsDeleted=1 WHERE ShowID=' + str(canceled) + ';')
        check(operation('Delete', {'p_ShowId': canceled, 'p_ModifiedBy': run})['code'] == -2, 'Soft-deleted historical usage still prevents deleting show')
        standalone = operation('Insert', dict(fixture, p_ShowCode=run+'-standalone'))['id']
        check(operation('Delete', {'p_ShowId': standalone, 'p_ModifiedBy': run})['code'] == 1 and call('SELECT IsDeleted FROM Shows WHERE ShowID=' + str(standalone) + ';') == '1', 'Unused show is soft-deleted without erasing gallery/category rows')
        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
            results = list(pool.map(lambda _: operation('Insert', dict(fixture, p_ShowCode=run+'-race')), range(2)))
        check(sorted(r['code'] for r in results) == [-3, 1], 'Concurrent duplicate codes have exactly one success')
        check(call('SELECT COUNT(*) FROM LocalOperationsAudit WHERE Actor<>' + value(run) + ' OR EntityType<>\'SHOW\' OR CreatedAt IS NULL;') == '0', 'All successful operations have canonical actor, entity and time audit')
        data_before = call('SELECT JSON_ARRAY(ShowID,ShowName,Status,IsDeleted) FROM Shows ORDER BY ShowID; SELECT COUNT(*) FROM LocalOperationsAudit;')
        call(generate().replace('USE ticket_local;', 'USE `' + schema + '`;'))
        check(data_before == call('SELECT JSON_ARRAY(ShowID,ShowName,Status,IsDeleted) FROM Shows ORDER BY ShowID; SELECT COUNT(*) FROM LocalOperationsAudit;'), 'Candidate replay preserves shows and audit history')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        if created:
            drop_owned_schema(schema, run)
        report['fixture_cleaned'] = q("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='" + schema + "';") == '0'
        report['working_data_rights_routines_preserved'] = baseline == working_digest() and all_routines == q("SELECT ROUTINE_NAME,ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' ORDER BY ROUTINE_NAME;")
        if not report['fixture_cleaned'] or not report['working_data_rights_routines_preserved']:
            report['result'] = 'FAIL'
        report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        prefix = 'show-operations-deployed' if deployed else 'show-operations-isolated'
        for name in (prefix + '.json', prefix + '-' + run + '.json'):
            (local_db.RUNTIME / name).write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps({k: v for k, v in report.items() if k != 'checks'} | {'checks': len(report['checks'])}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
