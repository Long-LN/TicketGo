USE ticket_local;
-- DEC-A23; snapshot existing schedules from CURRENT source, no claim to recover past geometry.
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
DROP TEMPORARY TABLE IF EXISTS LocalNewScheduleSnapshots;
 CREATE TEMPORARY TABLE LocalNewScheduleSnapshots AS SELECT s.ScheduleId,s.HallId FROM ShowSchedules s WHERE NOT EXISTS(SELECT 1 FROM LocalScheduleSnapshots sn WHERE sn.ScheduleId=s.ScheduleId);
 START TRANSACTION;
 INSERT INTO LocalScheduleSnapshots(ScheduleId,HallId,HallName,Capacity,BackgroundImageUrl,CaptureSource) SELECT n.ScheduleId,h.HallId,h.HallName,h.Capacity,h.BackgroundImageUrl,'BOOTSTRAP_CURRENT' FROM LocalNewScheduleSnapshots n JOIN Halls h ON h.HallId=n.HallId;
 INSERT INTO LocalScheduleTypeSnapshots SELECT n.ScheduleId,t.HallSeatTypeId,t.SeatTypeName,t.DefaultPrice,t.Color,t.SortOrder,t.ItemID FROM LocalNewScheduleSnapshots n JOIN HallSeatType t ON t.HallId=n.HallId;
 INSERT INTO LocalScheduleSeatSnapshots SELECT n.ScheduleId,m.SeatID,m.HallId,m.HallSeatTypeId,m.RowName,m.SeatNumber,m.SeatName,m.HtmlCssClass,m.GridRow,m.GridColumn,m.Pos_X,m.Pos_Y,m.Width,m.Height FROM LocalNewScheduleSnapshots n JOIN SeatMap m ON m.HallId=n.HallId JOIN ShowSeats ss ON ss.ScheduleId=n.ScheduleId AND ss.SeatID=m.SeatID;
 COMMIT; DROP TEMPORARY TABLE LocalNewScheduleSnapshots;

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
DROP PROCEDURE IF EXISTS CMS_SP_Schedule_Insert$$
CREATE PROCEDURE CMS_SP_Schedule_Insert(IN p_ShowId INT,
    IN p_HallId INT,
    IN p_StartTime DATETIME,
    IN p_EndTime DATETIME,
    IN p_OpenSaleTime DATETIME,
    IN p_CloseSaleTime DATETIME,
    IN p_CheckInTime DATETIME,
    IN p_CheckInEndTime DATETIME,
    IN p_Duration INT,
    IN p_ResponsibleStaff VARCHAR(200),
    IN p_Notes VARCHAR(500),
    IN p_CreatedBy VARCHAR(50),
    OUT p_NewScheduleId INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexID INT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleValue INT;
 DECLARE localErrorNumber INT; DECLARE localErrorState CHAR(5);
 DECLARE endValue DATETIME; DECLARE openValue DATETIME; DECLARE closeValue DATETIME;
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Lỗi DB local'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_Insert',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
 SET p_ResponseCode=1; SET p_ResponseMessage='Thành công'; SET p_NewScheduleId=0;
 START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND Status='READY' AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Show chưa sẵn sàng'; LEAVE main; END IF;
IF NOT EXISTS(SELECT 1 FROM Halls h JOIN Venues v ON v.VenueID=h.VenueId WHERE h.HallId=p_HallId AND NOT h.IsDeleted AND h.Status<>'CLOSED' AND NOT v.IsDeleted AND v.Status='ACTIVE') THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Rạp chưa hoạt động'; LEAVE main; END IF;
IF NOT EXISTS(SELECT 1 FROM SeatMap WHERE HallId=p_HallId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Rạp chưa có ghế'; LEAVE main; END IF;
SET endValue=COALESCE(p_EndTime,DATE_ADD(p_StartTime,INTERVAL p_Duration MINUTE));
 SET closeValue=COALESCE(p_CloseSaleTime,p_StartTime); SET openValue=COALESCE(p_OpenSaleTime,NOW());
IF p_StartTime IS NULL OR endValue IS NULL OR p_Duration IS NULL OR p_Duration<=0 OR p_Duration<>TIMESTAMPDIFF(MINUTE,p_StartTime,endValue) OR NOT(openValue<closeValue AND closeValue<=p_StartTime AND p_StartTime<endValue) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Cửa sổ thời gian không hợp lệ'; LEAVE main; END IF;
IF (p_CheckInTime IS NULL)<>(p_CheckInEndTime IS NULL) OR (p_CheckInTime IS NOT NULL AND (p_CheckInTime>=p_CheckInEndTime OR p_CheckInEndTime>endValue)) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Cửa sổ check-in không hợp lệ'; LEAVE main; END IF;
IF EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId AND NOT IsDeleted AND Status<>'CANCELED' AND StartTime<endValue AND EndTime>p_StartTime) THEN ROLLBACK; SET p_ResponseCode=-409,p_ResponseMessage='Rạp bị trùng lịch'; LEAVE main; END IF;
INSERT INTO ShowSchedules(ShowID,HallId,StartTime,EndTime,OpenSaleTime,CloseSaleTime,CheckInTime,CheckInEndTime,Duration,ResponsibleStaff,Notes,Status,CreatedBy) VALUES(p_ShowId,p_HallId,p_StartTime,endValue,openValue,closeValue,p_CheckInTime,p_CheckInEndTime,p_Duration,p_ResponsibleStaff,p_Notes,'READY',p_CreatedBy); SET p_NewScheduleId=LAST_INSERT_ID(); SET scheduleValue=p_NewScheduleId;
DELETE FROM LocalScheduleSeatSnapshots WHERE ScheduleId=scheduleValue;
 DELETE FROM LocalScheduleTypeSnapshots WHERE ScheduleId=scheduleValue;
 DELETE FROM LocalScheduleSnapshots WHERE ScheduleId=scheduleValue;
 INSERT INTO LocalScheduleSnapshots(ScheduleId,HallId,HallName,Capacity,BackgroundImageUrl,CaptureSource)
 SELECT scheduleValue,HallId,HallName,Capacity,BackgroundImageUrl,'SAVE' FROM Halls WHERE HallId=p_HallId;
 INSERT INTO LocalScheduleTypeSnapshots SELECT scheduleValue,HallSeatTypeId,SeatTypeName,DefaultPrice,Color,SortOrder,ItemID FROM HallSeatType WHERE HallId=p_HallId AND NOT IsDeleted;
 INSERT INTO LocalScheduleSeatSnapshots SELECT scheduleValue,SeatID,HallId,HallSeatTypeId,RowName,SeatNumber,SeatName,HtmlCssClass,GridRow,GridColumn,Pos_X,Pos_Y,Width,Height FROM SeatMap WHERE HallId=p_HallId AND NOT IsDeleted;
INSERT INTO ShowSeats(ScheduleId,SeatID) SELECT scheduleValue,m.SeatID FROM LocalScheduleSeatSnapshots m WHERE m.ScheduleId=scheduleValue AND NOT EXISTS(SELECT 1 FROM ShowSeats ss WHERE ss.ScheduleId=scheduleValue AND ss.SeatID=m.SeatID);
 INSERT INTO SchedulePrices(ScheduleId,ItemID,Price) SELECT scheduleValue,t.ItemID,t.DefaultPrice FROM LocalScheduleTypeSnapshots t WHERE t.ScheduleId=scheduleValue AND NOT EXISTS(SELECT 1 FROM SchedulePrices p WHERE p.ScheduleId=scheduleValue AND p.ItemID=t.ItemID);
INSERT INTO ScheduleActionLog(ScheduleId,Action,ActionBy) VALUES(scheduleValue,'INSERT',p_CreatedBy);
 COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_Update$$
CREATE PROCEDURE CMS_SP_Schedule_Update(IN p_ScheduleId INT,
    IN p_HallId INT,
    IN p_StartTime DATETIME,
    IN p_EndTime DATETIME,
    IN p_OpenSaleTime DATETIME,
    IN p_CloseSaleTime DATETIME,
    IN p_CheckInTime DATETIME,
    IN p_CheckInEndTime DATETIME,
    IN p_Duration INT,
    IN p_ResponsibleStaff VARCHAR(200),
    IN p_Notes VARCHAR(500),
    IN p_ModifiedBy VARCHAR(50),
    OUT p_ResponseCode BIGINT,
    OUT p_ResponseMessage VARCHAR(500))
main: BEGIN
 DECLARE mutexID INT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleValue INT;
 DECLARE localErrorNumber INT; DECLARE localErrorState CHAR(5);
 DECLARE endValue DATETIME; DECLARE openValue DATETIME; DECLARE closeValue DATETIME;
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Lỗi DB local'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_Update',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
 SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
 START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF;
SELECT LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime) INTO effectiveStatus FROM ShowSchedules WHERE ScheduleId=p_ScheduleId;
IF effectiveStatus NOT IN ('READY','OPEN_SALE','PAUSED','SOLD_OUT') THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Trạng thái lịch chỉ cho phép xem'; LEAVE main; END IF;
IF effectiveStatus<>'READY' OR LocalScheduleHasTransactions(p_ScheduleId) THEN
IF EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND (NOT(p_HallId <=> HallId) OR NOT(p_StartTime <=> StartTime) OR NOT(p_EndTime <=> EndTime) OR NOT(p_OpenSaleTime <=> OpenSaleTime) OR NOT(p_CloseSaleTime <=> CloseSaleTime) OR NOT(p_CheckInTime <=> CheckInTime) OR NOT(p_CheckInEndTime <=> CheckInEndTime) OR NOT(p_Duration <=> Duration))) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Chỉ được sửa ghi chú và người phụ trách'; LEAVE main; END IF;
UPDATE ShowSchedules SET ResponsibleStaff=p_ResponsibleStaff,Notes=p_Notes,LastModify=NOW(),ModifiedBy=p_ModifiedBy WHERE ScheduleId=p_ScheduleId; INSERT INTO ScheduleActionLog(ScheduleId,Action,ActionBy) VALUES(p_ScheduleId,'METADATA',p_ModifiedBy); COMMIT; LEAVE main; END IF;
IF p_HallId<>(SELECT HallId FROM ShowSchedules WHERE ScheduleId=p_ScheduleId) AND EXISTS(SELECT 1 FROM ShowSeats WHERE ScheduleId=p_ScheduleId AND Status='BLOCKED') THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Không đổi rạp khi còn ghế khóa'; LEAVE main; END IF;
IF NOT EXISTS(SELECT 1 FROM Halls h JOIN Venues v ON v.VenueID=h.VenueId WHERE h.HallId=p_HallId AND NOT h.IsDeleted AND h.Status<>'CLOSED' AND NOT v.IsDeleted AND v.Status='ACTIVE') THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Rạp chưa hoạt động'; LEAVE main; END IF;
IF NOT EXISTS(SELECT 1 FROM SeatMap WHERE HallId=p_HallId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Rạp chưa có ghế'; LEAVE main; END IF;
SET endValue=COALESCE(p_EndTime,DATE_ADD(p_StartTime,INTERVAL p_Duration MINUTE));
 SET closeValue=COALESCE(p_CloseSaleTime,p_StartTime); SET openValue=COALESCE(p_OpenSaleTime,NOW());
IF p_StartTime IS NULL OR endValue IS NULL OR p_Duration IS NULL OR p_Duration<=0 OR p_Duration<>TIMESTAMPDIFF(MINUTE,p_StartTime,endValue) OR NOT(openValue<closeValue AND closeValue<=p_StartTime AND p_StartTime<endValue) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Cửa sổ thời gian không hợp lệ'; LEAVE main; END IF;
IF (p_CheckInTime IS NULL)<>(p_CheckInEndTime IS NULL) OR (p_CheckInTime IS NOT NULL AND (p_CheckInTime>=p_CheckInEndTime OR p_CheckInEndTime>endValue)) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Cửa sổ check-in không hợp lệ'; LEAVE main; END IF;
IF EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId AND NOT IsDeleted AND Status<>'CANCELED' AND StartTime<endValue AND EndTime>p_StartTime AND ScheduleId<>p_ScheduleId) THEN ROLLBACK; SET p_ResponseCode=-409,p_ResponseMessage='Rạp bị trùng lịch'; LEAVE main; END IF;
SET scheduleValue=p_ScheduleId;
 IF p_HallId<>(SELECT HallId FROM ShowSchedules WHERE ScheduleId=p_ScheduleId) THEN
 DELETE FROM ShowSeats WHERE ScheduleId=p_ScheduleId; DELETE FROM SchedulePrices WHERE ScheduleId=p_ScheduleId; END IF;
 UPDATE ShowSchedules SET HallId=p_HallId,StartTime=p_StartTime,EndTime=endValue,OpenSaleTime=openValue,CloseSaleTime=closeValue,CheckInTime=p_CheckInTime,CheckInEndTime=p_CheckInEndTime,Duration=p_Duration,ResponsibleStaff=p_ResponsibleStaff,Notes=p_Notes,LastModify=NOW(),ModifiedBy=p_ModifiedBy WHERE ScheduleId=p_ScheduleId;
DELETE FROM LocalScheduleSeatSnapshots WHERE ScheduleId=scheduleValue;
 DELETE FROM LocalScheduleTypeSnapshots WHERE ScheduleId=scheduleValue;
 DELETE FROM LocalScheduleSnapshots WHERE ScheduleId=scheduleValue;
 INSERT INTO LocalScheduleSnapshots(ScheduleId,HallId,HallName,Capacity,BackgroundImageUrl,CaptureSource)
 SELECT scheduleValue,HallId,HallName,Capacity,BackgroundImageUrl,'SAVE' FROM Halls WHERE HallId=p_HallId;
 INSERT INTO LocalScheduleTypeSnapshots SELECT scheduleValue,HallSeatTypeId,SeatTypeName,DefaultPrice,Color,SortOrder,ItemID FROM HallSeatType WHERE HallId=p_HallId AND NOT IsDeleted;
 INSERT INTO LocalScheduleSeatSnapshots SELECT scheduleValue,SeatID,HallId,HallSeatTypeId,RowName,SeatNumber,SeatName,HtmlCssClass,GridRow,GridColumn,Pos_X,Pos_Y,Width,Height FROM SeatMap WHERE HallId=p_HallId AND NOT IsDeleted;
INSERT INTO ShowSeats(ScheduleId,SeatID) SELECT scheduleValue,m.SeatID FROM LocalScheduleSeatSnapshots m WHERE m.ScheduleId=scheduleValue AND NOT EXISTS(SELECT 1 FROM ShowSeats ss WHERE ss.ScheduleId=scheduleValue AND ss.SeatID=m.SeatID);
 INSERT INTO SchedulePrices(ScheduleId,ItemID,Price) SELECT scheduleValue,t.ItemID,t.DefaultPrice FROM LocalScheduleTypeSnapshots t WHERE t.ScheduleId=scheduleValue AND NOT EXISTS(SELECT 1 FROM SchedulePrices p WHERE p.ScheduleId=scheduleValue AND p.ItemID=t.ItemID);
INSERT INTO ScheduleActionLog(ScheduleId,Action,ActionBy) VALUES(scheduleValue,'UPDATE',p_ModifiedBy);
 COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_GetById$$
CREATE PROCEDURE CMS_SP_Schedule_GetById(IN p_ScheduleId INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_GetById',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF;
 SELECT * FROM LocalScheduleRows WHERE ScheduleId=p_ScheduleId;
 SELECT t.HallSeatTypeId,t.Color,t.DefaultPrice,(p.Price<>t.DefaultPrice) AS IsOverridePrice,p.ItemID AS ItemPriceID,p.ItemID,i.ItemCode,t.SeatTypeName,p.Price,p.ValidFrom FROM SchedulePrices p JOIN Items i ON i.ItemID=p.ItemID JOIN LocalScheduleTypeSnapshots t ON t.ItemID=p.ItemID AND t.ScheduleId=p.ScheduleId WHERE p.ScheduleId=p_ScheduleId ORDER BY t.SortOrder,t.HallSeatTypeId;
 SELECT CAST(NULL AS SIGNED) AS RuleId,CAST(NULL AS CHAR) AS RuleName WHERE FALSE;
 SELECT * FROM ScheduleActionLog WHERE ScheduleId=p_ScheduleId ORDER BY LogID DESC;
 SELECT s.ShowSeatID,m.SeatName,t.SeatTypeName,s.Status,s.LockReason,s.LockedBy,s.LockedAt FROM ShowSeats s JOIN LocalScheduleSeatSnapshots m ON m.SeatID=s.SeatID AND m.ScheduleId=s.ScheduleId JOIN LocalScheduleTypeSnapshots t ON t.HallSeatTypeId=m.HallSeatTypeId AND t.ScheduleId=m.ScheduleId WHERE s.ScheduleId=p_ScheduleId AND s.Status='BLOCKED' ORDER BY s.ShowSeatID;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_GetSeatMap_JSON$$
CREATE PROCEDURE CMS_SP_Schedule_GetSeatMap_JSON(IN p_ScheduleId INT,
    OUT p_BackgroundImageUrl VARCHAR(500),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_GetSeatMap_JSON',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF; SELECT h.BackgroundImageUrl INTO p_BackgroundImageUrl FROM ShowSchedules s JOIN LocalScheduleSnapshots h ON h.ScheduleId=s.ScheduleId WHERE s.ScheduleId=p_ScheduleId; SELECT COALESCE(JSON_ARRAYAGG(JSON_OBJECT('SeatID',SeatID,'ShowSeatID',ShowSeatID,'SeatName',SeatName,'RowName',RowName,'SeatNumber',SeatNumber,'HallSeatTypeId',HallSeatTypeId,'SeatType',SeatType,'Color',Color,'CurrentPrice',CurrentPrice,'SeatStatus',SeatStatus,'HtmlCssClass',HtmlCssClass,'GridRow',GridRow,'GridColumn',GridColumn,'Pos_X',Pos_X,'Pos_Y',Pos_Y,'Width',Width,'Height',Height)),JSON_ARRAY()) AS SeatMapJson FROM LocalShowSeatRows WHERE ScheduleId=p_ScheduleId;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_SetPrice$$
CREATE PROCEDURE CMS_SP_Schedule_SetPrice(IN p_ScheduleId INT,
    IN p_PriceJson LONGTEXT,
    IN p_DynamicRuleIdsJson LONGTEXT,
    IN p_ModifiedBy VARCHAR(50),
    OUT p_ResponseCode BIGINT,
    OUT p_ResponseMessage VARCHAR(500))
main: BEGIN
 DECLARE mutexID INT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleValue INT;
 DECLARE localErrorNumber INT; DECLARE localErrorState CHAR(5);
 DECLARE endValue DATETIME; DECLARE openValue DATETIME; DECLARE closeValue DATETIME;
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Lỗi DB local'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_SetPrice',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
 SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
 START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 
    IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF;IF p_PriceJson IS NULL OR NOT JSON_VALID(p_PriceJson) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON giá không hợp lệ'; LEAVE main; END IF;IF JSON_TYPE(CAST(p_PriceJson AS JSON))<>'ARRAY' OR JSON_LENGTH(p_PriceJson)=0 THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Cần ít nhất một giá'; LEAVE main; END IF;IF p_DynamicRuleIdsJson IS NOT NULL AND p_DynamicRuleIdsJson<>'' AND (NOT JSON_VALID(p_DynamicRuleIdsJson) OR p_DynamicRuleIdsJson<>'[]') THEN ROLLBACK; SET p_ResponseCode=-2; SET p_ResponseMessage='Quy tắc giá động chưa bật trong local'; LEAVE main; END IF;SELECT LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime) INTO effectiveStatus FROM ShowSchedules WHERE ScheduleId=p_ScheduleId;
IF effectiveStatus<>'READY' OR LocalScheduleHasTransactions(p_ScheduleId) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Chỉ sửa giá trước mở bán và chưa có đơn hoặc giữ ghế'; LEAVE main; END IF;
 DROP TEMPORARY TABLE IF EXISTS LocalP2Prices;
 CREATE TEMPORARY TABLE LocalP2Prices AS SELECT * FROM JSON_TABLE(p_PriceJson,'$[*]' COLUMNS(ItemID INT PATH '$.ItemID' NULL ON EMPTY,Price DECIMAL(20,4) PATH '$.Price' NULL ON EMPTY)) t;
 IF EXISTS(SELECT 1 FROM LocalP2Prices t WHERE t.ItemID IS NULL OR t.Price IS NULL OR t.Price<0 OR t.Price<>FLOOR(t.Price) OR t.Price>9223372036854775807 OR NOT EXISTS(SELECT 1 FROM SchedulePrices p WHERE p.ScheduleId=p_ScheduleId AND p.ItemID=t.ItemID)) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Item hoặc giá không hợp lệ'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM LocalP2Prices GROUP BY ItemID HAVING COUNT(*)>1) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Item bị trùng'; LEAVE main; END IF; INSERT INTO SchedulePriceHistory(ScheduleId,ItemID,OldPrice,NewPrice,CreatedBy,Reason) SELECT p.ScheduleId,p.ItemID,p.Price,t.Price,p_ModifiedBy,'Cập nhật giá cơ bản' FROM SchedulePrices p JOIN LocalP2Prices t ON t.ItemID=p.ItemID WHERE p.ScheduleId=p_ScheduleId AND p.Price<>t.Price;
 UPDATE SchedulePrices p JOIN LocalP2Prices t ON t.ItemID=p.ItemID SET p.Price=t.Price,p.ValidFrom=NOW() WHERE p.ScheduleId=p_ScheduleId;
 INSERT INTO ScheduleActionLog(ScheduleId,Action,ActionBy) VALUES(p_ScheduleId,'SET_PRICE',p_ModifiedBy);
 DROP TEMPORARY TABLE LocalP2Prices;
    
 COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_LockSeats$$
CREATE PROCEDURE CMS_SP_Schedule_LockSeats(IN p_ScheduleId INT,
    IN p_SeatIdsJson LONGTEXT,
    IN p_LockReason VARCHAR(200),
    IN p_LockedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
 DECLARE mutexID INT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleValue INT;
 DECLARE localErrorNumber INT; DECLARE localErrorState CHAR(5);
 DECLARE endValue DATETIME; DECLARE openValue DATETIME; DECLARE closeValue DATETIME;
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Lỗi DB local'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_LockSeats',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
 SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
 START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF;
SELECT LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime) INTO effectiveStatus FROM ShowSchedules WHERE ScheduleId=p_ScheduleId;
IF effectiveStatus NOT IN ('READY','OPEN_SALE','PAUSED') THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Trạng thái không cho phép khóa hoặc mở ghế'; LEAVE main; END IF;
IF p_SeatIdsJson IS NULL OR NOT JSON_VALID(p_SeatIdsJson) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='JSON ghế không hợp lệ'; LEAVE main; END IF;
IF JSON_TYPE(CAST(p_SeatIdsJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Danh sách ghế phải là mảng'; LEAVE main; END IF;
DROP TEMPORARY TABLE IF EXISTS LocalP2Locks; CREATE TEMPORARY TABLE LocalP2Locks AS SELECT ID FROM JSON_TABLE(p_SeatIdsJson,'$[*]' COLUMNS(ID BIGINT PATH '$' ERROR ON ERROR)) t;
IF EXISTS(SELECT 1 FROM LocalP2Locks t WHERE t.ID IS NULL OR NOT EXISTS(SELECT 1 FROM ShowSeats s WHERE s.ScheduleId=p_ScheduleId AND s.ShowSeatID=t.ID)) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Ghế không thuộc lịch'; LEAVE main; END IF;
IF EXISTS(SELECT 1 FROM LocalP2Locks GROUP BY ID HAVING COUNT(*)>1) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Ghế bị trùng'; LEAVE main; END IF;
IF EXISTS(SELECT 1 FROM ShowSeats s JOIN LocalP2Locks t ON t.ID=s.ShowSeatID WHERE s.Status NOT IN ('AVAILABLE','BLOCKED')) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Không được thay đổi ghế đã giữ hoặc có vé'; LEAVE main; END IF;
IF COALESCE(TRIM(p_LockReason),'')='' AND EXISTS(SELECT 1 FROM ShowSeats s JOIN LocalP2Locks t ON t.ID=s.ShowSeatID WHERE s.Status='AVAILABLE') THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Bắt buộc lý do khóa ghế'; LEAVE main; END IF;
INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Reason,Details)
 SELECT 'SHOW_SEAT',s.ShowSeatID,IF(t.ID IS NULL,'UNLOCK','LOCK'),p_LockedBy,IF(t.ID IS NULL,s.LockReason,p_LockReason),JSON_OBJECT('scheduleId',p_ScheduleId)
 FROM ShowSeats s LEFT JOIN LocalP2Locks t ON t.ID=s.ShowSeatID WHERE s.ScheduleId=p_ScheduleId AND ((s.Status='AVAILABLE' AND t.ID IS NOT NULL) OR (s.Status='BLOCKED' AND t.ID IS NULL));
 UPDATE ShowSeats s LEFT JOIN LocalP2Locks t ON t.ID=s.ShowSeatID SET s.Status='AVAILABLE',s.LockReason=NULL,s.LockedBy=NULL,s.LockedAt=NULL WHERE s.ScheduleId=p_ScheduleId AND s.Status='BLOCKED' AND t.ID IS NULL;
 UPDATE ShowSeats s JOIN LocalP2Locks t ON t.ID=s.ShowSeatID SET s.Status='BLOCKED',s.LockReason=p_LockReason,s.LockedBy=p_LockedBy,s.LockedAt=NOW() WHERE s.ScheduleId=p_ScheduleId AND s.Status='AVAILABLE';
 INSERT INTO ScheduleActionLog(ScheduleId,Action,Reason,ActionBy) VALUES(p_ScheduleId,'LOCK_SNAPSHOT',p_LockReason,p_LockedBy);

DROP TEMPORARY TABLE LocalP2Locks;
 COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_UnlockSeats$$
CREATE PROCEDURE CMS_SP_Schedule_UnlockSeats(IN p_ScheduleId INT,
    IN p_SeatIdsJson LONGTEXT,
    IN p_UnlockedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
 DECLARE mutexID INT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleValue INT;
 DECLARE localErrorNumber INT; DECLARE localErrorState CHAR(5);
 DECLARE endValue DATETIME; DECLARE openValue DATETIME; DECLARE closeValue DATETIME;
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Lỗi DB local'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_UnlockSeats',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
 SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
 START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF;
SELECT LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime) INTO effectiveStatus FROM ShowSchedules WHERE ScheduleId=p_ScheduleId;
IF effectiveStatus NOT IN ('READY','OPEN_SALE','PAUSED') THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Trạng thái không cho phép khóa hoặc mở ghế'; LEAVE main; END IF;
IF p_SeatIdsJson IS NULL OR NOT JSON_VALID(p_SeatIdsJson) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='JSON ghế không hợp lệ'; LEAVE main; END IF;
IF JSON_TYPE(CAST(p_SeatIdsJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Danh sách ghế phải là mảng'; LEAVE main; END IF;
DROP TEMPORARY TABLE IF EXISTS LocalP2Locks; CREATE TEMPORARY TABLE LocalP2Locks AS SELECT ID FROM JSON_TABLE(p_SeatIdsJson,'$[*]' COLUMNS(ID BIGINT PATH '$' ERROR ON ERROR)) t;
IF EXISTS(SELECT 1 FROM LocalP2Locks t WHERE t.ID IS NULL OR NOT EXISTS(SELECT 1 FROM ShowSeats s WHERE s.ScheduleId=p_ScheduleId AND s.ShowSeatID=t.ID)) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Ghế không thuộc lịch'; LEAVE main; END IF;
IF EXISTS(SELECT 1 FROM LocalP2Locks GROUP BY ID HAVING COUNT(*)>1) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Ghế bị trùng'; LEAVE main; END IF;
IF EXISTS(SELECT 1 FROM ShowSeats s JOIN LocalP2Locks t ON t.ID=s.ShowSeatID WHERE s.Status<>'BLOCKED') THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Chỉ mở ghế đang khóa'; LEAVE main; END IF;
INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Reason,Details) SELECT 'SHOW_SEAT',s.ShowSeatID,'UNLOCK',p_UnlockedBy,s.LockReason,JSON_OBJECT('scheduleId',p_ScheduleId) FROM ShowSeats s JOIN LocalP2Locks t ON t.ID=s.ShowSeatID WHERE s.ScheduleId=p_ScheduleId;
 UPDATE ShowSeats s JOIN LocalP2Locks t ON t.ID=s.ShowSeatID SET s.Status='AVAILABLE',s.LockReason=NULL,s.LockedBy=NULL,s.LockedAt=NULL WHERE s.ScheduleId=p_ScheduleId;
 INSERT INTO ScheduleActionLog(ScheduleId,Action,ActionBy) VALUES(p_ScheduleId,'UNLOCK_SEATS',p_UnlockedBy);
DROP TEMPORARY TABLE LocalP2Locks;
 COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_Delete$$
CREATE PROCEDURE CMS_SP_Schedule_Delete(IN p_ScheduleId INT,
    IN p_ModifiedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexID INT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleValue INT;
 DECLARE localErrorNumber INT; DECLARE localErrorState CHAR(5);
 DECLARE endValue DATETIME; DECLARE openValue DATETIME; DECLARE closeValue DATETIME;
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Lỗi DB local'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_Delete',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
 SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
 START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF;
SELECT LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime) INTO effectiveStatus FROM ShowSchedules WHERE ScheduleId=p_ScheduleId;
IF effectiveStatus<>'READY' OR LocalScheduleHasTransactions(p_ScheduleId) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Không thể xóa lịch đã hoạt động'; LEAVE main; END IF;
UPDATE ShowSchedules SET IsDeleted=1,LastModify=NOW(),ModifiedBy=p_ModifiedBy WHERE ScheduleId=p_ScheduleId; INSERT INTO ScheduleActionLog(ScheduleId,Action,ActionBy) VALUES(p_ScheduleId,'DELETE',p_ModifiedBy);
 COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_ChangeStatus$$
CREATE PROCEDURE CMS_SP_Schedule_ChangeStatus(IN p_ScheduleId INT,
    IN p_Status VARCHAR(20),
    IN p_CancelReason VARCHAR(500),
    IN p_ModifiedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexID INT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleValue INT;
 DECLARE localErrorNumber INT; DECLARE localErrorState CHAR(5);
 DECLARE endValue DATETIME; DECLARE openValue DATETIME; DECLARE closeValue DATETIME;
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Lỗi DB local'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_ChangeStatus',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
 SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
 START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF;
SELECT LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime) INTO effectiveStatus FROM ShowSchedules WHERE ScheduleId=p_ScheduleId;
IF p_Status='CANCELED' THEN
IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF;
SELECT LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime) INTO effectiveStatus FROM ShowSchedules WHERE ScheduleId=p_ScheduleId;
IF effectiveStatus IN ('RUNNING','ENDED','CANCELED') OR LocalScheduleHasTransactions(p_ScheduleId) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Chỉ hủy lịch chưa diễn và chưa có đơn hoặc giữ ghế'; LEAVE main; END IF;
IF COALESCE(TRIM(p_CancelReason),'')='' THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Bắt buộc lý do hủy'; LEAVE main; END IF;
UPDATE ShowSchedules SET Status='CANCELED',LastModify=NOW(),ModifiedBy=p_ModifiedBy WHERE ScheduleId=p_ScheduleId; INSERT INTO ScheduleActionLog(ScheduleId,Action,Reason,ActionBy) VALUES(p_ScheduleId,'CANCEL',p_CancelReason,p_ModifiedBy); COMMIT; LEAVE main; END IF;
IF p_Status IS NULL OR p_Status NOT IN ('READY','OPEN_SALE','PAUSED','SOLD_OUT','CLOSE_SALE','RUNNING','ENDED') THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Trạng thái không hợp lệ'; LEAVE main; END IF;
IF effectiveStatus IN ('CANCELED','ENDED') AND p_Status<>effectiveStatus THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Lịch đã kết thúc'; LEAVE main; END IF;
IF p_Status IN ('OPEN_SALE','PAUSED') AND (effectiveStatus NOT IN ('READY','OPEN_SALE','PAUSED') OR NOW()<(SELECT OpenSaleTime FROM ShowSchedules WHERE ScheduleId=p_ScheduleId) OR NOW()>=(SELECT CloseSaleTime FROM ShowSchedules WHERE ScheduleId=p_ScheduleId)) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Ngoài thời gian mở bán'; LEAVE main; END IF;
IF p_Status NOT IN ('OPEN_SALE','PAUSED','SOLD_OUT') AND p_Status<>effectiveStatus THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Không cho phép chuyển ngược thời gian'; LEAVE main; END IF;
IF p_Status='SOLD_OUT' AND (effectiveStatus NOT IN ('OPEN_SALE','SOLD_OUT') OR EXISTS(SELECT 1 FROM ShowSeats WHERE ScheduleId=p_ScheduleId AND Status='AVAILABLE') OR NOT EXISTS(SELECT 1 FROM ShowSeats WHERE ScheduleId=p_ScheduleId AND Status IN ('SOLD','PAID','CHECKED_IN'))) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Ghế khóa không phải vé đã bán'; LEAVE main; END IF;
UPDATE ShowSchedules SET Status=p_Status,LastModify=NOW(),ModifiedBy=p_ModifiedBy WHERE ScheduleId=p_ScheduleId; INSERT INTO ScheduleActionLog(ScheduleId,Action,Reason,ActionBy) VALUES(p_ScheduleId,'STATUS',p_Status,p_ModifiedBy);
 COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_AutoUpdateStatus$$
CREATE PROCEDURE CMS_SP_Schedule_AutoUpdateStatus(OUT p_ResponseCode INT)
main: BEGIN
 DECLARE mutexID INT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleValue INT;
 DECLARE localErrorNumber INT; DECLARE localErrorState CHAR(5);
 DECLARE endValue DATETIME; DECLARE openValue DATETIME; DECLARE closeValue DATETIME;
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_AutoUpdateStatus',localErrorNumber,localErrorState); SET p_ResponseCode=-99; END;
 SET p_ResponseCode=1;
 START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 INSERT INTO ScheduleActionLog(ScheduleId,Action,Reason,ActionBy)
 SELECT ScheduleId,'AUTO_STATUS',CONCAT(Status,' -> ',LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime)),'local-clock' FROM ShowSchedules WHERE NOT IsDeleted AND Status<>LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime);
 UPDATE ShowSchedules SET Status=LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime),LastModify=NOW(),ModifiedBy='local-clock' WHERE NOT IsDeleted AND Status<>LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime);
 COMMIT;
END$$

DROP PROCEDURE IF EXISTS SP_GetItemsForSaleBySchedule$$
CREATE PROCEDURE SP_GetItemsForSaleBySchedule(IN p_ScheduleID BIGINT,
    OUT p_ResponseCode BIGINT,
    OUT p_ResponseMessage VARCHAR(500))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_GetItemsForSaleBySchedule',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF; SELECT t.ItemID,t.SeatTypeName AS SeatType,t.Color,t.DefaultPrice AS OriginalPrice,p.Price AS BasePrice,p.Price AS DynamicPrice,NULL AS AppliedRuleId FROM SchedulePrices p JOIN LocalScheduleTypeSnapshots t ON t.ItemID=p.ItemID AND t.ScheduleId=p.ScheduleId WHERE p.ScheduleId=p_ScheduleID ORDER BY t.SortOrder,t.HallSeatTypeId;
    
END$$

DROP PROCEDURE IF EXISTS SP_GetShowSeatMap_JSON$$
CREATE PROCEDURE SP_GetShowSeatMap_JSON(IN p_IsJson TINYINT(1),
    IN p_ScheduleId INT,
    OUT p_BackgroundImageUrl VARCHAR(500),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_GetShowSeatMap_JSON',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF; SELECT h.BackgroundImageUrl INTO p_BackgroundImageUrl FROM LocalScheduleSnapshots h JOIN ShowSchedules s ON s.ScheduleId=h.ScheduleId WHERE s.ScheduleId=p_ScheduleId;
 IF COALESCE(p_IsJson,0)=0 THEN SELECT * FROM LocalShowSeatRows WHERE ScheduleId=p_ScheduleId ORDER BY RowName,SeatNumber;
 ELSE SELECT COALESCE(JSON_ARRAYAGG(JSON_OBJECT('SeatID',SeatID,'ShowSeatID',ShowSeatID,'SeatName',SeatName,'RowName',RowName,'SeatNumber',SeatNumber,'SeatType',SeatType,'Color',Color,'CurrentPrice',CurrentPrice,'SeatStatus',SeatStatus,'Pos_X',Pos_X,'Pos_Y',Pos_Y,'Width',Width,'Height',Height)),JSON_ARRAY()) AS SeatMapJson FROM LocalShowSeatRows WHERE ScheduleId=p_ScheduleId; END IF;
    
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Schedule_Cancel$$
CREATE PROCEDURE CMS_SP_Schedule_Cancel(IN p_ScheduleId INT,IN p_CancelReason VARCHAR(255),IN p_ModifiedBy VARCHAR(50),OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexID INT; DECLARE effectiveStatus VARCHAR(20); DECLARE scheduleValue INT;
 DECLARE localErrorNumber INT; DECLARE localErrorState CHAR(5);
 DECLARE endValue DATETIME; DECLARE openValue DATETIME; DECLARE closeValue DATETIME;
 DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Lỗi DB local'; END;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Schedule_Cancel',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
 SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
 START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF;
SELECT LocalScheduleEffectiveStatus(Status,OpenSaleTime,CloseSaleTime,StartTime,EndTime) INTO effectiveStatus FROM ShowSchedules WHERE ScheduleId=p_ScheduleId;
IF effectiveStatus IN ('RUNNING','ENDED','CANCELED') OR LocalScheduleHasTransactions(p_ScheduleId) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Chỉ hủy lịch chưa diễn và chưa có đơn hoặc giữ ghế'; LEAVE main; END IF;
IF COALESCE(TRIM(p_CancelReason),'')='' THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Bắt buộc lý do hủy'; LEAVE main; END IF;
UPDATE ShowSchedules SET Status='CANCELED',LastModify=NOW(),ModifiedBy=p_ModifiedBy WHERE ScheduleId=p_ScheduleId; INSERT INTO ScheduleActionLog(ScheduleId,Action,Reason,ActionBy) VALUES(p_ScheduleId,'CANCEL',p_CancelReason,p_ModifiedBy);
 COMMIT;
END$$
DELIMITER ;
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
INSERT INTO SchemaVersions(Version,Description) VALUES(15,'Local schedule snapshots clock policy and nonfinancial cancellation') ON DUPLICATE KEY UPDATE Description=Description;
