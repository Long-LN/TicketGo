"""Build only the local banner replacement migration; never apply SQL or rewrite P1."""

from pathlib import Path


ROOT = Path(__file__).resolve().parent
REMOVAL_SQL = """        -- Remove omitted existing rows before inserting new IDs; all changes share this transaction.
        UPDATE Banners omitted
        LEFT JOIN JSON_TABLE(p_BannersJson,'$[*]' COLUMNS(BannerID INT PATH '$.BannerID')) retained
            ON retained.BannerID=omitted.BannerID
        SET omitted.IsDeleted=TRUE,omitted.UpdatedAt=NOW(6),omitted.UpdatedBy=p_UpdatedBy
        WHERE omitted.CategoryID=categoryValue AND NOT omitted.IsDeleted AND retained.BannerID IS NULL;
"""


def main():
    source = (ROOT / '009-content-procedures.sql').read_text(encoding='utf-8')
    start = source.index('CREATE PROCEDURE CMS_SP_Banner_BatchSave(')
    end = source.index('\nEND$$', start) + len('\nEND$$')
    procedure = source[start:end]
    if 'UPDATE Banners omitted' not in procedure:
        procedure = procedure.replace('        WHILE itemIndex<JSON_LENGTH(p_BannersJson) DO', REMOVAL_SQL + '        WHILE itemIndex<JSON_LENGTH(p_BannersJson) DO', 1)
    if procedure.count('UPDATE Banners omitted') != 1:
        raise ValueError('Expected exactly one complete-category removal step.')
    output = '-- Local complete-category banner batch. No data is changed until an explicit save.\nUSE ticket_local;\nDELIMITER $$\nDROP PROCEDURE IF EXISTS CMS_SP_Banner_BatchSave$$\n' + procedure + '\nDELIMITER ;\n'
    output += "INSERT IGNORE INTO SchemaVersions(Version,Description) VALUES(8,'Local banner batch soft-deletes omitted rows atomically');\n"
    (ROOT / '022-banner-batch-complete.sql').write_text(output, encoding='utf-8')
    print('Wrote 022-banner-batch-complete.sql; no database access.')


if __name__ == '__main__':
    main()
