"""M4 real local CMS/API/Chrome acceptance; no checkout or fabricated sold/held stock."""
import datetime
import json
import secrets
import subprocess
import time
import urllib.parse
import urllib.request

from content_acceptance import CmsSession
from operations_http import OperationsFixture
from operations_testing import sql_value as value
import local_db


def main():
    fixture=OperationsFixture('schedule')
    q,admin,run=fixture.q,fixture.admin,fixture.run
    report={'result':'IN_PROGRESS','fixture_run':run,'checks':[]}
    staff=CmsSession()

    def check(condition,label):
        if not condition:
            raise RuntimeError(label)
        report['checks'].append(label)

    def row(identifier):
        return json.loads(q("SELECT JSON_OBJECT('status',Status,'notes',Notes,'actor',ModifiedBy,'deleted',IsDeleted) FROM ticket_local.ShowSchedules WHERE ScheduleId="+str(identifier)+';'))

    def update_fields(identifier):
        return json.loads(q("SELECT JSON_OBJECT('ScheduleId',ScheduleId,'HallId',HallId,'StartTime',DATE_FORMAT(StartTime,'%Y-%m-%dT%H:%i:%s'),'EndTime',DATE_FORMAT(EndTime,'%Y-%m-%dT%H:%i:%s'),'OpenSaleTime',DATE_FORMAT(OpenSaleTime,'%Y-%m-%dT%H:%i:%s'),'CloseSaleTime',DATE_FORMAT(CloseSaleTime,'%Y-%m-%dT%H:%i:%s'),'CheckInTime',CheckInTime,'CheckInEndTime',CheckInEndTime,'Duration',Duration,'ResponsibleStaff',ResponsibleStaff,'Notes',Notes,'ModifiedBy','forged') FROM ticket_local.ShowSchedules WHERE ScheduleId="+str(identifier)+';'))

    def config(identifier):
        return q('SELECT JSON_ARRAY(HallId,StartTime,EndTime,OpenSaleTime,CloseSaleTime,CheckInTime,CheckInEndTime,Duration) FROM ticket_local.ShowSchedules WHERE ScheduleId='+str(identifier)+'; SELECT JSON_ARRAY(SeatID,HallSeatTypeId,Pos_X,Pos_Y,Width,Height) FROM ticket_local.LocalScheduleSeatSnapshots WHERE ScheduleId='+str(identifier)+' ORDER BY SeatID; SELECT JSON_ARRAY(ItemID,Price) FROM ticket_local.SchedulePrices WHERE ScheduleId='+str(identifier)+' ORDER BY ItemID;')

    def browser(identifier,sale=False):
        child=subprocess.run(['node',str(local_db.ROOT.parent/'Browser/operations-browser.cjs'),'schedule',run,str(identifier)]+(['sale'] if sale else []),capture_output=True,text=True,encoding='utf-8',timeout=240,creationflags=subprocess.CREATE_NO_WINDOW)
        result=json.loads(child.stdout.strip().splitlines()[-1]) if child.stdout.strip() else {'result':'FAIL','failed_check':'Missing browser summary'}
        report['sale_browser' if sale else 'ready_browser']=result
        check(child.returncode==0 and result.get('result')=='PASS','Chrome '+('sale metadata/unlock without price' if sale else 'READY metadata/price/lock')+' save and reload pass')

    def wait_clock(identifier,state):
        start=time.monotonic()
        while time.monotonic()-start<36:
            if row(identifier)['status']==state:
                report.setdefault('clock_seconds',[]).append(round(time.monotonic()-start,2))
                check(True,'Local clock persists '+state+' within 36 seconds')
                return
            time.sleep(.3)
        raise RuntimeError('Local clock did not persist '+state+' within 36 seconds')

    def grant(read=True,update=False):
        data={'UserId':fixture.staff_id}
        if read:
            data.update({'ListAddGrant[0].FunctionId':function_id,'ListAddGrant[0].IsGrant':'true','ListAddGrant[0].IsUpdate':str(update).lower()})
        result=fixture.post('Home/SaveGrantUser',data)
        check(result.get('ResponseCode')==1,'Grant/revoke only owned staff')

    def public_ids():
        request=urllib.request.Request('http://localhost:5614/apis-home/v1.0/GetHomeShows?operations='+run+str(time.monotonic_ns()),data=b'{"Limit":50,"CategoryID":1}',headers={'Content-Type':'application/json'})
        opener=urllib.request.build_opener(urllib.request.ProxyHandler({}))
        with opener.open(request,timeout=15) as response:
            fixture.extra_requests+=1
            result=json.load(response)
        check(result.get('ResponseCode')==1,'Public home read succeeds')
        return [item['ShowID'] for item in result.get('Data') or []]

    try:
        fixture.create_resources()
        check(fixture.api('GetScheduleList',{'PageIndex':1,'PageSize':10},actor=False)[0]==401,'Anonymous direct API read denied')
        anonymous=CmsSession()
        check(anonymous.request(5610,'Schedule/ScheduleGetList')[1]=='/Account/FormLogin','Anonymous CMS read denied')
        fields,start=fixture.schedule_fields()
        check(admin.request(5610,'Schedule/SaveDataSchedule',fields,csrf=False)[0]==400,'Schedule creation requires CSRF')
        check(fixture.post('Schedule/SaveDataSchedule',dict(fields,CheckInTime='invalid')).get('ResponseCode',0)<0,'Invalid check-in format rejected before DB')
        identifier=fixture.create_schedule(fields,start)
        check(identifier>0 and q('SELECT CONCAT(COUNT(*),\'|\',SUM(CheckInTime IS NULL AND CheckInEndTime IS NULL)) FROM ticket_local.ShowSchedules WHERE ScheduleId='+str(identifier)+';')=='1|1','Create accepts complete omission of optional check-in window')
        check(fixture.post('Schedule/SaveDataSchedule',fields).get('ResponseCode',0)<0,'Duplicate overlapping create rejected')
        check(q('SELECT COUNT(*) FROM ticket_local.ShowSchedules WHERE HallId='+str(fixture.hall)+';')=='1','Failed overlap leaves no partial schedule')
        for action,data in [('SaveDataScheduleStep2',{'ScheduleId':identifier,'ListItems[0].ItemID':1,'ListItems[0].Price':0}),('LockSeats',{'ScheduleId':identifier,'SeatIdsJson':'[]'}),('ChangeStatus',{'ScheduleID':identifier,'Status':'PAUSED'}),('DeleteSchedule',{'ScheduleId':identifier})]:
            check(admin.request(5610,'Schedule/'+action,data,csrf=False)[0]==400,'CSRF enforced: '+action)
        browser(identifier)
        check(row(identifier)['notes']==run+'-browser','Browser metadata persisted in DB')
        item=int(q('SELECT ItemID FROM ticket_local.LocalScheduleTypeSnapshots WHERE ScheduleId='+str(identifier)+" AND SeatTypeName='VIP';"))
        check(q('SELECT Price FROM ticket_local.SchedulePrices WHERE ScheduleId='+str(identifier)+' AND ItemID='+str(item)+';')=='150000','Browser override price persisted exactly')
        check(q("SELECT COUNT(*) FROM ticket_local.ShowSeats WHERE ScheduleId="+str(identifier)+" AND Status='BLOCKED' AND LockReason='Browser owned reason' AND LockedBy="+value(fixture.actor)+';')=='1','Browser lock reason and canonical actor persisted')
        result=fixture.api('GetScheduleById',{'ScheduleId':identifier})[1]
        info=result.get('Data',{}).get('ScheduleInfo',{})
        check(result.get('ResponseCode')==1 and info.get('TotalSeats')==3 and info.get('BlockedSeats')==1 and info.get('FillRate')==0 and info.get('CanConfigure') is True,'API totals and READY policy flags match stock')
        status,_,content=admin.request(5610,'Schedule/GetCalendarEvents?'+urllib.parse.urlencode({'date':start.strftime('%Y-%m-%dT00:00:00'),'ShowID':fixture.show,'HallId':fixture.hall,'Status':'ALL'}))
        check(status==200 and any(str(event['id'])==str(identifier) for event in json.loads(content)),'Calendar returns the same owned schedule under show/hall filters')
        check(admin.request(5610,'Schedule/ScheduleGetList?FromDate=invalid')[0]==400,'Invalid list date rejected')
        q("UPDATE ticket_local.ShowSchedules SET Status='READY',OpenSaleTime=NOW()-INTERVAL 1 HOUR WHERE ScheduleId="+str(identifier)+' AND CreatedBy='+value(fixture.actor)+';')
        wait_clock(identifier,'OPEN_SALE')
        before=config(identifier)
        price_data={'ScheduleId':identifier,'ListItems[0].ItemID':item,'ListItems[0].Price':1}
        check(fixture.post('Schedule/SaveDataScheduleStep2',price_data).get('ResponseCode',0)<0 and config(identifier)==before,'OPEN_SALE reprice denied without changing price/snapshot')
        bad=update_fields(identifier)
        bad['Duration']=61
        check(fixture.api('UpdateSchedule',bad)[1].get('ResponseCode',0)<0 and config(identifier)==before,'Direct API cannot change configuration during sale')
        status,_,content=admin.request(5610,'Show/ShowGetList?'+urllib.parse.urlencode({'Keyword':run,'PageIndex':1,'PageSize':10}))
        check(status==200 and b'data-performance-status="OPEN_SALE"' in content,'Show label prioritizes actual OPEN_SALE schedule')
        check(fixture.show in public_ids(),'Ready show with active schedule appears on local public home')
        check(fixture.post('Schedule/ChangeStatus',{'ScheduleID':identifier,'Status':'PAUSED'}).get('ResponseCode')==1,'Local pause succeeds without financial or notification branch')
        check(fixture.post('Schedule/ChangeStatus',{'ScheduleID':identifier,'Status':'OPEN_SALE'}).get('ResponseCode')==1,'Local resume succeeds inside sale window')
        browser(identifier,sale=True)
        check(config(identifier)==before and row(identifier)['notes']==run+'-sale-browser','Sale browser changes notes/locks while all configuration and prices stay fixed')
        check(q("SELECT COUNT(*) FROM ticket_local.ShowSeats WHERE ScheduleId="+str(identifier)+" AND Status='BLOCKED';")=='0','Sale browser full desired snapshot unlocks all previously blocked seats')
        q("UPDATE ticket_local.ShowSchedules SET Status='PAUSED',CloseSaleTime=NOW()-INTERVAL 1 SECOND WHERE ScheduleId="+str(identifier)+' AND CreatedBy='+value(fixture.actor)+';')
        wait_clock(identifier,'CLOSE_SALE')
        before=config(identifier)
        check(fixture.post('Schedule/LockSeats',{'ScheduleId':identifier,'SeatIdsJson':'[]'}).get('ResponseCode',0)<0,'CLOSE_SALE refuses lock/unlock even empty snapshot')
        metadata=update_fields(identifier)
        metadata['Notes']=run+'-denied'
        check(fixture.api('UpdateSchedule',metadata)[1].get('ResponseCode',0)<0 and config(identifier)==before and row(identifier)['notes']==run+'-sale-browser','Closed sale rejects metadata as well as configuration')
        check(fixture.post('Schedule/ChangeStatus',{'ScheduleID':identifier,'Status':'CANCELED','CancelReason':' '}).get('ResponseCode',0)<0,'Cancellation requires nonempty reason')
        check(fixture.post('Schedule/ChangeStatus',{'ScheduleID':identifier,'Status':'CANCELED','CancelReason':run+'-cancel'}).get('ResponseCode')==1,'Unused pre-performance schedule cancels without refund')
        check(row(identifier)['status']=='CANCELED' and fixture.show not in public_ids(),'Canceled schedule hidden from public home')
        check(fixture.post('Schedule/DeleteSchedule',{'ScheduleId':identifier}).get('ResponseCode',0)<0,'Canceled schedule cannot be deleted again')
        fields2,start2=fixture.schedule_fields(days=3)
        second=fixture.create_schedule(fields2,start2)
        password='Aa1!'+secrets.token_hex(18)
        admin.open_page('Home/ManagerUser')
        check(fixture.post('Home/SaveDataUser',{'Username':run,'FullName':run,'Email':run+'@example.invalid','Password':password,'ConfirmPassword':password,'Status':'true','IsAdministrator':'false'}).get('ResponseCode')==1,'Create owned staff for rights matrix')
        fixture.staff_id=int(q('SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='+value(run)+' AND CreatedUser='+value(fixture.actor)+';'))
        function_id=int(q("SELECT FunctionID FROM cms_admin_local.AdminFunctions WHERE ActionName='ScheduleManager';"))
        grant()
        staff.login(run,password)
        staff.open_page('Schedule/ScheduleManager')
        check(staff.request(5610,'Schedule/ScheduleGetDetail?ScheduleId='+str(second)+'&Readonly=false')[0]==200,'Read-only staff may open detail while server forces read-only mode')
        check(staff.request(5610,'Schedule/LockSeats',{'ScheduleId':second,'SeatIdsJson':'[]'})[1]=='/forbidden' and fixture.api('LockSeats',{'ScheduleId':second,'SeatIdsJson':'[]'},actor=(fixture.staff_id,run))[0]==403,'Read-only staff denied CMS and API mutation')
        grant(update=True)
        denied_fields,_=fixture.schedule_fields(days=4)
        check(staff.request(5610,'Schedule/SaveDataSchedule',denied_fields)[1]=='/forbidden','Update-only staff cannot use combined route to create a schedule')
        edit=dict(fields2,ScheduleId=second,Notes=run+'-staff',ModifiedBy='forged')
        check(fixture.post('Schedule/SaveDataSchedule',edit,staff).get('ResponseCode')==1 and row(second)['actor']==run,'Granted update uses authenticated staff actor, not forged field')
        grant(read=False)
        check(staff.request(5610,'Schedule/SaveDataSchedule',edit)[1]=='/forbidden' and fixture.api('UpdateSchedule',update_fields(second),actor=(fixture.staff_id,run))[0]==403,'Revocation immediately denies existing CMS session and direct API')
        admin.open_page('Schedule/ScheduleManager')
        check(fixture.post('Schedule/DeleteSchedule',{'ScheduleId':second}).get('ResponseCode')==1 and row(second)['deleted']==1,'Unused READY schedule soft-deletes with history retained')
        check(q("SELECT COUNT(*) FROM ticket_local.ScheduleActionLog WHERE ScheduleId="+str(identifier)+" AND Action='CANCEL' AND Reason="+value(run+'-cancel')+' AND ActionBy='+value(fixture.actor)+';')=='1','Cancellation audit stores reason and canonical actor once')
        report['result']='PASS'
    except Exception as error:
        report['result']='FAIL'
        report['failed_check']=str(error) if isinstance(error,RuntimeError) else type(error).__name__
    finally:
        try:
            report.update(fixture.cleanup())
            if not all(report.get(key) for key in ('existing_data_and_rights_preserved','existing_audit_preserved','fixtures_cleaned')):
                report['result']='FAIL'
        except Exception as error:
            report['result']='FAIL'
            report['cleanup_error']=str(error) if isinstance(error,RuntimeError) else type(error).__name__
        report['requests']=admin.requests+staff.requests+fixture.extra_requests
        report['updated_at']=datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        encoded=json.dumps(report,indent=2)+'\n'
        for name in ('schedule-operations-http.json','schedule-operations-http-'+run+'.json'):
            (local_db.RUNTIME/name).write_text(encoded,encoding='utf-8')
        print(json.dumps({k:v for k,v in report.items() if k!='checks'}|{'checks':len(report['checks'])}))
    return 0 if report['result']=='PASS' else 1


if __name__=='__main__':
    raise SystemExit(main())
