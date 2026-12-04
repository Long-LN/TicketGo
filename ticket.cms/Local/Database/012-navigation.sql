USE cms_admin_local;
-- Only the existing synthetic roots are renamed. Keep customized names and all grants.
UPDATE AdminFunctions SET FunctionName='Quản trị hệ thống', CssIcon='fas fa-cogs'
WHERE FunctionID=1 AND ParentID IS NULL AND FunctionName='Quản trị local';
UPDATE AdminFunctions SET FunctionName='Quản trị trang chủ', CssIcon='fas fa-home'
WHERE FunctionID=20 AND ParentID IS NULL AND FunctionName='Nội dung local';
INSERT IGNORE INTO AdminFunctions(FunctionID,ParentID,FunctionName,Url,ActionName,OrderNo,CssIcon)
VALUES(2,NULL,'Trang chủ','/Home/Index','LocalHome',0,'fas fa-home');
INSERT IGNORE INTO SchemaVersions(Version,Description)
VALUES(3,'Local landing navigation for supported CMS identity and content modules');
