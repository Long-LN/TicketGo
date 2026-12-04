USE ticket_local;
INSERT IGNORE INTO AboutContent(ContentID,ContentHTML,UpdatedAt,UpdatedBy)
VALUES(1,'<p>Nội dung giới thiệu dùng thử trên máy local.</p>',NOW(6),'local-seed');
INSERT IGNORE INTO StaffMembers(StaffID,FullName,Title,DisplayOrder,Status,CreatedBy)
VALUES(1,'Nhân sự mẫu local','Điều phối',1,'ACTIVE','local-seed'),(2,'Nhân sự mẫu ẩn','Nội dung chưa công bố',2,'HIDDEN','local-seed');
INSERT IGNORE INTO Sponsors(SponsorID,SponsorName,DisplayOrder,Status,CreatedBy)
VALUES(1,'Nhà tài trợ mẫu local',1,'ACTIVE','local-seed'),(2,'Nhà tài trợ mẫu ẩn',2,'HIDDEN','local-seed');
INSERT IGNORE INTO SitePartners(PartnerID,PartnerName,WebsiteUrl,DisplayOrder,Status,CreatedBy)
VALUES(1,'Đối tác hiển thị local','/about',1,'ACTIVE','local-seed'),(2,'Đối tác hiển thị ẩn','/about',2,'HIDDEN','local-seed');
INSERT IGNORE INTO BusinessSectors(SectorId,Position,Title,Description,LinkCta,Status,CreatedBy)
VALUES(1,1,'Lĩnh vực mẫu local','Dữ liệu giả phục vụ phát triển','/about','ACTIVE','local-seed'),(2,2,'Lĩnh vực mẫu ẩn','Chưa công bố','/about','HIDDEN','local-seed');
INSERT IGNORE INTO SiteCapabilities(CapabilityId,Position,Title,Description,LinkCta,Status,CreatedBy)
VALUES(1,1,'Năng lực mẫu local','Dữ liệu giả phục vụ phát triển','/about','ACTIVE','local-seed'),(2,2,'Năng lực mẫu ẩn','Chưa công bố','/about','HIDDEN','local-seed');
INSERT IGNORE INTO SiteServices(ServiceId,Position,Title,Description,Content,DetailContent,HasRegister,ActionType,Status,CreatedBy)
VALUES(1,1,'Dịch vụ mẫu local','Tư vấn mẫu','Nội dung local','<p>Chi tiết dịch vụ mẫu.</p>',TRUE,'CONSULT_FORM','ACTIVE','local-seed'),
    (2,2,'Dịch vụ mẫu ẩn','Chưa công bố','Nội dung local','<p>Chưa công bố.</p>',FALSE,'LINK_URL','HIDDEN','local-seed');
INSERT IGNORE INTO BannerCategories(CategoryID,CategoryCode,CategoryName,DisplayOrder)
VALUES(1,'HOME','Trang chủ',1),(2,'ABOUT','Về chúng tôi',2),(3,'ART_PRODUCTS','Sản phẩm nghệ thuật',3),(4,'SERVICES','Dịch vụ',4),(5,'NEWS','Tin tức',5);
INSERT IGNORE INTO Banners(BannerID,CategoryID,BannerName,Title,BannerType,Position,ImageUrl,RedirectUrl,Status,CreatedBy)
VALUES(1,1,'Banner mẫu local','Nội dung mẫu','IMAGE',1,'http://localhost:9100/ticket-local/Ticket/Banner/local-placeholder.png','/about','ACTIVE','local-seed'),
    (2,1,'Banner mẫu ẩn','Chưa công bố','IMAGE',2,'http://localhost:9100/ticket-local/Ticket/Banner/local-placeholder.png','/about','HIDDEN','local-seed');
INSERT IGNORE INTO NewsCategories(CategoryID,CategoryName,Slug,SubTags,IsProtect,CreatedBy)
VALUES(1,'Tin tức','tin-tuc','Local',TRUE,'local-seed'),(2,'Danh mục local','danh-muc-local','Local',FALSE,'local-seed');
INSERT IGNORE INTO NewsArticles(ArticleID,CategoryID,SubTag,Title,Description,ContentHTML,PublishedAt,Slug,Status,CreatedBy)
VALUES(1,1,'Local','Bài viết mẫu local','Dữ liệu giả','<p>Bài viết chỉ dùng trên máy local.</p>',NOW()-INTERVAL 1 DAY,'bai-viet-mau-local','ACTIVE','local-seed'),
    (2,1,'Local','Bài viết ẩn local','Chưa công bố','<p>Bài viết ẩn.</p>',NOW()-INTERVAL 1 DAY,'bai-viet-an-local','HIDDEN','local-seed'),
    (3,1,'Local','Bài viết tương lai local','Chưa tới ngày xuất bản','<p>Bài viết tương lai.</p>',NOW()+INTERVAL 100 YEAR,'bai-viet-tuong-lai-local','ACTIVE','local-seed');
INSERT IGNORE INTO Contacts(ContactID,ContactType,Representative,Phone,Fax,Email,Address,LinkGMap,UpdatedBy)
VALUES(1,'GENERAL','Đầu mối local','0000000000','','contact@example.invalid','Địa chỉ giả local','/contact','local-seed');
INSERT IGNORE INTO SchemaVersions(Version,Description) VALUES(2,'P1 content modules: 74 procedures; conflicts and global search deferred');
