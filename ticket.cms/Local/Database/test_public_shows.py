"""Home/detail visibility checks using transaction-owned fixtures and a fixed DB clock."""

import datetime
import json
import uuid
import urllib.request

import local_db


def main():
    local_db.verify_instance()
    owner = 'home-test-' + uuid.uuid4().hex
    columns = local_db.mysql_query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='LocalPublicShowRows' ORDER BY ORDINAL_POSITION;").splitlines()
    sql = [f"USE ticket_local; SET timestamp=2000000000; START TRANSACTION; SET @owner='{owner}';",
           "INSERT INTO Venues(VenueName,VenueAddr,Status,CreatedBy) VALUES(@owner,'local fixture','ACTIVE',@owner); SET @venue=LAST_INSERT_ID();",
           "INSERT INTO Halls(VenueId,HallName,Status,CreatedBy) VALUES(@venue,@owner,'UNUSED',@owner); SET @hall=LAST_INSERT_ID();",
           "INSERT INTO Shows(ShowCode,ShowName,Status,CreatedBy) VALUES(@owner,@owner,'READY',@owner); SET @show=LAST_INSERT_ID();",
           "INSERT INTO ShowCategories(CategoryName) VALUES(@owner); SET @category=LAST_INSERT_ID();",
           "INSERT INTO ShowCategoryMapping(ShowID,CategoryID) VALUES(@show,@category);",
           "INSERT INTO Items(ItemCode,ItemName) VALUES(@owner,@owner); SET @item=LAST_INSERT_ID();"]
    expected = {}

    def home(label, count=1, limit='50', nearest=None, price=None):
        expected[label] = {'count': count, 'nearest': nearest, 'price': price}
        sql.append(f"SELECT 'BEGIN_CASE|{label}'; CALL SP_B2C_GetHomeShows({limit},@category); SELECT 'END_CASE|{label}';")

    home('no-schedules', 0)
    sql.append("INSERT INTO ShowSchedules(ShowID,HallId,StartTime,EndTime,OpenSaleTime,CloseSaleTime,Duration,Status,CreatedBy) VALUES(@show,@hall,NOW()-INTERVAL 1 HOUR,NOW()+INTERVAL 1 HOUR,NOW()-INTERVAL 3 HOUR,NOW()-INTERVAL 2 HOUR,120,'RUNNING',@owner); SET @running=LAST_INSERT_ID(); INSERT INTO SchedulePrices(ScheduleId,ItemID,Price) VALUES(@running,@item,500);")
    home('running-visible', nearest='running', price=500)
    sql.append("INSERT INTO ShowSchedules(ShowID,HallId,StartTime,EndTime,OpenSaleTime,CloseSaleTime,Duration,Status,CreatedBy) VALUES(@show,@hall,NOW()+INTERVAL 1 DAY,NOW()+INTERVAL 1 DAY+INTERVAL 1 HOUR,NOW()-INTERVAL 1 HOUR,NOW()+INTERVAL 1 HOUR,60,'OPEN_SALE',@owner); SET @future=LAST_INSERT_ID(); INSERT INTO SchedulePrices(ScheduleId,ItemID,Price) VALUES(@future,@item,700);")
    home('running-and-future', nearest='running', price=500)
    for state in ('READY', 'OPEN_SALE', 'PAUSED', 'SOLD_OUT', 'CLOSE_SALE', 'RUNNING'):
        sql.append(f"UPDATE ShowSchedules SET Status='{state}' WHERE ScheduleId=@running AND CreatedBy=@owner;")
        home('active-' + state, nearest='running', price=500)
    for state in ('ENDED', 'CANCELED'):
        sql.append(f"UPDATE ShowSchedules SET Status='{state}' WHERE ScheduleId=@running AND CreatedBy=@owner;")
        home('exclude-' + state, nearest='future', price=700)
    sql.append("UPDATE ShowSchedules SET Status='RUNNING',EndTime=NOW() WHERE ScheduleId=@running AND CreatedBy=@owner;")
    home('end-exactly-now-excluded', nearest='future', price=700)
    sql.append("UPDATE ShowSchedules SET EndTime=NOW()-INTERVAL 1 SECOND WHERE ScheduleId=@running AND CreatedBy=@owner;")
    home('expired-stale-state-excluded', nearest='future', price=700)
    sql.append("UPDATE ShowSchedules SET EndTime=NOW()+INTERVAL 1 SECOND WHERE ScheduleId=@running AND CreatedBy=@owner;")
    home('end-one-second-later-included', nearest='running', price=500)
    sql.append("UPDATE ShowSchedules SET StartTime=NOW(),CloseSaleTime=NOW(),EndTime=NOW()+INTERVAL 1 HOUR WHERE ScheduleId=@running AND CreatedBy=@owner;")
    home('start-exactly-now-included', nearest='running', price=500)
    for table, key, ident, field, value, restored in (
        ('Shows', 'ShowID', '@show', 'Status', "'DRAFT'", "'READY'"),
        ('Shows', 'ShowID', '@show', 'Status', "'CLOSED'", "'READY'"),
        ('Shows', 'ShowID', '@show', 'IsDeleted', '1', '0'),
        ('Halls', 'HallId', '@hall', 'Status', "'CLOSED'", "'UNUSED'"),
        ('Halls', 'HallId', '@hall', 'IsDeleted', '1', '0'),
        ('Venues', 'VenueID', '@venue', 'Status', "'PAUSED'", "'ACTIVE'"),
        ('Venues', 'VenueID', '@venue', 'IsDeleted', '1', '0'),
    ):
        sql.append(f'UPDATE {table} SET {field}={value} WHERE {key}={ident} AND CreatedBy=@owner;')
        home(f'{table}-{field}-{value.strip(chr(39))}', 0)
        sql.append(f'UPDATE {table} SET {field}={restored} WHERE {key}={ident} AND CreatedBy=@owner;')
    sql.append("UPDATE ShowSchedules SET Status='ENDED' WHERE ShowID=@show AND CreatedBy=@owner;")
    home('all-ended', 0)
    sql.append("UPDATE ShowSchedules SET Status='CANCELED' WHERE ShowID=@show AND CreatedBy=@owner;")
    home('all-canceled', 0)
    sql.append("UPDATE ShowSchedules SET Status='OPEN_SALE' WHERE ScheduleId=@future AND CreatedBy=@owner;")
    home('one-valid-after-terminal', nearest='future', price=700)
    # Compare both procedure result shapes with the same underlying nearest/price.
    expected['detail-consistent'] = {'count': 2, 'nearest': 'future', 'price': 700, 'detail': True}
    sql.append("SELECT 'BEGIN_CASE|detail-consistent'; CALL SP_B2C_GetShowDetail(@show,@code,@message); SELECT 'END_CASE|detail-consistent';")
    # Additional owned shows exercise limit/default/max without touching existing shows.
    for index in range(54):
        sql.append(f"INSERT INTO Shows(ShowCode,ShowName,Status,CreatedBy) VALUES(CONCAT(@owner,'-{index}'),@owner,'READY',@owner); SET @extra=LAST_INSERT_ID(); INSERT INTO ShowCategoryMapping(ShowID,CategoryID) VALUES(@extra,@category); INSERT INTO ShowSchedules(ShowID,HallId,StartTime,EndTime,OpenSaleTime,CloseSaleTime,Duration,Status,CreatedBy) VALUES(@extra,@hall,NOW()+INTERVAL 1 DAY,NOW()+INTERVAL 1 DAY+INTERVAL 1 HOUR,NOW()-INTERVAL 1 HOUR,NOW()+INTERVAL 1 HOUR,60,'READY',@owner);")
    home('max-50', 50, limit='999')
    home('default-10', 10, limit='NULL')
    home('min-1', 1, limit='0')
    sql.append("SELECT CONCAT('OWNED_IDS|',@running,'|',@future); ROLLBACK;")
    output = local_db.mysql_query('\n'.join(sql))
    actual = {}
    active = None
    ids = {}
    for line in output.splitlines():
        if line.startswith('BEGIN_CASE|'):
            active = line.split('|')[1]
            actual[active] = []
        elif line.startswith('END_CASE|'):
            active = None
        elif line.startswith('OWNED_IDS|'):
            _, ids['running'], ids['future'] = line.split('|')
        elif active:
            actual[active].append(line.split('\t'))
    failed = []
    for label, wanted in expected.items():
        result = actual.get(label, [])
        if len(result) != wanted['count']:
            failed.append(label + ':count')
            continue
        if wanted['nearest']:
            row = dict(zip(columns, result[0]))
            if row['NearestScheduleId'] != ids[wanted['nearest']] or float(row['MinPrice']) != wanted['price']:
                failed.append(label + ':nearest/price')
            if wanted.get('detail') and result[1][0] != ids[wanted['nearest']]:
                failed.append(label + ':detail-schedule')
    remaining = local_db.mysql_query(f"SELECT (SELECT COUNT(*) FROM ticket_local.Shows WHERE CreatedBy='{owner}')+(SELECT COUNT(*) FROM ticket_local.ShowSchedules WHERE CreatedBy='{owner}')+(SELECT COUNT(*) FROM ticket_local.ShowCategories WHERE CategoryName='{owner}')+(SELECT COUNT(*) FROM ticket_local.Items WHERE ItemCode='{owner}')+(SELECT COUNT(*) FROM ticket_local.Venues WHERE CreatedBy='{owner}');")
    if remaining != '0' or failed:
        print(json.dumps({'result': 'FAIL', 'failed_cases': failed, 'fixture_rollback_verified': remaining == '0'}))
        raise SystemExit(1)
    opener = urllib.request.build_opener(urllib.request.ProxyHandler({}))
    request = urllib.request.Request('http://127.0.0.1:5614/apis-home/v1.0/GetHomeShows', data=b'{"Limit":50}', headers={'Content-Type': 'application/json'})
    with opener.open(request, timeout=10) as response:
        body = json.load(response)
    current = local_db.mysql_query("SELECT JSON_OBJECT('id',sh.ShowID,'nearest',sh.NearestScheduleId,'price',sh.MinPrice) FROM ticket_local.LocalPublicShowRows sh WHERE sh.Status='READY' AND NOT sh.IsDeleted AND sh.NearestScheduleId IS NOT NULL ORDER BY sh.NearestScheduleTime,sh.ShowID LIMIT 50;")
    wanted = [json.loads(line) for line in current.splitlines() if line]
    received = [{'id': item['ShowID'], 'nearest': item['NearestScheduleId'], 'price': item['MinPrice']} for item in body.get('Data') or []]
    if body.get('ResponseCode') != 1 or received != wanted:
        raise RuntimeError('Home API IDs/nearest/price differ from current public visibility.')
    report = {'result': 'PASS', 'sp_cases': len(expected), 'api_cases': 1,
              'fixture_owner': owner, 'fixture_rollback_verified': True, 'user_rows_mutated': False,
              'completed_at': datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()}
    (local_db.RUNTIME / 'public-show-test.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(report))


if __name__ == '__main__':
    main()
