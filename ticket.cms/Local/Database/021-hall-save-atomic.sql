USE ticket_local;
CREATE TABLE IF NOT EXISTS LocalHallSaveRequests(
 Actor VARCHAR(50) NOT NULL,RequestKey CHAR(36) CHARACTER SET ascii NOT NULL,
 PayloadHash CHAR(64) CHARACTER SET ascii NOT NULL,HallId INT NOT NULL,
 CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),PRIMARY KEY(Actor,RequestKey)
) ENGINE=InnoDB;
DELIMITER $$
DROP PROCEDURE IF EXISTS Local_SP_Hall_SaveAtomic$$
CREATE PROCEDURE Local_SP_Hall_SaveAtomic(IN p_Input LONGTEXT,OUT p_NewHallId INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexID INT;
 DECLARE p_HallId INT; DECLARE p_VenueId INT; DECLARE p_Capacity INT; DECLARE p_TempHallId INT;
 DECLARE p_HallName VARCHAR(200); DECLARE p_Scale VARCHAR(100); DECLARE p_BackgroundImageUrl VARCHAR(500);
 DECLARE p_Note VARCHAR(500); DECLARE p_Status VARCHAR(20); DECLARE p_UpdatedBy VARCHAR(50);
 DECLARE p_SeatTypesJson LONGTEXT; DECLARE p_SeatsJson LONGTEXT; DECLARE p_CoordinatesJson LONGTEXT;
 DECLARE p_Mode VARCHAR(10) DEFAULT 'SAVE';
 DECLARE requestKey CHAR(36); DECLARE payloadHash CHAR(64); DECLARE previousHash CHAR(64);
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN
  ROLLBACK; SET p_NewHallId=0,p_ResponseCode=-99,p_ResponseMessage='Lỗi DB local';
 END;
 SET p_NewHallId=0,p_ResponseCode=-1,p_ResponseMessage='Dữ liệu không hợp lệ';
 IF p_Input IS NULL OR NOT JSON_VALID(p_Input) THEN LEAVE main; END IF;
 SET requestKey=JSON_UNQUOTE(JSON_EXTRACT(p_Input,'$.SaveKey'));
 SET p_UpdatedBy=JSON_UNQUOTE(JSON_EXTRACT(p_Input,'$.UpdatedBy'));
 IF requestKey IS NULL OR requestKey NOT REGEXP '^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$'
  OR p_UpdatedBy IS NULL OR TRIM(p_UpdatedBy)='' THEN LEAVE main; END IF;
 -- The controller supplies a file digest. A retry may upload the same file at a new URL.
 -- Status is authoritative DB metadata, not user intent, and may differ on a replay.
 SET payloadHash=SHA2(CAST(JSON_REMOVE(CAST(p_Input AS JSON),'$.BackgroundImageUrl','$.Status') AS CHAR),256);
 START TRANSACTION;
 SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF EXISTS(SELECT 1 FROM LocalHallSaveRequests r WHERE r.Actor=p_UpdatedBy AND r.RequestKey=requestKey) THEN
  SELECT r.PayloadHash,r.HallId INTO previousHash,p_NewHallId FROM LocalHallSaveRequests r WHERE r.Actor=p_UpdatedBy AND r.RequestKey=requestKey;
  IF previousHash<>payloadHash THEN
   ROLLBACK; SET p_NewHallId=0,p_ResponseCode=-3,p_ResponseMessage='HALL_ATOMIC_REQUEST_CONFLICT'; LEAVE main;
  END IF;
  COMMIT; SET p_ResponseCode=1,p_ResponseMessage='HALL_ATOMIC_REPLAY'; LEAVE main;
 END IF;
 SET p_HallId=COALESCE(JSON_EXTRACT(p_Input,'$.HallId'),0),p_VenueId=JSON_EXTRACT(p_Input,'$.VenueId');
 SET p_Capacity=JSON_EXTRACT(p_Input,'$.Capacity'),p_TempHallId=p_HallId;
 SET p_HallName=JSON_UNQUOTE(JSON_EXTRACT(p_Input,'$.HallName'));
 SET p_Scale=NULLIF(JSON_UNQUOTE(JSON_EXTRACT(p_Input,'$.Scale')),'null');
 SET p_BackgroundImageUrl=NULLIF(JSON_UNQUOTE(JSON_EXTRACT(p_Input,'$.BackgroundImageUrl')),'null');
 SET p_Note=NULLIF(JSON_UNQUOTE(JSON_EXTRACT(p_Input,'$.Note')),'null');
 SET p_Status=COALESCE(NULLIF(JSON_UNQUOTE(JSON_EXTRACT(p_Input,'$.Status')),'null'),'UNUSED');
 SET p_SeatTypesJson=JSON_UNQUOTE(JSON_EXTRACT(p_Input,'$.SeatTypesJson'));
 SET p_SeatsJson=JSON_UNQUOTE(JSON_EXTRACT(p_Input,'$.SeatsJson'));
 SET p_CoordinatesJson=JSON_UNQUOTE(JSON_EXTRACT(p_Input,'$.CoordinatesJson'));
 IF p_SeatsJson IS NULL OR NOT JSON_VALID(p_SeatsJson) OR p_CoordinatesJson IS NULL OR NOT JSON_VALID(p_CoordinatesJson) THEN
  ROLLBACK; LEAVE main;
 END IF;
 IF JSON_TYPE(CAST(p_SeatsJson AS JSON))<>'ARRAY' OR JSON_LENGTH(p_SeatsJson)=0
  OR JSON_TYPE(CAST(p_CoordinatesJson AS JSON))<>'ARRAY' OR JSON_LENGTH(p_CoordinatesJson)<>JSON_LENGTH(p_SeatsJson) THEN
  ROLLBACK; LEAVE main;
 END IF;
 IF EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId) THEN
  ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Sơ đồ đã được sử dụng cho lịch diễn'; LEAVE main;
 END IF;
 SET p_ResponseCode=1,p_ResponseMessage='Thành công';

    IF COALESCE(TRIM(p_HallName),'')='' THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-1; SET p_ResponseMessage='Tên rạp bắt buộc'; LEAVE main; END IF;IF p_VenueId IS NULL OR p_VenueId<=0 THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-2; SET p_ResponseMessage='Mã địa điểm không hợp lệ'; LEAVE main; END IF;IF NOT EXISTS(SELECT 1 FROM Venues WHERE VenueID=p_VenueId AND NOT IsDeleted AND Status='ACTIVE') THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-3; SET p_ResponseMessage='Địa điểm chưa hoạt động'; LEAVE main; END IF;IF COALESCE(p_HallId,0)>0 AND NOT EXISTS(SELECT 1 FROM Halls WHERE HallId=p_HallId AND NOT IsDeleted) THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-5; SET p_ResponseMessage='Rạp không tồn tại'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM Halls h JOIN ShowSchedules s ON s.HallId=h.HallId WHERE h.HallId=p_HallId AND h.VenueId<>p_VenueId) THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-9; SET p_ResponseMessage='Không đổi địa điểm rạp đã có lịch'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM Halls WHERE VenueId=p_VenueId AND HallName=TRIM(p_HallName) AND HallId<>COALESCE(p_HallId,0) AND NOT IsDeleted) THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-4; SET p_ResponseMessage='Tên rạp bị trùng'; LEAVE main; END IF;IF p_Status IS NOT NULL AND p_Status NOT IN ('UNUSED','IN_USE','CLOSED') THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-1; SET p_ResponseMessage='Trạng thái rạp không hợp lệ'; LEAVE main; END IF;IF p_Status='CLOSED' AND EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId AND NOT IsDeleted AND Status NOT IN ('ENDED','CANCELED')) THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-2; SET p_ResponseMessage='Rạp còn lịch hoạt động'; LEAVE main; END IF; IF COALESCE(p_HallId,0)=0 THEN
 INSERT INTO Halls(VenueId,HallName,Capacity,Scale,BackgroundImageUrl,Note,Status,CreatedBy)
 VALUES(p_VenueId,TRIM(p_HallName),IF(COALESCE(p_Capacity,0)<=0,330,p_Capacity),p_Scale,p_BackgroundImageUrl,p_Note,COALESCE(p_Status,'UNUSED'),p_UpdatedBy);
 SET p_NewHallId=LAST_INSERT_ID();
 ELSE SET p_NewHallId=p_HallId;
 UPDATE Halls SET HallName=TRIM(p_HallName),VenueId=p_VenueId,Capacity=IF(COALESCE(p_Capacity,0)<=0,330,p_Capacity),Scale=p_Scale,BackgroundImageUrl=p_BackgroundImageUrl,Note=p_Note,Status=COALESCE(p_Status,Status),UpdatedDate=NOW(),UpdatedBy=p_UpdatedBy WHERE HallId=p_HallId; END IF;
 IF p_SeatTypesJson IS NOT NULL AND p_SeatTypesJson<>'' THEN
 IF NOT JSON_VALID(p_SeatTypesJson) THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-7; SET p_ResponseMessage='JSON loại ghế không hợp lệ'; LEAVE main; END IF;IF JSON_TYPE(CAST(p_SeatTypesJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-7; SET p_ResponseMessage='Cấu hình loại ghế phải là mảng'; LEAVE main; END IF; DROP TEMPORARY TABLE IF EXISTS LocalP2Types;
 CREATE TEMPORARY TABLE LocalP2Types AS SELECT * FROM JSON_TABLE(p_SeatTypesJson,'$[*]' COLUMNS(TypeID INT PATH '$.HallSeatTypeId' NULL ON EMPTY,TypeName VARCHAR(50) PATH '$.SeatTypeName' NULL ON EMPTY,Price DECIMAL(20,4) PATH '$.DefaultPrice' NULL ON EMPTY,Color VARCHAR(20) PATH '$.Color' NULL ON EMPTY,SortOrder INT PATH '$.SortOrder' DEFAULT '0' ON EMPTY)) t;
 IF EXISTS(SELECT 1 FROM LocalP2Types WHERE COALESCE(TRIM(TypeName),'')='' OR LocalP2SkuSlug(TypeName)='' OR Color IS NULL OR Color NOT REGEXP '^#[0-9A-Fa-f]{6}$') THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-7; SET p_ResponseMessage='Loại ghế không hợp lệ'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM LocalP2Types GROUP BY TypeName HAVING COUNT(*)>1) THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-7; SET p_ResponseMessage='Loại ghế bị trùng'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM LocalP2Types WHERE Price IS NULL OR Price<0 OR Price<>FLOOR(Price) OR Price>9223372036854775807) THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-8; SET p_ResponseMessage='Giá mặc định phải là số nguyên không âm'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM LocalP2Types t WHERE t.TypeID IS NOT NULL AND t.TypeID<>0 AND NOT EXISTS(SELECT 1 FROM HallSeatType h WHERE h.HallSeatTypeId=t.TypeID AND h.HallId=p_NewHallId AND h.SeatTypeName=t.TypeName)) THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-7; SET p_ResponseMessage='Loại ghế không thuộc rạp'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM HallSeatType t JOIN SeatMap s ON s.HallSeatTypeId=t.HallSeatTypeId WHERE t.HallId=p_NewHallId AND NOT s.IsDeleted AND NOT EXISTS(SELECT 1 FROM LocalP2Types n WHERE n.TypeName=t.SeatTypeName)) THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-6; SET p_ResponseMessage='Loại ghế đang được sử dụng'; LEAVE main; END IF; UPDATE Items i JOIN HallSeatType t ON t.ItemID=i.ItemID SET i.Status=0 WHERE t.HallId=p_NewHallId AND NOT EXISTS(SELECT 1 FROM LocalP2Types n WHERE n.TypeName=t.SeatTypeName);
 UPDATE HallSeatType t SET t.IsDeleted=1 WHERE t.HallId=p_NewHallId AND NOT EXISTS(SELECT 1 FROM LocalP2Types n WHERE n.TypeName=t.SeatTypeName);
 INSERT INTO Items(ItemCode,ItemName) SELECT CONCAT('TCK_H',p_NewHallId,'_',LocalP2SkuSlug(TypeName)),CONCAT('Rạp ',p_NewHallId,' - ',TypeName) FROM LocalP2Types
 ON DUPLICATE KEY UPDATE Status=1,IsDeleted=0;
 INSERT INTO HallSeatType(HallId,SeatTypeName,DefaultPrice,Color,SortOrder,ItemID)
 SELECT p_NewHallId,t.TypeName,t.Price,t.Color,t.SortOrder,i.ItemID FROM LocalP2Types t JOIN Items i ON i.ItemCode=CONCAT('TCK_H',p_NewHallId,'_',LocalP2SkuSlug(t.TypeName))
 ON DUPLICATE KEY UPDATE DefaultPrice=VALUES(DefaultPrice),Color=VALUES(Color),SortOrder=VALUES(SortOrder),IsDeleted=0;
 DROP TEMPORARY TABLE LocalP2Types; END IF;
    
 SET p_HallId=p_NewHallId;

    IF NOT EXISTS(SELECT 1 FROM Halls WHERE HallId=p_HallId AND NOT IsDeleted) THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-1; SET p_ResponseMessage='Rạp không tồn tại'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId) THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-2; SET p_ResponseMessage='Sơ đồ đã được sử dụng cho lịch diễn'; LEAVE main; END IF;IF p_Mode IS NULL OR p_Mode NOT IN ('SAVE','PREVIEW') THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-1; SET p_ResponseMessage='Chế độ import không hợp lệ'; LEAVE main; END IF;IF p_SeatsJson IS NULL OR NOT JSON_VALID(p_SeatsJson) THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON ghế không hợp lệ'; LEAVE main; END IF;IF JSON_TYPE(CAST(p_SeatsJson AS JSON))<>'ARRAY' OR JSON_LENGTH(p_SeatsJson)>10000 THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-1; SET p_ResponseMessage='Danh sách ghế không hợp lệ'; LEAVE main; END IF; DROP TEMPORARY TABLE IF EXISTS LocalP2Seats;
 CREATE TEMPORARY TABLE LocalP2Seats AS
 SELECT UPPER(TRIM(COALESCE(j.RowValue,j.RowName,old.RowName))) AS RowName,
 COALESCE(j.NumberValue,j.SeatNumber,old.SeatNumber) AS SeatNumber,
 COALESCE(NULLIF(j.TypeID,0),NULLIF(j.LegacyTypeID,0),named.HallSeatTypeId) AS HallSeatTypeId,
 COALESCE(j.X,template.Pos_X,old.Pos_X) AS Pos_X,COALESCE(j.Y,template.Pos_Y,old.Pos_Y) AS Pos_Y,
 COALESCE(j.W,template.Width,old.Width,20) AS Width,COALESCE(j.H,template.Height,old.Height,20) AS Height,
 COALESCE(j.GridRow,template.GridRow,old.GridRow) AS GridRow,COALESCE(j.GridColumn,template.GridColumn,old.GridColumn) AS GridColumn
 FROM JSON_TABLE(p_SeatsJson,'$[*]' COLUMNS(
 SeatID INT PATH '$.seatId' NULL ON EMPTY,RowValue VARCHAR(5) PATH '$.Row' NULL ON EMPTY,RowName VARCHAR(5) PATH '$.RowName' NULL ON EMPTY,
 NumberValue INT PATH '$.Positon' NULL ON EMPTY,SeatNumber INT PATH '$.SeatNumber' NULL ON EMPTY,
 TypeID INT PATH '$.HallSeatTypeId' NULL ON EMPTY,LegacyTypeID INT PATH '$.typeId' NULL ON EMPTY,TypeName VARCHAR(50) PATH '$.SeatType' NULL ON EMPTY,
 X DECIMAL(18,4) PATH '$.Pos_X' NULL ON EMPTY,Y DECIMAL(18,4) PATH '$.Pos_Y' NULL ON EMPTY,
 W DECIMAL(18,4) PATH '$.Width' NULL ON EMPTY,H DECIMAL(18,4) PATH '$.Height' NULL ON EMPTY,
 GridRow INT PATH '$.GridRow' NULL ON EMPTY,GridColumn INT PATH '$.GridColumn' NULL ON EMPTY)) j
 LEFT JOIN SeatMap old ON old.SeatID=j.SeatID AND old.HallId=p_HallId AND NOT old.IsDeleted
 LEFT JOIN HallSeatType named ON named.HallId=p_HallId AND named.SeatTypeName=j.TypeName AND NOT named.IsDeleted
 LEFT JOIN SeatMap template ON template.HallId=p_TempHallId AND template.RowName=UPPER(TRIM(COALESCE(j.RowValue,j.RowName,old.RowName))) AND template.SeatNumber=COALESCE(j.NumberValue,j.SeatNumber,old.SeatNumber) AND NOT template.IsDeleted;
 IF EXISTS(SELECT 1 FROM LocalP2Seats s WHERE COALESCE(s.RowName,'')='' OR s.SeatNumber IS NULL OR s.SeatNumber<=0 OR s.Width<=0 OR s.Height<=0 OR NOT EXISTS(SELECT 1 FROM HallSeatType t WHERE t.HallSeatTypeId=s.HallSeatTypeId AND t.HallId=p_HallId AND NOT t.IsDeleted)) THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-1; SET p_ResponseMessage='Vị trí hoặc loại ghế không hợp lệ'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM LocalP2Seats GROUP BY RowName,SeatNumber HAVING COUNT(*)>1) THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-3; SET p_ResponseMessage='Trùng vị trí ghế'; LEAVE main; END IF; IF p_Mode='SAVE' THEN
 UPDATE SeatMap m SET m.IsDeleted=1 WHERE m.HallId=p_HallId AND NOT EXISTS(SELECT 1 FROM LocalP2Seats s WHERE s.RowName=m.RowName AND s.SeatNumber=m.SeatNumber);
 INSERT INTO SeatMap(HallId,HallSeatTypeId,RowName,SeatNumber,SeatName,Pos_X,Pos_Y,Width,Height,GridRow,GridColumn)
 SELECT p_HallId,HallSeatTypeId,RowName,SeatNumber,CONCAT(RowName,SeatNumber),Pos_X,Pos_Y,Width,Height,GridRow,GridColumn FROM LocalP2Seats
 ON DUPLICATE KEY UPDATE HallSeatTypeId=VALUES(HallSeatTypeId),Pos_X=VALUES(Pos_X),Pos_Y=VALUES(Pos_Y),Width=VALUES(Width),Height=VALUES(Height),GridRow=VALUES(GridRow),GridColumn=VALUES(GridColumn),IsDeleted=0;
 UPDATE Halls SET Capacity=(SELECT COUNT(*) FROM LocalP2Seats),UpdatedDate=NOW(),UpdatedBy=p_UpdatedBy WHERE HallId=p_HallId;
 END IF;
 DROP TEMPORARY TABLE LocalP2Seats;

    IF NOT EXISTS(SELECT 1 FROM Halls WHERE HallId=p_HallId AND NOT IsDeleted) THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-1; SET p_ResponseMessage='Rạp không tồn tại'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId) THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-2; SET p_ResponseMessage='Sơ đồ đã được sử dụng cho lịch diễn'; LEAVE main; END IF;IF p_CoordinatesJson IS NULL OR NOT JSON_VALID(p_CoordinatesJson) THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-1; SET p_ResponseMessage='JSON tọa độ không hợp lệ'; LEAVE main; END IF;IF JSON_TYPE(CAST(p_CoordinatesJson AS JSON))<>'ARRAY' THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-1; SET p_ResponseMessage='Tọa độ phải là mảng'; LEAVE main; END IF; DROP TEMPORARY TABLE IF EXISTS LocalP2Coordinates;
 CREATE TEMPORARY TABLE LocalP2Coordinates AS SELECT COALESCE(s.SeatID,byname.SeatID) AS SeatID,COALESCE(j.X,j.CanvasX) AS X,COALESCE(j.Y,j.CanvasY) AS Y,j.W,j.H,j.Color
 FROM JSON_TABLE(p_CoordinatesJson,'$[*]' COLUMNS(
 ID INT PATH '$.SeatId' NULL ON EMPTY,ID2 INT PATH '$.SeatID' NULL ON EMPTY,NameValue VARCHAR(20) PATH '$.SeatName' NULL ON EMPTY,CanvasName VARCHAR(20) PATH '$.Name' NULL ON EMPTY,
 RowValue VARCHAR(5) PATH '$.Row' NULL ON EMPTY,NumberValue INT PATH '$.Positon' NULL ON EMPTY,
 X DECIMAL(18,4) PATH '$.Pos_X' NULL ON EMPTY,Y DECIMAL(18,4) PATH '$.Pos_Y' NULL ON EMPTY,CanvasX DECIMAL(18,4) PATH '$.X' NULL ON EMPTY,CanvasY DECIMAL(18,4) PATH '$.Y' NULL ON EMPTY,
 W DECIMAL(18,4) PATH '$.Width' NULL ON EMPTY,H DECIMAL(18,4) PATH '$.Height' NULL ON EMPTY,Color VARCHAR(20) PATH '$.Color' NULL ON EMPTY)) j
 LEFT JOIN SeatMap s ON s.SeatID=COALESCE(j.ID,j.ID2) AND s.HallId=p_HallId AND NOT s.IsDeleted
 LEFT JOIN SeatMap byname ON byname.HallId=p_HallId AND byname.SeatName=COALESCE(j.NameValue,j.CanvasName,CONCAT(j.RowValue,j.NumberValue)) AND NOT byname.IsDeleted;
 IF EXISTS(SELECT 1 FROM LocalP2Coordinates WHERE SeatID IS NULL OR X IS NULL OR Y IS NULL OR W IS NULL OR H IS NULL OR W<=0 OR H<=0) THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-1; SET p_ResponseMessage='Tọa độ hoặc mã ghế không hợp lệ'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM LocalP2Coordinates GROUP BY SeatID HAVING COUNT(*)>1) THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-1; SET p_ResponseMessage='Mã ghế bị trùng'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM LocalP2Coordinates WHERE Color IS NOT NULL AND Color NOT REGEXP '^#[0-9A-Fa-f]{6}$') THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-1; SET p_ResponseMessage='Màu loại ghế không hợp lệ'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM LocalP2Coordinates c JOIN SeatMap m ON m.SeatID=c.SeatID GROUP BY m.HallSeatTypeId HAVING COUNT(DISTINCT c.Color)>1) THEN ROLLBACK; SET p_NewHallId=0; SET p_ResponseCode=-1; SET p_ResponseMessage='Màu loại ghế không đồng nhất'; LEAVE main; END IF; UPDATE SeatMap m JOIN LocalP2Coordinates c ON c.SeatID=m.SeatID SET m.Pos_X=c.X,m.Pos_Y=c.Y,m.Width=c.W,m.Height=c.H;
 UPDATE HallSeatType t JOIN SeatMap m ON m.HallSeatTypeId=t.HallSeatTypeId JOIN LocalP2Coordinates c ON c.SeatID=m.SeatID SET t.Color=COALESCE(c.Color,t.Color);
 UPDATE Halls SET UpdatedDate=NOW(),UpdatedBy=p_UpdatedBy WHERE HallId=p_HallId;
 DROP TEMPORARY TABLE LocalP2Coordinates;
    
 INSERT INTO LocalHallSaveRequests(Actor,RequestKey,PayloadHash,HallId) VALUES(p_UpdatedBy,requestKey,payloadHash,p_NewHallId);
 COMMIT;
END$$
DROP PROCEDURE IF EXISTS Local_SP_Hall_GetSavedRequest$$
CREATE PROCEDURE Local_SP_Hall_GetSavedRequest(IN p_Actor VARCHAR(50),IN p_SaveKey CHAR(36),OUT p_ResponseCode INT)
BEGIN
 SELECT COUNT(*) INTO p_ResponseCode FROM LocalHallSaveRequests WHERE Actor=p_Actor AND RequestKey=p_SaveKey;
END$$
DELIMITER ;
INSERT IGNORE INTO SchemaVersions(Version,Description) VALUES(7,'Local atomic hall metadata seats coordinates and idempotent request ledger');
