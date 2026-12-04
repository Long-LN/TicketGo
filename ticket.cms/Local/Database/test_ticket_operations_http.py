"""Owned local M6 CMS/API/browser acceptance; no checkout, payment or check-in writes."""
import io
import json
import secrets
import subprocess
import urllib.parse
import zipfile
import xml.etree.ElementTree as ET

import local_db
from content_acceptance import CmsSession
from operations_testing import snapshot, sql_value as value
from ticket_fixture import TicketFixture


def main():
    fixture = TicketFixture()
    q, admin, run = fixture.q, fixture.admin, fixture.run
    staff = CmsSession()
    report = {'result': 'IN_PROGRESS', 'fixture_run': run, 'checks': []}

    def check(condition, label):
        if not condition:
            raise RuntimeError(label)
        report['checks'].append(label)

    def api(action, fields):
        status, result = fixture.api(action, fields)
        check(status == 200 and result.get('ResponseCode') == 1, 'API read succeeds: ' + action + ' (HTTP ' + str(status) + ', code ' + str(result.get('ResponseCode')) + ', fields ' + ','.join(result.get('errors', {})) + ')')
        return result['Data']

    def listing(**changes):
        fields = {'Keyword': run, 'CustomerType': '', 'OrderStatus': '', 'TransactionStatus': '', 'PageIndex': 1, 'PageSize': 2}
        fields.update(changes)
        return api('GetListTicket', fields)

    def grant(read=True, update=False):
        fields = {'UserId': fixture.staff_id}
        if read:
            fields.update({'ListAddGrant[0].FunctionId': 54, 'ListAddGrant[0].IsGrant': 'true', 'ListAddGrant[0].IsUpdate': str(update).lower()})
        check(fixture.post('Home/SaveGrantUser', fields).get('ResponseCode') == 1, 'Change only owned staff ticket grants')

    def gate(ticket_id, schedule_id):
        # Same SP/opaque payload as existing gate; never call a check-in mutation.
        return int(q('USE ticket_local; SET @c=NULL,@m=NULL; CALL SP_GateWeb_ValidateTicketQR((SELECT QRCodeHash FROM LocalTickets WHERE TicketID=' + str(ticket_id) + '),' + str(schedule_id) + ',@c,@m); SELECT @c;').splitlines()[-1])

    try:
        check(fixture.api('GetListTicket', {}, actor=False)[0] == 401, 'Anonymous ticket API denied')
        check(CmsSession().request(5610, 'Ticket/TicketManager')[1] == '/Account/FormLogin', 'Anonymous ticket CMS denied')
        fixture.create()
        first, second, zero = fixture.schedule_ids
        predicate = 'FixtureKey=' + value(fixture.fixture_key)
        edge_day = q("SELECT DATE_FORMAT(CURDATE()-INTERVAL 1 DAY,'%Y-%m-%d');")
        edge_stamp = edge_day + ' 23:59:59.999999'
        q('UPDATE ticket_local.LocalOrders SET CreatedAt=' + value(edge_stamp) + ' WHERE ' + predicate + '; UPDATE ticket_local.LocalCustomers SET CreateAt=' + value(edge_stamp) + ' WHERE UserId=' + str(fixture.customer) + ' AND CreatedBy=' + value(fixture.actor) + ';')
        filtered = admin.request(5610, 'Ticket/TicketGetList?' + urllib.parse.urlencode({'keyword': run, 'fromDate': edge_day, 'toDate': edge_day}))[2]
        check(all((run + suffix).encode() in filtered for suffix in ('-paid', '-pending', '-canceled', '-refunded', '-paid2')), 'CMS date filter includes all orders at final fractional second')
        filtered_customer = admin.request(5610, 'User/UserManager_Partial?' + urllib.parse.urlencode({'keyword': run, 'fromDate': edge_day, 'toDate': edge_day}))[2]
        check(('data-user-id="' + str(fixture.customer) + '"').encode() in filtered_customer, 'CMS customer date filter includes final fractional second')
        admin.open_page('Ticket/TicketManager')
        financial = snapshot('ticket_local', 'LocalOrders', predicate)
        stock = snapshot('ticket_local', 'ShowSeats', 'ScheduleId IN (' + ','.join(map(str, fixture.schedule_ids)) + ')')
        data = listing()
        check(data['TotalRecords'] == 5 and len(data['Tickets']) == 2, 'List totals and pagination use actual five orders')
        check(listing(PageIndex=3)['TotalRecords'] == 5 and len(listing(PageIndex=3)['Tickets']) == 1, 'Last page has one order')
        check(listing(PageIndex=9)['TotalRecords'] == 5 and not listing(PageIndex=9)['Tickets'], 'Empty page retains actual filtered total')
        for changes, expected in (({'OrderStatus': 'PAID'}, 2), ({'TransactionStatus': 'REFUNDED'}, 1), ({'ScheduleId': first}, 4), ({'ScheduleId': second}, 1), ({'CustomerType': 'B2B'}, 0)):
            check(listing(**changes)['TotalRecords'] == expected, 'Filter total agrees: ' + next(iter(changes)))
        detail = api('GetDetailTicket', {'OrderId': fixture.paid_order})
        seats = detail['SeatHistories']
        check(detail['TicketInfo']['OrderId'] == fixture.paid_order and len(seats) == 3, 'Two detail result sets map actual order and three seats')
        check(sum(bool(seat['CanRevoke']) for seat in seats) == 1 and {seat['TicketStatus'] for seat in seats} == {'VALID', 'REVOKED'}, 'Detail distinguishes valid, checked and revoked tickets')
        check(gate(fixture.good_ticket, first) == 1 and gate(fixture.checked_ticket, first) == -2 and gate(fixture.revoked_ticket, first) == -4 and gate(fixture.good_ticket, second) == -3, 'Existing gate contract accepts exact QR and rejects checked/revoked/wrong schedule')
        for route in ('TicketGetList?fromDate=bad', 'TicketExportExcel?fromDate=bad', 'TicketGetList?fromDate=04/11/2026&toDate=03/11/2026'):
            check(admin.request(5610, 'Ticket/' + route)[0] == 400, 'Invalid date filter rejected: ' + route.split('?')[0])
        check(admin.request(5610, 'Ticket/TicketDetail?orderId=9223372036854775807')[1] == '/Ticket/TicketManager', 'Missing order redirects honestly')
        check(admin.request(5610, 'Ticket/RevokeTicketLocal', {'TicketId': fixture.good_ticket, 'Reason': run}, csrf=False)[0] == 400, 'Operational revoke requires CSRF')
        check(fixture.post('Ticket/RevokeTicketLocal', {'TicketId': fixture.good_ticket, 'Reason': ' '}).get('ResponseCode', 0) < 0, 'Operational revoke requires reason at server')
        check(fixture.post('Ticket/RevokeTicketLocal', {'TicketId': fixture.checked_ticket, 'Reason': run}).get('ResponseCode', 0) < 0, 'Checked-in ticket cannot be revoked at server')
        for route in ('TicketCancel', 'TicketRefundFailed'):
            check(fixture.post('Ticket/' + route, {'orderId': fixture.paid_order, 'reason': run}).get('ResponseCode', 0) < 0, 'Local financial mutation is blocked: ' + route)
        for action in ('CancelTicket', 'RefundFailedTicket'):
            check(fixture.api(action, {'OrderId': fixture.paid_order, 'Reason': run})[0] == 403, 'Financial API is not granted: ' + action)
        summary = api('GetUserById', {'UserId': fixture.customer})
        report['customer_history_totals'] = {'orders': summary.get('OrderSummary', {}).get('TotalOrders'), 'spent': summary.get('OrderSummary', {}).get('TotalSpent'), 'recent_count': len(summary.get('RecentOrders', []))}
        check(summary['OrderSummary']['TotalOrders'] == 5 and summary['OrderSummary']['TotalSpent'] == 400000 and len(summary['RecentOrders']) == 5, 'Customer profile totals and recent history read actual orders')
        history = api('GetUserOrderHistory', {'UserId': fixture.customer, 'PageIndex': 1, 'PageSize': 2})
        check(history['TotalRecords'] == 5 and len(history['Orders']) == 2, 'Customer order history has independent actual pagination')
        sales = api('GetScheduleList', {'ShowId': fixture.show, 'PageIndex': 1, 'PageSize': 1})
        check(sales['TotalRecords'] == 3 and sales['SalesSummary']['TotalSoldSeats'] == 3 and sales['SalesSummary']['TotalSaleableSeats'] == 8 and sales['SalesSummary']['FillRate'] == 37.5, 'Filtered weighted fill rate is 3/8 across all pages')
        check(api('GetScheduleList', {'ShowId': fixture.show, 'PageIndex': 9, 'PageSize': 1})['SalesSummary'] == sales['SalesSummary'], 'Weighted summary survives empty page')
        check(fixture.post('Schedule/LockSeats', {'ScheduleId': first, 'SeatIdsJson': json.dumps([fixture.seats[first][0][1], fixture.seats[first][6][1]]), 'LockReason': run}).get('ResponseCode', 0) < 0, 'Mixed sold/free lock batch rejects atomically')
        check(stock == snapshot('ticket_local', 'ShowSeats', 'ScheduleId IN (' + ','.join(map(str, fixture.schedule_ids)) + ')'), 'Rejected lock leaves sold, held, checked and revoked stock unchanged')
        admin.open_page('Home/ManagerUser')
        password = secrets.token_urlsafe(20)
        check(fixture.post('Home/SaveDataUser', {'Username': run, 'FullName': run, 'Email': run + '@example.invalid', 'Password': password, 'ConfirmPassword': password, 'Status': 'true', 'IsAdministrator': 'false'}).get('ResponseCode') == 1, 'Create owned staff for ticket rights matrix')
        fixture.staff_id = int(q('SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username=' + value(run) + ' AND CreatedUser=' + value(fixture.actor) + ';'))
        grant()
        staff.login(run, password); staff.open_page('Ticket/TicketManager')
        check(staff.request(5610, 'Ticket/TicketDetail?orderId=' + str(fixture.paid_order))[0] == 200, 'Read-only staff can view ticket detail')
        check(staff.request(5610, 'Ticket/RevokeTicketLocal', {'TicketId': fixture.good_ticket, 'Reason': run})[1] == '/forbidden' and fixture.api('RevokeTicketLocal', {'TicketId': fixture.good_ticket, 'Reason': run}, actor=(fixture.staff_id, run))[0] == 403, 'Read-only staff cannot revoke through CMS or API')
        grant(update=True)
        ticket2 = fixture.tickets[-1]
        check(fixture.post('Ticket/RevokeTicketLocal', {'TicketId': ticket2, 'Reason': run, 'ActionBy': 'forged'}, staff).get('ResponseCode') == 1 and q('SELECT RevokedBy FROM ticket_local.LocalTickets WHERE TicketID=' + str(ticket2) + ';') == run, 'Update-only staff revokes with canonical actor')
        grant(read=False)
        check(staff.request(5610, 'Ticket/TicketGetList')[1] == '/forbidden' and fixture.api('GetListTicket', {}, actor=(fixture.staff_id, run))[0] == 403, 'Revoked grant immediately denies existing CMS session and API')
        child = subprocess.run(['node', str(local_db.ROOT.parent / 'Browser/operations-browser.cjs'), 'ticket', run, str(fixture.paid_order), str(fixture.good_ticket)], capture_output=True, text=True, encoding='utf-8', timeout=180, creationflags=subprocess.CREATE_NO_WINDOW)
        report['browser'] = json.loads(child.stdout.strip().splitlines()[-1]) if child.stdout.strip() else {'result': 'FAIL', 'failed_check': 'No browser summary'}
        check(child.returncode == 0 and report['browser'].get('result') == 'PASS', 'Real Chrome list/detail/QR/revoke and fresh reload pass')
        check(gate(fixture.good_ticket, first) == -4, 'Browser revocation invalidates existing opaque QR')
        check(financial == snapshot('ticket_local', 'LocalOrders', predicate) and stock == snapshot('ticket_local', 'ShowSeats', 'ScheduleId IN (' + ','.join(map(str, fixture.schedule_ids)) + ')'), 'Revocation preserves all order money/status and occupied stock')
        admin.open_page('User/UserManager')
        check(fixture.post('User/UserManager_Delete', {'UserId': fixture.customer, 'Reason': run}).get('ResponseCode') == 1, 'Customer soft delete succeeds with existing history')
        check(api('GetUserOrderHistory', {'UserId': fixture.customer, 'PageIndex': 1, 'PageSize': 20})['TotalRecords'] == 5, 'Customer soft delete preserves all five orders')
        # More than one SP page proves the export loop cannot silently truncate at 500.
        for index in range(501):
            fixture.create_order(first, '-b' + str(index), 'INIT', 'PENDING')
        query = urllib.parse.urlencode({'keyword': run + '-b'})
        status, _, body = admin.request(5610, 'Ticket/TicketExportExcel?' + query)
        check(status == 200 and body[:2] == b'PK', 'Filtered Excel export returns a real workbook')
        ns = {'s': 'http://schemas.openxmlformats.org/spreadsheetml/2006/main'}
        with zipfile.ZipFile(io.BytesIO(body)) as workbook:
            strings = [''.join(node.itertext()) for node in ET.fromstring(workbook.read('xl/sharedStrings.xml')).findall('s:si', ns)]
            rows = ET.fromstring(workbook.read('xl/worksheets/sheet1.xml')).findall('s:sheetData/s:row', ns)
            codes = {strings[int(row.find("s:c[@r='D" + str(index) + "']/s:v", ns).text)] for index, row in enumerate(rows[2:], 3)}
            amounts = [int(row.find("s:c[@r='Q" + str(index) + "']/s:v", ns).text) for index, row in enumerate(rows[2:], 3)]
        check(len(rows) == 503 and len(codes) == 501 and codes == {run + '-b' + str(index) for index in range(501)}, 'Excel includes all 501 filtered orders without duplicates across page boundary')
        check(sum(amounts) == 50100000, 'Exported amounts agree with all filtered order snapshots')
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
        report['requests'] = admin.requests + staff.requests + fixture.extra_requests
        encoded = json.dumps(report, indent=2) + '\n'
        for name in ('ticket-operations-http.json', 'ticket-operations-http-' + run + '.json'):
            (local_db.RUNTIME / name).write_text(encoded, encoding='utf-8')
        print(json.dumps({key: val for key, val in report.items() if key != 'checks'} | {'checks': len(report['checks'])}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
