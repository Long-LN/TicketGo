USE ticket_local;
DELIMITER $$
DROP PROCEDURE IF EXISTS CMS_SP_News_GetTree$$
CREATE PROCEDURE CMS_SP_News_GetTree(IN p_Keyword VARCHAR(200),
    IN p_Status VARCHAR(10),
    IN p_PageIndex INT,
    IN p_PageSize INT,
    OUT p_TotalRecords INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
DECLARE pageSize INT; DECLARE skipRows BIGINT;
DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
SET p_TotalRecords=0;
SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
IF p_Status IS NOT NULL AND p_Status NOT IN ('','ALL','ACTIVE','HIDDEN') THEN
            SET p_ResponseCode=-1; SET p_ResponseMessage='Trạng thái không hợp lệ'; LEAVE main;
        END IF;
        SET pageSize=LEAST(GREATEST(COALESCE(p_PageSize,50),1),1000);
        SET skipRows=(GREATEST(COALESCE(p_PageIndex,1),1)-1)*pageSize;
        SELECT (SELECT COUNT(*) FROM NewsCategories c WHERE NOT c.IsDeleted AND (p_Status IS NULL OR p_Status='' OR p_Status='ALL' OR c.Status=p_Status) AND (p_Keyword IS NULL OR p_Keyword='' OR c.CategoryName LIKE CONCAT('%',p_Keyword,'%') OR EXISTS(SELECT 1 FROM NewsArticles a WHERE a.CategoryID=c.CategoryID AND NOT a.IsDeleted AND (a.Title LIKE CONCAT('%',p_Keyword,'%') OR a.Description LIKE CONCAT('%',p_Keyword,'%')))))+
               (SELECT COUNT(*) FROM NewsArticles a JOIN NewsCategories c ON c.CategoryID=a.CategoryID WHERE NOT a.IsDeleted AND NOT c.IsDeleted AND (p_Status IS NULL OR p_Status='' OR p_Status='ALL' OR a.Status=p_Status) AND (p_Keyword IS NULL OR p_Keyword='' OR c.CategoryName LIKE CONCAT('%',p_Keyword,'%') OR a.Title LIKE CONCAT('%',p_Keyword,'%') OR a.Description LIKE CONCAT('%',p_Keyword,'%'))) INTO p_TotalRecords;
        WITH flat AS (
            SELECT 'CATEGORY' AS RowType,c.CategoryID,c.CategoryName,c.Status AS CategoryStatus,c.IsProtect,
                (SELECT COUNT(*) FROM NewsArticles n WHERE n.CategoryID=c.CategoryID AND NOT n.IsDeleted) AS ArticleCount,
                0 AS ArticleID,NULL AS Title,NULL AS Description,NULL AS ThumbnailUrl,NULL AS PublishedAt,c.Status,
                c.CreatedAt,c.CreatedBy,c.UpdatedAt,c.Slug,NULL AS SeoTitle,
                TRUE AS IsParent,0 AS ParentID,CONCAT('CAT_',c.CategoryID) AS UniqueKey,0 AS Level
            FROM NewsCategories c WHERE NOT c.IsDeleted AND (p_Status IS NULL OR p_Status='' OR p_Status='ALL' OR c.Status=p_Status) AND (p_Keyword IS NULL OR p_Keyword='' OR c.CategoryName LIKE CONCAT('%',p_Keyword,'%') OR EXISTS(SELECT 1 FROM NewsArticles a WHERE a.CategoryID=c.CategoryID AND NOT a.IsDeleted AND (a.Title LIKE CONCAT('%',p_Keyword,'%') OR a.Description LIKE CONCAT('%',p_Keyword,'%'))))
            UNION ALL
            SELECT 'ARTICLE',c.CategoryID,c.CategoryName,c.Status,c.IsProtect,
                (SELECT COUNT(*) FROM NewsArticles n WHERE n.CategoryID=c.CategoryID AND NOT n.IsDeleted),
                a.ArticleID,a.Title,a.Description,a.ThumbnailUrl,a.PublishedAt,a.Status,a.CreatedAt,a.CreatedBy,a.UpdatedAt,a.Slug,a.SeoTitle,
                FALSE,c.CategoryID,CONCAT('ART_',a.ArticleID),1
            FROM NewsArticles a JOIN NewsCategories c ON c.CategoryID=a.CategoryID WHERE NOT a.IsDeleted AND NOT c.IsDeleted AND (p_Status IS NULL OR p_Status='' OR p_Status='ALL' OR a.Status=p_Status) AND (p_Keyword IS NULL OR p_Keyword='' OR c.CategoryName LIKE CONCAT('%',p_Keyword,'%') OR a.Title LIKE CONCAT('%',p_Keyword,'%') OR a.Description LIKE CONCAT('%',p_Keyword,'%'))
        ) SELECT * FROM flat ORDER BY CategoryID,Level,ArticleID DESC LIMIT pageSize OFFSET skipRows;
END$$

DROP PROCEDURE IF EXISTS SP_Contact_Get$$
CREATE PROCEDURE SP_Contact_Get(IN p_ContactType VARCHAR(20))
main: BEGIN

DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;

SELECT Representative,Phone,Fax,Email,Address,LinkGMap,UpdatedAt FROM Contacts
        WHERE ContactType=COALESCE(NULLIF(TRIM(p_ContactType),''),'CUSTOMER') ORDER BY ContactID LIMIT 1;
END$$

DROP PROCEDURE IF EXISTS SP_News_GetList$$
CREATE PROCEDURE SP_News_GetList(IN p_CategoryID INT,
    IN p_PageIndex INT,
    IN p_PageSize INT,
    IN p_LimitPerCategory INT,
    OUT p_TotalRecords INT)
main: BEGIN
DECLARE pageSize INT; DECLARE skipRows BIGINT;
DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN RESIGNAL; END;
SET p_TotalRecords=0;
SET pageSize=LEAST(GREATEST(COALESCE(p_PageSize,20),1),1000);
        SET skipRows=(GREATEST(COALESCE(p_PageIndex,1),1)-1)*pageSize;
        SELECT COUNT(*) INTO p_TotalRecords FROM (SELECT n.*,ROW_NUMBER() OVER(PARTITION BY CategoryID ORDER BY PublishedAt DESC,ArticleID DESC) AS CategoryRank
        FROM LocalPublicNews n WHERE (COALESCE(p_CategoryID,0)=0 OR CategoryID=p_CategoryID)) ranked
        WHERE COALESCE(p_LimitPerCategory,0)<=0 OR CategoryRank<=p_LimitPerCategory;
        SELECT * FROM (SELECT n.*,ROW_NUMBER() OVER(PARTITION BY CategoryID ORDER BY PublishedAt DESC,ArticleID DESC) AS CategoryRank
        FROM LocalPublicNews n WHERE (COALESCE(p_CategoryID,0)=0 OR CategoryID=p_CategoryID)) ranked
        WHERE COALESCE(p_LimitPerCategory,0)<=0 OR CategoryRank<=p_LimitPerCategory
        ORDER BY PublishedAt DESC,ArticleID DESC LIMIT pageSize OFFSET skipRows;
END$$

DROP PROCEDURE IF EXISTS SP_B2C_GlobalSearch$$
CREATE PROCEDURE SP_B2C_GlobalSearch(IN p_Keyword VARCHAR(200),
    IN p_LimitPerType INT,
    IN p_Type VARCHAR(50),
    OUT p_TotalMatches INT,
    OUT p_ResponseCode INT,
    OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
DECLARE typeValue VARCHAR(50); DECLARE limitValue INT;
DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local'; END;
SET p_TotalMatches=0;
SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';
SET typeValue=UPPER(COALESCE(NULLIF(TRIM(p_Type),''),'ALL'));
        SET limitValue=COALESCE(p_LimitPerType,5);
        IF p_Keyword IS NULL OR CHAR_LENGTH(TRIM(p_Keyword))=0 OR CHAR_LENGTH(p_Keyword)>200
            OR limitValue<1 OR limitValue>50 OR typeValue NOT IN ('ALL','SHOW','VIDEO','NEWS','SERVICE') THEN
            SET p_ResponseCode=-1; SET p_ResponseMessage='Tham số tìm kiếm không hợp lệ'; LEAVE main;
        END IF;
        SET p_Keyword=TRIM(p_Keyword);
        SELECT COUNT(*) INTO p_TotalMatches FROM (
        SELECT 'SHOW' AS EntityType,'Sản phẩm nghệ thuật' AS EntityTypeName,sh.ShowID AS EntityId,
            sh.ShowName AS Title,sh.SubTitle,COALESCE(sh.AvatarUrl,'') AS ImageUrl,
            CONCAT('/show/',sh.ShowID) AS DetailUrl,sh.Director AS ExtraInfo,
            COALESCE(sh.ShortDescription,sh.ShowName) AS HighlightText,1 AS OrderWeight
        FROM LocalPublicShowRows sh WHERE NOT sh.IsDeleted AND sh.Status='READY' AND sh.NearestScheduleId IS NOT NULL
            AND CONCAT_WS(' ',sh.ShowName,sh.SubTitle,sh.Director,sh.Performers,sh.ShortDescription,sh.Description) LIKE CONCAT('%',p_Keyword,'%')
        UNION ALL
        SELECT 'VIDEO','Video',b.BannerID,COALESCE(NULLIF(b.Title,''),b.BannerName),b.Slogan,COALESCE(b.ImageUrl,''),b.VideoUrl,
            b.Description,COALESCE(b.Description,b.BannerName),2
        FROM Banners b JOIN BannerCategories c ON c.CategoryID=b.CategoryID
        WHERE NOT b.IsDeleted AND b.Status='ACTIVE' AND b.BannerType='VIDEO' AND NOT c.IsDeleted AND c.Status='ACTIVE'
            AND (b.VideoUrl REGEXP '^https://' OR b.VideoUrl REGEXP '^/[^/]' OR b.VideoUrl REGEXP '^http://localhost(:[0-9]+)?/')
            AND CONCAT_WS(' ',b.BannerName,b.Title,b.Description) LIKE CONCAT('%',p_Keyword,'%')
        UNION ALL
        SELECT 'NEWS','Tin tức',n.ArticleID,n.Title,n.CategoryName,COALESCE(n.ThumbnailUrl,''),CONCAT('/tin-tuc/',n.ArticleID),
            n.Description,COALESCE(n.Description,n.Title),3 FROM LocalPublicNews n
        WHERE CONCAT_WS(' ',n.Title,n.Description,n.CategoryName) LIKE CONCAT('%',p_Keyword,'%')
        UNION ALL
        SELECT 'SERVICE','Dịch vụ',s.ServiceId,s.Title,s.Description,COALESCE(s.Icon,''),
            COALESCE(NULLIF(s.LinkCta,''),CONCAT('/dich-vu/',s.ServiceId)),s.Content,COALESCE(s.Description,s.Title),4
        FROM SiteServices s WHERE NOT s.IsDeleted AND s.Status='ACTIVE'
            AND CONCAT_WS(' ',s.Title,s.Description,s.Content,s.DetailContent) LIKE CONCAT('%',p_Keyword,'%')
    ) matches
            WHERE typeValue='ALL' OR EntityType=typeValue;
        WITH matches AS (
        SELECT 'SHOW' AS EntityType,'Sản phẩm nghệ thuật' AS EntityTypeName,sh.ShowID AS EntityId,
            sh.ShowName AS Title,sh.SubTitle,COALESCE(sh.AvatarUrl,'') AS ImageUrl,
            CONCAT('/show/',sh.ShowID) AS DetailUrl,sh.Director AS ExtraInfo,
            COALESCE(sh.ShortDescription,sh.ShowName) AS HighlightText,1 AS OrderWeight
        FROM LocalPublicShowRows sh WHERE NOT sh.IsDeleted AND sh.Status='READY' AND sh.NearestScheduleId IS NOT NULL
            AND CONCAT_WS(' ',sh.ShowName,sh.SubTitle,sh.Director,sh.Performers,sh.ShortDescription,sh.Description) LIKE CONCAT('%',p_Keyword,'%')
        UNION ALL
        SELECT 'VIDEO','Video',b.BannerID,COALESCE(NULLIF(b.Title,''),b.BannerName),b.Slogan,COALESCE(b.ImageUrl,''),b.VideoUrl,
            b.Description,COALESCE(b.Description,b.BannerName),2
        FROM Banners b JOIN BannerCategories c ON c.CategoryID=b.CategoryID
        WHERE NOT b.IsDeleted AND b.Status='ACTIVE' AND b.BannerType='VIDEO' AND NOT c.IsDeleted AND c.Status='ACTIVE'
            AND (b.VideoUrl REGEXP '^https://' OR b.VideoUrl REGEXP '^/[^/]' OR b.VideoUrl REGEXP '^http://localhost(:[0-9]+)?/')
            AND CONCAT_WS(' ',b.BannerName,b.Title,b.Description) LIKE CONCAT('%',p_Keyword,'%')
        UNION ALL
        SELECT 'NEWS','Tin tức',n.ArticleID,n.Title,n.CategoryName,COALESCE(n.ThumbnailUrl,''),CONCAT('/tin-tuc/',n.ArticleID),
            n.Description,COALESCE(n.Description,n.Title),3 FROM LocalPublicNews n
        WHERE CONCAT_WS(' ',n.Title,n.Description,n.CategoryName) LIKE CONCAT('%',p_Keyword,'%')
        UNION ALL
        SELECT 'SERVICE','Dịch vụ',s.ServiceId,s.Title,s.Description,COALESCE(s.Icon,''),
            COALESCE(NULLIF(s.LinkCta,''),CONCAT('/dich-vu/',s.ServiceId)),s.Content,COALESCE(s.Description,s.Title),4
        FROM SiteServices s WHERE NOT s.IsDeleted AND s.Status='ACTIVE'
            AND CONCAT_WS(' ',s.Title,s.Description,s.Content,s.DetailContent) LIKE CONCAT('%',p_Keyword,'%')
    ), ranked AS (
            SELECT matches.*,ROW_NUMBER() OVER(PARTITION BY EntityType ORDER BY EntityId DESC) AS TypeRank FROM matches
            WHERE typeValue='ALL' OR EntityType=typeValue
        ) SELECT EntityType,EntityTypeName,EntityId,Title,SubTitle,ImageUrl,DetailUrl,ExtraInfo,HighlightText,OrderWeight
        FROM ranked WHERE TypeRank<=limitValue ORDER BY OrderWeight,EntityId DESC;
END$$
DELIMITER ;
INSERT IGNORE INTO SchemaVersions(Version,Description) VALUES(10,'Canonical local content reads and global search');
