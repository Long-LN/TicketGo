USE cms_admin_local;
DELIMITER $$
DROP PROCEDURE IF EXISTS CMS_SP_Auth_CheckPermission$$
CREATE PROCEDURE CMS_SP_Auth_CheckPermission(IN p_json_input JSON, OUT p_json_output JSON)
BEGIN
    DECLARE resultData JSON;
    SELECT rights.Document INTO resultData FROM LocalRightsJson rights JOIN AdminFunctions functions ON functions.FunctionID = rights.FunctionID
    WHERE rights.UserID = LocalInt(p_json_input, '$.context.UserID') AND functions.ActionName = LocalString(p_json_input, '$.payload.ActionName') AND rights.HasAccess LIMIT 1;
    SET p_json_output = IF(resultData IS NULL, LocalResult(-403, 'Không có quyền', NULL), LocalResult(1, 'Thành công', resultData));
END$$

DROP PROCEDURE IF EXISTS CMS_SP_UserFunction_GetMatrix$$
CREATE PROCEDURE CMS_SP_UserFunction_GetMatrix(IN p_json_input JSON, OUT p_json_output JSON)
main: BEGIN
    DECLARE targetID INT DEFAULT LocalInt(p_json_input, '$.payload.TargetUserID');
    DECLARE resultData JSON;
    IF NOT LocalCanRead(p_json_input, 'ManagerUser') AND
        (COALESCE(targetID, 0) <> COALESCE(LocalInt(p_json_input, '$.context.UserID'), 0) OR NOT EXISTS(SELECT 1 FROM AdminUsers
            WHERE UserID = targetID AND Status AND NOT IsLock AND NOT IsDeleted)) THEN
        SET p_json_output = LocalResult(-403, 'Không có quyền', NULL); LEAVE main;
    END IF;
    IF NOT EXISTS(SELECT 1 FROM AdminUsers WHERE UserID = targetID AND NOT IsDeleted) THEN
        SET p_json_output = LocalResult(-50, 'Tài khoản không tồn tại', NULL); LEAVE main;
    END IF;
    SELECT COALESCE(JSON_ARRAYAGG(page.Document), JSON_ARRAY()) INTO resultData FROM
    (SELECT Document FROM LocalRightsJson WHERE UserID = targetID
        AND (COALESCE(LocalFlag(p_json_input, '$.payload.IncludeUnassigned'), FALSE) OR IsAssigned OR HasAccess) ORDER BY FunctionID) page;
    SET p_json_output = LocalResult(1, 'Thành công', resultData);
END$$

DROP PROCEDURE IF EXISTS CMS_SP_UserFunction_SaveMatrix$$
CREATE PROCEDURE CMS_SP_UserFunction_SaveMatrix(IN p_json_input JSON, OUT p_json_output JSON)
main: BEGIN
    DECLARE targetID INT DEFAULT LocalInt(p_json_input, '$.payload.TargetUserID');
    DECLARE entries JSON DEFAULT JSON_EXTRACT(p_json_input, '$.payload.Permissions');
    DECLARE item JSON;
    DECLARE itemIndex INT DEFAULT 0;
    DECLARE functionValue INT;
    DECLARE mutexID INT;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK; SET p_json_output = LocalResult(-99, 'Không thể lưu ma trận quyền local', NULL);
    END;
    START TRANSACTION;
    SELECT ID INTO mutexID FROM LocalAdminMutex WHERE ID = 1 FOR UPDATE;
    IF NOT LocalIsAdmin(p_json_input) THEN
        ROLLBACK; SET p_json_output = LocalResult(-403, 'Không có quyền', NULL); LEAVE main;
    END IF;
    IF NOT EXISTS(SELECT 1 FROM AdminUsers WHERE UserID = targetID AND NOT IsDeleted) THEN
        ROLLBACK; SET p_json_output = LocalResult(-50, 'Tài khoản không tồn tại', NULL); LEAVE main;
    END IF;
    IF COALESCE(JSON_TYPE(entries), '') <> 'ARRAY' OR JSON_LENGTH(entries) > 10000 THEN
        ROLLBACK; SET p_json_output = LocalResult(-600, 'Ma trận quyền không hợp lệ', NULL); LEAVE main;
    END IF;
    IF JSON_CONTAINS_PATH(p_json_input, 'one', '$.payload.IsAdministrator') AND LocalFlag(p_json_input, '$.payload.IsAdministrator') IS NULL THEN
        ROLLBACK; SET p_json_output = LocalResult(-600, 'Cờ quản trị không hợp lệ', NULL); LEAVE main;
    END IF;
    IF (SELECT COUNT(DISTINCT FunctionID) FROM JSON_TABLE(entries, '$[*]' COLUMNS(FunctionID INT PATH '$.FunctionID')) items) <> JSON_LENGTH(entries) THEN
        ROLLBACK; SET p_json_output = LocalResult(-600, 'Chức năng bị lặp', NULL); LEAVE main;
    END IF;
    WHILE itemIndex < JSON_LENGTH(entries) DO
        SET item = JSON_EXTRACT(entries, CONCAT('$[', itemIndex, ']'));
        SET functionValue = LocalInt(item, '$.FunctionID');
        IF NOT EXISTS(SELECT 1 FROM AdminFunctions WHERE FunctionID = functionValue) THEN
            ROLLBACK; SET p_json_output = LocalResult(-101, 'Chức năng không tồn tại', NULL); LEAVE main;
        END IF;
        IF LocalFlag(item, '$.IsGrant') IS NULL OR LocalFlag(item, '$.IsRead') IS NULL OR LocalFlag(item, '$.IsInsert') IS NULL
            OR LocalFlag(item, '$.IsUpdate') IS NULL OR LocalFlag(item, '$.IsDelete') IS NULL THEN
            ROLLBACK; SET p_json_output = LocalResult(-600, 'Cờ quyền không hợp lệ', NULL); LEAVE main;
        END IF;
        INSERT INTO AdminUserFunctionRights(UserID, FunctionID, IsGrant, IsRead, IsInsert, IsUpdate, IsDelete, CreatedUserID)
        VALUES(targetID, functionValue, LocalFlag(item, '$.IsGrant') AND LocalFlag(item, '$.IsRead'), LocalFlag(item, '$.IsGrant') AND LocalFlag(item, '$.IsRead'),
            LocalFlag(item, '$.IsGrant') AND LocalFlag(item, '$.IsRead') AND LocalFlag(item, '$.IsInsert'),
            LocalFlag(item, '$.IsGrant') AND LocalFlag(item, '$.IsRead') AND LocalFlag(item, '$.IsUpdate'),
            LocalFlag(item, '$.IsGrant') AND LocalFlag(item, '$.IsRead') AND LocalFlag(item, '$.IsDelete'), LocalInt(p_json_input, '$.context.UserID'))
        ON DUPLICATE KEY UPDATE IsGrant = VALUES(IsGrant), IsRead = VALUES(IsRead), IsInsert = VALUES(IsInsert),
            IsUpdate = VALUES(IsUpdate), IsDelete = VALUES(IsDelete), CreatedUserID = VALUES(CreatedUserID);
        SET itemIndex = itemIndex + 1;
    END WHILE;
    UPDATE AdminUsers SET IsAdministrator = COALESCE(LocalFlag(p_json_input, '$.payload.IsAdministrator'), IsAdministrator) WHERE UserID = targetID;
    IF NOT EXISTS(SELECT 1 FROM AdminUsers WHERE IsAdministrator AND Status AND NOT IsLock AND NOT IsDeleted) THEN
        ROLLBACK; SET p_json_output = LocalResult(-600, 'Phải giữ ít nhất một quản trị viên hoạt động', NULL); LEAVE main;
    END IF;
    COMMIT; SET p_json_output = LocalResult(1, 'Đã lưu ma trận quyền', NULL);
END$$
DELIMITER ;
