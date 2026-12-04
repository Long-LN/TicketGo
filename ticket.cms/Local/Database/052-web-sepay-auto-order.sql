USE ticket_local;
-- The payment-aware core replaces the 047 core behind its existing public wrappers.
-- In live checkout the order, voucher reservation, and bank attempt commit together.
DELIMITER $$
CREATE PROCEDURE LocalWeb_Order_ExecutePayment(IN p_Operation VARCHAR(10),IN p_UserId INT,IN p_SessionId CHAR(36),IN p_TargetId CHAR(36),
 IN p_RequestId CHAR(36),IN p_Revision BIGINT,IN p_ActorId INT,IN p_Actor VARCHAR(50),IN p_Amount BIGINT,IN p_Reference VARCHAR(100),IN p_Reason VARCHAR(255),
 IN p_VoucherCode VARCHAR(50),IN p_AccountId VARCHAR(100),IN p_VaId VARCHAR(100),IN p_Payee VARCHAR(25),
 OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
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
  IF p_Operation='CREATE' AND p_AccountId IS NOT NULL AND NOT EXISTS(
   SELECT 1 FROM LocalWebVietQrAttempts WHERE OrderId=oldOrder AND Mode='SEPAY_LIVE'
    AND AccountId=BINARY p_AccountId AND VirtualAccountId=BINARY p_VaId AND Payee=BINARY p_Payee) THEN
   ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Order belongs to another payment mode or account'; LEAVE main;
  END IF;
  COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT LocalWeb_OrderJson(oldOrder,TRUE) AS ResultJson; LEAVE main;
 END IF;
 SELECT Revision,Status,ExpiresAtUtc INTO holdRevision,holdStatus,deadline FROM LocalWebHolds WHERE HoldId=holdKey FOR UPDATE;
 IF p_Operation='CREATE' THEN
  SELECT OrderId INTO orderKey FROM LocalWebOrders WHERE HoldId=holdKey;
  IF orderKey IS NOT NULL THEN ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Order already exists; open your orders'; LEAVE main; END IF;
 ELSE
  SELECT Status,Revision INTO orderStatus,orderRevision FROM LocalWebOrders WHERE OrderId=orderKey FOR UPDATE;
  IF p_Operation='CONFIRM' AND EXISTS(SELECT 1 FROM LocalWebVietQrAttempts WHERE OrderId=orderKey AND Mode='SEPAY_LIVE') THEN
   ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Order expects a SePay VA credit'; LEAVE main;
  END IF;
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
  IF p_AccountId IS NOT NULL AND amountValue-discountValue<=0 THEN
   ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='SePay requires a positive payable amount'; LEAVE main;
  END IF;
  SET orderKey=UUID();
  INSERT INTO LocalWebOrders(OrderId,HoldId,UserId,SessionId,ScheduleId,Status,CustomerName,Email,Phone,TotalAmount,DiscountAmount,VoucherID,VoucherCode,CreatedAtUtc,ExpiresAtUtc)
   SELECT orderKey,holdKey,UserId,sessionKey,scheduleKey,'PENDING_LOCAL',Fullname,Email,Phone,amountValue-discountValue,discountValue,couponKey,NULLIF(p_VoucherCode,''),LocalWeb_UtcNow(),deadline FROM LocalCustomers WHERE UserId=customerKey;
  INSERT INTO LocalWebOrderSeats SELECT orderKey,SeatId,ScheduleId,SeatName,ItemId,Price FROM LocalWebHoldSeats WHERE HoldId=holdKey AND Selected;
  IF couponKey IS NOT NULL THEN
   INSERT INTO LocalWebVoucherUsage(VoucherID,OrderId,UserId,DiscountAmount,ReservedDay,State,ReservedAtUtc,ExpiresAtUtc)
    VALUES(couponKey,orderKey,customerKey,discountValue,DATE(LocalWeb_UtcNow()+INTERVAL 7 HOUR),'RESERVED',LocalWeb_UtcNow(),deadline);
  END IF;
  IF p_AccountId IS NOT NULL THEN
   INSERT INTO LocalWebVietQrAttempts(OrderId,UserId,RequestId,OrderRevision,AccountId,TransferCode,AmountVnd,CreatedAtUtc,ExpiresAtUtc,Mode,VirtualAccountId,Payee)
    SELECT OrderId,UserId,UUID(),Revision,p_AccountId,CONCAT('SM',HEX(RANDOM_BYTES(8))),TotalAmount,CreatedAtUtc,ExpiresAtUtc,'SEPAY_LIVE',p_VaId,p_Payee
    FROM LocalWebOrders WHERE OrderId=orderKey;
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

DROP PROCEDURE LocalWeb_Order_ExecuteVoucher$$
CREATE PROCEDURE LocalWeb_Order_ExecuteVoucher(IN p_Operation VARCHAR(10),IN p_UserId INT,IN p_SessionId CHAR(36),IN p_TargetId CHAR(36),
 IN p_RequestId CHAR(36),IN p_Revision BIGINT,IN p_ActorId INT,IN p_Actor VARCHAR(50),IN p_Amount BIGINT,IN p_Reference VARCHAR(100),IN p_Reason VARCHAR(255),
 IN p_VoucherCode VARCHAR(50),OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
BEGIN
 CALL LocalWeb_Order_ExecutePayment(p_Operation,p_UserId,p_SessionId,p_TargetId,p_RequestId,p_Revision,p_ActorId,p_Actor,p_Amount,p_Reference,p_Reason,
  p_VoucherCode,NULL,NULL,NULL,p_HttpStatus,p_ResponseCode,p_ResponseMessage);
END$$

CREATE PROCEDURE LocalWeb_Order_CreateSepayOrder(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_HoldId CHAR(36),IN p_RequestId CHAR(36),
 IN p_Revision BIGINT,IN p_VoucherCode VARCHAR(50),IN p_AccountId VARCHAR(100),IN p_VaId VARCHAR(100),IN p_Payee VARCHAR(25),
 OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 IF p_AccountId IS NULL OR NOT REGEXP_LIKE(p_AccountId,'^[A-Za-z0-9_-]{1,100}$','c')
  OR p_VaId IS NULL OR NOT REGEXP_LIKE(p_VaId,'^[A-Za-z0-9_-]{1,100}$','c')
  OR p_Payee IS NULL OR NOT REGEXP_LIKE(p_Payee,'^[A-Z0-9]{6,25}$','c') THEN
  SET p_HttpStatus=400,p_ResponseCode=-600,p_ResponseMessage='Invalid SePay account settings'; LEAVE main;
 END IF;
 CALL LocalWeb_Order_ExecutePayment('CREATE',p_UserId,p_SessionId,p_HoldId,p_RequestId,p_Revision,0,NULL,NULL,NULL,NULL,
  p_VoucherCode,p_AccountId,p_VaId,p_Payee,p_HttpStatus,p_ResponseCode,p_ResponseMessage);
END$$
DELIMITER ;

INSERT INTO SchemaVersions(Version,Description) VALUES('34','Atomic SePay order and VietQR preparation');
