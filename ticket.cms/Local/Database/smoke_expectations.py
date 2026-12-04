"""Read current user-managed data; never treat an old seed ID/name as test ownership."""

import json

import local_db


class MissingSmokeData(RuntimeError):
    """A required acceptance flow cannot be exercised without suitable local data."""


def rows(sql):
    return [json.loads(line) for line in local_db.mysql_query(sql).splitlines() if line]


def require_rows(items, flow):
    if not items:
        raise MissingSmokeData('No current data for ' + flow + '; no user data was changed.')
    return items


def compare_public(actual, expected, key, field, action):
    if actual.get('ResponseCode') != 1:
        raise RuntimeError('Public API failed: ' + action)
    wanted = [(item[key], item[field]) for item in expected]
    received = [(item.get(key), item.get(field)) for item in actual.get('Data') or []]
    if received != wanted:
        raise RuntimeError('Public IDs, content or ordering differ from current DB: ' + action)


def load():
    local_db.verify_instance()
    public = []
    for action, table, key, field, order in (
        ('GetStaffs', 'StaffMembers', 'StaffID', 'FullName', 'DisplayOrder,StaffID'),
        ('GetSponsors', 'Sponsors', 'SponsorID', 'SponsorName', 'DisplayOrder,SponsorID'),
        ('GetBusinessSectors', 'BusinessSectors', 'SectorId', 'Title', 'Position,SectorId'),
        ('GetSiteCapabilities', 'SiteCapabilities', 'CapabilityId', 'Title', 'Position,CapabilityId'),
        ('GetNewsCategoryList', 'NewsCategories', 'CategoryID', 'CategoryName', 'CategoryID'),
    ):
        expected = rows(f"SELECT JSON_OBJECT('{key}',{key},'{field}',{field}) FROM ticket_local.{table} WHERE NOT IsDeleted AND Status='ACTIVE' ORDER BY {order};")
        public.append((action, key, field, require_rows(expected, action)))
    banners = rows("SELECT JSON_OBJECT('BannerID',b.BannerID,'BannerName',b.BannerName) FROM ticket_local.Banners b JOIN ticket_local.BannerCategories c ON c.CategoryID=b.CategoryID WHERE NOT b.IsDeleted AND b.Status='ACTIVE' AND NOT c.IsDeleted AND c.Status='ACTIVE' AND c.CategoryCode='HOME' ORDER BY b.Position,b.BannerID;")
    public.append(('GetActiveBanners', 'BannerID', 'BannerName', require_rows(banners, 'home banners')))
    latest = rows("SELECT JSON_OBJECT('ArticleID',a.ArticleID,'Title',a.Title) FROM ticket_local.NewsArticles a JOIN ticket_local.NewsCategories c ON c.CategoryID=a.CategoryID WHERE NOT a.IsDeleted AND a.Status='ACTIVE' AND a.PublishedAt<=NOW() AND NOT c.IsDeleted AND c.Status='ACTIVE' ORDER BY a.PublishedAt DESC,a.ArticleID DESC LIMIT 100;")
    excluded = rows("SELECT JSON_OBJECT('ArticleID',a.ArticleID) FROM ticket_local.NewsArticles a LEFT JOIN ticket_local.NewsCategories c ON c.CategoryID=a.CategoryID WHERE a.IsDeleted OR a.Status<>'ACTIVE' OR a.PublishedAt>NOW() OR a.PublishedAt IS NULL OR c.CategoryID IS NULL OR c.IsDeleted OR c.Status<>'ACTIVE';")
    require_rows(latest, 'published news')
    require_rows(excluded, 'hidden/future/deleted news exclusion')
    halls = require_rows(rows("SELECT JSON_OBJECT('HallId',HallId,'HallName',HallName) FROM ticket_local.Halls WHERE NOT IsDeleted ORDER BY HallId;"), 'hall reads')
    venues = require_rows(rows("SELECT JSON_OBJECT('VenueID',VenueID,'VenueName',VenueName) FROM ticket_local.Venues WHERE NOT IsDeleted ORDER BY VenueID DESC LIMIT 100;"), 'venue reads')
    shows = require_rows(rows("SELECT JSON_OBJECT('ShowID',ShowID,'ShowName',ShowName) FROM ticket_local.Shows WHERE NOT IsDeleted ORDER BY ShowID DESC LIMIT 100;"), 'show reads')
    schedules = require_rows(rows("SELECT JSON_OBJECT('ScheduleId',s.ScheduleId,'ShowID',s.ShowID,'ShowName',sh.ShowName,'HallName',h.HallName,'Seats',(SELECT COUNT(*) FROM ticket_local.LocalShowSeatRows t WHERE t.ScheduleId=s.ScheduleId)) FROM ticket_local.ShowSchedules s JOIN ticket_local.Shows sh ON sh.ShowID=s.ShowID JOIN ticket_local.Halls h ON h.HallId=s.HallId WHERE NOT s.IsDeleted ORDER BY s.ScheduleId DESC LIMIT 100;"), 'schedule reads')
    categories = rows("SELECT JSON_OBJECT('CategoryCode',CategoryCode) FROM ticket_local.BannerCategories WHERE NOT IsDeleted AND CategoryCode IN ('HOME','ABOUT','ART_PRODUCTS','SERVICES','NEWS') ORDER BY DisplayOrder LIMIT 100;")
    home_shows = require_rows(rows("SELECT JSON_OBJECT('ShowID',ShowID,'ShowName',ShowName) FROM ticket_local.LocalPublicShowRows WHERE NOT IsDeleted AND Status='READY' AND NearestScheduleId IS NOT NULL ORDER BY NearestScheduleTime,ShowID LIMIT 20;"), 'public home discovery')
    return {'public': public, 'latest': latest, 'excluded': excluded, 'halls': halls,
            'venues': venues, 'shows': shows, 'schedules': schedules, 'categories': categories, 'home_shows': home_shows}
