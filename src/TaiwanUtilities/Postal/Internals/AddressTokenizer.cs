// SPDX-License-Identifier: MIT
// Copyright (c) 2024-2026 Orlys
//
// TaiwanUtilities - Taiwan Postal Code Query Library
// Postal code data from Chunghwa Post (3+3 郵遞區號公開授權聲明; see NOTICE.md)

namespace TaiwanUtilities;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using TaiwanUtilities.Internals;


/// <summary>
/// 台灣地址的分詞器（Tokenizer）
/// 負責將地址字串正規化並分解為結構化的 tokens
/// </summary>
internal class AddressTokenizer
{
    // Token 索引常數
    internal const int NO = 0;
    internal const int SUBNO = 1;
    internal const int NAME = 2;
    internal const int UNIT = 3;

    /// <summary>
    /// 地址的 token 陣列，每個 token 為 (號碼, 附號, 名稱, 單位) 的四元組
    /// </summary>
    internal List<string[]> Tokens { get; set; }

    /// <summary>
    /// 台灣所有縣市名稱（包含特殊行政區）
    /// 按長度降序排列以支援最長前綴匹配
    /// </summary>
    private static readonly string[] s_allCities =
    [
        // 直轄市（6個）
        "臺北市", "新北市", "桃園市", "臺中市", "臺南市", "高雄市",
        // 市（3個）
        "基隆市", "新竹市", "嘉義市",
        // 縣（13個）
        "新竹縣", "苗栗縣", "彰化縣", "南投縣", "雲林縣", "嘉義縣", "屏東縣",
        "宜蘭縣", "花蓮縣", "臺東縣", "澎湖縣", "金門縣", "連江縣",
        // 特殊行政區（2個）
        "南海諸", "釣魚臺"
    ];

    /// <summary>
    /// 升格前（2010 年、2014 年）的縣名與對應的現行市名
    /// </summary>
    private static readonly (string Legacy, string Current)[] s_legacyCounties =
    [
        ("臺北縣", "新北市"), ("桃園縣", "桃園市"), ("臺中縣", "臺中市"),
        ("臺南縣", "臺南市"), ("高雄縣", "高雄市")
    ];

    /// <summary>
    /// 改過名的舊鄉鎮與對應的現行區名，先於詞幹比對查詢
    /// </summary>
    private static readonly (string City, string Legacy, string Current)[] s_renamedTownships =
    [
        // 三民鄉 2008 年改名那瑪夏鄉，詞幹比對會誤配到三民區
        ("高雄市", "三民鄉", "那瑪夏區")
    ];

    /// <summary>
    /// 南海諸島的完整寫法（南海諸島東沙島、東沙群島）；rall1 的縣市、行政區欄被欄寬截斷成「南海諸」「東沙」「南沙」
    /// </summary>
    private static readonly Regex s_southChinaSeaIslandsRegex = new Regex(
        @"^南海諸島?(東沙|南沙)(?:群島|島)?",
        RegexOptions.Compiled,
        TimeSpan.FromSeconds(1));

    /// <summary>
    /// 地址開頭的郵遞區號（3 碼或 3+3 共 6 碼，可加括號或連字號；3+3 中間的連字號已正規化成「之」）與國名、「臺灣省」；3+2 的五碼不處理
    /// </summary>
    private static readonly Regex s_leadingPostcodeRegex = new Regex(
        @"^(?:[（(]?(?<zip>\d{6}|\d{3}之\d{3}|\d{3})(?!\d)[)）]?之?|中華民國|臺灣省?|台灣省?)+",
        RegexOptions.Compiled,
        TimeSpan.FromSeconds(1));

    /// <summary>
    /// 門牌後面的 1F、B1F 樓層寫法（中間可隔著棟別，如「1號B棟5F」），改寫成「1樓」「地下1樓」；
    /// 夾在英數字中間的（「1FL」「AB5F」）與緊接在「之」後面的（「1號之12F」分不出附號和樓層）不動
    /// </summary>
    private static readonly Regex s_floorShorthandRegex = new Regex(
        @"(?<=號[^號]*?)(?<![A-Za-zＡ-Ｚａ-ｚ0-9之])([BbＢｂ])?(\d{1,3})[FfＦｆ](?![A-Za-zＡ-Ｚａ-ｚ])",
        RegexOptions.Compiled,
        TimeSpan.FromSeconds(1));

    /// <summary>
    /// Token 正規表達式：匹配地址中的各個組成部分
    /// 支援多層附號（如：150之1之1之1）
    /// </summary>
    private static readonly Regex s_tokenRegex = new Regex(
        @"(?:(?<no>\d+)(?<subno>(?:之\d+)+)?(?=[巷弄衖號樓室層線]|$)|(?<name>.+?))(?:(?<unit>[縣市鄉鎮市區村里鄰路街段巷弄衖號樓室層線])|(?=\d+(?:之\d+)*[巷弄衖號樓室層線]|$))",
        RegexOptions.Compiled,
        TimeSpan.FromSeconds(1));

    /// <summary>
    /// 需要替換的字元：全形數字、空白標點與連字號。
    /// 地理 key（縣市/行政區/路街段）不可在前置階段改寫成資料庫不存在的形式。
    /// </summary>
    private static readonly Regex s_toReplaceRegex = new Regex(
        @"[ 　,，鄕巿号楼层~-]|[０-９]",
        RegexOptions.Compiled,
        TimeSpan.FromSeconds(1));

    /// <summary>
    /// 門牌、巷弄、樓層前的中文數字，含「之」附號（八十三之一號）
    /// </summary>
    private static readonly Regex s_chineseNumberRegex = new Regex(
        @"[〇零一二三四五六七八九十廿卅壹貳參叁肆伍陸柒捌玖拾佰仟百千]+(?:之[〇零一二三四五六七八九十廿卅壹貳參叁肆伍陸柒捌玖拾佰仟百千]+)*(?=[巷弄號樓層室])",
        RegexOptions.Compiled,
        TimeSpan.FromSeconds(1));

    /// <summary>
    /// 門牌附號慣寫重排：「2號之3」→ 官方形式「2之3號」。
    /// 僅限地址結尾，避免誤動「5樓之3」與「2號之3樓」等歧義形；
    /// 附號允許中文數字（如 2號之三），重排時一併轉為阿拉伯數字。
    /// </summary>
    /// <summary>
    /// 「2號之3」後面還有字（樓層、室號）時，在去掉空白、轉換中文數字之前先重排成「2之3號」，
    /// 免得「2號之3 4樓」「2號之3五樓」的樓層數字併進附號。附號後面緊接數字、「號」「之」「樓」「F」時分不出界線，不動
    /// </summary>
    private static readonly Regex s_subNoBeforeMoreTextRegex = new Regex(
        @"([0-9０-９]+)[號号]((?:[之\-~](?:[0-9０-９]+(?![0-9０-９])|[〇零一二三四五六七八九十]+(?![〇零一二三四五六七八九十廿卅百千])))+)(?=[^號号之\-~樓楼層层FfＦｆ])",
        RegexOptions.Compiled,
        TimeSpan.FromSeconds(1));

    private static readonly Regex s_trailingSubNoRegex = new Regex(
        @"(\d+)號((?:之(?:\d+|[〇零一二三四五六七八九十廿卅壹貳參叁肆伍陸柒捌玖拾佰仟百千]+))+)$",
        RegexOptions.Compiled,
        TimeSpan.FromSeconds(1));

    /// <summary>
    /// 字元替換映射表
    /// </summary>
    private static readonly Dictionary<string, string> s_toReplaceMap = new()
    {
        ["-"] = "之",
        ["~"] = "之",
        ["鄕"] = "鄉",

        // 「巿」（U+5DFF）是常被誤打的「市」；簡體的号、楼、层
        ["巿"] = "市",
        ["号"] = "號",
        ["楼"] = "樓",
        ["层"] = "層",
        ["１"] = "1",
        ["２"] = "2",
        ["３"] = "3",
        ["４"] = "4",
        ["５"] = "5",
        ["６"] = "6",
        ["７"] = "7",
        ["８"] = "8",
        ["９"] = "9",
        ["０"] = "0"
    };

    /// <summary>
    /// 段號的大寫數字（參段）；資料的路名鍵一律用小寫（三段）
    /// </summary>
    private static readonly Regex s_formalSectionRegex = new Regex(
        @"[壹貳參叁肆伍陸柒捌玖拾]+(?=段)",
        RegexOptions.Compiled,
        TimeSpan.FromSeconds(1));

    private const string FORMAL_NUMERALS = "壹貳參叁肆伍陸柒捌玖拾";
    private const string PLAIN_NUMERALS = "一二三三四五六七八九十";

    /// <summary>
    /// 中文數字集合（小寫+大寫+位數）
    /// </summary>
    private static readonly HashSet<char> s_chineseNumeralsSet = new("〇零一二三四五六七八九十廿卅壹貳參叁肆伍陸柒捌玖拾佰仟百千");

    /// <summary>
    /// 中文數字的位數字（十、百、千）；沒有位數字的是逐字念的號碼（一二二、一〇一）
    /// </summary>
    private static readonly char[] s_chineseMultipliers = ['十', '百', '千', '拾', '佰', '仟'];

    // 下面幾個字元都沒有時，對應的那一道正規表達式不可能命中，直接略過以省下每次查詢的成本
    private static readonly char[] s_subNoSeparators = ['之', '-', '~'];
    private static readonly char[] s_floorShorthandLetters = ['F', 'f', 'Ｆ', 'ｆ'];
    private static readonly char[] s_chineseNumerals = "〇零一二三四五六七八九十廿卅壹貳參叁肆伍陸柒捌玖拾佰仟百千".ToCharArray();

    /// <summary>
    /// 正規化地址字串：統一格式、轉換數字等
    /// </summary>
    /// <summary>
    /// 地址最大長度限制，防止超長字串導致 CPU 高消耗
    /// </summary>
    private const int MAX_ADDRESS_LENGTH = 500;

    internal static string Normalize(string s)
    {
        return ConvertNumbers(NormalizeCharacters(s));
    }

    /// <summary>
    /// 統一字元：全形數字轉半形、連字號改「之」、去掉空白與標點；不動中文數字。
    /// 去掉空白前先把後面還有字的「2號之3」重排成「2之3號」，附號和後面的樓層才不會黏在一起
    /// </summary>
    private static string NormalizeCharacters(string s)
    {
        if (string.IsNullOrEmpty(s))
        {
            return string.Empty;
        }

        if (s.Length > MAX_ADDRESS_LENGTH)
        {
            s = s[..MAX_ADDRESS_LENGTH];
        }

        if (s.IndexOfAny(s_subNoSeparators) >= 0)
        {
            s = s_subNoBeforeMoreTextRegex.Replace(s, "$1$2號");
        }

        return s_toReplaceRegex.Replace(s, static m => s_toReplaceMap.TryGetValue(m.Value, out var replacement) ? replacement : string.Empty);
    }

    /// <summary>
    /// 門牌、巷弄、樓層前的中文數字轉成阿拉伯數字，並把結尾的「2號之3」重排成「2之3號」
    /// </summary>
    private static string ConvertNumbers(string s)
    {
        var replaced = s_formalSectionRegex.Replace(s, static m => ToPlainNumerals(m.Value));
        replaced = s_chineseNumberRegex.Replace(replaced, static m => ConvertChineseNumber(m.Value));

        return s_trailingSubNoRegex.Replace(replaced, static m =>
        {
            var sb = new StringBuilder(m.Groups[1].Value);
            foreach (var part in m.Groups[2].Value.Split(['之'], StringSplitOptions.RemoveEmptyEntries))
            {
                sb.Append('之');
                sb.Append(TryConvertChineseNumber(part, out var digits) ? digits : part);
            }

            return sb.Append('號').ToString();
        });
    }

    private static string ToPlainNumerals(string formal)
    {
        var chars = formal.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            chars[i] = PLAIN_NUMERALS[FORMAL_NUMERALS.IndexOf(chars[i])];
        }

        return new string(chars);
    }

    /// <summary>
    /// 中文數字轉阿拉伯數字，「之」前後各自轉（八十三之一 → 83之1）；有一段轉不了就整串原樣保留
    /// </summary>
    private static string ConvertChineseNumber(string text)
    {
        var parts = text.Split('之');
        for (var i = 0; i < parts.Length; i++)
        {
            if (!TryConvertChineseNumber(parts[i], out var digits))
            {
                return text;
            }

            parts[i] = digits;
        }

        return string.Join("之", parts);
    }

    /// <summary>
    /// 一段中文數字轉阿拉伯數字：廿、卅是二十、三十；沒有十百千的逐字轉（一〇一 → 101）
    /// </summary>
    private static bool TryConvertChineseNumber(string text, out string digits)
    {
        digits = text;
        if (text.Length == 0)
        {
            return false;
        }

        var expanded = text.Replace("廿", "二十").Replace("卅", "三十");
        if (expanded.IndexOfAny(s_chineseMultipliers) < 0)
        {
            var sb = new StringBuilder(expanded.Length);
            foreach (var ch in expanded)
            {
                var digit = ChineseDigit(ch);
                if (digit < 0)
                {
                    return false;
                }

                sb.Append((char)('0' + digit));
            }

            digits = sb.ToString();
            return true;
        }

        if (!ChineseNumeric.TryParse(expanded, out var parsed))
        {
            return false;
        }

        var value = (decimal)parsed;
        if (value < 0 || value > int.MaxValue || decimal.Truncate(value) != value)
        {
            return false;
        }

        digits = ((int)value).ToString(CultureInfo.InvariantCulture);
        return true;
    }

    private static int ChineseDigit(char ch)
    {
        var index = "〇一二三四五六七八九".IndexOf(ch);
        if (index < 0)
        {
            index = "零壹貳參肆伍陸柒捌玖".IndexOf(ch);
        }

        return (index < 0 && ch == '叁') ? 3 : index;
    }

    /// <summary>
    /// 將地址字串分詞成 token 陣列
    /// </summary>
    internal static List<string[]> Tokenize(string addrStr) => Tokenize(addrStr, out _, out _);

    /// <param name="writtenZipCode">地址開頭寫的郵遞區號（3 或 6 碼），沒寫時為 null</param>
    internal static List<string[]> Tokenize(string addrStr, out string? matchedRoadKey, out string? writtenZipCode)
    {
        matchedRoadKey = null;
        var text = StripLeadingPostcode(NormalizeCharacters(addrStr), out writtenZipCode);
        text = s_southChinaSeaIslandsRegex.Replace(text, "南海諸$1");
        if (text.IndexOfAny(s_floorShorthandLetters) >= 0)
        {
            text = s_floorShorthandRegex.Replace(text, static m => (m.Groups[1].Success ? "地下" : string.Empty) + m.Groups[2].Value + "樓");
        }

        var normalized = ConvertNumbers(text);
        var tokens = new List<string[]>();

        // 先識別城市名稱（前綴匹配）
        string? cityName = null;
        string remainingAddress = normalized;

        foreach (var city in s_allCities)
        {
            if (StartsWithTaiEquivalent(normalized, city))
            {
                cityName = city;
                remainingAddress = normalized[city.Length..];
                break;
            }
        }

        // 現行縣市都沒命中時，再試舊縣市，並改用現行名稱
        if (cityName == null)
        {
            foreach (var (legacy, current) in s_legacyCounties)
            {
                if (StartsWithTaiEquivalent(normalized, legacy))
                {
                    cityName = current;
                    remainingAddress = normalized[legacy.Length..];
                    break;
                }
            }
        }

        // 如果識別到城市，加入城市 token
        if (cityName != null)
        {
            // 對於特殊行政區（不以縣/市結尾），使用完整名稱作為 NAME+UNIT
            if (!cityName.EndsWith('縣') && !cityName.EndsWith('市'))
            {
                // 特殊行政區：name 為完整名稱，unit 為空（以便與標準縣市區分）
                tokens.Add([string.Empty, string.Empty, cityName, string.Empty]);
            }
            // 標準縣市：保持原有的 name+unit 結構
            else
            {
                var cityNameWithoutUnit = cityName[..^1];
                var unit = cityName[^1..];
                tokens.Add([string.Empty, string.Empty, cityNameWithoutUnit, unit]);
            }

            // 以資料庫的區清單為準先切出行政區，避免 regex 在區名內部的
            // 市/鎮/鄉 處誤切（如「前鎮區」被切成「前鎮」+「區復興…路」）。
            // 查無對應區時（未知/改制區名）回退到 regex，不影響原有行為。
            var districtLen = PostalLookup.MatchLongestDistrict(cityName, remainingAddress, 0);
            string? district = null;
            if (districtLen > 0)
            {
                district = remainingAddress[..districtLen];
                tokens.Add([string.Empty, string.Empty, district[..^1], district[^1..]]);
                remainingAddress = remainingAddress[districtLen..];
            }
            else
            {
                // 舊鄉鎮市寫法：先查改名表（三民鄉 → 那瑪夏區），再用詞幹比對（板橋市 → 板橋區），都改用正式區名
                var legacyLen = MatchRenamedTownship(cityName, remainingAddress, out district);
                if (legacyLen == 0)
                {
                    legacyLen = PostalLookup.MatchDistrictByStem(cityName, remainingAddress, 0, out var stemDistrict);
                    district = (legacyLen > 0) ? PostalData.DistrictNames[stemDistrict] : null;
                }

                if (district != null)
                {
                    tokens.Add([string.Empty, string.Empty, district[..^1], district[^1..]]);
                    remainingAddress = remainingAddress[legacyLen..];
                }
            }

            if (district != null)
            {
                var roadLen = MatchRoad(cityName, district, remainingAddress, out var matchedRoad);

                // 村里表比路名長才切村里，同長讓給路名，保住等於村名的路名鍵（如 南竿鄉 介壽村）；
                // 村里表要先於「切在第一個村／里」，否則 豊里里 會被切成 豊里＋里上海街
                var villageLen = PostalLookup.MatchLongestVillage(cityName, district, remainingAddress, 0, out var villageIndex);
                string? village = null;
                if (villageLen > roadLen)
                {
                    village = PostalLookup.GetVillage(villageIndex);
                }
                else if (roadLen == 0)
                {
                    villageLen = MatchVillagePrefix(remainingAddress);
                    village = villageLen > 0 ? remainingAddress[..villageLen] : null;
                }

                if (village != null)
                {
                    tokens.Add([string.Empty, string.Empty, village[..^1], village[^1..]]);
                    remainingAddress = remainingAddress[villageLen..];
                    roadLen = MatchRoad(cityName, district, remainingAddress, out matchedRoad);
                }

                if (roadLen > 0 && matchedRoad != null)
                {
                    matchedRoadKey = matchedRoad;
                    AddRoadTokens(tokens, cityName, district, matchedRoad);

                    // 路名尾巴的中文數字（百三）黏著中文門牌時整串轉不成數字，切掉路名後再轉一次
                    remainingAddress = remainingAddress[roadLen..];
                    if (remainingAddress.IndexOfAny(s_chineseNumerals) >= 0)
                    {
                        remainingAddress = ConvertNumbers(remainingAddress);
                    }
                }
                else if (TryMatchUnconvertedRoad(cityName, district, text, normalized, remainingAddress, out matchedRoad, out var rest))
                {
                    matchedRoadKey = matchedRoad;
                    AddRoadTokens(tokens, cityName, district, matchedRoad);
                    remainingAddress = rest;
                }
                else if (district[^1] is not ('區' or '鄉' or '鎮' or '市'))
                {
                    // 特殊地區的路名以行政區名開頭（東沙 東沙、釣魚臺列 釣魚臺列嶼），只寫一次時行政區名也算進路名
                    var sharedLen = MatchRoad(cityName, district, district + remainingAddress, out matchedRoad);
                    if (sharedLen >= district.Length && matchedRoad != null)
                    {
                        matchedRoadKey = matchedRoad;
                        AddRoadTokens(tokens, cityName, district, matchedRoad);
                        remainingAddress = remainingAddress[(sharedLen - district.Length)..];
                    }
                }
            }
        }

        // 對剩餘地址進行正常 tokenization
        var matches = s_tokenRegex.Matches(remainingAddress);
        foreach (Match match in matches)
        {
            var token = new string[4];
            token[NO] = match.Groups["no"].Value;
            token[SUBNO] = match.Groups["subno"].Value;
            token[NAME] = match.Groups["name"].Value;
            token[UNIT] = match.Groups["unit"].Value;
            tokens.Add(token);
        }

        return tokens;
    }

    /// <summary>
    /// 拿掉地址開頭的郵遞區號與國名；後面要接縣市才拿，保住「臺灣大道」「150之1號」
    /// </summary>
    private static string StripLeadingPostcode(string text, out string? zipCode)
    {
        zipCode = null;
        var match = s_leadingPostcodeRegex.Match(text);
        if (!match.Success || !StartsWithCounty(text, match.Length))
        {
            return text;
        }

        var zip = match.Groups["zip"];
        zipCode = zip.Success ? zip.Value.Replace("之", string.Empty) : null;
        return text[match.Length..];
    }

    private static bool StartsWithCounty(string text, int index)
    {
        var rest = text[index..];
        foreach (var city in s_allCities)
        {
            if (StartsWithTaiEquivalent(rest, city))
            {
                return true;
            }
        }

        foreach (var (legacy, _) in s_legacyCounties)
        {
            if (StartsWithTaiEquivalent(rest, legacy))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// 路名以中文數字結尾（百三、十一份四）時，後面的中文門牌會連著路名尾巴一起轉成數字；改用轉換前的字串比對路名。
    /// 只有縣市、行政區、村里那段在轉換前後相同時才比對。
    /// </summary>
    /// <param name="rest">路名之後、已轉換數字的剩餘字串</param>
    private static bool TryMatchUnconvertedRoad(
        string city, string district, string text, string normalized, string remaining, [NotNullWhen(true)] out string? road, out string rest)
    {
        rest = remaining;
        road = null;
        var consumed = normalized.Length - remaining.Length;
        if (consumed > text.Length || string.CompareOrdinal(text, 0, normalized, 0, consumed) != 0)
        {
            return false;
        }

        var unconverted = text[consumed..];
        var length = MatchRoad(city, district, unconverted, out road);
        if (length == 0 || road == null)
        {
            return false;
        }

        rest = ConvertNumbers(unconverted[length..]);
        return true;
    }

    /// <summary>
    /// 比對 <paramref name="text"/> 開頭的路名，回傳消耗字元數（0 = 無匹配）。
    /// 正名後面緊接村／里時作廢；錯字別名只有比正名更長時才採用，正確路名不會被改寫。
    /// </summary>
    private static int MatchRoad(string city, string district, string text, out string? road)
    {
        var length = PostalLookup.MatchLongestRoad(city, district, text, 0, out var group);
        if ((length > 0) && (length < text.Length) && (text[length] is '村' or '里'))
        {
            length = 0;
        }

        var aliasLength = PostalLookup.MatchLongestRoadAlias(city, district, text, 0, out var aliasGroup);
        if (aliasLength > length)
        {
            length = aliasLength;
            group = aliasGroup;
        }

        road = (length > 0) ? PostalLookup.GetRoad(group) : null;
        return length;
    }

    /// <summary>
    /// 比對 <paramref name="text"/> 開頭的改名舊鄉鎮，回傳消耗字元數（0 = 無匹配）
    /// </summary>
    private static int MatchRenamedTownship(string city, string text, out string? district)
    {
        foreach (var (renamedCity, legacy, current) in s_renamedTownships)
        {
            if ((city.Length == renamedCity.Length) && StartsWithTaiEquivalent(city, renamedCity) &&
                StartsWithTaiEquivalent(text, legacy))
            {
                district = current;
                return legacy.Length;
            }
        }

        district = null;
        return 0;
    }

    private static int MatchVillagePrefix(string text)
    {
        for (int i = 0; i < text.Length - 1; i++)
        {
            if (text[i] is '村' or '里')
            {
                return i + 1;
            }
        }

        return 0;
    }

    /// <summary>
    /// 依資料庫拆解命中的路名鍵。若該鍵有個「本身也是同區獨立規則」的路型前綴，
    /// 且尾段不是純段號（一段/東段），就拆成「前綴路段 ＋ 尾段附加資訊」：
    /// 尾段以巷/弄結尾歸 Lane/Alley，其餘歸 Locality（如 篤行三村、信和產業道）。
    /// 否則整串交由 <see cref="AddKnownRoadToken"/> 處理（保留原本的路＋段拆法）。
    /// </summary>
    private static void AddRoadTokens(List<string[]> tokens, string city, string district, string road)
    {
        int prefixLen = PostalLookup.LongestNestedRoadPrefix(city, district, road);
        if (prefixLen > 0)
        {
            var tail = road[prefixLen..];
            if (tail.Length >= 2 && !IsPureSection(tail) && !IsNumberedRoadBranch(tail))
            {
                AddKnownRoadToken(tokens, road[..prefixLen]);
                if (tail[^1] is '巷' or '弄')
                {
                    tokens.Add([string.Empty, string.Empty, tail[..^1], tail[^1..]]);
                }
                else
                {
                    tokens.Add([string.Empty, string.Empty, tail, string.Empty]);
                }
                return;
            }
        }

        AddKnownRoadToken(tokens, road);
    }

    /// <summary>
    /// 尾段是否為「編號分支路」（如 一街、二街、三號農路）：以序號起頭、以路/街/道結尾，
    /// 屬緊附於母路的編號支路，應整串留作路名，不拆成附加資訊。
    /// 相對地，非序號起頭的路型尾段（如 信和產業道）視為附加資訊拆出。
    /// </summary>
    private static bool IsNumberedRoadBranch(string tail)
    {
        if (tail[^1] is not ('路' or '街' or '道'))
        {
            return false;
        }

        var first = tail[0];
        return first is '一' or '二' or '三' or '四' or '五' or '六' or '七' or '八' or '九' or '十' or '○'
            || (first >= '0' && first <= '9');
    }

    /// <summary>尾段是否為純段號（如 一段、東段、中段），是則不應被當附加資訊拆走。</summary>
    private static bool IsPureSection(string tail)
    {
        if (tail.Length < 2 || tail[^1] != '段')
        {
            return false;
        }

        for (int i = 0; i < tail.Length - 1; i++)
        {
            var ch = tail[i];
            var ordinal = ch is '一' or '二' or '三' or '四' or '五' or '六' or '七' or '八' or '九' or '十' or '○';
            var direction = ch is '東' or '西' or '南' or '北' or '中';
            if (!ordinal && !direction)
            {
                return false;
            }
        }

        return true;
    }

    private static void AddKnownRoadToken(List<string[]> tokens, string road)
    {
        if (road.EndsWith('段'))
        {
            var sectionStart = LastRoadUnitIndex(road, road.Length - 2);
            if (sectionStart >= 0 && sectionStart + 1 < road.Length - 1)
            {
                var roadName = road[..(sectionStart + 1)];
                tokens.Add([string.Empty, string.Empty, roadName[..^1], roadName[^1..]]);
                tokens.Add([string.Empty, string.Empty, road[(sectionStart + 1)..^1], road[^1..]]);
                return;
            }
        }

        // 只有路型單位拆成「名稱＋單位」；以村里、區鎮鄉市、號樓層室結尾的路名鍵（茂林社區、二鎮、十三層）整串當地名，
        // 免得被當成行政區、村里或樓層
        if (road.Length > 0 && road[road.Length - 1] is '路' or '街' or '道' or '段' or '巷' or '弄' or '衖' or '線')
        {
            tokens.Add([string.Empty, string.Empty, road[..^1], road[^1..]]);
        }
        else
        {
            tokens.Add([string.Empty, string.Empty, road, string.Empty]);
        }
    }

    private static bool IsTokenUnit(char ch)
        => ch is '縣' or '市' or '鄉' or '鎮' or '區' or '村' or '里' or '鄰' or '路' or '街' or '道' or '段' or '巷' or '弄' or '衖' or '號' or '樓' or '室' or '層' or '線';

    private static bool IsAllAsciiDigits(string s)
    {
        if (s.Length == 0) return false;
        foreach (var ch in s)
            if (ch < '0' || ch > '9') return false;
        return true;
    }

    private static int LastRoadUnitIndex(string text, int startIndex)
    {
        for (int i = startIndex; i >= 0; i--)
        {
            if (text[i] is '路' or '街' or '道')
            {
                return i;
            }
        }

        return -1;
    }

    private static bool StartsWithTaiEquivalent(string text, string prefix)
    {
        if (text.Length < prefix.Length)
        {
            return false;
        }

        for (int i = 0; i < prefix.Length; i++)
        {
            if (!CharsEqualTaiEquivalent(text[i], prefix[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool CharsEqualTaiEquivalent(char a, char b)
        => a == b || (a is '台' or '臺' && b is '台' or '臺');

    /// <summary>命中資料庫的完整原生路名鍵（未拆解），未匹配時為 null。</summary>
    internal string? MatchedRoadKey { get; private set; }

    /// <summary>
    /// 地址開頭寫的郵遞區號（3 或 6 碼），沒寫時為 null
    /// </summary>
    internal string? WrittenZipCode { get; private set; }

    internal AddressTokenizer(string addrStr)
    {
        Tokens = Tokenize(addrStr, out var roadKey, out var zipCode);
        MatchedRoadKey = roadKey;
        WrittenZipCode = zipCode;
    }

    /// <summary>
    /// 將所有 tokens 扁平化為字串（對應 Python 的 tokens[:]）
    /// </summary>
    internal string Flat()
    {
        return Flat(0, Tokens.Count);
    }

    /// <summary>
    /// 將前 n 個 tokens 扁平化為字串（對應 Python 的 tokens[:n]）
    /// </summary>
    internal string Flat(int end)
    {
        return Flat(0, end);
    }

    /// <summary>
    /// 將指定範圍的 tokens 扁平化為字串（對應 Python 的 tokens[start:end]）
    /// </summary>
    internal string Flat(int start, int end)
    {
        var startIdx = start < 0 ? Tokens.Count + start : start;
        var endIdx = end < 0 ? Tokens.Count + end : end;
        var count = Math.Max(0, endIdx - startIdx);

        if (count == 0)
        {
            return string.Empty;
        }

        var sb = new System.Text.StringBuilder();
        for (var i = startIdx; i < startIdx + count && i < Tokens.Count; i++)
        {
            var t = Tokens[i];
            sb.Append(t[0]).Append(t[1]).Append(t[2]).Append(t[3]);
        }
        return sb.ToString();
    }

    /// <summary>
    /// 挑選特定索引的 tokens 並扁平化
    /// </summary>
    internal string PickToFlat(params int[] idxs)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var idx in idxs)
        {
            var t = Tokens[idx];
            sb.Append(t[0]).Append(t[1]).Append(t[2]).Append(t[3]);
        }
        return sb.ToString();
    }

    /// <summary>
    /// 解析指定位置的門牌號碼（包含所有附號）
    /// </summary>
    /// <returns>(號碼, 附號陣列) 的元組，如 150之1之1之1 返回 (150, [1, 1, 1])</returns>
    internal (int No, List<int> SubNos) Parse(int idx)
    {
        if (idx < 0)
        {
            idx = Tokens.Count + idx;
        }

        if (idx < 0 || idx >= Tokens.Count)
        {
            return (0, new List<int>());
        }

        var token = Tokens[idx];
        var no = int.TryParse(token[NO], out var n) ? n : 0;
        var subnos = new List<int>();

        // 解析所有附號：之1之1之1 → [1, 1, 1]
        if (!string.IsNullOrEmpty(token[SUBNO]))
        {
            var subnoStr = token[SUBNO];
            var parts = subnoStr.Split(['之'], StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in parts)
            {
                if (int.TryParse(part, out var sn))
                {
                    subnos.Add(sn);
                }
            }
        }

        return (no, subnos);
    }

    public override string ToString()
    {
        return $"AddressTokenizer('{Flat()}')";
    }
}
