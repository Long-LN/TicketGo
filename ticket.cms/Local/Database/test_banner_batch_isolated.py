"""Verify the deployed banner batch procedure in a new UUID schema, never user rows."""

import datetime
import argparse
import concurrent.futures
import hashlib
import json
import re
import uuid

import local_db


def main(candidate=None):
    local_db.verify_instance()
    query = local_db.mysql_query
    run = uuid.uuid4().hex
    schema = 'cms_banner_test_' + run
    if not re.fullmatch(r'cms_banner_test_[a-f0-9]{32}', schema):
        raise ValueError('Invalid isolated test namespace.')
    report = {'result': 'IN_PROGRESS', 'schema': schema, 'checks': []}
    created = False

    def snapshot(table, namespace='ticket_local'):
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='" + namespace + "' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
        result = query('SELECT JSON_ARRAY(' + ','.join('`' + value + '`' for value in columns) + ') FROM `' + namespace + '`.' + table + ' ORDER BY ' + columns[0] + ';')
        return hashlib.sha256(result.encode()).hexdigest()

    baseline = {table: snapshot(table) for table in ('Banners', 'BannerCategories')}

    def check(condition, label):
        report['checks'].append({'check': label, 'pass': bool(condition)})

    def call(items, status='ACTIVE'):
        payload = json.dumps(items).replace("'", "''")
        output = query("CALL `" + schema + "`.CMS_SP_Banner_BatchSave('HOME','" + status + "','" + payload + "','" + run + "',@saved,@code,@message); SELECT JSON_OBJECT('code',@code,'saved',@saved);")
        return json.loads(output)

    def rows():
        output = query("SELECT JSON_OBJECT('BannerID',BannerID,'Position',Position,'BannerName',BannerName,'IsDeleted',IsDeleted,'CategoryID',CategoryID) FROM `" + schema + "`.Banners ORDER BY Position,BannerID;")
        return [json.loads(value) for value in output.splitlines() if value]

    try:
        parameters = query("SELECT CONCAT(PARAMETER_MODE,' ',PARAMETER_NAME,' ',DTD_IDENTIFIER) FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' AND SPECIFIC_NAME='CMS_SP_Banner_BatchSave' ORDER BY ORDINAL_POSITION;").splitlines()
        body = query("SELECT ROUTINE_DEFINITION FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ticket_local' AND ROUTINE_NAME='CMS_SP_Banner_BatchSave';")
        if len(parameters) != 7 or not body.startswith('main: BEGIN'):
            raise RuntimeError('Unexpected deployed banner batch metadata; no isolated objects created.')
        if candidate:
            path = (local_db.ROOT / candidate).resolve()
            if not path.is_relative_to(local_db.ROOT) or path.suffix != '.sql':
                raise ValueError('Candidate SQL must stay in the local database source directory.')
            source = path.read_text(encoding='utf-8')
            start = source.index('\nmain: BEGIN', source.index('CREATE PROCEDURE CMS_SP_Banner_BatchSave('))
            end = source.index('\nEND$$', start) + len('\nEND')
            body = source[start:end].lstrip()
            report['candidate_file'] = path.name
        query('CREATE DATABASE `' + schema + '` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;')
        created = True
        query('CREATE TABLE `' + schema + "`.LocalTestOwnership(RunID CHAR(32) PRIMARY KEY); INSERT INTO `" + schema + "`.LocalTestOwnership VALUES('" + run + "');")
        for table in ('Banners', 'BannerCategories', 'LocalContentMutex'):
            query('CREATE TABLE `' + schema + '`.' + table + ' LIKE ticket_local.' + table + ';')
        query('INSERT INTO `' + schema + "`.LocalContentMutex(ID) VALUES(1); INSERT INTO `" + schema + "`.BannerCategories(CategoryID,CategoryCode,CategoryName) VALUES(1,'HOME','" + run + "'),(2,'ABOUT','" + run + "-other');")
        # Runtime metadata is copied only into the owned SQL namespace; no source backup/file is made.
        query('USE `' + schema + '`;\nDELIMITER $$\nCREATE PROCEDURE CMS_SP_Banner_BatchSave(' + ','.join(parameters) + ')\n' + body + '$$\nDELIMITER ;')
        image = 'http://localhost:9100/ticket-local/Ticket/Banner/local-placeholder.png'
        items = [{'BannerID': 0, 'BannerName': run + '-a', 'BannerType': 'IMAGE', 'ImageUrl': image},
                 {'BannerID': 0, 'BannerName': run + '-b', 'BannerType': 'IMAGE', 'ImageUrl': image}]
        result = call(items)
        stored = rows()
        check(result == {'code': 1, 'saved': 2} and [row['Position'] for row in stored] == [1, 2], 'Batch inserts both rows with ordinal positions')
        for item, stored_item in zip(items, stored):
            item['BannerID'] = stored_item['BannerID']
        reordered = list(reversed(items))
        check(call(reordered)['code'] == 1 and [row['BannerID'] for row in rows()] == [item['BannerID'] for item in reordered], 'Batch reorders retained rows')
        before = snapshot('Banners', schema)
        before_category = snapshot('BannerCategories', schema)
        invalid = [dict(reordered[0], BannerName=run + '-changed'), dict(reordered[1], BannerID=2147483647)]
        check(call(invalid, 'HIDDEN')['code'] < 0 and snapshot('Banners', schema) == before and snapshot('BannerCategories', schema) == before_category, 'Late missing-ID failure rolls back earlier banner and category changes')
        check(call([reordered[0], reordered[0]])['code'] == -3 and snapshot('Banners', schema) == before, 'Duplicate IDs rejected atomically')
        query('INSERT INTO `' + schema + "`.Banners(CategoryID,BannerName,BannerType,Position,ImageUrl,CreatedBy) VALUES(2,'" + run + "-foreign','IMAGE',1,'" + image + "','" + run + "');")
        foreign_id = int(query('SELECT MAX(BannerID) FROM `' + schema + '`.Banners;'))
        before_foreign = snapshot('Banners', schema)
        check(call([dict(items[0], BannerID=foreign_id)])['code'] < 0 and snapshot('Banners', schema) == before_foreign, 'Batch cannot take a banner from another category')
        check(call([reordered[0]]) == {'code': 1, 'saved': 1}, 'Complete-category batch accepts removal intent')
        current = rows()
        active_home = [row for row in current if row['CategoryID'] == 1 and not row['IsDeleted']]
        check(len(active_home) == 1 and active_home[0]['BannerID'] == reordered[0]['BannerID'], 'Complete-category batch soft-deletes omitted banner per workbook contract')
        check(any(row['BannerID'] == foreign_id and not row['IsDeleted'] for row in current), 'Batch removal preserves other category')
        check(call([]) == {'code': 1, 'saved': 0} and not [row for row in rows() if row['CategoryID'] == 1 and not row['IsDeleted']], 'Empty complete-category batch soft-deletes only its category')
        replacement = [dict(items[0], BannerID=0, BannerName=run + '-replacement')]
        check(call(replacement)['code'] == 1 and len([row for row in rows() if row['CategoryID'] == 1 and not row['IsDeleted']]) == 1, 'Newly inserted IDs survive the removal step')
        before = snapshot('Banners', schema)
        late_invalid = [dict(replacement[0], BannerName=run + '-new-before-failure'), dict(items[0], BannerID=2147483647)]
        check(call(late_invalid)['code'] < 0 and snapshot('Banners', schema) == before, 'Late failure rolls back omitted-row deletion and a new insert together')
        video = {'BannerID': 0, 'BannerName': run + '-video', 'BannerType': 'VIDEO', 'VideoUrl': 'http://localhost:5612/fixture.mp4'}
        check(call([replacement[0], video])['code'] == 1, 'Complete-category batch accepts retained image and video slots')
        video['BannerID'] = next(row['BannerID'] for row in rows() if row['BannerName'] == video['BannerName'])
        check(call([video])['code'] == 1 and [row['BannerID'] for row in rows() if row['CategoryID'] == 1 and not row['IsDeleted']] == [video['BannerID']], 'Removing an image preserves an explicitly retained video')
        concurrent_items = [[dict(replacement[0], BannerName=run + '-concurrent-' + str(index))] for index in range(2)]
        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as executor:
            results = list(executor.map(call, concurrent_items))
        active_home = [row for row in rows() if row['CategoryID'] == 1 and not row['IsDeleted']]
        check(all(result['code'] == 1 for result in results) and len(active_home) == 1 and active_home[0]['BannerName'] in [items[0]['BannerName'] for items in concurrent_items], 'Concurrent complete-category saves serialize without mixing active rows')
        report['result'] = 'PASS' if all(value['pass'] for value in report['checks']) else 'FAIL'
    except Exception as error:
        report['result'] = 'FAIL'
        report['failed_check'] = str(error) if isinstance(error, RuntimeError) else type(error).__name__
    finally:
        local_db.verify_instance()
        if created:
            if query('SELECT RunID FROM `' + schema + '`.LocalTestOwnership;') != run:
                raise RuntimeError('Isolated schema cleanup ownership mismatch.')
            query('DROP DATABASE `' + schema + '`;')
        clean = query("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='" + schema + "';") == '0'
        preserved = all(snapshot(table) == baseline[table] for table in baseline)
        report.update({'fixture_cleanup_verified': clean, 'existing_content_preserved': preserved,
                       'completed_at': datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()})
        if not clean or not preserved:
            report['result'] = 'FAIL'
        encoded = json.dumps(report, indent=2) + '\n'
        (local_db.RUNTIME / 'banner-batch-isolated.json').write_text(encoded, encoding='utf-8')
        (local_db.RUNTIME / ('banner-batch-isolated-' + run + '.json')).write_text(encoded, encoding='utf-8')
        print(json.dumps({'result': report['result'], 'checks': len(report['checks']), 'failed_checks': [item['check'] for item in report['checks'] if not item['pass']],
                          'fixture_cleanup_verified': clean, 'existing_content_preserved': preserved, 'failed_check': report.get('failed_check')}))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--candidate', help='Candidate SQL filename under Local/Database; applied only in the UUID test schema.')
    raise SystemExit(main(parser.parse_args().candidate))
