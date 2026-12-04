"""Exercise the approved atomic hall flow through CMS -> Admin API -> real local DB."""

import datetime
import json
import uuid
from pathlib import Path
import sys
import urllib.parse
import urllib.request
import xml.etree.ElementTree as ET

from content_acceptance import CmsSession
import local_db
sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
from local_services import LocalS3


def main():
    local_db.verify_instance()
    credentials = local_db.load_credentials()
    actor = credentials['admin_username']
    run = 'hall-http-' + uuid.uuid4().hex
    venue = int(local_db.mysql_query("USE ticket_local; INSERT INTO Venues(VenueName,VenueAddr,CreatedBy) VALUES('" + run + "','local fixture','" + run + "'); SELECT LAST_INSERT_ID();"))
    session = CmsSession()
    keys = []
    checks = []
    report = {'result': 'IN_PROGRESS', 'fixture_run': run, 'venue': venue}
    storage = LocalS3()
    media_keys = []

    def listed_media():
        status, content = storage.request('GET', query='list-type=2&prefix=Ticket%2FCMS-Editor%2F')
        if status != 200:
            raise RuntimeError('Local S3 media listing failed.')
        root = ET.fromstring(content)
        if root.findtext('{*}IsTruncated') == 'true':
            raise RuntimeError('Media listing is truncated; cannot verify complete cleanup.')
        return {item.text for item in root.findall('.//{*}Key')}

    def multipart(data, filename='fixture.png'):
        boundary = 'local-' + uuid.uuid4().hex
        pieces = []
        for field, value in data.items():
            pieces.append(('--' + boundary + '\r\nContent-Disposition: form-data; name="' + field + '"\r\n\r\n' + str(value) + '\r\n').encode('utf-8'))
        pieces.append(('--' + boundary + '\r\nContent-Disposition: form-data; name="BackgroundImage"; filename="' + filename + '"\r\nContent-Type: image/png\r\n\r\n').encode('ascii'))
        pieces.append((Path(__file__).parent / 'Assets/local-placeholder.png').read_bytes())
        pieces.append(('\r\n--' + boundary + '--\r\n').encode('ascii'))
        request = urllib.request.Request('http://localhost:5610/SystemManage/HallManage_Insert', data=b''.join(pieces),
            headers={'Content-Type': 'multipart/form-data; boundary=' + boundary, 'X-CSRF-TOKEN': session.csrf})
        with session.opener.open(request, timeout=15) as response:
            session.requests += 1
            return json.load(response)

    def key():
        value = str(uuid.uuid4())
        keys.append(value)
        return value

    def require(value, description):
        if not value:
            raise RuntimeError(description)
        checks.append(description)

    def post(action, data):
        status, final_path, body = session.request(5610, 'SystemManage/' + action, data)
        if status != 200 or final_path != '/SystemManage/' + action:
            raise RuntimeError('CMS atomic write HTTP status or redirect mismatch.')
        return json.loads(body)

    def snapshot(hall):
        return local_db.mysql_query("SELECT JSON_OBJECT('name',HallName,'capacity',Capacity,'background',BackgroundImageUrl) FROM ticket_local.Halls WHERE HallId=" + str(hall) + "; SELECT JSON_OBJECT('row',RowName,'number',SeatNumber,'x',Pos_X,'y',Pos_Y) FROM ticket_local.SeatMap WHERE HallId=" + str(hall) + ' AND NOT IsDeleted ORDER BY SeatID;')

    payload = {'SaveKey': key(), 'VenueId': venue, 'HallName': run, 'Capacity': 1, 'Scale': '1 seat',
               'SeatTypesJson': json.dumps([{'SeatTypeName': 'VIP', 'DefaultPrice': 100, 'Color': '#0080FF', 'SortOrder': 1}]),
               'SeatsJson': json.dumps([{'RowName': 'A', 'SeatNumber': 1, 'SeatType': 'VIP'}]),
               'CoordinatesJson': json.dumps([{'Name': 'A1', 'X': 10, 'Y': 20, 'Width': 17, 'Height': 17}])}
    try:
        session.login(actor, credentials['admin_password'])
        session.open_page('SystemManage/HallManage')
        invalid = dict(payload, CoordinatesJson=json.dumps([{'Name': 'A1', 'X': 10}]))
        require(post('HallManage_Insert', invalid).get('ResponseCode', 0) < 0, 'coordinate-error-rejected-through-api')
        require(local_db.mysql_query('SELECT COUNT(*) FROM ticket_local.Halls WHERE VenueId=' + str(venue) + ';') == '0', 'late-error-created-no-hall')
        created = post('HallManage_Insert', payload)
        require(created.get('ResponseCode') == 1 and int(created.get('Extend') or 0) > 0, 'cms-create-success')
        hall = int(created['Extend'])
        before = snapshot(hall)
        require(local_db.mysql_query('SELECT CONCAT(SeatNumber,\',\',Pos_X,\',\',Pos_Y,\',\',Width,\',\',Height) FROM ticket_local.SeatMap WHERE HallId=' + str(hall) + ' AND NOT IsDeleted;') == '1,10.0000,20.0000,17.0000,17.0000', 'db-readback-after-create')
        require(local_db.mysql_query('SELECT CreatedBy FROM ticket_local.Halls WHERE HallId=' + str(hall) + ';') == actor, 'actor-comes-from-cms-login')
        logs = local_db.mysql_query("SELECT COUNT(*) FROM cms_admin_local.AdminUserLogs WHERE Description LIKE '%" + run + "%';")
        replay = post('HallManage_Insert', payload)
        require(replay.get('ResponseCode') == 1 and replay.get('Extend') == created['Extend'], 'lost-create-response-retry-returns-same-id')
        require(snapshot(hall) == before and local_db.mysql_query("SELECT COUNT(*) FROM cms_admin_local.AdminUserLogs WHERE Description LIKE '%" + run + "%';") == logs, 'replay-does-not-duplicate-data-or-audit')
        conflict = post('HallManage_Insert', dict(payload, HallName=run + '-different'))
        require(conflict.get('ResponseCode') == -3 and conflict.get('Extend') == 'HALL_ATOMIC_REQUEST_CONFLICT', 'changed-payload-requires-new-intent')

        update = dict(payload, SaveKey=key(), HallID=hall, TempHallId=hall, HallName=run + '-edited',
                      SeatsJson=json.dumps([{'RowName': 'A', 'SeatNumber': 2, 'SeatType': 'VIP'}]),
                      CoordinatesJson=json.dumps([{'Name': 'A2', 'X': 30, 'Y': 40, 'Width': 17, 'Height': 17}]),
                      SeatMapEditIntentJson=json.dumps({'OriginalSeatKeys': ['A:1'], 'RemovedSeatKeys': ['A:1'], 'ReplacementSeatKeys': None}))
        invalid_update = dict(update, CoordinatesJson=json.dumps([{'Name': 'A2'}]))
        require(post('HallManage_Update', invalid_update).get('ResponseCode', 0) < 0 and snapshot(hall) == before, 'failed-seat-edit-restores-metadata-and-map')
        require(post('HallManage_Update', update).get('ResponseCode') == 1, 'cms-seat-replacement-and-coordinate-update')
        changed = snapshot(hall)
        require(changed != before and local_db.mysql_query('SELECT CONCAT(SeatNumber,\',\',Pos_X,\',\',Pos_Y) FROM ticket_local.SeatMap WHERE HallId=' + str(hall) + ' AND NOT IsDeleted;') == '2,30.0000,40.0000', 'replacement-seat-has-committed-coordinates')
        repeated_update = post('HallManage_Update', update)
        require(repeated_update.get('ResponseCode') == 1 and repeated_update.get('Extend') == 'HALL_ATOMIC_REPLAY' and snapshot(hall) == changed, 'update-retry-survives-changed-original-seat-map')
        missing_intent = dict(update, SaveKey=key(), SeatMapEditIntentJson='')
        require(post('HallManage_Update', missing_intent).get('ResponseCode', 0) < 0 and snapshot(hall) == changed, 'new-update-still-requires-valid-edit-intent')
        status, _, body = session.request(5610, 'SystemManage/HallManage_Info?hallID=' + str(hall) + '&type=3')
        require(status == 200 and (run + '-edited').encode('utf-8') in body and b'30' in body, 'reload-reads-saved-hall-and-map')
        local_db.mysql_query("USE ticket_local; INSERT INTO Shows(ShowCode,ShowName,Status,CreatedBy) VALUES('" + run + "','" + run + "','READY','" + run + "'); SET @owned_show=LAST_INSERT_ID(); INSERT INTO ShowSchedules(ShowID,HallId,StartTime,EndTime,OpenSaleTime,CloseSaleTime,Duration,Status,CreatedBy) VALUES(@owned_show," + str(hall) + ",NOW()+INTERVAL 1 DAY,NOW()+INTERVAL 1 DAY+INTERVAL 1 HOUR,NOW()-INTERVAL 1 DAY,NOW()+INTERVAL 1 HOUR,60,'READY','" + run + "');")
        used_update = dict(update, SaveKey=key(), SeatMapEditIntentJson=json.dumps({'OriginalSeatKeys': ['A:2'], 'RemovedSeatKeys': [], 'ReplacementSeatKeys': None}))
        require(post('HallManage_Update', used_update).get('ResponseCode') == -2 and snapshot(hall) == changed, 'used-hall-edit-rejected-without-writes')
        before_media = listed_media()
        media_payload = dict(payload, SaveKey=key(), HallName=run + '-media')
        require(multipart(media_payload, filename='fixture.exe').get('ResponseCode', 0) < 0 and listed_media() == before_media, 'upload-validation-failure-leaves-no-file-or-hall')
        invalid_media = dict(media_payload, CoordinatesJson=json.dumps([{'Name': 'A1'}]))
        require(multipart(invalid_media).get('ResponseCode', 0) < 0 and listed_media() == before_media, 'late-db-error-reclaims-only-new-upload')
        with_media = multipart(media_payload)
        require(with_media.get('ResponseCode') == 1 and int(with_media.get('Extend') or 0) > 0, 'background-create-success')
        media_hall = int(with_media['Extend'])
        media_url = local_db.mysql_query('SELECT BackgroundImageUrl FROM ticket_local.Halls WHERE HallId=' + str(media_hall) + ';')
        target = urllib.parse.urlsplit(media_url)
        if target.hostname not in ('localhost', '127.0.0.1') or target.port != 9000 or not target.path.startswith('/ticket-local/Ticket/CMS-Editor/'):
            raise RuntimeError('Saved background is not an owned local editor upload.')
        media_key = target.path.removeprefix('/ticket-local/')
        media_keys.append(media_key)
        status, content = storage.request('GET', media_key)
        require(status == 200 and content.startswith(b'\x89PNG\r\n\x1a\n'), 'saved-background-is-readable-local-png')
        committed_media = listed_media()
        repeated_media = multipart(media_payload)
        require(repeated_media.get('ResponseCode') == 1 and repeated_media.get('Extend') == with_media['Extend'], 'background-retry-returns-original-hall')
        require(listed_media() == committed_media and storage.request('GET', media_key)[0] == 200, 'replay-reclaims-extra-upload-and-preserves-committed-background')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['error_type'] = type(error).__name__
        if isinstance(error, RuntimeError):
            report['reason'] = str(error)
    finally:
        local_db.verify_instance()
        local_db.mysql_query("DELETE FROM ticket_local.ShowSchedules WHERE CreatedBy='" + run + "'; DELETE FROM ticket_local.Shows WHERE CreatedBy='" + run + "' AND ShowCode='" + run + "';")
        ids = local_db.mysql_query('SELECT HallId FROM ticket_local.Halls WHERE VenueId=' + str(venue) + " AND CreatedBy='" + actor + "' AND HallName IN ('" + run + "','" + run + "-edited','" + run + "-media');").splitlines()
        if ids:
            in_ids = ','.join(str(int(value)) for value in ids)
            items = local_db.mysql_query('SELECT ItemID FROM ticket_local.HallSeatType WHERE HallId IN (' + in_ids + ');').splitlines()
            local_db.mysql_query('DELETE FROM ticket_local.SeatMap WHERE HallId IN (' + in_ids + '); DELETE FROM ticket_local.HallSeatType WHERE HallId IN (' + in_ids + '); DELETE FROM ticket_local.Halls WHERE HallId IN (' + in_ids + ");")
            if items:
                local_db.mysql_query('DELETE FROM ticket_local.Items WHERE ItemID IN (' + ','.join(str(int(value)) for value in items) + ');')
        local_db.mysql_query("DELETE FROM ticket_local.LocalHallSaveRequests WHERE Actor='" + actor + "' AND RequestKey IN (" + ','.join("'" + value + "'" for value in keys) + "); DELETE FROM ticket_local.Venues WHERE VenueID=" + str(venue) + " AND CreatedBy='" + run + "';")
        for media_key in media_keys:
            status, _ = storage.request('DELETE', media_key)
            if status != 204 or storage.request('GET', media_key)[0] != 404:
                report['result'] = 'FAIL'
                report['reason'] = 'Owned background fixture cleanup failed.'
        report['cleanup_verified'] = local_db.mysql_query('SELECT COUNT(*) FROM ticket_local.Halls WHERE VenueId=' + str(venue) + ';') == '0'
    report['checks'] = checks
    report['requests'] = session.requests
    report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
    (local_db.RUNTIME / 'hall-atomic-http.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(report))
    return 0 if report['result'] == 'PASS' and report['cleanup_verified'] else 1


if __name__ == '__main__':
    raise SystemExit(main())
