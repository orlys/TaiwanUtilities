namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities;

using Xunit;

// 與詞庫無關的日常語句：這些都不是髒話，不得命中（docs/PROFANITY_FALSE_POSITIVE_REVIEW.md）
[Trait("Category", "Unit")]
public sealed class ChineseProfanityFalsePositiveTests
{
    [Theory]
    // A 親屬詞的所有格
    [InlineData("老師的話要聽")]
    [InlineData("奶奶的手很溫暖")]
    [InlineData("阿公的田")]
    [InlineData("全家的照片")]
    [InlineData("我爸的車")]
    [InlineData("我妹的同學")]
    [InlineData("小馬的玩具")]
    [InlineData("我的媽啊")]
    // B 動詞與代詞之間隔著一般文字
    [InlineData("賽後他表示很滿意")]
    [InlineData("季後賽他打得很好")]
    [InlineData("大賽你參加嗎")]
    [InlineData("花草和你")]
    [InlineData("這不干你的事")]
    // C 程度補語
    [InlineData("氣死我媽了")]
    [InlineData("累死老師了")]
    [InlineData("笑死我姐")]
    [InlineData("打破老師的杯子")]
    // D 單一身體詞
    [InlineData("一隻鳥飛過")]
    [InlineData("日本鳥居")]
    [InlineData("菜鳥工程師")]
    [InlineData("被逼著加班")]
    [InlineData("咄咄逼人")]
    [InlineData("逼不得已")]
    [InlineData("鮑魚很好吃")]
    // E 字母 B
    [InlineData("USB隨身碟")]
    [InlineData("Bob is here")]
    [InlineData("abc")]
    [InlineData("B型血")]
    [InlineData("Plan B")]
    [InlineData("維他命B群")]
    // F 87
    [InlineData("1987年出生")]
    [InlineData("考了87分")]
    [InlineData("0987654321")]
    [InlineData("請參考第87頁")]
    [InlineData("87.5公斤")]
    // G 複合詞撞字
    [InlineData("路口交通管制")]
    [InlineData("異性交往")]
    [InlineData("藝術性交流")]
    [InlineData("堅強上進")]
    [InlineData("勉強上班")]
    [InlineData("過去死亡人數")]
    [InlineData("免去死刑")]
    [InlineData("鄉下幹部")]
    [InlineData("你在幹嘛")]
    [InlineData("他到底想幹什麼")]
    [InlineData("把對手幹掉")]
    [InlineData("她很能幹")]
    [InlineData("一直講幹話")]
    [InlineData("樹幹很粗")]
    [InlineData("向外射擊")]
    [InlineData("自慰勞軍")]
    [InlineData("賣身契")]
    // H 地名與常用語
    [InlineData("士林北投")]
    [InlineData("雲林北港朝天宮")]
    [InlineData("林爸爸來接小孩")]
    [InlineData("靠北側車道")]
    [InlineData("要靠爸媽養")]
    [InlineData("靠腰部力量")]
    // I 貶義詞撞字
    [InlineData("張家三小姐")]
    [InlineData("心智障礙")]
    [InlineData("低能見度")]
    [InlineData("電腦包")]
    [InlineData("破格錄取")]
    [InlineData("啟智學校")]
    [InlineData("把垃圾拿去丟")]
    [InlineData("拉進垃圾車")]
    [InlineData("比賽進入垃圾時間")]
    [InlineData("傻瓜相機")]
    // J 中性詞
    [InlineData("母貓生了小貓")]
    [InlineData("公狗和母狗")]
    [InlineData("鳥蛋")]
    [InlineData("乞丐")]
    [InlineData("今天放屁了")]
    [InlineData("雜魚湯")]
    // 講動物本身
    [InlineData("母狗生了五隻小狗")]
    [InlineData("獸醫說母狗要結紮")]
    [InlineData("牧場的母豬懷孕了")]
    [InlineData("我去你媽媽家吃飯")]
    [InlineData("我操作電腦")]
    [InlineData("腦幹出血的死亡率相當高")]
    [InlineData("這份工作我不幹了")]
    [InlineData("賤軀尚健，有勞掛念")]
    [InlineData("曹操這個人")]
    [InlineData("市府公布補助，流浪公狗結紮免費")]
    [InlineData("最近流浪母狗變多了")]
    [InlineData("熱身操這樣做")]
    [InlineData("健身操這套動作很簡單")]
    [InlineData("兩隻公狗相互追逐")]
    [InlineData("這批母豬樣本已送到獸醫院")]
    [InlineData("獸醫記錄母豬腰圍")]
    [InlineData("標準公狗品種介紹")]
    [InlineData("別罵那隻母狗，牠只是餓了")]
    [InlineData("我家養了一隻母狗！給我一個建議")]
    [InlineData("穀賤傷農，米賤則農困")]
    [InlineData("早上做操這件事很重要")]
    [InlineData("幫他爸的忙")]
    [InlineData("鮑魚粥很好吃")]
    [InlineData("糖尿病周邊神經病變")]
    [InlineData("他被破格錄取")]
    [InlineData("這次的待遇相當破格")]
    [InlineData("撿到一隻小母貓")]
    [InlineData("我家母貓剛結紮")]
    [InlineData("我家母貓很黏人")]
    [InlineData("那隻母貓又來了")]
    [InlineData("朋友養的母狗很乖")]
    [InlineData("我家母狗很黏人")]
    [InlineData("他的貓是母貓")]
    [InlineData("牠媽媽是母貓")]
    [InlineData("我家母貓搖尾巴")]
    [InlineData("我家母貓偷吃飼料")]
    [InlineData("我家發情的母貓需要結紮")]
    [InlineData("我家母貓爬貓跳台")]
    [InlineData("你這隻母貓需要結紮")]
    [InlineData("你這隻母狗需要結紮")]
    [InlineData("主人的母狗剛結紮")]
    [InlineData("Takeshita")]
    [InlineData("Yamashita")]
    [InlineData("黑鮑魚粥")]
    [InlineData("日本狗的品種有柴犬")]
    [InlineData("馬的飼料要放哪裡")]
    [InlineData("請你明天去你媽那邊吃飯")]
    [InlineData("你這破格錄取的資格怎麼來的")]
    [InlineData("我家這隻母狗剛滿一歲")]
    [InlineData("這個班就是欠操練")]
    // 描述或指控，不是當面罵人
    [InlineData("流氓在街上滋事")]
    [InlineData("他像瘋子一樣工作")]
    [InlineData("小心網路騙子")]
    [InlineData("孩子今年小三")]
    [InlineData("米裡有米蟲")]
    [InlineData("這種行為很無恥")]
    [InlineData("TNR公貓1000母貓2000")]
    [InlineData("給他一座已經很破格了")]
    [InlineData("打火機8個")]
    [InlineData("炸雞8塊")]
    [InlineData("成功啟智學校")]
    // 判決書常引述，但留言語料中七成不是侮辱
    [InlineData("這個人真不要臉")]
    // 「賤」的一般用法
    [InlineData("職業不分貴賤")]
    [InlineData("銅、鋁等賤金屬製品")]
    [InlineData("穀賤傷農")]
    [InlineData("何必作賤自己")]
    // 「甲賽」不能命中運動賽事
    [InlineData("英甲賽季開打")]
    // K
    [InlineData("草")]
    [InlineData("花、草、樹")]
    public void Contains_EverydaySentence_ReturnsFalse(string text)
    {
        // Act
        var contains = ChineseProfanity.Contains(text);

        // Assert
        Assert.False(contains, ChineseProfanity.Replace(text, '*'));
    }

    [Theory]
    // 收緊規則後仍須命中的罵人話
    [InlineData("媽的")]
    [InlineData("他媽的")]
    [InlineData("你娘勒")]
    [InlineData("他馬的")]
    [InlineData("操你媽")]
    [InlineData("幹你娘")]
    [InlineData("幹..你")]
    [InlineData("幹你老師")]
    [InlineData("操你全家")]
    [InlineData("干你娘")]
    [InlineData("草泥馬")]
    [InlineData("賽拎娘")]
    [InlineData("你死全家")]
    [InlineData("傻逼")]
    [InlineData("傻b")]
    [InlineData("靠北喔")]
    [InlineData("靠腰")]
    [InlineData("你這個垃圾")]
    [InlineData("垃圾媒體")]
    [InlineData("你這個87")]
    [InlineData("超87")]
    [InlineData("豪洨")]
    [InlineData("懶覺")]
    [InlineData("下賤")]
    [InlineData("屌打")]
    // 稱讚用法的「屌」同樣是不雅用字，定位為 18 禁所以一律命中
    [InlineData("這招很屌")]
    [InlineData("超屌的操作")]
    [InlineData("屌爆了")]
    [InlineData("看三小")]
    [InlineData("智障")]
    [InlineData("幹")]
    [InlineData("真的幹又輸了")]
    [InlineData("好啦幹")]
    [InlineData("幹這什麼爛東西")]
    // 成人內容同樣在偵測範圍內
    [InlineData("性愛")]
    [InlineData("做愛")]
    [InlineData("自慰")]
    [InlineData("口交")]
    [InlineData("陽痿")]
    [InlineData("內射")]
    [InlineData("賣身")]
    [InlineData("小母狗")]
    public void Contains_ProfanityOrAdultContent_ReturnsTrue(string text)
    {
        // Act
        var contains = ChineseProfanity.Contains(text);

        // Assert
        Assert.True(contains);
    }

    [Theory]
    [InlineData("幹你娘", "***")]
    [InlineData("操你他媽的", "*****")]
    [InlineData("你他媽的閉嘴", "****閉嘴")]
    [InlineData("干你老師", "****")]
    [InlineData("你這個87.", "你這個**.")]
    [InlineData("你這個８７。", "你這個**。")]
    [InlineData("成績3.87分", "成績3.87分")]
    [InlineData("真的幹又輸了", "真的*又輸了")]
    [InlineData("你在幹嘛啦幹", "你在幹嘛啦*")]
    [InlineData("路口交通很亂，靠北", "路口交通很亂，**")]
    [InlineData("垃圾車來了你這垃圾", "垃圾車來了你這**")]
    [InlineData("這個人又賤又壞", "這個人又*又壞")]
    [InlineData("賤骨頭沒生腦", "***沒生腦")]
    [InlineData("貧賤夫妻百事哀，他真的很賤", "貧賤夫妻百事哀，他真的**")]
    [InlineData("你去甲賽啦", "你去**啦")]
    [InlineData("大懶較", "大**")]
    // 由舊的 regex 規則回推補上的詞
    [InlineData("真他媽的煩", "****煩")]
    [InlineData("去你媽的", "****")]
    [InlineData("靠三小啦", "***啦")]
    [InlineData("哭腰喔", "**喔")]
    [InlineData("媽了個B", "****")]
    [InlineData("那個綠茶婊", "那個綠茶*")]
    // 「婊」當動詞（挖苦、陰人）不是罵對方，但仍是粗話
    [InlineData("被婊了", "被*了")]
    [InlineData("信不信老子操爆你", "信不信老子**你")]
    [InlineData("死神降臨", "死神降臨")]
    [InlineData("這句是在自婊", "這句是在自*")]
    [InlineData("兩邊互婊", "兩邊互*")]
    [InlineData("男妓", "男*")]
    [InlineData("你這兔崽仔", "你這***")]
    [InlineData("藝妓表演很精彩", "藝妓表演很精彩")]
    // 依語料中的實際用法判定
    [InlineData("手賤按到刪除", "手*按到刪除")]
    [InlineData("我就嘴賤", "我就嘴*")]
    [InlineData("你這隻母狗", "你這隻**")]
    [InlineData("死母豬", "***")]
    [InlineData("去你媽", "***")]
    [InlineData("馬的又輸了", "**又輸了")]
    [InlineData("我操，又來", "**，又來")]
    // 公然侮辱判決書中被引述的用語
    [InlineData("操你媽的", "****")]
    [InlineData("幹你娘咧", "****")]
    [InlineData("幹你娘老雞掰", "******")]
    [InlineData("你娘機掰", "****")]
    [InlineData("妳這瘋女人", "妳這***")]
    [InlineData("神經病啊", "***啊")]
    [InlineData("討客兄", "***")]
    [InlineData("錶子", "**")]
    [InlineData("破格女人", "****")]
    [InlineData("專屬小母貓", "*****")]
    [InlineData("專屬小母狗", "*****")]
    [InlineData("妳這死女人", "妳這***")]
    [InlineData("他就是渣男", "他就是**")]
    [InlineData("豬狗不如", "****")]
    [InlineData("狼心狗肺的東西", "****的東西")]
    [InlineData("你腦子有洞", "你****")]
    [InlineData("噁男退散", "**退散")]
    [InlineData("你這個瘋子", "*****")]
    [InlineData("妳這狐狸精", "*****")]
    [InlineData("你這個臭流氓", "******")]
    [InlineData("你真不要臉", "*****")]
    [InlineData("你這個不要臉的東西", "*******東西")]
    [InlineData("禽獸不如", "****")]
    [InlineData("死gay", "****")]
    [InlineData("丈你媽客兄", "*****")]
    [InlineData("衣冠禽獸", "****")]
    [InlineData("想約砲嗎", "想**嗎")]
    [InlineData("他是爛咖", "他是**")]
    [InlineData("她就是母貓", "她就是**")]
    [InlineData("妳根本是一隻母貓", "妳根本是一隻**")]
    [InlineData("你這隻小母貓", "你這隻***")]
    [InlineData("她真的像母狗", "她真的像**")]
    [InlineData("母狗閉嘴", "**閉嘴")]
    // 第三人稱＋「那隻」可以是他家養的狗，沒有其他證據時不遮
    [InlineData("他老婆那隻母狗", "他老婆那隻母狗")]
    [InlineData("我那隻母貓很黏人", "我那隻母貓很黏人")]
    [InlineData("你這隻母狗。我的貓明天要結紮", "你這隻**。我的貓明天要結紮")]
    [InlineData("那隻母狗懷孕了", "那隻母狗懷孕了")]
    [InlineData("母狗！", "**！")]
    [InlineData("你這隻母狗.我去看獸醫", "你這隻**.我去看獸醫")]
    [InlineData("我要好好幹你娘", "我要好好***")]
    [InlineData("沒人幹你娘", "沒人***")]
    [InlineData("那個賤名媛", "那個*名媛")]
    [InlineData("老師罵女學生母狗", "老師罵女學生**")]
    [InlineData("一臉母狗樣", "一臉**樣")]
    [InlineData("標準公狗", "標準**")]
    [InlineData("他把她當性奴", "他把她當**")]
    [InlineData("欠操", "**")]
    [InlineData("妳就是欠人操", "妳就是***")]
    [InlineData("主人的母狗", "主人的**")]
    [InlineData("你這隻母狗，公狗", "你這隻**，**")]
    [InlineData("母狗，母狗", "**，**")]
    [InlineData("王小明是可恥的母狗", "王小明是可恥的**")]
    [InlineData("幹你娘的車", "***的車")]
    [InlineData("幹你娘的確很漂亮", "***的確很漂亮")]
    [InlineData("你說shit幹嘛", "你說****幹嘛")]
    [InlineData("專用公狗", "****")]
    [InlineData("她是母畜", "她是**")]
    [InlineData("妳這隻母貓", "妳這隻**")]
    [InlineData("來當我的母貓", "來*****")]
    [InlineData("臭女表子", "****")]
    [InlineData("臭機8", "***")]
    [InlineData("最雞8了", "***了")]
    [InlineData("干你涼", "***")]
    [InlineData("ㄍㄋㄋ", "***")]
    [InlineData("fuck you", "**** you")]
    // 在詞中間插入「你媽的」
    [InlineData("靠你媽的北", "*****")]
    [InlineData("性你媽的交", "*****")]
    [InlineData("去你媽的死", "*****")]
    [InlineData("吃你娘的屎啦", "*****啦")]
    [InlineData("你這垃你媽的圾", "你這*****")]
    [InlineData("白他媽痴", "****")]
    public void Replace_MixedSentence_MasksExactlyTheProfaneSpan(string text, string expected)
    {
        // Act
        var masked = ChineseProfanity.Replace(text, '*');

        // Assert
        Assert.Equal(expected, masked);
    }

    [Theory]
    // 有歧義的用語：嚴格模式遮，寬鬆模式放過
    // 這一句同時是 README 的範例
    [InlineData("母狗趴下", "**趴下", "母狗趴下")]
    [InlineData("我買的是母貓", "我買的是**", "我買的是母貓")]
    [InlineData("母貓很黏人", "**很黏人", "母貓很黏人")]
    [InlineData("請問你想選哪種，母貓？", "請問你想選哪種，**？", "請問你想選哪種，母貓？")]
    [InlineData("乖母貓", "乖**", "乖母貓")]
    [InlineData("你這隻母狗，公狗", "你這隻**，**", "你這隻**，公狗")]
    [InlineData("公狗上司利用職權", "**上司利用職權", "公狗上司利用職權")]
    [InlineData("這件事誰來幹", "這件事誰來*", "這件事誰來幹")]
    [InlineData("榴槤賤得像不用錢", "榴槤*得像不用錢", "榴槤賤得像不用錢")]
    // 明確的髒話與明確的一般用法：兩種模式相同
    [InlineData("幹，好煩", "*，好煩", "*，好煩")]
    [InlineData("幹你娘", "***", "***")]
    [InlineData("你這個賤人", "你這個**", "你這個**")]
    [InlineData("你這隻母狗", "你這隻**", "你這隻**")]
    [InlineData("母狗！", "**！", "**！")]
    [InlineData("我家母狗剛結紮", "我家母狗剛結紮", "我家母狗剛結紮")]
    [InlineData("我家母貓很黏人", "我家母貓很黏人", "我家母貓很黏人")]
    [InlineData("幹部開會", "幹部開會", "幹部開會")]
    public void Replace_AmbiguousWord_FollowsTheMode(string text, string strict, string lenient)
    {
        // Act
        var maskedStrict = ChineseProfanity.Replace(text, '*', ChineseProfanityMode.Strict);
        var maskedLenient = ChineseProfanity.Replace(text, '*', ChineseProfanityMode.Lenient);

        // Assert
        Assert.Equal(strict, maskedStrict);
        Assert.Equal(lenient, maskedLenient);
        Assert.Equal(strict, ChineseProfanity.Replace(text, '*'));
        Assert.Equal(strict != text, ChineseProfanity.Contains(text, ChineseProfanityMode.Strict));
        Assert.Equal(lenient != text, ChineseProfanity.Contains(text, ChineseProfanityMode.Lenient));
    }

    [Fact]
    public void Contains_UndefinedMode_Throws()
    {
        // Arrange
        var mode = (ChineseProfanityMode)2;

        // Act
        Action act = () => ChineseProfanity.Contains("文字", mode);

        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(act);
    }
}
