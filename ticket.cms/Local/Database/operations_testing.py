"""Readback/digests and ownership checks shared by local operations acceptance suites."""
import hashlib
import json
import re

import local_db


def sql_value(value):
    if value is None:
        return 'NULL'
    if isinstance(value, (dict, list)):
        value = json.dumps(value, ensure_ascii=False, separators=(',', ':'))
    if str(value) == '':
        return "''"
    return 'CONVERT(0x' + str(value).encode('utf-8').hex() + ' USING utf8mb4)'


def snapshot(schema, table, predicate='1=1'):
    if schema not in ('ticket_local', 'cms_admin_local') and not re.fullmatch(r'cms_ops_test_[0-9a-f]{32}', schema):
        raise ValueError('Fixed local operation schema required.')
    if not re.fullmatch(r'[A-Za-z][A-Za-z0-9_]*', table):
        raise ValueError('Explicit table name required.')
    q = local_db.mysql_query
    columns = q("SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA='" + schema + "' AND TABLE_NAME='" + table + "' ORDER BY ORDINAL_POSITION;").splitlines()
    if not columns:
        raise RuntimeError('Snapshot target missing.')
    rows = q('SELECT JSON_ARRAY(' + ','.join('`' + c + '`' for c in columns) + ') FROM `' + schema + '`.`' + table + '` WHERE ' + predicate + ' ORDER BY ' + ','.join('`' + c + '`' for c in columns) + ';')
    return hashlib.sha256(rows.encode()).hexdigest()


def working_digest(excluded_business_tables=()):
    result = {}
    tables = local_db.mysql_query("SELECT TABLE_NAME FROM information_schema.TABLES WHERE TABLE_SCHEMA='ticket_local' AND TABLE_TYPE='BASE TABLE' ORDER BY TABLE_NAME;").splitlines()
    for table in tables:
        if table.lower() not in {name.lower() for name in excluded_business_tables}:
            result['ticket_local.' + table] = snapshot('ticket_local', table)
    for table in ('SchemaVersions', 'AdminUserFunctionRights', 'AdminFunctions'):
        result['cms_admin_local.' + table] = snapshot('cms_admin_local', table)
    return result


def drop_owned_schema(schema, run):
    if schema != 'cms_ops_test_' + run or not re.fullmatch(r'[0-9a-f]{32}', run):
        raise RuntimeError('Unexpected isolated schema target.')
    local_db.verify_instance()
    if local_db.mysql_query('SELECT RunID FROM `' + schema + '`.LocalTestOwnership;') != run:
        raise RuntimeError('Ownership marker changed; schema retained.')
    local_db.mysql_query('DROP DATABASE `' + schema + '`;')
