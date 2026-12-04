"""Export content gates only when the reviewed local migration is present."""

import contextlib
import io
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

import local_db


class ContentReadSettingsTests(unittest.TestCase):
    def test_content_read_gates_fail_closed_before_all_four_routines_and_version10(self):
        for has_version, routine_count, enabled in [(False, '0', False), (False, '4', False), (True, '3', False), (True, '4', True)]:
            with self.subTest(version10=has_version, routines=routine_count), tempfile.TemporaryDirectory() as directory:
                versions = '\n'.join(str(value) for value in range(1, 11 if has_version else 10))
                with patch.object(local_db, 'RUNTIME', Path(directory)), patch.object(local_db, 'verify_instance', return_value={'db_password': 'private-fixture-only'}), patch.object(local_db, 'mysql_query', side_effect=[versions, routine_count]), contextlib.redirect_stdout(io.StringIO()):
                    local_db.settings()
                config = json.loads((Path(directory) / 'database.settings.json').read_text())['Ticket']['Local']
                for action in ('News_GetTree', 'GetContact', 'GetNewsList', 'GlobalSearch'):
                    self.assertEqual(action not in config['DisabledContentActions'], enabled)
                    self.assertEqual(action not in config['DisabledActions'], enabled)
                for action in ('CancelSchedule', 'AutoRefundBySchedule'):
                    self.assertIn(action, config['DisabledContentActions'])
                for action in ('Checkout', 'Register', 'RequestRefund', 'PartnerDebtPayment'):
                    self.assertIn(action, config['DisabledActions'])


if __name__ == '__main__':
    unittest.main()
