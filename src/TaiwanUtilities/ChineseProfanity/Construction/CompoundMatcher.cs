namespace TaiwanUtilities.Internals;

using System;

internal static class CompoundMatcher
{
    private const int MAX_BOUNDARY_GAP = 2;

    private static readonly Lazy<Trie> s_compounds = new(BuildCompounds);

    private static Trie BuildCompounds()
    {
        var trie = new Trie();
        var words = new[]
        {
            "打手槍", "賣淫", "賣逼", "賣屄", "賣身", "賣B",
            "強姦", "強上", "姦屍", "手淫", "姦淫",
            "性愛", "做愛", "口交", "乳交", "足交", "肛交", "援交", "性交",
            "自慰", "站壁", "破處", "陽痿",
            "去死", "死全家", "天殺的", "下三濫",
            "吃屎", "吃大便", "喝尿", "食屎", "食大便", "喝屎", "吃尿",
            "肉便器", "小母狗",
            "狗屎", "狗崽",
            "幹砲", "幹炮", "淦砲", "淦炮", "贛砲", "贛炮",
            "欠幹", "欠淦", "欠贛", "破幹", "破淦", "破贛", "下幹", "下淦", "下贛", "狗幹", "狗淦", "狗贛",
            "操蛋", "肏蛋", "草蛋", "糙蛋", "襙蛋", "鄵蛋", "耖蛋",
            // 規避寫法只收固定搭配：草、糙、干、賽、駛 單獨出現時多半是一般用字
            "草你媽", "草你娘", "草泥馬", "糙你媽", "糙你娘",
            "干你娘", "干你媽", "干你老母", "干拎娘", "干你老師", "干他媽", "干他娘",
            "操逼", "肏逼", "幹逼",

            "媽逼", "媽屄", "馬逼", "馬屄", "嬤逼", "嬤屄",
            "媽了個逼", "媽了個屄", "媽了個B", "馬了個逼", "馬了個屄", "馬了個B", "嬤了個逼", "嬤了個屄", "嬤了個B",
            "靠北", "靠爸", "靠杯", "靠盃", "靠邀", "靠腰", "靠么", "靠夭", "靠參",
            "哭北", "哭爸", "哭杯", "哭盃", "哭邀", "哭腰", "哭么", "哭參",
            // 「他媽」副詞用法（無「的」），如「你他媽完全沒看懂」；固定搭配無誤殺同形
            "你他媽", "我他媽", "你他媽的", "我他媽的",
            "真他媽", "真他媽的", "真他娘", "真他娘的", "真她媽", "真她媽的",
            "去你媽", "去你娘", "去他媽", "去你媽的", "去你娘的", "去他媽的", "去他娘的", "去你老母",
            "你媽B", "他媽B", "糙你掰",
            // 取自公然侮辱判決書
            // 台語罵人的「破格」；國語的「破格」是打破慣例，所以只收罵人的詞組
            "破格女人", "破格查某", "破格渣某", "破格囝仔", "破格嘴", "破格破麻",
            "你真不要臉", "妳真不要臉", "禽獸不如", "你真孬", "妳真孬", "丈你媽客兄", "你娘機掰", "你娘雞掰", "你娘卡好", "你娘咧", "你娘勒", "你阿嬤勒", "拎娘", "拎娘咧",
            "干你涼", "幹你涼", "哇耖", "ㄍㄋㄋ",
            "我操", "挖操", "哇操", "蛙操", "啦操", "啊操",
            "臭鮑", "臭鮑魚", "賤鮑魚", "黑鮑魚", "舔鮑",
            "臭機8", "臭雞8", "機8人", "雞8人", "機8毛", "雞8毛", "最機8", "最雞8", "很機8", "很雞8", "超機8", "超雞8",
            // 「母貓」平常是講貓，只有這些把人當寵物的性暗示寫法才算
            "專用母狗", "專屬母狗", "專用小母狗", "專屬小母狗", "專用公狗", "專屬公狗", "主人的母狗", "主人的小母狗",
            "專用母貓", "專屬母貓", "專用小母貓", "專屬小母貓", "主人的母貓", "主人的小母貓", "當我的母貓", "做我的母貓",
            "騷母貓", "淫母貓", "賤母貓", "臭母貓", "發騷的母貓", "你這母貓", "妳這母貓", "你這隻母貓", "妳這隻母貓",
            "很G8", "超G8", "真G8", "好G8", "G8人", "G8毛",
            // 複合詞先於句型比對，前面的動詞要一併列出才會整段遮蔽
            "操你他媽", "幹你他媽", "肏你他媽", "操你他媽的", "幹你他媽的", "肏你他媽的",
            "看三小", "看三洨", "殺三小", "殺三洨", "沙三小", "莎三小",
            "靠三小", "靠三洨", "哭三小", "哭三洨", "靠沙小", "靠殺小", "哭沙小", "哭殺小", "看沙小", "看殺小",
            "山洨", "沙洨", "殺洨", "莎洨",
            "你老子",

            // 閩南話特有複合表達
            "賽拎娘", "駛拎娘", "幹拎娘", "操拎娘", "肏拎娘",
            "賽拎老母", "駛拎老母",
            "賽你娘", "駛你娘",
            "賽你媽", "駛你媽",
            "拎北", "拎爸",
            "欠駛",
            "賽三小", "駛三小",
            // 哭夭/哭枵（khàu-iau，表抱怨/該死）；哭枵 為本字，哭夭 為通行寫法
            "哭夭", "哭枵",
            // 機掰/雞掰 衍生（完整遮罩；單獨機掰亦可由 BodyPart 命中）
            "機掰人", "雞掰人",
            // 膣屄（tsi-bai 本字，機掰的本字寫法）
            "膣屄",
            // 卒仔（tsut-á，膽小鬼）；與 卒業/士卒/小卒/過河卒 不衝突（需 卒+仔 相連）
            "卒仔",

            // 射 的性相關固定詞組（「射在」不加，避免誤殺「射在靶上」）
            "射精", "顏射", "內射", "外射", "體內射精", "體外射精",
            "射了一臉", "射在臉上", "射在身上", "射在嘴裡",
        };

        foreach (var word in words)
        {
            trie.Add(ProfanityNormalizer.NormalizeToString(word));
        }

        // 這些詞單獨出現時多半是描述或指控（流氓滋事、他像瘋子一樣工作），只有當面指著人罵才算
        string[] directed =
        [
            "不要臉的", "瘋子", "流氓", "臭流氓", "狐狸精", "臭狐狸精", "無恥之徒", "娘娘腔", "禽獸",
            "醜女", "潑婦", "米蟲", "老夭壽", "孬貨", "破格",
        ];
        string[] addressing = ["你這", "妳這", "你這個", "妳這個", "你這種", "妳這種"];
        foreach (var word in directed)
        {
            foreach (var prefix in addressing)
            {
                trie.Add(ProfanityNormalizer.NormalizeToString(prefix + word));
            }
        }

        return trie;
    }

    internal static int TryMatchCompound(ReadOnlySpan<char> text, int index)
    {
        var trie = s_compounds.Value;
        var first = trie.GetChildNode(trie.Root, text[index]);
        if (first is null)
        {
            return 0;
        }

        var bestLength = 0;

        Walk(trie, text, index, first, index, 1, usedBoundaryGap: false, usedSentenceBoundaryGap: false, ref bestLength);
        return bestLength;
    }

    private static void Walk(
        Trie trie,
        ReadOnlySpan<char> text,
        int startIndex,
        CharTrieNode node,
        int position,
        int realCharCount,
        bool usedBoundaryGap,
        bool usedSentenceBoundaryGap,
        ref int bestLength)
    {
        if (node.IsTerminal &&
            realCharCount >= 2 &&
            !IsEmbeddedTwoCharacterGapMatch(text, position, realCharCount, usedBoundaryGap, usedSentenceBoundaryGap))
        {
            bestLength = Math.Max(bestLength, position - startIndex + 1);
        }

        var nextPosition = position + 1;
        for (var gap = 0; gap <= MAX_BOUNDARY_GAP && nextPosition < text.Length; gap++, nextPosition++)
        {
            var next = trie.GetChildNode(node, text[nextPosition]);
            if (next is not null)
            {
                Walk(
                    trie,
                    text,
                    startIndex,
                    next,
                    nextPosition,
                    realCharCount + 1,
                    usedBoundaryGap || gap > 0,
                    usedSentenceBoundaryGap || ContainsSentenceBoundary(text, position + 1, nextPosition),
                    ref bestLength);
            }

            if (!ConstructionPattern.IsBoundary(text, nextPosition))
            {
                break;
            }
        }
    }

    private static bool IsEmbeddedTwoCharacterGapMatch(
        ReadOnlySpan<char> text,
        int position,
        int realCharCount,
        bool usedBoundaryGap,
        bool usedSentenceBoundaryGap)
    {
        return usedBoundaryGap &&
               usedSentenceBoundaryGap &&
               realCharCount == 2 &&
               position + 1 < text.Length &&
               !ConstructionPattern.IsBoundary(text, position + 1);
    }

    private static bool ContainsSentenceBoundary(ReadOnlySpan<char> text, int start, int end)
    {
        for (var i = start; i < end; i++)
        {
            if (IsSentenceBoundary(text[i]))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsSentenceBoundary(char ch)
    {
        return ch == '。' ||
               ch == '．' ||
               ch == '！' ||
               ch == '？' ||
               ch == '!' ||
               ch == '?';
    }
}
