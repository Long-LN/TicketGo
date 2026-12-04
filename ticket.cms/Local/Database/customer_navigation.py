"""Isolated rehearsal or bounded application of customer navigation only."""
import hashlib
import json
import sys
import uuid

import local_db
from operations_testing import sql_value as value, working_digest, drop_owned_schema, snapshot


def main():
    local_db.verify_instance()
    q, run = local_db.mysql_query, uuid.uuid4().hex
    ticket = '--ticket' in sys.argv
    filename, identifier, version, action, route, order_no = ('034-ticket-navigation.sql', 54, 8, 'TicketManager', '/Ticket/TicketManager', 6) if ticket else ('032-customer-navigation.sql', 53, 7, 'UserManager', '/User/UserManager', 5)
    sql = (local_db.ROOT / filename).read_text(encoding='utf-8')
    digest = hashlib.sha256(sql.encode()).hexdigest()
    apply = '--apply' in sys.argv
    report = {'result': 'IN_PROGRESS', 'candidate_sha256': digest, 'applied': False}
    target = 'cms_admin_local' if apply else 'cms_ops_test_' + run
    if q("SELECT COUNT(*) FROM cms_admin_local.AdminFunctions WHERE FunctionID=" + str(identifier) + " OR ActionName='" + action + "';") != '0' or q('SELECT MAX(Version) FROM cms_admin_local.SchemaVersions;') != str(version - 1) or q('SELECT COUNT(*) FROM cms_admin_local.AdminFunctions WHERE FunctionID=50 AND ParentID IS NULL;') != '1':
        raise RuntimeError('Navigation preimage changed; do not replay migration.')
    if apply:
        evidence = json.loads((local_db.RUNTIME / ('ticket-navigation-isolated.json' if ticket else 'customer-navigation-isolated.json')).read_text(encoding='utf-8'))
        if evidence.get('result') != 'PASS' or evidence.get('candidate_sha256') != digest or not evidence.get('fixture_cleaned') or not evidence.get('working_data_rights_preserved'):
            raise RuntimeError('Exact isolated navigation evidence required.')
    baseline = working_digest() if not apply else {
        'functions': snapshot('cms_admin_local', 'AdminFunctions', 'FunctionID<>' + str(identifier)),
        'versions': snapshot('cms_admin_local', 'SchemaVersions', 'Version<>' + str(version)),
        'rights': snapshot('cms_admin_local', 'AdminUserFunctionRights')}
    created = False
    try:
        if not apply:
            q('CREATE DATABASE `' + target + '` CHARACTER SET utf8mb4;')
            created = True
            q('USE `' + target + '`; CREATE TABLE LocalTestOwnership(RunID CHAR(32) PRIMARY KEY); INSERT INTO LocalTestOwnership VALUES(' + value(run) + '); CREATE TABLE AdminFunctions LIKE cms_admin_local.AdminFunctions; INSERT INTO AdminFunctions SELECT * FROM cms_admin_local.AdminFunctions; CREATE TABLE SchemaVersions LIKE cms_admin_local.SchemaVersions; INSERT INTO SchemaVersions SELECT * FROM cms_admin_local.SchemaVersions;')
        local_db.verify_instance()
        q(sql.replace('USE cms_admin_local;', 'USE `' + target + '`;'))
        report['applied'] = apply
        report['menu_verified'] = q("SELECT COUNT(*) FROM `" + target + "`.AdminFunctions WHERE FunctionID=" + str(identifier) + " AND ParentID=50 AND ActionName='" + action + "' AND Url='" + route + "' AND OrderNo=" + str(order_no) + " AND IsDisplay;") == '1'
        report['version_verified'] = q('SELECT COUNT(*) FROM `' + target + '`.SchemaVersions WHERE Version=' + str(version) + ';') == '1'
        report['result'] = 'PASS' if report['menu_verified'] and report['version_verified'] else 'FAIL'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        if created:
            drop_owned_schema(target, run)
            report['fixture_cleaned'] = True
        after = working_digest() if not apply else {
            'functions': snapshot('cms_admin_local', 'AdminFunctions', 'FunctionID<>' + str(identifier)),
            'versions': snapshot('cms_admin_local', 'SchemaVersions', 'Version<>' + str(version)),
            'rights': snapshot('cms_admin_local', 'AdminUserFunctionRights')}
        report['working_data_rights_preserved'] = baseline == after
        if not report['working_data_rights_preserved']:
            report['result'] = 'FAIL'
        name = ('ticket' if ticket else 'customer') + '-navigation-' + ('migration.json' if apply else 'isolated.json')
        (local_db.RUNTIME / name).write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps(report))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
