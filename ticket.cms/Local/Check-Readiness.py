"""Dependency readiness, independent of the eight application liveness endpoints."""

import argparse
import datetime
import json
from pathlib import Path
import sys

from local_services import LocalS3, redis_ping, seed_image

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT / 'Database'))
import local_db


def check(seed_media=False):
    result = {}
    database_step = 'instance_identity'
    try:
        local_db.verify_instance()
        database_step = 'schema_versions_through_017_019'
        versions = local_db.mysql_query('SELECT Version FROM ticket_local.SchemaVersions ORDER BY Version;').splitlines()
        admin_versions = local_db.mysql_query('SELECT Version FROM cms_admin_local.SchemaVersions ORDER BY Version;').splitlines()
        if not {'1', '2', '3', '4', '5'}.issubset(versions) or '5' not in admin_versions:
            raise RuntimeError('Required local schema migrations through 019/017 are missing.')
        database_step = 'procedure_inventory'
        counts = local_db.mysql_query("SELECT COUNT(*) FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='cms_admin_local' AND ROUTINE_TYPE='PROCEDURE'; SELECT COUNT(*) FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_TYPE='PROCEDURE';").splitlines()
        if int(counts[0]) < 21 or int(counts[1]) < 134:
            raise RuntimeError('Required local procedures are missing.')
        result['database'] = {'status': 'READY', 'business_versions': versions, 'admin_versions': admin_versions}
    except Exception as error:
        result['database'] = {'status': 'FAIL', 'step': database_step, 'error_type': type(error).__name__,
                              'recovery': 'Check local_db.py status/migration-plan; apply only reviewed missing migrations. Never reset user data.'}
    try:
        redis_ping()
        result['redis'] = {'status': 'READY'}
    except Exception as error:
        result['redis'] = {'status': 'FAIL', 'step': 'PING_127.0.0.1_6480', 'error_type': type(error).__name__}
    try:
        storage = LocalS3()
        status, _ = storage.request('GET', query='list-type=2&max-keys=0')
        if status != 200:
            raise RuntimeError('Local S3 bucket is not ready.')
        result['storage'] = {'status': 'READY'}
        if seed_media and result['database']['status'] == 'READY':
            result['media_seed'] = seed_image(storage, (ROOT / 'Database/Assets/local-placeholder.png').read_bytes())
    except Exception as error:
        result['storage'] = {'status': 'FAIL', 'step': 'local_bucket_or_media_seed', 'error_type': type(error).__name__}
    result['result'] = 'PASS' if all(result[name]['status'] == 'READY' for name in ('database', 'redis', 'storage')) else 'FAIL'
    result['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
    return result


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--seed-media', action='store_true')
    args = parser.parse_args()
    report = check(args.seed_media)
    runtime = ROOT / '.runtime'
    runtime.mkdir(exist_ok=True)
    (runtime / 'readiness.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(report))
    raise SystemExit(0 if report['result'] == 'PASS' else 1)
