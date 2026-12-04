"""Explicit local performance procedures; signatures originate in the supplied workbook."""
import json
from pathlib import Path
import unicodedata

ROOT=Path(__file__).resolve().parent
CATALOG=json.loads((ROOT.parents[3]/'Document/LocalDB/contract-details.json').read_text('utf-8'))
CONTRACTS={r['sp']:r for r in CATALOG['procedures'] if r['phase']=='P2'}
CONTRACTS['CMS_SP_Schedule_UnlockSeats']['spec']={
    'inputs':[{'name':'p_ScheduleId','direction':'IN','sql_type':'INT'},{'name':'p_SeatIdsJson','direction':'IN','sql_type':'LONGTEXT'},{'name':'p_UnlockedBy','direction':'IN','sql_type':'VARCHAR(50)'}],
    'outputs':[{'name':'p_ResponseCode','direction':'OUT','sql_type':'INT'},{'name':'p_ResponseMessage','direction':'OUT','sql_type':'VARCHAR(200)'}],
}
PROCEDURES=[]
MANIFEST=[]

def emit(name,body,declarations='',write=False):
    row=CONTRACTS[name]
    params=row['spec']['inputs']+row['spec']['outputs']
    names={p['name'].lower() for p in params}
    signature=',\n    '.join(p['direction']+' '+p['name']+' '+p['sql_type'] for p in params)
    defaults=['SET '+p['name']+'=0;' for p in row['spec']['outputs'] if p['sql_type'] in ('INT','BIGINT')]
    if 'p_responsecode' in names:defaults.append('SET p_ResponseCode=1;')
    if 'p_responsemessage' in names:defaults.append("SET p_ResponseMessage='Thành công';")
    error="SET p_ResponseCode=-99;" if 'p_responsecode' in names else 'RESIGNAL;'
    duplicate="SET p_ResponseCode=-3;" if 'p_responsecode' in names else 'RESIGNAL;'
    if 'p_responsemessage' in names:
        error+=" SET p_ResponseMessage='Lỗi DB local';"
        duplicate+=" SET p_ResponseMessage='Dữ liệu bị trùng';"
    rollback='ROLLBACK; ' if write else ''
    transaction='START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;' if write else ''
    PROCEDURES.append(f'''DROP PROCEDURE IF EXISTS {name}$$
CREATE PROCEDURE {name}({signature})
main: BEGIN
    {'DECLARE mutexID INT;' if write else ''}
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    {declarations}
    DECLARE EXIT HANDLER FOR 1062 BEGIN {rollback}{duplicate} END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; {rollback}INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('{name}',localErrorNumber,localErrorState); {error} END;
    {' '.join(defaults)}
    {transaction}
    {body}
    {'COMMIT;' if write else ''}
END$$''')
    MANIFEST.append({'sp':name,'spec_row':row['spec_row'],'parameters':params,'source_locations':row['source_locations']})

def reject(condition,message='Dữ liệu không hợp lệ',code=-1,write=True):
    return f"IF {condition} THEN {'ROLLBACK;' if write else ''} SET p_ResponseCode={code}; SET p_ResponseMessage='{message}'; LEAVE main; END IF;"

def paging():
    return reject('p_PageIndex IS NULL OR p_PageSize IS NULL OR p_PageIndex<1 OR p_PageSize<1 OR p_PageIndex>100000',write=False)+" SET pageSize=p_PageSize; SET skipRows=(CAST(p_PageIndex AS SIGNED)-1)*pageSize;"

PAGE='DECLARE pageSize INT; DECLARE skipRows BIGINT;'

# Uppercase ASCII SKU slugs match the wizard contract, including Vietnamese accents.
replacements=[]
for code in range(0x00c0,0x1f00):
    char=chr(code)
    plain=''.join(c for c in unicodedata.normalize('NFD',char) if not unicodedata.combining(c))
    if plain!=char and len(plain)==1 and plain.isascii() and plain.isalpha():
        replacements.append("SET label=REPLACE(label,CONVERT(0x"+char.encode().hex()+" USING utf8mb4),'"+plain+"');")
slug="""DROP FUNCTION IF EXISTS LocalP2SkuSlug$$
CREATE FUNCTION LocalP2SkuSlug(label VARCHAR(50)) RETURNS VARCHAR(100) DETERMINISTIC NO SQL
BEGIN
 SET label=REPLACE(REPLACE(label,'đ','d'),'Đ','D');
 %s
 RETURN TRIM(BOTH '_' FROM REGEXP_REPLACE(UPPER(label),'[^A-Z0-9]+','_'));
END$$"""%'\n '.join(replacements)

def venue_hall():
    filters="NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR VenueName LIKE CONCAT('%',p_Keyword,'%') OR VenueAddr LIKE CONCAT('%',p_Keyword,'%')) AND (p_Status IS NULL OR p_Status IN ('','ALL') OR Status=p_Status) AND (p_FromDate IS NULL OR CreatedDate>=p_FromDate) AND (p_ToDate IS NULL OR CreatedDate<=p_ToDate)"
    emit('CMS_SP_Venue_GetList',paging()+f" SELECT COUNT(*) INTO p_TotalRecords FROM Venues WHERE {filters}; SELECT * FROM LocalVenueRows WHERE {filters} ORDER BY VenueID DESC LIMIT pageSize OFFSET skipRows;",PAGE)
    emit('CMS_SP_Venue_GetById',reject('NOT EXISTS(SELECT 1 FROM Venues WHERE VenueID=p_VenueID AND NOT IsDeleted)','Địa điểm không tồn tại',write=False)+" SELECT * FROM LocalVenueRows WHERE VenueID=p_VenueID; SELECT h.* FROM LocalHallRows h WHERE h.VenueId=p_VenueID AND NOT h.IsDeleted ORDER BY h.HallId;")
    emit('CMS_SP_Venue_GetDropdown',"SELECT * FROM LocalVenueRows WHERE NOT IsDeleted AND Status='ACTIVE' ORDER BY VenueName,VenueID;")
    valid=reject("COALESCE(TRIM(p_VenueName),'')='' OR COALESCE(TRIM(p_VenueAddr),'')='' OR p_Status IS NULL OR p_Status NOT IN ('ACTIVE','PAUSED','INACTIVE')")
    valid+=reject('p_ProvinceId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM Provinces WHERE ProvinceID=p_ProvinceId)','Địa phương không tồn tại')
    valid+=reject("p_Status<>'ACTIVE' AND EXISTS(SELECT 1 FROM Halls h JOIN ShowSchedules s ON s.HallId=h.HallId WHERE h.VenueId=p_VenueID AND NOT h.IsDeleted AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.EndTime>NOW())",'Địa điểm còn lịch hoạt động',-5)
    valid+=reject("EXISTS(SELECT 1 FROM Venues WHERE NOT IsDeleted AND VenueName=TRIM(p_VenueName) AND VenueID<>COALESCE(p_VenueID,0))",'Tên địa điểm bị trùng',-3)
    emit('CMS_SP_Venue_Save',valid+"""
 IF COALESCE(p_VenueID,0)=0 THEN
 INSERT INTO Venues(VenueName,VenueAddr,ProvinceId,Status,Note,CreatedBy) VALUES(TRIM(p_VenueName),p_VenueAddr,p_ProvinceId,p_Status,p_Note,p_UpdatedBy); SET p_NewVenueID=LAST_INSERT_ID();
 ELSE
 """+reject('NOT EXISTS(SELECT 1 FROM Venues WHERE VenueID=p_VenueID AND NOT IsDeleted)','Địa điểm không tồn tại')+"""
 UPDATE Venues SET VenueName=TRIM(p_VenueName),VenueAddr=TRIM(p_VenueAddr),ProvinceId=COALESCE(p_ProvinceId,ProvinceId),Status=p_Status,Note=COALESCE(p_Note,Note),UpdatedDate=NOW(),UpdatedBy=p_UpdatedBy WHERE VenueID=p_VenueID;
 SET p_NewVenueID=p_VenueID; END IF;""",write=True)
    emit('CMS_SP_Venue_Delete',reject('NOT EXISTS(SELECT 1 FROM Venues WHERE VenueID=p_VenueID AND NOT IsDeleted)','Địa điểm không tồn tại',-2)+reject('EXISTS(SELECT 1 FROM Halls WHERE VenueId=p_VenueID AND NOT IsDeleted)','Địa điểm còn rạp',-3)+" UPDATE Venues SET IsDeleted=1,Status='INACTIVE',UpdatedDate=NOW(),UpdatedBy=p_UpdatedBy WHERE VenueID=p_VenueID;",write=True)
    emit('CMS_SP_Venue_ChangeStatus',reject("p_NewStatus IS NULL OR p_NewStatus NOT IN ('ACTIVE','PAUSED','INACTIVE')",'Trạng thái không hợp lệ',-3)+reject('NOT EXISTS(SELECT 1 FROM Venues WHERE VenueID=p_VenueID AND NOT IsDeleted)','Địa điểm không tồn tại',-4)+reject("p_NewStatus<>'ACTIVE' AND EXISTS(SELECT 1 FROM Halls h JOIN ShowSchedules s ON s.HallId=h.HallId WHERE h.VenueId=p_VenueID AND NOT h.IsDeleted AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.EndTime>NOW())",'Địa điểm còn lịch hoạt động',-5)+" UPDATE Venues SET Status=p_NewStatus,UpdatedDate=NOW(),UpdatedBy=p_UpdatedBy WHERE VenueID=p_VenueID;",write=True)
    hfilter="NOT IsDeleted AND (p_VenueId IS NULL OR p_VenueId=0 OR VenueId=p_VenueId) AND (p_Keyword IS NULL OR p_Keyword='' OR HallName LIKE CONCAT('%',p_Keyword,'%')) AND (p_Status IS NULL OR p_Status IN ('','ALL') OR DisplayStatus=CASE p_Status WHEN 'DANG_SD' THEN 'IN_USE' WHEN 'CHUA_SD' THEN 'UNUSED' WHEN 'DA_DONG' THEN 'CLOSED' ELSE p_Status END) AND (p_FromDate IS NULL OR CreatedDate>=p_FromDate) AND (p_ToDate IS NULL OR CreatedDate<=p_ToDate)"
    emit('CMS_SP_Hall_GetList',paging()+f" SELECT COUNT(*) INTO p_TotalRecords FROM LocalHallRows WHERE {hfilter}; SELECT * FROM LocalHallRows WHERE {hfilter} ORDER BY HallId DESC LIMIT pageSize OFFSET skipRows;",PAGE)
    hall_exists=reject('NOT EXISTS(SELECT 1 FROM Halls WHERE HallId=p_HallId AND NOT IsDeleted)','Rạp không tồn tại',write=False)
    emit('CMS_SP_Hall_GetById',hall_exists+' SELECT * FROM LocalHallRows WHERE HallId=p_HallId;')
    emit('CMS_SP_Hall_GetSeatMap',hall_exists+' SELECT * FROM LocalSeatRows WHERE HallId=p_HallId ORDER BY RowName,SeatNumber;')
    emit('CMS_SP_HallSeatType_GetByHall',hall_exists+' SELECT * FROM HallSeatType WHERE HallId=p_HallId AND NOT IsDeleted ORDER BY SortOrder,HallSeatTypeId;')

    wizard=reject('EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId)','Sơ đồ đã được sử dụng; chỉ sửa tên và ghi chú bằng chức năng riêng',-2)+reject("COALESCE(TRIM(p_HallName),'')=''",'Tên rạp bắt buộc',-1)
    wizard+=reject('p_VenueId IS NULL OR p_VenueId<=0','Mã địa điểm không hợp lệ',-2)
    wizard+=reject("NOT EXISTS(SELECT 1 FROM Venues WHERE VenueID=p_VenueId AND NOT IsDeleted AND Status='ACTIVE')",'Địa điểm chưa hoạt động',-3)
    wizard+=reject('COALESCE(p_HallId,0)>0 AND NOT EXISTS(SELECT 1 FROM Halls WHERE HallId=p_HallId AND NOT IsDeleted)','Rạp không tồn tại',-5)
    wizard+=reject('EXISTS(SELECT 1 FROM Halls h JOIN ShowSchedules s ON s.HallId=h.HallId WHERE h.HallId=p_HallId AND h.VenueId<>p_VenueId)','Không đổi địa điểm rạp đã có lịch',-9)
    wizard+=reject('EXISTS(SELECT 1 FROM Halls WHERE VenueId=p_VenueId AND HallName=TRIM(p_HallName) AND HallId<>COALESCE(p_HallId,0) AND NOT IsDeleted)','Tên rạp bị trùng',-4)
    wizard+=reject("p_Status IS NOT NULL AND p_Status NOT IN ('UNUSED','IN_USE','CLOSED')",'Trạng thái rạp không hợp lệ')
    wizard+=reject("p_Status='CLOSED' AND EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId AND NOT IsDeleted AND Status NOT IN ('ENDED','CANCELED'))",'Rạp còn lịch hoạt động',-2)
    wizard+=''' IF COALESCE(p_HallId,0)=0 THEN
 INSERT INTO Halls(VenueId,HallName,Capacity,Scale,BackgroundImageUrl,Note,Status,CreatedBy)
 VALUES(p_VenueId,TRIM(p_HallName),IF(COALESCE(p_Capacity,0)<=0,330,p_Capacity),p_Scale,p_BackgroundImageUrl,p_Note,COALESCE(p_Status,'UNUSED'),p_UpdatedBy);
 SET p_NewHallId=LAST_INSERT_ID();
 ELSE SET p_NewHallId=p_HallId;
 UPDATE Halls SET HallName=TRIM(p_HallName),VenueId=p_VenueId,Capacity=IF(COALESCE(p_Capacity,0)<=0,330,p_Capacity),Scale=p_Scale,BackgroundImageUrl=p_BackgroundImageUrl,Note=p_Note,Status=COALESCE(p_Status,Status),UpdatedDate=NOW(),UpdatedBy=p_UpdatedBy WHERE HallId=p_HallId; END IF;
 IF p_SeatTypesJson IS NOT NULL AND p_SeatTypesJson<>'' THEN
 '''+reject('NOT JSON_VALID(p_SeatTypesJson)','JSON loại ghế không hợp lệ',-7)
    wizard+=reject("JSON_TYPE(CAST(p_SeatTypesJson AS JSON))<>'ARRAY'",'Cấu hình loại ghế phải là mảng',-7)
    wizard+=''' DROP TEMPORARY TABLE IF EXISTS LocalP2Types;
 CREATE TEMPORARY TABLE LocalP2Types AS SELECT * FROM JSON_TABLE(p_SeatTypesJson,'$[*]' COLUMNS(TypeID INT PATH '$.HallSeatTypeId' NULL ON EMPTY,TypeName VARCHAR(50) PATH '$.SeatTypeName' NULL ON EMPTY,Price DECIMAL(20,4) PATH '$.DefaultPrice' NULL ON EMPTY,Color VARCHAR(20) PATH '$.Color' NULL ON EMPTY,SortOrder INT PATH '$.SortOrder' DEFAULT '0' ON EMPTY)) t;
 '''+reject("EXISTS(SELECT 1 FROM LocalP2Types WHERE COALESCE(TRIM(TypeName),'')='' OR LocalP2SkuSlug(TypeName)='' OR Color IS NULL OR Color NOT REGEXP '^#[0-9A-Fa-f]{6}$')",'Loại ghế không hợp lệ',-7)
    wizard+=reject('EXISTS(SELECT 1 FROM LocalP2Types GROUP BY TypeName HAVING COUNT(*)>1)','Loại ghế bị trùng',-7)
    wizard+=reject('EXISTS(SELECT 1 FROM LocalP2Types WHERE Price IS NULL OR Price<0 OR Price<>FLOOR(Price) OR Price>9223372036854775807)','Giá mặc định phải là số nguyên dương',-8)
    wizard+=reject('EXISTS(SELECT 1 FROM LocalP2Types t WHERE t.TypeID IS NOT NULL AND t.TypeID<>0 AND NOT EXISTS(SELECT 1 FROM HallSeatType h WHERE h.HallSeatTypeId=t.TypeID AND h.HallId=p_NewHallId AND h.SeatTypeName=t.TypeName))','Loại ghế không thuộc rạp',-7)
    wizard+=reject('EXISTS(SELECT 1 FROM HallSeatType t JOIN SeatMap s ON s.HallSeatTypeId=t.HallSeatTypeId WHERE t.HallId=p_NewHallId AND NOT s.IsDeleted AND NOT EXISTS(SELECT 1 FROM LocalP2Types n WHERE n.TypeName=t.SeatTypeName))','Loại ghế đang được sử dụng',-6)
    wizard+=''' UPDATE Items i JOIN HallSeatType t ON t.ItemID=i.ItemID SET i.Status=0 WHERE t.HallId=p_NewHallId AND NOT EXISTS(SELECT 1 FROM LocalP2Types n WHERE n.TypeName=t.SeatTypeName);
 UPDATE HallSeatType t SET t.IsDeleted=1 WHERE t.HallId=p_NewHallId AND NOT EXISTS(SELECT 1 FROM LocalP2Types n WHERE n.TypeName=t.SeatTypeName);
 INSERT INTO Items(ItemCode,ItemName) SELECT CONCAT('TCK_H',p_NewHallId,'_',LocalP2SkuSlug(TypeName)),CONCAT('Rạp ',p_NewHallId,' - ',TypeName) FROM LocalP2Types
 ON DUPLICATE KEY UPDATE Status=1,IsDeleted=0;
 INSERT INTO HallSeatType(HallId,SeatTypeName,DefaultPrice,Color,SortOrder,ItemID)
 SELECT p_NewHallId,t.TypeName,t.Price,t.Color,t.SortOrder,i.ItemID FROM LocalP2Types t JOIN Items i ON i.ItemCode=CONCAT('TCK_H',p_NewHallId,'_',LocalP2SkuSlug(t.TypeName))
 ON DUPLICATE KEY UPDATE DefaultPrice=VALUES(DefaultPrice),Color=VALUES(Color),SortOrder=VALUES(SortOrder),IsDeleted=0;
 DROP TEMPORARY TABLE LocalP2Types; END IF;'''
    emit('CMS_SP_Hall_Save_Wizard',wizard,write=True)
    emit('CMS_SP_Hall_Insert',"CALL CMS_SP_Hall_Save_Wizard(0,p_VenueId,p_HallName,330,NULL,NULL,p_Note,'UNUSED',p_SeatTypesJson,p_CreatedBy,p_NewHallId,p_ResponseCode,p_ResponseMessage);")
    emit('CMS_SP_Hall_Update',reject("EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId)",'Rạp đã có lịch diễn',-2,False)+hall_exists+''' SELECT h.VenueId,h.Capacity,h.Scale,h.BackgroundImageUrl,h.Status INTO venueID,capacityValue,scaleValue,imageValue,statusValue FROM Halls h WHERE h.HallId=p_HallId;
 CALL CMS_SP_Hall_Save_Wizard(p_HallId,venueID,p_HallName,capacityValue,scaleValue,imageValue,p_Note,statusValue,p_SeatTypesJson,p_UpdatedBy,newHallID,codeValue,messageValue); SET p_ResponseCode=codeValue,p_ResponseMessage=messageValue;''','DECLARE venueID INT; DECLARE capacityValue INT; DECLARE scaleValue VARCHAR(100); DECLARE imageValue VARCHAR(500); DECLARE statusValue VARCHAR(20); DECLARE newHallID INT; DECLARE codeValue INT; DECLARE messageValue VARCHAR(255);')
    emit('CMS_SP_Hall_Delete',reject('NOT EXISTS(SELECT 1 FROM Halls WHERE HallId=p_HallId AND NOT IsDeleted)','Rạp không tồn tại')+reject("EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId)",'Rạp đã có lịch diễn',-2)+" UPDATE Halls SET IsDeleted=1,Status='CLOSED',UpdatedDate=NOW(),UpdatedBy=p_DeletedBy WHERE HallId=p_HallId; UPDATE Items i JOIN HallSeatType t ON t.ItemID=i.ItemID SET i.Status=0 WHERE t.HallId=p_HallId;",write=True)
    emit('CMS_SP_Hall_ChangeStatus',reject("p_Action IS NULL OR p_Action NOT IN ('OPEN','CLOSE')")+reject('NOT EXISTS(SELECT 1 FROM Halls WHERE HallId=p_HallId AND NOT IsDeleted)','Rạp không tồn tại')+reject("p_Action='CLOSE' AND EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId AND NOT IsDeleted AND Status<>'CANCELED' AND EndTime>NOW())",'Rạp còn lịch hoạt động',-2)+" UPDATE Halls SET Status=IF(p_Action='CLOSE','CLOSED',IF(EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId),'IN_USE','UNUSED')),UpdatedDate=NOW(),UpdatedBy=p_UpdatedBy WHERE HallId=p_HallId;",write=True)

venue_hall()

# Seat import and performance modules append procedures before the final write.
from p2_seats import seat_procedures
seat_procedures(emit,reject)
from p2_shows import show_procedures
show_procedures(emit,reject,paging,PAGE)
from p2_schedules import schedule_procedures
schedule_procedures(emit,reject,paging,PAGE)
from p2_public import public_procedures
public_procedures(emit,reject,paging,PAGE)

# The reviewed DEC-A23 migration is canonical for local schedule policy and snapshot reads.
from build_hall_operations_sql import procedure
from build_schedule_operations_sql import NAMES as schedule_names, NEW_NAMES as new_schedule_names
schedule_operations=(ROOT/'030-schedule-operations.sql').read_text(encoding='utf-8')
for index,block in enumerate(PROCEDURES):
    for name in schedule_names:
        if block.startswith('DROP PROCEDURE IF EXISTS '+name+'$$'):
            PROCEDURES[index]=procedure(schedule_operations,name)
for name in new_schedule_names:
    PROCEDURES.append(procedure(schedule_operations,name))
    row=CONTRACTS.get(name)
    if row:
        MANIFEST.append({'sp':name,'spec_row':row['spec_row'],'parameters':row['spec']['inputs']+row['spec']['outputs'],'source_locations':row['source_locations']})

(ROOT/'014-performance-procedures.sql').write_text('USE ticket_local;\nDELIMITER $$\n'+slug+'\n\n'+'\n\n'.join(PROCEDURES)+'\nDELIMITER ;\n',encoding='utf-8')
(ROOT/'p2-contracts.json').write_text(json.dumps({'procedures':MANIFEST,'local_decisions':{'schedule_statuses':'Source vocabulary approved by user: READY/OPEN_SALE/PAUSED/SOLD_OUT/CLOSE_SALE/RUNNING/ENDED/CANCELED','show_categories_out':'Workbook signature, local-only DAO OUT addition approved by user'},'deferred':['SP_GetCheckoutSeatPrices','SP_GateWeb_GetActiveSchedules','SP_GateWeb_GetScheduleStats'],'partner_dropdown_callers':'Legacy Partner callers remain deferred; CMS/public use the complete workbook signatures.'},ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(json.dumps({'procedures':len(MANIFEST)}))
