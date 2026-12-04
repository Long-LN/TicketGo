USE ticket_local;
-- P2-01: user approved EndTime boundary, including running schedules.
-- Keep CMS historical aggregates separate from public discovery aggregates.
CREATE OR REPLACE VIEW LocalPublicScheduleRows AS
SELECT s.* FROM LocalScheduleRows s
JOIN Shows sh ON sh.ShowID=s.ShowID
JOIN Halls h ON h.HallId=s.HallId
JOIN Venues v ON v.VenueID=h.VenueId
WHERE NOT s.IsDeleted AND s.Status NOT IN ('ENDED','CANCELED') AND s.EndTime>NOW()
AND NOT sh.IsDeleted AND sh.Status='READY'
AND NOT h.IsDeleted AND h.Status<>'CLOSED'
AND NOT v.IsDeleted AND v.Status='ACTIVE';

CREATE OR REPLACE VIEW LocalPublicShowRows AS SELECT sh.*,
 (SELECT COUNT(*) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED') AS ScheduleCount,
 (SELECT MIN(s.StartTime) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED') AS FirstScheduleTime,
 (SELECT MAX(s.EndTime) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED') AS LastScheduleTime,
 (SELECT MIN(s.StartTime) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED') AS ExpectedStartDate,
 (SELECT MAX(s.EndTime) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED') AS ExpectedEndDate,
 (SELECT MIN(s.OpenSaleTime) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED') AS OpenDate,
 (SELECT MIN(s.StartTime) FROM LocalPublicScheduleRows s WHERE s.ShowID=sh.ShowID) AS NearestScheduleTime,
 (SELECT s.Duration FROM LocalPublicScheduleRows s WHERE s.ShowID=sh.ShowID ORDER BY s.StartTime,s.ScheduleId LIMIT 1) AS Duration,
 (SELECT s.ScheduleId FROM LocalPublicScheduleRows s WHERE s.ShowID=sh.ShowID ORDER BY s.StartTime,s.ScheduleId LIMIT 1) AS NearestScheduleId,
 (SELECT COUNT(*) FROM LocalPublicScheduleRows s WHERE s.ShowID=sh.ShowID AND s.Status='OPEN_SALE') AS OpenSaleScheduleCount,
 (SELECT MIN(s.MinPrice) FROM LocalPublicScheduleRows s WHERE s.ShowID=sh.ShowID) AS MinPrice,
 (SELECT GROUP_CONCAT(c.CategoryName ORDER BY c.CategoryID SEPARATOR ', ') FROM ShowCategories c JOIN ShowCategoryMapping m ON m.CategoryID=c.CategoryID WHERE m.ShowID=sh.ShowID) AS CategoryNames,
 COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('CategoryID',c.CategoryID,'CategoryName',c.CategoryName)) FROM ShowCategories c JOIN ShowCategoryMapping m ON m.CategoryID=c.CategoryID WHERE m.ShowID=sh.ShowID),JSON_ARRAY()) AS CategoryIdsJson,
 COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('CategoryID',c.CategoryID,'CategoryName',c.CategoryName)) FROM ShowCategories c JOIN ShowCategoryMapping m ON m.CategoryID=c.CategoryID WHERE m.ShowID=sh.ShowID),JSON_ARRAY()) AS CategoryJson,
 COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('GalleryID',g.GalleryID,'ImageUrl',g.ImageUrl,'SortOrder',g.SortOrder)) FROM ShowGallery g WHERE g.ShowID=sh.ShowID),JSON_ARRAY()) AS GalleryJson,
 COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('ScheduleId',s.ScheduleId,'HallName',s.HallName,'VenueName',s.VenueName,'StartTime',s.StartTime,'EndTime',s.EndTime,'Status',s.Status,'Duration',s.Duration,'AvailableSeats',s.AvailableSeats,'MinPrice',s.MinPrice)) FROM LocalPublicScheduleRows s WHERE s.ShowID=sh.ShowID),JSON_ARRAY()) AS SchedulesJson,
 TRUE AS IsOnlineSale,TRUE AS IsOfflineSale
 FROM Shows sh;

DELIMITER $$
DROP PROCEDURE IF EXISTS SP_B2C_GetHomeShows$$
CREATE PROCEDURE SP_B2C_GetHomeShows(IN p_Limit INT,
    IN p_CategoryID INT)
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    DECLARE limitValue INT;
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_B2C_GetHomeShows',localErrorNumber,localErrorState); RESIGNAL; END;
    
    
    SET limitValue=LEAST(GREATEST(COALESCE(p_Limit,10),1),50); SELECT sh.*,sh.CategoryNames AS ListCategoryName FROM LocalPublicShowRows sh WHERE NOT sh.IsDeleted AND sh.Status='READY' AND sh.NearestScheduleId IS NOT NULL AND (COALESCE(p_CategoryID,0)=0 OR EXISTS(SELECT 1 FROM ShowCategoryMapping m WHERE m.ShowID=sh.ShowID AND m.CategoryID=p_CategoryID)) ORDER BY sh.NearestScheduleTime,sh.ShowID LIMIT limitValue;
    
END$$
DELIMITER ;

DELIMITER $$
DROP PROCEDURE IF EXISTS SP_B2C_GetShowDetail$$
CREATE PROCEDURE SP_B2C_GetShowDetail(IN p_ShowID INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    
    DECLARE localErrorNumber INT;
    DECLARE localErrorState CHAR(5);
    
    DECLARE EXIT HANDLER FOR 1062 BEGIN SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng'; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN GET DIAGNOSTICS CONDITION 1 localErrorNumber=MYSQL_ERRNO,localErrorState=RETURNED_SQLSTATE; INSERT INTO LocalP2ProcedureErrors(RoutineName,ErrorNumber,SqlStateCode) VALUES('SP_B2C_GetShowDetail',localErrorNumber,localErrorState); SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
    SET p_ResponseCode=0; SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
    
    IF NOT EXISTS(SELECT 1 FROM Shows sh WHERE sh.ShowID=p_ShowID AND NOT sh.IsDeleted AND sh.Status='READY') THEN  SET p_ResponseCode=-1; SET p_ResponseMessage='Show không tồn tại'; LEAVE main; END IF; SELECT sh.*,sh.CategoryNames AS ListCategoryName,(SELECT s.HallName FROM LocalPublicScheduleRows s WHERE s.ScheduleId=sh.NearestScheduleId) AS NearestHallName FROM LocalPublicShowRows sh WHERE sh.ShowID=p_ShowID; SELECT s.ScheduleId,s.StartTime,s.HallName,s.AvailableSeats FROM LocalPublicScheduleRows s WHERE s.ShowID=p_ShowID ORDER BY s.StartTime,s.ScheduleId;
    
END$$
DELIMITER ;
INSERT IGNORE INTO SchemaVersions(Version,Description) VALUES(5,'Public home visibility and consistent active schedule aggregates');
