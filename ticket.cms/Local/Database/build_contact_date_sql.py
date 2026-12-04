"""Generate DEC-A20 local inbox date migration without applying SQL."""

from pathlib import Path

ROOT = Path(__file__).resolve().parent


def generate():
    source = (ROOT / '009-content-procedures.sql').read_text(encoding='utf-8')
    start = source.index('DROP PROCEDURE IF EXISTS CMS_SP_ContactSubmission_GetList$$')
    end = source.index('\nEND$$', start) + len('\nEND$$')
    routine = source[start:end]
    if routine.count('CreatedDate<=endDate') == 2 and 'DECLARE endDate DATETIME(6);' in routine:
        pass
    elif routine.count('CreatedDate<=p_ToDate') == 2:
        routine = routine.replace('DECLARE pageSize INT; DECLARE skipRows BIGINT;',
                                  'DECLARE pageSize INT; DECLARE skipRows BIGINT; DECLARE endDate DATETIME(6);', 1)
        routine = routine.replace('    IF p_PageIndex IS NULL', """    SET endDate=p_ToDate;
    IF TIME(p_ToDate)='23:59:59' THEN
        SET endDate=TIMESTAMPADD(MICROSECOND,999999,CAST(p_ToDate AS DATETIME(6)));
    END IF;
    IF p_PageIndex IS NULL""", 1)
        routine = routine.replace('CreatedDate<=p_ToDate', 'CreatedDate<=endDate')
    else:
        raise RuntimeError('Unexpected inbox source filter; no candidate generated.')
    return ('-- DEC-A20: approved local contact inbox date boundary; apply this migration separately.\n'
            'USE ticket_local;\nDELIMITER $$\n' + routine + '\nDELIMITER ;\n'
            "INSERT IGNORE INTO SchemaVersions(Version,Description) VALUES(11,'Inclusive local contact inbox end date');\n")


if __name__ == '__main__':
    (ROOT / '026-contact-inbox-date.sql').write_text(generate(), encoding='utf-8')
    print('Candidate 026 written; not registered or applied.')
