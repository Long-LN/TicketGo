USE cms_admin_local;
DELIMITER $$
DROP FUNCTION IF EXISTS LocalString$$
CREATE FUNCTION LocalString(document JSON, jsonPath VARCHAR(200)) RETURNS TEXT DETERMINISTIC NO SQL
BEGIN
    IF JSON_TYPE(JSON_EXTRACT(document, jsonPath)) = 'NULL' THEN
        RETURN NULL;
    END IF;
    RETURN JSON_UNQUOTE(JSON_EXTRACT(document, jsonPath));
END$$
DROP FUNCTION IF EXISTS LocalInt$$
CREATE FUNCTION LocalInt(document JSON, jsonPath VARCHAR(200)) RETURNS BIGINT DETERMINISTIC NO SQL
BEGIN
    DECLARE fieldValue TEXT DEFAULT LocalString(document, jsonPath);
    IF fieldValue IS NULL OR fieldValue NOT REGEXP '^-?[0-9]{1,18}$' THEN
        RETURN NULL;
    END IF;
    RETURN CAST(fieldValue AS SIGNED);
END$$
DROP FUNCTION IF EXISTS LocalFlag$$
CREATE FUNCTION LocalFlag(document JSON, jsonPath VARCHAR(200)) RETURNS BOOLEAN DETERMINISTIC NO SQL
BEGIN
    RETURN CASE LocalString(document, jsonPath) WHEN 'true' THEN TRUE WHEN '1' THEN TRUE WHEN 'false' THEN FALSE WHEN '0' THEN FALSE ELSE NULL END;
END$$
DROP FUNCTION IF EXISTS LocalDate$$
CREATE FUNCTION LocalDate(document JSON, jsonPath VARCHAR(200)) RETURNS DATETIME(6) DETERMINISTIC NO SQL
BEGIN
    RETURN CAST(REPLACE(REPLACE(LocalString(document, jsonPath), 'T', ' '), 'Z', '') AS DATETIME(6));
END$$
DROP FUNCTION IF EXISTS LocalResult$$
CREATE FUNCTION LocalResult(responseCode INT, description TEXT, resultData JSON) RETURNS JSON DETERMINISTIC NO SQL
BEGIN
    RETURN JSON_OBJECT('ErrorCode', IF(responseCode = 1, '0', CONCAT('LOCAL_', responseCode)),
        'Description', description, 'ResponseCode', responseCode, 'Data', resultData, 'RawJson', '');
END$$
DROP FUNCTION IF EXISTS LocalIsAdmin$$
CREATE FUNCTION LocalIsAdmin(document JSON) RETURNS BOOLEAN READS SQL DATA
BEGIN
    RETURN EXISTS(SELECT 1 FROM AdminUsers WHERE UserID = LocalInt(document, '$.context.UserID')
        AND IsAdministrator = TRUE AND Status = TRUE AND IsLock = FALSE AND IsDeleted = FALSE);
END$$
DROP FUNCTION IF EXISTS LocalCanRead$$
CREATE FUNCTION LocalCanRead(document JSON, actionValue VARCHAR(150)) RETURNS BOOLEAN READS SQL DATA
BEGIN
    RETURN EXISTS(SELECT 1 FROM AdminUsers users
        WHERE users.UserID = LocalInt(document, '$.context.UserID') AND users.Status AND NOT users.IsLock AND NOT users.IsDeleted
        AND (users.IsAdministrator OR EXISTS(SELECT 1 FROM AdminUserFunctionRights rights
            JOIN AdminFunctions functions ON functions.FunctionID = rights.FunctionID
            WHERE rights.UserID = users.UserID AND rights.IsGrant AND rights.IsRead AND functions.IsActive AND functions.ActionName = actionValue)));
END$$
DELIMITER ;

CREATE OR REPLACE VIEW LocalUserJson AS
SELECT UserID, JSON_OBJECT('user_id', UserID, 'username', Username, 'email', Email, 'full_name', FullName,
    'password', '', 'is_administrator', CAST(IF(IsAdministrator, 'true', 'false') AS JSON),
    'created_time', DATE_FORMAT(CreatedTime, '%Y-%m-%dT%H:%i:%s.%f'), 'created_user', CreatedUser,
    'status', CAST(IF(Status, 'true', 'false') AS JSON), 'is_lock', CAST(IF(IsLock, 'true', 'false') AS JSON)) AS Document
FROM AdminUsers WHERE NOT IsDeleted;

CREATE OR REPLACE VIEW LocalFunctionJson AS
SELECT functions.FunctionID, JSON_OBJECT('function_id', functions.FunctionID, 'function_name', functions.FunctionName,
    'url', functions.Url, 'is_display', CAST(IF(functions.IsDisplay, 'true', 'false') AS JSON),
    'new_status', CAST(IF(functions.NewStatus, 'true', 'false') AS JSON), 'is_active', CAST(IF(functions.IsActive, 'true', 'false') AS JSON),
    'created_time', DATE_FORMAT(functions.CreatedTime, '%Y-%m-%dT%H:%i:%s.%f'), 'parent_id', COALESCE(functions.ParentID, 0),
    'father_name', COALESCE(parent.FunctionName, ''), 'parent_name', COALESCE(parent.FunctionName, ''),
    'order_no', functions.OrderNo, 'css_icon', functions.CssIcon, 'counter', 0,
    'is_report', CAST(IF(functions.IsReport, 'true', 'false') AS JSON), 'action_name', COALESCE(functions.ActionName, '')) AS Document
FROM AdminFunctions functions LEFT JOIN AdminFunctions parent ON parent.FunctionID = functions.ParentID;

-- Rights are returned per function; an admin gets effective rights on active functions.
CREATE OR REPLACE VIEW LocalRightsJson AS
SELECT users.UserID, functions.FunctionID, (rights.UserID IS NOT NULL) AS IsAssigned,
    (users.Status AND NOT users.IsLock AND NOT users.IsDeleted AND functions.IsActive
        AND (users.IsAdministrator OR (COALESCE(rights.IsGrant, FALSE) AND COALESCE(rights.IsRead, FALSE)))) AS HasAccess,
    JSON_OBJECT('user_id', users.UserID, 'user_name', users.Username, 'username', users.Username,
        'function_id', functions.FunctionID, 'function_name', functions.FunctionName, 'action_name', COALESCE(functions.ActionName, ''),
        'father_id', COALESCE(functions.ParentID, 0), 'father_name', COALESCE(parent.FunctionName, ''),
        'is_allowed', CAST(IF(users.Status AND NOT users.IsLock AND NOT users.IsDeleted AND functions.IsActive
            AND (users.IsAdministrator OR (COALESCE(rights.IsGrant, FALSE) AND COALESCE(rights.IsRead, FALSE))), 'true', 'false') AS JSON),
        'is_grant', CAST(IF(users.Status AND NOT users.IsLock AND NOT users.IsDeleted AND functions.IsActive
            AND (users.IsAdministrator OR (COALESCE(rights.IsGrant, FALSE) AND COALESCE(rights.IsRead, FALSE))), 'true', 'false') AS JSON),
        'is_read', CAST(IF(users.Status AND NOT users.IsLock AND NOT users.IsDeleted AND functions.IsActive
            AND (users.IsAdministrator OR (COALESCE(rights.IsGrant, FALSE) AND COALESCE(rights.IsRead, FALSE))), 'true', 'false') AS JSON),
        'is_insert', CAST(IF(users.IsAdministrator OR COALESCE(rights.IsInsert, FALSE), 'true', 'false') AS JSON),
        'is_update', CAST(IF(users.IsAdministrator OR COALESCE(rights.IsUpdate, FALSE), 'true', 'false') AS JSON),
        'is_delete', CAST(IF(users.IsAdministrator OR COALESCE(rights.IsDelete, FALSE), 'true', 'false') AS JSON),
        'is_assigned', CAST(IF(rights.UserID IS NOT NULL OR users.IsAdministrator, 'true', 'false') AS JSON),
        'created_user_id', COALESCE(rights.CreatedUserID, 0)) AS Document
FROM AdminUsers users CROSS JOIN AdminFunctions functions
LEFT JOIN AdminFunctions parent ON parent.FunctionID = functions.ParentID
LEFT JOIN AdminUserFunctionRights rights ON rights.UserID = users.UserID AND rights.FunctionID = functions.FunctionID
WHERE NOT users.IsDeleted;
