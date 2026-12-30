namespace TaiwanUtilities;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using TaiwanUtilities.Internals;

partial class PostalAddress
#if NET7_0_OR_GREATER
    : IParsable<PostalAddress>
#endif
{
    /// <summary>
    /// 從地址字串解析組件
    /// </summary>
    /// <param name="address">台灣地址字串</param>
    /// <returns>解析後的地址組件</returns>
    /// <example>
    /// <code>
    /// var comp = PostalAddress.Parse("臺北市信義區市府路1之2號3樓");
    /// Console.WriteLine(comp.City);        // 臺北市
    /// Console.WriteLine(comp.District);    // 信義區
    /// Console.WriteLine(comp.Road);        // 市府路
    /// Console.WriteLine(comp.Number);      // 1
    /// Console.WriteLine(comp.SubNumbers?[0]);   // 2
    /// Console.WriteLine(comp.Floor);       // 3樓
    /// </code>
    /// </example>
    /// <exception cref="ArgumentNullException"><paramref name="address"/> 為 <see langword="null"/></exception>
    /// <exception cref="FormatException">字串中找不到任何地址單位（縣市、鄉鎮市區、路街、巷弄、號、樓等）</exception>
    public static PostalAddress Parse(string address)
    {
        return Parse(address, null);
    }

    /// <summary>
    /// 從地址字串解析組件
    /// </summary>
    /// <remarks>
    /// <paramref name="provider"/> 不影響解析結果，僅為符合 <c>IParsable</c> 的簽章
    /// </remarks>
    /// <param name="address">台灣地址字串</param>
    /// <param name="provider">未使用</param>
    /// <returns>解析後的地址組件</returns>
    /// <exception cref="ArgumentNullException"><paramref name="address"/> 為 <see langword="null"/></exception>
    /// <exception cref="FormatException">字串中找不到任何地址單位（縣市、鄉鎮市區、路街、巷弄、號、樓等）</exception>
    public static PostalAddress Parse(string address, IFormatProvider? provider)
    {
        Guard.ThrowIfNull(address);

        var components = ParseCore(address, out var hasAddressUnit);
        if (!hasAddressUnit)
        {
            // 沒有任何地址單位，視為不是地址
            throw new FormatException($"Input string '{address}' does not contain any Taiwan address unit.");
        }

        return components;
    }

    /// <summary>
    /// 寬鬆切分：永不拋出例外，辨識不出的部分留空
    /// </summary>
    /// <remarks>
    /// 供程式庫內部在「查詢／驗證會自行回報找不到」的流程使用；對外請用 <see cref="Parse(string)"/> 或 <c>TryParse</c>
    /// </remarks>
    internal static PostalAddress ParseLenient(string? address)
    {
        return ParseCore(address, out _);
    }

    private static PostalAddress ParseCore(string? address, out bool hasAddressUnit)
    {
        hasAddressUnit = false;

        if ((address is null) || string.IsNullOrWhiteSpace(address))
        {
            return new PostalAddress { RawAddress = address ?? string.Empty };
        }

        var addr = new AddressTokenizer(address);
        var components = new PostalAddress
        {
            RawAddress = address,
            NormalizedAddress = addr.Flat(),
            RoadKey = addr.MatchedRoadKey,
            WrittenZipCode = addr.WrittenZipCode
        };

        // 使用啟發式規則提取各組件
        var tokens = addr.Tokens;

        for (int i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            var no = token[AddressTokenizer.NO];
            var subno = token[AddressTokenizer.SUBNO];
            var name = token[AddressTokenizer.NAME];
            var unit = token[AddressTokenizer.UNIT];

            if (!string.IsNullOrEmpty(unit))
            {
                // 至少認得一個地址單位，才算是地址
                hasAddressUnit = true;
            }

            // 解析門牌號碼和附號
            if (!string.IsNullOrEmpty(no) && unit == "號")
            {
                if (int.TryParse(no, out var number))
                {
                    components.Number = number;
                }

                // 檢查前一個 token 是否為「臨」（臨時門牌）
                if (i >= 1 && tokens[i - 1][AddressTokenizer.NAME] == "臨")
                {
                    components.IsTemporary = true;
                }

                // 解析所有附號（支援多層：之1之1之1）
                if (!string.IsNullOrEmpty(subno))
                {
                    var subNumbers = new List<int>();
                    var parts = subno.Split(['之'], StringSplitOptions.RemoveEmptyEntries);
                    foreach (var part in parts)
                    {
                        if (int.TryParse(part, out var sn))
                        {
                            subNumbers.Add(sn);
                        }
                    }

                    if (subNumbers.Count > 0)
                    {
                        components.SubNumbers = subNumbers;
                    }
                }
            }

            // 解析樓層
            if (!string.IsNullOrEmpty(no) && unit == "樓")
            {
                if (i >= 1 && IsBasementPrefix(tokens[i - 1]))
                {
                    components.Floor = "地下" + no + "樓";
                    components.IsBasement = true;
                }
                else
                {
                    components.Floor = no + "樓";
                }

                // 檢查下一個 token 是否為「之N」格式（如：5樓之3）
                if (i + 1 < tokens.Count)
                {
                    var nextToken = tokens[i + 1];
                    var nextName = nextToken[AddressTokenizer.NAME];

                    if (!string.IsNullOrEmpty(nextName) && nextName.StartsWith("之"))
                    {
                        var subFloorStr = nextName[1..];
                        if (int.TryParse(subFloorStr, out var subFloor))
                        {
                            components.SubFloor = subFloor;
                        }
                    }
                }
            }

            // 解析層（地下樓層）
            if (!string.IsNullOrEmpty(no) && unit == "層")
            {
                if (i >= 1 && IsBasementPrefix(tokens[i - 1]))
                {
                    components.Floor = "地下" + no + "層";
                    components.IsBasement = true;
                }
                else
                {
                    components.Floor = no + "層";
                }
            }

            // 解析室號（處理「5樓之3室」格式）
            if (!string.IsNullOrEmpty(no) && unit == "室")
            {
                components.Room = no + "室";

                if (i >= 2 &&
                    tokens[i - 1][AddressTokenizer.NAME] == "之" &&
                    tokens[i - 2][AddressTokenizer.UNIT] == "樓")
                {
                    if (int.TryParse(no, out var subFloor))
                    {
                        components.SubFloor = subFloor;
                    }
                }
            }

            // 解析縣市
            if (unit == "縣" || (unit == "市" && string.IsNullOrEmpty(components.City)))
            {
                components.City = name + unit;
            }
            else if (string.IsNullOrEmpty(unit) && !string.IsNullOrEmpty(name) &&
                     string.IsNullOrEmpty(components.City) && i == 0)
            {
                components.City = name;
            }

            // 解析區鄉鎮市；已有行政區時，後面以「區、鎮、鄉、市」結尾的是路名（茂林社區、二鎮）或大樓分區（B區）
            // 特殊地區的行政區沒有區鄉鎮市字尾（東沙、南沙、釣魚臺列），以資料表為準
            if (string.IsNullOrEmpty(components.District) &&
                (unit is "區" or "鄉" or "鎮" || (unit == "市" && !string.IsNullOrEmpty(components.City) && components.City!.EndsWith("縣")) ||
                 (!string.IsNullOrEmpty(components.City) && !string.IsNullOrEmpty(name) && PostalLookup.DistrictExists(components.City!, name + unit))))
            {
                components.District = name + unit;
            }

            // 解析村里
            if (unit is "村" or "里")
            {
                if (string.IsNullOrEmpty(components.Village))
                {
                    components.Village = name + unit;
                }
            }

            // 解析鄰
            if (unit == "鄰")
            {
                if (!string.IsNullOrEmpty(no))
                {
                    components.Neighborhood = no + "鄰";
                }
                else if (!string.IsNullOrEmpty(name))
                {
                    var neighborhoodNum = System.Text.RegularExpressions.Regex.Match(name, @"\d+");
                    if (neighborhoodNum.Success)
                    {
                        components.Neighborhood = neighborhoodNum.Value + "鄰";
                    }
                }
            }

            // 解析路街
            if (unit is "路" or "街" or "道")
            {
                components.Road = name + unit;
            }

            // 解析線（專用道路）
            if (unit == "線")
            {
                var branchNumber = "";
                if (!string.IsNullOrEmpty(subno))
                {
                    branchNumber = subno.Replace("之", "-");
                }

                if (i >= 1 && !string.IsNullOrEmpty(tokens[i - 1][AddressTokenizer.NAME]) &&
                    string.IsNullOrEmpty(tokens[i - 1][AddressTokenizer.UNIT]))
                {
                    var roadPrefix = tokens[i - 1][AddressTokenizer.NAME];
                    components.Road = roadPrefix + no + branchNumber + unit;
                }
                else if (!string.IsNullOrEmpty(no))
                {
                    components.Road = no + branchNumber + unit;
                }
            }

            // 解析段
            if (unit == "段")
            {
                if (!string.IsNullOrEmpty(no))
                {
                    components.Section = no + "段";
                }
                else if (!string.IsNullOrEmpty(name))
                {
                    // NAME 若為純數字（段號已與路名分離，如 tokenizer 剝離後的「10」），
                    // 直接當段號用；不可套 ^(.+?)(\d+)$，否則「10」會被拆成路名「1」+段號「0」。
                    if (IsAllAsciiDigits(name))
                    {
                        components.Section = name + "段";
                    }
                    else if (TrySplitTrailingChineseOrdinal(name, out var chineseRoadName, out var chineseSectionNo))
                    {
                        if (string.IsNullOrEmpty(components.Road))
                        {
                            components.Road = chineseRoadName;
                        }

                        components.Section = chineseSectionNo + "段";
                    }
                    else
                    {
                        var match = System.Text.RegularExpressions.Regex.Match(name, @"^(.+?)(\d+)$");
                        if (match.Success)
                        {
                            var roadName = match.Groups[1].Value;
                            var sectionNo = match.Groups[2].Value;

                            if (string.IsNullOrEmpty(components.Road))
                            {
                                components.Road = roadName;
                            }

                            components.Section = sectionNo + "段";
                        }
                        else
                        {
                            components.Section = name + "段";
                        }
                    }
                }
            }

            // 解析巷
            if (unit == "巷")
            {
                if (!string.IsNullOrEmpty(no))
                {
                    components.Lane = no + subno + "巷";
                }
                else if (!string.IsNullOrEmpty(name))
                {
                    if (string.IsNullOrEmpty(components.Road))
                    {
                        components.Road = name + unit;
                    }
                    else if (string.IsNullOrEmpty(components.Lane))
                    {
                        // 具名巷（如 中興路「中一巷」）自複合路名鍵拆出，Road 已填則落 Lane
                        components.Lane = name + unit;
                    }
                }
            }

            // 解析弄
            if (unit == "弄")
            {
                if (!string.IsNullOrEmpty(no))
                {
                    components.Alley = no + subno + "弄";
                }
                else if (!string.IsNullOrEmpty(name))
                {
                    if (string.IsNullOrEmpty(components.Road))
                    {
                        components.Road = name + unit;
                    }
                    else if (string.IsNullOrEmpty(components.Alley))
                    {
                        components.Alley = name + unit;
                    }
                }
            }

            // 解析衖（弄的下級）
            if (unit == "衖")
            {
                if (!string.IsNullOrEmpty(no))
                {
                    components.SubAlley = no + "衖";
                }
            }

            // 「B3」：沒寫「樓」的地下樓層，只認門牌之後、還沒寫樓層時的 B1–B9；「5樓B3」的 B3 是戶號，B12 多半是店號
            if (string.IsNullOrEmpty(unit) && components.Number.HasValue && string.IsNullOrEmpty(components.Floor) && TryParseBasementShorthand(name, out var basement))
            {
                components.Floor = "地下" + basement + "樓";
                components.IsBasement = true;
            }

            // 識別無單位字的地名（眷村、老聚落等）
            if (string.IsNullOrEmpty(unit) && !string.IsNullOrEmpty(name))
            {
                var knownPrefixes = new[] { "臨", "地下", "B", "b", "Ｂ", "ｂ", "之" };

                var isRoadLinePrefix = i + 1 < tokens.Count &&
                                      tokens[i + 1][AddressTokenizer.UNIT] == "線";

                if (!string.IsNullOrEmpty(components.City) &&
                    !string.IsNullOrEmpty(components.District) &&
                    i < tokens.Count - 1 &&
                    !knownPrefixes.Contains(name) &&
                    !isRoadLinePrefix)
                {
                    components.Locality = name;
                }
            }
        }

        components.SealRoadKey();
        return components;
    }

    // 地下樓層的前綴：「地下1樓」，或慣寫的「B1樓」
    private static bool IsBasementPrefix(string? name)
    {
        return name is "地下" or "B" or "b" or "Ｂ" or "ｂ";
    }

    // 樓層前一個 token 只有前綴、沒有單位時才是地下樓層；「B區1樓」的 B 是區名。前面隔著棟別的「A棟地下1樓」也算
    private static bool IsBasementPrefix(string[] token)
    {
        var name = token[AddressTokenizer.NAME];
        return string.IsNullOrEmpty(token[AddressTokenizer.UNIT])
            && (IsBasementPrefix(name) || ((name != null) && name.EndsWith("地下", StringComparison.Ordinal)));
    }

    private static bool TryParseBasementShorthand(string? name, out int basement)
    {
        basement = 0;
        return (name is { Length: >= 2 })
            && IsBasementPrefix(name.Substring(0, 1))
            && int.TryParse(name.Substring(1), NumberStyles.None, CultureInfo.InvariantCulture, out basement)
            && (basement is > 0 and < 10);
    }

    /// <summary>
    /// 嘗試從地址字串解析組件
    /// </summary>
    /// <param name="address">台灣地址字串</param>
    /// <param name="result">解析後的地址組件；失敗時為 <see langword="null"/></param>
    /// <returns>字串中至少認得一個地址單位時為 <see langword="true"/>，與 <see cref="Parse(string)"/> 的成功條件相同</returns>
    public static bool TryParse(
        [NotNullWhen(true)] string? address,
        [NotNullWhen(true)] out PostalAddress? result)
    {
        return TryParse(address, null, out result);
    }

    /// <summary>
    /// 嘗試從地址字串解析組件
    /// </summary>
    public static bool TryParse(
        [NotNullWhen(true)] string? address,
        IFormatProvider? provider,
        [NotNullWhen(true)] out PostalAddress? result)
    {
        var components = ParseCore(address, out var hasAddressUnit);
        result = hasAddressUnit ? components : null;
        return hasAddressUnit;
    }

    private static bool IsAllAsciiDigits(string s)
    {
        if (s.Length == 0) return false;
        foreach (var ch in s)
            if (ch < '0' || ch > '9') return false;
        return true;
    }

    private static bool TrySplitTrailingChineseOrdinal(string s, out string prefix, out string ordinal)
    {
        prefix = string.Empty;
        ordinal = string.Empty;

        var start = s.Length;
        while (start > 0 && IsChineseOrdinalChar(s[start - 1]))
        {
            start--;
        }

        if (start == 0 || start == s.Length)
        {
            return false;
        }

        prefix = s[..start];
        ordinal = s[start..];
        return true;
    }

    private static bool IsChineseOrdinalChar(char ch)
        => ch is '○' or '一' or '二' or '三' or '四' or '五' or '六' or '七' or '八' or '九' or '十';
}
