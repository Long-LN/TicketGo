USE cms_admin_local;
START TRANSACTION;
INSERT INTO AdminFunctions(FunctionID,ParentID,FunctionName,Url,ActionName,OrderNo,CssIcon)
VALUES(53,50,'Khách hàng','/User/UserManager','UserManager',5,'fas fa-users');
INSERT INTO SchemaVersions(Version,Description) VALUES(7,'Local operations customer navigation; no grants changed');
COMMIT;
