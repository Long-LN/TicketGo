USE ticket_local;

ALTER TABLE LocalWebOrders DROP CHECK CK_WebOrderSource,
 ADD CONSTRAINT CK_WebOrderSource CHECK(Source IN ('LOCAL_MANUAL','VNPAY_OFFLINE_AUTO','VIETQR_FIXTURE_AUTO','SEPAY_LIVE'));

ALTER TABLE LocalWebVietQrAttempts
 MODIFY COLUMN AccountId VARCHAR(100) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
 ADD COLUMN Mode VARCHAR(20) CHARACTER SET ascii COLLATE ascii_bin NOT NULL DEFAULT 'SEPAY_FIXTURE',
 ADD COLUMN VirtualAccountId VARCHAR(100) CHARACTER SET ascii COLLATE ascii_bin NULL,
 ADD COLUMN Payee VARCHAR(25) CHARACTER SET ascii COLLATE ascii_bin NULL,
 ADD KEY IX_VietQrProvider(Mode,AccountId,VirtualAccountId,CreatedAtUtc),
 ADD CONSTRAINT CK_VietQrMode CHECK(
  (Mode='SEPAY_FIXTURE' AND VirtualAccountId IS NULL AND Payee IS NULL)
  OR (Mode='SEPAY_LIVE' AND VirtualAccountId IS NOT NULL AND Payee IS NOT NULL));

SET @receipt_source_check = (SELECT tc.CONSTRAINT_NAME FROM information_schema.TABLE_CONSTRAINTS tc
 JOIN information_schema.CHECK_CONSTRAINTS cc USING(CONSTRAINT_SCHEMA,CONSTRAINT_NAME)
 WHERE tc.CONSTRAINT_SCHEMA=DATABASE() AND tc.TABLE_NAME='LocalWebVietQrReceipts' AND cc.CHECK_CLAUSE LIKE '%SEPAY_FIXTURE%');
SET @drop_check = CONCAT('ALTER TABLE LocalWebVietQrReceipts DROP CHECK `',@receipt_source_check,'`');
PREPARE drop_source_check FROM @drop_check;
EXECUTE drop_source_check;
DEALLOCATE PREPARE drop_source_check;

ALTER TABLE LocalWebVietQrReceipts
 MODIFY COLUMN TransactionId VARCHAR(100) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
 ADD CONSTRAINT CK_VietQrReceiptSource CHECK(Source IN ('SEPAY_FIXTURE','SEPAY_LIVE') AND AmountVnd>0);

CREATE TABLE LocalSepayCursor(
 AccountId VARCHAR(100) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
 VirtualAccountId VARCHAR(100) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
 TransactionId VARCHAR(100) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
 PRIMARY KEY(AccountId,VirtualAccountId)
) ENGINE=InnoDB;

DELIMITER $$
DROP FUNCTION LocalWeb_VietQr_Json$$
CREATE FUNCTION LocalWeb_VietQr_Json(orderKey CHAR(36),includeReceipts BOOLEAN) RETURNS JSON READS SQL DATA
BEGIN
 RETURN (SELECT JSON_OBJECT('Mode',a.Mode,'Payee',a.Payee,'OrderId',o.OrderId,'TransferCode',a.TransferCode,
  'AmountVnd',a.AmountVnd,'OrderStatus',o.Status,
  'ExpiresAtUtc',DATE_FORMAT(a.ExpiresAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ'),
  'CanPay',CAST(IF(LocalWeb_VietQr_Eligible(o.OrderId,a.OrderRevision,a.AmountVnd,a.ExpiresAtUtc),'true','false') AS JSON),
  'State',CASE WHEN (a.Mode='SEPAY_FIXTURE' AND o.Source='VIETQR_FIXTURE_AUTO') OR (a.Mode='SEPAY_LIVE' AND o.Source='SEPAY_LIVE') THEN 'VERIFIED'
   WHEN o.Status<>'PENDING_LOCAL' OR a.ExpiresAtUtc<=LocalWeb_UtcNow() THEN 'CLOSED'
   WHEN EXISTS(SELECT 1 FROM LocalWebVietQrReceipts r WHERE r.OrderId=o.OrderId) THEN 'REVIEW'
   ELSE 'WAITING' END,
  'Receipts',IF(includeReceipts,COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('TransactionId',r.TransactionId,
   'AmountVnd',r.AmountVnd,'Disposition',r.Disposition,'TransferredAtUtc',DATE_FORMAT(r.TransferredAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ')))
   FROM (SELECT TransactionId,AmountVnd,Disposition,TransferredAtUtc FROM LocalWebVietQrReceipts
    WHERE OrderId=orderKey ORDER BY ReceivedAtUtc DESC,TransactionId LIMIT 20) r),JSON_ARRAY()),JSON_ARRAY()))
  FROM LocalWebVietQrAttempts a JOIN LocalWebOrders o ON o.OrderId=a.OrderId WHERE a.OrderId=orderKey);
END$$

CREATE PROCEDURE LocalWeb_VietQr_PrepareCore(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_OrderId CHAR(36),
 IN p_RequestId CHAR(36),IN p_Revision BIGINT,IN p_Mode VARCHAR(20),IN p_AccountId VARCHAR(100),IN p_VaId VARCHAR(100),IN p_Payee VARCHAR(25),OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE lockKey INT; DECLARE ownerKey INT; DECLARE scheduleKey INT; DECLARE holdKey CHAR(36);
 DECLARE previousOrder CHAR(36); DECLARE previousRevision BIGINT; DECLARE previousMode VARCHAR(20);
 DECLARE amountValue BIGINT; DECLARE deadline DATETIME(6); DECLARE nowUtc DATETIME(6); DECLARE result JSON;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 SET p_HttpStatus=400,p_ResponseCode=-600,p_ResponseMessage='Invalid VietQR fixture request';
 IF p_OrderId IS NULL OR NOT IS_UUID(p_OrderId) OR p_RequestId IS NULL OR NOT IS_UUID(p_RequestId)
  OR p_Revision IS NULL OR p_Revision<=0 THEN LEAVE main; END IF;
 START TRANSACTION;
 SELECT ID INTO lockKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 SELECT UserId INTO lockKey FROM LocalCustomers WHERE UserId=p_UserId FOR UPDATE;
 SELECT UserId INTO lockKey FROM LocalCustomerSessions WHERE SessionId=p_SessionId FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM LocalCustomerSessions s JOIN LocalCustomers c ON c.UserId=s.UserId
  WHERE s.SessionId=p_SessionId AND s.UserId=p_UserId AND c.UserStatus=1 AND NOT c.IsDeleted
   AND s.RevokedAt IS NULL AND s.ExpiresAt>LocalWeb_UtcNow()) THEN
  ROLLBACK; SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Invalid local session'; LEAVE main;
 END IF;
 SELECT o.UserId,o.ScheduleId,o.HoldId INTO ownerKey,scheduleKey,holdKey
  FROM LocalWebOrders o WHERE o.OrderId=p_OrderId;
 IF ownerKey IS NULL OR ownerKey<>p_UserId THEN
  ROLLBACK; SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Order not found'; LEAVE main;
 END IF;
 SELECT ScheduleId INTO lockKey FROM ShowSchedules WHERE ScheduleId=scheduleKey FOR UPDATE;
 SELECT ScheduleId INTO lockKey FROM LocalScheduleSnapshots WHERE ScheduleId=scheduleKey FOR UPDATE;
 SELECT ScheduleId INTO lockKey FROM LocalWebHolds WHERE HoldId=holdKey FOR UPDATE;
 SELECT TotalAmount,ExpiresAtUtc INTO amountValue,deadline FROM LocalWebOrders WHERE OrderId=p_OrderId FOR UPDATE;
 SELECT OrderId,OrderRevision,Mode INTO previousOrder,previousRevision,previousMode FROM LocalWebVietQrAttempts
  WHERE UserId=p_UserId AND RequestId=p_RequestId FOR UPDATE;
 IF previousOrder IS NOT NULL THEN
  IF previousOrder<>p_OrderId OR previousRevision<>p_Revision OR previousMode<>p_Mode THEN
   ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Request key conflict'; LEAVE main;
  END IF;
 ELSE
  SET nowUtc=LocalWeb_UtcNow();
  IF deadline<=nowUtc OR NOT LocalWeb_VietQr_Eligible(p_OrderId,p_Revision,amountValue,deadline)
   OR EXISTS(SELECT 1 FROM LocalWebVietQrAttempts WHERE OrderId=p_OrderId)
   OR (p_Mode='SEPAY_LIVE' AND EXISTS(SELECT 1 FROM LocalWebVnpayAttempts WHERE OrderId=p_OrderId AND AutoIssueEnabled)) THEN
   ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Order changed or already prepared'; LEAVE main;
  END IF;
  INSERT INTO LocalWebVietQrAttempts(OrderId,UserId,RequestId,OrderRevision,AccountId,TransferCode,AmountVnd,CreatedAtUtc,ExpiresAtUtc,Mode,VirtualAccountId,Payee)
   VALUES(p_OrderId,p_UserId,p_RequestId,p_Revision,p_AccountId,
    CONCAT('SM',HEX(RANDOM_BYTES(8))),amountValue,nowUtc,deadline,p_Mode,p_VaId,p_Payee);
 END IF;
 SET result=LocalWeb_VietQr_Json(p_OrderId,FALSE);
 COMMIT;
 SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success';
 SELECT result AS ResultJson;
END$$

DROP PROCEDURE LocalWeb_VietQr_Prepare$$
CREATE PROCEDURE LocalWeb_VietQr_Prepare(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_OrderId CHAR(36),
 IN p_RequestId CHAR(36),IN p_Revision BIGINT,OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
BEGIN
 CALL LocalWeb_VietQr_PrepareCore(p_UserId,p_SessionId,p_OrderId,p_RequestId,p_Revision,
  'SEPAY_FIXTURE','a2000000-0000-4000-8000-000000000001',NULL,NULL,p_HttpStatus,p_ResponseCode,p_ResponseMessage);
END$$

CREATE PROCEDURE LocalWeb_VietQr_PrepareLive(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_OrderId CHAR(36),
 IN p_RequestId CHAR(36),IN p_Revision BIGINT,IN p_AccountId VARCHAR(100),IN p_VaId VARCHAR(100),IN p_Payee VARCHAR(25),
 OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
BEGIN
 CALL LocalWeb_VietQr_PrepareCore(p_UserId,p_SessionId,p_OrderId,p_RequestId,p_Revision,
  'SEPAY_LIVE',p_AccountId,p_VaId,p_Payee,p_HttpStatus,p_ResponseCode,p_ResponseMessage);
END$$

CREATE PROCEDURE LocalWeb_VietQr_RecordCore(IN p_Mode VARCHAR(20),IN p_TransferCode CHAR(18),IN p_AccountId VARCHAR(100),
 IN p_VaId VARCHAR(100),IN p_TransactionId VARCHAR(100),IN p_AmountVnd BIGINT,IN p_TransferredAtUtc DATETIME(6))
main: BEGIN
 DECLARE lockKey INT; DECLARE customerKey INT; DECLARE scheduleKey INT; DECLARE seatCount INT;
 DECLARE orderKey CHAR(36); DECLARE holdKey CHAR(36); DECLARE sessionKey CHAR(36);
 DECLARE amountValue BIGINT; DECLARE revisionValue BIGINT; DECLARE deadline DATETIME(6);
 DECLARE preparedAt DATETIME(6); DECLARE nowUtc DATETIME(6); DECLARE dispositionValue VARCHAR(24);
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 IF NULLIF(p_TransactionId,'') IS NULL OR NULLIF(p_AccountId,'') IS NULL
  OR p_TransferCode IS NULL OR p_AmountVnd IS NULL OR p_AmountVnd<=0 OR p_TransferredAtUtc IS NULL THEN LEAVE main; END IF;
 START TRANSACTION;
 SELECT ID INTO lockKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 SELECT o.OrderId,o.UserId,o.ScheduleId,o.HoldId,o.SessionId,a.AmountVnd,a.OrderRevision,a.CreatedAtUtc,a.ExpiresAtUtc
  INTO orderKey,customerKey,scheduleKey,holdKey,sessionKey,amountValue,revisionValue,preparedAt,deadline
  FROM LocalWebVietQrAttempts a JOIN LocalWebOrders o ON o.OrderId=a.OrderId
  WHERE a.TransferCode=BINARY p_TransferCode AND a.AccountId=BINARY p_AccountId
   AND a.Mode=p_Mode AND (a.VirtualAccountId <=> BINARY p_VaId);
 IF orderKey IS NULL OR EXISTS(SELECT 1 FROM LocalWebVietQrReceipts WHERE Source=p_Mode AND TransactionId=BINARY p_TransactionId) THEN
  COMMIT; LEAVE main;
 END IF;
 SELECT UserId INTO lockKey FROM LocalCustomers WHERE UserId=customerKey FOR UPDATE;
 SELECT UserId INTO lockKey FROM LocalCustomerSessions WHERE SessionId=sessionKey FOR UPDATE;
 SELECT ScheduleId INTO lockKey FROM ShowSchedules WHERE ScheduleId=scheduleKey FOR UPDATE;
 SELECT ScheduleId INTO lockKey FROM LocalScheduleSnapshots WHERE ScheduleId=scheduleKey FOR UPDATE;
 SELECT ScheduleId INTO lockKey FROM LocalWebHolds WHERE HoldId=holdKey FOR UPDATE;
 SELECT ScheduleId INTO lockKey FROM LocalWebOrders WHERE OrderId=orderKey FOR UPDATE;
 SET nowUtc=LocalWeb_UtcNow();
 SET dispositionValue=CASE
  WHEN p_AmountVnd<>amountValue THEN 'AMOUNT_MISMATCH'
  WHEN p_TransferredAtUtc<preparedAt OR p_TransferredAtUtc>=deadline OR p_TransferredAtUtc>nowUtc OR nowUtc>=deadline THEN 'PAYMENT_WINDOW'
  WHEN NOT LocalWeb_VietQr_Eligible(orderKey,revisionValue,amountValue,deadline) THEN 'ORDER_INELIGIBLE'
  ELSE 'VERIFIED' END;
 INSERT INTO LocalWebVietQrReceipts(Source,TransactionId,OrderId,AmountVnd,TransferredAtUtc,ReceivedAtUtc,Disposition)
  VALUES(p_Mode,p_TransactionId,orderKey,p_AmountVnd,p_TransferredAtUtc,nowUtc,dispositionValue);
 IF dispositionValue='VERIFIED' THEN
  SELECT COUNT(*) INTO seatCount FROM LocalWebOrderSeats WHERE OrderId=orderKey;
  INSERT INTO LocalScheduleTransactions(TransactionKey,ScheduleId,TransactionKind) VALUES(orderKey,scheduleKey,'ORDER');
  UPDATE ShowSeats ss JOIN LocalWebSeatLeases l ON l.ScheduleId=ss.ScheduleId AND l.SeatId=ss.SeatId
   SET ss.Status='SOLD',ss.LockedBy=NULL,ss.LockReason=NULL,ss.LockedAt=NULL
   WHERE l.HoldId=holdKey AND ss.Status='HELD' AND ss.LockedBy=CONCAT('local-web:',holdKey);
  IF ROW_COUNT()<>seatCount OR LocalWeb_UtcNow()>=deadline THEN
   SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='VietQR fixture stock or deadline changed';
  END IF;
  UPDATE LocalWebOrders SET Status='CONFIRMED_LOCAL',Source=IF(p_Mode='SEPAY_LIVE','SEPAY_LIVE','VIETQR_FIXTURE_AUTO'),Revision=Revision+1,
   ConfirmedAtUtc=LocalWeb_UtcNow(),ConfirmedBy=IF(p_Mode='SEPAY_LIVE','system:sepay-live','system:vietqr-fixture'),ReferenceCode=p_TransactionId,
   Reason=IF(p_Mode='SEPAY_LIVE','Verified SePay VA credit','Verified fixture transfer; no money collected') WHERE OrderId=orderKey;
  INSERT INTO LocalWebTickets(TicketId,OrderId,SeatId,TicketCode,QRCode,IssuedAtUtc)
   SELECT UUID(),orderKey,SeatId,CONCAT('LW-',HEX(RANDOM_BYTES(16))),CONCAT('LW1-',HEX(RANDOM_BYTES(20))),LocalWeb_UtcNow()
   FROM LocalWebOrderSeats WHERE OrderId=orderKey;
  DELETE FROM LocalWebSeatLeases WHERE HoldId=holdKey;
  UPDATE LocalWebHoldSeats SET Selected=FALSE,ReleasedAtUtc=LocalWeb_UtcNow() WHERE HoldId=holdKey AND Selected;
  UPDATE LocalWebHolds SET Status='RELEASED',ClosedAtUtc=LocalWeb_UtcNow(),Revision=Revision+1 WHERE HoldId=holdKey;
  INSERT INTO LocalWebOrderActions(OrderId,Action,Actor,Reason,ReferenceCode,CreatedAtUtc)
   VALUES(orderKey,'AUTO_CONFIRM',IF(p_Mode='SEPAY_LIVE','system:sepay-live','system:vietqr-fixture'),IF(p_Mode='SEPAY_LIVE','Verified SePay VA credit','Verified fixture transfer; no money collected'),p_TransactionId,LocalWeb_UtcNow());
 END IF;
 COMMIT;
END$$

DROP PROCEDURE LocalWeb_VietQr_RecordFixture$$
CREATE PROCEDURE LocalWeb_VietQr_RecordFixture(IN p_TransferCode CHAR(18),IN p_AccountId CHAR(36),
 IN p_TransactionId CHAR(36),IN p_AmountVnd BIGINT,IN p_TransferredAtUtc DATETIME(6))
BEGIN
 IF IS_UUID(p_TransactionId) AND IS_UUID(p_AccountId) THEN
  CALL LocalWeb_VietQr_RecordCore('SEPAY_FIXTURE',p_TransferCode,p_AccountId,NULL,LOWER(p_TransactionId),p_AmountVnd,p_TransferredAtUtc);
 END IF;
END$$

CREATE PROCEDURE LocalWeb_VietQr_RecordLive(IN p_TransferCode CHAR(18),IN p_AccountId VARCHAR(100),IN p_VaId VARCHAR(100),
 IN p_TransactionId VARCHAR(100),IN p_AmountVnd BIGINT,IN p_TransferredAtUtc DATETIME(6))
BEGIN
 CALL LocalWeb_VietQr_RecordCore('SEPAY_LIVE',p_TransferCode,p_AccountId,p_VaId,p_TransactionId,p_AmountVnd,p_TransferredAtUtc);
END$$

CREATE PROCEDURE LocalWeb_Sepay_ReadCursor(IN p_AccountId VARCHAR(100),IN p_VaId VARCHAR(100))
BEGIN
 SELECT c.TransactionId,
  (SELECT DATE_FORMAT(MIN(a.CreatedAtUtc),'%Y-%m-%dT%H:%i:%s.%fZ') FROM LocalWebVietQrAttempts a
   WHERE a.Mode='SEPAY_LIVE' AND a.AccountId=BINARY p_AccountId AND a.VirtualAccountId=BINARY p_VaId) AS FirstOrderUtc
 FROM (SELECT 1) b LEFT JOIN LocalSepayCursor c ON c.AccountId=BINARY p_AccountId AND c.VirtualAccountId=BINARY p_VaId;
END$$

CREATE PROCEDURE LocalWeb_Sepay_SaveCursor(IN p_AccountId VARCHAR(100),IN p_VaId VARCHAR(100),
 IN p_Previous VARCHAR(100),IN p_TransactionId VARCHAR(100))
BEGIN
 IF p_Previous IS NULL THEN
  INSERT INTO LocalSepayCursor(AccountId,VirtualAccountId,TransactionId) VALUES(p_AccountId,p_VaId,p_TransactionId)
   ON DUPLICATE KEY UPDATE TransactionId=LocalSepayCursor.TransactionId;
 ELSE
  UPDATE LocalSepayCursor SET TransactionId=p_TransactionId
   WHERE AccountId=BINARY p_AccountId AND VirtualAccountId=BINARY p_VaId AND TransactionId=BINARY p_Previous;
 END IF;
END$$

-- Reserve the issuance path for orders displaying a live payment QR.
CREATE TRIGGER LocalWeb_ExclusiveSepayOrder BEFORE UPDATE ON LocalWebOrders FOR EACH ROW
BEGIN
 IF OLD.Status='PENDING_LOCAL' AND NEW.Status='CONFIRMED_LOCAL' AND NEW.Source<>'SEPAY_LIVE'
  AND EXISTS(SELECT 1 FROM LocalWebVietQrAttempts a WHERE a.OrderId=OLD.OrderId AND a.Mode='SEPAY_LIVE') THEN
  SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Order expects a SePay VA credit';
 END IF;
END$$
DELIMITER ;

INSERT INTO SchemaVersions(Version,Description) VALUES('33','SePay virtual account lookup and real VietQR issuance');
