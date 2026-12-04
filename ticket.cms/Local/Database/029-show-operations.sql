USE ticket_local;
-- DEC-A23 items2/3/16; no rewriting existing rows.
CREATE TABLE IF NOT EXISTS LocalOperationsAudit(
 AuditId BIGINT AUTO_INCREMENT PRIMARY KEY,EntityType VARCHAR(30) NOT NULL,EntityId BIGINT NOT NULL,
 ActionName VARCHAR(40) NOT NULL,Actor VARCHAR(50) NOT NULL,Reason VARCHAR(500) NULL,
 Details JSON NULL,CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
 KEY IX_LocalOperationsAudit_Entity(EntityType,EntityId,AuditId)) ENGINE=InnoDB;
CREATE OR REPLACE VIEW LocalShowRows AS SELECT sh.*,
 (SELECT COUNT(*) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID) AS LifetimeScheduleCount,
 CASE
 WHEN EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.StartTime<=NOW() AND s.EndTime>NOW()) THEN 'RUNNING'
 WHEN EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.StartTime>NOW()) THEN 'UPCOMING'
 WHEN EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.EndTime<=NOW()) THEN 'ENDED'
 ELSE 'UNSCHEDULED' END AS PerformanceStatus,
 (SELECT COUNT(*) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED') AS ScheduleCount,
 (SELECT MIN(s.StartTime) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED') AS FirstScheduleTime,
 (SELECT MAX(s.EndTime) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED') AS LastScheduleTime,
 (SELECT MIN(s.StartTime) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED') AS ExpectedStartDate,
 (SELECT MAX(s.EndTime) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED') AS ExpectedEndDate,
 (SELECT MIN(s.OpenSaleTime) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED') AS OpenDate,
 (SELECT MIN(s.StartTime) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.StartTime>=NOW()) AS NearestScheduleTime,
 (SELECT s.Duration FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED' ORDER BY s.StartTime,s.ScheduleId LIMIT 1) AS Duration,
 (SELECT s.ScheduleId FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.StartTime>=NOW() ORDER BY s.StartTime,s.ScheduleId LIMIT 1) AS NearestScheduleId,
 (SELECT COUNT(*) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status='OPEN_SALE') AS OpenSaleScheduleCount,
 (SELECT MIN(p.Price) FROM SchedulePrices p JOIN ShowSchedules s ON s.ScheduleId=p.ScheduleId WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status NOT IN ('CANCELED','ENDED') AND s.StartTime>=NOW()) AS MinPrice,
 (SELECT GROUP_CONCAT(c.CategoryName ORDER BY c.CategoryID SEPARATOR ', ') FROM ShowCategories c JOIN ShowCategoryMapping m ON m.CategoryID=c.CategoryID WHERE m.ShowID=sh.ShowID) AS CategoryNames,
 COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('CategoryID',c.CategoryID,'CategoryName',c.CategoryName)) FROM ShowCategories c JOIN ShowCategoryMapping m ON m.CategoryID=c.CategoryID WHERE m.ShowID=sh.ShowID),JSON_ARRAY()) AS CategoryIdsJson,
 COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('CategoryID',c.CategoryID,'CategoryName',c.CategoryName)) FROM ShowCategories c JOIN ShowCategoryMapping m ON m.CategoryID=c.CategoryID WHERE m.ShowID=sh.ShowID),JSON_ARRAY()) AS CategoryJson,
 COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('GalleryID',g.GalleryID,'ImageUrl',g.ImageUrl,'SortOrder',g.SortOrder)) FROM ShowGallery g WHERE g.ShowID=sh.ShowID),JSON_ARRAY()) AS GalleryJson,
 COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('ScheduleId',s.ScheduleId,'HallName',s.HallName,'VenueName',s.VenueName,'StartTime',s.StartTime,'EndTime',s.EndTime,'Status',s.Status,'Duration',s.Duration,'AvailableSeats',s.AvailableSeats,'MinPrice',s.MinPrice)) FROM LocalScheduleRows s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status NOT IN ('CANCELED','ENDED')),JSON_ARRAY()) AS SchedulesJson,
 TRUE AS IsOnlineSale,TRUE AS IsOfflineSale
 FROM Shows sh;
DELIMITER $$
DROP PROCEDURE IF EXISTS CMS_SP_Show_Insert$$
CREATE PROCEDURE CMS_SP_Show_Insert(IN p_ShowCode VARCHAR(50),
    IN p_ShowName VARCHAR(150),
    IN p_SubTitle VARCHAR(255),
    IN p_ShowType VARCHAR(100),
    IN p_TargetAudience VARCHAR(100),
    IN p_Producer VARCHAR(255),
    IN p_SuitableVenue VARCHAR(255),
    IN p_WorkOrigin VARCHAR(255),
    IN p_ShortDescription VARCHAR(500),
    IN p_Description MEDIUMTEXT,
    IN p_CoreValuesJson LONGTEXT,
    IN p_RolesJson LONGTEXT,
    IN p_Status VARCHAR(20),
    IN p_Director VARCHAR(100),
    IN p_Performers VARCHAR(500),
    IN p_AvatarUrl VARCHAR(500),
    IN p_PosterUrl VARCHAR(500),
    IN p_TrailerUrl VARCHAR(500),
    IN p_Duration INT,
    IN p_CategoryIdsJson LONGTEXT,
    IN p_GalleryUrlsJson LONGTEXT,
    IN p_CreatedBy VARCHAR(50),
    OUT p_NewShowId INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Show_Insert',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_NewShowId=0; SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF COALESCE(TRIM(p_ShowName),'')='' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Tên show bắt buộc'; LEAVE main; END IF;IF p_CategoryIdsJson IS NOT NULL AND p_CategoryIdsJson<>'' AND NOT JSON_VALID(p_CategoryIdsJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON nội dung show không hợp lệ'; LEAVE main; END IF;IF p_CategoryIdsJson IS NOT NULL AND p_CategoryIdsJson<>'' AND JSON_TYPE(CAST(p_CategoryIdsJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Nội dung JSON phải là mảng'; LEAVE main; END IF;IF p_GalleryUrlsJson IS NOT NULL AND p_GalleryUrlsJson<>'' AND NOT JSON_VALID(p_GalleryUrlsJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON nội dung show không hợp lệ'; LEAVE main; END IF;IF p_GalleryUrlsJson IS NOT NULL AND p_GalleryUrlsJson<>'' AND JSON_TYPE(CAST(p_GalleryUrlsJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Nội dung JSON phải là mảng'; LEAVE main; END IF;IF p_CoreValuesJson IS NOT NULL AND p_CoreValuesJson<>'' AND NOT JSON_VALID(p_CoreValuesJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON nội dung show không hợp lệ'; LEAVE main; END IF;IF p_CoreValuesJson IS NOT NULL AND p_CoreValuesJson<>'' AND JSON_TYPE(CAST(p_CoreValuesJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Nội dung JSON phải là mảng'; LEAVE main; END IF;IF p_RolesJson IS NOT NULL AND p_RolesJson<>'' AND NOT JSON_VALID(p_RolesJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON nội dung show không hợp lệ'; LEAVE main; END IF;IF p_RolesJson IS NOT NULL AND p_RolesJson<>'' AND JSON_TYPE(CAST(p_RolesJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Nội dung JSON phải là mảng'; LEAVE main; END IF;IF p_CategoryIdsJson IS NOT NULL AND p_CategoryIdsJson<>'' THEN
 IF EXISTS(SELECT 1 FROM JSON_TABLE(p_CategoryIdsJson,'$[*]' COLUMNS(ID INT PATH '$' ERROR ON ERROR)) t WHERE t.ID IS NULL OR NOT EXISTS(SELECT 1 FROM ShowCategories c WHERE c.CategoryID=t.ID)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Thể loại không tồn tại'; LEAVE main; END IF; END IF;IF p_ShowCode IS NOT NULL AND TRIM(p_ShowCode)<>'' AND EXISTS(SELECT 1 FROM Shows WHERE ShowCode=TRIM(p_ShowCode)) THEN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Mã show bị trùng'; LEAVE main; END IF;IF p_Status IS NOT NULL AND p_Status<>'DRAFT' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Show mới phải là nháp'; LEAVE main; END IF; INSERT INTO Shows(ShowCode,ShowName,SubTitle,ShowType,TargetAudience,Producer,SuitableVenue,WorkOrigin,ShortDescription,Description,CoreValuesJson,RolesJson,Director,Performers,AvatarUrl,PosterUrl,TrailerUrl,Status,CreatedBy) VALUES(COALESCE(NULLIF(TRIM(p_ShowCode),''),CONCAT('LOCAL_',REPLACE(UUID(),'-',''))),p_ShowName,p_SubTitle,p_ShowType,p_TargetAudience,p_Producer,p_SuitableVenue,p_WorkOrigin,p_ShortDescription,p_Description,NULLIF(p_CoreValuesJson,''),NULLIF(p_RolesJson,''),p_Director,p_Performers,p_AvatarUrl,p_PosterUrl,p_TrailerUrl,COALESCE(p_Status,'DRAFT'),p_CreatedBy); SET p_NewShowId=LAST_INSERT_ID(); IF p_CategoryIdsJson IS NOT NULL THEN DELETE FROM ShowCategoryMapping WHERE ShowID=p_NewShowId;
 INSERT INTO ShowCategoryMapping(ShowID,CategoryID) SELECT DISTINCT p_NewShowId,t.ID FROM JSON_TABLE(COALESCE(NULLIF(p_CategoryIdsJson,''),'[]'),'$[*]' COLUMNS(ID INT PATH '$')) t; END IF;
 IF p_GalleryUrlsJson IS NOT NULL THEN DELETE FROM ShowGallery WHERE ShowID=p_NewShowId;
 INSERT INTO ShowGallery(ShowID,ImageUrl,SortOrder) SELECT p_NewShowId,t.Url,t.Ord FROM JSON_TABLE(COALESCE(NULLIF(p_GalleryUrlsJson,''),'[]'),'$[*]' COLUMNS(Ord FOR ORDINALITY,Url VARCHAR(500) PATH '$' ERROR ON ERROR)) t WHERE COALESCE(TRIM(t.Url),'')<>''; END IF;
    INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Details) SELECT 'SHOW',p_NewShowId,'INSERT',p_CreatedBy,JSON_OBJECT('status',Status,'deleted',IsDeleted) FROM Shows WHERE ShowID=p_NewShowId;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Show_Update$$
CREATE PROCEDURE CMS_SP_Show_Update(IN p_ShowId INT,
    IN p_ShowCode VARCHAR(50),
    IN p_ShowName VARCHAR(150),
    IN p_SubTitle VARCHAR(255),
    IN p_ShowType VARCHAR(100),
    IN p_TargetAudience VARCHAR(100),
    IN p_Producer VARCHAR(255),
    IN p_SuitableVenue VARCHAR(255),
    IN p_WorkOrigin VARCHAR(255),
    IN p_ShortDescription VARCHAR(500),
    IN p_Description MEDIUMTEXT,
    IN p_CoreValuesJson LONGTEXT,
    IN p_RolesJson LONGTEXT,
    IN p_Director VARCHAR(100),
    IN p_Performers VARCHAR(500),
    IN p_AvatarUrl VARCHAR(500),
    IN p_PosterUrl VARCHAR(500),
    IN p_TrailerUrl VARCHAR(500),
    IN p_Duration INT,
    IN p_CategoryIdsJson LONGTEXT,
    IN p_GalleryUrlsJson LONGTEXT,
    IN p_ModifiedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Show_Update',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF COALESCE(TRIM(p_ShowName),'')='' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Tên show bắt buộc'; LEAVE main; END IF;IF p_CategoryIdsJson IS NOT NULL AND p_CategoryIdsJson<>'' AND NOT JSON_VALID(p_CategoryIdsJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON nội dung show không hợp lệ'; LEAVE main; END IF;IF p_CategoryIdsJson IS NOT NULL AND p_CategoryIdsJson<>'' AND JSON_TYPE(CAST(p_CategoryIdsJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Nội dung JSON phải là mảng'; LEAVE main; END IF;IF p_GalleryUrlsJson IS NOT NULL AND p_GalleryUrlsJson<>'' AND NOT JSON_VALID(p_GalleryUrlsJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON nội dung show không hợp lệ'; LEAVE main; END IF;IF p_GalleryUrlsJson IS NOT NULL AND p_GalleryUrlsJson<>'' AND JSON_TYPE(CAST(p_GalleryUrlsJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Nội dung JSON phải là mảng'; LEAVE main; END IF;IF p_CoreValuesJson IS NOT NULL AND p_CoreValuesJson<>'' AND NOT JSON_VALID(p_CoreValuesJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON nội dung show không hợp lệ'; LEAVE main; END IF;IF p_CoreValuesJson IS NOT NULL AND p_CoreValuesJson<>'' AND JSON_TYPE(CAST(p_CoreValuesJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Nội dung JSON phải là mảng'; LEAVE main; END IF;IF p_RolesJson IS NOT NULL AND p_RolesJson<>'' AND NOT JSON_VALID(p_RolesJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON nội dung show không hợp lệ'; LEAVE main; END IF;IF p_RolesJson IS NOT NULL AND p_RolesJson<>'' AND JSON_TYPE(CAST(p_RolesJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Nội dung JSON phải là mảng'; LEAVE main; END IF;IF p_CategoryIdsJson IS NOT NULL AND p_CategoryIdsJson<>'' THEN
 IF EXISTS(SELECT 1 FROM JSON_TABLE(p_CategoryIdsJson,'$[*]' COLUMNS(ID INT PATH '$' ERROR ON ERROR)) t WHERE t.ID IS NULL OR NOT EXISTS(SELECT 1 FROM ShowCategories c WHERE c.CategoryID=t.ID)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Thể loại không tồn tại'; LEAVE main; END IF; END IF;IF NOT EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Show không tồn tại'; LEAVE main; END IF;IF p_ShowCode IS NOT NULL AND TRIM(p_ShowCode)<>'' AND EXISTS(SELECT 1 FROM Shows WHERE ShowCode=TRIM(p_ShowCode) AND ShowID<>p_ShowId) THEN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Mã show bị trùng'; LEAVE main; END IF; UPDATE Shows SET ShowCode=COALESCE(NULLIF(TRIM(p_ShowCode),''),ShowCode),ShowName=p_ShowName,SubTitle=p_SubTitle,ShowType=p_ShowType,TargetAudience=p_TargetAudience,Producer=p_Producer,SuitableVenue=p_SuitableVenue,WorkOrigin=p_WorkOrigin,ShortDescription=p_ShortDescription,Description=p_Description,CoreValuesJson=NULLIF(p_CoreValuesJson,''),RolesJson=NULLIF(p_RolesJson,''),Director=p_Director,Performers=p_Performers,AvatarUrl=p_AvatarUrl,PosterUrl=p_PosterUrl,TrailerUrl=p_TrailerUrl,LastModified=NOW(),ModifiedBy=p_ModifiedBy WHERE ShowID=p_ShowId; IF p_CategoryIdsJson IS NOT NULL THEN DELETE FROM ShowCategoryMapping WHERE ShowID=p_ShowId;
 INSERT INTO ShowCategoryMapping(ShowID,CategoryID) SELECT DISTINCT p_ShowId,t.ID FROM JSON_TABLE(COALESCE(NULLIF(p_CategoryIdsJson,''),'[]'),'$[*]' COLUMNS(ID INT PATH '$')) t; END IF;
 IF p_GalleryUrlsJson IS NOT NULL THEN DELETE FROM ShowGallery WHERE ShowID=p_ShowId;
 INSERT INTO ShowGallery(ShowID,ImageUrl,SortOrder) SELECT p_ShowId,t.Url,t.Ord FROM JSON_TABLE(COALESCE(NULLIF(p_GalleryUrlsJson,''),'[]'),'$[*]' COLUMNS(Ord FOR ORDINALITY,Url VARCHAR(500) PATH '$' ERROR ON ERROR)) t WHERE COALESCE(TRIM(t.Url),'')<>''; END IF;
    INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Details) SELECT 'SHOW',p_ShowId,'UPDATE',p_ModifiedBy,JSON_OBJECT('status',Status,'deleted',IsDeleted) FROM Shows WHERE ShowID=p_ShowId;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Show_Delete$$
CREATE PROCEDURE CMS_SP_Show_Delete(IN p_ShowId INT,
    IN p_ModifiedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Show_Delete',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Show không tồn tại'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM ShowSchedules WHERE ShowID=p_ShowId) THEN ROLLBACK; SET p_ResponseCode=-2; SET p_ResponseMessage='Show đã có lịch diễn'; LEAVE main; END IF; UPDATE Shows SET IsDeleted=1,LastModified=NOW(),ModifiedBy=p_ModifiedBy WHERE ShowID=p_ShowId;
    INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Details) SELECT 'SHOW',p_ShowId,'DELETE',p_ModifiedBy,JSON_OBJECT('status',Status,'deleted',IsDeleted) FROM Shows WHERE ShowID=p_ShowId;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Show_ChangeStatus$$
CREATE PROCEDURE CMS_SP_Show_ChangeStatus(IN p_ShowId INT,
    IN p_Status VARCHAR(20),
    IN p_ModifiedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Show_ChangeStatus',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Show không tồn tại'; LEAVE main; END IF;IF p_Status IS NULL OR p_Status NOT IN ('DRAFT','READY','CLOSED') THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Trạng thái không hợp lệ'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND ((Status='READY' AND p_Status='DRAFT') OR (Status='CLOSED' AND p_Status<>'CLOSED') OR (Status='DRAFT' AND p_Status='CLOSED'))) THEN ROLLBACK; SET p_ResponseCode=-2; SET p_ResponseMessage='Không cho phép chuyển trạng thái'; LEAVE main; END IF;IF p_Status='CLOSED' AND EXISTS(SELECT 1 FROM ShowSchedules WHERE ShowID=p_ShowId AND NOT IsDeleted AND Status<>'CANCELED' AND EndTime>NOW()) THEN ROLLBACK; SET p_ResponseCode=-2; SET p_ResponseMessage='Show còn lịch hoạt động'; LEAVE main; END IF; UPDATE Shows SET Status=p_Status,LastModified=NOW(),ModifiedBy=p_ModifiedBy WHERE ShowID=p_ShowId;
    INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Details) SELECT 'SHOW',p_ShowId,'CHANGESTATUS',p_ModifiedBy,JSON_OBJECT('status',Status,'deleted',IsDeleted) FROM Shows WHERE ShowID=p_ShowId;
    COMMIT;
END$$
DELIMITER ;
INSERT INTO SchemaVersions(Version,Description) VALUES(14,'Local show schedule labels live close guard and operation audit') ON DUPLICATE KEY UPDATE Description=Description;
