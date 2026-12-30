using System.Text.RegularExpressions;

namespace Site.Builder;

/// <summary>
/// 網站網址對應：網站路徑（如 <c>/en/zipcode</c>）與輸出檔、副本檔、絕對網址、頁內連結之間的換算。
/// </summary>
internal static class SiteUrls
{
    /// <summary>
    /// 網站根網址（絕對網址）。
    /// </summary>
    public const string BaseUrl = "https://orlys.github.io/TaiwanUtilities";

    /// <summary>
    /// 網站子路徑（頁內連結用的根相對路徑前綴）。
    /// </summary>
    public const string BasePath = "/TaiwanUtilities";

    private static readonly Regex s_sitePathPattern = new(
        @"^/((en|api)/)?([a-z0-9]+(-[a-z0-9]+)*)?\z",
        RegexOptions.CultureInvariant);

    /// <summary>
    /// 取得輸出的 HTML 檔，以 <c>/</c> 分隔、相對於輸出根目錄。
    /// </summary>
    public static string ToOutputFile(string sitePath)
    {
        return ToFile(sitePath, ".html");
    }

    /// <summary>
    /// 取得 Markdown 副本檔，以 <c>/</c> 分隔、相對於輸出根目錄。
    /// </summary>
    public static string ToTwinFile(string sitePath)
    {
        return ToFile(sitePath, ".md");
    }

    /// <summary>
    /// 取得頁面的絕對網址。
    /// </summary>
    public static string ToAbsoluteUrl(string sitePath)
    {
        return BaseUrl + sitePath;
    }

    /// <summary>
    /// 取得 Markdown 副本的絕對網址。
    /// </summary>
    public static string ToTwinUrl(string sitePath)
    {
        return $"{BaseUrl}/{ToTwinFile(sitePath)}";
    }

    /// <summary>
    /// 取得頁內連結用的根相對路徑（含子路徑）。
    /// </summary>
    public static string ToHref(string sitePath)
    {
        return BasePath + sitePath;
    }

    /// <summary>
    /// 判斷是否為合法的網站路徑：kebab-case、只有 <c>en/</c> 與 <c>api/</c> 兩個資料夾，且只有資料夾根以斜線結尾。
    /// </summary>
    public static bool IsValidSitePath(string sitePath)
    {
        if (s_sitePathPattern.IsMatch(sitePath) is false)
        {
            return false;
        }

        // 根層的 en、api 是資料夾，不能當頁名
        return sitePath is not ("/en" or "/api");
    }

    private static string ToFile(string sitePath, string extension)
    {
        var relative = sitePath[1..];

        // 以斜線結尾（含根）代表資料夾，輸出該資料夾的 index
        if (relative.Length is 0 || relative.EndsWith('/'))
        {
            return relative + "index" + extension;
        }

        return relative + extension;
    }
}
