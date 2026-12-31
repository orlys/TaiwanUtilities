# update-postal-database.yml 產生郵遞資料之後的判斷：推 main 發佈、推到分支開 PR 給人看，或什麼都不做；
# 要不要強制推送 review 分支；PR 的說明；以及要開新的 PR／issue，還是在還開著的那一個留言。
# 判斷與說明由 test_postal_update.py 測試，ci.yml 與 update-postal-database.yml 都會跑。只用標準函式庫。
import argparse
import json
import os
import sys

NONE = "none"
PUBLISH = "publish"
REVIEW = "review"

# 需要人看時固定用這個分支（強制推送）與這個標題，同一件事只開一個 PR 或 issue
REVIEW_BRANCH = "postal-update/review"
REVIEW_TITLE = "chore(postal): 每月更新的郵遞資料需要人工確認"

# workflow 提交時用的身分；review 分支上只有它的 commit 時才強制推送
BOT_NAME = "github-actions[bot]"
BOT_EMAIL = "github-actions[bot]@users.noreply.github.com"

PUSH = "push"
KEEP = "keep"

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


def branch_action(state, emails, review_open):
    """強制推送 review 分支之前的判斷。分支不存在，或比 main 多出的 commit 作者與提交者都是 workflow 自己，就推。
    有人的 commit（或查不到分支的狀態）只在 workflow 為這個分支開的 PR 或 issue 還開著時擋住推送，免得蓋掉進行中的修正；
    都關了代表之前的修正已經合併或放棄，照樣強制推送、開新的 PR 或 issue。

    emails 是比 main 多出的每個 commit 的作者與提交者 email；review_open 是 review_target 有沒有找到還開著的 PR 或 issue。
    """
    if not review_open:
        return PUSH
    if state == "absent":
        return PUSH
    if state != "present":
        return KEEP
    return PUSH if all(email.strip() == BOT_EMAIL for email in emails if email.strip()) else KEEP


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


def review_body(codegen_exit, tests_exit, file_date, branch, repository, run_id, log_text, pushed, branch_state="present"):
    """開給人看的 PR（或 issue）說明：為什麼停下來、要做什麼、分支在哪，附上 log 的尾巴；完整 log 在這次執行的 artifact。

    pushed 是這次有沒有強制推送 review 分支；codegen 拒寫時沒有新檔案，一定沒推。
    branch_state 是推送前查到的分支狀態（見 branch_action），沒推時用來說明原因。
    """
    if codegen_exit != 0:
        reason = (
            "codegen 拒絕寫入 `PostalData.g.cs`，main 沒有更新，原因看 log。"
            "可能是官方答案表 `tools/postal/Postal.Builder/OfficialAnswers.tsv` 和新的 rall1 對不上："
            "依 log 裡「官方答案表」開頭的訊息重新查證那幾列（只能問中華郵政網站的 3+3 郵遞區號查詢或中華郵政人員），"
            "更新答案與 rall1 候選郵遞區號；也可能是 SCOOP 有產生器不懂的新寫法，要先更新 `ScopeText`／`ScopeRuleEncoder`。"
            "從 main 開一個新分支修正，在本機下載 rall1 跑 codegen 確認通過"
            "（步驟見 `tools/postal/README.md`）後開 PR；合併後手動觸發這個 workflow 重新產生。"
        )
    else:
        reason = (
            "用新資料產生的 `PostalData.g.cs` 沒有通過測試，main 沒有更新。"
            "可能是 rall1 改版、測試裡的地址答案變了：依 log 找出失敗的測試，確認新答案是 rall1 給的之後修正測試或官方答案表，再合併。"
        )

    link = f"[`{branch}`](https://github.com/{repository}/compare/main...{branch})"
    if codegen_exit != 0:
        where = "這次沒有產生新的檔案，沒有推任何分支。"
    elif pushed:
        where = (
            f"分支 {link} 上有這次產生的 `PostalData.g.cs`。直接在這個分支上修正；"
            "這裡還開著、分支上有你的 commit 時，之後的執行不會覆蓋它，只會在這裡留言；關閉之後，下一次需要人看時會重新強制推送。"
            "用 GITHUB_TOKEN 開的 PR 不會自動跑 CI，推一個 commit 或關閉再重開 PR 才會跑。"
        )
    elif branch_state == "present":
        where = f"分支 {link} 上有不是這個 workflow 推的 commit，這次沒有覆蓋它；這次產生的檔案沒有推上去，結果見下面的 log。"
    else:
        where = f"查不到分支 {link} 的狀態，為了不蓋掉上面可能有的修正，這次產生的檔案沒有推上去，結果見下面的 log。"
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
    body_parser.add_argument("--pushed", default="")
    body_parser.add_argument("--branch-state", default="present")
    body_parser.add_argument("--log", required=True)
    body_parser.add_argument("--output", required=True)

    commands.add_parser("names")

    branch_parser = commands.add_parser("branch")
    branch_parser.add_argument("--state", required=True)
    branch_parser.add_argument("--emails", required=True)
    branch_parser.add_argument("--review-open", default="")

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
        print(BOT_NAME)
        print(BOT_EMAIL)
        return 0

    if args.command == "branch":
        with open(args.emails, encoding="utf-8") as f:
            emails = f.read().splitlines()
        print(branch_action(args.state.strip(), emails, args.review_open.strip() == "true"))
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
        log_text, args.pushed.strip() == "true", args.branch_state.strip())
    with open(args.output, "w", encoding="utf-8") as f:
        f.write(body)
    return 0


if __name__ == "__main__":
    sys.exit(main())
