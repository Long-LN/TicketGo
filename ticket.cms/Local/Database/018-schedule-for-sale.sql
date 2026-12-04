USE ticket_local;
-- P2-02: read-only sale detail guard; no seed/user data changes.
DELIMITER $$
DROP PROCEDURE IF EXISTS SP_GetScheduleDetailForSale$$
CREATE PROCEDURE SP_GetScheduleDetailForSale(IN p_ScheduleId INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_GetScheduleDetailForSale',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM ShowSchedules WHERE ScheduleId=p_ScheduleId AND NOT IsDeleted) THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Lịch không tồn tại'; LEAVE main; END IF;IF NOT EXISTS(SELECT 1 FROM LocalScheduleRows s WHERE s.ScheduleId=p_ScheduleId AND s.Status IN ('OPEN_SALE','PAUSED') AND NOT s.IsDeleted AND s.Status NOT IN ('CANCELED','ENDED') AND EXISTS(SELECT 1 FROM Shows sh WHERE sh.ShowID=s.ShowID AND NOT sh.IsDeleted AND sh.Status='READY') AND EXISTS(SELECT 1 FROM Halls h JOIN Venues v ON v.VenueID=h.VenueId WHERE h.HallId=s.HallId AND NOT h.IsDeleted AND h.Status<>'CLOSED' AND NOT v.IsDeleted AND v.Status='ACTIVE')) THEN  SET p_ResponseCode=-2; SET p_ResponseMessage='Chưa mở bán'; LEAVE main; END IF; SELECT s.*,s.AvailableSeats AS SeatsAvailable,s.BlockedSeats AS LockedSeats FROM LocalScheduleRows s WHERE s.ScheduleId=p_ScheduleId;
    
END$$
DELIMITER ;
INSERT IGNORE INTO SchemaVersions(Version,Description) VALUES(4,'Guard local ForSale status and visible show/hall/venue');
