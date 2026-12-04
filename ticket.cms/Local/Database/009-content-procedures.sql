USE ticket_local;
DELIMITER $$

DROP PROCEDURE IF EXISTS CMS_SP_Staff_Insert$$
CREATE PROCEDURE CMS_SP_Staff_Insert(IN p_FullName VARCHAR(100),
    IN p_Title VARCHAR(100),
    IN p_DisplayOrder INT,
    IN p_AvatarUrl VARCHAR(500),
    IN p_Description VARCHAR(2000),
    IN p_CreatedBy VARCHAR(50),
    OUT p_NewStaffID INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_NewStaffID = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF COALESCE(TRIM(p_FullName),'')='' OR (p_DisplayOrder IS NOT NULL AND (p_DisplayOrder<1 OR p_DisplayOrder>8)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM StaffMembers WHERE NOT IsDeleted AND DisplayOrder=p_DisplayOrder) THEN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Vị trí hiển thị bị trùng'; LEAVE main; END IF;
INSERT INTO StaffMembers(FullName,Title,DisplayOrder,AvatarUrl,Description,CreatedBy) VALUES(p_FullName,p_Title,p_DisplayOrder,p_AvatarUrl,p_Description,p_CreatedBy); SET p_NewStaffID=LAST_INSERT_ID();
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Staff_Update$$
CREATE PROCEDURE CMS_SP_Staff_Update(IN p_StaffID INT,
    IN p_FullName VARCHAR(100),
    IN p_Title VARCHAR(100),
    IN p_DisplayOrder INT,
    IN p_AvatarUrl VARCHAR(500),
    IN p_Description VARCHAR(2000),
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM StaffMembers WHERE StaffID=p_StaffID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không tồn tại'; LEAVE main; END IF;IF COALESCE(TRIM(p_FullName),'')='' OR (p_DisplayOrder IS NOT NULL AND (p_DisplayOrder<1 OR p_DisplayOrder>8)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM StaffMembers WHERE NOT IsDeleted AND DisplayOrder=p_DisplayOrder AND StaffID<>p_StaffID) THEN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Vị trí hiển thị bị trùng'; LEAVE main; END IF;
UPDATE StaffMembers SET FullName=p_FullName,Title=p_Title,DisplayOrder=p_DisplayOrder,AvatarUrl=p_AvatarUrl,Description=p_Description,UpdatedAt=NOW(6),UpdatedBy=p_UpdatedBy WHERE StaffID=p_StaffID;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Staff_Delete$$
CREATE PROCEDURE CMS_SP_Staff_Delete(IN p_StaffID INT,
    IN p_DeletedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM StaffMembers WHERE StaffID=p_StaffID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không tồn tại'; LEAVE main; END IF;
UPDATE StaffMembers SET IsDeleted=TRUE,UpdatedAt=NOW(6),UpdatedBy=p_DeletedBy WHERE StaffID=p_StaffID;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Staff_GetByID$$
CREATE PROCEDURE CMS_SP_Staff_GetByID(IN p_StaffID INT,
    OUT p_TotalRecords INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_TotalRecords = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    SELECT COUNT(*) INTO p_TotalRecords FROM StaffMembers WHERE StaffID=p_StaffID AND NOT IsDeleted;IF p_TotalRecords=0 THEN SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không tồn tại'; LEAVE main; END IF;
SELECT * FROM StaffMembers WHERE StaffID=p_StaffID AND NOT IsDeleted;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Staff_GetList$$
CREATE PROCEDURE CMS_SP_Staff_GetList(IN p_Keyword VARCHAR(100),
    IN p_Status VARCHAR(10),
    IN p_PageIndex INT,
    IN p_PageSize INT,
    OUT p_TotalRecords INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE pageSize INT; DECLARE skipRows BIGINT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_TotalRecords = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF p_PageIndex IS NULL OR p_PageSize IS NULL OR p_PageIndex<1 OR p_PageSize<1 OR p_PageSize>100000 OR p_PageIndex>100000 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Invalid local pagination'; END IF;
    SET pageSize=p_PageSize; SET skipRows=(CAST(p_PageIndex AS SIGNED)-1)*pageSize;
SELECT COUNT(*) INTO p_TotalRecords FROM StaffMembers WHERE NOT IsDeleted AND ((p_Status IS NULL OR p_Status='' OR p_Status='ALL') OR Status=p_Status) AND (p_Keyword IS NULL OR p_Keyword='' OR FullName LIKE CONCAT('%',p_Keyword,'%'));
SELECT * FROM StaffMembers WHERE NOT IsDeleted AND ((p_Status IS NULL OR p_Status='' OR p_Status='ALL') OR Status=p_Status) AND (p_Keyword IS NULL OR p_Keyword='' OR FullName LIKE CONCAT('%',p_Keyword,'%')) ORDER BY DisplayOrder,StaffID LIMIT pageSize OFFSET skipRows;
    
END$$

DROP PROCEDURE IF EXISTS SP_Staff_GetAll$$
CREATE PROCEDURE SP_Staff_GetAll()
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    
    
    SELECT * FROM StaffMembers WHERE NOT IsDeleted AND Status='ACTIVE' ORDER BY DisplayOrder,StaffID;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Sponsor_Insert$$
CREATE PROCEDURE CMS_SP_Sponsor_Insert(IN p_SponsorName VARCHAR(200),
    IN p_LogoUrl VARCHAR(500),
    IN p_DisplayOrder INT,
    IN p_CreatedBy VARCHAR(50),
    OUT p_NewSponsorID INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_NewSponsorID = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF COALESCE(TRIM(p_SponsorName),'')='' OR (p_DisplayOrder IS NOT NULL AND (p_DisplayOrder<1 OR p_DisplayOrder>10)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM Sponsors WHERE NOT IsDeleted AND DisplayOrder=p_DisplayOrder) THEN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Vị trí hiển thị bị trùng'; LEAVE main; END IF;
INSERT INTO Sponsors(SponsorName,LogoUrl,DisplayOrder,CreatedBy) VALUES(p_SponsorName,p_LogoUrl,p_DisplayOrder,p_CreatedBy); SET p_NewSponsorID=LAST_INSERT_ID();
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Sponsor_Update$$
CREATE PROCEDURE CMS_SP_Sponsor_Update(IN p_SponsorID INT,
    IN p_SponsorName VARCHAR(200),
    IN p_LogoUrl VARCHAR(500),
    IN p_DisplayOrder INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM Sponsors WHERE SponsorID=p_SponsorID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không tồn tại'; LEAVE main; END IF;IF COALESCE(TRIM(p_SponsorName),'')='' OR (p_DisplayOrder IS NOT NULL AND (p_DisplayOrder<1 OR p_DisplayOrder>10)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM Sponsors WHERE NOT IsDeleted AND DisplayOrder=p_DisplayOrder AND SponsorID<>p_SponsorID) THEN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Vị trí hiển thị bị trùng'; LEAVE main; END IF;
UPDATE Sponsors SET SponsorName=p_SponsorName,LogoUrl=p_LogoUrl,DisplayOrder=p_DisplayOrder,UpdatedAt=NOW(6) WHERE SponsorID=p_SponsorID;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Sponsor_Delete$$
CREATE PROCEDURE CMS_SP_Sponsor_Delete(IN p_SponsorID INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM Sponsors WHERE SponsorID=p_SponsorID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không tồn tại'; LEAVE main; END IF;
UPDATE Sponsors SET IsDeleted=TRUE,UpdatedAt=NOW(6) WHERE SponsorID=p_SponsorID;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Sponsor_GetByID$$
CREATE PROCEDURE CMS_SP_Sponsor_GetByID(IN p_SponsorID INT,
    OUT p_TotalRecords INT)
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    SET p_TotalRecords = 0;
    
    SELECT COUNT(*) INTO p_TotalRecords FROM Sponsors WHERE SponsorID=p_SponsorID AND NOT IsDeleted;
SELECT * FROM Sponsors WHERE SponsorID=p_SponsorID AND NOT IsDeleted;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Sponsor_GetList$$
CREATE PROCEDURE CMS_SP_Sponsor_GetList(IN p_Status VARCHAR(10),
    IN p_PageIndex INT,
    IN p_PageSize INT,
    OUT p_TotalRecords INT)
main: BEGIN
    DECLARE pageSize INT; DECLARE skipRows BIGINT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    SET p_TotalRecords = 0;
    
    IF p_PageIndex IS NULL OR p_PageSize IS NULL OR p_PageIndex<1 OR p_PageSize<1 OR p_PageSize>100000 OR p_PageIndex>100000 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Invalid local pagination'; END IF;
    SET pageSize=p_PageSize; SET skipRows=(CAST(p_PageIndex AS SIGNED)-1)*pageSize;
SELECT COUNT(*) INTO p_TotalRecords FROM Sponsors WHERE NOT IsDeleted AND ((p_Status IS NULL OR p_Status='' OR p_Status='ALL') OR Status=p_Status);
SELECT * FROM Sponsors WHERE NOT IsDeleted AND ((p_Status IS NULL OR p_Status='' OR p_Status='ALL') OR Status=p_Status) ORDER BY DisplayOrder,SponsorID LIMIT pageSize OFFSET skipRows;
    
END$$

DROP PROCEDURE IF EXISTS SP_Sponsor_GetAll$$
CREATE PROCEDURE SP_Sponsor_GetAll()
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    
    
    SELECT * FROM Sponsors WHERE NOT IsDeleted AND Status='ACTIVE' ORDER BY DisplayOrder,SponsorID;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_SitePartner_Insert$$
CREATE PROCEDURE CMS_SP_SitePartner_Insert(IN p_PartnerName VARCHAR(200),
    IN p_LogoUrl VARCHAR(500),
    IN p_WebsiteUrl VARCHAR(500),
    IN p_DisplayOrder INT,
    IN p_CreatedBy VARCHAR(50),
    OUT p_NewPartnerID INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_NewPartnerID = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF COALESCE(TRIM(p_PartnerName),'')='' OR (p_DisplayOrder IS NOT NULL AND (p_DisplayOrder<1 OR p_DisplayOrder>100)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM SitePartners WHERE NOT IsDeleted AND DisplayOrder=p_DisplayOrder) THEN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Vị trí hiển thị bị trùng'; LEAVE main; END IF;
INSERT INTO SitePartners(PartnerName,LogoUrl,WebsiteUrl,DisplayOrder,CreatedBy) VALUES(p_PartnerName,p_LogoUrl,p_WebsiteUrl,p_DisplayOrder,p_CreatedBy); SET p_NewPartnerID=LAST_INSERT_ID();
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_SitePartner_Update$$
CREATE PROCEDURE CMS_SP_SitePartner_Update(IN p_PartnerID INT,
    IN p_PartnerName VARCHAR(200),
    IN p_LogoUrl VARCHAR(500),
    IN p_WebsiteUrl VARCHAR(500),
    IN p_DisplayOrder INT,
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM SitePartners WHERE PartnerID=p_PartnerID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không tồn tại'; LEAVE main; END IF;IF COALESCE(TRIM(p_PartnerName),'')='' OR (p_DisplayOrder IS NOT NULL AND (p_DisplayOrder<1 OR p_DisplayOrder>100)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM SitePartners WHERE NOT IsDeleted AND DisplayOrder=p_DisplayOrder AND PartnerID<>p_PartnerID) THEN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Vị trí hiển thị bị trùng'; LEAVE main; END IF;
UPDATE SitePartners SET PartnerName=p_PartnerName,LogoUrl=p_LogoUrl,WebsiteUrl=p_WebsiteUrl,DisplayOrder=p_DisplayOrder,UpdatedAt=NOW(6),UpdatedBy=p_UpdatedBy WHERE PartnerID=p_PartnerID;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_SitePartner_Delete$$
CREATE PROCEDURE CMS_SP_SitePartner_Delete(IN p_PartnerID INT,
    IN p_DeletedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM SitePartners WHERE PartnerID=p_PartnerID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không tồn tại'; LEAVE main; END IF;
UPDATE SitePartners SET IsDeleted=TRUE,UpdatedAt=NOW(6),UpdatedBy=p_DeletedBy WHERE PartnerID=p_PartnerID;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_SitePartner_GetByID$$
CREATE PROCEDURE CMS_SP_SitePartner_GetByID(IN p_PartnerID INT,
    OUT p_TotalRecords INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_TotalRecords = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    SELECT COUNT(*) INTO p_TotalRecords FROM SitePartners WHERE PartnerID=p_PartnerID AND NOT IsDeleted;IF p_TotalRecords=0 THEN SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không tồn tại'; LEAVE main; END IF;
SELECT * FROM SitePartners WHERE PartnerID=p_PartnerID AND NOT IsDeleted;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_SitePartner_GetList$$
CREATE PROCEDURE CMS_SP_SitePartner_GetList(IN p_Keyword VARCHAR(100),
    IN p_Status VARCHAR(20),
    IN p_PageIndex INT,
    IN p_PageSize INT,
    OUT p_TotalRecords INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE pageSize INT; DECLARE skipRows BIGINT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_TotalRecords = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF p_PageIndex IS NULL OR p_PageSize IS NULL OR p_PageIndex<1 OR p_PageSize<1 OR p_PageSize>100000 OR p_PageIndex>100000 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Invalid local pagination'; END IF;
    SET pageSize=p_PageSize; SET skipRows=(CAST(p_PageIndex AS SIGNED)-1)*pageSize;
SELECT COUNT(*) INTO p_TotalRecords FROM SitePartners WHERE NOT IsDeleted AND ((p_Status IS NULL OR p_Status='' OR p_Status='ALL') OR Status=p_Status) AND (p_Keyword IS NULL OR p_Keyword='' OR PartnerName LIKE CONCAT('%',p_Keyword,'%'));
SELECT * FROM SitePartners WHERE NOT IsDeleted AND ((p_Status IS NULL OR p_Status='' OR p_Status='ALL') OR Status=p_Status) AND (p_Keyword IS NULL OR p_Keyword='' OR PartnerName LIKE CONCAT('%',p_Keyword,'%')) ORDER BY DisplayOrder,PartnerID LIMIT pageSize OFFSET skipRows;
    
END$$

DROP PROCEDURE IF EXISTS SP_SitePartner_GetAll$$
CREATE PROCEDURE SP_SitePartner_GetAll()
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    
    
    SELECT * FROM SitePartners WHERE NOT IsDeleted AND Status='ACTIVE' ORDER BY DisplayOrder,PartnerID;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_BusinessSector_Insert$$
CREATE PROCEDURE CMS_SP_BusinessSector_Insert(IN p_Position INT,
    IN p_Icon VARCHAR(255),
    IN p_Title VARCHAR(200),
    IN p_Description TEXT,
    IN p_LinkCta VARCHAR(500),
    IN p_CreatedBy VARCHAR(50),
    OUT p_NewSectorId INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_NewSectorId = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF COALESCE(TRIM(p_Title),'')='' OR (p_Position IS NOT NULL AND (p_Position<1 OR p_Position>10)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;
INSERT INTO BusinessSectors(Position,Icon,Title,Description,LinkCta,CreatedBy) VALUES(p_Position,p_Icon,p_Title,p_Description,p_LinkCta,p_CreatedBy); SET p_NewSectorId=LAST_INSERT_ID();
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_BusinessSector_Update$$
CREATE PROCEDURE CMS_SP_BusinessSector_Update(IN p_SectorId INT,
    IN p_Position INT,
    IN p_Icon VARCHAR(255),
    IN p_Title VARCHAR(200),
    IN p_Description TEXT,
    IN p_LinkCta VARCHAR(500),
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM BusinessSectors WHERE SectorId=p_SectorId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không tồn tại'; LEAVE main; END IF;IF COALESCE(TRIM(p_Title),'')='' OR (p_Position IS NOT NULL AND (p_Position<1 OR p_Position>10)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;
UPDATE BusinessSectors SET Position=p_Position,Icon=p_Icon,Title=p_Title,Description=p_Description,LinkCta=p_LinkCta,UpdatedDate=NOW(6),UpdatedBy=p_UpdatedBy WHERE SectorId=p_SectorId;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_BusinessSector_Delete$$
CREATE PROCEDURE CMS_SP_BusinessSector_Delete(IN p_SectorId INT,
    IN p_DeletedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM BusinessSectors WHERE SectorId=p_SectorId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không tồn tại'; LEAVE main; END IF;
UPDATE BusinessSectors SET IsDeleted=TRUE,UpdatedDate=NOW(6),UpdatedBy=p_DeletedBy WHERE SectorId=p_SectorId;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_BusinessSector_GetById$$
CREATE PROCEDURE CMS_SP_BusinessSector_GetById(IN p_SectorId INT,
    OUT p_TotalRecords INT)
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    SET p_TotalRecords = 0;
    
    SELECT COUNT(*) INTO p_TotalRecords FROM BusinessSectors WHERE SectorId=p_SectorId AND NOT IsDeleted;
SELECT * FROM BusinessSectors WHERE SectorId=p_SectorId AND NOT IsDeleted;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_BusinessSector_GetList$$
CREATE PROCEDURE CMS_SP_BusinessSector_GetList(IN p_Keyword VARCHAR(100),
    IN p_Status VARCHAR(20),
    IN p_PageIndex INT,
    IN p_PageSize INT,
    OUT p_TotalRecords INT)
main: BEGIN
    DECLARE pageSize INT; DECLARE skipRows BIGINT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    SET p_TotalRecords = 0;
    
    IF p_PageIndex IS NULL OR p_PageSize IS NULL OR p_PageIndex<1 OR p_PageSize<1 OR p_PageSize>100000 OR p_PageIndex>100000 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Invalid local pagination'; END IF;
    SET pageSize=p_PageSize; SET skipRows=(CAST(p_PageIndex AS SIGNED)-1)*pageSize;
SELECT COUNT(*) INTO p_TotalRecords FROM BusinessSectors WHERE NOT IsDeleted AND ((p_Status IS NULL OR p_Status='' OR p_Status='ALL') OR Status=p_Status) AND (p_Keyword IS NULL OR p_Keyword='' OR Title LIKE CONCAT('%',p_Keyword,'%'));
SELECT * FROM BusinessSectors WHERE NOT IsDeleted AND ((p_Status IS NULL OR p_Status='' OR p_Status='ALL') OR Status=p_Status) AND (p_Keyword IS NULL OR p_Keyword='' OR Title LIKE CONCAT('%',p_Keyword,'%')) ORDER BY Position,SectorId LIMIT pageSize OFFSET skipRows;
    
END$$

DROP PROCEDURE IF EXISTS SP_BusinessSector_GetAll$$
CREATE PROCEDURE SP_BusinessSector_GetAll()
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    
    
    SELECT * FROM BusinessSectors WHERE NOT IsDeleted AND Status='ACTIVE' ORDER BY Position,SectorId;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_SiteCapability_Insert$$
CREATE PROCEDURE CMS_SP_SiteCapability_Insert(IN p_Position INT,
    IN p_Icon VARCHAR(255),
    IN p_Title VARCHAR(200),
    IN p_Description TEXT,
    IN p_LinkCta VARCHAR(500),
    IN p_CreatedBy VARCHAR(50),
    OUT p_NewCapabilityId INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_NewCapabilityId = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF COALESCE(TRIM(p_Title),'')='' OR (p_Position IS NOT NULL AND (p_Position<1 OR p_Position>10)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;
INSERT INTO SiteCapabilities(Position,Icon,Title,Description,LinkCta,CreatedBy) VALUES(p_Position,p_Icon,p_Title,p_Description,p_LinkCta,p_CreatedBy); SET p_NewCapabilityId=LAST_INSERT_ID();
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_SiteCapability_Update$$
CREATE PROCEDURE CMS_SP_SiteCapability_Update(IN p_CapabilityId INT,
    IN p_Position INT,
    IN p_Icon VARCHAR(255),
    IN p_Title VARCHAR(200),
    IN p_Description TEXT,
    IN p_LinkCta VARCHAR(500),
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM SiteCapabilities WHERE CapabilityId=p_CapabilityId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không tồn tại'; LEAVE main; END IF;IF COALESCE(TRIM(p_Title),'')='' OR (p_Position IS NOT NULL AND (p_Position<1 OR p_Position>10)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;
UPDATE SiteCapabilities SET Position=p_Position,Icon=p_Icon,Title=p_Title,Description=p_Description,LinkCta=p_LinkCta,UpdatedDate=NOW(6),UpdatedBy=p_UpdatedBy WHERE CapabilityId=p_CapabilityId;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_SiteCapability_Delete$$
CREATE PROCEDURE CMS_SP_SiteCapability_Delete(IN p_CapabilityId INT,
    IN p_DeletedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM SiteCapabilities WHERE CapabilityId=p_CapabilityId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không tồn tại'; LEAVE main; END IF;
UPDATE SiteCapabilities SET IsDeleted=TRUE,UpdatedDate=NOW(6),UpdatedBy=p_DeletedBy WHERE CapabilityId=p_CapabilityId;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_SiteCapability_GetById$$
CREATE PROCEDURE CMS_SP_SiteCapability_GetById(IN p_CapabilityId INT,
    OUT p_TotalRecords INT)
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    SET p_TotalRecords = 0;
    
    SELECT COUNT(*) INTO p_TotalRecords FROM SiteCapabilities WHERE CapabilityId=p_CapabilityId AND NOT IsDeleted;
SELECT * FROM SiteCapabilities WHERE CapabilityId=p_CapabilityId AND NOT IsDeleted;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_SiteCapability_GetList$$
CREATE PROCEDURE CMS_SP_SiteCapability_GetList(IN p_Keyword VARCHAR(100),
    IN p_Status VARCHAR(20),
    IN p_PageIndex INT,
    IN p_PageSize INT,
    OUT p_TotalRecords INT)
main: BEGIN
    DECLARE pageSize INT; DECLARE skipRows BIGINT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    SET p_TotalRecords = 0;
    
    IF p_PageIndex IS NULL OR p_PageSize IS NULL OR p_PageIndex<1 OR p_PageSize<1 OR p_PageSize>100000 OR p_PageIndex>100000 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Invalid local pagination'; END IF;
    SET pageSize=p_PageSize; SET skipRows=(CAST(p_PageIndex AS SIGNED)-1)*pageSize;
SELECT COUNT(*) INTO p_TotalRecords FROM SiteCapabilities WHERE NOT IsDeleted AND ((p_Status IS NULL OR p_Status='' OR p_Status='ALL') OR Status=p_Status) AND (p_Keyword IS NULL OR p_Keyword='' OR Title LIKE CONCAT('%',p_Keyword,'%'));
SELECT * FROM SiteCapabilities WHERE NOT IsDeleted AND ((p_Status IS NULL OR p_Status='' OR p_Status='ALL') OR Status=p_Status) AND (p_Keyword IS NULL OR p_Keyword='' OR Title LIKE CONCAT('%',p_Keyword,'%')) ORDER BY Position,CapabilityId LIMIT pageSize OFFSET skipRows;
    
END$$

DROP PROCEDURE IF EXISTS SP_SiteCapability_GetAll$$
CREATE PROCEDURE SP_SiteCapability_GetAll()
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    
    
    SELECT * FROM SiteCapabilities WHERE NOT IsDeleted AND Status='ACTIVE' ORDER BY Position,CapabilityId;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_SiteService_Insert$$
CREATE PROCEDURE CMS_SP_SiteService_Insert(IN p_Position INT,
    IN p_Icon VARCHAR(255),
    IN p_Title VARCHAR(200),
    IN p_Description TEXT,
    IN p_Content TEXT,
    IN p_DetailContent MEDIUMTEXT,
    IN p_LinkCta VARCHAR(500),
    IN p_Hotline VARCHAR(30),
    IN p_Zalo VARCHAR(30),
    IN p_HasRegister TINYINT(1),
    IN p_ActionType VARCHAR(50),
    IN p_CreatedBy VARCHAR(50),
    OUT p_NewServiceId INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_NewServiceId = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF COALESCE(TRIM(p_Title),'')='' OR (p_Position IS NOT NULL AND (p_Position<1 OR p_Position>10)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;IF p_ActionType IS NULL OR p_ActionType NOT IN ('CONSULT_FORM','LINK_URL','HOTLINE','ZALO') OR p_HasRegister IS NULL OR p_HasRegister NOT IN (0,1) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;
INSERT INTO SiteServices(Position,Icon,Title,Description,Content,DetailContent,LinkCta,Hotline,Zalo,HasRegister,ActionType,CreatedBy) VALUES(p_Position,p_Icon,p_Title,p_Description,p_Content,p_DetailContent,p_LinkCta,p_Hotline,p_Zalo,p_HasRegister,p_ActionType,p_CreatedBy); SET p_NewServiceId=LAST_INSERT_ID();
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_SiteService_Update$$
CREATE PROCEDURE CMS_SP_SiteService_Update(IN p_ServiceId INT,
    IN p_Position INT,
    IN p_Icon VARCHAR(255),
    IN p_Title VARCHAR(200),
    IN p_Description TEXT,
    IN p_Content TEXT,
    IN p_DetailContent MEDIUMTEXT,
    IN p_LinkCta VARCHAR(500),
    IN p_Hotline VARCHAR(30),
    IN p_Zalo VARCHAR(30),
    IN p_HasRegister TINYINT(1),
    IN p_ActionType VARCHAR(50),
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM SiteServices WHERE ServiceId=p_ServiceId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không tồn tại'; LEAVE main; END IF;IF COALESCE(TRIM(p_Title),'')='' OR (p_Position IS NOT NULL AND (p_Position<1 OR p_Position>10)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;IF p_ActionType IS NULL OR p_ActionType NOT IN ('CONSULT_FORM','LINK_URL','HOTLINE','ZALO') OR p_HasRegister IS NULL OR p_HasRegister NOT IN (0,1) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;
UPDATE SiteServices SET Position=p_Position,Icon=p_Icon,Title=p_Title,Description=p_Description,Content=p_Content,DetailContent=p_DetailContent,LinkCta=p_LinkCta,Hotline=p_Hotline,Zalo=p_Zalo,HasRegister=p_HasRegister,ActionType=p_ActionType,UpdatedDate=NOW(6),UpdatedBy=p_UpdatedBy WHERE ServiceId=p_ServiceId;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_SiteService_Delete$$
CREATE PROCEDURE CMS_SP_SiteService_Delete(IN p_ServiceId INT,
    IN p_DeletedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM SiteServices WHERE ServiceId=p_ServiceId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không tồn tại'; LEAVE main; END IF;
UPDATE SiteServices SET IsDeleted=TRUE,UpdatedDate=NOW(6),UpdatedBy=p_DeletedBy WHERE ServiceId=p_ServiceId;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_SiteService_GetById$$
CREATE PROCEDURE CMS_SP_SiteService_GetById(IN p_ServiceId INT,
    OUT p_TotalRecords INT)
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    SET p_TotalRecords = 0;
    
    SELECT COUNT(*) INTO p_TotalRecords FROM SiteServices WHERE ServiceId=p_ServiceId AND NOT IsDeleted;
SELECT * FROM SiteServices WHERE ServiceId=p_ServiceId AND NOT IsDeleted;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_SiteService_GetList$$
CREATE PROCEDURE CMS_SP_SiteService_GetList(IN p_Keyword VARCHAR(100),
    IN p_ActionType VARCHAR(50),
    IN p_Status VARCHAR(20),
    IN p_PageIndex INT,
    IN p_PageSize INT,
    OUT p_TotalRecords INT)
main: BEGIN
    DECLARE pageSize INT; DECLARE skipRows BIGINT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    SET p_TotalRecords = 0;
    
    IF p_PageIndex IS NULL OR p_PageSize IS NULL OR p_PageIndex<1 OR p_PageSize<1 OR p_PageSize>100000 OR p_PageIndex>100000 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Invalid local pagination'; END IF;
    SET pageSize=p_PageSize; SET skipRows=(CAST(p_PageIndex AS SIGNED)-1)*pageSize;
SELECT COUNT(*) INTO p_TotalRecords FROM SiteServices WHERE NOT IsDeleted AND ((p_Status IS NULL OR p_Status='' OR p_Status='ALL') OR Status=p_Status) AND (p_Keyword IS NULL OR p_Keyword='' OR Title LIKE CONCAT('%',p_Keyword,'%')) AND ((p_ActionType IS NULL OR p_ActionType='' OR p_ActionType='ALL') OR ActionType=p_ActionType);
SELECT * FROM SiteServices WHERE NOT IsDeleted AND ((p_Status IS NULL OR p_Status='' OR p_Status='ALL') OR Status=p_Status) AND (p_Keyword IS NULL OR p_Keyword='' OR Title LIKE CONCAT('%',p_Keyword,'%')) AND ((p_ActionType IS NULL OR p_ActionType='' OR p_ActionType='ALL') OR ActionType=p_ActionType) ORDER BY Position,ServiceId LIMIT pageSize OFFSET skipRows;
    
END$$

DROP PROCEDURE IF EXISTS SP_SiteService_GetAll$$
CREATE PROCEDURE SP_SiteService_GetAll()
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    
    
    SELECT * FROM SiteServices WHERE NOT IsDeleted AND Status='ACTIVE' ORDER BY Position,ServiceId;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_About_Get$$
CREATE PROCEDURE CMS_SP_About_Get()
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    
    
    SELECT * FROM AboutContent WHERE ContentID=1;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_About_Update$$
CREATE PROCEDURE CMS_SP_About_Update(IN p_ContentHTML MEDIUMTEXT,
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF p_ContentHTML IS NULL THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;
INSERT INTO AboutContent(ContentID,ContentHTML,UpdatedAt,UpdatedBy) VALUES(1,p_ContentHTML,NOW(6),p_UpdatedBy) ON DUPLICATE KEY UPDATE ContentHTML=VALUES(ContentHTML),UpdatedAt=VALUES(UpdatedAt),UpdatedBy=VALUES(UpdatedBy);
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Contact_GetAll$$
CREATE PROCEDURE CMS_SP_Contact_GetAll()
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    
    
    SELECT * FROM Contacts ORDER BY ContactID;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Contact_Update$$
CREATE PROCEDURE CMS_SP_Contact_Update(IN p_ContactType VARCHAR(20),
    IN p_Representative VARCHAR(100),
    IN p_Phone VARCHAR(100),
    IN p_Fax VARCHAR(20),
    IN p_Email VARCHAR(100),
    IN p_Address VARCHAR(255),
    IN p_LinkGMap VARCHAR(2000),
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF COALESCE(TRIM(p_ContactType),'')='' THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;
INSERT INTO Contacts(ContactType,Representative,Phone,Fax,Email,Address,LinkGMap,UpdatedAt,UpdatedBy) VALUES(p_ContactType,p_Representative,p_Phone,p_Fax,p_Email,p_Address,p_LinkGMap,NOW(6),p_UpdatedBy) ON DUPLICATE KEY UPDATE Representative=VALUES(Representative),Phone=VALUES(Phone),Fax=VALUES(Fax),Email=VALUES(Email),Address=VALUES(Address),LinkGMap=VALUES(LinkGMap),UpdatedAt=VALUES(UpdatedAt),UpdatedBy=VALUES(UpdatedBy);
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_NewsArticle_Insert$$
CREATE PROCEDURE CMS_SP_NewsArticle_Insert(IN p_Title VARCHAR(300),
    IN p_SubTag VARCHAR(100),
    IN p_Description VARCHAR(500),
    IN p_CategoryID INT,
    IN p_ThumbnailUrl VARCHAR(500),
    IN p_ContentHTML MEDIUMTEXT,
    IN p_PublishedAt DATETIME,
    IN p_Status VARCHAR(10),
    IN p_CreatedBy VARCHAR(50),
    IN p_Slug VARCHAR(300),
    IN p_SeoTitle VARCHAR(160),
    IN p_SeoDescription VARCHAR(300),
    IN p_SeoKeyword VARCHAR(500),
    IN p_SeoImage VARCHAR(500),
    OUT p_NewArticleID INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_NewArticleID = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF COALESCE(TRIM(p_Title),'')='' OR p_Status IS NULL OR p_Status NOT IN ('ACTIVE','HIDDEN') THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;IF p_CategoryID IS NOT NULL AND NOT EXISTS(SELECT 1 FROM NewsCategories WHERE CategoryID=p_CategoryID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Danh mục không tồn tại'; LEAVE main; END IF;
INSERT INTO NewsArticles(Title,SubTag,Description,CategoryID,ThumbnailUrl,ContentHTML,PublishedAt,Status,Slug,SeoTitle,SeoDescription,SeoKeyword,SeoImage,CreatedBy) VALUES(p_Title,p_SubTag,p_Description,p_CategoryID,p_ThumbnailUrl,p_ContentHTML,p_PublishedAt,p_Status,NULLIF(p_Slug,''),p_SeoTitle,p_SeoDescription,p_SeoKeyword,p_SeoImage,p_CreatedBy); SET p_NewArticleID=LAST_INSERT_ID();
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_NewsArticle_Update$$
CREATE PROCEDURE CMS_SP_NewsArticle_Update(IN p_ArticleID INT,
    IN p_Title VARCHAR(300),
    IN p_SubTag VARCHAR(100),
    IN p_Description VARCHAR(500),
    IN p_CategoryID INT,
    IN p_ThumbnailUrl VARCHAR(500),
    IN p_ContentHTML MEDIUMTEXT,
    IN p_PublishedAt DATETIME,
    IN p_Status VARCHAR(10),
    IN p_Slug VARCHAR(300),
    IN p_SeoTitle VARCHAR(160),
    IN p_SeoDescription VARCHAR(300),
    IN p_SeoKeyword VARCHAR(500),
    IN p_SeoImage VARCHAR(500),
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF COALESCE(TRIM(p_Title),'')='' OR p_Status IS NULL OR p_Status NOT IN ('ACTIVE','HIDDEN') THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;IF p_CategoryID IS NOT NULL AND NOT EXISTS(SELECT 1 FROM NewsCategories WHERE CategoryID=p_CategoryID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Danh mục không tồn tại'; LEAVE main; END IF;IF NOT EXISTS(SELECT 1 FROM NewsArticles WHERE ArticleID=p_ArticleID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Bài viết không tồn tại'; LEAVE main; END IF;
UPDATE NewsArticles SET Title=p_Title,SubTag=p_SubTag,Description=p_Description,CategoryID=p_CategoryID,ThumbnailUrl=p_ThumbnailUrl,ContentHTML=p_ContentHTML,PublishedAt=p_PublishedAt,Status=p_Status,Slug=NULLIF(p_Slug,''),SeoTitle=p_SeoTitle,SeoDescription=p_SeoDescription,SeoKeyword=p_SeoKeyword,SeoImage=p_SeoImage,UpdatedAt=NOW(6),UpdatedBy=p_UpdatedBy WHERE ArticleID=p_ArticleID;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_NewsArticle_Delete$$
CREATE PROCEDURE CMS_SP_NewsArticle_Delete(IN p_ArticleID INT,
    IN p_DeletedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM NewsArticles WHERE ArticleID=p_ArticleID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Bài viết không tồn tại'; LEAVE main; END IF;
UPDATE NewsArticles SET IsDeleted=TRUE,UpdatedAt=NOW(6),UpdatedBy=p_DeletedBy WHERE ArticleID=p_ArticleID;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_NewsArticle_ToggleStatus$$
CREATE PROCEDURE CMS_SP_NewsArticle_ToggleStatus(IN p_ArticleID INT,
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM NewsArticles WHERE ArticleID=p_ArticleID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Bài viết không tồn tại'; LEAVE main; END IF;
UPDATE NewsArticles SET Status=IF(Status='ACTIVE','HIDDEN','ACTIVE'),UpdatedAt=NOW(6),UpdatedBy=p_UpdatedBy WHERE ArticleID=p_ArticleID;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_NewsArticle_GetById$$
CREATE PROCEDURE CMS_SP_NewsArticle_GetById(IN p_ArticleID INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM NewsArticles WHERE ArticleID=p_ArticleID AND NOT IsDeleted) THEN SET p_ResponseCode=-1; SET p_ResponseMessage='Bài viết không tồn tại'; LEAVE main; END IF;
SELECT * FROM LocalNewsArticleRows WHERE ArticleID=p_ArticleID AND NOT IsDeleted;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_NewsArticle_GetList$$
CREATE PROCEDURE CMS_SP_NewsArticle_GetList(IN p_Keyword VARCHAR(200),
    IN p_CategoryID INT,
    IN p_Status VARCHAR(10),
    IN p_FromDate DATETIME,
    IN p_ToDate DATETIME,
    IN p_PageIndex INT,
    IN p_PageSize INT,
    OUT p_TotalRecords INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE pageSize INT; DECLARE skipRows BIGINT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_TotalRecords = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF p_PageIndex IS NULL OR p_PageSize IS NULL OR p_PageIndex<1 OR p_PageSize<1 OR p_PageSize>100000 OR p_PageIndex>100000 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Invalid local pagination'; END IF;
    SET pageSize=p_PageSize; SET skipRows=(CAST(p_PageIndex AS SIGNED)-1)*pageSize;
SELECT COUNT(*) INTO p_TotalRecords FROM NewsArticles WHERE NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR Title LIKE CONCAT('%',p_Keyword,'%')) AND (p_CategoryID IS NULL OR p_CategoryID=0 OR CategoryID=p_CategoryID) AND ((p_Status IS NULL OR p_Status='' OR p_Status='ALL') OR Status=p_Status) AND (p_FromDate IS NULL OR CreatedAt>=p_FromDate) AND (p_ToDate IS NULL OR CreatedAt<=p_ToDate);
SELECT * FROM LocalNewsArticleRows WHERE NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR Title LIKE CONCAT('%',p_Keyword,'%')) AND (p_CategoryID IS NULL OR p_CategoryID=0 OR CategoryID=p_CategoryID) AND ((p_Status IS NULL OR p_Status='' OR p_Status='ALL') OR Status=p_Status) AND (p_FromDate IS NULL OR CreatedAt>=p_FromDate) AND (p_ToDate IS NULL OR CreatedAt<=p_ToDate) ORDER BY CreatedAt DESC,ArticleID DESC LIMIT pageSize OFFSET skipRows;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_NewsCategory_Insert$$
CREATE PROCEDURE CMS_SP_NewsCategory_Insert(IN p_CategoryName VARCHAR(200),
    IN p_Slug VARCHAR(200),
    IN p_SubTags VARCHAR(500),
    IN p_Status VARCHAR(10),
    IN p_CreatedBy VARCHAR(50),
    OUT p_NewCategoryID INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_NewCategoryID = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF COALESCE(TRIM(p_CategoryName),'')='' OR p_Status IS NULL OR p_Status NOT IN ('ACTIVE','HIDDEN') THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;
INSERT INTO NewsCategories(CategoryName,Slug,SubTags,Status,CreatedBy) VALUES(p_CategoryName,NULLIF(p_Slug,''),p_SubTags,p_Status,p_CreatedBy); SET p_NewCategoryID=LAST_INSERT_ID();
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_NewsCategory_Update$$
CREATE PROCEDURE CMS_SP_NewsCategory_Update(IN p_CategoryID INT,
    IN p_CategoryName VARCHAR(200),
    IN p_Slug VARCHAR(200),
    IN p_SubTags VARCHAR(500),
    IN p_Status VARCHAR(10),
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF COALESCE(TRIM(p_CategoryName),'')='' OR p_Status IS NULL OR p_Status NOT IN ('ACTIVE','HIDDEN') THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;IF NOT EXISTS(SELECT 1 FROM NewsCategories WHERE CategoryID=p_CategoryID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Danh mục không tồn tại'; LEAVE main; END IF;
UPDATE NewsCategories SET CategoryName=p_CategoryName,Slug=NULLIF(p_Slug,''),SubTags=p_SubTags,Status=p_Status,UpdatedAt=NOW(6),UpdatedBy=p_UpdatedBy WHERE CategoryID=p_CategoryID;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_NewsCategory_Delete$$
CREATE PROCEDURE CMS_SP_NewsCategory_Delete(IN p_CategoryID INT,
    IN p_DeletedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM NewsCategories WHERE CategoryID=p_CategoryID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Danh mục không tồn tại'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM NewsCategories WHERE CategoryID=p_CategoryID AND IsProtect) OR EXISTS(SELECT 1 FROM NewsArticles WHERE CategoryID=p_CategoryID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-2; SET p_ResponseMessage='Danh mục được bảo vệ hoặc còn bài viết'; LEAVE main; END IF;
UPDATE NewsCategories SET IsDeleted=TRUE,UpdatedAt=NOW(6),UpdatedBy=p_DeletedBy WHERE CategoryID=p_CategoryID;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_NewsCategory_ToggleStatus$$
CREATE PROCEDURE CMS_SP_NewsCategory_ToggleStatus(IN p_CategoryID INT,
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM NewsCategories WHERE CategoryID=p_CategoryID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Danh mục không tồn tại'; LEAVE main; END IF;
UPDATE NewsCategories SET Status=IF(Status='ACTIVE','HIDDEN','ACTIVE'),UpdatedAt=NOW(6),UpdatedBy=p_UpdatedBy WHERE CategoryID=p_CategoryID;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_NewsCategory_GetById$$
CREATE PROCEDURE CMS_SP_NewsCategory_GetById(IN p_CategoryID INT,
    OUT p_TotalRecords INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_TotalRecords = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    SELECT COUNT(*) INTO p_TotalRecords FROM NewsCategories WHERE CategoryID=p_CategoryID AND NOT IsDeleted;
IF p_TotalRecords=0 THEN SET p_ResponseCode=-1; SET p_ResponseMessage='Danh mục không tồn tại'; LEAVE main; END IF;
SELECT * FROM LocalNewsCategoryRows WHERE CategoryID=p_CategoryID AND NOT IsDeleted;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_NewsCategory_GetList$$
CREATE PROCEDURE CMS_SP_NewsCategory_GetList(IN p_Keyword VARCHAR(100),
    IN p_Status VARCHAR(10),
    IN p_PageIndex INT,
    IN p_PageSize INT,
    OUT p_TotalRecords INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE pageSize INT; DECLARE skipRows BIGINT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_TotalRecords = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF p_PageIndex IS NULL OR p_PageSize IS NULL OR p_PageIndex<1 OR p_PageSize<1 OR p_PageSize>100000 OR p_PageIndex>100000 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Invalid local pagination'; END IF;
    SET pageSize=p_PageSize; SET skipRows=(CAST(p_PageIndex AS SIGNED)-1)*pageSize;
SELECT COUNT(*) INTO p_TotalRecords FROM NewsCategories WHERE NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR CategoryName LIKE CONCAT('%',p_Keyword,'%')) AND ((p_Status IS NULL OR p_Status='' OR p_Status='ALL') OR Status=p_Status);
SELECT * FROM LocalNewsCategoryRows WHERE NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR CategoryName LIKE CONCAT('%',p_Keyword,'%')) AND ((p_Status IS NULL OR p_Status='' OR p_Status='ALL') OR Status=p_Status) ORDER BY CategoryID LIMIT pageSize OFFSET skipRows;
    
END$$

DROP PROCEDURE IF EXISTS SP_NewsCategory_GetList$$
CREATE PROCEDURE SP_NewsCategory_GetList()
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    
    
    SELECT CategoryID,CategoryName,SubTags,(SELECT COUNT(*) FROM LocalPublicNews articles WHERE articles.CategoryID=categories.CategoryID) AS ArticleCount FROM NewsCategories categories WHERE NOT IsDeleted AND Status='ACTIVE' ORDER BY CategoryID;
    
END$$

DROP PROCEDURE IF EXISTS SP_News_GetLatest$$
CREATE PROCEDURE SP_News_GetLatest(IN p_Limit INT)
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    
    
    IF p_Limit IS NULL OR p_Limit<0 OR p_Limit>10000 THEN SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Invalid local limit'; END IF;
SELECT * FROM LocalPublicNews WHERE 1=1 ORDER BY PublishedAt DESC,ArticleID DESC LIMIT p_Limit;
    
END$$

DROP PROCEDURE IF EXISTS SP_News_GetMostViewed$$
CREATE PROCEDURE SP_News_GetMostViewed(IN p_Limit INT,
    IN p_CategoryID INT)
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    
    
    IF p_Limit IS NULL OR p_Limit<0 OR p_Limit>10000 THEN SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Invalid local limit'; END IF;
SELECT * FROM LocalPublicNews WHERE 1=1 AND (p_CategoryID IS NULL OR p_CategoryID=0 OR CategoryID=p_CategoryID) ORDER BY ViewCount DESC,PublishedAt DESC,ArticleID DESC LIMIT p_Limit;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_SiteService_BatchReorder$$
CREATE PROCEDURE CMS_SP_SiteService_BatchReorder(IN p_ServicesJson JSON,
    IN p_UpdatedBy VARCHAR(50),
    OUT p_UpdatedCount INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;
DECLARE itemIndex INT DEFAULT 0; DECLARE item JSON; DECLARE serviceValue INT; DECLARE positionValue INT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_UpdatedCount = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    
        IF p_ServicesJson IS NULL OR JSON_TYPE(p_ServicesJson)<>'ARRAY' OR JSON_LENGTH(p_ServicesJson)>1000 THEN
            ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Danh sách không hợp lệ'; LEAVE main;
        END IF;
        IF (SELECT COUNT(DISTINCT ServiceId) FROM JSON_TABLE(p_ServicesJson,'$[*]' COLUMNS(ServiceId INT PATH '$.ServiceId')) items)<>JSON_LENGTH(p_ServicesJson) THEN
            ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Mã dịch vụ bị lặp'; LEAVE main;
        END IF;
        WHILE itemIndex<JSON_LENGTH(p_ServicesJson) DO
            SET item=JSON_EXTRACT(p_ServicesJson,CONCAT('$[',itemIndex,']'));
            SET serviceValue=cms_admin_local.LocalInt(item,'$.ServiceId');
            SET positionValue=cms_admin_local.LocalInt(item,'$.Position');
            IF positionValue IS NULL OR positionValue<1 OR positionValue>10 OR NOT EXISTS(SELECT 1 FROM SiteServices WHERE ServiceId=serviceValue AND NOT IsDeleted) THEN
                ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dịch vụ hoặc vị trí không hợp lệ'; LEAVE main;
            END IF;
            UPDATE SiteServices SET Position=positionValue,UpdatedDate=NOW(6),UpdatedBy=p_UpdatedBy WHERE ServiceId=serviceValue;
            SET itemIndex=itemIndex+1;
        END WHILE;
        SET p_UpdatedCount=JSON_LENGTH(p_ServicesJson);
        
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Banner_Insert$$
CREATE PROCEDURE CMS_SP_Banner_Insert(IN p_CategoryCode VARCHAR(50),
    IN p_BannerName VARCHAR(200),
    IN p_Title VARCHAR(255),
    IN p_Slogan VARCHAR(255),
    IN p_Description TEXT,
    IN p_ButtonText VARCHAR(100),
    IN p_ButtonUrl VARCHAR(1000),
    IN p_BannerShape VARCHAR(500),
    IN p_PatternImageUrl VARCHAR(500),
    IN p_BannerType VARCHAR(20),
    IN p_Position INT,
    IN p_ImageUrl VARCHAR(500),
    IN p_VideoUrl VARCHAR(500),
    IN p_CreatedBy VARCHAR(50),
    IN p_RedirectUrl VARCHAR(2000),
    OUT p_NewBannerID INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_NewBannerID = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF COALESCE(TRIM(p_BannerName),'')='' OR p_BannerType IS NULL OR p_BannerType NOT IN ('IMAGE','VIDEO') OR p_Position IS NULL OR p_Position<1 OR (p_BannerType='IMAGE' AND COALESCE(p_ImageUrl,'')='') OR (p_BannerType='VIDEO' AND COALESCE(p_VideoUrl,'')='') THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;IF NOT EXISTS(SELECT 1 FROM BannerCategories WHERE CategoryCode=p_CategoryCode AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Danh mục không tồn tại'; LEAVE main; END IF;
INSERT INTO Banners(CategoryID,BannerName,Title,Slogan,Description,ButtonText,ButtonUrl,BannerShape,PatternImageUrl,BannerType,Position,ImageUrl,VideoUrl,RedirectUrl,CreatedBy) SELECT CategoryID,p_BannerName,p_Title,p_Slogan,p_Description,p_ButtonText,p_ButtonUrl,p_BannerShape,p_PatternImageUrl,p_BannerType,p_Position,p_ImageUrl,p_VideoUrl,p_RedirectUrl,p_CreatedBy FROM BannerCategories WHERE CategoryCode=p_CategoryCode AND NOT IsDeleted; SET p_NewBannerID=LAST_INSERT_ID();
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Banner_Update$$
CREATE PROCEDURE CMS_SP_Banner_Update(IN p_BannerID INT,
    IN p_BannerName VARCHAR(200),
    IN p_Title VARCHAR(255),
    IN p_Slogan VARCHAR(255),
    IN p_Description TEXT,
    IN p_ButtonText VARCHAR(100),
    IN p_ButtonUrl VARCHAR(1000),
    IN p_BannerShape VARCHAR(500),
    IN p_PatternImageUrl VARCHAR(500),
    IN p_BannerType VARCHAR(20),
    IN p_Position INT,
    IN p_ImageUrl VARCHAR(500),
    IN p_VideoUrl VARCHAR(500),
    IN p_RedirectUrl VARCHAR(2000),
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF COALESCE(TRIM(p_BannerName),'')='' OR p_BannerType IS NULL OR p_BannerType NOT IN ('IMAGE','VIDEO') OR p_Position IS NULL OR p_Position<1 OR (p_BannerType='IMAGE' AND COALESCE(p_ImageUrl,'')='') OR (p_BannerType='VIDEO' AND COALESCE(p_VideoUrl,'')='') THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;IF NOT EXISTS(SELECT 1 FROM Banners WHERE BannerID=p_BannerID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Banner không tồn tại'; LEAVE main; END IF;
UPDATE Banners SET BannerName=p_BannerName,Title=p_Title,Slogan=p_Slogan,Description=p_Description,ButtonText=p_ButtonText,ButtonUrl=p_ButtonUrl,BannerShape=p_BannerShape,PatternImageUrl=p_PatternImageUrl,BannerType=p_BannerType,Position=p_Position,ImageUrl=p_ImageUrl,VideoUrl=p_VideoUrl,RedirectUrl=p_RedirectUrl,UpdatedAt=NOW(6),UpdatedBy=p_UpdatedBy WHERE BannerID=p_BannerID;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Banner_Delete$$
CREATE PROCEDURE CMS_SP_Banner_Delete(IN p_BannerID INT,
    IN p_DeletedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM Banners WHERE BannerID=p_BannerID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Banner không tồn tại'; LEAVE main; END IF;
UPDATE Banners SET IsDeleted=TRUE,UpdatedAt=NOW(6),UpdatedBy=p_DeletedBy WHERE BannerID=p_BannerID;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Banner_ToggleStatus$$
CREATE PROCEDURE CMS_SP_Banner_ToggleStatus(IN p_BannerID INT,
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM Banners WHERE BannerID=p_BannerID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Banner không tồn tại'; LEAVE main; END IF;
UPDATE Banners SET Status=IF(Status='ACTIVE','HIDDEN','ACTIVE'),UpdatedAt=NOW(6),UpdatedBy=p_UpdatedBy WHERE BannerID=p_BannerID;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Banner_GetByID$$
CREATE PROCEDURE CMS_SP_Banner_GetByID(IN p_BannerID INT,
    OUT p_TotalRecords INT)
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    SET p_TotalRecords = 0;
    
    SELECT COUNT(*) INTO p_TotalRecords FROM Banners WHERE BannerID=p_BannerID AND NOT IsDeleted; SELECT * FROM LocalBannerRows WHERE BannerID=p_BannerID AND NOT IsDeleted;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Banner_GetList$$
CREATE PROCEDURE CMS_SP_Banner_GetList(IN p_Keyword VARCHAR(100),
    IN p_CategoryCode VARCHAR(50),
    IN p_BannerType VARCHAR(20),
    IN p_Status VARCHAR(10),
    IN p_PageIndex INT,
    IN p_PageSize INT,
    OUT p_TotalRecords INT)
main: BEGIN
    DECLARE pageSize INT; DECLARE skipRows BIGINT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    SET p_TotalRecords = 0;
    
    IF p_PageIndex IS NULL OR p_PageSize IS NULL OR p_PageIndex<1 OR p_PageSize<1 OR p_PageSize>100000 OR p_PageIndex>100000 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Invalid local pagination'; END IF;
    SET pageSize=p_PageSize; SET skipRows=(CAST(p_PageIndex AS SIGNED)-1)*pageSize;
SELECT COUNT(*) INTO p_TotalRecords FROM LocalBannerRows WHERE NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR BannerName LIKE CONCAT('%',p_Keyword,'%')) AND (p_CategoryCode IS NULL OR p_CategoryCode='' OR p_CategoryCode='ALL' OR CategoryCode=p_CategoryCode) AND (p_BannerType IS NULL OR p_BannerType='' OR p_BannerType='ALL' OR BannerType=p_BannerType) AND (p_Status IS NULL OR p_Status='' OR p_Status='ALL' OR Status=p_Status); SELECT * FROM LocalBannerRows WHERE NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR BannerName LIKE CONCAT('%',p_Keyword,'%')) AND (p_CategoryCode IS NULL OR p_CategoryCode='' OR p_CategoryCode='ALL' OR CategoryCode=p_CategoryCode) AND (p_BannerType IS NULL OR p_BannerType='' OR p_BannerType='ALL' OR BannerType=p_BannerType) AND (p_Status IS NULL OR p_Status='' OR p_Status='ALL' OR Status=p_Status) ORDER BY CategoryID,Position,BannerID LIMIT pageSize OFFSET skipRows;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_BannerCategory_GetList$$
CREATE PROCEDURE CMS_SP_BannerCategory_GetList(IN p_Keyword VARCHAR(100),
    IN p_Status VARCHAR(10),
    IN p_PageIndex INT,
    IN p_PageSize INT,
    OUT p_TotalRecords INT)
main: BEGIN
    DECLARE pageSize INT; DECLARE skipRows BIGINT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    SET p_TotalRecords = 0;
    
    IF p_PageIndex IS NULL OR p_PageSize IS NULL OR p_PageIndex<1 OR p_PageSize<1 OR p_PageSize>100000 OR p_PageIndex>100000 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Invalid local pagination'; END IF;
    SET pageSize=p_PageSize; SET skipRows=(CAST(p_PageIndex AS SIGNED)-1)*pageSize;
        SELECT COUNT(*) INTO p_TotalRecords FROM BannerCategories WHERE NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR CategoryName LIKE CONCAT('%',p_Keyword,'%') OR CategoryCode LIKE CONCAT('%',p_Keyword,'%')) AND (p_Status IS NULL OR p_Status='' OR p_Status='ALL' OR Status=p_Status);
        SELECT * FROM BannerCategories WHERE NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR CategoryName LIKE CONCAT('%',p_Keyword,'%') OR CategoryCode LIKE CONCAT('%',p_Keyword,'%')) AND (p_Status IS NULL OR p_Status='' OR p_Status='ALL' OR Status=p_Status) ORDER BY DisplayOrder,CategoryID LIMIT pageSize OFFSET skipRows;
        SELECT banners.* FROM Banners banners JOIN (SELECT CategoryID,DisplayOrder FROM BannerCategories WHERE NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR CategoryName LIKE CONCAT('%',p_Keyword,'%') OR CategoryCode LIKE CONCAT('%',p_Keyword,'%')) AND (p_Status IS NULL OR p_Status='' OR p_Status='ALL' OR Status=p_Status) ORDER BY DisplayOrder,CategoryID LIMIT pageSize OFFSET skipRows) categories
            ON categories.CategoryID=banners.CategoryID WHERE NOT banners.IsDeleted ORDER BY categories.DisplayOrder,banners.Position,banners.BannerID;
        
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_BannerCategory_ToggleStatus$$
CREATE PROCEDURE CMS_SP_BannerCategory_ToggleStatus(IN p_CategoryID INT,
    IN p_UpdatedBy VARCHAR(50),
    OUT p_NewStatus VARCHAR(10),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM BannerCategories WHERE CategoryID=p_CategoryID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Danh mục không tồn tại'; LEAVE main; END IF;
UPDATE BannerCategories SET Status=IF(Status='ACTIVE','HIDDEN','ACTIVE'),UpdatedAt=NOW(6),UpdatedBy=p_UpdatedBy WHERE CategoryID=p_CategoryID; SELECT Status INTO p_NewStatus FROM BannerCategories WHERE CategoryID=p_CategoryID;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_BannerCategory_Delete$$
CREATE PROCEDURE CMS_SP_BannerCategory_Delete(IN p_CategoryID INT,
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM BannerCategories WHERE CategoryID=p_CategoryID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Danh mục không tồn tại'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM Banners WHERE CategoryID=p_CategoryID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-2; SET p_ResponseMessage='Danh mục còn banner'; LEAVE main; END IF;
UPDATE BannerCategories SET IsDeleted=TRUE,UpdatedAt=NOW(6),UpdatedBy=p_UpdatedBy WHERE CategoryID=p_CategoryID;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS SP_Banner_GetActive$$
CREATE PROCEDURE SP_Banner_GetActive()
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    
    
    SELECT banners.* FROM LocalBannerRows banners JOIN BannerCategories categories ON categories.CategoryID=banners.CategoryID WHERE NOT banners.IsDeleted AND banners.Status='ACTIVE' AND NOT categories.IsDeleted AND categories.Status='ACTIVE' AND categories.CategoryCode='HOME' ORDER BY banners.Position,banners.BannerID;
    
END$$

DROP PROCEDURE IF EXISTS SP_Banner_GetActiveByPage$$
CREATE PROCEDURE SP_Banner_GetActiveByPage(IN p_PageCode VARCHAR(50))
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    
    
    SELECT banners.* FROM LocalBannerRows banners JOIN BannerCategories categories ON categories.CategoryID=banners.CategoryID WHERE NOT banners.IsDeleted AND banners.Status='ACTIVE' AND NOT categories.IsDeleted AND categories.Status='ACTIVE' AND categories.CategoryCode=p_PageCode ORDER BY banners.Position,banners.BannerID;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Banner_BatchSave$$
CREATE PROCEDURE CMS_SP_Banner_BatchSave(IN p_CategoryCode VARCHAR(50),
    IN p_CategoryStatus VARCHAR(10),
    IN p_BannersJson JSON,
    IN p_UpdatedBy VARCHAR(50),
    OUT p_SavedCount INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;
DECLARE itemIndex INT DEFAULT 0; DECLARE item JSON; DECLARE categoryValue INT; DECLARE bannerValue INT; DECLARE typeValue VARCHAR(20);
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_SavedCount = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM BannerCategories WHERE CategoryCode=p_CategoryCode AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Danh mục không tồn tại'; LEAVE main; END IF;IF p_BannersJson IS NULL OR JSON_TYPE(p_BannersJson)<>'ARRAY' OR JSON_LENGTH(p_BannersJson)>1000 OR (p_CategoryStatus IS NOT NULL AND p_CategoryStatus NOT IN ('ACTIVE','HIDDEN')) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;
        SELECT CategoryID INTO categoryValue FROM BannerCategories WHERE CategoryCode=p_CategoryCode AND NOT IsDeleted;
        IF (SELECT COUNT(*) FROM JSON_TABLE(p_BannersJson,'$[*]' COLUMNS(BannerID INT PATH '$.BannerID')) items WHERE BannerID>0)
            <> (SELECT COUNT(DISTINCT BannerID) FROM JSON_TABLE(p_BannersJson,'$[*]' COLUMNS(BannerID INT PATH '$.BannerID')) items WHERE BannerID>0) THEN
            ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Banner bị lặp'; LEAVE main;
        END IF;
        WHILE itemIndex<JSON_LENGTH(p_BannersJson) DO
            SET item=JSON_EXTRACT(p_BannersJson,CONCAT('$[',itemIndex,']'));
            SET bannerValue=COALESCE(cms_admin_local.LocalInt(item,'$.BannerID'),0);
            SET typeValue=cms_admin_local.LocalString(item,'$.BannerType');
            IF bannerValue<0 OR COALESCE(TRIM(cms_admin_local.LocalString(item,'$.BannerName')),'')='' OR typeValue IS NULL OR typeValue NOT IN ('IMAGE','VIDEO')
                OR (typeValue='IMAGE' AND COALESCE(cms_admin_local.LocalString(item,'$.ImageUrl'),'')='')
                OR (typeValue='VIDEO' AND COALESCE(cms_admin_local.LocalString(item,'$.VideoUrl'),'')='') THEN
                ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Nội dung banner không hợp lệ'; LEAVE main;
            END IF;
            IF bannerValue>0 AND NOT EXISTS(SELECT 1 FROM Banners WHERE BannerID=bannerValue AND CategoryID=categoryValue AND NOT IsDeleted) THEN
                ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Banner không thuộc danh mục'; LEAVE main;
            END IF;
            IF bannerValue=0 THEN
                INSERT INTO Banners(CategoryID,BannerName,Title,Slogan,Description,ButtonText,ButtonUrl,BannerShape,PatternImageUrl,BannerType,ImageUrl,VideoUrl,RedirectUrl,Position,CreatedBy) VALUES(categoryValue,cms_admin_local.LocalString(item,'$.BannerName'),cms_admin_local.LocalString(item,'$.Title'),cms_admin_local.LocalString(item,'$.Slogan'),cms_admin_local.LocalString(item,'$.Description'),cms_admin_local.LocalString(item,'$.ButtonText'),cms_admin_local.LocalString(item,'$.ButtonUrl'),cms_admin_local.LocalString(item,'$.BannerShape'),cms_admin_local.LocalString(item,'$.PatternImageUrl'),cms_admin_local.LocalString(item,'$.BannerType'),cms_admin_local.LocalString(item,'$.ImageUrl'),cms_admin_local.LocalString(item,'$.VideoUrl'),cms_admin_local.LocalString(item,'$.RedirectUrl'),itemIndex+1,p_UpdatedBy);
            ELSE
                UPDATE Banners SET BannerName=cms_admin_local.LocalString(item,'$.BannerName'),Title=cms_admin_local.LocalString(item,'$.Title'),Slogan=cms_admin_local.LocalString(item,'$.Slogan'),Description=cms_admin_local.LocalString(item,'$.Description'),ButtonText=cms_admin_local.LocalString(item,'$.ButtonText'),ButtonUrl=cms_admin_local.LocalString(item,'$.ButtonUrl'),BannerShape=cms_admin_local.LocalString(item,'$.BannerShape'),PatternImageUrl=cms_admin_local.LocalString(item,'$.PatternImageUrl'),BannerType=cms_admin_local.LocalString(item,'$.BannerType'),ImageUrl=cms_admin_local.LocalString(item,'$.ImageUrl'),VideoUrl=cms_admin_local.LocalString(item,'$.VideoUrl'),RedirectUrl=cms_admin_local.LocalString(item,'$.RedirectUrl'),Position=itemIndex+1,UpdatedAt=NOW(6),UpdatedBy=p_UpdatedBy WHERE BannerID=bannerValue;
            END IF;
            SET itemIndex=itemIndex+1;
        END WHILE;
        UPDATE BannerCategories SET Status=COALESCE(p_CategoryStatus,Status),UpdatedAt=NOW(6),UpdatedBy=p_UpdatedBy WHERE CategoryID=categoryValue;
        SET p_SavedCount=JSON_LENGTH(p_BannersJson);
        
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS SP_News_GetById$$
CREATE PROCEDURE SP_News_GetById(IN p_ArticleID INT,
    IN p_RelatedLimit INT)
main: BEGIN
    DECLARE mutexID INT;
DECLARE categoryValue INT; DECLARE prevValue INT; DECLARE nextValue INT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
    
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    
        IF p_RelatedLimit IS NULL OR p_RelatedLimit<0 OR p_RelatedLimit>10000 THEN
            SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Invalid related-news limit';
        END IF;
        SET categoryValue=(SELECT CategoryID FROM LocalPublicNews WHERE ArticleID=p_ArticleID);
        SET prevValue=(SELECT MAX(ArticleID) FROM LocalPublicNews WHERE CategoryID=categoryValue AND ArticleID<p_ArticleID);
        SET nextValue=(SELECT MIN(ArticleID) FROM LocalPublicNews WHERE CategoryID=categoryValue AND ArticleID>p_ArticleID);
        UPDATE NewsArticles article JOIN NewsCategories category ON category.CategoryID=article.CategoryID
            SET article.ViewCount=article.ViewCount+1 WHERE article.ArticleID=p_ArticleID AND NOT article.IsDeleted AND article.Status='ACTIVE'
            AND article.PublishedAt<=NOW() AND NOT category.IsDeleted AND category.Status='ACTIVE';
        SELECT article.*,prevValue AS PrevArticleID,(SELECT Title FROM LocalPublicNews WHERE ArticleID=prevValue) AS PrevTitle,
            (SELECT ThumbnailUrl FROM LocalPublicNews WHERE ArticleID=prevValue) AS PrevThumbnailUrl,
            nextValue AS NextArticleID,(SELECT Title FROM LocalPublicNews WHERE ArticleID=nextValue) AS NextTitle,
            (SELECT ThumbnailUrl FROM LocalPublicNews WHERE ArticleID=nextValue) AS NextThumbnailUrl,1 AS ResponseCode,'' AS ResponseMessage
            FROM LocalPublicNews article WHERE ArticleID=p_ArticleID;
        SELECT * FROM LocalPublicNews WHERE CategoryID=categoryValue AND ArticleID<>p_ArticleID ORDER BY PublishedAt DESC,ArticleID DESC LIMIT p_RelatedLimit;
        SELECT 'PREV' AS Direction,ArticleID,Title,ThumbnailUrl FROM LocalPublicNews WHERE ArticleID=prevValue
            UNION ALL SELECT 'NEXT' AS Direction,ArticleID,Title,ThumbnailUrl FROM LocalPublicNews WHERE ArticleID=nextValue;
        
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS SP_Public_SubmitContactForm$$
CREATE PROCEDURE SP_Public_SubmitContactForm(IN p_FullName VARCHAR(100),
    IN p_PhoneNumber VARCHAR(20),
    IN p_Email VARCHAR(100),
    IN p_FormType VARCHAR(50),
    IN p_InterestedProject VARCHAR(255),
    IN p_InterestedCourse VARCHAR(255),
    IN p_AppliedPosition VARCHAR(255),
    IN p_CvFileUrl VARCHAR(500),
    IN p_Message TEXT,
    IN p_IpAddress VARCHAR(45),
    OUT p_SubmissionId BIGINT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_SubmissionId = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF COALESCE(TRIM(p_FullName),'')='' OR COALESCE(TRIM(p_PhoneNumber),'')='' OR COALESCE(TRIM(p_Email),'')='' OR p_FormType IS NULL OR p_FormType NOT IN ('CONSULTING','TRAINING','RECRUITMENT') THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;
INSERT INTO ContactSubmissions(FullName,PhoneNumber,Email,FormType,InterestedProject,InterestedCourse,AppliedPosition,CvFileUrl,Message,IpAddress) VALUES(p_FullName,p_PhoneNumber,p_Email,p_FormType,p_InterestedProject,p_InterestedCourse,p_AppliedPosition,p_CvFileUrl,p_Message,p_IpAddress); SET p_SubmissionId=LAST_INSERT_ID();
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_ContactSubmission_Delete$$
CREATE PROCEDURE CMS_SP_ContactSubmission_Delete(IN p_SubmissionId BIGINT,
    IN p_DeletedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM ContactSubmissions WHERE SubmissionId=p_SubmissionId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Yêu cầu không tồn tại'; LEAVE main; END IF;
UPDATE ContactSubmissions SET IsDeleted=TRUE,UpdatedBy=p_DeletedBy WHERE SubmissionId=p_SubmissionId;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_ContactSubmission_UpdateStatus$$
CREATE PROCEDURE CMS_SP_ContactSubmission_UpdateStatus(IN p_SubmissionId BIGINT,
    IN p_Status VARCHAR(30),
    IN p_AdminNote VARCHAR(500),
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;

    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM ContactSubmissions WHERE SubmissionId=p_SubmissionId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Yêu cầu không tồn tại'; LEAVE main; END IF;IF p_Status IS NULL OR p_Status NOT IN ('PENDING','CONTACTED') THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;
UPDATE ContactSubmissions SET Status=p_Status,AdminNote=p_AdminNote,UpdatedBy=p_UpdatedBy,ContactedAt=IF(p_Status='CONTACTED',COALESCE(ContactedAt,NOW(6)),NULL),ContactedBy=IF(p_Status='CONTACTED',p_UpdatedBy,NULL) WHERE SubmissionId=p_SubmissionId;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_ContactSubmission_GetById$$
CREATE PROCEDURE CMS_SP_ContactSubmission_GetById(IN p_SubmissionId BIGINT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM ContactSubmissions WHERE SubmissionId=p_SubmissionId AND NOT IsDeleted) THEN SET p_ResponseCode=-1; SET p_ResponseMessage='Yêu cầu không tồn tại'; LEAVE main; END IF;
SELECT SubmissionId,CreatedDateText AS CreatedDate,FullName,PhoneNumber,Email,FormType,FormTypeDisplay,ContentDetail,Status,StatusDisplay,AdminNote,DATE_FORMAT(ContactedAt,'%Y-%m-%d %H:%i:%s') AS ContactedAt,ContactedBy,InterestedProject,InterestedCourse,AppliedPosition,CvFileUrl,Message,IpAddress FROM LocalSubmissionRows WHERE SubmissionId=p_SubmissionId AND NOT IsDeleted;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_ContactSubmission_GetList$$
CREATE PROCEDURE CMS_SP_ContactSubmission_GetList(IN p_Keyword VARCHAR(100),
    IN p_FormType VARCHAR(50),
    IN p_Status VARCHAR(30),
    IN p_FromDate DATETIME,
    IN p_ToDate DATETIME,
    IN p_PageIndex INT,
    IN p_PageSize INT,
    OUT p_TotalRecords INT,
    OUT p_TotalPages INT,
    OUT p_TotalPending INT,
    OUT p_TotalContacted INT)
main: BEGIN
    DECLARE pageSize INT; DECLARE skipRows BIGINT; DECLARE endDate DATETIME(6);
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    SET p_TotalRecords = 0; SET p_TotalPages = 0; SET p_TotalPending = 0; SET p_TotalContacted = 0;
    
    SET endDate=p_ToDate;
    IF TIME(p_ToDate)='23:59:59' THEN
        SET endDate=TIMESTAMPADD(MICROSECOND,999999,CAST(p_ToDate AS DATETIME(6)));
    END IF;
    IF p_PageIndex IS NULL OR p_PageSize IS NULL OR p_PageIndex<1 OR p_PageSize<1 OR p_PageSize>100000 OR p_PageIndex>100000 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Invalid local pagination'; END IF;
    SET pageSize=p_PageSize; SET skipRows=(CAST(p_PageIndex AS SIGNED)-1)*pageSize;
        SELECT COUNT(*),COALESCE(SUM(Status='PENDING'),0),COALESCE(SUM(Status='CONTACTED'),0) INTO p_TotalRecords,p_TotalPending,p_TotalContacted FROM ContactSubmissions WHERE NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR CONCAT(FullName,' ',PhoneNumber,' ',Email) LIKE CONCAT('%',p_Keyword,'%')) AND (p_FormType IS NULL OR p_FormType='' OR p_FormType='ALL' OR FormType=p_FormType) AND (p_Status IS NULL OR p_Status='' OR p_Status='ALL' OR Status=p_Status) AND (p_FromDate IS NULL OR CreatedDate>=p_FromDate) AND (p_ToDate IS NULL OR CreatedDate<=endDate);
        SET p_TotalPages=CEIL(p_TotalRecords/pageSize);
        SELECT SubmissionId,CreatedDateText AS CreatedDate,FullName,PhoneNumber,Email,FormType,FormTypeDisplay,ContentDetail,Status,StatusDisplay,AdminNote,DATE_FORMAT(ContactedAt,'%Y-%m-%d %H:%i:%s') AS ContactedAt,ContactedBy,InterestedProject,InterestedCourse,AppliedPosition,CvFileUrl,Message,IpAddress FROM LocalSubmissionRows WHERE NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR CONCAT(FullName,' ',PhoneNumber,' ',Email) LIKE CONCAT('%',p_Keyword,'%')) AND (p_FormType IS NULL OR p_FormType='' OR p_FormType='ALL' OR FormType=p_FormType) AND (p_Status IS NULL OR p_Status='' OR p_Status='ALL' OR Status=p_Status) AND (p_FromDate IS NULL OR CreatedDate>=p_FromDate) AND (p_ToDate IS NULL OR CreatedDate<=endDate) ORDER BY CreatedDate DESC,SubmissionId DESC LIMIT pageSize OFFSET skipRows;
        
    
END$$


DROP PROCEDURE IF EXISTS CMS_SP_News_GetTree$$
CREATE PROCEDURE CMS_SP_News_GetTree(IN p_Keyword VARCHAR(200),
    IN p_Status VARCHAR(10),
    IN p_PageIndex INT,
    IN p_PageSize INT,
    OUT p_TotalRecords INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE pageSize INT; DECLARE skipRows BIGINT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_TotalRecords = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    
        IF p_Status IS NOT NULL AND p_Status NOT IN ('','ALL','ACTIVE','HIDDEN') THEN
            SET p_ResponseCode=-1; SET p_ResponseMessage='Trạng thái không hợp lệ'; LEAVE main;
        END IF;
        SET pageSize=LEAST(GREATEST(COALESCE(p_PageSize,50),1),1000);
        SET skipRows=(GREATEST(COALESCE(p_PageIndex,1),1)-1)*pageSize;
        SELECT (SELECT COUNT(*) FROM NewsCategories c WHERE NOT c.IsDeleted AND (p_Status IS NULL OR p_Status='' OR p_Status='ALL' OR c.Status=p_Status) AND (p_Keyword IS NULL OR p_Keyword='' OR c.CategoryName LIKE CONCAT('%',p_Keyword,'%') OR EXISTS(SELECT 1 FROM NewsArticles a WHERE a.CategoryID=c.CategoryID AND NOT a.IsDeleted AND (a.Title LIKE CONCAT('%',p_Keyword,'%') OR a.Description LIKE CONCAT('%',p_Keyword,'%')))))+
               (SELECT COUNT(*) FROM NewsArticles a JOIN NewsCategories c ON c.CategoryID=a.CategoryID WHERE NOT a.IsDeleted AND NOT c.IsDeleted AND (p_Status IS NULL OR p_Status='' OR p_Status='ALL' OR a.Status=p_Status) AND (p_Keyword IS NULL OR p_Keyword='' OR c.CategoryName LIKE CONCAT('%',p_Keyword,'%') OR a.Title LIKE CONCAT('%',p_Keyword,'%') OR a.Description LIKE CONCAT('%',p_Keyword,'%'))) INTO p_TotalRecords;
        WITH flat AS (
            SELECT 'CATEGORY' AS RowType,c.CategoryID,c.CategoryName,c.Status AS CategoryStatus,c.IsProtect,
                (SELECT COUNT(*) FROM NewsArticles n WHERE n.CategoryID=c.CategoryID AND NOT n.IsDeleted) AS ArticleCount,
                0 AS ArticleID,NULL AS Title,NULL AS Description,NULL AS ThumbnailUrl,NULL AS PublishedAt,c.Status,
                c.CreatedAt,c.CreatedBy,c.UpdatedAt,c.Slug,NULL AS SeoTitle,
                TRUE AS IsParent,0 AS ParentID,CONCAT('CAT_',c.CategoryID) AS UniqueKey,0 AS Level
            FROM NewsCategories c WHERE NOT c.IsDeleted AND (p_Status IS NULL OR p_Status='' OR p_Status='ALL' OR c.Status=p_Status) AND (p_Keyword IS NULL OR p_Keyword='' OR c.CategoryName LIKE CONCAT('%',p_Keyword,'%') OR EXISTS(SELECT 1 FROM NewsArticles a WHERE a.CategoryID=c.CategoryID AND NOT a.IsDeleted AND (a.Title LIKE CONCAT('%',p_Keyword,'%') OR a.Description LIKE CONCAT('%',p_Keyword,'%'))))
            UNION ALL
            SELECT 'ARTICLE',c.CategoryID,c.CategoryName,c.Status,c.IsProtect,
                (SELECT COUNT(*) FROM NewsArticles n WHERE n.CategoryID=c.CategoryID AND NOT n.IsDeleted),
                a.ArticleID,a.Title,a.Description,a.ThumbnailUrl,a.PublishedAt,a.Status,a.CreatedAt,a.CreatedBy,a.UpdatedAt,a.Slug,a.SeoTitle,
                FALSE,c.CategoryID,CONCAT('ART_',a.ArticleID),1
            FROM NewsArticles a JOIN NewsCategories c ON c.CategoryID=a.CategoryID WHERE NOT a.IsDeleted AND NOT c.IsDeleted AND (p_Status IS NULL OR p_Status='' OR p_Status='ALL' OR a.Status=p_Status) AND (p_Keyword IS NULL OR p_Keyword='' OR c.CategoryName LIKE CONCAT('%',p_Keyword,'%') OR a.Title LIKE CONCAT('%',p_Keyword,'%') OR a.Description LIKE CONCAT('%',p_Keyword,'%'))
        ) SELECT * FROM flat ORDER BY CategoryID,Level,ArticleID DESC LIMIT pageSize OFFSET skipRows;
        
    
END$$

DROP PROCEDURE IF EXISTS SP_Contact_Get$$
CREATE PROCEDURE SP_Contact_Get(IN p_ContactType VARCHAR(20))
main: BEGIN
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    
    
    
        SELECT Representative,Phone,Fax,Email,Address,LinkGMap,UpdatedAt FROM Contacts
        WHERE ContactType=COALESCE(NULLIF(TRIM(p_ContactType),''),'CUSTOMER') ORDER BY ContactID LIMIT 1;
        
    
END$$

DROP PROCEDURE IF EXISTS SP_News_GetList$$
CREATE PROCEDURE SP_News_GetList(IN p_CategoryID INT,
    IN p_PageIndex INT,
    IN p_PageSize INT,
    IN p_LimitPerCategory INT,
    OUT p_TotalRecords INT)
main: BEGIN
    DECLARE pageSize INT; DECLARE skipRows BIGINT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    SET p_TotalRecords = 0;
    
    
        SET pageSize=LEAST(GREATEST(COALESCE(p_PageSize,20),1),1000);
        SET skipRows=(GREATEST(COALESCE(p_PageIndex,1),1)-1)*pageSize;
        SELECT COUNT(*) INTO p_TotalRecords FROM (SELECT n.*,ROW_NUMBER() OVER(PARTITION BY CategoryID ORDER BY PublishedAt DESC,ArticleID DESC) AS CategoryRank
        FROM LocalPublicNews n WHERE (COALESCE(p_CategoryID,0)=0 OR CategoryID=p_CategoryID)) ranked
        WHERE COALESCE(p_LimitPerCategory,0)<=0 OR CategoryRank<=p_LimitPerCategory;
        SELECT * FROM (SELECT n.*,ROW_NUMBER() OVER(PARTITION BY CategoryID ORDER BY PublishedAt DESC,ArticleID DESC) AS CategoryRank
        FROM LocalPublicNews n WHERE (COALESCE(p_CategoryID,0)=0 OR CategoryID=p_CategoryID)) ranked
        WHERE COALESCE(p_LimitPerCategory,0)<=0 OR CategoryRank<=p_LimitPerCategory
        ORDER BY PublishedAt DESC,ArticleID DESC LIMIT pageSize OFFSET skipRows;
        
    
END$$

DROP PROCEDURE IF EXISTS SP_B2C_GlobalSearch$$
CREATE PROCEDURE SP_B2C_GlobalSearch(IN p_Keyword VARCHAR(200),
    IN p_LimitPerType INT,
    IN p_Type VARCHAR(50),
    OUT p_TotalMatches INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE typeValue VARCHAR(50); DECLARE limitValue INT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_TotalMatches = 0; SET p_ResponseCode = 0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    
        SET typeValue=UPPER(COALESCE(NULLIF(TRIM(p_Type),''),'ALL'));
        SET limitValue=COALESCE(p_LimitPerType,5);
        IF p_Keyword IS NULL OR CHAR_LENGTH(TRIM(p_Keyword))=0 OR CHAR_LENGTH(p_Keyword)>200
            OR limitValue<1 OR limitValue>50 OR typeValue NOT IN ('ALL','SHOW','VIDEO','NEWS','SERVICE') THEN
            SET p_ResponseCode=-1; SET p_ResponseMessage='Tham số tìm kiếm không hợp lệ'; LEAVE main;
        END IF;
        SET p_Keyword=TRIM(p_Keyword);
        SELECT COUNT(*) INTO p_TotalMatches FROM (
        SELECT 'SHOW' AS EntityType,'Sản phẩm nghệ thuật' AS EntityTypeName,sh.ShowID AS EntityId,
            sh.ShowName AS Title,sh.SubTitle,COALESCE(sh.AvatarUrl,'') AS ImageUrl,
            CONCAT('/show/',sh.ShowID) AS DetailUrl,sh.Director AS ExtraInfo,
            COALESCE(sh.ShortDescription,sh.ShowName) AS HighlightText,1 AS OrderWeight
        FROM LocalPublicShowRows sh WHERE NOT sh.IsDeleted AND sh.Status='READY' AND sh.NearestScheduleId IS NOT NULL
            AND CONCAT_WS(' ',sh.ShowName,sh.SubTitle,sh.Director,sh.Performers,sh.ShortDescription,sh.Description) LIKE CONCAT('%',p_Keyword,'%')
        UNION ALL
        SELECT 'VIDEO','Video',b.BannerID,COALESCE(NULLIF(b.Title,''),b.BannerName),b.Slogan,COALESCE(b.ImageUrl,''),b.VideoUrl,
            b.Description,COALESCE(b.Description,b.BannerName),2
        FROM Banners b JOIN BannerCategories c ON c.CategoryID=b.CategoryID
        WHERE NOT b.IsDeleted AND b.Status='ACTIVE' AND b.BannerType='VIDEO' AND NOT c.IsDeleted AND c.Status='ACTIVE'
            AND (b.VideoUrl REGEXP '^https://' OR b.VideoUrl REGEXP '^/[^/]' OR b.VideoUrl REGEXP '^http://localhost(:[0-9]+)?/')
            AND CONCAT_WS(' ',b.BannerName,b.Title,b.Description) LIKE CONCAT('%',p_Keyword,'%')
        UNION ALL
        SELECT 'NEWS','Tin tức',n.ArticleID,n.Title,n.CategoryName,COALESCE(n.ThumbnailUrl,''),CONCAT('/tin-tuc/',n.ArticleID),
            n.Description,COALESCE(n.Description,n.Title),3 FROM LocalPublicNews n
        WHERE CONCAT_WS(' ',n.Title,n.Description,n.CategoryName) LIKE CONCAT('%',p_Keyword,'%')
        UNION ALL
        SELECT 'SERVICE','Dịch vụ',s.ServiceId,s.Title,s.Description,COALESCE(s.Icon,''),
            COALESCE(NULLIF(s.LinkCta,''),CONCAT('/dich-vu/',s.ServiceId)),s.Content,COALESCE(s.Description,s.Title),4
        FROM SiteServices s WHERE NOT s.IsDeleted AND s.Status='ACTIVE'
            AND CONCAT_WS(' ',s.Title,s.Description,s.Content,s.DetailContent) LIKE CONCAT('%',p_Keyword,'%')
    ) matches
            WHERE typeValue='ALL' OR EntityType=typeValue;
        WITH matches AS (
        SELECT 'SHOW' AS EntityType,'Sản phẩm nghệ thuật' AS EntityTypeName,sh.ShowID AS EntityId,
            sh.ShowName AS Title,sh.SubTitle,COALESCE(sh.AvatarUrl,'') AS ImageUrl,
            CONCAT('/show/',sh.ShowID) AS DetailUrl,sh.Director AS ExtraInfo,
            COALESCE(sh.ShortDescription,sh.ShowName) AS HighlightText,1 AS OrderWeight
        FROM LocalPublicShowRows sh WHERE NOT sh.IsDeleted AND sh.Status='READY' AND sh.NearestScheduleId IS NOT NULL
            AND CONCAT_WS(' ',sh.ShowName,sh.SubTitle,sh.Director,sh.Performers,sh.ShortDescription,sh.Description) LIKE CONCAT('%',p_Keyword,'%')
        UNION ALL
        SELECT 'VIDEO','Video',b.BannerID,COALESCE(NULLIF(b.Title,''),b.BannerName),b.Slogan,COALESCE(b.ImageUrl,''),b.VideoUrl,
            b.Description,COALESCE(b.Description,b.BannerName),2
        FROM Banners b JOIN BannerCategories c ON c.CategoryID=b.CategoryID
        WHERE NOT b.IsDeleted AND b.Status='ACTIVE' AND b.BannerType='VIDEO' AND NOT c.IsDeleted AND c.Status='ACTIVE'
            AND (b.VideoUrl REGEXP '^https://' OR b.VideoUrl REGEXP '^/[^/]' OR b.VideoUrl REGEXP '^http://localhost(:[0-9]+)?/')
            AND CONCAT_WS(' ',b.BannerName,b.Title,b.Description) LIKE CONCAT('%',p_Keyword,'%')
        UNION ALL
        SELECT 'NEWS','Tin tức',n.ArticleID,n.Title,n.CategoryName,COALESCE(n.ThumbnailUrl,''),CONCAT('/tin-tuc/',n.ArticleID),
            n.Description,COALESCE(n.Description,n.Title),3 FROM LocalPublicNews n
        WHERE CONCAT_WS(' ',n.Title,n.Description,n.CategoryName) LIKE CONCAT('%',p_Keyword,'%')
        UNION ALL
        SELECT 'SERVICE','Dịch vụ',s.ServiceId,s.Title,s.Description,COALESCE(s.Icon,''),
            COALESCE(NULLIF(s.LinkCta,''),CONCAT('/dich-vu/',s.ServiceId)),s.Content,COALESCE(s.Description,s.Title),4
        FROM SiteServices s WHERE NOT s.IsDeleted AND s.Status='ACTIVE'
            AND CONCAT_WS(' ',s.Title,s.Description,s.Content,s.DetailContent) LIKE CONCAT('%',p_Keyword,'%')
    ), ranked AS (
            SELECT matches.*,ROW_NUMBER() OVER(PARTITION BY EntityType ORDER BY EntityId DESC) AS TypeRank FROM matches
            WHERE typeValue='ALL' OR EntityType=typeValue
        ) SELECT EntityType,EntityTypeName,EntityId,Title,SubTitle,ImageUrl,DetailUrl,ExtraInfo,HighlightText,OrderWeight
        FROM ranked WHERE TypeRank<=limitValue ORDER BY OrderWeight,EntityId DESC;
        
    
END$$
DELIMITER ;
