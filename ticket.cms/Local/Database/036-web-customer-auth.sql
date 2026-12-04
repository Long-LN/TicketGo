USE ticket_local;
-- WEB-DEC-03/review07 A. Only new local web routines; preserve customer/schema contracts.
DELIMITER $$
CREATE PROCEDURE LocalWeb_CustomerAuth_FindCredential(IN p_Username VARCHAR(100))
BEGIN
 SELECT UserId,PasswordHash,UserStatus,IsDeleted FROM LocalCustomers
 WHERE NOT IsDeleted AND (Email=LOWER(TRIM(p_Username)) COLLATE utf8mb4_0900_as_ci OR Phone=TRIM(p_Username)) LIMIT 1;
END$$

CREATE PROCEDURE LocalWeb_CustomerAuth_CreateSession(
 IN p_UserId INT,IN p_ExpectedPasswordHash VARCHAR(255),IN p_SessionId CHAR(36),IN p_ExpiresAtUtc DATETIME(6),
 OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE foundId INT DEFAULT NULL;
 DECLARE storedHash VARCHAR(255);
 DECLARE storedStatus INT;
 DECLARE deleted BOOLEAN;
 DECLARE CONTINUE HANDLER FOR NOT FOUND SET foundId=NULL;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 SET p_ResponseCode=-8102,p_ResponseMessage='Invalid local credentials';
 START TRANSACTION;
 SELECT c.UserId,c.PasswordHash,c.UserStatus,c.IsDeleted INTO foundId,storedHash,storedStatus,deleted
 FROM LocalCustomers c WHERE c.UserId=p_UserId FOR UPDATE;
 IF foundId IS NULL OR storedStatus<>1 OR deleted OR BINARY storedHash<>BINARY p_ExpectedPasswordHash
  OR p_ExpectedPasswordHash IS NULL OR p_SessionId IS NULL OR NOT IS_UUID(p_SessionId)
  OR p_ExpiresAtUtc IS NULL OR p_ExpiresAtUtc<=UTC_TIMESTAMP(6) THEN
  ROLLBACK;
  SELECT UserId,Fullname,Email,Phone,MaxTicketPerOrder,UTC_TIMESTAMP(6) AS ExpiresAtUtc FROM LocalCustomers WHERE FALSE;
  LEAVE main;
 END IF;
 SET p_ExpiresAtUtc=LEAST(p_ExpiresAtUtc,UTC_TIMESTAMP(6)+INTERVAL 2 HOUR);
 INSERT INTO LocalCustomerSessions(SessionId,UserId,CreatedAt,ExpiresAt) VALUES(p_SessionId,p_UserId,UTC_TIMESTAMP(6),p_ExpiresAtUtc);
 UPDATE LocalCustomers SET LastLogin=NOW() WHERE UserId=p_UserId;
 SET p_ResponseCode=1,p_ResponseMessage='Success';
 COMMIT;
 SELECT c.UserId,c.Fullname,c.Email,c.Phone,c.MaxTicketPerOrder,s.ExpiresAt AS ExpiresAtUtc
 FROM LocalCustomers c JOIN LocalCustomerSessions s ON s.UserId=c.UserId
 WHERE c.UserId=p_UserId AND s.SessionId=p_SessionId;
END$$

CREATE PROCEDURE LocalWeb_CustomerAuth_ValidateSession(IN p_UserId INT,IN p_SessionId CHAR(36))
BEGIN
 SELECT c.UserId,c.Fullname,c.Email,c.Phone,c.MaxTicketPerOrder,s.ExpiresAt AS ExpiresAtUtc
 FROM LocalCustomers c JOIN LocalCustomerSessions s ON s.UserId=c.UserId
 WHERE c.UserId=p_UserId AND s.SessionId=p_SessionId AND s.RevokedAt IS NULL
 AND s.ExpiresAt>UTC_TIMESTAMP(6) AND NOT c.IsDeleted AND c.UserStatus=1;
END$$

CREATE PROCEDURE LocalWeb_CustomerAuth_RevokeSession(IN p_UserId INT,IN p_SessionId CHAR(36))
BEGIN
 UPDATE LocalCustomerSessions SET RevokedAt=UTC_TIMESTAMP(6),RevokedBy='local-web',RevocationReason='logout'
 WHERE UserId=p_UserId AND SessionId=p_SessionId AND RevokedAt IS NULL;
END$$
DELIMITER ;
INSERT INTO SchemaVersions(Version,Description) VALUES(19,'Local public customer login and fixed revocable sessions');
