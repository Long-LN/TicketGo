"""M7 cross-module acceptance on one UUID graph; no remote or financial flow."""
import json
import subprocess
import urllib.request

import local_db
from ticket_fixture import TicketFixture
from operations_testing import snapshot, sql_value as value


def main():
    fixture = TicketFixture()
    q, run, admin = fixture.q, fixture.run, fixture.admin
    report = {'result': 'IN_PROGRESS', 'fixture_run': run, 'checks': []}

    def check(condition, label):
        if not condition:
            raise RuntimeError(label)
        report['checks'].append(label)

    try:
        fixture.create()
        first, second, zero = fixture.schedule_ids
        ids = {'venue': fixture.venue, 'hall': fixture.hall, 'show': fixture.show, 'schedule': first, 'customer': fixture.customer, 'order': fixture.paid_order, 'ticket': fixture.good_ticket}
        check(q('SELECT COUNT(*) FROM ticket_local.LocalOrders o JOIN ticket_local.LocalCustomers c ON c.UserId=o.CustomerID JOIN ticket_local.ShowSchedules s ON s.ScheduleId=o.ScheduleId JOIN ticket_local.Shows sh ON sh.ShowID=s.ShowID JOIN ticket_local.Halls h ON h.HallId=s.HallId JOIN ticket_local.Venues v ON v.VenueID=h.VenueId WHERE o.FixtureKey=' + value(fixture.fixture_key) + ' AND c.UserId=' + str(fixture.customer) + ' AND sh.ShowID=' + str(fixture.show) + ' AND h.HallId=' + str(fixture.hall) + ' AND v.VenueID=' + str(fixture.venue) + ';') == '5', 'All five orders join the same customer/show/hall/venue graph')
        hall_before = {table: snapshot('ticket_local', table, 'HallId=' + str(fixture.hall)) for table in ('SeatMap', 'HallSeatType')}
        config_before = {table: snapshot('ticket_local', table, 'ScheduleId=' + str(first)) for table in ('LocalScheduleSnapshots', 'LocalScheduleSeatSnapshots', 'LocalScheduleTypeSnapshots', 'SchedulePrices', 'ShowSeats')}
        order_before = snapshot('ticket_local', 'LocalOrders', 'FixtureKey=' + value(fixture.fixture_key))
        admin.open_page('Venue/VenueManager')
        check(fixture.post('Venue/Update', {'VenueID': fixture.venue, 'VenueName': run, 'VenueAddr': 'Local journey address', 'Status': 'ACTIVE'}).get('ResponseCode') == 1, 'Venue metadata remains editable with active schedules')
        check(fixture.post('Venue/Update', {'VenueID': fixture.venue, 'VenueName': run, 'VenueAddr': 'Local journey address', 'Status': 'PAUSED'}).get('ResponseCode', 0) < 0, 'Future schedule blocks venue pause atomically')
        check(fixture.post('Venue/Delete', {'VenueID': fixture.venue}).get('ResponseCode', 0) < 0, 'Venue containing hall cannot be deleted')
        admin.open_page('SystemManage/HallManage')
        check(fixture.post('SystemManage/HallManage_Delete', {'HallId': fixture.hall}).get('ResponseCode', 0) < 0, 'Used hall cannot be deleted')
        admin.open_page('Show/ShowManager')
        check(fixture.post('Show/DeleteShow', {'ShowID': fixture.show}).get('ResponseCode', 0) < 0, 'Used show cannot be deleted')
        check(fixture.post('Show/ChangeStatus', {'ShowID': fixture.show, 'Status': 'CLOSED'}).get('ResponseCode', 0) < 0, 'Future performance blocks show closure')
        admin.open_page('Schedule/ScheduleManager')
        item = int(q('SELECT ItemID FROM ticket_local.LocalScheduleTypeSnapshots WHERE ScheduleId=' + str(first) + " AND SeatTypeName='VIP';"))
        check(fixture.post('Schedule/SaveDataScheduleStep2', {'ScheduleId': first, 'ListItems[0].ItemID': item, 'ListItems[0].Price': 1}).get('ResponseCode', 0) < 0, 'Actual orders block repricing')
        check(fixture.post('Schedule/DeleteSchedule', {'ScheduleId': first}).get('ResponseCode', 0) < 0, 'Actual orders block schedule soft delete')
        check(fixture.post('Schedule/ChangeStatus', {'ScheduleID': first, 'Status': 'CANCELED', 'CancelReason': run}).get('ResponseCode', 0) < 0, 'Actual orders block schedule cancellation')
        for index, label in ((0, 'sold'), (1, 'checked'), (2, 'revoked'), (3, 'held')):
            check(fixture.post('Schedule/LockSeats', {'ScheduleId': first, 'SeatIdsJson': json.dumps([fixture.seats[first][index][1]]), 'LockReason': run}).get('ResponseCode', 0) < 0, 'Actual ' + label + ' seat cannot be blocked')
        request = urllib.request.Request('http://localhost:5614/apis-home/v1.0/GetHomeShows?operations=' + run, data=b'{"Limit":50,"CategoryID":1}', headers={'Content-Type': 'application/json'})
        with urllib.request.build_opener(urllib.request.ProxyHandler({})).open(request, timeout=20) as response:
            public = json.load(response)
        check(public.get('ResponseCode') == 1 and fixture.show in [show['ShowID'] for show in public.get('Data') or []], 'The same READY show with active schedule appears in public local read')
        child = subprocess.run(['node', str(local_db.ROOT.parent / 'Browser/operations-browser.cjs'), 'operations', run, json.dumps(ids)], capture_output=True, text=True, encoding='utf-8', timeout=240, creationflags=subprocess.CREATE_NO_WINDOW)
        report['browser'] = json.loads(child.stdout.strip().splitlines()[-1]) if child.stdout.strip() else {'result': 'FAIL', 'failed_check': 'No browser summary'}
        check(child.returncode == 0 and report['browser'].get('result') == 'PASS', 'Real Chrome six-module journey with actual stock and history passes')
        check(q('SELECT Notes,ModifiedBy FROM ticket_local.ShowSchedules WHERE ScheduleId=' + str(first) + ';') == run + '-journey\t' + fixture.actor, 'Browser schedule metadata persisted with canonical actor')
        check(all(before == snapshot('ticket_local', table, 'HallId=' + str(fixture.hall)) for table, before in hall_before.items()), 'Hall metadata preserves all seat geometry and types')
        check(all(before == snapshot('ticket_local', table, 'ScheduleId=' + str(first)) for table, before in config_before.items()), 'Browser metadata and rejected actions preserve immutable snapshots, prices and stock')
        check(order_before == snapshot('ticket_local', 'LocalOrders', 'FixtureKey=' + value(fixture.fixture_key)), 'Whole cross-module journey preserves all order financial snapshots/statuses')
        status, _, workbook = admin.request(5610, 'Ticket/TicketExportExcel?keyword=' + run)
        check(status == 200 and workbook[:2] == b'PK', 'The shared graph can be exported through CMS')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        try:
            report.update(fixture.cleanup())
            if not all(report.get(key) for key in ('existing_data_and_rights_preserved', 'existing_audit_preserved', 'fixtures_cleaned', 'ticket_fixtures_cleaned')):
                report['result'] = 'FAIL'
        except Exception as error:
            report['result'] = 'FAIL'
            report['cleanup_error'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
        report['requests'] = admin.requests + fixture.extra_requests + 1
        encoded = json.dumps(report, indent=2) + '\n'
        for name in ('operations-journey.json', 'operations-journey-' + run + '.json'):
            (local_db.RUNTIME / name).write_text(encoded, encoding='utf-8')
        print(json.dumps({key: val for key, val in report.items() if key != 'checks'} | {'checks': len(report['checks'])}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
