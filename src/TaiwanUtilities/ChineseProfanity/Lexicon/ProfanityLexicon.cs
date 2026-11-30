namespace TaiwanUtilities.Internals;

using System;
using System.Collections.Generic;

internal static class ProfanityLexicon
{
    private static readonly Lazy<TrieDictionary<WordCategory>> s_lexicon = new(Build);

    private static TrieDictionary<WordCategory> Build()
    {
        var dict = new TrieDictionary<WordCategory>();

        // 髒話動詞
        AddAll(dict, WordCategory.ProfaneVerb,
            "肏", "操", "幹", "姦", "淦", "贛", "耖", "襙", "鄵");

        // 代詞（含閩南話代詞）
        AddAll(dict, WordCategory.Pronoun,
            "你", "妳", "祢", "汝", "他", "她", "它", "牠", "祂", "恁", "琳", "您", "林",
            "拎"); // 閩南話「你」，如「賽拎娘」

        // 親屬詞（多字詞優先）
        AddAll(dict, WordCategory.Kinship,
            "娘親", "親娘", "奶奶", "全家", "祖宗", "姑媽", "姑奶奶",
            "太祖", "開基祖", "阿公", "阿嬤", "啊公", "啊嬤",
            "老母", "老師", "老子",
            "媽", "娘", "爸", "爹", "馬", "妹", "姊", "姐");

        // 身體詞（多字詞優先）
        AddAll(dict, WordCategory.BodyPart,
            "雞巴", "機掰", "雞掰", "屁眼", "龜頭",
            "屄", "屌");

        // 貶義前綴
        AddAll(dict, WordCategory.PejorativePrefix,
            "死", "臭", "破", "賤", "爛");

        // 貶義名詞（獨立成詞的罵人話）— 多字詞優先
        AddAll(dict, WordCategory.Slur,
            "畜生", "畜牲", "廢物", "廢柴", "廢人", "垃圾", "人渣",
            "婊子", "賤人", "賤貨", "蕩婦", "淫婦", "娼妓",
            "白痴", "白癡", "白目", "白爛", "智障", "智缺", "腦殘", "腦弱", "腦包",
            "低能兒", "低能", "弱智", "弱雞", "北七", "北柒", "北爛",
            "笨蛋", "混蛋", "混帳", "王八", "王八蛋", "王八羔子", "王八犢子", "傻瓜", "傻子",
            "傻逼", "傻屄", "傻屌", "窩囊廢", "窩囊",
            "敗類", "低端", "孬種", "孬貨", "孬包", "孬孬", "慫包",
            "俗辣", "狗崽子", "兔崽子",
            "龜公", "龜狗", "龜兒子", "龜孫子", "龜崽子",
            "咖小", "三小", "三洨", "啥小", "殺小", "沙小",
            // 以下取自 TOCP 語料中標註為不雅、原本漏掉的詞
            "洨", "懶覺", "機八", "雞八", "機歪", "雞歪", "牛逼",
            // 以下由 2.0 以前的 regex 規則展開後比對，補回目前漏掉的詞
            // 以下取自公然侮辱判決書中被引述的用語（2026-11-30 抽樣 492 份）
            "臭女人", "豬腦袋", "豬狗不如", "狗養的", "恁娘", "狼心狗肺", "腦子有洞",
            "渣男", "渣女", "噁男", "死女人", "死同性戀", "死GAY", "下流胚", "蠢材", "爛咖", "爛男人", "風狗", "衣冠禽獸", "騙砲", "約砲",
            "性奴", "性奴隸", "欠操", "欠人操",
            "母畜", "精盆", "肉壺", "淫娃", "女表子", "神經病", "瘋女人", "瘋狗", "瘋查某", "肖查某", "蕭查某", "破查某", "賺吃查某", "討客兄",
            "狗娘養", "狗雜種", "狗男女", "狗生的", "死胖子", "死老猴", "窮鬼", "髒鬼", "癟三", "舔狗",
            "俗仔", "龜仔子", "孽畜", "屁窒仔", "毋成囝", "毋成猴", "猴死囝仔", "死囝仔", "死囡仔",
            "老雞掰", "老機掰", "老擊掰", "擊掰", "吉掰", "錶子", "錶紫", "衰小", "垃圾人",
            "絕子絕孫", "全家死光", "FUCK", "BITCH", "SHIT",
            // 動物名稱罵人；講動物本身時不算，見 ProfanityAnalyzer.IsLiteralAnimal
            "母狗", "公狗", "母豬", "母貓", "小母狗", "小公狗", "小母豬", "小母貓",
            "婊", "娼", "妓", "機巴", "屐掰", "屐巴", "淫堀",
            "青蕃", "生蕃", "蕃仔", "蕃子",
            "騷逼", "騷屄", "騷B", "廢逼", "廢屄", "傻鳥",
            "兔崽仔", "狗崽仔", "龜兒仔", "龜孫仔", "龜崽仔",
            "下賤", "犯賤", "很賤", "好賤", "真賤", "超賤", "太賤", "賤女人", "賤婊",
            "社會敗類",
            "狗娘養的", "狗東西", "狗種", "狗碎",
            "雜種", "雜碎",
            "妓女",
            "騷包", "騷貨",
            "懶趴", "懶叫", "覽趴", "覽叫", "懶較", "覽較", "攬較",
            "甲賽", "呷賽", "賽林良",
            "乞智",
            "淫蕩", "淫婦", "淫水", "淫紋", "淫窟",
            "青番", "生番", "番子", "番仔",
            "慫樣", "卵蛋", "滾蛋",
            "賤畜", "賤狗", "賤種", "賤民", "賤男", "賤婢", "賤奴", "賤商", "賤命", "賤骨頭", "賤格", "賤逼", "賤蛆", "賤渣",
            // 破+X 固定搭配
            "破麻", "破狗", "破雞", "破妓", "破鞋", "破腦",
            "破屄", "破逼", "破鮑魚",
            // 爛+X 固定搭配
            "爛人", "爛貨", "爛屄", "爛逼", "爛鮑魚",
            // 死+X 固定搭配
            "死傻逼", "死傻屄", "死傻屌",
            // 臭+X 固定搭配
            "臭逼", "臭屄", "臭屌",
            // 傻B (B as euphemism for 屄)
            "傻B",
            // 數字諧音；夾在數字或單位之間時不算，見 ProfanityAnalyzer.IsPlainNumber
            "87");

        // 語助詞
        AddAll(dict, WordCategory.Particle,
            "的", "勒", "啊", "了個");

        // 輕度感嘆
        AddAll(dict, WordCategory.MildExpletive,
            "靠", "滾");

        return dict;
    }

    private static void AddAll(TrieDictionary<WordCategory> dict, WordCategory category, params string[] words)
    {
        foreach (var word in words)
        {
            dict.TryAdd(ProfanityNormalizer.NormalizeToString(word), category);
        }
    }

    /// <summary>
    /// 嘗試在 text[index..] 位置識別一個已知詞彙（正向最大匹配）。
    /// 回傳 (類別, 長度)，找不到則回傳 (None, 0)。
    /// </summary>
    internal static (WordCategory category, int length) Classify(ReadOnlySpan<char> text, int index)
    {
        if (s_lexicon.Value.LongestMatch(text, index, out var category, out var length))
        {
            return (category, length);
        }

        return (WordCategory.None, 0);
    }
}
