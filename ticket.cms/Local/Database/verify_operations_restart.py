"""Capture/compare local static data and read the persisted demo after an owned restart."""
import hashlib
import json
import sys
import urllib.request

import local_db
from content_acceptance import CmsSession
from operations_testing import working_digest, snapshot
from seed_operations_demo import KEY


def main():
    local_db.verify_instance()
    q = local_db.mysql_query
    target = local_db.RUNTIME / 'operations-restart.json'
    columns = q("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='ShowSchedules' AND COLUMN_NAME NOT IN ('Status','LastModify','ModifiedBy') ORDER BY ORDINAL_POSITION;").splitlines()

    def configuration():
        return hashlib.sha256(q('SELECT JSON_ARRAY(' + ','.join('`' + column + '`' for column in columns) + ') FROM ticket_local.ShowSchedules ORDER BY ScheduleId;').encode()).hexdigest()

    if '--capture' in sys.argv:
        report = {'result': 'CAPTURED', 'data_hashes': working_digest(('LocalOperationsAudit', 'ShowSchedules')), 'schedule_configuration': configuration(), 'schedule_columns': columns, 'audit_max': int(q('SELECT COALESCE(MAX(AuditId),0) FROM ticket_local.LocalOperationsAudit;'))}
        report['existing_audit'] = snapshot('ticket_local', 'LocalOperationsAudit', 'AuditId<=' + str(report['audit_max']))
        target.write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps({'result': 'CAPTURED', 'tables': len(report['data_hashes']), 'scope': 'Static business data/rights/versions, schedule config and existing audit; temporal status clock remains enabled'}))
        return 0
    if '--verify' not in sys.argv:
        raise RuntimeError('Explicit capture or verify required.')
    before = json.loads(target.read_text(encoding='utf-8'))
    if before.get('result') != 'CAPTURED':
        raise RuntimeError('Fresh capture required before restart verification.')
    after = working_digest(('LocalOperationsAudit', 'ShowSchedules'))
    report = {'result': 'IN_PROGRESS', 'changed_tables': [name for name, digest in before['data_hashes'].items() if digest != after.get(name)], 'static_data_rights_versions_preserved': before['data_hashes'] == after, 'schedule_configuration_preserved': before['schedule_columns'] == columns and before['schedule_configuration'] == configuration(), 'existing_audit_preserved': before['existing_audit'] == snapshot('ticket_local', 'LocalOperationsAudit', 'AuditId<=' + str(before['audit_max']))}
    try:
        opener = urllib.request.build_opener(urllib.request.ProxyHandler({}))
        for port in (5610, 5611, 5612, 5613, 5614):
            with opener.open('http://localhost:' + str(port) + '/health', timeout=10) as response:
                if response.status != 200:
                    raise RuntimeError('Local health failed.')
        report['five_health_endpoints'] = True
        demo = json.loads((local_db.RUNTIME / 'operations-demo-created.json').read_text(encoding='utf-8'))
        if demo.get('result') != 'PASS':
            raise RuntimeError('Verified persistent demo required.')
        credentials = local_db.load_credentials()
        cms = CmsSession()
        cms.login(credentials['admin_username'], credentials['admin_password'])
        ids = demo['ids']
        for route in ('Ticket/TicketManager', 'Ticket/TicketDetail?orderId=' + str(ids['orders'][0]), 'User/UserManager_Info?userId=' + str(ids['customer'])):
            if cms.request(5610, route)[0] != 200:
                raise RuntimeError('Persisted CMS demo read failed.')
        report['cms_login_and_persisted_demo_reads'] = True
        report['demo_registry_preserved'] = q("SELECT COUNT(*) FROM ticket_local.LocalTicketFixtures WHERE FixtureKey='" + KEY + "';") == '1'
        gates = ('static_data_rights_versions_preserved', 'schedule_configuration_preserved', 'existing_audit_preserved', 'five_health_endpoints', 'cms_login_and_persisted_demo_reads', 'demo_registry_preserved')
        report['result'] = 'PASS' if all(report.get(gate) for gate in gates) else 'FAIL'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    (local_db.RUNTIME / 'operations-restart-verified.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(report))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
