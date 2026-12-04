"""ForSale regression checks on run-owned rows in one rolled-back transaction."""

import datetime
import json
import urllib.request
import uuid

import local_db


def main():
    local_db.verify_instance()
    owner = 'sale-test-' + uuid.uuid4().hex
    sql = [f"USE ticket_local; START TRANSACTION; SET @owner='{owner}';",
           "INSERT INTO Venues(VenueName,VenueAddr,Status,CreatedBy) VALUES(@owner,'local test','ACTIVE',@owner); SET @venue=LAST_INSERT_ID();",
           "INSERT INTO Halls(VenueId,HallName,Status,CreatedBy) VALUES(@venue,@owner,'UNUSED',@owner); SET @hall=LAST_INSERT_ID();",
           "INSERT INTO Shows(ShowCode,ShowName,Status,CreatedBy) VALUES(@owner,@owner,'READY',@owner); SET @show=LAST_INSERT_ID();",
           "INSERT INTO ShowSchedules(ShowID,HallId,StartTime,EndTime,OpenSaleTime,CloseSaleTime,Duration,Status,CreatedBy) VALUES(@show,@hall,NOW()+INTERVAL 2 DAY,NOW()+INTERVAL 2 DAY+INTERVAL 1 HOUR,NOW()-INTERVAL 1 DAY,NOW()+INTERVAL 1 DAY,60,'OPEN_SALE',@owner); SET @schedule=LAST_INSERT_ID();"]
    expected = {}

    def case(label, code, *, procedure='SP_GetScheduleDetailForSale', identifier='@schedule'):
        expected[label] = code
        sql.append(f"SELECT 'BEGIN_CASE|{label}'; CALL {procedure}({identifier},@code,@message); SELECT CONCAT('END_CASE|{label}|',@code);")

    for status in ('READY', 'OPEN_SALE', 'PAUSED', 'SOLD_OUT', 'CLOSE_SALE', 'RUNNING', 'ENDED', 'CANCELED', 'DRAFT'):
        sql.append(f"UPDATE ShowSchedules SET Status='{status}' WHERE ScheduleId=@schedule AND CreatedBy=@owner;")
        case('sale-' + status, 1 if status in ('OPEN_SALE', 'PAUSED') else -2)
        case('normal-' + status, 1, procedure='SP_GetScheduleDetail')
    sql.append("UPDATE ShowSchedules SET Status='OPEN_SALE' WHERE ScheduleId=@schedule AND CreatedBy=@owner;")
    for table, key, identifier, field, values, restored in (
        ('Shows', 'ShowID', '@show', 'Status', ("'DRAFT'", "'CLOSED'"), "'READY'"),
        ('Shows', 'ShowID', '@show', 'IsDeleted', ('1',), '0'),
        ('Halls', 'HallId', '@hall', 'Status', ("'CLOSED'",), "'UNUSED'"),
        ('Halls', 'HallId', '@hall', 'IsDeleted', ('1',), '0'),
        ('Venues', 'VenueID', '@venue', 'Status', ("'INACTIVE'", "'PAUSED'"), "'ACTIVE'"),
        ('Venues', 'VenueID', '@venue', 'IsDeleted', ('1',), '0'),
    ):
        for value in values:
            sql.append(f'UPDATE {table} SET {field}={value} WHERE {key}={identifier} AND CreatedBy=@owner;')
            case(f'{table}-{field}-{value.strip(chr(39))}', -2)
        sql.append(f'UPDATE {table} SET {field}={restored} WHERE {key}={identifier} AND CreatedBy=@owner;')
    sql.append('UPDATE ShowSchedules SET IsDeleted=1 WHERE ScheduleId=@schedule AND CreatedBy=@owner;')
    case('deleted-schedule', -1)
    for identifier in ('NULL', '0', '-1'):
        case('invalid-' + identifier, -1, identifier=identifier)
    sql.append('ROLLBACK;')
    # Only read procedures are called: no internal COMMIT can escape this transaction.
    output = local_db.mysql_query('\n'.join(sql))
    received = {}
    active = None
    row_count = 0
    for line in output.splitlines():
        if line.startswith('BEGIN_CASE|'):
            active = line.split('|')[1]
            row_count = 0
        elif line.startswith('END_CASE|'):
            _, label, code = line.split('|')
            if label != active:
                raise RuntimeError('Case boundaries differ.')
            received[label] = int(code)
            if row_count != (1 if expected[label] == 1 else 0):
                received[label] = 'unexpected result rows'
            active = None
        elif active is not None:
            row_count += 1
    failed = [label for label, code in expected.items() if received.get(label) != code]
    remaining = local_db.mysql_query(f"SELECT (SELECT COUNT(*) FROM ticket_local.Venues WHERE CreatedBy='{owner}')+(SELECT COUNT(*) FROM ticket_local.Halls WHERE CreatedBy='{owner}')+(SELECT COUNT(*) FROM ticket_local.Shows WHERE CreatedBy='{owner}')+(SELECT COUNT(*) FROM ticket_local.ShowSchedules WHERE CreatedBy='{owner}');")
    if remaining != '0':
        raise RuntimeError('Run-owned fixture rollback was not verified.')
    if failed:
        print(json.dumps({'result': 'FAIL', 'failed_cases': failed, 'fixture_rollback_verified': True}))
        raise SystemExit(1)

    opener = urllib.request.build_opener(urllib.request.ProxyHandler({}))
    # Existing schedules are read only. Test both the real DAO/service and direct SP.
    data = local_db.mysql_query("SELECT JSON_OBJECT('id',s.ScheduleId,'allowed',s.Status IN ('OPEN_SALE','PAUSED') AND sh.Status='READY' AND NOT sh.IsDeleted AND NOT h.IsDeleted AND h.Status<>'CLOSED' AND NOT v.IsDeleted AND v.Status='ACTIVE') FROM ticket_local.ShowSchedules s JOIN ticket_local.Shows sh ON sh.ShowID=s.ShowID JOIN ticket_local.Halls h ON h.HallId=s.HallId JOIN ticket_local.Venues v ON v.VenueID=h.VenueId WHERE NOT s.IsDeleted ORDER BY s.ScheduleId LIMIT 10;")
    api_cases = [{'id': 0, 'allowed': False}] + [json.loads(line) for line in data.splitlines() if line]
    for item in api_cases:
        with opener.open('http://127.0.0.1:5614/apis-home/v1.0/GetScheduleDetailForSale?ScheduleId=' + str(item['id']), timeout=10) as response:
            body = json.load(response)
        expected_code = 1 if item['allowed'] else (-1 if item['id'] == 0 else -2)
        if body.get('ResponseCode') != expected_code or (not item['allowed'] and body.get('Data') is not None):
            raise RuntimeError('ForSale API status/data differs from expected DB visibility.')
        if item['allowed'] and (body.get('Data') or {}).get('ScheduleId') != item['id']:
            raise RuntimeError('ForSale API returned another schedule.')
    report = {'result': 'PASS', 'sp_cases': len(expected), 'api_cases': len(api_cases),
              'fixture_owner': owner, 'fixture_rollback_verified': True,
              'user_rows_mutated': False,
              'completed_at': datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()}
    (local_db.RUNTIME / 'for-sale-test.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(report))


if __name__ == '__main__':
    main()
