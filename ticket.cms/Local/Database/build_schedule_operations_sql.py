"""Approved local schedule policy, immutable per-schedule configuration and audit."""
from pathlib import Path
import re
from build_hall_operations_sql import procedure

ROOT = Path(__file__).resolve().parent
VERSION = 15
DESCRIPTION = 'Local schedule snapshots clock policy and nonfinancial cancellation'
FUNCTIONS = ('LocalScheduleEffectiveStatus', 'LocalScheduleHasTransactions')
NEW_NAMES = ('CMS_SP_Schedule_Cancel',)
NAMES = tuple('CMS_SP_Schedule_' + action for action in ('Insert', 'Update', 'GetById', 'GetSeatMap_JSON', 'SetPrice', 'LockSeats', 'UnlockSeats', 'Delete', 'ChangeStatus', 'AutoUpdateStatus'))
NAMES += ('SP_GetItemsForSaleBySchedule', 'SP_GetShowSeatMap_JSON')
TABLES = ('LocalScheduleSnapshots', 'LocalScheduleTypeSnapshots', 'LocalScheduleSeatSnapshots', 'LocalScheduleTransactions')
VIEWS = ('LocalShowSeatRows', 'LocalScheduleRows', 'LocalShowRows')
DDL = '''CREATE TABLE IF NOT EXISTS LocalScheduleSnapshots(
 ScheduleId INT PRIMARY KEY,HallId INT NOT NULL,HallName VARCHAR(200) NOT NULL,Capacity INT NOT NULL,
 BackgroundImageUrl VARCHAR(500) NULL,CaptureSource VARCHAR(30) NOT NULL,CapturedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
 FOREIGN KEY(ScheduleId) REFERENCES ShowSchedules(ScheduleId)) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS LocalScheduleTypeSnapshots(
 ScheduleId INT NOT NULL,HallSeatTypeId INT NOT NULL,SeatTypeName VARCHAR(50) NOT NULL,DefaultPrice BIGINT NOT NULL,
 Color VARCHAR(20) NOT NULL,SortOrder INT NOT NULL,ItemID INT NOT NULL,PRIMARY KEY(ScheduleId,HallSeatTypeId),
 UNIQUE KEY UX_SnapshotType_Item(ScheduleId,ItemID),FOREIGN KEY(ScheduleId) REFERENCES LocalScheduleSnapshots(ScheduleId),CHECK(DefaultPrice>=0)) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS LocalScheduleSeatSnapshots(
 ScheduleId INT NOT NULL,SeatID INT NOT NULL,HallId INT NOT NULL,HallSeatTypeId INT NOT NULL,RowName VARCHAR(5) NOT NULL,
 SeatNumber INT NOT NULL,SeatName VARCHAR(20) NOT NULL,HtmlCssClass VARCHAR(100) NULL,GridRow INT NULL,GridColumn INT NULL,
 Pos_X DECIMAL(18,4) NULL,Pos_Y DECIMAL(18,4) NULL,Width DECIMAL(18,4) NULL,Height DECIMAL(18,4) NULL,
 PRIMARY KEY(ScheduleId,SeatID),FOREIGN KEY(ScheduleId,HallSeatTypeId) REFERENCES LocalScheduleTypeSnapshots(ScheduleId,HallSeatTypeId)) ENGINE=InnoDB;
-- Persistent evidence of an order/hold, including closed history. M6 fixtures must reference this identity.
CREATE TABLE IF NOT EXISTS LocalScheduleTransactions(
 TransactionKey CHAR(36) CHARACTER SET ascii PRIMARY KEY,ScheduleId INT NOT NULL,TransactionKind VARCHAR(10) NOT NULL,
 CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),FOREIGN KEY(ScheduleId) REFERENCES ShowSchedules(ScheduleId),
 KEY IX_ScheduleTransaction(ScheduleId),CHECK(TransactionKind IN ('ORDER','HOLD'))) ENGINE=InnoDB;'''
FUNCTION_SQL = '''DROP FUNCTION IF EXISTS LocalScheduleEffectiveStatus$$
CREATE FUNCTION LocalScheduleEffectiveStatus(currentStatus VARCHAR(20),saleOpen DATETIME,saleClose DATETIME,performanceStart DATETIME,performanceEnd DATETIME)
RETURNS VARCHAR(20) NOT DETERMINISTIC NO SQL
BEGIN
 RETURN CASE WHEN currentStatus IN ('CANCELED','ENDED') THEN currentStatus
 WHEN NOW()>=performanceEnd THEN 'ENDED' WHEN NOW()>=performanceStart THEN 'RUNNING'
 WHEN NOW()>=saleClose THEN 'CLOSE_SALE' WHEN currentStatus IN ('PAUSED','SOLD_OUT') THEN currentStatus
 WHEN NOW()>=saleOpen THEN 'OPEN_SALE' ELSE 'READY' END;
END$$
DROP FUNCTION IF EXISTS LocalScheduleHasTransactions$$
CREATE FUNCTION LocalScheduleHasTransactions(scheduleKey INT) RETURNS BOOLEAN READS SQL DATA
BEGIN
 RETURN EXISTS(SELECT 1 FROM LocalScheduleTransactions WHERE ScheduleId=scheduleKey)
 OR EXISTS(SELECT 1 FROM ShowSeats WHERE ScheduleId=scheduleKey AND Status NOT IN ('AVAILABLE','BLOCKED'));
END$$'''


def reject(condition, message, code=-2):
    return "IF " + condition + " THEN ROLLBACK; SET p_ResponseCode=" + str(code) + ",p_ResponseMessage='" + message + "'; LEAVE main; END IF;\n"


GUARD = reject('NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted)', 'Lịch không tồn tại', -1)
EFFECTIVE = 'LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime)'
READ_EFFECTIVE = EFFECTIVE.replace('Status,', 's.Status,').replace('OpenSaleTime,', 's.OpenSaleTime,').replace('CloseSaleTime,', 's.CloseSaleTime,').replace('StartTime,', 's.StartTime,').replace('EndTime)', 's.EndTime)')
GET_EFFECTIVE = 'SELECT ' + EFFECTIVE + ' INTO effectiveStatus FROM ShowSchedules WHERE ScheduleId=p_ScheduleId;\n'
SEAT_COLUMNS = 'SeatID,HallId,HallSeatTypeId,RowName,SeatNumber,SeatName,HtmlCssClass,GridRow,GridColumn,Pos_X,Pos_Y,Width,Height'


def capture(schedule='scheduleValue', hall='p_HallId', source='SAVE'):
    return '''DELETE FROM LocalScheduleSeatSnapshots WHERE ScheduleId={schedule};
 DELETE FROM LocalScheduleTypeSnapshots WHERE ScheduleId={schedule};
 DELETE FROM LocalScheduleSnapshots WHERE ScheduleId={schedule};
 INSERT INTO LocalScheduleSnapshots(ScheduleId,HallId,HallName,Capacity,BackgroundImageUrl,CaptureSource)
 SELECT {schedule},HallId,HallName,Capacity,BackgroundImageUrl,'{source}' FROM Halls WHERE HallId={hall};
 INSERT INTO LocalScheduleTypeSnapshots SELECT {schedule},HallSeatTypeId,SeatTypeName,DefaultPrice,Color,SortOrder,ItemID FROM HallSeatType WHERE HallId={hall} AND NOT IsDeleted;
 INSERT INTO LocalScheduleSeatSnapshots SELECT {schedule},{columns} FROM SeatMap WHERE HallId={hall} AND NOT IsDeleted;
'''.format(schedule=schedule, hall=hall, source=source, columns=SEAT_COLUMNS)


def bootstrap():
    return '''DROP TEMPORARY TABLE IF EXISTS LocalNewScheduleSnapshots;
 CREATE TEMPORARY TABLE LocalNewScheduleSnapshots AS SELECT s.ScheduleId,s.HallId FROM ShowSchedules s WHERE NOT EXISTS(SELECT 1 FROM LocalScheduleSnapshots sn WHERE sn.ScheduleId=s.ScheduleId);
 START TRANSACTION;
 INSERT INTO LocalScheduleSnapshots(ScheduleId,HallId,HallName,Capacity,BackgroundImageUrl,CaptureSource) SELECT n.ScheduleId,h.HallId,h.HallName,h.Capacity,h.BackgroundImageUrl,'BOOTSTRAP_CURRENT' FROM LocalNewScheduleSnapshots n JOIN Halls h ON h.HallId=n.HallId;
 INSERT INTO LocalScheduleTypeSnapshots SELECT n.ScheduleId,t.HallSeatTypeId,t.SeatTypeName,t.DefaultPrice,t.Color,t.SortOrder,t.ItemID FROM LocalNewScheduleSnapshots n JOIN HallSeatType t ON t.HallId=n.HallId;
 INSERT INTO LocalScheduleSeatSnapshots SELECT n.ScheduleId,{columns} FROM LocalNewScheduleSnapshots n JOIN SeatMap m ON m.HallId=n.HallId JOIN ShowSeats ss ON ss.ScheduleId=n.ScheduleId AND ss.SeatID=m.SeatID;
 COMMIT; DROP TEMPORARY TABLE LocalNewScheduleSnapshots;
'''.format(columns=','.join('m.' + c for c in SEAT_COLUMNS.split(',')))


def views(source):
    show_seats = '''CREATE OR REPLACE VIEW LocalShowSeatRows AS SELECT m.SeatID,m.HallId,m.HallSeatTypeId,m.RowName,m.SeatNumber,m.SeatName,m.HtmlCssClass,m.GridRow,m.GridColumn,m.Pos_X,m.Pos_Y,m.Width,m.Height,
 FALSE AS IsDeleted,t.SeatTypeName AS SeatType,t.Color,t.DefaultPrice,t.ItemID,ss.ShowSeatID,ss.ScheduleId,ss.Status AS SeatStatus,ss.LockReason,ss.LockedBy,ss.LockedAt,p.Price AS CurrentPrice
 FROM ShowSeats ss JOIN LocalScheduleSeatSnapshots m ON m.ScheduleId=ss.ScheduleId AND m.SeatID=ss.SeatID
 JOIN LocalScheduleTypeSnapshots t ON t.ScheduleId=m.ScheduleId AND t.HallSeatTypeId=m.HallSeatTypeId JOIN SchedulePrices p ON p.ScheduleId=ss.ScheduleId AND p.ItemID=t.ItemID;'''
    start = source.index('CREATE OR REPLACE VIEW LocalScheduleRows')
    end = source.index('\nCREATE OR REPLACE VIEW ', start + 1)
    schedule = source[start:end].strip()
    if 's.*,DATE' in schedule:
        columns = 'ScheduleId,ShowID,HallId,StartTime,EndTime,OpenSaleTime,CloseSaleTime,CheckInTime,CheckInEndTime,Duration,ResponsibleStaff,Notes,IsDeleted,CreatedAt,CreatedBy,LastModify,ModifiedBy'
        schedule = schedule.replace('s.*,DATE', ','.join('s.'+c for c in columns.split(',')) + ',' + READ_EFFECTIVE + ' AS Status,DATE')
    schedule = schedule.replace('h.HallName,h.Capacity,h.BackgroundImageUrl,', 'sn.HallName,sn.Capacity,sn.BackgroundImageUrl,')
    schedule = schedule.replace('FROM ShowSchedules s JOIN Shows', 'FROM ShowSchedules s JOIN LocalScheduleSnapshots sn ON sn.ScheduleId=s.ScheduleId JOIN Shows')
    schedule = schedule.replace("t.Status IN ('SOLD','PAID')", "t.Status IN ('SOLD','PAID','CHECKED_IN')")
    schedule = schedule.replace('NULLIF(COUNT(*),0)', "NULLIF(SUM(t.Status<>'BLOCKED'),0)")
    if ' AS CanConfigure' not in schedule:
        flags = ",\n (" + READ_EFFECTIVE + "='READY' AND NOT LocalScheduleHasTransactions(s.ScheduleId)) AS CanConfigure"
        flags += ",\n (" + READ_EFFECTIVE + " IN ('READY','OPEN_SALE','PAUSED','SOLD_OUT')) AS CanEditMetadata"
        flags += ",\n (" + READ_EFFECTIVE + " IN ('READY','OPEN_SALE','PAUSED')) AS CanManageSeats"
        flags += ",\n (" + READ_EFFECTIVE + "='READY' AND NOT LocalScheduleHasTransactions(s.ScheduleId)) AS CanDelete"
        flags += ",\n (" + READ_EFFECTIVE + " NOT IN ('RUNNING','ENDED','CANCELED') AND NOT LocalScheduleHasTransactions(s.ScheduleId)) AS CanCancel"
        schedule = schedule.replace(' AS MinPrice\n', ' AS MinPrice' + flags + '\n')
    show_start = source.index('CREATE OR REPLACE VIEW LocalShowRows')
    show_end = source.index(' FROM Shows sh;', show_start) + len(' FROM Shows sh;')
    show = source[show_start:show_end]
    if "THEN 'OPEN_SALE'" not in show:
        marker = " WHEN EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.StartTime>NOW()) THEN 'UPCOMING'"
        addition = " WHEN EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND " + READ_EFFECTIVE + "='OPEN_SALE') THEN 'OPEN_SALE'\n"
        if marker not in show:
            raise RuntimeError('Unexpected show label view.')
        show = show.replace(marker, addition + marker)
    return {VIEWS[0]: show_seats, VIEWS[1]: schedule, VIEWS[2]: show}


def bodies():
    result = {}
    windows = '''SET endValue=COALESCE(p_EndTime,DATE_ADD(p_StartTime,INTERVAL p_Duration MINUTE));
 SET closeValue=COALESCE(p_CloseSaleTime,p_StartTime); SET openValue=COALESCE(p_OpenSaleTime,NOW());
''' + reject('p_StartTime IS NULL OR endValue IS NULL OR p_Duration IS NULL OR p_Duration<=0 OR p_Duration<>TIMESTAMPDIFF(MINUTE,p_StartTime,endValue) OR NOT(openValue<closeValue AND closeValue<=p_StartTime AND p_StartTime<endValue)', 'Cửa sổ thời gian không hợp lệ', -1) + reject('(p_CheckInTime IS NULL)<>(p_CheckInEndTime IS NULL) OR (p_CheckInTime IS NOT NULL AND (p_CheckInTime>=p_CheckInEndTime OR p_CheckInEndTime>endValue))', 'Cửa sổ check-in không hợp lệ', -1)
    resource = reject("NOT EXISTS(SELECT 1 FROM Halls h JOIN Venues v ON v.VenueID=h.VenueId WHERE h.HallId=p_HallId AND NOT h.IsDeleted AND h.Status<>'CLOSED' AND NOT v.IsDeleted AND v.Status='ACTIVE')", 'Rạp chưa hoạt động') + reject('NOT EXISTS(SELECT 1 FROM SeatMap WHERE HallId=p_HallId AND NOT IsDeleted)', 'Rạp chưa có ghế')
    for action in ('Insert', 'Update'):
        body = ''
        if action == 'Insert':
            body += reject("NOT EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND Status='READY' AND NOT IsDeleted)", 'Show chưa sẵn sàng')
        else:
            body += GUARD + GET_EFFECTIVE + reject("effectiveStatus NOT IN ('READY','OPEN_SALE','PAUSED','SOLD_OUT')", 'Trạng thái lịch chỉ cho phép xem')
            changed = ' OR '.join('NOT(p_'+p+' <=> '+p+')' for p in ('HallId', 'StartTime', 'EndTime', 'OpenSaleTime', 'CloseSaleTime', 'CheckInTime', 'CheckInEndTime', 'Duration'))
            body += "IF effectiveStatus<>'READY' OR LocalScheduleHasTransactions(p_ScheduleId) THEN\n" + reject('EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND ('+changed+'))', 'Chỉ được sửa ghi chú và người phụ trách') + "UPDATE ShowSchedules SET ResponsibleStaff=p_ResponsibleStaff,Notes=p_Notes,LastModify=NOW(),ModifiedBy=p_ModifiedBy WHERE ScheduleId=p_ScheduleId; INSERT INTO ScheduleActionLog(ScheduleId,Action,ActionBy) VALUES(p_ScheduleId,'METADATA',p_ModifiedBy); COMMIT; LEAVE main; END IF;\n"
            body += reject("p_HallId<>(SELECT HallId FROM ShowSchedules WHERE ScheduleId=p_ScheduleId) AND EXISTS(SELECT 1 FROM ShowSeats WHERE ScheduleId=p_ScheduleId AND Status='BLOCKED')", 'Không đổi rạp khi còn ghế khóa')
        body += resource + windows + reject("EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId AND NOT IsDeleted AND Status<>'CANCELED' AND StartTime<endValue AND EndTime>p_StartTime" + (' AND ScheduleId<>p_ScheduleId' if action=='Update' else '') + ')', 'Rạp bị trùng lịch', -409)
        if action == 'Insert':
            body += "INSERT INTO ShowSchedules(ShowID,HallId,StartTime,EndTime,OpenSaleTime,CloseSaleTime,CheckInTime,CheckInEndTime,Duration,ResponsibleStaff,Notes,Status,CreatedBy) VALUES(p_ShowId,p_HallId,p_StartTime,endValue,openValue,closeValue,p_CheckInTime,p_CheckInEndTime,p_Duration,p_ResponsibleStaff,p_Notes,'READY',p_CreatedBy); SET p_NewScheduleId=LAST_INSERT_ID(); SET scheduleValue=p_NewScheduleId;\n"
            actor = 'p_CreatedBy'
        else:
            body += '''SET scheduleValue=p_ScheduleId;
 IF p_HallId<>(SELECT HallId FROM ShowSchedules WHERE ScheduleId=p_ScheduleId) THEN
 DELETE FROM ShowSeats WHERE ScheduleId=p_ScheduleId; DELETE FROM SchedulePrices WHERE ScheduleId=p_ScheduleId; END IF;
 UPDATE ShowSchedules SET HallId=p_HallId,StartTime=p_StartTime,EndTime=endValue,OpenSaleTime=openValue,CloseSaleTime=closeValue,CheckInTime=p_CheckInTime,CheckInEndTime=p_CheckInEndTime,Duration=p_Duration,ResponsibleStaff=p_ResponsibleStaff,Notes=p_Notes,LastModify=NOW(),ModifiedBy=p_ModifiedBy WHERE ScheduleId=p_ScheduleId;
'''
            actor = 'p_ModifiedBy'
        body += capture() + '''INSERT INTO ShowSeats(ScheduleId,SeatID) SELECT scheduleValue,m.SeatID FROM LocalScheduleSeatSnapshots m WHERE m.ScheduleId=scheduleValue AND NOT EXISTS(SELECT 1 FROM ShowSeats ss WHERE ss.ScheduleId=scheduleValue AND ss.SeatID=m.SeatID);
 INSERT INTO SchedulePrices(ScheduleId,ItemID,Price) SELECT scheduleValue,t.ItemID,t.DefaultPrice FROM LocalScheduleTypeSnapshots t WHERE t.ScheduleId=scheduleValue AND NOT EXISTS(SELECT 1 FROM SchedulePrices p WHERE p.ScheduleId=scheduleValue AND p.ItemID=t.ItemID);
''' + "INSERT INTO ScheduleActionLog(ScheduleId,Action,ActionBy) VALUES(scheduleValue,'" + action.upper() + "'," + actor + ');'
        result['CMS_SP_Schedule_'+action] = body
    result['CMS_SP_Schedule_Delete'] = GUARD + GET_EFFECTIVE + reject("effectiveStatus<>'READY' OR LocalScheduleHasTransactions(p_ScheduleId)", 'Không thể xóa lịch đã hoạt động') + "UPDATE ShowSchedules SET IsDeleted=1,LastModify=NOW(),ModifiedBy=p_ModifiedBy WHERE ScheduleId=p_ScheduleId; INSERT INTO ScheduleActionLog(ScheduleId,Action,ActionBy) VALUES(p_ScheduleId,'DELETE',p_ModifiedBy);"
    cancel = GUARD + GET_EFFECTIVE + reject("effectiveStatus IN ('RUNNING','ENDED','CANCELED') OR LocalScheduleHasTransactions(p_ScheduleId)", 'Chỉ hủy lịch chưa diễn và chưa có đơn hoặc giữ ghế') + reject("COALESCE(TRIM(p_CancelReason),'')=''", 'Bắt buộc lý do hủy', -1) + "UPDATE ShowSchedules SET Status='CANCELED',LastModify=NOW(),ModifiedBy=p_ModifiedBy WHERE ScheduleId=p_ScheduleId; INSERT INTO ScheduleActionLog(ScheduleId,Action,Reason,ActionBy) VALUES(p_ScheduleId,'CANCEL',p_CancelReason,p_ModifiedBy);"
    result['CMS_SP_Schedule_Cancel'] = cancel
    transition = GUARD + GET_EFFECTIVE + "IF p_Status='CANCELED' THEN\n" + cancel + " COMMIT; LEAVE main; END IF;\n"
    transition += reject("p_Status IS NULL OR p_Status NOT IN ('READY','OPEN_SALE','PAUSED','SOLD_OUT','CLOSE_SALE','RUNNING','ENDED')", 'Trạng thái không hợp lệ', -1)
    transition += reject("effectiveStatus IN ('CANCELED','ENDED') AND p_Status<>effectiveStatus", 'Lịch đã kết thúc')
    transition += reject("p_Status IN ('OPEN_SALE','PAUSED') AND (effectiveStatus NOT IN ('READY','OPEN_SALE','PAUSED') OR NOW()<(SELECT OpenSaleTime FROM ShowSchedules WHERE ScheduleId=p_ScheduleId) OR NOW()>=(SELECT CloseSaleTime FROM ShowSchedules WHERE ScheduleId=p_ScheduleId))", 'Ngoài thời gian mở bán')
    transition += reject("p_Status NOT IN ('OPEN_SALE','PAUSED','SOLD_OUT') AND p_Status<>effectiveStatus", 'Không cho phép chuyển ngược thời gian')
    transition += reject("p_Status='SOLD_OUT' AND (effectiveStatus NOT IN ('OPEN_SALE','SOLD_OUT') OR EXISTS(SELECT 1 FROM ShowSeats WHERE ScheduleId=p_ScheduleId AND Status='AVAILABLE') OR NOT EXISTS(SELECT 1 FROM ShowSeats WHERE ScheduleId=p_ScheduleId AND Status IN ('SOLD','PAID','CHECKED_IN')))", 'Ghế khóa không phải vé đã bán')
    transition += "UPDATE ShowSchedules SET Status=p_Status,LastModify=NOW(),ModifiedBy=p_ModifiedBy WHERE ScheduleId=p_ScheduleId; INSERT INTO ScheduleActionLog(ScheduleId,Action,Reason,ActionBy) VALUES(p_ScheduleId,'STATUS',p_Status,p_ModifiedBy);"
    result['CMS_SP_Schedule_ChangeStatus'] = transition
    result['CMS_SP_Schedule_AutoUpdateStatus'] = """INSERT INTO ScheduleActionLog(ScheduleId,Action,Reason,ActionBy)
 SELECT ScheduleId,'AUTO_STATUS',CONCAT(Status,' -> ',{effective}),'local-clock' FROM ShowSchedules WHERE NOT IsDeleted AND Status<>{effective};
 UPDATE ShowSchedules SET Status={effective},LastModify=NOW(),ModifiedBy='local-clock' WHERE NOT IsDeleted AND Status<>{effective};""".format(effective=EFFECTIVE)
    return result


def generate():
    base = (ROOT / '014-performance-procedures.sql').read_text(encoding='utf-8')
    replacements = bodies()
    # Preserve price validation/history and JSON protocol, replace only the policy gate.
    price = procedure(base, 'CMS_SP_Schedule_SetPrice')
    body_start = price.index('FOR UPDATE;') + len('FOR UPDATE;')
    body_end = price.rindex('COMMIT;')
    price_body = price[body_start:body_end]
    old = "IF EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND Status IN ('ENDED','CANCELED','RUNNING')) THEN ROLLBACK; SET p_ResponseCode=-2; SET p_ResponseMessage='Trạng thái không cho phép sửa giá'; LEAVE main; END IF;"
    new = GET_EFFECTIVE + reject("effectiveStatus<>'READY' OR LocalScheduleHasTransactions(p_ScheduleId)", 'Chỉ sửa giá trước mở bán và chưa có đơn hoặc giữ ghế')
    if old in price_body:
        price_body = price_body.replace(old, new)
    elif 'LocalScheduleHasTransactions' not in price_body:
        raise RuntimeError('Unexpected price body.')
    replacements['CMS_SP_Schedule_SetPrice'] = price_body
    for action in ('Lock', 'Unlock'):
        body = GUARD + GET_EFFECTIVE + reject("effectiveStatus NOT IN ('READY','OPEN_SALE','PAUSED')", 'Trạng thái không cho phép khóa hoặc mở ghế')
        body += reject('p_SeatIdsJson IS NULL OR NOT JSON_VALID(p_SeatIdsJson)', 'JSON ghế không hợp lệ', -1) + reject("JSON_TYPE(CAST(p_SeatIdsJson AS JSON))<>'ARRAY'", 'Danh sách ghế phải là mảng', -1)
        body += "DROP TEMPORARY TABLE IF EXISTS LocalP2Locks; CREATE TEMPORARY TABLE LocalP2Locks AS SELECT ID FROM JSON_TABLE(p_SeatIdsJson,'$[*]' COLUMNS(ID BIGINT PATH '$' ERROR ON ERROR)) t;\n"
        body += reject('EXISTS(SELECT 1 FROM LocalP2Locks t WHERE t.ID IS NULL OR NOT EXISTS(SELECT 1 FROM ShowSeats s WHERE s.ScheduleId=p_ScheduleId AND s.ShowSeatID=t.ID))', 'Ghế không thuộc lịch', -1)
        body += reject('EXISTS(SELECT 1 FROM LocalP2Locks GROUP BY ID HAVING COUNT(*)>1)', 'Ghế bị trùng', -1)
        if action == 'Lock':
            body += reject("EXISTS(SELECT 1 FROM ShowSeats s JOIN LocalP2Locks t ON t.ID=s.ShowSeatID WHERE s.Status NOT IN ('AVAILABLE','BLOCKED'))", 'Không được thay đổi ghế đã giữ hoặc có vé')
            body += reject("COALESCE(TRIM(p_LockReason),'')='' AND EXISTS(SELECT 1 FROM ShowSeats s JOIN LocalP2Locks t ON t.ID=s.ShowSeatID WHERE s.Status='AVAILABLE')", 'Bắt buộc lý do khóa ghế', -1)
            body += """INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Reason,Details)
 SELECT 'SHOW_SEAT',s.ShowSeatID,IF(t.ID IS NULL,'UNLOCK','LOCK'),p_LockedBy,IF(t.ID IS NULL,s.LockReason,p_LockReason),JSON_OBJECT('scheduleId',p_ScheduleId)
 FROM ShowSeats s LEFT JOIN LocalP2Locks t ON t.ID=s.ShowSeatID WHERE s.ScheduleId=p_ScheduleId AND ((s.Status='AVAILABLE' AND t.ID IS NOT NULL) OR (s.Status='BLOCKED' AND t.ID IS NULL));
 UPDATE ShowSeats s LEFT JOIN LocalP2Locks t ON t.ID=s.ShowSeatID SET s.Status='AVAILABLE',s.LockReason=NULL,s.LockedBy=NULL,s.LockedAt=NULL WHERE s.ScheduleId=p_ScheduleId AND s.Status='BLOCKED' AND t.ID IS NULL;
 UPDATE ShowSeats s JOIN LocalP2Locks t ON t.ID=s.ShowSeatID SET s.Status='BLOCKED',s.LockReason=p_LockReason,s.LockedBy=p_LockedBy,s.LockedAt=NOW() WHERE s.ScheduleId=p_ScheduleId AND s.Status='AVAILABLE';
 INSERT INTO ScheduleActionLog(ScheduleId,Action,Reason,ActionBy) VALUES(p_ScheduleId,'LOCK_SNAPSHOT',p_LockReason,p_LockedBy);
"""
        else:
            body += reject("EXISTS(SELECT 1 FROM ShowSeats s JOIN LocalP2Locks t ON t.ID=s.ShowSeatID WHERE s.Status<>'BLOCKED')", 'Chỉ mở ghế đang khóa')
            body += """INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Reason,Details) SELECT 'SHOW_SEAT',s.ShowSeatID,'UNLOCK',p_UnlockedBy,s.LockReason,JSON_OBJECT('scheduleId',p_ScheduleId) FROM ShowSeats s JOIN LocalP2Locks t ON t.ID=s.ShowSeatID WHERE s.ScheduleId=p_ScheduleId;
 UPDATE ShowSeats s JOIN LocalP2Locks t ON t.ID=s.ShowSeatID SET s.Status='AVAILABLE',s.LockReason=NULL,s.LockedBy=NULL,s.LockedAt=NULL WHERE s.ScheduleId=p_ScheduleId;
 INSERT INTO ScheduleActionLog(ScheduleId,Action,ActionBy) VALUES(p_ScheduleId,'UNLOCK_SEATS',p_UnlockedBy);"""
        replacements['CMS_SP_Schedule_'+action+'Seats'] = body + '\nDROP TEMPORARY TABLE LocalP2Locks;'
    blocks = []
    for name in list(NAMES) + list(NEW_NAMES):
        if name == 'CMS_SP_Schedule_SetPrice' and 'LocalScheduleHasTransactions' in procedure(base, name):
            blocks.append(procedure(base, name))
            continue
        if name == NEW_NAMES[0]:
            header = 'DROP PROCEDURE IF EXISTS '+name+'$$\nCREATE PROCEDURE '+name+'(IN p_ScheduleId INT,IN p_CancelReason VARCHAR(255),IN p_ModifiedBy VARCHAR(50),OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))\n'
        else:
            block = procedure(base, name)
            header = block[:block.index('main: BEGIN')]
        if name in ('CMS_SP_Schedule_GetById', 'CMS_SP_Schedule_GetSeatMap_JSON', 'SP_GetItemsForSaleBySchedule', 'SP_GetShowSeatMap_JSON'):
            block = procedure(base, name)
            if name.endswith('_GetById'):
                block = block.replace('JOIN HallSeatType t ON t.ItemID=p.ItemID', 'JOIN LocalScheduleTypeSnapshots t ON t.ItemID=p.ItemID AND t.ScheduleId=p.ScheduleId')
                block = block.replace('JOIN SeatMap m ON m.SeatID=s.SeatID JOIN HallSeatType t ON t.HallSeatTypeId=m.HallSeatTypeId', 'JOIN LocalScheduleSeatSnapshots m ON m.SeatID=s.SeatID AND m.ScheduleId=s.ScheduleId JOIN LocalScheduleTypeSnapshots t ON t.HallSeatTypeId=m.HallSeatTypeId AND t.ScheduleId=m.ScheduleId')
            elif name == 'SP_GetItemsForSaleBySchedule':
                block = block.replace('JOIN HallSeatType t ON t.ItemID=p.ItemID', 'JOIN LocalScheduleTypeSnapshots t ON t.ItemID=p.ItemID AND t.ScheduleId=p.ScheduleId').replace(' AND NOT t.IsDeleted', '')
            else:
                block = block.replace('SELECT h.BackgroundImageUrl INTO p_BackgroundImageUrl FROM ShowSchedules s JOIN Halls h ON h.HallId=s.HallId', 'SELECT h.BackgroundImageUrl INTO p_BackgroundImageUrl FROM ShowSchedules s JOIN LocalScheduleSnapshots h ON h.ScheduleId=s.ScheduleId')
                block = block.replace('FROM Halls h JOIN ShowSchedules s ON s.HallId=h.HallId', 'FROM LocalScheduleSnapshots h JOIN ShowSchedules s ON s.ScheduleId=h.ScheduleId')
            blocks.append(block)
            continue
        defaults = "SET p_ResponseCode=1;"
        if 'OUT p_ResponseMessage' in header:
            defaults += " SET p_ResponseMessage='Thành công';"
        if 'OUT p_NewScheduleId' in header:
            defaults += ' SET p_NewScheduleId=0;'
        error = " SET p_ResponseMessage='Lỗi DB local';" if 'OUT p_ResponseMessage' in header else ''
        blocks.append(header + '''main: BEGIN
 DECLARE mutexID INT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleValue INT;
 DECLARE localErrorNumber INT; DECLARE localErrorState CHAR(5);
 DECLARE endValue DATETIME; DECLARE openValue DATETIME; DECLARE closeValue DATETIME;
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3;{error} END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('{name}',localErrorNumber,localErrorState); SET p_ResponseCode=-99;{error} END;
 {defaults}
 START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 {body}
 COMMIT;
END$$'''.format(error=error, defaults=defaults, body=replacements[name], name=name))
    return ('USE ticket_local;\n-- DEC-A23; snapshot existing schedules from CURRENT source, no claim to recover past geometry.\n' + DDL + '\n' + bootstrap() + '\nDELIMITER $$\n' + FUNCTION_SQL + '\n' + '\n\n'.join(blocks) + '\nDELIMITER ;\n' + '\n'.join(views((ROOT/'013-performance-schema.sql').read_text(encoding='utf-8')).values()) + '\nINSERT INTO SchemaVersions(Version,Description) VALUES(15,\'' + DESCRIPTION + "') ON DUPLICATE KEY UPDATE Description=Description;\n")


if __name__ == '__main__':
    (ROOT / '030-schedule-operations.sql').write_text(generate(), encoding='utf-8')
