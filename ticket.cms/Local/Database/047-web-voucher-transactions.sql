USE ticket_local;
-- Approved19/11 contract23: same transaction for quota/receipt/order/seats/tickets. Old signatures and no-voucher hashes preserved.
DELIMITER $$
CREATE PROCEDURE LocalWeb_Order_ExecuteVoucher(IN p_Operation VARCHAR(10),IN p_UserId INT,IN p_SessionId CHAR(36),IN p_TargetId CHAR(36),
 IN p_RequestId CHAR(36),IN p_Revision BIGINT,IN p_ActorId INT,IN p_Actor VARCHAR(50),IN p_Amount BIGINT,IN p_Reference VARCHAR(100),IN p_Reason VARCHAR(255),
 IN p_VoucherCode VARCHAR(50),OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE couponKey BIGINT DEFAULT NULL; DECLARE discountValue BIGINT DEFAULT 0;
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
 SET p_VoucherCode=UPPER(TRIM(COALESCE(p_VoucherCode,'')));
 SET requestHash=SHA2(CAST(JSON_ARRAY(p_Operation,p_TargetId,p_Revision,p_Amount,p_Reference,p_Reason) AS CHAR),256);
 IF p_Operation='CREATE' AND p_VoucherCode<>'' THEN SET requestHash=SHA2(CAST(JSON_ARRAY(p_Operation,p_TargetId,p_Revision,p_Amount,p_Reference,p_Reason,p_VoucherCode) AS CHAR),256); END IF;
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
  IF p_VoucherCode<>'' THEN
   SELECT VoucherID INTO couponKey FROM Vouchers WHERE VoucherCode=p_VoucherCode AND NOT IsDeleted FOR UPDATE;
   IF couponKey IS NULL OR deadline<=LocalWeb_UtcNow() OR NOT COALESCE(LocalWeb_VoucherAllowed(couponKey,customerKey,scheduleKey,amountValue,LocalWeb_UtcNow()),FALSE) THEN
    ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Ưu đãi không còn đủ điều kiện hoặc đã hết lượt'; LEAVE main;
   END IF;
   SET discountValue=LocalWeb_VoucherDiscount(couponKey,amountValue);
  END IF;
  SET orderKey=UUID();
  INSERT INTO LocalWebOrders(OrderId,HoldId,UserId,SessionId,ScheduleId,Status,CustomerName,Email,Phone,TotalAmount,DiscountAmount,VoucherID,VoucherCode,CreatedAtUtc,ExpiresAtUtc)
   SELECT orderKey,holdKey,UserId,sessionKey,scheduleKey,'PENDING_LOCAL',Fullname,Email,Phone,amountValue-discountValue,discountValue,couponKey,NULLIF(p_VoucherCode,''),LocalWeb_UtcNow(),deadline FROM LocalCustomers WHERE UserId=customerKey;
  INSERT INTO LocalWebOrderSeats SELECT orderKey,SeatId,ScheduleId,SeatName,ItemId,Price FROM LocalWebHoldSeats WHERE HoldId=holdKey AND Selected;
  IF couponKey IS NOT NULL THEN
   INSERT INTO LocalWebVoucherUsage(VoucherID,OrderId,UserId,DiscountAmount,ReservedDay,State,ReservedAtUtc,ExpiresAtUtc)
    VALUES(couponKey,orderKey,customerKey,discountValue,DATE(LocalWeb_UtcNow()+INTERVAL 7 HOUR),'RESERVED',LocalWeb_UtcNow(),deadline);
  END IF;
 ELSEIF p_Operation='CANCEL' THEN
  UPDATE LocalWebOrders SET Status='CANCELED',Revision=Revision+1 WHERE OrderId=orderKey;
 ELSE
  SET amountValue=amountValue-(SELECT DiscountAmount FROM LocalWebOrders WHERE OrderId=orderKey);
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
DROP PROCEDURE LocalWeb_Order_Execute$$
CREATE PROCEDURE LocalWeb_Order_Execute(IN p_Operation VARCHAR(10),IN p_UserId INT,IN p_SessionId CHAR(36),IN p_TargetId CHAR(36),
 IN p_RequestId CHAR(36),IN p_Revision BIGINT,IN p_ActorId INT,IN p_Actor VARCHAR(50),IN p_Amount BIGINT,IN p_Reference VARCHAR(100),IN p_Reason VARCHAR(255),
 OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
BEGIN
 CALL LocalWeb_Order_ExecuteVoucher(p_Operation,p_UserId,p_SessionId,p_TargetId,p_RequestId,p_Revision,p_ActorId,p_Actor,p_Amount,p_Reference,p_Reason,NULL,p_HttpStatus,p_ResponseCode,p_ResponseMessage);
END$$
CREATE PROCEDURE LocalWeb_Order_CreateVoucherOrder(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_HoldId CHAR(36),IN p_RequestId CHAR(36),IN p_Revision BIGINT,IN p_VoucherCode VARCHAR(50),OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
BEGIN
 CALL LocalWeb_Order_ExecuteVoucher('CREATE',p_UserId,p_SessionId,p_HoldId,p_RequestId,p_Revision,0,NULL,NULL,NULL,NULL,p_VoucherCode,p_HttpStatus,p_ResponseCode,p_ResponseMessage);
END$$
DROP FUNCTION LocalWeb_OrderJson$$
CREATE FUNCTION LocalWeb_OrderJson(orderKey CHAR(36),withQR BOOLEAN) RETURNS JSON READS SQL DATA
BEGIN
 RETURN (SELECT JSON_OBJECT('OrderId',o.OrderId,'HoldId',o.HoldId,'ScheduleId',o.ScheduleId,'Status',o.Status,'Source',o.Source,
  'Revision',o.Revision,'CustomerName',o.CustomerName,'TotalAmount',o.TotalAmount,'SubtotalAmount',o.SubtotalAmount,'DiscountAmount',o.DiscountAmount,'VoucherCode',o.VoucherCode,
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
DROP PROCEDURE LocalWeb_Vnpay_CreateAttempt$$
CREATE PROCEDURE LocalWeb_Vnpay_CreateAttempt(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_OrderId CHAR(36),
 IN p_RequestId CHAR(36),IN p_Revision BIGINT,OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexKey INT; DECLARE scheduleKey INT; DECLARE holdKey CHAR(36); DECLARE sessionKey CHAR(36); DECLARE ownerKey INT;
 DECLARE amountValue BIGINT; DECLARE revisionValue BIGINT; DECLARE deadline DATETIME(6); DECLARE holdDeadline DATETIME(6);
 DECLARE orderState VARCHAR(24); DECLARE holdState VARCHAR(12); DECLARE seatCount INT; DECLARE leaseCount INT;
 DECLARE attemptKey CHAR(36); DECLARE oldHash CHAR(64); DECLARE requestHash CHAR(64); DECLARE responseJson JSON;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 SET p_HttpStatus=400,p_ResponseCode=-600,p_ResponseMessage='Invalid VNPAY offline request';
 IF p_OrderId IS NULL OR NOT IS_UUID(p_OrderId) OR p_RequestId IS NULL OR NOT IS_UUID(p_RequestId) OR p_Revision IS NULL OR p_Revision<=0 THEN LEAVE main; END IF;
 START TRANSACTION;
 SELECT ID INTO mutexKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 SELECT UserId INTO mutexKey FROM LocalCustomers WHERE UserId=p_UserId FOR UPDATE;
 SELECT SessionId INTO sessionKey FROM LocalCustomerSessions WHERE SessionId=p_SessionId FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM LocalCustomers c JOIN LocalCustomerSessions s ON s.UserId=c.UserId WHERE c.UserId=p_UserId
  AND s.SessionId=p_SessionId AND c.UserStatus=1 AND NOT c.IsDeleted AND s.RevokedAt IS NULL AND s.ExpiresAt>LocalWeb_UtcNow()) THEN
  ROLLBACK; SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Invalid local session'; LEAVE main;
 END IF;
 SELECT HoldId,ScheduleId,UserId INTO holdKey,scheduleKey,ownerKey FROM LocalWebOrders WHERE OrderId=p_OrderId;
 IF ownerKey IS NULL OR ownerKey<>p_UserId THEN
  ROLLBACK; SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Order not found'; LEAVE main;
 END IF;
 SELECT ScheduleId INTO mutexKey FROM LocalScheduleSnapshots WHERE ScheduleId=scheduleKey FOR UPDATE;
 SELECT Status,ExpiresAtUtc INTO holdState,holdDeadline FROM LocalWebHolds WHERE HoldId=holdKey FOR UPDATE;
 SELECT TotalAmount,Revision,ExpiresAtUtc,Status,SessionId INTO amountValue,revisionValue,deadline,orderState,sessionKey
  FROM LocalWebOrders WHERE OrderId=p_OrderId FOR UPDATE;
 SET requestHash=SHA2(CAST(JSON_ARRAY(p_OrderId,p_Revision) AS CHAR),256);
 SELECT AttemptId,PayloadHash INTO attemptKey,oldHash FROM LocalWebVnpayAttempts WHERE UserId=p_UserId AND RequestId=p_RequestId FOR UPDATE;
 IF attemptKey IS NOT NULL THEN
  IF BINARY oldHash<>BINARY requestHash THEN ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Request key conflict'; LEAVE main; END IF;
  SET responseJson=LocalWeb_Vnpay_AttemptJson(attemptKey);
  COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT responseJson AS ResultJson; LEAVE main;
 END IF;
 IF EXISTS(SELECT 1 FROM LocalWebVnpayAttempts WHERE OrderId=p_OrderId) THEN
  ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Attempt already exists; reload'; LEAVE main;
 END IF;
 IF orderState<>'PENDING_LOCAL' OR revisionValue<>p_Revision OR deadline<=LocalWeb_UtcNow() OR holdState<>'ACTIVE' OR deadline<>holdDeadline THEN
  ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Order or hold changed'; LEAVE main;
 END IF;
 IF amountValue<=0 OR amountValue>9999999999 THEN
  ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Amount outside offline VNPAY range'; LEAVE main;
 END IF;
 SELECT COUNT(*) INTO seatCount FROM LocalWebOrderSeats WHERE OrderId=p_OrderId;
 SELECT COUNT(*) INTO leaseCount FROM LocalWebOrderSeats os JOIN LocalWebHoldSeats hs ON hs.HoldId=holdKey AND hs.SeatId=os.SeatId AND hs.Selected
  JOIN LocalWebSeatLeases l ON l.HoldId=holdKey AND l.ScheduleId=os.ScheduleId AND l.SeatId=os.SeatId
  JOIN ShowSeats ss ON ss.ScheduleId=os.ScheduleId AND ss.SeatId=os.SeatId
  WHERE os.OrderId=p_OrderId AND ss.Status='HELD' AND ss.LockedBy=CONCAT('local-web:',holdKey) AND hs.Price=os.Price;
 IF seatCount=0 OR leaseCount<>seatCount OR amountValue<>((SELECT SUM(Price) FROM LocalWebOrderSeats WHERE OrderId=p_OrderId)-(SELECT DiscountAmount FROM LocalWebOrders WHERE OrderId=p_OrderId))
  OR NOT EXISTS(SELECT 1 FROM LocalPublicScheduleRows WHERE ScheduleId=scheduleKey AND Status='OPEN_SALE')
  OR NOT EXISTS(SELECT 1 FROM LocalCustomers c JOIN LocalCustomerSessions s ON s.UserId=c.UserId WHERE c.UserId=ownerKey AND c.MaxTicketPerOrder>=seatCount
   AND s.SessionId=sessionKey AND s.RevokedAt IS NULL AND s.ExpiresAt>LocalWeb_UtcNow()) THEN
  ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Sale session or seats changed'; LEAVE main;
 END IF;
 SET attemptKey=UUID();
 INSERT INTO LocalWebVnpayAttempts(AttemptId,OrderId,UserId,RequestId,PayloadHash,TxnRef,AmountVnd,OrderRevision,CreatedAtUtc,ExpiresAtUtc)
  VALUES(attemptKey,p_OrderId,p_UserId,p_RequestId,requestHash,CONCAT('LVO',HEX(RANDOM_BYTES(16))),amountValue,revisionValue,LocalWeb_UtcNow(),deadline);
 SET responseJson=LocalWeb_Vnpay_AttemptJson(attemptKey);
 COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT responseJson AS ResultJson;
END$$
DROP PROCEDURE LocalWeb_Vnpay_CreateAutoAttempt$$
CREATE PROCEDURE LocalWeb_Vnpay_CreateAutoAttempt(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_OrderId CHAR(36),
 IN p_RequestId CHAR(36),IN p_Revision BIGINT,OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexKey INT; DECLARE scheduleKey INT; DECLARE holdKey CHAR(36); DECLARE sessionKey CHAR(36); DECLARE ownerKey INT;
 DECLARE amountValue BIGINT; DECLARE revisionValue BIGINT; DECLARE deadline DATETIME(6); DECLARE holdDeadline DATETIME(6);
 DECLARE orderState VARCHAR(24); DECLARE holdState VARCHAR(12); DECLARE seatCount INT; DECLARE leaseCount INT;
 DECLARE attemptKey CHAR(36); DECLARE oldHash CHAR(64); DECLARE requestHash CHAR(64); DECLARE responseJson JSON;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 SET p_HttpStatus=400,p_ResponseCode=-600,p_ResponseMessage='Invalid VNPAY offline request';
 IF p_OrderId IS NULL OR NOT IS_UUID(p_OrderId) OR p_RequestId IS NULL OR NOT IS_UUID(p_RequestId) OR p_Revision IS NULL OR p_Revision<=0 THEN LEAVE main; END IF;
 START TRANSACTION;
 SELECT ID INTO mutexKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 SELECT UserId INTO mutexKey FROM LocalCustomers WHERE UserId=p_UserId FOR UPDATE;
 SELECT SessionId INTO sessionKey FROM LocalCustomerSessions WHERE SessionId=p_SessionId FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM LocalCustomers c JOIN LocalCustomerSessions s ON s.UserId=c.UserId WHERE c.UserId=p_UserId
  AND s.SessionId=p_SessionId AND c.UserStatus=1 AND NOT c.IsDeleted AND s.RevokedAt IS NULL AND s.ExpiresAt>LocalWeb_UtcNow()) THEN
  ROLLBACK; SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Invalid local session'; LEAVE main;
 END IF;
 SELECT HoldId,ScheduleId,UserId INTO holdKey,scheduleKey,ownerKey FROM LocalWebOrders WHERE OrderId=p_OrderId;
 IF ownerKey IS NULL OR ownerKey<>p_UserId THEN
  ROLLBACK; SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Order not found'; LEAVE main;
 END IF;
 SELECT ScheduleId INTO mutexKey FROM LocalScheduleSnapshots WHERE ScheduleId=scheduleKey FOR UPDATE;
 SELECT Status,ExpiresAtUtc INTO holdState,holdDeadline FROM LocalWebHolds WHERE HoldId=holdKey FOR UPDATE;
 SELECT TotalAmount,Revision,ExpiresAtUtc,Status,SessionId INTO amountValue,revisionValue,deadline,orderState,sessionKey
  FROM LocalWebOrders WHERE OrderId=p_OrderId FOR UPDATE;
 SET requestHash=SHA2(CAST(JSON_ARRAY(p_OrderId,p_Revision) AS CHAR),256);
 SELECT AttemptId,PayloadHash INTO attemptKey,oldHash FROM LocalWebVnpayAttempts WHERE UserId=p_UserId AND RequestId=p_RequestId FOR UPDATE;
 IF attemptKey IS NOT NULL THEN
  IF BINARY oldHash<>BINARY requestHash THEN ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Request key conflict'; LEAVE main; END IF;
  SET responseJson=LocalWeb_Vnpay_AttemptJson(attemptKey);
  COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT responseJson AS ResultJson; LEAVE main;
 END IF;
 IF EXISTS(SELECT 1 FROM LocalWebVnpayAttempts WHERE OrderId=p_OrderId) THEN
  ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Attempt already exists; reload'; LEAVE main;
 END IF;
 IF orderState<>'PENDING_LOCAL' OR revisionValue<>p_Revision OR deadline<=LocalWeb_UtcNow() OR holdState<>'ACTIVE' OR deadline<>holdDeadline THEN
  ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Order or hold changed'; LEAVE main;
 END IF;
 IF amountValue<=0 OR amountValue>9999999999 THEN
  ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Amount outside offline VNPAY range'; LEAVE main;
 END IF;
 SELECT COUNT(*) INTO seatCount FROM LocalWebOrderSeats WHERE OrderId=p_OrderId;
 SELECT COUNT(*) INTO leaseCount FROM LocalWebOrderSeats os JOIN LocalWebHoldSeats hs ON hs.HoldId=holdKey AND hs.SeatId=os.SeatId AND hs.Selected
  JOIN LocalWebSeatLeases l ON l.HoldId=holdKey AND l.ScheduleId=os.ScheduleId AND l.SeatId=os.SeatId
  JOIN ShowSeats ss ON ss.ScheduleId=os.ScheduleId AND ss.SeatId=os.SeatId
  WHERE os.OrderId=p_OrderId AND ss.Status='HELD' AND ss.LockedBy=CONCAT('local-web:',holdKey) AND hs.Price=os.Price;
 IF seatCount=0 OR leaseCount<>seatCount OR amountValue<>((SELECT SUM(Price) FROM LocalWebOrderSeats WHERE OrderId=p_OrderId)-(SELECT DiscountAmount FROM LocalWebOrders WHERE OrderId=p_OrderId))
  OR NOT EXISTS(SELECT 1 FROM LocalPublicScheduleRows WHERE ScheduleId=scheduleKey AND Status='OPEN_SALE')
  OR NOT EXISTS(SELECT 1 FROM LocalCustomers c JOIN LocalCustomerSessions s ON s.UserId=c.UserId WHERE c.UserId=ownerKey AND c.MaxTicketPerOrder>=seatCount
   AND s.SessionId=sessionKey AND s.RevokedAt IS NULL AND s.ExpiresAt>LocalWeb_UtcNow()) THEN
  ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Sale session or seats changed'; LEAVE main;
 END IF;
 SET attemptKey=UUID();
 INSERT INTO LocalWebVnpayAttempts(AttemptId,OrderId,UserId,RequestId,PayloadHash,TxnRef,AmountVnd,OrderRevision,CreatedAtUtc,ExpiresAtUtc,AutoIssueEnabled)
  VALUES(attemptKey,p_OrderId,p_UserId,p_RequestId,requestHash,CONCAT('LVO',HEX(RANDOM_BYTES(16))),amountValue,revisionValue,LocalWeb_UtcNow(),deadline,TRUE);
 SET responseJson=LocalWeb_Vnpay_AttemptJson(attemptKey);
 COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT responseJson AS ResultJson;
END$$
DROP PROCEDURE LocalWeb_Vnpay_RecordReceiptAndIssue$$
CREATE PROCEDURE LocalWeb_Vnpay_RecordReceiptAndIssue(IN p_TxnRef VARCHAR(100),IN p_TmnCode VARCHAR(8),IN p_AmountMinor BIGINT,
 IN p_TransactionNo VARCHAR(15),IN p_ResponseCode CHAR(2),IN p_TransactionStatus CHAR(2),IN p_PayloadHash CHAR(64),IN p_PayDateUtc DATETIME(6),
 OUT p_RspCode CHAR(2),OUT p_Message VARCHAR(255))
main: BEGIN
 DECLARE mutexKey INT; DECLARE customerKey INT; DECLARE scheduleKey INT; DECLARE orderKey CHAR(36); DECLARE holdKey CHAR(36);
 DECLARE sessionKey CHAR(36); DECLARE seatCount INT; DECLARE leaseCount INT;
 DECLARE attemptKey CHAR(36); DECLARE amountValue BIGINT; DECLARE orderRevision BIGINT; DECLARE revisionValue BIGINT;
 DECLARE deadline DATETIME(6); DECLARE orderState VARCHAR(24); DECLARE attemptState VARCHAR(32); DECLARE receiptCount INT;
 DECLARE dispositionValue VARCHAR(32); DECLARE isSuccess BOOLEAN; DECLARE isConflict BOOLEAN DEFAULT FALSE;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_RspCode='99',p_Message='Offline dependency failure'; END;
 SET p_RspCode='97',p_Message='Invalid offline notification';
 IF p_TmnCode IS NULL OR BINARY p_TmnCode<>BINARY 'OFFLINE1' OR p_TxnRef IS NULL OR NOT REGEXP_LIKE(p_TxnRef,'^[A-Za-z0-9]{1,100}$','c')
  OR p_TransactionNo IS NULL OR NOT REGEXP_LIKE(p_TransactionNo,'^[0-9]{1,15}$','c')
  OR p_ResponseCode IS NULL OR NOT REGEXP_LIKE(p_ResponseCode,'^[0-9]{2}$','c')
  OR p_TransactionStatus IS NULL OR NOT REGEXP_LIKE(p_TransactionStatus,'^[0-9]{2}$','c')
  OR p_PayloadHash IS NULL OR NOT REGEXP_LIKE(p_PayloadHash,'^[0-9A-Fa-f]{64}$','c') THEN LEAVE main; END IF;
 SET isSuccess=p_ResponseCode='00' AND p_TransactionStatus='00';
 IF isSuccess AND CAST(p_TransactionNo AS UNSIGNED)=0 THEN LEAVE main; END IF;
 -- Existing attempts retain receipt-only behavior, even after this feature is enabled.
 IF NOT EXISTS(SELECT 1 FROM LocalWebVnpayAttempts WHERE BINARY TxnRef=BINARY p_TxnRef AND AutoIssueEnabled) THEN
  CALL LocalWeb_Vnpay_RecordReceipt(p_TxnRef,p_TmnCode,p_AmountMinor,p_TransactionNo,p_ResponseCode,p_TransactionStatus,p_PayloadHash,p_PayDateUtc,p_RspCode,p_Message);
  LEAVE main;
 END IF;
 START TRANSACTION;
 SELECT ID INTO mutexKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 SELECT a.AttemptId,o.OrderId,o.UserId,o.ScheduleId,o.HoldId,o.SessionId INTO attemptKey,orderKey,customerKey,scheduleKey,holdKey,sessionKey
  FROM LocalWebVnpayAttempts a JOIN LocalWebOrders o ON o.OrderId=a.OrderId WHERE BINARY a.TxnRef=BINARY p_TxnRef;
 IF attemptKey IS NULL THEN ROLLBACK; SET p_RspCode='01',p_Message='Offline attempt not found'; LEAVE main; END IF;
 SELECT UserId INTO mutexKey FROM LocalCustomers WHERE UserId=customerKey FOR UPDATE;
 SELECT SessionId INTO sessionKey FROM LocalCustomerSessions WHERE SessionId=sessionKey FOR UPDATE;
 SELECT ScheduleId INTO mutexKey FROM ShowSchedules WHERE ScheduleId=scheduleKey FOR UPDATE;
 SELECT ScheduleId INTO mutexKey FROM LocalScheduleSnapshots WHERE ScheduleId=scheduleKey FOR UPDATE;
 SELECT ScheduleId INTO mutexKey FROM LocalWebHolds WHERE HoldId=holdKey FOR UPDATE;
 SELECT Status,Revision INTO orderState,revisionValue FROM LocalWebOrders WHERE OrderId=orderKey FOR UPDATE;
 SELECT AmountVnd,OrderRevision,ExpiresAtUtc,State INTO amountValue,orderRevision,deadline,attemptState
  FROM LocalWebVnpayAttempts WHERE AttemptId=attemptKey FOR UPDATE;
 IF p_AmountMinor IS NULL OR p_AmountMinor<>amountValue*100 THEN ROLLBACK; SET p_RspCode='04',p_Message='Invalid amount'; LEAVE main; END IF;
 IF EXISTS(SELECT 1 FROM LocalWebVnpayReceipts WHERE AttemptId=attemptKey AND BINARY PayloadHash=BINARY UPPER(p_PayloadHash)) THEN
  COMMIT; SET p_RspCode='02',p_Message='Offline receipt already recorded'; LEAVE main;
 END IF;
 SELECT COUNT(*) INTO receiptCount FROM LocalWebVnpayReceipts WHERE AttemptId=attemptKey;
 SET isConflict=receiptCount>0 OR (isSuccess AND EXISTS(SELECT 1 FROM LocalWebVnpayAttempts
  WHERE AttemptId<>attemptKey AND GatewayTransactionNo=p_TransactionNo));
 SELECT COUNT(*) INTO seatCount FROM LocalWebOrderSeats WHERE OrderId=orderKey;
 SELECT COUNT(*) INTO leaseCount FROM LocalWebOrderSeats os JOIN LocalWebHoldSeats hs ON hs.HoldId=holdKey AND hs.SeatId=os.SeatId AND hs.Selected
  JOIN LocalWebSeatLeases l ON l.HoldId=holdKey AND l.ScheduleId=os.ScheduleId AND l.SeatId=os.SeatId
  JOIN ShowSeats ss ON ss.ScheduleId=os.ScheduleId AND ss.SeatId=os.SeatId
  WHERE os.OrderId=orderKey AND ss.Status='HELD' AND ss.LockedBy=CONCAT('local-web:',holdKey) AND hs.Price=os.Price;
 IF isConflict OR seatCount=0 OR seatCount<>leaseCount
  OR seatCount<>(SELECT COUNT(*) FROM LocalWebHoldSeats WHERE HoldId=holdKey AND Selected)
  OR seatCount<>(SELECT COUNT(*) FROM LocalWebSeatLeases WHERE HoldId=holdKey)
  OR amountValue<>((SELECT SUM(Price) FROM LocalWebOrderSeats WHERE OrderId=orderKey)-(SELECT DiscountAmount FROM LocalWebOrders WHERE OrderId=orderKey))
  OR amountValue<>(SELECT TotalAmount FROM LocalWebOrders WHERE OrderId=orderKey)
  OR NOT EXISTS(SELECT 1 FROM LocalCustomers WHERE UserId=customerKey AND MaxTicketPerOrder>=seatCount)
  OR attemptState='REVIEW_OFFLINE'  OR orderState<>'PENDING_LOCAL' OR revisionValue<>orderRevision OR deadline<=LocalWeb_UtcNow()
  OR NOT EXISTS(SELECT 1 FROM LocalWebHolds WHERE HoldId=holdKey AND Status='ACTIVE' AND ExpiresAtUtc=deadline)
  OR NOT EXISTS(SELECT 1 FROM LocalPublicScheduleRows WHERE ScheduleId=scheduleKey AND Status='OPEN_SALE')
  OR EXISTS(SELECT 1 FROM LocalWebOrderSeats os WHERE os.OrderId=orderKey AND NOT EXISTS(
   SELECT 1 FROM LocalWebSeatLeases l JOIN ShowSeats ss ON ss.ScheduleId=l.ScheduleId AND ss.SeatId=l.SeatId
   WHERE l.HoldId=holdKey AND l.ScheduleId=os.ScheduleId AND l.SeatId=os.SeatId AND ss.Status='HELD' AND ss.LockedBy=CONCAT('local-web:',holdKey)))
  OR NOT EXISTS(SELECT 1 FROM LocalWebOrders o JOIN LocalCustomerSessions s ON s.SessionId=o.SessionId JOIN LocalCustomers c ON c.UserId=o.UserId
   WHERE o.OrderId=orderKey AND c.UserStatus=1 AND NOT c.IsDeleted AND s.RevokedAt IS NULL AND s.ExpiresAt>LocalWeb_UtcNow()) THEN
  SET dispositionValue='REVIEW_OFFLINE';
 ELSE
  SET dispositionValue=IF(isSuccess,'VERIFIED_OFFLINE','NOT_SUCCESSFUL_OFFLINE');
 END IF;
 INSERT INTO LocalWebVnpayReceipts(AttemptId,PayloadHash,AmountMinor,TransactionNo,ResponseCode,TransactionStatus,PayDateUtc,ReceivedAtUtc,Disposition)
  VALUES(attemptKey,UPPER(p_PayloadHash),p_AmountMinor,p_TransactionNo,p_ResponseCode,p_TransactionStatus,p_PayDateUtc,LocalWeb_UtcNow(),dispositionValue);
 IF dispositionValue='VERIFIED_OFFLINE' THEN
  INSERT INTO LocalScheduleTransactions(TransactionKey,ScheduleId,TransactionKind) VALUES(orderKey,scheduleKey,'ORDER');
  UPDATE ShowSeats ss JOIN LocalWebSeatLeases l ON l.ScheduleId=ss.ScheduleId AND l.SeatId=ss.SeatId
   SET ss.Status='SOLD',ss.LockedBy=NULL,ss.LockReason=NULL,ss.LockedAt=NULL
   WHERE l.HoldId=holdKey AND ss.Status='HELD' AND ss.LockedBy=CONCAT('local-web:',holdKey);
  IF ROW_COUNT()<>seatCount OR deadline<=LocalWeb_UtcNow() THEN
   SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Offline issuance stock or deadline changed';
  END IF;
  UPDATE LocalWebOrders SET Status='CONFIRMED_LOCAL',Source='VNPAY_OFFLINE_AUTO',Revision=Revision+1,
   ConfirmedAtUtc=LocalWeb_UtcNow(),ConfirmedBy='system:vnpay-offline',ReferenceCode=p_TransactionNo,
   Reason='Signed offline callback; no money collected' WHERE OrderId=orderKey;
  INSERT INTO LocalWebTickets(TicketId,OrderId,SeatId,TicketCode,QRCode,IssuedAtUtc)
   SELECT UUID(),orderKey,SeatId,CONCAT('LW-',HEX(RANDOM_BYTES(16))),CONCAT('LW1-',HEX(RANDOM_BYTES(20))),LocalWeb_UtcNow()
   FROM LocalWebOrderSeats WHERE OrderId=orderKey;
  DELETE FROM LocalWebSeatLeases WHERE HoldId=holdKey;
  UPDATE LocalWebHoldSeats SET Selected=FALSE,ReleasedAtUtc=LocalWeb_UtcNow() WHERE HoldId=holdKey AND Selected;
  UPDATE LocalWebHolds SET Status='RELEASED',ClosedAtUtc=LocalWeb_UtcNow(),Revision=Revision+1 WHERE HoldId=holdKey;
  INSERT INTO LocalWebOrderActions(OrderId,Action,Actor,Reason,ReferenceCode,CreatedAtUtc)
   VALUES(orderKey,'AUTO_CONFIRM','system:vnpay-offline','Signed offline callback; no money collected',p_TransactionNo,LocalWeb_UtcNow());
 END IF;
 -- Later conflicting notifications remain in receipt history; issued tickets and binding are immutable.
 IF orderState<>'CONFIRMED_LOCAL' THEN
  UPDATE LocalWebVnpayAttempts SET State=dispositionValue,
   GatewayTransactionNo=IF(dispositionValue='VERIFIED_OFFLINE',p_TransactionNo,GatewayTransactionNo) WHERE AttemptId=attemptKey;
 END IF;
 COMMIT;
 SET p_RspCode=IF(isConflict,'99','00'),p_Message=IF(isConflict,'Offline conflict recorded for review','Offline receipt recorded');
END$$
DELIMITER ;
INSERT INTO SchemaVersions(Version,Description) VALUES('30','Atomic local voucher order creation and manual/offline confirmation');
