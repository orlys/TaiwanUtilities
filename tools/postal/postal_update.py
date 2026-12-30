# update-postal-database.yml 產生郵遞資料之後的判斷：推 main 發佈、推到分支開 PR 給人看，或什麼都不做；以及 PR 的說明。
# 判斷與說明由 test_postal_update.py 測試，ci.yml 與 update-postal-database.yml 都會跑。只用標準函式庫。
import argparse
import os
import sys

NONE = "none"
PUBLISH = "publish"
REVIEW = "review"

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


def review_body(codegen_exit, tests_exit, file_date, branch, repository, log_text):
    """開給人看的 PR（或 issue）說明：為什麼停下來、要做什麼、分支在哪，附上 log 的尾巴。"""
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

    tail = "\n".join(log_text.splitlines()[-LOG_TAIL_LINES:])[-LOG_TAIL_CHARS:]
    tests = "沒有跑" if tests_exit is None else str(tests_exit)
    return (
        "每月更新郵遞資料時遇到需要人處理的情況。main 保持不變，假日資料照常發佈。\n\n"
        f"- rall1 日期：{file_date}\n"
        f"- codegen 結束碼：{codegen_exit}\n"
        f"- 測試結束碼：{tests}\n\n"
        f"{reason}\n\n"
        f"分支 [`{branch}`](https://github.com/{repository}/compare/main...{branch}) 上有這次產生的檔案與完整 log"
        "（`postal-update.log`），合併前刪掉 log。\n\n"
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
    body_parser.add_argument("--log", required=True)
    body_parser.add_argument("--output", required=True)

    args = parser.parse_args(argv)
    if args.command == "decide":
        action = decide(parse_exit(args.codegen_exit), args.changed.strip() == "true", parse_exit(args.tests_exit))
        print(action)
        output = environ.get("GITHUB_OUTPUT")
        if output:
            with open(output, "a", encoding="utf-8") as f:
                f.write(f"action={action}\n")
        return 0

    with open(args.log, encoding="utf-8", errors="replace") as f:
        log_text = f.read()
    body = review_body(
        parse_exit(args.codegen_exit), parse_exit(args.tests_exit), args.file_date, args.branch, args.repository, log_text)
    with open(args.output, "w", encoding="utf-8") as f:
        f.write(body)
    return 0


if __name__ == "__main__":
    sys.exit(main())
