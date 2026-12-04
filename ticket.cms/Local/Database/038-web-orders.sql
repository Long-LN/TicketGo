USE ticket_local;
-- WEB-DEC-07/08/09, approved 09/11. New local/manual provider, never bank payment.
CREATE TABLE LocalWebOrders(
 OrderId CHAR(36) CHARACTER SET ascii PRIMARY KEY,HoldId CHAR(36) CHARACTER SET ascii NOT NULL UNIQUE,
 UserId INT NOT NULL,SessionId CHAR(36) CHARACTER SET ascii NOT NULL,ScheduleId INT NOT NULL,
 Status VARCHAR(24) NOT NULL,Source VARCHAR(20) NOT NULL DEFAULT 'LOCAL_MANUAL',Revision BIGINT NOT NULL DEFAULT 1,
 CustomerName VARCHAR(50) NOT NULL,Email VARCHAR(100) NOT NULL,Phone VARCHAR(16) NOT NULL,
 TotalAmount BIGINT NOT NULL,CreatedAtUtc DATETIME(6) NOT NULL,ExpiresAtUtc DATETIME(6) NOT NULL,ConfirmedAtUtc DATETIME(6) NULL,
 ConfirmedBy VARCHAR(50) NULL,ReferenceCode VARCHAR(100) NULL,Reason VARCHAR(255) NULL,
 FOREIGN KEY(HoldId) REFERENCES LocalWebHolds(HoldId),FOREIGN KEY(UserId) REFERENCES LocalCustomers(UserId),
 FOREIGN KEY(SessionId) REFERENCES LocalCustomerSessions(SessionId),FOREIGN KEY(ScheduleId) REFERENCES LocalScheduleSnapshots(ScheduleId),
 CHECK(Status IN ('PENDING_LOCAL','CONFIRMED_LOCAL','CANCELED','EXPIRED')),CHECK(Source='LOCAL_MANUAL'),CHECK(TotalAmount>=0),
 KEY IX_WebOrderOwner(UserId,CreatedAtUtc),KEY IX_WebOrderState(Status,ExpiresAtUtc)) ENGINE=InnoDB;
CREATE TABLE LocalWebOrderSeats(
 OrderId CHAR(36) CHARACTER SET ascii NOT NULL,SeatId INT NOT NULL,ScheduleId INT NOT NULL,SeatName VARCHAR(20) NOT NULL,
 ItemId INT NOT NULL,Price BIGINT NOT NULL,PRIMARY KEY(OrderId,SeatId),
 FOREIGN KEY(OrderId) REFERENCES LocalWebOrders(OrderId),FOREIGN KEY(ScheduleId,SeatId) REFERENCES LocalScheduleSeatSnapshots(ScheduleId,SeatId),CHECK(Price>=0)) ENGINE=InnoDB;
CREATE TABLE LocalWebTickets(
 TicketId CHAR(36) CHARACTER SET ascii PRIMARY KEY,OrderId CHAR(36) CHARACTER SET ascii NOT NULL,SeatId INT NOT NULL,
 TicketCode VARCHAR(40) CHARACTER SET ascii NOT NULL UNIQUE,QRCode VARCHAR(50) CHARACTER SET ascii COLLATE ascii_bin NOT NULL UNIQUE,
 Status VARCHAR(12) NOT NULL DEFAULT 'ACTIVE',IssuedAtUtc DATETIME(6) NOT NULL,CheckInAtUtc DATETIME(6) NULL,CheckInBy INT NULL,
 UNIQUE KEY UX_WebTicketSeat(OrderId,SeatId),FOREIGN KEY(OrderId,SeatId) REFERENCES LocalWebOrderSeats(OrderId,SeatId),
 CHECK(Status IN ('ACTIVE','REVOKED'))) ENGINE=InnoDB;
CREATE TABLE LocalWebOrderRequests(
 ActorScope VARCHAR(64) CHARACTER SET ascii NOT NULL,RequestId CHAR(36) CHARACTER SET ascii NOT NULL,
 PayloadHash CHAR(64) CHARACTER SET ascii NOT NULL,OrderId CHAR(36) CHARACTER SET ascii NOT NULL,CreatedAtUtc DATETIME(6) NOT NULL,
 PRIMARY KEY(ActorScope,RequestId),FOREIGN KEY(OrderId) REFERENCES LocalWebOrders(OrderId)) ENGINE=InnoDB;
CREATE TABLE LocalWebOrderActions(
 ActionId BIGINT AUTO_INCREMENT PRIMARY KEY,OrderId CHAR(36) CHARACTER SET ascii NOT NULL,Action VARCHAR(30) NOT NULL,
 Actor VARCHAR(64) NOT NULL,Reason VARCHAR(255) NULL,ReferenceCode VARCHAR(100) NULL,CreatedAtUtc DATETIME(6) NOT NULL,
 FOREIGN KEY(OrderId) REFERENCES LocalWebOrders(OrderId)) ENGINE=InnoDB;
DELIMITER $$
CREATE FUNCTION LocalWeb_UtcNow() RETURNS DATETIME(6) NOT DETERMINISTIC NO SQL
BEGIN
 -- NOW/UTC_TIMESTAMP freeze at CALL start; SYSDATE advances across lock waits.
 RETURN TIMESTAMPADD(SECOND,TIMESTAMPDIFF(SECOND,NOW(),UTC_TIMESTAMP()),SYSDATE(6));
END$$
CREATE FUNCTION LocalWeb_OrderJson(orderKey CHAR(36),withQR BOOLEAN) RETURNS JSON READS SQL DATA
BEGIN
 RETURN (SELECT JSON_OBJECT('OrderId',o.OrderId,'HoldId',o.HoldId,'ScheduleId',o.ScheduleId,'Status',o.Status,'Source',o.Source,
  'Revision',o.Revision,'CustomerName',o.CustomerName,'TotalAmount',o.TotalAmount,
  'ShowName',s.ShowName,'HallName',s.HallName,'ScheduleTime',DATE_FORMAT(s.StartTime,'%Y-%m-%dT%H:%i:%s+07:00'),
  'CreatedAtUtc',DATE_FORMAT(o.CreatedAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ'),'ExpiresAtUtc',DATE_FORMAT(o.ExpiresAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ'),
  'ConfirmedAtUtc',DATE_FORMAT(o.ConfirmedAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ'),'ReferenceCode',o.ReferenceCode,
  'ServerUtc',DATE_FORMAT(LocalWeb_UtcNow(),'%Y-%m-%dT%H:%i:%s.%fZ'),
  'Seats',COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('SeatId',os.SeatId,'SeatName',os.SeatName,'Price',os.Price,
    'TicketId',t.TicketId,'TicketCode',t.TicketCode,'QRCode',IF(withQR,t.QRCode,NULL),'TicketStatus',t.Status,
    'CheckInAtUtc',DATE_FORMAT(t.CheckInAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ')))
    FROM LocalWebOrderSeats os LEFT JOIN LocalWebTickets t ON t.OrderId=os.OrderId AND t.SeatId=os.SeatId WHERE os.OrderId=o.OrderId),JSON_ARRAY()))
  FROM LocalWebOrders o JOIN LocalScheduleRows s ON s.ScheduleId=o.ScheduleId WHERE o.OrderId=orderKey);
END$$
CREATE PROCEDURE LocalWeb_Order_Execute(IN p_Operation VARCHAR(10),IN p_UserId INT,IN p_SessionId CHAR(36),IN p_TargetId CHAR(36),
 IN p_RequestId CHAR(36),IN p_Revision BIGINT,IN p_ActorId INT,IN p_Actor VARCHAR(50),IN p_Amount BIGINT,IN p_Reference VARCHAR(100),IN p_Reason VARCHAR(255),
 OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE holdKey CHAR(36); DECLARE orderKey CHAR(36); DECLARE scheduleKey INT; DECLARE customerKey INT; DECLARE sessionKey CHAR(36);
 DECLARE holdRevision BIGINT; DECLARE orderRevision BIGINT; DECLARE deadline DATETIME(6); DECLARE holdStatus VARCHAR(10); DECLARE orderStatus VARCHAR(24);
 DECLARE mutexKey INT; DECLARE amountValue BIGINT; DECLARE seatCount INT; DECLARE scopeKey VARCHAR(64); DECLARE requestHash CHAR(64); DECLARE oldHash CHAR(64); DECLARE oldOrder CHAR(36);
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 SET p_HttpStatus=400,p_ResponseCode=-600,p_ResponseMessage='Invalid order request';
 IF p_Operation NOT IN ('CREATE','CANCEL','CONFIRM') OR p_RequestId IS NULL OR NOT IS_UUID(p_RequestId)
  OR p_TargetId IS NULL OR NOT IS_UUID(p_TargetId) OR p_Revision IS NULL OR p_Revision<0 THEN LEAVE main; END IF;
 IF p_Operation='CONFIRM' AND (p_ActorId IS NULL OR p_ActorId<=0 OR NULLIF(TRIM(p_Actor),'') IS NULL OR NULLIF(TRIM(p_Reference),'') IS NULL OR NULLIF(TRIM(p_Reason),'') IS NULL OR p_Amount IS NULL OR p_Amount<0) THEN LEAVE main; END IF;
 CALL LocalWeb_Booking_ExpireHolds(100);
 START TRANSACTION;
 IF p_Operation='CONFIRM' THEN SELECT ID INTO mutexKey FROM cms_admin_local.LocalAdminMutex WHERE ID=1 FOR UPDATE; END IF;
 SELECT ID INTO mutexKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF p_Operation='CREATE' THEN
  SELECT HoldId,UserId,SessionId,ScheduleId INTO holdKey,customerKey,sessionKey,scheduleKey FROM LocalWebHolds WHERE HoldId=p_TargetId;
 ELSE
  SELECT OrderId,HoldId,UserId,SessionId,ScheduleId INTO orderKey,holdKey,customerKey,sessionKey,scheduleKey FROM LocalWebOrders WHERE OrderId=p_TargetId;
 END IF;
 -- Owner authentication precedes existence disclosure, and is repeated in the transaction.
 IF p_Operation<>'CONFIRM' THEN
  SELECT UserId INTO mutexKey FROM LocalCustomers WHERE UserId=p_UserId FOR UPDATE;
  IF NOT EXISTS(SELECT 1 FROM LocalCustomerSessions cs JOIN LocalCustomers c ON c.UserId=cs.UserId WHERE cs.SessionId=p_SessionId AND cs.UserId=p_UserId
    AND cs.RevokedAt IS NULL AND cs.ExpiresAt>LocalWeb_UtcNow() AND c.UserStatus=1 AND NOT c.IsDeleted) THEN
   ROLLBACK; SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Invalid local session'; LEAVE main;
  END IF;
  IF customerKey IS NULL OR customerKey<>p_UserId OR (p_Operation='CREATE' AND sessionKey<>p_SessionId) THEN
   ROLLBACK; SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Order or hold not found'; LEAVE main;
  END IF;
  SELECT SessionId INTO scopeKey FROM LocalCustomerSessions WHERE SessionId=p_SessionId FOR UPDATE;
  SET scopeKey=CONCAT('C:',p_SessionId);
 ELSE
  IF NOT EXISTS(SELECT 1 FROM cms_admin_local.AdminUsers u WHERE u.UserId=p_ActorId AND BINARY u.Username=BINARY p_Actor AND u.Status AND NOT u.IsLock AND NOT u.IsDeleted) THEN
   ROLLBACK; SET p_HttpStatus=403,p_ResponseCode=-403,p_ResponseMessage='Invalid staff'; LEAVE main;
  END IF;
  IF NOT EXISTS(SELECT 1 FROM cms_admin_local.LocalRightsJson r JOIN cms_admin_local.AdminFunctions f ON f.FunctionId=r.FunctionId WHERE r.UserId=p_ActorId AND f.ActionName='TicketManager' AND r.HasAccess AND JSON_EXTRACT(r.Document,'$.is_update')=TRUE) THEN
   ROLLBACK; SET p_HttpStatus=403,p_ResponseCode=-403,p_ResponseMessage='Staff permission required'; LEAVE main;
  END IF;
  SET scopeKey=CONCAT('A:',p_ActorId);
 END IF;
 IF holdKey IS NULL THEN ROLLBACK; SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Order or hold not found'; LEAVE main; END IF;
 SELECT UserId INTO mutexKey FROM LocalCustomers WHERE UserId=customerKey FOR UPDATE;
 SELECT SessionId INTO sessionKey FROM LocalCustomerSessions WHERE SessionId=sessionKey FOR UPDATE;
 SELECT ScheduleId INTO mutexKey FROM ShowSchedules WHERE ScheduleId=scheduleKey FOR UPDATE;
 SET requestHash=SHA2(CAST(JSON_ARRAY(p_Operation,p_TargetId,p_Revision,p_Amount,p_Reference,p_Reason) AS CHAR),256);
 SELECT PayloadHash,OrderId INTO oldHash,oldOrder FROM LocalWebOrderRequests WHERE ActorScope=scopeKey AND RequestId=p_RequestId;
 IF oldHash IS NOT NULL THEN
  IF BINARY oldHash<>BINARY requestHash THEN ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Request key conflict'; LEAVE main; END IF;
  COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT LocalWeb_OrderJson(oldOrder,TRUE) AS ResultJson; LEAVE main;
 END IF;
 SELECT Revision,Status,ExpiresAtUtc INTO holdRevision,holdStatus,deadline FROM LocalWebHolds WHERE HoldId=holdKey FOR UPDATE;
 IF p_Operation='CREATE' THEN
  SELECT OrderId INTO orderKey FROM LocalWebOrders WHERE HoldId=holdKey;
  IF orderKey IS NOT NULL THEN ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Order already exists; open your orders'; LEAVE main; END IF;
 ELSE
  SELECT Status,Revision INTO orderStatus,orderRevision FROM LocalWebOrders WHERE OrderId=orderKey FOR UPDATE;
  IF orderStatus<>'PENDING_LOCAL' OR orderRevision<>p_Revision THEN ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Order changed; reload'; LEAVE main; END IF;
 END IF;
 IF p_Operation='CREATE' AND holdRevision<>p_Revision THEN ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Hold changed; reload'; LEAVE main; END IF;
 IF holdStatus<>'ACTIVE' OR deadline<=LocalWeb_UtcNow() THEN ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Hold expired'; LEAVE main; END IF;
 SELECT COUNT(*),COALESCE(SUM(hs.Price),0) INTO seatCount,amountValue FROM LocalWebHoldSeats hs JOIN LocalWebSeatLeases l ON l.HoldId=hs.HoldId AND l.SeatId=hs.SeatId AND l.ScheduleId=hs.ScheduleId
  JOIN ShowSeats ss ON ss.ScheduleId=l.ScheduleId AND ss.SeatId=l.SeatId AND ss.Status='HELD' AND ss.LockedBy=CONCAT('local-web:',holdKey) WHERE hs.HoldId=holdKey AND hs.Selected;
 IF seatCount=0 OR seatCount<>(SELECT COUNT(*) FROM LocalWebHoldSeats WHERE HoldId=holdKey AND Selected) THEN
  ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Seat lease changed'; LEAVE main;
 END IF;
 IF p_Operation<>'CANCEL' AND (NOT EXISTS(SELECT 1 FROM LocalPublicScheduleRows WHERE ScheduleId=scheduleKey AND Status='OPEN_SALE')
   OR NOT EXISTS(SELECT 1 FROM LocalCustomers c JOIN LocalCustomerSessions cs ON cs.UserId=c.UserId WHERE c.UserId=customerKey AND cs.SessionId=sessionKey AND c.UserStatus=1 AND NOT c.IsDeleted AND cs.RevokedAt IS NULL AND cs.ExpiresAt>LocalWeb_UtcNow() AND c.MaxTicketPerOrder>=seatCount)) THEN
  ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Sale or session no longer valid'; LEAVE main;
 END IF;
 IF p_Operation='CREATE' THEN
  SET orderKey=UUID();
  INSERT INTO LocalWebOrders(OrderId,HoldId,UserId,SessionId,ScheduleId,Status,CustomerName,Email,Phone,TotalAmount,CreatedAtUtc,ExpiresAtUtc)
   SELECT orderKey,holdKey,UserId,sessionKey,scheduleKey,'PENDING_LOCAL',Fullname,Email,Phone,amountValue,LocalWeb_UtcNow(),deadline FROM LocalCustomers WHERE UserId=customerKey;
  INSERT INTO LocalWebOrderSeats SELECT orderKey,SeatId,ScheduleId,SeatName,ItemId,Price FROM LocalWebHoldSeats WHERE HoldId=holdKey AND Selected;
 ELSEIF p_Operation='CANCEL' THEN
  UPDATE LocalWebOrders SET Status='CANCELED',Revision=Revision+1 WHERE OrderId=orderKey;
 ELSE
  IF p_Amount<>amountValue OR amountValue<>(SELECT TotalAmount FROM LocalWebOrders WHERE OrderId=orderKey) OR seatCount<>(SELECT COUNT(*) FROM LocalWebOrderSeats WHERE OrderId=orderKey) THEN
   ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Amount or seats changed'; LEAVE main;
  END IF;
  INSERT INTO LocalScheduleTransactions(TransactionKey,ScheduleId,TransactionKind) VALUES(orderKey,scheduleKey,'ORDER');
  UPDATE LocalWebOrders SET Status='CONFIRMED_LOCAL',Revision=Revision+1,ConfirmedAtUtc=LocalWeb_UtcNow(),ConfirmedBy=p_Actor,ReferenceCode=p_Reference,Reason=p_Reason WHERE OrderId=orderKey;
  INSERT INTO LocalWebTickets(TicketId,OrderId,SeatId,TicketCode,QRCode,IssuedAtUtc)
   SELECT UUID(),orderKey,SeatId,CONCAT('LW-',HEX(RANDOM_BYTES(16))),CONCAT('LW1-',HEX(RANDOM_BYTES(20))),LocalWeb_UtcNow() FROM LocalWebOrderSeats WHERE OrderId=orderKey;
 END IF;
 IF p_Operation<>'CREATE' THEN
  UPDATE ShowSeats ss JOIN LocalWebSeatLeases l ON l.ScheduleId=ss.ScheduleId AND l.SeatId=ss.SeatId SET ss.Status=IF(p_Operation='CONFIRM','SOLD','AVAILABLE'),ss.LockedBy=NULL,ss.LockReason=NULL,ss.LockedAt=NULL WHERE l.HoldId=holdKey AND ss.Status='HELD' AND ss.LockedBy=CONCAT('local-web:',holdKey);
  DELETE FROM LocalWebSeatLeases WHERE HoldId=holdKey;
  UPDATE LocalWebHoldSeats SET Selected=FALSE,ReleasedAtUtc=LocalWeb_UtcNow() WHERE HoldId=holdKey AND Selected;
  UPDATE LocalWebHolds SET Status='RELEASED',ClosedAtUtc=LocalWeb_UtcNow(),Revision=Revision+1 WHERE HoldId=holdKey;
 END IF;
 INSERT INTO LocalWebOrderRequests VALUES(scopeKey,p_RequestId,requestHash,orderKey,LocalWeb_UtcNow());
 INSERT INTO LocalWebOrderActions(OrderId,Action,Actor,Reason,ReferenceCode,CreatedAtUtc) VALUES(orderKey,p_Operation,IF(p_Operation='CONFIRM',p_Actor,CONCAT('customer:',p_UserId)),p_Reason,p_Reference,LocalWeb_UtcNow());
 COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT LocalWeb_OrderJson(orderKey,TRUE) AS ResultJson;
END$$
CREATE PROCEDURE LocalWeb_Order_CreateOrder(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_HoldId CHAR(36),IN p_RequestId CHAR(36),IN p_Revision BIGINT,OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
BEGIN
 CALL LocalWeb_Order_Execute('CREATE',p_UserId,p_SessionId,p_HoldId,p_RequestId,p_Revision,0,NULL,NULL,NULL,NULL,p_HttpStatus,p_ResponseCode,p_ResponseMessage);
END$$
CREATE PROCEDURE LocalWeb_Order_CancelOrder(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_OrderId CHAR(36),IN p_RequestId CHAR(36),IN p_Revision BIGINT,OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
BEGIN
 CALL LocalWeb_Order_Execute('CANCEL',p_UserId,p_SessionId,p_OrderId,p_RequestId,p_Revision,0,NULL,NULL,NULL,NULL,p_HttpStatus,p_ResponseCode,p_ResponseMessage);
END$$
CREATE PROCEDURE LocalWeb_Order_ConfirmLocalOrder(IN p_OrderId CHAR(36),IN p_RequestId CHAR(36),IN p_Revision BIGINT,IN p_ActorId INT,IN p_Actor VARCHAR(50),IN p_Amount BIGINT,IN p_Reference VARCHAR(100),IN p_Reason VARCHAR(255),OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
BEGIN
 CALL LocalWeb_Order_Execute('CONFIRM',0,NULL,p_OrderId,p_RequestId,p_Revision,p_ActorId,p_Actor,p_Amount,p_Reference,p_Reason,p_HttpStatus,p_ResponseCode,p_ResponseMessage);
END$$
CREATE PROCEDURE LocalWeb_Order_GetOwnOrder(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_OrderId CHAR(36),OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Invalid local session';
 IF NOT EXISTS(SELECT 1 FROM LocalCustomerSessions cs JOIN LocalCustomers c ON c.UserId=cs.UserId WHERE cs.UserId=p_UserId AND cs.SessionId=p_SessionId AND cs.RevokedAt IS NULL AND cs.ExpiresAt>LocalWeb_UtcNow() AND c.UserStatus=1 AND NOT c.IsDeleted) THEN LEAVE main; END IF;
 CALL LocalWeb_Booking_ExpireHolds(100);
 IF NOT EXISTS(SELECT 1 FROM LocalWebOrders WHERE OrderId=p_OrderId AND UserId=p_UserId) THEN SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Order not found'; LEAVE main; END IF;
 SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT LocalWeb_OrderJson(p_OrderId,TRUE) AS ResultJson;
END$$
CREATE PROCEDURE LocalWeb_Order_GetOwnOrders(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_Page INT,OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE pageOffset INT DEFAULT 0;
 SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Invalid local session';
 IF NOT EXISTS(SELECT 1 FROM LocalCustomerSessions cs JOIN LocalCustomers c ON c.UserId=cs.UserId WHERE cs.UserId=p_UserId AND cs.SessionId=p_SessionId AND cs.RevokedAt IS NULL AND cs.ExpiresAt>LocalWeb_UtcNow() AND c.UserStatus=1 AND NOT c.IsDeleted) THEN LEAVE main; END IF;
 IF p_Page IS NULL OR p_Page<1 OR p_Page>100000 THEN SET p_HttpStatus=400,p_ResponseCode=-600,p_ResponseMessage='Invalid page'; LEAVE main; END IF;
 CALL LocalWeb_Booking_ExpireHolds(100); SET pageOffset=(p_Page-1)*20;
 SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success';
 SELECT JSON_OBJECT('Total', (SELECT COUNT(*) FROM LocalWebOrders WHERE UserId=p_UserId),'Page',p_Page,'Items',COALESCE(JSON_ARRAYAGG(LocalWeb_OrderJson(o.OrderId,FALSE)),JSON_ARRAY())) AS ResultJson
 FROM (SELECT OrderId FROM LocalWebOrders WHERE UserId=p_UserId ORDER BY CreatedAtUtc DESC,OrderId LIMIT 20 OFFSET pageOffset) o;
END$$
CREATE PROCEDURE LocalWeb_Order_GetAdminOrders(IN p_Page INT,OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE pageOffset INT DEFAULT 0;
 SET p_HttpStatus=400,p_ResponseCode=-600,p_ResponseMessage='Invalid page';
 IF p_Page IS NULL OR p_Page<1 OR p_Page>100000 THEN LEAVE main; END IF;
 CALL LocalWeb_Booking_ExpireHolds(100); SET pageOffset=(p_Page-1)*20;
 SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success';
 SELECT JSON_OBJECT('Total',(SELECT COUNT(*) FROM LocalWebOrders),'Page',p_Page,'Items',COALESCE(JSON_ARRAYAGG(LocalWeb_OrderJson(o.OrderId,FALSE)),JSON_ARRAY())) AS ResultJson
 FROM (SELECT OrderId FROM LocalWebOrders ORDER BY CreatedAtUtc DESC,OrderId LIMIT 20 OFFSET pageOffset) o;
END$$
DROP PROCEDURE LocalWeb_Booking_ExpireHolds$$
CREATE PROCEDURE LocalWeb_Booking_ExpireHolds(IN p_BatchSize INT)
main: BEGIN
 DECLARE finished BOOLEAN DEFAULT FALSE; DECLARE currentHold CHAR(36); DECLARE currentUser INT;
 DECLARE currentSession CHAR(36); DECLARE scheduleKey INT; DECLARE lockedKey INT; DECLARE sessionKey CHAR(36);
 DECLARE batchLimit INT DEFAULT 100;
 DECLARE candidates CURSOR FOR SELECT h.HoldId,h.UserId,h.SessionId,h.ScheduleId FROM LocalWebHolds h
  JOIN LocalCustomers c ON c.UserId=h.UserId JOIN LocalCustomerSessions cs ON cs.SessionId=h.SessionId
  JOIN ShowSchedules s ON s.ScheduleId=h.ScheduleId
  WHERE h.Status='ACTIVE' AND (h.ExpiresAtUtc<=LocalWeb_UtcNow() OR c.IsDeleted OR c.UserStatus<>1 OR cs.RevokedAt IS NOT NULL
   OR cs.ExpiresAt<=LocalWeb_UtcNow() OR s.IsDeleted OR s.CloseSaleTime<=NOW() OR s.Status IN ('CANCELED','ENDED'))
  ORDER BY h.UserId,h.SessionId,h.ScheduleId,h.HoldId LIMIT batchLimit;
 DECLARE CONTINUE HANDLER FOR NOT FOUND SET finished=TRUE;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 SET batchLimit=LEAST(100,GREATEST(1,COALESCE(p_BatchSize,100)));
 START TRANSACTION;
 -- Shared with the approved CMS schedule writers. Never take this after customer locks.
 SELECT ID INTO lockedKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 OPEN candidates;
 expire_loop: LOOP
  FETCH candidates INTO currentHold,currentUser,currentSession,scheduleKey;
  IF finished THEN LEAVE expire_loop; END IF;
  SELECT UserId INTO lockedKey FROM LocalCustomers WHERE UserId=currentUser FOR UPDATE;
  SELECT SessionId INTO sessionKey FROM LocalCustomerSessions WHERE SessionId=currentSession FOR UPDATE;
  SELECT ScheduleId INTO lockedKey FROM ShowSchedules WHERE ScheduleId=scheduleKey FOR UPDATE;
  UPDATE ShowSeats ss JOIN LocalWebSeatLeases l ON l.ScheduleId=ss.ScheduleId AND l.SeatID=ss.SeatID
   SET ss.Status='AVAILABLE',ss.LockedBy=NULL,ss.LockReason=NULL,ss.LockedAt=NULL
   WHERE l.HoldId=currentHold AND ss.Status='HELD' AND ss.LockedBy=CONCAT('local-web:',currentHold);
  UPDATE LocalWebOrders SET Status='EXPIRED',Revision=Revision+1 WHERE HoldId=currentHold AND Status='PENDING_LOCAL';
  UPDATE LocalWebHoldSeats SET Selected=FALSE,ReleasedAtUtc=LocalWeb_UtcNow() WHERE HoldId=currentHold AND Selected;
  DELETE FROM LocalWebSeatLeases WHERE HoldId=currentHold;
  UPDATE LocalWebHolds SET Status='EXPIRED',ClosedAtUtc=LocalWeb_UtcNow(),Revision=Revision+1 WHERE HoldId=currentHold AND Status='ACTIVE';
 END LOOP;
 CLOSE candidates; COMMIT;
END$$
DROP PROCEDURE LocalWeb_Booking_ReplaceSelection$$
CREATE PROCEDURE LocalWeb_Booking_ReplaceSelection(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_ScheduleId INT,IN p_SeatIdsJson LONGTEXT,
 IN p_RequestId CHAR(36),IN p_ExpectedRevision BIGINT,OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE lockedKey INT; DECLARE foundUser INT DEFAULT NULL; DECLARE customerStatus INT; DECLARE customerDeleted BOOLEAN;
 DECLARE ticketLimit INT; DECLARE sessionDeadline DATETIME(6); DECLARE revoked DATETIME(6); DECLARE sessionOwner INT;
 DECLARE oldHold CHAR(36) DEFAULT NULL; DECLARE oldSchedule INT DEFAULT NULL; DECLARE oldDeadline DATETIME(6);
 DECLARE currentHold CHAR(36) DEFAULT NULL; DECLARE currentRevision BIGINT DEFAULT 0; DECLARE saleDeadline DATETIME(6);
 DECLARE payloadHash CHAR(64); DECLARE previousHash CHAR(64); DECLARE previousOperation VARCHAR(10); DECLARE resultJson JSON;
 DECLARE seatCount INT DEFAULT 0; DECLARE seatCsv TEXT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleKey INT;
 
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 SET p_HttpStatus=400,p_ResponseCode=-600,p_ResponseMessage='Invalid selection';
 IF p_RequestId IS NULL OR NOT IS_UUID(p_RequestId) OR p_ExpectedRevision IS NULL OR p_ExpectedRevision<0 THEN LEAVE main; END IF;
 IF p_ScheduleId IS NULL OR p_ScheduleId<=0 OR p_SeatIdsJson IS NULL OR NOT JSON_VALID(p_SeatIdsJson) THEN LEAVE main; END IF;
 IF JSON_TYPE(CAST(p_SeatIdsJson AS JSON))<>'ARRAY' THEN LEAVE main; END IF;
 IF EXISTS(SELECT 1 FROM JSON_TABLE(p_SeatIdsJson,'$[*]' COLUMNS(RowIndex FOR ORDINALITY,SeatId DECIMAL(20,4) PATH '$' NULL ON ERROR)) j
  WHERE j.SeatId IS NULL OR j.SeatId<=0 OR j.SeatId>2147483647 OR j.SeatId<>FLOOR(j.SeatId)
  OR JSON_TYPE(JSON_EXTRACT(p_SeatIdsJson,CONCAT('$[',j.RowIndex-1,']'))) NOT IN ('INTEGER','UNSIGNED INTEGER')) THEN LEAVE main; END IF;
 -- Match the HTTP body budget without inventing a seat-count limit below the
 -- customer's DB limit. Allocate only the actual concatenated payload.
 IF @@SESSION.group_concat_max_len<CHAR_LENGTH(p_SeatIdsJson) THEN SET SESSION group_concat_max_len=33554432; END IF;
 SELECT COUNT(*),GROUP_CONCAT(SeatId ORDER BY SeatId SEPARATOR ',') INTO seatCount,seatCsv FROM JSON_TABLE(p_SeatIdsJson,'$[*]' COLUMNS(SeatId INT PATH '$')) j;
 IF seatCount<>(SELECT COUNT(DISTINCT SeatId) FROM JSON_TABLE(p_SeatIdsJson,'$[*]' COLUMNS(SeatId INT PATH '$')) j) THEN LEAVE main; END IF;
 SET payloadHash=SHA2(CONCAT(p_ScheduleId,':',p_ExpectedRevision,':',COALESCE(seatCsv,'')),256);
 CALL LocalWeb_Booking_ExpireHolds(100);
 START TRANSACTION;
 SELECT ID INTO lockedKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 SELECT c.UserId,c.UserStatus,c.IsDeleted,c.MaxTicketPerOrder INTO foundUser,customerStatus,customerDeleted,ticketLimit
  FROM LocalCustomers c WHERE c.UserId=p_UserId FOR UPDATE;
 SELECT cs.UserId,cs.ExpiresAt,cs.RevokedAt INTO sessionOwner,sessionDeadline,revoked FROM LocalCustomerSessions cs WHERE cs.SessionId=p_SessionId FOR UPDATE;
 IF foundUser IS NULL OR customerStatus<>1 OR customerDeleted OR sessionOwner IS NULL OR sessionOwner<>p_UserId OR revoked IS NOT NULL OR sessionDeadline<=LocalWeb_UtcNow() THEN
  ROLLBACK; SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Invalid local session'; LEAVE main;
 END IF;
 IF EXISTS(SELECT 1 FROM LocalWebOrders o JOIN LocalWebHolds h ON h.HoldId=o.HoldId WHERE h.SessionId=p_SessionId AND h.UserId=p_UserId AND o.Status='PENDING_LOCAL') THEN ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Open your pending order; cancel before changing seats'; LEAVE main; END IF;
 SELECT r.PayloadHash,r.Operation,r.ResultJson INTO previousHash,previousOperation,resultJson FROM LocalWebHoldRequests r WHERE r.SessionId=p_SessionId AND r.RequestId=p_RequestId;
 IF previousHash IS NOT NULL THEN
  IF previousHash<>payloadHash OR previousOperation<>'SELECTION' THEN
   ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Request key conflict'; LEAVE main;
  END IF;
  COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT resultJson AS SnapshotJson; LEAVE main;
 END IF;
 
 SELECT COALESCE(MAX(Revision),0) INTO currentRevision FROM LocalWebHolds WHERE SessionId=p_SessionId AND UserId=p_UserId;
 IF currentRevision<>p_ExpectedRevision THEN ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Selection changed; reload snapshot'; LEAVE main; END IF;
 SELECT h.HoldId,h.ScheduleId,h.ExpiresAtUtc INTO oldHold,oldSchedule,oldDeadline FROM LocalWebHolds h WHERE h.SessionId=p_SessionId AND h.UserId=p_UserId AND h.Status='ACTIVE' FOR UPDATE;
 
 -- Sorted parent locks also cover moving the session's cart between schedules.
 SELECT ScheduleId INTO lockedKey FROM ShowSchedules WHERE ScheduleId=LEAST(p_ScheduleId,COALESCE(oldSchedule,p_ScheduleId)) FOR UPDATE;
 SELECT ScheduleId INTO lockedKey FROM ShowSchedules WHERE ScheduleId=GREATEST(p_ScheduleId,COALESCE(oldSchedule,p_ScheduleId)) FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM LocalPublicScheduleRows WHERE ScheduleId=p_ScheduleId) THEN ROLLBACK; SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Schedule not found'; LEAVE main; END IF;
 IF seatCount>ticketLimit THEN ROLLBACK; SET p_ResponseMessage='Ticket limit exceeded'; LEAVE main; END IF;
 IF seatCount>0 THEN
  SELECT Status,CONVERT_TZ(CloseSaleTime,'+07:00','+00:00') INTO effectiveStatus,saleDeadline FROM LocalPublicScheduleRows WHERE ScheduleId=p_ScheduleId;
  IF effectiveStatus<>'OPEN_SALE' OR saleDeadline<=LocalWeb_UtcNow() THEN ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Sale is closed'; LEAVE main; END IF;
  IF seatCount<>(SELECT COUNT(*) FROM JSON_TABLE(p_SeatIdsJson,'$[*]' COLUMNS(SeatId INT PATH '$')) j
   JOIN LocalScheduleSeatSnapshots m ON m.ScheduleId=p_ScheduleId AND m.SeatID=j.SeatId
   JOIN LocalScheduleTypeSnapshots t ON t.ScheduleId=m.ScheduleId AND t.HallSeatTypeId=m.HallSeatTypeId
   JOIN SchedulePrices p ON p.ScheduleId=t.ScheduleId AND p.ItemID=t.ItemID AND p.Price>=0
   JOIN ShowSeats ss ON ss.ScheduleId=m.ScheduleId AND ss.SeatID=m.SeatID) THEN
   ROLLBACK; SET p_ResponseMessage='Unknown seat or price'; LEAVE main;
  END IF;
  IF EXISTS(SELECT 1 FROM JSON_TABLE(p_SeatIdsJson,'$[*]' COLUMNS(SeatId INT PATH '$')) j JOIN ShowSeats ss ON ss.ScheduleId=p_ScheduleId AND ss.SeatID=j.SeatId
   LEFT JOIN LocalWebSeatLeases l ON l.ScheduleId=ss.ScheduleId AND l.SeatID=ss.SeatID
   WHERE NOT COALESCE((ss.Status='AVAILABLE' AND l.HoldId IS NULL) OR (ss.Status='HELD' AND l.HoldId=oldHold AND ss.LockedBy=CONCAT('local-web:',oldHold)),FALSE)) THEN
   ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Seat is unavailable'; LEAVE main;
  END IF;
 END IF;
 SET currentRevision=currentRevision+1;
 -- Release only the current lease and its exact physical marker, never sold/blocked stock.
 IF oldHold IS NOT NULL THEN
  UPDATE ShowSeats ss JOIN LocalWebSeatLeases l ON l.ScheduleId=ss.ScheduleId AND l.SeatID=ss.SeatID SET ss.Status='AVAILABLE',ss.LockedBy=NULL,ss.LockReason=NULL,ss.LockedAt=NULL
   WHERE l.HoldId=oldHold AND ss.Status='HELD' AND ss.LockedBy=CONCAT('local-web:',oldHold);
  UPDATE LocalWebHoldSeats SET Selected=FALSE,ReleasedAtUtc=LocalWeb_UtcNow() WHERE HoldId=oldHold AND Selected;
  DELETE FROM LocalWebSeatLeases WHERE HoldId=oldHold;
  UPDATE LocalWebHolds SET Status='RELEASED',ClosedAtUtc=LocalWeb_UtcNow(),Revision=currentRevision WHERE HoldId=oldHold;
 END IF;
 IF seatCount>0 THEN
  IF oldHold IS NOT NULL AND oldSchedule=p_ScheduleId AND oldDeadline>LocalWeb_UtcNow() THEN
   SET currentHold=oldHold;
   UPDATE LocalWebHolds SET Status='ACTIVE',ClosedAtUtc=NULL,Revision=currentRevision WHERE HoldId=currentHold;
  ELSE
   SET currentHold=UUID();
   INSERT INTO LocalScheduleTransactions(TransactionKey,ScheduleId,TransactionKind) VALUES(currentHold,p_ScheduleId,'HOLD');
   INSERT INTO LocalWebHolds(HoldId,UserId,SessionId,ScheduleId,TransactionKey,Revision,Status,CreatedAtUtc,ExpiresAtUtc)
    VALUES(currentHold,p_UserId,p_SessionId,p_ScheduleId,currentHold,currentRevision,'ACTIVE',LocalWeb_UtcNow(),LEAST(COALESCE(oldDeadline,LocalWeb_UtcNow()+INTERVAL 10 MINUTE),sessionDeadline,saleDeadline));
  END IF;
  INSERT INTO LocalWebHoldSeats(HoldId,ScheduleId,SeatID,SeatName,ItemID,Price,SelectedAtUtc)
   SELECT currentHold,p_ScheduleId,m.SeatID,m.SeatName,t.ItemID,p.Price,LocalWeb_UtcNow()
   FROM JSON_TABLE(p_SeatIdsJson,'$[*]' COLUMNS(SeatId INT PATH '$')) j
   JOIN LocalScheduleSeatSnapshots m ON m.ScheduleId=p_ScheduleId AND m.SeatID=j.SeatId
   JOIN LocalScheduleTypeSnapshots t ON t.ScheduleId=m.ScheduleId AND t.HallSeatTypeId=m.HallSeatTypeId
   JOIN SchedulePrices p ON p.ScheduleId=t.ScheduleId AND p.ItemID=t.ItemID ORDER BY m.SeatID
   ON DUPLICATE KEY UPDATE Selected=TRUE,ReleasedAtUtc=NULL;
  INSERT INTO LocalWebSeatLeases(ScheduleId,SeatID,HoldId) SELECT ScheduleId,SeatID,HoldId FROM LocalWebHoldSeats WHERE HoldId=currentHold AND Selected ORDER BY SeatID;
  UPDATE ShowSeats ss JOIN LocalWebSeatLeases l ON l.ScheduleId=ss.ScheduleId AND l.SeatID=ss.SeatID SET ss.Status='HELD',ss.LockedBy=CONCAT('local-web:',currentHold),ss.LockReason='Local web hold',ss.LockedAt=NOW()
   WHERE l.HoldId=currentHold AND ss.Status='AVAILABLE';
 END IF;
 
 SET resultJson=(SELECT JSON_OBJECT(
  'ScheduleId',p_ScheduleId,'ServerUtc',DATE_FORMAT(LocalWeb_UtcNow(),'%Y-%m-%dT%H:%i:%s.%fZ'),
  'Revision',COALESCE((SELECT MAX(Revision) FROM LocalWebHolds WHERE SessionId=p_SessionId AND UserId=p_UserId),0),
  'MaxTicketPerOrder',COALESCE((SELECT MaxTicketPerOrder FROM LocalCustomers WHERE UserId=p_UserId),0),
  'CanHold',IF(EXISTS(SELECT 1 FROM LocalPublicScheduleRows r WHERE r.ScheduleId=p_ScheduleId AND r.Status='OPEN_SALE'),CAST('true' AS JSON),CAST('false' AS JSON)),
  'PendingOrderId',(SELECT o.OrderId FROM LocalWebOrders o WHERE o.HoldId=h.HoldId AND o.Status='PENDING_LOCAL'),'HoldId',h.HoldId,'ExpiresAtUtc',DATE_FORMAT(h.ExpiresAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ'),
  'TotalAmount',COALESCE((SELECT SUM(hs.Price) FROM LocalWebHoldSeats hs JOIN LocalWebSeatLeases l ON l.HoldId=hs.HoldId AND l.SeatID=hs.SeatID AND l.ScheduleId=hs.ScheduleId WHERE hs.HoldId=h.HoldId),0),
  'Seats',COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('SeatId',m.SeatID,'SeatName',m.SeatName,'SeatType',t.SeatTypeName,'Color',t.Color,
   'RowName',m.RowName,'SeatNumber',m.SeatNumber,'GridRow',m.GridRow,'GridColumn',m.GridColumn,
   'X',m.Pos_X,'Y',m.Pos_Y,'Width',m.Width,'Height',m.Height,'Price',COALESCE(ownSeat.Price,p.Price),
   'Status',ss.Status,'IsMine',IF(l.HoldId IS NOT NULL AND l.HoldId=h.HoldId AND ss.Status='HELD' AND ss.LockedBy=CONCAT('local-web:',h.HoldId),CAST('true' AS JSON),CAST('false' AS JSON))))
   FROM LocalScheduleSeatSnapshots m JOIN LocalScheduleTypeSnapshots t ON t.ScheduleId=m.ScheduleId AND t.HallSeatTypeId=m.HallSeatTypeId
   JOIN ShowSeats ss ON ss.ScheduleId=m.ScheduleId AND ss.SeatID=m.SeatID
   JOIN SchedulePrices p ON p.ScheduleId=t.ScheduleId AND p.ItemID=t.ItemID
   LEFT JOIN LocalWebSeatLeases l ON l.ScheduleId=m.ScheduleId AND l.SeatID=m.SeatID
   LEFT JOIN LocalWebHoldSeats ownSeat ON ownSeat.HoldId=h.HoldId AND ownSeat.SeatID=m.SeatID AND ownSeat.Selected
   WHERE m.ScheduleId=p_ScheduleId),JSON_ARRAY()))
  FROM ShowSchedules s LEFT JOIN LocalWebHolds h ON h.ScheduleId=s.ScheduleId AND h.UserId=p_UserId AND h.SessionId=p_SessionId
   AND h.Status='ACTIVE' AND h.ExpiresAtUtc>LocalWeb_UtcNow()
  WHERE s.ScheduleId=p_ScheduleId);

 INSERT INTO LocalWebHoldRequests(SessionId,RequestId,UserId,Operation,PayloadHash,HoldId,ResultJson,CreatedAtUtc)
  VALUES(p_SessionId,p_RequestId,p_UserId,'SELECTION',payloadHash,COALESCE(currentHold,oldHold),resultJson,LocalWeb_UtcNow());
 COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT resultJson AS SnapshotJson;
END$$
DROP PROCEDURE LocalWeb_Booking_Release$$
CREATE PROCEDURE LocalWeb_Booking_Release(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_HoldId CHAR(36),
 IN p_RequestId CHAR(36),IN p_ExpectedRevision BIGINT,OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE lockedKey INT; DECLARE foundUser INT DEFAULT NULL; DECLARE customerStatus INT; DECLARE customerDeleted BOOLEAN;
 DECLARE ticketLimit INT; DECLARE sessionDeadline DATETIME(6); DECLARE revoked DATETIME(6); DECLARE sessionOwner INT;
 DECLARE oldHold CHAR(36) DEFAULT NULL; DECLARE oldSchedule INT DEFAULT NULL; DECLARE oldDeadline DATETIME(6);
 DECLARE currentHold CHAR(36) DEFAULT NULL; DECLARE currentRevision BIGINT DEFAULT 0; DECLARE saleDeadline DATETIME(6);
 DECLARE payloadHash CHAR(64); DECLARE previousHash CHAR(64); DECLARE previousOperation VARCHAR(10); DECLARE resultJson JSON;
 DECLARE seatCount INT DEFAULT 0; DECLARE seatCsv TEXT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleKey INT;
 DECLARE p_ScheduleId INT;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 SET p_HttpStatus=400,p_ResponseCode=-600,p_ResponseMessage='Invalid selection';
 IF p_RequestId IS NULL OR NOT IS_UUID(p_RequestId) OR p_ExpectedRevision IS NULL OR p_ExpectedRevision<0 THEN LEAVE main; END IF;
 IF p_HoldId IS NULL OR NOT IS_UUID(p_HoldId) THEN LEAVE main; END IF;
 SET payloadHash=SHA2(CONCAT(p_HoldId,':',p_ExpectedRevision),256);
 CALL LocalWeb_Booking_ExpireHolds(100);
 START TRANSACTION;
 SELECT ID INTO lockedKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 SELECT c.UserId,c.UserStatus,c.IsDeleted,c.MaxTicketPerOrder INTO foundUser,customerStatus,customerDeleted,ticketLimit
  FROM LocalCustomers c WHERE c.UserId=p_UserId FOR UPDATE;
 SELECT cs.UserId,cs.ExpiresAt,cs.RevokedAt INTO sessionOwner,sessionDeadline,revoked FROM LocalCustomerSessions cs WHERE cs.SessionId=p_SessionId FOR UPDATE;
 IF foundUser IS NULL OR customerStatus<>1 OR customerDeleted OR sessionOwner IS NULL OR sessionOwner<>p_UserId OR revoked IS NOT NULL OR sessionDeadline<=LocalWeb_UtcNow() THEN
  ROLLBACK; SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Invalid local session'; LEAVE main;
 END IF;
 IF EXISTS(SELECT 1 FROM LocalWebOrders o JOIN LocalWebHolds h ON h.HoldId=o.HoldId WHERE h.SessionId=p_SessionId AND h.UserId=p_UserId AND o.Status='PENDING_LOCAL') THEN ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Open your pending order; cancel before changing seats'; LEAVE main; END IF;
 SELECT r.PayloadHash,r.Operation,r.ResultJson INTO previousHash,previousOperation,resultJson FROM LocalWebHoldRequests r WHERE r.SessionId=p_SessionId AND r.RequestId=p_RequestId;
 IF previousHash IS NOT NULL THEN
  IF previousHash<>payloadHash OR previousOperation<>'RELEASE' THEN
   ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Request key conflict'; LEAVE main;
  END IF;
  COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT resultJson AS SnapshotJson; LEAVE main;
 END IF;
 SELECT h.ScheduleId INTO p_ScheduleId FROM LocalWebHolds h WHERE h.HoldId=p_HoldId AND h.SessionId=p_SessionId AND h.UserId=p_UserId; IF p_ScheduleId IS NULL THEN ROLLBACK; SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Hold not found'; LEAVE main; END IF;
 SELECT COALESCE(MAX(Revision),0) INTO currentRevision FROM LocalWebHolds WHERE SessionId=p_SessionId AND UserId=p_UserId;
 IF currentRevision<>p_ExpectedRevision THEN ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Selection changed; reload snapshot'; LEAVE main; END IF;
 SELECT h.HoldId,h.ScheduleId,h.ExpiresAtUtc INTO oldHold,oldSchedule,oldDeadline FROM LocalWebHolds h WHERE h.SessionId=p_SessionId AND h.UserId=p_UserId AND h.Status='ACTIVE' FOR UPDATE;
 SELECT h.ScheduleId INTO p_ScheduleId FROM LocalWebHolds h WHERE h.HoldId=p_HoldId AND h.SessionId=p_SessionId AND h.UserId=p_UserId; IF p_ScheduleId IS NULL THEN ROLLBACK; SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Hold not found'; LEAVE main; END IF;
 -- Sorted parent locks also cover moving the session's cart between schedules.
 SELECT ScheduleId INTO lockedKey FROM ShowSchedules WHERE ScheduleId=LEAST(p_ScheduleId,COALESCE(oldSchedule,p_ScheduleId)) FOR UPDATE;
 SELECT ScheduleId INTO lockedKey FROM ShowSchedules WHERE ScheduleId=GREATEST(p_ScheduleId,COALESCE(oldSchedule,p_ScheduleId)) FOR UPDATE;
 IF oldHold IS NOT NULL AND oldHold<>p_HoldId THEN ROLLBACK; SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Hold not found'; LEAVE main; END IF;
 SET currentRevision=currentRevision+1;
 -- Release only the current lease and its exact physical marker, never sold/blocked stock.
 IF oldHold IS NOT NULL THEN
  UPDATE ShowSeats ss JOIN LocalWebSeatLeases l ON l.ScheduleId=ss.ScheduleId AND l.SeatID=ss.SeatID SET ss.Status='AVAILABLE',ss.LockedBy=NULL,ss.LockReason=NULL,ss.LockedAt=NULL
   WHERE l.HoldId=oldHold AND ss.Status='HELD' AND ss.LockedBy=CONCAT('local-web:',oldHold);
  UPDATE LocalWebHoldSeats SET Selected=FALSE,ReleasedAtUtc=LocalWeb_UtcNow() WHERE HoldId=oldHold AND Selected;
  DELETE FROM LocalWebSeatLeases WHERE HoldId=oldHold;
  UPDATE LocalWebHolds SET Status='RELEASED',ClosedAtUtc=LocalWeb_UtcNow(),Revision=currentRevision WHERE HoldId=oldHold;
 END IF;
 
 
 SET resultJson=(SELECT JSON_OBJECT(
  'ScheduleId',p_ScheduleId,'ServerUtc',DATE_FORMAT(LocalWeb_UtcNow(),'%Y-%m-%dT%H:%i:%s.%fZ'),
  'Revision',COALESCE((SELECT MAX(Revision) FROM LocalWebHolds WHERE SessionId=p_SessionId AND UserId=p_UserId),0),
  'MaxTicketPerOrder',COALESCE((SELECT MaxTicketPerOrder FROM LocalCustomers WHERE UserId=p_UserId),0),
  'CanHold',IF(EXISTS(SELECT 1 FROM LocalPublicScheduleRows r WHERE r.ScheduleId=p_ScheduleId AND r.Status='OPEN_SALE'),CAST('true' AS JSON),CAST('false' AS JSON)),
  'PendingOrderId',(SELECT o.OrderId FROM LocalWebOrders o WHERE o.HoldId=h.HoldId AND o.Status='PENDING_LOCAL'),'HoldId',h.HoldId,'ExpiresAtUtc',DATE_FORMAT(h.ExpiresAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ'),
  'TotalAmount',COALESCE((SELECT SUM(hs.Price) FROM LocalWebHoldSeats hs JOIN LocalWebSeatLeases l ON l.HoldId=hs.HoldId AND l.SeatID=hs.SeatID AND l.ScheduleId=hs.ScheduleId WHERE hs.HoldId=h.HoldId),0),
  'Seats',COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('SeatId',m.SeatID,'SeatName',m.SeatName,'SeatType',t.SeatTypeName,'Color',t.Color,
   'RowName',m.RowName,'SeatNumber',m.SeatNumber,'GridRow',m.GridRow,'GridColumn',m.GridColumn,
   'X',m.Pos_X,'Y',m.Pos_Y,'Width',m.Width,'Height',m.Height,'Price',COALESCE(ownSeat.Price,p.Price),
   'Status',ss.Status,'IsMine',IF(l.HoldId IS NOT NULL AND l.HoldId=h.HoldId AND ss.Status='HELD' AND ss.LockedBy=CONCAT('local-web:',h.HoldId),CAST('true' AS JSON),CAST('false' AS JSON))))
   FROM LocalScheduleSeatSnapshots m JOIN LocalScheduleTypeSnapshots t ON t.ScheduleId=m.ScheduleId AND t.HallSeatTypeId=m.HallSeatTypeId
   JOIN ShowSeats ss ON ss.ScheduleId=m.ScheduleId AND ss.SeatID=m.SeatID
   JOIN SchedulePrices p ON p.ScheduleId=t.ScheduleId AND p.ItemID=t.ItemID
   LEFT JOIN LocalWebSeatLeases l ON l.ScheduleId=m.ScheduleId AND l.SeatID=m.SeatID
   LEFT JOIN LocalWebHoldSeats ownSeat ON ownSeat.HoldId=h.HoldId AND ownSeat.SeatID=m.SeatID AND ownSeat.Selected
   WHERE m.ScheduleId=p_ScheduleId),JSON_ARRAY()))
  FROM ShowSchedules s LEFT JOIN LocalWebHolds h ON h.ScheduleId=s.ScheduleId AND h.UserId=p_UserId AND h.SessionId=p_SessionId
   AND h.Status='ACTIVE' AND h.ExpiresAtUtc>LocalWeb_UtcNow()
  WHERE s.ScheduleId=p_ScheduleId);

 INSERT INTO LocalWebHoldRequests(SessionId,RequestId,UserId,Operation,PayloadHash,HoldId,ResultJson,CreatedAtUtc)
  VALUES(p_SessionId,p_RequestId,p_UserId,'RELEASE',payloadHash,COALESCE(currentHold,oldHold),resultJson,LocalWeb_UtcNow());
 COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT resultJson AS SnapshotJson;
END$$
DROP PROCEDURE LocalWeb_Booking_GetSnapshot$$
CREATE PROCEDURE LocalWeb_Booking_GetSnapshot(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_ScheduleId INT,
 OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE resultJson JSON; DECLARE lockedKey INT;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 CALL LocalWeb_Booking_ExpireHolds(100);
 START TRANSACTION;
 SELECT ID INTO lockedKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Schedule not found';
 IF NOT EXISTS(SELECT 1 FROM LocalPublicScheduleRows WHERE ScheduleId=p_ScheduleId) THEN ROLLBACK; LEAVE main; END IF;
 IF p_UserId<>0 AND NOT EXISTS(SELECT 1 FROM LocalCustomerSessions s JOIN LocalCustomers c ON c.UserId=s.UserId WHERE s.SessionId=p_SessionId AND s.UserId=p_UserId AND s.RevokedAt IS NULL AND s.ExpiresAt>LocalWeb_UtcNow() AND c.UserStatus=1 AND NOT c.IsDeleted) THEN
  ROLLBACK; SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Invalid local session'; LEAVE main;
 END IF;
 
 SET resultJson=(SELECT JSON_OBJECT(
  'ScheduleId',p_ScheduleId,'ServerUtc',DATE_FORMAT(LocalWeb_UtcNow(),'%Y-%m-%dT%H:%i:%s.%fZ'),
  'Revision',COALESCE((SELECT MAX(Revision) FROM LocalWebHolds WHERE SessionId=p_SessionId AND UserId=p_UserId),0),
  'MaxTicketPerOrder',COALESCE((SELECT MaxTicketPerOrder FROM LocalCustomers WHERE UserId=p_UserId),0),
  'CanHold',IF(EXISTS(SELECT 1 FROM LocalPublicScheduleRows r WHERE r.ScheduleId=p_ScheduleId AND r.Status='OPEN_SALE'),CAST('true' AS JSON),CAST('false' AS JSON)),
  'PendingOrderId',(SELECT o.OrderId FROM LocalWebOrders o WHERE o.HoldId=h.HoldId AND o.Status='PENDING_LOCAL'),'HoldId',h.HoldId,'ExpiresAtUtc',DATE_FORMAT(h.ExpiresAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ'),
  'TotalAmount',COALESCE((SELECT SUM(hs.Price) FROM LocalWebHoldSeats hs JOIN LocalWebSeatLeases l ON l.HoldId=hs.HoldId AND l.SeatID=hs.SeatID AND l.ScheduleId=hs.ScheduleId WHERE hs.HoldId=h.HoldId),0),
  'Seats',COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('SeatId',m.SeatID,'SeatName',m.SeatName,'SeatType',t.SeatTypeName,'Color',t.Color,
   'RowName',m.RowName,'SeatNumber',m.SeatNumber,'GridRow',m.GridRow,'GridColumn',m.GridColumn,
   'X',m.Pos_X,'Y',m.Pos_Y,'Width',m.Width,'Height',m.Height,'Price',COALESCE(ownSeat.Price,p.Price),
   'Status',ss.Status,'IsMine',IF(l.HoldId IS NOT NULL AND l.HoldId=h.HoldId AND ss.Status='HELD' AND ss.LockedBy=CONCAT('local-web:',h.HoldId),CAST('true' AS JSON),CAST('false' AS JSON))))
   FROM LocalScheduleSeatSnapshots m JOIN LocalScheduleTypeSnapshots t ON t.ScheduleId=m.ScheduleId AND t.HallSeatTypeId=m.HallSeatTypeId
   JOIN ShowSeats ss ON ss.ScheduleId=m.ScheduleId AND ss.SeatID=m.SeatID
   JOIN SchedulePrices p ON p.ScheduleId=t.ScheduleId AND p.ItemID=t.ItemID
   LEFT JOIN LocalWebSeatLeases l ON l.ScheduleId=m.ScheduleId AND l.SeatID=m.SeatID
   LEFT JOIN LocalWebHoldSeats ownSeat ON ownSeat.HoldId=h.HoldId AND ownSeat.SeatID=m.SeatID AND ownSeat.Selected
   WHERE m.ScheduleId=p_ScheduleId),JSON_ARRAY()))
  FROM ShowSchedules s LEFT JOIN LocalWebHolds h ON h.ScheduleId=s.ScheduleId AND h.UserId=p_UserId AND h.SessionId=p_SessionId
   AND h.Status='ACTIVE' AND h.ExpiresAtUtc>LocalWeb_UtcNow()
  WHERE s.ScheduleId=p_ScheduleId);

 COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT resultJson AS SnapshotJson;
END$$
DELIMITER ;
INSERT INTO SchemaVersions(Version,Description) VALUES(21,'Local web manual orders and issuance');
