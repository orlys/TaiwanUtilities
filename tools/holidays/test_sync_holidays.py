# sync_holidays.py 的挑檔邏輯。執行：python3 -m unittest discover -s tools/holidays
# 檔名照 data.gov.tw 資料集 14718 實際的寫法：原始 CSV、年中的「(1141020更新)」，以及 Google 行事曆專用的「(修正版)」
import unittest

from sync_holidays import select_csv_per_year


def resource(description, url, resource_format="CSV"):
    return {"resourceFormat": resource_format, "resourceDescription": description, "resourceDownloadUrl": url}


# 與 2026-12 實際的資料集同順序（節錄 114、115 年）
DATASET_14718 = [
    resource("114年中華民國政府行政機關辦公日曆表", "https://gov.test/114.csv"),
    resource("114年中華民國政府行政機關辦公日曆表_Google行事曆專用", "https://gov.test/114-google.csv"),
    resource("114年中華民國政府行政機關辦公日曆表(1141020更新)", "https://gov.test/114-1141020.csv"),
    resource("115年中華民國政府行政機關辦公日曆表", "https://gov.test/115.csv"),
    resource("114年中華民國政府行政機關辦公日曆表_Google行事曆專用(修正版)", "https://gov.test/114-google-corrected.csv"),
    resource("115年中華民國政府行政機關辦公日曆表_Google行事曆專用", "https://gov.test/115-google.csv"),
]


def selected_url(distributions, year):
    return select_csv_per_year(distributions)[year]["resourceDownloadUrl"]


class SelectCsvPerYearTests(unittest.TestCase):
    def test_year_with_mid_year_update_picks_the_update_not_the_google_correction(self):
        # 資料集的順序會變，倒過來也要挑到更新版
        for order, distributions in (("dataset", DATASET_14718), ("reversed", DATASET_14718[::-1])):
            with self.subTest(order=order):
                # Act
                url = selected_url(distributions, 2025)

                # Assert
                self.assertEqual("https://gov.test/114-1141020.csv", url)

    def test_year_without_revision_picks_the_original(self):
        # Act
        url = selected_url(DATASET_14718, 2026)

        # Assert
        self.assertEqual("https://gov.test/115.csv", url)

    def test_several_dated_revisions_in_any_order_pick_the_latest_date(self):
        # Arrange
        distributions = [
            resource("114年中華民國政府行政機關辦公日曆表(1141201更新)", "https://gov.test/1141201.csv"),
            resource("114年中華民國政府行政機關辦公日曆表(1141020更新)", "https://gov.test/1141020.csv"),
            resource("114年中華民國政府行政機關辦公日曆表", "https://gov.test/original.csv"),
            resource("114年中華民國政府行政機關辦公日曆表(1140301修正)", "https://gov.test/1140301.csv"),
        ]

        # Act
        url = selected_url(distributions, 2025)

        # Assert
        self.assertEqual("https://gov.test/1141201.csv", url)

    def test_undated_revision_beats_the_original(self):
        for suffix in ("(修正版)", "(更新)"):
            with self.subTest(suffix=suffix):
                # Arrange
                distributions = [
                    resource("114年中華民國政府行政機關辦公日曆表" + suffix, "https://gov.test/revised.csv"),
                    resource("114年中華民國政府行政機關辦公日曆表", "https://gov.test/original.csv"),
                ]

                # Act
                url = selected_url(distributions, 2025)

                # Assert
                self.assertEqual("https://gov.test/revised.csv", url)

    def test_only_google_calendar_files_or_other_formats_select_nothing_for_that_year(self):
        # Arrange
        distributions = [
            resource("116年中華民國政府行政機關辦公日曆表_Google行事曆專用(修正版)", "https://gov.test/116-google.csv"),
            resource("116年中華民國政府行政機關辦公日曆表_google行事曆專用", "https://gov.test/116-google-lower.csv"),
            resource("116年中華民國政府行政機關辦公日曆表", "https://gov.test/116.json", resource_format="JSON"),
        ]

        # Act
        selected = select_csv_per_year(distributions)

        # Assert
        self.assertNotIn(2027, selected)


if __name__ == "__main__":
    unittest.main()
