USE ticket_local;
-- Synthetic development data only; repeated execution preserves user edits.
INSERT IGNORE INTO Countries VALUES(1,'Việt Nam','VN');
INSERT IGNORE INTO Provinces VALUES(1,1,'Địa phương mẫu local');
INSERT IGNORE INTO Wards VALUES(1,1,'Phường mẫu local');
INSERT IGNORE INTO Venues(VenueID,VenueName,VenueAddr,ProvinceId,Status,CreatedBy)
VALUES(1,'Địa điểm biểu diễn mẫu local','Địa chỉ thử nghiệm trên máy',1,'ACTIVE','local-seed');
INSERT IGNORE INTO Halls(HallId,VenueId,HallName,Capacity,Scale,Status,CreatedBy)
VALUES(1,1,'Khán phòng A local',20,'20 ghế','IN_USE','local-seed'),(2,1,'Khán phòng B local',20,'20 ghế','UNUSED','local-seed');
INSERT IGNORE INTO Items(ItemID,ItemCode,ItemName) VALUES(1,'TCK_H1_VIP','VIP rạp A'),(2,'TCK_H1_STANDARD','Thường rạp A'),(3,'TCK_H2_VIP','VIP rạp B'),(4,'TCK_H2_STANDARD','Thường rạp B');
INSERT IGNORE INTO HallSeatType(HallSeatTypeId,HallId,SeatTypeName,DefaultPrice,Color,SortOrder,ItemID)
VALUES(1,1,'VIP',250000,'#E50914',1,1),(2,1,'STANDARD',150000,'#0080FF',2,2),(3,2,'VIP',250000,'#E50914',1,3),(4,2,'STANDARD',150000,'#0080FF',2,4);
INSERT IGNORE INTO SeatMap(SeatID,HallId,HallSeatTypeId,RowName,SeatNumber,SeatName,GridRow,GridColumn,Pos_X,Pos_Y,Width,Height)
SELECT (h.HallId-1)*20+n.ID,h.HallId,IF(n.ID<=10,(h.HallId-1)*2+1,(h.HallId-1)*2+2),IF(n.ID<=10,'A','B'),MOD(n.ID-1,10)+1,CONCAT(IF(n.ID<=10,'A','B'),MOD(n.ID-1,10)+1),IF(n.ID<=10,1,2),MOD(n.ID-1,10)+1,20+MOD(n.ID-1,10)*30,IF(n.ID<=10,40,80),20,20
FROM Halls h CROSS JOIN JSON_TABLE('[1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,20]','$[*]' COLUMNS(ID INT PATH '$')) n WHERE h.HallId IN (1,2);
INSERT IGNORE INTO ShowCategories(CategoryID,CategoryName,Description)
VALUES(1,'Biểu diễn nghệ thuật','Danh mục theo source CMS'),(2,'Xiếc','Danh mục theo source CMS'),(3,'Nhạc kịch','Danh mục theo source CMS'),(4,'Kịch nói','Danh mục theo source CMS'),(5,'Ca múa nhạc thiếu nhi','Danh mục theo source CMS'),(6,'Nghệ thuật truyền thống','Danh mục theo source CMS');
INSERT IGNORE INTO Shows(ShowID,ShowCode,ShowName,SubTitle,ShowType,TargetAudience,ShortDescription,Description,AvatarUrl,PosterUrl,Status,CreatedBy)
VALUES(1,'LOCAL_SHOW_001','Chương trình biểu diễn mẫu local','Dữ liệu thử nghiệm','1','Mọi lứa tuổi','Chương trình mẫu trên máy','<p>Nội dung mẫu local.</p>','http://localhost:9100/ticket-local/Ticket/Banner/local-placeholder.png','http://localhost:9100/ticket-local/Ticket/Banner/local-placeholder.png','READY','local-seed'),
(2,'LOCAL_SHOW_DRAFT','Chương trình nháp local',NULL,NULL,NULL,NULL,NULL,NULL,NULL,'DRAFT','local-seed');
INSERT IGNORE INTO ShowCategoryMapping VALUES(1,1),(2,2);
INSERT IGNORE INTO ShowGallery( GalleryID,ShowID,ImageUrl,SortOrder) VALUES(1,1,'http://localhost:9100/ticket-local/Ticket/Banner/local-placeholder.png',1);
INSERT IGNORE INTO ShowSchedules(ScheduleId,ShowID,HallId,StartTime,EndTime,OpenSaleTime,CloseSaleTime,CheckInTime,CheckInEndTime,Duration,Status,CreatedBy)
VALUES(1,1,1,DATE_ADD(CURRENT_DATE,INTERVAL 7 DAY)+INTERVAL 19 HOUR,DATE_ADD(CURRENT_DATE,INTERVAL 7 DAY)+INTERVAL 21 HOUR,NOW()-INTERVAL 1 DAY,DATE_ADD(CURRENT_DATE,INTERVAL 7 DAY)+INTERVAL 19 HOUR,DATE_ADD(CURRENT_DATE,INTERVAL 7 DAY)+INTERVAL 18 HOUR,DATE_ADD(CURRENT_DATE,INTERVAL 7 DAY)+INTERVAL 20 HOUR,120,'OPEN_SALE','local-seed');
INSERT IGNORE INTO SchedulePrices(ScheduleId,ItemID,Price) SELECT 1,ItemID,DefaultPrice FROM HallSeatType WHERE HallId=1 AND NOT IsDeleted;
INSERT IGNORE INTO ShowSeats(ScheduleId,SeatID) SELECT 1,SeatID FROM SeatMap WHERE HallId=1 AND NOT IsDeleted;
INSERT IGNORE INTO SchemaVersions VALUES(3,'P2 local venues, halls, seats, shows and schedules',NOW());
