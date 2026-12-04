USE ticket_local;
-- CNT-03: unique display positions in existing write transactions; no user row rewrite.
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
DELIMITER ;
INSERT IGNORE INTO SchemaVersions(Version,Description) VALUES(6,'Unique staff and sponsor display order with serialized writes');
