"""Compose the approved local hall transaction from the existing reviewed P2 bodies."""

from pathlib import Path
import re

ROOT = Path(__file__).resolve().parent
source = (ROOT / '014-performance-procedures.sql').read_text(encoding='utf-8')


def write_body(name):
    procedure = re.search(r'CREATE PROCEDURE ' + name + r'\(.*?END\$\$', source, re.S).group()
    body = procedure.split('START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;', 1)[1].rsplit('COMMIT;', 1)[0]
    return body.replace('ROLLBACK;', 'ROLLBACK; SET p_NewHallId=0;')


metadata = write_body('CMS_SP_Hall_Save_Wizard')
seats = write_body('CMS_SP_Hall_ImportSeatMap')
# Internal composition returns only the atomic output parameters, not preview result sets.
seats = seats[:seats.index(' SELECT t.SeatTypeName AS SeatType')] + ' DROP TEMPORARY TABLE LocalP2Seats;'
coordinates = write_body('CMS_SP_Hall_UpdateSeatCoordinates')

sql = '''USE ticket_local;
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
'''
sql += metadata + '\n SET p_HallId=p_NewHallId;\n' + seats + '\n' + coordinates
sql += '''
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
'''
(ROOT / '021-hall-save-atomic.sql').write_text(sql, encoding='utf-8')
print('Wrote 021; no SQL was applied.')
