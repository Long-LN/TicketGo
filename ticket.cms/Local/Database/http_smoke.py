"""Read-only HTTP checks plus CMS login against the running loopback stack."""

import datetime
import http.cookiejar
import html
import json
from pathlib import Path
import re
import urllib.error
import urllib.parse
import urllib.request

from smoke_expectations import MissingSmokeData, compare_public, load
import local_admin_auth
import local_db

ROOT = Path(__file__).resolve().parent
last_check = 'current local DB baseline'


class LocalRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, request, response, code, message, headers, new_url):
        if urllib.parse.urlsplit(new_url).hostname not in ('localhost', '127.0.0.1'):
            raise ValueError('A non-local redirect was blocked.')
        return super().redirect_request(request, response, code, message, headers, new_url)


def main():
    baseline = load()
    cookies = http.cookiejar.CookieJar()
    opener = urllib.request.build_opener(urllib.request.ProxyHandler({}), urllib.request.HTTPCookieProcessor(cookies), LocalRedirect())
    checked = []

    def request(port, path, payload=None, form=False, expected=200, expected_path=None, actor=None):
        global last_check
        last_check = str(port) + '/' + path
        endpoint = 'http://localhost:' + str(port) + '/' + path.lstrip('/')
        headers = {}
        if actor is not None:
            if port != 5611:
                raise ValueError('Staff assertions may only be sent to local Admin API.')
            headers.update(local_admin_auth.headers(actor[0], actor[1], '/' + path.lstrip('/'), 'POST' if payload is not None else 'GET'))
        body = None
        if payload is not None:
            body = (urllib.parse.urlencode(payload) if form else json.dumps(payload)).encode('utf-8')
            headers['Content-Type'] = 'application/x-www-form-urlencoded' if form else 'application/json'
        query = urllib.request.Request(endpoint, data=body, headers=headers)
        try:
            response = opener.open(query, timeout=12)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            if response.status != expected:
                raise RuntimeError('Unexpected HTTP status for ' + path)
            data = response.read()
            final_path = urllib.parse.urlsplit(response.url).path
            required_path = '/' + expected_path.lstrip('/') if expected_path is not None else urllib.parse.urlsplit('/' + path.lstrip('/')).path
            if final_path != required_path:
                raise RuntimeError('An unexpected redirect occurred for ' + path)
            checked.append({'port': port, 'path': path, 'status': response.status})
            return data, response.headers

    for port in range(5610, 5618):
        request(port, 'health')
    for action, key, field, expected_rows in baseline['public']:
        data = json.loads(request(5614, 'apis-home/v1.0/' + action)[0])
        compare_public(data, expected_rows, key, field, action)
    latest = json.loads(request(5614, 'apis-home/v1.0/GetLatestNews', {'Limit': 100})[0])
    compare_public(latest, baseline['latest'], 'ArticleID', 'Title', 'GetLatestNews')
    excluded_ids = {item['ArticleID'] for item in baseline['excluded']}
    if any(item.get('ArticleID') in excluded_ids for item in latest.get('Data', [])):
        raise RuntimeError('Hidden/future/deleted news leaked into the public API.')
    for action in ('GetContact', 'GetNewsList', 'GlobalSearch', 'Checkout'):
        request(5614, 'apis-home/v1.0/' + action, {} if action != 'GetContact' else None, expected=503)
    request(5611, 'v1.0/News_GetTree', {}, expected=503)

    login_html = request(5610, 'Account/FormLogin')[0].decode('utf-8')
    credentials = json.loads((ROOT / '.runtime/credentials.json').read_text(encoding='utf-8'))
    admin_username = credentials.get('admin_username', 'local.admin')
    form = {'username': admin_username, 'password': credentials['admin_password']}
    token = re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', login_html)
    if token:
        form['__RequestVerificationToken'] = token[1]
    result = json.loads(request(5610, 'Account/Login', form, form=True)[0])
    if result.get('ResponseCode') != 1:
        raise RuntimeError('CMS login with the local fixture failed.')
    landing = html.unescape(request(5610, '')[0].decode('utf-8'))
    if '<title>Trang chủ</title>' not in landing:
        raise RuntimeError('CMS login did not reach the home page.')
    sidebar = re.search(r'<aside\b.*?</aside>', landing, re.DOTALL)
    if sidebar is None or not all(label in sidebar[0] for label in ('CHỨC NĂNG', 'Trang chủ', 'Vận hành', 'Quản trị hệ thống', 'Quản trị trang chủ')):
        raise RuntimeError('The supported local navigation groups are missing.')
    menu_paths = set()
    for href in re.findall(r'<a\b[^>]*href="([^"]+)"', sidebar[0]):
        if href.startswith('javascript:'):
            continue
        target = urllib.parse.urlsplit(urllib.parse.urljoin('http://localhost:5610/', href))
        if target.scheme != 'http' or target.hostname != 'localhost' or target.port != 5610 or target.path.startswith('//'):
            raise RuntimeError('A sidebar link leaves the local CMS or has an invalid path.')
        menu_paths.add(target.path)
    if '/Home/ManagerUser' not in menu_paths or '/SystemManage/BannerManage' not in menu_paths:
        raise RuntimeError('Expected supported local CMS links are missing.')
    for page in sorted(menu_paths - {'/'}):
        body, _ = request(5610, page)
        if admin_username.encode('utf-8') not in body:
            raise RuntimeError('The protected CMS page did not retain local login: ' + page)
    partial, headers = request(5610, 'SystemManage/BannerManage_Partial')
    if headers.get('X-Total-Records') != str(len(baseline['categories'])):
        raise RuntimeError('The CMS banner category total differs from current DB.')
    if baseline['categories'] and 'banner-category' not in partial.decode('utf-8'):
        raise RuntimeError('The CMS banner category rows are missing.')

    venue = html.unescape(request(5610, 'Venue/GetList?PageIndex=1&PageSize=100')[0].decode('utf-8'))
    if baseline['venues'][0]['VenueName'] not in venue:
        raise RuntimeError('The CMS venue API differs from current DB.')
    hall = baseline['halls'][0]
    show = baseline['shows'][0]
    schedule = baseline['schedules'][0]
    schedule_id = schedule['ScheduleId']
    for path, label in (
        ('SystemManage/HallManage_Partial?pageIndex=1&pageSize=100&status=ALL', baseline['halls'][-1]['HallName']),
        ('SystemManage/HallManage_Info?hallID=' + str(hall['HallId']) + '&type=3', hall['HallName']),
        ('Show/ShowGetList?PageIndex=1&PageSize=100&Status=ALL', show['ShowName']),
        ('Show/ShowGetDetails?ShowID=' + str(show['ShowID']), show['ShowName']),
        ('Schedule/ScheduleGetList?PageIndex=1&PageSize=100&Status=ALL', schedule['ShowName']),
        ('Schedule/ScheduleGetDetail?ScheduleId=' + str(schedule_id) + '&Readonly=true', schedule['HallName']),
    ):
        content = html.unescape(request(5610, path)[0].decode('utf-8'))
        if label not in content:
            raise RuntimeError('CMS read flow differs from current DB: ' + path)
    # Read every current hall detail, including halls renamed by the user.
    for current_hall in baseline['halls'][1:]:
        content = html.unescape(request(5610, 'SystemManage/HallManage_Info?hallID=' + str(current_hall['HallId']) + '&type=3')[0].decode('utf-8'))
        if current_hall['HallName'] not in content:
            raise RuntimeError('A hall detail did not retain its current user-managed name.')
    seat_map = json.loads(request(5610, 'Schedule/GetShowSeatMapJson?scheduleId=' + str(schedule_id))[0])
    if schedule['Seats'] == 0:
        raise MissingSmokeData('The selected schedule has no mapped seats; no user data was changed.')
    if seat_map.get('ResponseCode') != 1 or len(seat_map.get('Data', {}).get('Seats', [])) != schedule['Seats']:
        raise RuntimeError('The CMS schedule seat map count differs from current DB.')
    actor_id = int(local_db.mysql_query("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + admin_username + "' AND Status AND NOT IsLock AND NOT IsDeleted;"))
    actor = (actor_id, admin_username)
    request(5611, 'v1.0/GetShowCategories', {'ShowID': schedule['ShowID']}, expected=401)
    categories = json.loads(request(5611, 'v1.0/GetShowCategories', {'ShowID': schedule['ShowID']}, actor=actor)[0])
    if categories.get('ResponseCode') != 1 or categories.get('Data') is None:
        raise RuntimeError('The local-only show category OUT adapter failed.')
    request(5611, 'v1.0/CancelSchedule', {'ScheduleId': schedule_id}, expected=503)
    canceled = json.loads(request(5611, 'v1.0/ChangeScheduleStatus', {'ScheduleID': schedule_id, 'Status': 'CANCELED', 'CancelReason': 'local guard test'}, actor=actor)[0])
    if canceled.get('ResponseCode', 0) > 0:
        raise RuntimeError('Cancellation unexpectedly succeeded in local mode.')
    public_shows = json.loads(request(5614, 'apis-home/v1.0/GetHomeShows', {'Limit': 20})[0])
    compare_public(public_shows, baseline['home_shows'], 'ShowID', 'ShowName', 'GetHomeShows')

    for previous_path in ('/Dashboard/DashboardManager', '/forbidden'):
        request(5610, 'Account/FormLogin?' + urllib.parse.urlencode({'returnUrl': previous_path}))
        login = json.loads(request(5610, 'Account/Login', {'username': admin_username, 'password': credentials['admin_password']}, form=True)[0])
        destination = urllib.parse.urlsplit(urllib.parse.urljoin('http://localhost:5610/', login.get('Extend') or ''))
        if login.get('ResponseCode') != 1 or (destination.scheme, destination.hostname, destination.port) != ('http', 'localhost', 5610) or destination.path not in ('/', '/Home', '/Home/Index'):
            raise RuntimeError('A stale dashboard/permission return URL was not recovered.')
        recovered = html.unescape(request(5610, destination.path)[0].decode('utf-8'))
        if '<title>Trang chủ</title>' not in recovered:
            raise RuntimeError('A recovered login did not open the CMS home page.')

    cookies.clear()
    request(5610, 'Account/FormLogin')
    staff_login = json.loads(request(5610, 'Account/Login', {'username': 'local.staff', 'password': credentials['staff_password']}, form=True)[0])
    if staff_login.get('ResponseCode') != 1:
        raise RuntimeError('The read-only staff fixture failed to authenticate.')
    staff_landing = html.unescape(request(5610, '')[0].decode('utf-8'))
    if '<title>Trang chủ</title>' not in staff_landing or 'href="/Home/ManagerUser"' in staff_landing or 'href="/SystemManage/BannerManage"' in staff_landing:
        raise RuntimeError('Staff home exposes administration links or cannot open the home page.')
    request(5610, 'Home/ManagerUser', expected_path='forbidden')
    request(5610, 'SystemManage/BannerManage', expected_path='forbidden')
    request(5610, 'Venue/VenueManager', expected_path='forbidden')
    request(5610, 'SystemManage/HallManage', expected_path='forbidden')
    request(5610, 'Show/ShowManager', expected_path='forbidden')
    request(5610, 'Schedule/ScheduleManager', expected_path='forbidden')
    report = {'result': 'PASS', 'requests': len(checked), 'checks': checked,
              'current_public_ids_content_and_order_verified': True, 'hidden_future_news_excluded': True,
              'baseline': 'verified current local DB; user data read only',
              'completed_at': datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat(), 'cms_login_and_protected_pages': True,
              'cms_admin_api_database_banner_flow': True, 'deferred_actions_return_503': True,
              'cms_local_landing_and_every_sidebar_link': True, 'sidebar_links_checked': len(menu_paths),
              'stale_login_return_urls_recovered': True, 'staff_cannot_access_admin_pages': True,
              'cms_performance_reads_and_public_show_discovery': True, 'cancellation_blocked_without_refund': True,
              'proxies_disabled': True, 'non_loopback_redirects_blocked': True}
    (ROOT / '.runtime/http-smoke.json').write_text(json.dumps(report, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps({key: value for key, value in report.items() if key != 'checks'}))


if __name__ == '__main__':
    try:
        main()
    except Exception as error:
        report = {'result': 'BLOCKED' if isinstance(error, MissingSmokeData) else 'FAIL',
                  'error_type': type(error).__name__,
                  'last_check': last_check,
                  'completed_at': datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()}
        # Never write raw response bodies, login payloads or driver exceptions.
        (ROOT / '.runtime/http-smoke.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps(report))
        raise SystemExit(1) from None
