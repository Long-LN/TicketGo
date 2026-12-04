USE ticket_local;
-- WEB-DEC-05/08: staff sessions and schedule grants for the separate web-ticket provider.
CREATE TABLE LocalWebGateSessions(
 TokenHash CHAR(64) CHARACTER SET ascii PRIMARY KEY,StaffId INT NOT NULL,CredentialStamp CHAR(32) CHARACTER SET ascii NOT NULL,
 CreatedAtUtc DATETIME(6) NOT NULL,ExpiresAtUtc DATETIME(6) NOT NULL,RevokedAtUtc DATETIME(6) NULL,
 FOREIGN KEY(StaffId) REFERENCES cms_admin_local.AdminUsers(UserID),KEY IX_WebGateSession(StaffId,ExpiresAtUtc)) ENGINE=InnoDB;
CREATE TABLE LocalWebGateScheduleGrants(
 StaffId INT NOT NULL,ScheduleId INT NOT NULL,Active BOOLEAN NOT NULL,ExpiresAtUtc DATETIME(6) NOT NULL,
 GrantedBy VARCHAR(50) NOT NULL,ModifiedAtUtc DATETIME(6) NOT NULL,PRIMARY KEY(StaffId,ScheduleId),
 FOREIGN KEY(StaffId) REFERENCES cms_admin_local.AdminUsers(UserID),FOREIGN KEY(ScheduleId) REFERENCES LocalScheduleSnapshots(ScheduleId)) ENGINE=InnoDB;
CREATE TABLE LocalWebGateActions(
 ActionId BIGINT AUTO_INCREMENT PRIMARY KEY,StaffId INT NOT NULL,ScheduleId INT NOT NULL,TicketId CHAR(36) CHARACTER SET ascii NULL,
 RequestId CHAR(36) CHARACTER SET ascii NOT NULL,PayloadHash CHAR(64) CHARACTER SET ascii NOT NULL,Action VARCHAR(12) NOT NULL,
 Actor VARCHAR(50) NOT NULL,Reason VARCHAR(255) NULL,CreatedAtUtc DATETIME(6) NOT NULL,
 UNIQUE KEY UX_WebGateRequest(StaffId,RequestId),FOREIGN KEY(TicketId) REFERENCES LocalWebTickets(TicketId),
 FOREIGN KEY(StaffId) REFERENCES cms_admin_local.AdminUsers(UserID),FOREIGN KEY(ScheduleId) REFERENCES LocalScheduleSnapshots(ScheduleId)) ENGINE=InnoDB;
DELIMITER $$
CREATE FUNCTION LocalWeb_GateStaff(tokenKey CHAR(64)) RETURNS INT READS SQL DATA
BEGIN
 RETURN (SELECT gs.StaffId FROM LocalWebGateSessions gs JOIN cms_admin_local.AdminUsers u ON u.UserID=gs.StaffId
  WHERE BINARY gs.TokenHash=BINARY tokenKey AND gs.RevokedAtUtc IS NULL AND gs.ExpiresAtUtc>LocalWeb_UtcNow()
   AND u.Status AND NOT u.IsLock AND NOT u.IsDeleted AND BINARY u.PasswordHash=BINARY gs.CredentialStamp
   AND EXISTS(SELECT 1 FROM cms_admin_local.LocalRightsJson r JOIN cms_admin_local.AdminFunctions f ON f.FunctionID=r.FunctionID
    WHERE r.UserID=u.UserID AND f.ActionName='TicketManager' AND r.HasAccess) LIMIT 1);
END$$
CREATE PROCEDURE LocalWeb_Gate_FindCredential(IN p_Username VARCHAR(100))
BEGIN
 SELECT UserID AS StaffId,PasswordHash FROM cms_admin_local.AdminUsers u WHERE BINARY Username=BINARY p_Username AND Status AND NOT IsLock AND NOT IsDeleted
  AND EXISTS(SELECT 1 FROM cms_admin_local.LocalRightsJson r JOIN cms_admin_local.AdminFunctions f ON f.FunctionID=r.FunctionID WHERE r.UserID=u.UserID AND f.ActionName='TicketManager' AND r.HasAccess)
  AND EXISTS(SELECT 1 FROM LocalWebGateScheduleGrants g WHERE g.StaffId=u.UserID AND g.Active AND g.ExpiresAtUtc>LocalWeb_UtcNow()) LIMIT 1;
END$$
CREATE PROCEDURE LocalWeb_Gate_CreateSession(IN p_StaffId INT,IN p_ExpectedHash CHAR(32),IN p_TokenHash CHAR(64),OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexKey INT; DECLARE stamp CHAR(32); DECLARE deadline DATETIME(6);
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Invalid staff credentials or schedule grant';
 IF p_TokenHash IS NULL OR CHAR_LENGTH(p_TokenHash)<>64 OR p_ExpectedHash IS NULL THEN LEAVE main; END IF;
 START TRANSACTION;
 SELECT ID INTO mutexKey FROM cms_admin_local.LocalAdminMutex WHERE ID=1 FOR UPDATE;
 SELECT PasswordHash INTO stamp FROM cms_admin_local.AdminUsers WHERE UserID=p_StaffId AND Status AND NOT IsLock AND NOT IsDeleted FOR UPDATE;
 IF stamp IS NULL OR BINARY stamp<>BINARY p_ExpectedHash OR NOT EXISTS(SELECT 1 FROM cms_admin_local.LocalRightsJson r JOIN cms_admin_local.AdminFunctions f ON f.FunctionID=r.FunctionID WHERE r.UserID=p_StaffId AND f.ActionName='TicketManager' AND r.HasAccess)
  OR NOT EXISTS(SELECT 1 FROM LocalWebGateScheduleGrants WHERE StaffId=p_StaffId AND Active AND ExpiresAtUtc>LocalWeb_UtcNow()) THEN ROLLBACK; LEAVE main; END IF;
 SET deadline=LocalWeb_UtcNow()+INTERVAL 2 HOUR;
 INSERT INTO LocalWebGateSessions VALUES(p_TokenHash,p_StaffId,stamp,LocalWeb_UtcNow(),deadline,NULL);
 COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success';
 SELECT JSON_OBJECT('ExpiresAtUtc',DATE_FORMAT(deadline,'%Y-%m-%dT%H:%i:%s.%fZ')) AS ResultJson;
END$$
CREATE PROCEDURE LocalWeb_Gate_Logout(IN p_TokenHash CHAR(64),OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
BEGIN
 UPDATE LocalWebGateSessions SET RevokedAtUtc=COALESCE(RevokedAtUtc,LocalWeb_UtcNow()) WHERE BINARY TokenHash=BINARY p_TokenHash;
 SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT JSON_OBJECT('LoggedOut',TRUE) AS ResultJson;
END$$
CREATE PROCEDURE LocalWeb_Gate_GetSchedules(IN p_TokenHash CHAR(64),OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE staffKey INT;
 SET staffKey=LocalWeb_GateStaff(p_TokenHash),p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Invalid staff session';
 IF staffKey IS NULL THEN LEAVE main; END IF;
 SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success';
 SELECT JSON_OBJECT('Items',COALESCE(JSON_ARRAYAGG(JSON_OBJECT('ScheduleId',s.ScheduleId,'ShowName',s.ShowName,'HallName',s.HallName,
  'StartTime',DATE_FORMAT(s.StartTime,'%Y-%m-%dT%H:%i:%s+07:00'),'Status',s.Status)),JSON_ARRAY())) AS ResultJson
 FROM LocalWebGateScheduleGrants g JOIN LocalScheduleRows s ON s.ScheduleId=g.ScheduleId WHERE g.StaffId=staffKey AND g.Active AND g.ExpiresAtUtc>LocalWeb_UtcNow() AND NOT s.IsDeleted;
END$$
CREATE PROCEDURE LocalWeb_Gate_Execute(IN p_Operation VARCHAR(10),IN p_TokenHash CHAR(64),IN p_ScheduleId INT,IN p_QRCode VARCHAR(50),IN p_RequestId CHAR(36),IN p_Page INT,
 OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE staffKey INT; DECLARE actorName VARCHAR(50); DECLARE mutexKey INT; DECLARE ticketKey CHAR(36); DECLARE orderKey CHAR(36);
 DECLARE ticketState VARCHAR(12); DECLARE checked DATETIME(6); DECLARE ticketSchedule INT; DECLARE requestHash CHAR(64); DECLARE oldHash CHAR(64); DECLARE oldTicket CHAR(36); DECLARE pageOffset INT;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 SET p_HttpStatus=400,p_ResponseCode=-600,p_ResponseMessage='Invalid gate request';
 IF p_Operation NOT IN ('VALIDATE','CONFIRM','HISTORY','STATS') OR p_ScheduleId IS NULL OR p_ScheduleId<=0 THEN LEAVE main; END IF;
 IF p_Operation IN ('VALIDATE','CONFIRM') AND (p_QRCode IS NULL OR NOT REGEXP_LIKE(p_QRCode,'^LW1-[A-F0-9]{40}$','c')) THEN LEAVE main; END IF;
 IF p_Operation='CONFIRM' AND (p_RequestId IS NULL OR NOT IS_UUID(p_RequestId)) THEN LEAVE main; END IF;
 IF p_Operation='HISTORY' AND (p_Page IS NULL OR p_Page<1 OR p_Page>100000) THEN LEAVE main; END IF;
 START TRANSACTION;
 SELECT ID INTO mutexKey FROM cms_admin_local.LocalAdminMutex WHERE ID=1 FOR UPDATE;
 SELECT ID INTO mutexKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 SET staffKey=LocalWeb_GateStaff(p_TokenHash);
 IF staffKey IS NULL THEN ROLLBACK; SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Invalid staff session'; LEAVE main; END IF;
 SELECT Username INTO actorName FROM cms_admin_local.AdminUsers WHERE UserID=staffKey FOR UPDATE;
 SELECT StaffId INTO mutexKey FROM LocalWebGateSessions WHERE TokenHash=p_TokenHash FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM LocalWebGateScheduleGrants WHERE StaffId=staffKey AND ScheduleId=p_ScheduleId AND Active AND ExpiresAtUtc>LocalWeb_UtcNow()) THEN
  ROLLBACK; SET p_HttpStatus=403,p_ResponseCode=-403,p_ResponseMessage='Schedule permission required'; LEAVE main;
 END IF;
 SELECT ScheduleId INTO mutexKey FROM ShowSchedules WHERE ScheduleId=p_ScheduleId FOR UPDATE;
 IF p_Operation='HISTORY' THEN
  SET pageOffset=(p_Page-1)*20;
  SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success';
  SELECT JSON_OBJECT('Total',(SELECT COUNT(*) FROM LocalWebGateActions WHERE ScheduleId=p_ScheduleId AND Action='CHECK_IN'),
   'Page',p_Page,'Items',COALESCE(JSON_ARRAYAGG(JSON_OBJECT('TicketCode',t.TicketCode,'SeatName',os.SeatName,'Actor',a.Actor,'CreatedAtUtc',DATE_FORMAT(a.CreatedAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ'))),JSON_ARRAY())) AS ResultJson
   FROM (SELECT * FROM LocalWebGateActions WHERE ScheduleId=p_ScheduleId AND Action='CHECK_IN' ORDER BY ActionId DESC LIMIT 20 OFFSET pageOffset) a
   JOIN LocalWebTickets t ON t.TicketId=a.TicketId JOIN LocalWebOrderSeats os ON os.OrderId=t.OrderId AND os.SeatId=t.SeatId;
  COMMIT; LEAVE main;
 END IF;
 IF p_Operation='STATS' THEN
  SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success';
  SELECT JSON_OBJECT('Issued',COUNT(*),'CheckedIn',COALESCE(SUM(t.CheckInAtUtc IS NOT NULL),0),'Revoked',COALESCE(SUM(t.Status='REVOKED'),0)) AS ResultJson
   FROM LocalWebTickets t JOIN LocalWebOrders o ON o.OrderId=t.OrderId WHERE o.ScheduleId=p_ScheduleId AND o.Status='CONFIRMED_LOCAL';
  COMMIT; LEAVE main;
 END IF;
 SELECT t.TicketId,t.OrderId,t.Status,t.CheckInAtUtc,o.ScheduleId INTO ticketKey,orderKey,ticketState,checked,ticketSchedule
  FROM LocalWebTickets t JOIN LocalWebOrders o ON o.OrderId=t.OrderId WHERE BINARY t.QRCode=BINARY p_QRCode AND o.Status='CONFIRMED_LOCAL' FOR UPDATE;
 IF ticketKey IS NULL OR ticketSchedule<>p_ScheduleId THEN ROLLBACK; SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Ticket not found for this schedule'; LEAVE main; END IF;
 SET requestHash=SHA2(CAST(JSON_ARRAY(p_ScheduleId,p_QRCode) AS CHAR),256);
 IF p_Operation='CONFIRM' THEN
  SELECT PayloadHash,TicketId INTO oldHash,oldTicket FROM LocalWebGateActions WHERE StaffId=staffKey AND RequestId=p_RequestId;
  IF oldHash IS NOT NULL THEN
   IF BINARY oldHash<>BINARY requestHash OR oldTicket<>ticketKey THEN ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Request key conflict'; LEAVE main; END IF;
   COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Already confirmed by this request';
   SELECT JSON_OBJECT('TicketId',ticketKey,'CheckedIn',TRUE) AS ResultJson; LEAVE main;
  END IF;
 END IF;
 IF ticketState<>'ACTIVE' OR checked IS NOT NULL THEN ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Ticket revoked or already checked in'; LEAVE main; END IF;
 IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted AND Status NOT IN ('CANCELED','ENDED') AND EndTime>SYSDATE(6)
  AND CheckInTime IS NOT NULL AND CheckInEndTime IS NOT NULL AND SYSDATE(6)>=CheckInTime AND SYSDATE(6)<=CheckInEndTime) THEN
  ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Outside check-in window'; LEAVE main;
 END IF;
 IF NOT EXISTS(SELECT 1 FROM LocalWebTickets t JOIN LocalWebOrderSeats os ON os.OrderId=t.OrderId AND os.SeatId=t.SeatId JOIN ShowSeats ss ON ss.ScheduleId=os.ScheduleId AND ss.SeatId=os.SeatId WHERE t.TicketId=ticketKey AND ss.Status='SOLD') THEN
  ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Ticket stock is inconsistent'; LEAVE main;
 END IF;
 IF p_Operation='CONFIRM' THEN
  UPDATE LocalWebTickets SET CheckInAtUtc=LocalWeb_UtcNow(),CheckInBy=staffKey WHERE TicketId=ticketKey AND CheckInAtUtc IS NULL;
  INSERT INTO LocalWebGateActions(StaffId,ScheduleId,TicketId,RequestId,PayloadHash,Action,Actor,CreatedAtUtc) VALUES(staffKey,p_ScheduleId,ticketKey,p_RequestId,requestHash,'CHECK_IN',actorName,LocalWeb_UtcNow());
 END IF;
 SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success';
 SELECT JSON_OBJECT('TicketId',t.TicketId,'TicketCode',t.TicketCode,'SeatName',os.SeatName,'ShowName',s.ShowName,'CustomerName',o.CustomerName,
  'CheckedIn',IF(t.CheckInAtUtc IS NOT NULL,CAST('true' AS JSON),CAST('false' AS JSON))) AS ResultJson
  FROM LocalWebTickets t JOIN LocalWebOrders o ON o.OrderId=t.OrderId JOIN LocalWebOrderSeats os ON os.OrderId=t.OrderId AND os.SeatId=t.SeatId JOIN LocalScheduleRows s ON s.ScheduleId=o.ScheduleId WHERE t.TicketId=ticketKey;
 COMMIT;
END$$
CREATE PROCEDURE LocalWeb_Gate_GetGrants(OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
BEGIN
 SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success';
 SELECT JSON_OBJECT('Items',COALESCE(JSON_ARRAYAGG(JSON_OBJECT('StaffId',g.StaffId,'Username',u.Username,'ScheduleId',g.ScheduleId,'Active',g.Active,'ExpiresAtUtc',DATE_FORMAT(g.ExpiresAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ'),'GrantedBy',g.GrantedBy)),JSON_ARRAY())) AS ResultJson
 FROM LocalWebGateScheduleGrants g JOIN cms_admin_local.AdminUsers u ON u.UserID=g.StaffId;
END$$
CREATE PROCEDURE LocalWeb_Gate_SetGrant(IN p_StaffId INT,IN p_ScheduleId INT,IN p_Active BOOLEAN,IN p_ExpiresAtUtc DATETIME(6),IN p_Reason VARCHAR(255),IN p_RequestId CHAR(36),IN p_ActorId INT,IN p_Actor VARCHAR(50),OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexKey INT; DECLARE oldHash CHAR(64); DECLARE requestHash CHAR(64);
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 SET p_HttpStatus=400,p_ResponseCode=-600,p_ResponseMessage='Invalid schedule grant';
 IF p_StaffId IS NULL OR p_StaffId<=0 OR p_ScheduleId IS NULL OR p_ScheduleId<=0 OR p_Active IS NULL OR p_Active NOT IN (0,1) OR p_RequestId IS NULL OR NOT IS_UUID(p_RequestId)
  OR NULLIF(TRIM(p_Reason),'') IS NULL OR p_ExpiresAtUtc IS NULL OR p_ExpiresAtUtc<=LocalWeb_UtcNow() OR p_ExpiresAtUtc>LocalWeb_UtcNow()+INTERVAL 7 DAY THEN LEAVE main; END IF;
 START TRANSACTION;
 SELECT ID INTO mutexKey FROM cms_admin_local.LocalAdminMutex WHERE ID=1 FOR UPDATE;
 SELECT ID INTO mutexKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM cms_admin_local.AdminUsers WHERE UserID=p_ActorId AND BINARY Username=BINARY p_Actor AND Status AND NOT IsLock AND NOT IsDeleted)
  OR NOT EXISTS(SELECT 1 FROM cms_admin_local.LocalRightsJson r JOIN cms_admin_local.AdminFunctions f ON f.FunctionID=r.FunctionID WHERE r.UserID=p_ActorId AND f.ActionName='TicketManager' AND r.HasAccess AND JSON_EXTRACT(r.Document,'$.is_update')=TRUE) THEN
  ROLLBACK; SET p_HttpStatus=403,p_ResponseCode=-403,p_ResponseMessage='Staff permission required'; LEAVE main; END IF;
 IF NOT EXISTS(SELECT 1 FROM cms_admin_local.AdminUsers u WHERE u.UserID=p_StaffId AND Status AND NOT IsLock AND NOT IsDeleted)
  OR NOT EXISTS(SELECT 1 FROM cms_admin_local.LocalRightsJson r JOIN cms_admin_local.AdminFunctions f ON f.FunctionID=r.FunctionID WHERE r.UserID=p_StaffId AND f.ActionName='TicketManager' AND r.HasAccess)
  OR NOT EXISTS(SELECT 1 FROM LocalScheduleSnapshots sn JOIN ShowSchedules s ON s.ScheduleId=sn.ScheduleId WHERE sn.ScheduleId=p_ScheduleId AND NOT s.IsDeleted) THEN
  ROLLBACK; SET p_ResponseMessage='Staff or schedule not available'; LEAVE main; END IF;
 SET requestHash=SHA2(CAST(JSON_ARRAY(p_StaffId,p_ScheduleId,p_Active,p_ExpiresAtUtc,p_Reason) AS CHAR),256);
 SELECT PayloadHash INTO oldHash FROM LocalWebGateActions WHERE StaffId=p_ActorId AND RequestId=p_RequestId;
 IF oldHash IS NOT NULL THEN
  IF BINARY oldHash<>BINARY requestHash THEN ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Request key conflict'; LEAVE main; END IF;
  COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT JSON_OBJECT('Saved',TRUE) AS ResultJson; LEAVE main;
 END IF;
 INSERT INTO LocalWebGateScheduleGrants VALUES(p_StaffId,p_ScheduleId,p_Active,p_ExpiresAtUtc,p_Actor,LocalWeb_UtcNow())
  ON DUPLICATE KEY UPDATE Active=p_Active,ExpiresAtUtc=p_ExpiresAtUtc,GrantedBy=p_Actor,ModifiedAtUtc=LocalWeb_UtcNow();
 INSERT INTO LocalWebGateActions(StaffId,ScheduleId,RequestId,PayloadHash,Action,Actor,Reason,CreatedAtUtc) VALUES(p_ActorId,p_ScheduleId,p_RequestId,requestHash,'GRANT',p_Actor,p_Reason,LocalWeb_UtcNow());
 COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT JSON_OBJECT('Saved',TRUE) AS ResultJson;
END$$
DELIMITER ;
INSERT INTO SchemaVersions(Version,Description) VALUES(22,'Separate local web-ticket staff gate provider');
