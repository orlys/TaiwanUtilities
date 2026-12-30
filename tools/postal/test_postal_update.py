# postal_update.py 的判斷與 PR 說明。執行：python3 -m unittest discover -s tools/postal
import io
import os
import tempfile
import unittest
from contextlib import redirect_stdout

from postal_update import NONE, PUBLISH, REVIEW, decide, main, parse_exit, review_body


class DecideTests(unittest.TestCase):
    def test_codegen_refused_goes_to_review_whatever_else_happened(self):
        for changed, tests_exit in ((False, None), (True, None), (True, 0)):
            with self.subTest(changed=changed, tests_exit=tests_exit):
                # Act
                action = decide(1, changed, tests_exit)

                # Assert
                self.assertEqual(REVIEW, action)

    def test_only_the_generated_date_changed_does_nothing(self):
        # Act
        action = decide(0, False, None)

        # Assert
        self.assertEqual(NONE, action)

    def test_changed_data_that_passes_the_tests_is_published(self):
        # Act
        action = decide(0, True, 0)

        # Assert
        self.assertEqual(PUBLISH, action)

    def test_changed_data_that_fails_or_skips_the_tests_goes_to_review(self):
        for tests_exit in (1, None):
            with self.subTest(tests_exit=tests_exit):
                # Act
                action = decide(0, True, tests_exit)

                # Assert
                self.assertEqual(REVIEW, action)


class ParseExitTests(unittest.TestCase):
    def test_step_that_did_not_run_has_no_exit_code(self):
        # Act / Assert
        self.assertIsNone(parse_exit(""))
        self.assertIsNone(parse_exit(None))
        self.assertEqual(0, parse_exit("0"))
        self.assertEqual(1, parse_exit(" 1 "))


class ReviewBodyTests(unittest.TestCase):
    def test_codegen_refusal_points_at_the_official_answer_table(self):
        # Act
        body = review_body(1, None, "2027-01-02", "postal-update/run-9", "orlys/TaiwanUtilities", "❌ 官方答案表")

        # Assert
        self.assertIn("OfficialAnswers.tsv", body)
        self.assertIn("重新查證", body)
        self.assertIn("測試結束碼：沒有跑", body)
        self.assertIn("https://github.com/orlys/TaiwanUtilities/compare/main...postal-update/run-9", body)

    def test_failed_tests_say_main_was_not_updated(self):
        # Act
        body = review_body(0, 1, "2027-01-02", "b", "o/r", "Failed!")

        # Assert
        self.assertIn("沒有通過測試", body)
        self.assertIn("main 沒有更新", body)
        self.assertIn("Failed!", body)

    def test_long_log_keeps_only_its_tail(self):
        # Arrange
        log = "\n".join(f"line {i}" for i in range(1000))

        # Act
        body = review_body(0, 1, "d", "b", "o/r", log)

        # Assert
        self.assertIn("line 999", body)
        self.assertIn("line 800", body)
        self.assertNotIn("line 799\n", body)


class MainTests(unittest.TestCase):
    def test_decide_writes_the_action_to_the_step_output(self):
        with tempfile.TemporaryDirectory() as directory:
            # Arrange
            output = os.path.join(directory, "output")

            # Act
            with redirect_stdout(io.StringIO()) as printed:
                main(["decide", "--codegen-exit=0", "--changed=true", "--tests-exit=0"], {"GITHUB_OUTPUT": output})

            # Assert
            self.assertEqual("publish\n", printed.getvalue())
            with open(output, encoding="utf-8") as f:
                self.assertEqual("action=publish\n", f.read())

    def test_decide_with_skipped_steps_after_a_refusal_goes_to_review(self):
        with tempfile.TemporaryDirectory() as directory:
            # Arrange
            output = os.path.join(directory, "output")

            # Act
            with redirect_stdout(io.StringIO()) as printed:
                main(["decide", "--codegen-exit=1", "--changed=", "--tests-exit="], {"GITHUB_OUTPUT": output})

            # Assert
            with open(output, encoding="utf-8") as f:
                self.assertEqual("action=review\n", f.read())

    def test_body_reads_the_log_and_writes_the_description(self):
        with tempfile.TemporaryDirectory() as directory:
            # Arrange
            log = os.path.join(directory, "postal-update.log")
            output = os.path.join(directory, "body.md")
            with open(log, "w", encoding="utf-8") as f:
                f.write("官方答案表：第 12 行 rall1 改版了\n")

            # Act
            main([
                "body", "--codegen-exit=1", "--tests-exit=", "--file-date=2027-01-02", "--branch=b",
                "--repository=o/r", "--log", log, "--output", output,
            ], {})

            # Assert
            with open(output, encoding="utf-8") as f:
                self.assertIn("第 12 行 rall1 改版了", f.read())


if __name__ == "__main__":
    unittest.main()
