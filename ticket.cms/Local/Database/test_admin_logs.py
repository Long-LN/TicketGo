"""ADM-02: local CMS log filters, Excel, permissions and runtime credential redaction.

Only UUID-owned rows are removed. Destructive routes use an old time range proven
empty before inserting fixtures; existing logs/accounts/grants are snapshotted in
memory and verified unchanged. Secrets and HTTP bodies never enter the report.
"""

import datetime
import hashlib
import io
import json
from pathlib import Path
import re
import secrets
import urllib.parse
import uuid
import xml.etree.ElementTree as ET
import zipfile
from html.parser import HTMLParser

from content_acceptance import CmsSession
import local_db


class TableRows(HTMLParser):
    def __init__(self, content):
        super().__init__()
        self.rows = []
        self.row = None
        self.cell = None
        self.feed(content.decode('utf-8'))

    def handle_starttag(self, tag, attrs):
        if tag == 'tr':
            self.row = []
        if tag == 'td':
            self.cell = ''

    def handle_data(self, data):
        if self.cell is not None:
            self.cell += data

    def handle_endtag(self, tag):
        if tag == 'td' and self.row is not None:
            self.row.append(self.cell or '')
            self.cell = None
        if tag == 'tr' and self.row:
            self.rows.append(self.row)
            self.row = None


def excel_rows(content):
    ns = {'s': 'http://schemas.openxmlformats.org/spreadsheetml/2006/main'}
    with zipfile.ZipFile(io.BytesIO(content)) as archive:
        strings = []
        if 'xl/sharedStrings.xml' in archive.namelist():
            root = ET.fromstring(archive.read('xl/sharedStrings.xml'))
            strings = [''.join(item.itertext()) for item in root]
        root = ET.fromstring(archive.read('xl/worksheets/sheet1.xml'))
        if root.findall('.//s:f', ns):
            raise RuntimeError('Log export contains a formula.')
        rows = []
        for row in root.findall('.//s:sheetData/s:row', ns):
            values = []
            for cell in row.findall('s:c', ns):
                value = cell.find('s:v', ns)
                text = value.text if value is not None else ''
                if cell.get('t') == 's':
                    text = strings[int(text)]
                elif cell.get('t') == 'inlineStr':
                    text = ''.join(cell.find('s:is', ns).itertext())
                values.append(text)
            rows.append(values)
        return rows


def main():
    local_db.verify_instance()
    credentials = local_db.load_credentials()
    run = 'logs-' + uuid.uuid4().hex
    passwords = ['Aa1!' + secrets.token_hex(4), 'Bb2!' + secrets.token_hex(4)]
    checks = []
    report = {'result': 'IN_PROGRESS', 'fixture_run': run, 'checks': checks}
    admin, staff, anonymous = CmsSession(), CmsSession(), CmsSession()
    staff_id = 0
    fixture_ids = {'AdminUserLogs': [], 'AdminErrorLogs': []}
    log_roots = [local_db.ROOT.parent.parent / name / 'bin/Debug/net10.0/_LOG' for name in ('CMS', 'APIs.Admin')]
    offsets = {path: path.stat().st_size for root in log_roots for path in root.glob('*.log')}
    query = local_db.mysql_query

    def require(condition, label):
        if not condition:
            raise RuntimeError(label)
        checks.append(label)

    def snapshot(table, predicate='1=1'):
        # JSON_ARRAY holds every column without persisting account hashes or log text.
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='cms_admin_local' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
        rows = query('SELECT JSON_ARRAY(' + ','.join('`' + field + '`' for field in columns) + ') FROM cms_admin_local.' + table + ' WHERE ' + predicate + ' ORDER BY ' + ','.join('`' + field + '`' for field in columns[:2]) + ';')
        return hashlib.sha256(rows.encode()).hexdigest()

    maxima = {table: int(query('SELECT COALESCE(MAX(' + key + '),0) FROM cms_admin_local.' + table + ';'))
              for table, key in (('AdminUserLogs', 'LogID'), ('AdminErrorLogs', 'ErrorLogID'), ('AdminUsers', 'UserID'))}
    baseline = {table: snapshot(table, key + '<=' + str(maxima[table]))
                for table, key in (('AdminUserLogs', 'LogID'), ('AdminErrorLogs', 'ErrorLogID'), ('AdminUsers', 'UserID'))}
    baseline['AdminUserFunctionRights'] = snapshot('AdminUserFunctionRights')
    # Random, bounded historical interval; no test changes current user log timestamps.
    start = datetime.datetime(1901, 1, 1) + datetime.timedelta(seconds=secrets.randbelow(86400 * 365 * 40))
    end = start + datetime.timedelta(seconds=2)
    sql_start, sql_end = (point.strftime('%Y-%m-%d %H:%M:%S') for point in (start, end))
    date_filter = {'FromDate': start.strftime('%d/%m/%Y %H:%M:%S'), 'ToDate': end.strftime('%d/%m/%Y %H:%M:%S')}

    def post(path, data, session=admin):
        status, final_path, content = session.request(5610, 'Home/' + path, data)
        require(status == 200 and final_path == '/Home/' + path, path + ' request retains authenticated route')
        return json.loads(content)

    def get(path, filters, session=admin):
        return session.request(5610, 'Home/' + path + '?' + urllib.parse.urlencode(filters))

    def grant(read, delete=False):
        data = {'UserId': staff_id}
        if read:
            for index, action in enumerate(('ManagerUserLog', 'ManagerErrorLog')):
                data.update({f'ListAddGrant[{index}].FunctionId': functions[action], f'ListAddGrant[{index}].IsGrant': 'true',
                             f'ListAddGrant[{index}].IsInsert': 'false', f'ListAddGrant[{index}].IsUpdate': 'false',
                             f'ListAddGrant[{index}].IsDelete': str(delete).lower()})
        require(post('SaveGrantUser', data).get('ResponseCode') == 1, 'Apply read grant matrix to owned staff' if read else 'Revoke owned staff grant matrix')

    def remaining(table):
        key = 'LogID' if table == 'AdminUserLogs' else 'ErrorLogID'
        return set(int(value) for value in query('SELECT ' + key + ' FROM cms_admin_local.' + table + ' WHERE ' + key + ' IN (' + ','.join(map(str, fixture_ids[table])) + ');').splitlines())

    try:
        for table, field in (('AdminUserLogs', 'CreatedTime'), ('AdminErrorLogs', 'CreatedAt')):
            require(query('SELECT COUNT(*) FROM cms_admin_local.' + table + " WHERE " + field + " BETWEEN '" + (start - datetime.timedelta(seconds=1)).strftime('%Y-%m-%d %H:%M:%S') + "' AND '" + (end + datetime.timedelta(seconds=1)).strftime('%Y-%m-%d %H:%M:%S') + "';") == '0', table + ' fixture interval is empty before writes')
        admin.login(credentials['admin_username'], credentials['admin_password'])
        admin.open_page('Home/ManagerUser')
        require(post('SaveDataUser', {'Username': run, 'FullName': run, 'Email': run + '@example.invalid',
                                    'Password': passwords[0], 'ConfirmPassword': passwords[0], 'Status': 'true',
                                    'IsAdministrator': 'false'}).get('ResponseCode') == 1, 'Create credential fixture through CMS')
        staff_id = int(query("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + run + "';"))
        functions = {action: int(query("SELECT FunctionID FROM cms_admin_local.AdminFunctions WHERE ActionName='" + action + "';"))
                     for action in ('ManagerUserLog', 'ManagerErrorLog')}
        admin_id = int(query("SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='" + credentials['admin_username'] + "';"))
        staff.login(run, passwords[0])
        staff.open_page('Home/ChangePassword')
        require(post('ChangePass', {'PasswordOld': passwords[0], 'PasswordNew': passwords[1]}, staff).get('ResponseCode') == 1, 'Change fixture password through CMS')
        staff.login(run, passwords[1])
        require(query('SELECT PasswordHash FROM cms_admin_local.AdminUsers WHERE UserID=' + str(staff_id) + ';') == hashlib.md5(passwords[1].encode()).hexdigest(), 'Credential redaction leaves stored password hash unchanged')

        targets = ('ListUserLog', 'ListErrorLog', 'ExportUserLog', 'ExportErrorLog')
        for target in targets:
            require(get(target, date_filter, anonymous)[1] in ('/Account/FormLogin', '/forbidden'), target + ' rejects anonymous access')
            require(get(target, date_filter, staff)[1] == '/forbidden', target + ' rejects staff without read grant')
        grant(True)
        staff.open_page('Home/ManagerUserLog')
        for page in ('ManagerUserLog', 'ManagerErrorLog'):
            status, _, content = staff.request(5610, 'Home/' + page)
            require(status == 200 and b'cdn.datatables.net' not in content and b'id="btnExport"' in content, page + ' renders local export and inline table language')
            if page == 'ManagerErrorLog':
                require(b'id="btnDelete"' not in content, 'Read-only staff does not see delete control')
            # Parse only the rendered page script; node --check is performed separately.
            scripts = re.findall(rb'<script(?:\s[^>]*)?>(.*?)</script>', content, re.S | re.I)
            (local_db.RUNTIME / ('admin-logs-' + page + '.js')).write_bytes(b'\n'.join(scripts))

        descriptors = [('start', start, staff_id, functions['ManagerUserLog']),
                       ('end', end, staff_id, functions['ManagerUserLog']),
                       ('other-function', start, staff_id, functions['ManagerErrorLog']),
                       ('other-user', start, admin_id, functions['ManagerUserLog']),
                       ('outside', start - datetime.timedelta(seconds=1), staff_id, functions['ManagerUserLog'])]
        for label, time, actor, function in descriptors:
            marker = '=' + run + '-' + label
            inserted = query('INSERT INTO cms_admin_local.AdminUserLogs(UserID,FunctionID,FunctionName,Description,LogType,ClientIP,CreatedTime) VALUES(' +
                             str(actor) + ',' + str(function) + ",'" + run + "','" + marker + "',1,'127.0.0.1','" + time.strftime('%Y-%m-%d %H:%M:%S') + "'); SELECT LAST_INSERT_ID();")
            fixture_ids['AdminUserLogs'].append(int(inserted))
        for label, time in (('start', start), ('end', end), ('outside', end + datetime.timedelta(seconds=1))):
            inserted = query("INSERT INTO cms_admin_local.AdminErrorLogs(CreatedAt,UserName,TraceID,SqlStateCode,ErrorCode,ProcedureName,ErrorMessage) VALUES('" +
                             time.strftime('%Y-%m-%d %H:%M:%S') + "','" + run + "','" + run + "','45000','600','" + run + "','=" + run + '-' + label + "'); SELECT LAST_INSERT_ID();")
            fixture_ids['AdminErrorLogs'].append(int(inserted))
        report['fixtures'] = fixture_ids
        filtered = dict(date_filter, UserId=staff_id, FunctionId=functions['ManagerUserLog'])
        status, _, content = get('ListUserLog', filtered, staff)
        rows = TableRows(content).rows
        require(status == 200 and [row[5] for row in rows] == ['=' + run + '-end', '=' + run + '-start'], 'User logs honor inclusive range, actor, function and descending time')
        require(all(row[1] == str(staff_id) and row[2] == run and row[6] == '127.0.0.1' for row in rows), 'User logs retain actor identity and client IP')
        require([row[0] for row in rows] == [date_filter['ToDate'], date_filter['FromDate']], 'User log timestamps retain seconds')
        status, _, content = get('ExportUserLog', filtered, staff)
        exported = excel_rows(content)
        require(status == 200 and len(exported) == 3 and [row[5] for row in exported[1:]] == [row[5] for row in rows], 'User Excel matches filtered rows and preserves formula-like descriptions as text')
        status, _, content = get('ListUserLog', dict(date_filter, UserId=-1, FunctionId=-1), staff)
        require(status == 200 and len(TableRows(content).rows) == 4, 'All-user/all-function filter includes exactly in-range fixtures')
        status, _, content = get('ListErrorLog', date_filter, staff)
        error_rows = TableRows(content).rows
        require(status == 200 and [row[6] for row in error_rows] == ['=' + run + '-end', '=' + run + '-start'], 'Error logs honor inclusive range and descending time')
        require([row[0] for row in error_rows] == [date_filter['ToDate'], date_filter['FromDate']], 'Error log timestamps retain seconds')
        status, _, content = get('ExportErrorLog', date_filter, staff)
        exported = excel_rows(content)
        require(status == 200 and len(exported) == 3 and [row[6] for row in exported[1:]] == [row[6] for row in error_rows], 'Error Excel matches filtered rows and contains no formulas')
        empty = {'FromDate': '01/01/1800 00:00:00', 'ToDate': '01/01/1800 00:00:01'}
        for target in targets:
            status, _, content = get(target, empty, staff)
            require(status == 200 and (len(excel_rows(content)) == 1 if target.startswith('Export') else not TableRows(content).rows), target + ' supports an empty result')
            for invalid in ({'FromDate': 'invalid', 'ToDate': date_filter['ToDate']},
                            {'FromDate': date_filter['ToDate'], 'ToDate': date_filter['FromDate']},
                            {'FromDate': date_filter['FromDate']}):
                require(get(target, invalid, staff)[0] == 400, target + ' rejects invalid, reversed or partial time range')
            require(get(target, {'FromDate': '', 'ToDate': ''}, staff)[0] == (400 if target.startswith('Export') else 200), target + ' applies explicit export dates or the existing default list range')
        for target in ('DelDataUserLog', 'DelDataErrorLog'):
            data = dict(fromdate=date_filter['FromDate'], todate=date_filter['ToDate'], UserId=staff_id, FunctionId=functions['ManagerUserLog'])
            require(staff.request(5610, 'Home/' + target, data)[1] == '/forbidden', target + ' rejects read-only staff')
            for invalid in ({'fromdate': 'invalid', 'todate': date_filter['ToDate']},
                            {'fromdate': date_filter['ToDate'], 'todate': date_filter['FromDate']}, {}):
                require(post(target, invalid).get('ResponseCode') == -600, target + ' rejects unsafe date range without mutation')
        require(len(remaining('AdminUserLogs')) == 5 and len(remaining('AdminErrorLogs')) == 3, 'Denied and invalid deletes leave all fixtures intact')
        grant(True, delete=True)
        for target in ('DelDataUserLog', 'DelDataErrorLog'):
            require(post(target, {'fromdate': date_filter['FromDate'], 'todate': date_filter['ToDate'],
                                  'UserId': staff_id, 'FunctionId': functions['ManagerUserLog']}, staff).get('ResponseCode', 0) < 0,
                    target + ' preserves local database admin-only deletion even with a staff delete grant')
        require(len(remaining('AdminUserLogs')) == 5 and len(remaining('AdminErrorLogs')) == 3, 'Database admin-only gate leaves all fixtures intact')
        grant(False)
        for target in targets:
            require(get(target, date_filter, staff)[1] == '/forbidden', target + ' immediately enforces revoked read grant')

        # Recheck exact ownership of every row in the destructive range immediately before use.
        require(query("SELECT COUNT(*) FROM cms_admin_local.AdminErrorLogs WHERE CreatedAt BETWEEN '" + sql_start + "' AND '" + sql_end + "' AND TraceID<>'" + run + "';") == '0', 'Error deletion range still contains only owned rows')
        require(query("SELECT COUNT(*) FROM cms_admin_local.AdminUserLogs WHERE CreatedTime BETWEEN '" + sql_start + "' AND '" + sql_end + "' AND Description NOT LIKE '%" + run + "%';") == '0', 'User deletion range still contains only owned rows')
        require(post('DelDataUserLog', {'fromdate': date_filter['FromDate'], 'todate': date_filter['ToDate'],
                                      'UserId': staff_id, 'FunctionId': functions['ManagerUserLog']}).get('ResponseCode') == 1, 'Admin deletes filtered fixture user logs')
        require(remaining('AdminUserLogs') == set(fixture_ids['AdminUserLogs'][2:]), 'User deletion preserves different actor/function and out-of-range fixtures')
        require(post('DelDataErrorLog', {'fromdate': date_filter['FromDate'], 'todate': date_filter['ToDate']}).get('ResponseCode') == 1, 'Admin deletes fixture error logs')
        require(remaining('AdminErrorLogs') == {fixture_ids['AdminErrorLogs'][2]}, 'Error deletion preserves out-of-range fixture')
        require(query('SELECT COUNT(*) FROM cms_admin_local.AdminUserLogs WHERE UserID=' + str(admin_id) + " AND FunctionID IN (" + ','.join(map(str, functions.values())) + ") AND Description LIKE '%" + date_filter['FromDate'] + "%';") == '2', 'Successful deletions audit authenticated actor, module and requested range')

        new_logs = b''
        for root in log_roots:
            for path in root.glob('*.log'):
                with path.open('rb') as stream:
                    stream.seek(offsets.get(path, 0))
                    new_logs += stream.read()
        require(run.encode() in new_logs and b'Authentication' in new_logs and b'ChangePassword' in new_logs, 'New runtime log slice contains credential fixture operations')
        credential_values = passwords + [hashlib.md5(value.encode()).hexdigest() for value in passwords]
        require(not any(value.encode() in new_logs for value in credential_values), 'New runtime logs expose neither fixture plaintext passwords nor hashes')
        require(b'[REDACTED]' in new_logs and b'ResponseCode' in new_logs, 'Runtime redaction preserves diagnostic result codes')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        local_db.verify_instance()
        for table, ids in fixture_ids.items():
            if ids:
                key = 'LogID' if table == 'AdminUserLogs' else 'ErrorLogID'
                ownership = "Description LIKE '%" + run + "%'" if table == 'AdminUserLogs' else "TraceID='" + run + "'"
                query('DELETE FROM cms_admin_local.' + table + ' WHERE ' + key + ' IN (' + ','.join(map(str, ids)) + ') AND ' + ownership + ';')
        if staff_id:
            require(query('SELECT COUNT(*) FROM cms_admin_local.AdminUsers WHERE UserID=' + str(staff_id) + " AND Username='" + run + "' AND CreatedUser='" + credentials['admin_username'] + "';") == '1', 'Staff cleanup verifies exact ID, username and creator')
            query('DELETE FROM cms_admin_local.AdminUserFunctionRights WHERE UserID=' + str(staff_id) + '; DELETE FROM cms_admin_local.AdminUsers WHERE UserID=' + str(staff_id) + " AND Username='" + run + "';")
        preserved = all(snapshot(table, key + '<=' + str(maxima[table])) == baseline[table]
                        for table, key in (('AdminUserLogs', 'LogID'), ('AdminErrorLogs', 'ErrorLogID'), ('AdminUsers', 'UserID')))
        preserved = preserved and snapshot('AdminUserFunctionRights') == baseline['AdminUserFunctionRights']
        clean = query("SELECT COUNT(*) FROM cms_admin_local.AdminUsers WHERE Username='" + run + "';") == '0'
        clean = clean and all(not remaining(table) for table, ids in fixture_ids.items() if ids)
        report.update({'existing_data_preserved': preserved, 'fixture_cleanup_verified': clean,
                       'requests': admin.requests + staff.requests + anonymous.requests,
                       'completed_at': datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()})
        if not preserved or not clean:
            report['result'] = 'FAIL'
        encoded = json.dumps(report, indent=2) + '\n'
        (local_db.RUNTIME / 'admin-logs.json').write_text(encoded, encoding='utf-8')
        (local_db.RUNTIME / ('admin-logs-' + run + '.json')).write_text(encoded, encoding='utf-8')
        print(json.dumps({key: report[key] for key in ('result', 'requests', 'existing_data_preserved', 'fixture_cleanup_verified')} | {'checks': len(checks), 'failed_check': report.get('failed_check')}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
