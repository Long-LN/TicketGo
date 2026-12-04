USE ticket_local;
-- DEC-A23 items3/16. Preserve signature; no data rewrites.
DELIMITER $$
DROP PROCEDURE IF EXISTS CMS_SP_Venue_Save$$
CREATE PROCEDURE CMS_SP_Venue_Save(IN p_VenueID INT,
    IN p_VenueName VARCHAR(200),
    IN p_VenueAddr VARCHAR(300),
    IN p_ProvinceId INT,
    IN p_Status VARCHAR(20),
    IN p_Note VARCHAR(500),
    IN p_UpdatedBy VARCHAR(50),
    OUT p_NewVenueID INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Venue_Save',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_NewVenueID=0; SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF COALESCE(TRIM(p_VenueName),'')='' OR COALESCE(TRIM(p_VenueAddr),'')='' OR p_Status IS NULL OR p_Status NOT IN ('ACTIVE','PAUSED','INACTIVE') THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dữ liệu không hợp lệ'; LEAVE main; END IF;IF p_ProvinceId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM Provinces WHERE ProvinceID=p_ProvinceId) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Địa phương không tồn tại'; LEAVE main; END IF;IF p_Status<>'ACTIVE' AND EXISTS(SELECT 1 FROM Halls h JOIN ShowSchedules s ON s.HallId=h.HallId WHERE h.VenueId=p_VenueID AND NOT h.IsDeleted AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.EndTime>NOW()) THEN ROLLBACK; SET p_ResponseCode=-5; SET p_ResponseMessage='Địa điểm còn lịch hoạt động'; LEAVE main; END IF;IF EXISTS(SELECT 1 FROM Venues WHERE NOT IsDeleted AND VenueName=TRIM(p_VenueName) AND VenueID<>COALESCE(p_VenueID,0)) THEN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Tên địa điểm bị trùng'; LEAVE main; END IF;
 IF COALESCE(p_VenueID,0)=0 THEN
 INSERT INTO Venues(VenueName,VenueAddr,ProvinceId,Status,Note,CreatedBy) VALUES(TRIM(p_VenueName),p_VenueAddr,p_ProvinceId,p_Status,p_Note,p_UpdatedBy); SET p_NewVenueID=LAST_INSERT_ID();
 ELSE
 IF NOT EXISTS(SELECT 1 FROM Venues WHERE VenueID=p_VenueID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Địa điểm không tồn tại'; LEAVE main; END IF;
 UPDATE Venues SET VenueName=TRIM(p_VenueName),VenueAddr=TRIM(p_VenueAddr),ProvinceId=COALESCE(p_ProvinceId,ProvinceId),Status=p_Status,Note=COALESCE(p_Note,Note),UpdatedDate=NOW(),UpdatedBy=p_UpdatedBy WHERE VenueID=p_VenueID;
 SET p_NewVenueID=p_VenueID; END IF;
    COMMIT;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Venue_ChangeStatus$$
CREATE PROCEDURE CMS_SP_Venue_ChangeStatus(IN p_VenueID INT,
    IN p_NewStatus VARCHAR(20),
    IN p_UpdatedBy VARCHAR(50),
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE mutexID INT;
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; ROLLBACK; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('CMS_SP_Venue_ChangeStatus',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    START TRANSACTION; SELECT ID INTO mutexID FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF p_NewStatus IS NULL OR p_NewStatus NOT IN ('ACTIVE','PAUSED','INACTIVE') THEN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Trạng thái không hợp lệ'; LEAVE main; END IF;IF NOT EXISTS(SELECT 1 FROM Venues WHERE VenueID=p_VenueID AND NOT IsDeleted) THEN ROLLBACK; SET p_ResponseCode=-4; SET p_ResponseMessage='Địa điểm không tồn tại'; LEAVE main; END IF;IF p_NewStatus<>'ACTIVE' AND EXISTS(SELECT 1 FROM Halls h JOIN ShowSchedules s ON s.HallId=h.HallId WHERE h.VenueId=p_VenueID AND NOT h.IsDeleted AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.EndTime>NOW()) THEN ROLLBACK; SET p_ResponseCode=-5; SET p_ResponseMessage='Địa điểm còn lịch hoạt động'; LEAVE main; END IF; UPDATE Venues SET Status=p_NewStatus,UpdatedDate=NOW(),UpdatedBy=p_UpdatedBy WHERE VenueID=p_VenueID;
    COMMIT;
END$$
DELIMITER ;
INSERT INTO SchemaVersions(Version,Description) VALUES(12,'Local venue atomic save and active schedule guards') ON DUPLICATE KEY UPDATE Description=Description;
