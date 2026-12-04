"""Build DEC-A14 local migration023. No database access or implicit P1 rewrites."""

from pathlib import Path


ROOT = Path(__file__).resolve().parent


def main():
    source = (ROOT / '009-content-procedures.sql').read_text(encoding='utf-8')
    procedures = []
    for operation, write in [('Insert', 'INSERT INTO SitePartners('), ('Update', 'UPDATE SitePartners SET ')]:
        name = 'CMS_SP_SitePartner_' + operation
        start = source.index('CREATE PROCEDURE ' + name + '(')
        end = source.index('\nEND$$', start) + len('\nEND$$')
        procedure = source[start:end]
        if procedure.count('START TRANSACTION; SELECT ID INTO mutexID FROM LocalContentMutex WHERE ID=1 FOR UPDATE;') != 1:
            raise ValueError('Expected the existing local write mutex in ' + name)
        if procedure.count('\n' + write) != 1:
            raise ValueError('Unexpected write body in ' + name)
        exclude = ' AND PartnerID<>p_PartnerID' if operation == 'Update' else ''
        guard = "IF EXISTS(SELECT 1 FROM SitePartners WHERE NOT IsDeleted AND DisplayOrder=p_DisplayOrder" + exclude + ") THEN ROLLBACK; SET p_ResponseCode=-3; SET p_ResponseMessage='Vị trí hiển thị bị trùng'; LEAVE main; END IF;"
        if guard not in procedure:
            procedure = procedure.replace('\n' + write, '\n    ' + guard + '\n' + write, 1)
        if procedure.count(guard) != 1:
            raise ValueError('Expected exactly one position guard in ' + name)
        procedures.append('DROP PROCEDURE IF EXISTS ' + name + '$$\n' + procedure)
    output = '-- DEC-A14: local unique SitePartner positions. Preserve all user rows and remote routines.\nUSE ticket_local;\nDELIMITER $$\n'
    output += '\n\n'.join(procedures) + '\nDELIMITER ;\n'
    output += "INSERT IGNORE INTO SchemaVersions(Version,Description) VALUES(9,'Local unique SitePartner display positions in existing transactions');\n"
    (ROOT / '023-site-partner-display-order.sql').write_text(output, encoding='utf-8')
    print('Wrote 023-site-partner-display-order.sql; no database access or implicit generator changes.')


if __name__ == '__main__':
    main()
