USE ticket_local;
-- Approved19/11 contract23. Owner/session required on every operation; no changes to legacy CMS SPs.
DELIMITER $$
CREATE PROCEDURE LocalWeb_CustomerProfile_Get(IN p_UserId INT,IN p_SessionId CHAR(36))
BEGIN
 SELECT c.UserId,c.Fullname,c.Email,c.Phone,c.MaxTicketPerOrder,c.DoB,
  CASE c.Gender WHEN 1 THEN 1 WHEN 2 THEN 0 WHEN 3 THEN 2 ELSE NULL END AS Gender,s.ExpiresAt AS ExpiresAtUtc
 FROM LocalCustomers c JOIN LocalCustomerSessions s ON s.UserId=c.UserId
 WHERE c.UserId=p_UserId AND s.SessionId=p_SessionId AND s.RevokedAt IS NULL AND s.ExpiresAt>UTC_TIMESTAMP(6)
  AND NOT c.IsDeleted AND c.UserStatus=1;
END$$
CREATE PROCEDURE LocalWeb_CustomerProfile_Credential(IN p_UserId INT,IN p_SessionId CHAR(36))
BEGIN
 SELECT c.UserId,c.PasswordHash,c.UserStatus,c.IsDeleted FROM LocalCustomers c JOIN LocalCustomerSessions s ON s.UserId=c.UserId
 WHERE c.UserId=p_UserId AND s.SessionId=p_SessionId AND s.RevokedAt IS NULL AND s.ExpiresAt>UTC_TIMESTAMP(6)
  AND NOT c.IsDeleted AND c.UserStatus=1;
END$$
CREATE PROCEDURE LocalWeb_CustomerProfile_Update(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_Fullname VARCHAR(50),IN p_Email VARCHAR(100),IN p_Phone VARCHAR(16),IN p_DoB DATE,IN p_Gender TINYINT,
 OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE ownerKey INT DEFAULT NULL; DECLARE actorName VARCHAR(50);
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-409,p_ResponseMessage='Email hoặc số điện thoại đã tồn tại'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 SET p_ResponseCode=-600,p_ResponseMessage='Thông tin hồ sơ không hợp lệ';
 SET p_Fullname=TRIM(p_Fullname),p_Email=LOWER(TRIM(p_Email)),p_Phone=TRIM(p_Phone);
 IF LEFT(p_Phone,3)='+84' THEN SET p_Phone=CONCAT('0',SUBSTRING(p_Phone,4)); END IF;
 IF p_UserId IS NULL OR p_UserId<=0 OR p_SessionId IS NULL OR NOT IS_UUID(p_SessionId)
  OR COALESCE(p_Fullname,'')='' OR COALESCE(p_Email,'')='' OR p_Email NOT REGEXP '^[^[:space:]@]+@[^[:space:]@]+[.][^[:space:]@]+$'
  OR COALESCE(p_Phone,'') NOT REGEXP '^0[0-9]{9,10}$' OR p_DoB>DATE(UTC_TIMESTAMP()+INTERVAL 7 HOUR)
  OR (p_Gender IS NOT NULL AND p_Gender NOT IN (0,1,2)) THEN LEAVE main; END IF;
 START TRANSACTION;
 SELECT UserId INTO ownerKey FROM LocalCustomers WHERE UserId=p_UserId AND UserStatus=1 AND NOT IsDeleted FOR UPDATE;
 IF ownerKey IS NULL OR NOT EXISTS(SELECT 1 FROM LocalCustomerSessions WHERE SessionId=p_SessionId AND UserId=p_UserId AND RevokedAt IS NULL AND ExpiresAt>UTC_TIMESTAMP(6) FOR UPDATE) THEN
  ROLLBACK; SET p_ResponseCode=-8102,p_ResponseMessage='Phiên đăng nhập không hợp lệ'; LEAVE main;
 END IF;
 SET actorName=CONCAT('customer:',p_UserId);
 UPDATE LocalCustomers SET Fullname=p_Fullname,Email=p_Email,Phone=p_Phone,DoB=p_DoB,
  Gender=CASE p_Gender WHEN 1 THEN 1 WHEN 0 THEN 2 WHEN 2 THEN 3 ELSE NULL END,ModifiedBy=actorName,ModifiedAt=NOW(6) WHERE UserId=p_UserId;
 INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Details) VALUES('CUSTOMER',p_UserId,'WEB_PROFILE_UPDATE',actorName,JSON_OBJECT('source','LOCAL_OWNER'));
 SET p_ResponseCode=1,p_ResponseMessage='Đã cập nhật hồ sơ'; COMMIT;
END$$
CREATE PROCEDURE LocalWeb_CustomerProfile_Password(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_ExpectedHash VARCHAR(255),IN p_NewHash VARCHAR(255),
 OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE storedHash VARCHAR(255) DEFAULT NULL; DECLARE actorName VARCHAR(50);
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 SET p_ResponseCode=-8102,p_ResponseMessage='Không thể đổi mật khẩu. Vui lòng kiểm tra thông tin và phiên đăng nhập';
 IF p_UserId IS NULL OR p_UserId<=0 OR p_SessionId IS NULL OR NOT IS_UUID(p_SessionId) OR p_ExpectedHash IS NULL OR p_NewHash IS NULL
  OR NOT REGEXP_LIKE(p_NewHash,'^pbkdf2-sha256[$]v1[$]600000[$][A-Za-z0-9+/]{22}==[$][A-Za-z0-9+/]{43}=$','c') THEN LEAVE main; END IF;
 START TRANSACTION;
 SELECT PasswordHash INTO storedHash FROM LocalCustomers WHERE UserId=p_UserId AND UserStatus=1 AND NOT IsDeleted FOR UPDATE;
 IF storedHash IS NULL OR BINARY storedHash<>BINARY p_ExpectedHash
  OR NOT EXISTS(SELECT 1 FROM LocalCustomerSessions WHERE SessionId=p_SessionId AND UserId=p_UserId AND RevokedAt IS NULL AND ExpiresAt>UTC_TIMESTAMP(6) FOR UPDATE) THEN ROLLBACK; LEAVE main; END IF;
 SET actorName=CONCAT('customer:',p_UserId);
 UPDATE LocalCustomers SET PasswordHash=p_NewHash,ModifiedBy=actorName,ModifiedAt=NOW(6) WHERE UserId=p_UserId;
 UPDATE LocalCustomerSessions SET RevokedAt=UTC_TIMESTAMP(6),RevokedBy=actorName,RevocationReason='PASSWORD_CHANGED' WHERE UserId=p_UserId AND RevokedAt IS NULL;
 INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Details) VALUES('CUSTOMER',p_UserId,'WEB_PASSWORD_CHANGE',actorName,JSON_OBJECT('sessions_revoked',TRUE));
 SET p_ResponseCode=1,p_ResponseMessage='Đã đổi mật khẩu. Vui lòng đăng nhập lại'; COMMIT;
END$$
DELIMITER ;
INSERT INTO SchemaVersions(Version,Description) VALUES('27','Owner profile and current-password change with atomic session revocation');
