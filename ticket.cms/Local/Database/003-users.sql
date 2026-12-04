USE cms_admin_local;
DELIMITER $$
DROP PROCEDURE IF EXISTS CMS_SP_User_Authenticate$$
CREATE PROCEDURE CMS_SP_User_Authenticate(IN p_json_input JSON, OUT p_json_output JSON)
BEGIN
    DECLARE matchingUser INT;
    SELECT UserID INTO matchingUser FROM AdminUsers
    WHERE Username = LocalString(p_json_input, '$.payload.Username')
        AND BINARY PasswordHash = BINARY LocalString(p_json_input, '$.payload.Password')
        AND Status AND NOT IsLock AND NOT IsDeleted LIMIT 1;
    SET p_json_output = IF(matchingUser IS NULL, LocalResult(-1, 'Thông tin đăng nhập không hợp lệ', NULL),
        LocalResult(1, 'Đăng nhập thành công', JSON_OBJECT('UserID', matchingUser)));
END$$

DROP PROCEDURE IF EXISTS CMS_SP_User_GetDetail$$
CREATE PROCEDURE CMS_SP_User_GetDetail(IN p_json_input JSON, OUT p_json_output JSON)
BEGIN
    DECLARE resultData JSON;
    -- Login performs this lookup before a CMS claims principal is established.
    SELECT jsonView.Document INTO resultData FROM AdminUsers users JOIN LocalUserJson jsonView ON jsonView.UserID = users.UserID
    WHERE (LocalInt(p_json_input, '$.payload.TargetUserID') > 0 AND users.UserID = LocalInt(p_json_input, '$.payload.TargetUserID'))
        OR (COALESCE(LocalInt(p_json_input, '$.payload.TargetUserID'), 0) = 0 AND users.Username = LocalString(p_json_input, '$.payload.TargetUsername')) LIMIT 1;
    SET p_json_output = IF(resultData IS NULL, LocalResult(-50, 'Tài khoản không tồn tại', NULL), LocalResult(1, 'Thành công', resultData));
END$$

DROP PROCEDURE IF EXISTS CMS_SP_User_GetList$$
CREATE PROCEDURE CMS_SP_User_GetList(IN p_json_input JSON, OUT p_json_output JSON)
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
    SET skipRows = (pageIndex - 1) * pageSize;
    SELECT COUNT(*) INTO totalRows FROM AdminUsers users WHERE NOT users.IsDeleted
        AND (LocalInt(p_json_input, '$.payload.Status') IS NULL OR users.Status = LocalInt(p_json_input, '$.payload.Status'))
        AND (COALESCE(LocalString(p_json_input, '$.payload.Keyword'), '') = '' OR CONCAT(users.Username, ' ', users.FullName, ' ', users.Email) LIKE CONCAT('%', LocalString(p_json_input, '$.payload.Keyword'), '%'))
        AND (LocalInt(p_json_input, '$.payload.IsGrant') IS NULL OR
            (users.IsAdministrator OR EXISTS(SELECT 1 FROM AdminUserFunctionRights rights WHERE rights.UserID = users.UserID AND rights.IsGrant AND rights.IsRead)) = LocalInt(p_json_input, '$.payload.IsGrant'));
    SELECT COALESCE(JSON_ARRAYAGG(page.Document), JSON_ARRAY()) INTO resultData FROM
    (SELECT jsonView.Document FROM AdminUsers users JOIN LocalUserJson jsonView ON jsonView.UserID = users.UserID
        WHERE (LocalInt(p_json_input, '$.payload.Status') IS NULL OR users.Status = LocalInt(p_json_input, '$.payload.Status'))
        AND (COALESCE(LocalString(p_json_input, '$.payload.Keyword'), '') = '' OR CONCAT(users.Username, ' ', users.FullName, ' ', users.Email) LIKE CONCAT('%', LocalString(p_json_input, '$.payload.Keyword'), '%'))
        AND (LocalInt(p_json_input, '$.payload.IsGrant') IS NULL OR
            (users.IsAdministrator OR EXISTS(SELECT 1 FROM AdminUserFunctionRights rights WHERE rights.UserID = users.UserID AND rights.IsGrant AND rights.IsRead)) = LocalInt(p_json_input, '$.payload.IsGrant'))
        ORDER BY users.UserID LIMIT pageSize OFFSET skipRows) page;
    SET p_json_output = LocalResult(1, 'Thành công', JSON_OBJECT('Items', resultData, 'PageSize', pageSize, 'PageIndex', pageIndex, 'TotalRecords', totalRows));
END$$

DROP PROCEDURE IF EXISTS CMS_SP_User_Save$$
CREATE PROCEDURE CMS_SP_User_Save(IN p_json_input JSON, OUT p_json_output JSON)
main: BEGIN
    DECLARE targetID INT DEFAULT COALESCE(LocalInt(p_json_input, '$.payload.UserID'), 0);
    DECLARE actorID INT DEFAULT COALESCE(LocalInt(p_json_input, '$.context.UserID'), 0);
    DECLARE mutexID INT;
    DECLARE passwordValue TEXT DEFAULT LocalString(p_json_input, '$.payload.Password');
    DECLARE usernameValue TEXT DEFAULT LocalString(p_json_input, '$.payload.Username');
    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK; SET p_json_output = LocalResult(-99, 'Không thể lưu tài khoản local', NULL);
    END;
    START TRANSACTION;
    SELECT ID INTO mutexID FROM LocalAdminMutex WHERE ID = 1 FOR UPDATE;
    IF NOT LocalIsAdmin(p_json_input) THEN
        IF actorID <> targetID OR passwordValue IS NULL OR NOT EXISTS(SELECT 1 FROM AdminUsers
            WHERE UserID = targetID AND Status AND NOT IsLock AND NOT IsDeleted
            AND BINARY PasswordHash = BINARY LocalString(p_json_input, '$.payload.PasswordOld')) THEN
            ROLLBACK; SET p_json_output = LocalResult(-403, 'Không có quyền hoặc mật khẩu cũ không đúng', NULL); LEAVE main;
        END IF;
        IF passwordValue NOT REGEXP '^[0-9a-fA-F]{32}$' THEN
            ROLLBACK; SET p_json_output = LocalResult(-600, 'Mật khẩu phải theo contract MD5 của CMS', NULL); LEAVE main;
        END IF;
        UPDATE AdminUsers SET PasswordHash = passwordValue WHERE UserID = targetID;
        COMMIT; SET p_json_output = LocalResult(1, 'Đã đổi mật khẩu', JSON_OBJECT('UserID', targetID)); LEAVE main;
    END IF;
    IF targetID > 0 AND NOT EXISTS(SELECT 1 FROM AdminUsers WHERE UserID = targetID AND NOT IsDeleted) THEN
        ROLLBACK; SET p_json_output = LocalResult(-50, 'Tài khoản không tồn tại', NULL); LEAVE main;
    END IF;
    IF (targetID = 0 AND (COALESCE(TRIM(usernameValue), '') = '' OR COALESCE(LocalString(p_json_input, '$.payload.FullName'), '') = '' OR COALESCE(passwordValue, '') = ''))
        OR (usernameValue IS NOT NULL AND (TRIM(usernameValue) = '' OR CHAR_LENGTH(usernameValue) > 100))
        OR (COALESCE(passwordValue, '') <> '' AND passwordValue NOT REGEXP '^[0-9a-fA-F]{32}$') THEN
        ROLLBACK; SET p_json_output = LocalResult(-600, 'Thông tin tài khoản không hợp lệ', NULL); LEAVE main;
    END IF;
    IF EXISTS(SELECT 1 FROM AdminUsers WHERE Username = usernameValue AND UserID <> targetID) THEN
        ROLLBACK; SET p_json_output = LocalResult(-51, 'Tên tài khoản đã tồn tại', NULL); LEAVE main;
    END IF;
    IF targetID > 0 AND JSON_CONTAINS_PATH(p_json_input, 'one', '$.payload.PasswordOld') = 1
        AND NOT EXISTS(SELECT 1 FROM AdminUsers WHERE UserID = targetID AND BINARY PasswordHash = BINARY LocalString(p_json_input, '$.payload.PasswordOld')) THEN
        ROLLBACK; SET p_json_output = LocalResult(-1, 'Mật khẩu cũ không đúng', NULL); LEAVE main;
    END IF;
    IF targetID = 0 THEN
        INSERT INTO AdminUsers(Username, Email, FullName, PasswordHash, IsAdministrator, Status, IsLock, CreatedUser)
        VALUES(usernameValue, COALESCE(LocalString(p_json_input, '$.payload.Email'), ''), LocalString(p_json_input, '$.payload.FullName'), passwordValue,
            COALESCE(LocalFlag(p_json_input, '$.payload.IsAdministrator'), FALSE), COALESCE(LocalFlag(p_json_input, '$.payload.Status'), TRUE),
            COALESCE(LocalFlag(p_json_input, '$.payload.IsLock'), FALSE), COALESCE(LocalString(p_json_input, '$.context.Username'), 'local'));
        SET targetID = LAST_INSERT_ID();
    ELSE
        UPDATE AdminUsers SET Username = COALESCE(usernameValue, Username), Email = COALESCE(LocalString(p_json_input, '$.payload.Email'), Email),
            FullName = COALESCE(LocalString(p_json_input, '$.payload.FullName'), FullName), PasswordHash = COALESCE(NULLIF(passwordValue, ''), PasswordHash),
            IsAdministrator = COALESCE(LocalFlag(p_json_input, '$.payload.IsAdministrator'), IsAdministrator),
            Status = COALESCE(LocalFlag(p_json_input, '$.payload.Status'), Status), IsLock = COALESCE(LocalFlag(p_json_input, '$.payload.IsLock'), IsLock)
        WHERE UserID = targetID;
    END IF;
    IF NOT EXISTS(SELECT 1 FROM AdminUsers WHERE IsAdministrator AND Status AND NOT IsLock AND NOT IsDeleted) THEN
        ROLLBACK; SET p_json_output = LocalResult(-600, 'Phải giữ ít nhất một quản trị viên hoạt động', NULL); LEAVE main;
    END IF;
    COMMIT; SET p_json_output = LocalResult(1, 'Đã lưu tài khoản', JSON_OBJECT('UserID', targetID));
END$$

DROP PROCEDURE IF EXISTS CMS_SP_User_Delete$$
CREATE PROCEDURE CMS_SP_User_Delete(IN p_json_input JSON, OUT p_json_output JSON)
main: BEGIN
    DECLARE targetID INT DEFAULT LocalInt(p_json_input, '$.payload.UserID');
    DECLARE mutexID INT;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK; SET p_json_output = LocalResult(-99, 'Không thể xóa tài khoản local', NULL);
    END;
    START TRANSACTION;
    SELECT ID INTO mutexID FROM LocalAdminMutex WHERE ID = 1 FOR UPDATE;
    IF NOT LocalIsAdmin(p_json_input) THEN
        ROLLBACK; SET p_json_output = LocalResult(-403, 'Không có quyền', NULL); LEAVE main;
    END IF;
    IF NOT EXISTS(SELECT 1 FROM AdminUsers WHERE UserID = targetID AND NOT IsDeleted) THEN
        ROLLBACK; SET p_json_output = LocalResult(-50, 'Tài khoản không tồn tại', NULL); LEAVE main;
    END IF;
    UPDATE AdminUsers SET IsDeleted = TRUE, IsLock = TRUE WHERE UserID = targetID;
    IF NOT EXISTS(SELECT 1 FROM AdminUsers WHERE IsAdministrator AND Status AND NOT IsLock AND NOT IsDeleted) THEN
        ROLLBACK; SET p_json_output = LocalResult(-600, 'Phải giữ ít nhất một quản trị viên hoạt động', NULL); LEAVE main;
    END IF;
    COMMIT; SET p_json_output = LocalResult(1, 'Đã xóa tài khoản', NULL);
END$$
DELIMITER ;
