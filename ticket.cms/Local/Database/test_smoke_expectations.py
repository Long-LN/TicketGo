import unittest

from smoke_expectations import MissingSmokeData, compare_public, require_rows


class SmokeExpectationTests(unittest.TestCase):
    def test_current_content_can_be_renamed_without_changing_test_data(self):
        expected = [{'ArticleID': 81, 'Title': 'User edited title'}]
        compare_public({'ResponseCode': 1, 'Data': expected}, expected, 'ArticleID', 'Title', 'news')

    def test_stale_content_wrong_identity_hidden_rows_and_order_fail(self):
        expected = [{'ArticleID': 81, 'Title': 'Current'}, {'ArticleID': 82, 'Title': 'Second'}]
        for actual in (
            [{'ArticleID': 81, 'Title': 'Old'}, expected[1]],
            [{'ArticleID': 1, 'Title': 'Current'}, expected[1]],
            expected + [{'ArticleID': 83, 'Title': 'Hidden'}],
            list(reversed(expected)),
            [],
        ):
            with self.subTest(actual=actual), self.assertRaises(RuntimeError):
                compare_public({'ResponseCode': 1, 'Data': actual}, expected, 'ArticleID', 'Title', 'news')

    def test_failed_envelope_cannot_pass_with_matching_data(self):
        with self.assertRaises(RuntimeError):
            compare_public({'ResponseCode': -1, 'Data': []}, [], 'ArticleID', 'Title', 'news')

    def test_missing_scenario_is_blocked_instead_of_vacuously_passing(self):
        with self.assertRaises(MissingSmokeData):
            require_rows([], 'hidden/future article exclusion')


if __name__ == '__main__':
    unittest.main()
