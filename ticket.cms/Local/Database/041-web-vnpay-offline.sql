USE ticket_local;
-- Approved local preparation only: these routines never update orders, seats or tickets.
CREATE TABLE LocalWebVnpayAttempts(
 AttemptId CHAR(36) CHARACTER SET ascii PRIMARY KEY,OrderId CHAR(36) CHARACTER SET ascii NOT NULL UNIQUE,
 UserId INT NOT NULL,RequestId CHAR(36) CHARACTER SET ascii NOT NULL,PayloadHash CHAR(64) CHARACTER SET ascii NOT NULL,
 Mode VARCHAR(20) NOT NULL DEFAULT 'VNPAY_OFFLINE',MerchantCode CHAR(8) CHARACTER SET ascii NOT NULL DEFAULT 'OFFLINE1',
 TxnRef VARCHAR(100) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
 AmountVnd BIGINT NOT NULL,OrderRevision BIGINT NOT NULL,State VARCHAR(32) NOT NULL DEFAULT 'CREATED_OFFLINE',
 CreatedAtUtc DATETIME(6) NOT NULL,ExpiresAtUtc DATETIME(6) NOT NULL,
 GatewayTransactionNo VARCHAR(15) CHARACTER SET ascii COLLATE ascii_bin NULL,
 UNIQUE KEY UX_VnpayRequest(UserId,RequestId),UNIQUE KEY UX_VnpayReference(Mode,MerchantCode,TxnRef),
 UNIQUE KEY UX_VnpayTransaction(Mode,MerchantCode,GatewayTransactionNo),
 FOREIGN KEY(OrderId) REFERENCES LocalWebOrders(OrderId),FOREIGN KEY(UserId) REFERENCES LocalCustomers(UserId),
 CHECK(Mode='VNPAY_OFFLINE'),CHECK(MerchantCode='OFFLINE1'),CHECK(AmountVnd>0 AND AmountVnd<=9999999999),
 CHECK(OrderRevision>0),CHECK(ExpiresAtUtc>CreatedAtUtc),
 CHECK(State IN ('CREATED_OFFLINE','VERIFIED_OFFLINE','NOT_SUCCESSFUL_OFFLINE','REVIEW_OFFLINE'))) ENGINE=InnoDB;
CREATE TABLE LocalWebVnpayReceipts(
 ReceiptId BIGINT AUTO_INCREMENT PRIMARY KEY,AttemptId CHAR(36) CHARACTER SET ascii NOT NULL,
 PayloadHash CHAR(64) CHARACTER SET ascii NOT NULL,AmountMinor BIGINT NOT NULL,
 TransactionNo VARCHAR(15) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,ResponseCode CHAR(2) CHARACTER SET ascii NOT NULL,
 TransactionStatus CHAR(2) CHARACTER SET ascii NOT NULL,PayDateUtc DATETIME(6) NULL,ReceivedAtUtc DATETIME(6) NOT NULL,
 Disposition VARCHAR(32) NOT NULL,
 UNIQUE KEY UX_VnpayReceipt(AttemptId,PayloadHash),FOREIGN KEY(AttemptId) REFERENCES LocalWebVnpayAttempts(AttemptId),
 CHECK(Disposition IN ('VERIFIED_OFFLINE','NOT_SUCCESSFUL_OFFLINE','REVIEW_OFFLINE'))) ENGINE=InnoDB;
DELIMITER $$
CREATE FUNCTION LocalWeb_Vnpay_AttemptJson(attemptKey CHAR(36)) RETURNS JSON READS SQL DATA
BEGIN
 RETURN (SELECT JSON_OBJECT('AttemptId',a.AttemptId,'OrderId',a.OrderId,'Mode',a.Mode,'TxnRef',a.TxnRef,
  'AmountVnd',a.AmountVnd,'OrderRevision',a.OrderRevision,'State',a.State,'OrderStatus',o.Status,
  'CreatedAtUtc',DATE_FORMAT(a.CreatedAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ'),
  'ExpiresAtUtc',DATE_FORMAT(a.ExpiresAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ'),
  'ServerUtc',DATE_FORMAT(LocalWeb_UtcNow(),'%Y-%m-%dT%H:%i:%s.%fZ'),
  'IsExpired',CAST(IF(a.ExpiresAtUtc<=LocalWeb_UtcNow(),'true','false') AS JSON),
  'CanPrepare',CAST(IF(a.State='CREATED_OFFLINE' AND o.Status='PENDING_LOCAL' AND o.Revision=a.OrderRevision
   AND a.ExpiresAtUtc>LocalWeb_UtcNow() AND o.ExpiresAtUtc=a.ExpiresAtUtc
   AND EXISTS(SELECT 1 FROM LocalWebHolds h WHERE h.HoldId=o.HoldId AND h.Status='ACTIVE' AND h.ExpiresAtUtc=a.ExpiresAtUtc)
   AND EXISTS(SELECT 1 FROM LocalCustomers c JOIN LocalCustomerSessions s ON s.UserId=c.UserId WHERE c.UserId=o.UserId AND s.SessionId=o.SessionId
    AND c.UserStatus=1 AND NOT c.IsDeleted AND s.RevokedAt IS NULL AND s.ExpiresAt>LocalWeb_UtcNow())
   AND EXISTS(SELECT 1 FROM LocalPublicScheduleRows s WHERE s.ScheduleId=o.ScheduleId AND s.Status='OPEN_SALE'),'true','false') AS JSON),
  'GatewayTransactionNo',a.GatewayTransactionNo,'ReceiptCount',(SELECT COUNT(*) FROM LocalWebVnpayReceipts r WHERE r.AttemptId=a.AttemptId),
  'Receipts',COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('ReceiptId',r.ReceiptId,'TransactionNo',r.TransactionNo,
   'ResponseCode',r.ResponseCode,'TransactionStatus',r.TransactionStatus,'Disposition',r.Disposition,
   'PayDateUtc',DATE_FORMAT(r.PayDateUtc,'%Y-%m-%dT%H:%i:%s.%fZ'),
   'ReceivedAtUtc',DATE_FORMAT(r.ReceivedAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ')))
   FROM (SELECT * FROM LocalWebVnpayReceipts WHERE AttemptId=attemptKey ORDER BY ReceiptId DESC LIMIT 20) r),JSON_ARRAY()))
  FROM LocalWebVnpayAttempts a JOIN LocalWebOrders o ON o.OrderId=a.OrderId WHERE a.AttemptId=attemptKey);
END$$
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
 IF seatCount=0 OR leaseCount<>seatCount OR amountValue<>(SELECT SUM(Price) FROM LocalWebOrderSeats WHERE OrderId=p_OrderId)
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
CREATE PROCEDURE LocalWeb_Vnpay_RecordReceipt(IN p_TxnRef VARCHAR(100),IN p_TmnCode VARCHAR(8),IN p_AmountMinor BIGINT,
 IN p_TransactionNo VARCHAR(15),IN p_ResponseCode CHAR(2),IN p_TransactionStatus CHAR(2),IN p_PayloadHash CHAR(64),IN p_PayDateUtc DATETIME(6),
 OUT p_RspCode CHAR(2),OUT p_Message VARCHAR(255))
main: BEGIN
 DECLARE mutexKey INT; DECLARE customerKey INT; DECLARE scheduleKey INT; DECLARE orderKey CHAR(36); DECLARE holdKey CHAR(36);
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
 START TRANSACTION;
 SELECT ID INTO mutexKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 SELECT a.AttemptId,o.OrderId,o.UserId,o.ScheduleId,o.HoldId INTO attemptKey,orderKey,customerKey,scheduleKey,holdKey
  FROM LocalWebVnpayAttempts a JOIN LocalWebOrders o ON o.OrderId=a.OrderId WHERE BINARY a.TxnRef=BINARY p_TxnRef;
 IF attemptKey IS NULL THEN ROLLBACK; SET p_RspCode='01',p_Message='Offline attempt not found'; LEAVE main; END IF;
 SELECT UserId INTO mutexKey FROM LocalCustomers WHERE UserId=customerKey FOR UPDATE;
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
 IF isConflict OR attemptState='REVIEW_OFFLINE' OR orderState<>'PENDING_LOCAL' OR revisionValue<>orderRevision OR deadline<=LocalWeb_UtcNow()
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
 UPDATE LocalWebVnpayAttempts SET State=dispositionValue,
  GatewayTransactionNo=IF(dispositionValue='VERIFIED_OFFLINE',p_TransactionNo,GatewayTransactionNo) WHERE AttemptId=attemptKey;
 COMMIT;
 SET p_RspCode=IF(isConflict,'99','00'),p_Message=IF(isConflict,'Offline conflict recorded for review','Offline receipt recorded');
END$$
CREATE PROCEDURE LocalWeb_Vnpay_GetOwnAttempt(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_OrderId CHAR(36),
 OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexKey INT; DECLARE sessionKey CHAR(36); DECLARE attemptKey CHAR(36); DECLARE responseJson JSON;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 START TRANSACTION;
 SELECT ID INTO mutexKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 SELECT UserId INTO mutexKey FROM LocalCustomers WHERE UserId=p_UserId FOR UPDATE;
 SELECT SessionId INTO sessionKey FROM LocalCustomerSessions WHERE SessionId=p_SessionId FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM LocalCustomers c JOIN LocalCustomerSessions s ON s.UserId=c.UserId WHERE c.UserId=p_UserId
  AND s.SessionId=p_SessionId AND c.UserStatus=1 AND NOT c.IsDeleted AND s.RevokedAt IS NULL AND s.ExpiresAt>LocalWeb_UtcNow()) THEN
  ROLLBACK; SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Invalid local session'; LEAVE main;
 END IF;
 SELECT a.AttemptId INTO attemptKey FROM LocalWebVnpayAttempts a JOIN LocalWebOrders o ON o.OrderId=a.OrderId WHERE o.OrderId=p_OrderId AND o.UserId=p_UserId;
 IF attemptKey IS NULL THEN ROLLBACK; SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Offline attempt not found'; LEAVE main; END IF;
 SET responseJson=LocalWeb_Vnpay_AttemptJson(attemptKey);
 COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT responseJson AS ResultJson;
END$$
CREATE PROCEDURE LocalWeb_Vnpay_GetAdminAttempt(IN p_ActorId INT,IN p_Actor VARCHAR(50),IN p_OrderId CHAR(36),
 OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexKey INT; DECLARE attemptKey CHAR(36); DECLARE responseJson JSON;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 START TRANSACTION;
 SELECT ID INTO mutexKey FROM cms_admin_local.LocalAdminMutex WHERE ID=1 FOR UPDATE;
 SELECT ID INTO mutexKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM cms_admin_local.AdminUsers u JOIN cms_admin_local.LocalRightsJson r ON r.UserID=u.UserID
  JOIN cms_admin_local.AdminFunctions f ON f.FunctionID=r.FunctionID WHERE u.UserID=p_ActorId AND BINARY u.Username=BINARY p_Actor
  AND u.Status AND NOT u.IsLock AND NOT u.IsDeleted AND f.ActionName='TicketManager' AND r.HasAccess) THEN
  ROLLBACK; SET p_HttpStatus=403,p_ResponseCode=-403,p_ResponseMessage='Staff permission required'; LEAVE main;
 END IF;
 SELECT AttemptId INTO attemptKey FROM LocalWebVnpayAttempts WHERE OrderId=p_OrderId;
 IF attemptKey IS NULL THEN ROLLBACK; SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Offline attempt not found'; LEAVE main; END IF;
 SET responseJson=LocalWeb_Vnpay_AttemptJson(attemptKey);
 COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT responseJson AS ResultJson;
END$$
DELIMITER ;
INSERT INTO SchemaVersions(Version,Description) VALUES('24','VNPAY offline attempts and receipts; no order confirmation or ticket issuance');
