# update-postal-database.yml 產生郵遞資料之後的判斷：推 main 發佈、推到分支開 PR 給人看，或什麼都不做；
# PR 的說明；以及要開新的 PR／issue，還是在還開著的那一個留言。
# 判斷與說明由 test_postal_update.py 測試，ci.yml 與 update-postal-database.yml 都會跑。只用標準函式庫。
import argparse
import json
import os
import sys

NONE = "none"
PUBLISH = "publish"
REVIEW = "review"

# 需要人看時固定用這個分支（每次強制推送）與這個標題，同一件事只開一個 PR 或 issue
REVIEW_BRANCH = "postal-update/review"
REVIEW_TITLE = "chore(postal): 每月更新的郵遞資料需要人工確認"

LOG_TAIL_LINES = 200

# PR 說明的上限是 65536 字元，log 只放尾巴
LOG_TAIL_CHARS = 50000


def parse_exit(text):
    """step 輸出的結束碼；step 沒跑時是空字串，回 None。"""
    text = (text or "").strip()
    return int(text) if text else None


def decide(codegen_exit, changed, tests_exit):
    """codegen 拒寫或測試沒過（包含沒跑）就交給人看；資料沒變（只差產生日期）就不做事；其餘推 main 發佈。"""
    if codegen_exit != 0:
        return REVIEW
    if not changed:
        return NONE
    if tests_exit != 0:
        return REVIEW
    return PUBLISH


def review_target(open_prs, open_issues):
    """還開著的 PR 優先，其次是標題相同的 issue，取最早開的；都沒有就開新的。

    open_prs、open_issues 是 gh pr list／gh issue list --json number,title 的結果。回傳 ("pr" | "issue", 號碼) 或 ("new", None)。
    """
    if open_prs:
        return ("pr", min(pr["number"] for pr in open_prs))
    issues = [issue["number"] for issue in open_issues if issue.get("title") == REVIEW_TITLE]
    if issues:
        return ("issue", min(issues))
    return ("new", None)


def review_body(codegen_exit, tests_exit, file_date, branch, repository, run_id, log_text):
    """開給人看的 PR（或 issue）說明：為什麼停下來、要做什麼、分支在哪，附上 log 的尾巴；完整 log 在這次執行的 artifact。"""
    if codegen_exit != 0:
        reason = (
            "codegen 拒絕寫入 `PostalData.g.cs`，main 沒有更新。通常是官方答案表 "
            "`tools/postal/Postal.Builder/OfficialAnswers.tsv` 和新的 rall1 對不上："
            "依 log 裡「官方答案表」開頭的訊息，向中華郵政官方重新查證那幾列，"
            "更新答案與 rall1 候選郵遞區號後，在這個分支重新產生。"
        )
    else:
        reason = (
            "用新資料產生的 `PostalData.g.cs` 沒有通過測試，main 沒有更新。"
            "多半是官方查過的地址答案變了：依 log 找出失敗的測試，重新查證後修正測試或官方答案表，再合併。"
        )

    # codegen 拒寫時沒有新檔案，分支不推
    where = (
        "這次沒有產生新的檔案，分支沒有更新。"
        if codegen_exit != 0
        else f"分支 [`{branch}`](https://github.com/{repository}/compare/main...{branch}) 上有這次產生的 `PostalData.g.cs`"
        "（每次需要人看時強制推送）。用 GITHUB_TOKEN 開的 PR 不會自動跑 CI，推一個 commit 或關閉再重開 PR 才會跑。"
    )
    tail = "\n".join(log_text.splitlines()[-LOG_TAIL_LINES:])[-LOG_TAIL_CHARS:]
    tests = "沒有跑" if tests_exit is None else str(tests_exit)
    return (
        "每月更新郵遞資料時遇到需要人處理的情況。main 保持不變，假日資料照常發佈。\n\n"
        f"- rall1 日期：{file_date}\n"
        f"- codegen 結束碼：{codegen_exit}\n"
        f"- 測試結束碼：{tests}\n\n"
        f"{reason}\n\n"
        f"{where}\n\n"
        f"完整 log 在[這次執行](https://github.com/{repository}/actions/runs/{run_id})的 artifact `postal-update-log`。\n\n"
        f"<details><summary>log 最後 {LOG_TAIL_LINES} 行</summary>\n\n"
        f"```text\n{tail}\n```\n\n"
        "</details>\n"
    )


def main(argv=None, environ=None):
    environ = os.environ if environ is None else environ
    parser = argparse.ArgumentParser()
    commands = parser.add_subparsers(dest="command", required=True)

    decide_parser = commands.add_parser("decide")
    decide_parser.add_argument("--codegen-exit", default="")
    decide_parser.add_argument("--changed", default="")
    decide_parser.add_argument("--tests-exit", default="")

    body_parser = commands.add_parser("body")
    body_parser.add_argument("--codegen-exit", default="")
    body_parser.add_argument("--tests-exit", default="")
    body_parser.add_argument("--file-date", required=True)
    body_parser.add_argument("--branch", required=True)
    body_parser.add_argument("--repository", required=True)
    body_parser.add_argument("--run-id", required=True)
    body_parser.add_argument("--log", required=True)
    body_parser.add_argument("--output", required=True)

    commands.add_parser("names")

    target_parser = commands.add_parser("target")
    target_parser.add_argument("--prs", required=True)
    target_parser.add_argument("--issues", required=True)

    args = parser.parse_args(argv)
    if args.command == "decide":
        action = decide(parse_exit(args.codegen_exit), args.changed.strip() == "true", parse_exit(args.tests_exit))
        print(action)
        output = environ.get("GITHUB_OUTPUT")
        if output:
            with open(output, "a", encoding="utf-8") as f:
                f.write(f"action={action}\n")
        return 0

    if args.command == "names":
        print(REVIEW_BRANCH)
        print(REVIEW_TITLE)
        return 0

    if args.command == "target":
        with open(args.prs, encoding="utf-8") as f:
            open_prs = json.load(f)
        with open(args.issues, encoding="utf-8") as f:
            open_issues = json.load(f)
        kind, number = review_target(open_prs, open_issues)
        print(kind if number is None else f"{kind} {number}")
        return 0

    with open(args.log, encoding="utf-8", errors="replace") as f:
        log_text = f.read()
    body = review_body(
        parse_exit(args.codegen_exit), parse_exit(args.tests_exit), args.file_date, args.branch, args.repository, args.run_id,
        log_text)
    with open(args.output, "w", encoding="utf-8") as f:
        f.write(body)
    return 0


if __name__ == "__main__":
    sys.exit(main())
