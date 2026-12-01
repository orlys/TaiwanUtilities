namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities;

using Xunit;

// 測試用的斷言輔助：把「預期查得到」寫成一個會讓測試失敗的轉型
internal static class ZipCodeResultAssertions
{
    public static ZipCodeFoundResult ShouldBeFound(this ZipCodeResult result)
    {
        return Assert.IsType<ZipCodeFoundResult>(result);
    }

    public static bool IsFound(this ZipCodeResult result)
    {
        return result is ZipCodeFoundResult;
    }
}
