namespace DotNetVersionUpdater;

using Microsoft.Extensions.DependencyInjection;

using System.Text.Json.Nodes;

// 依微軟的 releases-index.json 改寫 Directory.Build.props 的目標框架與 global.json 的 SDK 版本
// 用法：在 repo 根目錄執行 dotnet run --project tools/dotnet-versions/DotNetVersionUpdater
// 資料格式不符預期或沒有任何仍受支援的 LTS 時以例外結束（結束代碼非零），不寫入任何檔案
internal static class Program
{
    private static async Task Main()
    {
        const string INDEX_URL = "https://builds.dotnet.microsoft.com/dotnet/release-metadata/releases-index.json";
        const string HTTP_CLIENT_NAME = "dotnet-release-metadata";

        // 下載微軟的版本清單，整段最多等一分鐘
        var services = new ServiceCollection();
        services.AddHttpClient(HTTP_CLIENT_NAME);
        await using var serviceProvider = services.BuildServiceProvider();
        var httpClient = serviceProvider
            .GetRequiredService<IHttpClientFactory>()
            .CreateClient(HTTP_CLIENT_NAME);
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(1));
        using var response = await httpClient.GetAsync(INDEX_URL, timeout.Token);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
        var index = await JsonNode.ParseAsync(stream, cancellationToken: timeout.Token);

        // 選出仍受支援的 LTS
        var channels = ReleaseIndexReader.ReadSupportedLtsChannels(index);
        Console.WriteLine($"Supported .NET LTS: {string.Join(", ", channels)}");

        // 改寫兩個檔案；工作目錄就是 repo 根目錄
        var repositoryRoot = Directory.GetCurrentDirectory();
        var changedFiles = DotNetVersionFiles.Update(repositoryRoot, channels);
        foreach (var path in changedFiles)
        {
            Console.WriteLine($"Updated {Path.GetRelativePath(repositoryRoot, path)}");
        }

        if (changedFiles.Count is 0)
        {
            Console.WriteLine("Already up to date");
        }
    }
}
