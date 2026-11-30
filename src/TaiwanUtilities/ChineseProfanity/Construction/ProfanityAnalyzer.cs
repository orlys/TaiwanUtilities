namespace TaiwanUtilities.Internals;

using System;
using System.Collections.Generic;

internal static class ProfanityAnalyzer
{
    internal readonly struct AnalyzedToken
    {
        internal int Index { get; init; }
        internal int Length { get; init; }
        internal WordCategory Category { get; init; }
        internal bool IsSafe { get; init; }
    }

    private static readonly ConstructionPattern[] s_patterns =
    [
        new VerbKinshipPattern(),
        new ExclamatoryPattern(),
        new PrefixedSlurPattern(),
        new StandaloneSlurPattern(),
        new BodyPartPattern(),
        new IsolatedExpletivePattern(),
    ];

    /// <summary>
    /// 掃描文字，回傳所有髒話匹配的範圍。
    /// </summary>
    internal static List<(int index, int length)> Analyze(ReadOnlySpan<char> text)
    {
        var normalized = ProfanityNormalizer.Normalize(text);
        var normalizedText = normalized.AsSpan();
        var matches = new List<(int index, int length)>();
        var covered = new bool[normalizedText.Length];
        var tokens = Tokenize(normalizedText, covered, matches);

        // Phase 3: Apply construction patterns
        var patternMatches = ApplyPatterns(tokens, normalizedText);

        // Merge compound and pattern matches, avoiding overlaps
        foreach (var m in patternMatches)
        {
            if (!Overlaps(matches, m))
            {
                matches.Add(m);
            }
        }

        var hasInfix = AddInfixMatches(normalizedText, matches);

        // Sort by position
        matches.Sort((a, b) => a.index.CompareTo(b.index));

        if (hasInfix)
        {
            MergeOverlaps(matches);
        }

        return matches;
    }

    private static List<AnalyzedToken> Tokenize(
        ReadOnlySpan<char> text,
        bool[] covered,
        List<(int index, int length)> matches)
    {
        var tokens = new List<AnalyzedToken>();

        for (var i = 0; i < text.Length; i++)
        {
            // Skip already covered positions (compound matches)
            if (covered[i])
            {
                continue;
            }

            // Skip whitespace and punctuation
            if (ConstructionPattern.IsBoundary(text, i))
            {
                continue;
            }

            // Layer 1: Safe word check
            var safeLen = SafeWordDictionary.TryMatchSafeWord(text, i);
            if (safeLen > 0)
            {
                tokens.Add(new AnalyzedToken
                {
                    Index = i,
                    Length = safeLen,
                    Category = WordCategory.None,
                    IsSafe = true,
                });
                i += safeLen - 1;
                continue;
            }

            // Layer 2: Fixed compound expression matching
            var compLen = CompoundMatcher.TryMatchCompound(text, i);
            if ((compLen > 0) && !TailBelongsToSafeWord(text, i, compLen))
            {
                matches.Add((i, compLen));
                for (var c = i; c < i + compLen; c++)
                {
                    covered[c] = true;
                }

                i += compLen - 1;
                continue;
            }

            // Layer 3: Lexicon classification
            var (category, length) = ProfanityLexicon.Classify(text, i);
            if (category != WordCategory.None && length > 0 && !TailBelongsToSafeWord(text, i, length) && !IsPlainNumber(text, i, length) && !IsLiteralAnimal(text, i, length))
            {
                tokens.Add(new AnalyzedToken
                {
                    Index = i,
                    Length = length,
                    Category = category,
                    IsSafe = false,
                });
                i += length - 1;
                continue;
            }

            // Unknown character — skip (including unrecognized ASCII)
        }

        return tokens;
    }

    // 中文沒有詞界：命中範圍的尾端若同時是某個安全詞的開頭（路「口交」通、三「小」姐），
    // 就把它當成那個安全詞的一部分，不算命中
    private static bool TailBelongsToSafeWord(ReadOnlySpan<char> text, int index, int length)
    {
        var end = index + length;
        for (var i = index + 1; i < end; i++)
        {
            if ((i + SafeWordDictionary.TryMatchSafeWord(text, i)) > end)
            {
                return true;
            }
        }

        return false;
    }

    // 「87」是罵人的諧音，但夾在數字裡（1987、0987…）、接在「第」後面或後面接單位（87分、87年）時只是數字
    private static bool IsPlainNumber(ReadOnlySpan<char> text, int index, int length)
    {
        if (!char.IsDigit(text[index]))
        {
            return false;
        }

        var end = index + length;
        var hasDigitBefore = (index > 0) && (char.IsDigit(text[index - 1]) || (text[index - 1] == '第'));

        // 小數點要兩邊都是數字才算（3.87、87.5）；「你這個87.」的句號不算
        var isAfterDecimalPoint = (index > 1) && (text[index - 1] == '.') && char.IsDigit(text[index - 2]);
        var isBeforeDecimalPoint = ((end + 1) < text.Length) && (text[end] == '.') && char.IsDigit(text[end + 1]);
        var hasDigitOrUnitAfter = (end < text.Length) &&
            (char.IsDigit(text[end]) || ("分年月日號元歲頁度塊萬千百個人次名票％%公巷弄樓號級期屆".IndexOf(text[end]) >= 0));
        return hasDigitBefore || isAfterDecimalPoint || isBeforeDecimalPoint || hasDigitOrUnitAfter;
    }

    private static List<(int index, int length)> ApplyPatterns(List<AnalyzedToken> tokens, ReadOnlySpan<char> originalText)
    {
        var matches = new List<(int index, int length)>();

        for (var i = 0; i < tokens.Count; i++)
        {
            if (tokens[i].IsSafe)
            {
                continue;
            }

            (int start, int length)? bestMatch = null;

            foreach (var pattern in s_patterns)
            {
                var match = pattern.TryMatch(tokens, i, originalText);
                if (match.HasValue)
                {
                    if (!bestMatch.HasValue || match.Value.length > bestMatch.Value.length)
                    {
                        bestMatch = match;
                    }
                }
            }

            if (bestMatch.HasValue)
            {
                matches.Add(bestMatch.Value);

                // Advance past matched tokens
                var endPos = bestMatch.Value.start + bestMatch.Value.length;
                while (i + 1 < tokens.Count && tokens[i + 1].Index < endPos)
                {
                    i++;
                }
            }
        }

        return matches;
    }

    private const int INFIX_LEFT = 3;
    private const int INFIX_RIGHT = 4;

    /// <summary>
    /// 找出在詞中間插入「你媽的」這類片段的寫法（性你媽的交、靠你媽的北、垃你媽的圾）：
    /// 把插入的片段拿掉後，前後的字若能接成一個固定罵句或罵人的詞，整段都算命中。
    /// </summary>
    private static bool AddInfixMatches(ReadOnlySpan<char> text, List<(int index, int length)> matches)
    {
        var added = false;
        Span<char> buffer = stackalloc char[INFIX_LEFT + INFIX_RIGHT];

        for (var start = 1; start < text.Length - 2; start++)
        {
            var end = InfixEnd(text, start);
            if (end < 0)
            {
                continue;
            }

            var left = 0;
            while ((left < INFIX_LEFT) && !ConstructionPattern.IsBoundary(text, start - left - 1))
            {
                left++;
            }

            var right = 0;
            while ((right < INFIX_RIGHT) && !ConstructionPattern.IsBoundary(text, end + right))
            {
                right++;
            }

            if ((left == 0) || (right == 0))
            {
                continue;
            }

            text.Slice(start - left, left).CopyTo(buffer);
            text.Slice(end, right).CopyTo(buffer.Slice(left));
            ReadOnlySpan<char> joined = buffer.Slice(0, left + right);

            for (var s = 0; s < left; s++)
            {
                var length = CompoundMatcher.TryMatchCompound(joined, s);
                if (length == 0)
                {
                    var (category, wordLength) = ProfanityLexicon.Classify(joined, s);
                    if (category is WordCategory.Slur or WordCategory.BodyPart)
                    {
                        length = wordLength;
                    }
                }

                // 接起來的詞必須跨過插入的位置，否則只是剛好出現在旁邊
                if (((s + length) > left) && !TailBelongsToSafeWord(joined, s, length))
                {
                    matches.Add((start - left + s, (end - start) + length));
                    added = true;
                    break;
                }
            }
        }

        return added;
    }

    /// <summary>
    /// 若 text[index..] 是「代詞（一到兩個）＋親屬詞＋的（可省略）」，回傳結束位置，否則回傳 -1。
    /// </summary>
    private static int InfixEnd(ReadOnlySpan<char> text, int index)
    {
        var (category, length) = ProfanityLexicon.Classify(text, index);
        if (category != WordCategory.Pronoun)
        {
            return -1;
        }

        var i = index + length;
        if (i >= text.Length)
        {
            return -1;
        }

        (category, length) = ProfanityLexicon.Classify(text, i);
        if (category == WordCategory.Pronoun)
        {
            i += length;
            if (i >= text.Length)
            {
                return -1;
            }

            (category, length) = ProfanityLexicon.Classify(text, i);
        }

        if (category != WordCategory.Kinship)
        {
            return -1;
        }

        i += length;
        if ((i < text.Length) && (text[i] == '的'))
        {
            i++;
        }

        return i;
    }

    private static void MergeOverlaps(List<(int index, int length)> sorted)
    {
        var write = 0;
        for (var read = 1; read < sorted.Count; read++)
        {
            var last = sorted[write];
            var current = sorted[read];
            if (current.index < (last.index + last.length))
            {
                var end = Math.Max(last.index + last.length, current.index + current.length);
                sorted[write] = (last.index, end - last.index);
            }
            else
            {
                sorted[++write] = current;
            }
        }

        sorted.RemoveRange(write + 1, sorted.Count - write - 1);
    }

    private static readonly string[] s_animalCues =
    [
        "公狗", "母狗", "公豬", "小狗", "狗狗", "幼犬", "小豬", "豬仔", "仔豬", "豬隻", "豬舍", "豬場", "養豬", "養狗",
        "生了", "懷孕", "結紮", "發情", "繁殖", "哺乳", "飼養", "獸醫", "寵物", "流浪", "領養", "牧場", "品種",
        "公貓", "小貓", "貓咪", "幼貓", "浪貓", "貓砂", "飼料", "罐頭", "一隻", "TNR",
    ];

    /// <summary>
    /// 「母狗」「公狗」「母豬」在留言語料中九成以上是罵人，「母貓」是性暗示，但附近出現飼養、生育這類字眼時是在講動物。
    /// </summary>
    private static bool IsLiteralAnimal(ReadOnlySpan<char> text, int index, int length)
    {
        if ((length != 2) || (text[index] is not ('母' or '公')) || (text[index + 1] is not ('狗' or '豬' or '貓')))
        {
            return false;
        }

        const int WINDOW = 8;
        var from = Math.Max(0, index - WINDOW);
        var before = text.Slice(from, index - from);
        var afterStart = index + length;
        var after = text.Slice(afterStart, Math.Min(WINDOW, text.Length - afterStart));

        foreach (var cue in s_animalCues)
        {
            if ((before.IndexOf(cue.AsSpan()) >= 0) || (after.IndexOf(cue.AsSpan()) >= 0))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Overlaps(List<(int index, int length)> existing, (int index, int length) candidate)
    {
        var cStart = candidate.index;
        var cEnd = cStart + candidate.length;

        for (var i = 0; i < existing.Count; i++)
        {
            var eStart = existing[i].index;
            var eEnd = eStart + existing[i].length;

            if (cStart < eEnd && cEnd > eStart)
            {
                return true;
            }
        }

        return false;
    }

}
