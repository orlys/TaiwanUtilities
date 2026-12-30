using Site.Builder.Api;

namespace Site.Builder.UnitTests.Api;

public sealed class XmlDocsTests
{
    [Fact]
    public void Get_ForFind_ReturnsSummary()
    {
        // Arrange
        var xml = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TaiwanUtilities.xml"));
        var docs = XmlDocs.Load(xml);

        // Act
        var doc = docs.Get("M:TaiwanUtilities.ZipCode.Find(System.String)");

        // Assert
        Assert.False(string.IsNullOrWhiteSpace(doc?.Summary));
    }

    [Fact]
    public void Load_WithSeeCref_ConvertsToApiLink()
    {
        // Arrange
        var xml = WrapMembers("<member name=\"T:A\"><summary>見 <see cref=\"T:TaiwanUtilities.ZipCode\"/> 與 <see langword=\"null\"/></summary></member>");

        // Act
        var summary = XmlDocs.Load(xml).Get("T:A")?.Summary;

        // Assert
        Assert.Equal("見 [ZipCode](/api/zip-code) 與 `null`", summary);
    }

    [Fact]
    public void Load_WithSeeCrefToOtherType_ConvertsToInlineCode()
    {
        // Arrange
        var xml = WrapMembers("<member name=\"T:A\"><summary><see cref=\"T:System.String\"/></summary></member>");

        // Act
        var summary = XmlDocs.Load(xml).Get("T:A")?.Summary;

        // Assert
        Assert.Equal("`String`", summary);
    }

    [Fact]
    public void Load_WithParamrefAndCode_ConvertsToInlineCode()
    {
        // Arrange
        var xml = WrapMembers(
            "<member name=\"M:A.B(System.String)\">"
            + "<summary>傳入 <paramref name=\"input\"/>，型別 <typeparamref name=\"T\"/>，如 <c>x + 1</c>。</summary>"
            + "<remarks><para>第一段</para><para>第二段</para><code>\n    var a = 1;\n    var b = 2;\n</code></remarks>"
            + "<param name=\"input\">輸入</param>"
            + "<returns>結果</returns>"
            + "<exception cref=\"T:System.ArgumentException\">無效</exception>"
            + "</member>");

        // Act
        var doc = XmlDocs.Load(xml).Get("M:A.B(System.String)");

        // Assert
        Assert.NotNull(doc);
        Assert.Equal("傳入 `input`，型別 `T`，如 `x + 1`。", doc.Summary);
        Assert.Equal("第一段\n\n第二段\n\n```csharp\nvar a = 1;\nvar b = 2;\n```", doc.Remarks);
        Assert.Equal("結果", doc.Returns);
        Assert.Equal(("input", "輸入"), Assert.Single(doc.Parameters));
        Assert.Equal(("ArgumentException", "無效"), Assert.Single(doc.Exceptions));
    }

    [Fact]
    public void Load_WithLineBreakNextToFullWidthPunctuation_JoinsWithoutSpace()
    {
        // Arrange
        var xml = WrapMembers("<member name=\"T:A\"><summary>\n    內嵌資料從民國 87 年起，\n    CI 每天同步\n    （政府公告）\n    更新 ZipCode\n    資料。\n</summary></member>");

        // Act
        var summary = XmlDocs.Load(xml).Get("T:A")?.Summary;

        // Assert
        Assert.Equal("內嵌資料從民國 87 年起，CI 每天同步（政府公告）更新 ZipCode 資料。", summary);
    }

    [Fact]
    public void Load_WithLineBreakBetweenTwoHanCharacters_KeepsSpace()
    {
        // Arrange
        var xml = WrapMembers("<member name=\"T:A\"><remarks>\n    所有公開方法皆為執行緒安全\n    資料是整個行程共用的\n</remarks></member>");

        // Act
        var remarks = XmlDocs.Load(xml).Get("T:A")?.Remarks;

        // Assert
        Assert.Equal("所有公開方法皆為執行緒安全 資料是整個行程共用的", remarks);
    }

    [Fact]
    public void Load_WithList_ConvertsToBulletList()
    {
        // Arrange
        var xml = WrapMembers(
            "<member name=\"T:A\"><remarks>如下：<list type=\"bullet\">"
            + "<item><description>甲</description></item><item><description>乙</description></item></list></remarks></member>");

        // Act
        var remarks = XmlDocs.Load(xml).Get("T:A")?.Remarks;

        // Assert
        Assert.Equal("如下：\n\n- 甲\n- 乙", remarks);
    }

    [Fact]
    public void Load_WithBareListItems_KeepsItemText()
    {
        // Arrange
        var xml = WrapMembers(
            "<member name=\"T:A\"><remarks>順序：<list type=\"number\">"
            + "<item>GitHub Release（<c>CSV</c>）</item><item>data.gov.tw</item></list></remarks></member>");

        // Act
        var remarks = XmlDocs.Load(xml).Get("T:A")?.Remarks;

        // Assert
        Assert.Equal("順序：\n\n1. GitHub Release（`CSV`）\n2. data.gov.tw", remarks);
    }

    [Fact]
    public void Load_WithInheritdoc_UsesBaseMemberDoc()
    {
        // Arrange
        var baseId = XmlDocId.For(typeof(BaseSample).GetMethod(nameof(BaseSample.Describe))!);
        var childId = XmlDocId.For(typeof(ChildSample).GetMethod(nameof(ChildSample.Describe))!);
        var xml = WrapMembers(
            $"<member name=\"{baseId}\"><summary>基底說明</summary></member>"
            + $"<member name=\"{childId}\"><inheritdoc/></member>");

        // Act
        var summary = XmlDocs.Load(xml, typeof(XmlDocsTests).Assembly).Get(childId)?.Summary;

        // Assert
        Assert.Equal("基底說明", summary);
    }

    [Fact]
    public void Load_WithInheritdocWithoutSource_ReturnsNullSummary()
    {
        // Arrange
        var xml = WrapMembers("<member name=\"M:TaiwanUtilities.ZipCode.ToString\"><inheritdoc/></member>");

        // Act
        var doc = XmlDocs.Load(xml).Get("M:TaiwanUtilities.ZipCode.ToString");

        // Assert
        Assert.Null(doc?.Summary);
    }

    private static string WrapMembers(string members)
    {
        return $"<doc><assembly><name>TaiwanUtilities</name></assembly><members>{members}</members></doc>";
    }

    public abstract class BaseSample
    {
        public abstract string Describe();
    }

    public sealed class ChildSample : BaseSample
    {
        public override string Describe()
        {
            return string.Empty;
        }
    }
}
