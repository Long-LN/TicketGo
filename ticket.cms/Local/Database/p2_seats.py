"""Atomic seat-map imports and coordinate patches for the local performance DB."""

def seat_procedures(emit,reject):
    guard=reject('NOT EXISTS(SELECT 1 FROM Halls WHERE HallId=p_HallId AND NOT IsDeleted)','Rạp không tồn tại')
    used=reject("EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId)",'Sơ đồ đã được sử dụng cho lịch diễn',-2)
    body=guard+used+reject("p_Mode IS NULL OR p_Mode NOT IN ('SAVE','PREVIEW')",'Chế độ import không hợp lệ')
    body+=reject('p_SeatsJson IS NULL OR NOT JSON_VALID(p_SeatsJson)','JSON ghế không hợp lệ')
    body+=reject("JSON_TYPE(CAST(p_SeatsJson AS JSON))<>'ARRAY' OR JSON_LENGTH(p_SeatsJson)>10000",'Danh sách ghế không hợp lệ')
    body+=''' DROP TEMPORARY TABLE IF EXISTS LocalP2Seats;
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
 '''
    body+=reject("EXISTS(SELECT 1 FROM LocalP2Seats s WHERE COALESCE(s.RowName,'')='' OR s.SeatNumber IS NULL OR s.SeatNumber<=0 OR s.Width<=0 OR s.Height<=0 OR NOT EXISTS(SELECT 1 FROM HallSeatType t WHERE t.HallSeatTypeId=s.HallSeatTypeId AND t.HallId=p_HallId AND NOT t.IsDeleted))",'Vị trí hoặc loại ghế không hợp lệ')
    body+=reject('EXISTS(SELECT 1 FROM LocalP2Seats GROUP BY RowName,SeatNumber HAVING COUNT(*)>1)','Trùng vị trí ghế',-3)
    body+=''' IF p_Mode='SAVE' THEN
 UPDATE SeatMap m SET m.IsDeleted=1 WHERE m.HallId=p_HallId AND NOT EXISTS(SELECT 1 FROM LocalP2Seats s WHERE s.RowName=m.RowName AND s.SeatNumber=m.SeatNumber);
 INSERT INTO SeatMap(HallId,HallSeatTypeId,RowName,SeatNumber,SeatName,Pos_X,Pos_Y,Width,Height,GridRow,GridColumn)
 SELECT p_HallId,HallSeatTypeId,RowName,SeatNumber,CONCAT(RowName,SeatNumber),Pos_X,Pos_Y,Width,Height,GridRow,GridColumn FROM LocalP2Seats
 ON DUPLICATE KEY UPDATE HallSeatTypeId=VALUES(HallSeatTypeId),Pos_X=VALUES(Pos_X),Pos_Y=VALUES(Pos_Y),Width=VALUES(Width),Height=VALUES(Height),GridRow=VALUES(GridRow),GridColumn=VALUES(GridColumn),IsDeleted=0;
 UPDATE Halls SET Capacity=(SELECT COUNT(*) FROM LocalP2Seats),UpdatedDate=NOW(),UpdatedBy=p_UpdatedBy WHERE HallId=p_HallId;
 END IF;
 SELECT t.SeatTypeName AS SeatType,t.SeatTypeName,COUNT(*) AS SeatCount,COUNT(*) AS TotalSeats,t.DefaultPrice,t.Color
 FROM LocalP2Seats s JOIN HallSeatType t ON t.HallSeatTypeId=s.HallSeatTypeId GROUP BY t.HallSeatTypeId,t.SeatTypeName,t.DefaultPrice,t.Color ORDER BY t.HallSeatTypeId;
 IF p_Mode='PREVIEW' THEN SELECT s.*,t.SeatTypeName AS SeatType,CONCAT(s.RowName,s.SeatNumber) AS SeatName FROM LocalP2Seats s JOIN HallSeatType t ON t.HallSeatTypeId=s.HallSeatTypeId ORDER BY s.RowName,s.SeatNumber; END IF;
 DROP TEMPORARY TABLE LocalP2Seats;'''
    emit('CMS_SP_Hall_ImportSeatMap',body,write=True)
    patch=guard+used+reject('p_CoordinatesJson IS NULL OR NOT JSON_VALID(p_CoordinatesJson)','JSON tọa độ không hợp lệ')
    patch+=reject("JSON_TYPE(CAST(p_CoordinatesJson AS JSON))<>'ARRAY'",'Tọa độ phải là mảng')
    patch+=''' DROP TEMPORARY TABLE IF EXISTS LocalP2Coordinates;
 CREATE TEMPORARY TABLE LocalP2Coordinates AS SELECT COALESCE(s.SeatID,byname.SeatID) AS SeatID,COALESCE(j.X,j.CanvasX) AS X,COALESCE(j.Y,j.CanvasY) AS Y,j.W,j.H,j.Color
 FROM JSON_TABLE(p_CoordinatesJson,'$[*]' COLUMNS(
 ID INT PATH '$.SeatId' NULL ON EMPTY,ID2 INT PATH '$.SeatID' NULL ON EMPTY,NameValue VARCHAR(20) PATH '$.SeatName' NULL ON EMPTY,CanvasName VARCHAR(20) PATH '$.Name' NULL ON EMPTY,
 RowValue VARCHAR(5) PATH '$.Row' NULL ON EMPTY,NumberValue INT PATH '$.Positon' NULL ON EMPTY,
 X DECIMAL(18,4) PATH '$.Pos_X' NULL ON EMPTY,Y DECIMAL(18,4) PATH '$.Pos_Y' NULL ON EMPTY,CanvasX DECIMAL(18,4) PATH '$.X' NULL ON EMPTY,CanvasY DECIMAL(18,4) PATH '$.Y' NULL ON EMPTY,
 W DECIMAL(18,4) PATH '$.Width' NULL ON EMPTY,H DECIMAL(18,4) PATH '$.Height' NULL ON EMPTY,Color VARCHAR(20) PATH '$.Color' NULL ON EMPTY)) j
 LEFT JOIN SeatMap s ON s.SeatID=COALESCE(j.ID,j.ID2) AND s.HallId=p_HallId AND NOT s.IsDeleted
 LEFT JOIN SeatMap byname ON byname.HallId=p_HallId AND byname.SeatName=COALESCE(j.NameValue,j.CanvasName,CONCAT(j.RowValue,j.NumberValue)) AND NOT byname.IsDeleted;
 '''+reject('EXISTS(SELECT 1 FROM LocalP2Coordinates WHERE SeatID IS NULL OR X IS NULL OR Y IS NULL OR W IS NULL OR H IS NULL OR W<=0 OR H<=0)','Tọa độ hoặc mã ghế không hợp lệ')
    patch+=reject('EXISTS(SELECT 1 FROM LocalP2Coordinates GROUP BY SeatID HAVING COUNT(*)>1)','Mã ghế bị trùng')
    patch+=reject("EXISTS(SELECT 1 FROM LocalP2Coordinates WHERE Color IS NOT NULL AND Color NOT REGEXP '^#[0-9A-Fa-f]{6}$')",'Màu loại ghế không hợp lệ')
    patch+=reject('EXISTS(SELECT 1 FROM LocalP2Coordinates c JOIN SeatMap m ON m.SeatID=c.SeatID GROUP BY m.HallSeatTypeId HAVING COUNT(DISTINCT c.Color)>1)','Màu loại ghế không đồng nhất')
    patch+=''' UPDATE SeatMap m JOIN LocalP2Coordinates c ON c.SeatID=m.SeatID SET m.Pos_X=c.X,m.Pos_Y=c.Y,m.Width=c.W,m.Height=c.H;
 UPDATE HallSeatType t JOIN SeatMap m ON m.HallSeatTypeId=t.HallSeatTypeId JOIN LocalP2Coordinates c ON c.SeatID=m.SeatID SET t.Color=COALESCE(c.Color,t.Color);
 UPDATE Halls SET UpdatedDate=NOW(),UpdatedBy=p_UpdatedBy WHERE HallId=p_HallId;
 DROP TEMPORARY TABLE LocalP2Coordinates;'''
    emit('CMS_SP_Hall_UpdateSeatCoordinates',patch,write=True)
