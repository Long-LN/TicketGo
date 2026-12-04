"""DEC-A15: apply only024, preserving existing menu, rights and About content."""

import datetime
import hashlib
import json

import local_db


def main():
    local_db.verify_instance()
    query = local_db.mysql_query

    def digest(schema, table, predicate='1=1'):
        columns = query("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='" + schema + "' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
        rows = query('SELECT JSON_ARRAY(' + ','.join('`' + col + '`' for col in columns) + ') FROM ' + schema + '.' + table + ' WHERE ' + predicate + ' ORDER BY ' + ','.join('`' + col + '`' for col in columns[:2]) + ';')
        return hashlib.sha256(rows.encode()).hexdigest()

    description = 'Separate local About menu; existing staff grants preserved'
    expected_menu = [29, 20, 'Giới thiệu', '/About/AboutManage', 'AboutManage', 9, 'fa fa-info-circle']
    menu = query("SELECT JSON_ARRAY(FunctionID,ParentID,FunctionName,Url,ActionName,OrderNo,CssIcon) FROM cms_admin_local.AdminFunctions WHERE FunctionID=29 OR ActionName='AboutManage' OR Url='/About/AboutManage';")
    version = query('SELECT Description FROM cms_admin_local.SchemaVersions WHERE Version=6;')
    if menu and (len(menu.splitlines()) != 1 or json.loads(menu) != expected_menu):
        raise RuntimeError('About menu collision; nothing applied.')
    if version and version != description:
        raise RuntimeError('Admin version6 collision; nothing applied.')
    if bool(menu) != bool(version):
        raise RuntimeError('Partial About migration; review required, nothing applied.')
    if query('SELECT COUNT(*) FROM cms_admin_local.AdminFunctions WHERE FunctionID=20 AND ParentID IS NULL;') != '1':
        raise RuntimeError('Expected home administration parent20 is missing; nothing applied.')
    if query('SELECT GROUP_CONCAT(Version ORDER BY Version) FROM cms_admin_local.SchemaVersions WHERE Version<>6;') != '1,2,3,4,5':
        raise RuntimeError('Unexpected admin version baseline; nothing applied.')
    targets = [('cms_admin_local', 'AdminFunctions', 'FunctionID<>29'),
               ('cms_admin_local', 'AdminUserFunctionRights', '1=1'),
               ('cms_admin_local', 'SchemaVersions', 'Version<>6'),
               ('ticket_local', 'AboutContent', '1=1'),
               ('ticket_local', 'SchemaVersions', '1=1')]
    before = {target: digest(*target) for target in targets}
    report = {'migration': '024-about-navigation.sql', 'decision': 'DEC-A15', 'applied': False, 'result': 'IN_PROGRESS'}
    try:
        if not version:
            local_db.verify_instance()
            query((local_db.ROOT / '024-about-navigation.sql').read_text(encoding='utf-8'))
            report['applied'] = True
        local_db.verify_instance()
        report['existing_menu_rights_about_versions_preserved'] = all(digest(*target) == value for target, value in before.items())
        current = query('SELECT JSON_ARRAY(FunctionID,ParentID,FunctionName,Url,ActionName,OrderNo,CssIcon) FROM cms_admin_local.AdminFunctions WHERE FunctionID=29;')
        report['menu_matches'] = bool(current) and json.loads(current) == expected_menu
        report['version6_matches'] = query('SELECT Description FROM cms_admin_local.SchemaVersions WHERE Version=6;') == description
        report['result'] = 'PASS' if all(report[key] for key in ('existing_menu_rights_about_versions_preserved', 'menu_matches', 'version6_matches')) else 'FAIL'
    finally:
        report['completed_at'] = datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=7))).isoformat()
        (local_db.RUNTIME / 'about-navigation-migration.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
        print(json.dumps(report))
    return 0 if report['result'] == 'PASS' else 1


if __name__ == '__main__':
    raise SystemExit(main())
