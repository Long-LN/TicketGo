USE ticket_local;

-- The authenticated owner may prepare from another active session. Issuance
-- still checks that the session owning the existing seat hold is active.
DELIMITER $$
DROP PROCEDURE LocalWeb_VietQr_Prepare$$
CREATE PROCEDURE LocalWeb_VietQr_Prepare(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_OrderId CHAR(36),
 IN p_RequestId CHAR(36),IN p_Revision BIGINT,OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE lockKey INT; DECLARE ownerKey INT; DECLARE scheduleKey INT; DECLARE holdKey CHAR(36);
 DECLARE previousOrder CHAR(36); DECLARE previousRevision BIGINT;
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
 SELECT OrderId,OrderRevision INTO previousOrder,previousRevision FROM LocalWebVietQrAttempts
  WHERE UserId=p_UserId AND RequestId=p_RequestId FOR UPDATE;
 IF previousOrder IS NOT NULL THEN
  IF previousOrder<>p_OrderId OR previousRevision<>p_Revision THEN
   ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Request key conflict'; LEAVE main;
  END IF;
 ELSE
  SET nowUtc=LocalWeb_UtcNow();
  IF deadline<=nowUtc OR NOT LocalWeb_VietQr_Eligible(p_OrderId,p_Revision,amountValue,deadline)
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
DELIMITER ;

INSERT INTO SchemaVersions(Version,Description) VALUES('32','Allow authenticated owners to prepare VietQR from another valid session');
