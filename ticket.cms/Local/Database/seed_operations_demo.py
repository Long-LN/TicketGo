"""Idempotent, provenance-labelled operations demo; never repairs/resets an existing demo."""
import datetime
import json
import uuid

import local_db
from operations_testing import snapshot, working_digest, sql_value as value
from ticket_fixture import TicketFixture

KEY = str(uuid.uuid5(uuid.NAMESPACE_URL, 'ticket-local/DEC-A23/operations-demo/v1'))
NAME = 'DEMO-VAN-HANH-DEC-A23-V1'


def main():
    local_db.verify_instance()
    q = local_db.mysql_query
    actor = local_db.load_credentials()['admin_username']
    report = {'result': 'IN_PROGRESS', 'fixture_name': NAME, 'reused': False}
    target = local_db.RUNTIME / 'operations-demo.json'
    fixture = None

    def existing_rows():
        # Capture only existing primary keys/hashes in memory. No source/data backups.
        rows = {}
        for schema in ('ticket_local', 'cms_admin_local'):
            tables = q("SELECT TABLE_NAME FROM information_schema.TABLES WHERE TABLE_SCHEMA='" + schema + "' AND TABLE_TYPE='BASE TABLE'" + (" AND TABLE_NAME IN ('AdminFunctions','AdminUserFunctionRights','SchemaVersions')" if schema == 'cms_admin_local' else '') + ' ORDER BY TABLE_NAME;').splitlines()
            for table in tables:
                primary = q("SELECT COLUMN_NAME FROM information_schema.KEY_COLUMN_USAGE WHERE TABLE_SCHEMA='" + schema + "' AND TABLE_NAME='" + table + "' AND CONSTRAINT_NAME='PRIMARY' ORDER BY ORDINAL_POSITION;").splitlines()
                if not primary:
                    raise RuntimeError('Primary-key preservation gate unavailable; no demo created.')
                keys = [json.loads(line) for line in q('SELECT JSON_ARRAY(' + ','.join('`' + column + '`' for column in primary) + ') FROM `' + schema + '`.`' + table + '`;').splitlines()]
                predicate = '(' + ','.join('`' + column + '`' for column in primary) + ') IN (' + ','.join('(' + ','.join(value(item) for item in key) + ')' for key in keys) + ')' if keys else '0=1'
                rows[(schema, table)] = (predicate, snapshot(schema, table, predicate))
        return rows

    try:
        count = q('SELECT COUNT(*) FROM ticket_local.LocalTicketFixtures WHERE FixtureKey=' + value(KEY) + ' OR FixtureName=' + value(NAME) + ';')
        if count != '0':
            if count != '1' or q('SELECT COUNT(*) FROM ticket_local.LocalTicketFixtures WHERE FixtureKey=' + value(KEY) + ' AND FixtureName=' + value(NAME) + ' AND CreatedBy=' + value(actor) + ';') != '1':
                raise RuntimeError('Demo identity collision; existing data retained unchanged.')
            before = working_digest()
            report['reused'] = True
        else:
            before = existing_rows()
            fixture = TicketFixture(fixture_key=KEY, fixture_name=NAME)
            report['fixture_run'] = fixture.run
            target.write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
            fixture.create()
        key = value(KEY)
        counts = json.loads(q("SELECT JSON_OBJECT('orders',(SELECT COUNT(*) FROM ticket_local.LocalOrders WHERE FixtureKey=" + key + "),'tickets',(SELECT COUNT(*) FROM ticket_local.LocalTickets t JOIN ticket_local.LocalOrders o ON o.OrderID=t.OrderID WHERE o.FixtureKey=" + key + "),'holds',(SELECT COUNT(*) FROM ticket_local.LocalSeatHolds WHERE FixtureKey=" + key + '));'))
        graph = q('SELECT DISTINCT o.CustomerID,s.ShowID,s.HallId,h.VenueId FROM ticket_local.LocalOrders o JOIN ticket_local.ShowSchedules s ON s.ScheduleId=o.ScheduleId JOIN ticket_local.Halls h ON h.HallId=s.HallId WHERE o.FixtureKey=' + key + ';').splitlines()
        if counts != {'orders': 5, 'tickets': 4, 'holds': 2} or len(graph) != 1:
            raise RuntimeError('Existing demo is incomplete/changed; no reset or automatic repair performed.')
        customer, show, hall, venue = map(int, graph[0].split('\t'))
        orders = [int(row) for row in q('SELECT OrderID FROM ticket_local.LocalOrders WHERE FixtureKey=' + key + ' ORDER BY OrderID;').splitlines()]
        schedules = [int(row) for row in q('SELECT DISTINCT ScheduleId FROM ticket_local.ShowSchedules WHERE ShowID=' + str(show) + ' AND HallId=' + str(hall) + ' AND CreatedBy=' + value(actor) + ' ORDER BY ScheduleId;').splitlines()]
        if len(schedules) != 3 or q('SELECT COUNT(*) FROM ticket_local.LocalOrders WHERE FixtureKey=' + key + ' AND (CreatedBy<>' + value(actor) + ' OR CustomerID<>' + str(customer) + ');') != '0':
            raise RuntimeError('Demo graph ownership changed; retained for review.')
        if report['reused']:
            report['rerun_read_only'] = before == working_digest()
            preserved = report['rerun_read_only']
        else:
            preserved = all(digest == snapshot(schema, table, predicate) for (schema, table), (predicate, digest) in before.items())
            report['preexisting_rows_and_rights_preserved'] = preserved
        if not preserved:
            raise RuntimeError('Existing rows preservation gate failed.')
        report.update({'result': 'PASS', 'counts': counts, 'ids': {'venue': venue, 'hall': hall, 'show': show, 'schedules': schedules, 'customer': customer, 'orders': orders}, 'urls': {'cms': 'http://localhost:5610/Ticket/TicketManager', 'customer': 'http://localhost:5610/User/UserManager_Info?userId=' + str(customer), 'order': 'http://localhost:5610/Ticket/TicketDetail?orderId=' + str(orders[0])}, 'scope': 'Labelled local fixture; no checkout, gateway, check-in mutation or financial workers'})
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
        if fixture is not None:
            try:
                report['owned_cleanup'] = fixture.cleanup()
            except Exception as cleanup_error:
                report['cleanup_error'] = str(cleanup_error) if isinstance(cleanup_error, RuntimeError) else type(cleanup_error).__name__
    report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
    target.write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
    if report['result'] == 'PASS' and not report['reused']:
        (local_db.RUNTIME / 'operations-demo-created.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(report))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
