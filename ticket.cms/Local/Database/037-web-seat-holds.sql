USE ticket_local;
-- WEB-DEC-04/review10 A, implemented after the user's continuation.
-- UTC for web/session deadlines; existing schedule clock is Vietnam local time.
CREATE TABLE LocalWebHolds(
 HoldId CHAR(36) CHARACTER SET ascii PRIMARY KEY,UserId INT NOT NULL,SessionId CHAR(36) CHARACTER SET ascii NOT NULL,
 ScheduleId INT NOT NULL,TransactionKey CHAR(36) CHARACTER SET ascii NOT NULL UNIQUE,
 TransactionKind VARCHAR(10) NOT NULL DEFAULT 'HOLD',Revision BIGINT NOT NULL,
 Status VARCHAR(10) NOT NULL,CreatedAtUtc DATETIME(6) NOT NULL,ExpiresAtUtc DATETIME(6) NOT NULL,ClosedAtUtc DATETIME(6) NULL,
 ActiveSessionId CHAR(36) CHARACTER SET ascii GENERATED ALWAYS AS(IF(Status='ACTIVE',SessionId,NULL)) STORED,
 UNIQUE KEY UX_WebActiveSession(ActiveSessionId),UNIQUE KEY UX_WebHoldSchedule(HoldId,ScheduleId),
 KEY IX_WebHoldExpiry(Status,ExpiresAtUtc),KEY IX_WebHoldSession(SessionId,Revision),
 FOREIGN KEY(UserId) REFERENCES LocalCustomers(UserId),FOREIGN KEY(SessionId) REFERENCES LocalCustomerSessions(SessionId),
 FOREIGN KEY(ScheduleId) REFERENCES LocalScheduleSnapshots(ScheduleId),
 FOREIGN KEY(TransactionKey,ScheduleId,TransactionKind) REFERENCES LocalScheduleTransactions(TransactionKey,ScheduleId,TransactionKind),
 CHECK(TransactionKind='HOLD'),CHECK(Status IN ('ACTIVE','RELEASED','EXPIRED')),CHECK(Revision>0),CHECK(ExpiresAtUtc>CreatedAtUtc)) ENGINE=InnoDB;
CREATE TABLE LocalWebHoldSeats(
 HoldId CHAR(36) CHARACTER SET ascii NOT NULL,ScheduleId INT NOT NULL,SeatID INT NOT NULL,
 SeatName VARCHAR(20) NOT NULL,ItemID INT NOT NULL,Price BIGINT NOT NULL,Selected BOOLEAN NOT NULL DEFAULT TRUE,
 SelectedAtUtc DATETIME(6) NOT NULL,ReleasedAtUtc DATETIME(6) NULL,
 PRIMARY KEY(HoldId,SeatID),FOREIGN KEY(HoldId,ScheduleId) REFERENCES LocalWebHolds(HoldId,ScheduleId),
 FOREIGN KEY(ScheduleId,SeatID) REFERENCES LocalScheduleSeatSnapshots(ScheduleId,SeatID),CHECK(Price>=0)) ENGINE=InnoDB;
CREATE TABLE LocalWebSeatLeases(
 ScheduleId INT NOT NULL,SeatID INT NOT NULL,HoldId CHAR(36) CHARACTER SET ascii NOT NULL,
 PRIMARY KEY(ScheduleId,SeatID),FOREIGN KEY(HoldId,SeatID) REFERENCES LocalWebHoldSeats(HoldId,SeatID),
 FOREIGN KEY(HoldId,ScheduleId) REFERENCES LocalWebHolds(HoldId,ScheduleId),FOREIGN KEY(ScheduleId,SeatID) REFERENCES ShowSeats(ScheduleId,SeatID)) ENGINE=InnoDB;
CREATE TABLE LocalWebHoldRequests(
 SessionId CHAR(36) CHARACTER SET ascii NOT NULL,RequestId CHAR(36) CHARACTER SET ascii NOT NULL,UserId INT NOT NULL,
 Operation VARCHAR(10) NOT NULL,PayloadHash CHAR(64) CHARACTER SET ascii NOT NULL,
 HoldId CHAR(36) CHARACTER SET ascii NULL,ResultJson JSON NOT NULL,CreatedAtUtc DATETIME(6) NOT NULL,
 PRIMARY KEY(SessionId,RequestId),FOREIGN KEY(SessionId) REFERENCES LocalCustomerSessions(SessionId),
 FOREIGN KEY(UserId) REFERENCES LocalCustomers(UserId),FOREIGN KEY(HoldId) REFERENCES LocalWebHolds(HoldId),
 CHECK(Operation IN ('SELECTION','RELEASE'))) ENGINE=InnoDB;
DELIMITER $$
CREATE PROCEDURE LocalWeb_Booking_ExpireHolds(IN p_BatchSize INT)
main: BEGIN
 DECLARE finished BOOLEAN DEFAULT FALSE; DECLARE currentHold CHAR(36); DECLARE currentUser INT;
 DECLARE currentSession CHAR(36); DECLARE scheduleKey INT; DECLARE lockedKey INT; DECLARE sessionKey CHAR(36);
 DECLARE batchLimit INT DEFAULT 100;
 DECLARE candidates CURSOR FOR SELECT h.HoldId,h.UserId,h.SessionId,h.ScheduleId FROM LocalWebHolds h
  JOIN LocalCustomers c ON c.UserId=h.UserId JOIN LocalCustomerSessions cs ON cs.SessionId=h.SessionId
  JOIN ShowSchedules s ON s.ScheduleId=h.ScheduleId
  WHERE h.Status='ACTIVE' AND (h.ExpiresAtUtc<=UTC_TIMESTAMP(6) OR c.IsDeleted OR c.UserStatus<>1 OR cs.RevokedAt IS NOT NULL
   OR cs.ExpiresAt<=UTC_TIMESTAMP(6) OR s.IsDeleted OR s.CloseSaleTime<=NOW() OR s.Status IN ('CANCELED','ENDED'))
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
  UPDATE LocalWebHoldSeats SET Selected=FALSE,ReleasedAtUtc=UTC_TIMESTAMP(6) WHERE HoldId=currentHold AND Selected;
  DELETE FROM LocalWebSeatLeases WHERE HoldId=currentHold;
  UPDATE LocalWebHolds SET Status='EXPIRED',ClosedAtUtc=UTC_TIMESTAMP(6),Revision=Revision+1 WHERE HoldId=currentHold AND Status='ACTIVE';
 END LOOP;
 CLOSE candidates; COMMIT;
END$$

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
 IF foundUser IS NULL OR customerStatus<>1 OR customerDeleted OR sessionOwner IS NULL OR sessionOwner<>p_UserId OR revoked IS NOT NULL OR sessionDeadline<=UTC_TIMESTAMP(6) THEN
  ROLLBACK; SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Invalid local session'; LEAVE main;
 END IF;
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
  IF effectiveStatus<>'OPEN_SALE' OR saleDeadline<=UTC_TIMESTAMP(6) THEN ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Sale is closed'; LEAVE main; END IF;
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
  UPDATE LocalWebHoldSeats SET Selected=FALSE,ReleasedAtUtc=UTC_TIMESTAMP(6) WHERE HoldId=oldHold AND Selected;
  DELETE FROM LocalWebSeatLeases WHERE HoldId=oldHold;
  UPDATE LocalWebHolds SET Status='RELEASED',ClosedAtUtc=UTC_TIMESTAMP(6),Revision=currentRevision WHERE HoldId=oldHold;
 END IF;
 IF seatCount>0 THEN
  IF oldHold IS NOT NULL AND oldSchedule=p_ScheduleId AND oldDeadline>UTC_TIMESTAMP(6) THEN
   SET currentHold=oldHold;
   UPDATE LocalWebHolds SET Status='ACTIVE',ClosedAtUtc=NULL,Revision=currentRevision WHERE HoldId=currentHold;
  ELSE
   SET currentHold=UUID();
   INSERT INTO LocalScheduleTransactions(TransactionKey,ScheduleId,TransactionKind) VALUES(currentHold,p_ScheduleId,'HOLD');
   INSERT INTO LocalWebHolds(HoldId,UserId,SessionId,ScheduleId,TransactionKey,Revision,Status,CreatedAtUtc,ExpiresAtUtc)
    VALUES(currentHold,p_UserId,p_SessionId,p_ScheduleId,currentHold,currentRevision,'ACTIVE',UTC_TIMESTAMP(6),LEAST(COALESCE(oldDeadline,UTC_TIMESTAMP(6)+INTERVAL 10 MINUTE),sessionDeadline,saleDeadline));
  END IF;
  INSERT INTO LocalWebHoldSeats(HoldId,ScheduleId,SeatID,SeatName,ItemID,Price,SelectedAtUtc)
   SELECT currentHold,p_ScheduleId,m.SeatID,m.SeatName,t.ItemID,p.Price,UTC_TIMESTAMP(6)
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
  'ScheduleId',p_ScheduleId,'ServerUtc',DATE_FORMAT(UTC_TIMESTAMP(6),'%Y-%m-%dT%H:%i:%s.%fZ'),
  'Revision',COALESCE((SELECT MAX(Revision) FROM LocalWebHolds WHERE SessionId=p_SessionId AND UserId=p_UserId),0),
  'MaxTicketPerOrder',COALESCE((SELECT MaxTicketPerOrder FROM LocalCustomers WHERE UserId=p_UserId),0),
  'CanHold',IF(EXISTS(SELECT 1 FROM LocalPublicScheduleRows r WHERE r.ScheduleId=p_ScheduleId AND r.Status='OPEN_SALE'),CAST('true' AS JSON),CAST('false' AS JSON)),
  'HoldId',h.HoldId,'ExpiresAtUtc',DATE_FORMAT(h.ExpiresAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ'),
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
   AND h.Status='ACTIVE' AND h.ExpiresAtUtc>UTC_TIMESTAMP(6)
  WHERE s.ScheduleId=p_ScheduleId);

 INSERT INTO LocalWebHoldRequests(SessionId,RequestId,UserId,Operation,PayloadHash,HoldId,ResultJson,CreatedAtUtc)
  VALUES(p_SessionId,p_RequestId,p_UserId,'SELECTION',payloadHash,COALESCE(currentHold,oldHold),resultJson,UTC_TIMESTAMP(6));
 COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT resultJson AS SnapshotJson;
END$$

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
 IF foundUser IS NULL OR customerStatus<>1 OR customerDeleted OR sessionOwner IS NULL OR sessionOwner<>p_UserId OR revoked IS NOT NULL OR sessionDeadline<=UTC_TIMESTAMP(6) THEN
  ROLLBACK; SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Invalid local session'; LEAVE main;
 END IF;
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
  UPDATE LocalWebHoldSeats SET Selected=FALSE,ReleasedAtUtc=UTC_TIMESTAMP(6) WHERE HoldId=oldHold AND Selected;
  DELETE FROM LocalWebSeatLeases WHERE HoldId=oldHold;
  UPDATE LocalWebHolds SET Status='RELEASED',ClosedAtUtc=UTC_TIMESTAMP(6),Revision=currentRevision WHERE HoldId=oldHold;
 END IF;
 
 
 SET resultJson=(SELECT JSON_OBJECT(
  'ScheduleId',p_ScheduleId,'ServerUtc',DATE_FORMAT(UTC_TIMESTAMP(6),'%Y-%m-%dT%H:%i:%s.%fZ'),
  'Revision',COALESCE((SELECT MAX(Revision) FROM LocalWebHolds WHERE SessionId=p_SessionId AND UserId=p_UserId),0),
  'MaxTicketPerOrder',COALESCE((SELECT MaxTicketPerOrder FROM LocalCustomers WHERE UserId=p_UserId),0),
  'CanHold',IF(EXISTS(SELECT 1 FROM LocalPublicScheduleRows r WHERE r.ScheduleId=p_ScheduleId AND r.Status='OPEN_SALE'),CAST('true' AS JSON),CAST('false' AS JSON)),
  'HoldId',h.HoldId,'ExpiresAtUtc',DATE_FORMAT(h.ExpiresAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ'),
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
   AND h.Status='ACTIVE' AND h.ExpiresAtUtc>UTC_TIMESTAMP(6)
  WHERE s.ScheduleId=p_ScheduleId);

 INSERT INTO LocalWebHoldRequests(SessionId,RequestId,UserId,Operation,PayloadHash,HoldId,ResultJson,CreatedAtUtc)
  VALUES(p_SessionId,p_RequestId,p_UserId,'RELEASE',payloadHash,COALESCE(currentHold,oldHold),resultJson,UTC_TIMESTAMP(6));
 COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT resultJson AS SnapshotJson;
END$$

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
 IF p_UserId<>0 AND NOT EXISTS(SELECT 1 FROM LocalCustomerSessions s JOIN LocalCustomers c ON c.UserId=s.UserId WHERE s.SessionId=p_SessionId AND s.UserId=p_UserId AND s.RevokedAt IS NULL AND s.ExpiresAt>UTC_TIMESTAMP(6) AND c.UserStatus=1 AND NOT c.IsDeleted) THEN
  ROLLBACK; SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Invalid local session'; LEAVE main;
 END IF;
 
 SET resultJson=(SELECT JSON_OBJECT(
  'ScheduleId',p_ScheduleId,'ServerUtc',DATE_FORMAT(UTC_TIMESTAMP(6),'%Y-%m-%dT%H:%i:%s.%fZ'),
  'Revision',COALESCE((SELECT MAX(Revision) FROM LocalWebHolds WHERE SessionId=p_SessionId AND UserId=p_UserId),0),
  'MaxTicketPerOrder',COALESCE((SELECT MaxTicketPerOrder FROM LocalCustomers WHERE UserId=p_UserId),0),
  'CanHold',IF(EXISTS(SELECT 1 FROM LocalPublicScheduleRows r WHERE r.ScheduleId=p_ScheduleId AND r.Status='OPEN_SALE'),CAST('true' AS JSON),CAST('false' AS JSON)),
  'HoldId',h.HoldId,'ExpiresAtUtc',DATE_FORMAT(h.ExpiresAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ'),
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
   AND h.Status='ACTIVE' AND h.ExpiresAtUtc>UTC_TIMESTAMP(6)
  WHERE s.ScheduleId=p_ScheduleId);

 COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT resultJson AS SnapshotJson;
END$$
DELIMITER ;
CREATE OR REPLACE VIEW LocalScheduleRows AS SELECT s.ScheduleId,s.ShowID,s.HallId,s.StartTime,s.EndTime,s.OpenSaleTime,s.CloseSaleTime,s.CheckInTime,s.CheckInEndTime,s.Duration,s.ResponsibleStaff,s.Notes,s.IsDeleted,s.CreatedAt,s.CreatedBy,s.LastModify,s.ModifiedBy,LocalScheduleOperationalStatus(s.ScheduleId,s.Status,s.OpenSaleTime,s.CloseSaleTime,s.StartTime,s.EndTime) AS Status,DATE(s.StartTime) AS StartDate,
 sh.ShowCode,sh.ShowName,sh.Description AS ShowDescription,sh.ShowType,sh.AvatarUrl,sh.PosterUrl,sn.HallName,sn.Capacity,sn.BackgroundImageUrl,h.VenueId,v.VenueName,v.VenueAddr,v.ProvinceId,pr.ProvinceName,
 (SELECT COUNT(*) FROM LocalScheduleSeatSnapshots t WHERE t.ScheduleId=s.ScheduleId) AS TotalSeats,
 (SELECT COUNT(*) FROM ShowSeats t WHERE t.ScheduleId=s.ScheduleId AND t.Status='AVAILABLE') AS AvailableSeats,
 ((SELECT COUNT(*) FROM LocalSeatHolds h WHERE h.ScheduleId=s.ScheduleId AND h.Status='ACTIVE' AND h.ExpiresAt>NOW()) + (SELECT COUNT(*) FROM LocalWebSeatLeases l JOIN LocalWebHolds wh ON wh.HoldId=l.HoldId WHERE l.ScheduleId=s.ScheduleId AND wh.Status='ACTIVE' AND wh.ExpiresAtUtc>UTC_TIMESTAMP(6))) AS PayingSeats,
 (SELECT COUNT(*) FROM LocalTickets t JOIN LocalOrders o ON o.OrderID=t.OrderID WHERE t.ScheduleId=s.ScheduleId AND t.Status='VALID' AND o.Status='PAID' AND o.TransactionStatus='SUCCESS') AS SoldSeats,
 (SELECT COUNT(*) FROM LocalTickets t JOIN LocalOrders o ON o.OrderID=t.OrderID WHERE t.ScheduleId=s.ScheduleId AND t.Status='VALID' AND o.Status='PAID' AND o.TransactionStatus='SUCCESS') AS SoldCount,
 (SELECT COUNT(*) FROM ShowSeats t WHERE t.ScheduleId=s.ScheduleId AND t.Status='BLOCKED') AS BlockedSeats,
 COALESCE(100.0*(SELECT COUNT(*) FROM LocalTickets t JOIN LocalOrders o ON o.OrderID=t.OrderID WHERE t.ScheduleId=s.ScheduleId AND t.Status='VALID' AND o.Status='PAID' AND o.TransactionStatus='SUCCESS')/NULLIF((SELECT COUNT(*) FROM LocalScheduleSeatSnapshots ss WHERE ss.ScheduleId=s.ScheduleId)-(SELECT COUNT(*) FROM ShowSeats t WHERE t.ScheduleId=s.ScheduleId AND t.Status='BLOCKED'),0),0) AS FillRate,
 (SELECT GROUP_CONCAT(m.SeatName ORDER BY m.RowName,m.SeatNumber) FROM ShowSeats t JOIN SeatMap m ON m.SeatID=t.SeatID WHERE t.ScheduleId=s.ScheduleId AND t.Status='BLOCKED') AS BlockedSeatNames_String,
 (SELECT GROUP_CONCAT(DISTINCT t.LockReason SEPARATOR '; ') FROM ShowSeats t WHERE t.ScheduleId=s.ScheduleId AND t.Status='BLOCKED') AS ReasonBlockSeats,
 (SELECT MIN(p.Price) FROM SchedulePrices p WHERE p.ScheduleId=s.ScheduleId) AS MinPrice,
 (LocalScheduleOperationalStatus(s.ScheduleId,s.Status,s.OpenSaleTime,s.CloseSaleTime,s.StartTime,s.EndTime)='READY' AND NOT LocalScheduleHasTransactions(s.ScheduleId)) AS CanConfigure,
 (LocalScheduleOperationalStatus(s.ScheduleId,s.Status,s.OpenSaleTime,s.CloseSaleTime,s.StartTime,s.EndTime) IN ('READY','OPEN_SALE','PAUSED','SOLD_OUT')) AS CanEditMetadata,
 (LocalScheduleOperationalStatus(s.ScheduleId,s.Status,s.OpenSaleTime,s.CloseSaleTime,s.StartTime,s.EndTime) IN ('READY','OPEN_SALE','PAUSED')) AS CanManageSeats,
 (LocalScheduleOperationalStatus(s.ScheduleId,s.Status,s.OpenSaleTime,s.CloseSaleTime,s.StartTime,s.EndTime)='READY' AND NOT LocalScheduleHasTransactions(s.ScheduleId)) AS CanDelete,
 (LocalScheduleOperationalStatus(s.ScheduleId,s.Status,s.OpenSaleTime,s.CloseSaleTime,s.StartTime,s.EndTime) NOT IN ('RUNNING','ENDED','CANCELED') AND NOT LocalScheduleHasTransactions(s.ScheduleId)) AS CanCancel
 FROM ShowSchedules s JOIN LocalScheduleSnapshots sn ON sn.ScheduleId=s.ScheduleId JOIN Shows sh ON sh.ShowID=s.ShowID JOIN Halls h ON h.HallId=s.HallId JOIN Venues v ON v.VenueID=h.VenueId LEFT JOIN Provinces pr ON pr.ProvinceID=v.ProvinceId;
INSERT INTO SchemaVersions(Version,Description) VALUES(20,'Local web atomic seat holds and shared stock');
