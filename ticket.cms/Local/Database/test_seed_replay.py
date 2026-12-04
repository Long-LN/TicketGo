"""Seed replay checks in fresh run-owned schemas on the verified workspace instance."""

import json
from pathlib import Path
import uuid

import local_db


def main():
    local_db.verify_instance()
    run = uuid.uuid4().hex
    schemas = {'cms_admin_local': 'cms_seed_test_' + run, 'ticket_local': 'business_seed_test_' + run}
    root = Path(__file__).resolve().parent
    # Both identifiers are generated here, never supplied by user input or config.
    for name in schemas.values():
        if local_db.mysql_query("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='" + name + "';") != '0':
            raise RuntimeError('Refuse to reuse a test schema.')
    created = []
    checks = []

    def apply(name):
        sql = (root / name).read_text(encoding='utf-8')
        if name in ('008-content-schema.sql', '013-performance-schema.sql'):
            sql = 'USE ticket_local;\n' + sql
        for old, new in schemas.items():
            sql = sql.replace(old, new)
        if name == '007-seed.sql':
            sql = "SET @local_admin_username='test-owner',@local_admin_hash='00000000000000000000000000000000',@local_staff_hash='00000000000000000000000000000000';\n" + sql
        try:
            local_db.mysql_query(sql)
        except RuntimeError:
            raise RuntimeError('Isolated seed application failed: ' + name) from None

    def versions():
        return {original: set(local_db.mysql_query('SELECT Version FROM ' + test + '.SchemaVersions;').splitlines()) for original, test in schemas.items()}

    try:
        for name in schemas.values():
            local_db.mysql_query('CREATE DATABASE ' + name + ' CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;')
            created.append(name)
        for name in ('001-schema.sql', '008-content-schema.sql', '013-performance-schema.sql'):
            apply(name)
        for name in local_db.DATA_MIGRATIONS:
            apply(name)
        checks.append('fresh_P0_P1_P2_schema_and_seed_through_017')
        admin = schemas['cms_admin_local']
        business = schemas['ticket_local']
        # All changed rows below belong to these newly created test schemas.
        local_db.mysql_query(f"UPDATE {admin}.AdminUsers SET Username='edited-admin',PasswordHash='11111111111111111111111111111111' WHERE UserID=1; DELETE FROM {admin}.AdminUserFunctionRights WHERE UserID=2 AND FunctionID=12; UPDATE {admin}.AdminFunctions SET OrderNo=99 WHERE FunctionID=41; UPDATE {business}.Halls SET HallName='edited hall' WHERE HallId=2; UPDATE {business}.SchedulePrices SET Price=123456 WHERE ScheduleId=1; DELETE FROM {business}.ShowSeats WHERE ScheduleId=1 LIMIT 1;")
        tables = [admin + '.' + name for name in ('AdminUsers', 'AdminUserFunctionRights', 'AdminFunctions')]
        tables += [business + '.' + name for name in ('Halls', 'Shows', 'ShowSchedules', 'SchedulePrices', 'ShowSeats', 'Banners', 'NewsArticles')]
        checksum_sql = 'CHECKSUM TABLE ' + ','.join(tables) + ';'
        before = local_db.mysql_query(checksum_sql)
        if 'NULL' in before or len(before.splitlines()) != len(tables):
            raise RuntimeError('Table checksums are unavailable; cannot claim replay preservation.')
        skipped = local_db.data_migrations_to_skip(versions())
        if skipped != set(local_db.DATA_MIGRATIONS):
            raise RuntimeError('Applied data migration was not recognized by its version marker.')
        for name in local_db.DATA_MIGRATIONS:
            if name not in skipped:
                apply(name)
        if before != local_db.mysql_query(checksum_sql):
            raise RuntimeError('Replay altered run-owned edits/grants/prices/deleted seats.')
        checks.append('replay_preserves_names_password_grants_menu_prices_and_deleted_seats')
        state = versions()
        state['ticket_local'].remove('3')
        if '015-performance-seed.sql' in local_db.data_migrations_to_skip(state):
            raise RuntimeError('A genuinely missing P2 seed would be skipped.')
        checks.append('missing_version_remains_pending')
    finally:
        for name in reversed(created):
            local_db.mysql_query('DROP DATABASE ' + name + ';')
    for name in created:
        if local_db.mysql_query("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='" + name + "';") != '0':
            raise RuntimeError('Run-owned schema cleanup was not verified.')
    report = {'result': 'PASS', 'checks': checks, 'fixture_run': run, 'cleanup_verified': True, 'user_schemas_mutated': False}
    (local_db.RUNTIME / 'seed-replay-test.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(report))


if __name__ == '__main__':
    main()
