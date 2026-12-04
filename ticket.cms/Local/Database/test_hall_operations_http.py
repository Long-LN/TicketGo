"""M2 acceptance with exact owned fixtures; never reuse a user's hall or staff."""
import datetime
import io
import json
import secrets
import subprocess
import urllib.error
import urllib.parse
import urllib.request
import uuid
import xml.etree.ElementTree as ET
import zipfile

from content_acceptance import CmsSession
import local_admin_auth
import local_db
from operations_testing import sql_value as value, working_digest


def main():
    local_db.verify_instance()
    q, credentials = local_db.mysql_query, local_db.load_credentials()
    run = 'hall-' + uuid.uuid4().hex
    actor = credentials['admin_username']
    admin, staff = CmsSession(), CmsSession()
    baseline = working_digest()
    report = {'result': 'IN_PROGRESS', 'fixture_run': run, 'checks': []}
    venue, hall, staff_id = 0, 0, 0
    keys = []

    def check(condition, label):
        if not condition:
            raise RuntimeError(label)
        report['checks'].append(label)

    def key():
        identifier = str(uuid.uuid4())
        keys.append(identifier)
        return identifier

    def post(action, data, session=admin):
        status, path, content = session.request(5610, 'SystemManage/' + action, data)
        check(status == 200 and path == '/SystemManage/' + action, 'Authenticated CMS response: ' + action)
        return json.loads(content)

    def structure():
        return q('SELECT JSON_ARRAY(HallId,VenueId,Capacity,Scale,BackgroundImageUrl) FROM ticket_local.Halls WHERE HallId=' + str(hall) + ';'
                 'SELECT JSON_ARRAY(HallSeatTypeId,ItemID,SeatTypeName,DefaultPrice,Color,SortOrder,IsDeleted) FROM ticket_local.HallSeatType WHERE HallId=' + str(hall) + ' ORDER BY HallSeatTypeId;'
                 'SELECT JSON_ARRAY(SeatID,HallSeatTypeId,RowName,SeatNumber,Pos_X,Pos_Y,Width,Height,IsDeleted) FROM ticket_local.SeatMap WHERE HallId=' + str(hall) + ' ORDER BY SeatID;')

    def api(data, user_id, username):
        path = '/v1.0/HallManage_UpdateMetadataLocal'
        headers = {'Content-Type': 'application/json'} | local_admin_auth.headers(user_id, username, path)
        request = urllib.request.Request('http://localhost:5611' + path, data=json.dumps(data).encode(), headers=headers)
        opener = urllib.request.build_opener(urllib.request.ProxyHandler({}))
        try:
            response = opener.open(request, timeout=15)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            return response.status, json.loads(response.read() or b'{}')

    def upload(data, filename='seats.xlsx'):
        boundary = 'ops-' + uuid.uuid4().hex
        body = ('--' + boundary + '\r\nContent-Disposition: form-data; name="fileImport"; filename="' + filename + '"\r\nContent-Type: application/octet-stream\r\n\r\n').encode() + data + ('\r\n--' + boundary + '--\r\n').encode()
        request = urllib.request.Request('http://localhost:5610/SystemManage/HallManage_ImportExcel', data=body,
            headers={'Content-Type': 'multipart/form-data; boundary=' + boundary, 'X-CSRF-TOKEN': admin.csrf})
        with admin.opener.open(request, timeout=20) as response:
            admin.requests += 1
            return json.load(response)

    def grant(update=False, read=True):
        data = {'UserId': staff_id}
        if read:
            data.update({'ListAddGrant[0].FunctionId': function_id, 'ListAddGrant[0].IsGrant': 'true', 'ListAddGrant[0].IsUpdate': str(update).lower()})
        status, _, content = admin.request(5610, 'Home/SaveGrantUser', data)
        check(status == 200 and json.loads(content).get('ResponseCode') == 1, 'Grant only owned staff: read=' + str(read) + ', update=' + str(update))

    try:
        admin.login(actor, credentials['admin_password'])
        admin.open_page('SystemManage/HallManage')
        venue = int(q('INSERT INTO ticket_local.Venues(VenueName,VenueAddr,CreatedBy) VALUES(' + value(run) + ",'local fixture'," + value(run) + '); SELECT LAST_INSERT_ID();'))
        payload = {'SaveKey': key(), 'VenueId': venue, 'HallName': run, 'Capacity': 3, 'Scale': '3 seats',
            'SeatTypesJson': json.dumps([{'SeatTypeName': 'VIP', 'DefaultPrice': 100, 'Color': '#0080FF', 'SortOrder': 1}, {'SeatTypeName': 'STD', 'DefaultPrice': 0, 'Color': '#00AA00', 'SortOrder': 2}]),
            'SeatsJson': json.dumps([{'RowName': 'A', 'SeatNumber': i, 'SeatType': 'VIP'} for i in (1, 2, 3)]),
            'CoordinatesJson': json.dumps([{'Name': 'A' + str(i), 'X': 120 + i * 45, 'Y': 150, 'Width': 25, 'Height': 25} for i in (1, 2, 3)])}
        invalid = dict(payload, CoordinatesJson='[{"Name":"A1","X":1}]')
        check(post('HallManage_Insert', invalid).get('ResponseCode', 0) < 0, 'Invalid late coordinates rejected')
        check(q('SELECT COUNT(*) FROM ticket_local.Halls WHERE VenueId=' + str(venue) + ';') == '0', 'Late failure leaves no partial hall')
        created = post('HallManage_Insert', payload)
        check(created.get('ResponseCode') == 1 and int(created.get('Extend') or 0) > 0, 'Atomic hall create succeeds with zero-price type')
        hall = int(created['Extend'])
        check(q('SELECT COUNT(*) FROM ticket_local.HallSeatType WHERE HallId=' + str(hall) + ' AND DefaultPrice=0;') == '1', 'Zero price persists exactly')
        before = structure()
        replay = post('HallManage_Insert', payload)
        check(replay.get('ResponseCode') == 1 and int(replay.get('Extend') or 0) == hall and structure() == before, 'Lost-response retry returns same hall without structural writes')
        update = dict(payload, HallID=hall, TempHallId=hall, SaveKey=key(), HallName=run + '-edited', SeatMapEditIntentJson=json.dumps({'OriginalSeatKeys': ['A:1', 'A:2', 'A:3'], 'RemovedSeatKeys': []}))
        check(post('HallManage_Update', dict(update, CoordinatesJson='[{"Name":"A1"}]')).get('ResponseCode', 0) < 0 and structure() == before, 'Failed edit preserves entire structure')
        check(q('SELECT HallName FROM ticket_local.Halls WHERE HallId=' + str(hall) + ';') == run, 'Failed edit also preserves name')
        duplicate_seats = [{'RowName': 'A', 'SeatNumber': 1, 'SeatType': 'VIP'}] * 3
        check(post('HallManage_Update', dict(update, SaveKey=key(), SeatsJson=json.dumps(duplicate_seats))).get('ResponseCode', 0) < 0 and structure() == before, 'Duplicate-seat save rejected atomically')
        check(post('HallManage_Update', update).get('ResponseCode') == 1, 'Valid atomic update succeeds after invalid attempt')
        status, _, exported = admin.request(5610, 'SystemManage/ExportToExcel?hallId=' + str(hall))
        check(status == 200 and exported.startswith(b'PK'), 'Excel export returns real XLSX')
        with zipfile.ZipFile(io.BytesIO(exported)) as package:
            sheet = ET.fromstring(package.read('xl/worksheets/sheet1.xml'))
            ns = {'x': 'http://schemas.openxmlformats.org/spreadsheetml/2006/main'}
            check(len(sheet.findall('.//x:row', ns)) == 4 and len(sheet.findall('.//x:row', ns)[0]) == 8, 'XLSX has eight columns and exactly three seats')
        imported = upload(exported)
        seats = imported.get('data', [])
        check(imported.get('success') and len(seats) == 3, 'Export imports successfully without data loss')
        check([(s['Row'], s['Positon'], s['SeatType'], s['Pos_X'], s['Pos_Y'], s['Width'], s['Height']) for s in seats] == [('A', str(i), 'VIP', 120+i*45, 150, 25, 25) for i in (1, 2, 3)], 'Excel round trip preserves type and all coordinates')
        check(not upload(b'not a workbook').get('success'), 'Malformed workbook rejected without exception details')
        check(not upload(exported, 'seats.xls').get('success'), 'Legacy XLS requires explicit conversion')
        for kind, content in [('missing-header', modified_xlsx(exported, 'A1', None)), ('fractional-coordinate', modified_xlsx(exported, 'E2', '1.5'))]:
            check(not upload(content).get('success'), 'Workbook validation rejects ' + kind)
        duplicate = upload(modified_xlsx(exported, 'C3', '1'))
        check(duplicate.get('success') and any(s['IsDuplicate'] for s in duplicate.get('data', [])), 'Import marks duplicate position for correction before save')
        check(structure() == before, 'Preview and invalid uploads never change stored map')
        child = subprocess.run(['node', str(local_db.ROOT.parent / 'Browser/operations-browser.cjs'), 'hall', run, str(hall)], capture_output=True, text=True, timeout=240, creationflags=subprocess.CREATE_NO_WINDOW)
        browser = json.loads(child.stdout.strip().splitlines()[-1]) if child.stdout.strip() else {'result': 'FAIL', 'failed_check': 'Missing browser summary'}
        report['browser'] = browser
        check(child.returncode == 0 and browser.get('result') == 'PASS', 'Chrome drag, multiselect, type edit, save and reload pass')
        check(q('SELECT COUNT(*) FROM ticket_local.SeatMap s JOIN ticket_local.HallSeatType t ON t.HallSeatTypeId=s.HallSeatTypeId WHERE s.HallId=' + str(hall) + " AND NOT s.IsDeleted AND t.SeatTypeName='STD';") == '2', 'Browser type change confirmed in DB for exactly two seats')
        q('INSERT INTO ticket_local.Shows(ShowCode,ShowName,Status,CreatedBy) VALUES(' + ','.join([value(run), value(run), "'READY'", value(run)]) + '); SET @show=LAST_INSERT_ID(); INSERT INTO ticket_local.ShowSchedules(ShowID,HallId,StartTime,EndTime,OpenSaleTime,CloseSaleTime,Duration,Status,CreatedBy) VALUES(@show,' + str(hall) + ",NOW()-INTERVAL 2 DAY,NOW()-INTERVAL 47 HOUR,NOW()-INTERVAL 4 DAY,NOW()-INTERVAL 3 DAY,60,'CANCELED'," + value(run) + ');')
        before = structure()
        check(admin.request(5610, 'SystemManage/HallManage_Info?hallID=' + str(hall) + '&type=2')[0] == 400, 'Historically used hall refuses structural editor')
        check(post('HallManage_Update', dict(update, SaveKey=key())).get('ResponseCode') < 0 and structure() == before, 'Historical canceled schedule still freezes structure')
        metadata = {'HallId': hall, 'HallName': run + '-metadata', 'Note': 'Owned note', 'UpdatedBy': 'forged-actor'}
        check(admin.request(5610, 'SystemManage/HallManage_UpdateMetadataLocal', metadata, csrf=False)[0] == 400, 'Metadata update requires CSRF')
        check(post('HallManage_UpdateMetadataLocal', metadata).get('ResponseCode') == 1 and structure() == before, 'Used hall metadata can change independently with structure preserved')
        check(q('SELECT UpdatedBy FROM ticket_local.Halls WHERE HallId=' + str(hall) + ';') == actor, 'Metadata uses canonical CMS actor')
        status, _, content = admin.request(5610, 'SystemManage/HallManage_Partial?' + urllib.parse.urlencode({'keyWord': run, 'pageIndex': 1, 'pageSize': 1}))
        check(status == 200 and ('data-hall-meta="' + str(hall) + '"').encode() in content and b'data-mode="2"' not in content, 'Used hall list exposes metadata action and hides structural edit')
        child = subprocess.run(['node', str(local_db.ROOT.parent / 'Browser/operations-browser.cjs'), 'hall', run, str(hall), 'metadata'], capture_output=True, text=True, timeout=180, creationflags=subprocess.CREATE_NO_WINDOW)
        metadata_browser = json.loads(child.stdout.strip().splitlines()[-1]) if child.stdout.strip() else {'result': 'FAIL'}
        report['metadata_browser'] = metadata_browser
        check(child.returncode == 0 and metadata_browser.get('result') == 'PASS' and structure() == before, 'Real metadata dialog saves and reloads without structural changes')
        password = 'Aa1!' + secrets.token_hex(18)
        admin.open_page('Home/ManagerUser')
        status, _, content = admin.request(5610, 'Home/SaveDataUser', {'Username': run, 'FullName': run, 'Email': run + '@example.invalid', 'Password': password, 'ConfirmPassword': password, 'Status': 'true', 'IsAdministrator': 'false'})
        check(status == 200 and json.loads(content).get('ResponseCode') == 1, 'Create owned staff for permission tests')
        staff_id = int(q('SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username=' + value(run) + ' AND CreatedUser=' + value(actor) + ';'))
        function_id = int(q("SELECT FunctionID FROM cms_admin_local.AdminFunctions WHERE ActionName='HallManage';"))
        grant()
        staff.login(run, password)
        staff.open_page('SystemManage/HallManage')
        check(staff.request(5610, 'SystemManage/HallManage_MetadataLocal?hallId=' + str(hall))[0] == 200, 'Read-only staff reads metadata')
        check(staff.request(5610, 'SystemManage/HallManage_UpdateMetadataLocal', metadata)[1] == '/forbidden', 'Read-only staff cannot edit metadata in CMS')
        check(api(metadata, staff_id, run)[0] == 403, 'Read-only staff cannot edit metadata through API')
        grant(update=True)
        check(post('HallManage_UpdateMetadataLocal', metadata, staff).get('ResponseCode') == 1, 'Granted staff can update metadata')
        check(q('SELECT UpdatedBy FROM ticket_local.Halls WHERE HallId=' + str(hall) + ';') == run and structure() == before, 'Staff actor canonical and stored geometry/types/prices preserved')
        grant(read=False)
        check(staff.request(5610, 'SystemManage/HallManage_UpdateMetadataLocal', metadata)[1] == '/forbidden' and api(metadata, staff_id, run)[0] == 403, 'Revocation immediately applies to CMS and direct API')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        try:
            local_db.verify_instance()
            # Only UUID identities in the venue created by this run are eligible.
            hall_ids = q('SELECT HallId FROM ticket_local.Halls WHERE VenueId=' + str(venue) + ' AND CreatedBy=' + value(actor) + ' AND HallName LIKE ' + value(run + '%') + ';').splitlines() if venue else []
            if hall_ids:
                ids = ','.join(str(int(identifier)) for identifier in hall_ids)
                foreign = q('SELECT COUNT(*) FROM ticket_local.ShowSchedules WHERE HallId IN (' + ids + ') AND (CreatedBy IS NULL OR CreatedBy<>' + value(run) + ');')
                check(foreign == '0', 'Cleanup verifies no unowned schedule references')
                items = q('SELECT ItemID FROM ticket_local.HallSeatType WHERE HallId IN (' + ids + ');').splitlines()
                q('DELETE FROM ticket_local.ShowSchedules WHERE HallId IN (' + ids + ') AND CreatedBy=' + value(run) + '; DELETE FROM ticket_local.SeatMap WHERE HallId IN (' + ids + '); DELETE FROM ticket_local.HallSeatType WHERE HallId IN (' + ids + '); DELETE FROM ticket_local.Halls WHERE HallId IN (' + ids + ') AND VenueId=' + str(venue) + ';')
                if items:
                    q('DELETE FROM ticket_local.Items WHERE ItemID IN (' + ','.join(str(int(i)) for i in items) + ');')
            q('DELETE FROM ticket_local.Shows WHERE ShowCode=' + value(run) + ' AND CreatedBy=' + value(run) + ';')
            if keys:
                q('DELETE FROM ticket_local.LocalHallSaveRequests WHERE Actor=' + value(actor) + ' AND RequestKey IN (' + ','.join(value(k) for k in keys) + ');')
            if venue:
                q('DELETE FROM ticket_local.Venues WHERE VenueID=' + str(venue) + ' AND CreatedBy=' + value(run) + ' AND VenueName=' + value(run) + ';')
            users = q('SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username=' + value(run) + ' AND CreatedUser=' + value(actor) + ';').splitlines()
            for identifier in users:
                identifier = str(int(identifier))
                q('DELETE FROM cms_admin_local.AdminUserFunctionRights WHERE UserID=' + identifier + '; DELETE FROM cms_admin_local.AdminUsers WHERE UserID=' + identifier + ' AND Username=' + value(run) + ' AND CreatedUser=' + value(actor) + ';')
            # Browser saves its own UUID request key, recorded against the exact hall.
            # Hall-delete cascade in the local request table may not exist; remove only its owned HallId.
            if hall_ids:
                q('DELETE FROM ticket_local.LocalHallSaveRequests WHERE Actor=' + value(actor) + ' AND HallId IN (' + ','.join(str(int(i)) for i in hall_ids) + ');')
            report['fixtures_cleaned'] = q('SELECT (SELECT COUNT(*) FROM ticket_local.Venues WHERE CreatedBy=' + value(run) + ')+(SELECT COUNT(*) FROM cms_admin_local.AdminUsers WHERE Username=' + value(run) + ');') == '0'
            after = working_digest()
            report['changed_tables'] = [table for table in baseline if baseline[table] != after.get(table)]
            report['existing_data_and_rights_preserved'] = not report['changed_tables']
            if not report['fixtures_cleaned'] or report['changed_tables']:
                report['result'] = 'FAIL'
        except Exception as error:
            report['result'] = 'FAIL'
            report['cleanup_error'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
        report['requests'] = admin.requests + staff.requests
        report['updated_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        encoded = json.dumps(report, indent=2) + '\n'
        for name in ('hall-operations-http.json', 'hall-operations-http-' + run + '.json'):
            (local_db.RUNTIME / name).write_text(encoded, encoding='utf-8')
        print(json.dumps({k: v for k, v in report.items() if k != 'checks'} | {'checks': len(report['checks'])}))
    return 0 if report['result'] == 'PASS' else 1


def modified_xlsx(content, cell_ref, new_value):
    output = io.BytesIO()
    ns = '{http://schemas.openxmlformats.org/spreadsheetml/2006/main}'
    with zipfile.ZipFile(io.BytesIO(content)) as source, zipfile.ZipFile(output, 'w', zipfile.ZIP_DEFLATED) as target:
        for entry in source.infolist():
            data = source.read(entry.filename)
            if entry.filename == 'xl/worksheets/sheet1.xml':
                root = ET.fromstring(data)
                cell = root.find('.//' + ns + 'c[@r="' + cell_ref + '"]')
                if cell is None:
                    raise RuntimeError('Exported fixture cell missing.')
                cell.clear()
                cell.set('r', cell_ref)
                if new_value is not None:
                    ET.SubElement(cell, ns + 'v').text = new_value
                data = ET.tostring(root, encoding='utf-8', xml_declaration=True)
            target.writestr(entry, data)
    return output.getvalue()


if __name__ == '__main__':
    raise SystemExit(main())
