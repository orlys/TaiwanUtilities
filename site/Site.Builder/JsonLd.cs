using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Unicode;

namespace Site.Builder;

/// <summary>
/// 產生頁面的 JSON-LD。
/// </summary>
internal static class JsonLd
{
    private const string Repository = "https://github.com/orlys/TaiwanUtilities";
    private const string NuGetPage = "https://www.nuget.org/packages/TaiwanUtilities";

    // 中文原樣輸出，但 <、>、& 仍跳脫，避免出現 </script>
    private static readonly JsonSerializerOptions s_options = new()
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
    };

    /// <summary>
    /// 取得要放進 <c>&lt;script type="application/ld+json"&gt;</c> 的 JSON；404 頁回傳空字串。
    /// </summary>
    public static string ForPage(ContentPage page, string versionPrefix)
    {
        if (page.Kind is PageKind.NotFound)
        {
            return string.Empty;
        }

        var homePath = PageLayout.HomePath(page);
        var websiteId = $"{SiteUrls.ToAbsoluteUrl(homePath)}#website";
        var graph = new JsonArray();

        if (page.SitePath == homePath)
        {
            var website = new JsonObject
            {
                ["@type"] = "WebSite",
                ["@id"] = websiteId,
                ["name"] = "TaiwanUtilities",
                ["url"] = SiteUrls.ToAbsoluteUrl(homePath),
                ["inLanguage"] = page.Language,
            };
            graph.Add(website);

            // 英文首頁只定義自己的 WebSite，共用實體以 @id 引用，避免同一 @id 出現兩份描述
            if (homePath != "/")
            {
                website["about"] = Ref($"{SiteUrls.BaseUrl}/#software");

                return Serialize(graph);
            }

            graph.Add(new JsonObject
            {
                ["@type"] = "SoftwareSourceCode",
                ["@id"] = $"{SiteUrls.BaseUrl}/#software",
                ["name"] = "TaiwanUtilities",
                ["description"] = page.Description,
                ["codeRepository"] = Repository,
                ["programmingLanguage"] = "C#",
                ["runtimePlatform"] = ".NET",
                ["license"] = "https://opensource.org/licenses/MIT",
                ["usageInfo"] = $"{Repository}/blob/main/docs/LICENSING.md",
                ["targetProduct"] = Ref($"{SiteUrls.BaseUrl}/#package"),
                ["sameAs"] = new JsonArray(Repository, NuGetPage),
            });
            graph.Add(new JsonObject
            {
                ["@type"] = "SoftwareApplication",
                ["@id"] = $"{SiteUrls.BaseUrl}/#package",
                ["name"] = "TaiwanUtilities",
                ["applicationCategory"] = "DeveloperApplication",
                ["installUrl"] = NuGetPage,
                ["downloadUrl"] = NuGetPage,
                ["softwareVersion"] = versionPrefix,
                ["isAccessibleForFree"] = true,
            });
            graph.Add(new JsonObject
            {
                ["@type"] = "Person",
                ["@id"] = $"{SiteUrls.BaseUrl}/#author",
                ["name"] = "Orlys",
                ["url"] = "https://github.com/orlys",
            });
        }
        else
        {
            var url = SiteUrls.ToAbsoluteUrl(page.SitePath);
            var text = UiText.For(page.Language);
            graph.Add(page.Kind is PageKind.Api ? ApiReference(page, url, websiteId) : new JsonObject
            {
                ["@type"] = "TechArticle",
                ["@id"] = $"{url}#article",
                ["headline"] = page.Title,
                ["description"] = page.Description,
                ["inLanguage"] = page.Language,
                ["dateModified"] = page.LastModified.ToString("yyyy-MM-dd"),
                ["isPartOf"] = Ref(websiteId),
                ["author"] = Ref($"{SiteUrls.BaseUrl}/#author"),
                ["about"] = Ref($"{SiteUrls.BaseUrl}/#software"),
                ["image"] = new JsonArray($"{SiteUrls.BaseUrl}/{text.OgSquareImage}", $"{SiteUrls.BaseUrl}/{text.OgImage}"),
            });
            var crumbs = PageLayout.BreadcrumbTrail(page)
                .Select((crumb, index) => (JsonNode)Crumb(index + 1, crumb.Name, SiteUrls.ToAbsoluteUrl(crumb.SitePath)))
                .ToArray();
            graph.Add(new JsonObject
            {
                ["@type"] = "BreadcrumbList",
                ["itemListElement"] = new JsonArray(crumbs),
            });
        }

        return Serialize(graph);
    }

    // schema.org 已用 executableLibraryName 取代 assembly
    private static JsonObject ApiReference(ContentPage page, string url, string websiteId)
    {
        return new JsonObject
        {
            ["@type"] = "APIReference",
            ["@id"] = $"{url}#api",
            ["name"] = page.Title,
            ["description"] = page.Description,
            ["inLanguage"] = page.Language,
            ["dateModified"] = page.LastModified.ToString("yyyy-MM-dd"),
            ["executableLibraryName"] = "TaiwanUtilities",
            ["programmingModel"] = "Managed",
            ["targetPlatform"] = ".NET",
            ["isPartOf"] = Ref(websiteId),
            ["about"] = Ref($"{SiteUrls.BaseUrl}/#software"),
        };
    }

    private static string Serialize(JsonArray graph)
    {
        var root = new JsonObject
        {
            ["@context"] = "https://schema.org",
            ["@graph"] = graph,
        };

        return root.ToJsonString(s_options);
    }

    private static JsonObject Ref(string id)
    {
        return new JsonObject { ["@id"] = id };
    }

    private static JsonObject Crumb(int position, string name, string url)
    {
        return new JsonObject
        {
            ["@type"] = "ListItem",
            ["position"] = position,
            ["name"] = name,
            ["item"] = url,
        };
    }
}
