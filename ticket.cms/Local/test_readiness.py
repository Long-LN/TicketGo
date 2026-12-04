import importlib.util
from pathlib import Path
import unittest
from unittest.mock import patch

from local_services import LocalS3

spec = importlib.util.spec_from_file_location('readiness', Path(__file__).with_name('Check-Readiness.py'))
readiness = importlib.util.module_from_spec(spec)
spec.loader.exec_module(readiness)


class ReadinessTests(unittest.TestCase):
    def test_each_dependency_failure_remains_visible_independently(self):
        for failed in ('database', 'redis', 'storage', None):
            with self.subTest(failed=failed), \
                 patch.object(readiness.local_db, 'verify_instance', side_effect=RuntimeError('test') if failed == 'database' else None), \
                 patch.object(readiness.local_db, 'mysql_query', side_effect=['1\n2\n3\n4\n5', '1\n2\n3\n4\n5', '21\n134']), \
                 patch.object(readiness, 'redis_ping', side_effect=OSError('test') if failed == 'redis' else None), \
                 patch.object(readiness, 'LocalS3') as storage:
                storage.return_value.request.return_value = (503 if failed == 'storage' else 200, b'')
                result = readiness.check()
                self.assertEqual('FAIL' if failed else 'PASS', result['result'])
                for name in ('database', 'redis', 'storage'):
                    self.assertEqual('FAIL' if name == failed else 'READY', result[name]['status'])

    def test_missing_migration_blocks_readiness_and_media_writes(self):
        with patch.object(readiness.local_db, 'verify_instance'), \
             patch.object(readiness.local_db, 'mysql_query', side_effect=['1\n2', '1\n2\n3\n4\n5']), \
             patch.object(readiness, 'redis_ping'), patch.object(readiness, 'LocalS3') as storage, \
             patch.object(readiness, 'seed_image') as seed:
            storage.return_value.request.return_value = (200, b'')
            result = readiness.check(seed_media=True)
            self.assertEqual('FAIL', result['result'])
            self.assertEqual('schema_versions_through_017_019', result['database']['step'])
            seed.assert_not_called()

    def test_bucket_and_key_validation_fail_before_transport(self):
        for bucket in ('company', 'ticket-local/other', 'ticket-seed-test-guess'):
            with self.assertRaises(ValueError):
                LocalS3(bucket)
        storage = LocalS3()
        with patch.object(storage.opener, 'open') as transport:
            for key in ('/other', '../other', 'path/../other', 'key?redirect=remote', 'key#fragment'):
                with self.assertRaises(ValueError):
                    storage.request('GET', key)
            transport.assert_not_called()


if __name__ == '__main__':
    unittest.main()
