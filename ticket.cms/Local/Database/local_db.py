"""Manage one workspace-owned MySQL instance. No remote host/configuration inputs."""

import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import secrets
import socket
import subprocess
import sys
import time
import uuid


ROOT = Path(__file__).resolve().parent
RUNTIME = ROOT / '.runtime'
DATA = RUNTIME / 'data'
PORT = 33407
HOST = '127.0.0.1'
MYSQL_BIN = Path(os.environ.get('ProgramFiles', 'C:/Program Files')) / 'MySQL' / 'MySQL Server 9.7' / 'bin'
MIGRATIONS = (
    '001-schema.sql', '002-contract-support.sql', '003-users.sql',
    '004-functions-groups.sql', '005-rights.sql', '006-logs.sql', '007-seed.sql',
    '008-content-schema.sql', '009-content-procedures.sql', '010-content-seed.sql',
    '011-content-menu.sql', '012-navigation.sql', '013-performance-schema.sql',
    '014-performance-procedures.sql', '015-performance-seed.sql', '016-performance-menu.sql',
    '017-operations-navigation.sql', '018-schedule-for-sale.sql', '019-public-show-visibility.sql',
    '020-content-display-order.sql',
    '021-hall-save-atomic.sql',
    '022-banner-batch-complete.sql',
    '023-site-partner-display-order.sql',
    '024-about-navigation.sql',
    '025-content-read-contracts.sql',
    '026-contact-inbox-date.sql',
    '027-venue-operations.sql',
    '028-hall-operations.sql',
    '029-show-operations.sql',
    '030-schedule-operations.sql',
    '031-customer-operations.sql',
    '032-customer-navigation.sql',
    '033-ticket-operations.sql',
    '034-ticket-navigation.sql',
    '035-operations-date-precision.sql',
    '036-web-customer-auth.sql',
    '037-web-seat-holds.sql',
    '038-web-orders.sql',
    '039-web-gate.sql',
    '040-web-ticket-revoke.sql',
    '041-web-vnpay-offline.sql',
    '042-web-vnpay-auto-issue.sql',
    '043-web-about.sql',
    '044-web-customer-profile.sql',
    '045-web-gate-read.sql',
    '046-web-vouchers.sql',
    '047-web-voucher-transactions.sql',
    '048-voucher-navigation.sql',
    '049-web-vietqr-fixtures.sql',
    '050-web-vietqr-owner-session.sql',
    '051-web-sepay-live.sql',
    '052-web-sepay-auto-order.sql',
    '053-web-ticket-cancellation.sql',
)
DATA_MIGRATIONS = {
    '053-web-ticket-cancellation.sql': ('ticket_local', '35'),
    '052-web-sepay-auto-order.sql': ('ticket_local', '34'),
    '051-web-sepay-live.sql': ('ticket_local', '33'),
    '050-web-vietqr-owner-session.sql': ('ticket_local', '32'),
    '049-web-vietqr-fixtures.sql': ('ticket_local', '31'),
    '048-voucher-navigation.sql': ('cms_admin_local', '9'),
    '043-web-about.sql': ('ticket_local', '26'),
    '044-web-customer-profile.sql': ('ticket_local', '27'),
    '045-web-gate-read.sql': ('ticket_local', '28'),
    '046-web-vouchers.sql': ('ticket_local', '29'),
    '047-web-voucher-transactions.sql': ('ticket_local', '30'),
    '042-web-vnpay-auto-issue.sql': ('ticket_local', '25'),
    '041-web-vnpay-offline.sql': ('ticket_local', '24'),
    '040-web-ticket-revoke.sql': ('ticket_local', '23'),
    '039-web-gate.sql': ('ticket_local', '22'),
    '038-web-orders.sql': ('ticket_local', '21'),
    '037-web-seat-holds.sql': ('ticket_local', '20'),
    '036-web-customer-auth.sql': ('ticket_local', '19'),
    '031-customer-operations.sql': ('ticket_local', '16'),
    '032-customer-navigation.sql': ('cms_admin_local', '7'),
    '033-ticket-operations.sql': ('ticket_local', '17'),
    '034-ticket-navigation.sql': ('cms_admin_local', '8'),
    '035-operations-date-precision.sql': ('ticket_local', '18'),
    '007-seed.sql': ('cms_admin_local', '1'),
    '010-content-seed.sql': ('ticket_local', '2'),
    '011-content-menu.sql': ('cms_admin_local', '2'),
    '012-navigation.sql': ('cms_admin_local', '3'),
    '015-performance-seed.sql': ('ticket_local', '3'),
    '016-performance-menu.sql': ('cms_admin_local', '4'),
    '017-operations-navigation.sql': ('cms_admin_local', '5'),
    '024-about-navigation.sql': ('cms_admin_local', '6'),
}


def data_migrations_to_skip(versions):
    return {name for name, (schema, version) in DATA_MIGRATIONS.items() if version in versions.get(schema, set())}


def migration_plan():
    verify_instance()
    versions = {}
    for schema in ('cms_admin_local', 'ticket_local'):
        exists = mysql_query("SELECT COUNT(*) FROM information_schema.TABLES WHERE TABLE_SCHEMA='" + schema + "' AND TABLE_NAME='SchemaVersions';")
        versions[schema] = set(mysql_query('SELECT Version FROM ' + schema + '.SchemaVersions;').splitlines()) if exists == '1' else set()
    skipped = data_migrations_to_skip(versions)
    return [{'file': name, 'action': 'SKIP_APPLIED_DATA' if name in skipped else 'APPLY'} for name in MIGRATIONS]


def validate_target(host, port, schema):
    # Exact literals also prevent DNS, alternate ports and inherited multi-host strings.
    if host != HOST:
        raise ValueError('Only the fixed loopback host is allowed.')
    if port != PORT:
        raise ValueError('Only the dedicated workspace port is allowed.')
    if schema not in ('cms_admin_local', 'ticket_local'):
        raise ValueError('Only the two local schemas are allowed.')


def load_credentials():
    value = json.loads((RUNTIME / 'credentials.json').read_text(encoding='utf-8'))
    validate_target(value['host'], value['port'], value['schema'])
    for name in ('root_password', 'db_password', 'staff_password'):
        if not value[name].isalnum() or len(value[name]) < 24:
            raise ValueError('Invalid workspace credential format.')
    if not isinstance(value['admin_password'], str) or not value['admin_password'] or not all(32 <= ord(char) <= 126 for char in value['admin_password']):
        raise ValueError('Invalid local CMS password format.')
    value.setdefault('admin_username', 'local.admin')
    if not re.fullmatch(r'[A-Za-z0-9._-]{1,100}', value['admin_username']):
        raise ValueError('Invalid local CMS username format.')
    uuid.UUID(value['instance_id'])
    return value


def mysql_query(sql, *, application=False):
    load_credentials()  # Validate before any process/socket, even for status.
    defaults = RUNTIME / ('app.cnf' if application else 'root.cnf')
    command = [str(MYSQL_BIN / 'mysql.exe'), '--defaults-file=' + str(defaults), '--no-login-paths',
               '--protocol=TCP', '--host=' + HOST, '--port=' + str(PORT), '--connect-timeout=5',
               '--skip-reconnect', '--batch', '--raw', '--skip-column-names', '--default-character-set=utf8mb4']
    child_environment = os.environ.copy()
    child_environment.pop('MYSQL_PWD', None)
    result = subprocess.run(command, input=sql, text=True, encoding='utf-8', capture_output=True,
                            timeout=45, env=child_environment, creationflags=subprocess.CREATE_NO_WINDOW)
    if result.returncode:
        # SQL may contain a generated password; do not echo SQL/driver command or stderr.
        code = re.search(r'ERROR\s+[0-9]+\s+\([A-Z0-9]+\)(?: at line [0-9]+)?', result.stderr)
        raise RuntimeError('Local MySQL command failed: ' + (code.group(0) if code else 'client error') + '. No SQL or credentials were logged.')
    return result.stdout.strip()


def verify_instance():
    credentials = load_credentials()
    # Identity read is the only operation before ownership verification.
    text = mysql_query('SELECT @@datadir, @@port, @@bind_address, @@server_uuid; '
                       'SELECT InstanceID FROM cms_admin_local.LocalInstance WHERE Purpose = \'ticket-local-p0\';')
    lines = text.splitlines()
    if len(lines) != 2:
        raise RuntimeError('Local MySQL ownership marker is missing. Refusing mutations.')
    fields = lines[0].split('\t')
    if len(fields) != 4 or Path(fields[0]).resolve() != DATA.resolve() or fields[1:3] != [str(PORT), HOST]:
        raise RuntimeError('MySQL is not the workspace-owned loopback instance.')
    server_uuid = None
    for line in (DATA / 'auto.cnf').read_text(encoding='utf-8').splitlines():
        if line.startswith('server-uuid='):
            server_uuid = line.split('=', 1)[1].strip()
    if fields[3] != server_uuid or lines[1] != credentials['instance_id']:
        raise RuntimeError('MySQL instance identity mismatch. Refusing mutations.')
    return credentials


def start():
    if not (MYSQL_BIN / 'mysqld.exe').is_file():
        raise RuntimeError('The existing MySQL 9.7 binary is unavailable; nothing was downloaded.')
    if (RUNTIME / 'credentials.json').exists():
        load_credentials()
    with socket.socket() as probe:
        occupied = probe.connect_ex((HOST, PORT)) == 0
    if occupied:
        verify_instance()
        print('The workspace MySQL instance is already running at 127.0.0.1:33407.')
        return

    RUNTIME.mkdir(exist_ok=True)
    if not (RUNTIME / 'credentials.json').exists():
        if DATA.exists() and any(DATA.iterdir()):
            raise RuntimeError('Data exists without credentials. Refusing to initialize or overwrite it.')
        credentials = {
            'host': HOST, 'port': PORT, 'schema': 'cms_admin_local', 'instance_id': str(uuid.uuid4()),
            'root_password': secrets.token_hex(24), 'db_password': secrets.token_hex(24),
            'admin_password': secrets.token_hex(16), 'staff_password': secrets.token_hex(16),
        }
        (RUNTIME / 'credentials.json').write_text(json.dumps(credentials, indent=2) + '\n', encoding='utf-8')
    credentials = load_credentials()
    for name, username, password in [('root', 'local_owner', credentials['root_password']), ('app', 'ticket_app', credentials['db_password'])]:
        (RUNTIME / (name + '.cnf')).write_text(
            '[client]\nuser=' + username + '\npassword=' + password + '\nhost=127.0.0.1\nport=33407\nprotocol=TCP\n', encoding='utf-8')

    data_path = DATA.resolve().as_posix()
    common = ['--no-defaults', '--basedir=' + MYSQL_BIN.parent.as_posix(), '--datadir=' + data_path,
              '--mysqlx=OFF', '--skip-log-bin', '--event-scheduler=OFF', '--default-time-zone=+07:00',
              '--log-error=' + (RUNTIME / 'mysql-error.log').resolve().as_posix()]
    if not (DATA / 'mysql').is_dir():
        if DATA.exists() and any(DATA.iterdir()):
            raise RuntimeError('Partial MySQL initialization exists. Refusing to overwrite data.')
        DATA.mkdir(exist_ok=True)
        result = subprocess.run([str(MYSQL_BIN / 'mysqld.exe'), *common, '--initialize-insecure'],
                                capture_output=True, timeout=90, creationflags=subprocess.CREATE_NO_WINDOW)
        if result.returncode:
            raise RuntimeError('Workspace MySQL initialization failed; inspect .runtime/mysql-error.log.')

    # init-file runs before clients are accepted and is deleted after ownership is verified.
    bootstrap = RUNTIME / 'bootstrap.sql'
    bootstrap.write_text(
        "ALTER USER 'root'@'localhost' IDENTIFIED BY '" + credentials['root_password'] + "';\n"
        "CREATE USER IF NOT EXISTS 'local_owner'@'127.0.0.1' IDENTIFIED BY '" + credentials['root_password'] + "';\n"
        "GRANT ALL PRIVILEGES ON *.* TO 'local_owner'@'127.0.0.1' WITH GRANT OPTION;\n"
        "CREATE DATABASE IF NOT EXISTS cms_admin_local CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;\n"
        "CREATE TABLE IF NOT EXISTS cms_admin_local.LocalInstance (InstanceID CHAR(36) PRIMARY KEY, Purpose VARCHAR(50) NOT NULL, CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6)) ENGINE=InnoDB;\n"
        "INSERT IGNORE INTO cms_admin_local.LocalInstance(InstanceID, Purpose) VALUES ('" + credentials['instance_id'] + "', 'ticket-local-p0');\n",
        encoding='utf-8')
    arguments = [str(MYSQL_BIN / 'mysqld.exe'), *common, '--port=' + str(PORT), '--bind-address=' + HOST,
                 '--skip-name-resolve', '--secure-file-priv=NULL', '--local-infile=OFF', '--skip-external-locking',
                 '--pid-file=' + (RUNTIME / 'mysql.pid').resolve().as_posix(), '--init-file=' + bootstrap.resolve().as_posix()]
    with (RUNTIME / 'mysql-console.log').open('ab') as log:
        process = subprocess.Popen(arguments, cwd=ROOT, stdin=subprocess.DEVNULL, stdout=log, stderr=log,
                                   creationflags=subprocess.CREATE_NO_WINDOW)
    deadline = time.monotonic() + 45
    while time.monotonic() < deadline:
        if process.poll() is not None:
            raise RuntimeError('Workspace MySQL exited; inspect .runtime/mysql-error.log.')
        try:
            verify_instance()
            bootstrap.unlink(missing_ok=True)
            print('Started workspace MySQL at 127.0.0.1:33407; existing services were untouched.')
            return
        except RuntimeError:
            time.sleep(0.25)
    raise RuntimeError('Workspace MySQL did not become ready within 45 seconds.')


def migrate():
    credentials = verify_instance()
    plan = migration_plan()
    db_password = credentials['db_password']
    # These are new accounts on this owned instance only. No global privileges for app.
    mysql_query("CREATE USER IF NOT EXISTS 'ticket_app'@'127.0.0.1' IDENTIFIED BY '" + db_password + "';")
    for item in plan:
        name = item['file']
        if item['action'] == 'SKIP_APPLIED_DATA':
            continue
        verify_instance()
        sql = (ROOT / name).read_text(encoding='utf-8')
        if name == '007-seed.sql':
            admin_hash = hashlib.md5(credentials['admin_password'].encode('ascii')).hexdigest()
            staff_hash = hashlib.md5(credentials['staff_password'].encode('ascii')).hexdigest()
            username_hex = credentials['admin_username'].encode('utf-8').hex()
            sql = "SET @local_admin_username = CONVERT(0x" + username_hex + " USING utf8mb4), @local_admin_hash = '" + admin_hash + "', @local_staff_hash = '" + staff_hash + "';\n" + sql
        try:
            mysql_query(sql)
        except RuntimeError as error:
            raise RuntimeError('Migration ' + name + ': ' + str(error)) from None
    mysql_query("GRANT EXECUTE ON cms_admin_local.* TO 'ticket_app'@'127.0.0.1'; "
                "GRANT SELECT ON cms_admin_local.LocalInstance TO 'ticket_app'@'127.0.0.1'; "
                "GRANT EXECUTE ON ticket_local.* TO 'ticket_app'@'127.0.0.1'; "
                "GRANT SELECT ON ticket_local.NewsArticles TO 'ticket_app'@'127.0.0.1'; "
                "GRANT SELECT ON ticket_local.NewsCategories TO 'ticket_app'@'127.0.0.1';")
    # Explicit config for the isolated test process only. It is not loaded by any app.
    app_config = {
        'host': HOST, 'port': PORT, 'schema': 'cms_admin_local', 'username': 'ticket_app',
        'password': db_password, 'instance_id': credentials['instance_id'],
        'admin_username': credentials['admin_username'],
        'admin_password': credentials['admin_password'], 'staff_password': credentials['staff_password'],
    }
    (RUNTIME / 'contract-test.json').write_text(json.dumps(app_config, indent=2) + '\n', encoding='utf-8')
    settings()
    print('Applied local schema/procedure definitions; previously applied seed/menu data was skipped to preserve edits and revoked grants.')


def settings():
    credentials = verify_instance()
    versions = mysql_query('SELECT Version FROM ticket_local.SchemaVersions ORDER BY Version;').splitlines()
    if not {'1', '2', '3', '4', '5'}.issubset(versions):
        raise RuntimeError('Local P2 migrations through 019 must be applied before exporting application settings; do not reset existing data.')
    disabled_actions = ['Authenticate', 'Register', 'ChangePassword', 'ForgotPassword', 'ResetPassword',
                        'VerifyEmail', 'ResendVerifyEmail', 'ResendOTP', 'SendOTP', 'Checkout',
                        'CheckOutOrderCallback', 'RequestRefund', 'PartnerDebtPayment', 'PartnerDebtPaymentUpdate',
                        'CancelSchedule', 'AutoRefundBySchedule']
    read_actions = ['News_GetTree', 'GetContact', 'GetNewsList', 'GlobalSearch']
    read_routines = mysql_query("SELECT COUNT(*) FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME IN ('CMS_SP_News_GetTree','SP_Contact_Get','SP_News_GetList','SP_B2C_GlobalSearch');")
    blocked_reads = [] if '10' in versions and read_routines == '4' else read_actions
    operations_ready = '15' in versions and mysql_query("SELECT COUNT(*) FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME IN ('CMS_SP_Schedule_Cancel','LocalScheduleEffectiveStatus','LocalScheduleHasTransactions');") == '3'
    disabled_actions += blocked_reads
    auth_file = RUNTIME / 'admin-api-auth.json'
    if not auth_file.exists():
        with auth_file.open('x', encoding='utf-8') as stream:
            json.dump({'AdminApiKey': secrets.token_hex(32), 'AdminActorSigningKey': secrets.token_hex(32)}, stream)
    auth = json.loads(auth_file.read_text(encoding='utf-8'))
    if set(auth) != {'AdminApiKey', 'AdminActorSigningKey'} or any(not re.fullmatch(r'[0-9a-f]{64}', value) for value in auth.values()):
        raise RuntimeError('Invalid private local API authentication settings; refusing to replace them.')
    config = {'Ticket': {'Local': {**auth, 'DisabledActions': disabled_actions,
                                   'DisabledContentActions': blocked_reads + ([] if operations_ready else ['CancelSchedule']) + ['AutoRefundBySchedule'],
                                   'OperationsClockEnabled': operations_ready, 'Database': {
        'Host': HOST, 'Port': PORT, 'Username': 'ticket_app', 'Password': credentials['db_password'],
    }}}}
    (RUNTIME / 'database.settings.json').write_text(json.dumps(config, indent=2) + '\n', encoding='utf-8')
    print('Generated private local database settings; no application was started.')


def status():
    verify_instance()
    rows = mysql_query("SELECT COUNT(*) FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA = 'cms_admin_local' AND ROUTINE_TYPE = 'PROCEDURE'; "
                       "SELECT COUNT(*) FROM cms_admin_local.AdminUsers WHERE NOT IsDeleted; "
                       "SELECT COUNT(*) FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA = 'ticket_local' AND ROUTINE_TYPE = 'PROCEDURE';")
    counts = rows.splitlines()
    print(json.dumps({'host': HOST, 'port': PORT, 'schemas': ['cms_admin_local', 'ticket_local'],
                      'cms_procedures': int(counts[0]), 'active_fixture_users': int(counts[1]),
                      'content_procedures': int(counts[2]), 'applications_started_by_this_tool': False}, indent=2))


def stop():
    verify_instance()
    mysql_query('SHUTDOWN;')
    print('Stopped only the verified workspace-owned MySQL instance. Data was retained.')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('action', choices=('setup', 'start', 'migrate', 'migration-plan', 'settings', 'status', 'stop'))
    action = parser.parse_args().action
    if action == 'migration-plan':
        print(json.dumps(migration_plan(), indent=2))
    elif action == 'setup':
        start()
        migrate()
        status()
    else:
        globals()[action]()


if __name__ == '__main__':
    try:
        main()
    except (RuntimeError, ValueError, OSError, subprocess.TimeoutExpired) as error:
        print(str(error), file=sys.stderr)
        sys.exit(1)
