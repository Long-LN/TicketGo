USE ticket_local;
-- Approved19/11 contract23: profile and filtered event projections; no QR/customer contact in outputs.
DELIMITER $$
CREATE PROCEDURE LocalWeb_Gate_Read(IN p_Operation VARCHAR(12),IN p_TokenHash CHAR(64),IN p_ScheduleId INT,IN p_Keyword VARCHAR(100),IN p_EventId BIGINT,IN p_Page INT,
 OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE staffKey INT; DECLARE mutexKey INT; DECLARE actorName VARCHAR(50); DECLARE pageOffset BIGINT;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 SET p_HttpStatus=400,p_ResponseCode=-600,p_ResponseMessage='Invalid gate read request';
 SET p_Keyword=COALESCE(TRIM(p_Keyword),'');
 IF p_Operation NOT IN ('PROFILE','HISTORY','DETAIL') OR p_Page IS NULL OR p_Page<1 OR p_Page>100000
  OR (p_Operation<>'PROFILE' AND (p_ScheduleId IS NULL OR p_ScheduleId<=0))
  OR (p_Operation='DETAIL' AND (p_EventId IS NULL OR p_EventId<=0)) THEN LEAVE main; END IF;
 START TRANSACTION;
 SELECT ID INTO mutexKey FROM cms_admin_local.LocalAdminMutex WHERE ID=1 FOR UPDATE;
 SELECT ID INTO mutexKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 SET staffKey=LocalWeb_GateStaff(p_TokenHash);
 IF staffKey IS NULL THEN ROLLBACK; SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Invalid staff session'; LEAVE main; END IF;
 SELECT Username INTO actorName FROM cms_admin_local.AdminUsers WHERE UserID=staffKey FOR UPDATE;
 SELECT StaffId INTO mutexKey FROM LocalWebGateSessions WHERE TokenHash=p_TokenHash FOR UPDATE;
 IF p_Operation='PROFILE' THEN
  IF NOT EXISTS(SELECT 1 FROM LocalWebGateScheduleGrants WHERE StaffId=staffKey AND Active AND ExpiresAtUtc>LocalWeb_UtcNow()) THEN
   ROLLBACK; SET p_HttpStatus=403,p_ResponseCode=-403,p_ResponseMessage='Active schedule permission required'; LEAVE main;
  END IF;
  SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success';
  SELECT JSON_OBJECT('Username',actorName,'ExpiresAtUtc',DATE_FORMAT(ExpiresAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ')) AS ResultJson FROM LocalWebGateSessions WHERE TokenHash=p_TokenHash;
  COMMIT; LEAVE main;
 END IF;
 IF NOT EXISTS(SELECT 1 FROM LocalWebGateScheduleGrants WHERE StaffId=staffKey AND ScheduleId=p_ScheduleId AND Active AND ExpiresAtUtc>LocalWeb_UtcNow()) THEN
  ROLLBACK; SET p_HttpStatus=403,p_ResponseCode=-403,p_ResponseMessage='Schedule permission required'; LEAVE main;
 END IF;
 SELECT ScheduleId INTO mutexKey FROM ShowSchedules WHERE ScheduleId=p_ScheduleId FOR UPDATE;
 IF p_Operation='DETAIL' THEN
  IF NOT EXISTS(SELECT 1 FROM LocalWebGateActions WHERE ActionId=p_EventId AND ScheduleId=p_ScheduleId AND Action='CHECK_IN') THEN
   ROLLBACK; SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Event not found'; LEAVE main;
  END IF;
  SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success';
  SELECT JSON_OBJECT('EventId',a.ActionId,'TicketCode',t.TicketCode,'SeatName',os.SeatName,'Actor',a.Actor,
   'ShowName',sh.ShowName,'StartTime',CONCAT(DATE_FORMAT(s.StartTime,'%Y-%m-%dT%H:%i:%s'),'+07:00'),
   'CreatedAtUtc',DATE_FORMAT(a.CreatedAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ')) AS ResultJson
   FROM LocalWebGateActions a JOIN LocalWebTickets t ON t.TicketId=a.TicketId
   JOIN LocalWebOrderSeats os ON os.OrderId=t.OrderId AND os.SeatId=t.SeatId
   JOIN ShowSchedules s ON s.ScheduleId=a.ScheduleId JOIN Shows sh ON sh.ShowID=s.ShowID WHERE a.ActionId=p_EventId;
  COMMIT; LEAVE main;
 END IF;
 SET pageOffset=(p_Page-1)*20;
 SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success';
 SELECT JSON_OBJECT('Total',(SELECT COUNT(*) FROM LocalWebGateActions a JOIN LocalWebTickets t ON t.TicketId=a.TicketId
   JOIN LocalWebOrderSeats os ON os.OrderId=t.OrderId AND os.SeatId=t.SeatId WHERE a.ScheduleId=p_ScheduleId AND a.Action='CHECK_IN'
    AND (p_Keyword='' OR LOCATE(LOWER(p_Keyword),LOWER(t.TicketCode))>0 OR LOCATE(LOWER(p_Keyword),LOWER(os.SeatName))>0 OR LOCATE(LOWER(p_Keyword),LOWER(a.Actor))>0)),
   'Page',p_Page,'Items',COALESCE(JSON_ARRAYAGG(JSON_OBJECT('EventId',a.ActionId,'TicketCode',a.TicketCode,'SeatName',a.SeatName,'Actor',a.Actor,
    'CreatedAtUtc',DATE_FORMAT(a.CreatedAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ'))),JSON_ARRAY())) AS ResultJson
 FROM (SELECT a.ActionId,t.TicketCode,os.SeatName,a.Actor,a.CreatedAtUtc FROM LocalWebGateActions a
  JOIN LocalWebTickets t ON t.TicketId=a.TicketId JOIN LocalWebOrderSeats os ON os.OrderId=t.OrderId AND os.SeatId=t.SeatId
  WHERE a.ScheduleId=p_ScheduleId AND a.Action='CHECK_IN'
   AND (p_Keyword='' OR LOCATE(LOWER(p_Keyword),LOWER(t.TicketCode))>0 OR LOCATE(LOWER(p_Keyword),LOWER(os.SeatName))>0 OR LOCATE(LOWER(p_Keyword),LOWER(a.Actor))>0)
  ORDER BY a.ActionId DESC LIMIT 20 OFFSET pageOffset) a;
 COMMIT;
END$$
DELIMITER ;
INSERT INTO SchemaVersions(Version,Description) VALUES('28','Live-granted Gate profile filtered history and event detail read');
