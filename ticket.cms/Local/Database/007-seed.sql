USE cms_admin_local;
-- Password hashes are supplied by the local bootstrap, never checked into source.
-- First install only: repeating migration does not overwrite changed credentials/permissions.
INSERT IGNORE INTO AdminUsers(UserID, Username, Email, FullName, PasswordHash, IsAdministrator, Status, IsLock)
VALUES (1, COALESCE(@local_admin_username, 'local.admin'), 'admin@example.invalid', 'Quản trị viên local', @local_admin_hash, TRUE, TRUE, FALSE),
    (2, 'local.staff', 'staff@example.invalid', 'Nhân viên local', @local_staff_hash, FALSE, TRUE, FALSE),
    (3, 'local.locked', 'locked@example.invalid', 'Tài khoản khóa local', @local_staff_hash, FALSE, TRUE, TRUE);
INSERT IGNORE INTO AdminGroups(GroupID, GroupName) VALUES(1, 'Nhóm phát triển local');
INSERT IGNORE INTO AdminFunctions(FunctionID, ParentID, FunctionName, Url, ActionName, OrderNo, CssIcon)
VALUES(1, NULL, 'Quản trị local', '', NULL, 1, 'fa fa-cog');
INSERT IGNORE INTO AdminFunctions(FunctionID, ParentID, FunctionName, Url, ActionName, OrderNo, CssIcon)
VALUES(10, 1, 'Chức năng', '/Home/ManagerFunction', 'ManagerFunction', 1, 'fa fa-list'),
    (11, 1, 'Tài khoản', '/Home/ManagerUser', 'ManagerUser', 2, 'fa fa-user'),
    (12, 1, 'Nhật ký', '/Home/ManagerUserLog', 'ManagerUserLog', 3, 'fa fa-history'),
    (13, 1, 'Lỗi', '/Home/ManagerErrorLog', 'ManagerErrorLog', 4, 'fa fa-warning');
INSERT IGNORE INTO AdminUserFunctionRights(UserID, FunctionID, IsGrant, IsRead, IsInsert, IsUpdate, IsDelete, CreatedUserID)
VALUES(2, 1, TRUE, TRUE, FALSE, FALSE, FALSE, 1), (2, 12, TRUE, TRUE, FALSE, FALSE, FALSE, 1);
INSERT IGNORE INTO SchemaVersions(Version, Description) VALUES(1, 'P0 local CMS identity, functions, rights and logs');
INSERT IGNORE INTO ticket_local.SchemaVersions(Version, Description) VALUES(1, 'P0 reserved local business schema');
