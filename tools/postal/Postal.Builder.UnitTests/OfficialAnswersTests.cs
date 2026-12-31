namespace TaiwanUtilities.Builder.UnitTests;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using TaiwanUtilities;

using Xunit;

// Codegen 會寫 Console，和其他擷取 Console 的測試排在同一組依序跑
[Collection(nameof(Console))]
public sealed class OfficialAnswersTests
{
    private const string City = "高雄市";

    private const string District = "鳳山區";

    private const string Road = "明昌街";

    // rall1 只有明昌街時，表裡這一列的路查不到
    private const string MissingRoadTable = "高雄市\t鳳山區\t明昌路\t全\t830023\t1號\t830023";

    private static PostalRuleData Row(string scope, string zipCode, string road = Road, string? department = null, string? office = null)
    {
        return new PostalRuleData
        {
            ZipCode = zipCode,
            City = City,
            Area = District,
            Road = road,
            Scope = scope,
            Department = department,
            Office = office,
        };
    }

    // 依 Program 的鍵分組、編碼、排好比對順序，同 codegen
    private static (Dictionary<string, List<PostalRuleData>> Groups, Dictionary<PostalRuleData, EncodedRule> Encoded) Rall1(params PostalRuleData[] rows)
    {
        var encoded = new Dictionary<PostalRuleData, EncodedRule>();
        foreach (var row in rows)
        {
            Assert.True(ScopeText.TryParse(row.Scope, out var scope));
            encoded[row] = ScopeRuleEncoder.Encode(scope);
        }

        var groups = rows
            .GroupBy(r => $"{r.City}|{r.Area}|{r.Road}")
            .ToDictionary(g => g.Key, g => g.ToList());
        foreach (var group in groups.Values)
        {
            ScopeRuleEncoder.Order(group, encoded);
        }

        return (groups, encoded);
    }

    private static List<OfficialAnswer> Table(params string[] lines)
    {
        var issues = new List<string>();
        var answers = OfficialAnswers.Parse(string.Join("\n", lines), issues);
        Assert.Empty(issues);
        return answers;
    }

    private static RuleSelfCheck.Probe Door(int number, int subNumber = 0, int lane = 0, int alley = 0, int floor = 0)
    {
        return new RuleSelfCheck.Probe($"{number}號", number, subNumber, lane, 0, alley, 0, floor);
    }

    private static EncodedRule Encode(string scope)
    {
        Assert.True(ScopeText.TryParse(scope, out var parsed));
        return OfficialAnswers.Encode(parsed);
    }

    [Fact]
    public void Parse_TableRow_ReadsEveryColumnAndSkipsComments()
    {
        // Arrange
        var text = "# 來源\n\n高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號、3巷5號、27之1號、99號1樓\t830024/830023\n";
        var issues = new List<string>();

        // Act
        var answers = OfficialAnswers.Parse(text, issues);

        // Assert
        Assert.Empty(issues);
        var answer = Assert.Single(answers);
        Assert.Equal(3, answer.Line);
        Assert.Equal((City, District, Road, "單65號以下", "830023"), (answer.City, answer.District, answer.Road, answer.Scope, answer.ZipCode));
        Assert.Equal(
            new[] { (1, 0, 0, 0), (5, 0, 3, 0), (27, 1, 0, 0), (99, 0, 0, 1) },
            answer.Doors.Select(d => (d.Number, d.SubNumber, d.Lane, d.Floor)));
        Assert.Equal(new[] { "830023", "830024" }, answer.Rall1ZipCodes);
    }

    [Fact]
    public void Parse_CheckedDoorInAnAlley_ReadsTheLaneAndTheAlley()
    {
        // Act
        var answer = Assert.Single(Table("桃園市\t平鎮區\t新富一街\t23巷全\t324003\t23巷5弄1號\t324003"));

        // Assert
        var door = Assert.Single(answer.Doors);
        Assert.Equal((23, 5, 1), (door.Lane, door.Alley, door.Number));
    }

    [Theory]
    [InlineData("高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號", "7 欄")]
    [InlineData("高雄市\t鳳山區\t明昌街\t單65號以下\t83002\t1號\t830023", "不是 6 碼數字")]
    [InlineData("高雄市\t鳳山區\t明昌街\t單65號以下\t-\t1號\t830023", "不是 6 碼數字")]
    [InlineData("高雄市\t鳳山區\t明昌街\t單65號以下\t830024\t1號\t830023", "不在 rall1 候選郵遞區號 830023 裡")]
    [InlineData("高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號\t-", "要是以 / 分隔的 6 碼數字")]
    [InlineData("高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t一號\t830023", "看不懂查過的門牌")]
    [InlineData("高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t、\t830023", "沒有查過的門牌")]
    [InlineData("高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號\t830023,830024", "rall1 候選郵遞區號")]
    public void Parse_MalformedRow_ReportsTheLineAndSkipsIt(string line, string expected)
    {
        // Arrange
        var issues = new List<string>();

        // Act
        var answers = OfficialAnswers.Parse("# 來源\n" + line, issues);

        // Assert
        var issue = Assert.Single(issues);
        Assert.StartsWith("第 2 行", issue, StringComparison.Ordinal);
        Assert.Contains(expected, issue, StringComparison.Ordinal);
        Assert.Empty(answers);
    }

    [Fact]
    public void Validate_AnswerConsistentWithRall1_HasNoIssues()
    {
        // Arrange
        var (groups, encoded) = Rall1(Row("全", "830023"), Row("全", "830024"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號、51號、65號\t830023/830024");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.Empty(issues);
    }

    [Fact]
    public void Validate_RoadMissingFromRall1_ReportsIt()
    {
        // Arrange
        var (groups, encoded) = Rall1(Row("全", "830023"));
        var answers = Table("高雄市\t鳳山區\t明昌路\t全\t830023\t1號\t830023");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.Contains("rall1 沒有這條路", Assert.Single(issues), StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_ScopeOutsideTheSCOOPGrammar_ReportsIt()
    {
        // Arrange
        var (groups, encoded) = Rall1(Row("全", "830023"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t單號全部\t830023\t1號\t830023");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.Contains("SCOOP 文法", Assert.Single(issues), StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_CheckedDoorOutsideTheScope_ReportsTheDoor()
    {
        // Arrange
        var (groups, encoded) = Rall1(Row("全", "830023"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號、2號、67號\t830023");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.Equal(2, issues.Count);
        Assert.Contains("2號 不在範圍內", issues[0], StringComparison.Ordinal);
        Assert.Contains("67號 不在範圍內", issues[1], StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_SameScopeTwiceOnOneRoad_ReportsTheSecond()
    {
        // Arrange
        var (groups, encoded) = Rall1(Row("全", "830023"));
        var answers = Table(
            "高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號\t830023",
            "高雄市\t鳳山區\t明昌街\t單 65號以下\t830023\t3號\t830023");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.All(issues, i => Assert.StartsWith("第 2 行", i, StringComparison.Ordinal));
        Assert.Contains(issues, i => i.Contains("已經有這個範圍", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_OverlappingRowsOnOneRoad_ReportsTheLaterRow()
    {
        // Arrange
        // 執行期採用表裡先出現的列，重疊時誰先誰後就決定了答案
        var (groups, encoded) = Rall1(Row("全", "830023"));
        var answers = Table(
            "高雄市\t鳳山區\t明昌街\t單1號至9號\t830023\t1號\t830023",
            "高雄市\t鳳山區\t明昌街\t連5號至6號\t830023\t6號\t830023");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        var issue = Assert.Single(issues);
        Assert.StartsWith("第 2 行", issue, StringComparison.Ordinal);
        Assert.Contains("和第 1 行「單1號至9號」的範圍重疊", issue, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_OddEvenAndLaneRowsOnOneRoad_DoNotOverlap()
    {
        // Arrange
        var (groups, encoded) = Rall1(Row("全", "830023"), Row("全", "830024"));
        var answers = Table(
            "高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號\t830023/830024",
            "高雄市\t鳳山區\t明昌街\t雙32號以下\t830023\t2號\t830023/830024",
            "高雄市\t鳳山區\t明昌街\t單67號以上\t830024\t67號\t830023/830024",
            "高雄市\t鳳山區\t明昌街\t5巷全\t830024\t5巷1號\t830023/830024",
            "高雄市\t鳳山區\t明昌街\t20巷全\t830024\t20巷1號\t830023/830024");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.Empty(issues);
    }

    [Fact]
    public void Validate_EveryLaneRowBesideDoorRows_HasNoIssues()
    {
        // Arrange
        // 門牌列只收路上的門牌，「各巷全」只收巷裡的門牌，兩者不重疊；rall1 路上的兩列「全」就是表要蓋掉的平手
        var (groups, encoded) = Rall1(Row("全", "830023"), Row("全", "830024"));
        var answers = Table(
            "高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號\t830023/830024",
            "高雄市\t鳳山區\t明昌街\t單67號以上\t830024\t67號\t830023/830024",
            "高雄市\t鳳山區\t明昌街\t雙32號以下\t830023\t2號\t830023/830024",
            "高雄市\t鳳山區\t明昌街\t雙34號以上\t830024\t34號\t830023/830024",
            "高雄市\t鳳山區\t明昌街\t各巷全\t830024\t5巷1號、20巷1號、70巷1號、81巷1號\t830023/830024");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.Empty(issues);
    }

    [Fact]
    public void Validate_EveryLaneRowAndALaneRow_ReportsTheOverlap()
    {
        // Arrange
        var (groups, encoded) = Rall1(Row("全", "830023"), Row("全", "830024"));
        var answers = Table(
            "高雄市\t鳳山區\t明昌街\t各巷全\t830024\t20巷1號\t830023/830024",
            "高雄市\t鳳山區\t明昌街\t5巷全\t830024\t5巷1號\t830023/830024");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.Contains("和第 1 行「各巷全」的範圍重疊", Assert.Single(issues), StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_Rall1ListsALaneTheEveryLaneRowWouldOverride_ReportsIt()
    {
        // Arrange
        // rall1 改版另列沒查過的 33巷：查過的巷候選不變，要靠這項檢查擋下
        var (groups, encoded) = Rall1(Row("全", "830023"), Row("全", "830024"), Row("33巷全", "830099"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t各巷全\t830024\t20巷1號\t830023/830024");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.Contains("會蓋掉 rall1 較窄的「33巷全」830099", Assert.Single(issues), StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_Rall1RoadRangeReachingIntoTheLanes_ReportsTheFirstLaneItCovers()
    {
        // Arrange
        // 路上的門牌範圍也收範圍裡的巷（40巷 只在端點上勉強符合，41巷 單雙號不合）
        var (groups, encoded) = Rall1(Row("全", "830023"), Row("全", "830024"), Row("雙  40號至  60號", "830099"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t各巷全\t830024\t20巷1號、70巷1號\t830023/830024");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.Contains("會蓋掉 rall1 較窄的「雙  40號至  60號」830099 的 42巷1號", Assert.Single(issues), StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_Rall1ChangesAtTheCheckedLanes_AsksToRecheckTheEveryLaneRow()
    {
        // Arrange
        // rall1 改版後整條路只剩 830023：查過的巷的前提變了
        var (groups, encoded) = Rall1(Row("全", "830023"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t各巷全\t830024\t5巷1號、20巷1號\t830023/830024");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        var issue = Assert.Single(issues);
        Assert.Contains("從 830023/830024 變成 830023", issue, StringComparison.Ordinal);
        Assert.Contains("官方答案要重新查證", issue, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_NarrowerRall1RowWithAnotherZipCodeInsideTheScope_ReportsIt()
    {
        // Arrange
        // 官方答案先比，範圍裡 rall1 另列的 51號 會被蓋掉
        var (groups, encoded) = Rall1(Row("全", "830023"), Row("  51號", "830099"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號\t830023");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.Contains("會蓋掉 rall1 較窄的「51號」830099 的 51號", Assert.Single(issues), StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_SubNumbersOfASingleDoorListedInRall1_AreNotShadowed()
    {
        // Arrange
        // 「151號」只收 151號，rall1 的「151附號」仍由 rall1 決定
        var (groups, encoded) = Rall1(Row(" 151號", "251301"), Row(" 151號", "251025"), Row(" 151附號", "251025"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t151號\t251301\t151號\t251025/251301");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.Empty(issues);
    }

    [Fact]
    public void Validate_BulkRecipientRowGoneFromRall1_AsksToRecheckTheOfficialAnswer()
    {
        // Arrange
        // 查詢時 96號 有兩個大宗收件單位，rall1 改版後只剩 104218：104418 可能已經停用
        var (groups, encoded) = Rall1(Row("全", "104218"), Row("  96號", "104218"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t96號\t104418\t96號\t104218/104418");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        var issue = Assert.Single(issues);
        Assert.Contains("從 104218/104418 變成 104218", issue, StringComparison.Ordinal);
        Assert.Contains("官方答案要重新查證", issue, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_Rall1RangeOfTheSameWidthChangesZipCode_AsksToRecheckTheOfficialAnswer()
    {
        // Arrange
        // 郵局改用和表一樣的範圍與新的郵遞區號，同一個 SCOOP 不算蓋掉，只有候選會變
        var (groups, encoded) = Rall1(Row("全", "830023"), Row("全", "830024"), Row("單  65號以下", "830099"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號、65號\t830023/830024");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        var issue = Assert.Single(issues);
        Assert.Contains("從 830023/830024 變成 830023/830024/830099", issue, StringComparison.Ordinal);
        Assert.Contains("官方答案要重新查證", issue, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_CheckedDoorWhereRall1DoesNotGiveTheAnswer_ReportsTheDoor()
    {
        // Arrange
        // 1號 的候選有 830002，99號 只有「全」的 830001：候選合起來雖然有 830002，99號 不能給 830002
        var (groups, encoded) = Rall1(Row("全", "830001"), Row("單   1號至  49號", "830002"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t單1號至99號\t830002\t1號、99號\t830001/830002");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        var issue = Assert.Single(issues);
        Assert.Contains("rall1 在 99號、", issue, StringComparison.Ordinal);
        Assert.Contains("上沒有給 830002", issue, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_RangeReachingDoorsWhereRall1DoesNotGiveTheAnswer_ReportsThemEvenIfUnchecked()
    {
        // Arrange
        // 只查了 1號，範圍卻收到「單 1號至 49號」以外、rall1 只給 830001 的 51號 起
        var (groups, encoded) = Rall1(Row("全", "830001"), Row("單   1號至  49號", "830002"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t單1號至99號\t830002\t1號\t830001/830002");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.Contains("rall1 在 51號、53號、", Assert.Single(issues), StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_RangeWhereRall1GivesTheAnswerAtEveryDoor_HasNoIssues()
    {
        // Arrange
        // 範圍裡每個門牌都在「全」830001 和同一個範圍的 830002 之間平手，選哪個都是 rall1 給的
        var (groups, encoded) = Rall1(Row("全", "830001"), Row("單   1號至  99號", "830002"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t單1號至99號\t830001\t1號\t830001/830002");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.Empty(issues);
    }

    [Fact]
    public void Validate_RangeReachingPastARall1EndAtASubNumber_ReportsTheNextSubNumber()
    {
        // Arrange
        // 「單 1號至 49之 3號」到 49之3號 為止，49之4號 只有「全」的 830001；主號 49號 還在那一列裡，看不出這個分界
        var (groups, encoded) = Rall1(Row("全", "830001"), Row("單   1號至  49之   3號", "830002"), Row("單  51號至  99號", "830002"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t單1號至99號\t830002\t1號\t830001/830002");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.Contains("rall1 在 49之4號 上沒有給 830002", Assert.Single(issues), StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_OpenEndedRangePastTheLastRall1Number_ReportsTheDoorsBeyond()
    {
        // Arrange
        // rall1 的 830002 到 99號 為止，「單51號以上」卻一路收下去：查到 rall1 寫到的最大號碼再加 2，101號 只有「全」的 830001
        var (groups, encoded) = Rall1(Row("全", "830001"), Row("單  51號至  99號", "830002"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t單51號以上\t830002\t51號\t830001/830002");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.Contains("rall1 在 101號 上沒有給 830002", Assert.Single(issues), StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_EveryLaneRowOverLanesWhereRall1DoesNotGiveTheAnswer_ReportsTheLanes()
    {
        // Arrange
        // 「單 1號以上」只收單號的巷，雙號的巷只有「全」的 830001
        var (groups, encoded) = Rall1(Row("全", "830001"), Row("單   1號以上", "830002"));
        var answers = Table($"高雄市\t鳳山區\t明昌街\t{OfficialAnswers.EveryLane}\t830002\t3巷1號\t830001/830002");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.Contains("2巷1號、", Assert.Single(issues), StringComparison.Ordinal);
    }

    [Fact]
    public void Encode_SingleDoor_CoversOnlyThatDoor()
    {
        // Act
        var rule = Encode("96號");

        // Assert
        Assert.True(OfficialAnswers.Covers(rule, Door(96)));
        Assert.False(OfficialAnswers.Covers(rule, Door(96, 1)));
        Assert.False(OfficialAnswers.Covers(rule, Door(1, lane: 96)));
    }

    [Fact]
    public void Encode_DoorRange_LeavesTheLanesInsideToRall1()
    {
        // Act
        var range = Encode("單65號以下");

        // Assert
        Assert.True(OfficialAnswers.Covers(range, Door(5)));
        Assert.True(OfficialAnswers.Covers(range, Door(21, 1)));
        Assert.False(OfficialAnswers.Covers(range, Door(1, lane: 5)));
        Assert.False(OfficialAnswers.Covers(range, Door(1, lane: 5, alley: 3)));
    }

    [Theory]
    [InlineData("全")]
    [InlineData("單全")]
    [InlineData("5巷全")]
    public void Encode_Whole_CoversWhatTheSameRall1ScopeCovers(string scope)
    {
        // Arrange
        Assert.True(ScopeText.TryParse(scope, out var parsed));
        var rall1 = ScopeRuleEncoder.Encode(parsed);
        var probes = new[]
        {
            Door(1), Door(2), Door(1, lane: 5), Door(2, lane: 5), Door(1, lane: 5, alley: 3), Door(1, lane: 6, alley: 3),
            Door(1, alley: 3), Door(1, lane: 5, alley: 4), Door(7, 1, lane: 5, alley: 3),
        };

        // Act
        var rule = Encode(scope);

        // Assert
        Assert.All(probes, p => Assert.Equal(OfficialAnswers.Covers(rall1, p), OfficialAnswers.Covers(rule, p)));
        // 收到這一層之下的巷弄
        Assert.Contains(probes, p => OfficialAnswers.Covers(rule, p) && ((p.Lane != rule.LaneStart.GetValueOrDefault()) || (p.Alley != rule.AlleyStart.GetValueOrDefault())));
    }

    [Fact]
    public void TryEncode_EveryLane_CoversEveryLaneAndItsAlleysButNotTheRoad()
    {
        // Act
        Assert.True(OfficialAnswers.TryEncode("各巷全", out var rule));

        // Assert
        Assert.True(OfficialAnswers.Covers(rule, Door(1, lane: 10)));
        Assert.True(OfficialAnswers.Covers(rule, Door(1, lane: 20, alley: 3)));
        Assert.True(OfficialAnswers.Covers(rule, new RuleSelfCheck.Probe("5之1巷1號", 1, 0, 5, 1, 0, 0, 0)));
        Assert.False(OfficialAnswers.Covers(rule, Door(151)));
        Assert.False(OfficialAnswers.Covers(rule, Door(1, alley: 3)));
    }

    [Fact]
    public void TryEncode_TextOutsideTheSCOOPGrammar_ReturnsFalse()
    {
        // Act
        var encoded = OfficialAnswers.TryEncode("每條巷", out var rule);

        // Assert
        Assert.False(encoded);
        Assert.Null(rule);
    }

    [Fact]
    public void Covers_FloorRowAndDoorWithoutFloor_CoversTheGroundFloorOnly()
    {
        // Act
        var rule = Encode("99號1樓");

        // Assert
        Assert.True(OfficialAnswers.Covers(rule, Door(99)));
        Assert.True(OfficialAnswers.Covers(rule, Door(99, floor: 1)));
        Assert.False(OfficialAnswers.Covers(rule, Door(99, floor: 2)));
    }

    [Fact]
    public void ToRules_ZipCodeAlsoInRall1_TakesDepartmentAndOfficeFromTheRowWithTheSameScope()
    {
        // Arrange
        var (groups, _) = Rall1(
            Row("全", "104418", department: "其他", office: "18區"),
            Row("  96號", "104418", department: "嘉新", office: "中山投遞股"),
            Row("  96號", "104218", department: "雙連郵局", office: "中山投遞股"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t96號\t104418\t96號\t104218/104418");

        // Act
        var rules = OfficialAnswers.ToRules(answers, groups);

        // Assert
        var (row, _) = Assert.Single(rules[$"{City}|{District}|{Road}"]);
        Assert.Equal(("104418", "嘉新", "中山投遞股"), (row.ZipCode, row.Department, row.Office));
    }

    [Fact]
    public void ToRules_ZipCodeFromAnOverlappingRange_TakesDepartmentAndOfficeFromThatRange()
    {
        // Arrange
        // 長壽路的形狀：41號至 49號 的答案是重疊的「單 33號以上」的郵遞區號，不是較窄的捷市堡
        var (groups, _) = Rall1(
            Row("單  29號至  49號", "414609", department: "捷市堡", office: "外09區"),
            Row("單  33號以上", "414012", office: "外12區"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t單41號至49號\t414012\t41號\t414012/414609");

        // Act
        var rules = OfficialAnswers.ToRules(answers, groups);

        // Assert
        var (row, _) = Assert.Single(rules[$"{City}|{District}|{Road}"]);
        Assert.Equal(("414012", null, "外12區"), (row.ZipCode, row.Department, row.Office));
    }

    [Fact]
    public void Validate_AnswerFromAnOverlappingRange_IsAmongTheRall1Candidates()
    {
        // Arrange
        // rall1 給 41號 兩個郵遞區號：較窄的捷市堡會被查到，重疊的「單 33號以上」也收下它
        var (groups, encoded) = Rall1(Row("單  29號至  49號", "414609"), Row("單  33號以上", "414012"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t單41號至49號\t414012\t41號、49號\t414012/414609");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.Empty(issues);
    }

    [Fact]
    public void FindRedundant_Rall1AlreadyGivesTheAnswerAtEveryCheckedDoor_ReportsTheRow()
    {
        // Arrange
        var (groups, encoded) = Rall1(Row("單  65號以下", "830023"), Row("單  67號以上", "830024"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號、65號\t830023");

        // Act
        var redundant = OfficialAnswers.FindRedundant(answers, groups, encoded);

        // Assert
        Assert.Single(redundant);
    }

    [Fact]
    public void FindRedundant_Rall1GivesAnotherZipCodeAtACheckedDoor_KeepsTheRow()
    {
        // Arrange
        var (groups, encoded) = Rall1(Row("單  51號以下", "830023"), Row("單  53號以上", "830024"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號、65號\t830023/830024");

        // Act
        var redundant = OfficialAnswers.FindRedundant(answers, groups, encoded);

        // Assert
        Assert.Empty(redundant);
    }

    [Fact]
    public void FindRedundant_Rall1AnswerIsOneOfTwoRowsWithTheSameScope_KeepsTheRow()
    {
        // Arrange
        // 同一個 SCOOP 兩個郵遞區號時排在前面的只是比對順序，不算 rall1 給的答案
        var (groups, encoded) = Rall1(Row("全", "830023"), Row("全", "830024"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號\t830023/830024");

        // Act
        var redundant = OfficialAnswers.FindRedundant(answers, groups, encoded);

        // Assert
        Assert.Empty(redundant);
    }

    [Fact]
    public void ReadEmbedded_ShippedTable_NamesItsSourceAndParsesWithoutIssues()
    {
        // Arrange
        var issues = new List<string>();

        // Act
        var text = OfficialAnswers.ReadEmbedded();
        var answers = OfficialAnswers.Parse(text, issues);

        // Assert
        Assert.Contains("https://www.post.gov.tw/post/internet/Postal/index.jsp?ID=208", text, StringComparison.Ordinal);
        Assert.Empty(issues);
        Assert.Equal(answers.Count, answers.Select(a => (OfficialAnswers.Key(a), a.Scope)).Distinct().Count());
    }

    [Fact]
    public void Report_UnderGitHubActions_AddsAnAnnotationAndAStepSummaryLine()
    {
        // Arrange
        var output = new StringWriter();
        var summaryPath = Path.Combine(Path.GetTempPath(), $"summary.{Guid.NewGuid():N}.md");

        // Act
        Program.Report("warning", "第 5 行可以刪掉 100%", output, "true", summaryPath);

        // Assert
        Assert.Contains("⚠ 第 5 行可以刪掉 100%", output.ToString(), StringComparison.Ordinal);
        Assert.Contains("::warning::第 5 行可以刪掉 100%25", output.ToString(), StringComparison.Ordinal);
        Assert.Equal("- warning：第 5 行可以刪掉 100%\n", File.ReadAllText(summaryPath));
        // 摘要檔不能以 BOM 開頭，否則第一行不是清單項目
        Assert.NotEqual(0xEF, File.ReadAllBytes(summaryPath)[0]);
        File.Delete(summaryPath);
    }

    [Fact]
    public void Report_OutsideGitHubActions_OnlyPrintsTheMessage()
    {
        // Arrange
        var output = new StringWriter();
        var summaryPath = Path.Combine(Path.GetTempPath(), $"summary.{Guid.NewGuid():N}.md");

        // Act
        Program.Report("error", "第 5 行候選變了", output, null, summaryPath);

        // Assert
        Assert.Equal($"  第 5 行候選變了{Environment.NewLine}", output.ToString());
        Assert.False(File.Exists(summaryPath));
    }

    [Fact]
    public void Codegen_CalledWithoutTheActionsValues_WritesNothingToTheStepSummaryEvenUnderActions()
    {
        // Arrange
        // 模擬在 GitHub Actions 裡跑測試：環境變數指向摘要檔，Codegen 只看參數，不看環境變數
        var summaryPath = Path.Combine(Path.GetTempPath(), $"summary.{Guid.NewGuid():N}.md");
        var outputPath = Path.Combine(Path.GetTempPath(), $"PostalData.{Guid.NewGuid():N}.g.cs");
        var actions = Environment.GetEnvironmentVariable("GITHUB_ACTIONS");
        var summary = Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY");
        var console = Console.Out;
        Environment.SetEnvironmentVariable("GITHUB_ACTIONS", "true");
        Environment.SetEnvironmentVariable("GITHUB_STEP_SUMMARY", summaryPath);
        Console.SetOut(new StringWriter());

        // Act
        int exitCode;
        try
        {
            exitCode = Program.Codegen(new List<PostalRuleData> { Row("全", "830023") }, "rall1.dbf", outputPath, MissingRoadTable, null, null);
        }
        finally
        {
            Console.SetOut(console);
            Environment.SetEnvironmentVariable("GITHUB_ACTIONS", actions);
            Environment.SetEnvironmentVariable("GITHUB_STEP_SUMMARY", summary);
        }

        // Assert
        Assert.Equal(1, exitCode);
        Assert.False(File.Exists(summaryPath));
    }

    [Fact]
    public void Codegen_UnderActions_WritesEachTableIssueToTheStepSummaryWithoutABom()
    {
        // Arrange
        var summaryPath = Path.Combine(Path.GetTempPath(), $"summary.{Guid.NewGuid():N}.md");
        var outputPath = Path.Combine(Path.GetTempPath(), $"PostalData.{Guid.NewGuid():N}.g.cs");
        var console = Console.Out;
        Console.SetOut(new StringWriter());

        // Act
        try
        {
            Program.Codegen(new List<PostalRuleData> { Row("全", "830023") }, "rall1.dbf", outputPath, MissingRoadTable, "true", summaryPath);
        }
        finally
        {
            Console.SetOut(console);
        }

        // Assert
        var bytes = File.ReadAllBytes(summaryPath);
        var lines = File.ReadAllLines(summaryPath);
        File.Delete(summaryPath);
        Assert.NotEqual(0xEF, bytes[0]);
        Assert.All(lines, l => Assert.StartsWith("- error：官方答案表：", l, StringComparison.Ordinal));
    }

    [Fact]
    public void Codegen_OfficialAnswerRoadMissingFromRall1_RefusesToWriteTheOutputAndNamesTheTable()
    {
        // Arrange
        var row = Row("全", "830023");
        var outputPath = Path.Combine(Path.GetTempPath(), $"PostalData.{Guid.NewGuid():N}.g.cs");
        var console = Console.Out;
        var captured = new StringWriter();
        Console.SetOut(captured);

        // Act
        int exitCode;
        try
        {
            exitCode = Program.Codegen(new List<PostalRuleData> { row }, "rall1.dbf", outputPath, MissingRoadTable, null, null);
        }
        finally
        {
            Console.SetOut(console);
        }

        // Assert
        Assert.Equal(1, exitCode);
        Assert.False(File.Exists(outputPath));
        Assert.Contains("官方答案表（OfficialAnswers.tsv）", captured.ToString(), StringComparison.Ordinal);
        Assert.Contains("rall1 沒有這條路", captured.ToString(), StringComparison.Ordinal);
    }
}
