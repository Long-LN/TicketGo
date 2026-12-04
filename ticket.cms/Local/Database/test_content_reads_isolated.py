"""Verify candidate025 in an owned empty schema; existing business rows remain untouched."""

import datetime
import hashlib
import json
import re
import uuid

from build_content_reads_sql import generate
import local_db


def main():
    local_db.verify_instance()
    query = local_db.mysql_query
    run = uuid.uuid4().hex
    schema = 'cms_content_read_' + run
    if not re.fullmatch(r'cms_content_read_[a-f0-9]{32}', schema):
        raise RuntimeError('Invalid owned schema.')
    sql, manifest = generate()
    checks, created = [], False
    report = {'result': 'IN_PROGRESS', 'schema': schema, 'checks': checks, 'candidate_sha256': hashlib.sha256(sql.encode()).hexdigest()}

    def snapshot(table):
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
        rows = query('SELECT JSON_ARRAY(' + ','.join('`' + col + '`' for col in columns) + ') FROM ticket_local.' + table + ' ORDER BY ' + ','.join('`' + col + '`' for col in columns[:2]) + ';')
        return hashlib.sha256(rows.encode()).hexdigest()

    targets = ('NewsCategories', 'NewsArticles', 'Contacts', 'Banners', 'BannerCategories', 'SiteServices', 'Shows', 'ShowSchedules', 'SchemaVersions')
    baseline = {table: snapshot(table) for table in targets}

    def require(condition, label):
        if not condition:
            raise RuntimeError(label)
        checks.append(label)

    def tree(keyword='NULL', status="'ALL'", page=1, size=100):
        lines = query('CALL `' + schema + '`.CMS_SP_News_GetTree(' + keyword + ',' + status + ',' + str(page) + ',' + str(size) + ",@total,@code,@message); SELECT JSON_OBJECT('total',@total,'code',@code);").splitlines()
        return lines[:-1], json.loads(lines[-1])

    def news(category='NULL', page=1, size=100, limit='NULL'):
        lines = query('CALL `' + schema + '`.SP_News_GetList(' + category + ',' + str(page) + ',' + str(size) + ',' + limit + ",@total); SELECT JSON_OBJECT('total',@total);").splitlines()
        return lines[:-1], json.loads(lines[-1])['total']

    def search(keyword='fixture', limit=5, kind='ALL'):
        literal = "CONVERT(X'" + keyword.encode().hex() + "' USING utf8mb4)"
        lines = query('CALL `' + schema + '`.SP_B2C_GlobalSearch(' + literal + ',' + str(limit) + ",'" + kind + "',@total,@code,@message); SELECT JSON_OBJECT('total',@total,'code',@code);").splitlines()
        return [line.split('\t') for line in lines[:-1]], json.loads(lines[-1])

    try:
        query('CREATE DATABASE `' + schema + '` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;')
        created = True
        query('CREATE TABLE `' + schema + "`.LocalTestOwnership(RunID CHAR(32) PRIMARY KEY); INSERT INTO `" + schema + "`.LocalTestOwnership VALUES('" + run + "');")
        cloned = set()

        def clone_relation(name):
            if name.lower() in cloned:
                return
            kind = query("SELECT TABLE_TYPE FROM information_schema.TABLES WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='" + name + "';")
            require(kind in ('BASE TABLE', 'VIEW'), 'Fixture dependency exists: ' + name)
            if kind == 'BASE TABLE':
                query('CREATE TABLE `' + schema + '`.`' + name + '` LIKE ticket_local.`' + name + '`;')
            else:
                dependencies = query("SELECT TABLE_NAME FROM information_schema.VIEW_TABLE_USAGE WHERE VIEW_SCHEMA='ticket_local' AND VIEW_NAME='" + name + "' AND TABLE_SCHEMA='ticket_local';").splitlines()
                for dependency in dependencies:
                    clone_relation(dependency)
                view = query("SELECT VIEW_DEFINITION FROM information_schema.VIEWS WHERE TABLE_SCHEMA='ticket_local' AND TABLE_NAME='" + name + "';")
                view = view.replace('`ticket_local`.', '`' + schema + '`.')
                require('ticket_local' not in view, 'Isolated view has no working-schema reference: ' + name)
                query('CREATE VIEW `' + schema + '`.`' + name + '` AS ' + view + ';')
            cloned.add(name.lower())

        for name in ('NewsCategories', 'NewsArticles', 'Contacts', 'Banners', 'BannerCategories', 'SiteServices', 'LocalPublicNews', 'LocalPublicShowRows'):
            clone_relation(name)
        candidate = sql[:sql.index('INSERT IGNORE INTO SchemaVersions')].replace('USE ticket_local;', 'USE `' + schema + '`;', 1)
        query(candidate)
        query(candidate)
        require(True, 'Candidate routine replay succeeds without duplicate creation on fresh generator output')
        for contract in manifest:
            actual = query("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',UPPER(DTD_IDENTIFIER)) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='" + schema + "' AND SPECIFIC_NAME='" + contract['sp'] + "' ORDER BY ORDINAL_POSITION;").splitlines()
            expected = [p['direction'] + ' ' + p['name'] + ' ' + p['sql_type'] for p in contract['parameters']]
            require(actual == expected, contract['sp'] + ' signature matches workbook')
        require(tree()[1] == {'total': 0, 'code': 1} and news() == ([], 0), 'Empty schema returns success with exact zero totals')
        query('USE `' + schema + "`; INSERT INTO NewsCategories(CategoryID,CategoryName,Status) VALUES(1,'one','ACTIVE'),(2,'two','ACTIVE'),(3,'hidden','HIDDEN');")
        query('USE `' + schema + "`; INSERT INTO NewsArticles(ArticleID,CategoryID,Title,PublishedAt,Status,IsDeleted) VALUES(1,1,'one-a',NOW()-INTERVAL 1 DAY,'ACTIVE',0),(2,1,'one-b',NOW()-INTERVAL 2 DAY,'ACTIVE',0),(3,2,'two-a',NOW()-INTERVAL 1 HOUR,'ACTIVE',0),(4,1,'future',NOW()+INTERVAL 1 DAY,'ACTIVE',0),(5,1,'hidden',NOW()-INTERVAL 1 DAY,'HIDDEN',0),(6,1,'deleted',NOW()-INTERVAL 1 DAY,'ACTIVE',1),(7,3,'hidden-category',NOW()-INTERVAL 1 DAY,'ACTIVE',0);")
        rows, total = tree()
        require(total == {'total': 9, 'code': 1} and len(rows) == 9, 'Tree includes three categories and six nondeleted management articles')
        require(rows[0].split('\t')[0] == 'CATEGORY' and rows[1].split('\t')[0] == 'ARTICLE', 'Tree is one flat result set with parent before children')
        require(len(tree(size=2)[0]) == 2 and tree(page=2, size=2)[0] != tree(size=2)[0], 'Tree pages deterministically and keeps full total')
        require(tree(status="'BAD'")[1]['code'] == -1, 'Invalid management status is rejected')
        require(tree(keyword="'one-a'")[1] == {'total': 2, 'code': 1}, 'Matching child includes matching category and exact total')
        rows, total = news()
        require(total == 3 and len(rows) == 3, 'Public news excludes future, hidden, deleted and hidden-category articles')
        require([int(row.split('\t')[0]) for row in rows] == [3, 1, 2], 'Public news order is newest then identity')
        require(news(category='1')[1] == 2, 'Category filter matches exact eligible count')
        require(news(limit='1')[1] == 2 and len(news(limit='1')[0]) == 2, 'Per-category cap applies before totals and paging')
        require(len(news(page=2, size=1)[0]) == 1 and news(page=2, size=1)[1] == 3, 'Public paging preserves total across pages')
        require(news(category='999') == ([], 0), 'Unknown category returns empty success')
        query('USE `' + schema + "`; INSERT INTO Contacts(ContactType,Representative) VALUES('CUSTOMER','customer-fixture'),('PARTNER','partner-fixture');")
        require(query('CALL `' + schema + "`.SP_Contact_Get(NULL);").startswith('customer-fixture\t'), 'NULL contact type defaults to customer')
        require(query('CALL `' + schema + "`.SP_Contact_Get('PARTNER');").startswith('partner-fixture\t'), 'Explicit contact type stays distinct')
        require(query('CALL `' + schema + "`.SP_Contact_Get('UNKNOWN');") == '', 'Unknown contact type never leaks customer data')
        query('USE `' + schema + "`; UPDATE NewsArticles SET Title=CONCAT('fixture-',Title); INSERT INTO SiteServices(ServiceId,Title,Status) VALUES(1,'fixture-service','ACTIVE'),(2,'fixture-hidden-service','HIDDEN');")
        query('USE `' + schema + "`; INSERT INTO BannerCategories(CategoryID,CategoryCode,CategoryName,Status) VALUES(1,'HOME','fixture-category','ACTIVE'),(2,'OTHER','fixture-hidden-category','HIDDEN'); INSERT INTO Banners(BannerID,CategoryID,BannerName,BannerType,Position,VideoUrl,Status) VALUES(1,1,'fixture-video','VIDEO',1,'/fixture-video.mp4','ACTIVE'),(2,1,'fixture-hidden-video','VIDEO',2,'/fixture-hidden.mp4','HIDDEN'),(3,2,'fixture-hidden-cat-video','VIDEO',1,'/fixture-other.mp4','ACTIVE'),(4,1,'fixture-unsafe-video','VIDEO',3,'javascript:alert(1)','ACTIVE');")
        query('USE `' + schema + "`; INSERT INTO Venues(VenueID,VenueName,VenueAddr,Status) VALUES(1,'fixture-venue','fixture','ACTIVE'); INSERT INTO Halls(HallId,VenueId,HallName,Status) VALUES(1,1,'fixture-hall','UNUSED'); INSERT INTO Shows(ShowID,ShowCode,ShowName,Director,Status) VALUES(1,'fixture1','fixture-show','needle-director','READY'),(2,'fixture2','fixture-no-schedule',NULL,'READY'),(3,'fixture3','fixture-draft',NULL,'DRAFT'); INSERT INTO ShowSchedules(ShowID,HallId,StartTime,EndTime,OpenSaleTime,CloseSaleTime,Duration,Status) VALUES(1,1,NOW()+INTERVAL 1 DAY,NOW()+INTERVAL 1 DAY+INTERVAL 1 HOUR,NOW()-INTERVAL 1 HOUR,NOW()+INTERVAL 1 HOUR,60,'OPEN_SALE');")
        rows, totals = search(limit=1)
        require(totals == {'total': 6, 'code': 1} and len(rows) == 4, 'Global search total precedes per-type limit across all four groups')
        require([row[0] for row in rows] == ['SHOW', 'VIDEO', 'NEWS', 'SERVICE'] and all(len(row) == 10 for row in rows), 'Global search returns exact ten-column shape and ordered groups')
        require(search(kind='NEWS')[1] == {'total': 3, 'code': 1}, 'News search shares public visibility')
        require(search(kind='VIDEO')[1] == {'total': 1, 'code': 1} and search(kind='VIDEO')[0][0][6] == '/fixture-video.mp4', 'Video uses approved active banner source and safe URL, excluding hidden/unsafe rows')
        require(search(keyword='needle-director')[1] == {'total': 1, 'code': 1}, 'Show search includes director field beyond title')
        require(search(keyword='not-present')[1] == {'total': 0, 'code': 1}, 'No-match global search is zero success')
        require(search(keyword='')[1]['code'] == -1 and search(limit=51)[1]['code'] == -1 and search(kind='BAD')[1]['code'] == -1, 'Global search rejects invalid keyword, limit and type')
        query('USE `' + schema + "`; UPDATE ShowSchedules SET OpenSaleTime=NOW()-INTERVAL 4 HOUR,CloseSaleTime=NOW()-INTERVAL 3 HOUR,StartTime=NOW()-INTERVAL 2 HOUR,EndTime=NOW()-INTERVAL 1 HOUR,Status='ENDED';")
        require(search(kind='SHOW')[1] == {'total': 0, 'code': 1}, 'Expired show is excluded through actual isolated public views')
        report['result'] = 'PASS'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        if created:
            require(query('SELECT RunID FROM `' + schema + '`.LocalTestOwnership;') == run, 'Cleanup verifies exact schema owner')
            query('DROP DATABASE `' + schema + '`;')
        report['fixture_cleaned'] = query("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='" + schema + "';") == '0'
        report['existing_content_versions_preserved'] = all(snapshot(table) == value for table, value in baseline.items())
        if not report['fixture_cleaned'] or not report['existing_content_versions_preserved']:
            report['result'] = 'FAIL'
        report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        encoded = json.dumps(report, indent=2) + '\n'
        for name in ['content-reads-isolated.json', 'content-reads-isolated-' + run + '.json']:
            (local_db.RUNTIME / name).write_text(encoded, encoding='utf-8')
        print(json.dumps({key: value for key, value in report.items() if key != 'checks'} | {'checks': len(checks)}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
