"""DEC-A23: atomic local venue save and stop guards; no connection or writes on import."""
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parent
NAMES = ('CMS_SP_Venue_Save', 'CMS_SP_Venue_ChangeStatus')


def blocks(source):
    result = {}
    for name in NAMES:
        start = source.index('DROP PROCEDURE IF EXISTS ' + name + '$$')
        end = source.index('\nEND$$', start) + len('\nEND$$')
        result[name] = source[start:end]
    return result


def generate():
    source = blocks((ROOT / '014-performance-procedures.sql').read_text(encoding='utf-8'))
    for name in NAMES:
        condition = "p_Status='INACTIVE'" if name.endswith('_Save') else "p_NewStatus='INACTIVE'"
        replacement = "p_Status<>'ACTIVE'" if name.endswith('_Save') else "p_NewStatus<>'ACTIVE'"
        old = condition + " AND EXISTS(SELECT 1 FROM Halls h JOIN ShowSchedules s ON s.HallId=h.HallId WHERE h.VenueId=p_VenueID AND NOT h.IsDeleted AND NOT s.IsDeleted AND s.Status NOT IN ('ENDED','CANCELED'))"
        new = replacement + " AND EXISTS(SELECT 1 FROM Halls h JOIN ShowSchedules s ON s.HallId=h.HallId WHERE h.VenueId=p_VenueID AND NOT h.IsDeleted AND NOT s.IsDeleted AND s.Status<>'CANCELED' AND s.EndTime>NOW())"
        if old not in source[name] and new not in source[name]:
            raise RuntimeError('Unexpected venue guard; refuse generation.')
        source[name] = source[name].replace(old, new)
    source[NAMES[0]] = source[NAMES[0]].replace('VenueAddr=p_VenueAddr,ProvinceId=p_ProvinceId,Status=p_Status,Note=p_Note,', 'VenueAddr=TRIM(p_VenueAddr),ProvinceId=COALESCE(p_ProvinceId,ProvinceId),Status=p_Status,Note=COALESCE(p_Note,Note),')
    return 'USE ticket_local;\n-- DEC-A23 items3/16. Preserve signature; no data rewrites.\nDELIMITER $$\n' + '\n\n'.join(source.values()) + "\nDELIMITER ;\nINSERT INTO SchemaVersions(Version,Description) VALUES(12,'Local venue atomic save and active schedule guards') ON DUPLICATE KEY UPDATE Description=Description;\n"


if __name__ == '__main__':
    (ROOT / '027-venue-operations.sql').write_text(generate(), encoding='utf-8')
