USE ticket_local;
DELIMITER $$
DROP PROCEDURE IF EXISTS CMS_SP_User_GetList$$
CREATE PROCEDURE CMS_SP_User_GetList(IN p_Keyword VARCHAR(100),IN p_UserStatus VARCHAR(20),IN p_LimitFilter VARCHAR(20),IN p_FromDate DATETIME,IN p_ToDate DATETIME,IN p_PageIndex INT,IN p_PageSize INT,IN p_ReturnResultSet TINYINT,OUT p_TotalRecords INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(200))
main: BEGIN
DECLARE pageOffset BIGINT DEFAULT 0; SET p_TotalRecords=0,p_ResponseCode=-2,p_ResponseMessage='Bộ lọc không hợp lệ';
 IF p_PageIndex IS NULL OR p_PageIndex<1 OR p_PageSize IS NULL OR p_PageSize<1 OR p_PageSize>500 OR p_FromDate>p_ToDate OR COALESCE(p_UserStatus,'') NOT IN ('','ALL','-99','1','0','-2') OR COALESCE(p_LimitFilter,'') NOT IN ('','ALL','LIMITED','UNLIMITED') THEN LEAVE main; END IF;
 SET pageOffset=(p_PageIndex-1)*p_PageSize;
 SELECT COUNT(*) INTO p_TotalRecords FROM LocalCustomerRows WHERE NOT IsDeleted AND (COALESCE(p_Keyword,'')='' OR INSTR(LOWER(CONCAT_WS(' ',UserCode,Fullname,Email,Phone)),LOWER(TRIM(p_Keyword)))>0) AND (COALESCE(p_UserStatus,'') IN ('','ALL','-99') OR UserStatus=CAST(p_UserStatus AS SIGNED)) AND (p_FromDate IS NULL OR CreateAt>=p_FromDate) AND (p_ToDate IS NULL OR CreateAt<=TIMESTAMPADD(MICROSECOND,999999,CAST(p_ToDate AS DATETIME(6)))) AND (COALESCE(p_LimitFilter,'') IN ('','ALL','LIMITED'));
 SET p_ResponseCode=1,p_ResponseMessage='Thành công';
 IF COALESCE(p_ReturnResultSet,1)=1 THEN SELECT * FROM LocalCustomerRows WHERE NOT IsDeleted AND (COALESCE(p_Keyword,'')='' OR INSTR(LOWER(CONCAT_WS(' ',UserCode,Fullname,Email,Phone)),LOWER(TRIM(p_Keyword)))>0) AND (COALESCE(p_UserStatus,'') IN ('','ALL','-99') OR UserStatus=CAST(p_UserStatus AS SIGNED)) AND (p_FromDate IS NULL OR CreateAt>=p_FromDate) AND (p_ToDate IS NULL OR CreateAt<=TIMESTAMPADD(MICROSECOND,999999,CAST(p_ToDate AS DATETIME(6)))) AND (COALESCE(p_LimitFilter,'') IN ('','ALL','LIMITED')) ORDER BY UserId DESC LIMIT p_PageSize OFFSET pageOffset; END IF;
END$$

DROP PROCEDURE IF EXISTS CMS_SP_Ticket_GetList$$
CREATE PROCEDURE CMS_SP_Ticket_GetList(IN p_Keyword VARCHAR(200),IN p_ShowID INT,IN p_ScheduleId INT,IN p_OrderStatus VARCHAR(50),IN p_TransactionStatus VARCHAR(50),IN p_CustomerType VARCHAR(20),IN p_FromDate DATETIME,IN p_ToDate DATETIME,IN p_PageIndex INT,IN p_PageSize INT,OUT p_TotalRecords INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
DECLARE pageOffset BIGINT DEFAULT 0; SET p_TotalRecords=0,p_ResponseCode=-2,p_ResponseMessage='Bộ lọc không hợp lệ';
IF p_PageIndex IS NULL OR p_PageIndex<1 OR p_PageSize IS NULL OR p_PageSize<1 OR p_PageSize>500 OR p_FromDate>p_ToDate OR COALESCE(p_CustomerType,'') NOT IN ('','ALL','B2C','B2B') OR COALESCE(p_OrderStatus,'') NOT IN ('','ALL','INIT','PAID','FAILED','CANCELED') OR COALESCE(p_TransactionStatus,'') NOT IN ('','ALL','PENDING','SUCCESS','FAILED','SUSPECT','REFUNDED') THEN LEAVE main; END IF;
SET pageOffset=(p_PageIndex-1)*p_PageSize;
SELECT COUNT(*) INTO p_TotalRecords FROM LocalTicketOrderRows WHERE (COALESCE(p_Keyword,'')='' OR INSTR(LOWER(CONCAT_WS(' ',PaymentCode,ShowName,CustomerName,CustomerEmail,CustomerPhone,SeatNames)),LOWER(TRIM(p_Keyword)))>0) AND (p_ShowID IS NULL OR p_ShowID<=0 OR ShowID=p_ShowID) AND (p_ScheduleId IS NULL OR p_ScheduleId<=0 OR ScheduleId=p_ScheduleId) AND (COALESCE(p_CustomerType,'') IN ('','ALL') OR CustomerType=p_CustomerType) AND (COALESCE(p_OrderStatus,'') IN ('','ALL') OR OrderStatus=p_OrderStatus) AND (COALESCE(p_TransactionStatus,'') IN ('','ALL') OR TransactionStatus=p_TransactionStatus) AND (p_FromDate IS NULL OR CreatedAt>=p_FromDate) AND (p_ToDate IS NULL OR CreatedAt<=TIMESTAMPADD(MICROSECOND,999999,CAST(p_ToDate AS DATETIME(6))));
SELECT o.*,p_TotalRecords AS TotalRecords,FALSE AS CanCancel,TRUE AS CanViewDetail FROM LocalTicketOrderRows o WHERE (COALESCE(p_Keyword,'')='' OR INSTR(LOWER(CONCAT_WS(' ',PaymentCode,ShowName,CustomerName,CustomerEmail,CustomerPhone,SeatNames)),LOWER(TRIM(p_Keyword)))>0) AND (p_ShowID IS NULL OR p_ShowID<=0 OR ShowID=p_ShowID) AND (p_ScheduleId IS NULL OR p_ScheduleId<=0 OR ScheduleId=p_ScheduleId) AND (COALESCE(p_CustomerType,'') IN ('','ALL') OR CustomerType=p_CustomerType) AND (COALESCE(p_OrderStatus,'') IN ('','ALL') OR OrderStatus=p_OrderStatus) AND (COALESCE(p_TransactionStatus,'') IN ('','ALL') OR TransactionStatus=p_TransactionStatus) AND (p_FromDate IS NULL OR CreatedAt>=p_FromDate) AND (p_ToDate IS NULL OR CreatedAt<=TIMESTAMPADD(MICROSECOND,999999,CAST(p_ToDate AS DATETIME(6)))) ORDER BY CreatedAt DESC,OrderID DESC LIMIT p_PageSize OFFSET pageOffset;
SET p_ResponseCode=1,p_ResponseMessage='Thành công';
END$$
DELIMITER ;
INSERT INTO SchemaVersions(Version,Description) VALUES(18,'Include fractional timestamps in final operation filter second');
