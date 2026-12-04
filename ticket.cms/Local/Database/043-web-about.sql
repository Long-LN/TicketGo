USE ticket_local;
-- Approved19/11 contract23: public projection only, no CMS metadata or content writes.
DELIMITER $$
CREATE PROCEDURE SP_About_Get()
BEGIN
 SELECT ContentHTML FROM AboutContent WHERE ContentID=1;
END$$
DELIMITER ;
INSERT INTO SchemaVersions(Version,Description) VALUES('26','Public local About read projection');
