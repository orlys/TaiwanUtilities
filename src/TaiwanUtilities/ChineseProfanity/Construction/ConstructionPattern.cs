namespace TaiwanUtilities.Internals;

using System;
using System.Collections.Generic;

internal abstract class ConstructionPattern
{
    // Maximum gap between consecutive tokens in a pattern (in characters).
    // This prevents distant tokens from being matched across unrelated text.
    protected const int MAX_TOKEN_GAP = 2;

    internal abstract (int start, int length)? TryMatch(
        List<ProfanityAnalyzer.AnalyzedToken> tokens, int startIndex,
        ReadOnlySpan<char> originalText);

    protected static bool HasCategory(ProfanityAnalyzer.AnalyzedToken token, WordCategory category)
    {
        return !token.IsSafe && (token.Category & category) != 0;
    }

    // 「X的」「死X」這兩種句型只對母親成立（媽的、你娘勒、死老母）；
    // 其他親屬詞接「的」是一般的所有格（老師的話、我爸的車）
    protected static bool IsMaternal(ProfanityAnalyzer.AnalyzedToken token, ReadOnlySpan<char> text)
    {
        var word = text.Slice(token.Index, token.Length);
        return word.SequenceEqual("媽".AsSpan()) || word.SequenceEqual("娘".AsSpan()) || word.SequenceEqual("老母".AsSpan());
    }

    internal static bool IsBoundary(ReadOnlySpan<char> text, int index)
    {
        if (index < 0 || index >= text.Length)
        {
            return true;
        }

        var ch = text[index];
        return char.IsWhiteSpace(ch) || IsPunctuationChar(ch);
    }

    private static bool IsPunctuationChar(char ch)
    {
        return (ch >= '\u3000' && ch <= '\u303F') ||
               (ch >= '\uFF00' && ch <= '\uFF60') ||
               (ch >= '!' && ch <= '/') ||
               (ch >= ':' && ch <= '@') ||
               (ch >= '[' && ch <= '`') ||
               (ch >= '{' && ch <= '~');
    }

    /// <summary>
    /// Strict adjacency: tokens must be directly adjacent (gap = 0) or separated
    /// only by whitespace/punctuation. No unknown CJK characters allowed between them.
    /// </summary>
    protected static bool IsStrictlyAdjacent(
        ProfanityAnalyzer.AnalyzedToken prev, ProfanityAnalyzer.AnalyzedToken next,
        ReadOnlySpan<char> text)
    {
        var prevEnd = prev.Index + prev.Length;
        var gap = next.Index - prevEnd;
        if (gap <= 0)
        {
            return true;
        }

        if (gap > MAX_TOKEN_GAP)
        {
            return false;
        }
        // Check that all characters in the gap are whitespace/punctuation
        for (var j = prevEnd; j < next.Index; j++)
        {
            if (!IsBoundary(text, j))
            {
                return false;
            }
        }
        return true;
    }
}

/// <summary>
/// [ProfaneVerb] [Pronoun]? [Kinship]? [Particle]?
/// Requires at least one of [Pronoun] or [Kinship] after the verb.
/// "幹你娘" = full match, "幹你" = verb+pronoun, "幹你香蕉" = catches "幹你"
/// </summary>
internal sealed class VerbKinshipPattern : ConstructionPattern
{
    internal override (int start, int length)? TryMatch(
        List<ProfanityAnalyzer.AnalyzedToken> tokens, int startIndex,
        ReadOnlySpan<char> originalText)
    {
        var i = startIndex;
        if (i >= tokens.Count || !HasCategory(tokens[i], WordCategory.ProfaneVerb))
        {
            return null;
        }

        var startPos = tokens[i].Index;
        var endPos = tokens[i].Index + tokens[i].Length;
        var prevToken = tokens[i];
        i++;

        // optional: [PejorativePrefix]? (死、破) e.g. 幹死你娘
        if (i < tokens.Count && HasCategory(tokens[i], WordCategory.PejorativePrefix) && IsStrictlyAdjacent(prevToken, tokens[i], originalText))
        {
            endPos = tokens[i].Index + tokens[i].Length;
            prevToken = tokens[i];
            i++;
        }

        // optional: [Pronoun]{1,2}
        var hasPronoun = false;
        for (var p = 0; p < 2 && i < tokens.Count; p++)
        {
            if (HasCategory(tokens[i], WordCategory.Pronoun) && IsStrictlyAdjacent(prevToken, tokens[i], originalText))
            {
                hasPronoun = true;
                endPos = tokens[i].Index + tokens[i].Length;
                prevToken = tokens[i];
                i++;
            }
            else
            {
                break;
            }
        }

        // optional: [Kinship] (but at least one of Pronoun/Kinship must be present)
        var hasKinship = false;
        if (i < tokens.Count && HasCategory(tokens[i], WordCategory.Kinship) && IsStrictlyAdjacent(prevToken, tokens[i], originalText))
        {
            hasKinship = true;
            endPos = tokens[i].Index + tokens[i].Length;
            prevToken = tokens[i];
            i++;

            var hasFinalParticle = (endPos < originalText.Length) &&
                (originalText[endPos] is '的' or '勒' or '咧' or '啊') && IsBoundary(originalText, endPos + 1);
            if (hasFinalParticle)
            {
                // 句尾的語助詞一併算入（幹你娘咧、操你媽的），遮蔽時才不會留下尾巴；
                // 後面還有字的不算（幹你娘的車、幹你娘勒索他）
                endPos++;
            }
        }

        // Must have at least Pronoun or Kinship
        if (!hasPronoun && !hasKinship)
        {
            return null;
        }

        return (startPos, endPos - startPos);
    }
}

/// <summary>
/// [Pronoun]? [Kinship] [Particle]
/// </summary>
internal sealed class ExclamatoryPattern : ConstructionPattern
{
    internal override (int start, int length)? TryMatch(
        List<ProfanityAnalyzer.AnalyzedToken> tokens, int startIndex,
        ReadOnlySpan<char> originalText)
    {
        var i = startIndex;

        var startPos = tokens[i].Index;
        var endPos = startPos;
        ProfanityAnalyzer.AnalyzedToken prevToken;
        var hasPronoun = false;

        // optional: [Pronoun]
        if (HasCategory(tokens[i], WordCategory.Pronoun))
        {
            hasPronoun = true;
            endPos = tokens[i].Index + tokens[i].Length;
            prevToken = tokens[i];
            i++;

            // required: [Kinship] — must be adjacent to pronoun
            if (i >= tokens.Count || !HasCategory(tokens[i], WordCategory.Kinship) || !IsStrictlyAdjacent(prevToken, tokens[i], originalText))
            {
                return null;
            }
        }
        else if (HasCategory(tokens[i], WordCategory.Kinship))
        {
            // Kinship without pronoun (e.g. "媽的")
        }
        else
        {
            return null;
        }

        // 「馬」是「媽」的規避寫法，只在前面有代詞（他馬的）時成立，「小馬的玩具」不算；
        // 句首的「馬的」後面要接標點或語氣副詞（馬的又輸了），「馬的飼料」是所有格
        var isHorse = originalText.Slice(tokens[i].Index, tokens[i].Length).SequenceEqual("馬".AsSpan());
        var afterParticle = tokens[i].Index + tokens[i].Length + 1;
        var isFollowedByAdverb = !IsBoundary(originalText, afterParticle) &&
            ("又真超好怎還都就這那你妳他她誰煩爛".IndexOf(originalText[afterParticle]) >= 0);
        var isExclamation = IsBoundary(originalText, tokens[i].Index - 1) &&
            (IsBoundary(originalText, afterParticle) || isFollowedByAdverb);
        var isMaternal = IsMaternal(tokens[i], originalText) || (isHorse && (hasPronoun || isExclamation));
        if (!isMaternal)
        {
            return null;
        }

        endPos = tokens[i].Index + tokens[i].Length;
        prevToken = tokens[i];
        i++;

        // required: [Particle] — must be strictly adjacent (no CJK gap)
        // This prevents "馬桶的" from matching as [Kinship(馬)][Particle(的)]
        if (i >= tokens.Count || !HasCategory(tokens[i], WordCategory.Particle) ||
            !IsStrictlyAdjacent(prevToken, tokens[i], originalText))
        {
            return null;
        }

        // 沒有代詞的「媽啊」是驚嘆，不是罵人
        var isPlainInterjection = !hasPronoun && originalText.Slice(tokens[i].Index, tokens[i].Length).SequenceEqual("啊".AsSpan());
        if (isPlainInterjection)
        {
            return null;
        }

        endPos = tokens[i].Index + tokens[i].Length;

        return (startPos, endPos - startPos);
    }
}

/// <summary>
/// [PejorativePrefix]+ [Slur/BodyPart/Kinship]
/// </summary>
internal sealed class PrefixedSlurPattern : ConstructionPattern
{
    internal override (int start, int length)? TryMatch(
        List<ProfanityAnalyzer.AnalyzedToken> tokens, int startIndex,
        ReadOnlySpan<char> originalText)
    {
        var i = startIndex;
        if (i >= tokens.Count || !HasCategory(tokens[i], WordCategory.PejorativePrefix))
        {
            return null;
        }

        var startPos = tokens[i].Index;
        var endPos = tokens[i].Index + tokens[i].Length;
        var prevToken = tokens[i];
        i++;

        // additional optional prefixes
        while (i < tokens.Count && HasCategory(tokens[i], WordCategory.PejorativePrefix) && IsStrictlyAdjacent(prevToken, tokens[i], originalText))
        {
            endPos = tokens[i].Index + tokens[i].Length;
            prevToken = tokens[i];
            i++;
        }

        // required: [Slur] or [BodyPart] or [Kinship]
        if (i >= tokens.Count || !IsStrictlyAdjacent(prevToken, tokens[i], originalText))
        {
            return null;
        }

        if (HasCategory(tokens[i], WordCategory.Slur) ||
            HasCategory(tokens[i], WordCategory.BodyPart) ||
            (HasCategory(tokens[i], WordCategory.Kinship) && IsMaternal(tokens[i], originalText)))
        {
            endPos = tokens[i].Index + tokens[i].Length;
            return (startPos, endPos - startPos);
        }

        return null;
    }
}

/// <summary>
/// [Slur]
/// </summary>
internal sealed class StandaloneSlurPattern : ConstructionPattern
{
    internal override (int start, int length)? TryMatch(
        List<ProfanityAnalyzer.AnalyzedToken> tokens, int startIndex,
        ReadOnlySpan<char> originalText)
    {
        var i = startIndex;
        if (i >= tokens.Count || tokens[i].IsSafe)
        {
            return null;
        }

        if (!HasCategory(tokens[i], WordCategory.Slur))
        {
            return null;
        }

        return (tokens[i].Index, tokens[i].Length);
    }
}

/// <summary>
/// [ProfaneVerb]? [BodyPart]
/// </summary>
internal sealed class BodyPartPattern : ConstructionPattern
{
    internal override (int start, int length)? TryMatch(
        List<ProfanityAnalyzer.AnalyzedToken> tokens, int startIndex,
        ReadOnlySpan<char> originalText)
    {
        var i = startIndex;
        if (i >= tokens.Count)
        {
            return null;
        }

        var startPos = tokens[i].Index;

        // optional: [ProfaneVerb]
        if (HasCategory(tokens[i], WordCategory.ProfaneVerb))
        {
            var prevToken = tokens[i];
            i++;
            if (i >= tokens.Count || !IsStrictlyAdjacent(prevToken, tokens[i], originalText))
            {
                return null;
            }
        }

        if (i >= tokens.Count || !HasCategory(tokens[i], WordCategory.BodyPart))
        {
            return null;
        }

        var endPos = tokens[i].Index + tokens[i].Length;
        return (startPos, endPos - startPos);
    }
}

/// <summary>
/// Isolated expletive surrounded by punctuation/whitespace/boundaries.
/// </summary>
internal sealed class IsolatedExpletivePattern : ConstructionPattern
{
    private readonly bool _isBareCharacterProfane;

    /// <param name="isBareCharacterProfane">單獨的「幹」「賤」不必前後都是標點就算髒話</param>
    internal IsolatedExpletivePattern(bool isBareCharacterProfane)
    {
        _isBareCharacterProfane = isBareCharacterProfane;
    }

    internal override (int start, int length)? TryMatch(
        List<ProfanityAnalyzer.AnalyzedToken> tokens, int startIndex,
        ReadOnlySpan<char> originalText)
    {
        var i = startIndex;
        if (i >= tokens.Count)
        {
            return null;
        }

        var token = tokens[i];
        if (token.IsSafe)
        {
            return null;
        }

        // 「幹」「賤」在留言語料中八到九成是髒話，一般用法（幹部、貴賤…）都已列為安全詞，所以不要求前後是標點；
        // 其他單字（操、靠、滾…）仍須前後都是標點，避免命中「熱身操」這類一般詞
        var isUnbounded = _isBareCharacterProfane && (token.Length == 1) &&
            (originalText[token.Index] is '幹' or '賤');
        if (!isUnbounded &&
            !HasCategory(token, WordCategory.ProfaneVerb) &&
            !HasCategory(token, WordCategory.MildExpletive))
        {
            return null;
        }

        if (!isUnbounded &&
            (!IsBoundary(originalText, token.Index - 1) ||
            !IsBoundary(originalText, token.Index + token.Length)))
        {
            return null;
        }

        return (token.Index, token.Length);
    }
}
