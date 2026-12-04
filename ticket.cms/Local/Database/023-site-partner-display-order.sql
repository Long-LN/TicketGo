-- DEC-A14: local unique SitePartner positions. Preserve all user rows and remote routines.
USE ticket_local;
DELIMITER $$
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
DELIMITER ;
INSERT IGNORE INTO SchemaVersions(Version,Description) VALUES(9,'Local unique SitePartner display positions in existing transactions');
