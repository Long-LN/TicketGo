"""Real local API/CMS authorization using run-owned users, grants and venues."""

import datetime
import hashlib
import json
import secrets
import time
import urllib.error
import urllib.request
import uuid

from content_acceptance import CmsSession
import local_admin_auth
import local_db


def main():
    local_db.verify_instance()
    run = 'auth-' + uuid.uuid4().hex
    username = run
    password = secrets.token_hex(24)
    checks = []
    calls = 0
    user_id = 0
    venues = []
    report = {'result': 'IN_PROGRESS', 'fixture_run': run}
    opener = urllib.request.build_opener(urllib.request.ProxyHandler({}))

    def require(value, description):
        if not value:
            raise RuntimeError(description)
        checks.append(description)

    def snapshot():
        # Excludes fixture identities only; keep the digest in memory, never log hashes/passwords.
        return hashlib.sha256(local_db.mysql_query("SELECT JSON_ARRAY(UserID,Username,Email,FullName,PasswordHash,IsAdministrator,Status,IsLock,IsDeleted,CreatedUser) FROM cms_admin_local.AdminUsers WHERE CreatedUser<>'" + run + "' ORDER BY UserID; SELECT JSON_ARRAY(UserID,FunctionID,IsGrant,IsRead,IsInsert,IsUpdate,IsDelete,CreatedUserID) FROM cms_admin_local.AdminUserFunctionRights WHERE UserID<>" + str(user_id) + ' ORDER BY UserID,FunctionID;').encode('utf-8')).digest()

    def request(path, body=None, *, headers=None, method='POST', expected=200):
        nonlocal calls
        if not path.startswith('/v1.0/'):
            raise ValueError('Fixed loopback Admin routes only.')
        supplied = dict(headers or {})
        data = None if method == 'GET' else json.dumps(body if body is not None else {}).encode('utf-8')
        supplied['Content-Type'] = 'application/json'
        query = urllib.request.Request('http://localhost:5611' + path, data=data, headers=supplied, method=method)
        try:
            response = opener.open(query, timeout=12)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            calls += 1
            content = response.read()
            if response.status != expected:
                raise RuntimeError('Unexpected authorization status for ' + path + ': ' + str(response.status) + ', expected ' + str(expected))
            return json.loads(content) if content else None

    def signed(path, body=None, *, expected=200, **options):
        method = options.pop('method', 'POST')
        return request(path, body, headers=local_admin_auth.headers(user_id, username, path, method, **options), method=method, expected=expected)

    def grants(*, read=True, insert=False, update=False, delete=False):
        local_db.mysql_query('UPDATE cms_admin_local.AdminUserFunctionRights SET IsGrant=' + str(int(read)) + ',IsRead=' + str(int(read)) + ',IsInsert=' + str(int(insert)) + ',IsUpdate=' + str(int(update)) + ',IsDelete=' + str(int(delete)) + ' WHERE UserID=' + str(user_id) + ';')

    before = None
    try:
        with opener.open('http://localhost:5611/swagger/v1.0/swagger.json', timeout=12) as response:
            specification = json.load(response)
        protected_routes = 0
        for route, operations in specification['paths'].items():
            path = route.replace('{id}', '1')
            if not path.startswith('/v1.0/') or '{' in path:
                raise RuntimeError('Unexpected local API route; review before probing.')
            for method in operations:
                if method not in ('post', 'get'):
                    raise RuntimeError('Unexpected method in Admin API route inventory.')
                # Empty inputs plus authorization before action execution; no valid mutation is sent.
                expected = 503 if path.endswith(('/News_GetTree', '/CancelSchedule')) else 401
                request(path, {}, method=method.upper(), expected=expected)
                protected_routes += 1
        require(protected_routes > 100, 'Every current Swagger Admin route denies anonymous calls or stays disabled')
        report['anonymous_routes_checked'] = protected_routes
        password_hash = hashlib.md5(password.encode('utf-8')).hexdigest()
        user_id = int(local_db.mysql_query("USE cms_admin_local; INSERT INTO AdminUsers(Username,FullName,PasswordHash,CreatedUser) VALUES('" + username + "','" + run + "','" + password_hash + "','" + run + "'); SELECT LAST_INSERT_ID();"))
        local_db.mysql_query("INSERT INTO cms_admin_local.AdminUserFunctionRights(UserID,FunctionID,IsGrant,IsRead,CreatedUserID) SELECT " + str(user_id) + ",FunctionID,1,1," + str(user_id) + " FROM cms_admin_local.AdminFunctions WHERE ActionName='VenueManager';")
        before = snapshot()
        path = '/v1.0/GetVenueList'
        payload = {'PageIndex': 1, 'PageSize': 10}
        request(path, payload, expected=401)
        require(True, 'Anonymous read denied')
        request('/v1.0/SaveVenue', {}, expected=401)
        require(True, 'Anonymous mutation denied before model binding/service')
        assertion = local_admin_auth.headers(user_id, username, path)
        request(path, payload, headers={'X-API-KEY': assertion['X-API-KEY']}, expected=401)
        require(True, 'Service key alone denied')
        request(path, payload, headers={'X-Ticket-Cms-Actor': assertion['X-Ticket-Cms-Actor']}, expected=401)
        require(True, 'Actor alone denied')
        for options in ({'key': 'invalid'}, {'secret': 'invalid-signing-key'}, {'issued_at': int(time.time()) - 120},
                        {'issued_at': int(time.time()) + 60}, {'signed_path': '/v1.0/SaveVenue'}):
            signed(path, payload, expected=401, **options)
        require(True, 'Wrong key/signature, expired/future and cross-route assertions denied')
        altered = dict(assertion)
        altered['X-Ticket-Cms-Actor'] += 'x'
        request(path, payload, headers=altered, expected=401)
        require(True, 'Tampered assertion denied')
        request(path, payload, headers=local_admin_auth.headers(user_id, 'other-' + run, path), expected=403)
        request(path, payload, headers=local_admin_auth.headers(2147483647, username, path), expected=403)
        require(True, 'Signed ID/username mismatch and missing account denied')
        require(signed(path, payload).get('ResponseCode') == 1, 'Read grant allows real venue read')
        signed('/v1.0/GetListShow', payload, expected=403)
        require(True, 'Unrelated module grant denied')

        venue_payload = {'VenueName': run, 'VenueAddr': 'local fixture', 'Status': 'INACTIVE', 'UpdatedBy': 'forged-admin'}
        signed('/v1.0/SaveVenue', venue_payload, expected=403)
        require(local_db.mysql_query("SELECT COUNT(*) FROM ticket_local.Venues WHERE VenueName='" + run + "';") == '0', 'Read-only create denied without DB write')
        grants(insert=True)
        require(signed('/v1.0/SaveVenue', venue_payload).get('ResponseCode') == 1, 'Insert grant creates own fixture')
        venue = int(local_db.mysql_query("SELECT VenueId FROM ticket_local.Venues WHERE VenueName='" + run + "';"))
        venues.append(venue)
        require(local_db.mysql_query('SELECT CreatedBy FROM ticket_local.Venues WHERE VenueId=' + str(venue) + ';') == username, 'CreatedBy uses signed actor instead of forged body')
        update_payload = dict(venue_payload, VenueID=venue, VenueName=run + '-edited')
        signed('/v1.0/SaveVenue', update_payload, expected=403)
        signed('/v1.0/DeleteVenue', {'VenueID': venue, 'UpdatedBy': 'forged-admin'}, expected=403)
        require(local_db.mysql_query('SELECT VenueName FROM ticket_local.Venues WHERE VenueId=' + str(venue) + ';') == run, 'Insert grant cannot update or delete existing fixture')
        grants(update=True)
        require(signed('/v1.0/SaveVenue', update_payload).get('ResponseCode') == 1, 'Update grant updates own fixture')
        require(local_db.mysql_query('SELECT UpdatedBy FROM ticket_local.Venues WHERE VenueId=' + str(venue) + ';') == username, 'UpdatedBy uses signed actor')
        signed('/v1.0/SaveVenue', dict(venue_payload, VenueName=run + '-second'), expected=403)
        require(True, 'Update grant cannot create via compound save route')
        grants(read=False)
        signed(path, payload, expected=403)
        require(True, 'Grant revocation takes effect on next API request')
        grants(delete=True)
        require(signed('/v1.0/DeleteVenue', {'VenueID': venue, 'UpdatedBy': 'forged-admin'}).get('ResponseCode') == 1, 'Delete grant deletes own fixture')
        require(local_db.mysql_query('SELECT CONCAT(IsDeleted,\':\',UpdatedBy) FROM ticket_local.Venues WHERE VenueId=' + str(venue) + ';') == '1:' + username, 'Delete audit uses signed actor')

        for column in ('IsLock', 'IsDeleted'):
            local_db.mysql_query('UPDATE cms_admin_local.AdminUsers SET ' + column + '=1 WHERE UserID=' + str(user_id) + " AND CreatedUser='" + run + "';")
            signed(path, payload, expected=403)
            local_db.mysql_query('UPDATE cms_admin_local.AdminUsers SET ' + column + '=0 WHERE UserID=' + str(user_id) + " AND CreatedUser='" + run + "';")
        local_db.mysql_query('UPDATE cms_admin_local.AdminUsers SET Status=0 WHERE UserID=' + str(user_id) + ';')
        signed(path, payload, expected=403)
        local_db.mysql_query('UPDATE cms_admin_local.AdminUsers SET Status=1 WHERE UserID=' + str(user_id) + ';')
        require(True, 'Locked, deleted and inactive actors denied despite valid fresh signature')
        local_db.mysql_query('UPDATE cms_admin_local.AdminUsers SET IsAdministrator=1 WHERE UserID=' + str(user_id) + ';')
        require(signed('/v1.0/GetListShow', payload).get('ResponseCode') == 1, 'Current admin status grants access to an active mapped function')
        local_db.mysql_query('UPDATE cms_admin_local.AdminUsers SET IsAdministrator=0 WHERE UserID=' + str(user_id) + ';')
        signed('/v1.0/GetListShow', payload, expected=403)
        require(True, 'Admin demotion is read from DB on the next request')
        signed('/v1.0/GetDashboardFinanceRecon', {}, expected=403)
        signed('/v1.0/CancelTicket', {}, expected=403)
        require(True, 'Unmapped financial operations fail closed')
        signed('/v1.0/Voucher/1', method='GET', expected=403)
        require(True, 'GET controller/id route also enforces permissions')

        session = CmsSession()
        session.login(username, password)
        session.open_page('Venue/VenueManager')
        status, final_path, _ = session.request(5610, 'Venue/GetList?PageIndex=1&PageSize=10')
        require(status == 200 and final_path == '/Venue/GetList', 'Real CMS cookie reaches authorized Admin API through handler')
        grants(read=False)
        _, final_path, _ = session.request(5610, 'Venue/GetList?PageIndex=1&PageSize=10')
        require(final_path == '/forbidden', 'Existing CMS session loses revoked module immediately')
        grants()
        local_db.mysql_query('UPDATE cms_admin_local.AdminUsers SET IsLock=1 WHERE UserID=' + str(user_id) + ';')
        _, final_path, _ = session.request(5610, 'Venue/GetList?PageIndex=1&PageSize=10')
        require(final_path == '/forbidden', 'Existing CMS session blocked when local actor is locked')
        local_db.mysql_query('UPDATE cms_admin_local.AdminUsers SET IsLock=0 WHERE UserID=' + str(user_id) + ';')
        require(snapshot() == before, 'All user-managed identities and grants unchanged')
        report['result'] = 'PASS'
    except Exception:
        report['result'] = 'FAIL'
        raise
    finally:
        local_db.verify_instance()
        # Exact IDs and ownership only. User audit logs are intentionally retained.
        if user_id:
            owned = local_db.mysql_query('SELECT COUNT(*) FROM cms_admin_local.AdminUsers WHERE UserID=' + str(user_id) + " AND Username='" + run + "' AND CreatedUser='" + run + "';") == '1'
            if owned:
                local_db.mysql_query('DELETE FROM cms_admin_local.AdminUserFunctionRights WHERE UserID=' + str(user_id) + '; DELETE FROM cms_admin_local.AdminUsers WHERE UserID=' + str(user_id) + " AND CreatedUser='" + run + "';")
        for venue in venues:
            local_db.mysql_query('DELETE FROM ticket_local.Venues WHERE VenueId=' + str(venue) + " AND CreatedBy IN ('" + run + "','forged-admin') AND VenueName IN ('" + run + "','" + run + "-edited');")
        remaining = local_db.mysql_query("SELECT COUNT(*) FROM cms_admin_local.AdminUsers WHERE CreatedUser='" + run + "'; SELECT COUNT(*) FROM ticket_local.Venues WHERE VenueName IN ('" + run + "','" + run + "-edited');")
        report.update({'checks': checks, 'api_requests': calls, 'cms_requests': session.requests if 'session' in locals() else 0,
                       'fixture_cleanup_verified': remaining.splitlines() == ['0', '0'],
                       'completed_at': datetime.datetime.now().astimezone().isoformat()})
        if not report['fixture_cleanup_verified']:
            report['result'] = 'FAIL'
        (local_db.RUNTIME / 'admin-authorization.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps({'result': report['result'], 'checks': len(checks), 'api_requests': calls, 'fixture_cleanup_verified': report['fixture_cleanup_verified']}))


if __name__ == '__main__':
    main()
