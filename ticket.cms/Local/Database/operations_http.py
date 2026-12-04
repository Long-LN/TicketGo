"""Owned end-to-end resource fixtures for operations acceptance after snapshot migration030."""
import datetime
import json
import re
import urllib.error
import urllib.request
import uuid

from content_acceptance import CmsSession
import local_admin_auth
import local_db
from operations_testing import sql_value as value, snapshot, working_digest


class OperationsFixture:
    def __init__(self, module):
        if module not in ('schedule', 'customer', 'ticket', 'operations'):
            raise ValueError('Explicit local module required.')
        local_db.verify_instance()
        self.q = local_db.mysql_query
        self.credentials = local_db.load_credentials()
        self.run = module+'-'+uuid.uuid4().hex
        self.actor = self.credentials['admin_username']
        self.admin_id = int(self.q('SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='+value(self.actor)+';'))
        self.admin = CmsSession()
        self.extra_requests = 0
        self.venue, self.hall, self.show, self.staff_id = 0, 0, 0, 0
        self.schedule_ids, self.keys = [], []
        self.planned_starts = []
        self.baseline = working_digest(('LocalOperationsAudit',))
        self.audit_max = int(self.q('SELECT COALESCE(MAX(AuditId),0) FROM ticket_local.LocalOperationsAudit;'))
        self.audit_before = snapshot('ticket_local','LocalOperationsAudit','AuditId<='+str(self.audit_max))
        self.admin.login(self.actor,self.credentials['admin_password'])

    def post(self, route, fields, session=None):
        status, path, body = (session or self.admin).request(5610,route,fields)
        if status!=200 or path!='/'+route:
            raise RuntimeError('Authenticated CMS response mismatch: '+route+' ('+str(status)+')')
        return json.loads(body)

    def api(self, action, fields, actor=True):
        path='/v1.0/'+action
        headers={'Content-Type':'application/json'}
        if actor:
            headers.update(local_admin_auth.headers(*(actor if isinstance(actor,tuple) else (self.admin_id,self.actor)),path))
        request=urllib.request.Request('http://localhost:5611'+path,data=json.dumps(fields).encode(),headers=headers)
        opener=urllib.request.build_opener(urllib.request.ProxyHandler({}),NoRedirect())
        try:
            response=opener.open(request,timeout=20)
        except urllib.error.HTTPError as error:
            response=error
        with response:
            self.extra_requests+=1
            return response.status,json.loads(response.read() or b'{}')

    def create_resources(self, seat_count=3, vip_price=100, vip_count=2):
        if not 1 <= seat_count <= 20 or not 0 <= vip_count <= seat_count or not isinstance(vip_price, int) or vip_price < 0:
            raise ValueError('Small explicit operation fixture required.')
        self.admin.open_page('Venue/VenueManager')
        result=self.post('Venue/Create',{'VenueName':self.run,'VenueAddr':'Local acceptance','Status':'ACTIVE'})
        if result.get('ResponseCode')!=1:
            raise RuntimeError('Owned venue create failed.')
        self.venue=int(result['Data']['NewVenueID'])
        self.admin.open_page('SystemManage/HallManage')
        key=str(uuid.uuid4())
        self.keys.append(key)
        result=self.post('SystemManage/HallManage_Insert',{'SaveKey':key,'VenueId':self.venue,'HallName':self.run,'Capacity':seat_count,'Scale':str(seat_count)+' seats',
            'SeatTypesJson':json.dumps([{'SeatTypeName':'VIP','DefaultPrice':vip_price,'Color':'#0080ff','SortOrder':1},{'SeatTypeName':'STD','DefaultPrice':0,'Color':'#00aa00','SortOrder':2}]),
            'SeatsJson':json.dumps([{'RowName':'A','SeatNumber':i,'SeatType':'VIP' if i<=vip_count else 'STD'} for i in range(1,seat_count+1)]),
            'CoordinatesJson':json.dumps([{'Name':'A'+str(i),'X':120+i*45,'Y':150,'Width':25,'Height':25} for i in range(1,seat_count+1)])})
        if result.get('ResponseCode')!=1:
            raise RuntimeError('Owned hall atomic create failed.')
        self.hall=int(result['Extend'])
        self.admin.open_page('Show/ShowManager')
        if self.post('Show/InsertShow',{'ShowCode':self.run,'ShowName':self.run,'CategoryIdsJson[0]':1,'Status':'DRAFT'}).get('ResponseCode')!=1:
            raise RuntimeError('Owned DRAFT show create failed.')
        self.show=int(self.q('SELECT ShowID FROM ticket_local.Shows WHERE ShowCode='+value(self.run)+' AND CreatedBy='+value(self.actor)+';'))
        if self.post('Show/ChangeStatus',{'ShowID':self.show,'Status':'READY'}).get('ResponseCode')!=1:
            raise RuntimeError('Owned show READY transition failed.')
        self.admin.open_page('Schedule/ScheduleManager')

    def schedule_fields(self, days=2, hour=18):
        now=datetime.datetime.strptime(self.q('SELECT DATE_FORMAT(NOW(),\'%Y-%m-%d %H:%i:%s\');'),'%Y-%m-%d %H:%M:%S')
        start=(now+datetime.timedelta(days=days)).replace(hour=hour,minute=0,second=0)
        sale_open=start-datetime.timedelta(hours=24)
        sale_close=start-datetime.timedelta(hours=1)
        return {'ShowID':self.show,'HallId':self.hall,'StartDate':start.strftime('%d/%m/%Y'),'StartTime':start.strftime('%H:%M'),
            'Duration':60,'OpenSaleTime':sale_open.strftime('%d/%m/%Y %H:%M:%S'),'CloseSaleTime':sale_close.strftime('%d/%m/%Y %H:%M:%S'),
            'CheckInTime':'','CheckInEndTime':'','ResponsibleStaff':self.run,'Notes':self.run},start

    def create_schedule(self, fields, start):
        self.planned_starts.append(start.strftime('%Y-%m-%d %H:%M:%S'))
        result=self.post('Schedule/SaveDataSchedule',fields)
        if result.get('ResponseCode')!=1:
            raise RuntimeError('Owned schedule create failed: code '+str(result.get('ResponseCode')))
        identifier=int(result['Data']['NewScheduleId'])
        self.schedule_ids.append(identifier)
        return identifier

    def cleanup(self):
        local_db.verify_instance()
        q=self.q
        if not re.fullmatch(r'(schedule|customer|ticket|operations)-[a-f0-9]{32}',self.run):
            raise RuntimeError('Invalid fixture ownership identity.')
        # Reconcile ambiguous responses by exact UUID identities, parent IDs and planned dates.
        venues=q('SELECT VenueID FROM ticket_local.Venues WHERE VenueName='+value(self.run)+' AND CreatedBy='+value(self.actor)+';').splitlines()
        halls=q('SELECT HallId FROM ticket_local.Halls WHERE HallName='+value(self.run)+' AND CreatedBy='+value(self.actor)+';').splitlines()
        shows=q('SELECT ShowID FROM ticket_local.Shows WHERE ShowCode='+value(self.run)+' AND CreatedBy='+value(self.actor)+';').splitlines()
        if len(venues)>1 or len(halls)>1 or len(shows)>1:
            raise RuntimeError('Ambiguous owned fixture; retained for review.')
        if halls and shows:
            candidates=q('SELECT ScheduleId,StartTime FROM ticket_local.ShowSchedules WHERE HallId='+str(int(halls[0]))+' AND ShowID='+str(int(shows[0]))+' AND CreatedBy='+value(self.actor)+';').splitlines()
            for row in candidates:
                identifier,start=row.split('\t')
                if int(identifier) not in self.schedule_ids:
                    if start not in self.planned_starts:
                        raise RuntimeError('Untracked schedule reference; retained for review.')
                    self.schedule_ids.append(int(identifier))
        if self.schedule_ids:
            ids=','.join(str(int(i)) for i in self.schedule_ids)
            if q('SELECT COUNT(*) FROM ticket_local.ShowSchedules WHERE (HallId='+str(int(halls[0]))+' OR ShowID='+str(int(shows[0]))+') AND ScheduleId NOT IN ('+ids+');')!='0':
                raise RuntimeError('Unowned schedule reference to fixture parent; retained for review.')
            if q('SELECT COUNT(*) FROM ticket_local.LocalScheduleTransactions WHERE ScheduleId IN ('+ids+');')!='0':
                raise RuntimeError('Schedule has a transaction; retain rather than deleting any financial/ticket history.')
            if q("SELECT COUNT(*) FROM ticket_local.ShowSeats WHERE ScheduleId IN ("+ids+") AND Status NOT IN ('AVAILABLE','BLOCKED');")!='0':
                raise RuntimeError('Unexpected reserved/ticket stock; fixture retained.')
            for table in ('LocalScheduleSeatSnapshots','LocalScheduleTypeSnapshots','LocalScheduleSnapshots','SchedulePriceHistory','ScheduleActionLog','SchedulePrices','ShowSeats'):
                q('DELETE FROM ticket_local.'+table+' WHERE ScheduleId IN ('+ids+');')
            q('DELETE FROM ticket_local.ShowSchedules WHERE ScheduleId IN ('+ids+') AND HallId='+str(int(halls[0]))+' AND ShowID='+str(int(shows[0]))+' AND CreatedBy='+value(self.actor)+';')
        for identifier in shows:
            identifier=str(int(identifier))
            for table in ('ShowGallery','ShowCategoryMapping'):
                q('DELETE FROM ticket_local.'+table+' WHERE ShowID='+identifier+';')
            q('DELETE FROM ticket_local.Shows WHERE ShowID='+identifier+' AND ShowCode='+value(self.run)+' AND CreatedBy='+value(self.actor)+';')
        for identifier in halls:
            identifier=str(int(identifier))
            items=q('SELECT ItemID FROM ticket_local.HallSeatType WHERE HallId='+identifier+';').splitlines()
            q('DELETE FROM ticket_local.SeatMap WHERE HallId='+identifier+'; DELETE FROM ticket_local.HallSeatType WHERE HallId='+identifier+'; DELETE FROM ticket_local.Halls WHERE HallId='+identifier+' AND HallName='+value(self.run)+' AND CreatedBy='+value(self.actor)+';')
            if items:
                q('DELETE FROM ticket_local.Items WHERE ItemID IN ('+','.join(str(int(i)) for i in items)+');')
        if self.keys:
            q('DELETE FROM ticket_local.LocalHallSaveRequests WHERE Actor='+value(self.actor)+' AND RequestKey IN ('+','.join(value(key) for key in self.keys)+');')
        for identifier in venues:
            q('DELETE FROM ticket_local.Venues WHERE VenueID='+str(int(identifier))+' AND VenueName='+value(self.run)+' AND CreatedBy='+value(self.actor)+';')
        users=q('SELECT UserID FROM cms_admin_local.AdminUsers WHERE Username='+value(self.run)+' AND CreatedUser='+value(self.actor)+';').splitlines()
        for identifier in users:
            identifier=str(int(identifier))
            q('DELETE FROM cms_admin_local.AdminUserFunctionRights WHERE UserID='+identifier+'; DELETE FROM cms_admin_local.AdminUsers WHERE UserID='+identifier+' AND Username='+value(self.run)+' AND CreatedUser='+value(self.actor)+';')
        after=working_digest(('LocalOperationsAudit',))
        return {'existing_data_and_rights_preserved':self.baseline==after,
            'changed_tables':[table for table in self.baseline if self.baseline[table]!=after.get(table)],
            'existing_audit_preserved':self.audit_before==snapshot('ticket_local','LocalOperationsAudit','AuditId<='+str(self.audit_max)),
            'fixtures_cleaned':q('SELECT (SELECT COUNT(*) FROM ticket_local.Venues WHERE VenueName='+value(self.run)+')+(SELECT COUNT(*) FROM ticket_local.Shows WHERE ShowCode='+value(self.run)+')+(SELECT COUNT(*) FROM cms_admin_local.AdminUsers WHERE Username='+value(self.run)+');')=='0'}


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, request, response, code, message, headers, new_url):
        raise ValueError('Redirect blocked on fixed local Admin API.')
