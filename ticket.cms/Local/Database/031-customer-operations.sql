USE ticket_local;
-- DEC-A23 items11-13/16; entirely new customer storage, no imported staff.
CREATE TABLE LocalCustomers(
 UserId INT AUTO_INCREMENT PRIMARY KEY,UserCode VARCHAR(50) NOT NULL UNIQUE,
 Email VARCHAR(100) COLLATE utf8mb4_0900_as_ci NOT NULL,Phone VARCHAR(16) NOT NULL,
 PasswordHash VARCHAR(255) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
 Fullname VARCHAR(50) NOT NULL,DoB DATE NULL,Gender TINYINT NULL,
 MaxTicketPerOrder INT NOT NULL,UserStatus INT NOT NULL DEFAULT 1,IsDeleted BOOLEAN NOT NULL DEFAULT FALSE,
 ActiveEmail VARCHAR(100) COLLATE utf8mb4_0900_as_ci GENERATED ALWAYS AS(IF(IsDeleted,NULL,Email)) STORED,
 ActivePhone VARCHAR(16) GENERATED ALWAYS AS(IF(IsDeleted,NULL,Phone)) STORED,
 CreatedBy VARCHAR(50) NOT NULL,CreateAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
 ModifiedBy VARCHAR(50) NULL,ModifiedAt DATETIME(6) NULL,DeletedBy VARCHAR(50) NULL,DeletedAt DATETIME(6) NULL,
 DeleteReason VARCHAR(255) NULL,LastLogin DATETIME NULL,
 UNIQUE KEY UX_LocalCustomer_Email(ActiveEmail),UNIQUE KEY UX_LocalCustomer_Phone(ActivePhone),
 CHECK(MaxTicketPerOrder>0),CHECK(UserStatus IN (1,0,-2)),CHECK(Gender IS NULL OR Gender IN (1,2,3))) ENGINE=InnoDB;
CREATE TABLE LocalCustomerSessions(
 SessionId CHAR(36) CHARACTER SET ascii PRIMARY KEY,UserId INT NOT NULL,
 CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),ExpiresAt DATETIME(6) NOT NULL,
 RevokedAt DATETIME(6) NULL,RevokedBy VARCHAR(50) NULL,RevocationReason VARCHAR(50) NULL,
 FOREIGN KEY(UserId) REFERENCES LocalCustomers(UserId),KEY IX_CustomerSession(UserId,RevokedAt)) ENGINE=InnoDB;
CREATE VIEW LocalCustomerOrderReadRows AS
 SELECT CAST(NULL AS SIGNED) AS UserId,CAST(NULL AS SIGNED) AS OrderID,CAST(NULL AS CHAR(50)) AS OrderCode,
 CAST(NULL AS DATETIME) AS OrderTime,CAST(NULL AS DECIMAL(18,0)) AS SubtotalAmount,
 CAST(NULL AS DECIMAL(18,0)) AS DiscountAmount,CAST(NULL AS DECIMAL(18,0)) AS TotalAmount,
 CAST(NULL AS CHAR(20)) AS Status,CAST(NULL AS CHAR(50)) AS PaymentCode,CAST(NULL AS CHAR(30)) AS PaymentMethod,
 CAST(NULL AS SIGNED) AS ScheduleId,CAST(NULL AS DATETIME) AS ScheduleTime,
 CAST(NULL AS CHAR(255)) AS ShowName,CAST(NULL AS SIGNED) AS TicketCount WHERE FALSE;
CREATE VIEW LocalCustomerRows AS SELECT
 c.UserId,c.UserCode,c.Email,c.Phone,c.Fullname,c.DoB,
 CASE c.Gender WHEN 1 THEN 1 WHEN 2 THEN 0 WHEN 3 THEN 2 ELSE NULL END AS Gender,
 CASE c.Gender WHEN 1 THEN 'Nam' WHEN 2 THEN 'Nữ' WHEN 3 THEN 'Khác' ELSE '' END AS GenderName,
 c.UserStatus,CASE WHEN c.UserStatus=1 THEN 'ACTIVE' WHEN c.UserStatus=-2 THEN 'LOCKED' ELSE 'INACTIVE' END AS StatusCode,
 CASE WHEN c.IsDeleted THEN 'Đã xóa' WHEN c.UserStatus=1 THEN 'Hoạt động' ELSE 'Đã khóa' END AS StatusName,
 c.IsDeleted,c.MaxTicketPerOrder,'LIMITED' AS LimitType,CAST(c.MaxTicketPerOrder AS CHAR) AS LimitValue,
 CONCAT(c.MaxTicketPerOrder,' vé/đơn') AS LimitBadgeText,c.LastLogin,c.CreateAt,
 (SELECT COUNT(*) FROM LocalCustomerOrderReadRows o WHERE o.UserId=c.UserId) AS TotalOrders,
 COALESCE((SELECT SUM(o.TotalAmount) FROM LocalCustomerOrderReadRows o WHERE o.UserId=c.UserId AND o.Status IN ('PAID','COMPLETED')),0) AS TotalSpent,
 (SELECT COUNT(*) FROM LocalCustomerOrderReadRows o WHERE o.UserId=c.UserId AND o.Status IN ('PAID','COMPLETED')) AS PaidOrders,
 (SELECT COUNT(*) FROM LocalCustomerOrderReadRows o WHERE o.UserId=c.UserId AND o.Status='REFUNDED') AS RefundedOrders,
 (SELECT MAX(o.OrderTime) FROM LocalCustomerOrderReadRows o WHERE o.UserId=c.UserId) AS LastOrderTime
 FROM LocalCustomers c;
DELIMITER $$
DROP PROCEDURE IF EXISTS CMS_SP_User_Insert$$
CREATE PROCEDURE CMS_SP_User_Insert(IN p_UserCode VARCHAR(50),IN p_Email VARCHAR(100),IN p_Password VARCHAR(255),IN p_Fullname VARCHAR(50),IN p_Phone VARCHAR(16),IN p_DoB DATE,IN p_Gender TINYINT,IN p_MaxTicketPerOrder INT,IN p_CreatedBy VARCHAR(50),OUT p_NewUserId INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
DECLARE lockedId INT DEFAULT NULL;
DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Email, số điện thoại hoặc mã khách đã tồn tại'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99,p_ResponseMessage='Không thể xử lý khách hàng local'; END;
 SET p_ResponseCode=-2,p_ResponseMessage='Thông tin không hợp lệ'; START TRANSACTION;
SET p_NewUserId=NULL;
SET p_Email=LOWER(TRIM(p_Email)),p_Phone=TRIM(p_Phone),p_Fullname=TRIM(p_Fullname);
 IF LEFT(p_Phone,3)='+84' THEN SET p_Phone=CONCAT('0',SUBSTRING(p_Phone,4)); END IF;
IF p_Email IS NULL OR p_Email NOT REGEXP '^[^[:space:]@]+@[^[:space:]@]+[.][^[:space:]@]+$' THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Email không hợp lệ'; LEAVE main; END IF;
IF p_Phone IS NULL OR p_Phone NOT REGEXP '^0[0-9]{9,10}$' THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Số điện thoại không hợp lệ'; LEAVE main; END IF;
IF p_Fullname IS NULL OR p_Fullname='' THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Họ tên không được để trống'; LEAVE main; END IF;
IF p_MaxTicketPerOrder IS NULL OR p_MaxTicketPerOrder<=0 THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Hạn mức phải là số nguyên dương'; LEAVE main; END IF;
IF p_DoB>CURDATE() THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Ngày sinh không hợp lệ'; LEAVE main; END IF;
IF p_Gender IS NOT NULL AND p_Gender NOT IN (1,2,3) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Giới tính không hợp lệ'; LEAVE main; END IF;
IF NULLIF(TRIM(p_UserCode),'') IS NULL THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Thiếu mã khách hàng'; LEAVE main; END IF;
IF NULLIF(TRIM(p_CreatedBy),'') IS NULL THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Thiếu người thực hiện'; LEAVE main; END IF;
IF p_Password IS NULL OR p_Password NOT REGEXP '^pbkdf2-sha256[$]v1[$]600000[$][A-Za-z0-9+/]{22}==[$][A-Za-z0-9+/]{43}=$' THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Định dạng mật khẩu local không hợp lệ'; LEAVE main; END IF;
INSERT INTO LocalCustomers(UserCode,Email,PasswordHash,Fullname,Phone,DoB,Gender,MaxTicketPerOrder,CreatedBy)
 VALUES(p_UserCode,p_Email,p_Password,p_Fullname,p_Phone,p_DoB,p_Gender,p_MaxTicketPerOrder,p_CreatedBy);
 SET p_NewUserId=LAST_INSERT_ID();
INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Reason,Details) SELECT 'CUSTOMER',UserId,'INSERT',p_CreatedBy,NULL,JSON_OBJECT('status',UserStatus,'deleted',IsDeleted,'limit',MaxTicketPerOrder) FROM LocalCustomers WHERE UserId=p_NewUserId;
COMMIT; SET p_ResponseCode=1,p_ResponseMessage='Thành công';
END$$

DROP PROCEDURE IF EXISTS CMS_SP_User_Update$$
CREATE PROCEDURE CMS_SP_User_Update(IN p_UserId INT,IN p_UserCode VARCHAR(50),IN p_Email VARCHAR(100),IN p_Fullname VARCHAR(50),IN p_Phone VARCHAR(16),IN p_DoB DATE,IN p_Gender TINYINT,IN p_MaxTicketPerOrder INT,IN p_Password VARCHAR(255),IN p_ModifiedBy VARCHAR(50),OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
DECLARE lockedId INT DEFAULT NULL;
DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Email, số điện thoại hoặc mã khách đã tồn tại'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99,p_ResponseMessage='Không thể xử lý khách hàng local'; END;
 SET p_ResponseCode=-2,p_ResponseMessage='Thông tin không hợp lệ'; START TRANSACTION;
SELECT UserId INTO lockedId FROM LocalCustomers WHERE UserId=p_UserId AND NOT IsDeleted FOR UPDATE;
IF lockedId IS NULL THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Khách hàng không tồn tại'; LEAVE main; END IF;
SET p_Email=LOWER(TRIM(p_Email)),p_Phone=TRIM(p_Phone),p_Fullname=TRIM(p_Fullname);
 IF LEFT(p_Phone,3)='+84' THEN SET p_Phone=CONCAT('0',SUBSTRING(p_Phone,4)); END IF;
IF p_Email IS NULL OR p_Email NOT REGEXP '^[^[:space:]@]+@[^[:space:]@]+[.][^[:space:]@]+$' THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Email không hợp lệ'; LEAVE main; END IF;
IF p_Phone IS NULL OR p_Phone NOT REGEXP '^0[0-9]{9,10}$' THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Số điện thoại không hợp lệ'; LEAVE main; END IF;
IF p_Fullname IS NULL OR p_Fullname='' THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Họ tên không được để trống'; LEAVE main; END IF;
IF p_MaxTicketPerOrder IS NULL OR p_MaxTicketPerOrder<=0 THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Hạn mức phải là số nguyên dương'; LEAVE main; END IF;
IF p_DoB>CURDATE() THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Ngày sinh không hợp lệ'; LEAVE main; END IF;
IF p_Gender IS NOT NULL AND p_Gender NOT IN (1,2,3) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Giới tính không hợp lệ'; LEAVE main; END IF;
IF NULLIF(TRIM(p_ModifiedBy),'') IS NULL THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Thiếu người thực hiện'; LEAVE main; END IF;
IF COALESCE(p_Password,'')<>'' AND (p_Password IS NULL OR p_Password NOT REGEXP '^pbkdf2-sha256[$]v1[$]600000[$][A-Za-z0-9+/]{22}==[$][A-Za-z0-9+/]{43}=$') THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Định dạng mật khẩu local không hợp lệ'; LEAVE main; END IF;
IF COALESCE(p_UserCode,'')<>'' AND p_UserCode<>(SELECT UserCode FROM LocalCustomers WHERE UserId=p_UserId) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Không được đổi mã khách hàng'; LEAVE main; END IF;
UPDATE LocalCustomers SET Email=p_Email,Fullname=p_Fullname,Phone=p_Phone,DoB=p_DoB,Gender=p_Gender,
 MaxTicketPerOrder=p_MaxTicketPerOrder,PasswordHash=IF(COALESCE(p_Password,'')='',PasswordHash,p_Password),ModifiedBy=p_ModifiedBy,ModifiedAt=NOW(6) WHERE UserId=p_UserId;
 IF COALESCE(p_Password,'')<>'' THEN
UPDATE LocalCustomerSessions SET RevokedAt=NOW(6),RevokedBy=p_ModifiedBy,RevocationReason='PASSWORD_CHANGED' WHERE UserId=p_UserId AND RevokedAt IS NULL;
END IF;
INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Reason,Details) SELECT 'CUSTOMER',UserId,'UPDATE',p_ModifiedBy,NULL,JSON_OBJECT('status',UserStatus,'deleted',IsDeleted,'limit',MaxTicketPerOrder) FROM LocalCustomers WHERE UserId=p_UserId;
COMMIT; SET p_ResponseCode=1,p_ResponseMessage='Thành công';
END$$

DROP PROCEDURE IF EXISTS CMS_SP_User_GetList$$
CREATE PROCEDURE CMS_SP_User_GetList(IN p_Keyword VARCHAR(100),IN p_UserStatus VARCHAR(20),IN p_LimitFilter VARCHAR(20),IN p_FromDate DATETIME,IN p_ToDate DATETIME,IN p_PageIndex INT,IN p_PageSize INT,IN p_ReturnResultSet TINYINT,OUT p_TotalRecords INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
DECLARE pageOffset BIGINT DEFAULT 0; SET p_TotalRecords=0,p_ResponseCode=-2,p_ResponseMessage='Bộ lọc không hợp lệ';
 IF p_PageIndex IS NULL OR p_PageIndex<1 OR p_PageSize IS NULL OR p_PageSize<1 OR p_PageSize>500 OR p_FromDate>p_ToDate OR COALESCE(p_UserStatus,'') NOT IN ('','ALL','-99','1','0','-2') OR COALESCE(p_LimitFilter,'') NOT IN ('','ALL','LIMITED','UNLIMITED') THEN LEAVE main; END IF;
 SET pageOffset=(p_PageIndex-1)*p_PageSize;
 SELECT COUNT(*) INTO p_TotalRecords FROM LocalCustomerRows WHERE NOT IsDeleted AND (COALESCE(p_Keyword,'')='' OR INSTR(LOWER(CONCAT_WS(' ',UserCode,Fullname,Email,Phone)),LOWER(TRIM(p_Keyword)))>0) AND (COALESCE(p_UserStatus,'') IN ('','ALL','-99') OR UserStatus=CAST(p_UserStatus AS SIGNED)) AND (p_FromDate IS NULL OR CreateAt>=p_FromDate) AND (p_ToDate IS NULL OR CreateAt<=p_ToDate) AND (COALESCE(p_LimitFilter,'') IN ('','ALL','LIMITED'));
 SET p_ResponseCode=1,p_ResponseMessage='Thành công';
 IF COALESCE(p_ReturnResultSet,1)=1 THEN SELECT * FROM LocalCustomerRows WHERE NOT IsDeleted AND (COALESCE(p_Keyword,'')='' OR INSTR(LOWER(CONCAT_WS(' ',UserCode,Fullname,Email,Phone)),LOWER(TRIM(p_Keyword)))>0) AND (COALESCE(p_UserStatus,'') IN ('','ALL','-99') OR UserStatus=CAST(p_UserStatus AS SIGNED)) AND (p_FromDate IS NULL OR CreateAt>=p_FromDate) AND (p_ToDate IS NULL OR CreateAt<=p_ToDate) AND (COALESCE(p_LimitFilter,'') IN ('','ALL','LIMITED')) ORDER BY UserId DESC LIMIT p_PageSize OFFSET pageOffset; END IF;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_User_GetById$$
CREATE PROCEDURE CMS_SP_User_GetById(IN p_UserId INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
SET p_ResponseCode=-1,p_ResponseMessage='Khách hàng không tồn tại'; IF NOT EXISTS(SELECT 1 FROM LocalCustomers WHERE UserId=p_UserId) THEN LEAVE main; END IF;
SELECT * FROM LocalCustomerRows WHERE UserId=p_UserId;
SELECT o.*,o.Status AS OrderStatus FROM LocalCustomerOrderReadRows o WHERE UserId=p_UserId ORDER BY OrderTime DESC,OrderID DESC LIMIT 10;
SET p_ResponseCode=1,p_ResponseMessage='Thành công';
END$$

DROP PROCEDURE IF EXISTS CMS_SP_User_ChangeStatus$$
CREATE PROCEDURE CMS_SP_User_ChangeStatus(IN p_UserId INT,IN p_UserStatus INT,IN p_Actor VARCHAR(50),OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
DECLARE lockedId INT DEFAULT NULL;
DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Email, số điện thoại hoặc mã khách đã tồn tại'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99,p_ResponseMessage='Không thể xử lý khách hàng local'; END;
 SET p_ResponseCode=-2,p_ResponseMessage='Thông tin không hợp lệ'; START TRANSACTION;
SELECT UserId INTO lockedId FROM LocalCustomers WHERE UserId=p_UserId AND NOT IsDeleted FOR UPDATE;
IF lockedId IS NULL THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Khách hàng không tồn tại'; LEAVE main; END IF;
IF p_UserStatus IS NULL OR p_UserStatus NOT IN (1,0,-2) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Trạng thái không hợp lệ'; LEAVE main; END IF;
IF NULLIF(TRIM(p_Actor),'') IS NULL THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Thiếu người thực hiện'; LEAVE main; END IF;
UPDATE LocalCustomers SET UserStatus=p_UserStatus,ModifiedBy=p_Actor,ModifiedAt=NOW(6) WHERE UserId=p_UserId;
IF p_UserStatus<>1 THEN
UPDATE LocalCustomerSessions SET RevokedAt=NOW(6),RevokedBy=p_Actor,RevocationReason='CUSTOMER_LOCKED' WHERE UserId=p_UserId AND RevokedAt IS NULL;
END IF;
INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Reason,Details) SELECT 'CUSTOMER',UserId,'STATUS',p_Actor,NULL,JSON_OBJECT('status',UserStatus,'deleted',IsDeleted,'limit',MaxTicketPerOrder) FROM LocalCustomers WHERE UserId=p_UserId;
COMMIT; SET p_ResponseCode=1,p_ResponseMessage='Thành công';
END$$

DROP PROCEDURE IF EXISTS CMS_SP_User_Delete$$
CREATE PROCEDURE CMS_SP_User_Delete(IN p_UserId INT,IN p_Reason VARCHAR(255),IN p_DeletedBy VARCHAR(50),OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
DECLARE lockedId INT DEFAULT NULL;
DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Email, số điện thoại hoặc mã khách đã tồn tại'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99,p_ResponseMessage='Không thể xử lý khách hàng local'; END;
 SET p_ResponseCode=-2,p_ResponseMessage='Thông tin không hợp lệ'; START TRANSACTION;
SELECT UserId INTO lockedId FROM LocalCustomers WHERE UserId=p_UserId AND NOT IsDeleted FOR UPDATE;
IF lockedId IS NULL THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Khách hàng không tồn tại'; LEAVE main; END IF;
IF NULLIF(TRIM(p_Reason),'') IS NULL THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Cần nhập lý do xóa'; LEAVE main; END IF;
IF NULLIF(TRIM(p_DeletedBy),'') IS NULL THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Thiếu người thực hiện'; LEAVE main; END IF;
UPDATE LocalCustomers SET IsDeleted=TRUE,DeletedBy=p_DeletedBy,DeletedAt=NOW(6),DeleteReason=TRIM(p_Reason),ModifiedBy=p_DeletedBy,ModifiedAt=NOW(6) WHERE UserId=p_UserId;
UPDATE LocalCustomerSessions SET RevokedAt=NOW(6),RevokedBy=p_DeletedBy,RevocationReason='CUSTOMER_DELETED' WHERE UserId=p_UserId AND RevokedAt IS NULL;
INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Reason,Details) SELECT 'CUSTOMER',UserId,'DELETE',p_DeletedBy,TRIM(p_Reason),JSON_OBJECT('status',UserStatus,'deleted',IsDeleted,'limit',MaxTicketPerOrder) FROM LocalCustomers WHERE UserId=p_UserId;
COMMIT; SET p_ResponseCode=1,p_ResponseMessage='Thành công';
END$$

DROP PROCEDURE IF EXISTS CMS_SP_User_ResetPassword$$
CREATE PROCEDURE CMS_SP_User_ResetPassword(IN p_UserId INT,IN p_NewPasswordHash VARCHAR(255),IN p_Actor VARCHAR(50),OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
DECLARE lockedId INT DEFAULT NULL;
DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Email, số điện thoại hoặc mã khách đã tồn tại'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99,p_ResponseMessage='Không thể xử lý khách hàng local'; END;
 SET p_ResponseCode=-2,p_ResponseMessage='Thông tin không hợp lệ'; START TRANSACTION;
SELECT UserId INTO lockedId FROM LocalCustomers WHERE UserId=p_UserId AND NOT IsDeleted FOR UPDATE;
IF lockedId IS NULL THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Khách hàng không tồn tại'; LEAVE main; END IF;
IF NULLIF(TRIM(p_Actor),'') IS NULL THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Thiếu người thực hiện'; LEAVE main; END IF;
IF p_NewPasswordHash IS NULL OR p_NewPasswordHash NOT REGEXP '^pbkdf2-sha256[$]v1[$]600000[$][A-Za-z0-9+/]{22}==[$][A-Za-z0-9+/]{43}=$' THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Định dạng mật khẩu local không hợp lệ'; LEAVE main; END IF;
UPDATE LocalCustomers SET PasswordHash=p_NewPasswordHash,ModifiedBy=p_Actor,ModifiedAt=NOW(6) WHERE UserId=p_UserId;
UPDATE LocalCustomerSessions SET RevokedAt=NOW(6),RevokedBy=p_Actor,RevocationReason='PASSWORD_RESET' WHERE UserId=p_UserId AND RevokedAt IS NULL;
INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Reason,Details) SELECT 'CUSTOMER',UserId,'PASSWORD_RESET',p_Actor,NULL,JSON_OBJECT('status',UserStatus,'deleted',IsDeleted,'limit',MaxTicketPerOrder) FROM LocalCustomers WHERE UserId=p_UserId;
COMMIT; SET p_ResponseCode=1,p_ResponseMessage='Thành công';
END$$

DROP PROCEDURE IF EXISTS CMS_SP_User_BatchUpdateLimit$$
CREATE PROCEDURE CMS_SP_User_BatchUpdateLimit(IN p_UserIdsJson LONGTEXT,IN p_MaxTicketPerOrder INT,IN p_UpdatedBy VARCHAR(50),OUT p_UpdatedCount INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
DECLARE lockedId INT DEFAULT NULL;
DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Email, số điện thoại hoặc mã khách đã tồn tại'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99,p_ResponseMessage='Không thể xử lý khách hàng local'; END;
 SET p_ResponseCode=-2,p_ResponseMessage='Thông tin không hợp lệ'; START TRANSACTION;
SET p_UpdatedCount=0;
IF p_MaxTicketPerOrder IS NULL OR p_MaxTicketPerOrder<=0 THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Hạn mức phải là số nguyên dương'; LEAVE main; END IF;
IF NULLIF(TRIM(p_UpdatedBy),'') IS NULL THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Thiếu người thực hiện'; LEAVE main; END IF;
IF COALESCE(JSON_VALID(p_UserIdsJson),0)=0 THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Danh sách khách không hợp lệ'; LEAVE main; END IF;
IF JSON_TYPE(CAST(p_UserIdsJson AS JSON))<>'ARRAY' OR JSON_LENGTH(p_UserIdsJson)<1 OR JSON_LENGTH(p_UserIdsJson)>1000 THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Danh sách khách không hợp lệ'; LEAVE main; END IF;
DROP TEMPORARY TABLE IF EXISTS CustomerBatchIds;
 CREATE TEMPORARY TABLE CustomerBatchIds(Id INT PRIMARY KEY) ENGINE=MEMORY;
IF EXISTS(SELECT 1 FROM JSON_TABLE(p_UserIdsJson,'$[*]' COLUMNS(ord FOR ORDINALITY)) j WHERE JSON_TYPE(JSON_EXTRACT(p_UserIdsJson,CONCAT('$[',j.ord-1,']')))<>'INTEGER' OR CAST(JSON_EXTRACT(p_UserIdsJson,CONCAT('$[',j.ord-1,']')) AS SIGNED)<=0 OR CAST(JSON_EXTRACT(p_UserIdsJson,CONCAT('$[',j.ord-1,']')) AS SIGNED)>2147483647) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Mã khách không hợp lệ'; LEAVE main; END IF;
INSERT IGNORE INTO CustomerBatchIds SELECT id FROM JSON_TABLE(p_UserIdsJson,'$[*]' COLUMNS(id INT PATH '$' ERROR ON ERROR)) j;
 SELECT COUNT(*) INTO p_UpdatedCount FROM CustomerBatchIds;
IF p_UpdatedCount<>JSON_LENGTH(p_UserIdsJson) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Danh sách khách bị trùng'; LEAVE main; END IF;
-- Lock each target through a deterministic update before counting missing/deleted rows.
 UPDATE LocalCustomers c JOIN CustomerBatchIds b ON b.Id=c.UserId SET c.UserId=c.UserId;
IF EXISTS(SELECT 1 FROM CustomerBatchIds b LEFT JOIN LocalCustomers c ON c.UserId=b.Id WHERE c.UserId IS NULL OR c.IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Khách hàng không tồn tại'; LEAVE main; END IF;
UPDATE LocalCustomers c JOIN CustomerBatchIds b ON b.Id=c.UserId SET c.MaxTicketPerOrder=p_MaxTicketPerOrder,c.ModifiedBy=p_UpdatedBy,c.ModifiedAt=NOW(6);
 INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Details)
 SELECT 'CUSTOMER',c.UserId,'BATCH_LIMIT',p_UpdatedBy,JSON_OBJECT('limit',c.MaxTicketPerOrder) FROM LocalCustomers c JOIN CustomerBatchIds b ON b.Id=c.UserId;
 DROP TEMPORARY TABLE CustomerBatchIds;
COMMIT; SET p_ResponseCode=1,p_ResponseMessage='Thành công';
END$$

DROP PROCEDURE IF EXISTS CMS_SP_User_GetOrderHistory$$
CREATE PROCEDURE CMS_SP_User_GetOrderHistory(IN p_UserId INT,IN p_Status VARCHAR(20),IN p_PageIndex INT,IN p_PageSize INT,OUT p_TotalRecords INT,OUT p_ResponseCode INT)
main: BEGIN
DECLARE pageOffset BIGINT DEFAULT 0; SET p_TotalRecords=0,p_ResponseCode=-2;
 IF p_PageIndex IS NULL OR p_PageIndex<1 OR p_PageSize IS NULL OR p_PageSize<1 OR p_PageSize>500 THEN LEAVE main; END IF;
 IF NOT EXISTS(SELECT 1 FROM LocalCustomers WHERE UserId=p_UserId) THEN SET p_ResponseCode=-1; LEAVE main; END IF;
 SET pageOffset=(p_PageIndex-1)*p_PageSize;
 SELECT COUNT(*) INTO p_TotalRecords FROM LocalCustomerOrderReadRows WHERE UserId=p_UserId AND (COALESCE(p_Status,'') IN ('','ALL') OR Status=p_Status);
 SELECT o.*,o.ScheduleTime AS ShowTime FROM LocalCustomerOrderReadRows o WHERE UserId=p_UserId AND (COALESCE(p_Status,'') IN ('','ALL') OR Status=p_Status) ORDER BY OrderTime DESC,OrderID DESC LIMIT p_PageSize OFFSET pageOffset;
 SET p_ResponseCode=1;
END$$
DELIMITER ;
INSERT INTO SchemaVersions(Version,Description) VALUES(16,'Local customer profiles password sessions and audited administration');
