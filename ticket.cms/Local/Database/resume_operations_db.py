"""Resume an existing verified workspace data directory without init/bootstrap/migrations."""
import datetime
import json
import re
import socket
import subprocess
import time

import local_db


def main():
    credentials=local_db.load_credentials()
    data=local_db.DATA.resolve()
    if data != (local_db.ROOT/'.runtime/data').resolve() or not (data/'mysql').is_dir():
        raise RuntimeError('Existing workspace data directory required.')
    config=(data/'auto.cnf').read_text(encoding='utf-8')
    if not re.search(r'^server-uuid=[0-9a-f-]{36}$',config,re.MULTILINE):
        raise RuntimeError('Existing server UUID marker required.')
    if not (local_db.RUNTIME/'mysql.pid').read_text(encoding='utf-8').strip().isdigit():
        raise RuntimeError('Prior workspace PID marker required.')
    with socket.socket() as probe:
        probe.bind((local_db.HOST,local_db.PORT))
    executable=local_db.MYSQL_BIN/'mysqld.exe'
    arguments=[str(executable),'--no-defaults','--basedir='+local_db.MYSQL_BIN.parent.as_posix(),
        '--datadir='+data.as_posix(),'--mysqlx=OFF','--skip-log-bin','--event-scheduler=OFF','--default-time-zone=+07:00',
        '--log-error='+(local_db.RUNTIME/'mysql-error.log').resolve().as_posix(),'--port='+str(local_db.PORT),
        '--bind-address='+local_db.HOST,'--skip-name-resolve','--secure-file-priv=NULL','--local-infile=OFF',
        '--skip-external-locking','--pid-file='+(local_db.RUNTIME/'mysql.pid').resolve().as_posix()]
    with (local_db.RUNTIME/'mysql-resume-console.log').open('ab') as log:
        process=subprocess.Popen(arguments,cwd=local_db.ROOT,stdin=subprocess.DEVNULL,stdout=log,stderr=log,
            creationflags=subprocess.CREATE_NO_WINDOW)
    report={'state':'STARTING','process_id':process.pid,'executable':str(executable),'started_at_utc':datetime.datetime.now(datetime.timezone.utc).isoformat(),
        'bootstrap_run':False,'migrations_run':False}
    target=local_db.RUNTIME/'operations-db-process.json'
    target.write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
    deadline=time.monotonic()+45
    while time.monotonic()<deadline:
        if process.poll() is not None:
            raise RuntimeError('Existing workspace MySQL exited; inspect private local logs.')
        try:
            local_db.verify_instance()
            report['state']='RUNNING_VERIFIED'
            report['business_version']=int(local_db.mysql_query('SELECT MAX(Version) FROM ticket_local.SchemaVersions;'))
            report['business_procedures']=int(local_db.mysql_query("SELECT COUNT(*) FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_TYPE='PROCEDURE';"))
            report['admin_version']=int(local_db.mysql_query('SELECT MAX(Version) FROM cms_admin_local.SchemaVersions;'))
            target.write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
            print(json.dumps(report))
            return 0
        except RuntimeError:
            time.sleep(.3)
    raise RuntimeError('Workspace DB readiness timed out; retain recorded process, do not start a duplicate.')


if __name__=='__main__':
    raise SystemExit(main())
