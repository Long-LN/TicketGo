"""CMS content acceptance with run-owned fixtures; never rewrite user seed data."""

import datetime
import argparse
import html
import http.cookiejar
import json
from pathlib import Path
import re
import urllib.error
import urllib.parse
import urllib.request
import uuid

import local_db
from http_smoke import LocalRedirect

ROOT = Path(__file__).resolve().parent
MODULES = (
    {'name': 'staff', 'table': 'StaffMembers', 'id': 'StaffID', 'field': 'FullName',
     'position': 'DisplayOrder', 'maximum': 8, 'page': 'SystemManage/StaffSponsorManage',
     'insert': 'SystemManage/Staff_Insert', 'update': 'SystemManage/Staff_Update',
     'delete': 'SystemManage/Staff_Delete', 'public': 'GetStaffs', 'json': False},
    {'name': 'sponsor', 'table': 'Sponsors', 'id': 'SponsorID', 'field': 'SponsorName',
     'position': 'DisplayOrder', 'maximum': 10, 'page': 'SystemManage/StaffSponsorManage',
     'insert': 'SystemManage/Sponsor_Insert', 'update': 'SystemManage/Sponsor_Update',
     'delete': 'SystemManage/Sponsor_Delete', 'public': 'GetSponsors', 'json': False},
    {'name': 'capability', 'table': 'SiteCapabilities', 'id': 'CapabilityId', 'request_id': 'CapabilityID', 'field': 'Title',
     'position': 'Position', 'maximum': 10, 'page': 'SystemManage/CapabilityManage',
     'insert': 'SystemManage/Capability_Insert', 'update': 'SystemManage/Capability_Update',
     'delete': 'SystemManage/Capability_Delete', 'public': 'GetSiteCapabilities', 'json': False},
    {'name': 'sector', 'table': 'BusinessSectors', 'id': 'SectorId', 'field': 'Title',
     'position': 'Position', 'maximum': 10, 'page': 'BusinessSector/BusinessSectorManage',
     'insert': 'BusinessSector/Insert', 'update': 'BusinessSector/Update',
     'delete': 'BusinessSector/Delete', 'public': 'GetBusinessSectors', 'json': True},
    {'name': 'service', 'table': 'SiteServices', 'id': 'ServiceId', 'field': 'Title',
     'position': 'Position', 'maximum': 10, 'page': 'SiteService/SiteServiceManage',
     'insert': 'SiteService/Insert', 'update': 'SiteService/Update',
     'delete': 'SiteService/Delete', 'public': 'GetServiceSystemList', 'public_post': True, 'json': True},
)


class MissingScenario(RuntimeError):
    pass


class CmsSession:
    def __init__(self):
        self.cookies = http.cookiejar.CookieJar()
        self.opener = urllib.request.build_opener(urllib.request.ProxyHandler({}), urllib.request.HTTPCookieProcessor(self.cookies), LocalRedirect())
        self.csrf = None
        self.requests = 0

    def request(self, port, path, data=None, *, json_body=False, csrf=True):
        if port not in (5610, 5614) or path.startswith(('/', '//')) or '://' in path:
            raise ValueError('Only fixed local CMS/public acceptance endpoints are allowed.')
        headers = {}
        body = None
        if data is not None:
            body = (json.dumps(data) if json_body else urllib.parse.urlencode(data)).encode('utf-8')
            headers['Content-Type'] = 'application/json' if json_body else 'application/x-www-form-urlencoded'
            if port == 5610 and csrf and self.csrf:
                headers['X-CSRF-TOKEN'] = self.csrf
        request = urllib.request.Request('http://localhost:' + str(port) + '/' + path, data=body, headers=headers)
        try:
            response = self.opener.open(request, timeout=30)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            self.requests += 1
            return response.status, urllib.parse.urlsplit(response.url).path, response.read()

    def login(self, username, password):
        status, _, content = self.request(5610, 'Account/FormLogin')
        if status != 200:
            raise RuntimeError('Local login page failed.')
        status, _, content = self.request(5610, 'Account/Login', {'username': username, 'password': password})
        if status != 200 or json.loads(content).get('ResponseCode') != 1:
            raise RuntimeError('Local CMS fixture authentication failed.')

    def open_page(self, path):
        status, final_path, content = self.request(5610, path)
        if status != 200 or final_path != '/' + path:
            raise RuntimeError('Protected content page did not retain login.')
        token = re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', content.decode('utf-8'))
        if token is None:
            raise RuntimeError('No antiforgery token on the content page.')
        self.csrf = html.unescape(token[1])


def query_rows(module, predicate):
    columns = [module['id'], module['field'], module['position'], 'IsDeleted', 'CreatedBy', 'UpdatedBy']
    pairs = ','.join("'" + field + "'," + field for field in columns)
    text = local_db.mysql_query('SELECT JSON_OBJECT(' + pairs + ') FROM ticket_local.' + module['table'] + ' WHERE ' + predicate + ';')
    return [json.loads(line) for line in text.splitlines() if line]


def main(module_names=None):
    local_db.verify_instance()
    run = 'cnt-' + uuid.uuid4().hex
    report = {'result': 'IN_PROGRESS', 'fixture_run': run, 'scope': 'CMS writes, DB readback, fresh-query public reads; browser/cache expiry/direct API authorization not covered', 'modules': [], 'fixtures': []}
    report_path = local_db.RUNTIME / 'content-acceptance.json'

    def save():
        report['updated_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        encoded = json.dumps(report, indent=2) + '\n'
        report_path.write_text(encoded, encoding='utf-8')
        (local_db.RUNTIME / ('content-acceptance-' + run + '.json')).write_text(encoded, encoding='utf-8')

    save()
    credentials = local_db.load_credentials()
    admin = credentials['admin_username']
    session = CmsSession()
    staff = CmsSession()
    owned = []
    try:
        session.login(admin, credentials['admin_password'])
        staff.login('local.staff', credentials['staff_password'])
        for module in MODULES:
            if module_names and module['name'] not in module_names:
                continue
            name = run + '-' + module['name']
            used = {row[module['position']] for row in query_rows(module, 'NOT IsDeleted')}
            free = next((value for value in range(1, module['maximum'] + 1) if value not in used), None)
            if free is None:
                raise MissingScenario('No free display slot for ' + module['name'] + '; user data preserved.')
            if query_rows(module, module['field'] + " IN ('" + name + "','" + name + "-edited')"):
                raise RuntimeError('Refuse an existing fixture identity.')
            session.open_page(module['page'])
            data = {module['field']: name, module['position']: free}
            if module['name'] == 'staff':
                data.update({'Title': 'Local acceptance', 'Description': 'Run-owned fixture'})
            if module['name'] in ('sector', 'capability'):
                data.update({'Description': '<p>Run-owned fixture</p>', 'LinkCta': '/about'})
            if module['name'] == 'service':
                data.update({'Description': 'Run-owned service', 'Content': 'Local fixture', 'DetailContent': '<p>Local fixture</p>',
                             'ActionType': 'LINK_URL', 'LinkCta': '/about', 'HasRegister': False})

            # Server validation must reject the invalid create, leaving no row.
            invalid = dict(data, **{module['field']: ''})
            status, final_path, content = session.request(5610, module['insert'], invalid, json_body=module['json'])
            if status != 200 or final_path != '/' + module['insert'] or json.loads(content).get('ResponseCode', 0) > 0:
                raise RuntimeError('Invalid content create was not rejected: ' + module['name'])
            if query_rows(module, module['field'] + "='" + name + "'"):
                raise RuntimeError('Invalid content create wrote a row.')

            # Keep the exact run identity before a write so an ambiguous response can be reconciled.
            owned.append((module, name))
            report['pending_fixture'] = {'module': module['name'], 'name': name, 'created_by': admin}
            save()
            status, final_path, content = session.request(5610, module['insert'], data, json_body=module['json'])
            if status != 200 or final_path != '/' + module['insert'] or json.loads(content).get('ResponseCode', 0) <= 0:
                raise RuntimeError('Content create failed: ' + module['name'])
            created = query_rows(module, module['field'] + "='" + name + "'")
            if len(created) != 1 or created[0]['CreatedBy'] != admin or created[0]['IsDeleted']:
                raise RuntimeError('Created content identity/audit did not match DB.')
            identifier = created[0][module['id']]
            report['fixtures'].append({'module': module['name'], 'id': identifier})
            report.pop('pending_fixture', None)
            save()

            def public_check(expected_name, phase, present=True):
                payload = {'PageIndex': 1, 'PageSize': 100} if module.get('public_post') else None
                status, _, content = session.request(5614, 'apis-home/v1.0/' + module['public'] + '?acceptance=' + run + '&phase=' + phase, payload, json_body=True)
                result = json.loads(content)
                items = (result.get('Data') or {}).get('Items', []) if module.get('public_post') else result.get('Data') or []
                matching = [row for row in items if row.get(module['id']) == identifier]
                if status != 200 or result.get('ResponseCode') != 1 or len(matching) != int(present):
                    raise RuntimeError('Public content visibility differs from DB: ' + module['name'] + '/' + phase)
                if present and matching[0].get(module['field']) != expected_name:
                    raise RuntimeError('Public content did not reflect saved text.')

            public_check(name, 'created')
            request_id = module.get('request_id', module['id'])
            update = dict(data, **{module['field']: name + '-edited', request_id: identifier})
            # The current staff fixture has no grants for these content actions.
            before = query_rows(module, module['id'] + '=' + str(identifier))
            status, final_path, _ = staff.request(5610, module['update'], update, json_body=module['json'])
            if status not in (200, 403) or (status == 200 and final_path != '/forbidden'):
                raise RuntimeError('Staff content write did not reach permission denial.')
            if query_rows(module, module['id'] + '=' + str(identifier)) != before:
                raise RuntimeError('A denied staff write modified content.')

            status, _, content = session.request(5610, module['update'], update, json_body=module['json'])
            if status != 200 or json.loads(content).get('ResponseCode', 0) <= 0:
                raise RuntimeError('Content update failed: ' + module['name'])
            changed = query_rows(module, module['id'] + '=' + str(identifier))[0]
            if changed[module['field']] != name + '-edited':
                raise RuntimeError('Updated content differs from DB.')
            if module['name'] == 'sponsor':
                # Workbook Sponsor_Update has no audit input; the MVC action records the actor in UserLogs.
                logged = local_db.mysql_query("SELECT COUNT(*) FROM cms_admin_local.AdminUserLogs l JOIN cms_admin_local.AdminUsers u ON u.UserID=l.UserID WHERE u.Username='" + admin + "' AND l.Description LIKE '%" + name + "-edited%';")
                if int(logged) < 1:
                    raise RuntimeError('Sponsor update did not record its actor in the CMS log.')
            elif changed['UpdatedBy'] != admin:
                raise RuntimeError('Updated content audit differs from DB.')
            public_check(name + '-edited', 'updated')
            extra_checks = []
            if module['name'] == 'service':
                reorder = {'Items': [{'ServiceId': identifier, 'Position': free}]}
                status, _, content = session.request(5610, 'SiteService/BatchReorder', reorder, json_body=True)
                if status != 200 or json.loads(content).get('ResponseCode', 0) <= 0:
                    raise RuntimeError('Owned service reorder failed.')
                before_batch = query_rows(module, 'ServiceId=' + str(identifier))
                if before_batch[0]['Position'] != free:
                    raise RuntimeError('Service reorder did not persist its position.')
                missing = int(local_db.mysql_query('SELECT COALESCE(MAX(ServiceId),0)+1 FROM ticket_local.SiteServices;'))
                bad_batch = {'Items': [{'ServiceId': identifier, 'Position': (free % 10) + 1}, {'ServiceId': missing, 'Position': free}]}
                status, _, content = session.request(5610, 'SiteService/BatchReorder', bad_batch, json_body=True)
                if status != 200 or json.loads(content).get('ResponseCode', 0) > 0:
                    raise RuntimeError('A batch containing a missing service was not rejected.')
                if query_rows(module, 'ServiceId=' + str(identifier)) != before_batch:
                    raise RuntimeError('Failed service batch did not roll back its earlier write.')
                extra_checks = ['owned_reorder_persisted', 'mixed_missing_id_batch_rejected', 'mixed_batch_rollback_verified']
            status, _, content = session.request(5610, module['delete'], {request_id: identifier}, json_body=module['json'])
            if status != 200 or json.loads(content).get('ResponseCode', 0) <= 0:
                raise RuntimeError('Content delete failed: ' + module['name'])
            if not query_rows(module, module['id'] + '=' + str(identifier))[0]['IsDeleted']:
                raise RuntimeError('Content delete did not soft-delete the owned row.')
            public_check(name + '-edited', 'deleted', present=False)
            report['modules'].append({'module': module['name'], 'result': 'PASS', 'checks': ['invalid_create_no_write', 'create_db_audit', 'public_create', 'staff_update_denied_no_write', 'update_db_audit', 'public_update', 'soft_delete', 'public_deleted_excluded'] + extra_checks})
            save()
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'BLOCKED' if isinstance(error, MissingScenario) else 'FAIL'
        report['error_type'] = type(error).__name__
        report['stage'] = module['name'] if 'module' in locals() else 'login'
        # Only our own invariant messages are recorded; never HTTP payloads, credentials or cookies.
        if isinstance(error, (MissingScenario, RuntimeError)):
            report['reason'] = str(error)
    finally:
        local_db.verify_instance()
        cleanup = []
        for module, name in owned:
            predicate = module['field'] + " IN ('" + name + "','" + name + "-edited')"
            rows = query_rows(module, predicate)
            for row in rows:
                if row['CreatedBy'] != admin:
                    cleanup.append({'module': module['name'], 'status': 'PRESERVED_OWNERSHIP_MISMATCH'})
                    continue
                identifier = row[module['id']]
                # Remove only the exact run-created row, after checking ID + exact name + actor.
                local_db.mysql_query('DELETE FROM ticket_local.' + module['table'] + ' WHERE ' + module['id'] + '=' + str(identifier) + ' AND ' + predicate + " AND CreatedBy='" + admin + "';")
                cleanup.append({'module': module['name'], 'id': identifier, 'status': 'REMOVED_OWNED_FIXTURE'})
            if query_rows(module, predicate):
                report['result'] = 'FAIL'
                report['cleanup_verified'] = False
        report.setdefault('cleanup_verified', True)
        report['cleanup'] = cleanup
        report['requests'] = session.requests + staff.requests
        report['user_rows_mutated'] = False
        save()
    print(json.dumps(report))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--modules', nargs='+', choices=[module['name'] for module in MODULES])
    args = parser.parse_args()
    raise SystemExit(main(args.modules))
