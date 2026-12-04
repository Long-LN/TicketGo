USE cms_admin_local;
START TRANSACTION;
INSERT INTO AdminFunctions(ParentID,FunctionName,Url,ActionName,OrderNo,CssIcon)
SELECT ParentID,'Ưu đãi','/Voucher/VoucherManagement','VoucherManagement',7,'fas fa-tags'
FROM AdminFunctions WHERE ActionName='TicketManager' AND IsActive;
INSERT INTO SchemaVersions(Version,Description) VALUES(9,'Local voucher navigation; existing grants unchanged');
COMMIT;
