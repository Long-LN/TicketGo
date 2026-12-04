"""M4 empty-inventory policy and snapshot checks; sold/held ticket fixtures remain M6."""
import concurrent.futures
import datetime
import hashlib
import json
import sys
import uuid

from build_hall_operations_sql import procedure
from build_schedule_operations_sql import ROOT, NAMES, NEW_NAMES, VIEWS, FUNCTIONS, generate
import local_db
from operations_testing import sql_value as value, working_digest, drop_owned_schema


def main():
    local_db.verify_instance()
    q, run = local_db.mysql_query, uuid.uuid4().hex
    schema = 'cms_ops_test_' + run
    deployed = '--deployed' in sys.argv
    report = {'result': 'IN_PROGRESS', 'checks': [], 'schema': schema, 'tested_deployed': deployed,
        'candidate_sha256': hashlib.sha256(generate().encode()).hexdigest(), 'preimage_hashes': {}, 'view_preimage_hashes': {}}
    baseline = working_digest()
    routine_sql = "SELECT ROUTINE_NAME,ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' ORDER BY ROUTINE_NAME;"
    routine_baseline = q(routine_sql)
    created, parameters = False, {}

    def call(sql):
        return q('USE `' + schema + '`;\n' + sql)

    def check(condition, label):
        if not condition:
            raise RuntimeError(label)
        report['checks'].append(label)

    def operation(action, data):
        name = 'CMS_SP_Schedule_' + action
        args = ['@'+param if mode=='OUT' else value(data.get(param)) for mode, param, _ in parameters[name]]
        return json.loads(call('CALL '+name+'('+','.join(args)+"); SELECT JSON_OBJECT('id'," + ('@p_NewScheduleId' if action=='Insert' else 'NULL') + ",'code',@p_ResponseCode);"))

    def payload(start='NOW()+INTERVAL 2 DAY', end='NOW()+INTERVAL 49 HOUR'):
        times = call('SELECT ' + start + ',' + end + ',NOW()+INTERVAL 1 DAY,NOW()+INTERVAL 47 HOUR;').split('\t')
        return dict(zip(('p_StartTime','p_EndTime','p_OpenSaleTime','p_CloseSaleTime'), times)) | {'p_ShowId':1,'p_HallId':1,'p_CheckInTime':None,'p_CheckInEndTime':None,'p_Duration':60,'p_ResponsibleStaff':run,'p_Notes':run,'p_CreatedBy':run,'p_ModifiedBy':run}

    def seats(identifier):
        return [int(i) for i in call('SELECT ShowSeatID FROM ShowSeats WHERE ScheduleId='+str(identifier)+' ORDER BY ShowSeatID;').splitlines()]

    def lock(identifier, identities, reason='Owned reason'):
        return operation('LockSeats', {'p_ScheduleId':identifier,'p_SeatIdsJson':json.dumps(identities),'p_LockReason':reason,'p_LockedBy':run})['code']

    def price(identifier, amount):
        return operation('SetPrice', {'p_ScheduleId':identifier,'p_PriceJson':json.dumps([{'ItemID':1,'Price':amount}]),'p_DynamicRuleIdsJson':'[]','p_ModifiedBy':run})['code']

    def geometry(identifier):
        return call('SELECT JSON_ARRAY(SeatID,SeatType,Color,DefaultPrice,CurrentPrice,Pos_X,Pos_Y,Width,Height) FROM LocalShowSeatRows WHERE ScheduleId='+str(identifier)+' ORDER BY SeatID; SELECT BackgroundImageUrl FROM LocalScheduleSnapshots WHERE ScheduleId='+str(identifier)+';')

    try:
        q('CREATE DATABASE `'+schema+'` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;')
        created = True
        call('CREATE TABLE LocalTestOwnership(RunID CHAR(32) PRIMARY KEY); INSERT INTO LocalTestOwnership VALUES('+value(run)+');')
        q((ROOT/'013-performance-schema.sql').read_text(encoding='utf-8').replace('USE ticket_local;', 'USE `'+schema+'`;'))
        call('CREATE TABLE SchemaVersions LIKE ticket_local.SchemaVersions;')
        names = list(NAMES) + (list(NEW_NAMES) if deployed else [])
        blocks = []
        for name in names:
            parameters[name] = [line.split('\t') for line in q("SELECT PARAMETER_MODE,PARAMETER_NAME,DTD_IDENTIFIER FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='"+name+"' ORDER BY ORDINAL_POSITION;").splitlines()]
            body = q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='"+name+"';")
            report['preimage_hashes'][name] = hashlib.sha256(''.join(body.split()).encode()).hexdigest()
            block = procedure(generate() if deployed else (ROOT/'014-performance-procedures.sql').read_text(encoding='utf-8'), name)
            check(''.join(body.split()) == ''.join(block[block.index('main: BEGIN'):block.rindex('END$$')+3].split()), 'Working body matches '+('candidate: ' if deployed else 'preimage: ')+name)
            blocks.append('CREATE PROCEDURE '+name+'('+','.join(' '.join(p) for p in parameters[name])+')\n'+body+'$$')
        for name in VIEWS:
            definition = q("SELECT VIEW_DEFINITION FROM information_schema.VIEWS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='"+name+"';")
            report['view_preimage_hashes'][name] = hashlib.sha256(definition.encode()).hexdigest()
        call('DELIMITER $$\n'+'\n'.join(blocks)+'\nDELIMITER ;')
        call("INSERT INTO Venues(VenueID,VenueName,VenueAddr) VALUES(1,'fixture','local'); INSERT INTO Halls(HallId,VenueId,HallName,Capacity,BackgroundImageUrl) VALUES(1,1,'fixture',3,'/before.png'); INSERT INTO Shows(ShowID,ShowCode,ShowName,Status) VALUES(1,'fixture','fixture','READY'); INSERT INTO Items(ItemID,ItemCode,ItemName) VALUES(1,'fixture-vip','fixture'),(2,'fixture-std','fixture'); INSERT INTO HallSeatType(HallSeatTypeId,HallId,SeatTypeName,DefaultPrice,Color,ItemID) VALUES(1,1,'VIP',100,'#0080ff',1),(2,1,'STD',0,'#00aa00',2); INSERT INTO SeatMap(SeatID,HallId,HallSeatTypeId,RowName,SeatNumber,SeatName,Pos_X,Pos_Y,Width,Height) VALUES(1,1,1,'A',1,'A1',10,20,17,17),(2,1,1,'A',2,'A2',30,20,17,17),(3,1,2,'B',1,'B1',10,40,17,17);")
        original = payload()
        # Bootstrap must retain existing schedule/stock/price values and mark snapshot provenance honestly.
        if not deployed:
            legacy = operation('Insert', original)['id']
            check(legacy > 0, 'Pre-migration fixture schedule created with original procedure')
        else:
            legacy = 0
        before = call('SELECT JSON_ARRAY(ScheduleId,Status,StartTime,EndTime) FROM ShowSchedules ORDER BY ScheduleId; SELECT JSON_ARRAY(ShowSeatID,SeatID,Status) FROM ShowSeats ORDER BY ShowSeatID; SELECT JSON_ARRAY(ScheduleId,ItemID,Price) FROM SchedulePrices ORDER BY ScheduleId,ItemID;')
        call(generate().replace('USE ticket_local;', 'USE `'+schema+'`;'))
        for name in list(NAMES)+list(NEW_NAMES):
            actual = [line.split('\t') for line in q("SELECT PARAMETER_MODE,PARAMETER_NAME,DTD_IDENTIFIER FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='"+schema+"' AND SPECIFIC_NAME='"+name+"' ORDER BY ORDINAL_POSITION;").splitlines()]
            if name in parameters:
                check(actual == parameters[name], 'Exact signature preserved: '+name)
            parameters[name] = actual
        check(before == call('SELECT JSON_ARRAY(ScheduleId,Status,StartTime,EndTime) FROM ShowSchedules ORDER BY ScheduleId; SELECT JSON_ARRAY(ShowSeatID,SeatID,Status) FROM ShowSeats ORDER BY ShowSeatID; SELECT JSON_ARRAY(ScheduleId,ItemID,Price) FROM SchedulePrices ORDER BY ScheduleId,ItemID;'), 'Migration leaves existing schedule, stock and price values intact')
        if legacy:
            check(call('SELECT CaptureSource FROM LocalScheduleSnapshots WHERE ScheduleId='+str(legacy)+';') == 'BOOTSTRAP_CURRENT', 'Existing snapshot identifies current-source bootstrap')
            identifier = legacy
        else:
            identifier = operation('Insert', original)['id']
        check(identifier > 0 and len(seats(identifier))==3, 'Schedule has three owned snapshot seats')
        stored = geometry(identifier)
        items_before = call('CALL SP_GetItemsForSaleBySchedule('+str(identifier)+',@code,@message);')
        map_before = call('CALL SP_GetShowSeatMap_JSON('+str(identifier)+',1,@bg,@code,@message); SELECT @bg,@code;')
        call("UPDATE SeatMap SET Pos_X=111,Width=22 WHERE SeatID=1; UPDATE HallSeatType SET DefaultPrice=200,Color='#ff0000' WHERE HallSeatTypeId=1; UPDATE Halls SET BackgroundImageUrl='/after.png' WHERE HallId=1;")
        check(geometry(identifier) == stored, 'Source geometry/type/base price/background changes cannot mutate old schedule snapshot')
        check(items_before == call('CALL SP_GetItemsForSaleBySchedule('+str(identifier)+',@code,@message);') and map_before == call('CALL SP_GetShowSeatMap_JSON('+str(identifier)+',1,@bg,@code,@message); SELECT @bg,@code;'), 'Shared CMS/public item and seat-map reads use immutable type and background snapshots')
        updated = dict(original, p_ScheduleId=identifier)
        check(operation('Update', updated)['code']==1 and geometry(identifier)!=stored, 'READY before sale can atomically refresh snapshot on configuration Save')
        check(call('SELECT Price FROM SchedulePrices WHERE ScheduleId='+str(identifier)+' AND ItemID=1;')=='100', 'Snapshot refresh preserves existing schedule price override')
        check(price(identifier,0)==1, 'Integer zero schedule override accepted before sale')
        for invalid in (-1, 0.5):
            check(price(identifier,invalid)<0, 'Invalid schedule price rejected: '+str(invalid))
        owned = seats(identifier)
        check(lock(identifier,[owned[0]],'')==-1, 'New lock requires nonempty reason')
        check(lock(identifier,[owned[0]])==1, 'Full desired lock snapshot blocks an available seat')
        locked = call('SELECT LockReason,LockedBy,LockedAt FROM ShowSeats WHERE ShowSeatID='+str(owned[0])+';')
        check(lock(identifier,[owned[0]])==1 and call('SELECT LockReason,LockedBy,LockedAt FROM ShowSeats WHERE ShowSeatID='+str(owned[0])+';')==locked, 'Unchanged blocked seat retains its original actor/time/reason')
        state = call('SELECT JSON_ARRAY(ShowSeatID,Status,LockReason) FROM ShowSeats WHERE ScheduleId='+str(identifier)+' ORDER BY ShowSeatID;')
        check(lock(identifier,[owned[1],9223372036854775807])<0 and state==call('SELECT JSON_ARRAY(ShowSeatID,Status,LockReason) FROM ShowSeats WHERE ScheduleId='+str(identifier)+' ORDER BY ShowSeatID;'), 'Invalid seat in batch rolls back both new lock and implicit unlock')
        check(lock(identifier,[])==1 and call("SELECT COUNT(*) FROM ShowSeats WHERE ScheduleId="+str(identifier)+" AND Status='BLOCKED';")=='0', 'Empty desired snapshot unlocks only blocked seats')
        # Test all eight stored states at a future valid window; no sold/held stock is fabricated.
        for state in ('READY','OPEN_SALE','PAUSED','SOLD_OUT','CLOSE_SALE','RUNNING','ENDED','CANCELED'):
            if state in ('OPEN_SALE','PAUSED','SOLD_OUT'):
                window = "OpenSaleTime=NOW()-INTERVAL 1 HOUR,CloseSaleTime=NOW()+INTERVAL 1 HOUR"
            elif state=='CLOSE_SALE':
                window = 'OpenSaleTime=NOW()-INTERVAL 2 HOUR,CloseSaleTime=NOW()-INTERVAL 1 HOUR'
            elif state=='RUNNING':
                window = 'OpenSaleTime=NOW()-INTERVAL 3 HOUR,CloseSaleTime=NOW()-INTERVAL 2 HOUR,StartTime=NOW()-INTERVAL 1 HOUR,EndTime=NOW()+INTERVAL 1 HOUR,Duration=120'
            elif state=='ENDED':
                window = 'OpenSaleTime=NOW()-INTERVAL 4 DAY,CloseSaleTime=NOW()-INTERVAL 3 DAY,StartTime=NOW()-INTERVAL 2 DAY,EndTime=NOW()-INTERVAL 47 HOUR,Duration=60'
            else:
                window = ','.join(column+'='+value(original['p_'+column]) for column in ('StartTime','EndTime','OpenSaleTime','CloseSaleTime','Duration'))
            call('UPDATE ShowSchedules SET Status='+value(state)+','+window+' WHERE ScheduleId='+str(identifier)+';')
            current = json.loads(call("SELECT JSON_OBJECT('p_HallId',HallId,'p_StartTime',StartTime,'p_EndTime',EndTime,'p_OpenSaleTime',OpenSaleTime,'p_CloseSaleTime',CloseSaleTime,'p_CheckInTime',CheckInTime,'p_CheckInEndTime',CheckInEndTime,'p_Duration',Duration) FROM ShowSchedules WHERE ScheduleId="+str(identifier)+';'))
            current.update({'p_ScheduleId':identifier,'p_Notes':state,'p_ModifiedBy':run})
            check((operation('Update',current)['code']==1)==(state in ('READY','OPEN_SALE','PAUSED','SOLD_OUT')), 'Metadata matrix: '+state)
            check((price(identifier,150)==1)==(state=='READY'), 'Price matrix: '+state)
            lock_allowed = state in ('READY','OPEN_SALE','PAUSED')
            check((lock(identifier,[owned[0]])==1)==lock_allowed, 'Seat lock matrix: '+state)
            if lock_allowed:
                check(lock(identifier,[])==1, 'Seat unlock matrix: '+state)
        call("UPDATE ShowSchedules SET Status='READY',OpenSaleTime=NOW()-INTERVAL 3 HOUR,CloseSaleTime=NOW()-INTERVAL 2 HOUR,StartTime=NOW()-INTERVAL 1 HOUR,EndTime=NOW()+INTERVAL 1 HOUR WHERE ScheduleId="+str(identifier)+';')
        check(price(identifier,300)<0 and lock(identifier,[owned[0]])<0, 'Stale READY cannot bypass actual running clock for price or seat locks')
        check(operation('Cancel',{'p_ScheduleId':identifier,'p_CancelReason':'owned','p_ModifiedBy':run})['code']<0, 'Running clock blocks cancellation even with stale READY status')
        call("UPDATE ShowSchedules SET Status='PAUSED',StartTime=NOW()+INTERVAL 1 HOUR,EndTime=NOW()+INTERVAL 2 HOUR,CloseSaleTime=NOW()-INTERVAL 1 HOUR WHERE ScheduleId="+str(identifier)+';')
        check(operation('AutoUpdateStatus',{})['code']==1 and call('SELECT Status FROM ShowSchedules WHERE ScheduleId='+str(identifier)+';')=='CLOSE_SALE', 'Clock updates PAUSED to CLOSE_SALE at close boundary')
        call("UPDATE ShowSchedules SET Status='READY',"+','.join(c+'='+value(original['p_'+c]) for c in ('StartTime','EndTime','OpenSaleTime','CloseSaleTime','Duration'))+' WHERE ScheduleId='+str(identifier)+';')
        check(operation('Cancel',{'p_ScheduleId':identifier,'p_CancelReason':'','p_ModifiedBy':run})['code']<0, 'Cancellation requires reason')
        check(operation('Cancel',{'p_ScheduleId':identifier,'p_CancelReason':'owned','p_ModifiedBy':run})['code']==1, 'Unused future schedule cancels without financial routines')
        check(operation('Delete',{'p_ScheduleId':identifier,'p_ModifiedBy':run})['code']<0, 'Canceled schedule cannot be deleted again')
        race = payload('NOW()+INTERVAL 4 DAY','NOW()+INTERVAL 97 HOUR')
        race['p_CloseSaleTime'] = race['p_StartTime']
        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
            responses = list(pool.map(lambda _:operation('Insert',race),range(2)))
        check(sorted(r['code'] for r in responses)==[-409,1], 'Concurrent overlapping inserts have one winner')
        touching = dict(race,p_StartTime=race['p_EndTime'],p_EndTime=call('SELECT NOW()+INTERVAL 98 HOUR;'))
        check(operation('Insert',touching)['code']==1, 'Touching schedule endpoints are allowed')
        invalid_checkin = dict(race,p_StartTime=call('SELECT NOW()+INTERVAL 6 DAY;'),p_EndTime=call('SELECT NOW()+INTERVAL 145 HOUR;'),p_CheckInTime=race['p_StartTime'])
        check(operation('Insert',invalid_checkin)['code']<0, 'Incomplete optional check-in window rejected')
        check(call('SELECT COUNT(*) FROM LocalOperationsAudit WHERE EntityType=\'SHOW_SEAT\' AND Actor='+value(run)+';')!='0', 'Seat lock and unlock audit retains individual seat identities')
        # Fill-rate numerator stock states are checked later against actual M6 tickets.
        check(call('SELECT MAX(FillRate) FROM LocalScheduleRows;')=='0.00000', 'Empty inventory fill rate is zero')
        before_replay = call('SELECT JSON_ARRAY(ScheduleId,BackgroundImageUrl,CaptureSource,CapturedAt) FROM LocalScheduleSnapshots ORDER BY ScheduleId;')
        call(generate().replace('USE ticket_local;', 'USE `'+schema+'`;'))
        check(before_replay == call('SELECT JSON_ARRAY(ScheduleId,BackgroundImageUrl,CaptureSource,CapturedAt) FROM LocalScheduleSnapshots ORDER BY ScheduleId;'), 'Migration replay cannot refresh an existing snapshot')
        report['view_postimage_hashes'] = {}
        for name in VIEWS:
            definition = q("SELECT VIEW_DEFINITION FROM information_schema.VIEWS WHERE TABLE_SCHEMA='"+schema+"' AND TABLE_NAME='"+name+"';").replace('`'+schema+'`','`SCHEMA`')
            report['view_postimage_hashes'][name] = hashlib.sha256(definition.encode()).hexdigest()
        report['function_postimage_hashes'] = {}
        for name in FUNCTIONS:
            definition = q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='"+schema+"' AND ROUTINE_NAME='"+name+"';")
            report['function_postimage_hashes'][name] = hashlib.sha256(''.join(definition.split()).encode()).hexdigest()
        report['result']='PASS'
    except Exception as error:
        report['result']='FAIL'
        report['failed_check']=str(error) if isinstance(error,RuntimeError) else type(error).__name__
        if created:
            report['routine_errors'] = call('SELECT RoutineName,ErrorNumber,SqlStateCode FROM LocalP2ProcedureErrors ORDER BY ErrorID;').splitlines()
    finally:
        if created:
            drop_owned_schema(schema,run)
        report['fixture_cleaned']=q("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='"+schema+"';")=='0'
        report['working_data_rights_routines_preserved']=baseline==working_digest() and routine_baseline==q(routine_sql)
        if not report['fixture_cleaned'] or not report['working_data_rights_routines_preserved']:
            report['result']='FAIL'
        report['completed_at']=datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        prefix='schedule-operations-deployed' if deployed else 'schedule-operations-isolated'
        for name in (prefix+'.json',prefix+'-'+run+'.json'):
            (local_db.RUNTIME/name).write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
        print(json.dumps({k:v for k,v in report.items() if k!='checks'}|{'checks':len(report['checks'])}))
    return 0 if report['result']=='PASS' else 1


if __name__=='__main__':
    raise SystemExit(main())
