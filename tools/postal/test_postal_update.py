# postal_update.py 的判斷、PR 說明與去重。執行：python3 -m unittest discover -s tools/postal
import io
import json
import os
import tempfile
import unittest
from contextlib import redirect_stdout

from postal_update import (
    BOT_EMAIL, BOT_NAME, KEEP, NONE, PUBLISH, PUSH, REVIEW, REVIEW_BRANCH, REVIEW_TITLE,
    branch_action, decide, main, parse_exit, review_body, review_target)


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
    def test_codegen_refusal_points_at_the_official_answer_table_and_the_scoop_checks(self):
        # Act
        body = review_body(1, None, "2027-01-02", "postal-update/review", "orlys/TaiwanUtilities", "9", "❌ 官方答案表", False)

        # Assert
        self.assertIn("OfficialAnswers.tsv", body)
        self.assertIn("重新查證", body)
        # 表是空的時，拒寫只會來自 SCOOP 的檢查
        self.assertIn("ScopeText", body)
        self.assertIn("測試結束碼：沒有跑", body)
        self.assertIn("沒有推任何分支", body)
        self.assertNotIn("/compare/", body)
        self.assertIn("https://github.com/orlys/TaiwanUtilities/actions/runs/9", body)

    def test_codegen_refusal_says_to_fix_the_table_on_a_new_branch_from_main(self):
        # Act
        body = review_body(1, None, "2027-01-02", "postal-update/review", "o/r", "9", "❌ 官方答案表", False)

        # Assert
        # 拒寫時沒有推分支，不能叫人「在這個分支」修
        self.assertNotIn("這個分支", body)
        self.assertIn("從 main 開一個新分支", body)
        self.assertIn("跑 codegen", body)
        self.assertIn("手動觸發這個 workflow", body)

    def test_failed_tests_say_main_was_not_updated(self):
        # Act
        body = review_body(0, 1, "2027-01-02", "postal-update/review", "o/r", "9", "Failed!", True)

        # Assert
        self.assertIn("沒有通過測試", body)
        self.assertIn("main 沒有更新", body)
        self.assertIn("Failed!", body)
        self.assertIn("https://github.com/o/r/compare/main...postal-update/review", body)
        self.assertIn("直接在這個分支上修正", body)
        self.assertIn("之後的執行不會覆蓋它", body)
        self.assertIn("不會自動跑 CI", body)
        self.assertIn("artifact `postal-update-log`", body)

    def test_branch_with_someone_elses_commits_says_it_was_not_overwritten(self):
        # Act
        body = review_body(0, 1, "2027-01-02", "postal-update/review", "o/r", "9", "Failed!", False)

        # Assert
        self.assertIn("沒有覆蓋它", body)
        self.assertIn("https://github.com/o/r/compare/main...postal-update/review", body)
        self.assertNotIn("直接在這個分支上修正", body)

    def test_branch_whose_state_could_not_be_read_says_so(self):
        # Act
        body = review_body(0, 1, "2027-01-02", "postal-update/review", "o/r", "9", "Failed!", False, "unknown")

        # Assert
        self.assertIn("查不到分支", body)
        self.assertNotIn("不是這個 workflow 推的 commit", body)

    def test_long_log_keeps_only_its_tail(self):
        # Arrange
        log = "\n".join(f"line {i}" for i in range(1000))

        # Act
        body = review_body(0, 1, "d", "b", "o/r", "9", log, True)

        # Assert
        self.assertIn("line 999", body)
        self.assertIn("line 800", body)
        self.assertNotIn("line 799\n", body)


class BranchActionTests(unittest.TestCase):
    def test_branch_with_only_the_workflows_commits_is_pushed(self):
        # Act / Assert
        self.assertEqual(PUSH, branch_action("present", [BOT_EMAIL, BOT_EMAIL, ""], True))

    def test_commit_by_someone_else_with_the_review_open_is_kept(self):
        for emails in (["someone@example.com", BOT_EMAIL], [BOT_EMAIL, "noreply@github.com"]):
            with self.subTest(emails=emails):
                # Act / Assert
                # 作者或提交者有一個不是 workflow 就算人的 commit（網頁上改的提交者是 noreply@github.com）
                self.assertEqual(KEEP, branch_action("present", emails, True))

    def test_commit_by_someone_else_with_nothing_open_is_pushed(self):
        # Act / Assert
        # PR 與 issue 都關了：之前的修正已經合併或放棄
        self.assertEqual(PUSH, branch_action("present", ["someone@example.com", BOT_EMAIL], False))

    def test_branch_that_does_not_exist_is_pushed(self):
        # Act / Assert
        self.assertEqual(PUSH, branch_action("absent", [], True))

    def test_branch_with_nothing_beyond_main_is_pushed(self):
        # Act / Assert
        self.assertEqual(PUSH, branch_action("present", [], True))

    def test_unknown_branch_state_with_the_review_open_is_kept(self):
        # Act / Assert
        self.assertEqual(KEEP, branch_action("unknown", [], True))

    def test_unknown_branch_state_with_nothing_open_is_pushed(self):
        # Act / Assert
        self.assertEqual(PUSH, branch_action("unknown", [], False))


class ReviewTargetTests(unittest.TestCase):
    def test_nothing_open_opens_a_new_one(self):
        # Act / Assert
        self.assertEqual(("new", None), review_target([], []))

    def test_open_pull_request_gets_the_update_even_with_an_open_issue(self):
        # Act
        target = review_target([{"number": 12, "title": REVIEW_TITLE}], [{"number": 7, "title": REVIEW_TITLE}])

        # Assert
        self.assertEqual(("pr", 12), target)

    def test_open_issue_with_the_review_title_gets_the_update(self):
        # Act
        target = review_target([], [{"number": 9, "title": REVIEW_TITLE}, {"number": 7, "title": REVIEW_TITLE}])

        # Assert
        self.assertEqual(("issue", 7), target)

    def test_open_issue_with_another_title_is_not_reused(self):
        # Act
        target = review_target([], [{"number": 5, "title": "郵遞資料的其他問題"}])

        # Assert
        self.assertEqual(("new", None), target)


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
                "--repository=o/r", "--run-id=9", "--log", log, "--output", output,
            ], {})

            # Assert
            with open(output, encoding="utf-8") as f:
                self.assertIn("第 12 行 rall1 改版了", f.read())

    def test_names_prints_the_review_branch_and_title(self):
        # Act
        with redirect_stdout(io.StringIO()) as printed:
            main(["names"], {})

        # Assert
        self.assertEqual(f"{REVIEW_BRANCH}\n{REVIEW_TITLE}\n{BOT_NAME}\n{BOT_EMAIL}\n", printed.getvalue())

    def test_branch_reads_the_emails_and_prints_the_action(self):
        with tempfile.TemporaryDirectory() as directory:
            # Arrange
            emails = os.path.join(directory, "emails.txt")
            with open(emails, "w", encoding="utf-8") as f:
                f.write(f"{BOT_EMAIL}\nsomeone@example.com\n")

            # Act
            with redirect_stdout(io.StringIO()) as printed:
                main(["branch", "--state", "present", "--emails", emails, "--review-open", "true"], {})

            # Assert
            self.assertEqual("keep\n", printed.getvalue())

    def test_target_reads_the_gh_lists_and_prints_kind_and_number(self):
        with tempfile.TemporaryDirectory() as directory:
            # Arrange
            prs = os.path.join(directory, "prs.json")
            issues = os.path.join(directory, "issues.json")
            with open(prs, "w", encoding="utf-8") as f:
                json.dump([], f)
            with open(issues, "w", encoding="utf-8") as f:
                json.dump([{"number": 3, "title": REVIEW_TITLE}], f, ensure_ascii=False)

            # Act
            with redirect_stdout(io.StringIO()) as printed:
                main(["target", "--prs", prs, "--issues", issues], {})

            # Assert
            self.assertEqual("issue 3\n", printed.getvalue())


if __name__ == "__main__":
    unittest.main()
