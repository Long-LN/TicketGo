USE cms_admin_local;
START TRANSACTION;
-- Preserve function IDs and existing grants when moving the local menu entries.
UPDATE AdminFunctions SET ParentID=50,OrderNo=1
WHERE FunctionID=41 AND ActionName='VenueManager'
AND EXISTS(SELECT 1 FROM (SELECT FunctionID FROM AdminFunctions WHERE FunctionID=50 AND ParentID IS NULL) operationsRoot);
UPDATE AdminFunctions SET ParentID=50,OrderNo=2
WHERE FunctionID=42 AND ActionName='HallManage'
AND EXISTS(SELECT 1 FROM (SELECT FunctionID FROM AdminFunctions WHERE FunctionID=50 AND ParentID IS NULL) operationsRoot);
UPDATE AdminFunctions SET OrderNo=3 WHERE FunctionID=51 AND ParentID=50 AND ActionName='ShowManager';
UPDATE AdminFunctions SET OrderNo=4 WHERE FunctionID=52 AND ParentID=50 AND ActionName='ScheduleManager';
-- Hide the synthetic empty group; retain its identity for existing references.
UPDATE AdminFunctions SET IsDisplay=FALSE
WHERE FunctionID=40 AND ParentID IS NULL AND FunctionName='Hệ thống'
AND NOT EXISTS(SELECT 1 FROM (SELECT ParentID FROM AdminFunctions WHERE ParentID=40) remainingChildren);
INSERT IGNORE INTO SchemaVersions(Version,Description)
VALUES(5,'Move local venue and hall menus into operations');
COMMIT;
