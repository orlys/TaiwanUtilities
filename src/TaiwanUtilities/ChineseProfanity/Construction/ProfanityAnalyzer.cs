namespace TaiwanUtilities.Internals;

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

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
        new IsolatedExpletivePattern(isBareCharacterProfane: true),
    ];

    // 寬鬆模式：單獨的「幹」「賤」和其他單字一樣，前後都是標點才算
    private static readonly ConstructionPattern[] s_lenientPatterns =
    [
        new VerbKinshipPattern(),
        new ExclamatoryPattern(),
        new PrefixedSlurPattern(),
        new StandaloneSlurPattern(),
        new BodyPartPattern(),
        new IsolatedExpletivePattern(isBareCharacterProfane: false),
    ];

    /// <summary>
    /// 掃描文字，回傳所有髒話匹配的範圍。
    /// </summary>
    internal static List<(int index, int length)> Analyze(ReadOnlySpan<char> text, ChineseProfanityMode mode)
    {
        var normalized = ProfanityNormalizer.Normalize(text);
        var normalizedText = normalized.AsSpan();
        var matches = new List<(int index, int length)>();
        var covered = new bool[normalizedText.Length];
        var tokens = Tokenize(normalizedText, covered, matches, mode);

        // Phase 3: Apply construction patterns
        var patternMatches = ApplyPatterns(tokens, normalizedText, mode);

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
        List<(int index, int length)> matches,
        ChineseProfanityMode mode)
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
            var isWord = (category != WordCategory.None) && (length > 0) &&
                !TailBelongsToSafeWord(text, i, length) && !IsPlainNumber(text, i, length) &&
                !IsInsideLatinWord(text, i, length) && !IsLiteralAnimal(text, i, length, mode);
            if (isWord)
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

    private static List<(int index, int length)> ApplyPatterns(
        List<AnalyzedToken> tokens, ReadOnlySpan<char> originalText, ChineseProfanityMode mode)
    {
        var matches = new List<(int index, int length)>();
        var patterns = (mode == ChineseProfanityMode.Lenient) ? s_lenientPatterns : s_patterns;

        for (var i = 0; i < tokens.Count; i++)
        {
            if (tokens[i].IsSafe)
            {
                continue;
            }

            (int start, int length)? bestMatch = null;

            foreach (var pattern in patterns)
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

    /// <summary>
    /// 找出在詞中間插入「你媽的」這類片段的寫法（性你媽的交、靠你媽的北、垃你媽的圾）：
    /// 把插入的片段拿掉後，前後的字若能接成一個固定罵句或罵人的詞，整段都算命中。
    /// </summary>
    private static bool AddInfixMatches(ReadOnlySpan<char> text, List<(int index, int length)> matches)
    {
        const int INFIX_LEFT = 3;
        const int INFIX_RIGHT = 4;

        var added = default(bool);
        Span<char> buffer = stackalloc char[INFIX_LEFT + INFIX_RIGHT];

        for (var start = 1; start < text.Length - 2; start++)
        {
            var end = InfixEnd(text, start);
            if (end < 0)
            {
                continue;
            }

            var left = default(int);
            while ((left < INFIX_LEFT) && !ConstructionPattern.IsBoundary(text, start - left - 1))
            {
                left++;
            }

            var right = default(int);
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

            for (var s = default(int); s < left; s++)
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

                if (((s + length) > left) && !TailBelongsToSafeWord(joined, s, length))
                {
                    // 接起來的詞跨過了插入的位置；沒跨過的只是剛好出現在旁邊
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
        var write = default(int);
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

    // 飼養、獸醫、生理、畜牧這個語意範圍的詞：同一段文字裡出現，表示在講動物。
    // 「母狗」「公狗」本身有歧義，不能當成線索，否則連罵兩句會互相抵銷
    private static readonly string[] s_animalCues = (
        "飼料 罐頭 貓砂 貓草 逗貓棒 貓抓板 貓跳台 牽繩 外出籠 寵物 毛孩 毛小孩 飼主 認養 領養 送養 棄養 收容所 浪浪 流浪 浪貓 " +
        "浪犬 米克斯 品種 血統 混種 幼犬 幼貓 成犬 成貓 老犬 老貓 狗狗 貓咪 貓貓 小狗 小貓 小豬 公貓 公豬 牠 TNR 獸醫 " +
        "動物醫院 結紮 絕育 節育 疫苗 驅蟲 跳蚤 壁蝨 心絲蟲 晶片 狂犬病 貓瘟 犬瘟 腸炎 腎衰 子宮蓄膿 " +
        "乳腺 前列腺 陰部 發情期 發情會 發情時 發情要 發情一 發情的味道 配種 " +
        "產仔 斷奶 幼崽 仔豬 豬仔 亂尿 抬腳 抬腿 遛狗 吠 汪汪 " +
        "呼嚕 抓老鼠 抓沙發 咬爛 咬破 護食 護崽 看門 尋狗 尋貓 協尋 掉毛 換毛 剪毛 剪指甲 " +
        "黏主人 個月大 月齡 毛色 花色 虎斑 橘貓 三花 玳瑁 黑貓 白貓 柴犬 " +
        "貴賓 黃金獵犬 拉布拉多 柯基 臘腸 米格魯 哈士奇 土狗 黑狗 黃狗 尾巴 肉球 豬舍 豬場 養豬 養狗 養貓 豬農 畜牧 牧場 " +
        "農場 場裡 豬隻 肉豬 種豬 黑豬 山豬 野豬 屠宰 毛豬 豬價 豬肉 頭數 在養 背膘 更新率 飼養 口蹄疫 藍耳病 畜舍 " +
        "幾隻 幾頭 一窩 校狗").Split(' ');

    // 只會用在人身上的詞：性暗示、把人當寵物、指責對方的行為
    private static readonly string[] s_humanCues = (
        "調教 發浪 發騷 釣男人 勾引 媚眼 欠幹 欠操 搶男人 換男人 碰我老公 碰我男友 叫主人 主人的 主人說 頂嘴 " +
        "裝乖 裝可憐 裝什麼 骨子裡 說穿了 穿這樣 貓耳 提告 罵她 罵他 罵我 罵妳 罵你").Split(' ');

    private const string PERSON =
        "((你|妳|您|他|她|我)們?|女人|女的|男人|男的|女友|男友|前任|前妻|前夫|老婆|老公|太太|小姐|學妹|學姊|同事|女生|男生|傢伙|" +
        "[媽娘爸婆妹姊姐嫂嬸姨哥弟])";
    private const string MODIFIERS = "([^的]{1,6}的)?(小|大|老|臭|賤|死|騷|淫|乖)*$";
    private const RegexOptions OPTIONS = RegexOptions.CultureInvariant;

    // 同位語：「你這隻母狗」「妳媽這隻母狗」「你們這些母豬」——當面對著人說，整個名詞組指的是那個人。
    // 「我那隻母貓」「他那隻母狗」是我養的、他養的，所以第一、三人稱只認不會用來數動物的「個、種、群、些」
    private static readonly Regex s_appositive = new(
        pattern: "([你妳](們|媽|娘|爸|老婆|老公|女友|男友)?[這那](個|隻|條|頭|種|群|些)?|" +
            PERSON + "[這那](個|種|群|些))" + MODIFIERS,
        options: OPTIONS);

    // 判斷句與比擬：「她就是母貓」「他前女友就是條母狗」「那女的根本母貓」——主語是人，動物名稱是述語。
    // 主語和述語之間不能有「的」或買、養這類動詞（我買的是母貓、我養的是母貓）
    private static readonly Regex s_predicate = new(
        PERSON + "(真的|[^的買養領帶撿抱]){0,6}?(是|像|當|成|叫|罵|根本|不過|跟|如同)(一|個|隻|條|頭)*" + MODIFIERS, OPTIONS);

    // 緊接在前的貶抑或性意味修飾語：「臭母貓」「騷母狗」。「乖」「死」也會用在動物身上，不算；「流浪」的浪也不算
    private static readonly Regex s_pejorativeBefore = new("(臭|賤|騷|淫|(?<!流)浪)$", OPTIONS);

    // 「死母狗」是罵人；「那隻死母貓」「死母豬的處理方式」講的是動物
    private static readonly Regex s_deadBefore = new("(?<![隻頭條群窩])死$", OPTIONS);

    // 評價副詞直接接動物名稱：「標準公狗」「典型母豬」「根本母貓」——在下評語，不是在描述動物
    private static readonly Regex s_evaluativeBefore = new("(標準|典型|根本|簡直|十足|活像)(一?[隻條頭個])?$", OPTIONS);

    // 稱呼動詞：「罵她母狗」「被叫母狗」「叫她母豬」——被這樣叫的是人
    private static readonly Regex s_namingBefore = new(
        pattern: "(罵[^，,那這隻頭條]{0,4}|被叫|被罵|[叫喊稱][你妳他她我]們?為?)(是)?$",
        options: OPTIONS);

    // 動物名稱＋樣貌或人的評價：「公狗相」「母狗樣」「母豬沒資格挑」「公狗改不了偷吃」。
    // 「相」「樣」後面要是句尾、標點或「的」，否則是「相互」「樣本」這種一般詞
    private static readonly Regex s_traitAfter = new(
        pattern: "^((相|樣)($|[，,。！!？?、 的啊])|嘴臉|沒資格|不配|改不了|就該|就是愛)",
        options: OPTIONS);

    // 扮演：「當母貓」「調教成母狗」「被當成母貓」——動物不會「當」動物，說的是人
    private static readonly Regex s_roleBefore = new("(當|當成|變成|教成)([你妳他她我]們?的|主人的|別人的)?一?(隻|條|頭)?(小)?$", OPTIONS);

    // 帶貶意的形容詞＋的：「淫蕩的母狗」「不要臉的母豬」
    private static readonly Regex s_pejorativeAdjective = new(
        "(淫蕩|下賤|不要臉|欠幹|欠操|該死|骯髒|無恥|可恥|低賤|噁心|發浪|發騷|養不熟|餵不飽|沒用|沒人要|劈腿|嫁不掉|只會[^的]{1,4})的$",
        OPTIONS);

    // 呼語：把動物名稱當稱呼，後面接命令或斥責——「母貓，爬過來」「母狗閉嘴」「母貓還敢頂嘴」
    private static readonly Regex s_vocativeAfter = new(
        "^[，,、！! ]?(閉嘴|滾|去死|跪下|爬過來|叫主人|還敢|少來|給我[滾跪閉爬過趴]|不要在那邊|就是欠|就是母|就是公)", OPTIONS);

    // 量詞或飼主，中間可以夾一個形容詞：「一隻母貓」「我家母貓」「養的母狗」「這隻胖胖的母狗」——被數、被養的是動物
    private static readonly Regex s_countedOrOwned = new(
        "(隻|頭|條|窩|群|家|養)(的|了|裡的|中的)?([^的]{1,5}的)?(小|大|老|白|黑|花|胖|瘦|橘)*$", OPTIONS);

    // 並列：「公狗和母狗」「母貓或公貓」——和另一個性別的動物並列，是在講動物
    private static readonly Regex s_coordinatedBefore = new("[公母][狗豬貓](和|跟|與|或|及)$", OPTIONS);
    private static readonly Regex s_coordinatedAfter = new("^(和|跟|與|或|及)小?[公母][狗豬貓]", OPTIONS);

    // 處所或所有者＋的：「隔壁的母狗」「阿嬤的母豬」「山上的公狗」——有主人、有地點的是動物。
    // 只收處所詞與所有者，「可恥的母狗」這種形容詞不算
    private static readonly Regex s_locatedOrPossessed = new(
        "(隔壁|樓下|樓上|對面|附近|後面|前面|旁邊|外面|裡面|這邊|那邊|裡|上|口|邊|園|場|所|鄰居|朋友|同學|同事|" +
        "阿嬤|阿公|爺爺|奶奶|老闆|房東|[你妳他她我]們?)的$",
        OPTIONS);

    /// <summary>
    /// 「母狗」「公狗」「母豬」「母貓」可以指動物，也可以拿來罵人或作性暗示。依句子裡的證據判斷指的是人還是動物：
    /// 一、語法位置：主語是人的判斷句、呼語、貶抑修飾語、扮演指的是人；被量詞修飾、有飼主或處所指的是動物。
    /// 二、同一段文字裡的用詞：飼養、獸醫、生理的詞指向動物；性暗示與指責行為的詞指向人。
    /// 三、都看不出來時依模式決定：嚴格模式當成罵人，寬鬆模式當成動物。
    /// </summary>
    private static bool IsLiteralAnimal(
        ReadOnlySpan<char> text, int index, int length, ChineseProfanityMode mode)
    {
        const int CLAUSE = 14;
        const int CONTEXT = 24;

        // 「小母狗」和「母狗」同樣處理
        var head = ((length == 3) && (text[index] == '小')) ? index + 1 : index;
        var isAnimalWord = ((index + length - head) == 2) && (text[head] is '母' or '公') &&
            (text[head + 1] is '狗' or '豬' or '貓');
        if (!isAnimalWord)
        {
            return false;
        }

        var from = index;
        while ((from > 0) && ((index - from) < CLAUSE) && !ConstructionPattern.IsBoundary(text, from - 1))
        {
            from--;
        }

        var end = index + length;
        var before = text.Slice(from, index - from).ToString();
        var after = text.Slice(end, Math.Min(6, text.Length - end)).ToString();
        var contextFrom = Math.Max(0, index - CONTEXT);
        var contextBefore = text.Slice(contextFrom, index - contextFrom);
        var contextAfter = text.Slice(end, Math.Min(CONTEXT, text.Length - end));

        // 線索只在同一句裡找，別的句子講的是別的事
        var sentenceStart = contextBefore.LastIndexOfAny(s_sentenceEnds);
        contextBefore = contextBefore.Slice(sentenceStart + 1);
        var sentenceEnd = contextAfter.IndexOfAny(s_sentenceEnds);
        if (sentenceEnd >= 0)
        {
            contextAfter = contextAfter.Slice(0, sentenceEnd);
        }

        var hasAnimalCue = ContainsAny(contextBefore, contextAfter, s_animalCues);

        if (s_pejorativeBefore.IsMatch(before) || s_vocativeAfter.IsMatch(after) ||
            s_roleBefore.IsMatch(before) || s_pejorativeAdjective.IsMatch(before))
        {
            return false;
        }

        // 評語、稱呼、樣貌這幾種證據比較弱，句子裡有動物的證據時不採用（「標準公狗品種介紹」「別罵那隻母狗」）
        var mentionsAnimal = before.IndexOfAny(s_animalCharacters) >= 0;
        var hasAnimalEvidence = hasAnimalCue || mentionsAnimal || s_countedOrOwned.IsMatch(before) ||
            s_locatedOrPossessed.IsMatch(before) || s_coordinatedBefore.IsMatch(before) ||
            s_coordinatedAfter.IsMatch(after);
        var isJudgedAsPerson = s_evaluativeBefore.IsMatch(before) || s_namingBefore.IsMatch(before) ||
            s_traitAfter.IsMatch(after) ||
            (s_deadBefore.IsMatch(before) && !after.StartsWith("的", StringComparison.Ordinal));
        if (!hasAnimalEvidence && isJudgedAsPerson)
        {
            return false;
        }

        // 同一個子句前面已經提到動物（牠媽媽是母貓、他的貓是母貓），後面的「人」不是真正的主語
        if (!mentionsAnimal && s_predicate.IsMatch(before))
        {
            return false;
        }

        if (!mentionsAnimal && s_appositive.IsMatch(before))
        {
            // 「他這隻母貓」可以是他養的貓，也可以是在罵他；後文在講飼養時是前者
            return hasAnimalCue;
        }

        if (hasAnimalEvidence)
        {
            return true;
        }

        if (ContainsAny(contextBefore, contextAfter, s_humanCues))
        {
            return false;
        }

        // 都看不出來：嚴格模式當成罵人；寬鬆模式當成動物，只有整段文字就是這個詞（「母狗！」）才算罵人，
        // 「母貓」連這個例外也不適用
        return (mode == ChineseProfanityMode.Lenient) &&
            ((text[head + 1] == '貓') || !IsWholeUtterance(text, index, length));
    }

    private static readonly char[] s_sentenceEnds = ['。', '！', '？', '!', '?', '.', '\n', '\r'];

    // 整段文字除了這個詞只剩標點與語助詞：「母狗！」「母狗，母狗」「公狗啦」
    private static bool IsWholeUtterance(ReadOnlySpan<char> text, int index, int length)
    {
        // 這種訊息都很短；設上限也避免長文裡每個候選都掃一次全文
        const int LONGEST = 32;
        if (text.Length > LONGEST)
        {
            return false;
        }

        var word = text.Slice(index, length);
        var i = default(int);
        while (i < text.Length)
        {
            if (text.Slice(i).StartsWith(word))
            {
                i += length;
                continue;
            }

            if (!ConstructionPattern.IsBoundary(text, i) && ("啊喔啦吧耶欸".IndexOf(text[i]) < 0))
            {
                return false;
            }

            i++;
        }

        return true;
    }

    private static readonly char[] s_animalCharacters = "牠貓狗豬犬".ToCharArray();

    private static bool ContainsAny(ReadOnlySpan<char> before, ReadOnlySpan<char> after, string[] cues)
    {
        foreach (var cue in cues)
        {
            if ((before.IndexOf(cue.AsSpan()) >= 0) || (after.IndexOf(cue.AsSpan()) >= 0))
            {
                return true;
            }
        }

        return false;
    }

    // 英文髒話夾在別的英文字母中間時只是一般單字或姓名的一部分（Yamashita、Takeshita）
    private static bool IsInsideLatinWord(ReadOnlySpan<char> text, int index, int length)
    {
        if (!IsLatinLetter(text[index]))
        {
            return false;
        }

        var end = index + length;
        return ((index > 0) && IsLatinLetter(text[index - 1])) || ((end < text.Length) && IsLatinLetter(text[end]));
    }

    private static bool IsLatinLetter(char ch)
    {
        return ((ch >= 'A') && (ch <= 'Z')) || ((ch >= 'a') && (ch <= 'z'));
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
