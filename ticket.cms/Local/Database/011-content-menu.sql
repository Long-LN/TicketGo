USE cms_admin_local;
INSERT IGNORE INTO AdminFunctions(FunctionID,ParentID,FunctionName,Url,ActionName,OrderNo,CssIcon)
VALUES(20,NULL,'Nội dung local','',NULL,2,'fa fa-file');
INSERT IGNORE INTO AdminFunctions(FunctionID,ParentID,FunctionName,Url,ActionName,OrderNo,CssIcon)
VALUES(21,20,'Banner','/SystemManage/BannerManage','BannerManage',1,'fa fa-picture-o'),
    (22,20,'Nhân sự và đối tác','/SystemManage/StaffSponsorManage','StaffSponsorManage',2,'fa fa-users'),
    (23,20,'Lĩnh vực hoạt động','/BusinessSector/BusinessSectorManage','BusinessSectorManage',3,'fa fa-list'),
    (24,20,'Năng lực','/SystemManage/CapabilityManage','CapabilityManage',4,'fa fa-certificate'),
    (25,20,'Dịch vụ','/SiteService/SiteServiceManage','SiteServiceManage',5,'fa fa-list'),
    (26,20,'Danh mục bài viết','/SystemManage/NewsCategoryManage','NewsCategoryManage',6,'fa fa-list'),
    (27,20,'Bài viết','/SystemManage/NewsManage','NewsManage',7,'fa fa-newspaper-o'),
    (28,20,'Yêu cầu liên hệ','/SystemManage/ContactSubmissionManage','ContactSubmissionManage',8,'fa fa-envelope');
INSERT IGNORE INTO SchemaVersions(Version,Description) VALUES(2,'P1 content menus; no non-admin grants added');
