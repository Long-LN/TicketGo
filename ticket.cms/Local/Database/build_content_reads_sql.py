"""Generate DEC-A17 candidate025 and a signature manifest without applying SQL."""

import json
from pathlib import Path

from content_read_contracts import add_read_contracts

ROOT = Path(__file__).resolve().parent


def generate():
    catalog = json.loads((ROOT.parents[3] / 'Document/LocalDB/contract-details.json').read_text(encoding='utf-8'))
    contracts = {row['sp']: row for row in catalog['procedures']}
    statements, manifest = [], []

    def emit(name, body, declarations=''):
        spec = contracts[name]['spec']
        parameters = spec['inputs'] + spec['outputs']
        signature = ',\n    '.join(p['direction'] + ' ' + p['name'] + ' ' + p['sql_type'] for p in parameters)
        outputs = {p['name'] for p in spec['outputs']}
        defaults = []
        for field in ('p_TotalRecords', 'p_TotalMatches'):
            if field in outputs:
                defaults.append('SET ' + field + '=0;')
        error = 'RESIGNAL;'
        if 'p_ResponseCode' in outputs:
            defaults.append("SET p_ResponseCode=1; SET p_ResponseMessage='Thành công';")
            error = "SET p_ResponseCode=-99; SET p_ResponseMessage='Lỗi DB local';"
        statements.append('DROP PROCEDURE IF EXISTS ' + name + '$$\nCREATE PROCEDURE ' + name + '(' + signature + ')\nmain: BEGIN\n' + declarations +
                          '\nDECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ' + error + ' END;\n' + '\n'.join(defaults) + '\n' + body.strip() + '\nEND$$')
        manifest.append({'sp': name, 'spec_row': contracts[name]['spec_row'], 'parameters': parameters})

    add_read_contracts(emit)
    sql = 'USE ticket_local;\nDELIMITER $$\n' + '\n\n'.join(statements) + '\nDELIMITER ;\n'
    sql += "INSERT IGNORE INTO SchemaVersions(Version,Description) VALUES(10,'Canonical local content reads and global search');\n"
    return sql, manifest


if __name__ == '__main__':
    sql, manifest = generate()
    (ROOT / '025-content-read-contracts.sql').write_text(sql, encoding='utf-8')
    print(json.dumps({'candidate': '025-content-read-contracts.sql', 'routines': [row['sp'] for row in manifest], 'applied': False}))
