"""Local fixture order/ticket reads and nonfinancial revocation, DEC-A23."""
from pathlib import Path
from build_hall_operations_sql import procedure
from build_customer_operations_sql import PROFILE_VIEW

ROOT = Path(__file__).resolve().parent
VERSION = 17
DESCRIPTION = 'Local fixture order ticket history QR and operational revocation'
NAMES = ('SP_Show_GetListForDropdown', 'SP_ShowSchedule_GetListForDropdown', 'CMS_SP_Ticket_GetList', 'CMS_SP_Ticket_GetById', 'SP_Order_GetById', 'CMS_SP_Ticket_Revoke', 'SP_GateWeb_ValidateTicketQR')
NEW_NAMES = NAMES[2:]
CHANGED_NAMES = NAMES[:2] + ('CMS_SP_Schedule_AutoUpdateStatus', 'CMS_SP_Schedule_GetList', 'CMS_SP_User_GetOrderHistory')
TABLES = ('LocalTicketFixtures', 'LocalOrders', 'LocalTickets', 'LocalSeatHolds', 'LocalTicketActions')
VIEWS = ('LocalTicketOrderRows', 'LocalTicketSeatRows')
CHANGED_VIEWS = ('LocalCustomerOrderReadRows', 'LocalCustomerRows', 'LocalScheduleRows')
FUNCTIONS = ('LocalScheduleOperationalStatus',)
RELATION_KEY = 'UX_LocalScheduleTransaction_Relation'
DDL = '''ALTER TABLE LocalScheduleTransactions ADD UNIQUE KEY UX_LocalScheduleTransaction_Relation(TransactionKey,ScheduleId,TransactionKind);
CREATE TABLE LocalTicketFixtures(
 FixtureKey CHAR(36) CHARACTER SET ascii PRIMARY KEY,FixtureName VARCHAR(100) NOT NULL UNIQUE,
 CreatedBy VARCHAR(50) NOT NULL,CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6)) ENGINE=InnoDB;
CREATE TABLE LocalOrders(
 OrderID BIGINT AUTO_INCREMENT PRIMARY KEY,OrderCode VARCHAR(50) CHARACTER SET ascii COLLATE ascii_bin NOT NULL UNIQUE,
 OrderToken CHAR(36) CHARACTER SET ascii NOT NULL UNIQUE,CustomerID INT NOT NULL,ScheduleId INT NOT NULL,
 TransactionKey CHAR(36) CHARACTER SET ascii NOT NULL UNIQUE,TransactionKind VARCHAR(10) NOT NULL DEFAULT 'ORDER',
 FixtureKey CHAR(36) CHARACTER SET ascii NOT NULL,CustomerName VARCHAR(50) NOT NULL,CustomerEmail VARCHAR(100) NOT NULL,
 CustomerPhone VARCHAR(16) NOT NULL,ShowName VARCHAR(200) NOT NULL,HallName VARCHAR(200) NOT NULL,ScheduleTime DATETIME NOT NULL,
 CustomerType VARCHAR(20) NOT NULL DEFAULT 'B2C',PaymentMethod VARCHAR(50) NOT NULL DEFAULT 'LOCAL_FIXTURE',
 SubtotalAmount BIGINT NOT NULL,DiscountAmount BIGINT NOT NULL DEFAULT 0,FeeAmount BIGINT NOT NULL DEFAULT 0,
 CommissionAmount BIGINT NOT NULL DEFAULT 0,TotalAmount BIGINT NOT NULL,
 Status VARCHAR(20) NOT NULL,TransactionStatus VARCHAR(20) NOT NULL,TransCode_Gateway VARCHAR(100) NULL,
 Reason VARCHAR(255) NULL,CreatedBy VARCHAR(50) NOT NULL,CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
 UpdatedAt DATETIME(6) NULL,FinishedAt DATETIME(6) NULL,HoldExpiredAt DATETIME NULL,
 UNIQUE KEY UX_LocalOrderSchedule(OrderID,ScheduleId),KEY IX_LocalOrderCustomer(CustomerID,OrderID),
 FOREIGN KEY(CustomerID) REFERENCES LocalCustomers(UserId),FOREIGN KEY(ScheduleId) REFERENCES ShowSchedules(ScheduleId),
 FOREIGN KEY(FixtureKey) REFERENCES LocalTicketFixtures(FixtureKey),
 FOREIGN KEY(TransactionKey,ScheduleId,TransactionKind) REFERENCES LocalScheduleTransactions(TransactionKey,ScheduleId,TransactionKind),
 CHECK(TransactionKind='ORDER'),CHECK(CustomerType='B2C'),CHECK(PaymentMethod='LOCAL_FIXTURE'),
 CHECK(SubtotalAmount>=0 AND DiscountAmount>=0 AND FeeAmount>=0 AND CommissionAmount>=0 AND DiscountAmount<=SubtotalAmount),
 CHECK(TotalAmount=SubtotalAmount-DiscountAmount+FeeAmount),
 CHECK(Status IN ('INIT','PAID','FAILED','CANCELED')),CHECK(TransactionStatus IN ('PENDING','SUCCESS','FAILED','SUSPECT','REFUNDED'))) ENGINE=InnoDB;
CREATE TABLE LocalTickets(
 TicketID BIGINT AUTO_INCREMENT PRIMARY KEY,OrderID BIGINT NOT NULL,ScheduleId INT NOT NULL,SeatID INT NOT NULL,
 TicketCode VARCHAR(50) CHARACTER SET ascii COLLATE ascii_bin NOT NULL UNIQUE,
 QRCodeHash VARCHAR(50) CHARACTER SET ascii COLLATE ascii_bin NOT NULL UNIQUE,UnitPrice BIGINT NOT NULL,
 Status VARCHAR(20) NOT NULL DEFAULT 'VALID',CheckInStatus TINYINT NOT NULL DEFAULT 0,
 CheckInTime DATETIME(6) NULL,CheckInBy VARCHAR(50) NULL,CreatedBy VARCHAR(50) NOT NULL,CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
 RevokeReason VARCHAR(255) NULL,RevokedBy VARCHAR(50) NULL,RevokedAt DATETIME(6) NULL,
 UNIQUE KEY UX_LocalTicketSeat(ScheduleId,SeatID),FOREIGN KEY(OrderID,ScheduleId) REFERENCES LocalOrders(OrderID,ScheduleId),
 FOREIGN KEY(ScheduleId,SeatID) REFERENCES LocalScheduleSeatSnapshots(ScheduleId,SeatID),
 FOREIGN KEY(ScheduleId,SeatID) REFERENCES ShowSeats(ScheduleId,SeatID),
 CHECK(UnitPrice>=0),CHECK(Status IN ('VALID','REVOKED')),CHECK(CheckInStatus IN (0,1)),
 CHECK((CheckInStatus=0 AND CheckInTime IS NULL) OR (CheckInStatus=1 AND CheckInTime IS NOT NULL)),
 CHECK(Status<>'REVOKED' OR (CheckInStatus=0 AND RevokedAt IS NOT NULL AND RevokedBy IS NOT NULL AND RevokeReason IS NOT NULL))) ENGINE=InnoDB;
CREATE TABLE LocalSeatHolds(
 HoldId CHAR(36) CHARACTER SET ascii PRIMARY KEY,FixtureKey CHAR(36) CHARACTER SET ascii NOT NULL,
 CustomerID INT NOT NULL,ScheduleId INT NOT NULL,SeatID INT NOT NULL,TransactionKey CHAR(36) CHARACTER SET ascii NOT NULL,
 TransactionKind VARCHAR(10) NOT NULL DEFAULT 'HOLD',Status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',ExpiresAt DATETIME NOT NULL,
 CreatedBy VARCHAR(50) NOT NULL,CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
 UNIQUE KEY UX_LocalHoldSeat(ScheduleId,SeatID),UNIQUE KEY UX_LocalHoldTransaction(TransactionKey),
 FOREIGN KEY(FixtureKey) REFERENCES LocalTicketFixtures(FixtureKey),FOREIGN KEY(CustomerID) REFERENCES LocalCustomers(UserId),
 FOREIGN KEY(ScheduleId,SeatID) REFERENCES ShowSeats(ScheduleId,SeatID),
 FOREIGN KEY(TransactionKey,ScheduleId,TransactionKind) REFERENCES LocalScheduleTransactions(TransactionKey,ScheduleId,TransactionKind),
 CHECK(TransactionKind='HOLD'),CHECK(Status IN ('ACTIVE','RELEASED','EXPIRED'))) ENGINE=InnoDB;
CREATE TABLE LocalTicketActions(
 ActionId BIGINT AUTO_INCREMENT PRIMARY KEY,TicketID BIGINT NOT NULL,ActionType VARCHAR(30) NOT NULL,
 Actor VARCHAR(50) NOT NULL,Reason VARCHAR(255) NULL,CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
 FOREIGN KEY(TicketID) REFERENCES LocalTickets(TicketID),KEY IX_LocalTicketAction(TicketID,ActionId)) ENGINE=InnoDB;'''

ORDER_VIEW = '''CREATE VIEW LocalTicketOrderRows AS SELECT o.OrderID,o.OrderCode,o.OrderCode AS PaymentCode,o.OrderToken,
 o.CustomerID,o.ScheduleId,s.ShowID,o.CreatedAt,o.UpdatedAt,o.FinishedAt,o.TransCode_Gateway,
 CAST(NULL AS CHAR(50)) AS PartnerCode,CAST(NULL AS CHAR(200)) AS PartnerName,CAST(NULL AS CHAR(50)) AS AffiliateCode,
 o.ShowName,o.ShowName AS ShowTitle,o.ScheduleTime AS StartTime,o.ScheduleTime,o.HallName,
 o.CustomerType,o.CustomerName,o.CustomerEmail,o.CustomerPhone,o.CustomerName AS BuyerName,o.CustomerEmail AS BuyerEmail,
 o.SubtotalAmount,o.DiscountAmount,o.FeeAmount,o.CommissionAmount,o.TotalAmount,o.TotalAmount AS GatewayAmount,
 o.PaymentMethod,o.PaymentMethod AS GatewayPaymentMethod,CONCAT('Dữ liệu mẫu local: ',f.FixtureName) AS GatewayDescription,
 o.Status AS OrderStatus,o.TransactionStatus,o.Reason,o.UpdatedAt AS TransactionUpdatedAt,o.FixtureKey,f.FixtureName,
 (SELECT COUNT(*) FROM LocalTickets t WHERE t.OrderID=o.OrderID) AS SeatCount,
 (SELECT COUNT(*) FROM LocalTickets t WHERE t.OrderID=o.OrderID) AS TotalSeat,
 (SELECT GROUP_CONCAT(ss.SeatName ORDER BY ss.RowName,ss.SeatNumber SEPARATOR ', ') FROM LocalTickets t JOIN LocalScheduleSeatSnapshots ss ON ss.ScheduleId=t.ScheduleId AND ss.SeatID=t.SeatID WHERE t.OrderID=o.OrderID) AS SeatNames
 FROM LocalOrders o JOIN ShowSchedules s ON s.ScheduleId=o.ScheduleId JOIN LocalTicketFixtures f ON f.FixtureKey=o.FixtureKey;'''
SEAT_VIEW = '''CREATE VIEW LocalTicketSeatRows AS SELECT
 ROW_NUMBER() OVER(PARTITION BY t.OrderID ORDER BY ss.RowName,ss.SeatNumber,t.TicketID) AS STT,
 t.TicketID,t.OrderID,t.ScheduleId,t.SeatID,t.TicketCode,t.QRCodeHash,ty.SeatTypeName AS SeatType,
 ss.SeatName AS SeatPosition,t.UnitPrice,t.Status AS TicketStatus,t.CheckInStatus,
 CASE WHEN t.Status='REVOKED' THEN 'Đã vô hiệu' WHEN t.CheckInStatus=1 THEN 'Đã check-in' ELSE 'Chưa check-in' END AS CheckInStatusLabel,
 t.CheckInTime,t.CheckInBy,
 (SELECT a.ActionType FROM LocalTicketActions a WHERE a.TicketID=t.TicketID ORDER BY a.ActionId DESC LIMIT 1) AS LastAction,
 (SELECT a.CreatedAt FROM LocalTicketActions a WHERE a.TicketID=t.TicketID ORDER BY a.ActionId DESC LIMIT 1) AS LastActionAt,
 (SELECT a.Actor FROM LocalTicketActions a WHERE a.TicketID=t.TicketID ORDER BY a.ActionId DESC LIMIT 1) AS LastActionBy,
 t.RevokeReason,t.RevokedBy,t.RevokedAt,
 (t.Status='VALID' AND t.CheckInStatus=0 AND o.Status='PAID' AND o.TransactionStatus='SUCCESS') AS CanRevoke
 FROM LocalTickets t JOIN LocalOrders o ON o.OrderID=t.OrderID
 JOIN LocalScheduleSeatSnapshots ss ON ss.ScheduleId=t.ScheduleId AND ss.SeatID=t.SeatID
 JOIN LocalScheduleTypeSnapshots ty ON ty.ScheduleId=ss.ScheduleId AND ty.HallSeatTypeId=ss.HallSeatTypeId;'''
CUSTOMER_VIEW = '''CREATE OR REPLACE VIEW LocalCustomerOrderReadRows AS SELECT CustomerID AS UserId,OrderID,OrderCode,
 CreatedAt AS OrderTime,SubtotalAmount,DiscountAmount,TotalAmount,OrderStatus AS Status,PaymentCode,PaymentMethod,
 ScheduleId,ScheduleTime,ShowName,SeatCount AS TicketCount,TransactionStatus FROM LocalTicketOrderRows;'''
SOLD = "(SELECT COUNT(*) FROM LocalTickets t JOIN LocalOrders o ON o.OrderID=t.OrderID WHERE t.ScheduleId=s.ScheduleId AND t.Status='VALID' AND o.Status='PAID' AND o.TransactionStatus='SUCCESS')"
FUNCTION_SQL = '''DROP FUNCTION IF EXISTS LocalScheduleOperationalStatus$$
CREATE FUNCTION LocalScheduleOperationalStatus(scheduleKey INT,currentStatus VARCHAR(20),saleOpen DATETIME,saleClose DATETIME,performanceStart DATETIME,performanceEnd DATETIME)
RETURNS VARCHAR(20) NOT DETERMINISTIC READS SQL DATA
BEGIN
 DECLARE actualStatus VARCHAR(20);
 SET actualStatus=LocalScheduleEffectiveStatus(currentStatus,saleOpen,saleClose,performanceStart,performanceEnd);
 IF actualStatus IN ('OPEN_SALE','SOLD_OUT') THEN
  IF NOT EXISTS(SELECT 1 FROM ShowSeats WHERE ScheduleId=scheduleKey AND Status='AVAILABLE') AND EXISTS(SELECT 1 FROM LocalTickets t JOIN LocalOrders o ON o.OrderID=t.OrderID WHERE t.ScheduleId=scheduleKey AND o.Status='PAID' AND o.TransactionStatus='SUCCESS') THEN RETURN 'SOLD_OUT'; END IF;
  RETURN 'OPEN_SALE';
 END IF;
 RETURN actualStatus;
END$$'''


def schedule_view():
    source = (ROOT / '013-performance-schema.sql').read_text(encoding='utf-8')
    start = source.index('CREATE OR REPLACE VIEW LocalScheduleRows')
    end = source.index(';', start) + 1
    # Semicolons occur inside the existing GROUP_CONCAT separator literal.
    end = source.index('LEFT JOIN Provinces pr ON pr.ProvinceID=v.ProvinceId;', start) + len('LEFT JOIN Provinces pr ON pr.ProvinceID=v.ProvinceId;')
    view = source[start:end].replace('LocalScheduleEffectiveStatus(s.Status,', 'LocalScheduleOperationalStatus(s.ScheduleId,s.Status,')
    old_sold = "(SELECT COUNT(*) FROM ShowSeats t WHERE t.ScheduleId=s.ScheduleId AND t.Status IN ('SOLD','PAID','CHECKED_IN'))"
    if view.count(old_sold) != 2:
        raise RuntimeError('Schedule sold preimage changed.')
    view = view.replace(old_sold, SOLD)
    old_fill = "COALESCE((SELECT 100.0*SUM(t.Status IN ('SOLD','PAID','CHECKED_IN'))/NULLIF(SUM(t.Status<>'BLOCKED'),0) FROM ShowSeats t WHERE t.ScheduleId=s.ScheduleId),0)"
    if old_fill not in view:
        raise RuntimeError('Schedule fill preimage changed.')
    view = view.replace(old_fill, "COALESCE(100.0*" + SOLD + "/NULLIF((SELECT COUNT(*) FROM LocalScheduleSeatSnapshots ss WHERE ss.ScheduleId=s.ScheduleId)-(SELECT COUNT(*) FROM ShowSeats t WHERE t.ScheduleId=s.ScheduleId AND t.Status='BLOCKED'),0),0)")
    view = view.replace('(SELECT COUNT(*) FROM ShowSeats t WHERE t.ScheduleId=s.ScheduleId) AS TotalSeats', '(SELECT COUNT(*) FROM LocalScheduleSeatSnapshots t WHERE t.ScheduleId=s.ScheduleId) AS TotalSeats')
    view = view.replace("(SELECT COUNT(*) FROM ShowSeats t WHERE t.ScheduleId=s.ScheduleId AND t.Status IN ('HELD','PAYING'))", "(SELECT COUNT(*) FROM LocalSeatHolds h WHERE h.ScheduleId=s.ScheduleId AND h.Status='ACTIVE' AND h.ExpiresAt>NOW())")
    return view


def routine(name, params, body):
    return 'DROP PROCEDURE IF EXISTS ' + name + '$$\nCREATE PROCEDURE ' + name + '(' + params + ')\nmain: BEGIN\n' + body + '\nEND$$'


def generate():
    blocks = []
    large_result = 'OUT p_ResponseCode BIGINT,OUT p_ResponseMessage VARCHAR(500)'
    result = 'OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255)'
    success = "SET p_ResponseCode=1,p_ResponseMessage='Thành công';"
    blocks.append(routine(NAMES[0], 'IN p_Keyword VARCHAR(100),' + large_result,
        "SELECT ShowID,ShowCode,ShowName,Status,PosterUrl,AvatarUrl,Description AS ShortDescription FROM Shows WHERE NOT IsDeleted AND (COALESCE(p_Keyword,'')='' OR INSTR(LOWER(CONCAT_WS(' ',ShowCode,ShowName)),LOWER(p_Keyword))>0) ORDER BY ShowName,ShowID;\n" + success))
    blocks.append(routine(NAMES[1], 'IN p_ShowID INT,IN p_FromDate DATETIME,IN p_ToDate DATETIME,' + large_result,
        "SET p_ResponseCode=-2,p_ResponseMessage='Khoảng ngày không hợp lệ'; IF p_FromDate>p_ToDate THEN LEAVE main; END IF;\nSELECT ScheduleId,ShowID,ShowName,StartTime,EndTime,Status FROM LocalScheduleRows WHERE NOT IsDeleted AND (p_ShowID IS NULL OR p_ShowID<=0 OR ShowID=p_ShowID) AND (p_FromDate IS NULL OR StartTime>=p_FromDate) AND (p_ToDate IS NULL OR StartTime<=p_ToDate) ORDER BY StartTime DESC,ScheduleId DESC;\n" + success))
    filters = "(COALESCE(p_Keyword,'')='' OR INSTR(LOWER(CONCAT_WS(' ',PaymentCode,ShowName,CustomerName,CustomerEmail,CustomerPhone,SeatNames)),LOWER(TRIM(p_Keyword)))>0) AND (p_ShowID IS NULL OR p_ShowID<=0 OR ShowID=p_ShowID) AND (p_ScheduleId IS NULL OR p_ScheduleId<=0 OR ScheduleId=p_ScheduleId) AND (COALESCE(p_CustomerType,'') IN ('','ALL') OR CustomerType=p_CustomerType) AND (COALESCE(p_OrderStatus,'') IN ('','ALL') OR OrderStatus=p_OrderStatus) AND (COALESCE(p_TransactionStatus,'') IN ('','ALL') OR TransactionStatus=p_TransactionStatus) AND (p_FromDate IS NULL OR CreatedAt>=p_FromDate) AND (p_ToDate IS NULL OR CreatedAt<=p_ToDate)"
    blocks.append(routine(NAMES[2], 'IN p_Keyword VARCHAR(200),IN p_ShowID INT,IN p_ScheduleId INT,IN p_OrderStatus VARCHAR(50),IN p_TransactionStatus VARCHAR(50),IN p_CustomerType VARCHAR(20),IN p_FromDate DATETIME,IN p_ToDate DATETIME,IN p_PageIndex INT,IN p_PageSize INT,OUT p_TotalRecords INT,' + result,
        "DECLARE pageOffset BIGINT DEFAULT 0; SET p_TotalRecords=0,p_ResponseCode=-2,p_ResponseMessage='Bộ lọc không hợp lệ';\nIF p_PageIndex IS NULL OR p_PageIndex<1 OR p_PageSize IS NULL OR p_PageSize<1 OR p_PageSize>500 OR p_FromDate>p_ToDate OR COALESCE(p_CustomerType,'') NOT IN ('','ALL','B2C','B2B') OR COALESCE(p_OrderStatus,'') NOT IN ('','ALL','INIT','PAID','FAILED','CANCELED') OR COALESCE(p_TransactionStatus,'') NOT IN ('','ALL','PENDING','SUCCESS','FAILED','SUSPECT','REFUNDED') THEN LEAVE main; END IF;\nSET pageOffset=(p_PageIndex-1)*p_PageSize;\nSELECT COUNT(*) INTO p_TotalRecords FROM LocalTicketOrderRows WHERE " + filters + ';\nSELECT o.*,p_TotalRecords AS TotalRecords,FALSE AS CanCancel,TRUE AS CanViewDetail FROM LocalTicketOrderRows o WHERE ' + filters + ' ORDER BY CreatedAt DESC,OrderID DESC LIMIT p_PageSize OFFSET pageOffset;\n' + success))
    blocks.append(routine(NAMES[3], 'IN p_OrderID BIGINT,' + result,
        "SET p_ResponseCode=-1,p_ResponseMessage='Đơn hàng không tồn tại'; IF NOT EXISTS(SELECT 1 FROM LocalOrders WHERE OrderID=p_OrderID) THEN LEAVE main; END IF;\nSELECT o.*,DATE_FORMAT(ScheduleTime,'%d/%m/%Y %H:%i') AS ShowSchedule FROM LocalTicketOrderRows o WHERE OrderID=p_OrderID;\nSELECT * FROM LocalTicketSeatRows WHERE OrderID=p_OrderID ORDER BY STT;\n" + success))
    blocks.append(routine(NAMES[4], 'IN p_OrderID BIGINT,IN p_PaymentCode VARCHAR(50),' + large_result,
        "DECLARE orderKey BIGINT DEFAULT NULL; SET p_ResponseCode=-1,p_ResponseMessage='Đơn hàng không tồn tại';\nIF p_OrderID IS NULL AND NULLIF(p_PaymentCode,'') IS NULL THEN LEAVE main; END IF;\nSELECT OrderID INTO orderKey FROM LocalOrders WHERE (p_OrderID IS NULL OR OrderID=p_OrderID) AND (NULLIF(p_PaymentCode,'') IS NULL OR OrderCode=p_PaymentCode) LIMIT 1; IF orderKey IS NULL THEN LEAVE main; END IF;\nSELECT o.OrderID,o.PaymentCode,o.OrderToken,o.CustomerID,o.CustomerName,o.CustomerPhone,o.CustomerEmail,o.ScheduleId,o.ShowID,o.ShowName,o.HallName,o.ScheduleTime,s.EndTime AS ScheduleEndTime,s.CheckInTime AS CheckInOpenTime,o.CreatedAt AS OrderTime,o.PaymentMethod,NULL AS PartnerId,o.PartnerName,o.SubtotalAmount,o.DiscountAmount,o.TotalAmount,o.OrderStatus AS Status,ord.HoldExpiredAt,o.Reason,NULL AS PartnerNote,o.UpdatedAt,o.AffiliateCode,\nCOALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('TicketID',t.TicketID,'TicketCode',t.TicketCode,'QRCodeHash',t.QRCodeHash,'SeatName',t.SeatPosition,'SeatTypeName',t.SeatType,'UnitPrice',t.UnitPrice,'Status',t.TicketStatus,'CheckInStatus',t.CheckInStatus)) FROM LocalTicketSeatRows t WHERE t.OrderID=o.OrderID),JSON_ARRAY()) AS TicketsJSON\nFROM LocalTicketOrderRows o JOIN LocalOrders ord ON ord.OrderID=o.OrderID JOIN ShowSchedules s ON s.ScheduleId=o.ScheduleId WHERE o.OrderID=orderKey;\n" + success))
    blocks.append(routine(NAMES[5], 'IN p_TicketID BIGINT,IN p_Reason VARCHAR(255),IN p_ActionType VARCHAR(50),IN p_CreatedBy VARCHAR(50),IN p_Source VARCHAR(50),' + result,
        "DECLARE mutexID INT; DECLARE ticketKey BIGINT DEFAULT NULL;\nDECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99,p_ResponseMessage='Không thể vô hiệu vé local'; END;\nSET p_ResponseCode=-2,p_ResponseMessage='Yêu cầu không hợp lệ';\nIF NULLIF(TRIM(p_Reason),'') IS NULL OR NULLIF(TRIM(p_CreatedBy),'') IS NULL OR COALESCE(p_ActionType,'')<>'REVOKE' OR COALESCE(p_Source,'')<>'CMS' THEN LEAVE main; END IF;\nSTART TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;\nSELECT TicketID INTO ticketKey FROM LocalTickets WHERE TicketID=p_TicketID FOR UPDATE; IF ticketKey IS NULL THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Vé không tồn tại'; LEAVE main; END IF;\nIF NOT EXISTS(SELECT 1 FROM LocalTicketSeatRows WHERE TicketID=p_TicketID AND CanRevoke) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Chỉ vô hiệu vé chưa check-in, còn hiệu lực trong đơn đã xác nhận'; LEAVE main; END IF;\nUPDATE LocalTickets SET Status='REVOKED',RevokeReason=TRIM(p_Reason),RevokedBy=p_CreatedBy,RevokedAt=NOW(6) WHERE TicketID=p_TicketID;\nINSERT INTO LocalTicketActions(TicketID,ActionType,Actor,Reason) VALUES(p_TicketID,'REVOKE',p_CreatedBy,TRIM(p_Reason));\nINSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Reason,Details) VALUES('TICKET',p_TicketID,'REVOKE',p_CreatedBy,TRIM(p_Reason),JSON_OBJECT('source',p_Source,'financial_change',FALSE,'seat_released',FALSE));\nCOMMIT;\n" + success))
    blocks.append(routine(NAMES[6], 'IN p_QRCodeHash VARCHAR(50),IN p_ScheduleId INT,' + result,
        "DECLARE ticketKey BIGINT DEFAULT NULL; DECLARE scheduleKey INT; DECLARE ticketState VARCHAR(20); DECLARE checked TINYINT;\nSET p_ResponseCode=-1,p_ResponseMessage='Mã QR không tồn tại';\nSELECT TicketID,ScheduleId,Status,CheckInStatus INTO ticketKey,scheduleKey,ticketState,checked FROM LocalTickets WHERE BINARY QRCodeHash=BINARY p_QRCodeHash;\nIF ticketKey IS NULL THEN LEAVE main; END IF;\nIF scheduleKey<>p_ScheduleId THEN SET p_ResponseCode=-3,p_ResponseMessage='Mã QR không thuộc suất diễn'; LEAVE main; END IF;\nIF ticketState='REVOKED' THEN SET p_ResponseCode=-4,p_ResponseMessage='Vé đã vô hiệu'; LEAVE main; END IF;\nIF checked=1 THEN SET p_ResponseCode=-2,p_ResponseMessage='Vé đã check-in'; LEAVE main; END IF;\nIF NOT EXISTS(SELECT 1 FROM LocalTickets t JOIN LocalOrders o ON o.OrderID=t.OrderID WHERE t.TicketID=ticketKey AND o.Status='PAID' AND o.TransactionStatus='SUCCESS') THEN SET p_ResponseCode=-5,p_ResponseMessage='Đơn chưa được xác nhận'; LEAVE main; END IF;\nIF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=scheduleKey AND NOT IsDeleted AND Status<>'CANCELED' AND EndTime>NOW() AND CheckInTime IS NOT NULL AND CheckInEndTime IS NOT NULL AND NOW()>=CheckInTime AND NOW()<=CheckInEndTime) THEN SET p_ResponseCode=-6,p_ResponseMessage='Ngoài khung giờ hoặc lịch không hợp lệ'; LEAVE main; END IF;\nSELECT t.TicketID,t.TicketCode,o.PaymentCode AS OrderCode,o.CustomerName,t.SeatPosition AS SeatName,t.SeatType AS SeatTypeName FROM LocalTicketSeatRows t JOIN LocalTicketOrderRows o ON o.OrderID=t.OrderID WHERE t.TicketID=ticketKey;\nSELECT t.TicketID,t.TicketCode,t.OrderID,t.CheckInStatus,t.ScheduleId AS TicketScheduleId,o.OrderStatus,o.PaymentCode AS OrderCode,o.ShowName,o.ScheduleTime,o.CustomerName,o.CustomerPhone,o.CustomerEmail,t.SeatPosition AS SeatName,t.SeatType AS SeatTypeName FROM LocalTicketSeatRows t JOIN LocalTicketOrderRows o ON o.OrderID=t.OrderID WHERE t.TicketID=ticketKey;\n" + success))
    clock = procedure((ROOT / '030-schedule-operations.sql').read_text(encoding='utf-8'), 'CMS_SP_Schedule_AutoUpdateStatus')
    clock = clock.replace('LocalScheduleEffectiveStatus(Status,', 'LocalScheduleOperationalStatus(ScheduleId,Status,')
    schedule_list = procedure((ROOT / '014-performance-procedures.sql').read_text(encoding='utf-8'), 'CMS_SP_Schedule_GetList')
    predicate = schedule_list.split('SELECT COUNT(*) INTO p_TotalRecords FROM LocalScheduleRows WHERE ', 1)[1].split('; IF', 1)[0]
    summary = 'SELECT COALESCE(SUM(SoldSeats),0) AS TotalSoldSeats,COALESCE(SUM(TotalSeats-BlockedSeats),0) AS TotalSaleableSeats,COALESCE(100.0*SUM(SoldSeats)/NULLIF(SUM(TotalSeats-BlockedSeats),0),0) AS FillRate FROM LocalScheduleRows WHERE ' + predicate + ';'
    schedule_list = schedule_list.replace('LIMIT pageSize OFFSET skipRows; END IF;', 'LIMIT pageSize OFFSET skipRows; ' + summary + ' END IF;')
    history = procedure((ROOT / '031-customer-operations.sql').read_text(encoding='utf-8'), 'CMS_SP_User_GetOrderHistory')
    history = history.replace('OR Status=p_Status)', "OR Status=p_Status OR (p_Status='REFUNDED' AND TransactionStatus='REFUNDED'))")
    profile = PROFILE_VIEW.replace('CREATE VIEW ', 'CREATE OR REPLACE VIEW ', 1).replace("o.Status IN ('PAID','COMPLETED')", "o.Status IN ('PAID','COMPLETED') AND o.TransactionStatus='SUCCESS'").replace("o.Status='REFUNDED'", "o.TransactionStatus='REFUNDED'")
    return 'USE ticket_local;\n-- DEC-A23; fixture provenance, no financial side effects.\n' + DDL + '\n' + ORDER_VIEW + '\n' + SEAT_VIEW + '\n' + CUSTOMER_VIEW + '\n' + profile + '\nDELIMITER $$\n' + FUNCTION_SQL + '\n' + '\n\n'.join(blocks + [clock, schedule_list, history]) + '\nDELIMITER ;\n' + schedule_view() + '\nINSERT INTO SchemaVersions(Version,Description) VALUES(' + str(VERSION) + ",'" + DESCRIPTION + "');\n"


if __name__ == '__main__':
    (ROOT / '033-ticket-operations.sql').write_text(generate(), encoding='utf-8')
