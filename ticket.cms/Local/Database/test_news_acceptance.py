"""CNT-03 news CRUD through CMS with owned category/article/staff and public reads.

Never call public detail for user articles: that route increments ViewCount.
Public cache probes use a run-specific query key, never evict shared/user cache.
"""

import datetime
import hashlib
import json
import secrets
import sys
import urllib.parse
import uuid

from content_acceptance import CmsSession
import local_db

sys.path.insert(0, str(local_db.ROOT.parent))
from local_services import LocalS3


def main():
    local_db.verify_instance()
    credentials = local_db.load_credentials()
    run = 'news-' + uuid.uuid4().hex
    admin, staff, public = CmsSession(), CmsSession(), CmsSession()
    checks = []
    owned = {'category': 0, 'article': 0, 'staff': 0}
    report = {'result': 'IN_PROGRESS', 'fixture_run': run, 'checks': checks, 'fixtures': owned}
    query = local_db.mysql_query
    storage = LocalS3()
    image_key = 'Ticket/Banner/local-placeholder.png'
    image_status, image = storage.request('GET', image_key)

    def require(condition, label):
        if not condition:
            raise RuntimeError(label)
        checks.append(label)

    def snapshot(table, key, maximum):
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
        rows = query('SELECT JSON_ARRAY(' + ','.join('`' + field + '`' for field in columns) + ') FROM ticket_local.' + table + ' WHERE ' + key + '<=' + str(maximum) + ' ORDER BY ' + key + ';')
        return hashlib.sha256(rows.encode()).hexdigest()

    maxima = {table: int(query('SELECT COALESCE(MAX(' + key + '),0) FROM ticket_local.' + table + ';'))
              for table, key in (('NewsArticles', 'ArticleID'), ('NewsCategories', 'CategoryID'))}
    baseline = {table: snapshot(table, key, maxima[table]) for table, key in (('NewsArticles', 'ArticleID'), ('NewsCategories', 'CategoryID'))}

    def save():
        report['updated_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        encoded = json.dumps(report, indent=2) + '\n'
        (local_db.RUNTIME / 'news-acceptance.json').write_text(encoded, encoding='utf-8')
        (local_db.RUNTIME / ('news-acceptance-' + run + '.json')).write_text(encoded, encoding='utf-8')

    def post(action, data, session=admin):
        status, path, content = session.request(5610, 'SystemManage/' + action, data)
        require(status == 200 and path == '/SystemManage/' + action, action + ' request retains authenticated route')
        return json.loads(content)

    def article():
        value = query("SELECT JSON_OBJECT('ArticleID',ArticleID,'CategoryID',CategoryID,'Title',Title,'Description',Description,'SubTag',SubTag,'Slug',Slug,'SeoTitle',SeoTitle,'SeoDescription',SeoDescription,'SeoKeyword',SeoKeyword,'SeoImage',SeoImage,'ThumbnailUrl',ThumbnailUrl,'ContentHTML',ContentHTML,'Status',Status,'IsDeleted',IsDeleted,'CreatedBy',CreatedBy,'UpdatedBy',UpdatedBy,'ViewCount',ViewCount) FROM ticket_local.NewsArticles WHERE ArticleID=" + str(owned['article']) + ';')
        return json.loads(value)

    def public_detail(present, title=None):
        before = article()['ViewCount']
        status, _, content = public.request(5614, 'apis-home/v1.0/GetNewsById', {'ArticleID': owned['article']}, json_body=True)
        result = json.loads(content)
        if present:
            item = (result.get('Data') or {}).get('Article') or {}
            require(status == 200 and result.get('ResponseCode') == 1 and item.get('ArticleID') == owned['article'] and item.get('Title') == title, 'Public detail exposes correct owned published article')
            require(article()['ViewCount'] == before + 1, 'Public detail increments only owned article view count')
            require(item.get('SeoTitle') == article()['SeoTitle'] and item.get('SeoKeyword') == article()['SeoKeyword'], 'Public detail reflects saved SEO fields')
        else:
            require(status == 200 and result.get('ResponseCode') != 1 and not (result.get('Data') or {}).get('Article'), 'Public detail excludes hidden, future, deleted or hidden-category article')
            require(article()['ViewCount'] == before, 'Excluded detail does not increment view count')

    def latest(phase):
        status, _, content = public.request(5614, 'apis-home/v1.0/GetLatestNews?acceptance=' + run + '&phase=' + phase, {'Limit': 100}, json_body=True)
        result = json.loads(content)
        require(status == 200 and result.get('ResponseCode') == 1, 'Public latest request succeeds')
        return [item for item in result.get('Data') or [] if item.get('ArticleID') == owned['article']]

    save()
    try:
        require(image_status == 200 and image.startswith(b'\x89PNG'), 'Referenced local media exists before test')
        status, _, _ = public.request(5614, 'health')
        require(status == 200, 'Verified local HomePage API is healthy')
        admin.login(credentials['admin_username'], credentials['admin_password'])
        admin.open_page('SystemManage/NewsCategoryManage')
        require(post('NewsCategory_Insert', {'CategoryName': run, 'SubTags': run + '-tag', 'IsActive': 'true'}).get('ResponseCode') == 1, 'Create owned category through CMS without NewsTree')
        owned['category'] = int(query("SELECT CategoryID FROM ticket_local.NewsCategories WHERE CategoryName='" + run + "';"))
        save()
        admin.open_page('Home/ManagerUser')
        password = 'Aa1!' + secrets.token_hex(18)
        status, _, content = admin.request(5610, 'Home/SaveDataUser', {'Username': run, 'FullName': run, 'Email': run + '@example.invalid', 'Password': password, 'ConfirmPassword': password, 'Status': 'true', 'IsAdministrator': 'false'})
        require(status == 200 and json.loads(content).get('ResponseCode') == 1, 'Create owned staff with no content grants')
        owned['staff'] = int(query("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + run + "';"))
        staff.login(run, password)
        staff.open_page('Home/ChangePassword')
        admin.open_page('SystemManage/NewsManage')
        status, _, content = admin.request(5610, 'SystemManage/NewsArticle_Info?articleID=0')
        require(status == 200 and run.encode() in content and b'name="__RequestVerificationToken"' in content, 'CMS article editor loads owned category and antiforgery token')
        now = datetime.datetime.now()
        data = {'Title': run, 'Description': run + '-description', 'SubTag': run + '-tag', 'CategoryID': owned['category'],
                'ThumbnailUrl': 'http://localhost:9100/ticket-local/' + image_key, 'ContentHTML': '<p>' + run + '</p><script>fixture_script()</script><img src="/fixture.png" onerror="fixture_error()">',
                'PublishAt': (now - datetime.timedelta(days=1)).strftime('%d/%m/%Y %H:%M:%S'), 'Status': 'ACTIVE', 'Slug': run,
                'SeoTitle': run + '-seo', 'SeoDescription': run + '-seo-description', 'SeoKeyword': run + '-keyword', 'SeoImage': '', 'CreatedBy': 'forged-actor'}
        for invalid in (dict(data, Title=''), dict(data, PublishAt='invalid'), dict(data, CategoryID=2147483647), dict(data, Status='INVALID')):
            require(post('NewsArticle_Insert', invalid).get('ResponseCode', 0) < 0, 'Invalid title/date/category/status create rejected')
        require(query("SELECT COUNT(*) FROM ticket_local.NewsArticles WHERE Slug='" + run + "';") == '0', 'Invalid creates write no article')
        status, _, _ = admin.request(5610, 'SystemManage/NewsArticle_Insert', data, csrf=False)
        require(status == 400, 'Article create without antiforgery token denied')
        require(staff.request(5610, 'SystemManage/NewsArticle_Insert', data)[1] == '/forbidden', 'Ungranted staff cannot create article')
        require(post('NewsArticle_Insert', data).get('ResponseCode') == 1, 'Create owned article through CMS')
        owned['article'] = int(query("SELECT ArticleID FROM ticket_local.NewsArticles WHERE Slug='" + run + "' AND CreatedBy='" + credentials['admin_username'] + "';"))
        save()
        saved = article()
        require(saved['Title'] == data['Title'] and saved['SubTag'] == data['SubTag'] and saved['Slug'] == run and saved['CreatedBy'] == credentials['admin_username'], 'DB retains article fields and authenticated actor')
        require(saved['SeoImage'] == saved['ThumbnailUrl'] and saved['SeoTitle'] == data['SeoTitle'] and saved['SeoKeyword'] == data['SeoKeyword'], 'SEO fields round trip and cover supplies default SEO image')
        require('<script' not in saved['ContentHTML'].lower() and 'onerror' not in saved['ContentHTML'].lower() and '<p>' + run + '</p>' in saved['ContentHTML'], 'Service sanitizes active HTML while preserving content')
        before_duplicate = article()
        require(post('NewsArticle_Insert', data).get('ResponseCode', 0) < 0 and article() == before_duplicate, 'Duplicate slug is rejected without changing saved article')
        public_detail(True, run)
        require(len(latest('stable-cache')) == 1, 'Latest news includes owned active published article')
        update = dict(data, ArticleID=owned['article'], Title=run + '-edited', ContentHTML='<p>' + run + '-edited</p>', SeoTitle=run + '-seo-edited', UpdatedBy='forged-actor')
        before_denied = article()
        for action, payload in (('NewsArticle_Update', update), ('NewsArticle_ToggleStatus', {'articleID': owned['article']}), ('NewsArticle_Delete', {'articleID': owned['article']})):
            require(staff.request(5610, 'SystemManage/' + action, payload)[1] == '/forbidden' and article() == before_denied, action + ' denies ungranted staff without write')
        require(post('NewsArticle_Update', update).get('ResponseCode') == 1 and article()['UpdatedBy'] == credentials['admin_username'], 'Update owned article records session actor')
        public_detail(True, update['Title'])
        cached = latest('stable-cache')
        report['cache_probe'] = {'same_url_reflects_update_immediately': len(cached) == 1 and cached[0].get('Title') == update['Title'], 'configured_ttl_seconds': 60}
        require(report['cache_probe']['same_url_reflects_update_immediately'], 'DEC-A11 same URL/body reflects update immediately in local mode')
        require(latest('updated-fresh')[0]['Title'] == update['Title'], 'Fresh-query latest news reflects saved update')
        status, _, content = admin.request(5610, 'SystemManage/NewsArticle_Info?articleID=' + str(owned['article']))
        require(status == 200 and update['Title'].encode() in content and update['SeoTitle'].encode() in content, 'Reloaded CMS article editor retains edited content and SEO')
        require(post('NewsArticle_Update', dict(update, PublishAt=(now + datetime.timedelta(days=2)).strftime('%d/%m/%Y %H:%M:%S'))).get('ResponseCode') == 1, 'Schedule owned article for future')
        public_detail(False)
        require(not latest('future'), 'Latest excludes future article')
        require(post('NewsArticle_Update', update).get('ResponseCode') == 1, 'Restore owned publish time')
        require(post('NewsArticle_ToggleStatus', {'articleID': owned['article']}).get('ResponseCode') == 1 and article()['Status'] == 'HIDDEN', 'Hide owned article')
        public_detail(False)
        require(not latest('hidden'), 'Latest excludes hidden article')
        require(not latest('stable-cache'), 'DEC-A11 same URL/body immediately excludes hidden article')
        require(post('NewsArticle_ToggleStatus', {'articleID': owned['article']}).get('ResponseCode') == 1, 'Show owned article again')
        admin.open_page('SystemManage/NewsCategoryManage')
        require(post('NewsCategory_ToggleStatus', {'categoryID': owned['category']}).get('ResponseCode') == 1, 'Hide owned category')
        public_detail(False)
        require(not latest('hidden-category'), 'Latest excludes article in hidden category')
        require(post('NewsCategory_ToggleStatus', {'categoryID': owned['category']}).get('ResponseCode') == 1, 'Show owned category again')
        admin.open_page('SystemManage/NewsManage')
        require(post('NewsArticle_Delete', {'articleID': owned['article']}).get('ResponseCode') == 1 and article()['IsDeleted'], 'CMS soft-deletes owned article')
        public_detail(False)
        require(not latest('deleted'), 'Latest excludes deleted article')
        require(not latest('stable-cache'), 'DEC-A11 same URL/body immediately excludes deleted article')
        require(query("SELECT COUNT(*) FROM cms_admin_local.AdminUserLogs l JOIN cms_admin_local.AdminUsers u ON u.UserID=l.UserID WHERE u.Username='" + credentials['admin_username'] + "' AND l.Description LIKE '%" + run + "%';") != '0', 'CMS records authenticated article creation audit')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        local_db.verify_instance()
        if owned['article']:
            query('DELETE FROM ticket_local.NewsArticles WHERE ArticleID=' + str(owned['article']) + " AND Slug='" + run + "' AND CreatedBy='" + credentials['admin_username'] + "';")
        if owned['category']:
            query('DELETE FROM ticket_local.NewsCategories WHERE CategoryID=' + str(owned['category']) + " AND CategoryName='" + run + "' AND CreatedBy='" + credentials['admin_username'] + "';")
        if owned['staff']:
            require(query('SELECT COUNT(*) FROM cms_admin_local.AdminUsers WHERE UserID=' + str(owned['staff']) + " AND Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';") == '1', 'Staff cleanup verifies ownership')
            query('DELETE FROM cms_admin_local.AdminUserFunctionRights WHERE UserID=' + str(owned['staff']) + '; DELETE FROM cms_admin_local.AdminUsers WHERE UserID=' + str(owned['staff']) + " AND Username='" + run + "';")
        preserved = all(snapshot(table, key, maxima[table]) == baseline[table] for table, key in (('NewsArticles', 'ArticleID'), ('NewsCategories', 'CategoryID')))
        clean = query("SELECT (SELECT COUNT(*) FROM ticket_local.NewsArticles WHERE Slug='" + run + "')+(SELECT COUNT(*) FROM ticket_local.NewsCategories WHERE CategoryName='" + run + "')+(SELECT COUNT(*) FROM cms_admin_local.AdminUsers WHERE Username='" + run + "');") == '0'
        media_preserved = storage.request('GET', image_key) == (image_status, image)
        report.update({'existing_content_preserved': preserved, 'fixture_cleanup_verified': clean, 'media_preserved': media_preserved,
                       'requests': admin.requests + staff.requests + public.requests})
        if not preserved or not clean or not media_preserved:
            report['result'] = 'FAIL'
        save()
        print(json.dumps({key: report[key] for key in ('result', 'requests', 'existing_content_preserved', 'fixture_cleanup_verified', 'media_preserved')} | {'checks': len(checks), 'failed_check': report.get('failed_check'), 'cache_probe': report.get('cache_probe')}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
