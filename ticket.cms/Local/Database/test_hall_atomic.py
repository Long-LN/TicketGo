"""Atomic hall write regression with run-owned venue/halls/items and exact cleanup."""

from concurrent.futures import ThreadPoolExecutor
import copy
import datetime
import json
import uuid

import local_db


def main():
    local_db.verify_instance()
    owner = 'atomic-' + uuid.uuid4().hex
    venue = int(local_db.mysql_query("USE ticket_local; INSERT INTO Venues(VenueName,VenueAddr,CreatedBy) VALUES('" + owner + "','local fixture','" + owner + "'); SELECT LAST_INSERT_ID();"))
    checks = []

    def call(payload):
        encoded = json.dumps(payload, separators=(',', ':')).encode('utf-8').hex()
        result = local_db.mysql_query('USE ticket_local; CALL Local_SP_Hall_SaveAtomic(CONVERT(0x' + encoded + ' USING utf8mb4),@id,@code,@message); SELECT JSON_OBJECT(\'id\',@id,\'code\',@code,\'message\',@message);')
        return json.loads(result.splitlines()[-1])

    def require(value, label):
        if not value:
            raise RuntimeError(label)
        checks.append(label)

    def count():
        return local_db.mysql_query("SELECT (SELECT COUNT(*) FROM ticket_local.Halls WHERE VenueId=" + str(venue) + ")+(SELECT COUNT(*) FROM ticket_local.LocalHallSaveRequests WHERE Actor='" + owner + "');")

    original = {'HallId': 0, 'VenueId': venue, 'HallName': owner, 'Capacity': 1, 'Scale': '1 seat',
                'BackgroundImageUrl': None, 'BackgroundHash': None, 'Note': None, 'Status': 'UNUSED',
                'UpdatedBy': owner, 'SaveKey': str(uuid.uuid4()),
                'SeatTypesJson': json.dumps([{'SeatTypeName': 'VIP', 'DefaultPrice': 100, 'Color': '#0080FF', 'SortOrder': 1}]),
                'SeatsJson': json.dumps([{'Row': 'A', 'Positon': 1, 'SeatType': 'VIP'}]),
                'CoordinatesJson': json.dumps([{'Name': 'A1', 'X': 10, 'Y': 20, 'Width': 17, 'Height': 17}])}
    report = {'result': 'IN_PROGRESS', 'owner': owner, 'venue': venue}
    try:
        invalid = copy.deepcopy(original)
        invalid['SeatTypesJson'] = json.dumps([{'SeatTypeName': 'VIP', 'DefaultPrice': -1, 'Color': '#0080FF'}])
        require(call(invalid)['code'] < 0 and count() == '0', 'metadata-type-error-rolls-back-hall')
        invalid = copy.deepcopy(original)
        invalid['SeatsJson'] = json.dumps([{'Row': 'A', 'Positon': 1, 'SeatType': 'MISSING'}])
        require(call(invalid)['code'] < 0 and count() == '0', 'seat-import-error-rolls-back-metadata')
        invalid = copy.deepcopy(original)
        invalid['CoordinatesJson'] = json.dumps([{'Name': 'A1', 'Y': 20, 'Width': 17, 'Height': 17}])
        require(call(invalid)['code'] < 0 and count() == '0', 'coordinate-error-rolls-back-hall-types-seats')
        created = call(original)
        require(created['code'] == 1 and created['id'] > 0, 'valid-create')
        hall = created['id']
        require(local_db.mysql_query('SELECT CONCAT(Pos_X,\',\',Pos_Y) FROM ticket_local.SeatMap WHERE HallId=' + str(hall) + ';') == '10.0000,20.0000', 'coordinates-committed-with-seats')
        before = local_db.mysql_query('SELECT JSON_OBJECT(\'name\',HallName,\'capacity\',Capacity) FROM ticket_local.Halls WHERE HallId=' + str(hall) + ';')
        replay = call(original)
        require(replay['code'] == 1 and replay['id'] == hall and replay['message'] == 'HALL_ATOMIC_REPLAY' and count() == '2', 'repeat-key-returns-same-hall')
        changed = dict(original, HallName=owner + '-different')
        require(call(changed)['code'] == -3 and local_db.mysql_query('SELECT JSON_OBJECT(\'name\',HallName,\'capacity\',Capacity) FROM ticket_local.Halls WHERE HallId=' + str(hall) + ';') == before, 'key-cannot-hide-changed-input')
        other_actor = dict(original, UpdatedBy=owner + 'x')
        require(call(other_actor)['code'] < 0, 'key-is-scoped-to-actor')
        changed = dict(original, HallId=hall, HallName=owner + '-updated', SaveKey=str(uuid.uuid4()), CoordinatesJson='[]')
        require(call(changed)['code'] < 0 and local_db.mysql_query('SELECT JSON_OBJECT(\'name\',HallName,\'capacity\',Capacity) FROM ticket_local.Halls WHERE HallId=' + str(hall) + ';') == before, 'failed-update-preserves-original')
        changed['CoordinatesJson'] = original['CoordinatesJson']
        require(call(changed)['code'] == 1 and local_db.mysql_query('SELECT HallName FROM ticket_local.Halls WHERE HallId=' + str(hall) + ';') == owner + '-updated', 'valid-update')
        race = dict(original, HallName=owner + '-race', SaveKey=str(uuid.uuid4()))
        with ThreadPoolExecutor(max_workers=2) as pool:
            results = list(pool.map(call, [race, race]))
        require(all(item['code'] == 1 for item in results) and results[0]['id'] == results[1]['id'], 'concurrent-repeat-creates-one-hall')
        require(local_db.mysql_query('SELECT COUNT(*) FROM ticket_local.Halls WHERE VenueId=' + str(venue) + ';') == '2', 'only-two-request-halls-exist')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['error_type'] = type(error).__name__
        if isinstance(error, RuntimeError):
            report['reason'] = str(error)
    finally:
        local_db.verify_instance()
        ids = local_db.mysql_query('SELECT HallId FROM ticket_local.Halls WHERE VenueId=' + str(venue) + " AND CreatedBy='" + owner + "';").splitlines()
        if ids:
            in_ids = ','.join(str(int(value)) for value in ids)
            items = local_db.mysql_query('SELECT ItemID FROM ticket_local.HallSeatType WHERE HallId IN (' + in_ids + ');').splitlines()
            local_db.mysql_query('DELETE FROM ticket_local.SeatMap WHERE HallId IN (' + in_ids + '); DELETE FROM ticket_local.HallSeatType WHERE HallId IN (' + in_ids + '); DELETE FROM ticket_local.Halls WHERE HallId IN (' + in_ids + ") AND CreatedBy='" + owner + "';")
            if items:
                local_db.mysql_query('DELETE FROM ticket_local.Items WHERE ItemID IN (' + ','.join(str(int(value)) for value in items) + ');')
        local_db.mysql_query("DELETE FROM ticket_local.LocalHallSaveRequests WHERE Actor IN ('" + owner + "','" + owner + "x'); DELETE FROM ticket_local.Venues WHERE VenueID=" + str(venue) + " AND CreatedBy='" + owner + "';")
        report['cleanup_verified'] = count() == '0'
    report['checks'] = checks
    report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
    (local_db.RUNTIME / 'hall-atomic-test.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(report))
    return 0 if report['result'] == 'PASS' and report['cleanup_verified'] else 1


if __name__ == '__main__':
    raise SystemExit(main())
