-- Local complete-category banner batch. No data is changed until an explicit save.
USE ticket_local;
DELIMITER $$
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
        -- Remove omitted existing rows before inserting new IDs; all changes share this transaction.
        UPDATE Banners omitted
        LEFT JOIN JSON_TABLE(p_BannersJson,'$[*]' COLUMNS(BannerID INT PATH '$.BannerID')) retained
            ON retained.BannerID=omitted.BannerID
        SET omitted.IsDeleted=TRUE,omitted.UpdatedAt=NOW(6),omitted.UpdatedBy=p_UpdatedBy
        WHERE omitted.CategoryID=categoryValue AND NOT omitted.IsDeleted AND retained.BannerID IS NULL;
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
DELIMITER ;
INSERT IGNORE INTO SchemaVersions(Version,Description) VALUES(8,'Local banner batch soft-deletes omitted rows atomically');
