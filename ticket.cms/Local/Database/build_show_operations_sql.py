"""Pure generator for the approved local show state, display and audit contract."""
from pathlib import Path
from build_hall_operations_sql import procedure

ROOT = Path(__file__).resolve().parent
NAMES = tuple('CMS_SP_Show_' + action for action in ('Insert', 'Update', 'Delete', 'ChangeStatus'))
VERSION = 14
DESCRIPTION = 'Local show schedule labels live close guard and operation audit'
AUDIT_DDL = '''CREATE TABLE IF NOT EXISTS LocalOperationsAudit(
 AuditId BIGINT AUTO_INCREMENT PRIMARY KEY,EntityType VARCHAR(30) NOT NULL,EntityId BIGINT NOT NULL,
 ActionName VARCHAR(40) NOT NULL,Actor VARCHAR(50) NOT NULL,Reason VARCHAR(500) NULL,
 Details JSON NULL,CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
 KEY IX_LocalOperationsAudit_Entity(EntityType,EntityId,AuditId)) ENGINE=InnoDB;'''


def show_view(source):
    start = source.index('CREATE OR REPLACE VIEW LocalShowRows')
    end = source.index(' FROM Shows sh;', start) + len(' FROM Shows sh;')
    view = source[start:end]
    if 'LifetimeScheduleCount' not in view:
        view = view.replace('SELECT sh.*,', '''SELECT sh.*,
 (SELECT COUNT(*) FROM ShowSchedules s WHERE s.ShowID=sh.ShowID) AS LifetimeScheduleCount,
 CASE
 WHEN EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.StartTime<=NOW() AND s.EndTime>NOW()) THEN 'RUNNING'
 WHEN EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.StartTime>NOW()) THEN 'UPCOMING'
 WHEN EXISTS(SELECT 1 FROM ShowSchedules s WHERE s.ShowID=sh.ShowID AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.EndTime<=NOW()) THEN 'ENDED'
 ELSE 'UNSCHEDULED' END AS PerformanceStatus,''')
    return view


def generate():
    source = (ROOT / '014-performance-procedures.sql').read_text(encoding='utf-8')
    blocks = []
    for name in NAMES:
        block = procedure(source, name)
        if name.endswith('_ChangeStatus'):
            old = "p_Status='CLOSED' AND EXISTS(SELECT 1 FROM ShowSchedules WHERE ShowID=p_ShowId AND NOT IsDeleted AND Status NOT IN ('ENDED','CANCELED'))"
            new = "p_Status='CLOSED' AND EXISTS(SELECT 1 FROM ShowSchedules WHERE ShowID=p_ShowId AND NOT IsDeleted AND Status<>'CANCELED' AND EndTime>NOW())"
            if old not in block and new not in block:
                raise RuntimeError('Unexpected close guard.')
            block = block.replace(old, new)
        if name.endswith('_Insert'):
            block = block.replace("p_Status NOT IN ('DRAFT','READY')", "p_Status<>'DRAFT'").replace('Show mới phải là nháp hoặc sẵn sàng', 'Show mới phải là nháp')
        if 'INSERT INTO LocalOperationsAudit' not in block:
            action = name.removeprefix('CMS_SP_Show_')
            identifier = 'p_NewShowId' if action == 'Insert' else 'p_ShowId'
            actor = 'p_CreatedBy' if action == 'Insert' else 'p_ModifiedBy'
            audit = "    INSERT INTO LocalOperationsAudit(EntityType,EntityId,ActionName,Actor,Details) SELECT 'SHOW'," + identifier + ",'" + action.upper() + "'," + actor + ",JSON_OBJECT('status',Status,'deleted',IsDeleted) FROM Shows WHERE ShowID=" + identifier + ';\n'
            block = block.replace('    COMMIT;', audit + '    COMMIT;')
        blocks.append(block)
    return ('USE ticket_local;\n-- DEC-A23 items2/3/16; no rewriting existing rows.\n' + AUDIT_DDL + '\n' + show_view((ROOT / '013-performance-schema.sql').read_text(encoding='utf-8'))
            + '\nDELIMITER $$\n' + '\n\n'.join(blocks) + '\nDELIMITER ;\nINSERT INTO SchemaVersions(Version,Description) VALUES(' + str(VERSION) + ",'" + DESCRIPTION + "') ON DUPLICATE KEY UPDATE Description=Description;\n")


if __name__ == '__main__':
    (ROOT / '029-show-operations.sql').write_text(generate(), encoding='utf-8')
