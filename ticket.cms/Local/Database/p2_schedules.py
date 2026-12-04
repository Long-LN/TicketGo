"""Schedule windows, overlap serialization, base prices and administrative seat locks."""

def schedule_procedures(emit,reject,paging,PAGE):
    guard=reject('NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted)','Lịch không tồn tại')
    read_guard=reject('NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted)','Lịch không tồn tại',write=False)
    for action in ['Insert','Update']:
        body=''
        if action=='Insert':body+=reject("NOT EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND Status='READY' AND NOT IsDeleted)",'Show chưa sẵn sàng',-2)
        else:
            body+=guard+reject("EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND Status<>'READY') OR EXISTS(SELECT 1 FROM ShowSeats WHERE ScheduleId=p_ScheduleId AND Status NOT IN ('AVAILABLE','BLOCKED'))",'Chỉ sửa lịch chờ mở bán chưa có đặt vé',-2)
            body+=reject("p_HallId<>(SELECT HallId FROM ShowSchedules WHERE ScheduleId=p_ScheduleId) AND EXISTS(SELECT 1 FROM ShowSeats WHERE ScheduleId=p_ScheduleId AND Status<>'AVAILABLE')",'Không đổi rạp khi đã có ghế khóa',-2)
        body+=reject("NOT EXISTS(SELECT 1 FROM Halls h JOIN Venues v ON v.VenueID=h.VenueId WHERE h.HallId=p_HallId AND NOT h.IsDeleted AND h.Status<>'CLOSED' AND NOT v.IsDeleted AND v.Status='ACTIVE')",'Rạp chưa hoạt động',-2)
        body+=reject('NOT EXISTS(SELECT 1 FROM SeatMap WHERE HallId=p_HallId AND NOT IsDeleted)','Rạp chưa có ghế',-2)
        body+=' SET endValue=COALESCE(p_EndTime,DATE_ADD(p_StartTime,INTERVAL p_Duration MINUTE)); SET closeValue=COALESCE(p_CloseSaleTime,p_StartTime); SET openValue=COALESCE(p_OpenSaleTime,NOW());'
        body+=reject('p_StartTime IS NULL OR endValue IS NULL OR p_Duration IS NULL OR p_Duration<=0 OR p_Duration<>TIMESTAMPDIFF(MINUTE,p_StartTime,endValue) OR NOT(openValue<closeValue AND closeValue<=p_StartTime AND p_StartTime<endValue)','Cửa sổ thời gian không hợp lệ')
        body+=reject('(p_CheckInTime IS NULL)<>(p_CheckInEndTime IS NULL) OR (p_CheckInTime IS NOT NULL AND (p_CheckInTime>=p_CheckInEndTime OR p_CheckInEndTime>endValue))','Cửa sổ check-in không hợp lệ')
        body+=reject("EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId AND NOT IsDeleted AND Status<>'CANCELED' AND StartTime<endValue AND EndTime>p_StartTime"+(" AND ScheduleId<>p_ScheduleId" if action=='Update' else '')+")",'Rạp bị trùng lịch',-409)
        if action=='Insert':
            body+=""" INSERT INTO ShowSchedules(ShowID,HallId,StartTime,EndTime,OpenSaleTime,CloseSaleTime,CheckInTime,CheckInEndTime,Duration,ResponsibleStaff,Notes,Status,CreatedBy)
 VALUES(p_ShowId,p_HallId,p_StartTime,endValue,openValue,closeValue,p_CheckInTime,p_CheckInEndTime,p_Duration,p_ResponsibleStaff,p_Notes,'READY',p_CreatedBy); SET p_NewScheduleId=LAST_INSERT_ID(); SET scheduleValue=p_NewScheduleId;"""
            actor='p_CreatedBy'
        else:
            # Rebuilding snapshots is only permitted before any reservation or sale.
            body+=""" SET scheduleValue=p_ScheduleId;
 IF p_HallId<>(SELECT HallId FROM ShowSchedules WHERE ScheduleId=p_ScheduleId) THEN
 DELETE FROM ShowSeats WHERE ScheduleId=p_ScheduleId;
 DELETE FROM SchedulePrices WHERE ScheduleId=p_ScheduleId; END IF;
 UPDATE ShowSchedules SET HallId=p_HallId,StartTime=p_StartTime,EndTime=endValue,OpenSaleTime=openValue,CloseSaleTime=closeValue,CheckInTime=p_CheckInTime,CheckInEndTime=p_CheckInEndTime,Duration=p_Duration,ResponsibleStaff=p_ResponsibleStaff,Notes=p_Notes,LastModify=NOW(),ModifiedBy=p_ModifiedBy WHERE ScheduleId=p_ScheduleId;"""
            actor='p_ModifiedBy'
        body+=f""" INSERT INTO ShowSeats(ScheduleId,SeatID) SELECT scheduleValue,m.SeatID FROM SeatMap m WHERE m.HallId=p_HallId AND NOT m.IsDeleted AND NOT EXISTS(SELECT 1 FROM ShowSeats ss WHERE ss.ScheduleId=scheduleValue AND ss.SeatID=m.SeatID);
 INSERT INTO SchedulePrices(ScheduleId,ItemID,Price) SELECT scheduleValue,t.ItemID,t.DefaultPrice FROM HallSeatType t WHERE t.HallId=p_HallId AND NOT t.IsDeleted AND NOT EXISTS(SELECT 1 FROM SchedulePrices p WHERE p.ScheduleId=scheduleValue AND p.ItemID=t.ItemID);
 INSERT INTO ScheduleActionLog(ScheduleId,Action,ActionBy) VALUES(scheduleValue,'{action.upper()}',{actor});"""
        emit('CMS_SP_Schedule_'+action,body,'DECLARE endValue DATETIME; DECLARE openValue DATETIME; DECLARE closeValue DATETIME; DECLARE scheduleValue INT;',True)
    filters="NOT IsDeleted AND (COALESCE(p_ShowId,0)=0 OR ShowID=p_ShowId) AND (COALESCE(p_HallId,0)=0 OR HallId=p_HallId) AND (p_Keyword IS NULL OR p_Keyword='' OR ShowName LIKE CONCAT('%',p_Keyword,'%') OR HallName LIKE CONCAT('%',p_Keyword,'%')) AND (p_Status IS NULL OR p_Status IN ('','ALL') OR Status=p_Status) AND (p_FromDate IS NULL OR StartTime>=p_FromDate) AND (p_ToDate IS NULL OR StartTime<=p_ToDate)"
    emit('CMS_SP_Schedule_GetList',paging()+f' SELECT COUNT(*) INTO p_TotalRecords FROM LocalScheduleRows WHERE {filters}; IF COALESCE(p_ReturnResultSet,1)=1 THEN SELECT * FROM LocalScheduleRows WHERE {filters} ORDER BY StartTime,ScheduleId LIMIT pageSize OFFSET skipRows; END IF;',PAGE)
    emit('CMS_SP_Schedule_GetById',read_guard+'''
 SELECT * FROM LocalScheduleRows WHERE ScheduleId=p_ScheduleId;
 SELECT t.HallSeatTypeId,t.Color,t.DefaultPrice,(p.Price<>t.DefaultPrice) AS IsOverridePrice,p.ItemID AS ItemPriceID,p.ItemID,i.ItemCode,t.SeatTypeName,p.Price,p.ValidFrom FROM SchedulePrices p JOIN Items i ON i.ItemID=p.ItemID JOIN HallSeatType t ON t.ItemID=p.ItemID WHERE p.ScheduleId=p_ScheduleId ORDER BY t.SortOrder,t.HallSeatTypeId;
 SELECT CAST(NULL AS SIGNED) AS RuleId,CAST(NULL AS CHAR) AS RuleName WHERE FALSE;
 SELECT * FROM ScheduleActionLog WHERE ScheduleId=p_ScheduleId ORDER BY LogID DESC;
 SELECT s.ShowSeatID,m.SeatName,t.SeatTypeName,s.Status,s.LockReason,s.LockedBy,s.LockedAt FROM ShowSeats s JOIN SeatMap m ON m.SeatID=s.SeatID JOIN HallSeatType t ON t.HallSeatTypeId=m.HallSeatTypeId WHERE s.ScheduleId=p_ScheduleId AND s.Status='BLOCKED' ORDER BY s.ShowSeatID;''')
    calendar="NOT IsDeleted AND YEAR(StartTime)=p_Year AND MONTH(StartTime)=p_Month AND (COALESCE(p_ShowId,0)=0 OR ShowID=p_ShowId) AND (COALESCE(p_HallId,0)=0 OR HallId=p_HallId) AND (p_Status IS NULL OR p_Status IN ('','ALL') OR Status=p_Status)"
    emit('CMS_SP_Schedule_GetCalendar',reject('p_Year IS NULL OR p_Year<2000 OR p_Year>2200 OR p_Month IS NULL OR p_Month<1 OR p_Month>12',write=False)+f" SELECT DATE(StartTime) AS PerformDate,COUNT(*) AS ScheduleCount,JSON_ARRAYAGG(JSON_OBJECT('ScheduleId',ScheduleId,'ShowName',ShowName,'StartTime',StartTime,'Status',Status)) AS SchedulesJson FROM LocalScheduleRows WHERE {calendar} GROUP BY DATE(StartTime) ORDER BY PerformDate; SELECT s.*,DATE(s.StartTime) AS PerformDate FROM LocalScheduleRows s WHERE {calendar} ORDER BY StartTime,ScheduleId;")
    seat_json="SELECT COALESCE(JSON_ARRAYAGG(JSON_OBJECT('SeatID',SeatID,'ShowSeatID',ShowSeatID,'SeatName',SeatName,'RowName',RowName,'SeatNumber',SeatNumber,'HallSeatTypeId',HallSeatTypeId,'SeatType',SeatType,'Color',Color,'CurrentPrice',CurrentPrice,'SeatStatus',SeatStatus,'HtmlCssClass',HtmlCssClass,'GridRow',GridRow,'GridColumn',GridColumn,'Pos_X',Pos_X,'Pos_Y',Pos_Y,'Width',Width,'Height',Height)),JSON_ARRAY()) AS SeatMapJson FROM LocalShowSeatRows WHERE ScheduleId=p_ScheduleId;"
    emit('CMS_SP_Schedule_GetSeatMap_JSON',read_guard+' SELECT h.BackgroundImageUrl INTO p_BackgroundImageUrl FROM ShowSchedules s JOIN Halls h ON h.HallId=s.HallId WHERE s.ScheduleId=p_ScheduleId; '+seat_json)
    prices=guard+reject('p_PriceJson IS NULL OR NOT JSON_VALID(p_PriceJson)','JSON giá không hợp lệ')+reject("JSON_TYPE(CAST(p_PriceJson AS JSON))<>'ARRAY' OR JSON_LENGTH(p_PriceJson)=0",'Cần ít nhất một giá')
    prices+=reject("p_DynamicRuleIdsJson IS NOT NULL AND p_DynamicRuleIdsJson<>'' AND (NOT JSON_VALID(p_DynamicRuleIdsJson) OR p_DynamicRuleIdsJson<>'[]')",'Quy tắc giá động chưa bật trong local',-2)
    prices+=reject("EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND Status IN ('ENDED','CANCELED','RUNNING'))",'Trạng thái không cho phép sửa giá',-2)
    prices+=''' DROP TEMPORARY TABLE IF EXISTS LocalP2Prices;
 CREATE TEMPORARY TABLE LocalP2Prices AS SELECT * FROM JSON_TABLE(p_PriceJson,'$[*]' COLUMNS(ItemID INT PATH '$.ItemID' NULL ON EMPTY,Price DECIMAL(20,4) PATH '$.Price' NULL ON EMPTY)) t;
 '''+reject('EXISTS(SELECT 1 FROM LocalP2Prices t WHERE t.ItemID IS NULL OR t.Price IS NULL OR t.Price<0 OR t.Price<>FLOOR(t.Price) OR t.Price>9223372036854775807 OR NOT EXISTS(SELECT 1 FROM SchedulePrices p WHERE p.ScheduleId=p_ScheduleId AND p.ItemID=t.ItemID))','Item hoặc giá không hợp lệ')
    prices+=reject('EXISTS(SELECT 1 FROM LocalP2Prices GROUP BY ItemID HAVING COUNT(*)>1)','Item bị trùng')
    prices+=''' INSERT INTO SchedulePriceHistory(ScheduleId,ItemID,OldPrice,NewPrice,CreatedBy,Reason) SELECT p.ScheduleId,p.ItemID,p.Price,t.Price,p_ModifiedBy,'Cập nhật giá cơ bản' FROM SchedulePrices p JOIN LocalP2Prices t ON t.ItemID=p.ItemID WHERE p.ScheduleId=p_ScheduleId AND p.Price<>t.Price;
 UPDATE SchedulePrices p JOIN LocalP2Prices t ON t.ItemID=p.ItemID SET p.Price=t.Price,p.ValidFrom=NOW() WHERE p.ScheduleId=p_ScheduleId;
 INSERT INTO ScheduleActionLog(ScheduleId,Action,ActionBy) VALUES(p_ScheduleId,'SET_PRICE',p_ModifiedBy);
 DROP TEMPORARY TABLE LocalP2Prices;'''
    emit('CMS_SP_Schedule_SetPrice',prices,write=True)
    emit('CMS_SP_Schedule_GetPriceHistory',read_guard+" SELECT h.*,i.ItemName,h.NewPrice-h.OldPrice AS PriceDelta,'Giá cơ bản' AS LogTypeName,NULL AS RuleId,NULL AS RuleName,NULL AS RuleTypeName,NULL AS AdjustmentDesc FROM SchedulePriceHistory h JOIN Items i ON i.ItemID=h.ItemID WHERE h.ScheduleId=p_ScheduleId AND (p_LogType IS NULL OR p_LogType IN ('','ALL') OR h.LogType=p_LogType) ORDER BY h.HistoryID DESC;")
    for action in ['Lock','Unlock']:
        actor='p_LockedBy' if action=='Lock' else 'p_UnlockedBy'
        body=guard+reject("EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND Status IN ('ENDED','CANCELED'))",'Lịch đã kết thúc',-2)+reject('p_SeatIdsJson IS NULL OR NOT JSON_VALID(p_SeatIdsJson)','JSON ghế không hợp lệ')+reject("JSON_TYPE(CAST(p_SeatIdsJson AS JSON))<>'ARRAY' OR JSON_LENGTH(p_SeatIdsJson)=0",'Cần danh sách ghế')
        body+=" DROP TEMPORARY TABLE IF EXISTS LocalP2Locks; CREATE TEMPORARY TABLE LocalP2Locks AS SELECT ID FROM JSON_TABLE(p_SeatIdsJson,'$[*]' COLUMNS(ID BIGINT PATH '$')) t;"
        body+=reject('EXISTS(SELECT 1 FROM LocalP2Locks t WHERE t.ID IS NULL OR NOT EXISTS(SELECT 1 FROM ShowSeats s WHERE s.ScheduleId=p_ScheduleId AND s.ShowSeatID=t.ID))','Ghế không thuộc lịch')
        body+=reject('EXISTS(SELECT 1 FROM LocalP2Locks GROUP BY ID HAVING COUNT(*)>1)','Ghế bị trùng')
        before='AVAILABLE' if action=='Lock' else 'BLOCKED'
        after='BLOCKED' if action=='Lock' else 'AVAILABLE'
        body+=reject("EXISTS(SELECT 1 FROM ShowSeats s JOIN LocalP2Locks t ON t.ID=s.ShowSeatID WHERE s.Status<>'"+before+"')",'Trạng thái ghế không cho phép',-2)
        assignments="LockReason=p_LockReason,LockedBy=p_LockedBy,LockedAt=NOW()" if action=='Lock' else 'LockReason=NULL,LockedBy=NULL,LockedAt=NULL'
        body+=f" UPDATE ShowSeats s JOIN LocalP2Locks t ON t.ID=s.ShowSeatID SET s.Status='{after}',{assignments}; INSERT INTO ScheduleActionLog(ScheduleId,Action,ActionBy) VALUES(p_ScheduleId,'{action.upper()}_SEATS',{actor}); DROP TEMPORARY TABLE LocalP2Locks;"
        emit('CMS_SP_Schedule_'+action+'Seats',body,write=True)
    emit('CMS_SP_Schedule_Delete',guard+reject("EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND Status<>'READY') OR EXISTS(SELECT 1 FROM ShowSeats WHERE ScheduleId=p_ScheduleId AND Status NOT IN ('AVAILABLE','BLOCKED'))",'Không thể xóa lịch đã hoạt động',-2)+" UPDATE ShowSchedules SET IsDeleted=1,LastModify=NOW(),ModifiedBy=p_ModifiedBy WHERE ScheduleId=p_ScheduleId; INSERT INTO ScheduleActionLog(ScheduleId,Action,ActionBy) VALUES(p_ScheduleId,'DELETE',p_ModifiedBy);",write=True)
    transition=guard+reject("p_Status IS NULL OR p_Status NOT IN ('READY','OPEN_SALE','PAUSED','SOLD_OUT','CLOSE_SALE','RUNNING','ENDED')",'Hủy và hoàn tiền đang hoãn trong local',-2)
    transition+=reject("EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND Status IN ('ENDED','CANCELED') AND Status<>p_Status)",'Lịch đã kết thúc',-2)
    transition+=reject("p_Status='OPEN_SALE' AND NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND Status IN ('READY','OPEN_SALE','PAUSED') AND NOW()>=OpenSaleTime AND NOW()<CloseSaleTime)",'Chưa trong thời gian mở bán',-2)
    transition+=reject("p_Status='PAUSED' AND NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND Status IN ('READY','OPEN_SALE','PAUSED'))",'Không thể tạm dừng lịch đã diễn',-2)
    transition+=reject("p_Status='READY' AND EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND Status<>'READY')",'Không chuyển ngược về chờ bán',-2)
    transition+=reject("p_Status='RUNNING' AND NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOW()>=StartTime AND NOW()<EndTime)",'Chưa trong thời gian biểu diễn',-2)
    transition+=reject("p_Status='ENDED' AND NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOW()>=EndTime)",'Lịch chưa kết thúc',-2)
    transition+=reject("p_Status='CLOSE_SALE' AND NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOW()>=CloseSaleTime AND NOW()<StartTime)",'Chưa trong thời gian đóng bán',-2)
    transition+=reject("p_Status='SOLD_OUT' AND (EXISTS(SELECT 1 FROM ShowSeats WHERE ScheduleId=p_ScheduleId AND Status='AVAILABLE') OR NOT EXISTS(SELECT 1 FROM ShowSeats WHERE ScheduleId=p_ScheduleId AND Status IN ('SOLD','PAID')))",'Ghế khóa không phải vé đã bán',-2)
    transition+=" UPDATE ShowSchedules SET Status=p_Status,LastModify=NOW(),ModifiedBy=p_ModifiedBy WHERE ScheduleId=p_ScheduleId; INSERT INTO ScheduleActionLog(ScheduleId,Action,Reason,ActionBy) VALUES(p_ScheduleId,'STATUS',p_Status,p_ModifiedBy);"
    emit('CMS_SP_Schedule_ChangeStatus',transition,write=True)
    emit('CMS_SP_Schedule_AutoUpdateStatus',"UPDATE ShowSchedules SET Status=CASE WHEN NOW()>=EndTime THEN 'ENDED' WHEN NOW()>=StartTime THEN 'RUNNING' WHEN Status IN ('PAUSED','SOLD_OUT') THEN Status WHEN NOW()>=CloseSaleTime THEN 'CLOSE_SALE' WHEN NOW()>=OpenSaleTime THEN 'OPEN_SALE' ELSE 'READY' END WHERE NOT IsDeleted AND Status NOT IN ('CANCELED','ENDED');",write=True)
