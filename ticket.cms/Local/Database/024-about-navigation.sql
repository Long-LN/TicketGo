-- DEC-A15: apply this migration alone after instance, menu and version collision checks.
USE cms_admin_local;
START TRANSACTION;
INSERT INTO AdminFunctions(FunctionID,ParentID,FunctionName,Url,ActionName,OrderNo,CssIcon)
VALUES(29,20,'Giới thiệu','/About/AboutManage','AboutManage',9,'fa fa-info-circle');
INSERT INTO SchemaVersions(Version,Description)
VALUES(6,'Separate local About menu; existing staff grants preserved');
COMMIT;
