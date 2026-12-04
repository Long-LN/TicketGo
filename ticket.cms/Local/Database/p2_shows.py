"""Show metadata/category/gallery CRUD, with schedule-derived display dates."""

def show_procedures(emit,reject,paging,PAGE):
    common_fields=['ShowName','SubTitle','ShowType','TargetAudience','Producer','SuitableVenue','WorkOrigin','ShortDescription','Description','CoreValuesJson','RolesJson','Director','Performers','AvatarUrl','PosterUrl','TrailerUrl']
    json_checks=''
    for p in ['p_CategoryIdsJson','p_GalleryUrlsJson','p_CoreValuesJson','p_RolesJson']:
        json_checks+=reject(f"{p} IS NOT NULL AND {p}<>'' AND NOT JSON_VALID({p})",'JSON nội dung show không hợp lệ')
        json_checks+=reject(f"{p} IS NOT NULL AND {p}<>'' AND JSON_TYPE(CAST({p} AS JSON))<>'ARRAY'",'Nội dung JSON phải là mảng')
    categories="""IF p_CategoryIdsJson IS NOT NULL AND p_CategoryIdsJson<>'' THEN
 """+reject("EXISTS(SELECT 1 FROM JSON_TABLE(p_CategoryIdsJson,'$[*]' COLUMNS(ID INT PATH '$' ERROR ON ERROR)) t WHERE t.ID IS NULL OR NOT EXISTS(SELECT 1 FROM ShowCategories c WHERE c.CategoryID=t.ID))",'Thể loại không tồn tại')+" END IF;"
    for action in ['Insert','Update']:
        identifier='p_NewShowId' if action=='Insert' else 'p_ShowId'
        validation=reject("COALESCE(TRIM(p_ShowName),'')=''",'Tên show bắt buộc')+json_checks+categories
        if action=='Update':validation+=reject('NOT EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND NOT IsDeleted)','Show không tồn tại')
        validation+=reject("p_ShowCode IS NOT NULL AND TRIM(p_ShowCode)<>'' AND EXISTS(SELECT 1 FROM Shows WHERE ShowCode=TRIM(p_ShowCode)"+(" AND ShowID<>p_ShowId" if action=='Update' else '')+")",'Mã show bị trùng',-3)
        if action=='Insert':
            validation+=reject("p_Status IS NOT NULL AND p_Status<>'DRAFT'",'Show mới phải là nháp')
            validation+=" INSERT INTO Shows(ShowCode,"+','.join(common_fields)+",Status,CreatedBy) VALUES(COALESCE(NULLIF(TRIM(p_ShowCode),''),CONCAT('LOCAL_',REPLACE(UUID(),'-',''))),"+','.join("NULLIF(p_"+f+",'')" if f in ('CoreValuesJson','RolesJson') else 'p_'+f for f in common_fields)+",COALESCE(p_Status,'DRAFT'),p_CreatedBy); SET p_NewShowId=LAST_INSERT_ID();"
        else:
            validation+=" UPDATE Shows SET ShowCode=COALESCE(NULLIF(TRIM(p_ShowCode),''),ShowCode),"+','.join(f+"=NULLIF(p_"+f+",'')" if f in ('CoreValuesJson','RolesJson') else f+'=p_'+f for f in common_fields)+",LastModified=NOW(),ModifiedBy=p_ModifiedBy WHERE ShowID=p_ShowId;"
        validation+=f""" IF p_CategoryIdsJson IS NOT NULL THEN DELETE FROM ShowCategoryMapping WHERE ShowID={identifier};
 INSERT INTO ShowCategoryMapping(ShowID,CategoryID) SELECT DISTINCT {identifier},t.ID FROM JSON_TABLE(COALESCE(NULLIF(p_CategoryIdsJson,''),'[]'),'$[*]' COLUMNS(ID INT PATH '$')) t; END IF;
 IF p_GalleryUrlsJson IS NOT NULL THEN DELETE FROM ShowGallery WHERE ShowID={identifier};
 INSERT INTO ShowGallery(ShowID,ImageUrl,SortOrder) SELECT {identifier},t.Url,t.Ord FROM JSON_TABLE(COALESCE(NULLIF(p_GalleryUrlsJson,''),'[]'),'$[*]' COLUMNS(Ord FOR ORDINALITY,Url VARCHAR(500) PATH '$' ERROR ON ERROR)) t WHERE COALESCE(TRIM(t.Url),'')<>''; END IF;"""
        actor='p_CreatedBy' if action=='Insert' else 'p_ModifiedBy'
        validation+=" INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Details) SELECT 'SHOW',"+identifier+",'"+action.upper()+"',"+actor+",JSON_OBJECT('status',Status,'deleted',IsDeleted) FROM Shows WHERE ShowID="+identifier+';'
        emit('CMS_SP_Show_'+action,validation,write=True)
    show_exists=reject('NOT EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND NOT IsDeleted)','Show không tồn tại',write=False)
    emit('CMS_SP_Show_GetById',show_exists+' SELECT * FROM LocalShowRows WHERE ShowID=p_ShowId;')
    emit('CMS_SP_Show_GetCategories',show_exists+' SELECT c.* FROM ShowCategories c JOIN ShowCategoryMapping m ON m.CategoryID=c.CategoryID WHERE m.ShowID=p_ShowId ORDER BY c.CategoryID;')
    emit('CMS_SP_Category_GetList','SELECT c.*,(SELECT COUNT(*) FROM ShowCategoryMapping m JOIN Shows s ON s.ShowID=m.ShowID WHERE m.CategoryID=c.CategoryID AND NOT s.IsDeleted) AS ShowCount FROM ShowCategories c ORDER BY c.CategoryID;')
    filters="NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR ShowName LIKE CONCAT('%',p_Keyword,'%') OR ShowCode LIKE CONCAT('%',p_Keyword,'%')) AND (p_ShowType IS NULL OR p_ShowType='' OR ShowType=p_ShowType) AND (p_TargetAudience IS NULL OR p_TargetAudience='' OR TargetAudience=p_TargetAudience) AND (p_Status IS NULL OR p_Status IN ('','ALL') OR Status=p_Status) AND (COALESCE(p_CategoryId,0)=0 OR EXISTS(SELECT 1 FROM ShowCategoryMapping m WHERE m.ShowID=LocalShowRows.ShowID AND m.CategoryID=p_CategoryId)) AND ((p_FromDate IS NULL AND p_ToDate IS NULL) OR EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.ShowID=LocalShowRows.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND (p_FromDate IS NULL OR s.StartTime>=p_FromDate) AND (p_ToDate IS NULL OR s.StartTime<=p_ToDate)))"
    emit('CMS_SP_Show_GetList',paging()+f' SELECT COUNT(*) INTO p_TotalRecords FROM LocalShowRows WHERE {filters}; IF COALESCE(p_ReturnResultSet,1)=1 THEN SELECT * FROM LocalShowRows WHERE {filters} ORDER BY ShowID DESC LIMIT pageSize OFFSET skipRows; END IF;',PAGE)
    for operation in ['Assign','Remove','Replace']:
        body=reject('NOT EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND NOT IsDeleted)','Show không tồn tại')+reject('p_CategoryIdsJson IS NULL OR NOT JSON_VALID(p_CategoryIdsJson)','JSON thể loại không hợp lệ')+reject("JSON_TYPE(CAST(p_CategoryIdsJson AS JSON))<>'ARRAY'",'Thể loại phải là mảng')+categories
        if operation=='Replace':body+=' DELETE FROM ShowCategoryMapping WHERE ShowID=p_ShowId;'
        if operation=='Remove':body+=" DELETE m FROM ShowCategoryMapping m JOIN JSON_TABLE(p_CategoryIdsJson,'$[*]' COLUMNS(ID INT PATH '$')) t ON t.ID=m.CategoryID WHERE m.ShowID=p_ShowId;"
        else:body+=" INSERT INTO ShowCategoryMapping(ShowID,CategoryID) SELECT DISTINCT p_ShowId,t.ID FROM JSON_TABLE(p_CategoryIdsJson,'$[*]' COLUMNS(ID INT PATH '$')) t WHERE NOT EXISTS(SELECT 1 FROM ShowCategoryMapping m WHERE m.ShowID=p_ShowId AND m.CategoryID=t.ID);"
        emit('CMS_SP_Show_'+operation+'Categories',body,write=True)
    emit('CMS_SP_Show_Delete',reject('NOT EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND NOT IsDeleted)','Show không tồn tại')+reject('EXISTS(SELECT 1 FROM ShowSchedules WHERE ShowID=p_ShowId)','Show đã có lịch diễn',-2)+" UPDATE Shows SET IsDeleted=1,LastModified=NOW(),ModifiedBy=p_ModifiedBy WHERE ShowID=p_ShowId; INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Details) SELECT 'SHOW',p_ShowId,'DELETE',p_ModifiedBy,JSON_OBJECT('status',Status,'deleted',IsDeleted) FROM Shows WHERE ShowID=p_ShowId;",write=True)
    emit('CMS_SP_Show_ChangeStatus',reject('NOT EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND NOT IsDeleted)','Show không tồn tại')+reject("p_Status IS NULL OR p_Status NOT IN ('DRAFT','READY','CLOSED')",'Trạng thái không hợp lệ')+reject("EXISTS(SELECT 1 FROM Shows WHERE ShowID=p_ShowId AND ((Status='READY' AND p_Status='DRAFT') OR (Status='CLOSED' AND p_Status<>'CLOSED') OR (Status='DRAFT' AND p_Status='CLOSED')))",'Không cho phép chuyển trạng thái',-2)+reject("p_Status='CLOSED' AND EXISTS(SELECT 1 FROM ShowSchedules WHERE ShowID=p_ShowId AND NOT IsDeleted AND Status<>'CANCELED' AND EndTime>NOW())",'Show còn lịch hoạt động',-2)+" UPDATE Shows SET Status=p_Status,LastModified=NOW(),ModifiedBy=p_ModifiedBy WHERE ShowID=p_ShowId; INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Details) SELECT 'SHOW',p_ShowId,'CHANGESTATUS',p_ModifiedBy,JSON_OBJECT('status',Status,'deleted',IsDeleted) FROM Shows WHERE ShowID=p_ShowId;",write=True)
