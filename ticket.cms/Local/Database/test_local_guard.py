import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

import local_db


class LocalTargetTests(unittest.TestCase):
    def test_accepts_only_the_owned_loopback_endpoint_and_schema(self):
        for schema in ('cms_admin_local', 'ticket_local'):
            local_db.validate_target('127.0.0.1', 33407, schema)

    def test_rejects_remote_dns_multiple_hosts_other_ports_and_schemas(self):
        values = [
            ('company.invalid', 33407, 'cms_admin_local'),
            ('127.0.0.1,company.invalid', 33407, 'cms_admin_local'),
            ('localhost', 33407, 'cms_admin_local'),
            ('0.0.0.0', 33407, 'cms_admin_local'),
            ('127.0.0.1', 3306, 'cms_admin_local'),
            ('127.0.0.1', 33407, 'production'),
        ]
        for value in values:
            with self.subTest(target=value):
                with self.assertRaises(ValueError):
                    local_db.validate_target(*value)

    def test_bad_persisted_target_fails_before_client_or_socket(self):
        with tempfile.TemporaryDirectory() as temporary:
            runtime = Path(temporary)
            (runtime / 'credentials.json').write_text(json.dumps({
                'host': 'company.invalid', 'port': 33407, 'schema': 'cms_admin_local',
            }), encoding='utf-8')
            with patch.object(local_db, 'RUNTIME', runtime), patch.object(local_db.subprocess, 'run') as client:
                with self.assertRaises(ValueError):
                    local_db.mysql_query('SELECT 1')
                client.assert_not_called()

    def test_missing_configuration_never_falls_back_to_application_settings(self):
        with tempfile.TemporaryDirectory() as temporary:
            with patch.object(local_db, 'RUNTIME', Path(temporary)), patch.object(local_db.subprocess, 'run') as client:
                with self.assertRaises(FileNotFoundError):
                    local_db.mysql_query('SELECT 1')
                client.assert_not_called()

    def test_failed_instance_identity_blocks_migrations(self):
        with patch.object(local_db, 'verify_instance', side_effect=RuntimeError('identity mismatch')), patch.object(local_db, 'mysql_query') as client:
            with self.assertRaises(RuntimeError):
                local_db.migrate()
            client.assert_not_called()

    def test_failed_instance_identity_blocks_shutdown(self):
        with patch.object(local_db, 'verify_instance', side_effect=RuntimeError('identity mismatch')), patch.object(local_db, 'mysql_query') as client:
            with self.assertRaises(RuntimeError):
                local_db.stop()
            client.assert_not_called()


if __name__ == '__main__':
    unittest.main()
