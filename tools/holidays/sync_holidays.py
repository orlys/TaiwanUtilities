# 把行政院人事行政總處的辦公日曆表（data.gov.tw 資料集 14718）轉成 data/holidays/<西元年>.csv。
# update-holidays.yml 每天在 repo 根目錄執行；挑檔的邏輯由 test_sync_holidays.py 測試，ci.yml 會跑。
import csv, io, re, sys
from datetime import date
from pathlib import Path
from urllib.request import urlopen, Request
from urllib.parse import urlsplit, urlunsplit, quote
import json

API_URL = "https://data.gov.tw/api/v2/rest/dataset/14718"
DATA_DIR = Path("data/holidays")
WEEKDAY_NAMES = {5: "週六", 6: "週日"}

def roc_to_ce(y): return y + 1911

def parse_year(desc):
    m = re.search(r"(\d{2,3})年", desc)
    return roc_to_ce(int(m.group(1))) if m else None

# 檔名裡的版本：「(1141020更新)」這類帶民國日期的取那個日期，只寫「修正」「更新」的排在原始檔之後，原始檔為 0。
# 與 RocHolidayDataSet.SelectGovCsvUrl 同一套規則
def revision(desc):
    m = re.search(r"(?<!\d)\d{6,7}(?!\d)", desc)
    if m: return int(m.group())
    return 1 if ("修正" in desc or "更新" in desc) else 0

def select_csv_per_year(distributions):
    """每個西元年挑一個要下載的 CSV：版本最新的那個，同樣新的取清單裡較後面的；Google 行事曆專用檔不挑。"""
    best = {}
    for d in distributions:
        if d.get("resourceFormat", "").upper() != "CSV": continue
        desc = d.get("resourceDescription", "")
        if "google" in desc.lower(): continue
        y = parse_year(desc)
        if not y: continue
        r = revision(desc)
        if y not in best or r >= best[y][0]:
            best[y] = (r, d)
    return {y: d for y, (r, d) in best.items()}

def main():
    # Fetch metadata
    print("Fetching dataset metadata...")
    with urlopen(Request(API_URL, headers={"User-Agent": "Mozilla/5.0"}), timeout=30) as r:
        distributions = json.loads(r.read())["result"]["distribution"]
    print(f"  Found {len(distributions)} resources")

    # Pick best CSV per year
    best = select_csv_per_year(distributions)
    print(f"  Selected {len(best)} year(s): {sorted(best.keys())}")

    # Process each year
    for year in sorted(best.keys()):
        dist = best[year]
        url = dist.get("resourceDownloadUrl") or dist.get("downloadUrl", "")
        desc = dist.get("resourceDescription", "")
        print(f"\nProcessing {year} ({desc})...")

        # URL encode non-ASCII characters in path and query
        parts = urlsplit(url)
        safe_url = urlunsplit((parts.scheme, parts.netloc, quote(parts.path, safe="/"), quote(parts.query, safe="=&/"), parts.fragment))
        with urlopen(Request(safe_url, headers={"User-Agent": "Mozilla/5.0"}), timeout=30) as r:
            raw = r.read()
        content = None
        for enc in ("utf-8-sig", "utf-8", "big5"):
            try:
                content = raw.decode(enc)
                break
            except (UnicodeDecodeError, ValueError):
                continue
        if content is None:
            content = raw.decode("utf-8", errors="replace")

        rows = []
        for row in csv.reader(io.StringIO(content)):
            if len(row) < 4: continue
            ds = row[0].strip()
            if not re.match(r"^\d{8}$", ds): continue
            is_holiday = row[2].strip() == "2"
            description = row[3].strip()
            try:
                d = date(int(ds[:4]), int(ds[4:6]), int(ds[6:8]))
            except ValueError:
                continue
            role = "none"
            # 2025 年《紀念日及節日實施條例》修法後，勞動節與教師節改為全國放假
            if d.month == 5 and d.day == 1:
                role, is_holiday = ("all" if d.year >= 2025 else "labor"), True
                if not description or description == "工作日": description = "勞動節"
            elif d.month == 9 and d.day == 3:
                role, is_holiday = "soldier", True
                if not description or description == "工作日": description = "軍人節"
            elif d.month == 9 and d.day == 28 and d.year >= 2025:
                role, is_holiday = "all", True
                if not description or description == "工作日": description = "教師節"
            elif is_holiday:
                role = "all"
            if not description:
                description = WEEKDAY_NAMES.get(d.weekday(), "") if is_holiday else "工作日"
            rows.append((ds, is_holiday, role, description))

        if not rows:
            print(f"  WARNING: No rows for {year}, skipping")
            continue
        print(f"  Parsed {len(rows)} rows")

        lines = ["date,     is_holiday, role,     description,"]
        for ds, ih, rl, desc in rows:
            lines.append(f"{ds}, {'true ' if ih else 'false'}, {rl.ljust(8)}, {desc},")
        DATA_DIR.mkdir(parents=True, exist_ok=True)
        (DATA_DIR / f"{year}.csv").write_text("\n".join(lines) + "\n", encoding="utf-8")
        print(f"  Written: data/holidays/{year}.csv")

if __name__ == "__main__":
    main()
