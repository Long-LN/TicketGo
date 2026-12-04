USE cms_admin_local;
DELIMITER $$
DROP PROCEDURE IF EXISTS SP_UserLogs_Insert$$
CREATE PROCEDURE SP_UserLogs_Insert(IN _UserID INT, IN _FunctionID INT, IN _FunctionName VARCHAR(255),
    IN _Description TEXT, IN _LogType INT, IN _ClientIP VARCHAR(64), OUT _ResponseCode INT)
main: BEGIN
    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        SET _ResponseCode = -6699;
    END;
    IF NOT EXISTS(SELECT 1 FROM AdminUsers WHERE UserID = _UserID AND Status AND NOT IsLock AND NOT IsDeleted) THEN
        SET _ResponseCode = -50; LEAVE main;
    END IF;
    INSERT INTO AdminUserLogs(UserID, FunctionID, FunctionName, Description, LogType, ClientIP)
    VALUES(_UserID, COALESCE(_FunctionID, 0), COALESCE(_FunctionName, ''), COALESCE(_Description, ''), COALESCE(_LogType, 0), COALESCE(_ClientIP, ''));
    SET _ResponseCode = 1;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_UserLogs_GetList$$
CREATE PROCEDURE CMS_SP_UserLogs_GetList(IN p_json_input JSON, OUT p_json_output JSON)
main: BEGIN
    DECLARE fromValue DATETIME(6) DEFAULT LocalDate(p_json_input, '$.payload.FromDate');
    DECLARE toValue DATETIME(6) DEFAULT LocalDate(p_json_input, '$.payload.ToDate');
    DECLARE pageIndex INT DEFAULT COALESCE(LocalInt(p_json_input, '$.payload.PageIndex'), 1);
    DECLARE pageSize INT DEFAULT COALESCE(LocalInt(p_json_input, '$.payload.PageSize'), 20);
    DECLARE skipRows BIGINT;
    DECLARE totalRows INT;
    DECLARE resultData JSON;
    IF NOT LocalCanRead(p_json_input, 'ManagerUserLog') THEN
        SET p_json_output = LocalResult(-403, 'Không có quyền', NULL); LEAVE main;
    END IF;
    IF pageIndex < 1 OR pageSize < 1 OR pageSize > 100000 OR pageIndex > 100000 OR (fromValue IS NOT NULL AND toValue IS NOT NULL AND fromValue > toValue) THEN
        SET p_json_output = LocalResult(-600, 'Bộ lọc không hợp lệ', NULL); LEAVE main;
    END IF;
    SET skipRows = (CAST(pageIndex AS SIGNED) - 1) * pageSize;
    SELECT COUNT(*) INTO totalRows FROM AdminUserLogs logs
    WHERE (fromValue IS NULL OR logs.CreatedTime >= fromValue) AND (toValue IS NULL OR logs.CreatedTime <= toValue)
        AND (LocalInt(p_json_input, '$.payload.UserID') IS NULL OR logs.UserID = LocalInt(p_json_input, '$.payload.UserID'))
        AND (LocalInt(p_json_input, '$.payload.FunctionID') IS NULL OR logs.FunctionID = LocalInt(p_json_input, '$.payload.FunctionID'))
        AND (COALESCE(LocalString(p_json_input, '$.payload.Keyword'), '') = '' OR logs.Description LIKE CONCAT('%', LocalString(p_json_input, '$.payload.Keyword'), '%'));
    SELECT COALESCE(JSON_ARRAYAGG(page.Document), JSON_ARRAY()) INTO resultData FROM
    (SELECT JSON_OBJECT('log_id', logs.LogID, 'user_id', logs.UserID, 'function_id', logs.FunctionID,
        'created_time', DATE_FORMAT(logs.CreatedTime, '%Y-%m-%dT%H:%i:%s.%f'), 'description', logs.Description, 'log_type', logs.LogType,
        'full_name', COALESCE(users.FullName, ''), 'function_name', logs.FunctionName, 'client_ip', logs.ClientIP, 'username', COALESCE(users.Username, '')) AS Document
        FROM AdminUserLogs logs LEFT JOIN AdminUsers users ON users.UserID = logs.UserID
        WHERE (fromValue IS NULL OR logs.CreatedTime >= fromValue) AND (toValue IS NULL OR logs.CreatedTime <= toValue)
        AND (LocalInt(p_json_input, '$.payload.UserID') IS NULL OR logs.UserID = LocalInt(p_json_input, '$.payload.UserID'))
        AND (LocalInt(p_json_input, '$.payload.FunctionID') IS NULL OR logs.FunctionID = LocalInt(p_json_input, '$.payload.FunctionID'))
        AND (COALESCE(LocalString(p_json_input, '$.payload.Keyword'), '') = '' OR logs.Description LIKE CONCAT('%', LocalString(p_json_input, '$.payload.Keyword'), '%'))
        ORDER BY logs.CreatedTime DESC, logs.LogID DESC LIMIT pageSize OFFSET skipRows) page;
    SET p_json_output = LocalResult(1, 'Thành công', JSON_OBJECT('Items', resultData, 'PageSize', pageSize, 'PageIndex', pageIndex, 'TotalRecords', totalRows));
END$$

DROP PROCEDURE IF EXISTS CMS_SP_UserLogs_Delete$$
CREATE PROCEDURE CMS_SP_UserLogs_Delete(IN p_json_input JSON, OUT p_json_output JSON)
main: BEGIN
    DECLARE fromValue DATETIME(6) DEFAULT LocalDate(p_json_input, '$.payload.FromDate');
    DECLARE toValue DATETIME(6) DEFAULT LocalDate(p_json_input, '$.payload.ToDate');
    IF NOT LocalIsAdmin(p_json_input) THEN
        SET p_json_output = LocalResult(-403, 'Không có quyền', NULL); LEAVE main;
    END IF;
    IF fromValue IS NULL OR toValue IS NULL OR fromValue > toValue THEN
        SET p_json_output = LocalResult(-600, 'Phải chỉ định khoảng thời gian hợp lệ', NULL); LEAVE main;
    END IF;
    DELETE FROM AdminUserLogs WHERE CreatedTime >= fromValue AND CreatedTime <= toValue
        AND (LocalInt(p_json_input, '$.payload.UserID') IS NULL OR UserID = LocalInt(p_json_input, '$.payload.UserID'))
        AND (LocalInt(p_json_input, '$.payload.FunctionID') IS NULL OR FunctionID = LocalInt(p_json_input, '$.payload.FunctionID'));
    SET p_json_output = LocalResult(1, 'Đã xóa nhật ký trong khoảng chỉ định', NULL);
END$$

DROP PROCEDURE IF EXISTS CMS_SP_ErrorLog_GetList$$
CREATE PROCEDURE CMS_SP_ErrorLog_GetList(IN p_json_input JSON, OUT p_json_output JSON)
main: BEGIN
    DECLARE fromValue DATETIME(6) DEFAULT LocalDate(p_json_input, '$.payload.FromDate');
    DECLARE toValue DATETIME(6) DEFAULT LocalDate(p_json_input, '$.payload.ToDate');
    DECLARE pageIndex INT DEFAULT COALESCE(LocalInt(p_json_input, '$.payload.PageIndex'), 1);
    DECLARE pageSize INT DEFAULT COALESCE(LocalInt(p_json_input, '$.payload.PageSize'), 20);
    DECLARE skipRows BIGINT;
    DECLARE totalRows INT;
    DECLARE resultData JSON;
    IF NOT LocalCanRead(p_json_input, 'ManagerErrorLog') THEN
        SET p_json_output = LocalResult(-403, 'Không có quyền', NULL); LEAVE main;
    END IF;
    IF pageIndex < 1 OR pageSize < 1 OR pageSize > 100000 OR pageIndex > 100000 OR (fromValue IS NOT NULL AND toValue IS NOT NULL AND fromValue > toValue) THEN
        SET p_json_output = LocalResult(-600, 'Bộ lọc không hợp lệ', NULL); LEAVE main;
    END IF;
    SET skipRows = (CAST(pageIndex AS SIGNED) - 1) * pageSize;
    SELECT COUNT(*) INTO totalRows FROM AdminErrorLogs WHERE (fromValue IS NULL OR CreatedAt >= fromValue) AND (toValue IS NULL OR CreatedAt <= toValue)
        AND (COALESCE(LocalString(p_json_input, '$.payload.Keyword'), '') = '' OR ErrorMessage LIKE CONCAT('%', LocalString(p_json_input, '$.payload.Keyword'), '%'));
    SELECT COALESCE(JSON_ARRAYAGG(page.Document), JSON_ARRAY()) INTO resultData FROM
    (SELECT JSON_OBJECT('id', ErrorLogID, 'error_log_id', ErrorLogID, 'created_at', DATE_FORMAT(CreatedAt, '%Y-%m-%dT%H:%i:%s.%f'),
        'error_time', DATE_FORMAT(CreatedAt, '%Y-%m-%dT%H:%i:%s.%f'), 'user_name', UserName, 'trace_id', TraceID, 'host_name', 'local',
        'sql_state', SqlStateCode, 'error_code', ErrorCode, 'error_number', 0, 'error_severity', 0, 'error_state', 0,
        'procedure_name', ProcedureName, 'error_procedure', ProcedureName, 'error_line', 0, 'error_message', ErrorMessage, 'counter', totalRows, 'input_payload', NULL) AS Document
        FROM AdminErrorLogs WHERE (fromValue IS NULL OR CreatedAt >= fromValue) AND (toValue IS NULL OR CreatedAt <= toValue)
        AND (COALESCE(LocalString(p_json_input, '$.payload.Keyword'), '') = '' OR ErrorMessage LIKE CONCAT('%', LocalString(p_json_input, '$.payload.Keyword'), '%'))
        ORDER BY CreatedAt DESC, ErrorLogID DESC LIMIT pageSize OFFSET skipRows) page;
    SET p_json_output = LocalResult(1, 'Thành công', JSON_OBJECT('Items', resultData, 'PageSize', pageSize, 'PageIndex', pageIndex, 'TotalRecords', totalRows));
END$$

DROP PROCEDURE IF EXISTS CMS_SP_ErrorLog_Delete$$
CREATE PROCEDURE CMS_SP_ErrorLog_Delete(IN p_json_input JSON, OUT p_json_output JSON)
main: BEGIN
    DECLARE fromValue DATETIME(6) DEFAULT LocalDate(p_json_input, '$.payload.FromDate');
    DECLARE toValue DATETIME(6) DEFAULT LocalDate(p_json_input, '$.payload.ToDate');
    IF NOT LocalIsAdmin(p_json_input) THEN
        SET p_json_output = LocalResult(-403, 'Không có quyền', NULL); LEAVE main;
    END IF;
    IF fromValue IS NULL OR toValue IS NULL OR fromValue > toValue THEN
        SET p_json_output = LocalResult(-600, 'Phải chỉ định khoảng thời gian hợp lệ', NULL); LEAVE main;
    END IF;
    DELETE FROM AdminErrorLogs WHERE CreatedAt >= fromValue AND CreatedAt <= toValue;
    SET p_json_output = LocalResult(1, 'Đã xóa nhật ký lỗi trong khoảng chỉ định', NULL);
END$$
DELIMITER ;
