USE ticket_local;
-- Existing DEC-A23 revocation semantics, applied to the separate web-ticket provider.
DELIMITER $$
CREATE PROCEDURE LocalWeb_Order_RevokeTicket(IN p_TicketId CHAR(36),IN p_RequestId CHAR(36),IN p_Reason VARCHAR(255),IN p_ActorId INT,IN p_Actor VARCHAR(50),OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexKey INT; DECLARE orderKey CHAR(36); DECLARE ticketState VARCHAR(12); DECLARE checked DATETIME(6);
 DECLARE requestHash CHAR(64); DECLARE oldHash CHAR(64); DECLARE scopeKey VARCHAR(64);
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 SET p_HttpStatus=400,p_ResponseCode=-600,p_ResponseMessage='Invalid revocation request';
 IF p_TicketId IS NULL OR NOT IS_UUID(p_TicketId) OR p_RequestId IS NULL OR NOT IS_UUID(p_RequestId) OR NULLIF(TRIM(p_Reason),'') IS NULL THEN LEAVE main; END IF;
 START TRANSACTION;
 SELECT ID INTO mutexKey FROM cms_admin_local.LocalAdminMutex WHERE ID=1 FOR UPDATE;
 SELECT ID INTO mutexKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM cms_admin_local.AdminUsers WHERE UserID=p_ActorId AND BINARY Username=BINARY p_Actor AND Status AND NOT IsLock AND NOT IsDeleted)
  OR NOT EXISTS(SELECT 1 FROM cms_admin_local.LocalRightsJson r JOIN cms_admin_local.AdminFunctions f ON f.FunctionID=r.FunctionID WHERE r.UserID=p_ActorId AND f.ActionName='TicketManager' AND r.HasAccess AND JSON_EXTRACT(r.Document,'$.is_update')=TRUE) THEN
  ROLLBACK; SET p_HttpStatus=403,p_ResponseCode=-403,p_ResponseMessage='Staff permission required'; LEAVE main; END IF;
 SELECT OrderId,Status,CheckInAtUtc INTO orderKey,ticketState,checked FROM LocalWebTickets WHERE TicketId=p_TicketId FOR UPDATE;
 IF orderKey IS NULL THEN ROLLBACK; SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Ticket not found'; LEAVE main; END IF;
 SET scopeKey=CONCAT('A:',p_ActorId),requestHash=SHA2(CAST(JSON_ARRAY('REVOKE',p_TicketId,p_Reason) AS CHAR),256);
 SELECT PayloadHash INTO oldHash FROM LocalWebOrderRequests WHERE ActorScope=scopeKey AND RequestId=p_RequestId;
 IF oldHash IS NOT NULL THEN
  IF BINARY oldHash<>BINARY requestHash THEN ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Request key conflict'; LEAVE main; END IF;
  COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT JSON_OBJECT('Revoked',TRUE) AS ResultJson; LEAVE main;
 END IF;
 IF checked IS NOT NULL OR ticketState<>'ACTIVE' THEN ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Ticket already used or revoked'; LEAVE main; END IF;
 UPDATE LocalWebTickets SET Status='REVOKED' WHERE TicketId=p_TicketId;
 INSERT INTO LocalWebOrderRequests VALUES(scopeKey,p_RequestId,requestHash,orderKey,LocalWeb_UtcNow());
 INSERT INTO LocalWebOrderActions(OrderId,Action,Actor,Reason,CreatedAtUtc) VALUES(orderKey,'REVOKE_TICKET',p_Actor,p_Reason,LocalWeb_UtcNow());
 COMMIT; SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success'; SELECT JSON_OBJECT('Revoked',TRUE) AS ResultJson;
END$$
DELIMITER ;
INSERT INTO SchemaVersions(Version,Description) VALUES(23,'Local web-ticket revocation without refund or stock release');
