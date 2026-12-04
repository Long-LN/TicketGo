"""Generate reviewable local SQL from the supplied SP signatures and explicit module rules."""

import json
from pathlib import Path

ROOT = Path(__file__).resolve().parent
CATALOG = json.loads((ROOT.parents[3] / 'Document/LocalDB/contract-details.json').read_text(encoding='utf-8'))
CONTRACTS = {row['sp']: row for row in CATALOG['procedures'] if row['phase'] == 'P1'}
BLOCKED = {}
PROCEDURES = []
MANIFEST = []


def emit(name, body, declarations='', write=False):
    row = CONTRACTS[name]
    parameters = row['spec']['inputs'] + row['spec']['outputs']
    names = {param['name'] for param in parameters}
    signature = ',\n    '.join(param['direction'] + ' ' + param['name'] + ' ' + param['sql_type'] for param in parameters)
    defaults = []
    for param in row['spec']['outputs']:
        if param['sql_type'] in ('INT', 'BIGINT'):
            defaults.append('SET ' + param['name'] + ' = 0;')
    if 'p_ResponseCode' in names:
        defaults += ["SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';"]
        error = "SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local';"
        duplicate = "SET p_ResponseCode=-3; SET p_ResponseMessage='Dữ liệu bị trùng';"
    else:
        error = 'RESIGNAL;'
        duplicate = 'RESIGNAL;'
    rollback = 'ROLLBACK; ' if write else ''
    transaction = 'START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;' if write else ''
    commit = 'COMMIT;' if write else ''
    declarations = ('DECLARE mutexID INT;\n' if write else '') + declarations
    sql = f'''DROP PROCEDURE IF EXISTS {name}$$
CREATE PROCEDURE {name}({signature})
main: BEGIN
    {declarations}
    DECLARE EXIT HANDLER FOR 1062 BEGIN {rollback}{duplicate} END;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN {rollback}{error} END;
    {' '.join(defaults)}
    {transaction}
    {body}
    {commit}
END$$'''
    PROCEDURES.append(sql)
    MANIFEST.append({'sp': name, 'spec_row': row['spec_row'], 'parameters': parameters,
                     'callers': row['source_locations'], 'result_types': [item['call']['result_types'] for item in row['source_contracts']]})


def reject(condition, message='Dữ liệu không hợp lệ', code=-1, write=False):
    rollback = 'ROLLBACK; ' if write else ''
    return f"IF {condition} THEN {rollback}SET p_ResponseCode={code}; SET p_ResponseMessage='{message}'; LEAVE main; END IF;"


def page_declarations():
    return '''DECLARE pageSize INT; DECLARE skipRows BIGINT;'''


def paging():
    return """IF p_PageIndex IS NULL OR p_PageSize IS NULL OR p_PageIndex<1 OR p_PageSize<1 OR p_PageSize>100000 OR p_PageIndex>100000 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Invalid local pagination'; END IF;
    SET pageSize=p_PageSize; SET skipRows=(CAST(p_PageIndex AS SIGNED)-1)*pageSize;"""


def blank_filter(parameter):
    return f"({parameter} IS NULL OR {parameter}='' OR {parameter}='ALL')"


MODULES = [
    ('Staff', 'StaffMembers', 'StaffID', ['FullName', 'Title', 'DisplayOrder', 'AvatarUrl', 'Description'], 'DisplayOrder', 'CreatedAt', 'UpdatedAt', 'SP_Staff_GetAll', 8),
    ('Sponsor', 'Sponsors', 'SponsorID', ['SponsorName', 'LogoUrl', 'DisplayOrder'], 'DisplayOrder', 'CreatedAt', 'UpdatedAt', 'SP_Sponsor_GetAll', 10),
    ('SitePartner', 'SitePartners', 'PartnerID', ['PartnerName', 'LogoUrl', 'WebsiteUrl', 'DisplayOrder'], 'DisplayOrder', 'CreatedAt', 'UpdatedAt', 'SP_SitePartner_GetAll', 100),
    ('BusinessSector', 'BusinessSectors', 'SectorId', ['Position', 'Icon', 'Title', 'Description', 'LinkCta'], 'Position', 'CreatedDate', 'UpdatedDate', 'SP_BusinessSector_GetAll', 10),
    ('SiteCapability', 'SiteCapabilities', 'CapabilityId', ['Position', 'Icon', 'Title', 'Description', 'LinkCta'], 'Position', 'CreatedDate', 'UpdatedDate', 'SP_SiteCapability_GetAll', 10),
    ('SiteService', 'SiteServices', 'ServiceId', ['Position', 'Icon', 'Title', 'Description', 'Content', 'DetailContent', 'LinkCta', 'Hotline', 'Zalo', 'HasRegister', 'ActionType'], 'Position', 'CreatedDate', 'UpdatedDate', 'SP_SiteService_GetAll', 10),
]
for module, table, key, fields, order, created, updated, public, maximum in MODULES:
    prefix = 'CMS_SP_' + module + '_'
    insert_name = prefix + 'Insert'
    title = 'FullName' if module == 'Staff' else ('SponsorName' if module == 'Sponsor' else ('PartnerName' if module == 'SitePartner' else 'Title'))
    validation = reject(f"COALESCE(TRIM(p_{title}),'')='' OR (p_{order} IS NOT NULL AND (p_{order}<1 OR p_{order}>{maximum}))", write=True)
    if module == 'SiteService':
        validation += reject("p_ActionType IS NULL OR p_ActionType NOT IN ('CONSULT_FORM','LINK_URL','HOTLINE','ZALO') OR p_HasRegister IS NULL OR p_HasRegister NOT IN (0,1)", write=True)
    insert_validation = validation
    update_validation = validation
    if module in ('Staff', 'Sponsor', 'SitePartner'):
        # The workbook requires unique DisplayOrder among non-deleted rows, including hidden rows.
        # LocalContentMutex already serializes the check and write in the same transaction.
        insert_validation += reject(f'EXISTS(SELECT 1 FROM {table} WHERE NOT IsDeleted AND {order}=p_{order})', 'Vị trí hiển thị bị trùng', -3, write=True)
        update_validation += reject(f'EXISTS(SELECT 1 FROM {table} WHERE NOT IsDeleted AND {order}=p_{order} AND {key}<>p_{key})', 'Vị trí hiển thị bị trùng', -3, write=True)
    new_key = next(param['name'] for param in CONTRACTS[insert_name]['spec']['outputs'] if param['name'].startswith('p_New'))
    emit(insert_name, insert_validation + f"\nINSERT INTO {table}({','.join(fields)},CreatedBy) VALUES({','.join('p_'+field for field in fields)},p_CreatedBy); SET {new_key}=LAST_INSERT_ID();", write=True)
    update_parameters = {p['name'] for p in CONTRACTS[prefix+'Update']['spec']['inputs']}
    audit = ',UpdatedBy=p_UpdatedBy' if 'p_UpdatedBy' in update_parameters else ''
    emit(prefix+'Update', reject(f'NOT EXISTS(SELECT 1 FROM {table} WHERE {key}=p_{key} AND NOT IsDeleted)', 'Dữ liệu không tồn tại', write=True) + update_validation +
         f"\nUPDATE {table} SET {','.join(field+'=p_'+field for field in fields)},{updated}=NOW(6){audit} WHERE {key}=p_{key};", write=True)
    delete_parameters = {p['name'] for p in CONTRACTS[prefix+'Delete']['spec']['inputs']}
    audit = ',UpdatedBy=p_DeletedBy' if 'p_DeletedBy' in delete_parameters else ''
    emit(prefix+'Delete', reject(f'NOT EXISTS(SELECT 1 FROM {table} WHERE {key}=p_{key} AND NOT IsDeleted)', 'Dữ liệu không tồn tại', write=True) +
         f'\nUPDATE {table} SET IsDeleted=TRUE,{updated}=NOW(6){audit} WHERE {key}=p_{key};', write=True)
    by_name = next(name for name in CONTRACTS if name.lower() == (prefix+'GetById').lower())
    count = f'SELECT COUNT(*) INTO p_TotalRecords FROM {table} WHERE {key}=p_{key} AND NOT IsDeleted;'
    if any(p['name']=='p_ResponseCode' for p in CONTRACTS[by_name]['spec']['outputs']):
        count += reject('p_TotalRecords=0', 'Dữ liệu không tồn tại')
    emit(by_name, count + f'\nSELECT * FROM {table} WHERE {key}=p_{key} AND NOT IsDeleted;')
    list_name = prefix+'GetList'
    filters = 'NOT IsDeleted AND (' + blank_filter('p_Status') + ' OR Status=p_Status)'
    list_parameters = {p['name'] for p in CONTRACTS[list_name]['spec']['inputs']}
    if 'p_Keyword' in list_parameters:
        filters += f" AND (p_Keyword IS NULL OR p_Keyword='' OR {title} LIKE CONCAT('%',p_Keyword,'%'))"
    if 'p_ActionType' in list_parameters:
        filters += ' AND (' + blank_filter('p_ActionType') + ' OR ActionType=p_ActionType)'
    emit(list_name, paging() + f'\nSELECT COUNT(*) INTO p_TotalRecords FROM {table} WHERE {filters};\nSELECT * FROM {table} WHERE {filters} ORDER BY {order},{key} LIMIT pageSize OFFSET skipRows;', page_declarations())
    emit(public, f"SELECT * FROM {table} WHERE NOT IsDeleted AND Status='ACTIVE' ORDER BY {order},{key};")

emit('CMS_SP_About_Get', 'SELECT * FROM AboutContent WHERE ContentID=1;')
emit('CMS_SP_About_Update', reject('p_ContentHTML IS NULL', write=True) + '\nINSERT INTO AboutContent(ContentID,ContentHTML,UpdatedAt,UpdatedBy) VALUES(1,p_ContentHTML,NOW(6),p_UpdatedBy) ON DUPLICATE KEY UPDATE ContentHTML=VALUES(ContentHTML),UpdatedAt=VALUES(UpdatedAt),UpdatedBy=VALUES(UpdatedBy);', write=True)
emit('CMS_SP_Contact_GetAll', 'SELECT * FROM Contacts ORDER BY ContactID;')
emit('CMS_SP_Contact_Update', reject("COALESCE(TRIM(p_ContactType),'')=''", write=True) + '\nINSERT INTO Contacts(ContactType,Representative,Phone,Fax,Email,Address,LinkGMap,UpdatedAt,UpdatedBy) VALUES(p_ContactType,p_Representative,p_Phone,p_Fax,p_Email,p_Address,p_LinkGMap,NOW(6),p_UpdatedBy) ON DUPLICATE KEY UPDATE Representative=VALUES(Representative),Phone=VALUES(Phone),Fax=VALUES(Fax),Email=VALUES(Email),Address=VALUES(Address),LinkGMap=VALUES(LinkGMap),UpdatedAt=VALUES(UpdatedAt),UpdatedBy=VALUES(UpdatedBy);', write=True)

# News uses exact table/case/column names required by the inline public DAO SQL.
news_fields = ['Title','SubTag','Description','CategoryID','ThumbnailUrl','ContentHTML','PublishedAt','Status','Slug','SeoTitle','SeoDescription','SeoKeyword','SeoImage']
article_validation = reject("COALESCE(TRIM(p_Title),'')='' OR p_Status IS NULL OR p_Status NOT IN ('ACTIVE','HIDDEN')", write=True)
article_validation += reject('p_CategoryID IS NOT NULL AND NOT EXISTS(SELECT 1 FROM NewsCategories WHERE CategoryID=p_CategoryID AND NOT IsDeleted)', 'Danh mục không tồn tại', write=True)
for action in ['Insert','Update']:
    body = article_validation
    if action == 'Insert':
        body += '\nINSERT INTO NewsArticles(' + ','.join(news_fields) + ',CreatedBy) VALUES(' + ','.join('NULLIF(p_Slug,\'\')' if field=='Slug' else 'p_'+field for field in news_fields) + ',p_CreatedBy); SET p_NewArticleID=LAST_INSERT_ID();'
    else:
        body += reject('NOT EXISTS(SELECT 1 FROM NewsArticles WHERE ArticleID=p_ArticleID AND NOT IsDeleted)', 'Bài viết không tồn tại', write=True)
        body += '\nUPDATE NewsArticles SET ' + ','.join(field+"=NULLIF(p_Slug,'')" if field=='Slug' else field+'=p_'+field for field in news_fields) + ',UpdatedAt=NOW(6),UpdatedBy=p_UpdatedBy WHERE ArticleID=p_ArticleID;'
    emit('CMS_SP_NewsArticle_'+action, body, write=True)
for action in ['Delete','ToggleStatus']:
    audit = 'p_DeletedBy' if action=='Delete' else 'p_UpdatedBy'
    change = 'IsDeleted=TRUE' if action=='Delete' else "Status=IF(Status='ACTIVE','HIDDEN','ACTIVE')"
    emit('CMS_SP_NewsArticle_'+action, reject('NOT EXISTS(SELECT 1 FROM NewsArticles WHERE ArticleID=p_ArticleID AND NOT IsDeleted)', 'Bài viết không tồn tại', write=True) + f'\nUPDATE NewsArticles SET {change},UpdatedAt=NOW(6),UpdatedBy={audit} WHERE ArticleID=p_ArticleID;', write=True)
emit('CMS_SP_NewsArticle_GetById', reject('NOT EXISTS(SELECT 1 FROM NewsArticles WHERE ArticleID=p_ArticleID AND NOT IsDeleted)', 'Bài viết không tồn tại') + '\nSELECT * FROM LocalNewsArticleRows WHERE ArticleID=p_ArticleID AND NOT IsDeleted;')
news_filter = "NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR Title LIKE CONCAT('%',p_Keyword,'%')) AND (p_CategoryID IS NULL OR p_CategoryID=0 OR CategoryID=p_CategoryID) AND (" + blank_filter('p_Status') + ' OR Status=p_Status) AND (p_FromDate IS NULL OR CreatedAt>=p_FromDate) AND (p_ToDate IS NULL OR CreatedAt<=p_ToDate)'
emit('CMS_SP_NewsArticle_GetList', paging() + f'\nSELECT COUNT(*) INTO p_TotalRecords FROM NewsArticles WHERE {news_filter};\nSELECT * FROM LocalNewsArticleRows WHERE {news_filter} ORDER BY CreatedAt DESC,ArticleID DESC LIMIT pageSize OFFSET skipRows;', page_declarations())
for action in ['Insert','Update']:
    body = reject("COALESCE(TRIM(p_CategoryName),'')='' OR p_Status IS NULL OR p_Status NOT IN ('ACTIVE','HIDDEN')", write=True)
    if action=='Insert':
        body += "\nINSERT INTO NewsCategories(CategoryName,Slug,SubTags,Status,CreatedBy) VALUES(p_CategoryName,NULLIF(p_Slug,''),p_SubTags,p_Status,p_CreatedBy); SET p_NewCategoryID=LAST_INSERT_ID();"
    else:
        body += reject('NOT EXISTS(SELECT 1 FROM NewsCategories WHERE CategoryID=p_CategoryID AND NOT IsDeleted)', 'Danh mục không tồn tại', write=True)
        body += "\nUPDATE NewsCategories SET CategoryName=p_CategoryName,Slug=NULLIF(p_Slug,''),SubTags=p_SubTags,Status=p_Status,UpdatedAt=NOW(6),UpdatedBy=p_UpdatedBy WHERE CategoryID=p_CategoryID;"
    emit('CMS_SP_NewsCategory_'+action,body,write=True)
for action in ['Delete','ToggleStatus']:
    body = reject('NOT EXISTS(SELECT 1 FROM NewsCategories WHERE CategoryID=p_CategoryID AND NOT IsDeleted)', 'Danh mục không tồn tại', write=True)
    if action=='Delete':
        body += reject('EXISTS(SELECT 1 FROM NewsCategories WHERE CategoryID=p_CategoryID AND IsProtect) OR EXISTS(SELECT 1 FROM NewsArticles WHERE CategoryID=p_CategoryID AND NOT IsDeleted)', 'Danh mục được bảo vệ hoặc còn bài viết', -2, write=True)
    change = 'IsDeleted=TRUE' if action=='Delete' else "Status=IF(Status='ACTIVE','HIDDEN','ACTIVE')"
    audit = 'p_DeletedBy' if action=='Delete' else 'p_UpdatedBy'
    emit('CMS_SP_NewsCategory_'+action, body + f'\nUPDATE NewsCategories SET {change},UpdatedAt=NOW(6),UpdatedBy={audit} WHERE CategoryID=p_CategoryID;', write=True)
emit('CMS_SP_NewsCategory_GetById', 'SELECT COUNT(*) INTO p_TotalRecords FROM NewsCategories WHERE CategoryID=p_CategoryID AND NOT IsDeleted;\n' + reject('p_TotalRecords=0','Danh mục không tồn tại') + '\nSELECT * FROM LocalNewsCategoryRows WHERE CategoryID=p_CategoryID AND NOT IsDeleted;')
category_filter = "NOT IsDeleted AND (p_Keyword IS NULL OR p_Keyword='' OR CategoryName LIKE CONCAT('%',p_Keyword,'%')) AND (" + blank_filter('p_Status') + ' OR Status=p_Status)'
emit('CMS_SP_NewsCategory_GetList', paging() + f'\nSELECT COUNT(*) INTO p_TotalRecords FROM NewsCategories WHERE {category_filter};\nSELECT * FROM LocalNewsCategoryRows WHERE {category_filter} ORDER BY CategoryID LIMIT pageSize OFFSET skipRows;', page_declarations())
emit('SP_NewsCategory_GetList', "SELECT CategoryID,CategoryName,SubTags,(SELECT COUNT(*) FROM LocalPublicNews articles WHERE articles.CategoryID=categories.CategoryID) AS ArticleCount FROM NewsCategories categories WHERE NOT IsDeleted AND Status='ACTIVE' ORDER BY CategoryID;")
for name,order in [('SP_News_GetLatest','PublishedAt DESC,ArticleID DESC'),('SP_News_GetMostViewed','ViewCount DESC,PublishedAt DESC,ArticleID DESC')]:
    extra = ' AND (p_CategoryID IS NULL OR p_CategoryID=0 OR CategoryID=p_CategoryID)' if name.endswith('MostViewed') else ''
    emit(name, "IF p_Limit IS NULL OR p_Limit<0 OR p_Limit>10000 THEN SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Invalid local limit'; END IF;\n" + f'SELECT * FROM LocalPublicNews WHERE 1=1{extra} ORDER BY {order} LIMIT p_Limit;')

# Special multi-result, JSON batch, and submission procedures are emitted below.
def save():
    expected=set(CONTRACTS)-set(BLOCKED)
    actual={item['sp'] for item in MANIFEST}
    if actual != expected:
        raise ValueError('Unimplemented P1 contracts: ' + ','.join(sorted(expected-actual)))
    (ROOT/'009-content-procedures.sql').write_text('USE ticket_local;\nDELIMITER $$\n\n'+'\n\n'.join(PROCEDURES)+'\nDELIMITER ;\n',encoding='utf-8')
    (ROOT/'p1-contracts.json').write_text(json.dumps({'implemented':MANIFEST,'deferred':BLOCKED},ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print(json.dumps({'implemented':len(MANIFEST),'deferred':len(BLOCKED)}))


if __name__ == '__main__':
    # The special contracts are explicit SQL bodies, not generic success stubs.
    from p1_special_contracts import add_special_contracts
    add_special_contracts(emit, reject, paging, page_declarations)
    from content_read_contracts import add_read_contracts
    add_read_contracts(emit)
    save()
