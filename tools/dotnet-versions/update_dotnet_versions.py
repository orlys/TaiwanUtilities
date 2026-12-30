#!/usr/bin/env python3
# 依微軟的 releases-index.json 改寫 Directory.Build.props 的目標框架與 global.json 的 SDK 版本。
# 仍受支援的定義：release-type 為 lts，且 support-phase 為 active 或 maintenance。
# 用法：python3 tools/dotnet-versions/update_dotnet_versions.py
# 只用標準函式庫；資料格式不符預期或沒有任何受支援的 LTS 時直接失敗，不寫入任何檔案。

import json
import re
import urllib.request
from pathlib import Path

INDEX_URL = "https://builds.dotnet.microsoft.com/dotnet/release-metadata/releases-index.json"
ROOT = Path(__file__).resolve().parents[2]
RELEASE_TYPES = {"lts", "sts"}
SUPPORT_PHASES = {"preview", "go-live", "active", "maintenance", "eol"}
SUPPORTED_PHASES = {"active", "maintenance"}


def supported_lts_channels(index):
    """回傳仍受支援的 LTS 通道版本，新到舊，例如 [(10, 0)]。"""
    releases = index.get("releases-index") if isinstance(index, dict) else None
    if not isinstance(releases, list) or not releases:
        raise ValueError("releases-index.json: 'releases-index' is missing or empty")

    channels = []
    for release in releases:
        # 每一筆都要認得；微軟新增了沒見過的欄位值時寧可失敗，也不要猜
        if not isinstance(release, dict):
            raise ValueError(f"releases-index.json: unexpected entry {release!r}")
        channel = release.get("channel-version")
        release_type = release.get("release-type")
        support_phase = release.get("support-phase")
        match = re.fullmatch(r"(\d+)\.(\d+)", channel) if isinstance(channel, str) else None
        if match is None or release_type not in RELEASE_TYPES or support_phase not in SUPPORT_PHASES:
            raise ValueError(
                "releases-index.json: unexpected entry "
                f"channel-version={channel!r}, release-type={release_type!r}, support-phase={support_phase!r}")
        if release_type == "lts" and support_phase in SUPPORTED_PHASES:
            channels.append((int(match[1]), int(match[2])))

    if not channels:
        raise ValueError("releases-index.json: no supported LTS release; refusing to write an empty list")
    # netX.Y 的 TFM 寫法從 .NET 5 開始，更舊的是 netcoreappX.Y
    if min(channels)[0] < 5:
        raise ValueError(f"releases-index.json: supported LTS older than .NET 5 is unexpected: {channels!r}")
    return sorted(channels, reverse=True)


def replace_once(text, pattern, value, path):
    new_text, count = re.subn(pattern, lambda match: match[1] + value + match[2], text)
    if count != 1:
        raise ValueError(f"{path}: expected exactly one match of {pattern!r}, found {count}")
    return new_text


def update_files(root, channels):
    """改寫兩個 MSBuild 屬性與 global.json 的 SDK 版本，回傳有變動的檔案。"""
    frameworks = [f"net{major}.{minor}" for major, minor in channels]
    latest_major, latest_minor = channels[0]
    edits = {
        root / "Directory.Build.props": [
            (r"(<SupportedNetTargetFrameworks>)[^<]*(</SupportedNetTargetFrameworks>)", ";".join(frameworks)),
            (r"(<LatestNetTargetFramework>)[^<]*(</LatestNetTargetFramework>)", frameworks[0]),
        ],
        # 只寫功能區段的起點 X.Y.100；rollForward latestFeature 讓 setup-dotnet 與本機都取該版最新的 SDK
        root / "global.json": [
            (r'("version"\s*:\s*")[^"]*(")', f"{latest_major}.{latest_minor}.100"),
        ],
    }

    # 先全部算好再寫，任何一個檔案比對失敗就一個都不寫
    pending = []
    for path, replacements in edits.items():
        with open(path, encoding="utf-8", newline="") as file:
            text = file.read()
        new_text = text
        for pattern, value in replacements:
            new_text = replace_once(new_text, pattern, value, path)
        if new_text != text:
            pending.append((path, new_text))

    for path, new_text in pending:
        with open(path, "w", encoding="utf-8", newline="") as file:
            file.write(new_text)
    return [path for path, _ in pending]


def main():
    with urllib.request.urlopen(INDEX_URL, timeout=60) as response:
        index = json.load(response)
    channels = supported_lts_channels(index)
    print("Supported .NET LTS: " + ", ".join(f"{major}.{minor}" for major, minor in channels))

    changed = update_files(ROOT, channels)
    for path in changed:
        print(f"Updated {path.relative_to(ROOT).as_posix()}")
    if not changed:
        print("Already up to date")


if __name__ == "__main__":
    main()
