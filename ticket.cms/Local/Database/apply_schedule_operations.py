"""Apply030 only after exact policy/snapshot evidence; retain existing business rows and rights."""
import datetime
import hashlib
import json

from build_hall_operations_sql import procedure
from build_schedule_operations_sql import ROOT, NAMES, NEW_NAMES, TABLES, VIEWS, FUNCTIONS, VERSION, DESCRIPTION, generate
import local_db
from operations_testing import snapshot


def main():
    local_db.verify_instance()
    q, sql = local_db.mysql_query, generate()
    digest = hashlib.sha256(sql.encode()).hexdigest()
    evidence = json.loads((local_db.RUNTIME/'schedule-operations-isolated.json').read_text(encoding='utf-8'))
    if sql != (ROOT/'030-schedule-operations.sql').read_text(encoding='utf-8') or evidence.get('result')!='PASS' or evidence.get('candidate_sha256')!=digest or not evidence.get('fixture_cleaned') or not evidence.get('working_data_rights_routines_preserved'):
        raise RuntimeError('Exact clean isolated evidence required; nothing applied.')
    if set(evidence.get('view_postimage_hashes',{}))!=set(VIEWS) or set(evidence.get('function_postimage_hashes',{}))!=set(FUNCTIONS):
        raise RuntimeError('Postimage evidence missing.')
    version = q('SELECT Description FROM ticket_local.SchemaVersions WHERE Version=15;')
    if version and version!=DESCRIPTION:
        raise RuntimeError('Version15 collision.')
    if q('SELECT COUNT(*) FROM ticket_local.SchemaVersions WHERE Version=14;')!='1':
        raise RuntimeError('Preceding migration missing.')
    if q("SELECT @@session.time_zone;")!='+07:00':
        raise RuntimeError('Vietnam business clock required.')
    if q('SELECT COUNT(*) FROM ticket_local.ShowSeats ss JOIN ticket_local.ShowSchedules s ON s.ScheduleId=ss.ScheduleId JOIN ticket_local.SeatMap m ON m.SeatID=ss.SeatID WHERE m.HallId<>s.HallId;')!='0':
        raise RuntimeError('Existing stock/source hall mismatch; preserve data for review.')
    normalize=lambda body: ''.join(body.split())
    bodies, signatures, candidates={}, {}, {}
    for name in list(NAMES)+list(NEW_NAMES):
        block=procedure(sql,name)
        candidates[name]=block[block.index('main: BEGIN'):block.rindex('END$$')+3]
        bodies[name]=q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='"+name+"';")
        signatures[name]=q("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='"+name+"' ORDER BY ORDINAL_POSITION;")
        if not version and name in NEW_NAMES:
            if bodies[name]:
                raise RuntimeError('New procedure collision: '+name)
            continue
        valid=normalize(bodies[name])==normalize(candidates[name]) if version else hashlib.sha256(normalize(bodies[name]).encode()).hexdigest()==evidence['preimage_hashes'].get(name)
        if not valid:
            raise RuntimeError('Routine drift: '+name)
        if normalize(block[block.index('CREATE PROCEDURE'):block.index('main: BEGIN')]).lower()!=normalize('CREATE PROCEDURE '+name+'('+','.join(signatures[name].splitlines())+')').lower():
            raise RuntimeError('Signature drift: '+name)
    view_preimages={}
    for name in VIEWS:
        view_preimages[name]=q("SELECT VIEW_DEFINITION FROM information_schema.VIEWS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='"+name+"';")
        if not version and hashlib.sha256(view_preimages[name].encode()).hexdigest()!=evidence['view_preimage_hashes'].get(name):
            raise RuntimeError('View drift: '+name)
    for name in FUNCTIONS:
        definition=q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='"+name+"';")
        if not version and definition:
            raise RuntimeError('Function collision: '+name)
    for name in TABLES:
        exists=q("SELECT COUNT(*) FROM information_schema.TABLES WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='"+name+"';")=='1'
        if not version and exists:
            raise RuntimeError('New snapshot/transaction table collision: '+name)

    def data():
        result={}
        for schema in ('ticket_local','cms_admin_local'):
            tables=q("SELECT TABLE_NAME FROM information_schema.TABLES WHERE TABLE_SCHEMA='"+schema+"' AND TABLE_TYPE='BASE TABLE' ORDER BY TABLE_NAME;").splitlines()
            for table in tables:
                if not version and table.lower() in {name.lower() for name in TABLES}:
                    continue
                result[schema+'.'+table]=snapshot(schema,table,'Version<>15' if schema=='ticket_local' and table.lower()=='schemaversions' else '1=1')
        return result

    baseline=data()
    excluded=','.join("'"+name+"'" for name in list(NAMES)+list(NEW_NAMES)+list(FUNCTIONS))
    others_sql="SELECT ROUTINE_SCHEMA,ROUTINE_NAME,ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA IN ('ticket_local','cms_admin_local') AND ROUTINE_NAME NOT IN ("+excluded+') ORDER BY ROUTINE_SCHEMA,ROUTINE_NAME;'
    views_sql="SELECT TABLE_NAME,VIEW_DEFINITION FROM information_schema.VIEWS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME NOT IN ("+','.join("'"+name+"'" for name in VIEWS)+') ORDER BY TABLE_NAME;'
    others, views=q(others_sql),q(views_sql)
    grants=q("SHOW GRANTS FOR 'ticket_app'@'127.0.0.1';")
    report={'result':'IN_PROGRESS','decision':'DEC-A23','migration':'030-schedule-operations.sql','candidate_sha256':digest,'applied':False}
    try:
        if not version:
            local_db.verify_instance()
            q(sql)
            report['applied']=True
        report['bodies_match']=all(normalize(candidates[name])==normalize(q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='"+name+"';")) for name in candidates)
        report['old_signatures_preserved']=all(signatures[name]==q("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='"+name+"' ORDER BY ORDINAL_POSITION;") for name in NAMES)
        report['function_bodies_match']=all(hashlib.sha256(normalize(q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='"+name+"';")).encode()).hexdigest()==evidence['function_postimage_hashes'][name] for name in FUNCTIONS)
        report['views_match']=all(hashlib.sha256(q("SELECT VIEW_DEFINITION FROM information_schema.VIEWS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='"+name+"';").replace('`ticket_local`','`SCHEMA`').encode()).hexdigest()==evidence['view_postimage_hashes'][name] for name in VIEWS)
        report['user_data_rights_versions_preserved']=baseline==data()
        report['other_routines_preserved']=others==q(others_sql)
        report['other_views_preserved']=views==q(views_sql)
        report['db_grants_preserved']=grants==q("SHOW GRANTS FOR 'ticket_app'@'127.0.0.1';")
        report['version15_matches']=q('SELECT Description FROM ticket_local.SchemaVersions WHERE Version=15;')==DESCRIPTION
        report['snapshot_count']=int(q('SELECT COUNT(*) FROM ticket_local.LocalScheduleSnapshots;'))
        report['seat_snapshot_count']=int(q('SELECT COUNT(*) FROM ticket_local.LocalScheduleSeatSnapshots;'))
        report['snapshot_counts_match']=str(report['snapshot_count'])==q('SELECT COUNT(*) FROM ticket_local.ShowSchedules;') and str(report['seat_snapshot_count'])==q('SELECT COUNT(*) FROM ticket_local.ShowSeats;')
        report['result']='PASS' if all(v for k,v in report.items() if k.endswith(('_match','_matches','_preserved'))) else 'FAIL'
    except Exception as error:
        report['result']='FAIL'
        report['failed_check']=str(error) if isinstance(error,RuntimeError) else type(error).__name__
        if not version and q('SELECT COUNT(*) FROM ticket_local.SchemaVersions WHERE Version=15;')=='0':
            restore=[]
            for name in NAMES:
                restore.append('DROP PROCEDURE IF EXISTS '+name+'$$\nCREATE PROCEDURE '+name+'('+','.join(signatures[name].splitlines())+')\n'+bodies[name]+'$$')
            restore += ['DROP PROCEDURE IF EXISTS '+name+'$$' for name in NEW_NAMES]
            q('USE ticket_local;\nDELIMITER $$\n'+'\n'.join(restore)+'\nDELIMITER ;\n'+'\n'.join('CREATE OR REPLACE VIEW '+name+' AS '+view_preimages[name]+';' for name in VIEWS))
            q('USE ticket_local;\n'+'\n'.join('DROP FUNCTION IF EXISTS '+name+';' for name in reversed(FUNCTIONS)))
            # Retain any populated new table if DDL fails; never discard a captured snapshot or transaction.
            report['new_tables_retained_for_reconciliation']=True
            report['old_routine_preimages_restored']=all(normalize(bodies[name])==normalize(q("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='"+name+"';")) for name in NAMES)
    finally:
        report['completed_at']=datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        (local_db.RUNTIME/'schedule-operations-migration.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
        print(json.dumps(report))
    return 0 if report['result']=='PASS' else 1


if __name__=='__main__':
    raise SystemExit(main())
