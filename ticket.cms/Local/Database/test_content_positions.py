"""Unique content display order: owned SP fixtures, conflict rollback and concurrency."""

from concurrent.futures import ThreadPoolExecutor
import datetime
import hashlib
import json
from pathlib import Path
import uuid

import local_db


def main():
    local_db.verify_instance()
    owner = 'positions-' + uuid.uuid4().hex
    contracts = {item['sp']: item['parameters'] for item in json.loads((Path(__file__).with_name('p1-contracts.json')).read_text(encoding='utf-8'))['implemented']}
    report = {'result': 'IN_PROGRESS', 'owner': owner, 'modules': [], 'failures': []}

    def call(name, values):
        arguments = []
        outputs = []
        for index, parameter in enumerate(contracts[name]):
            key = parameter['name']
            if parameter['direction'] == 'OUT':
                variable = '@out' + str(index)
                arguments.append(variable)
                outputs.append("'" + key + "'," + variable)
            else:
                value = values.get(key)
                arguments.append('NULL' if value is None else str(value) if isinstance(value, int) else 'CONVERT(0x' + value.encode('utf-8').hex() + ' USING utf8mb4)')
        sql = 'USE ticket_local; CALL ' + name + '(' + ','.join(arguments) + '); SELECT JSON_OBJECT(' + ','.join(outputs) + ');'
        return json.loads(local_db.mysql_query(sql).splitlines()[-1])

    def check(value, label):
        if not value:
            report['failures'].append(label)

    try:
        for module, table, key, field, maximum in (
            ('Staff', 'StaffMembers', 'StaffID', 'FullName', 8),
            ('Sponsor', 'Sponsors', 'SponsorID', 'SponsorName', 10),
        ):
            prefix = 'CMS_SP_' + module + '_'
            columns = local_db.mysql_query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
            pairs = ','.join("'" + column + "'," + column for column in columns)
            snapshot = 'SELECT JSON_OBJECT(' + pairs + ') FROM ticket_local.' + table + " WHERE COALESCE(CreatedBy,'')<>'" + owner + "' ORDER BY " + key + ';'
            before = hashlib.sha256(local_db.mysql_query(snapshot).encode('utf-8')).hexdigest()
            slots = {int(value) for value in local_db.mysql_query('SELECT DisplayOrder FROM ticket_local.' + table + ' WHERE NOT IsDeleted;').splitlines()}
            free = [value for value in range(1, maximum + 1) if value not in slots]
            if len(free) < 2:
                raise RuntimeError('Two free run-owned test positions are required; no user data was changed.')
            values = {'p_' + field: owner + '-A', 'p_Title': 'Run-owned position test', 'p_DisplayOrder': free[0], 'p_CreatedBy': owner, 'p_UpdatedBy': owner}
            names = {owner + '-' + suffix for suffix in 'ABCDEF'}
            try:
                first = call(prefix + 'Insert', values)
                first_id = first.get('p_New' + key)
                check(first['p_ResponseCode'] == 1 and first_id, module + ':create-first')
                if not first_id:
                    continue
                duplicate = call(prefix + 'Insert', dict(values, **{'p_' + field: owner + '-B'}))
                check(duplicate['p_ResponseCode'] == -3, module + ':duplicate-insert')
                local_db.mysql_query('UPDATE ticket_local.' + table + " SET Status='HIDDEN' WHERE " + key + '=' + str(first_id) + " AND CreatedBy='" + owner + "';")
                hidden_conflict = call(prefix + 'Insert', dict(values, **{'p_' + field: owner + '-B'}))
                check(hidden_conflict['p_ResponseCode'] == -3, module + ':hidden-row-keeps-position')
                local_db.mysql_query('UPDATE ticket_local.' + table + " SET Status='ACTIVE' WHERE " + key + '=' + str(first_id) + " AND CreatedBy='" + owner + "';")
                second = call(prefix + 'Insert', dict(values, p_DisplayOrder=free[1], **{'p_' + field: owner + '-C'}))
                second_id = second.get('p_New' + key)
                check(second['p_ResponseCode'] == 1 and second_id, module + ':create-second')
                conflict = call(prefix + 'Update', dict(values, **{'p_' + key: first_id, 'p_DisplayOrder': free[1]}))
                check(conflict['p_ResponseCode'] == -3, module + ':duplicate-update')
                position = local_db.mysql_query('SELECT DisplayOrder FROM ticket_local.' + table + ' WHERE ' + key + '=' + str(first_id) + " AND CreatedBy='" + owner + "';")
                check(position == str(free[0]), module + ':failed-update-preserves-position')
                self_update = call(prefix + 'Update', dict(values, **{'p_' + key: first_id}))
                check(self_update['p_ResponseCode'] == 1, module + ':self-update')
                deleted = call(prefix + 'Delete', {'p_' + key: first_id, 'p_DeletedBy': owner})
                check(deleted['p_ResponseCode'] == 1, module + ':soft-delete')
                reused = call(prefix + 'Insert', dict(values, **{'p_' + field: owner + '-D'}))
                check(reused['p_ResponseCode'] == 1, module + ':reuse-soft-deleted-position')
                # Remove only this run's B/D records to make the same slot free for the race.
                local_db.mysql_query('DELETE FROM ticket_local.' + table + " WHERE CreatedBy='" + owner + "' AND " + field + " IN ('" + owner + "-B','" + owner + "-D');")
                with ThreadPoolExecutor(max_workers=2) as pool:
                    futures = [pool.submit(call, prefix + 'Insert', dict(values, **{'p_' + field: owner + '-' + suffix})) for suffix in 'EF']
                    codes = sorted(future.result()['p_ResponseCode'] for future in futures)
                check(codes == [-3, 1], module + ':concurrent-insert-only-one-wins')
                report['modules'].append({'module': module, 'checks': 10, 'concurrent_codes': codes})
            finally:
                # Only exact names + run actor are eligible, never old seed IDs or another run.
                in_names = ','.join("'" + name + "'" for name in sorted(names))
                local_db.mysql_query('DELETE FROM ticket_local.' + table + " WHERE CreatedBy='" + owner + "' AND " + field + ' IN (' + in_names + ');')
                remaining = local_db.mysql_query('SELECT COUNT(*) FROM ticket_local.' + table + " WHERE CreatedBy='" + owner + "';")
                check(remaining == '0', module + ':cleanup')
                check(before == hashlib.sha256(local_db.mysql_query(snapshot).encode('utf-8')).hexdigest(), module + ':user-rows-unchanged')
        report['result'] = 'FAIL' if report['failures'] else 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['error_type'] = type(error).__name__
    report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
    report['cleanup_verified'] = not any(item.endswith(':cleanup') for item in report['failures']) and 'error_type' not in report
    report['user_rows_unchanged_verified'] = not any(item.endswith(':user-rows-unchanged') for item in report['failures']) and 'error_type' not in report
    (local_db.RUNTIME / 'content-positions-test.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(report))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
