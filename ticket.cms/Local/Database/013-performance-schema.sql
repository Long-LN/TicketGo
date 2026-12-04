USE ticket_local;
CREATE TABLE IF NOT EXISTS LocalOperationsAudit(
 AuditId BIGINT AUTO_INCREMENT PRIMARY KEY,EntityType VARCHAR(30) NOT NULL,EntityId BIGINT NOT NULL,
 ActionName VARCHAR(40) NOT NULL,Actor VARCHAR(50) NOT NULL,Reason VARCHAR(500) NULL,
 Details JSON NULL,CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
 KEY IX_LocalOperationsAudit_Entity(EntityType,EntityId,AuditId)) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS LocalP2Mutex(ID INT PRIMARY KEY) ENGINE=InnoDB;
INSERT IGNORE INTO LocalP2Mutex VALUES(1);
CREATE TABLE IF NOT EXISTS LocalP2ProcedureErrors(ErrorID BIGINT AUTO_INCREMENT PRIMARY KEY,RoutineName VARCHAR(100) NOT NULL,ErrorNumber INT NOT NULL,SqlStateCode CHAR(5) NOT NULL,CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS Countries(CountryID INT PRIMARY KEY,CountryName VARCHAR(100) NOT NULL,CountryCode VARCHAR(10) NOT NULL) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS Provinces(ProvinceID INT PRIMARY KEY,CountryID INT NOT NULL,ProvinceName VARCHAR(100) NOT NULL,FOREIGN KEY(CountryID) REFERENCES Countries(CountryID)) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS Wards(WardID INT PRIMARY KEY,ProvinceID INT NOT NULL,WardName VARCHAR(100) NOT NULL,FOREIGN KEY(ProvinceID) REFERENCES Provinces(ProvinceID)) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS Venues(
 VenueID INT AUTO_INCREMENT PRIMARY KEY,VenueName VARCHAR(200) NOT NULL,VenueAddr VARCHAR(300) NOT NULL,ProvinceId INT NULL,
 Status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',Note VARCHAR(500) NULL,IsDeleted BOOLEAN NOT NULL DEFAULT FALSE,
 CreatedDate DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,CreatedBy VARCHAR(50) NULL,UpdatedDate DATETIME NULL,UpdatedBy VARCHAR(50) NULL,
 FOREIGN KEY(ProvinceId) REFERENCES Provinces(ProvinceID),KEY IX_Venue_State(IsDeleted,Status)) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS Halls(
 HallId INT AUTO_INCREMENT PRIMARY KEY,VenueId INT NOT NULL,HallName VARCHAR(200) NOT NULL,Capacity INT NOT NULL DEFAULT 330,
 Scale VARCHAR(100) NULL,BackgroundImageUrl VARCHAR(500) NULL,Note VARCHAR(500) NULL,Status VARCHAR(20) NOT NULL DEFAULT 'UNUSED',
 IsDeleted BOOLEAN NOT NULL DEFAULT FALSE,CreatedDate DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,CreatedBy VARCHAR(50) NULL,UpdatedDate DATETIME NULL,UpdatedBy VARCHAR(50) NULL,
 FOREIGN KEY(VenueId) REFERENCES Venues(VenueID),KEY IX_Hall_Venue(VenueId,IsDeleted)) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS Items(
 ItemID INT AUTO_INCREMENT PRIMARY KEY,ItemCode VARCHAR(150) NOT NULL UNIQUE,ItemName VARCHAR(200) NOT NULL,ItemType INT NOT NULL DEFAULT 1,
 Status TINYINT NOT NULL DEFAULT 1,IsDeleted BOOLEAN NOT NULL DEFAULT FALSE,CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS HallSeatType(
 HallSeatTypeId INT AUTO_INCREMENT PRIMARY KEY,HallId INT NOT NULL,SeatTypeName VARCHAR(50) NOT NULL,DefaultPrice BIGINT NOT NULL,
 Color VARCHAR(20) NOT NULL DEFAULT '#0080FF',SortOrder INT NOT NULL DEFAULT 0,ItemID INT NOT NULL,IsDeleted BOOLEAN NOT NULL DEFAULT FALSE,
 FOREIGN KEY(HallId) REFERENCES Halls(HallId),FOREIGN KEY(ItemID) REFERENCES Items(ItemID),
 UNIQUE KEY UX_HallType(HallId,SeatTypeName),CHECK(DefaultPrice>=0)) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS SeatMap(
 SeatID INT AUTO_INCREMENT PRIMARY KEY,HallId INT NOT NULL,HallSeatTypeId INT NOT NULL,RowName VARCHAR(5) NOT NULL,SeatNumber INT NOT NULL,
 SeatName VARCHAR(20) NOT NULL,HtmlCssClass VARCHAR(100) NULL,GridRow INT NULL,GridColumn INT NULL,
 Pos_X DECIMAL(18,4) NULL,Pos_Y DECIMAL(18,4) NULL,Width DECIMAL(18,4) NULL,Height DECIMAL(18,4) NULL,
 IsDeleted BOOLEAN NOT NULL DEFAULT FALSE,FOREIGN KEY(HallId) REFERENCES Halls(HallId),FOREIGN KEY(HallSeatTypeId) REFERENCES HallSeatType(HallSeatTypeId),
 UNIQUE KEY UX_Seat_Position(HallId,RowName,SeatNumber),CHECK(SeatNumber>0)) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS ShowCategories(CategoryID INT AUTO_INCREMENT PRIMARY KEY,CategoryName VARCHAR(100) NOT NULL UNIQUE,Description TEXT NULL) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS Shows(
 ShowID INT AUTO_INCREMENT PRIMARY KEY,ShowCode VARCHAR(50) NOT NULL UNIQUE,ShowName VARCHAR(150) NOT NULL,SubTitle VARCHAR(255) NULL,
 ShowType VARCHAR(100) NULL,TargetAudience VARCHAR(100) NULL,Producer VARCHAR(255) NULL,SuitableVenue VARCHAR(255) NULL,WorkOrigin VARCHAR(255) NULL,
 ShortDescription VARCHAR(500) NULL,Description MEDIUMTEXT NULL,CoreValuesJson JSON NULL,RolesJson JSON NULL,
 Director VARCHAR(100) NULL,Performers VARCHAR(500) NULL,AvatarUrl VARCHAR(500) NULL,PosterUrl VARCHAR(500) NULL,TrailerUrl VARCHAR(500) NULL,
 Status VARCHAR(20) NOT NULL DEFAULT 'DRAFT',IsDeleted BOOLEAN NOT NULL DEFAULT FALSE,CreateAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
 CreatedBy VARCHAR(50) NULL,LastModified DATETIME NULL,ModifiedBy VARCHAR(50) NULL) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS ShowCategoryMapping(ShowID INT NOT NULL,CategoryID INT NOT NULL,PRIMARY KEY(ShowID,CategoryID),FOREIGN KEY(ShowID) REFERENCES Shows(ShowID),FOREIGN KEY(CategoryID) REFERENCES ShowCategories(CategoryID)) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS ShowGallery(GalleryID INT AUTO_INCREMENT PRIMARY KEY,ShowID INT NOT NULL,ImageUrl VARCHAR(500) NOT NULL,SortOrder INT NOT NULL,FOREIGN KEY(ShowID) REFERENCES Shows(ShowID)) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS ShowSchedules(
 ScheduleId INT AUTO_INCREMENT PRIMARY KEY,ShowID INT NOT NULL,HallId INT NOT NULL,StartTime DATETIME NOT NULL,EndTime DATETIME NOT NULL,
 OpenSaleTime DATETIME NOT NULL,CloseSaleTime DATETIME NOT NULL,CheckInTime DATETIME NULL,CheckInEndTime DATETIME NULL,Duration INT NOT NULL,
 ResponsibleStaff VARCHAR(200) NULL,Notes VARCHAR(500) NULL,Status VARCHAR(20) NOT NULL,IsDeleted BOOLEAN NOT NULL DEFAULT FALSE,
 CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,CreatedBy VARCHAR(50) NULL,LastModify DATETIME NULL,ModifiedBy VARCHAR(50) NULL,
 FOREIGN KEY(ShowID) REFERENCES Shows(ShowID),FOREIGN KEY(HallId) REFERENCES Halls(HallId),KEY IX_Schedule_Hall_Time(HallId,StartTime,EndTime),
 CHECK(OpenSaleTime<CloseSaleTime AND CloseSaleTime<=StartTime AND StartTime<EndTime),CHECK(Duration>0)) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS SchedulePrices(ScheduleId INT NOT NULL,ItemID INT NOT NULL,Price BIGINT NOT NULL,ValidFrom DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,PRIMARY KEY(ScheduleId,ItemID),FOREIGN KEY(ScheduleId) REFERENCES ShowSchedules(ScheduleId),FOREIGN KEY(ItemID) REFERENCES Items(ItemID),CONSTRAINT CK_SchedulePrice_Nonnegative CHECK(Price>=0)) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS ShowSeats(
 ShowSeatID BIGINT AUTO_INCREMENT PRIMARY KEY,ScheduleId INT NOT NULL,SeatID INT NOT NULL,Status VARCHAR(20) NOT NULL DEFAULT 'AVAILABLE',
 LockReason VARCHAR(200) NULL,LockedBy VARCHAR(50) NULL,LockedAt DATETIME NULL,
 FOREIGN KEY(ScheduleId) REFERENCES ShowSchedules(ScheduleId),FOREIGN KEY(SeatID) REFERENCES SeatMap(SeatID),UNIQUE KEY UX_ShowSeat(ScheduleId,SeatID)) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS ScheduleActionLog(LogID BIGINT AUTO_INCREMENT PRIMARY KEY,ScheduleId INT NOT NULL,Action VARCHAR(30) NOT NULL,Reason VARCHAR(500) NULL,ActionBy VARCHAR(50) NULL,ActionAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,FOREIGN KEY(ScheduleId) REFERENCES ShowSchedules(ScheduleId)) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS SchedulePriceHistory(HistoryID BIGINT AUTO_INCREMENT PRIMARY KEY,ScheduleId INT NOT NULL,ItemID INT NOT NULL,OldPrice BIGINT NULL,NewPrice BIGINT NOT NULL,Reason VARCHAR(500) NULL,CreatedBy VARCHAR(50) NULL,CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,LogType VARCHAR(20) NOT NULL DEFAULT 'PRICE',FOREIGN KEY(ScheduleId) REFERENCES ShowSchedules(ScheduleId),FOREIGN KEY(ItemID) REFERENCES Items(ItemID)) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS LocalScheduleSnapshots(
 ScheduleId INT PRIMARY KEY,HallId INT NOT NULL,HallName VARCHAR(200) NOT NULL,Capacity INT NOT NULL,
 BackgroundImageUrl VARCHAR(500) NULL,CaptureSource VARCHAR(30) NOT NULL,CapturedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
 FOREIGN KEY(ScheduleId) REFERENCES ShowSchedules(ScheduleId)) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS LocalScheduleTypeSnapshots(
 ScheduleId INT NOT NULL,HallSeatTypeId INT NOT NULL,SeatTypeName VARCHAR(50) NOT NULL,DefaultPrice BIGINT NOT NULL,
 Color VARCHAR(20) NOT NULL,SortOrder INT NOT NULL,ItemID INT NOT NULL,PRIMARY KEY(ScheduleId,HallSeatTypeId),
 UNIQUE KEY UX_SnapshotType_Item(ScheduleId,ItemID),FOREIGN KEY(ScheduleId) REFERENCES LocalScheduleSnapshots(ScheduleId),CHECK(DefaultPrice>=0)) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS LocalScheduleSeatSnapshots(
 ScheduleId INT NOT NULL,SeatID INT NOT NULL,HallId INT NOT NULL,HallSeatTypeId INT NOT NULL,RowName VARCHAR(5) NOT NULL,
 SeatNumber INT NOT NULL,SeatName VARCHAR(20) NOT NULL,HtmlCssClass VARCHAR(100) NULL,GridRow INT NULL,GridColumn INT NULL,
 Pos_X DECIMAL(18,4) NULL,Pos_Y DECIMAL(18,4) NULL,Width DECIMAL(18,4) NULL,Height DECIMAL(18,4) NULL,
 PRIMARY KEY(ScheduleId,SeatID),FOREIGN KEY(ScheduleId,HallSeatTypeId) REFERENCES LocalScheduleTypeSnapshots(ScheduleId,HallSeatTypeId)) ENGINE=InnoDB;
-- Persistent evidence of an order/hold, including closed history. M6 fixtures must reference this identity.
CREATE TABLE IF NOT EXISTS LocalScheduleTransactions(
 TransactionKey CHAR(36) CHARACTER SET ascii PRIMARY KEY,ScheduleId INT NOT NULL,TransactionKind VARCHAR(10) NOT NULL,
 CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),FOREIGN KEY(ScheduleId) REFERENCES ShowSchedules(ScheduleId),
 KEY IX_ScheduleTransaction(ScheduleId),CHECK(TransactionKind IN ('ORDER','HOLD'))) ENGINE=InnoDB;
DELIMITER $$
DROP FUNCTION IF EXISTS LocalScheduleEffectiveStatus$$
CREATE FUNCTION LocalScheduleEffectiveStatus(currentStatus VARCHAR(20),saleOpen DATETIME,saleClose DATETIME,performanceStart DATETIME,performanceEnd DATETIME)
RETURNS VARCHAR(20) NOT DETERMINISTIC NO SQL
BEGIN
 RETURN CASE WHEN currentStatus IN ('CANCELED','ENDED') THEN currentStatus
 WHEN NOW()>=performanceEnd THEN 'ENDED' WHEN NOW()>=performanceStart THEN 'RUNNING'
 WHEN NOW()>=saleClose THEN 'CLOSE_SALE' WHEN currentStatus IN ('PAUSED','SOLD_OUT') THEN currentStatus
 WHEN NOW()>=saleOpen THEN 'OPEN_SALE' ELSE 'READY' END;
END$$
DROP FUNCTION IF EXISTS LocalScheduleHasTransactions$$
CREATE FUNCTION LocalScheduleHasTransactions(scheduleKey INT) RETURNS BOOLEAN READS SQL DATA
BEGIN
 RETURN EXISTS(SELECT 1 FROM LocalScheduleTransactions WHERE ScheduleId=scheduleKey)
 OR EXISTS(SELECT 1 FROM ShowSeats WHERE ScheduleId=scheduleKey AND Status NOT IN ('AVAILABLE','BLOCKED'));
END$$
DELIMITER ;
CREATE OR REPLACE VIEW LocalVenueRows AS SELECT v.*,
 (SELECT COUNT(*) FROM Halls h WHERE h.VenueId=v.VenueID AND NOT h.IsDeleted) AS TotalHalls,
 (SELECT GROUP_CONCAT(h.HallName ORDER BY h.HallId SEPARATOR ', ') FROM Halls h WHERE h.VenueId=v.VenueID AND NOT h.IsDeleted) AS HallNames,
 NOT EXISTS(SELECT 1 FROM Halls h WHERE h.VenueId=v.VenueID AND NOT h.IsDeleted) AS CanDelete,
 CASE v.Status WHEN 'ACTIVE' THEN 'Hoạt động' WHEN 'PAUSED' THEN 'Tạm dừng' ELSE 'Chưa hoạt động' END AS StatusText,
 COALESCE(v.UpdatedDate,v.CreatedDate) AS LastModifiedAt,COALESCE(v.UpdatedBy,v.CreatedBy) AS LastModifiedBy FROM Venues v;
CREATE OR REPLACE VIEW LocalSeatRows AS SELECT s.*,t.SeatTypeName AS SeatType,t.Color,t.DefaultPrice,t.ItemID FROM SeatMap s JOIN HallSeatType t ON t.HallSeatTypeId=s.HallSeatTypeId WHERE NOT s.IsDeleted AND NOT t.IsDeleted;
CREATE OR REPLACE VIEW LocalHallRows AS SELECT h.*,v.VenueName,v.VenueAddr,h.Status AS StoredStatus,
 CASE WHEN h.Status='CLOSED' THEN 'CLOSED' WHEN EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.HallId=h.HallId) THEN 'IN_USE' ELSE 'UNUSED' END AS DisplayStatus,
 CASE WHEN h.Status='CLOSED' THEN 'Đã đóng' WHEN EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.HallId=h.HallId) THEN 'Đang sử dụng' ELSE 'Chưa sử dụng' END AS DisplayStatusText,
 (SELECT COUNT(*) FROM HallSeatType t WHERE t.HallId=h.HallId AND NOT t.IsDeleted) AS SeatTypeCount,
 (SELECT COUNT(*) FROM SeatMap m WHERE m.HallId=h.HallId AND NOT m.IsDeleted) AS TotalSeats,
 (SELECT COUNT(*) FROM ShowSchedules s WHERE s.HallId=h.HallId AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.EndTime>NOW()) AS ActiveSchedules,
 (SELECT COUNT(*) FROM ShowSchedules s WHERE s.HallId=h.HallId) AS TotalLifetimeSchedules,
 CASE WHEN h.Status='CLOSED' THEN 'VIEW,OPEN' WHEN EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.HallId=h.HallId AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.EndTime>NOW()) THEN 'VIEW' WHEN EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.HallId=h.HallId) THEN 'VIEW,CLOSE' ELSE 'VIEW,EDIT,DELETE,OPEN,CLOSE' END AS AllowedActions,
 COALESCE(h.UpdatedDate,h.CreatedDate) AS LastModifiedDate,COALESCE(h.UpdatedBy,h.CreatedBy) AS LastModifiedBy,
 COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('HallSeatTypeId',t.HallSeatTypeId,'SeatTypeName',t.SeatTypeName,'DefaultPrice',t.DefaultPrice,'Color',t.Color,'SortOrder',t.SortOrder,'ItemID',t.ItemID)) FROM HallSeatType t WHERE t.HallId=h.HallId AND NOT t.IsDeleted),JSON_ARRAY()) AS SeatTypeConfigJson,
 COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('SeatTypeName',t.SeatTypeName,'SeatCount',(SELECT COUNT(*) FROM SeatMap m WHERE m.HallSeatTypeId=t.HallSeatTypeId AND NOT m.IsDeleted))) FROM HallSeatType t WHERE t.HallId=h.HallId AND NOT t.IsDeleted),JSON_ARRAY()) AS SeatTypeCountJson,
 COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('SeatId',m.SeatID,'HallSeatTypeId',m.HallSeatTypeId,'SeatName',m.SeatName,'RowName',m.RowName,'SeatNumber',m.SeatNumber,'SeatType',m.SeatType,'Color',m.Color,'Pos_X',m.Pos_X,'Pos_Y',m.Pos_Y,'Width',m.Width,'Height',m.Height)) FROM LocalSeatRows m WHERE m.HallId=h.HallId),JSON_ARRAY()) AS SeatMapJson
 FROM Halls h JOIN Venues v ON v.VenueID=h.VenueId;

CREATE OR REPLACE VIEW LocalShowSeatRows AS SELECT m.SeatID,m.HallId,m.HallSeatTypeId,m.RowName,m.SeatNumber,m.SeatName,m.HtmlCssClass,m.GridRow,m.GridColumn,m.Pos_X,m.Pos_Y,m.Width,m.Height,
 FALSE AS IsDeleted,t.SeatTypeName AS SeatType,t.Color,t.DefaultPrice,t.ItemID,ss.ShowSeatID,ss.ScheduleId,ss.Status AS SeatStatus,ss.LockReason,ss.LockedBy,ss.LockedAt,p.Price AS CurrentPrice
 FROM ShowSeats ss JOIN LocalScheduleSeatSnapshots m ON m.ScheduleId=ss.ScheduleId AND m.SeatID=ss.SeatID
 JOIN LocalScheduleTypeSnapshots t ON t.ScheduleId=m.ScheduleId AND t.HallSeatTypeId=m.HallSeatTypeId JOIN SchedulePrices p ON p.ScheduleId=ss.ScheduleId AND p.ItemID=t.ItemID;

CREATE OR REPLACE VIEW LocalScheduleRows AS SELECT s.ScheduleId,s.ShowID,s.HallId,s.StartTime,s.EndTime,s.OpenSaleTime,s.CloseSaleTime,s.CheckInTime,s.CheckInEndTime,s.Duration,s.ResponsibleStaff,s.Notes,s.IsDeleted,s.CreatedAt,s.CreatedBy,s.LastModify,s.ModifiedBy,LocalScheduleEffectiveStatus(s.Status,s.OpenSaleTime,s.CloseSaleTime,s.StartTime,s.EndTime) AS Status,DATE(s.StartTime) AS StartDate,
 sh.ShowCode,sh.ShowName,sh.Description AS ShowDescription,sh.ShowType,sh.AvatarUrl,sh.PosterUrl,sn.HallName,sn.Capacity,sn.BackgroundImageUrl,h.VenueId,v.VenueName,v.VenueAddr,v.ProvinceId,pr.ProvinceName,
 (SELECT COUNT(*) FROM ShowSeats t WHERE t.ScheduleId=s.ScheduleId) AS TotalSeats,
 (SELECT COUNT(*) FROM ShowSeats t WHERE t.ScheduleId=s.ScheduleId AND t.Status='AVAILABLE') AS AvailableSeats,
 (SELECT COUNT(*) FROM ShowSeats t WHERE t.ScheduleId=s.ScheduleId AND t.Status IN ('HELD','PAYING')) AS PayingSeats,
 (SELECT COUNT(*) FROM ShowSeats t WHERE t.ScheduleId=s.ScheduleId AND t.Status IN ('SOLD','PAID','CHECKED_IN')) AS SoldSeats,
 (SELECT COUNT(*) FROM ShowSeats t WHERE t.ScheduleId=s.ScheduleId AND t.Status IN ('SOLD','PAID','CHECKED_IN')) AS SoldCount,
 (SELECT COUNT(*) FROM ShowSeats t WHERE t.ScheduleId=s.ScheduleId AND t.Status='BLOCKED') AS BlockedSeats,
 COALESCE((SELECT 100.0*SUM(t.Status IN ('SOLD','PAID','CHECKED_IN'))/NULLIF(SUM(t.Status<>'BLOCKED'),0) FROM ShowSeats t WHERE t.ScheduleId=s.ScheduleId),0) AS FillRate,
 (SELECT GROUP_CONCAT(m.SeatName ORDER BY m.RowName,m.SeatNumber) FROM ShowSeats t JOIN SeatMap m ON m.SeatID=t.SeatID WHERE t.ScheduleId=s.ScheduleId AND t.Status='BLOCKED') AS BlockedSeatNames_String,
 (SELECT GROUP_CONCAT(DISTINCT t.LockReason SEPARATOR '; ') FROM ShowSeats t WHERE t.ScheduleId=s.ScheduleId AND t.Status='BLOCKED') AS ReasonBlockSeats,
 (SELECT MIN(p.Price) FROM SchedulePrices p WHERE p.ScheduleId=s.ScheduleId) AS MinPrice,
 (LocalScheduleEffectiveStatus(s.Status,s.OpenSaleTime,s.CloseSaleTime,s.StartTime,s.EndTime)='READY' AND NOT LocalScheduleHasTransactions(s.ScheduleId)) AS CanConfigure,
 (LocalScheduleEffectiveStatus(s.Status,s.OpenSaleTime,s.CloseSaleTime,s.StartTime,s.EndTime) IN ('READY','OPEN_SALE','PAUSED','SOLD_OUT')) AS CanEditMetadata,
 (LocalScheduleEffectiveStatus(s.Status,s.OpenSaleTime,s.CloseSaleTime,s.StartTime,s.EndTime) IN ('READY','OPEN_SALE','PAUSED')) AS CanManageSeats,
 (LocalScheduleEffectiveStatus(s.Status,s.OpenSaleTime,s.CloseSaleTime,s.StartTime,s.EndTime)='READY' AND NOT LocalScheduleHasTransactions(s.ScheduleId)) AS CanDelete,
 (LocalScheduleEffectiveStatus(s.Status,s.OpenSaleTime,s.CloseSaleTime,s.StartTime,s.EndTime) NOT IN ('RUNNING','ENDED','CANCELED') AND NOT LocalScheduleHasTransactions(s.ScheduleId)) AS CanCancel
 FROM ShowSchedules s JOIN LocalScheduleSnapshots sn ON sn.ScheduleId=s.ScheduleId JOIN Shows sh ON sh.ShowID=s.ShowID JOIN Halls h ON h.HallId=s.HallId JOIN Venues v ON v.VenueID=h.VenueId LEFT JOIN Provinces pr ON pr.ProvinceID=v.ProvinceId;

CREATE OR REPLACE VIEW LocalShowRows AS SELECT sh.*,
 (SELECT COUNT(*) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID) AS LifetimeScheduleCount,
 CASE
 WHEN EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.StartTime<=NOW() AND s.EndTime>NOW()) THEN 'RUNNING'
 WHEN EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND LocalScheduleEffectiveStatus(s.Status,s.OpenSaleTime,s.CloseSaleTime,s.StartTime,s.EndTime)='OPEN_SALE') THEN 'OPEN_SALE'
 WHEN EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.StartTime>NOW()) THEN 'UPCOMING'
 WHEN EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.EndTime<=NOW()) THEN 'ENDED'
 ELSE 'UNSCHEDULED' END AS PerformanceStatus,
 (SELECT COUNT(*) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED') AS ScheduleCount,
 (SELECT MIN(s.StartTime) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED') AS FirstScheduleTime,
 (SELECT MAX(s.EndTime) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED') AS LastScheduleTime,
 (SELECT MIN(s.StartTime) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED') AS ExpectedStartDate,
 (SELECT MAX(s.EndTime) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED') AS ExpectedEndDate,
 (SELECT MIN(s.OpenSaleTime) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED') AS OpenDate,
 (SELECT MIN(s.StartTime) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.StartTime>=NOW()) AS NearestScheduleTime,
 (SELECT s.Duration FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED' ORDER BY s.StartTime,s.ScheduleId LIMIT 1) AS Duration,
 (SELECT s.ScheduleId FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.StartTime>=NOW() ORDER BY s.StartTime,s.ScheduleId LIMIT 1) AS NearestScheduleId,
 (SELECT COUNT(*) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status='OPEN_SALE') AS OpenSaleScheduleCount,
 (SELECT MIN(p.Price) FROM SchedulePrices p JOIN ShowSchedules s ON s.ScheduleId=p.ScheduleId WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status NOT IN ('CANCELED','ENDED') AND s.StartTime>=NOW()) AS MinPrice,
 (SELECT GROUP_CONCAT(c.CategoryName ORDER BY c.CategoryID SEPARATOR ', ') FROM ShowCategories c JOIN ShowCategoryMapping m ON m.CategoryID=c.CategoryID WHERE m.ShowID=sh.ShowID) AS CategoryNames,
 COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('CategoryID',c.CategoryID,'CategoryName',c.CategoryName)) FROM ShowCategories c JOIN ShowCategoryMapping m ON m.CategoryID=c.CategoryID WHERE m.ShowID=sh.ShowID),JSON_ARRAY()) AS CategoryIdsJson,
 COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('CategoryID',c.CategoryID,'CategoryName',c.CategoryName)) FROM ShowCategories c JOIN ShowCategoryMapping m ON m.CategoryID=c.CategoryID WHERE m.ShowID=sh.ShowID),JSON_ARRAY()) AS CategoryJson,
 COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('GalleryID',g.GalleryID,'ImageUrl',g.ImageUrl,'SortOrder',g.SortOrder)) FROM ShowGallery g WHERE g.ShowID=sh.ShowID),JSON_ARRAY()) AS GalleryJson,
 COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('ScheduleId',s.ScheduleId,'HallName',s.HallName,'VenueName',s.VenueName,'StartTime',s.StartTime,'EndTime',s.EndTime,'Status',s.Status,'Duration',s.Duration,'AvailableSeats',s.AvailableSeats,'MinPrice',s.MinPrice)) FROM LocalScheduleRows s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status NOT IN ('CANCELED','ENDED')),JSON_ARRAY()) AS SchedulesJson,
 TRUE AS IsOnlineSale,TRUE AS IsOfflineSale
 FROM Shows sh;

