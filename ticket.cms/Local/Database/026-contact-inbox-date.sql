-- DEC-A20: approved local contact inbox date boundary; apply this migration separately.
USE ticket_local;
DELIMITER $$
DROP PROCEDURE IF EXISTS CMS_SP_ContactSubmission_GetList$$
CREATE PROCEDURE CMS_SP_ContactSubmission_GetList(IN p_Keyword VARCHAR(100),
    IN p_FormType VARCHAR(50),
    IN p_Status VARCHAR(30),
    IN p_FromDate DATETIME,
    IN p_ToDate DATETIME,
    IN p_PageIndex INT,
    IN p_PageSize INT,
    OUT p_TotalRecords INT,
    OUT p_TotalPages INT,
    OUT p_TotalPending INT,
    OUT p_TotalContacted INT)
main: BEGIN
    DECLARE pageSize INT; DECLARE skipRows BIGINT; DECLARE endDate DATETIME(6);
    DECLARE EXIT HANDLER FOR 1062 BEGIN RESIGNAL; END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
    SET p_TotalRecords = 0; SET p_TotalPages = 0; SET p_TotalPending = 0; SET p_TotalContacted = 0;
    
    SET endDate=p_ToDate;
    IF TIME(p_ToDate)='23:59:59' THEN
        SET endDate=TIMESTAMPADD(MICROSECOND,999999,CAST(p_ToDate AS DATETIME(6)));
    END IF;
    IF p_PageIndex IS NULL OR p_PageSize IS NULL OR p_PageIndex<1 OR p_PageSize<1 OR p_PageSize>100000 OR p_PageIndex>100000 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Invalid local pagination'; END IF;
    SET pageSize=p_PageSize; SET skipRows=(CAST(p_PageIndex AS SIGNED)-1)*pageSize;
        SELECT COUNT(*),COALESCE(SUM(Status='PENDING'),0),COALESCE(SUM(Status='CONTACTED'),0) INTO p_TotalRecords,p_TotalPending,p_TotalContacted FROM ContactSubmissions WHERE NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR CONCAT(FullName,' ',PhoneNumber,' ',Email) LIKE CONCAT('%',p_Keyword,'%')) AND (p_FormType IS NULL OR p_FormType='' OR p_FormType='ALL' OR FormType=p_FormType) AND (p_Status IS NULL OR p_Status='' OR p_Status='ALL' OR Status=p_Status) AND (p_FromDate IS NULL OR CreatedDate>=p_FromDate) AND (p_ToDate IS NULL OR CreatedDate<=endDate);
        SET p_TotalPages=CEIL(p_TotalRecords/pageSize);
        SELECT SubmissionId,CreatedDateText AS CreatedDate,FullName,PhoneNumber,Email,FormType,FormTypeDisplay,ContentDetail,Status,StatusDisplay,AdminNote,DATE_FORMAT(ContactedAt,'%Y-%m-%d %H:%i:%s') AS ContactedAt,ContactedBy,InterestedProject,InterestedCourse,AppliedPosition,CvFileUrl,Message,IpAddress FROM LocalSubmissionRows WHERE NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR CONCAT(FullName,' ',PhoneNumber,' ',Email) LIKE CONCAT('%',p_Keyword,'%')) AND (p_FormType IS NULL OR p_FormType='' OR p_FormType='ALL' OR FormType=p_FormType) AND (p_Status IS NULL OR p_Status='' OR p_Status='ALL' OR Status=p_Status) AND (p_FromDate IS NULL OR CreatedDate>=p_FromDate) AND (p_ToDate IS NULL OR CreatedDate<=endDate) ORDER BY CreatedDate DESC,SubmissionId DESC LIMIT pageSize OFFSET skipRows;
        
    
END$$
DELIMITER ;
INSERT IGNORE INTO SchemaVersions(Version,Description) VALUES(11,'Inclusive local contact inbox end date');
