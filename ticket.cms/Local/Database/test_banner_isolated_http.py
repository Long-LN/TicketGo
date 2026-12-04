"""DEC-A21: real browser/CMS/API/DAO/SP writes in an owned schema; never user banners."""

import argparse
import concurrent.futures
import datetime
import hashlib
import html
import json
import os
from pathlib import Path
import re
import secrets
import socket
import subprocess
import time
import urllib.error
import urllib.parse
import urllib.request
import uuid
import xml.etree.ElementTree as ET

from content_acceptance import CmsSession
import local_db
import local_admin_auth
from test_content_media import LocalS3, redis


class AcceptanceSession(CmsSession):
    def request(self, port, path, data=None, *, json_body=False, csrf=True):
        # Retain inherited login helpers, but transport only to the secondary CMS.
        if port != 5610 or path.startswith('/') or '://' in path:
            raise ValueError('Only the secondary CMS is allowed.')
        headers, body = {}, None
        if data is not None:
            body = (json.dumps(data) if json_body else urllib.parse.urlencode(data)).encode()
            headers['Content-Type'] = 'application/json' if json_body else 'application/x-www-form-urlencoded'
            if csrf and self.csrf:
                headers['X-CSRF-TOKEN'] = self.csrf
        try:
            response = self.opener.open(urllib.request.Request('http://localhost:5520/' + path, data=body, headers=headers), timeout=15)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            self.requests += 1
            return response.status, urllib.parse.urlsplit(response.url).path, response.read()


def main(concurrency_probe=False):
    local_db.verify_instance()
    query, credentials = local_db.mysql_query, local_db.load_credentials()
    run = uuid.uuid4().hex
    schema = 'cms_banner_test_' + run
    if not re.fullmatch(r'cms_banner_test_[a-f0-9]{32}', schema):
        raise RuntimeError('Invalid schema identity.')
    root = local_db.ROOT.parents[1]
    runtime = root / 'Local/.runtime'
    state_path = runtime / ('banner-e2e-' + run + '-processes.json')
    config_path = runtime / ('banner-e2e-' + run + '-private.json')
    image_key = 'Ticket/Banner/' + run + '.png'
    image = 'http://localhost:9100/ticket-local/' + image_key
    receipt_key = 'Ticket:ContentMedia:v1:' + hashlib.sha256(image.encode()).hexdigest().upper()
    state = {'Status': 'STARTING', 'RunId': run, 'Schema': schema, 'ImageUrl': image, 'Resources': []}
    checks, processes, log_handles = [], [], []
    created, granted, media_created, staff_id, api_calls = False, False, False, 0, 0
    storage = LocalS3()
    report = {'result': 'IN_PROGRESS', 'run': run, 'schema': schema, 'checks': checks}
    admin, secondary, readonly, anonymous = CmsSession(), AcceptanceSession(), AcceptanceSession(), AcceptanceSession()
    max_user = int(query('SELECT COALESCE(MAX(UserID),0) FROM cms_admin_local.AdminUsers;'))
    grant_schema = schema if query("SELECT @@partial_revokes;") == '1' else schema.replace('_', r'\_')

    def digest(namespace, table, predicate='1=1'):
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='" + namespace + "' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
        rows = query('SELECT JSON_ARRAY(' + ','.join('`' + col + '`' for col in columns) + ') FROM `' + namespace + '`.`' + table + '` WHERE ' + predicate + ' ORDER BY ' + ','.join('`' + col + '`' for col in columns[:3]) + ';')
        return hashlib.sha256(rows.encode()).hexdigest()

    targets = [('ticket_local', 'Banners', '1=1'), ('ticket_local', 'BannerCategories', '1=1'),
               ('ticket_local', 'SchemaVersions', '1=1'), ('cms_admin_local', 'SchemaVersions', '1=1'),
               ('cms_admin_local', 'AdminUserFunctionRights', 'UserID<=' + str(max_user)),
               ('mysql', 'db', "User='ticket_app' AND Host='127.0.0.1'")]
    baseline = {target: digest(*target) for target in targets}

    def inventory():
        objects, marker = {}, ''
        while True:
            status, content = storage.request('GET', query='list-type=2' + ('&continuation-token=' + urllib.parse.quote(marker, safe='') if marker else ''))
            if status != 200:
                raise RuntimeError('Local media inventory failed.')
            document = ET.fromstring(content)
            for item in document.findall('{*}Contents'):
                objects[item.findtext('{*}Key')] = [item.findtext('{*}ETag'), item.findtext('{*}Size')]
            if document.findtext('{*}IsTruncated') != 'true':
                return objects
            next_marker = document.findtext('{*}NextContinuationToken')
            if not next_marker or marker == next_marker:
                raise RuntimeError('Media inventory did not advance.')
            marker = next_marker

    before_objects = inventory()

    def require(condition, label):
        if not condition:
            raise RuntimeError(label)
        checks.append(label)

    def response(session, action, data=None, csrf=True):
        status, route, content = session.request(5610, action, data, csrf=csrf)
        require(status == 200 and route == '/' + action.split('?')[0], 'Acceptance action ' + action.split('?')[0] + ' retains route with HTTP200; actual HTTP' + str(status))
        return json.loads(content)

    def rows():
        return [json.loads(line) for line in query('SELECT JSON_OBJECT(\'id\',BannerID,\'name\',BannerName,\'type\',BannerType,\'position\',Position,\'deleted\',IsDeleted,\'actor\',UpdatedBy,\'video\',VideoUrl) FROM `' + schema + '`.Banners ORDER BY BannerID;').splitlines()]

    try:
        for port in (5520, 5521):
            with socket.socket() as probe:
                probe.bind(('127.0.0.1', port))
        require(True, 'Both secondary ports are free before creating fixtures')
        query('CREATE DATABASE `' + schema + '` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;')
        created = True
        query('CREATE TABLE `' + schema + "`.LocalTestOwnership(RunID CHAR(32) PRIMARY KEY); INSERT INTO `" + schema + "`.LocalTestOwnership VALUES('" + run + "');")
        for table in ('Banners', 'BannerCategories', 'LocalContentMutex'):
            query('CREATE TABLE `' + schema + '`.`' + table + '` LIKE ticket_local.`' + table + '`;')
        view = query("SELECT VIEW_DEFINITION FROM information_schema.VIEWS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='LocalBannerRows';")
        view = view.replace('`ticket_local`.', '`' + schema + '`.')
        require('ticket_local' not in view, 'Banner view has no working business-schema dependency')
        query('CREATE VIEW `' + schema + '`.LocalBannerRows AS ' + view + ';')
        for name in ('CMS_SP_Banner_GetList', 'CMS_SP_BannerCategory_GetList', 'CMS_SP_Banner_BatchSave', 'CMS_SP_BannerCategory_ToggleStatus'):
            parameters = query("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;").splitlines()
            body = query("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")
            require(parameters and body.startswith('main: BEGIN') and 'ticket_local' not in body, 'Clone verified banner routine only: ' + name)
            query('USE `' + schema + '`;\nDELIMITER $$\nCREATE PROCEDURE ' + name + '(' + ','.join(parameters) + ')\n' + body + '$$\nDELIMITER ;')
        status, image_bytes = storage.request('GET', 'Ticket/Banner/local-placeholder.png')
        require(status == 200 and image_bytes.startswith(b'\x89PNG'), 'Read existing fixture image without modifying its bytes or receipt')
        require(image_key not in before_objects and redis('GET', receipt_key) is None, 'Owned UUID image and receipt do not exist before this run')
        status, _ = storage.request('PUT', image_key, image_bytes, {'Content-Type': 'image/png', 'If-None-Match': '*'})
        require(status == 200, 'Create only the new UUID image for real banner saves')
        media_created = True
        video = 'https://localhost:9100/fixtures/' + run + '/video.mp4'
        query('INSERT INTO `' + schema + "`.LocalContentMutex VALUES(1); INSERT INTO `" + schema + "`.BannerCategories(CategoryID,CategoryCode,CategoryName) VALUES(1,'HOME','" + run + "'),(2,'ABOUT','" + run + "-foreign');")
        for identifier, category, kind, position in [(1, 1, 'IMAGE', 1), (2, 1, 'VIDEO', 2), (3, 1, 'IMAGE', 3), (10, 2, 'IMAGE', 1)]:
            query('INSERT INTO `' + schema + "`.Banners(BannerID,CategoryID,BannerName,BannerType,Position,ImageUrl,VideoUrl,CreatedBy) VALUES(" + str(identifier) + ',' + str(category) + ",'" + run + '-' + str(identifier) + "','" + kind + "'," + str(position) + ",'" + image + "'," + ("'" + video + "'" if kind == 'VIDEO' else 'NULL') + ",'" + run + "');")
        foreign_before = digest(schema, 'Banners', 'BannerID=10')
        query('GRANT EXECUTE ON `' + grant_schema + "`.* TO 'ticket_app'@'127.0.0.1';")
        granted = True
        # The app receives EXECUTE only; routine definer accesses fixture tables.
        require(query('SELECT COUNT(*) FROM mysql.db WHERE User=\'ticket_app\' AND Host=\'127.0.0.1\' AND Db=' + "CONVERT(X'" + grant_schema.encode().hex() + "' USING utf8mb4) AND Execute_priv='Y' AND Select_priv='N' AND Insert_priv='N' AND Update_priv='N' AND Delete_priv='N';") == '1', 'Restricted app receives only EXECUTE on the exact new namespace')
        settings = json.loads((local_db.RUNTIME / 'database.settings.json').read_text(encoding='utf-8'))
        settings['Ticket' if 'Ticket' in settings else 'Ticket']['Local']['Acceptance'] = {'RunId': run, 'Schema': schema}
        settings.setdefault('APIClient', {})['TicketAPIsAdmin'] = 'http://localhost:5521/'
        settings.setdefault('AppSettings', {})['DOMAIN'] = 'http://localhost:5520/'
        config_path.write_text(json.dumps(settings), encoding='utf-8')
        environment = os.environ.copy()
        environment.update({'ASPNETCORE_ENVIRONMENT': 'Development', 'DOTNET_ENVIRONMENT': 'Development',
                            'Ticket__Local__Enabled': 'true', 'Ticket__Local__DatabaseConfigPath': str(config_path)})
        opener = urllib.request.build_opener(urllib.request.ProxyHandler({}))
        for project, port in [('APIs.Admin', 5521), ('CMS', 5520)]:
            executable = root / project / 'bin/Debug/net10.0' / (project + '.exe')
            log = (runtime / ('banner-e2e-' + run + '-' + project + '.log')).open('wb')
            log_handles.append(log)
            environment['ASPNETCORE_URLS'] = 'http://localhost:' + str(port)
            process = subprocess.Popen([str(executable)], cwd=root / project, env=environment, stdout=log, stderr=subprocess.STDOUT, creationflags=subprocess.CREATE_NO_WINDOW)
            processes.append(process)
            command = '$p=Get-CimInstance Win32_Process -Filter "ProcessId=' + str(process.pid) + '";[ordered]@{ProcessId=$p.ProcessId;ExecutablePath=$p.ExecutablePath;StartTimeUtc=$p.CreationDate.ToUniversalTime().ToString("o")}|ConvertTo-Json -Compress'
            identity = subprocess.run(['powershell', '-NoProfile', '-Command', command], capture_output=True, text=True, timeout=15, creationflags=subprocess.CREATE_NO_WINDOW)
            state['Resources'].append(json.loads(identity.stdout))
            state_path.write_text(json.dumps(state, indent=2), encoding='utf-8')
            ready = False
            for attempt in range(100):
                if process.poll() is not None:
                    break
                try:
                    with opener.open('http://localhost:' + str(port) + '/health', timeout=2) as health:
                        ready = health.status == 200
                except (OSError, urllib.error.URLError):
                    pass
                if ready:
                    break
                time.sleep(0.3)
            require(ready, 'Secondary ' + project + ' reaches health200 without changing the main runtime')
        state['Status'] = 'RUNNING'
        state_path.write_text(json.dumps(state, indent=2), encoding='utf-8')
        secondary.login(credentials['admin_username'], credentials['admin_password'])
        secondary.open_page('SystemManage/BannerManage')
        snapshot = response(secondary, 'SystemManage/BannerManage_Snapshot?categoryCode=HOME')['Data']
        require([row['BannerID'] for row in snapshot['Banners']] == [1, 3], 'Secondary CMS reads only fixture image identities')
        payload = {'CategoryCode': 'HOME', 'CategoryStatus': 'ACTIVE', 'ExpectedRevision': snapshot['Revision']}
        require(secondary.request(5610, 'SystemManage/Banner_BatchSave', payload, csrf=False)[0] == 400, 'Secondary banner mutation still requires CSRF')
        require(anonymous.request(5610, 'SystemManage/BannerManage_Snapshot?categoryCode=HOME')[1] == '/Account/FormLogin', 'Anonymous cannot read the secondary banner snapshot')
        browser_result = subprocess.run(['node', str(root / 'Local/Browser/check-banner-isolated.cjs'), run], cwd=root, capture_output=True, text=True, timeout=240, creationflags=subprocess.CREATE_NO_WINDOW)
        browser = json.loads((runtime / ('banner-browser-' + run + '.json')).read_text())
        report['browser_checks'], report['real_browser_writes'] = len(browser['checks']), browser['real_writes']
        require(browser_result.returncode == 0 and browser['result'] == 'PASS' and browser['profile_cleaned'], 'Chrome real-write acceptance: ' + browser.get('failed_check', 'PASS'))
        stored = {row['id']: row for row in rows()}
        for identifier in (1, 3, browser['new_banner_id']):
            require(stored[identifier]['deleted'] == 1 and stored[identifier]['actor'] == credentials['admin_username'], 'Removed fixture image is soft-deleted with canonical actor')
        require(stored[2]['deleted'] == 0 and stored[2]['type'] == 'VIDEO' and stored[2]['video'] == video and stored[2]['position'] == 1, 'Image-only empty save retains the same video and URL')
        require(digest(schema, 'Banners', 'BannerID=10') == foreign_before, 'Other fixture category stays byte-for-byte unchanged')
        # Exercise read-only rights through the real secondary CMS with an owned staff account.
        admin.login(credentials['admin_username'], credentials['admin_password'])
        admin.open_page('Home/ManagerUser')
        username, password = 'banner-' + run, 'Aa1!' + secrets.token_hex(18)
        require(response(admin, 'Home/SaveDataUser', {'Username': username, 'FullName': username, 'Email': username + '@example.invalid', 'Password': password, 'ConfirmPassword': password, 'Status': 'true', 'IsAdministrator': 'false'})['ResponseCode'] == 1, 'Create only owned staff fixture')
        staff_id = int(query("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + username + "' AND CreatedUser='" + credentials['admin_username'] + "';"))
        require(staff_id > max_user, 'Verify staff fixture ownership')
        function_id = int(query("SELECT FunctionID FROM cms_admin_local.AdminFunctions WHERE ActionName='BannerManage';"))
        require(response(admin, 'Home/SaveGrantUser', {'UserId': staff_id, 'ListAddGrant[0].FunctionId': function_id, 'ListAddGrant[0].IsGrant': 'true', 'ListAddGrant[0].IsInsert': 'false', 'ListAddGrant[0].IsUpdate': 'false', 'ListAddGrant[0].IsDelete': 'false'})['ResponseCode'] == 1, 'Grant read only on the new staff fixture')
        readonly.login(username, password)
        readonly.open_page('SystemManage/BannerManage')
        snapshot = response(readonly, 'SystemManage/BannerManage_Snapshot?categoryCode=HOME')['Data']
        require(snapshot['TotalRecords'] == 0, 'Read-only staff can read the real empty image snapshot')
        payload = {'CategoryCode': 'HOME', 'CategoryStatus': 'ACTIVE', 'ExpectedRevision': snapshot['Revision'], 'Banners[0].BannerID': 0, 'Banners[0].BannerName': run + '-denied', 'Banners[0].ImageUrl': image}
        before_denied = digest(schema, 'Banners')
        require(response(readonly, 'SystemManage/Banner_BatchSave', payload)['ResponseCode'] < 0 and digest(schema, 'Banners') == before_denied, 'Read-only staff cannot insert through the real batch endpoint')
        require(response(admin, 'Home/SaveGrantUser', {'UserId': staff_id, 'ListAddGrant[0].FunctionId': function_id, 'ListAddGrant[0].IsGrant': 'true', 'ListAddGrant[0].IsInsert': 'false', 'ListAddGrant[0].IsUpdate': 'true', 'ListAddGrant[0].IsDelete': 'false'})['ResponseCode'] == 1, 'Grant only Update to the same owned staff for direct API boundary checks')
        api_path = '/v1.0/BatchSaveBanners'
        headers = local_admin_auth.headers(staff_id, username, api_path)
        headers['Content-Type'] = 'application/json'
        api_payload = {'CategoryCode': 'HOME', 'CategoryStatus': 'ACTIVE', 'UpdatedBy': 'forged', 'Banners': [
            {'BannerID': 2, 'BannerName': run + '-2', 'BannerType': 'VIDEO', 'ImageUrl': image, 'VideoUrl': video},
            {'BannerID': 0, 'BannerName': run + '-api-denied', 'BannerType': 'IMAGE', 'ImageUrl': image}]}
        before_api = digest(schema, 'Banners')
        try:
            api_response = opener.open(urllib.request.Request('http://localhost:5521' + api_path, data=json.dumps(api_payload).encode(), headers=headers), timeout=15)
        except urllib.error.HTTPError as error:
            api_response = error
        with api_response:
            api_calls += 1
            report['direct_api_update_only_insert_status'] = api_response.status
            api_raw = api_response.read()
            api_body = json.loads(api_raw) if api_raw else {}
            report['direct_api_update_only_insert_code'] = api_body.get('ResponseCode')
            report['direct_api_fixture_unchanged'] = digest(schema, 'Banners') == before_api
            report['direct_api_inserted_new_row'] = query('SELECT COUNT(*) FROM `' + schema + "`.Banners WHERE BannerName='" + run + "-api-denied' AND NOT IsDeleted;") == '1'
            require(api_response.status == 403 and report['direct_api_fixture_unchanged'], 'Direct API Update-only permission cannot insert a banner or change fixture rows')
        def grant(insert=False, update=False, delete=False, enabled=True):
            fields = {'UserId': staff_id, 'ListAddGrant[0].FunctionId': function_id,
                      'ListAddGrant[0].IsGrant': str(enabled).lower(), 'ListAddGrant[0].IsInsert': str(insert).lower(),
                      'ListAddGrant[0].IsUpdate': str(update).lower(), 'ListAddGrant[0].IsDelete': str(delete).lower()}
            require(response(admin, 'Home/SaveGrantUser', fields)['ResponseCode'] == 1, 'Change grants only for the same owned staff fixture')

        def current_items():
            fields = ['BannerID', 'BannerName', 'Title', 'BannerType', 'ImageUrl', 'VideoUrl', 'RedirectUrl', 'ButtonUrl', 'Slogan', 'Description', 'ButtonText', 'BannerShape', 'PatternImageUrl']
            pairs = ','.join("'" + field + "',`" + field + '`' for field in fields)
            return [json.loads(line) for line in query('SELECT JSON_OBJECT(' + pairs + ') FROM `' + schema + '`.Banners WHERE CategoryID=1 AND NOT IsDeleted ORDER BY Position,BannerID;').splitlines()]

        def api_write(items, expected, label, category_status='ACTIVE'):
            nonlocal api_calls
            path = '/v1.0/BatchSaveBanners'
            signed = local_admin_auth.headers(staff_id, username, path)
            signed['Content-Type'] = 'application/json'
            data = {'CategoryCode': 'HOME', 'CategoryStatus': category_status, 'UpdatedBy': 'forged', 'Banners': items}
            before = digest(schema, 'Banners'), digest(schema, 'BannerCategories')
            try:
                returned = opener.open(urllib.request.Request('http://localhost:5521' + path, data=json.dumps(data).encode(), headers=signed), timeout=15)
            except urllib.error.HTTPError as error:
                returned = error
            with returned:
                api_calls += 1
                raw = returned.read()
                body = json.loads(raw) if raw else {}
                unchanged = before == (digest(schema, 'Banners'), digest(schema, 'BannerCategories'))
                require(returned.status == expected and (body.get('ResponseCode') == 1 if expected == 200 else unchanged), label)

        identifier = int(query('INSERT INTO `' + schema + "`.Banners(CategoryID,BannerName,BannerType,Position,ImageUrl,CreatedBy) VALUES(1,'" + run + "-permissions','IMAGE',2,'" + image + "','" + run + "'); SELECT LAST_INSERT_ID();"))
        changed = current_items()
        next(item for item in changed if item['BannerID'] == identifier)['Title'] = run + '-updated'
        api_write(changed, 200, 'Update-only can edit existing content without Insert or Delete')
        require(query('SELECT UpdatedBy FROM `' + schema + '`.Banners WHERE BannerID=' + str(identifier) + ';') == username, 'Direct API overwrites forged actor with the authenticated staff identity')
        api_write([item for item in current_items() if item['BannerID'] != identifier], 403, 'Update-only cannot omit a retained image without Delete')
        grant(insert=True)
        inserted_name = run + '-insert-only'
        added = {'BannerID': 0, 'BannerName': inserted_name, 'BannerType': 'IMAGE', 'ImageUrl': image}
        api_write(current_items() + [added], 200, 'Insert-only can append a new image while preserving existing content and order')
        inserted_id = int(query('SELECT BannerID FROM `' + schema + "`.Banners WHERE BannerName='" + inserted_name + "' AND CreatedBy='" + username + "' AND NOT IsDeleted;"))
        changed = current_items()
        changed[0]['Title'] = 'forbidden video edit'
        api_write(changed, 403, 'Insert-only cannot modify retained video content')
        grant(delete=True)
        api_write([item for item in current_items() if item['BannerID'] != identifier], 200, 'Delete-only can remove an image with canonical retained video placement')
        require(query('SELECT IsDeleted FROM `' + schema + '`.Banners WHERE BannerID=' + str(identifier) + ';') == '1', 'Delete-only soft-deletes the exact owned row')
        api_write(current_items() + [dict(added, BannerName=run + '-delete-denied')], 403, 'Delete-only cannot insert')
        replaced = [item for item in current_items() if item['BannerID'] != inserted_id] + [dict(added, BannerName=run + '-mixed')]
        grant(insert=True)
        api_write(replaced, 403, 'Mixed insert and delete requires Delete as well as Insert')
        grant(delete=True)
        api_write(replaced, 403, 'Mixed insert and delete requires Insert as well as Delete')
        grant(insert=True, delete=True)
        api_write(replaced, 200, 'Insert plus Delete can replace an image without an unrelated Update grant')
        grant(update=True)
        api_write(list(reversed(current_items())), 200, 'Update-only can reorder retained image and video')
        api_write(current_items(), 200, 'Update-only can change category status', 'HIDDEN')
        api_write(current_items(), 200, 'Update-only can restore category status')
        foreign = current_items()
        foreign[0]['BannerID'] = 10
        api_write(foreign, 403, 'Direct API rejects a foreign-category ID before any write')
        duplicate = current_items()
        duplicate.append(dict(duplicate[0]))
        api_write(duplicate, 403, 'Direct API rejects duplicate IDs before any write')
        grant(enabled=False)
        api_write(current_items(), 403, 'Revoked staff cannot reuse a signed actor assertion to write')
        if concurrency_probe:
            grant(insert=True)
            shared = current_items()
            names = [run + '-race-a', run + '-race-b']

            def concurrent_insert(name):
                signed = local_admin_auth.headers(staff_id, username, api_path)
                signed['Content-Type'] = 'application/json'
                data = {'CategoryCode': 'HOME', 'CategoryStatus': 'ACTIVE', 'UpdatedBy': 'forged',
                        'Banners': shared + [dict(added, BannerName=name)]}
                transport = urllib.request.build_opener(urllib.request.ProxyHandler({}))
                try:
                    returned = transport.open(urllib.request.Request('http://localhost:5521' + api_path,
                        data=json.dumps(data).encode(), headers=signed), timeout=30)
                except urllib.error.HTTPError as error:
                    returned = error
                with returned:
                    raw = returned.read()
                    return {'status': returned.status, 'code': json.loads(raw).get('ResponseCode') if raw else None}

            # Hold only this run's mutex, so both permission reads can finish before either SP writes.
            with concurrent.futures.ThreadPoolExecutor(max_workers=3) as pool:
                holder = pool.submit(query, 'START TRANSACTION; SELECT ID FROM `' + schema
                    + '`.LocalContentMutex WHERE ID=1 FOR UPDATE; SELECT SLEEP(12); ROLLBACK;')
                deadline = time.monotonic() + 5
                while time.monotonic() < deadline:
                    if int(query("SELECT COUNT(*) FROM performance_schema.data_locks WHERE OBJECT_SCHEMA='" + schema
                            + "' AND OBJECT_NAME='LocalContentMutex' AND LOCK_TYPE='RECORD' AND LOCK_STATUS='GRANTED' AND LOCK_MODE LIKE 'X%';")) > 0:
                        break
                    time.sleep(.1)
                else:
                    raise RuntimeError('Concurrency probe could not establish the owned mutex barrier')
                pending = [pool.submit(concurrent_insert, name) for name in names]
                deadline = time.monotonic() + 8
                waiters = 0
                while time.monotonic() < deadline:
                    waiters = int(query('SELECT COUNT(DISTINCT w.REQUESTING_THREAD_ID) FROM performance_schema.data_lock_waits w '
                        + 'JOIN performance_schema.data_locks l ON w.BLOCKING_ENGINE_LOCK_ID=l.ENGINE_LOCK_ID '
                        + "WHERE l.OBJECT_SCHEMA='" + schema + "' AND l.OBJECT_NAME='LocalContentMutex';"))
                    named_waiters = int(query("SELECT COUNT(*) FROM performance_schema.metadata_locks WHERE OBJECT_TYPE='USER LEVEL LOCK' "
                        + "AND OBJECT_NAME='cms:banner:" + schema + "' AND LOCK_STATUS='PENDING';"))
                    if waiters == 2 or (waiters == 1 and named_waiters == 1):
                        break
                    time.sleep(.1)
                results = [future.result(timeout=35) for future in pending]
                holder.result(timeout=20)
            api_calls += 2
            require(waiters == 2 or (waiters == 1 and named_waiters == 1),
                'Both concurrent requests reached the owned write/authorization barriers')
            race_rows = [json.loads(line) for line in query('SELECT JSON_OBJECT(\'name\',BannerName,\'deleted\',IsDeleted) FROM `'
                + schema + "`.Banners WHERE BannerName IN ('" + "','".join(names) + "') ORDER BY BannerID;").splitlines()]
            report['concurrency_probe'] = {'responses': results, 'rows': race_rows,
                'both_snapshots_passed_before_write': waiters == 2, 'named_lock_waiters': named_waiters}
            require(waiters == 1 and named_waiters == 1 and len(race_rows) == 1 and not race_rows[0]['deleted']
                and sorted(item['status'] for item in results) == [200, 403]
                and next(item for item in results if item['status'] == 200)['code'] == 1,
                'Concurrent Insert-only requests recheck the snapshot after serialization and cannot delete the sibling insert')
            require(query("SELECT IS_FREE_LOCK('cms:banner:" + schema + "');") == '1',
                'Named lock is released after both the successful write and the denied request')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        try:
            for process in reversed(processes):
                if process.poll() is None:
                    process.terminate()  # Popen retains the original owned Windows process handle.
                    process.wait(timeout=20)
            for log in log_handles:
                log.close()
            state['Status'] = 'STOPPED'
            state_path.write_text(json.dumps(state, indent=2), encoding='utf-8')
            local_db.verify_instance()
            usernames = query("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='banner-" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';").splitlines()
            for identifier in usernames:
                require(identifier.isdigit() and int(identifier) > max_user, 'Cleanup verifies staff ownership')
                query('DELETE FROM cms_admin_local.AdminUserFunctionRights WHERE UserID=' + identifier + '; DELETE FROM cms_admin_local.AdminUsers WHERE UserID=' + identifier + " AND Username='banner-" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';")
            if created:
                require(query('SELECT RunID FROM `' + schema + '`.LocalTestOwnership;') == run, 'Cleanup verifies exact schema marker')
                if granted:
                    query('REVOKE EXECUTE ON `' + grant_schema + "`.* FROM 'ticket_app'@'127.0.0.1';")
                query('DROP DATABASE `' + schema + '`;')
            if media_created:
                columns = [line.split('\t') for line in query("SELECT TABLE_NAME,COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND DATA_TYPE IN ('char','varchar','text','mediumtext','longtext','json');").splitlines()]
                references = int(query('SELECT ' + '+'.join('(SELECT COUNT(*) FROM ticket_local.`' + table + '` WHERE CAST(`' + column + "` AS CHAR) LIKE '%" + image + "%')" for table, column in columns) + ';'))
                require(references == 0 and image_key not in before_objects, 'Owned image has no remaining user business references before cleanup')
                require(storage.request('DELETE', image_key)[0] in (200, 204) and storage.request('GET', image_key)[0] == 404, 'Cleanup verifies removal of exact UUID image')
                current = redis('GET', receipt_key)
                if current:
                    value = json.loads(current)
                    require(value.get('Owner') == '' and value.get('State') == 'Protected', 'Owned receipt matches the state created only by fixture saves')
                    require(redis('EVAL', "if redis.call('GET',KEYS[1])==ARGV[1] then return redis.call('DEL',KEYS[1]) else return 0 end", 1, receipt_key, current) == 1, 'Cleanup removes only the unchanged receipt of the new UUID image')
                require(redis('GET', receipt_key) is None, 'No owned media receipt remains')
            if config_path.exists():
                require(config_path.parent.resolve() == runtime.resolve() and config_path.name == 'banner-e2e-' + run + '-private.json', 'Cleanup verifies private config path')
                config_path.unlink()
            report['fixtures_cleaned'] = query("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='" + schema + "';") == '0' and query("SELECT COUNT(*) FROM cms_admin_local.AdminUsers WHERE Username='banner-" + run + "';") == '0' and not config_path.exists() and all(process.poll() is not None for process in processes) and inventory() == before_objects
            report['user_banners_rights_versions_db_grants_preserved'] = all(digest(*target) == value for target, value in baseline.items())
            if not report['fixtures_cleaned'] or not report['user_banners_rights_versions_db_grants_preserved']:
                report['result'] = 'FAIL'
        except Exception as error:
            report['result'], report['cleanup_error'] = 'FAIL', type(error).__name__
        report.update({'requests': admin.requests + secondary.requests + readonly.requests + anonymous.requests + api_calls,
                       'completed_at': datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()})
        encoded = json.dumps(report, indent=2) + '\n'
        prefix = 'banner-concurrency-http' if concurrency_probe else 'banner-isolated-http'
        for filename in (prefix + '.json', prefix + '-' + run + '.json'):
            (local_db.RUNTIME / filename).write_text(encoded, encoding='utf-8')
        print(json.dumps({key: value for key, value in report.items() if key != 'checks'} | {'checks': len(checks)}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--concurrency-probe', action='store_true', help='Check concurrent permission snapshots using only the owned schema mutex.')
    raise SystemExit(main(parser.parse_args().concurrency_probe))
