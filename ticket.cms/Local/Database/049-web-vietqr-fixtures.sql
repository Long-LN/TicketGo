USE ticket_local;

ALTER TABLE LocalWebOrders DROP CHECK CK_WebOrderSource,
 ADD CONSTRAINT CK_WebOrderSource CHECK(Source IN ('LOCAL_MANUAL','VNPAY_OFFLINE_AUTO','VIETQR_FIXTURE_AUTO'));

CREATE TABLE LocalWebVietQrAttempts(
 OrderId CHAR(36) CHARACTER SET ascii PRIMARY KEY,
 UserId INT NOT NULL,
 RequestId CHAR(36) CHARACTER SET ascii NOT NULL,
 OrderRevision BIGINT NOT NULL,
 AccountId CHAR(36) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
 TransferCode CHAR(18) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
 AmountVnd BIGINT NOT NULL,
 CreatedAtUtc DATETIME(6) NOT NULL,
 ExpiresAtUtc DATETIME(6) NOT NULL,
 UNIQUE KEY UX_VietQrTransferCode(TransferCode),
 UNIQUE KEY UX_VietQrRequest(UserId,RequestId),
 FOREIGN KEY(OrderId) REFERENCES LocalWebOrders(OrderId),
 FOREIGN KEY(UserId) REFERENCES LocalCustomers(UserId),
 CHECK(AmountVnd>0 AND OrderRevision>0 AND ExpiresAtUtc>CreatedAtUtc)
) ENGINE=InnoDB;

CREATE TABLE LocalWebVietQrReceipts(
 Source VARCHAR(20) CHARACTER SET ascii COLLATE ascii_bin NOT NULL DEFAULT 'SEPAY_FIXTURE',
 TransactionId CHAR(36) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
 OrderId CHAR(36) CHARACTER SET ascii NOT NULL,
 AmountVnd BIGINT NOT NULL,
 TransferredAtUtc DATETIME(6) NOT NULL,
 ReceivedAtUtc DATETIME(6) NOT NULL,
 Disposition VARCHAR(24) NOT NULL,
 PRIMARY KEY(Source,TransactionId),
 KEY IX_VietQrReceiptOrder(OrderId,ReceivedAtUtc,TransactionId),
 FOREIGN KEY(OrderId) REFERENCES LocalWebVietQrAttempts(OrderId),
 CHECK(Source='SEPAY_FIXTURE' AND AmountVnd>0),
 CHECK(Disposition IN ('VERIFIED','AMOUNT_MISMATCH','PAYMENT_WINDOW','ORDER_INELIGIBLE'))
) ENGINE=InnoDB;

DELIMITER $$
CREATE FUNCTION LocalWeb_VietQr_Eligible(orderKey CHAR(36),revisionValue BIGINT,amountValue BIGINT,deadline DATETIME(6))
RETURNS BOOLEAN READS SQL DATA
BEGIN
 RETURN EXISTS(
  SELECT 1 FROM LocalWebOrders o
  JOIN LocalWebHolds h ON h.HoldId=o.HoldId
  JOIN LocalCustomers c ON c.UserId=o.UserId
  JOIN LocalCustomerSessions s ON s.SessionId=o.SessionId AND s.UserId=o.UserId
  JOIN LocalPublicScheduleRows showtime ON showtime.ScheduleId=o.ScheduleId
  WHERE o.OrderId=orderKey AND o.Status='PENDING_LOCAL' AND o.Revision=revisionValue
   AND o.ExpiresAtUtc=deadline AND h.Status='ACTIVE' AND h.ExpiresAtUtc=deadline
   AND deadline>LocalWeb_UtcNow() AND showtime.Status='OPEN_SALE'
   AND c.UserStatus=1 AND NOT c.IsDeleted AND s.RevokedAt IS NULL AND s.ExpiresAt>LocalWeb_UtcNow()
   AND amountValue>0 AND o.TotalAmount=amountValue
   AND amountValue=((SELECT SUM(Price) FROM LocalWebOrderSeats WHERE OrderId=orderKey)-o.DiscountAmount)
   AND (SELECT COUNT(*) FROM LocalWebOrderSeats WHERE OrderId=orderKey) BETWEEN 1 AND c.MaxTicketPerOrder
   AND (SELECT COUNT(*) FROM LocalWebOrderSeats WHERE OrderId=orderKey)=(SELECT COUNT(*) FROM LocalWebHoldSeats WHERE HoldId=h.HoldId AND Selected)
   AND (SELECT COUNT(*) FROM LocalWebOrderSeats WHERE OrderId=orderKey)=(SELECT COUNT(*) FROM LocalWebSeatLeases WHERE HoldId=h.HoldId)
   AND NOT EXISTS(
    SELECT 1 FROM LocalWebOrderSeats os WHERE os.OrderId=orderKey AND NOT EXISTS(
     SELECT 1 FROM LocalWebHoldSeats hs
     JOIN LocalWebSeatLeases l ON l.HoldId=hs.HoldId AND l.SeatId=hs.SeatId AND l.ScheduleId=os.ScheduleId
     JOIN ShowSeats ss ON ss.ScheduleId=l.ScheduleId AND ss.SeatId=l.SeatId
     WHERE hs.HoldId=h.HoldId AND hs.SeatId=os.SeatId AND hs.Selected AND hs.Price=os.Price
      AND ss.Status='HELD' AND ss.LockedBy=CONCAT('local-web:',h.HoldId))));
END$$

CREATE FUNCTION LocalWeb_VietQr_Json(orderKey CHAR(36),includeReceipts BOOLEAN) RETURNS JSON READS SQL DATA
BEGIN
 RETURN (SELECT JSON_OBJECT('Mode','SEPAY_FIXTURE','OrderId',o.OrderId,'TransferCode',a.TransferCode,
  'AmountVnd',a.AmountVnd,'OrderStatus',o.Status,
  'ExpiresAtUtc',DATE_FORMAT(a.ExpiresAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ'),
  'CanPay',CAST(IF(LocalWeb_VietQr_Eligible(o.OrderId,a.OrderRevision,a.AmountVnd,a.ExpiresAtUtc),'true','false') AS JSON),
  'State',CASE WHEN o.Source='VIETQR_FIXTURE_AUTO' THEN 'VERIFIED'
   WHEN o.Status<>'PENDING_LOCAL' OR a.ExpiresAtUtc<=LocalWeb_UtcNow() THEN 'CLOSED'
   WHEN EXISTS(SELECT 1 FROM LocalWebVietQrReceipts r WHERE r.OrderId=o.OrderId) THEN 'REVIEW'
   ELSE 'WAITING' END,
  'Receipts',IF(includeReceipts,COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('TransactionId',r.TransactionId,
   'AmountVnd',r.AmountVnd,'Disposition',r.Disposition,'TransferredAtUtc',DATE_FORMAT(r.TransferredAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ')))
   FROM (SELECT TransactionId,AmountVnd,Disposition,TransferredAtUtc FROM LocalWebVietQrReceipts
    WHERE OrderId=orderKey ORDER BY ReceivedAtUtc DESC,TransactionId LIMIT 20) r),JSON_ARRAY()),JSON_ARRAY()))
  FROM LocalWebVietQrAttempts a JOIN LocalWebOrders o ON o.OrderId=a.OrderId WHERE a.OrderId=orderKey);
END$$

CREATE PROCEDURE LocalWeb_VietQr_Prepare(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_OrderId CHAR(36),
 IN p_RequestId CHAR(36),IN p_Revision BIGINT,OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE lockKey INT; DECLARE ownerKey INT; DECLARE scheduleKey INT; DECLARE holdKey CHAR(36);
 DECLARE orderSession CHAR(36); DECLARE previousOrder CHAR(36); DECLARE previousRevision BIGINT;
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
 SELECT o.UserId,o.ScheduleId,o.HoldId,o.SessionId INTO ownerKey,scheduleKey,holdKey,orderSession
  FROM LocalWebOrders o WHERE o.OrderId=p_OrderId;
 IF ownerKey IS NULL OR ownerKey<>p_UserId THEN
  ROLLBACK; SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Order not found'; LEAVE main;
 END IF;
 SELECT ScheduleId INTO lockKey FROM ShowSchedules WHERE ScheduleId=scheduleKey FOR UPDATE;
 SELECT ScheduleId INTO lockKey FROM LocalScheduleSnapshots WHERE ScheduleId=scheduleKey FOR UPDATE;
 SELECT ScheduleId INTO lockKey FROM LocalWebHolds WHERE HoldId=holdKey FOR UPDATE;
 SELECT TotalAmount,ExpiresAtUtc INTO amountValue,deadline FROM LocalWebOrders WHERE OrderId=p_OrderId FOR UPDATE;
 SELECT OrderId,OrderRevision INTO previousOrder,previousRevision FROM LocalWebVietQrAttempts
  WHERE UserId=p_UserId AND RequestId=p_RequestId FOR UPDATE;
 IF previousOrder IS NOT NULL THEN
  IF previousOrder<>p_OrderId OR previousRevision<>p_Revision THEN
   ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Request key conflict'; LEAVE main;
  END IF;
 ELSE
  SET nowUtc=LocalWeb_UtcNow();
  IF orderSession<>p_SessionId OR deadline<=nowUtc OR NOT LocalWeb_VietQr_Eligible(p_OrderId,p_Revision,amountValue,deadline)
   OR EXISTS(SELECT 1 FROM LocalWebVietQrAttempts WHERE OrderId=p_OrderId) THEN
   ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Order changed or already prepared'; LEAVE main;
  END IF;
  INSERT INTO LocalWebVietQrAttempts(OrderId,UserId,RequestId,OrderRevision,AccountId,TransferCode,AmountVnd,CreatedAtUtc,ExpiresAtUtc)
   VALUES(p_OrderId,p_UserId,p_RequestId,p_Revision,'a2000000-0000-4000-8000-000000000001',
    CONCAT('SM',HEX(RANDOM_BYTES(8))),amountValue,nowUtc,deadline);
 END IF;
 SET result=LocalWeb_VietQr_Json(p_OrderId,FALSE);
 COMMIT;
 SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success';
 SELECT result AS ResultJson;
END$$

CREATE PROCEDURE LocalWeb_VietQr_GetOwn(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_OrderId CHAR(36),
 OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE result JSON;
 IF NOT EXISTS(SELECT 1 FROM LocalCustomerSessions s JOIN LocalCustomers c ON c.UserId=s.UserId
  WHERE s.SessionId=p_SessionId AND s.UserId=p_UserId AND c.UserStatus=1 AND NOT c.IsDeleted
   AND s.RevokedAt IS NULL AND s.ExpiresAt>LocalWeb_UtcNow()) THEN
  SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Invalid local session'; LEAVE main;
 END IF;
 SELECT LocalWeb_VietQr_Json(p_OrderId,FALSE) INTO result FROM LocalWebVietQrAttempts a WHERE a.OrderId=p_OrderId AND a.UserId=p_UserId;
 IF result IS NULL THEN
  SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Payment preparation not found'; LEAVE main;
 END IF;
 SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success';
 SELECT result AS ResultJson;
END$$

-- Only the development worker supplies normalized transactions from the fixture file.
CREATE PROCEDURE LocalWeb_VietQr_RecordFixture(IN p_TransferCode CHAR(18),IN p_AccountId CHAR(36),
 IN p_TransactionId CHAR(36),IN p_AmountVnd BIGINT,IN p_TransferredAtUtc DATETIME(6))
main: BEGIN
 DECLARE lockKey INT; DECLARE customerKey INT; DECLARE scheduleKey INT; DECLARE seatCount INT;
 DECLARE orderKey CHAR(36); DECLARE holdKey CHAR(36); DECLARE sessionKey CHAR(36);
 DECLARE amountValue BIGINT; DECLARE revisionValue BIGINT; DECLARE deadline DATETIME(6);
 DECLARE preparedAt DATETIME(6); DECLARE nowUtc DATETIME(6); DECLARE dispositionValue VARCHAR(24);
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 IF p_TransactionId IS NULL OR NOT IS_UUID(p_TransactionId) OR p_AccountId IS NULL OR NOT IS_UUID(p_AccountId)
  OR p_TransferCode IS NULL OR p_AmountVnd IS NULL OR p_AmountVnd<=0 OR p_TransferredAtUtc IS NULL THEN LEAVE main; END IF;
 START TRANSACTION;
 SELECT ID INTO lockKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 SELECT o.OrderId,o.UserId,o.ScheduleId,o.HoldId,o.SessionId,a.AmountVnd,a.OrderRevision,a.CreatedAtUtc,a.ExpiresAtUtc
  INTO orderKey,customerKey,scheduleKey,holdKey,sessionKey,amountValue,revisionValue,preparedAt,deadline
  FROM LocalWebVietQrAttempts a JOIN LocalWebOrders o ON o.OrderId=a.OrderId
  WHERE a.TransferCode=BINARY p_TransferCode AND a.AccountId=BINARY p_AccountId;
 IF orderKey IS NULL OR EXISTS(SELECT 1 FROM LocalWebVietQrReceipts WHERE Source='SEPAY_FIXTURE' AND TransactionId=LOWER(p_TransactionId)) THEN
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
 INSERT INTO LocalWebVietQrReceipts(TransactionId,OrderId,AmountVnd,TransferredAtUtc,ReceivedAtUtc,Disposition)
  VALUES(LOWER(p_TransactionId),orderKey,p_AmountVnd,p_TransferredAtUtc,nowUtc,dispositionValue);
 IF dispositionValue='VERIFIED' THEN
  SELECT COUNT(*) INTO seatCount FROM LocalWebOrderSeats WHERE OrderId=orderKey;
  INSERT INTO LocalScheduleTransactions(TransactionKey,ScheduleId,TransactionKind) VALUES(orderKey,scheduleKey,'ORDER');
  UPDATE ShowSeats ss JOIN LocalWebSeatLeases l ON l.ScheduleId=ss.ScheduleId AND l.SeatId=ss.SeatId
   SET ss.Status='SOLD',ss.LockedBy=NULL,ss.LockReason=NULL,ss.LockedAt=NULL
   WHERE l.HoldId=holdKey AND ss.Status='HELD' AND ss.LockedBy=CONCAT('local-web:',holdKey);
  IF ROW_COUNT()<>seatCount OR LocalWeb_UtcNow()>=deadline THEN
   SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='VietQR fixture stock or deadline changed';
  END IF;
  UPDATE LocalWebOrders SET Status='CONFIRMED_LOCAL',Source='VIETQR_FIXTURE_AUTO',Revision=Revision+1,
   ConfirmedAtUtc=LocalWeb_UtcNow(),ConfirmedBy='system:vietqr-fixture',ReferenceCode=LOWER(p_TransactionId),
   Reason='Verified fixture transfer; no money collected' WHERE OrderId=orderKey;
  INSERT INTO LocalWebTickets(TicketId,OrderId,SeatId,TicketCode,QRCode,IssuedAtUtc)
   SELECT UUID(),orderKey,SeatId,CONCAT('LW-',HEX(RANDOM_BYTES(16))),CONCAT('LW1-',HEX(RANDOM_BYTES(20))),LocalWeb_UtcNow()
   FROM LocalWebOrderSeats WHERE OrderId=orderKey;
  DELETE FROM LocalWebSeatLeases WHERE HoldId=holdKey;
  UPDATE LocalWebHoldSeats SET Selected=FALSE,ReleasedAtUtc=LocalWeb_UtcNow() WHERE HoldId=holdKey AND Selected;
  UPDATE LocalWebHolds SET Status='RELEASED',ClosedAtUtc=LocalWeb_UtcNow(),Revision=Revision+1 WHERE HoldId=holdKey;
  INSERT INTO LocalWebOrderActions(OrderId,Action,Actor,Reason,ReferenceCode,CreatedAtUtc)
   VALUES(orderKey,'AUTO_CONFIRM','system:vietqr-fixture','Verified fixture transfer; no money collected',LOWER(p_TransactionId),LocalWeb_UtcNow());
 END IF;
 COMMIT;
END$$

DROP PROCEDURE LocalWeb_Order_GetAdminOrders$$
CREATE PROCEDURE LocalWeb_Order_GetAdminOrders(IN p_Page INT,OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE pageOffset INT DEFAULT 0;
 SET p_HttpStatus=400,p_ResponseCode=-600,p_ResponseMessage='Invalid page';
 IF p_Page IS NULL OR p_Page<1 OR p_Page>100000 THEN LEAVE main; END IF;
 CALL LocalWeb_Booking_ExpireHolds(100); SET pageOffset=(p_Page-1)*20;
 SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success';
 SELECT JSON_OBJECT('Total',(SELECT COUNT(*) FROM LocalWebOrders),'Page',p_Page,'Items',COALESCE(JSON_ARRAYAGG(
   JSON_MERGE_PATCH(LocalWeb_OrderJson(o.OrderId,FALSE),JSON_OBJECT('VietQr',LocalWeb_VietQr_Json(o.OrderId,TRUE)))),JSON_ARRAY())) AS ResultJson
 FROM (SELECT OrderId FROM LocalWebOrders ORDER BY CreatedAtUtc DESC,OrderId LIMIT 20 OFFSET pageOffset) o;
END$$
DELIMITER ;

INSERT INTO SchemaVersions(Version,Description) VALUES('31','Development VietQR fixture transfers and automatic ticket issuance');
