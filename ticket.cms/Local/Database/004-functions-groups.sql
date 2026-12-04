USE cms_admin_local;
DELIMITER $$
DROP PROCEDURE IF EXISTS CMS_SP_Function_GetDetail$$
CREATE PROCEDURE CMS_SP_Function_GetDetail(IN p_json_input JSON, OUT p_json_output JSON)
main: BEGIN
    DECLARE resultData JSON;
    IF NOT LocalIsAdmin(p_json_input) AND NOT EXISTS(SELECT 1 FROM LocalRightsJson WHERE UserID = LocalInt(p_json_input, '$.context.UserID') AND HasAccess) THEN
        SET p_json_output = LocalResult(-403, 'Không có quyền', NULL); LEAVE main;
    END IF;
    SELECT jsonView.Document INTO resultData FROM AdminFunctions functions JOIN LocalFunctionJson jsonView ON jsonView.FunctionID = functions.FunctionID
    WHERE (LocalInt(p_json_input, '$.payload.TargetFunctionID') > 0 AND functions.FunctionID = LocalInt(p_json_input, '$.payload.TargetFunctionID'))
        OR (COALESCE(LocalInt(p_json_input, '$.payload.TargetFunctionID'), 0) = 0 AND functions.ActionName = LocalString(p_json_input, '$.payload.TargetActionName')) LIMIT 1;
    SET p_json_output = IF(resultData IS NULL, LocalResult(-101, 'Chức năng không tồn tại', NULL), LocalResult(1, 'Thành công', resultData));
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Function_GetList$$
CREATE PROCEDURE CMS_SP_Function_GetList(IN p_json_input JSON, OUT p_json_output JSON)
main: BEGIN
    DECLARE targetUser INT DEFAULT COALESCE(LocalInt(p_json_input, '$.payload.UserID'), LocalInt(p_json_input, '$.context.UserID'));
    DECLARE pageIndex INT DEFAULT COALESCE(LocalInt(p_json_input, '$.payload.PageIndex'), 1);
    DECLARE pageSize INT DEFAULT COALESCE(LocalInt(p_json_input, '$.payload.PageSize'), 100000);
    DECLARE skipRows BIGINT;
    DECLARE resultData JSON;
    IF NOT EXISTS(SELECT 1 FROM AdminUsers WHERE UserID = LocalInt(p_json_input, '$.context.UserID') AND Status AND NOT IsLock AND NOT IsDeleted)
        OR (targetUser <> LocalInt(p_json_input, '$.context.UserID') AND NOT LocalCanRead(p_json_input, 'ManagerUser')) THEN
        SET p_json_output = LocalResult(-403, 'Không có quyền', NULL); LEAVE main;
    END IF;
    IF pageIndex < 1 OR pageSize < 1 OR pageSize > 100000 OR pageIndex > 100000 THEN
        SET p_json_output = LocalResult(-600, 'Phân trang không hợp lệ', NULL); LEAVE main;
    END IF;
    SET skipRows = (CAST(pageIndex AS SIGNED) - 1) * pageSize;
    SELECT COALESCE(JSON_ARRAYAGG(page.Document), JSON_ARRAY()) INTO resultData FROM
    (SELECT jsonView.Document FROM AdminFunctions functions JOIN LocalFunctionJson jsonView ON jsonView.FunctionID = functions.FunctionID
        LEFT JOIN LocalRightsJson rights ON rights.FunctionID = functions.FunctionID AND rights.UserID = targetUser
        WHERE (LocalInt(p_json_input, '$.payload.ParentID') IS NULL OR COALESCE(functions.ParentID, 0) = LocalInt(p_json_input, '$.payload.ParentID'))
        AND (LocalInt(p_json_input, '$.payload.IsActive') IS NULL OR functions.IsActive = LocalInt(p_json_input, '$.payload.IsActive'))
        AND (COALESCE(LocalFlag(p_json_input, '$.payload.IsDisplayOnly'), FALSE) = FALSE OR functions.IsDisplay)
        AND (COALESCE(LocalString(p_json_input, '$.payload.Keyword'), '') = '' OR functions.FunctionName LIKE CONCAT('%', LocalString(p_json_input, '$.payload.Keyword'), '%'))
        AND (LocalInt(p_json_input, '$.payload.IsGrant') IS NULL OR COALESCE(rights.HasAccess, FALSE) = LocalInt(p_json_input, '$.payload.IsGrant'))
        AND (LocalCanRead(p_json_input, 'ManagerFunction') OR COALESCE(rights.HasAccess, FALSE))
        ORDER BY COALESCE(functions.ParentID, 0), functions.OrderNo, functions.FunctionID LIMIT pageSize OFFSET skipRows) page;
    SET p_json_output = LocalResult(1, 'Thành công', resultData);
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Function_Save$$
CREATE PROCEDURE CMS_SP_Function_Save(IN p_json_input JSON, OUT p_json_output JSON)
main: BEGIN
    DECLARE targetID INT DEFAULT COALESCE(LocalInt(p_json_input, '$.payload.FunctionID'), 0);
    DECLARE parentValue INT DEFAULT NULLIF(LocalInt(p_json_input, '$.payload.ParentID'), 0);
    DECLARE ancestorID INT;
    DECLARE mutexID INT;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK; SET p_json_output = LocalResult(-99, 'Không thể lưu chức năng local', NULL);
    END;
    START TRANSACTION;
    SELECT ID INTO mutexID FROM LocalAdminMutex WHERE ID = 1 FOR UPDATE;
    IF NOT LocalIsAdmin(p_json_input) THEN
        ROLLBACK; SET p_json_output = LocalResult(-403, 'Không có quyền', NULL); LEAVE main;
    END IF;
    IF COALESCE(TRIM(LocalString(p_json_input, '$.payload.FunctionName')), '') = '' THEN
        ROLLBACK; SET p_json_output = LocalResult(-600, 'Tên chức năng không được để trống', NULL); LEAVE main;
    END IF;
    IF targetID > 0 AND NOT EXISTS(SELECT 1 FROM AdminFunctions WHERE FunctionID = targetID) THEN
        ROLLBACK; SET p_json_output = LocalResult(-101, 'Chức năng không tồn tại', NULL); LEAVE main;
    END IF;
    IF parentValue IS NOT NULL AND NOT EXISTS(SELECT 1 FROM AdminFunctions WHERE FunctionID = parentValue) THEN
        ROLLBACK; SET p_json_output = LocalResult(-101, 'Chức năng cha không tồn tại', NULL); LEAVE main;
    END IF;
    SET ancestorID = parentValue;
    WHILE ancestorID IS NOT NULL DO
        IF ancestorID = targetID THEN
            ROLLBACK; SET p_json_output = LocalResult(-600, 'Cây chức năng không được tạo vòng lặp', NULL); LEAVE main;
        END IF;
        SET ancestorID = (SELECT ParentID FROM AdminFunctions WHERE FunctionID = ancestorID);
    END WHILE;
    IF EXISTS(SELECT 1 FROM AdminFunctions WHERE ActionName = NULLIF(LocalString(p_json_input, '$.payload.ActionName'), '') AND FunctionID <> targetID) THEN
        ROLLBACK; SET p_json_output = LocalResult(-600, 'ActionName đã tồn tại', NULL); LEAVE main;
    END IF;
    IF targetID = 0 THEN
        INSERT INTO AdminFunctions(ParentID, FunctionName, Url, ActionName, OrderNo, CssIcon, IsDisplay, NewStatus, IsActive, IsReport)
        VALUES(parentValue, LocalString(p_json_input, '$.payload.FunctionName'), COALESCE(LocalString(p_json_input, '$.payload.Url'), ''),
            NULLIF(LocalString(p_json_input, '$.payload.ActionName'), ''), COALESCE(LocalInt(p_json_input, '$.payload.Order'), 0),
            COALESCE(LocalString(p_json_input, '$.payload.CssIcon'), ''), COALESCE(LocalFlag(p_json_input, '$.payload.IsDisplay'), TRUE),
            COALESCE(LocalFlag(p_json_input, '$.payload.NewStatus'), FALSE), COALESCE(LocalFlag(p_json_input, '$.payload.IsActive'), TRUE),
            COALESCE(LocalFlag(p_json_input, '$.payload.IsReport'), FALSE));
        SET targetID = LAST_INSERT_ID();
    ELSE
        UPDATE AdminFunctions SET ParentID = parentValue, FunctionName = LocalString(p_json_input, '$.payload.FunctionName'),
            Url = COALESCE(LocalString(p_json_input, '$.payload.Url'), Url), ActionName = NULLIF(LocalString(p_json_input, '$.payload.ActionName'), ''),
            OrderNo = COALESCE(LocalInt(p_json_input, '$.payload.Order'), OrderNo), CssIcon = COALESCE(LocalString(p_json_input, '$.payload.CssIcon'), CssIcon),
            IsDisplay = COALESCE(LocalFlag(p_json_input, '$.payload.IsDisplay'), IsDisplay), NewStatus = COALESCE(LocalFlag(p_json_input, '$.payload.NewStatus'), NewStatus),
            IsActive = COALESCE(LocalFlag(p_json_input, '$.payload.IsActive'), IsActive), IsReport = COALESCE(LocalFlag(p_json_input, '$.payload.IsReport'), IsReport)
        WHERE FunctionID = targetID;
    END IF;
    COMMIT; SET p_json_output = LocalResult(1, 'Đã lưu chức năng', JSON_OBJECT('FunctionID', targetID));
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Function_UpdateOrder$$
CREATE PROCEDURE CMS_SP_Function_UpdateOrder(IN p_json_input JSON, OUT p_json_output JSON)
main: BEGIN
    DECLARE entries JSON DEFAULT JSON_EXTRACT(p_json_input, '$.payload');
    DECLARE itemIndex INT DEFAULT 0;
    DECLARE depthValue INT DEFAULT 0;
    DECLARE functionCount INT;
    DECLARE item JSON;
    DECLARE targetID INT;
    DECLARE parentValue INT;
    DECLARE ancestorID INT;
    DECLARE mutexID INT;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK; SET p_json_output = LocalResult(-99, 'Không thể cập nhật cây chức năng local', NULL);
    END;
    START TRANSACTION;
    SELECT ID INTO mutexID FROM LocalAdminMutex WHERE ID = 1 FOR UPDATE;
    IF NOT LocalIsAdmin(p_json_input) THEN
        ROLLBACK; SET p_json_output = LocalResult(-403, 'Không có quyền', NULL); LEAVE main;
    END IF;
    IF COALESCE(JSON_TYPE(entries), '') <> 'ARRAY' OR JSON_LENGTH(entries) = 0 OR JSON_LENGTH(entries) > 10000 THEN
        ROLLBACK; SET p_json_output = LocalResult(-600, 'Danh sách thứ tự không hợp lệ', NULL); LEAVE main;
    END IF;
    IF (SELECT COUNT(DISTINCT FunctionID) FROM JSON_TABLE(entries, '$[*]' COLUMNS(FunctionID INT PATH '$.FunctionID')) items) <> JSON_LENGTH(entries) THEN
        ROLLBACK; SET p_json_output = LocalResult(-600, 'Chức năng bị lặp', NULL); LEAVE main;
    END IF;
    WHILE itemIndex < JSON_LENGTH(entries) DO
        SET item = JSON_EXTRACT(entries, CONCAT('$[', itemIndex, ']'));
        SET targetID = LocalInt(item, '$.FunctionID');
        SET parentValue = NULLIF(LocalInt(item, '$.ParentID'), 0);
        IF LocalInt(item, '$.OrderNo') IS NULL OR LocalInt(item, '$.ParentID') IS NULL
            OR NOT EXISTS(SELECT 1 FROM AdminFunctions WHERE FunctionID = targetID)
            OR (parentValue IS NOT NULL AND NOT EXISTS(SELECT 1 FROM AdminFunctions WHERE FunctionID = parentValue)) THEN
            ROLLBACK; SET p_json_output = LocalResult(-600, 'Danh sách chứa chức năng/thứ tự không hợp lệ', NULL); LEAVE main;
        END IF;
        UPDATE AdminFunctions SET ParentID = parentValue, OrderNo = LocalInt(item, '$.OrderNo') WHERE FunctionID = targetID;
        SET itemIndex = itemIndex + 1;
    END WHILE;
    SET itemIndex = 0;
    SELECT COUNT(*) INTO functionCount FROM AdminFunctions;
    WHILE itemIndex < JSON_LENGTH(entries) DO
        SET targetID = LocalInt(JSON_EXTRACT(entries, CONCAT('$[', itemIndex, ']')), '$.FunctionID');
        SET ancestorID = (SELECT ParentID FROM AdminFunctions WHERE FunctionID = targetID);
        SET depthValue = 0;
        WHILE ancestorID IS NOT NULL DO
            IF ancestorID = targetID OR depthValue > functionCount THEN
                ROLLBACK; SET p_json_output = LocalResult(-600, 'Cây chức năng không được tạo vòng lặp', NULL); LEAVE main;
            END IF;
            SET ancestorID = (SELECT ParentID FROM AdminFunctions WHERE FunctionID = ancestorID);
            SET depthValue = depthValue + 1;
        END WHILE;
        SET itemIndex = itemIndex + 1;
    END WHILE;
    COMMIT; SET p_json_output = LocalResult(1, 'Đã cập nhật thứ tự', NULL);
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Function_Delete$$
CREATE PROCEDURE CMS_SP_Function_Delete(IN p_json_input JSON, OUT p_json_output JSON)
main: BEGIN
    DECLARE targetID INT DEFAULT LocalInt(p_json_input, '$.payload.FunctionID');
    DECLARE mutexID INT;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK; SET p_json_output = LocalResult(-99, 'Không thể xóa chức năng local', NULL);
    END;
    START TRANSACTION;
    SELECT ID INTO mutexID FROM LocalAdminMutex WHERE ID = 1 FOR UPDATE;
    IF NOT LocalIsAdmin(p_json_input) THEN
        ROLLBACK; SET p_json_output = LocalResult(-403, 'Không có quyền', NULL); LEAVE main;
    END IF;
    IF NOT EXISTS(SELECT 1 FROM AdminFunctions WHERE FunctionID = targetID) THEN
        ROLLBACK; SET p_json_output = LocalResult(-101, 'Chức năng không tồn tại', NULL); LEAVE main;
    END IF;
    IF EXISTS(SELECT 1 FROM AdminFunctions WHERE ParentID = targetID) OR EXISTS(SELECT 1 FROM AdminUserFunctionRights WHERE FunctionID = targetID) THEN
        ROLLBACK; SET p_json_output = LocalResult(-600, 'Chức năng đang được sử dụng', NULL); LEAVE main;
    END IF;
    DELETE FROM AdminFunctions WHERE FunctionID = targetID;
    COMMIT; SET p_json_output = LocalResult(1, 'Đã xóa chức năng', NULL);
END$$

DROP PROCEDURE IF EXISTS CMS_SP_GroupUser_GetList$$
CREATE PROCEDURE CMS_SP_GroupUser_GetList(IN p_json_input JSON, OUT p_json_output JSON)
main: BEGIN
    DECLARE pageIndex INT DEFAULT COALESCE(LocalInt(p_json_input, '$.payload.PageIndex'), 1);
    DECLARE pageSize INT DEFAULT COALESCE(LocalInt(p_json_input, '$.payload.PageSize'), 20);
    DECLARE skipRows BIGINT;
    DECLARE totalRows INT;
    DECLARE resultData JSON;
    IF NOT LocalCanRead(p_json_input, 'ManagerUser') THEN
        SET p_json_output = LocalResult(-403, 'Không có quyền', NULL); LEAVE main;
    END IF;
    IF pageIndex < 1 OR pageSize < 1 OR pageSize > 100000 OR pageIndex > 100000 THEN
        SET p_json_output = LocalResult(-600, 'Phân trang không hợp lệ', NULL); LEAVE main;
    END IF;
    SET skipRows = (CAST(pageIndex AS SIGNED) - 1) * pageSize;
    SELECT COUNT(*) INTO totalRows FROM AdminGroups WHERE COALESCE(LocalString(p_json_input, '$.payload.Keyword'), '') = ''
        OR GroupName LIKE CONCAT('%', LocalString(p_json_input, '$.payload.Keyword'), '%');
    SELECT COALESCE(JSON_ARRAYAGG(page.Document), JSON_ARRAY()) INTO resultData FROM
    (SELECT JSON_OBJECT('group_id', GroupID, 'group_name', GroupName, 'status', CAST(IF(Status, 'true', 'false') AS JSON),
        'created_time', DATE_FORMAT(CreatedTime, '%Y-%m-%dT%H:%i:%s.%f'), 'counter', totalRows) AS Document
        FROM AdminGroups WHERE COALESCE(LocalString(p_json_input, '$.payload.Keyword'), '') = ''
        OR GroupName LIKE CONCAT('%', LocalString(p_json_input, '$.payload.Keyword'), '%') ORDER BY GroupID LIMIT pageSize OFFSET skipRows) page;
    SET p_json_output = LocalResult(1, 'Thành công', JSON_OBJECT('Items', resultData, 'PageSize', pageSize, 'PageIndex', pageIndex, 'TotalRecords', totalRows));
END$$

DROP PROCEDURE IF EXISTS CMS_SP_GroupUser_Save$$
CREATE PROCEDURE CMS_SP_GroupUser_Save(IN p_json_input JSON, OUT p_json_output JSON)
main: BEGIN
    DECLARE targetID INT DEFAULT COALESCE(LocalInt(p_json_input, '$.payload.GroupID'), 0);
    DECLARE mutexID INT;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK; SET p_json_output = LocalResult(-99, 'Không thể lưu nhóm local', NULL);
    END;
    START TRANSACTION;
    SELECT ID INTO mutexID FROM LocalAdminMutex WHERE ID = 1 FOR UPDATE;
    IF NOT LocalIsAdmin(p_json_input) THEN
        ROLLBACK; SET p_json_output = LocalResult(-403, 'Không có quyền', NULL); LEAVE main;
    END IF;
    IF COALESCE(TRIM(LocalString(p_json_input, '$.payload.GroupName')), '') = '' THEN
        ROLLBACK; SET p_json_output = LocalResult(-600, 'Tên nhóm không được để trống', NULL); LEAVE main;
    END IF;
    IF targetID > 0 AND NOT EXISTS(SELECT 1 FROM AdminGroups WHERE GroupID = targetID) THEN
        ROLLBACK; SET p_json_output = LocalResult(-50, 'Nhóm không tồn tại', NULL); LEAVE main;
    END IF;
    IF EXISTS(SELECT 1 FROM AdminGroups WHERE GroupName = LocalString(p_json_input, '$.payload.GroupName') AND GroupID <> targetID) THEN
        ROLLBACK; SET p_json_output = LocalResult(-600, 'Tên nhóm đã tồn tại', NULL); LEAVE main;
    END IF;
    IF targetID = 0 THEN
        INSERT INTO AdminGroups(GroupName, Status) VALUES(LocalString(p_json_input, '$.payload.GroupName'), COALESCE(LocalFlag(p_json_input, '$.payload.Status'), TRUE));
        SET targetID = LAST_INSERT_ID();
    ELSE
        UPDATE AdminGroups SET GroupName = LocalString(p_json_input, '$.payload.GroupName'), Status = COALESCE(LocalFlag(p_json_input, '$.payload.Status'), Status) WHERE GroupID = targetID;
    END IF;
    COMMIT; SET p_json_output = LocalResult(1, 'Đã lưu nhóm', JSON_OBJECT('GroupID', targetID));
END$$

DROP PROCEDURE IF EXISTS CMS_SP_GroupUser_Delete$$
CREATE PROCEDURE CMS_SP_GroupUser_Delete(IN p_json_input JSON, OUT p_json_output JSON)
main: BEGIN
    DECLARE mutexID INT;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK; SET p_json_output = LocalResult(-99, 'Không thể xóa nhóm local', NULL);
    END;
    START TRANSACTION;
    SELECT ID INTO mutexID FROM LocalAdminMutex WHERE ID = 1 FOR UPDATE;
    IF NOT LocalIsAdmin(p_json_input) THEN
        ROLLBACK; SET p_json_output = LocalResult(-403, 'Không có quyền', NULL); LEAVE main;
    END IF;
    DELETE FROM AdminGroups WHERE GroupID = LocalInt(p_json_input, '$.payload.GroupID');
    IF ROW_COUNT() = 0 THEN
        ROLLBACK; SET p_json_output = LocalResult(-50, 'Nhóm không tồn tại', NULL); LEAVE main;
    END IF;
    COMMIT; SET p_json_output = LocalResult(1, 'Đã xóa nhóm', NULL);
END$$
DELIMITER ;
