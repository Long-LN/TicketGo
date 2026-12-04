"""Explicit P1 procedures whose behavior is not ordinary single-row CRUD."""


def add_special_contracts(emit, reject, paging, page_declarations):
    emit('CMS_SP_SiteService_BatchReorder', """
        IF p_ServicesJson IS NULL OR JSON_TYPE(p_ServicesJson)<>'ARRAY' OR JSON_LENGTH(p_ServicesJson)>1000 THEN
            ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Danh sách không hợp lệ'; LEAVE main;
        END IF;
        IF (SELECT COUNT(DISTINCT ServiceId) FROM JSON_TABLE(p_ServicesJson,'$[*]' COLUMNS(ServiceId INT PATH '$.ServiceId')) items)<>JSON_LENGTH(p_ServicesJson) THEN
            ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Mã dịch vụ bị lặp'; LEAVE main;
        END IF;
        WHILE itemIndex<JSON_LENGTH(p_ServicesJson) DO
            SET item=JSON_EXTRACT(p_ServicesJson,CONCAT('$[',itemIndex,']'));
            SET serviceValue=cms_admin_local.LocalInt(item,'$.ServiceId');
            SET positionValue=cms_admin_local.LocalInt(item,'$.Position');
            IF positionValue IS NULL OR positionValue<1 OR positionValue>10 OR NOT EXISTS(SELECT 1 FROM SiteServices WHERE ServiceId=serviceValue AND NOT IsDeleted) THEN
                ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Dịch vụ hoặc vị trí không hợp lệ'; LEAVE main;
            END IF;
            UPDATE SiteServices SET Position=positionValue,UpdatedDate=NOW(6),UpdatedBy=p_UpdatedBy WHERE ServiceId=serviceValue;
            SET itemIndex=itemIndex+1;
        END WHILE;
        SET p_UpdatedCount=JSON_LENGTH(p_ServicesJson);
        """, 'DECLARE itemIndex INT DEFAULT 0; DECLARE item JSON; DECLARE serviceValue INT; DECLARE positionValue INT;', write=True)

    banner_fields=['BannerName','Title','Slogan','Description','ButtonText','ButtonUrl','BannerShape','PatternImageUrl','BannerType','Position','ImageUrl','VideoUrl','RedirectUrl']
    validate_banner=reject("COALESCE(TRIM(p_BannerName),'')='' OR p_BannerType IS NULL OR p_BannerType NOT IN ('IMAGE','VIDEO') OR p_Position IS NULL OR p_Position<1 OR (p_BannerType='IMAGE' AND COALESCE(p_ImageUrl,'')='') OR (p_BannerType='VIDEO' AND COALESCE(p_VideoUrl,'')='')",write=True)
    emit('CMS_SP_Banner_Insert', validate_banner + reject('NOT EXISTS(SELECT 1 FROM BannerCategories WHERE CategoryCode=p_CategoryCode AND NOT IsDeleted)','Danh mục không tồn tại',write=True) +
         '\nINSERT INTO Banners(CategoryID,'+','.join(banner_fields)+',CreatedBy) SELECT CategoryID,'+','.join('p_'+field for field in banner_fields)+',p_CreatedBy FROM BannerCategories WHERE CategoryCode=p_CategoryCode AND NOT IsDeleted; SET p_NewBannerID=LAST_INSERT_ID();',write=True)
    emit('CMS_SP_Banner_Update', validate_banner + reject('NOT EXISTS(SELECT 1 FROM Banners WHERE BannerID=p_BannerID AND NOT IsDeleted)','Banner không tồn tại',write=True) +
         '\nUPDATE Banners SET '+','.join(field+'=p_'+field for field in banner_fields)+',UpdatedAt=NOW(6),UpdatedBy=p_UpdatedBy WHERE BannerID=p_BannerID;',write=True)
    for action in ['Delete','ToggleStatus']:
        audit='p_DeletedBy' if action=='Delete' else 'p_UpdatedBy'
        change='IsDeleted=TRUE' if action=='Delete' else "Status=IF(Status='ACTIVE','HIDDEN','ACTIVE')"
        emit('CMS_SP_Banner_'+action,reject('NOT EXISTS(SELECT 1 FROM Banners WHERE BannerID=p_BannerID AND NOT IsDeleted)','Banner không tồn tại',write=True)+f'\nUPDATE Banners SET {change},UpdatedAt=NOW(6),UpdatedBy={audit} WHERE BannerID=p_BannerID;',write=True)
    emit('CMS_SP_Banner_GetByID','SELECT COUNT(*) INTO p_TotalRecords FROM Banners WHERE BannerID=p_BannerID AND NOT IsDeleted; SELECT * FROM LocalBannerRows WHERE BannerID=p_BannerID AND NOT IsDeleted;')
    banner_filter="NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR BannerName LIKE CONCAT('%',p_Keyword,'%')) AND (p_CategoryCode IS NULL OR p_CategoryCode='' OR p_CategoryCode='ALL' OR CategoryCode=p_CategoryCode) AND (p_BannerType IS NULL OR p_BannerType='' OR p_BannerType='ALL' OR BannerType=p_BannerType) AND (p_Status IS NULL OR p_Status='' OR p_Status='ALL' OR Status=p_Status)"
    emit('CMS_SP_Banner_GetList',paging()+f'\nSELECT COUNT(*) INTO p_TotalRecords FROM LocalBannerRows WHERE {banner_filter}; SELECT * FROM LocalBannerRows WHERE {banner_filter} ORDER BY CategoryID,Position,BannerID LIMIT pageSize OFFSET skipRows;',page_declarations())
    category_filter="NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR CategoryName LIKE CONCAT('%',p_Keyword,'%') OR CategoryCode LIKE CONCAT('%',p_Keyword,'%')) AND (p_Status IS NULL OR p_Status='' OR p_Status='ALL' OR Status=p_Status)"
    emit('CMS_SP_BannerCategory_GetList',paging()+f'''
        SELECT COUNT(*) INTO p_TotalRecords FROM BannerCategories WHERE {category_filter};
        SELECT * FROM BannerCategories WHERE {category_filter} ORDER BY DisplayOrder,CategoryID LIMIT pageSize OFFSET skipRows;
        SELECT banners.* FROM Banners banners JOIN (SELECT CategoryID,DisplayOrder FROM BannerCategories WHERE {category_filter} ORDER BY DisplayOrder,CategoryID LIMIT pageSize OFFSET skipRows) categories
            ON categories.CategoryID=banners.CategoryID WHERE NOT banners.IsDeleted ORDER BY categories.DisplayOrder,banners.Position,banners.BannerID;
        ''',page_declarations())
    emit('CMS_SP_BannerCategory_ToggleStatus',reject('NOT EXISTS(SELECT 1 FROM BannerCategories WHERE CategoryID=p_CategoryID AND NOT IsDeleted)','Danh mục không tồn tại',write=True)+"\nUPDATE BannerCategories SET Status=IF(Status='ACTIVE','HIDDEN','ACTIVE'),UpdatedAt=NOW(6),UpdatedBy=p_UpdatedBy WHERE CategoryID=p_CategoryID; SELECT Status INTO p_NewStatus FROM BannerCategories WHERE CategoryID=p_CategoryID;",write=True)
    emit('CMS_SP_BannerCategory_Delete',reject('NOT EXISTS(SELECT 1 FROM BannerCategories WHERE CategoryID=p_CategoryID AND NOT IsDeleted)','Danh mục không tồn tại',write=True)+reject('EXISTS(SELECT 1 FROM Banners WHERE CategoryID=p_CategoryID AND NOT IsDeleted)','Danh mục còn banner',-2,write=True)+'\nUPDATE BannerCategories SET IsDeleted=TRUE,UpdatedAt=NOW(6),UpdatedBy=p_UpdatedBy WHERE CategoryID=p_CategoryID;',write=True)
    for name,code in [('SP_Banner_GetActive',"'HOME'"),('SP_Banner_GetActiveByPage','p_PageCode')]:
        emit(name,f"SELECT banners.* FROM LocalBannerRows banners JOIN BannerCategories categories ON categories.CategoryID=banners.CategoryID WHERE NOT banners.IsDeleted AND banners.Status='ACTIVE' AND NOT categories.IsDeleted AND categories.Status='ACTIVE' AND categories.CategoryCode={code} ORDER BY banners.Position,banners.BannerID;")
    # DEC-A12: CMS submits the complete category, including retained video rows.
    fields=[field for field in banner_fields if field!='Position']
    values=["cms_admin_local.LocalString(item,'$."+field+"')" for field in fields]
    emit('CMS_SP_Banner_BatchSave',reject('NOT EXISTS(SELECT 1 FROM BannerCategories WHERE CategoryCode=p_CategoryCode AND NOT IsDeleted)','Danh mục không tồn tại',write=True)+reject("p_BannersJson IS NULL OR JSON_TYPE(p_BannersJson)<>'ARRAY' OR JSON_LENGTH(p_BannersJson)>1000 OR (p_CategoryStatus IS NOT NULL AND p_CategoryStatus NOT IN ('ACTIVE','HIDDEN'))",write=True)+'''
        SELECT CategoryID INTO categoryValue FROM BannerCategories WHERE CategoryCode=p_CategoryCode AND NOT IsDeleted;
        IF (SELECT COUNT(*) FROM JSON_TABLE(p_BannersJson,'$[*]' COLUMNS(BannerID INT PATH '$.BannerID')) items WHERE BannerID>0)
            <> (SELECT COUNT(DISTINCT BannerID) FROM JSON_TABLE(p_BannersJson,'$[*]' COLUMNS(BannerID INT PATH '$.BannerID')) items WHERE BannerID>0) THEN
            ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Banner bị lặp'; LEAVE main;
        END IF;
        -- Remove omitted existing rows before inserting new IDs; rollback covers this deletion too.
        UPDATE Banners omitted
        LEFT JOIN JSON_TABLE(p_BannersJson,'$[*]' COLUMNS(BannerID INT PATH '$.BannerID')) retained
            ON retained.BannerID=omitted.BannerID
        SET omitted.IsDeleted=TRUE,omitted.UpdatedAt=NOW(6),omitted.UpdatedBy=p_UpdatedBy
        WHERE omitted.CategoryID=categoryValue AND NOT omitted.IsDeleted AND retained.BannerID IS NULL;
        WHILE itemIndex<JSON_LENGTH(p_BannersJson) DO
            SET item=JSON_EXTRACT(p_BannersJson,CONCAT('$[',itemIndex,']'));
            SET bannerValue=COALESCE(cms_admin_local.LocalInt(item,'$.BannerID'),0);
            SET typeValue=cms_admin_local.LocalString(item,'$.BannerType');
            IF bannerValue<0 OR COALESCE(TRIM(cms_admin_local.LocalString(item,'$.BannerName')),'')='' OR typeValue IS NULL OR typeValue NOT IN ('IMAGE','VIDEO')
                OR (typeValue='IMAGE' AND COALESCE(cms_admin_local.LocalString(item,'$.ImageUrl'),'')='')
                OR (typeValue='VIDEO' AND COALESCE(cms_admin_local.LocalString(item,'$.VideoUrl'),'')='') THEN
                ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Nội dung banner không hợp lệ'; LEAVE main;
            END IF;
            IF bannerValue>0 AND NOT EXISTS(SELECT 1 FROM Banners WHERE BannerID=bannerValue AND CategoryID=categoryValue AND NOT IsDeleted) THEN
                ROLLBACK; SET p_ResponseCode=-1; SET p_ResponseMessage='Banner không thuộc danh mục'; LEAVE main;
            END IF;
            IF bannerValue=0 THEN
                INSERT INTO Banners(CategoryID,'''+','.join(fields)+''',Position,CreatedBy) VALUES(categoryValue,'''+','.join(values)+''',itemIndex+1,p_UpdatedBy);
            ELSE
                UPDATE Banners SET '''+','.join(field+'='+value for field,value in zip(fields,values))+''',Position=itemIndex+1,UpdatedAt=NOW(6),UpdatedBy=p_UpdatedBy WHERE BannerID=bannerValue;
            END IF;
            SET itemIndex=itemIndex+1;
        END WHILE;
        UPDATE BannerCategories SET Status=COALESCE(p_CategoryStatus,Status),UpdatedAt=NOW(6),UpdatedBy=p_UpdatedBy WHERE CategoryID=categoryValue;
        SET p_SavedCount=JSON_LENGTH(p_BannersJson);
        ''','DECLARE itemIndex INT DEFAULT 0; DECLARE item JSON; DECLARE categoryValue INT; DECLARE bannerValue INT; DECLARE typeValue VARCHAR(20);',write=True)

    emit('SP_News_GetById',"""
        IF p_RelatedLimit IS NULL OR p_RelatedLimit<0 OR p_RelatedLimit>10000 THEN
            SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Invalid related-news limit';
        END IF;
        SET categoryValue=(SELECT CategoryID FROM LocalPublicNews WHERE ArticleID=p_ArticleID);
        SET prevValue=(SELECT MAX(ArticleID) FROM LocalPublicNews WHERE CategoryID=categoryValue AND ArticleID<p_ArticleID);
        SET nextValue=(SELECT MIN(ArticleID) FROM LocalPublicNews WHERE CategoryID=categoryValue AND ArticleID>p_ArticleID);
        UPDATE NewsArticles article JOIN NewsCategories category ON category.CategoryID=article.CategoryID
            SET article.ViewCount=article.ViewCount+1 WHERE article.ArticleID=p_ArticleID AND NOT article.IsDeleted AND article.Status='ACTIVE'
            AND article.PublishedAt<=NOW() AND NOT category.IsDeleted AND category.Status='ACTIVE';
        SELECT article.*,prevValue AS PrevArticleID,(SELECT Title FROM LocalPublicNews WHERE ArticleID=prevValue) AS PrevTitle,
            (SELECT ThumbnailUrl FROM LocalPublicNews WHERE ArticleID=prevValue) AS PrevThumbnailUrl,
            nextValue AS NextArticleID,(SELECT Title FROM LocalPublicNews WHERE ArticleID=nextValue) AS NextTitle,
            (SELECT ThumbnailUrl FROM LocalPublicNews WHERE ArticleID=nextValue) AS NextThumbnailUrl,1 AS ResponseCode,'' AS ResponseMessage
            FROM LocalPublicNews article WHERE ArticleID=p_ArticleID;
        SELECT * FROM LocalPublicNews WHERE CategoryID=categoryValue AND ArticleID<>p_ArticleID ORDER BY PublishedAt DESC,ArticleID DESC LIMIT p_RelatedLimit;
        SELECT 'PREV' AS Direction,ArticleID,Title,ThumbnailUrl FROM LocalPublicNews WHERE ArticleID=prevValue
            UNION ALL SELECT 'NEXT' AS Direction,ArticleID,Title,ThumbnailUrl FROM LocalPublicNews WHERE ArticleID=nextValue;
        """,'DECLARE categoryValue INT; DECLARE prevValue INT; DECLARE nextValue INT;',write=True)

    submission_fields=['FullName','PhoneNumber','Email','FormType','InterestedProject','InterestedCourse','AppliedPosition','CvFileUrl','Message','IpAddress']
    emit('SP_Public_SubmitContactForm',reject("COALESCE(TRIM(p_FullName),'')='' OR COALESCE(TRIM(p_PhoneNumber),'')='' OR COALESCE(TRIM(p_Email),'')='' OR p_FormType IS NULL OR p_FormType NOT IN ('CONSULTING','TRAINING','RECRUITMENT')",write=True)+
         '\nINSERT INTO ContactSubmissions('+','.join(submission_fields)+') VALUES('+','.join('p_'+field for field in submission_fields)+'); SET p_SubmissionId=LAST_INSERT_ID();',write=True)
    emit('CMS_SP_ContactSubmission_Delete',reject('NOT EXISTS(SELECT 1 FROM ContactSubmissions WHERE SubmissionId=p_SubmissionId AND NOT IsDeleted)','Yêu cầu không tồn tại',write=True)+'\nUPDATE ContactSubmissions SET IsDeleted=TRUE,UpdatedBy=p_DeletedBy WHERE SubmissionId=p_SubmissionId;',write=True)
    emit('CMS_SP_ContactSubmission_UpdateStatus',reject('NOT EXISTS(SELECT 1 FROM ContactSubmissions WHERE SubmissionId=p_SubmissionId AND NOT IsDeleted)','Yêu cầu không tồn tại',write=True)+reject("p_Status IS NULL OR p_Status NOT IN ('PENDING','CONTACTED')",write=True)+
         "\nUPDATE ContactSubmissions SET Status=p_Status,AdminNote=p_AdminNote,UpdatedBy=p_UpdatedBy,ContactedAt=IF(p_Status='CONTACTED',COALESCE(ContactedAt,NOW(6)),NULL),ContactedBy=IF(p_Status='CONTACTED',p_UpdatedBy,NULL) WHERE SubmissionId=p_SubmissionId;",write=True)
    columns="SubmissionId,CreatedDateText AS CreatedDate,FullName,PhoneNumber,Email,FormType,FormTypeDisplay,ContentDetail,Status,StatusDisplay,AdminNote,DATE_FORMAT(ContactedAt,'%Y-%m-%d %H:%i:%s') AS ContactedAt,ContactedBy,InterestedProject,InterestedCourse,AppliedPosition,CvFileUrl,Message,IpAddress"
    emit('CMS_SP_ContactSubmission_GetById',reject('NOT EXISTS(SELECT 1 FROM ContactSubmissions WHERE SubmissionId=p_SubmissionId AND NOT IsDeleted)','Yêu cầu không tồn tại')+f'\nSELECT {columns} FROM LocalSubmissionRows WHERE SubmissionId=p_SubmissionId AND NOT IsDeleted;')
    filters="NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR CONCAT(FullName,' ',PhoneNumber,' ',Email) LIKE CONCAT('%',p_Keyword,'%')) AND (p_FormType IS NULL OR p_FormType='' OR p_FormType='ALL' OR FormType=p_FormType) AND (p_Status IS NULL OR p_Status='' OR p_Status='ALL' OR Status=p_Status) AND (p_FromDate IS NULL OR CreatedDate>=p_FromDate) AND (p_ToDate IS NULL OR CreatedDate<=endDate)"
    date_boundary="""SET endDate=p_ToDate;
    IF TIME(p_ToDate)='23:59:59' THEN
        SET endDate=TIMESTAMPADD(MICROSECOND,999999,CAST(p_ToDate AS DATETIME(6)));
    END IF;
    """
    emit('CMS_SP_ContactSubmission_GetList',date_boundary+paging()+f'''
        SELECT COUNT(*),COALESCE(SUM(Status='PENDING'),0),COALESCE(SUM(Status='CONTACTED'),0) INTO p_TotalRecords,p_TotalPending,p_TotalContacted FROM ContactSubmissions WHERE {filters};
        SET p_TotalPages=CEIL(p_TotalRecords/pageSize);
        SELECT {columns} FROM LocalSubmissionRows WHERE {filters} ORDER BY CreatedDate DESC,SubmissionId DESC LIMIT pageSize OFFSET skipRows;
        ''',page_declarations()+' DECLARE endDate DATETIME(6);')
