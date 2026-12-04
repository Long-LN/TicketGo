"""M2 SQL invariants on isolated cloned tables/procedures; main user data stays unchanged."""
import concurrent.futures
import datetime
import hashlib
import json
import sys
import uuid

from build_hall_operations_sql import ROOT, NAMES, METADATA_NAME, generate, procedure
import local_db
from operations_testing import sql_value, working_digest, drop_owned_schema


def main():
    local_db.verify_instance()
    q = local_db.mysql_query
    run = uuid.uuid4().hex
    schema, actor = 'cms_ops_test_' + run, 'hall-' + run
    deployed = '--deployed' in sys.argv
    report = {'result': 'IN_PROGRESS', 'checks': [], 'schema': schema, 'tested_deployed': deployed,
              'candidate_sha256': hashlib.sha256(generate().encode()).hexdigest()}
    baseline = working_digest()
    routines_before = q("SELECT ROUTINE_NAME,ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' ORDER BY ROUTINE_NAME;")
    report['preimage_hashes'] = {}
    created = False

    def call(sql):
        return q('USE `' + schema + '`;\n' + sql)

    def check(condition, label):
        if not condition:
            raise RuntimeError(label)
        report['checks'].append(label)

    def atomic(payload):
        return json.loads(call('CALL Local_SP_Hall_SaveAtomic(' + sql_value(payload) + ",@id,@code,@message); SELECT JSON_OBJECT('id',@id,'code',@code);"))

    def payload(name, price=100):
        return {'SaveKey': str(uuid.uuid4()), 'UpdatedBy': actor, 'HallId': 0, 'VenueId': 1, 'HallName': name,
                'Capacity': 2, 'Scale': '2 seats', 'BackgroundImageUrl': '/fixture.png', 'Note': 'original', 'Status': 'UNUSED',
                'SeatTypesJson': json.dumps([{'SeatTypeName': 'VIP', 'DefaultPrice': price, 'Color': '#0080FF', 'SortOrder': 1}]),
                'SeatsJson': json.dumps([{'RowName': 'A', 'SeatNumber': i, 'SeatType': 'VIP'} for i in (1, 2)]),
                'CoordinatesJson': json.dumps([{'Name': 'A' + str(i), 'X': i * 20, 'Y': 20, 'Width': 17, 'Height': 17} for i in (1, 2)])}

    def metadata(identifier, name):
        return json.loads(call('CALL Local_SP_Hall_UpdateMetadata(' + str(identifier) + ',' + sql_value(name) + ",'<b>plain note</b>'," + sql_value(actor) + ",@code,@message); SELECT JSON_OBJECT('code',@code);"))

    def structure(identifier):
        return call('SELECT JSON_ARRAY(VenueId,Capacity,Scale,BackgroundImageUrl,Status) FROM Halls WHERE HallId=' + str(identifier) + '; SELECT JSON_ARRAY(HallSeatTypeId,SeatTypeName,DefaultPrice,Color,SortOrder,ItemID,IsDeleted) FROM HallSeatType WHERE HallId=' + str(identifier) + ' ORDER BY HallSeatTypeId; SELECT JSON_ARRAY(SeatID,HallSeatTypeId,RowName,SeatNumber,Pos_X,Pos_Y,Width,Height,IsDeleted) FROM SeatMap WHERE HallId=' + str(identifier) + ' ORDER BY SeatID;')

    try:
        q('CREATE DATABASE `' + schema + '` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;')
        created = True
        q('CREATE TABLE `' + schema + "`.LocalTestOwnership(RunID CHAR(32) PRIMARY KEY); INSERT INTO `" + schema + "`.LocalTestOwnership VALUES('" + run + "');")
        q((ROOT / '013-performance-schema.sql').read_text(encoding='utf-8').replace('USE ticket_local;', 'USE `' + schema + '`;'))
        q('CREATE TABLE `' + schema + '`.SchemaVersions LIKE ticket_local.SchemaVersions; CREATE TABLE `' + schema + '`.LocalHallSaveRequests LIKE ticket_local.LocalHallSaveRequests;')
        bodies = []
        names = list(NAMES) + ([METADATA_NAME] if deployed else [])
        for name in names:
            parameters = q("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;").splitlines()
            body = q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")
            report['preimage_hashes'][name] = hashlib.sha256(''.join(body.split()).encode()).hexdigest()
            if not deployed:
                source = (ROOT / ('021-hall-save-atomic.sql' if name.startswith('Local_') else '014-performance-procedures.sql')).read_text(encoding='utf-8')
                block = procedure(source, name)
                original = block[block.index('main: BEGIN'):block.rindex('END$$') + 3]
                check(''.join(body.split()) == ''.join(original.split()), 'Working routine matches known preimage: ' + name)
            bodies.append('CREATE PROCEDURE ' + name + '(' + ','.join(parameters) + ')\n' + body + '$$')
        slug = q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='LocalP2SkuSlug';")
        call('DELIMITER $$\nCREATE FUNCTION LocalP2SkuSlug(label VARCHAR(50)) RETURNS VARCHAR(100) DETERMINISTIC NO SQL\n' + slug + '$$\n' + '\n'.join(bodies) + '\nDELIMITER ;')
        view_before = q("SELECT VIEW_DEFINITION FROM information_schema.VIEWS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='LocalHallRows';")
        report['view_preimage_sha256'] = hashlib.sha256(view_before.encode()).hexdigest()
        if not deployed:
            clone_view = q("SELECT VIEW_DEFINITION FROM information_schema.VIEWS WHERE TABLE_SCHEMA='" + schema + "' AND TABLE_NAME='LocalHallRows';")
            check(''.join(view_before.replace('`ticket_local`', '`SCHEMA`').split()) == ''.join(clone_view.replace('`' + schema + '`', '`SCHEMA`').split()), 'Working hall view matches the isolated schema baseline')
        call("INSERT INTO Venues(VenueID,VenueName,VenueAddr) VALUES(1,'fixture','local');")
        # A deployed run uses the current schema constraint as well as current bodies.
        call(generate().replace('USE ticket_local;', 'USE `' + schema + '`;'))
        if deployed:
            for name in names:
                live = q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")
                test = q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='" + schema + "' AND ROUTINE_NAME='" + name + "';")
                check(''.join(live.split()) == ''.join(test.split()), 'Candidate equals deployed body: ' + name)
        zero = payload(actor + '-zero', 0)
        zero_result = atomic(zero)
        check(zero_result['code'] == 1 and zero_result['id'] > 0, 'Zero VNĐ hall base price is accepted')
        first = zero_result['id']
        check(call('SELECT DefaultPrice FROM HallSeatType WHERE HallId=' + str(first) + ';') == '0', 'Zero price persists without implicit replacement')
        check(atomic(payload(actor + '-negative', -1))['code'] == -8, 'Negative base price is rejected atomically')
        check(atomic(payload(actor + '-fraction', 0.5))['code'] == -8, 'Fractional VNĐ base price is rejected atomically')
        check(call('SELECT COUNT(*) FROM Halls;') == '1', 'Invalid creates leave no hall metadata')
        second = atomic(payload(actor + '-second'))['id']
        check(second > first, 'Second owned hall exists')
        call("INSERT INTO Shows(ShowCode,ShowName,Status) VALUES('fixture','fixture','READY'); INSERT INTO ShowSchedules(ShowID,HallId,StartTime,EndTime,OpenSaleTime,CloseSaleTime,Duration,Status) VALUES(1," + str(first) + ",DATE_ADD(NOW(),INTERVAL 1 DAY),DATE_ADD(NOW(),INTERVAL 25 HOUR),NOW(),DATE_ADD(NOW(),INTERVAL 23 HOUR),60,'CANCELED');")
        before = structure(first)
        changed = dict(zero, HallId=first, SaveKey=str(uuid.uuid4()), HallName=actor + '-bad')
        check(atomic(changed)['code'] == -2 and structure(first) == before, 'Canceled historical schedule still freezes the atomic structural editor')
        for sql, label in [
            ('CALL CMS_SP_Hall_ImportSeatMap(' + str(first) + ',0,' + sql_value(zero['SeatsJson']) + ",'SAVE'," + sql_value(actor) + ',@code,@message);', 'Direct import'),
            ('CALL CMS_SP_Hall_UpdateSeatCoordinates(' + str(first) + ',' + sql_value(zero['CoordinatesJson']) + ',' + sql_value(actor) + ',@code,@message);', 'Direct coordinate update'),
            ('CALL CMS_SP_Hall_Delete(' + str(first) + ',' + sql_value(actor) + ',@code,@message);', 'Direct delete'),
            ('CALL CMS_SP_Hall_Save_Wizard(' + str(first) + ',1,' + sql_value(actor + '-bad') + ",2,'2 seats','/other.png','note','UNUSED'," + sql_value(zero['SeatTypesJson']) + ',' + sql_value(actor) + ',@id,@code,@message);', 'Direct wizard')]:
            check(call(sql + ' SELECT @code;') == '-2', label + ' is blocked after any schedule usage')
            check(structure(first) == before, label + ' denial leaves structure unchanged')
        view = call('SELECT DisplayStatus,AllowedActions FROM LocalHallRows WHERE HallId=' + str(first) + ';')
        check(view == 'IN_USE\tVIEW,CLOSE', 'Canceled schedule hall remains used with close-only structural actions')
        check(metadata(first, actor + '-renamed')['code'] == 1 and structure(first) == before, 'Metadata-only update of used hall preserves every structural field')
        check(call('SELECT HallName,Note,UpdatedBy FROM Halls WHERE HallId=' + str(first) + ';') == actor + '-renamed\t<b>plain note</b>\t' + actor, 'Metadata readback retains literal note and canonical actor')
        check(metadata(first, actor + '-second')['code'] == -4, 'Metadata-only rename respects same-venue uniqueness')
        check(call('CALL CMS_SP_Hall_ChangeStatus(' + str(first) + ",'CLOSE'," + sql_value(actor) + ',@code,@message); SELECT @code;') == '1', 'Hall with only canceled schedules can close')
        check(call('CALL CMS_SP_Hall_ChangeStatus(' + str(first) + ",'OPEN'," + sql_value(actor) + ',@code,@message); SELECT @code;') == '1', 'Used hall can reopen without making structure editable')
        call("UPDATE ShowSchedules SET Status='OPEN_SALE';")
        check(call('CALL CMS_SP_Hall_ChangeStatus(' + str(first) + ",'CLOSE'," + sql_value(actor) + ',@code,@message); SELECT @code;') == '-2', 'Live future schedule blocks hall close')
        check(call('SELECT AllowedActions FROM LocalHallRows WHERE HallId=' + str(first) + ';') == 'VIEW', 'Live schedule hides invalid close action')
        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
            outcomes = list(pool.map(lambda identifier: metadata(identifier, actor + '-same-name'), (first, second)))
        check(sorted(r['code'] for r in outcomes) == [-4, 1], 'Concurrent metadata renames cannot create duplicate hall names')
        before_replay = structure(first)
        check(atomic(zero)['id'] == first and structure(first) == before_replay, 'Original create retry after usage returns ID without overwriting later data')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        if created:
            drop_owned_schema(schema, run)
        report['fixture_cleaned'] = q("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='" + schema + "';") == '0'
        report['working_data_rights_routines_preserved'] = baseline == working_digest() and routines_before == q("SELECT ROUTINE_NAME,ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' ORDER BY ROUTINE_NAME;")
        if not report['fixture_cleaned'] or not report['working_data_rights_routines_preserved']:
            report['result'] = 'FAIL'
        report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        prefix = 'hall-operations-deployed' if deployed else 'hall-operations-isolated'
        for name in (prefix + '.json', prefix + '-' + run + '.json'):
            (local_db.RUNTIME / name).write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps({k: v for k, v in report.items() if k != 'checks'} | {'checks': len(report['checks'])}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
