namespace TaiwanUtilities.Builder.UnitTests;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using TaiwanUtilities;

using Xunit;

public sealed class OfficialAnswersTests
{
    private const string City = "高雄市";

    private const string District = "鳳山區";

    private const string Road = "明昌街";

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

    private static RuleSelfCheck.Probe Door(int number, int subNumber = 0)
    {
        return new RuleSelfCheck.Probe($"{number}號", number, subNumber, 0, 0, 0, 0, 0);
    }

    [Fact]
    public void Parse_TableRow_ReadsEveryColumnAndSkipsComments()
    {
        // Arrange
        var text = "# 來源\n\n高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號、3巷5號、27之1號、99號1樓\n";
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
    }

    [Fact]
    public void Parse_DashForZipCode_MeansTheOfficialLookupHasNoThreePlusThree()
    {
        // Act
        var answer = Assert.Single(Table("桃園市\t平鎮區\t新富一街\t單21號至29號\t-\t21號"));

        // Assert
        Assert.Null(answer.ZipCode);
    }

    [Theory]
    [InlineData("高雄市\t鳳山區\t明昌街\t單65號以下\t830023", "6 欄")]
    [InlineData("高雄市\t鳳山區\t明昌街\t單65號以下\t83002\t1號", "不是 6 碼數字")]
    [InlineData("高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t一號", "看不懂查過的門牌")]
    [InlineData("高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t、", "沒有查過的門牌")]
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
        var answers = Table("高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號、51號、65號");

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
        var answers = Table("高雄市\t鳳山區\t明昌路\t全\t830023\t1號");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.Contains("rall1 沒有這條路", Assert.Single(issues), StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_ZipCodeOfAnotherDistrict_ReportsIt()
    {
        // Arrange
        var (groups, encoded) = Rall1(Row("全", "830023"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t全\t831023\t1號");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.Contains("前 3 碼", Assert.Single(issues), StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_ZipCodeWithTheDistrictsOtherPrefix_IsAccepted()
    {
        // Arrange
        // 一個行政區可以有幾個前 3 碼（新北市石碇區有 223 和 231），出現在該區任何一條路都算
        var (groups, encoded) = Rall1(Row("全", "830023"), Row("全", "831001", road: "鳳頂路"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t全\t831002\t1號");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.Empty(issues);
    }

    [Fact]
    public void Validate_ScopeOutsideTheSCOOPGrammar_ReportsIt()
    {
        // Arrange
        var (groups, encoded) = Rall1(Row("全", "830023"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t單號全部\t830023\t1號");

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
        var answers = Table("高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號、2號、67號");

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
            "高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號",
            "高雄市\t鳳山區\t明昌街\t單 65號以下\t830024\t3號");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        var issue = Assert.Single(issues);
        Assert.StartsWith("第 2 行", issue, StringComparison.Ordinal);
        Assert.Contains("已經有這個範圍", issue, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_NarrowerRall1RowWithAnotherZipCodeInsideTheScope_ReportsIt()
    {
        // Arrange
        // 官方答案先比，範圍裡 rall1 另列的 51號 會被蓋掉
        var (groups, encoded) = Rall1(Row("全", "830023"), Row("  51號", "830099"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號");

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
        var answers = Table("高雄市\t鳳山區\t明昌街\t151號\t251301\t151號");

        // Act
        var issues = OfficialAnswers.Validate(answers, groups, encoded);

        // Assert
        Assert.DoesNotContain(issues, i => i.Contains("會蓋掉", StringComparison.Ordinal));
    }

    [Fact]
    public void Encode_SingleDoor_CoversOnlyThatDoor()
    {
        // Arrange
        Assert.True(ScopeText.TryParse("96號", out var scope));

        // Act
        var rule = OfficialAnswers.Encode(scope);

        // Assert
        Assert.True(OfficialAnswers.Covers(rule, Door(96)));
        Assert.False(OfficialAnswers.Covers(rule, Door(96, 1)));
    }

    [Fact]
    public void ToRules_DashForZipCode_StoresAnEmptyZipCode()
    {
        // Arrange
        var (groups, _) = Rall1(Row("連 21號至 42號", "324003", road: "新富一街"));
        var answers = Table("高雄市\t鳳山區\t新富一街\t單21號至29號\t-\t21號");

        // Act
        var rules = OfficialAnswers.ToRules(answers, groups);

        // Assert
        var (row, rule) = Assert.Single(rules[$"{City}|{District}|新富一街"]);
        Assert.Equal(string.Empty, row.ZipCode);
        Assert.Null(row.Department);
        Assert.Equal((21, 29), (rule.NumberStart, rule.NumberEnd));
    }

    [Fact]
    public void ToRules_ZipCodeAlsoInRall1_TakesDepartmentAndOfficeFromTheRowWithTheSameScope()
    {
        // Arrange
        var (groups, _) = Rall1(
            Row("全", "104418", department: "其他", office: "18區"),
            Row("  96號", "104418", department: "嘉新", office: "中山投遞股"),
            Row("  96號", "104218", department: "雙連郵局", office: "中山投遞股"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t96號\t104418\t96號");

        // Act
        var rules = OfficialAnswers.ToRules(answers, groups);

        // Assert
        var (row, _) = Assert.Single(rules[$"{City}|{District}|{Road}"]);
        Assert.Equal(("104418", "嘉新", "中山投遞股"), (row.ZipCode, row.Department, row.Office));
    }

    [Fact]
    public void FindRedundant_Rall1AlreadyGivesTheAnswerAtEveryCheckedDoor_ReportsTheRow()
    {
        // Arrange
        var (groups, encoded) = Rall1(Row("單  65號以下", "830023"), Row("單  67號以上", "830024"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號、65號");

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
        var answers = Table("高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號、65號");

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
        var answers = Table("高雄市\t鳳山區\t明昌街\t單65號以下\t830023\t1號");

        // Act
        var redundant = OfficialAnswers.FindRedundant(answers, groups, encoded);

        // Assert
        Assert.Empty(redundant);
    }

    [Fact]
    public void FindRedundant_NoThreePlusThreeAndRall1CoversNothingThere_ReportsTheRow()
    {
        // Arrange
        var (groups, encoded) = Rall1(Row("連  31號至  42號", "324003"));
        var answers = Table("高雄市\t鳳山區\t明昌街\t單21號至29號\t-\t21號、29號");

        // Act
        var redundant = OfficialAnswers.FindRedundant(answers, groups, encoded);

        // Assert
        Assert.Single(redundant);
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
        Assert.Contains("中華郵政全國標準郵遞地址服務平臺", text, StringComparison.Ordinal);
        Assert.Contains("標準郵遞地址轉換", text, StringComparison.Ordinal);
        Assert.Contains("2026-12-30", text, StringComparison.Ordinal);
        Assert.Empty(issues);
        Assert.Equal(answers.Count, answers.Select(a => (OfficialAnswers.Key(a), a.Scope)).Distinct().Count());
    }

    [Fact]
    public void Codegen_OfficialAnswerRoadMissingFromRall1_RefusesToWriteTheOutput()
    {
        // Arrange
        // 只有一條路的 rall1：表裡的路都查不到
        var row = Row("全", "830023");
        var outputPath = Path.Combine(Path.GetTempPath(), $"PostalData.{Guid.NewGuid():N}.g.cs");

        // Act
        var exitCode = Program.Codegen(new List<PostalRuleData> { row }, "rall1.dbf", outputPath);

        // Assert
        Assert.Equal(1, exitCode);
        Assert.False(File.Exists(outputPath));
    }
}
