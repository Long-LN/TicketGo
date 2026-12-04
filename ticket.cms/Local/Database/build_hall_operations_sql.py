"""DEC-A23 hall immutability, zero base price and metadata-only local update."""
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parent
NAMES = ('CMS_SP_Hall_Save_Wizard', 'CMS_SP_Hall_Update', 'CMS_SP_Hall_Delete', 'CMS_SP_Hall_ChangeStatus',
         'CMS_SP_Hall_ImportSeatMap', 'CMS_SP_Hall_UpdateSeatCoordinates', 'Local_SP_Hall_SaveAtomic')
METADATA_NAME = 'Local_SP_Hall_UpdateMetadata'


def procedure(source, name):
    start = source.index('DROP PROCEDURE IF EXISTS ' + name + '$$')
    end = source.index('\nEND$$', start) + len('\nEND$$')
    return source[start:end]


def hall_view(source):
    start = source.index('CREATE OR REPLACE VIEW LocalHallRows')
    end = source.find('\nCREATE OR REPLACE VIEW ', start + 1)
    if end < 0:
        end = source.index('\nDELIMITER ', start + 1)
    return source[start:end].strip()


def generate():
    base = (ROOT / '014-performance-procedures.sql').read_text(encoding='utf-8')
    atomic = (ROOT / '021-hall-save-atomic.sql').read_text(encoding='utf-8')
    routines = {}
    for name in NAMES:
        block = procedure(atomic if name.startswith('Local_') else base, name)
        block = block.replace("WHERE HallId=p_HallId AND Status<>'CANCELED'", 'WHERE HallId=p_HallId')
        if name == 'CMS_SP_Hall_Save_Wizard':
            marker = 'START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;'
            guard = " IF EXISTS(SELECT 1 FROM ShowSchedules WHERE HallId=p_HallId) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Sơ đồ đã được sử dụng; chỉ sửa tên và ghi chú bằng chức năng riêng'; LEAVE main; END IF;"
            if guard not in block:
                block = block.replace(marker, marker + guard, 1)
        if name == 'CMS_SP_Hall_ChangeStatus':
            block = block.replace("Status NOT IN ('ENDED','CANCELED')", "Status<>'CANCELED' AND EndTime>NOW()")
        block = block.replace('Price IS NULL OR Price<=0 OR Price<>FLOOR(Price)', 'Price IS NULL OR Price<0 OR Price<>FLOOR(Price)')
        block = block.replace('Giá mặc định phải là số nguyên dương', 'Giá mặc định phải là số nguyên không âm')
        routines[name] = block
    view = hall_view((ROOT / '013-performance-schema.sql').read_text(encoding='utf-8'))
    view = view.replace("s.HallId=h.HallId AND NOT s.IsDeleted AND s.Status<>'CANCELED')", 's.HallId=h.HallId)')
    view = view.replace("s.HallId=h.HallId AND s.Status<>'CANCELED')", 's.HallId=h.HallId)')
    view = view.replace("s.Status NOT IN ('ENDED','CANCELED')", "s.Status<>'CANCELED' AND s.EndTime>NOW()")
    old_actions = "CASE WHEN EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.HallId=h.HallId) THEN 'VIEW' ELSE 'VIEW,EDIT,DELETE,OPEN,CLOSE' END AS AllowedActions"
    new_actions = "CASE WHEN h.Status='CLOSED' THEN 'VIEW,OPEN' WHEN EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.HallId=h.HallId AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.EndTime>NOW()) THEN 'VIEW' WHEN EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.HallId=h.HallId) THEN 'VIEW,CLOSE' ELSE 'VIEW,EDIT,DELETE,OPEN,CLOSE' END AS AllowedActions"
    if old_actions not in view and new_actions not in view:
        raise RuntimeError('Unexpected hall view; refuse generation.')
    view = view.replace(old_actions, new_actions)
    metadata = """DROP PROCEDURE IF EXISTS Local_SP_Hall_UpdateMetadata$$
CREATE PROCEDURE Local_SP_Hall_UpdateMetadata(IN p_HallId INT,IN p_HallName VARCHAR(200),IN p_Note VARCHAR(500),IN p_UpdatedBy VARCHAR(50),OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
 DECLARE mutexID INT;
 DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_ResponseCode=-99,p_ResponseMessage='Lỗi DB local'; END;
 SET p_ResponseCode=1,p_ResponseMessage='Đã cập nhật tên và ghi chú rạp';
 START TRANSACTION;
 SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
 IF COALESCE(TRIM(p_HallName),'')='' THEN ROLLBACK; SET p_ResponseCode=-1,p_ResponseMessage='Tên rạp bắt buộc'; LEAVE main; END IF;
 IF NOT EXISTS(SELECT 1 FROM Halls WHERE HallId=p_HallId AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-2,p_ResponseMessage='Rạp không tồn tại'; LEAVE main; END IF;
 IF EXISTS(SELECT 1 FROM Halls h JOIN Halls currentHall ON currentHall.HallId=p_HallId WHERE h.VenueId=currentHall.VenueId AND h.HallName=TRIM(p_HallName) AND h.HallId<>p_HallId AND NOT h.IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-4,p_ResponseMessage='Tên rạp bị trùng'; LEAVE main; END IF;
 UPDATE Halls SET HallName=TRIM(p_HallName),Note=p_Note,UpdatedDate=NOW(),UpdatedBy=p_UpdatedBy WHERE HallId=p_HallId;
 COMMIT;
END$$"""
    # Target only the original >0 constraint. Replays leave the reviewed >=0 constraint untouched.
    constraint = """SET @opsOldPriceCheck=(SELECT c.CONSTRAINT_NAME FROM information_schema.CHECK_CONSTRAINTS c JOIN information_schema.TABLE_CONSTRAINTS t ON t.CONSTRAINT_SCHEMA=c.CONSTRAINT_SCHEMA AND t.CONSTRAINT_NAME=c.CONSTRAINT_NAME WHERE t.TABLE_SCHEMA=DATABASE() AND t.TABLE_NAME='hallseattype' AND REPLACE(REPLACE(LOWER(c.CHECK_CLAUSE),'`',''),' ','') IN ('(defaultprice>0)','defaultprice>0') LIMIT 1);
SET @opsPriceDDL=IF(@opsOldPriceCheck IS NULL,'DO 0',CONCAT('ALTER TABLE HallSeatType DROP CHECK `',REPLACE(@opsOldPriceCheck,'`','``'),'`, ADD CONSTRAINT Local_HallPrice_Nonnegative CHECK(DefaultPrice>=0)'));
PREPARE opsPriceStatement FROM @opsPriceDDL;
EXECUTE opsPriceStatement;
DEALLOCATE PREPARE opsPriceStatement;
"""
    return 'USE ticket_local;\n-- DEC-A23 items3/9/10/16. No business data rewrite.\n' + constraint + view + '\nDELIMITER $$\n' + '\n\n'.join(routines.values()) + '\n\n' + metadata + "\nDELIMITER ;\nINSERT INTO SchemaVersions(Version,Description) VALUES(13,'Local hall used-map protection metadata and zero base price') ON DUPLICATE KEY UPDATE Description=Description;\n"


if __name__ == '__main__':
    (ROOT / '028-hall-operations.sql').write_text(generate(), encoding='utf-8')
