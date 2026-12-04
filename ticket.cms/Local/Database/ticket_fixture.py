"""Relational, explicitly labelled local order fixtures; no checkout or payment calls."""
import datetime
import json
import secrets
import uuid

import local_db
from operations_http import OperationsFixture
from operations_testing import sql_value as value


class TicketFixture(OperationsFixture):
    def __init__(self, fixture_key=None, fixture_name=None):
        super().__init__('ticket')
        self.fixture_key = fixture_key or str(uuid.uuid4())
        self.fixture_name = fixture_name or self.run
        self.customer = 0
        self.email = self.run + '@example.invalid'
        self.markers, self.orders, self.tickets = [], [], []
        self.seats, self.fields = {}, {}

    def create(self):
        self.create_resources(seat_count=8, vip_price=100000, vip_count=8)
        self.admin.open_page('User/UserManager')
        while True:
            phone = '09' + str(secrets.randbelow(100000000)).zfill(8)
            if self.q('SELECT COUNT(*) FROM ticket_local.LocalCustomers WHERE Phone=' + value(phone) + ' AND NOT IsDeleted;') == '0':
                break
        password = secrets.token_urlsafe(18)
        result = self.post('User/UserManager_Insert', {'Fullname': self.run, 'Email': self.email, 'Phone': phone, 'Gender': 0, 'MaxTicketPerOrder': 8, 'Password': password, 'ConfirmPassword': password})
        if result.get('ResponseCode') != 1:
            raise RuntimeError('Owned fixture customer creation failed.')
        self.customer = int(self.q('SELECT UserId FROM ticket_local.LocalCustomers WHERE Email COLLATE utf8mb4_0900_as_ci=' + value(self.email) + ' AND CreatedBy=' + value(self.actor) + ';'))
        self.q('INSERT INTO ticket_local.LocalTicketFixtures(FixtureKey,FixtureName,CreatedBy) VALUES(' + ','.join((value(self.fixture_key), value(self.fixture_name), value(self.actor))) + ');')
        self.admin.open_page('Schedule/ScheduleManager')
        now = datetime.datetime.strptime(self.q("SELECT DATE_FORMAT(NOW(),'%Y-%m-%d %H:%i:%s');"), '%Y-%m-%d %H:%M:%S')
        for days in (2, 4, 6):
            fields, start = self.schedule_fields(days=days)
            fields.update(OpenSaleTime=(now - datetime.timedelta(hours=1)).strftime('%d/%m/%Y %H:%M:%S'), CheckInTime=(now - datetime.timedelta(hours=1)).strftime('%d/%m/%Y %H:%M:%S'), CheckInEndTime=(start + datetime.timedelta(hours=1)).strftime('%d/%m/%Y %H:%M:%S'))
            identifier = self.create_schedule(fields, start)
            self.fields[identifier] = fields
            self.seats[identifier] = [(int(seat), int(stock)) for seat, stock in (row.split('\t') for row in self.q('SELECT SeatID,ShowSeatID FROM ticket_local.ShowSeats WHERE ScheduleId=' + str(identifier) + ' ORDER BY SeatID;').splitlines())]
        first, second, zero = self.schedule_ids
        paid = self.create_order(first, '-paid', amount=300000)
        self.good_ticket = self.create_ticket(paid, first, 0)
        self.checked_ticket = self.create_ticket(paid, first, 1, checked=True)
        self.revoked_ticket = self.create_ticket(paid, first, 2)
        self.create_hold(first, 3); self.create_hold(first, 4)
        self.lock(first, [5])
        self.pending_order = self.create_order(first, '-pending', 'INIT', 'PENDING')
        self.canceled_order = self.create_order(first, '-canceled', 'CANCELED', 'FAILED')
        self.refunded_order = self.create_order(first, '-refunded', 'CANCELED', 'REFUNDED')
        self.other_paid_order = self.create_order(second, '-paid2')
        self.create_ticket(self.other_paid_order, second, 0)
        self.lock(second, list(range(1, 8))); self.lock(zero, list(range(8)))
        self.paid_order = paid
        self.admin.open_page('Ticket/TicketManager')
        result = self.post('Ticket/RevokeTicketLocal', {'TicketId': self.revoked_ticket, 'Reason': self.run + '-initial-revoke'})
        if result.get('ResponseCode') != 1:
            raise RuntimeError('Owned initial operational revocation failed.')

    def create_order(self, schedule_id, suffix, status='PAID', transaction='SUCCESS', amount=100000):
        if schedule_id not in self.schedule_ids or status not in ('PAID', 'INIT', 'CANCELED', 'FAILED') or transaction not in ('SUCCESS', 'PENDING', 'FAILED', 'REFUNDED', 'SUSPECT'):
            raise ValueError('Owned relational fixture required.')
        marker = str(uuid.uuid4())
        self.markers.append(marker)
        identifier = int(self.q('USE ticket_local; START TRANSACTION; INSERT INTO LocalScheduleTransactions(TransactionKey,ScheduleId,TransactionKind) VALUES(' + value(marker) + ',' + str(schedule_id) + ",'ORDER'); INSERT INTO LocalOrders(OrderCode,OrderToken,CustomerID,ScheduleId,TransactionKey,FixtureKey,CustomerName,CustomerEmail,CustomerPhone,ShowName,HallName,ScheduleTime,SubtotalAmount,TotalAmount,Status,TransactionStatus,CreatedBy) SELECT " + value(self.run + suffix) + ',' + value(str(uuid.uuid4())) + ',c.UserId,s.ScheduleId,' + value(marker) + ',' + value(self.fixture_key) + ',c.Fullname,c.Email,c.Phone,s.ShowName,s.HallName,s.StartTime,' + str(amount) + ',' + str(amount) + ',' + value(status) + ',' + value(transaction) + ',' + value(self.actor) + ' FROM LocalScheduleRows s JOIN LocalCustomers c ON c.UserId=' + str(self.customer) + ' WHERE s.ScheduleId=' + str(schedule_id) + ' AND s.CreatedBy=' + value(self.actor) + ' AND s.ShowID=' + str(self.show) + '; SELECT LAST_INSERT_ID(); COMMIT;'))
        if identifier <= 0:
            raise RuntimeError('Owned order was not inserted.')
        self.orders.append(identifier)
        return identifier

    def create_ticket(self, order_id, schedule_id, seat_index, checked=False):
        seat_id = self.seats[schedule_id][seat_index][0]
        fields = (str(order_id), str(schedule_id), str(seat_id), value('T-' + uuid.uuid4().hex), value('LT_' + secrets.token_urlsafe(24)), '100000', '1' if checked else '0', 'NOW(6)' if checked else 'NULL', value(self.actor) if checked else 'NULL', value(self.actor))
        identifier = int(self.q('USE ticket_local; START TRANSACTION; INSERT INTO LocalTickets(OrderID,ScheduleId,SeatID,TicketCode,QRCodeHash,UnitPrice,CheckInStatus,CheckInTime,CheckInBy,CreatedBy) VALUES(' + ','.join(fields) + "); SET @ownedTicket=LAST_INSERT_ID(); INSERT INTO LocalTicketActions(TicketID,ActionType,Actor) VALUES(@ownedTicket,'ISSUED'," + value(self.actor) + ');' + (" INSERT INTO LocalTicketActions(TicketID,ActionType,Actor) VALUES(@ownedTicket,'FIXTURE_CHECKED_IN'," + value(self.actor) + ');' if checked else '') + " UPDATE ShowSeats SET Status='SOLD' WHERE ScheduleId=" + str(schedule_id) + ' AND SeatID=' + str(seat_id) + '; SELECT @ownedTicket; COMMIT;'))
        self.tickets.append(identifier)
        return identifier

    def create_hold(self, schedule_id, seat_index):
        marker = str(uuid.uuid4())
        self.markers.append(marker)
        self.q('USE ticket_local; START TRANSACTION; INSERT INTO LocalScheduleTransactions(TransactionKey,ScheduleId,TransactionKind) VALUES(' + value(marker) + ',' + str(schedule_id) + ",'HOLD'); INSERT INTO LocalSeatHolds(HoldId,FixtureKey,CustomerID,ScheduleId,SeatID,TransactionKey,ExpiresAt,CreatedBy) VALUES(" + ','.join((value(str(uuid.uuid4())), value(self.fixture_key), str(self.customer), str(schedule_id), str(self.seats[schedule_id][seat_index][0]), value(marker), 'NOW()+INTERVAL 1 DAY', value(self.actor))) + "); UPDATE ShowSeats SET Status='HELD' WHERE ScheduleId=" + str(schedule_id) + ' AND SeatID=' + str(self.seats[schedule_id][seat_index][0]) + '; COMMIT;')

    def lock(self, schedule_id, seat_indices):
        result = self.post('Schedule/LockSeats', {'ScheduleId': schedule_id, 'SeatIdsJson': json.dumps([self.seats[schedule_id][index][1] for index in seat_indices]), 'LockReason': self.run})
        if result.get('ResponseCode') != 1:
            raise RuntimeError('Owned fixture seat blocking failed.')

    def cleanup(self):
        local_db.verify_instance()
        q, key = self.q, value(self.fixture_key)
        fixture_count = int(q('SELECT COUNT(*) FROM ticket_local.LocalTicketFixtures WHERE FixtureKey=' + key + ';'))
        if fixture_count and q('SELECT COUNT(*) FROM ticket_local.LocalTicketFixtures WHERE FixtureKey=' + key + ' AND FixtureName=' + value(self.fixture_name) + ' AND CreatedBy=' + value(self.actor) + ';') != '1':
            raise RuntimeError('Fixture registry ownership changed; data retained.')
        schedules = ','.join(str(identifier) for identifier in self.schedule_ids) or '0'
        if q('SELECT COUNT(*) FROM ticket_local.LocalOrders WHERE FixtureKey=' + key + ' AND (CreatedBy<>' + value(self.actor) + ' OR CustomerID<>' + str(self.customer) + ' OR ScheduleId NOT IN (' + schedules + '));') != '0':
            raise RuntimeError('Fixture order ownership changed; data retained.')
        if q('SELECT COUNT(*) FROM ticket_local.LocalSeatHolds WHERE FixtureKey=' + key + ' AND (CreatedBy<>' + value(self.actor) + ' OR CustomerID<>' + str(self.customer) + ' OR ScheduleId NOT IN (' + schedules + '));') != '0':
            raise RuntimeError('Fixture hold ownership changed; data retained.')
        if q('SELECT COUNT(*) FROM ticket_local.LocalTickets t JOIN ticket_local.LocalOrders o ON o.OrderID=t.OrderID WHERE o.FixtureKey=' + key + ' AND t.CreatedBy<>' + value(self.actor) + ';') != '0':
            raise RuntimeError('Fixture ticket ownership changed; data retained.')
        if q('SELECT COUNT(*) FROM ticket_local.LocalTicketActions a JOIN ticket_local.LocalTickets t ON t.TicketID=a.TicketID JOIN ticket_local.LocalOrders o ON o.OrderID=t.OrderID WHERE o.FixtureKey=' + key + ' AND a.Actor NOT IN (' + value(self.actor) + ',' + value(self.run) + ');') != '0':
            raise RuntimeError('Fixture action ownership changed; data retained.')
        marker_values = q('SELECT TransactionKey FROM ticket_local.LocalOrders WHERE FixtureKey=' + key + ' UNION SELECT TransactionKey FROM ticket_local.LocalSeatHolds WHERE FixtureKey=' + key + ';').splitlines()
        markers = ','.join(value(marker) for marker in set(marker_values + self.markers)) or "''"
        q('USE ticket_local; START TRANSACTION; DELETE a FROM LocalTicketActions a JOIN LocalTickets t ON t.TicketID=a.TicketID JOIN LocalOrders o ON o.OrderID=t.OrderID WHERE o.FixtureKey=' + key + '; DELETE t FROM LocalTickets t JOIN LocalOrders o ON o.OrderID=t.OrderID WHERE o.FixtureKey=' + key + '; DELETE FROM LocalSeatHolds WHERE FixtureKey=' + key + '; DELETE FROM LocalOrders WHERE FixtureKey=' + key + '; DELETE FROM LocalScheduleTransactions WHERE TransactionKey IN (' + markers + ') AND ScheduleId IN (' + schedules + '); DELETE FROM LocalTicketFixtures WHERE FixtureKey=' + key + ' AND FixtureName=' + value(self.fixture_name) + ' AND CreatedBy=' + value(self.actor) + "; UPDATE ShowSeats SET Status='AVAILABLE' WHERE ScheduleId IN (" + schedules + ") AND Status IN ('SOLD','HELD','PAID','PAYING','CHECKED_IN'); COMMIT;")
        customers = [int(identifier) for identifier in q('SELECT UserId FROM ticket_local.LocalCustomers WHERE Email COLLATE utf8mb4_0900_as_ci=' + value(self.email) + ' AND CreatedBy=' + value(self.actor) + ';').splitlines()]
        for identifier in customers:
            if q('SELECT COUNT(*) FROM ticket_local.LocalCustomerOrderReadRows WHERE UserId=' + str(identifier) + ';') != '0':
                raise RuntimeError('Unowned order references fixture customer; profile retained.')
            q('USE ticket_local; START TRANSACTION; DELETE FROM LocalCustomerSessions WHERE UserId=' + str(identifier) + '; DELETE FROM LocalCustomers WHERE UserId=' + str(identifier) + ' AND CreatedBy=' + value(self.actor) + '; COMMIT;')
        result = super().cleanup()
        result['ticket_fixtures_cleaned'] = all(q(query) == '0' for query in (
            'SELECT COUNT(*) FROM ticket_local.LocalTicketFixtures WHERE FixtureKey=' + key + ';',
            'SELECT COUNT(*) FROM ticket_local.LocalOrders WHERE FixtureKey=' + key + ';',
            'SELECT COUNT(*) FROM ticket_local.LocalSeatHolds WHERE FixtureKey=' + key + ';',
            'SELECT COUNT(*) FROM ticket_local.LocalCustomers WHERE Email COLLATE utf8mb4_0900_as_ci=' + value(self.email) + ';',
            'SELECT COUNT(*) FROM ticket_local.LocalScheduleTransactions WHERE TransactionKey IN (' + markers + ');'))
        return result
