USE cms_admin_local;
START TRANSACTION;
INSERT INTO AdminFunctions(FunctionID,ParentID,FunctionName,Url,ActionName,OrderNo,CssIcon)
VALUES(54,50,'Đơn và vé','/Ticket/TicketManager','TicketManager',6,'fas fa-ticket-alt');
INSERT INTO SchemaVersions(Version,Description) VALUES(8,'Local operations order ticket navigation; no grants changed');
COMMIT;
