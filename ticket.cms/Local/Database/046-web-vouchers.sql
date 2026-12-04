USE ticket_local;
-- Approved19/11 contract23/A23 item19. Local integer-VND vouchers; no financial refund or external calls.
CREATE TABLE Vouchers(
 VoucherID BIGINT AUTO_INCREMENT PRIMARY KEY,VoucherCode VARCHAR(50) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL UNIQUE,
 VoucherName VARCHAR(255) NOT NULL,DiscountType VARCHAR(20) NOT NULL,DiscountValue BIGINT NOT NULL,
 MaxDiscountAmount BIGINT NULL,MinOrderAmount BIGINT NULL,StartTime DATETIME NOT NULL,EndTime DATETIME NOT NULL,
 DailyLimit INT NULL,MaxUsage INT NULL,MaxUsagePerUser INT NULL,MaxUsagePerUserDaily INT NULL,
 TargetAudience VARCHAR(50) NOT NULL,ApplicableSchedules TEXT NULL,IsActive BOOLEAN NOT NULL DEFAULT TRUE,IsVisible BOOLEAN NOT NULL DEFAULT TRUE,
 Status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',IsDeleted BOOLEAN NOT NULL DEFAULT FALSE,Description TEXT NULL,
 CreatedBy VARCHAR(100) NOT NULL,CreatedAt DATETIME(6) NOT NULL,UpdatedBy VARCHAR(100) NULL,UpdatedAt DATETIME(6) NULL,
 CHECK(DiscountType IN ('PERCENT','FIXED_AMOUNT')),CHECK(DiscountValue>0 AND (DiscountType<>'PERCENT' OR DiscountValue<=100)),
 CHECK(TargetAudience IN ('ALL','CUSTOM_LIST')),CHECK(Status IN ('ACTIVE','INACTIVE','ENDED')),
 CHECK(MaxDiscountAmount IS NULL OR MaxDiscountAmount>=0),CHECK(MinOrderAmount IS NULL OR MinOrderAmount>=0),
 CHECK(DailyLimit IS NULL OR DailyLimit>=0),CHECK(MaxUsage IS NULL OR MaxUsage>=0),
 CHECK(MaxUsagePerUser IS NULL OR MaxUsagePerUser>=0),CHECK(MaxUsagePerUserDaily IS NULL OR MaxUsagePerUserDaily>=0)) ENGINE=InnoDB;
CREATE TABLE VoucherAudienceMembers(
 MemberID BIGINT AUTO_INCREMENT PRIMARY KEY,VoucherID BIGINT NOT NULL,MemberType VARCHAR(10) NOT NULL,
 AccountIdentifier VARCHAR(100) COLLATE utf8mb4_0900_as_ci NOT NULL,CreatedAt DATETIME(6) NOT NULL,
 FOREIGN KEY(VoucherID) REFERENCES Vouchers(VoucherID),UNIQUE KEY UX_VoucherAudience(VoucherID,MemberType,AccountIdentifier),
 CHECK(MemberType IN ('INCLUDE','EXCLUDE'))) ENGINE=InnoDB;
CREATE TABLE VoucherTimeSlots(
 TimeSlotID BIGINT AUTO_INCREMENT PRIMARY KEY,VoucherID BIGINT NOT NULL,FromDate DATE NOT NULL,ToDate DATE NOT NULL,
 FromTime TIME NOT NULL,ToTime TIME NOT NULL,FOREIGN KEY(VoucherID) REFERENCES Vouchers(VoucherID),
 CHECK(ToDate>=FromDate),CHECK(FromTime>='00:00:00' AND FromTime<'24:00:00'),CHECK(ToTime>='00:00:00' AND ToTime<'24:00:00')) ENGINE=InnoDB;
CREATE TABLE LocalWebVoucherUsage(
 UsageId BIGINT AUTO_INCREMENT PRIMARY KEY,VoucherID BIGINT NOT NULL,OrderId CHAR(36) CHARACTER SET ascii NOT NULL UNIQUE,
 UserId INT NOT NULL,DiscountAmount BIGINT NOT NULL,ReservedDay DATE NOT NULL,State VARCHAR(12) NOT NULL,
 ReservedAtUtc DATETIME(6) NOT NULL,ExpiresAtUtc DATETIME(6) NOT NULL,ConsumedAtUtc DATETIME(6) NULL,ReleasedAtUtc DATETIME(6) NULL,
 FOREIGN KEY(VoucherID) REFERENCES Vouchers(VoucherID),FOREIGN KEY(OrderId) REFERENCES LocalWebOrders(OrderId),
 FOREIGN KEY(UserId) REFERENCES LocalCustomers(UserId),CHECK(DiscountAmount>=0),CHECK(State IN ('RESERVED','CONSUMED','RELEASED')),
 KEY IX_VoucherQuota(VoucherID,State,ReservedDay,UserId)) ENGINE=InnoDB;
ALTER TABLE LocalWebOrders ADD COLUMN DiscountAmount BIGINT NOT NULL DEFAULT 0,
 ADD COLUMN VoucherID BIGINT NULL,ADD COLUMN VoucherCode VARCHAR(50) NULL,
 ADD COLUMN SubtotalAmount BIGINT GENERATED ALWAYS AS(TotalAmount+DiscountAmount) STORED,
 ADD CONSTRAINT FK_WebOrderVoucher FOREIGN KEY(VoucherID) REFERENCES Vouchers(VoucherID),ADD CHECK(DiscountAmount>=0);
DELIMITER $$
CREATE FUNCTION LocalWeb_VoucherActor(actorName VARCHAR(100),operationName VARCHAR(10)) RETURNS BOOLEAN READS SQL DATA
BEGIN
 RETURN EXISTS(SELECT 1 FROM cms_admin_local.AdminUsers u JOIN cms_admin_local.AdminFunctions f ON f.ActionName='VoucherManagement' AND f.IsActive
  LEFT JOIN cms_admin_local.AdminUserFunctionRights r ON r.UserID=u.UserID AND r.FunctionID=f.FunctionID
  WHERE BINARY u.Username=BINARY actorName AND u.Status AND NOT u.IsLock AND NOT u.IsDeleted
   AND (u.IsAdministrator OR (r.IsGrant AND CASE operationName WHEN 'insert' THEN r.IsInsert WHEN 'update' THEN r.IsUpdate WHEN 'delete' THEN r.IsDelete ELSE FALSE END)));
END$$
CREATE FUNCTION LocalWeb_VoucherAccount(accountValue VARCHAR(100)) RETURNS VARCHAR(100) DETERMINISTIC NO SQL
BEGIN
 SET accountValue=LOWER(TRIM(accountValue));
 IF accountValue REGEXP '^[+]84[0-9]{9,10}$' THEN SET accountValue=CONCAT('0',SUBSTRING(accountValue,4)); END IF;
 RETURN accountValue;
END$$
CREATE FUNCTION LocalWeb_VoucherAllowed(voucherKey BIGINT,customerKey INT,scheduleKey INT,subtotal BIGINT,clockUtc DATETIME(6)) RETURNS BOOLEAN READS SQL DATA
BEGIN
 DECLARE clockVN DATETIME(6); SET clockVN=clockUtc+INTERVAL 7 HOUR;
 RETURN EXISTS(SELECT 1 FROM Vouchers v JOIN LocalCustomers c ON c.UserId=customerKey
  WHERE v.VoucherID=voucherKey AND NOT v.IsDeleted AND v.IsActive AND v.Status='ACTIVE'
   AND c.UserStatus=1 AND NOT c.IsDeleted AND subtotal>=COALESCE(v.MinOrderAmount,0) AND subtotal>=0
   AND clockVN>=v.StartTime AND clockVN<=v.EndTime
   AND (NULLIF(TRIM(v.ApplicableSchedules),'') IS NULL OR FIND_IN_SET(CAST(scheduleKey AS CHAR),REPLACE(v.ApplicableSchedules,' ',''))>0)
   AND EXISTS(SELECT 1 FROM VoucherTimeSlots t WHERE t.VoucherID=v.VoucherID AND DATE(clockVN) BETWEEN t.FromDate AND t.ToDate
    AND ((t.FromTime<=t.ToTime AND TIME(clockVN) BETWEEN t.FromTime AND t.ToTime) OR (t.FromTime>t.ToTime AND (TIME(clockVN)>=t.FromTime OR TIME(clockVN)<=t.ToTime))))
   AND NOT EXISTS(SELECT 1 FROM VoucherAudienceMembers a WHERE a.VoucherID=v.VoucherID AND a.MemberType='EXCLUDE'
    AND (a.AccountIdentifier=c.Email COLLATE utf8mb4_0900_as_ci OR a.AccountIdentifier=c.Phone COLLATE utf8mb4_0900_as_ci))
   AND (v.TargetAudience='ALL' OR EXISTS(SELECT 1 FROM VoucherAudienceMembers a WHERE a.VoucherID=v.VoucherID AND a.MemberType='INCLUDE'
    AND (a.AccountIdentifier=c.Email COLLATE utf8mb4_0900_as_ci OR a.AccountIdentifier=c.Phone COLLATE utf8mb4_0900_as_ci)))
   AND (COALESCE(v.MaxUsage,0)=0 OR v.MaxUsage>(SELECT COUNT(*) FROM LocalWebVoucherUsage u WHERE u.VoucherID=v.VoucherID AND (u.State='CONSUMED' OR (u.State='RESERVED' AND u.ExpiresAtUtc>clockUtc))))
   AND (COALESCE(v.DailyLimit,0)=0 OR v.DailyLimit>(SELECT COUNT(*) FROM LocalWebVoucherUsage u WHERE u.VoucherID=v.VoucherID AND u.ReservedDay=DATE(clockVN) AND (u.State='CONSUMED' OR (u.State='RESERVED' AND u.ExpiresAtUtc>clockUtc))))
   AND (COALESCE(v.MaxUsagePerUser,0)=0 OR v.MaxUsagePerUser>(SELECT COUNT(*) FROM LocalWebVoucherUsage u WHERE u.VoucherID=v.VoucherID AND u.UserId=customerKey AND (u.State='CONSUMED' OR (u.State='RESERVED' AND u.ExpiresAtUtc>clockUtc))))
   AND (COALESCE(v.MaxUsagePerUserDaily,0)=0 OR v.MaxUsagePerUserDaily>(SELECT COUNT(*) FROM LocalWebVoucherUsage u WHERE u.VoucherID=v.VoucherID AND u.UserId=customerKey AND u.ReservedDay=DATE(clockVN) AND (u.State='CONSUMED' OR (u.State='RESERVED' AND u.ExpiresAtUtc>clockUtc)))));
END$$
CREATE FUNCTION LocalWeb_VoucherDiscount(voucherKey BIGINT,subtotal BIGINT) RETURNS BIGINT READS SQL DATA
BEGIN
 RETURN (SELECT LEAST(subtotal,IF(v.DiscountType='PERCENT',LEAST(COALESCE(v.MaxDiscountAmount,subtotal),FLOOR((CAST(subtotal AS DECIMAL(30,0))*v.DiscountValue+50)/100)),v.DiscountValue)) FROM Vouchers v WHERE v.VoucherID=voucherKey);
END$$
CREATE TRIGGER LocalWeb_VoucherOrderTransition AFTER UPDATE ON LocalWebOrders FOR EACH ROW
BEGIN
 IF OLD.Status='PENDING_LOCAL' AND NEW.Status IN ('CONFIRMED_LOCAL','CANCELED','EXPIRED') AND OLD.VoucherID IS NOT NULL THEN
  UPDATE LocalWebVoucherUsage SET State=IF(NEW.Status='CONFIRMED_LOCAL','CONSUMED','RELEASED'),
   ConsumedAtUtc=IF(NEW.Status='CONFIRMED_LOCAL',LocalWeb_UtcNow(),ConsumedAtUtc),ReleasedAtUtc=IF(NEW.Status<>'CONFIRMED_LOCAL',LocalWeb_UtcNow(),ReleasedAtUtc)
   WHERE OrderId=OLD.OrderId AND State='RESERVED';
  IF ROW_COUNT()<>1 THEN SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Voucher reservation missing; transaction rolled back'; END IF;
 END IF;
END$$
CREATE PROCEDURE LocalWeb_Voucher_Preview(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_HoldId CHAR(36),IN p_Revision BIGINT,IN p_VoucherCode VARCHAR(50),
 OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE voucherKey BIGINT; DECLARE scheduleKey INT; DECLARE subtotal BIGINT; DECLARE discountValue BIGINT;
 SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Phiên đăng nhập không hợp lệ';
 IF NOT EXISTS(SELECT 1 FROM LocalCustomers c JOIN LocalCustomerSessions s ON s.UserId=c.UserId WHERE c.UserId=p_UserId AND s.SessionId=p_SessionId AND s.RevokedAt IS NULL AND s.ExpiresAt>LocalWeb_UtcNow() AND c.UserStatus=1 AND NOT c.IsDeleted) THEN LEAVE main; END IF;
 SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Giữ ghế đã thay đổi. Vui lòng tải lại';
 SELECT ScheduleId INTO scheduleKey FROM LocalWebHolds WHERE HoldId=p_HoldId AND UserId=p_UserId AND SessionId=p_SessionId AND Revision=p_Revision AND Status='ACTIVE' AND ExpiresAtUtc>LocalWeb_UtcNow();
 IF scheduleKey IS NULL OR EXISTS(SELECT 1 FROM LocalWebOrders WHERE HoldId=p_HoldId) THEN LEAVE main; END IF;
 SELECT SUM(Price) INTO subtotal FROM LocalWebHoldSeats WHERE HoldId=p_HoldId AND Selected;
 SET p_HttpStatus=400,p_ResponseCode=-600,p_ResponseMessage='Mã ưu đãi chưa đủ điều kiện hoặc đã hết lượt';
 SELECT VoucherID INTO voucherKey FROM Vouchers WHERE VoucherCode=UPPER(TRIM(p_VoucherCode)) AND NOT IsDeleted;
 IF voucherKey IS NULL OR NOT LocalWeb_VoucherAllowed(voucherKey,p_UserId,scheduleKey,subtotal,LocalWeb_UtcNow()) THEN LEAVE main; END IF;
 SET discountValue=LocalWeb_VoucherDiscount(voucherKey,subtotal);
 SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Ưu đãi dự kiến; hệ thống kiểm tra lại khi tạo đơn';
 SELECT JSON_OBJECT('VoucherCode',UPPER(TRIM(p_VoucherCode)),'HoldId',p_HoldId,'Revision',p_Revision,'SubtotalAmount',subtotal,'DiscountAmount',discountValue,'TotalAmount',subtotal-discountValue) AS ResultJson;
END$$
CREATE PROCEDURE SP_B2C_CalculateVoucher(IN p_VoucherCode VARCHAR(50),IN p_Subtotal BIGINT,IN p_CustomerID BIGINT,
 OUT p_VoucherID BIGINT,OUT p_DiscountAmount BIGINT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 SET p_DiscountAmount=0,p_VoucherID=NULL,p_ResponseCode=-1,p_ResponseMessage='Voucher is not eligible';
 SELECT VoucherID INTO p_VoucherID FROM Vouchers WHERE VoucherCode=UPPER(TRIM(p_VoucherCode)) AND NOT IsDeleted;
 IF p_VoucherID IS NULL OR NOT LocalWeb_VoucherAllowed(p_VoucherID,p_CustomerID,NULL,p_Subtotal,LocalWeb_UtcNow()) THEN SET p_VoucherID=NULL; LEAVE main; END IF;
 SET p_DiscountAmount=LocalWeb_VoucherDiscount(p_VoucherID,p_Subtotal),p_ResponseCode=1,p_ResponseMessage='Success';
END$$
CREATE PROCEDURE priv_SP_Voucher_SyncAudienceMembers(IN p_VoucherID BIGINT,IN p_TargetAudience VARCHAR(50),IN p_TargetAudienceJson JSON,IN p_ExcludedAudienceJson JSON,
 OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE members JSON; DECLARE memberEntry JSON; DECLARE accountValue TEXT; DECLARE memberIndex INT DEFAULT 0;
 SET p_ResponseCode=-1,p_ResponseMessage='Invalid voucher audience';
 IF (p_TargetAudienceJson IS NOT NULL AND JSON_TYPE(p_TargetAudienceJson)<>'ARRAY') OR (p_ExcludedAudienceJson IS NOT NULL AND JSON_TYPE(p_ExcludedAudienceJson)<>'ARRAY') THEN LEAVE main; END IF;
 SET members=JSON_MERGE_PRESERVE(COALESCE(p_TargetAudienceJson,JSON_ARRAY()),COALESCE(p_ExcludedAudienceJson,JSON_ARRAY()));
 WHILE memberIndex<JSON_LENGTH(members) DO
  SET memberEntry=JSON_EXTRACT(members,CONCAT('$[',memberIndex,']'));
  IF JSON_TYPE(memberEntry)='STRING' THEN SET accountValue=JSON_UNQUOTE(memberEntry);
  ELSEIF JSON_TYPE(memberEntry)='OBJECT' THEN SET accountValue=JSON_UNQUOTE(COALESCE(JSON_EXTRACT(memberEntry,'$.account'),JSON_EXTRACT(memberEntry,'$.phone'),JSON_EXTRACT(memberEntry,'$.email')));
  ELSE LEAVE main; END IF;
  IF accountValue IS NULL OR JSON_TYPE(memberEntry)='NULL' OR CHAR_LENGTH(TRIM(accountValue))=0 OR CHAR_LENGTH(TRIM(accountValue))>100 THEN LEAVE main; END IF;
  SET memberIndex=memberIndex+1;
 END WHILE;
 IF p_TargetAudienceJson IS NOT NULL OR p_TargetAudience<>'CUSTOM_LIST' THEN DELETE FROM VoucherAudienceMembers WHERE VoucherID=p_VoucherID AND MemberType='INCLUDE'; END IF;
 IF p_ExcludedAudienceJson IS NOT NULL THEN DELETE FROM VoucherAudienceMembers WHERE VoucherID=p_VoucherID AND MemberType='EXCLUDE'; END IF;
 IF p_TargetAudience='CUSTOM_LIST' AND p_TargetAudienceJson IS NOT NULL THEN
  INSERT IGNORE INTO VoucherAudienceMembers(VoucherID,MemberType,AccountIdentifier,CreatedAt)
   SELECT p_VoucherID,'INCLUDE',LocalWeb_VoucherAccount(COALESCE(j.account,j.phone,j.email,j.scalar)),NOW(6) FROM JSON_TABLE(p_TargetAudienceJson,'$[*]' COLUMNS(scalar VARCHAR(100) PATH '$' NULL ON ERROR,account VARCHAR(100) PATH '$.account' NULL ON ERROR,phone VARCHAR(100) PATH '$.phone' NULL ON ERROR,email VARCHAR(100) PATH '$.email' NULL ON ERROR)) j
   WHERE NULLIF(TRIM(COALESCE(j.account,j.phone,j.email,j.scalar)),'') IS NOT NULL;
 END IF;
 IF p_ExcludedAudienceJson IS NOT NULL THEN
  INSERT IGNORE INTO VoucherAudienceMembers(VoucherID,MemberType,AccountIdentifier,CreatedAt)
   SELECT p_VoucherID,'EXCLUDE',LocalWeb_VoucherAccount(COALESCE(j.account,j.phone,j.email,j.scalar)),NOW(6) FROM JSON_TABLE(p_ExcludedAudienceJson,'$[*]' COLUMNS(scalar VARCHAR(100) PATH '$' NULL ON ERROR,account VARCHAR(100) PATH '$.account' NULL ON ERROR,phone VARCHAR(100) PATH '$.phone' NULL ON ERROR,email VARCHAR(100) PATH '$.email' NULL ON ERROR)) j
   WHERE NULLIF(TRIM(COALESCE(j.account,j.phone,j.email,j.scalar)),'') IS NOT NULL;
 END IF;
 SET p_ResponseCode=1,p_ResponseMessage='Success';
END$$
CREATE PROCEDURE priv_SP_Voucher_SyncTimeSlots(IN p_VoucherID BIGINT,IN p_StartTime DATETIME,IN p_EndTime DATETIME,IN p_TimeSlotsJson JSON,
 OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 SET p_ResponseCode=-1,p_ResponseMessage='Invalid voucher time slots';
 IF p_TimeSlotsJson IS NOT NULL AND JSON_TYPE(p_TimeSlotsJson)<>'ARRAY' THEN LEAVE main; END IF;
 DELETE FROM VoucherTimeSlots WHERE VoucherID=p_VoucherID;
 IF COALESCE(JSON_LENGTH(p_TimeSlotsJson),0)=0 THEN
  IF p_StartTime IS NULL OR p_EndTime IS NULL OR p_EndTime<=p_StartTime THEN LEAVE main; END IF;
  INSERT INTO VoucherTimeSlots(VoucherID,FromDate,ToDate,FromTime,ToTime) VALUES(p_VoucherID,DATE(p_StartTime),DATE(p_EndTime),'00:00:00','23:59:59');
  UPDATE Vouchers SET StartTime=p_StartTime,EndTime=p_EndTime WHERE VoucherID=p_VoucherID;
 ELSE
  INSERT INTO VoucherTimeSlots(VoucherID,FromDate,ToDate,FromTime,ToTime)
   SELECT p_VoucherID,CAST(COALESCE(j.fd,j.fd2,j.fd3) AS DATE),CAST(COALESCE(j.td,j.td2,j.td3) AS DATE),
    CAST(COALESCE(j.ft,j.ft2,j.ft3,'00:00:00') AS TIME),CAST(COALESCE(j.tt,j.tt2,j.tt3,'23:59:59') AS TIME)
   FROM JSON_TABLE(p_TimeSlotsJson,'$[*]' COLUMNS(fd VARCHAR(10) PATH '$.fromDate',fd2 VARCHAR(10) PATH '$.FromDate',fd3 VARCHAR(10) PATH '$.from_date',td VARCHAR(10) PATH '$.toDate',td2 VARCHAR(10) PATH '$.ToDate',td3 VARCHAR(10) PATH '$.to_date',ft VARCHAR(8) PATH '$.fromTime',ft2 VARCHAR(8) PATH '$.FromTime',ft3 VARCHAR(8) PATH '$.from_time',tt VARCHAR(8) PATH '$.toTime',tt2 VARCHAR(8) PATH '$.ToTime',tt3 VARCHAR(8) PATH '$.to_time')) j;
  IF NOT EXISTS(SELECT 1 FROM VoucherTimeSlots WHERE VoucherID=p_VoucherID) THEN LEAVE main; END IF;
  UPDATE Vouchers SET StartTime=(SELECT MIN(TIMESTAMP(FromDate,FromTime)) FROM VoucherTimeSlots WHERE VoucherID=p_VoucherID),
   EndTime=(SELECT MAX(TIMESTAMP(ToDate,ToTime)) FROM VoucherTimeSlots WHERE VoucherID=p_VoucherID) WHERE VoucherID=p_VoucherID;
 END IF;
 SET p_ResponseCode=1,p_ResponseMessage='Success';
END$$
CREATE PROCEDURE CMS_SP_Voucher_Save(INOUT p_VoucherID BIGINT,IN p_VoucherCode VARCHAR(50),IN p_VoucherName VARCHAR(255),IN p_DiscountType VARCHAR(20),IN p_DiscountValue BIGINT,
 IN p_MaxDiscountAmount BIGINT,IN p_MinOrderAmount BIGINT,IN p_StartTime DATETIME,IN p_EndTime DATETIME,IN p_TimeSlotsJson JSON,
 IN p_DailyLimit INT,IN p_MaxUsage INT,IN p_MaxUsagePerUser INT,IN p_MaxUsagePerUserDaily INT,IN p_TargetAudience VARCHAR(50),IN p_TargetAudienceJson JSON,IN p_ExcludedAudienceJson JSON,
 IN p_ApplicableSchedules TEXT,IN p_IsActive TINYINT,IN p_IsVisible TINYINT,IN p_Description TEXT,IN p_UserAction VARCHAR(100),OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexKey INT; DECLARE oldStart DATETIME; DECLARE oldStatus VARCHAR(20); DECLARE helperCode INT; DECLARE newRecord BOOLEAN;
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-409,p_ResponseMessage='Mã ưu đãi đã tồn tại'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99,p_ResponseMessage='Không lưu được ưu đãi. Kiểm tra ngày giờ, danh sách tài khoản và cấu hình'; END;
 SET p_ResponseCode=-1,p_ResponseMessage='Cấu hình ưu đãi không hợp lệ',p_VoucherID=COALESCE(p_VoucherID,0),p_VoucherCode=UPPER(TRIM(p_VoucherCode)),p_VoucherName=TRIM(p_VoucherName),p_TargetAudience=COALESCE(NULLIF(p_TargetAudience,''),'ALL');
 SET p_ApplicableSchedules=NULLIF(REPLACE(TRIM(p_ApplicableSchedules),' ',''),''); SET newRecord=(p_VoucherID=0);
 IF p_VoucherCode IS NULL OR NOT REGEXP_LIKE(p_VoucherCode,'^[A-Z0-9_-]{1,50}$','c') OR COALESCE(p_VoucherName,'')='' OR p_DiscountType NOT IN ('PERCENT','FIXED_AMOUNT')
  OR p_DiscountValue IS NULL OR p_DiscountValue<=0 OR (p_DiscountType='PERCENT' AND p_DiscountValue>100)
  OR p_MaxDiscountAmount<0 OR p_MinOrderAmount<0 OR p_DailyLimit<0 OR p_MaxUsage<0 OR p_MaxUsagePerUser<0 OR p_MaxUsagePerUserDaily<0
  OR p_TargetAudience NOT IN ('ALL','CUSTOM_LIST') OR p_IsActive NOT IN (0,1) OR p_IsVisible NOT IN (0,1)
  OR (p_ApplicableSchedules IS NOT NULL AND p_ApplicableSchedules NOT REGEXP '^[0-9]+(,[0-9]+)*$') THEN LEAVE main; END IF;
 START TRANSACTION;
 SELECT ID INTO mutexKey FROM cms_admin_local.LocalAdminMutex WHERE ID=1 FOR UPDATE;
 SELECT ID INTO mutexKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT LocalWeb_VoucherActor(p_UserAction,IF(newRecord,'insert','update')) THEN ROLLBACK; SET p_ResponseCode=-403,p_ResponseMessage='Không có quyền lưu ưu đãi'; LEAVE main; END IF;
 IF p_VoucherID>0 THEN
  SELECT StartTime,Status INTO oldStart,oldStatus FROM Vouchers WHERE VoucherID=p_VoucherID AND NOT IsDeleted FOR UPDATE;
  IF oldStart IS NULL OR oldStart<=NOW() OR oldStatus='ENDED' THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Chỉ sửa ưu đãi chưa bắt đầu'; LEAVE main; END IF;
  UPDATE Vouchers SET VoucherCode=p_VoucherCode,VoucherName=p_VoucherName,DiscountType=p_DiscountType,DiscountValue=p_DiscountValue,MaxDiscountAmount=p_MaxDiscountAmount,MinOrderAmount=p_MinOrderAmount,
   DailyLimit=p_DailyLimit,MaxUsage=p_MaxUsage,MaxUsagePerUser=p_MaxUsagePerUser,MaxUsagePerUserDaily=p_MaxUsagePerUserDaily,TargetAudience=p_TargetAudience,ApplicableSchedules=p_ApplicableSchedules,
   IsActive=COALESCE(p_IsActive,IsActive),IsVisible=COALESCE(p_IsVisible,IsVisible),Status=IF(COALESCE(p_IsActive,IsActive),'ACTIVE','INACTIVE'),Description=p_Description,UpdatedBy=p_UserAction,UpdatedAt=NOW(6) WHERE VoucherID=p_VoucherID;
 ELSE
  INSERT INTO Vouchers(VoucherCode,VoucherName,DiscountType,DiscountValue,MaxDiscountAmount,MinOrderAmount,StartTime,EndTime,DailyLimit,MaxUsage,MaxUsagePerUser,MaxUsagePerUserDaily,TargetAudience,ApplicableSchedules,IsActive,IsVisible,Status,Description,CreatedBy,CreatedAt)
   VALUES(p_VoucherCode,p_VoucherName,p_DiscountType,p_DiscountValue,p_MaxDiscountAmount,p_MinOrderAmount,COALESCE(p_StartTime,NOW()+INTERVAL 1 DAY),COALESCE(p_EndTime,NOW()+INTERVAL 2 DAY),p_DailyLimit,p_MaxUsage,p_MaxUsagePerUser,p_MaxUsagePerUserDaily,p_TargetAudience,p_ApplicableSchedules,COALESCE(p_IsActive,1),COALESCE(p_IsVisible,1),IF(COALESCE(p_IsActive,1),'ACTIVE','INACTIVE'),p_Description,p_UserAction,NOW(6));
  SET p_VoucherID=LAST_INSERT_ID();
 END IF;
 CALL priv_SP_Voucher_SyncTimeSlots(p_VoucherID,p_StartTime,p_EndTime,p_TimeSlotsJson,helperCode,p_ResponseMessage);
 IF helperCode<>1 OR EXISTS(SELECT 1 FROM Vouchers WHERE VoucherID=p_VoucherID AND (DATE(StartTime)<CURDATE() OR EndTime<=NOW() OR EndTime<=StartTime)) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Ngày bắt đầu không trước hôm nay và kết thúc phải ở tương lai, sau lúc bắt đầu'; IF newRecord THEN SET p_VoucherID=0; END IF; LEAVE main; END IF;
 CALL priv_SP_Voucher_SyncAudienceMembers(p_VoucherID,p_TargetAudience,p_TargetAudienceJson,p_ExcludedAudienceJson,helperCode,p_ResponseMessage);
 IF helperCode<>1 OR (p_TargetAudience='CUSTOM_LIST' AND NOT EXISTS(SELECT 1 FROM VoucherAudienceMembers WHERE VoucherID=p_VoucherID AND MemberType='INCLUDE')) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Danh sách tài khoản áp dụng chưa hợp lệ'; IF newRecord THEN SET p_VoucherID=0; END IF; LEAVE main; END IF;
 IF p_ApplicableSchedules IS NOT NULL AND EXISTS(SELECT 1 FROM JSON_TABLE(CONCAT('[',p_ApplicableSchedules,']'),'$[*]' COLUMNS(id INT PATH '$')) j WHERE NOT EXISTS(SELECT 1 FROM LocalScheduleSnapshots WHERE ScheduleId=j.id)) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Suất áp dụng không tồn tại'; IF newRecord THEN SET p_VoucherID=0; END IF; LEAVE main; END IF;
 INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Details) VALUES('VOUCHER',p_VoucherID,IF(newRecord,'INSERT','UPDATE'),p_UserAction,JSON_OBJECT('source','LOCAL'));
 COMMIT; SET p_ResponseCode=1,p_ResponseMessage='Đã lưu ưu đãi';
END$$
DELIMITER ;
CREATE VIEW LocalVoucherRows AS SELECT v.VoucherID,v.VoucherCode,v.VoucherName,v.DiscountType,v.DiscountValue,v.MaxDiscountAmount,v.MinOrderAmount,v.StartTime,v.EndTime,
 v.DailyLimit,v.MaxUsage,v.MaxUsagePerUser,v.MaxUsagePerUserDaily,v.TargetAudience,v.ApplicableSchedules,v.IsActive,v.IsVisible,v.Status AS CampaignState,
 v.IsDeleted,v.Description,v.CreatedBy,v.CreatedAt,v.UpdatedBy,v.UpdatedAt,
 CASE WHEN v.Status='ENDED' THEN 'ENDED' WHEN v.EndTime<NOW() THEN 'EXPIRED' WHEN NOT v.IsActive THEN 'INACTIVE' WHEN v.StartTime>NOW() THEN 'UPCOMING' ELSE 'ONGOING' END AS Status,
 COALESCE(v.MaxUsage,0) AS TotalQuantity,
 (SELECT COUNT(*) FROM LocalWebVoucherUsage u WHERE u.VoucherID=v.VoucherID AND u.State='CONSUMED') AS UsageCount,
 CASE WHEN v.Status='ENDED' THEN 'ENDED' WHEN v.EndTime<NOW() THEN 'EXPIRED' WHEN NOT v.IsActive THEN 'INACTIVE' WHEN v.StartTime>NOW() THEN 'UPCOMING' ELSE 'ONGOING' END AS DisplayStatus,
 CASE WHEN v.Status='ENDED' THEN 'Đã dừng' WHEN v.EndTime<NOW() THEN 'Đã kết thúc' WHEN NOT v.IsActive THEN 'Tạm khóa' WHEN v.StartTime>NOW() THEN 'Chưa bắt đầu' ELSE 'Đang diễn ra' END AS StatusLabel,
 CASE WHEN v.DiscountType='PERCENT' THEN 'Giảm theo %' ELSE 'Giảm số tiền' END AS DiscountTypeLabel,
 CONCAT(v.DiscountValue,IF(v.DiscountType='PERCENT','%',' đ')) AS DiscountValueDisplay,
 IF(v.MaxDiscountAmount>0,CONCAT(v.MaxDiscountAmount,' đ'),'Không giới hạn') AS MaxDiscountAmountDisplay,
 CONCAT(DATE_FORMAT(v.StartTime,'%d/%m/%Y %H:%i'),' - ',DATE_FORMAT(v.EndTime,'%d/%m/%Y %H:%i')) AS TimeRangeDisplay,
 IF(v.TargetAudience='CUSTOM_LIST','Theo danh sách','Tất cả tài khoản') AS TargetAudienceLabel,
 IF(v.DailyLimit>0,CAST(v.DailyLimit AS CHAR),'Không giới hạn') AS DailyLimitDisplay,
 IF(v.StartTime>NOW() AND v.Status<>'ENDED','1','0') AS CanEdit,
 IF(v.StartTime>NOW() AND NOT EXISTS(SELECT 1 FROM LocalWebVoucherUsage u WHERE u.VoucherID=v.VoucherID),'1','0') AS CanDelete,
 IF(v.StartTime<=NOW() AND v.EndTime>=NOW() AND v.Status<>'ENDED','1','0') AS CanStop,
 '1' AS CanViewStats,'1' AS CanChangeStatus,
 (SELECT COUNT(*) FROM VoucherAudienceMembers a WHERE a.VoucherID=v.VoucherID AND a.MemberType='INCLUDE') AS TotalIncludeMembers,
 (SELECT COUNT(*) FROM VoucherAudienceMembers a WHERE a.VoucherID=v.VoucherID AND a.MemberType='EXCLUDE') AS TotalExcludeMembers,
 CAST((SELECT JSON_ARRAYAGG(a.AccountIdentifier) FROM VoucherAudienceMembers a WHERE a.VoucherID=v.VoucherID AND a.MemberType='INCLUDE') AS CHAR) AS TargetAudienceJson,
 CAST((SELECT JSON_ARRAYAGG(a.AccountIdentifier) FROM VoucherAudienceMembers a WHERE a.VoucherID=v.VoucherID AND a.MemberType='EXCLUDE') AS CHAR) AS ExcludedAudienceJson,
 CAST((SELECT JSON_ARRAYAGG(JSON_OBJECT('fromDate',t.FromDate,'toDate',t.ToDate,'fromTime',CAST(t.FromTime AS CHAR),'toTime',CAST(t.ToTime AS CHAR))) FROM VoucherTimeSlots t WHERE t.VoucherID=v.VoucherID) AS CHAR) AS TimeSlotsJson
 FROM Vouchers v WHERE NOT v.IsDeleted;
DELIMITER $$
CREATE PROCEDURE CMS_SP_Voucher_GetById(IN p_VoucherID BIGINT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
BEGIN
 SET p_ResponseCode=IF(EXISTS(SELECT 1 FROM LocalVoucherRows WHERE VoucherID=p_VoucherID),1,-1),p_ResponseMessage=IF(p_ResponseCode=1,'Success','Voucher not found');
 SELECT r.* FROM LocalVoucherRows r WHERE r.VoucherID=p_VoucherID;
END$$
CREATE PROCEDURE CMS_SP_Voucher_GetList(IN p_Keyword VARCHAR(200),IN p_FromDate DATETIME,IN p_ToDate DATETIME,IN p_DiscountType VARCHAR(20),IN p_Status VARCHAR(20),IN p_PageIndex INT,IN p_PageSize INT,
 OUT p_TotalRecords INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE pageOffset INT;
 SET p_TotalRecords=0,p_ResponseCode=-1,p_ResponseMessage='Invalid voucher query';
 IF p_PageIndex IS NULL OR p_PageIndex<1 OR p_PageSize IS NULL OR p_PageSize<1 OR p_PageSize>1000 OR p_PageIndex>100000 THEN LEAVE main; END IF;
 SET pageOffset=(p_PageIndex-1)*p_PageSize,p_Keyword=COALESCE(TRIM(p_Keyword),'');
 SELECT COUNT(*) INTO p_TotalRecords FROM LocalVoucherRows r WHERE (p_Keyword='' OR LOCATE(LOWER(p_Keyword),LOWER(CONCAT(r.VoucherCode,' ',r.VoucherName)))>0)
  AND (p_FromDate IS NULL OR r.StartTime>=p_FromDate) AND (p_ToDate IS NULL OR r.EndTime<DATE(p_ToDate)+INTERVAL 1 DAY)
  AND (COALESCE(p_DiscountType,'ALL') IN ('ALL','') OR r.DiscountType=p_DiscountType)
  AND (COALESCE(p_Status,'ALL') IN ('ALL','') OR r.DisplayStatus=p_Status OR (p_Status='ACTIVE' AND r.DisplayStatus='ONGOING'));
 SELECT ROW_NUMBER() OVER(ORDER BY r.CreatedAt DESC,r.VoucherID DESC) AS STT,r.*,
  CONCAT(r.UsageCount,' / ',IF(r.TotalQuantity=0,'Không giới hạn',CAST(r.TotalQuantity AS CHAR))) AS UsageDisplay
  FROM LocalVoucherRows r WHERE (p_Keyword='' OR LOCATE(LOWER(p_Keyword),LOWER(CONCAT(r.VoucherCode,' ',r.VoucherName)))>0)
  AND (p_FromDate IS NULL OR r.StartTime>=p_FromDate) AND (p_ToDate IS NULL OR r.EndTime<DATE(p_ToDate)+INTERVAL 1 DAY)
  AND (COALESCE(p_DiscountType,'ALL') IN ('ALL','') OR r.DiscountType=p_DiscountType)
  AND (COALESCE(p_Status,'ALL') IN ('ALL','') OR r.DisplayStatus=p_Status OR (p_Status='ACTIVE' AND r.DisplayStatus='ONGOING')) ORDER BY r.CreatedAt DESC,r.VoucherID DESC LIMIT p_PageSize OFFSET pageOffset;
 SET p_ResponseCode=1,p_ResponseMessage='Success';
END$$
CREATE PROCEDURE CMS_SP_Voucher_GetAudienceMembers(IN p_VoucherID BIGINT,IN p_MemberType VARCHAR(20),IN p_Keyword VARCHAR(100),IN p_PageIndex INT,IN p_PageSize INT,
 OUT p_TotalRecords INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE pageOffset INT; SET p_TotalRecords=0,p_ResponseCode=-1,p_ResponseMessage='Invalid audience query';
 IF p_PageIndex IS NULL OR p_PageIndex<1 OR p_PageIndex>100000 OR p_PageSize IS NULL OR p_PageSize<1 OR p_PageSize>1000 THEN LEAVE main; END IF;
 SET pageOffset=(p_PageIndex-1)*p_PageSize,p_Keyword=COALESCE(TRIM(p_Keyword),'');
 SELECT COUNT(*) INTO p_TotalRecords FROM VoucherAudienceMembers WHERE VoucherID=p_VoucherID AND (COALESCE(p_MemberType,'ALL')='ALL' OR MemberType=p_MemberType) AND (p_Keyword='' OR LOCATE(LOWER(p_Keyword),LOWER(AccountIdentifier))>0);
 SELECT ROW_NUMBER() OVER(ORDER BY MemberID) AS STT,MemberID,VoucherID,MemberType,IF(MemberType='INCLUDE','Áp dụng','Ngoại trừ') AS MemberTypeLabel,AccountIdentifier,CreatedAt FROM VoucherAudienceMembers
  WHERE VoucherID=p_VoucherID AND (COALESCE(p_MemberType,'ALL')='ALL' OR MemberType=p_MemberType) AND (p_Keyword='' OR LOCATE(LOWER(p_Keyword),LOWER(AccountIdentifier))>0) ORDER BY MemberID LIMIT p_PageSize OFFSET pageOffset;
 SET p_ResponseCode=1,p_ResponseMessage='Success';
END$$
CREATE PROCEDURE CMS_SP_Voucher_ChangeStatus(IN p_VoucherID BIGINT,IN p_Status VARCHAR(20),IN p_UpdatedBy VARCHAR(100),OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexKey INT; DECLARE previousStatus VARCHAR(20); DECLARE startValue DATETIME; DECLARE endValue DATETIME;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 SET p_ResponseCode=-1,p_ResponseMessage='Voucher not found'; START TRANSACTION;
 SELECT ID INTO mutexKey FROM cms_admin_local.LocalAdminMutex WHERE ID=1 FOR UPDATE;
 SELECT ID INTO mutexKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT LocalWeb_VoucherActor(p_UpdatedBy,'update') THEN ROLLBACK; SET p_ResponseCode=-403,p_ResponseMessage='Không có quyền đổi trạng thái'; LEAVE main; END IF;
 SELECT Status,StartTime,EndTime INTO previousStatus,startValue,endValue FROM Vouchers WHERE VoucherID=p_VoucherID AND NOT IsDeleted FOR UPDATE;
 IF previousStatus IS NULL THEN ROLLBACK; LEAVE main; END IF;
 IF previousStatus='ENDED' THEN ROLLBACK; SET p_ResponseCode=-5,p_ResponseMessage='Không kích hoạt lại ưu đãi đã dừng'; LEAVE main; END IF;
 IF p_Status NOT IN ('ACTIVE','INACTIVE','ENDED') OR p_Status IS NULL OR (p_Status='ACTIVE' AND endValue<=NOW()) OR (p_Status='ENDED' AND (startValue>NOW() OR endValue<NOW())) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Trạng thái ưu đãi không cho phép thao tác'; LEAVE main; END IF;
 UPDATE Vouchers SET Status=p_Status,IsActive=(p_Status='ACTIVE'),IsVisible=IF(p_Status='ENDED',0,IsVisible),EndTime=IF(p_Status='ENDED',NOW(),EndTime),UpdatedBy=p_UpdatedBy,UpdatedAt=NOW(6) WHERE VoucherID=p_VoucherID;
 INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Details) VALUES('VOUCHER',p_VoucherID,'STATUS',p_UpdatedBy,JSON_OBJECT('status',p_Status));
 COMMIT; SET p_ResponseCode=1,p_ResponseMessage='Đã đổi trạng thái ưu đãi';
END$$
CREATE PROCEDURE CMS_SP_Voucher_ToggleVisible(IN p_VoucherID BIGINT,IN p_IsVisible TINYINT,IN p_UpdatedBy VARCHAR(100),OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexKey INT; DECLARE previousValue BOOLEAN;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 SET p_ResponseCode=-1,p_ResponseMessage='Voucher not found'; START TRANSACTION;
 SELECT ID INTO mutexKey FROM cms_admin_local.LocalAdminMutex WHERE ID=1 FOR UPDATE;
 SELECT ID INTO mutexKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT LocalWeb_VoucherActor(p_UpdatedBy,'update') THEN ROLLBACK; SET p_ResponseCode=-403,p_ResponseMessage='Không có quyền đổi hiển thị'; LEAVE main; END IF;
 SELECT IsVisible INTO previousValue FROM Vouchers WHERE VoucherID=p_VoucherID AND NOT IsDeleted AND Status<>'ENDED' FOR UPDATE;
 IF previousValue IS NULL OR (p_IsVisible IS NOT NULL AND p_IsVisible NOT IN (0,1)) THEN ROLLBACK; LEAVE main; END IF;
 UPDATE Vouchers SET IsVisible=COALESCE(p_IsVisible,NOT previousValue),UpdatedBy=p_UpdatedBy,UpdatedAt=NOW(6) WHERE VoucherID=p_VoucherID;
 INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Details) VALUES('VOUCHER',p_VoucherID,'VISIBLE',p_UpdatedBy,JSON_OBJECT('visible',COALESCE(p_IsVisible,NOT previousValue)));
 COMMIT; SET p_ResponseCode=1,p_ResponseMessage='Đã đổi hiển thị ưu đãi';
END$$
CREATE PROCEDURE CMS_SP_Voucher_Delete(IN p_VoucherID BIGINT,IN p_DeletedBy VARCHAR(100),OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexKey INT;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
 SET p_ResponseCode=-2,p_ResponseMessage='Chỉ xóa ưu đãi chưa bắt đầu và chưa có lượt đặt'; START TRANSACTION;
 SELECT ID INTO mutexKey FROM cms_admin_local.LocalAdminMutex WHERE ID=1 FOR UPDATE;
 SELECT ID INTO mutexKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT LocalWeb_VoucherActor(p_DeletedBy,'delete') THEN ROLLBACK; SET p_ResponseCode=-403,p_ResponseMessage='Không có quyền xóa'; LEAVE main; END IF;
 SELECT VoucherID INTO mutexKey FROM Vouchers WHERE VoucherID=p_VoucherID AND NOT IsDeleted FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM Vouchers WHERE VoucherID=p_VoucherID AND NOT IsDeleted AND StartTime>NOW()) OR EXISTS(SELECT 1 FROM LocalWebVoucherUsage WHERE VoucherID=p_VoucherID) THEN ROLLBACK; LEAVE main; END IF;
 UPDATE Vouchers SET IsDeleted=TRUE,IsActive=FALSE,IsVisible=FALSE,UpdatedBy=p_DeletedBy,UpdatedAt=NOW(6) WHERE VoucherID=p_VoucherID;
 INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Details) VALUES('VOUCHER',p_VoucherID,'DELETE',p_DeletedBy,JSON_OBJECT('soft_delete',TRUE));
 COMMIT; SET p_ResponseCode=1,p_ResponseMessage='Đã xóa ưu đãi';
END$$
DELIMITER ;
CREATE VIEW LocalVoucherUsageRows AS SELECT u.UsageId AS VoucherUsageID,u.VoucherID,o.OrderId AS WebOrderId,o.OrderId AS OrderCode,
 CAST(NULL AS SIGNED) AS OrderID,u.ReservedAtUtc+INTERVAL 7 HOUR AS UsedAt,DATE_FORMAT(u.ReservedAtUtc+INTERVAL 7 HOUR,'%d/%m/%Y %H:%i:%s') AS UsedAtDisplay,
 COALESCE(o.ReferenceCode,'') AS TransCode_Gateway,o.CustomerName,o.Phone AS CustomerPhone,o.Email AS CustomerEmail,
 CONCAT(o.Email,' / ',o.Phone) AS CustomerAccountDisplay,o.Source AS PaymentMethod,s.ShowName,DATE_FORMAT(s.StartTime,'%d/%m/%Y %H:%i') AS ShowSchedule,s.StartTime,
 o.TotalAmount,u.DiscountAmount,v.VoucherCode,v.VoucherName,o.Status AS OrderStatus,u.State AS UsageState,
 CASE o.Status WHEN 'PENDING_LOCAL' THEN 'Chờ xác nhận local' WHEN 'CONFIRMED_LOCAL' THEN 'Đã xác nhận local' WHEN 'CANCELED' THEN 'Đã hủy' ELSE 'Đã hết hạn' END AS OrderStatusLabel,
 CONCAT('customer:',u.UserId) AS CreatedBy,u.UserId FROM LocalWebVoucherUsage u JOIN Vouchers v ON v.VoucherID=u.VoucherID
 JOIN LocalWebOrders o ON o.OrderId=u.OrderId JOIN LocalScheduleRows s ON s.ScheduleId=o.ScheduleId;
DELIMITER $$
CREATE PROCEDURE CMS_SP_Voucher_GetUsageHistory(IN p_VoucherID BIGINT,IN p_Keyword VARCHAR(200),IN p_OrderStatus VARCHAR(50),IN p_FromDate DATETIME,IN p_ToDate DATETIME,IN p_PageIndex INT,IN p_PageSize INT,
 OUT p_TotalRecords INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE pageOffset INT;
 SET p_TotalRecords=0,p_ResponseCode=-1,p_ResponseMessage='Invalid usage query';
 IF p_PageIndex IS NULL OR p_PageIndex<1 OR p_PageIndex>100000 OR p_PageSize IS NULL OR p_PageSize<1 OR p_PageSize>1000 THEN LEAVE main; END IF;
 SET pageOffset=(p_PageIndex-1)*p_PageSize,p_Keyword=COALESCE(TRIM(p_Keyword),'');
 SELECT COUNT(*) INTO p_TotalRecords FROM LocalVoucherUsageRows u WHERE (p_VoucherID IS NULL OR p_VoucherID<=0 OR u.VoucherID=p_VoucherID)
  AND (p_Keyword='' OR LOCATE(LOWER(p_Keyword),LOWER(CONCAT(u.OrderCode,' ',u.VoucherCode,' ',u.CustomerName,' ',u.CustomerPhone,' ',u.CustomerEmail)))>0)
  AND (COALESCE(p_OrderStatus,'ALL') IN ('ALL','') OR u.OrderStatus=p_OrderStatus)
  AND (p_FromDate IS NULL OR u.UsedAt>=p_FromDate) AND (p_ToDate IS NULL OR u.UsedAt<DATE(p_ToDate)+INTERVAL 1 DAY);
 -- A stable two-result-set local projection. The CMS local DAO selects exactly these types; legacy nine-set probing stays remote only.
 SELECT COALESCE(p_VoucherID,0) AS VoucherID,COALESCE((SELECT VoucherCode FROM Vouchers WHERE VoucherID=p_VoucherID),'') AS VoucherCode,
  COALESCE((SELECT VoucherName FROM Vouchers WHERE VoucherID=p_VoucherID),'') AS VoucherName,
  COUNT(*) AS UsedQuantity,COALESCE((SELECT MaxUsage FROM Vouchers WHERE VoucherID=p_VoucherID),0) AS TotalQuantity,
  CAST(COUNT(*) AS CHAR) AS UsedQuantityDisplay,COUNT(DISTINCT UserId) AS DistinctUsersCount,COUNT(*) AS TransactionCount,
  COALESCE(SUM(TotalAmount),0) AS TotalTransactionAmount,COALESCE(SUM(DiscountAmount),0) AS TotalDiscountAmount
 FROM LocalVoucherUsageRows u WHERE u.UsageState='CONSUMED' AND (p_VoucherID IS NULL OR p_VoucherID<=0 OR u.VoucherID=p_VoucherID)
  AND (p_Keyword='' OR LOCATE(LOWER(p_Keyword),LOWER(CONCAT(u.OrderCode,' ',u.VoucherCode,' ',u.CustomerName,' ',u.CustomerPhone,' ',u.CustomerEmail)))>0)
  AND (COALESCE(p_OrderStatus,'ALL') IN ('ALL','') OR u.OrderStatus=p_OrderStatus)
  AND (p_FromDate IS NULL OR u.UsedAt>=p_FromDate) AND (p_ToDate IS NULL OR u.UsedAt<DATE(p_ToDate)+INTERVAL 1 DAY);
 SELECT ROW_NUMBER() OVER(ORDER BY u.UsedAt DESC,u.VoucherUsageID DESC) AS STT,u.* FROM LocalVoucherUsageRows u
  WHERE (p_VoucherID IS NULL OR p_VoucherID<=0 OR u.VoucherID=p_VoucherID)
  AND (p_Keyword='' OR LOCATE(LOWER(p_Keyword),LOWER(CONCAT(u.OrderCode,' ',u.VoucherCode,' ',u.CustomerName,' ',u.CustomerPhone,' ',u.CustomerEmail)))>0)
  AND (COALESCE(p_OrderStatus,'ALL') IN ('ALL','') OR u.OrderStatus=p_OrderStatus)
  AND (p_FromDate IS NULL OR u.UsedAt>=p_FromDate) AND (p_ToDate IS NULL OR u.UsedAt<DATE(p_ToDate)+INTERVAL 1 DAY)
  ORDER BY u.UsedAt DESC,u.VoucherUsageID DESC LIMIT p_PageSize OFFSET pageOffset;
 SET p_ResponseCode=1,p_ResponseMessage='Success';
END$$
DELIMITER ;
INSERT INTO SchemaVersions(Version,Description) VALUES('29','Local voucher configuration audience slots quota and read projections');
