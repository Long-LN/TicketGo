USE cms_admin_local;
INSERT IGNORE INTO AdminFunctions(FunctionID,ParentID,FunctionName,Url,ActionName,OrderNo,CssIcon)
VALUES(40,NULL,'Hệ thống','',NULL,1,'fas fa-cog'),(41,40,'Địa điểm biểu diễn','/Venue/VenueManager','VenueManager',1,'fas fa-map-marker-alt'),(42,40,'Rạp và sơ đồ ghế','/SystemManage/HallManage','HallManage',2,'fas fa-th');
INSERT IGNORE INTO AdminFunctions(FunctionID,ParentID,FunctionName,Url,ActionName,OrderNo,CssIcon)
VALUES(50,NULL,'Vận hành','',NULL,2,'fas fa-running'),(51,50,'Show diễn','/Show/ShowManager','ShowManager',1,'fas fa-theater-masks'),(52,50,'Lịch diễn','/Schedule/ScheduleManager','ScheduleManager',2,'fas fa-calendar');
UPDATE AdminFunctions SET OrderNo=3 WHERE FunctionID=1 AND ParentID IS NULL AND FunctionName='Quản trị hệ thống';
UPDATE AdminFunctions SET OrderNo=4 WHERE FunctionID=20 AND ParentID IS NULL AND FunctionName='Quản trị trang chủ';
INSERT IGNORE INTO SchemaVersions VALUES(4,'P2 local performance menus; no non-admin grants added',NOW());
