"""Owned relational ticket fixture and policy rehearsal; never touches live orders."""
import hashlib
import concurrent.futures
import json
import secrets
import sys
import uuid
from decimal import Decimal

import local_db
from operations_testing import sql_value as value, working_digest, snapshot, drop_owned_schema
from build_hall_operations_sql import procedure
from build_customer_operations_sql import generate as customer_sql
from build_ticket_operations_sql import ROOT, NAMES, NEW_NAMES, CHANGED_NAMES, CHANGED_VIEWS, generate


def main():
    local_db.verify_instance()
    q, run = local_db.mysql_query, uuid.uuid4().hex
    schema, key = 'cms_ops_test_' + run, str(uuid.uuid4())
    sql, deployed = generate(), '--deployed' in sys.argv
    report = {'result': 'IN_PROGRESS', 'candidate_sha256': hashlib.sha256(sql.encode()).hexdigest(), 'checks': [], 'schema': schema, 'tested_deployed': deployed, 'preimage_hashes': {}, 'view_preimage_hashes': {}}
    baseline = working_digest()
    ddl_query = "SELECT ROUTINE_SCHEMA,ROUTINE_NAME,ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA IN ('ticket_local','cms_admin_local') ORDER BY ROUTINE_SCHEMA,ROUTINE_NAME;"
    old_ddl = q(ddl_query)
    created, parameters = False, {}

    def call(statement):
        return q('USE `' + schema + '`;\n' + statement)

    def check(condition, label):
        if not condition:
            raise RuntimeError(label)
        report['checks'].append(label)

    def operation(name, fields):
        if name not in parameters:
            parameters[name] = [row.split('\t') for row in q("SELECT PARAMETER_MODE,PARAMETER_NAME FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='" + schema + "' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;").splitlines()]
        args = ['@' + param if mode == 'OUT' else value(fields.get(param)) for mode, param in parameters[name]]
        outputs = ["'" + param + "',@" + param for mode, param in parameters[name] if mode == 'OUT']
        lines = call('CALL ' + name + '(' + ','.join(args) + '); SELECT JSON_OBJECT(' + ','.join(outputs) + ');').splitlines()
        return json.loads(lines[-1]), lines[:-1]

    def schedule(days, opened=True, show=1):
        times = json.loads(call("SELECT JSON_OBJECT('p_StartTime',DATE_FORMAT(NOW()+INTERVAL " + str(days) + " DAY,'%Y-%m-%d %H:%i:%s'),'p_EndTime',DATE_FORMAT(NOW()+INTERVAL " + str(days) + " DAY+INTERVAL 1 HOUR,'%Y-%m-%d %H:%i:%s'),'p_OpenSaleTime',DATE_FORMAT(" + ('NOW()-INTERVAL 1 HOUR' if opened else 'NOW()+INTERVAL 1 DAY') + ",'%Y-%m-%d %H:%i:%s'),'p_CloseSaleTime',DATE_FORMAT(NOW()+INTERVAL " + str(days) + " DAY-INTERVAL 1 HOUR,'%Y-%m-%d %H:%i:%s'),'p_CheckInTime',DATE_FORMAT(NOW()-INTERVAL 1 HOUR,'%Y-%m-%d %H:%i:%s'),'p_CheckInEndTime',DATE_FORMAT(NOW()+INTERVAL " + str(days) + " DAY,'%Y-%m-%d %H:%i:%s'));"))
        fields = dict(times, p_ShowId=show, p_HallId=1, p_Duration=60, p_ResponsibleStaff=run, p_Notes=run, p_CreatedBy=run)
        result, _ = operation('CMS_SP_Schedule_Insert', fields)
        check(result.get('p_ResponseCode') == 1, 'Create relational schedule through atomic snapshot routine')
        return result['p_NewScheduleId']

    def order(schedule_id, suffix, status='PAID', transaction='SUCCESS', amount=100000):
        marker = str(uuid.uuid4())
        return int(call("START TRANSACTION; INSERT INTO LocalScheduleTransactions(TransactionKey,ScheduleId,TransactionKind) VALUES(" + value(marker) + ',' + str(schedule_id) + ",'ORDER'); INSERT INTO LocalOrders(OrderCode,OrderToken,CustomerID,ScheduleId,TransactionKey,FixtureKey,CustomerName,CustomerEmail,CustomerPhone,ShowName,HallName,ScheduleTime,SubtotalAmount,TotalAmount,Status,TransactionStatus,CreatedBy) SELECT " + value(run + suffix) + ',' + value(str(uuid.uuid4())) + ',1,s.ScheduleId,' + value(marker) + ',' + value(key) + ",c.Fullname,c.Email,c.Phone,s.ShowName,s.HallName,s.StartTime," + str(amount) + ',' + str(amount) + ',' + value(status) + ',' + value(transaction) + ',' + value(run) + ' FROM LocalScheduleRows s JOIN LocalCustomers c ON c.UserId=1 WHERE s.ScheduleId=' + str(schedule_id) + '; SELECT LAST_INSERT_ID(); COMMIT;'))

    def ticket(order_id, schedule_id, seat, checked=False):
        token = 'LT_' + secrets.token_urlsafe(24)
        identifier = int(call('START TRANSACTION; INSERT INTO LocalTickets(OrderID,ScheduleId,SeatID,TicketCode,QRCodeHash,UnitPrice,CheckInStatus,CheckInTime,CheckInBy,CreatedBy) VALUES(' + ','.join((str(order_id), str(schedule_id), str(seat), value('T-' + uuid.uuid4().hex), value(token), '100000', '1' if checked else '0', 'NOW(6)' if checked else 'NULL', value(run) if checked else 'NULL', value(run))) + "); INSERT INTO LocalTicketActions(TicketID,ActionType,Actor) VALUES(LAST_INSERT_ID(),'ISSUED'," + value(run) + '); UPDATE ShowSeats SET Status=\'SOLD\' WHERE ScheduleId=' + str(schedule_id) + ' AND SeatID=' + str(seat) + '; SELECT MAX(TicketID) FROM LocalTickets WHERE OrderID=' + str(order_id) + '; COMMIT;'))
        return identifier, token

    def hold(schedule_id, seat):
        marker = str(uuid.uuid4())
        call('START TRANSACTION; INSERT INTO LocalScheduleTransactions(TransactionKey,ScheduleId,TransactionKind) VALUES(' + value(marker) + ',' + str(schedule_id) + ",'HOLD'); INSERT INTO LocalSeatHolds(HoldId,FixtureKey,CustomerID,ScheduleId,SeatID,TransactionKey,ExpiresAt,CreatedBy) VALUES(" + ','.join((value(str(uuid.uuid4())), value(key), '1', str(schedule_id), str(seat), value(marker), 'NOW()+INTERVAL 1 DAY', value(run))) + "); UPDATE ShowSeats SET Status='HELD' WHERE ScheduleId=" + str(schedule_id) + ' AND SeatID=' + str(seat) + '; COMMIT;')

    def lock(schedule_id, seats):
        stock_ids = [int(row) for row in call('SELECT ShowSeatID FROM ShowSeats WHERE ScheduleId=' + str(schedule_id) + ' AND SeatID IN (' + ','.join(str(seat) for seat in seats) + ') ORDER BY ShowSeatID;').splitlines()] if seats else []
        result, _ = operation('CMS_SP_Schedule_LockSeats', {'p_ScheduleId': schedule_id, 'p_SeatIdsJson': stock_ids, 'p_LockReason': run, 'p_LockedBy': run})
        return result.get('p_ResponseCode')

    def revoke(identifier, **changes):
        fields = {'p_TicketID': identifier, 'p_Reason': run, 'p_ActionType': 'REVOKE', 'p_CreatedBy': run, 'p_Source': 'CMS'}
        fields.update(changes)
        return operation('CMS_SP_Ticket_Revoke', fields)[0]['p_ResponseCode']

    def validate(token, schedule_id):
        return operation('SP_GateWeb_ValidateTicketQR', {'p_QRCodeHash': token, 'p_ScheduleId': schedule_id})

    try:
        q('CREATE DATABASE `' + schema + '` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;')
        created = True
        call('CREATE TABLE LocalTestOwnership(RunID CHAR(32) PRIMARY KEY); INSERT INTO LocalTestOwnership VALUES(' + value(run) + '); CREATE TABLE SchemaVersions LIKE ticket_local.SchemaVersions; CREATE TABLE LocalOperationsAudit LIKE ticket_local.LocalOperationsAudit;')
        call((ROOT / '013-performance-schema.sql').read_text(encoding='utf-8').replace('USE ticket_local;', 'USE `' + schema + '`;'))
        call((ROOT / '014-performance-procedures.sql').read_text(encoding='utf-8').replace('USE ticket_local;', 'USE `' + schema + '`;'))
        call(customer_sql().replace('USE ticket_local;', 'USE `' + schema + '`;'))
        candidate = sql
        for name in CHANGED_NAMES:
            body = q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")
            report['preimage_hashes'][name] = hashlib.sha256(''.join(body.split()).encode()).hexdigest()
        for name in CHANGED_VIEWS:
            report['view_preimage_hashes'][name] = hashlib.sha256(q("SELECT VIEW_DEFINITION FROM information_schema.VIEWS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='" + name + "';").encode()).hexdigest()
        if deployed:
            for name in NAMES + CHANGED_NAMES[2:]:
                body = q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='" + name + "';")
                block = procedure(sql, name)
                check(''.join(body.split()) == ''.join(block[block.index('main: BEGIN'):block.rindex('END$$')+3].split()), 'Deployed routine matches candidate: ' + name)
                signature = q("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='" + name + "' ORDER BY ORDINAL_POSITION;")
                candidate = candidate.replace(block, 'DROP PROCEDURE IF EXISTS ' + name + '$$\nCREATE PROCEDURE ' + name + '(' + ','.join(signature.splitlines()) + ')\n' + body + '$$')
        call(candidate.replace('USE ticket_local;', 'USE `' + schema + '`;'))
        call("INSERT INTO Venues(VenueID,VenueName,VenueAddr) VALUES(1,'fixture','local'); INSERT INTO Halls(HallId,VenueId,HallName,Capacity) VALUES(1,1,'fixture',8); INSERT INTO Shows(ShowID,ShowCode,ShowName,Status) VALUES(1,'fixture','fixture','READY'),(2,'fixture2','fixture2','READY'); INSERT INTO Items(ItemID,ItemCode,ItemName) VALUES(1,'fixture-vip','fixture'); INSERT INTO HallSeatType(HallSeatTypeId,HallId,SeatTypeName,DefaultPrice,Color,ItemID) VALUES(1,1,'VIP',100000,'#0080ff',1);")
        call('INSERT INTO SeatMap(SeatID,HallId,HallSeatTypeId,RowName,SeatNumber,SeatName,Pos_X,Pos_Y,Width,Height) VALUES' + ','.join('(' + str(seat) + ",1,1,'A'," + str(seat) + ",'A" + str(seat) + "'," + str(seat * 30) + ',20,17,17)' for seat in range(1, 9)) + ';')
        call('INSERT INTO LocalTicketFixtures(FixtureKey,FixtureName,CreatedBy) VALUES(' + value(key) + ',' + value(run) + ',' + value(run) + "); INSERT INTO LocalCustomers(UserId,UserCode,Email,Phone,PasswordHash,Fullname,MaxTicketPerOrder,CreatedBy) VALUES(1," + value(str(uuid.uuid4())) + ",'owned@example.invalid','0912345678','pbkdf2-fixture-not-used-for-auth'," + value(run) + ',8,' + value(run) + ');')
        first, second, zero = schedule(2), schedule(4), schedule(6)
        paid = order(first, '-paid', amount=300000)
        good, token = ticket(paid, first, 1)
        checked, checked_token = ticket(paid, first, 2, checked=True)
        target, target_token = ticket(paid, first, 3)
        hold(first, 4); hold(first, 5)
        check(lock(first, [6]) == 1, 'Available seat can be blocked alongside sold and held seats')
        order(first, '-pending', 'INIT', 'PENDING')
        order(first, '-canceled', 'CANCELED', 'FAILED')
        order(first, '-refunded', 'CANCELED', 'REFUNDED')
        other_paid = order(second, '-paid2')
        ticket(other_paid, second, 1)
        check(lock(second, list(range(2, 9))) == 1 and lock(zero, list(range(1, 9))) == 1, 'Independent sold-out and zero-denominator fixture configurations created')
        check(validate(token, first)[0]['p_ResponseCode'] == 1 and len(validate(token, first)[1]) == 2, 'Exact opaque QR accepted with two result sets inside explicit window')
        check(validate(token.lower(), first)[0]['p_ResponseCode'] == -1, 'QR match is case sensitive')
        check(validate(token, second)[0]['p_ResponseCode'] == -3, 'QR for another schedule denied')
        check(validate(checked_token, first)[0]['p_ResponseCode'] == -2, 'Checked-in QR denied without writing another check-in')
        money, stock = snapshot(schema, 'LocalOrders'), snapshot(schema, 'ShowSeats')
        check(revoke(target, p_Reason=' ') == -2, 'Operational revocation requires reason')
        check(revoke(checked) == -2 and revoke(target, p_Source='GATE') == -2, 'Checked-in and non-CMS revocation denied')
        check(revoke(target) == 1, 'Unchecked valid ticket revoked atomically')
        check(revoke(target) == -2, 'Repeated revocation denied without duplicate success')
        check(money == snapshot(schema, 'LocalOrders') and stock == snapshot(schema, 'ShowSeats'), 'Revocation preserves every order financial/status field and keeps sold stock')
        check(validate(target_token, first)[0]['p_ResponseCode'] == -4, 'Revoked QR becomes invalid')
        check(call("SELECT COUNT(*) FROM LocalTicketActions WHERE TicketID=" + str(target) + " AND ActionType='REVOKE';") == '1', 'Revocation adds exactly one ticket history event')
        counts = call('SELECT TotalSeats,BlockedSeats,PayingSeats,SoldSeats FROM LocalScheduleRows WHERE ScheduleId=' + str(first) + ';')
        check(counts == '8\t1\t2\t2', 'Fill excludes holds and revoked ticket; check-in counts only once')
        check(Decimal(call('SELECT FillRate FROM LocalScheduleRows WHERE ScheduleId=' + str(zero) + ';')) == 0, 'Zero saleable seats returns zero fill')
        filters = {'p_ShowId': 1, 'p_PageIndex': 1, 'p_PageSize': 1, 'p_ReturnResultSet': 1}
        result, rows = operation('CMS_SP_Schedule_GetList', filters)
        totals = rows[-1].split('\t')
        check(result['p_TotalRecords'] == 3 and totals[:2] == ['3', '8'] and Decimal(totals[2]) == Decimal('37.5'), 'Second schedule result set aggregates all filtered schedules before pagination with weighted fill')
        filters['p_PageIndex'] = 100
        _, rows = operation('CMS_SP_Schedule_GetList', filters)
        check(rows[-1].split('\t') == totals, 'Empty page still returns complete filtered totals')
        result, _ = operation('CMS_SP_Schedule_AutoUpdateStatus', {})
        check(result['p_ResponseCode'] == 1 and call('SELECT Status FROM ShowSchedules WHERE ScheduleId=' + str(second) + ';') == 'SOLD_OUT', 'Local clock persists sold-out availability without financial worker')
        check(lock(second, []) < 0, 'SOLD_OUT remains outside approved lock/unlock states')
        before = snapshot(schema, 'ShowSeats')
        check(lock(first, [1, 7]) < 0 and before == snapshot(schema, 'ShowSeats'), 'Mixed sold/available lock batch rolls back fully')
        check(lock(first, [4, 7]) < 0 and before == snapshot(schema, 'ShowSeats'), 'Mixed held/available lock batch rolls back fully')
        check(lock(first, [3]) < 0 and lock(first, [2]) < 0, 'Revoked and checked-in seats cannot be relocked')
        result, rows = operation('CMS_SP_Ticket_GetList', {'p_PageIndex': 1, 'p_PageSize': 2})
        check(result['p_ResponseCode'] == 1 and result['p_TotalRecords'] == 5 and len(rows) == 2, 'Ticket list is paginated by order with exact total')
        result, rows = operation('CMS_SP_Ticket_GetList', {'p_OrderStatus': 'CANCELED', 'p_PageIndex': 1, 'p_PageSize': 10})
        check(result['p_TotalRecords'] == 2 and len(rows) == 2, 'Order-state filtering occurs before count/page')
        result, rows = operation('CMS_SP_Ticket_GetById', {'p_OrderID': paid})
        check(result['p_ResponseCode'] == 1 and len(rows) == 4, 'Detail returns one order and its three seats with history')
        check(operation('CMS_SP_Ticket_GetById', {'p_OrderID': 2147483647})[0]['p_ResponseCode'] == -1, 'Missing order returns explicit failure')
        history = {'p_UserId': 1, 'p_PageIndex': 1, 'p_PageSize': 2}
        check(operation('CMS_SP_User_GetOrderHistory', history)[0]['p_TotalRecords'] == 5, 'Customer history now reads actual relational orders')
        check(operation('CMS_SP_User_GetOrderHistory', dict(history, p_Status='REFUNDED'))[0]['p_TotalRecords'] == 1, 'Refunded fixture history uses transaction state without refund execution')
        check(call('SELECT TotalOrders,TotalSpent,PaidOrders,RefundedOrders FROM LocalCustomerRows WHERE UserId=1;') == '5\t400000\t2\t1', 'Customer summaries match paid and refunded order records')
        future = schedule(8, opened=False, show=2)
        order(future, '-future', 'INIT', 'PENDING')
        check(call('SELECT CanConfigure,CanDelete,CanCancel FROM LocalScheduleRows WHERE ScheduleId=' + str(future) + ';') == '0\t0\t0', 'Persistent order marker freezes READY configuration even with no occupied stock')
        result, _ = operation('CMS_SP_Schedule_SetPrice', {'p_ScheduleId': future, 'p_PriceJson': [{'ItemID': 1, 'Price': 1}], 'p_DynamicRuleIdsJson': [], 'p_ModifiedBy': run})
        check(result['p_ResponseCode'] < 0, 'READY with order cannot change snapshot prices')
        check(operation('CMS_SP_Schedule_Cancel', {'p_ScheduleId': first, 'p_Reason': run, 'p_ModifiedBy': run})[0]['p_ResponseCode'] < 0, 'Schedule with orders/holds cannot cancel')
        money = snapshot(schema, 'LocalOrders')
        check(operation('CMS_SP_User_Delete', {'p_UserId': 1, 'p_Reason': run, 'p_DeletedBy': run})[0]['p_ResponseCode'] == 1 and money == snapshot(schema, 'LocalOrders'), 'Customer soft deletion preserves all related orders')
        check(operation('CMS_SP_User_GetOrderHistory', history)[0]['p_TotalRecords'] == 6, 'Deleted customer history remains available under original ID')
        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as executor:
            futures = [executor.submit(revoke, good) for _ in range(2)]
            check(sorted(future.result() for future in futures) == [-2, 1], 'Concurrent revocation has one success and one rejected replay')
        check(call("SELECT COUNT(*) FROM LocalTicketActions WHERE TicketID=" + str(good) + " AND ActionType='REVOKE';") == '1', 'Concurrent revocation creates one history event')
        try:
            call("INSERT INTO LocalTickets(OrderID,ScheduleId,SeatID,TicketCode,QRCodeHash,UnitPrice,CreatedBy) VALUES(" + str(paid) + ',' + str(second) + ",2,'bad-relation','bad-relation',100000," + value(run) + ');')
            rejected = False
        except RuntimeError as error:
            rejected = 'ERROR 1452' in str(error)
        check(rejected, 'Foreign key prevents ticket from using another order schedule')
        try:
            call("INSERT INTO LocalOrders(OrderCode,OrderToken,CustomerID,ScheduleId,TransactionKey,FixtureKey,CustomerName,CustomerEmail,CustomerPhone,ShowName,HallName,ScheduleTime,SubtotalAmount,TotalAmount,Status,TransactionStatus,CreatedBy) SELECT 'bad-kind',UUID(),o.CustomerID,o.ScheduleId,h.TransactionKey,o.FixtureKey,o.CustomerName,o.CustomerEmail,o.CustomerPhone,o.ShowName,o.HallName,o.ScheduleTime,0,0,'INIT','PENDING'," + value(run) + ' FROM LocalOrders o JOIN LocalSeatHolds h ON h.ScheduleId=o.ScheduleId WHERE o.OrderID=' + str(paid) + ' LIMIT 1;')
            rejected = False
        except RuntimeError as error:
            rejected = 'ERROR 1452' in str(error)
        check(rejected, 'Composite marker foreign key prevents reusing HOLD identity for ORDER')
        call("UPDATE Shows SET Status='CLOSED' WHERE ShowID=1;")
        check(len(operation('SP_Show_GetListForDropdown', {})[1]) == 2, 'Ticket dropdown retains closed shows with historical orders')
        check(operation('CMS_SP_Ticket_GetList', {'p_PageIndex': 1, 'p_PageSize': 2, 'p_FromDate': '2026-11-04', 'p_ToDate': '2026-11-03'})[0]['p_ResponseCode'] < 0, 'Ticket list rejects reversed dates')
        check(call("SELECT COUNT(*) FROM LocalP2ProcedureErrors;") == '0', 'No hidden procedure exceptions during acceptance')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        if created:
            drop_owned_schema(schema, run)
            report['fixture_cleaned'] = True
        report['working_data_rights_routines_preserved'] = baseline == working_digest() and old_ddl == q(ddl_query)
        if not report.get('fixture_cleaned') or not report['working_data_rights_routines_preserved']:
            report['result'] = 'FAIL'
        prefix = 'ticket-operations-deployed' if deployed else 'ticket-operations-isolated'
        encoded = json.dumps(report, indent=2) + '\n'
        for name in (prefix + '.json', prefix + '-' + run + '.json'):
            (local_db.RUNTIME / name).write_text(encoded, encoding='utf-8')
        print(json.dumps({key: val for key, val in report.items() if key != 'checks'} | {'checks': len(report['checks'])}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
